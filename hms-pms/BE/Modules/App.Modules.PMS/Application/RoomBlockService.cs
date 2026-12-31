using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Application.RoomChange;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using MapsterMapper;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Modules.Identity.Application;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>
/// Dịch vụ KHOÁ PHÒNG (<see cref="RoomBlock"/>; MOD-02 · F-02-06, module #12) — Quản lý khách sạn khoá (K78) / gia hạn (K79) / đóng (K80) khoá của MỘT phòng; Quản trị viên khoá HÀNG LOẠT (R-02-05-40). Khoá CHỈ thêm và đóng (R-02-06-6).
/// THEO KHÁCH SẠN (H1, A-83 / A-84): <c>HotelId</c> suy từ vai trò (repository có phạm vi đóng dấu), phòng kiểm cùng khách sạn bằng <c>RequireSameHotelAsync</c> (khác ⇒ 403); KHÔNG <c>UpdateWhereAsync</c> / <c>ExecuteUpdate</c> (đóng khoá = nạp bản ghi có phạm vi, sửa, lưu); KHÔNG tiêm <c>IPmsDbContext</c>.
/// Chống gửi trùng bằng <c>RequestId</c> + <c>CommandRequest</c> qua lớp dùng chung <see cref="CommandRequestGuard"/> (DC-08, R-02-06-10 / 11); cổng GATE-08 <c>IRoomChangeGate.CheckBlockAsync</c>; EV-21 qua <c>IEventPublisher</c>; ngày hệ thống từ <c>TimeSystem</c> (không đồng hồ máy). KHÔNG ERR-DAY (A-91 mục 5); từ 2026-12-26 (đề bài «tồn phòng») khoá lẻ / gia hạn / khoá hàng loạt lấy khoá tồn + khoá hàng phòng (<see cref="IRoomStockLock"/>) rồi chạy cổng TRONG giao dịch, chờ quá hạn ⇒ ERR-BUSY (R-02-06-12 / 13 / 26).
/// Chia partial: <c>.Read</c> (danh sách · chip · ngày hệ thống · xuất Excel) · <c>.Write</c> (K78 · K79 · K80) · <c>.Batch</c> (khoá hàng loạt) · <c>.Helpers</c> (chống trùng · cổng · tính cột · nhật ký).
/// </summary>
public partial class RoomBlockService : IRoomBlockService, IExportRowsEnricher<RoomBlockDTO>
{
    private const int DefaultPageSize = 50;

    private const int MaxPageSize = 100;

    private const int MaxBatchSize = 100;

    private static readonly string[] _sortableFields = ["Id", "Type", "StartDate", "PlannedEndDate", "ActualEndDate", "CreatedDate"];

    private readonly ILogger _logger;
    private readonly IRoomBlockRepository _repository;
    private readonly IRoomRepository _roomRepository;
    private readonly ITimeSystemRepository _timeSystemRepository;
    private readonly CommandRequestGuard _guard;
    private readonly IRoomChangeGate _gate;
    private readonly IRoomStockLock _stockLock;
    private readonly IEventPublisher _events;
    private readonly ILogService _logService;
    private readonly IResponseService _response;
    private readonly ICurrentUserService _currentUser;
    private readonly IMapper _mapper;
    private readonly ITransactionExecutor _transaction;
    private readonly IBatchActionExecutor _batchExecutor;
    private readonly IUserMappingService _userMapping;

    /// <summary>
    /// Hàm làm gì: khởi tạo dịch vụ khoá phòng. Tham số: các phụ thuộc DI — repository khoá / phòng / ngày hệ thống / chống trùng, cổng GATE-08, bộ phát sự kiện, nhật ký, phản hồi, người dùng hiện tại, ánh xạ, giao dịch, bộ chạy lô, ánh xạ người dùng; dựng <see cref="CommandRequestGuard"/> từ repository chống trùng / giao dịch / log đã tiêm.
    /// Trả về: không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="logger">Log kỹ thuật.</param>
    /// <param name="repository">Repository khoá phòng (có phạm vi khách sạn).</param>
    /// <param name="roomRepository">Repository phòng — kiểm cùng khách sạn + thực thể của lô hàng loạt.</param>
    /// <param name="timeSystemRepository">Repository ngày hệ thống.</param>
    /// <param name="commandRequests">Repository khoá chống gửi trùng.</param>
    /// <param name="gate">Cổng GATE-08.</param>
    /// <param name="stockLock">Khoá chung của lệnh làm giảm phòng bán — khoá tồn của khách sạn + khoá độc quyền hàng phòng, lấy trong giao dịch ghi TRƯỚC khi chạy cổng (R-02-06-12 / 13, đề bài «tồn phòng» 2026-12-26).</param>
    /// <param name="events">Bộ phát sự kiện EV-21.</param>
    /// <param name="logService">Dịch vụ nhật ký lõi.</param>
    /// <param name="response">Dịch vụ phản hồi lõi.</param>
    /// <param name="currentUser">Người dùng hiện tại.</param>
    /// <param name="mapper">Ánh xạ Mapster.</param>
    /// <param name="transaction">Bộ chạy giao dịch.</param>
    /// <param name="batchExecutor">Bộ chạy lô chuẩn của lõi.</param>
    /// <param name="userMapping">Ánh xạ người tạo / sửa.</param>
    public RoomBlockService(
        ILogger<RoomBlockService> logger,
        IRoomBlockRepository repository,
        IRoomRepository roomRepository,
        ITimeSystemRepository timeSystemRepository,
        ICommandRequestRepository commandRequests,
        IRoomChangeGate gate,
        IRoomStockLock stockLock,
        IEventPublisher events,
        ILogService logService,
        IResponseService response,
        ICurrentUserService currentUser,
        IMapper mapper,
        ITransactionExecutor transaction,
        IBatchActionExecutor batchExecutor,
        IUserMappingService userMapping)
    {
        _logger = logger;
        _repository = repository;
        _roomRepository = roomRepository;
        _timeSystemRepository = timeSystemRepository;
        _guard = new CommandRequestGuard(commandRequests, transaction, logger);
        _gate = gate;
        _stockLock = stockLock;
        _events = events;
        _logService = logService;
        _response = response;
        _currentUser = currentUser;
        _mapper = mapper;
        _transaction = transaction;
        _batchExecutor = batchExecutor;
        _userMapping = userMapping;
    }
}
