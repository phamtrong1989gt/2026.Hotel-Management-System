using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

public partial class FolioService
{
    /// <summary>Ba cột hẹp của giao dịch dùng cho tổng hợp — đọc bằng truy vấn chiếu, không nạp cả dòng (R-08-01-13).</summary>
    private sealed record TotalRow(byte Nature, byte? PaymentKind, string? BindingCode, int ServiceId, decimal Total);

    /// <summary>Cột hẹp của bảng giao dịch của MỘT bill (đủ để lọc, nhóm, xếp và cộng).</summary>
    private sealed record BillRow(int Id, int ServiceId, int? UseReservationRoomId, DateTime DateSystem, bool IsDiscountTrans, decimal Total);

    /// <summary>Cột hẹp để dựng bảng bill của đơn (VW-22).</summary>
    private sealed record BillSummaryRow(int? FolioReservationRoomId, int Page, byte Nature, byte? PaymentKind, decimal Total);

    private const string NotFoundMessage = FolioRules.MsgNotFound;

    /// <inheritdoc />
    /// <remarks>[Rule] R-08-01-1…16: đơn khách sạn khác ⇒ «Dữ liệu không tồn tại»; <c>Balance</c> = tổng <c>Total</c> mọi giao dịch cùng Folio (kể cả trang 100); sổ quỹ chung đứng đầu rồi phòng-đơn theo mã tăng dần; ba bộ đếm công tắc KHÔNG phụ thuộc ô Tìm và bộ lọc trạng thái. [Side-effect] Chỉ đọc.</remarks>
    public async Task<APIResponse<FolioOverviewDTO>> GetFolio(FolioOverviewQuery query, CancellationToken ct = default)
    {
        try
        {
            var ctx = await LoadContextAsync(query.ReservationId, ct);
            if (ctx is null)
                return APIResponseWith<FolioOverviewDTO>.WithMessage(false, NotFoundMessage);

            var (maxPage, _) = await LimitsAsync(ct);
            var bills = await _transactions.SumByBillAsync(ctx.Reservation.Id, ct);
            var cards = await BuildCardsAsync(ctx, bills, ct);

            var search = FolioRules.Clean(query.Search);
            if (search is { Length: > 50 })
                search = search[..50];
            var filtered = cards.Where(x => (query.ShowZero || x.Balance != 0) && (query.ShowNegative || x.Balance >= 0) && (query.ShowPositive || x.Balance <= 0)).ToList();
            if (query.RoomStatus is { } status)
                filtered = filtered.Where(x => x.RoomStatus == status).ToList();
            if (search is not null)
                filtered = filtered.Where(x => x.Code.Contains(search, StringComparison.OrdinalIgnoreCase) || (x.RoomCode?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? (x.FolioKey != 0 && FolioRules.UnassignedRoomText.Contains(search, StringComparison.OrdinalIgnoreCase)))).ToList();

            var pageIndex = Math.Max(query.PageIndex, 1);
            var selected = query.FolioKey ?? FolioRules.FolioToOpen(filtered);
            var folioRoomId = selected is { } key && key != 0 ? key : (int?)null;
            var infos = await _pageInfos.GetAllAsync(x => x.ReservationId == ctx.Reservation.Id, ct);

            var dto = new FolioOverviewDTO
            {
                ReservationId = ctx.Reservation.Id, BookingReference = ctx.Reservation.BookingReference, BookingName = ctx.Reservation.BookingName,
                OrdererFullName = ctx.Reservation.OrdererFullName, AutoMoveToMain = ctx.Reservation.AutoMoveToMain, TotalBalance = bills.Sum(x => x.Total),
                FolioTotal = filtered.Count, Folios = filtered.Skip((pageIndex - 1) * FolioRules.FolioPageSize).Take(FolioRules.FolioPageSize).ToList(),
                CountZero = cards.Count(x => x.Balance == 0), CountNegative = cards.Count(x => x.Balance < 0), CountPositive = cards.Count(x => x.Balance > 0),
                SelectedFolioKey = selected, MaxPage = maxPage, BillsWithInfoCount = infos.Select(x => (x.FolioReservationRoomId, x.Page)).Distinct().Count(),
            };
            if (selected is not null)
                dto.Pages = BuildPageTabs(bills, folioRoomId, maxPage, infos);

            await FillTotalsAsync(dto, ctx.Reservation.Id, ct);
            var systemDate = (await _timeSystem.GetAsync(ct))?.Date;
            dto.SystemDate = systemDate;
            if (systemDate is { } date && (AppClock.Now.Date - date.Date).Days is var late and >= 2)
                dto.DelayDays = late;   // R-08-01-16: chỉ cảnh báo khi trễ từ 2 ngày trở lên, không khoá nút nào
            return APIResponseWith<FolioOverviewDTO>.StatusOk(dto);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<FolioOverviewDTO>(ex); }
    }

    /// <summary>Thẻ Folio của đơn: sổ quỹ chung (MAIN) đứng đầu rồi mỗi phòng-đơn theo mã tăng dần (R-08-01-4); số dư = tổng <c>Total</c> mọi trang của Folio.</summary>
    private async Task<List<FolioCardDTO>> BuildCardsAsync(FolioContext ctx, IReadOnlyList<FolioBillTotal> bills, CancellationToken ct)
    {
        var roomIds = ctx.Rooms.Where(x => x.RoomId != null).Select(x => x.RoomId!.Value).Distinct().ToList();
        var codes = roomIds.Count == 0 ? [] : (await _rooms.GetAllAsync(x => roomIds.Contains(x.Id), ct)).ToDictionary(x => x.Id, x => x.Code);
        var cards = new List<FolioCardDTO>
        {
            new() { FolioKey = 0, Code = "MAIN", Balance = bills.Where(x => x.FolioReservationRoomId == null).Sum(x => x.Total), IsClosed = IsFolioClosed(ctx, null, bills) },
        };
        var due = await RoomDuesAsync(ctx.Reservation.Id, ct);
        cards.AddRange(ctx.Rooms.Select(room => new FolioCardDTO
        {
            RoomDue = due.GetValueOrDefault(room.Id),
            FolioKey = room.Id, Code = room.Id.ToString(), RoomCode = room.RoomId is { } id && codes.TryGetValue(id, out var code) ? code : null,
            RoomStatus = (byte)room.Status, Balance = bills.Where(x => x.FolioReservationRoomId == room.Id).Sum(x => x.Total), IsClosed = IsFolioClosed(ctx, room.Id, bills),
        }));
        return cards;
    }

    private static List<FolioPageTabDTO> BuildPageTabs(IReadOnlyList<FolioBillTotal> bills, int? folioRoomId, int maxPage, List<FolioPageInfo> infos)
    {
        var tabs = Enumerable.Range(1, maxPage).Select(page => new FolioPageTabDTO
        {
            Page = page, Balance = BillBalance(bills, folioRoomId, page),
            Count = bills.Where(x => x.FolioReservationRoomId == folioRoomId && x.Page == page).Sum(x => x.Count),
            HasInfo = infos.Any(x => x.FolioReservationRoomId == folioRoomId && x.Page == page),
        }).ToList();
        // Bill đã có giao dịch ở trang lớn hơn CF-08 (CF-08 vừa bị giảm sau khi đã ghi): vẫn liệt kê để không «mất» giao dịch.
        tabs.AddRange(bills.Where(x => x.FolioReservationRoomId == folioRoomId && x.Page > maxPage && x.Page != FolioRules.CancelledPage)
            .Select(x => new FolioPageTabDTO { Page = x.Page, Balance = x.Total, Count = x.Count }));
        if (bills.FirstOrDefault(x => x.FolioReservationRoomId == folioRoomId && x.Page == FolioRules.CancelledPage) is { } cancelled)
            tabs.Add(new FolioPageTabDTO { Page = FolioRules.CancelledPage, Balance = 0, Count = cancelled.Count });
        return tabs;
    }

    /// <summary>Sáu ô tổng hợp và bảng tổng theo loại dịch vụ (R-08-01-13): chiếu ba cột hẹp ở máy chủ, cộng theo mã gán và <c>Nature</c>.</summary>
    private async Task FillTotalsAsync(FolioOverviewDTO dto, int reservationId, CancellationToken ct)
    {
        var rows = await _transactions.SearchAsync(x => x.ReservationId == reservationId, null,
            x => new TotalRow(x.Nature, x.PaymentKind, x.BindingCode, x.ServiceId, x.Total), ct);
        var money = FolioRules.MoneyOf(rows.Select(x => (x.Nature, x.PaymentKind, x.Total)));   // MỘT định nghĩa tiền (A-232): «Tiền thanh toán» = Paid (gồm công nợ đối tác — GIỮ NGUYÊN)
        dto.TotalPaid = money.Paid;
        dto.PartnerDebt = Math.Abs(money.Receivable);
        dto.TotalRoom = rows.Where(x => x.Nature == 0 && x.BindingCode is not null && FolioRules.RoomBindings.Contains(x.BindingCode)).Sum(x => x.Total);
        dto.TotalCancelFee = rows.Where(x => x.Nature == 0 && x.BindingCode == FolioRules.BindingCancelFee).Sum(x => x.Total);
        dto.TotalCompensation = rows.Where(x => x.Nature == 0 && x.BindingCode == FolioRules.BindingCompensation).Sum(x => x.Total);
        dto.TotalService = rows.Where(x => x.Nature == 0 && (x.BindingCode is null || (!FolioRules.RoomBindings.Contains(x.BindingCode) && x.BindingCode != FolioRules.BindingCancelFee && x.BindingCode != FolioRules.BindingCompensation))).Sum(x => x.Total);

        var serviceIds = rows.Where(x => x.Nature == 0).Select(x => x.ServiceId).Distinct().ToList();
        var names = await ServiceTypeNamesAsync(serviceIds, ct);
        dto.ByServiceType = rows.Where(x => x.Nature == 0).GroupBy(x => names.GetValueOrDefault(x.ServiceId, (0, string.Empty)))
            .Select(g => new FolioServiceTypeTotalDTO { ServiceTypeId = g.Key.Item1, ServiceTypeName = g.Key.Item2, Count = g.Count(), Total = g.Sum(x => x.Total) })
            .OrderBy(x => x.ServiceTypeName).ToList();
    }

    /// <summary>Id → (Id loại dịch vụ, tên loại) của các dịch vụ đã dùng (dịch vụ bị xoá ⇒ không có tên).</summary>
    private async Task<Dictionary<int, (int TypeId, string TypeName)>> ServiceTypeNamesAsync(List<int> serviceIds, CancellationToken ct)
    {
        if (serviceIds.Count == 0)
            return [];
        var services = await _services.GetAllAsync(x => serviceIds.Contains(x.Id), ct);
        var typeIds = services.Select(x => x.ServiceTypeId).Distinct().ToList();
        var types = (await _serviceTypes.GetAllAsync(x => typeIds.Contains(x.Id), ct)).ToDictionary(x => x.Id, x => x.Name);
        return services.ToDictionary(x => x.Id, x => (x.ServiceTypeId, types.GetValueOrDefault(x.ServiceTypeId, string.Empty)));
    }

    /// <inheritdoc />
    /// <remarks>[Rule] R-08-01-10, 11, 14: lọc, đếm, nhóm theo loại dịch vụ và phân trang ở máy chủ (50 dòng, tối đa 100); dòng tiêu đề nhóm tính trên MỌI giao dịch khớp bộ lọc; ô «Tổng giảm giá toàn đơn» của bill đang chọn. [Side-effect] Chỉ đọc.</remarks>
    public async Task<APIResponse<FolioTransactionPageDTO>> SearchTransactions(FolioTransactionSearchCommand command, CancellationToken ct = default)
    {
        try
        {
            var ctx = await LoadContextAsync(command.ReservationId, ct);
            if (ctx is null)
                return APIResponseWith<FolioTransactionPageDTO>.WithMessage(false, NotFoundMessage);
            var folioRoomId = command.FolioKey == 0 ? (int?)null : command.FolioKey;
            if (folioRoomId is { } rid && ctx.Rooms.All(x => x.Id != rid))
                return APIResponseWith<FolioTransactionPageDTO>.WithMessage(false, NotFoundMessage);
            var page = command.Page is >= 1 and <= FolioRules.CancelledPage ? command.Page.Value : 1;
            var size = ListStandard.ClampPageSize(command.PageSize, FolioRules.DefaultPageSize, FolioRules.MaxPageSize);
            var index = Math.Max(command.PageIndex, 1);

            var all = await _transactions.SearchAsync(x => x.ReservationId == ctx.Reservation.Id && x.FolioReservationRoomId == folioRoomId && x.Page == page, null,
                x => new BillRow(x.Id, x.ServiceId, x.UseReservationRoomId, x.DateSystem, x.IsDiscountTrans, x.Total), ct);
            var matched = all.Where(x => (command.UseReservationRoomId is null || x.UseReservationRoomId == command.UseReservationRoomId)
                && (command.ServiceId is null || x.ServiceId == command.ServiceId)
                && (command.DateFrom is null || x.DateSystem.Date >= command.DateFrom.Value.Date)
                && (command.DateTo is null || x.DateSystem.Date <= command.DateTo.Value.Date)).ToList();

            var names = await ServiceTypeNamesAsync(matched.Select(x => x.ServiceId).Distinct().ToList(), ct);
            (int TypeId, string TypeName) TypeOf(BillRow r) => names.GetValueOrDefault(r.ServiceId, (0, string.Empty));
            var ordered = matched.OrderBy(x => x.DateSystem.Date).ThenBy(x => x.Id).ToList();   // R-08-01-11 (dev 2026-12-31): sổ xếp theo ngày hệ thống rồi thứ tự ghi, không theo tên loại dịch vụ
            var slice = ordered.Skip((index - 1) * size).Take(size).Select(x => x.Id).ToList();
            var rows = slice.Count == 0 ? [] : await _transactions.GetAllAsync(x => slice.Contains(x.Id), ct);
            var byId = rows.ToDictionary(x => x.Id);

            var rooms = await RoomCodesAsync(rows.Where(x => x.RoomId != null).Select(x => x.RoomId!.Value).Distinct().ToList(), ct);
            var users = await UserNamesAsync(rows.Select(x => x.CreatedUser), ct);
            var closed = await ClosedShiftIdsAsync(rows, ct);
            var today = (await _timeSystem.GetAsync(ct))?.Date;
            var dto = new FolioTransactionPageDTO
            {
                Total = matched.Count, PageIndex = index, PageSize = size,
                Rows = slice.Select(id => ToRow(byId[id], names, rooms, users, closed)).ToList(),
                Groups = matched.GroupBy(TypeOf).Select(g => new FolioServiceTypeTotalDTO { ServiceTypeId = g.Key.TypeId, ServiceTypeName = g.Key.TypeName, Count = g.Count(), Total = g.Sum(x => x.Total) })
                    .OrderBy(x => x.ServiceTypeName, StringComparer.CurrentCulture).ToList(),
                DiscountTotal = page == FolioRules.CancelledPage ? 0 : all.Where(x => x.IsDiscountTrans).Sum(x => x.Total),
            };
            // [Rule] R-08-01-18 (b): FE mở «Huỷ giao dịch» trên Folio đóng sổ khi mọi dòng chọn có cờ này; lệnh huỷ vẫn kiểm lại bằng CÙNG hàm.
            foreach (var row in dto.Rows)
                row.CanCancelWhenClosed = row.CanSelect && today is { } day && IsCancelFeeException(ctx, byId[row.Id], day);
            return APIResponseWith<FolioTransactionPageDTO>.StatusOk(dto);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<FolioTransactionPageDTO>(ex); }
    }

    private async Task<Dictionary<int, string>> RoomCodesAsync(List<int> roomIds, CancellationToken ct)
        => roomIds.Count == 0 ? [] : (await _rooms.GetAllAsync(x => roomIds.Contains(x.Id), ct)).ToDictionary(x => x.Id, x => x.Code);

    private static FolioTransactionDTO ToRow(Transaction x, Dictionary<int, (int TypeId, string TypeName)> types, Dictionary<int, string> rooms, Dictionary<int, string> users, HashSet<int> closedShifts)
    {
        var dto = new FolioTransactionDTO();
        FillRow(dto, x, types, rooms, users, closedShifts);
        return dto;
    }

    /// <summary>Id các ca ĐÃ CHỐT số đếm (Closed hoặc PendingClose) trong số ca mà các giao dịch tiền mặt tham chiếu — để đặt <c>SourceShiftClosed</c> mà không lộ số của ca.</summary>
    private async Task<HashSet<int>> ClosedShiftIdsAsync(IEnumerable<Transaction> rows, CancellationToken ct)
    {
        var ids = rows.Where(x => x.IsCash && x.ShiftId != null).Select(x => x.ShiftId!.Value).Distinct().ToList();
        if (ids.Count == 0)
            return [];
        return (await _shifts.GetAllAsync(x => ids.Contains(x.Id) && x.Status != EShiftStatus.Open, ct)).Select(x => x.Id).ToHashSet();
    }

    private static void FillRow(FolioTransactionDTO dto, Transaction x, Dictionary<int, (int TypeId, string TypeName)> types, Dictionary<int, string> rooms, Dictionary<int, string> users, HashSet<int> closedShifts)
    {
        var type = types.GetValueOrDefault(x.ServiceId, (0, string.Empty));
        dto.Id = x.Id; dto.ReservationId = x.ReservationId; dto.UseReservationRoomId = x.UseReservationRoomId; dto.FolioReservationRoomId = x.FolioReservationRoomId;
        dto.RoomId = x.RoomId; dto.RoomCode = x.RoomId is { } roomId && rooms.TryGetValue(roomId, out var code) ? code : null;
        dto.ServiceId = x.ServiceId; dto.ServiceName = x.ServiceName; dto.ServiceTypeId = type.Item1; dto.ServiceTypeName = type.Item2; dto.BindingCode = x.BindingCode;
        dto.Nature = x.Nature; dto.PaymentKind = x.PaymentKind; dto.IsCash = x.IsCash; dto.IsDiscountTrans = x.IsDiscountTrans; dto.BillType = x.BillType; dto.Page = x.Page;
        dto.Price = x.Price; dto.Quantity = x.Quantity; dto.TaxRate = x.TaxRate; dto.ServiceRate = x.ServiceRate; dto.TotalDiscount = x.TotalDiscount;
        dto.TotalFirstTax = x.TotalFirstTax; dto.TotalService = x.TotalService; dto.TotalTax = x.TotalTax; dto.Total = x.Total;
        dto.ReferentId = x.ReferentId; dto.ReferentType = x.ReferentType; dto.DateSystem = x.DateSystem; dto.ShiftId = x.ShiftId; dto.PaymentRef = x.PaymentRef;
        dto.PostMode = x.PostMode; dto.HasRealCash = x.HasRealCash; dto.Note = x.Note; dto.CreatedDate = x.CreatedDate; dto.CreatedUser = x.CreatedUser;
        dto.CreatedUserName = users.GetValueOrDefault(x.CreatedUser);
        dto.IsCancelled = x.Page == FolioRules.CancelledPage;
        dto.SourceShiftClosed = x.IsCash && x.ShiftId is { } shiftId && closedShifts.Contains(shiftId);
        dto.CanSelect = x.Page != FolioRules.CancelledPage && x.ReferentType != ReferentCreateCancel;
    }

    /// <inheritdoc />
    /// <remarks>[Rule] R-08-01-9 (VW-22): mỗi bill CÓ giao dịch một dòng; sổ quỹ chung đứng đầu rồi Folio rồi trang tăng dần; phân trang 50 (tối đa 100) kèm tổng số dòng. [Side-effect] Chỉ đọc.</remarks>
    public async Task<APIResponse<List<FolioBillDTO>>> SearchBills(FolioBillSearchCommand command, CancellationToken ct = default)
    {
        try
        {
            var ctx = await LoadContextAsync(command.ReservationId, ct);
            if (ctx is null)
                return APIResponseWith<List<FolioBillDTO>>.WithMessage(false, NotFoundMessage);
            var size = ListStandard.ClampPageSize(command.PageSize, FolioRules.DefaultPageSize, FolioRules.MaxPageSize);
            var index = Math.Max(command.PageIndex, 1);
            var allBills = await _transactions.SumByBillAsync(ctx.Reservation.Id, ct);
            var rows = await _transactions.SearchAsync(x => x.ReservationId == ctx.Reservation.Id, null, x => new BillSummaryRow(x.FolioReservationRoomId, x.Page, x.Nature, x.PaymentKind, x.Total), ct);
            var infos = await _pageInfos.GetAllAsync(x => x.ReservationId == ctx.Reservation.Id, ct);
            var bills = rows.GroupBy(x => (x.FolioReservationRoomId, x.Page))
                .OrderBy(g => g.Key.FolioReservationRoomId ?? int.MinValue).ThenBy(g => g.Key.Page)
                .Select(g =>
                {
                    var money = FolioRules.MoneyOf(g.Select(x => (x.Nature, x.PaymentKind, x.Total)));   // MỘT định nghĩa tiền của bill (A-232); «Tiền thanh toán» = Paid (gồm công nợ, như trước)
                    var cancelled = g.Key.Page == FolioRules.CancelledPage;
                    return new FolioBillDTO
                    {
                        FolioReservationRoomId = g.Key.FolioReservationRoomId, FolioName = FolioRules.FolioName(g.Key.FolioReservationRoomId, ctx.Names), Page = g.Key.Page,
                        RevenueTotal = money.Service, PaymentTotal = money.Paid,
                        Balance = cancelled ? 0 : money.Balance, RefundableMax = cancelled ? 0 : money.RefundableMax, Count = g.Count(),
                        HasInfo = infos.Any(i => i.FolioReservationRoomId == g.Key.FolioReservationRoomId && i.Page == g.Key.Page),
                        IsFolioClosed = IsFolioClosed(ctx, g.Key.FolioReservationRoomId, allBills),
                        HasDeposit = !cancelled && g.Any(x => x.Nature == 1 && x.PaymentKind == KindDeposit),
                    };
                }).ToList();
            bills = FilterBills(bills, command);
            return APIResponse<List<FolioBillDTO>>.CreatePaged(bills.Skip((index - 1) * size).Take(size).ToList(), bills.Count, size, index);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<FolioBillDTO>>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] R-08-01-20: chỉ đọc — đủ cột, dòng sản phẩm, <c>ShiftId</c>, người tạo, giao dịch đối ứng; giao dịch khách sạn khác ⇒ «Dữ liệu không tồn tại». [Side-effect] Chỉ đọc.</remarks>
    public async Task<APIResponse<FolioTransactionDetailDTO>> GetTransaction(int id, CancellationToken ct = default)
    {
        try
        {
            var tx = await _transactions.FirstOrDefaultAsync(x => x.Id == id, cancellationToken: ct);
            if (tx is null)
                return APIResponseWith<FolioTransactionDetailDTO>.WithMessage(false, NotFoundMessage);
            var types = await ServiceTypeNamesAsync([tx.ServiceId], ct);
            var rooms = await RoomCodesAsync(tx.RoomId is { } roomId ? [roomId] : [], ct);
            var users = await UserNamesAsync([tx.CreatedUser], ct);
            var dto = new FolioTransactionDetailDTO();
            FillRow(dto, tx, types, rooms, users, await ClosedShiftIdsAsync([tx], ct));
            if (tx.Nature == 0)
            {
                dto.DiscountRate = tx.DiscountRate ?? 0;
                dto.DiscountPrice = tx.DiscountPrice ?? 0;
            }

            var items = await _items.GetAllAsync(x => x.TransactionId == id, ct);
            dto.Items = items.OrderBy(x => x.Id).Select(x => new FolioItemDTO { Id = x.Id, ProductId = x.ProductId, ProductName = x.ProductName, WarehouseId = x.WarehouseId, Quantity = x.Quantity, Price = x.Price, Total = x.Total }).ToList();
            var related = await _transactions.GetAllAsync(x => x.ReferentId == id, ct);
            dto.RelatedIds = related.Select(x => x.Id).Concat(tx.ReferentId is { } referent ? [referent] : []).Distinct().Order().ToList();
            dto.ReplacedById = related.FirstOrDefault(x => x.ReferentType == ReferentReplace)?.Id;
            dto.FolioName = FolioRules.FolioName(tx.FolioReservationRoomId, tx.FolioReservationRoomId is { } folioId
                ? await PmsRoomLabels.LoadAsync(await _reservationRooms.GetAllAsync(x => x.Id == folioId, ct), _rooms, _roomTypes, ct) : null);
            await FillRemainingAsync(dto, tx, related, items, ct);
            return APIResponseWith<FolioTransactionDetailDTO>.StatusOk(dto);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<FolioTransactionDetailDTO>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] R-08-01-18, R-08-02-4, R-08-03-4: chỉ dịch vụ Sử dụng cùng khách sạn đúng loại hộp; dịch vụ mang mã gán đặc biệt / giảm giá KHÔNG hiện ở hộp thường; điều kiện mở nút tính ở máy chủ (máy chủ vẫn kiểm lại khi ghi). [Side-effect] Chỉ đọc.</remarks>
    public async Task<APIResponse<FolioPostContextDTO>> GetPostContext(FolioPostContextQuery query, CancellationToken ct = default)
    {
        try
        {
            var ctx = await LoadContextAsync(query.ReservationId, ct);
            if (ctx is null)
                return APIResponseWith<FolioPostContextDTO>.WithMessage(false, NotFoundMessage);
            var (maxPage, maxQuantity) = await LimitsAsync(ct);
            var bills = await _transactions.SumByBillAsync(ctx.Reservation.Id, ct);
            var systemDate = (await _timeSystem.GetAsync(ct))?.Date;
            var dto = new FolioPostContextDTO
            {
                SystemDate = systemDate, MaxPage = maxPage, MaxQuantity = maxQuantity, Rooms = await BuildCardsAsync(ctx, bills, ct),
                Bills = bills.Select(x => new FolioBillDTO { FolioReservationRoomId = x.FolioReservationRoomId, FolioName = FolioRules.FolioName(x.FolioReservationRoomId, ctx.Names), Page = x.Page, Balance = BillBalance(bills, x.FolioReservationRoomId, x.Page), RefundableMax = BillMoney(bills, x.FolioReservationRoomId, x.Page).RefundableMax, Count = x.Count }).ToList(),
            };

            var hasOpenRoom = ctx.Rooms.Any(x => FolioRules.IsOpenGroup(x.Status));
            var allServices = await _services.GetAllAsync(x => x.Status, ct);
            var typeIds = allServices.Select(x => x.ServiceTypeId).Distinct().ToList();
            var types = (await _serviceTypes.GetAllAsync(x => typeIds.Contains(x.Id) && x.Status, ct)).ToDictionary(x => x.Id);
            var serviceIds = allServices.Select(x => x.Id).ToList();
            var bindingCodes = (await _bindings.GetByServiceIdsAsync(serviceIds, ct)).ToDictionary(x => x.ServiceId, x => x.BindingCode);
            var kind = query.Kind?.Trim().ToLowerInvariant();
            IEnumerable<Service> picked;
            switch (kind)
            {
                case "compensation":
                    var compensation = bindingCodes.FirstOrDefault(x => x.Value == FolioRules.BindingCompensation);
                    dto.CompensationServiceId = compensation.Key == 0 ? null : compensation.Key;
                    picked = allServices.Where(x => x.Id == compensation.Key);
                    var hotel = await _hotels.FirstOrDefaultAsync(x => x.Id == ctx.Reservation.HotelId, cancellationToken: ct);
                    dto.CanOpen = hasOpenRoom && dto.CompensationServiceId is not null && hotel?.CompensationRequiresComplaint != true;
                    dto.BlockedReason = hotel?.CompensationRequiresComplaint == true ? "Khách sạn bật CF-29: đền bù chỉ ghi qua khiếu nại"
                        : dto.CompensationServiceId is null ? "Khách sạn chưa cấu hình dịch vụ đền bù" : hasOpenRoom ? null : "Đơn không còn phòng Booked hoặc In-house";
                    break;
                case "discount":
                    var today = systemDate is { } d ? DateOnly.FromDateTime(d) : DateOnly.FromDateTime(AppClock.Now);
                    picked = allServices.Where(x => x.IsDiscountTrans && types.TryGetValue(x.ServiceTypeId, out var t) && t.Nature == EServiceTypeNature.Revenue && (x.ValidFrom is null || today >= x.ValidFrom) && (x.ValidTo is null || today <= x.ValidTo)).OrderBy(x => x.Name);
                    dto.CanOpen = hasOpenRoom && picked.Any();
                    dto.BlockedReason = !picked.Any() ? "Khách sạn chưa cấu hình dịch vụ giảm giá" : hasOpenRoom ? null : "Đơn không còn phòng Booked hoặc In-house";
                    break;
                case "payment":
                    var paymentKind = query.PaymentKind ?? 0;
                    picked = allServices.Where(x => types.TryGetValue(x.ServiceTypeId, out var t) && IsPaymentTypeOf(t, paymentKind)).OrderBy(x => x.Name);   // R-08-03-4 — CÙNG luật với K15 và «Phương thức cọc» của form Tạo đơn
                    var partner = await _partners.FirstOrDefaultAsync(x => x.Id == ctx.Reservation.PartnerId, cancellationToken: ct);
                    dto.HasNonDefaultPartner = partner is { IsDefault: false };
                    dto.CanOpen = hasOpenRoom && picked.Any() && (paymentKind != KindReceivable || dto.HasNonDefaultPartner);
                    dto.BlockedReason = !picked.Any() ? FolioRules.MsgNoPaymentService(paymentKind) : paymentKind == KindReceivable && !dto.HasNonDefaultPartner ? FolioRules.MsgPartnerDefault : hasOpenRoom ? null : "Đơn không còn phòng Booked hoặc In-house";
                    break;
                default:
                    picked = allServices.Where(x => !x.IsDiscountTrans && types.TryGetValue(x.ServiceTypeId, out var t) && t.Nature == EServiceTypeNature.Revenue
                        && FolioRules.RouteMessage(bindingCodes.GetValueOrDefault(x.Id), false) is null).OrderBy(x => x.Name);
                    // dev «2b» 2026-12-10: dịch vụ doanh thu ghi ở chỗ khác vẫn HIỆN (mờ) kèm nơi ghi được — chỉ hiển thị, lệnh ghi dịch vụ vẫn từ chối (R-08-02-5).
                    foreach (var service in allServices.OrderBy(x => x.Name))
                    {
                        if (!types.TryGetValue(service.ServiceTypeId, out var type) || type.Nature != EServiceTypeNature.Revenue)
                            continue;
                        var binding = bindingCodes.GetValueOrDefault(service.Id);
                        if (FolioRules.RouteOf(binding, service.IsDiscountTrans) is { } route)
                            dto.ElsewhereServices.Add(new FolioElsewhereServiceDTO { Id = service.Id, Name = service.Name, ServiceTypeId = service.ServiceTypeId, ServiceTypeName = type.Name, Route = route, BindingCode = binding });
                    }
                    dto.CanOpen = hasOpenRoom && picked.Any();
                    dto.BlockedReason = hasOpenRoom ? null : "Đơn không còn phòng Booked hoặc In-house";
                    break;
            }

            var pickedList = picked.ToList();
            var productLinks = await _productsServices.GetAllAsync(x => pickedList.Select(s => s.Id).Contains(x.ServiceId), ct);
            var productIds = productLinks.Select(x => x.ProductId).Distinct().ToList();
            var products = productIds.Count == 0 ? [] : (await _products.GetAllAsync(x => productIds.Contains(x.Id) && x.Status, ct)).ToDictionary(x => x.Id);
            var itemServices = pickedList.Where(x => x.BillType == EBillType.BillItems).ToList();
            var (saleWarehouses, saleStock) = await SaleStockAsync(itemServices, itemServices.Count > 0 && products.Values.Any(x => x.UseWarehouse), systemDate, ct);
            decimal? StockOf(int serviceId, Product product)
                => product.UseWarehouse && saleWarehouses.GetValueOrDefault(serviceId) is { } warehouse ? saleStock.GetValueOrDefault((warehouse, product.Id)) : null;
            var unitIds = products.Values.Select(x => x.UnitId).Where(x => x > 0).Distinct().ToList();
            var units = _units is null || unitIds.Count == 0 ? [] : (await _units.GetAllAsync(x => unitIds.Contains(x.Id), ct)).ToDictionary(x => x.Id, x => x.Name);
            dto.Services = pickedList.Select(x => new FolioServiceOptionDTO
            {
                Id = x.Id, Code = x.Code, Name = x.Name, ServiceTypeId = x.ServiceTypeId, ServiceTypeName = types.TryGetValue(x.ServiceTypeId, out var t) ? t.Name : string.Empty,
                Price = x.Price, TaxRate = x.TaxRate, ServiceCharge = x.ServiceCharge, IsNET = x.IsNET, BillType = (byte)x.BillType, IsAllowEditPrice = x.IsAllowEditPrice,
                RequireRoom = t?.RequireRoom ?? false, IsCash = x.IsCash, RequirePaymentRef = x.RequirePaymentRef, ValidFrom = x.ValidFrom, ValidTo = x.ValidTo,
                Products = productLinks.Where(l => l.ServiceId == x.Id && products.ContainsKey(l.ProductId)).Select(l => new FolioProductOptionDTO { ProductId = l.ProductId, Name = products[l.ProductId].Name, Price = products[l.ProductId].Price, UnitName = units.GetValueOrDefault(products[l.ProductId].UnitId), Stock = StockOf(x.Id, products[l.ProductId]) }).OrderBy(p => p.Name).ToList(),
            }).ToList();
            return APIResponseWith<FolioPostContextDTO>.StatusOk(dto);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<FolioPostContextDTO>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] R-08-01-21, 25: chưa có dòng ⇒ trống, KHÔNG tạo; <c>Version</c> = <c>UpdatedDate ?? CreatedDate</c>. Bill của Folio đã đóng sổ ⇒ chỉ xem. [Side-effect] Chỉ đọc.</remarks>
    public async Task<APIResponse<FolioPageInfoDTO>> GetPageInfo(FolioPageInfoQuery query, CancellationToken ct = default)
    {
        try
        {
            var ctx = await LoadContextAsync(query.ReservationId, ct);
            if (ctx is null)
                return APIResponseWith<FolioPageInfoDTO>.WithMessage(false, NotFoundMessage);
            var folioRoomId = query.FolioKey == 0 ? (int?)null : query.FolioKey;
            if (folioRoomId is { } rid && ctx.Rooms.All(x => x.Id != rid))
                return APIResponseWith<FolioPageInfoDTO>.WithMessage(false, NotFoundMessage);
            var bills = await _transactions.SumByBillAsync(ctx.Reservation.Id, ct);
            var row = await _pageInfos.FirstOrDefaultAsync(x => x.ReservationId == ctx.Reservation.Id && x.FolioReservationRoomId == folioRoomId && x.Page == query.Page, cancellationToken: ct);
            var dto = ToPageInfoDto(row, ctx.Reservation.Id, folioRoomId, query.Page);
            dto.IsReadOnly = IsFolioClosed(ctx, folioRoomId, bills);
            return APIResponseWith<FolioPageInfoDTO>.StatusOk(dto);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<FolioPageInfoDTO>(ex); }
    }

    /// <summary>Lọc bill theo dấu số dư và Folio chưa đóng sổ (VW-22, R-08-09-25): hai bộ lọc kết hợp bằng «và»; bill ở trang 100 (số dư 0, không có dòng ở VW-22) bị loại khi có bộ lọc dấu.</summary>
    private static List<FolioBillDTO> FilterBills(List<FolioBillDTO> bills, FolioBillSearchCommand command)
    {
        var result = command.OnlyOpenFolios ? bills.Where(x => !x.IsFolioClosed).ToList() : bills;
        return command.BalanceSign?.Trim().ToLowerInvariant() switch
        {
            "nonzero" => result.Where(x => x.Page != FolioRules.CancelledPage && x.Balance != 0).ToList(),
            "positive" => result.Where(x => x.Balance > 0).ToList(),
            "negative" => result.Where(x => x.Balance < 0).ToList(),
            _ => result,
        };
    }

    /// <summary>Số lượng CÒN LẠI (A-111 mục 6a) cho hộp chi tiết / điều chỉnh. Chỉ đọc, không khoá.</summary>
    private async Task FillRemainingAsync(FolioTransactionDetailDTO dto, Transaction tx, List<Transaction> related, List<TransactionItem> items, CancellationToken ct)
    {
        var adjustments = related.Where(x => x.ReferentType == ReferentEdit && x.Page != FolioRules.CancelledPage).ToList();
        if (tx.Nature == 0 && tx.ReferentType != ReferentEdit && tx.ReferentType != ReferentCreateCancel && tx.Page != FolioRules.CancelledPage)
        {
            var remain = RemainOf(tx, adjustments);
            dto.RemainingQuantity = remain.Quantity;
            dto.RemainingTotal = remain.Total;
            if (tx.BillType == (byte)EBillType.BillItems)
            {
                var adjustmentIds = adjustments.Select(x => x.Id).ToList();
                var adjustmentItems = adjustmentIds.Count == 0 ? [] : await _items.GetAllAsync(x => adjustmentIds.Contains(x.TransactionId), ct);
                var left = items.GroupBy(x => x.ProductId).ToDictionary(g => g.Key, g => g.Sum(x => x.Quantity) + adjustmentItems.Where(a => a.ProductId == g.Key).Sum(a => a.Quantity));
                foreach (var item in dto.Items)
                    item.RemainingQuantity = left.GetValueOrDefault(item.ProductId);
            }
        }
    }
}
