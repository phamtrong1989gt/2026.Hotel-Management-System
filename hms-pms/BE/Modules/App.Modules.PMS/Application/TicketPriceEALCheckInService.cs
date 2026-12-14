using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;
using MapsterMapper;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>
/// Dịch vụ màn «Phụ phí đến sớm và về muộn» (MOD-04 · F-04-03) — dữ liệu THEO KHÁCH SẠN: mọi thao tác chỉ trong khách sạn của vai trò (R-04-03-1) nhờ repository có phạm vi; mốc (không có <c>HotelId</c>) chỉ chạm qua bảng đã nạp có phạm vi (R-04-03-21).
/// KHÔNG tiêm <c>IPmsDbContext</c>, KHÔNG <c>UpdateWhereAsync</c> / <c>ExecuteUpdate</c>, KHÔNG cache danh mục.
/// <para>Phần đọc: <c>TicketPriceEALCheckInService.Read.cs</c>; lưu cả bảng: <c>.Save.cs</c>; xoá bảng: <c>.Delete.cs</c>; hàm dùng chung: <c>.Helpers.cs</c>.</para>
/// </summary>
public partial class TicketPriceEALCheckInService : ITicketPriceEALCheckInService
{
    /// <summary>Tên đối tượng nhật ký = tên controller, để nút Lịch sử của màn thấy cả dòng của bảng và của mốc dưới Id bảng.</summary>
    private const string LogObjectName = "TicketPriceEarlyLate";

    private readonly ILogger _logger;
    private readonly ITicketPriceEALCheckInRepository _repository;
    private readonly ITicketPriceEALCheckInItemRepository _itemRepository;
    private readonly ITicketPriceHourSettingRepository _hourSettingRepository;
    private readonly IRoomTypeRepository _roomTypeRepository;
    private readonly IPartnerGroupRepository _partnerGroupRepository;
    private readonly IHotelRepository _hotelRepository;
    private readonly IHotelContext _hotelContext;
    private readonly ITicketPriceEALReferenceCounter _referenceCounter;
    private readonly IEventPublisher _events;
    private readonly ILogService _logService;
    private readonly ICurrentUserService _currentUser;
    private readonly IMapper _mapper;
    private readonly ITransactionExecutor _transaction;

    /// <summary>
    /// Hàm làm gì: khởi tạo dịch vụ với log kỹ thuật, các repository (bảng phụ phí + tham số giờ + loại phòng + nhóm có phạm vi; mốc và khách sạn thường), ngữ cảnh khách sạn, bộ đếm DC-12, cổng sự kiện, nhật ký, người dùng, ánh xạ, giao dịch.
    /// Trả về: không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="logger">Log kỹ thuật.</param>
    /// <param name="repository">Repository bảng phụ phí (có phạm vi).</param>
    /// <param name="itemRepository">Repository mốc (không phạm vi — chỉ chạm qua bảng đã kiểm).</param>
    /// <param name="hourSettingRepository">Tham số giá giờ của khách sạn (chỉ đọc cách chọn mốc).</param>
    /// <param name="roomTypeRepository">Loại phòng (chỉ đọc).</param>
    /// <param name="partnerGroupRepository">Nhóm đối tác (chỉ đọc).</param>
    /// <param name="hotelRepository">Khách sạn (chỉ đọc giờ chuẩn và phút ân hạn).</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn của request.</param>
    /// <param name="referenceCounter">Hàm đếm tham chiếu DC-12.</param>
    /// <param name="events">Cổng phát sự kiện trong tiến trình.</param>
    /// <param name="logService">Nhật ký thao tác (adm.Log).</param>
    /// <param name="currentUser">Người dùng đang đăng nhập.</param>
    /// <param name="mapper">Bộ ánh xạ.</param>
    /// <param name="transaction">Bộ chạy giao dịch.</param>
    public TicketPriceEALCheckInService(
        ILogger<TicketPriceEALCheckInService> logger,
        ITicketPriceEALCheckInRepository repository,
        ITicketPriceEALCheckInItemRepository itemRepository,
        ITicketPriceHourSettingRepository hourSettingRepository,
        IRoomTypeRepository roomTypeRepository,
        IPartnerGroupRepository partnerGroupRepository,
        IHotelRepository hotelRepository,
        IHotelContext hotelContext,
        ITicketPriceEALReferenceCounter referenceCounter,
        IEventPublisher events,
        ILogService logService,
        ICurrentUserService currentUser,
        IMapper mapper,
        ITransactionExecutor transaction)
    {
        _logger = logger;
        _repository = repository;
        _itemRepository = itemRepository;
        _hourSettingRepository = hourSettingRepository;
        _roomTypeRepository = roomTypeRepository;
        _partnerGroupRepository = partnerGroupRepository;
        _hotelRepository = hotelRepository;
        _hotelContext = hotelContext;
        _referenceCounter = referenceCounter;
        _events = events;
        _logService = logService;
        _currentUser = currentUser;
        _mapper = mapper;
        _transaction = transaction;
    }
}
