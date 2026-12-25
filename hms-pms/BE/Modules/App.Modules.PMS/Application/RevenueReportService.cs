using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Modules.Identity.Application;
using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application;

/// <summary>
/// Cài đặt <see cref="IRevenueReportService"/> (MOD-15, module #46 — A-124). KHÔNG ghi bảng nào của PMS (R-15-01-2); chỉ đọc qua repository CÓ PHẠM VI khách sạn (H1, A-84) của module chủ và khung nhìn có sẵn
/// (VW-01 <see cref="ITimeSystemView"/>, VW-02 <see cref="IReservationAvailability"/>, VW-22 <see cref="IFolioBalanceView"/>). VW-03 / VW-05 / VW-14 dạng tổng gom chưa được công bố ⇒ lọc + chiếu cột ở CSDL bằng
/// <c>SearchAsync&lt;TResult&gt;</c>, cộng ở <see cref="RevenueReportMath"/> (decisions #5). Tách phần: <c>.Data</c> (đọc chung, ReadMark) · <c>.Context</c> · <c>.Occupancy</c> · <c>.Revenue</c> (ADR / RevPAR) ·
/// <c>.ServiceRevenue</c> · <c>.NightAudit</c> · <c>.Source</c> · <c>.Output</c> (Xuất / In). KHÔNG tiêm IPmsDbContext.
/// </summary>
public partial class RevenueReportService : IRevenueReportService
{
    private readonly ILogger<RevenueReportService> _logger;
    private readonly ITransactionRepository _transactions;
    private readonly IReservationRoomRepository _reservationRooms;
    private readonly IReservationRepository _reservations;
    private readonly INightAuditLogRepository _nightLogs;
    private readonly INightAuditAvailabilityRepository _nightAvailability;
    private readonly IRoomTypeRepository _roomTypes;
    private readonly IRoomRepository _rooms;
    private readonly IServiceRepository _services;
    private readonly IServiceTypeRepository _serviceTypes;
    private readonly IHotelServiceBindingRepository _bindings;
    private readonly IPartnerRepository _partners;
    private readonly IPartnerGroupRepository _partnerGroups;
    private readonly IPartnerReceiptRepository _partnerReceipts;
    private readonly IHotelRepository _hotels;
    private readonly IHotelContext _hotelContext;
    private readonly ITimeSystemView _timeSystem;
    private readonly IReservationAvailability _availability;
    private readonly IFolioBalanceView _balances;
    private readonly ILogService _logService;
    private readonly IExportService _export;
    private readonly ICurrentUserService _currentUser;
    private readonly IUserMappingService _userMapping;
    private readonly IEInvoiceReportView _invoiceView;
    private readonly IEInvoiceReservationRepository _invoiceBills;

    /// <summary>
    /// Hàm làm gì: khởi tạo dịch vụ (đăng ký bằng <c>AddRoleService</c> — database Operational). Tham số: log kỹ thuật; repository có phạm vi của giao dịch / phòng-đơn / đơn / nhật ký đóng ngày / loại phòng / phòng /
    /// dịch vụ / loại dịch vụ / gán dịch vụ / đối tác / nhóm / phiếu thu đối tác / khách sạn; số chốt khả dụng (không có HotelId — chỉ đọc theo mã dòng Close đã lọc); ngữ cảnh khách sạn; VW-01; VW-02; VW-22;
    /// nhật ký lõi; xuất Excel lõi; người dùng hiện tại; ánh xạ tên người dùng; VW-12 và bill của hoá đơn (F-15-11). Trả về: không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="logger">Log kỹ thuật.</param>
    /// <param name="transactions">Giao dịch (VW-05).</param>
    /// <param name="reservationRooms">Phòng-đơn (VW-03).</param>
    /// <param name="reservations">Đơn (VW-04).</param>
    /// <param name="nightLogs">Nhật ký đóng ngày (VW-14).</param>
    /// <param name="nightAvailability">Số chốt khả dụng (VW-14).</param>
    /// <param name="roomTypes">Loại phòng.</param>
    /// <param name="rooms">Phòng.</param>
    /// <param name="services">Dịch vụ.</param>
    /// <param name="serviceTypes">Loại dịch vụ.</param>
    /// <param name="bindings">Gán dịch vụ.</param>
    /// <param name="partners">Đối tác.</param>
    /// <param name="partnerGroups">Nhóm nguồn khách.</param>
    /// <param name="partnerReceipts">Phiếu thu công nợ đối tác (VW-20).</param>
    /// <param name="hotels">Khách sạn (VW-07).</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn.</param>
    /// <param name="timeSystem">VW-01.</param>
    /// <param name="availability">VW-02.</param>
    /// <param name="balances">VW-22.</param>
    /// <param name="logService">Nhật ký lõi.</param>
    /// <param name="export">Xuất Excel lõi.</param>
    /// <param name="currentUser">Người dùng hiện tại.</param>
    /// <param name="userMapping">Ánh xạ tên người dùng.</param>
    /// <param name="invoiceView">VW-12 (hoá đơn điện tử).</param>
    /// <param name="invoiceBills">Bill đang nằm trong hoá đơn.</param>
    public RevenueReportService(
        ILogger<RevenueReportService> logger,
        ITransactionRepository transactions,
        IReservationRoomRepository reservationRooms,
        IReservationRepository reservations,
        INightAuditLogRepository nightLogs,
        INightAuditAvailabilityRepository nightAvailability,
        IRoomTypeRepository roomTypes,
        IRoomRepository rooms,
        IServiceRepository services,
        IServiceTypeRepository serviceTypes,
        IHotelServiceBindingRepository bindings,
        IPartnerRepository partners,
        IPartnerGroupRepository partnerGroups,
        IPartnerReceiptRepository partnerReceipts,
        IHotelRepository hotels,
        IHotelContext hotelContext,
        ITimeSystemView timeSystem,
        IReservationAvailability availability,
        IFolioBalanceView balances,
        ILogService logService,
        IExportService export,
        ICurrentUserService currentUser,
        IUserMappingService userMapping,
        IEInvoiceReportView invoiceView,
        IEInvoiceReservationRepository invoiceBills)
    {
        _logger = logger;
        _transactions = transactions;
        _reservationRooms = reservationRooms;
        _reservations = reservations;
        _nightLogs = nightLogs;
        _nightAvailability = nightAvailability;
        _roomTypes = roomTypes;
        _rooms = rooms;
        _services = services;
        _serviceTypes = serviceTypes;
        _bindings = bindings;
        _partners = partners;
        _partnerGroups = partnerGroups;
        _partnerReceipts = partnerReceipts;
        _hotels = hotels;
        _hotelContext = hotelContext;
        _timeSystem = timeSystem;
        _availability = availability;
        _balances = balances;
        _logService = logService;
        _export = export;
        _currentUser = currentUser;
        _userMapping = userMapping;
        _invoiceView = invoiceView;
        _invoiceBills = invoiceBills;
    }

    /// <summary>
    /// Hàm làm gì: chạy MỘT lần báo cáo trong trần 60 giây (OQ-M15-021) và đổi lỗi sang <c>APIResponse</c>: lỗi nghiệp vụ ⇒ thông điệp của nó; quá giờ / lỗi truy vấn / phép kiểm cộng sai ⇒ «Lỗi tính báo cáo…»,
    /// KHÔNG trả số nào (R-15-01-35) và ghi nhật ký MÁY CHỦ (không phải adm.Log) tên thao tác / phép kiểm, khách sạn, bộ lọc. Lỗi phạm vi khách sạn (403 / thiếu ngữ cảnh) ném tiếp cho tầng web.
    /// Tham số: <paramref name="operation"/> — tên thao tác + bộ lọc (ghi log); <paramref name="body"/> — phần tính; <paramref name="ct"/> — token của request. Trả về: kết quả. Tác dụng phụ: log máy chủ khi lỗi.
    /// </summary>
    /// <typeparam name="T">Kiểu kết quả.</typeparam>
    /// <param name="operation">Tên thao tác (+ bộ lọc).</param>
    /// <param name="body">Phần tính.</param>
    /// <param name="ct">Token huỷ của request.</param>
    /// <returns>Phản hồi.</returns>
    private async Task<APIResponse<T>> RunAsync<T>(string operation, Func<CancellationToken, Task<APIResponse<T>>> body, CancellationToken ct)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(RevenueReportRules.QueryTimeout);
        try
        {
            return await body(timeout.Token);
        }
        catch (RevenueReportException ex)
        {
            if (ex.Code == RevenueReportRules.CodeReportFailed)
            {
                _logger.LogWarning("Báo cáo doanh thu lỗi phép kiểm {Check} — {Operation}, khách sạn {HotelId}", ex.Field, operation, await _hotelContext.GetHotelIdAsync(ct));
                return APIResponseWith<T>.WithMessage(false, ex.Message);
            }

            return APIResponseWith<T>.WithMessage(false, ex.Message, ex.Field);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            _logger.LogWarning("Báo cáo doanh thu quá {Seconds} giây — {Operation}", RevenueReportRules.QueryTimeout.TotalSeconds, operation);
            return APIResponseWith<T>.WithMessage(false, RevenueReportRules.MsgReportFailed);
        }
        catch (Exception ex) when (ex is not OperationCanceledException and not HotelAccessDeniedException and not HotelContextRequiredException)
        {
            _logger.LogError(ex, "Báo cáo doanh thu lỗi truy vấn — {Operation}", operation);
            return APIResponseWith<T>.WithMessage(false, RevenueReportRules.MsgReportFailed);
        }
    }

    /// <summary>Hàm làm gì: ngày hệ thống D (VW-01) hoặc ném NO_SYSTEM_DATE (R-15-01-8). Tác dụng phụ: một lần đọc.</summary>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>D (phần ngày).</returns>
    private async Task<DateTime> RequireSystemDateAsync(CancellationToken ct)
        => (await _timeSystem.GetAsync(ct))?.Date.Date ?? throw new RevenueReportException(RevenueReportRules.CodeNoSystemDate, RevenueReportRules.MsgNoSystemDate);

    /// <summary>Hàm làm gì: khách sạn đang làm việc (VW-07; tiêu đề in). Tác dụng phụ: một lần đọc.</summary>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Khách sạn hoặc null.</returns>
    private async Task<Hotel?> CurrentHotelAsync(CancellationToken ct)
    {
        var hotelId = await _hotelContext.RequireHotelIdAsync(ct);
        return await _hotels.FirstOrDefaultAsync(x => x.Id == hotelId, cancellationToken: ct);
    }

    /// <summary>
    /// Hàm làm gì: dựng đầu báo cáo (R-15-01-34, 38): tiêu đề khách sạn, tên báo cáo, bộ lọc, «Số liệu lúc», D, ReadMark, người thực hiện (tên qua lõi). Tác dụng phụ: một lần đọc khách sạn + ánh xạ tên.
    /// </summary>
    /// <param name="kind">Báo cáo.</param>
    /// <param name="filter">Bộ lọc (chuỗi).</param>
    /// <param name="systemDate">D.</param>
    /// <param name="dataAt">«Số liệu lúc».</param>
    /// <param name="readMark">Mốc đọc.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Đầu báo cáo.</returns>
    private Task<RevenueReportHeaderDTO> HeaderAsync(ERevenueReportKind kind, string filter, DateTime systemDate, DateTime dataAt, int? readMark, CancellationToken ct, string? display = null)
        => HeaderAsync(RevenueReportRules.ReportName(kind), filter, systemDate, dataAt, readMark, ct, display);

    /// <summary>Hàm làm gì: như trên, cho báo cáo không nằm trong <see cref="ERevenueReportKind"/> (F-15-11 — không đi đường Xuất / In chung). Tác dụng phụ: một lần đọc khách sạn + ánh xạ tên.</summary>
    private async Task<RevenueReportHeaderDTO> HeaderAsync(string reportName, string filter, DateTime systemDate, DateTime dataAt, int? readMark, CancellationToken ct, string? display = null)
    {
        var hotel = await CurrentHotelAsync(ct);
        var header = new RevenueReportHeaderDTO
        {
            HotelName = hotel?.Name ?? string.Empty, Address = hotel?.Address, CompanyReportTitle1 = hotel?.CompanyReportTitle1, CompanyReportTitle2 = hotel?.CompanyReportTitle2, Logo = hotel?.Logo,
            ReportName = reportName, FilterText = display ?? filter, FilterCodes = filter, DataAt = dataAt, SystemDate = systemDate, ReadMark = readMark, UserId = _currentUser.UserId,
        };
        await _userMapping.MapUserObjectAsync<RevenueReportHeaderDTO, MinApplicationUserDTO>(header);
        return header;
    }

    /// <summary>Hàm làm gì: cắt MỘT trang từ danh sách dòng đã tính (phân trang ở máy chủ — R-15-01-27). Tác dụng phụ: không.</summary>
    /// <typeparam name="T">Kiểu dòng.</typeparam>
    /// <param name="rows">Mọi dòng.</param>
    /// <param name="pageIndex">Trang.</param>
    /// <param name="pageSize">Cỡ trang (≤ 0 ⇒ mọi dòng — Xuất / In).</param>
    /// <returns>Dòng của trang.</returns>
    private static List<T> Slice<T>(IReadOnlyList<T> rows, int pageIndex, int pageSize)
        => pageSize <= 0 ? rows.ToList() : rows.Skip((pageIndex - 1) * pageSize).Take(pageSize).ToList();

    /// <summary>Hàm làm gì: «Số liệu lúc» theo giờ Việt Nam (UTC+7 — R-15-01-34). Tác dụng phụ: đọc đồng hồ.</summary>
    /// <returns>Thời điểm.</returns>
    private static DateTime Now() => AppClock.Now;
}
