using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Modules.Category.Persistence;
using PTCore.Modules.Identity.Application;
using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application;

/// <summary>
/// Cài đặt <see cref="IGuestReportService"/> (MOD-15, module #48 — A-133). KHÔNG ghi bảng nào của PMS (R-15-14-1); chỉ đọc qua repository CÓ PHẠM VI khách sạn (H1, A-84) của module chủ và khung nhìn có sẵn
/// (VW-01 <see cref="ITimeSystemView"/>, VW-09 <see cref="ICustomerDirectory"/>, VW-22 <see cref="IFolioBalanceView"/>, VW-20 <see cref="PartnerDebtReader"/>). Gom ở CSDL khi được (CountAsync / SumAsync /
/// SearchPagedAsync), còn lại chiếu cột + trần quét cứng đếm trước (DEV CHỐT 1, A-131 mục 2). Tách phần: <c>.Data</c> (đọc chung, ReadMark) · <c>.Context</c> · <c>.Guests</c> (F-15-14) · <c>.Cancel</c> (F-15-15) ·
/// <c>.Stay</c> (F-15-16) · <c>.ServiceUsage</c> (F-15-17) · <c>.Payments</c> (F-15-18) · <c>.Orders</c> (F-15-19) · <c>.Output</c> (Xuất / In). KHÔNG tiêm IPmsDbContext.
/// </summary>
public partial class GuestReportService : IGuestReportService
{
    private readonly ILogger<GuestReportService> _logger;
    private readonly IReservationRepository _reservations;
    private readonly IReservationRoomRepository _reservationRooms;
    private readonly IReservationRoomCustomerRepository _roomCustomers;
    private readonly ITransactionRepository _transactions;
    private readonly ITransactionItemRepository _transactionItems;
    private readonly IGuestClassRepository _guestClasses;
    private readonly INationalityRepository _nationalities;
    private readonly IRoomTypeRepository _roomTypes;
    private readonly IRoomRepository _rooms;
    private readonly IServiceRepository _services;
    private readonly IServiceTypeRepository _serviceTypes;
    private readonly IHotelServiceBindingRepository _bindings;
    private readonly IPartnerRepository _partners;
    private readonly IPartnerGroupRepository _partnerGroups;
    private readonly IHotelRepository _hotels;
    private readonly IHotelContext _hotelContext;
    private readonly ITimeSystemView _timeSystem;
    private readonly ICustomerDirectory _customers;
    private readonly IFolioBalanceView _balances;
    private readonly IFolioReceivableView _receivables;
    private readonly PartnerDebtReader _partnerDebts;
    private readonly ILogService _logService;
    private readonly IExportService _export;
    private readonly ICurrentUserService _currentUser;
    private readonly IUserMappingService _userMapping;

    /// <summary>
    /// Hàm làm gì: khởi tạo dịch vụ (đăng ký bằng <c>AddRoleService</c> — database Operational). Tham số: log kỹ thuật; repository có phạm vi của đơn / phòng-đơn / dòng khách / giao dịch / dòng sản phẩm / hạng khách /
    /// loại phòng / phòng / dịch vụ / loại dịch vụ / gán dịch vụ / đối tác / nhóm / phiếu thu + phân bổ / khách sạn; quốc tịch của lõi; ngữ cảnh khách sạn; VW-01; VW-09; VW-22; VW-20; nhật ký lõi; xuất Excel lõi;
    /// người dùng hiện tại; ánh xạ tên người dùng. Trả về: không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="logger">Log kỹ thuật.</param>
    /// <param name="reservations">Đơn (VW-04).</param>
    /// <param name="reservationRooms">Phòng-đơn (VW-03).</param>
    /// <param name="roomCustomers">Dòng khách (VW-21).</param>
    /// <param name="transactions">Giao dịch (VW-05).</param>
    /// <param name="transactionItems">Dòng sản phẩm (VW-05).</param>
    /// <param name="guestClasses">Hạng khách (VW-10).</param>
    /// <param name="nationalities">Quốc tịch của lõi (VW-10).</param>
    /// <param name="roomTypes">Loại phòng.</param>
    /// <param name="rooms">Phòng.</param>
    /// <param name="services">Dịch vụ.</param>
    /// <param name="serviceTypes">Loại dịch vụ.</param>
    /// <param name="bindings">Gán dịch vụ.</param>
    /// <param name="partners">Đối tác.</param>
    /// <param name="partnerGroups">Nhóm nguồn khách.</param>
    /// <param name="partnerReceipts">Phiếu thu công nợ đối tác (VW-20).</param>
    /// <param name="partnerAllocations">Phân bổ phiếu thu (VW-20).</param>
    /// <param name="hotels">Khách sạn (VW-07).</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn.</param>
    /// <param name="timeSystem">VW-01.</param>
    /// <param name="customers">VW-09.</param>
    /// <param name="balances">VW-22.</param>
    /// <param name="receivables">Khoản ghi công nợ (VW-20).</param>
    /// <param name="logService">Nhật ký lõi.</param>
    /// <param name="export">Xuất Excel lõi.</param>
    /// <param name="currentUser">Người dùng hiện tại.</param>
    /// <param name="userMapping">Ánh xạ tên người dùng.</param>
    public GuestReportService(
        ILogger<GuestReportService> logger,
        IReservationRepository reservations,
        IReservationRoomRepository reservationRooms,
        IReservationRoomCustomerRepository roomCustomers,
        ITransactionRepository transactions,
        ITransactionItemRepository transactionItems,
        IGuestClassRepository guestClasses,
        INationalityRepository nationalities,
        IRoomTypeRepository roomTypes,
        IRoomRepository rooms,
        IServiceRepository services,
        IServiceTypeRepository serviceTypes,
        IHotelServiceBindingRepository bindings,
        IPartnerRepository partners,
        IPartnerGroupRepository partnerGroups,
        IPartnerReceiptRepository partnerReceipts,
        IPartnerReceiptAllocationRepository partnerAllocations,
        IHotelRepository hotels,
        IHotelContext hotelContext,
        ITimeSystemView timeSystem,
        ICustomerDirectory customers,
        IFolioBalanceView balances,
        IFolioReceivableView receivables,
        ILogService logService,
        IExportService export,
        ICurrentUserService currentUser,
        IUserMappingService userMapping)
    {
        _logger = logger;
        _reservations = reservations;
        _reservationRooms = reservationRooms;
        _roomCustomers = roomCustomers;
        _transactions = transactions;
        _transactionItems = transactionItems;
        _guestClasses = guestClasses;
        _nationalities = nationalities;
        _roomTypes = roomTypes;
        _rooms = rooms;
        _services = services;
        _serviceTypes = serviceTypes;
        _bindings = bindings;
        _partners = partners;
        _partnerGroups = partnerGroups;
        _hotels = hotels;
        _hotelContext = hotelContext;
        _timeSystem = timeSystem;
        _customers = customers;
        _balances = balances;
        _receivables = receivables;
        _partnerDebts = new PartnerDebtReader(receivables, partnerReceipts, partnerAllocations);
        _logService = logService;
        _export = export;
        _currentUser = currentUser;
        _userMapping = userMapping;
    }

    /// <summary>
    /// Hàm làm gì: chạy MỘT lần báo cáo trong trần 60 giây (OQ-M15-021) và đổi lỗi sang <c>APIResponse</c>: lỗi nghiệp vụ ⇒ thông điệp của nó; quá giờ / lỗi truy vấn / phép kiểm sai ⇒ «Lỗi tính báo cáo…», KHÔNG trả
    /// số nào (R-15-14-28) và ghi nhật ký MÁY CHỦ (không phải adm.Log) tên thao tác / phép kiểm + khách sạn. Lỗi phạm vi khách sạn (403 / thiếu ngữ cảnh) ném tiếp cho tầng web.
    /// Tham số: tên thao tác (+ bộ lọc bằng mã), phần tính, token của request. Trả về: kết quả. Tác dụng phụ: log máy chủ khi lỗi.
    /// </summary>
    /// <typeparam name="T">Kiểu kết quả.</typeparam>
    /// <param name="operation">Tên thao tác (+ bộ lọc).</param>
    /// <param name="body">Phần tính.</param>
    /// <param name="ct">Token huỷ của request.</param>
    /// <returns>Phản hồi.</returns>
    private async Task<APIResponse<T>> RunAsync<T>(string operation, Func<CancellationToken, Task<APIResponse<T>>> body, CancellationToken ct)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(QueryTimeout);
        try
        {
            return await body(timeout.Token);
        }
        catch (GuestReportException ex)
        {
            if (ex.Code == GuestReportRules.CodeReportFailed)
            {
                _logger.LogWarning("Báo cáo khách lỗi phép kiểm {Check} — {Operation}, khách sạn {HotelId}", ex.Field, operation, await _hotelContext.GetHotelIdAsync(ct));
                return APIResponseWith<T>.WithMessage(false, ex.Message);
            }

            return APIResponseWith<T>.WithMessage(false, ex.Message, ex.Field);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            _logger.LogWarning("Báo cáo khách quá {Seconds} giây — {Operation}, khách sạn {HotelId}", QueryTimeout.TotalSeconds, operation, await _hotelContext.GetHotelIdAsync(ct));
            return APIResponseWith<T>.WithMessage(false, GuestReportRules.MsgReportFailed);
        }
        catch (Exception ex) when (ex is not OperationCanceledException and not HotelAccessDeniedException and not HotelContextRequiredException)
        {
            _logger.LogError(ex, "Báo cáo khách lỗi truy vấn — {Operation}, khách sạn {HotelId}", operation, await _hotelContext.GetHotelIdAsync(ct));
            return APIResponseWith<T>.WithMessage(false, GuestReportRules.MsgReportFailed);
        }
    }

    /// <summary>Trần thời gian một lần chạy (= <see cref="GuestReportRules.QueryTimeout"/>; test hạ được qua InternalsVisibleTo).</summary>
    internal TimeSpan QueryTimeout { get; set; } = GuestReportRules.QueryTimeout;

    /// <summary>Hàm làm gì: ngày hệ thống D (VW-01) hoặc ném NO_SYSTEM_DATE (R-15-14-5). Tác dụng phụ: một lần đọc.</summary>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>D (phần ngày).</returns>
    private async Task<DateTime> RequireSystemDateAsync(CancellationToken ct)
        => (await _timeSystem.GetAsync(ct))?.Date.Date ?? throw new GuestReportException(GuestReportRules.CodeNoSystemDate, GuestReportRules.MsgNoSystemDate);

    /// <summary>Hàm làm gì: khách sạn đang làm việc (VW-07; tiêu đề in). Tác dụng phụ: một lần đọc.</summary>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Khách sạn hoặc null.</returns>
    private async Task<Hotel?> CurrentHotelAsync(CancellationToken ct)
    {
        var hotelId = await _hotelContext.RequireHotelIdAsync(ct);
        return await _hotels.FirstOrDefaultAsync(x => x.Id == hotelId, cancellationToken: ct);
    }

    /// <summary>
    /// Hàm làm gì: dựng đầu báo cáo (R-15-14-33): tiêu đề khách sạn, tên báo cáo, bộ lọc, «Số liệu lúc», D, ReadMark, chú thích, người thực hiện (tên qua lõi). Tác dụng phụ: một lần đọc khách sạn + ánh xạ tên.
    /// </summary>
    /// <param name="kind">Báo cáo.</param>
    /// <param name="filter">Bộ lọc (chuỗi — ngày + mã).</param>
    /// <param name="systemDate">D.</param>
    /// <param name="dataAt">«Số liệu lúc».</param>
    /// <param name="readMark">Mốc đọc.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Đầu báo cáo.</returns>
    private async Task<GuestReportHeaderDTO> HeaderAsync(EGuestReportKind kind, string filter, DateTime systemDate, DateTime dataAt, int? readMark, CancellationToken ct, string? display = null)
    {
        var hotel = await CurrentHotelAsync(ct);
        var header = new GuestReportHeaderDTO
        {
            HotelName = hotel?.Name ?? string.Empty, Address = hotel?.Address, CompanyReportTitle1 = hotel?.CompanyReportTitle1, CompanyReportTitle2 = hotel?.CompanyReportTitle2, Logo = hotel?.Logo,
            ReportName = GuestReportRules.ReportName(kind), FilterText = display ?? filter, FilterCodes = filter, DataAt = dataAt, SystemDate = systemDate, ReadMark = readMark, UserId = _currentUser.UserId,
        };
        await _userMapping.MapUserObjectAsync<GuestReportHeaderDTO, MinApplicationUserDTO>(header);
        return header;
    }

    /// <summary>Hàm làm gì: cắt MỘT trang từ danh sách dòng đã tính (phân trang ở máy chủ — R-15-14-29). Tác dụng phụ: không.</summary>
    /// <typeparam name="T">Kiểu dòng.</typeparam>
    /// <param name="rows">Mọi dòng.</param>
    /// <param name="pageIndex">Trang.</param>
    /// <param name="pageSize">Cỡ trang (≤ 0 ⇒ mọi dòng — Xuất / In).</param>
    /// <returns>Dòng của trang.</returns>
    private static List<T> Slice<T>(IReadOnlyList<T> rows, int pageIndex, int pageSize)
        => pageSize <= 0 ? rows.ToList() : rows.Skip((pageIndex - 1) * pageSize).Take(pageSize).ToList();

    /// <summary>Hàm làm gì: «Số liệu lúc» theo giờ Việt Nam (R-15-14-27). Tác dụng phụ: đọc đồng hồ.</summary>
    /// <returns>Thời điểm.</returns>
    private static DateTime Now() => AppClock.Now;
}
