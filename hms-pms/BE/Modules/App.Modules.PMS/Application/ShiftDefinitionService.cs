using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using MapsterMapper;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Modules.Identity.Application;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>
/// Dịch vụ CA ĐỊNH NGHĨA (<see cref="ShiftDefinition"/>; MOD-10 · F-10-09, module #25) — Quản lý khách sạn thêm / sửa / Ngừng dùng / Dùng lại ca của MỘT khách sạn; ca KHÔNG bao giờ bị xoá (R-10-09-3).
/// THEO KHÁCH SẠN (H1, A-83 / A-84): <c>HotelId</c> suy từ vai trò (repository có phạm vi đóng dấu), ca của khách sạn khác ⇒ 403; KHÔNG <c>UpdateWhereAsync</c> / <c>ExecuteUpdate</c> (nạp bản ghi có phạm vi, sửa, lưu); KHÔNG tiêm <c>IPmsDbContext</c>.
/// <para>Ba cơ chế an toàn của lệnh ghi: (1) chống gửi trùng <c>RequestId</c> + <c>CommandRequest</c> qua lớp dùng chung <see cref="CommandRequestGuard"/> (R-10-09-15); (2) khoá lạc quan <c>ExpectedUpdatedDate</c> (R-10-09-16) — thêm <c>UpdatedDate</c> làm concurrency token để hai lần lưu đồng thời không đè nhau;
/// (3) <c>ConfirmUsed</c> khi đổi Tên / Giờ của ca đã được chọn ở ca làm việc (R-10-09-13; <c>UsedCount</c> đọc từ <see cref="IShiftRepository"/>, CHỈ ĐỌC). Mỗi lệnh ghi là MỘT giao dịch thường — KHÔNG khoá <c>TimeSystem</c> / <c>Shift</c>, KHÔNG <c>ERR-BUSY</c> / <c>ERR-DAY</c> (R-10-09-20).</para>
/// Tách tệp (cùng khuôn <c>RoomBlockService</c>): <c>.cs</c> = khai báo · <c>.Write.cs</c> = bốn lệnh ghi · <c>.Read.cs</c> = SearchPaged · Count · GetById · GetNextOrder · Xuất · <c>.Helpers.cs</c> = hàm phụ.
/// </summary>
public partial class ShiftDefinitionService : IShiftDefinitionService, IExportRowsEnricher<ShiftDefinitionDTO>
{
    private const int DefaultPageSize = 50;

    private const int MaxPageSize = 100;

    private const string ReasonStale = "STALE";

    private const string ReasonAlreadyInactive = "ALREADY_INACTIVE";

    private const string ReasonAlreadyActive = "ALREADY_ACTIVE";

    private const string MSG_STATE_CHANGED = "Ca đã được người khác đổi, vui lòng tải lại rồi làm lại.";

    private const string MSG_ALREADY_INACTIVE = "Ca này đã ngừng dùng.";

    private const string MSG_ALREADY_ACTIVE = "Ca này đang dùng.";

    private const string MSG_USED_CONFIRM = "Ca đã được dùng, hãy xác nhận lại.";

    /// <summary>Hàm làm gì: dựng câu từ chối Ngừng dùng khi còn ca làm việc chưa đóng đang chọn ca này (R-10-09-24, A-241). Tham số: <paramref name="count"/> — số ca. Trả về: câu báo.</summary>
    private static string OpenShiftsMessage(int count) => $"Ca này đang được {count} ca làm việc chưa đóng dùng, hãy xác nhận lại.";

    private const string MSG_ID_REQUIRED = "Id ca không hợp lệ";

    private const string MSG_EXPECTED_REQUIRED = "Thiếu mốc thời gian của ca — hãy tải lại rồi làm lại.";

    private static readonly HashSet<string> _sortableFields = new(StringComparer.OrdinalIgnoreCase)
    {
        "Id", "Name", "StartTime", "EndTime", "IsActive", "Order", "CreatedDate", "UpdatedDate"
    };

    private readonly ILogger _logger;
    private readonly IShiftDefinitionRepository _repository;
    private readonly IShiftRepository _shiftRepository;
    private readonly ILogService _logService;
    private readonly IResponseService _response;
    private readonly ICurrentUserService _currentUser;
    private readonly IMapper _mapper;
    private readonly ITransactionExecutor _transaction;
    private readonly IUserMappingService _userMapping;
    private readonly CommandRequestGuard _guard;

    /// <summary>
    /// Hàm làm gì: khởi tạo dịch vụ ca định nghĩa với các phụ thuộc (không tiêm <c>IPmsDbContext</c>); dựng <see cref="CommandRequestGuard"/> từ chính repository <c>CommandRequest</c> / bộ chạy giao dịch / log đã tiêm. Tham số: các phụ thuộc theo tên. Trả về: không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="logger">Log của dịch vụ.</param>
    /// <param name="repository">Repository ca định nghĩa (có phạm vi khách sạn).</param>
    /// <param name="shiftRepository">Repository ca làm việc (CHỈ ĐỌC — đếm <c>UsedCount</c>).</param>
    /// <param name="commandRequests">Repository <c>CommandRequest</c> (chống gửi trùng).</param>
    /// <param name="logService">Dịch vụ nhật ký.</param>
    /// <param name="response">Dịch vụ dựng phản hồi phân trang.</param>
    /// <param name="currentUser">Người dùng hiện tại.</param>
    /// <param name="mapper">Mapster.</param>
    /// <param name="transaction">Bộ chạy giao dịch.</param>
    /// <param name="userMapping">Ánh xạ người tạo / sửa.</param>
    public ShiftDefinitionService(
        ILogger<ShiftDefinitionService> logger,
        IShiftDefinitionRepository repository,
        IShiftRepository shiftRepository,
        ICommandRequestRepository commandRequests,
        ILogService logService,
        IResponseService response,
        ICurrentUserService currentUser,
        IMapper mapper,
        ITransactionExecutor transaction,
        IUserMappingService userMapping)
    {
        _logger = logger;
        _repository = repository;
        _shiftRepository = shiftRepository;
        _logService = logService;
        _response = response;
        _currentUser = currentUser;
        _mapper = mapper;
        _transaction = transaction;
        _userMapping = userMapping;
        _guard = new CommandRequestGuard(commandRequests, transaction, logger);
    }
}
