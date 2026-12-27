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
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>
/// Dịch vụ FOLIO / sổ giao dịch của đơn (<see cref="Transaction"/>; MOD-08 · F-08-01, 02, 03, 04, 10; module #31, ĐỢT 1 — A-110) — THEO KHÁCH SẠN (H1, A-83 / A-84): repository có phạm vi nên bản ghi khách sạn khác không thấy (đọc theo điều kiện) hoặc bị từ chối (theo Id). Chia theo tệp:
/// <c>.Execute</c> (khung TX-05 / TX-07: RequestId → ngày → khoá) · <c>.Read</c> (đọc) · <c>.PageInfo</c> (F-08-01 thông tin khách) · <c>.Post</c> (K13 dịch vụ) · <c>.Special</c> (đền bù, giảm giá) · <c>.Payment</c> (K15) · <c>.Adjust</c> (điều chỉnh một phần) · <c>.Cancel</c> (K16) · <c>.Setting</c> (F-08-10) · <c>.Helpers</c>.
/// ĐỢT 3 (A-136): <c>.Batch</c> (khung lô partial-commit DC-13) · <c>.RoomCharge</c> (F-08-06 K14) · <c>.ServiceByRoom</c> (M7, K13) · <c>.AdjustAfter</c> (F-08-08 K19).
/// Sổ cái CHỈ GHI THÊM: không sửa / xoá giao dịch; huỷ đổi đúng ba cột của gốc. Dịch vụ KHÔNG tiêm <c>IPmsDbContext</c> / <c>Database()</c> (A-84 mục 5). KHÔNG phát EV-05 / EV-06 / EV-26 (A-110 mục 4); KHÔNG trừ kho (A-110 mục 3).
/// </summary>
public partial class FolioService : IFolioService
{
    private readonly ILogger _logger;
    private readonly ITransactionRepository _transactions;
    private readonly ITransactionItemRepository _items;
    private readonly IFolioPageInfoRepository _pageInfos;
    private readonly IFolioSettingRepository _settings;
    private readonly IFolioRowLock _rowLock;
    private readonly IReservationRepository _reservations;
    private readonly IReservationRoomRepository _reservationRooms;
    private readonly IRoomRepository _rooms;
    private readonly IRoomTypeRepository? _roomTypes;
    private readonly IServiceRepository _services;
    private readonly IServiceTypeRepository _serviceTypes;
    private readonly IHotelServiceBindingRepository _bindings;
    private readonly IProductRepository _products;
    private readonly IProductsServiceRepository _productsServices;
    private readonly IWarehouseRepository _warehouses;
    private readonly IPartnerRepository _partners;
    private readonly IShiftRepository _shifts;
    private readonly IHotelRepository _hotels;
    private readonly IHotelContext _hotelContext;
    private readonly ITimeSystemView _timeSystem;
    private readonly ILogService _logService;
    private readonly IResponseService _response;
    private readonly ICurrentUserService _currentUser;
    private readonly ITransactionExecutor _transaction;
    private readonly IUserMappingService _userMapping;
    private readonly IFolioBalanceView _balanceView;
    private readonly IFolioCheckoutGate _checkoutGate;
    private readonly CommandRequestGuard _guard;
    private readonly IUnitRepository? _units;

    /// <summary>Khởi tạo dịch vụ; <c>CommandRequestGuard</c> dựng từ repository <c>CommandRequest</c> + bộ thực thi giao dịch (lớp dùng chung, không đăng ký DI).</summary>
    /// <param name="logger">Nhật ký kỹ thuật.</param>
    /// <param name="transactions">Repository giao dịch (đã có do #26; thêm hàm tổng theo bill + khoá hàng).</param>
    /// <param name="items">Repository dòng sản phẩm của giao dịch.</param>
    /// <param name="pageInfos">Repository thông tin khách của bill.</param>
    /// <param name="settings">Repository cấu hình Folio.</param>
    /// <param name="rowLock">Khoá hàng TX-05 / TX-07 (cùng thể hiện <c>TransactionRepository</c>).</param>
    /// <param name="reservations">Repository đơn (chỉ đọc).</param>
    /// <param name="reservationRooms">Repository phòng-đơn (chỉ đọc).</param>
    /// <param name="rooms">Repository phòng (mã phòng, chỉ đọc).</param>
    /// <param name="services">Repository dịch vụ (chỉ đọc).</param>
    /// <param name="serviceTypes">Repository loại dịch vụ (chỉ đọc).</param>
    /// <param name="bindings">Repository gán dịch vụ cấu hình (chỉ đọc).</param>
    /// <param name="products">Repository sản phẩm (chỉ đọc).</param>
    /// <param name="productsServices">Repository liên kết dịch vụ - sản phẩm (chỉ đọc).</param>
    /// <param name="warehouses">Repository kho (kho chính, chỉ đọc).</param>
    /// <param name="partners">Repository đối tác (công nợ, chỉ đọc).</param>
    /// <param name="shifts">Repository ca (ca MỞ của người ghi, chỉ đọc).</param>
    /// <param name="hotels">Repository khách sạn (CF-29, CF-31).</param>
    /// <param name="commandRequests">Repository chống gửi trùng.</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn.</param>
    /// <param name="timeSystem">VW-01: ngày hệ thống (đọc, không khoá).</param>
    /// <param name="logService">Nhật ký đổi giá trị của lõi.</param>
    /// <param name="response">Dịch vụ phản hồi phân trang.</param>
    /// <param name="currentUser">Người dùng hiện tại.</param>
    /// <param name="transaction">Bộ thực thi giao dịch.</param>
    /// <param name="userMapping">Dịch vụ ánh xạ người dùng.</param>
    /// <param name="balanceView">VW-06 / VW-22 (số dư, bill, đơn hoàn tất) — chỉ đọc; dùng cho khối «Điều kiện trả phòng» (M24).</param>
    /// <param name="checkoutGate">Kiểm GATE-03 / GATE-04 của MOD-08 — chỉ đọc; dùng cho khối «Điều kiện trả phòng» (M24).</param>
    /// <param name="stockSink">Điểm nối ghi kho tự động K59 (MOD-12, tuỳ chọn — A-118); không đổi logic tiền / khoá / ca.</param>
    /// <param name="allocationCheck">Kiểm R-08-11-39 của Thu công nợ đối tác (#32, tuỳ chọn): Receivable đang được phân bổ bởi phiếu thu chưa đảo thì KHÔNG huỷ được.</param>
    /// <param name="batches">ĐỢT 3 (tuỳ chọn): repository lô dùng chung <c>BatchOperation</c> (DC-13) cho F-08-06 / M7; null ⇒ hai lệnh lô từ chối «chưa cấu hình».</param>
    /// <param name="batchItems">ĐỢT 3 (tuỳ chọn): repository dòng lô <c>BatchOperationItem</c>.</param>
    /// <param name="hourPrices">ĐỢT 3 (tuỳ chọn): VW-08 phần giá giờ của MOD-04 (F-04-02) cho biến thể ROOM_HOUR.</param>
    /// <param name="earlyLatePrices">ĐỢT 3 (tuỳ chọn): VW-08 phần phụ phí của MOD-04 (F-04-03) cho EAL_IN / EAL_OUT.</param>
    /// <param name="roomPrices">ĐỢT 3 (tuỳ chọn): giá đêm đã chốt <c>ReservationRoomPrice</c> (VW-03 của MOD-06, chỉ đọc) cho ROOM_DAY.</param>
    /// <param name="floors">ĐỢT 3 (tuỳ chọn): tầng (lọc Tầng của xem trước tiền phòng, chỉ đọc).</param>
    /// <param name="invoiceLockGate">GATE-07 / GATE-09 phần hoá đơn MOD-09 (tuỳ chọn — F-09-06 R-09-06-44, 45; #35): null ⇒ không kiểm (rig test cũ).</param>
    /// <param name="units">Repository đơn vị tính (tên đơn vị ở bảng sản phẩm của hộp «Thêm dịch vụ», chỉ đọc); null ⇒ không điền (rig test cũ).</param>
    /// <param name="partnerDebtCheck">Kiểm R-08-11-54 / R-08-04-46 (Folio #86, tuỳ chọn): huỷ Receivable làm công nợ đối tác sau huỷ nhỏ hơn 0 thì chặn cả lệnh; null ⇒ bỏ qua (rig test cũ).</param>
    public FolioService(
        ILogger<FolioService> logger,
        ITransactionRepository transactions,
        ITransactionItemRepository items,
        IFolioPageInfoRepository pageInfos,
        IFolioSettingRepository settings,
        IFolioRowLock rowLock,
        IReservationRepository reservations,
        IReservationRoomRepository reservationRooms,
        IRoomRepository rooms,
        IServiceRepository services,
        IServiceTypeRepository serviceTypes,
        IHotelServiceBindingRepository bindings,
        IProductRepository products,
        IProductsServiceRepository productsServices,
        IWarehouseRepository warehouses,
        IPartnerRepository partners,
        IShiftRepository shifts,
        IHotelRepository hotels,
        ICommandRequestRepository commandRequests,
        IHotelContext hotelContext,
        ITimeSystemView timeSystem,
        ILogService logService,
        IResponseService response,
        ICurrentUserService currentUser,
        ITransactionExecutor transaction,
        IUserMappingService userMapping,
        IFolioBalanceView balanceView,
        IFolioCheckoutGate checkoutGate,
        IFolioStockSink? stockSink = null,
        IPartnerReceiptAllocationCheck? allocationCheck = null,
        IBatchOperationRepository? batches = null,
        IBatchOperationItemRepository? batchItems = null,
        IHourPriceLookup? hourPrices = null,
        IEarlyLatePriceLookup? earlyLatePrices = null,
        IReservationRoomPriceRepository? roomPrices = null,
        IFloorRepository? floors = null,
        IFolioInvoiceLockGate? invoiceLockGate = null,
        IStockMovementRepository? stockMovements = null,
        IUnitRepository? units = null,
        IPartnerDebtCancelCheck? partnerDebtCheck = null,
        IRoomTypeRepository? roomTypes = null)
    {
        _roomTypes = roomTypes;
        _stockMovements = stockMovements;
        _units = units;
        _logger = logger;
        _transactions = transactions;
        _items = items;
        _pageInfos = pageInfos;
        _settings = settings;
        _rowLock = rowLock;
        _reservations = reservations;
        _reservationRooms = reservationRooms;
        _rooms = rooms;
        _services = services;
        _serviceTypes = serviceTypes;
        _bindings = bindings;
        _products = products;
        _productsServices = productsServices;
        _warehouses = warehouses;
        _partners = partners;
        _shifts = shifts;
        _hotels = hotels;
        _hotelContext = hotelContext;
        _timeSystem = timeSystem;
        _logService = logService;
        _response = response;
        _currentUser = currentUser;
        _transaction = transaction;
        _userMapping = userMapping;
        _balanceView = balanceView;
        _checkoutGate = checkoutGate;
        _stockSink = stockSink;
        _allocationCheck = allocationCheck;
        _partnerDebtCheck = partnerDebtCheck;
        _batches = batches;
        _batchItems = batchItems;
        _hourPrices = hourPrices;
        _earlyLatePrices = earlyLatePrices;
        _roomPrices = roomPrices;
        _floors = floors;
        _invoiceLockGate = invoiceLockGate;
        _guard = new CommandRequestGuard(commandRequests, transaction, logger);
    }

    // ── ĐỢT 3 (A-136): phụ thuộc TUỲ CHỌN — tham số mới của hàm dựng không đổi nơi gọi cũ (prep-prompt-dot3 mục 6). DI của AddPmsModule đã đăng ký cả sáu (test FolioDot3RegistrationTests). ──
    private readonly IBatchOperationRepository? _batches;
    private readonly IBatchOperationItemRepository? _batchItems;
    private readonly IHourPriceLookup? _hourPrices;
    private readonly IEarlyLatePriceLookup? _earlyLatePrices;
    private readonly IReservationRoomPriceRepository? _roomPrices;
    private readonly IFloorRepository? _floors;

    /// <summary>Sổ kho của MOD-12 — CHỈ ĐỌC để hiện số tồn ở hộp Thêm dịch vụ; null ⇒ không hiện tồn.</summary>
    private readonly IStockMovementRepository? _stockMovements;

    /// <summary>Điểm nối HẸP ghi kho tự động K59 của MOD-12 (#38, A-118): null ⇒ không ghi kho (rig test / khi module kho chưa đăng ký). Gọi MỘT chỗ — <c>InsertAsync</c> (FolioService.Helpers.cs).</summary>
    private readonly IFolioStockSink? _stockSink;

    /// <summary>Kiểm R-08-11-39 (#32, A-115): Receivable đã có phân bổ của phiếu thu CHƯA đảo ⇒ chặn huỷ (<c>RECEIVABLE_ALLOCATED</c>). null ⇒ bỏ qua (rig test cũ của Folio).</summary>
    private readonly IPartnerReceiptAllocationCheck? _allocationCheck;
    /// <summary>Kiểm R-08-11-54 / R-08-04-46 (Folio #86, dev 2026-12-23): huỷ Receivable mà công nợ đối tác SAU huỷ nhỏ hơn 0 (cộng gộp theo đối tác trong lệnh; đúng 0 được) ⇒ chặn cả lệnh (<c>DEBT_NEGATIVE_AFTER_CANCEL</c>). null ⇒ bỏ qua (rig test cũ của Folio); đọc dưới khoá giao dịch gốc, cạnh <see cref="_allocationCheck"/>.</summary>
    private readonly IPartnerDebtCancelCheck? _partnerDebtCheck;

    /// <summary>Đơn đã nạp kèm mọi phòng-đơn (mọi trạng thái) — nền của danh sách Folio và điều kiện đóng sổ (R-08-01-4, R-08-01-38).</summary>
    private sealed record FolioContext(Reservation Reservation, List<ReservationRoom> Rooms, PmsRoomLabels Names);

    /// <summary>Từ chối KHÔNG lưu theo <c>RequestId</c>: <c>Success = false</c> + <c>Data.ResultCode</c> = mã.</summary>
    private static APIResponse<TResult> Reject<TResult>(string code, string message) where TResult : class, ICommandRequestResult, new()
    {
        var response = APIResponseWith<TResult>.WithMessage(false, message);
        response.Data = new TResult { ResultCode = code };
        return response;
    }

    /// <summary>Từ chối theo ô (thông điệp dưới ô nhập) — không lưu theo <c>RequestId</c>.</summary>
    private static APIResponse<TResult> RejectField<TResult>(string field, string message) where TResult : class, ICommandRequestResult, new()
        => APIResponseWith<TResult>.WithMessage(false, message, field);

    private async Task<TimeSpan> LockTimeoutAsync(CancellationToken ct)
    {
        var hotelId = await _hotelContext.RequireHotelIdAsync(ct);
        var hotel = await _hotels.FirstOrDefaultAsync(x => x.Id == hotelId, cancellationToken: ct);
        return TimeSpan.FromSeconds((hotel?.GateRunTimeoutSeconds ?? HotelDefaults.GateRunTimeoutSeconds) + FolioRules.LockGraceSeconds);
    }

    private async Task<FolioSetting?> GetSettingRowAsync(bool tracked, CancellationToken ct)
        => await _settings.FirstOrDefaultAsync(x => x.Id > 0, asNoTracking: !tracked, cancellationToken: ct);

    private async Task<(int MaxPage, decimal MaxQuantity)> LimitsAsync(CancellationToken ct)
    {
        var row = await GetSettingRowAsync(false, ct);
        return (row?.MaxPage ?? FolioSetting.DefaultMaxPage, row?.MaxQuantity ?? FolioSetting.DefaultMaxQuantity);
    }

    /// <summary>Nạp đơn + phòng-đơn của đơn; null khi đơn không thuộc khách sạn (đọc theo điều kiện ⇒ «không thấy» — R-08-01-1).</summary>
    private async Task<FolioContext?> LoadContextAsync(int reservationId, CancellationToken ct)
    {
        var reservation = await _reservations.FirstOrDefaultAsync(x => x.Id == reservationId, cancellationToken: ct);
        if (reservation is null)
            return null;
        var rooms = await _reservationRooms.GetAllAsync(x => x.ReservationId == reservationId, ct);
        return new FolioContext(reservation, rooms.OrderBy(x => x.Id).ToList(), await PmsRoomLabels.LoadAsync(rooms, _rooms, _roomTypes, ct));
    }

    /// <summary>Số dư của một bill (tổng <c>Total</c> có dấu cùng Folio và trang; trang 100 tự bằng 0) — R-08-01-7.</summary>
    private static decimal BillBalance(IReadOnlyList<FolioBillTotal> bills, int? folioRoomId, int page)
        => BillMoney(bills, folioRoomId, page).Balance;

    /// <summary>Tiền của một bill (A-232): cùng định nghĩa <see cref="FolioRules.MoneyOf"/> với mọi chỗ khác; bill chưa có giao dịch và trang 100 (cặp huỷ tự triệt tiêu) ⇒ <see cref="FolioMoney.Zero"/>.</summary>
    private static FolioMoney BillMoney(IReadOnlyList<FolioBillTotal> bills, int? folioRoomId, int page)
        => page == FolioRules.CancelledPage ? FolioMoney.Zero : bills.Where(x => x.FolioReservationRoomId == folioRoomId && x.Page == page).Aggregate(FolioMoney.Zero, (sum, bill) => sum + bill.Money);

    /// <summary>Folio ĐÓNG SỔ (R-08-01-38): Folio của phòng-đơn khi phòng-đơn thuộc nhóm Cuối; sổ quỹ chung khi đơn thoả DC-16 (mọi phòng-đơn nhóm Cuối, tổng đơn và mọi bill bằng 0).</summary>
    private static bool IsFolioClosed(FolioContext ctx, int? folioRoomId, IReadOnlyList<FolioBillTotal> bills)
    {
        if (folioRoomId is { } roomId)
            return ctx.Rooms.FirstOrDefault(x => x.Id == roomId) is { } room && !FolioRules.IsOpenGroup(room.Status);
        return FolioRules.IsOrderCompleted(ctx.Rooms.Select(x => x.Status).ToList(), bills);   // DC-16 — MỘT hàm duy nhất (R-08-09-17)
    }

    /// <summary>Kiểm Folio chịu ghi và trang đích của lệnh GHI (R-08-02-8, R-08-02-9, R-08-03-8, R-08-03-9): trả (mã, thông điệp) khi bị chặn, null khi hợp lệ.</summary>
    private (string Code, string Message)? CheckTarget(FolioContext ctx, int? folioRoomId, int page, int maxPage)
    {
        if (page < 1 || page > maxPage || page == FolioRules.CancelledPage)
            return ("PAGE_INVALID", FolioRules.MsgPageInvalid);
        if (folioRoomId is { } roomId)
        {
            var room = ctx.Rooms.FirstOrDefault(x => x.Id == roomId);
            if (room is null)
                return (FolioRules.CodeHotelMismatch, FolioRules.MsgNotFound);
            return FolioRules.IsOpenGroup(room.Status) ? null : (FolioRules.CodeRoomState, $"Thêm thất bại, trạng thái phòng {FolioRules.RoomStateLabel(room.Status)} không thể thêm");
        }

        return ctx.Rooms.Any(x => FolioRules.IsOpenGroup(x.Status)) ? null : (FolioRules.CodeFolioClosed, FolioRules.MsgFolioClosed(null));
    }

    /// <summary>Kiểm phòng-đơn phát sinh thuộc đơn và ở nhóm Giữ chỗ / Đang ở (R-08-02-8); <paramref name="anyStatus"/> true cho đền bù (phòng liên quan là phòng-đơn BẤT KỲ của đơn — R-08-02-37).</summary>
    private static (string Code, string Message)? CheckUseRoom(FolioContext ctx, int? useRoomId, bool anyStatus)
    {
        if (useRoomId is not { } id)
            return null;
        var room = ctx.Rooms.FirstOrDefault(x => x.Id == id);
        if (room is null)
            return (FolioRules.CodeHotelMismatch, FolioRules.MsgNotFound);
        if (!anyStatus && !FolioRules.IsOpenGroup(room.Status))
            return (FolioRules.CodeRoomState, $"Thêm thất bại, trạng thái phòng {FolioRules.RoomStateLabel(room.Status)} không thể thêm");
        return null;
    }

    /// <summary>Mã gán (<c>EBindingCode</c>) của dịch vụ tại thời điểm ghi; trống nếu dịch vụ không được gán (R-08-02-23).</summary>
    private async Task<string?> BindingCodeOfAsync(int serviceId, CancellationToken ct)
        => (await _bindings.GetByServiceIdsAsync([serviceId], ct)).FirstOrDefault()?.BindingCode;

    /// <summary>Kho của dòng bán (R-08-02-25): kho của dịch vụ, trống ⇒ kho có mã <c>KHO_CHINH</c>, khách sạn không có ⇒ trống.</summary>
    private async Task<int?> SaleWarehouseAsync(Service service, CancellationToken ct)
        => service.WarehouseId ?? (await _warehouses.FirstOrDefaultAsync(x => x.Code == FolioRules.MainWarehouseCode, cancellationToken: ct))?.Id;

    /// <summary>
    /// Ca gắn cho giao dịch Payment hoặc đảo dấu (R-08-03-10, R-08-04-21): <paramref name="required"/> true (giao dịch tiền mặt) ⇒ người ghi PHẢI có ca MỞ của CHÍNH mình (thiếu ⇒ <c>CA_CHUA_MO</c>, chờ duyệt đóng ⇒ <c>CA_CHO_DUYET</c>);
    /// false ⇒ gắn ca mở nếu có, không bắt buộc. Lấy khoá CHIA SẺ hàng ca rồi đọc lại DƯỚI khoá (Đóng ca lấy độc quyền nên chờ giao dịch tiền đang chạy — R-10-02-32). Trả (ShiftId, lỗi, ERR-STATE).
    /// </summary>
    private async Task<(int? ShiftId, (string Code, string Message)? Error, bool StateChanged)> ResolveShiftAsync(bool required, TimeSpan timeout, CancellationToken ct)
    {
        var me = _currentUser.UserId;
        var mine = await _shifts.FirstOrDefaultAsync(x => x.UserId == me && x.Status != EShiftStatus.Closed, cancellationToken: ct);
        if (mine is null)
            return required ? (null, (FolioRules.CodeNoOpenShift, FolioRules.MsgNoOpenShift), false) : (null, null, false);

        if (!await _rowLock.LockShiftSharedAsync(mine.Id, timeout, ct))
            return required ? (null, null, true) : (null, null, false);
        var locked = await _shifts.FirstOrDefaultAsync(x => x.Id == mine.Id, cancellationToken: ct);
        if (locked is null || locked.Status == EShiftStatus.Closed)
            return required ? (null, null, true) : (null, null, false);   // ca đã đóng giữa lúc kiểm và lúc ghi ⇒ ERR-STATE (R-08-03-23)
        if (locked.Status == EShiftStatus.PendingClose)
            return required ? (null, (FolioRules.CodeShiftPending, FolioRules.MsgShiftPending), false) : (null, null, false);
        return (locked.Id, null, false);
    }

    private async Task LogAsync(string objectName, int objectId, string action, IEnumerable<string> detailLines)
    {
        var id = objectId.ToString();
        var lines = new List<LogLine> { new(objectName, id, action) };
        lines.AddRange(detailLines.Select(x => new LogLine(objectName, id, x)));
        await _logService.AddLogsAsync(lines);
    }

    private async Task<Dictionary<int, string>> UserNamesAsync(IEnumerable<int> userIds, CancellationToken ct)
    {
        var refs = userIds.Distinct().Select(id => new FolioUserRef { UserId = id }).ToList();
        if (refs.Count == 0)
            return [];
        await _userMapping.MapUserObjectsAsync<FolioUserRef, MinApplicationUserDTO>(refs);
        ct.ThrowIfCancellationRequested();
        return refs.ToDictionary(x => x.UserId, x => x.UserObject?.DisplayName is { Length: > 0 } name ? name : x.UserId.ToString());
    }
}
