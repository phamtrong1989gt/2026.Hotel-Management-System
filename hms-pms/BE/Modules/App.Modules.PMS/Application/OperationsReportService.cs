using App.Modules.PMS.Application.Command;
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
/// Cài đặt <see cref="IOperationsReportService"/> (MOD-15, module #47 — A-128). KHÔNG ghi bảng nào của PMS (R-15-05-2); chỉ đọc qua repository CÓ PHẠM VI khách sạn (H1, A-84) của module chủ và khung nhìn
/// có sẵn (VW-01 <see cref="ITimeSystemView"/>, VW-02 <see cref="IReservationAvailability"/>, VW-06 / VW-22 <see cref="IFolioBalanceView"/>, VW-09 <see cref="ICustomerDirectory"/>, VW-20 <see cref="PartnerDebtReader"/>,
/// VW-15 <see cref="IDeclarationService"/>). VW-03 / VW-05 / VW-13 dạng tổng gom chưa công bố ⇒ lọc + chiếu cột ở CSDL bằng <c>SearchAsync&lt;TResult&gt;</c>, cộng ở <see cref="OperationsReportMath"/> (decisions #5).
/// Tách phần: <c>.Data</c> (đọc chung) · <c>.Context</c> · <c>.Ledger</c> (F-15-05) · <c>.Arrival</c> (F-15-06) · <c>.Flash</c> (F-15-07) · <c>.Stock</c> (F-15-09) · <c>.Dashboard</c> (F-15-10) ·
/// <c>.Control</c> (F-15-12) · <c>.Output</c> (Xuất / In). KHÔNG tiêm IPmsDbContext.
/// </summary>
public partial class OperationsReportService : IOperationsReportService
{
    private readonly ILogger<OperationsReportService> _logger;
    private readonly IReservationRepository _reservations;
    private readonly IReservationRoomRepository _reservationRooms;
    private readonly IReservationRoomCustomerRepository _roomCustomers;
    private readonly ITransactionRepository _transactions;
    private readonly ITransactionItemRepository _transactionItems;
    private readonly INightAuditLogRepository _nightLogs;
    private readonly INightAuditAvailabilityRepository _nightAvailability;
    private readonly IRoomTypeRepository _roomTypes;
    private readonly IRoomRepository _rooms;
    private readonly IServiceRepository _services;
    private readonly IHotelServiceBindingRepository _bindings;
    private readonly IPartnerRepository _partners;
    private readonly IPartnerGroupRepository _partnerGroups;
    private readonly IProductRepository _products;
    private readonly IUnitRepository _units;
    private readonly IWarehouseRepository _warehouses;
    private readonly IStockMovementRepository _movements;
    private readonly IStockCountRepository _stockCounts;
    private readonly IStockCountLineRepository _stockCountLines;
    private readonly IHotelRepository _hotels;
    private readonly IHotelContext _hotelContext;
    private readonly ITimeSystemView _timeSystem;
    private readonly IReservationAvailability _availability;
    private readonly IFolioBalanceView _balances;
    private readonly PartnerDebtReader _partnerDebts;
    private readonly ICustomerDirectory _customers;
    private readonly IDeclarationService _declarations;
    private readonly ILogService _logService;
    private readonly IExportService _export;
    private readonly ICurrentUserService _currentUser;
    private readonly IUserMappingService _userMapping;

    /// <summary>
    /// Hàm làm gì: khởi tạo dịch vụ (đăng ký bằng <c>AddRoleService</c> — database Operational). Tham số: repository có phạm vi của module chủ, khung nhìn công bố, nhật ký / xuất / người dùng của lõi.
    /// VW-20 dạng toàn khách sạn dựng <see cref="PartnerDebtReader"/> (lớp công khai của #32) từ <paramref name="receivables"/> + hai repository phiếu thu — cùng cách <c>PartnerDebtView</c> (decisions #7).
    /// Trả về: không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="logger">Log kỹ thuật.</param>
    /// <param name="reservations">Đơn (VW-04).</param>
    /// <param name="reservationRooms">Phòng-đơn (VW-03).</param>
    /// <param name="roomCustomers">Khách của phòng-đơn (VW-21).</param>
    /// <param name="transactions">Giao dịch (VW-05).</param>
    /// <param name="transactionItems">Dòng chi tiết bán hàng (VW-05 điểm d).</param>
    /// <param name="nightLogs">Nhật ký đóng ngày (VW-14).</param>
    /// <param name="nightAvailability">Số chốt khả dụng (VW-14).</param>
    /// <param name="roomTypes">Loại phòng.</param>
    /// <param name="rooms">Phòng.</param>
    /// <param name="services">Dịch vụ.</param>
    /// <param name="bindings">Gán dịch vụ.</param>
    /// <param name="partners">Đối tác.</param>
    /// <param name="partnerGroups">Nhóm nguồn khách.</param>
    /// <param name="partnerReceipts">Phiếu thu công nợ đối tác (VW-20).</param>
    /// <param name="allocations">Phân bổ phiếu thu (VW-20).</param>
    /// <param name="receivables">Giao dịch Receivable (VW-20, Folio #31).</param>
    /// <param name="products">Sản phẩm.</param>
    /// <param name="units">Đơn vị tính (VW-10).</param>
    /// <param name="warehouses">Kho.</param>
    /// <param name="movements">Sổ biến động kho (VW-13).</param>
    /// <param name="stockCounts">Phiếu kiểm kê.</param>
    /// <param name="stockCountLines">Dòng phiếu kiểm kê.</param>
    /// <param name="hotels">Khách sạn (VW-07).</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn.</param>
    /// <param name="timeSystem">VW-01.</param>
    /// <param name="availability">VW-02.</param>
    /// <param name="balances">VW-06 / VW-22.</param>
    /// <param name="customers">VW-09.</param>
    /// <param name="declarations">VW-15 (thẻ khai báo quá hạn).</param>
    /// <param name="logService">Nhật ký lõi.</param>
    /// <param name="export">Xuất Excel lõi.</param>
    /// <param name="currentUser">Người dùng hiện tại.</param>
    /// <param name="userMapping">Ánh xạ tên người dùng.</param>
    public OperationsReportService(
        ILogger<OperationsReportService> logger,
        IReservationRepository reservations,
        IReservationRoomRepository reservationRooms,
        IReservationRoomCustomerRepository roomCustomers,
        ITransactionRepository transactions,
        ITransactionItemRepository transactionItems,
        INightAuditLogRepository nightLogs,
        INightAuditAvailabilityRepository nightAvailability,
        IRoomTypeRepository roomTypes,
        IRoomRepository rooms,
        IServiceRepository services,
        IHotelServiceBindingRepository bindings,
        IPartnerRepository partners,
        IPartnerGroupRepository partnerGroups,
        IPartnerReceiptRepository partnerReceipts,
        IPartnerReceiptAllocationRepository allocations,
        IFolioReceivableView receivables,
        IProductRepository products,
        IUnitRepository units,
        IWarehouseRepository warehouses,
        IStockMovementRepository movements,
        IStockCountRepository stockCounts,
        IStockCountLineRepository stockCountLines,
        IHotelRepository hotels,
        IHotelContext hotelContext,
        ITimeSystemView timeSystem,
        IReservationAvailability availability,
        IFolioBalanceView balances,
        ICustomerDirectory customers,
        IDeclarationService declarations,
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
        _nightLogs = nightLogs;
        _nightAvailability = nightAvailability;
        _roomTypes = roomTypes;
        _rooms = rooms;
        _services = services;
        _bindings = bindings;
        _partners = partners;
        _partnerGroups = partnerGroups;
        _partnerDebts = new PartnerDebtReader(receivables, partnerReceipts, allocations);
        _products = products;
        _units = units;
        _warehouses = warehouses;
        _movements = movements;
        _stockCounts = stockCounts;
        _stockCountLines = stockCountLines;
        _hotels = hotels;
        _hotelContext = hotelContext;
        _timeSystem = timeSystem;
        _availability = availability;
        _balances = balances;
        _customers = customers;
        _declarations = declarations;
        _logService = logService;
        _export = export;
        _currentUser = currentUser;
        _userMapping = userMapping;
    }

    /// <summary>
    /// Hàm làm gì: chạy MỘT lần báo cáo trong trần 60 giây (OQ-M15-021) và đổi lỗi sang <c>APIResponse</c>: lỗi nghiệp vụ ⇒ thông điệp của nó; quá giờ / lỗi truy vấn / phép kiểm cộng sai ⇒ «Lỗi tính báo cáo…»,
    /// KHÔNG trả số nào (R-15-05-42) và ghi nhật ký MÁY CHỦ (không phải adm.Log) tên thao tác / phép kiểm, khách sạn. Lỗi phạm vi khách sạn (403 / thiếu ngữ cảnh) ném tiếp cho tầng web.
    /// Tham số: <paramref name="operation"/> — tên thao tác; <paramref name="body"/> — phần tính; <paramref name="ct"/> — token của request. Trả về: kết quả. Tác dụng phụ: log máy chủ khi lỗi.
    /// </summary>
    /// <typeparam name="T">Kiểu kết quả.</typeparam>
    /// <param name="operation">Tên thao tác.</param>
    /// <param name="body">Phần tính.</param>
    /// <param name="ct">Token huỷ của request.</param>
    /// <param name="filter">Bộ lọc của yêu cầu — chỉ ghi MÃ / ngày / cờ vào log máy chủ (<see cref="OperationsReportRules.LogFilter"/>; từ khoá chỉ ghi «có nhập»).</param>
    /// <returns>Phản hồi.</returns>
    private async Task<APIResponse<T>> RunAsync<T>(string operation, Func<CancellationToken, Task<APIResponse<T>>> body, CancellationToken ct, object? filter = null)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(OperationsReportRules.QueryTimeout);
        try
        {
            return await body(timeout.Token);
        }
        catch (OperationsReportException ex)
        {
            if (ex.Code == OperationsReportRules.CodeReportFailed)
            {
                _logger.LogWarning("Báo cáo vận hành lỗi phép kiểm {Check} — {Operation}, khách sạn {HotelId}, bộ lọc {Filter}", ex.Field, operation, await HotelForLogAsync(), OperationsReportRules.LogFilter(filter));
                return APIResponseWith<T>.WithMessage(false, ex.Message);
            }

            return APIResponseWith<T>.WithMessage(false, ex.Message, ex.Field);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            _logger.LogWarning("Báo cáo vận hành quá {Seconds} giây — {Operation}, khách sạn {HotelId}, bộ lọc {Filter}", OperationsReportRules.QueryTimeout.TotalSeconds, operation, await HotelForLogAsync(), OperationsReportRules.LogFilter(filter));
            return APIResponseWith<T>.WithMessage(false, OperationsReportRules.MsgReportFailed);
        }
        catch (Exception ex) when (ex is not OperationCanceledException and not HotelAccessDeniedException and not HotelContextRequiredException)
        {
            _logger.LogError(ex, "Báo cáo vận hành lỗi truy vấn — {Operation}, khách sạn {HotelId}, bộ lọc {Filter}", operation, await HotelForLogAsync(), OperationsReportRules.LogFilter(filter));
            return APIResponseWith<T>.WithMessage(false, OperationsReportRules.MsgReportFailed);
        }
    }

    /// <summary>Hàm làm gì: mã khách sạn của vai trò cho dòng log máy chủ; không đọc được ⇒ null (log không được làm hỏng phản hồi lỗi). Tác dụng phụ: đọc ngữ cảnh khách sạn (đã nạp sẵn).</summary>
    /// <returns>Mã khách sạn hoặc null.</returns>
    private async Task<int?> HotelForLogAsync()
    {
        try
        {
            return await _hotelContext.GetHotelIdAsync(CancellationToken.None);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            return null;
        }
    }

    /// <summary>Hàm làm gì: ngày hệ thống D (VW-01) hoặc ném NO_SYSTEM_DATE (R-15-05-8). Tác dụng phụ: một lần đọc.</summary>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>D (phần ngày).</returns>
    private async Task<DateTime> RequireSystemDateAsync(CancellationToken ct)
        => (await _timeSystem.GetAsync(ct))?.Date.Date ?? throw new OperationsReportException(OperationsReportRules.CodeNoSystemDate, OperationsReportRules.MsgNoSystemDate);

    /// <summary>
    /// Hàm làm gì: dựng đầu báo cáo (R-15-05-40, 45): tiêu đề khách sạn, tên báo cáo, bộ lọc, «Số liệu lúc», D, người thực hiện (tên qua lõi). Tác dụng phụ: một lần đọc khách sạn + ánh xạ tên.
    /// </summary>
    /// <param name="kind">Báo cáo.</param>
    /// <param name="filter">Bộ lọc (chuỗi, KHÔNG nội dung ô Tìm kiếm).</param>
    /// <param name="systemDate">D.</param>
    /// <param name="dataAt">«Số liệu lúc».</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Đầu báo cáo.</returns>
    private async Task<OperationsReportHeaderDTO> HeaderAsync(EOperationsReportKind kind, string filter, DateTime systemDate, DateTime dataAt, CancellationToken ct)
    {
        var hotelId = await _hotelContext.RequireHotelIdAsync(ct);
        var hotel = await _hotels.FirstOrDefaultAsync(x => x.Id == hotelId, cancellationToken: ct);
        var header = new OperationsReportHeaderDTO
        {
            HotelName = hotel?.Name ?? string.Empty, Address = hotel?.Address, CompanyReportTitle1 = hotel?.CompanyReportTitle1, CompanyReportTitle2 = hotel?.CompanyReportTitle2, Logo = hotel?.Logo,
            ReportName = OperationsReportRules.ReportName(kind), FilterText = filter, DataAt = dataAt, SystemDate = systemDate, UserId = _currentUser.UserId,
        };
        await _userMapping.MapUserObjectAsync<OperationsReportHeaderDTO, MinApplicationUserDTO>(header);
        return header;
    }

    /// <summary>Hàm làm gì: cắt MỘT trang từ danh sách đã tính (phân trang ở máy chủ — R-15-05-39). Tác dụng phụ: không.</summary>
    /// <typeparam name="T">Kiểu dòng.</typeparam>
    /// <param name="rows">Mọi dòng.</param>
    /// <param name="pageIndex">Trang.</param>
    /// <param name="pageSize">Cỡ trang (≤ 0 ⇒ mọi dòng — Xuất / In).</param>
    /// <returns>Dòng của trang.</returns>
    private static List<T> Slice<T>(IReadOnlyList<T> rows, int pageIndex, int pageSize)
        => pageSize <= 0 ? rows.ToList() : rows.Skip((pageIndex - 1) * pageSize).Take(pageSize).ToList();

    /// <summary>Hàm làm gì: kiểm trang khi xem (Xuất / In truyền cỡ 0 = mọi dòng thì bỏ qua). Tác dụng phụ: ném PARAM_INVALID.</summary>
    /// <param name="pageIndex">Trang.</param>
    /// <param name="pageSize">Cỡ trang.</param>
    private static void CheckPage(int pageIndex, int pageSize)
    {
        if (pageSize > 0)
            OperationsReportRules.ValidatePage(pageIndex, pageSize);
    }

    /// <summary>Hàm làm gì: «Số liệu lúc» theo giờ Việt Nam (UTC+7 — R-15-05-40). Tác dụng phụ: đọc đồng hồ.</summary>
    /// <returns>Thời điểm.</returns>
    private static DateTime Now() => AppClock.Now;

    /// <summary>Hàm làm gì: chia danh sách mã thành lô ≤ 100 (VW-21 / VW-22 / VW-09 không nhận lô rỗng hay quá 100 — R-15-05-14). Tác dụng phụ: không.</summary>
    /// <param name="ids">Mã.</param>
    /// <returns>Các lô.</returns>
    private static IEnumerable<List<int>> Batches(IEnumerable<int> ids) => ids.Distinct().Chunk(OperationsReportRules.Batch).Select(x => x.ToList());

    /// <summary>
    /// Hàm làm gì: họ tên khách theo mã qua VW-09 (<see cref="ICustomerDirectory.GetByIdsAsync"/>, người đọc Mod15, chỉ cột FullName — R-15-05-20), lô ≤ 100. VW-09 từ chối ⇒ REPORT_FAILED.
    /// Tác dụng phụ: một lần đọc mỗi lô.
    /// </summary>
    /// <param name="customerIds">Mã khách.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Mã → họ tên.</returns>
    private async Task<Dictionary<int, string>> CustomerNamesAsync(IEnumerable<int> customerIds, CancellationToken ct)
    {
        var result = new Dictionary<int, string>();
        var hotelId = await _hotelContext.RequireHotelIdAsync(ct);
        foreach (var batch in Batches(customerIds))
        {
            var response = await _customers.GetByIdsAsync(new CustomerDirectoryQuery { HotelId = hotelId, Reader = ECustomerReader.Mod15, Columns = ["FullName"] }, batch, ct);
            if (!response.Status || response.Data is null)
                throw new OperationsReportException(OperationsReportRules.CodeReportFailed, OperationsReportRules.MsgReportFailed, "VW-09");
            foreach (var row in response.Data)
                result[row.Id] = row.Columns.TryGetValue("FullName", out var name) ? name?.ToString() ?? string.Empty : string.Empty;
        }

        return result;
    }

    /// <summary>Hàm làm gì: tên đối tác theo mã (VW-09 nhóm a; kể cả Ngừng sử dụng). Tác dụng phụ: một lần đọc.</summary>
    /// <param name="partnerIds">Mã đối tác.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Mã → đối tác.</returns>
    private async Task<Dictionary<int, Partner>> PartnersAsync(IEnumerable<int> partnerIds, CancellationToken ct)
    {
        var ids = partnerIds.Distinct().ToList();
        return ids.Count == 0 ? [] : (await _partners.GetAllAsync(x => ids.Contains(x.Id), ct)).ToDictionary(x => x.Id);
    }

    /// <summary>Hàm làm gì: mã phòng theo Id (VW-07). Tác dụng phụ: một lần đọc.</summary>
    /// <param name="roomIds">Mã phòng.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Id → phòng.</returns>
    private async Task<Dictionary<int, Room>> RoomsAsync(IEnumerable<int> roomIds, CancellationToken ct)
    {
        var ids = roomIds.Distinct().ToList();
        return ids.Count == 0 ? [] : (await _rooms.GetAllAsync(x => ids.Contains(x.Id), ct)).ToDictionary(x => x.Id);
    }
}
