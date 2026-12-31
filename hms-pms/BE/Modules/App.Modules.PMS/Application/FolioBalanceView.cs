using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Cài đặt VW-06 / VW-22 (<see cref="IFolioBalanceView"/>; F-08-09) trên repository CÓ PHẠM VI khách sạn (H1): chỉ đọc, KHÔNG khoá, KHÔNG nhật ký. Mọi số dư tính ra từ <c>Transaction</c> bằng truy vấn chiếu cột hẹp — KHÔNG đọc cột lưu nào (R-08-09-4).
/// </summary>
public sealed class FolioBalanceView : IFolioBalanceView
{
    private const string RoomDay = "ROOM_DAY";
    private const string RoomHour = "ROOM_HOUR";
    private const string EalIn = "EAL_IN";
    private const string EalOut = "EAL_OUT";
    private const string CancelFee = "CANCEL_FEE";

    private readonly ITransactionRepository _transactions;
    private readonly IReservationRepository _reservations;
    private readonly IReservationRoomRepository _reservationRooms;
    private readonly IReservationRoomPriceRepository _prices;
    private readonly IFolioSettingRepository _settings;
    private readonly ITimeSystemView _timeSystem;

    /// <summary>Cột hẹp của giao dịch cho VW-06 theo phòng-đơn và theo đơn.</summary>
    private sealed record TxRow(int Id, int? FolioReservationRoomId, int? UseReservationRoomId, string? BindingCode, byte Nature, byte? PaymentKind, int Page, DateTime DateSystem, decimal Total,
        int? ReferentId, byte? ReferentType, byte? PostMode, DateTime? ChargedToTime, DateTime CreatedDate);

    /// <summary>Cột hẹp của giao dịch cho VW-22 (nhiều đơn).</summary>
    private sealed record BillRow(int ReservationId, int? FolioReservationRoomId, int Page, byte Nature, byte? PaymentKind, decimal Total);

    /// <summary>Một giao dịch hiệu lực cho khối tiền (decisions #94.6): tính chất, mã gán, loại thanh toán, thành tiền có dấu — đầu vào CHUNG của <see cref="SumMoney"/>.</summary>
    private readonly record struct MoneyLine(byte Nature, string? BindingCode, byte? PaymentKind, decimal Total);

    /// <summary>Tạo cửa đọc số dư.</summary>
    /// <param name="transactions">Repository giao dịch (có phạm vi khách sạn).</param>
    /// <param name="reservations">Repository đơn.</param>
    /// <param name="reservationRooms">Repository phòng-đơn.</param>
    /// <param name="prices">Repository giá chốt từng đêm của phòng-đơn.</param>
    /// <param name="settings">Repository cấu hình Folio (cờ nhập tay tiền giờ).</param>
    /// <param name="timeSystem">VW-01 ngày hệ thống.</param>
    public FolioBalanceView(ITransactionRepository transactions, IReservationRepository reservations, IReservationRoomRepository reservationRooms, IReservationRoomPriceRepository prices, IFolioSettingRepository settings, ITimeSystemView timeSystem)
    {
        _transactions = transactions;
        _reservations = reservations;
        _reservationRooms = reservationRooms;
        _prices = prices;
        _settings = settings;
        _timeSystem = timeSystem;
    }

    /// <inheritdoc />
    /// <remarks>[Rule] R-08-09-4…8, 16, 17, 20: <c>Balance</c> = tổng <c>Total</c> mọi giao dịch (kể cả trang 100); <c>AsOfDate</c> trống hoặc sau ngày hệ thống = ngày hệ thống, KHÔNG lỗi.
    /// Reservation #113: thêm <see cref="FolioOrderBalance.RoomMoney"/> từ cùng lần đọc (không trang 100, không áp AsOfDate). [Side-effect] Chỉ đọc.</remarks>
    public async Task<FolioOrderBalance?> GetOrderBalanceAsync(int reservationId, DateTime? asOfDate = null, CancellationToken ct = default)
    {
        var reservation = await _reservations.FirstOrDefaultAsync(x => x.Id == reservationId, cancellationToken: ct);
        if (reservation is null)
            return null;
        var rooms = await _reservationRooms.GetAllAsync(x => x.ReservationId == reservationId, ct);
        var bills = await _transactions.SumByBillAsync(reservationId, ct);
        var rows = await _transactions.SearchAsync(x => x.ReservationId == reservationId, null, x => new TxRow(x.Id, x.FolioReservationRoomId, x.UseReservationRoomId, x.BindingCode, x.Nature, x.PaymentKind, x.Page, x.DateSystem, x.Total, x.ReferentId, x.ReferentType, x.PostMode, x.ChargedToTime, x.CreatedDate), ct);

        var statuses = rooms.Select(x => x.Status).ToList();
        var counted = rows.AsEnumerable();
        if (asOfDate is { } asOf)
        {
            var systemDate = (await _timeSystem.GetAsync(ct))?.Date;
            var cap = systemDate is { } today && asOf.Date > today.Date ? today.Date : asOf.Date;   // sau ngày hệ thống ⇒ ngày hệ thống, không lỗi (R-08-09-7)
            counted = counted.Where(x => x.DateSystem.Date <= cap);
        }

        var folios = new List<FolioFolioBalance> { new(null, counted.Where(x => x.FolioReservationRoomId == null).Sum(x => x.Total), FolioRules.IsOrderCompleted(statuses, bills)) };
        folios.AddRange(rooms.OrderBy(x => x.Id).Select(room => new FolioFolioBalance(room.Id, counted.Where(x => x.FolioReservationRoomId == room.Id).Sum(x => x.Total), !FolioRules.IsOpenGroup(room.Status))));
        // Công nợ đối tác treo (A-232): MỘT định nghĩa <see cref="FolioRules.MoneyOf"/> trên giao dịch hiệu lực (không trang 100); «từng có công nợ» = có dòng loại 3 ở BẤT KỲ trang nào (kể cả đã đảo / huỷ).
        var receivableOutstanding = 0m - FolioRules.MoneyOf(rows.Where(x => x.Page != FolioRules.CancelledPage).Select(x => (x.Nature, x.PaymentKind, x.Total))).Receivable;
        var everHadReceivable = rows.Any(x => x.Nature == 1 && x.PaymentKind == 3);
        // Reservation decisions #113: khối tiền TỪNG phòng-đơn từ CÙNG lần đọc trên (không thêm truy vấn) — công thức chung SumMoney của danh sách đơn (#94.6: không trang 100); không áp asOfDate.
        // #145 · #147: ba số của phòng-đơn = các giao dịch ĐÍNH phòng đó (UseReservationRoomId), dù Folio nào chịu ghi. Khoản không đính phòng (kể cả khoản thu ở sổ quỹ chung) không tính cho phòng nào ⇒ phòng còn thiếu.
        var ownRooms = rooms.Select(x => x.Id).ToHashSet();
        var attached = rows.Where(x => x.Page != FolioRules.CancelledPage && x.UseReservationRoomId is { } used && ownRooms.Contains(used)).ToLookup(x => x.UseReservationRoomId!.Value);
        var roomMoney = attached.ToDictionary(g => g.Key, g => SumMoney(g.Select(x => new MoneyLine(x.Nature, x.BindingCode, x.PaymentKind, x.Total)).ToList()));
        var roomMoneyFolios = attached.ToDictionary(g => g.Key, g => g.GroupBy(x => x.FolioReservationRoomId).OrderByDescending(f => Math.Abs(f.Sum(x => x.Total))).ThenBy(f => f.Key ?? 0).First().Key);
        return new FolioOrderBalance(reservationId, counted.Sum(x => x.Total), folios, FolioRules.IsOrderCompleted(statuses, bills),
            receivableOutstanding, everHadReceivable) { RoomMoney = roomMoney, RoomMoneyFolios = roomMoneyFolios, Bills = bills.Where(x => x.Page != FolioRules.CancelledPage).ToList() };
    }

    /// <inheritdoc />
    /// <remarks>[Rule] R-08-09-6, 23, 25, 26: 1..100 mã đơn; mỗi dòng MỘT bill CÓ giao dịch hiệu lực (không trang 100); lọc dấu số dư; phân trang DC-14 (mặc định 50, tối đa 100). [Side-effect] Chỉ đọc.</remarks>
    public async Task<FolioBillPageResult> GetBillsAsync(FolioBillQuery query, CancellationToken ct = default)
    {
        var ids = query.ReservationIds.Distinct().ToList();
        if (ids.Count == 0)
            return new FolioBillPageResult { IsAccepted = false, ErrorMessage = "Danh sách đơn không được rỗng" };
        if (ids.Count > FolioRules.MaxViewReservations)
            return new FolioBillPageResult { IsAccepted = false, ErrorMessage = "Danh sách đơn tối đa 100 mã" };

        var own = (await _reservations.GetAllAsync(x => ids.Contains(x.Id), ct)).Select(x => x.Id).ToList();   // đơn của khách sạn khác không tạo dòng
        var rows = own.Count == 0 ? [] : await _transactions.SearchAsync(x => own.Contains(x.ReservationId) && x.Page != FolioRules.CancelledPage, null,
            x => new BillRow(x.ReservationId, x.FolioReservationRoomId, x.Page, x.Nature, x.PaymentKind, x.Total), ct);
        var bills = rows.GroupBy(x => (x.ReservationId, x.FolioReservationRoomId, x.Page))
            .OrderBy(g => g.Key.ReservationId).ThenBy(g => g.Key.FolioReservationRoomId ?? int.MinValue).ThenBy(g => g.Key.Page)
            .Select(g =>
            {
                var money = FolioRules.MoneyOf(g.Select(x => (x.Nature, x.PaymentKind, x.Total)));   // MỘT định nghĩa tiền của bill (A-232); PaymentTotal = Paid (gồm công nợ, như trước)
                return new FolioBillBalance(g.Key.ReservationId, g.Key.FolioReservationRoomId, g.Key.Page, money.Service, money.Paid, money.Balance, g.Count(), g.Any(x => x.Nature == 1 && x.PaymentKind == 1)) { RefundableMax = money.RefundableMax };
            })
            .ToList();
        var filtered = query.BalanceSign?.Trim().ToLowerInvariant() switch
        {
            "nonzero" => bills.Where(x => x.Balance != 0).ToList(),
            "positive" => bills.Where(x => x.Balance > 0).ToList(),
            "negative" => bills.Where(x => x.Balance < 0).ToList(),
            _ => bills,
        };
        var size = ListStandard.ClampPageSize(query.PageSize, FolioRules.DefaultPageSize, FolioRules.MaxPageSize);
        var index = Math.Max(query.PageIndex, 1);
        return new FolioBillPageResult { IsAccepted = true, Items = filtered.Skip((index - 1) * size).Take(size).ToList(), Total = filtered.Count };
    }

    /// <inheritdoc />
    /// <remarks>[Rule] R-08-09-8 (b)–(h), 9–15, 18–22: tính theo PHÒNG PHÁT SINH (<c>UseReservationRoomId</c>); đêm bị cắt (giá chốt không còn hiệu lực) không đòi tiền phòng; đêm giá chốt 0 hoặc đã có giao dịch tiền phòng hiệu lực là ĐỦ; dòng bổ sung của F-08-08 (<c>PostMode</c> 1) KHÔNG bù đêm thiếu. [Side-effect] Chỉ đọc.</remarks>
    public async Task<FolioRoomFacts?> GetRoomFactsAsync(int reservationRoomId, DateTime? checkoutDate = null, bool sameDayCheckout = false, CancellationToken ct = default)
    {
        var room = await _reservationRooms.FirstOrDefaultAsync(x => x.Id == reservationRoomId, cancellationToken: ct);
        if (room is null)
            return null;
        var rows = await _transactions.SearchAsync(x => x.ReservationId == room.ReservationId && x.UseReservationRoomId == reservationRoomId && x.Page != FolioRules.CancelledPage, null,
            x => new TxRow(x.Id, x.FolioReservationRoomId, x.UseReservationRoomId, x.BindingCode, x.Nature, x.PaymentKind, x.Page, x.DateSystem, x.Total, x.ReferentId, x.ReferentType, x.PostMode, x.ChargedToTime, x.CreatedDate), ct);
        var setting = await _settings.FirstOrDefaultAsync(x => x.Id > 0, cancellationToken: ct);
        var systemDate = (await _timeSystem.GetAsync(ct))?.Date;

        var priceRows = room.RentalType == ERentalType.Hour ? [] : await _prices.GetAllAsync(x => x.ReservationRoomId == reservationRoomId, ct);
        var (enough, missing, chargedNights) = RoomFee(room, rows, priceRows, checkoutDate ?? room.CheckOutTime, systemDate, sameDayCheckout);

        var hourRows = rows.Where(x => x.BindingCode == RoomHour).ToList();
        var charged = rows.Where(x => x.BindingCode is RoomHour or EalOut && x.ChargedToTime != null).Select(x => x.ChargedToTime).DefaultIfEmpty().Max();
        var cancelFees = rows.Where(x => x.BindingCode == CancelFee).ToList();   // công bố cho Reservation đợt 3 (decisions #38): chỉ THÊM, không đổi logic tiền
        // Tiền thu / cọc ở sổ quỹ chung đính phòng chỉ để cân tiền (R-08-03-41) — không phải giao dịch của phòng khi hoàn tác Check-in (R-06-14).
        var effective = rows.Count(x => x.Nature != 1 || x.FolioReservationRoomId is not null);
        return new FolioRoomFacts(reservationRoomId, !FolioRules.IsOpenGroup(room.Status), enough, missing, effective, charged, hourRows.Sum(x => x.Total),
            rows.Any(x => x.BindingCode is RoomHour or EalIn or EalOut), rows.Any(x => x.BindingCode == EalOut), setting?.AllowManualHourPrice ?? false, chargedNights,
            hourRows.Count > 0, cancelFees.Count > 0 ? cancelFees.Sum(x => x.Total) : null);
    }

    /// <summary>
    /// Tiền phòng của MỘT phòng-đơn đã ghi đủ chưa (R-08-09-10…14), một công thức cho cổng trả phòng và cho nhiều phòng một lần. <paramref name="rows"/> = giao dịch còn hiệu lực đính phòng này. Thuê giờ: có tiền giờ GỐC ghi sau giờ nhận thực;
    /// thuê ngày: mọi đêm tới <paramref name="checkoutDate"/> đã có tiền phòng GỐC hoặc được miễn. <c>Charged</c> = các đêm đã có tiền phòng, tăng dần (công bố cho module khác, decisions #35; thuê giờ ⇒ rỗng).
    /// </summary>
    private static (bool Enough, List<DateTime> Missing, List<DateTime> Charged) RoomFee(ReservationRoom room, IReadOnlyCollection<TxRow> rows, IEnumerable<ReservationRoomPrice> priceRows, DateTime checkoutDate, DateTime? systemDate, bool sameDayCheckout)
    {
        // Giao dịch GỐC tiền phòng: hiệu lực, không phải dòng điều chỉnh một phần, không phải dòng bổ sung F-08-08 (R-08-09-12).
        static bool IsRoot(TxRow x) => x.ReferentType != 2 && x.PostMode != 1;
        if (room.RentalType == ERentalType.Hour)
            return (rows.Any(x => x.BindingCode == RoomHour && IsRoot(x) && (room.ActualCheckInTime is not { } checkedIn || x.CreatedDate > checkedIn)), [], []);   // R-08-09-14
        var paid = rows.Where(x => x.BindingCode == RoomDay && IsRoot(x)).Select(x => x.DateSystem.Date).ToHashSet();
        var exempt = priceRows.GroupBy(x => x.Date.Date).Where(g => g.All(x => !x.IsEffective) || g.Any(x => x.IsEffective && x.Price == 0)).Select(g => g.Key).ToHashSet();
        var missing = FolioRules.MissingNights(room.CheckInTime, checkoutDate, systemDate ?? DateTime.MaxValue, sameDayCheckout, paid, exempt);
        return (missing.Count == 0, missing, paid.OrderBy(x => x).ToList());
    }

    /// <inheritdoc />
    /// <remarks>[Rule] R-08-09-10…14, R-06-01-30: gọi <see cref="RoomFee"/> như <see cref="GetRoomFactsAsync"/>, đọc theo lô. [Side-effect] Chỉ đọc.</remarks>
    public async Task<IReadOnlySet<int>> GetRoomsMissingFeeAsync(int reservationId, IReadOnlyCollection<int> reservationRoomIds, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(reservationRoomIds);
        var ids = reservationRoomIds.Distinct().ToList();
        if (ids.Count == 0)
            return new HashSet<int>();
        var rooms = await _reservationRooms.GetAllAsync(x => x.ReservationId == reservationId && ids.Contains(x.Id), ct);
        var rows = await _transactions.SearchAsync(x => x.ReservationId == reservationId && x.UseReservationRoomId != null && ids.Contains(x.UseReservationRoomId.Value) && (x.BindingCode == RoomDay || x.BindingCode == RoomHour) && x.Page != FolioRules.CancelledPage, null,
            x => new TxRow(x.Id, x.FolioReservationRoomId, x.UseReservationRoomId, x.BindingCode, x.Nature, x.PaymentKind, x.Page, x.DateSystem, x.Total, x.ReferentId, x.ReferentType, x.PostMode, x.ChargedToTime, x.CreatedDate), ct);
        var prices = await _prices.GetAllAsync(x => ids.Contains(x.ReservationRoomId), ct);
        var systemDate = (await _timeSystem.GetAsync(ct))?.Date;
        return rooms.Where(room => !RoomFee(room, rows.Where(x => x.UseReservationRoomId == room.Id).ToList(), prices.Where(x => x.ReservationRoomId == room.Id), room.CheckOutTime, systemDate, false).Enough)
            .Select(x => x.Id).ToHashSet();
    }

    /// <inheritdoc />
    public async Task<bool> IsOrderCompletedAsync(int reservationId, CancellationToken ct = default)
        => (await GetOrderBalanceAsync(reservationId, null, ct))?.IsCompleted ?? false;

    /// <inheritdoc />
    /// <remarks>[Rule] Cùng điều kiện «đêm đã trả» của <see cref="GetRoomFactsAsync"/> (R-08-09-12: chỉ giao dịch GỐC ROOM_DAY, không trang 100) nhưng cho nhiều phòng-đơn một lần (không N+1 — lưới giá B1, sửa giá B2). [Side-effect] Chỉ đọc.</remarks>
    public async Task<IReadOnlyDictionary<int, IReadOnlySet<DateTime>>> GetChargedNightsAsync(int reservationId, IReadOnlyCollection<int> reservationRoomIds, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(reservationRoomIds);
        var ids = reservationRoomIds.Distinct().ToList();
        if (ids.Count == 0)
            return new Dictionary<int, IReadOnlySet<DateTime>>();
        var rows = await _transactions.SearchAsync(x => x.ReservationId == reservationId && x.UseReservationRoomId != null && ids.Contains(x.UseReservationRoomId.Value)
                                                         && x.BindingCode == RoomDay && x.Page != FolioRules.CancelledPage, null,
            x => new { RoomId = x.UseReservationRoomId!.Value, x.DateSystem, x.ReferentType, x.PostMode }, ct);
        return rows.Where(x => x.ReferentType != 2 && x.PostMode != 1)   // giao dịch GỐC (như IsRoot của GetRoomFactsAsync)
            .GroupBy(x => x.RoomId)
            .ToDictionary(g => g.Key, g => (IReadOnlySet<DateTime>)g.Select(x => x.DateSystem.Date).ToHashSet());
    }

    /// <inheritdoc />
    /// <remarks>[Rule] R-08-09-42 (NA-06), R-06-01-30: gọi thẳng hàm của kiểm Đóng ngày, chỉ khoanh về một đơn — không chép điều kiện. [Side-effect] Chỉ đọc.</remarks>
    public async Task<IReadOnlyList<int>> GetRoomsMissingNightAsync(int reservationId, DateTime night, CancellationToken ct = default)
        => (await FolioRoomChargeNightAuditCheck.MissingAsync(_reservationRooms, _transactions, _prices, night, false, reservationId, ct)).ConvertAll(x => x.Id);

    /// <inheritdoc />
    /// <remarks>[Rule] R-08-09-43 (NA-07), R-08-09-55 (NA-19), R-06-01-30: gọi thẳng hàm phạm vi của hai kiểm Đóng ngày, chỉ khoanh về một đơn — không chép điều kiện. [Side-effect] Chỉ đọc.</remarks>
    public async Task<IReadOnlyList<FolioBillBalance>> GetUnsettledFinalBillsAsync(int reservationId, DateTime date, CancellationToken ct = default)
    {
        var rooms = (await FolioFinalRoomNightAuditCheck.ScopeAsync(_transactions, _reservationRooms, date, reservationId, ct)).Select(x => x.Id).ToHashSet();
        if (rooms.Count == 0)
            return [];   // đơn đóng trong ngày luôn có phòng đóng trong ngày ⇒ NA-07 cũng không có gì
        var closed = (await FolioClosedOrderBalanceNightAuditCheck.ClosedOrdersAsync(_reservationRooms, _reservations, date, reservationId, ct)).Count > 0;
        return (await FolioNightAuditText.BillsAsync(this, [reservationId], ct))
            .Where(x => x.Balance != 0 && (closed || (x.FolioReservationRoomId is { } folio && rooms.Contains(folio)))).ToList();
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Cùng công thức <c>Balance</c> của <see cref="GetOrderBalanceAsync"/> (không <c>asOfDate</c>): tổng <c>Total</c> mọi giao dịch của đơn kể cả trang 100 (R-08-09-4…8), cho nhiều đơn một lần
    /// (danh sách đơn F-06-01 — không N+1). Cộng ở bộ nhớ sau MỘT lần chiếu hai cột (SQLite của test không cộng được <c>decimal</c> — như <c>SumByBillAsync</c>). [Side-effect] Chỉ đọc.</remarks>
    public async Task<IReadOnlyDictionary<int, decimal>> GetOrderBalancesAsync(IReadOnlyCollection<int> reservationIds, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(reservationIds);
        var ids = reservationIds.Distinct().ToList();
        if (ids.Count == 0)
            return new Dictionary<int, decimal>();
        var rows = await _transactions.SearchAsync(x => ids.Contains(x.ReservationId), null, x => new { x.ReservationId, x.Total }, ct);
        var sums = rows.GroupBy(x => x.ReservationId).ToDictionary(g => g.Key, g => g.Sum(x => x.Total));
        return ids.ToDictionary(id => id, id => sums.GetValueOrDefault(id));
    }

    /// <inheritdoc />
    /// <remarks>[Rule] decisions #94.6: Σ Total mọi giao dịch không trang 100 &gt; 0 (thu ghi âm ⇒ đây là số dư Folio); gom VÀ lọc ngưỡng 0,005 ở CSDL (<c>ITransactionRepository.OwingReservationIdsAsync</c> —
    /// HAVING, Reservation decisions #106 mục 8: không kéo số dư mọi đơn về bộ nhớ). [Side-effect] Chỉ đọc.</remarks>
    public async Task<IReadOnlyList<int>> GetOwingReservationIdsAsync(CancellationToken ct = default)
        => await _transactions.OwingReservationIdsAsync(0.005, ct);   // ngưỡng 0,005 đồng: bỏ sai số cộng số thực (decisions #94.6)

    /// <inheritdoc />
    /// <remarks>[Rule] decisions #94.6: không trang 100; Charges = Nature 0 (mọi mã, giữ dấu), RoomPosted = phần ROOM_DAY / ROOM_HOUR / EAL_IN / EAL_OUT, Paid = Nature 1 (mọi loại, giữ dấu), Deposit = loại 1, Receivable = loại 3.
    /// MỘT lần chiếu bốn cột rồi cộng ở bộ nhớ (SQLite của test không cộng decimal). [Side-effect] Chỉ đọc.</remarks>
    public async Task<IReadOnlyDictionary<int, FolioListMoney>> GetListMoneyAsync(IReadOnlyCollection<int> reservationIds, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(reservationIds);
        var ids = reservationIds.Distinct().ToList();
        if (ids.Count == 0)
            return new Dictionary<int, FolioListMoney>();
        var rows = await _transactions.SearchAsync(x => ids.Contains(x.ReservationId) && x.Page != FolioRules.CancelledPage, null,
            x => new { x.ReservationId, x.Nature, x.BindingCode, x.PaymentKind, x.Total }, ct);
        var byOrder = rows.GroupBy(x => x.ReservationId).ToDictionary(g => g.Key, g => g.Select(x => new MoneyLine(x.Nature, x.BindingCode, x.PaymentKind, x.Total)).ToList());
        return ids.ToDictionary(id => id, id => SumMoney(byOrder.GetValueOrDefault(id) ?? []));
    }

    /// <summary>
    /// Công thức CHUNG của khối tiền (decisions #94.6) — danh sách đơn (<see cref="GetListMoneyAsync"/>) và từng Folio phòng-đơn (<see cref="FolioOrderBalance.RoomMoney"/>, Reservation #113):
    /// Charges = Nature 0 (mọi mã, giữ dấu), RoomPosted = phần ROOM_DAY / ROOM_HOUR / EAL_IN / EAL_OUT, Paid = Nature 1 (mọi loại, giữ dấu), Deposit = loại 1, Receivable = loại 3.
    /// Người gọi đã bỏ trang 100. Tác dụng phụ: không.
    /// </summary>
    private static FolioListMoney SumMoney(IReadOnlyCollection<MoneyLine> lines)
    {
        // MỘT định nghĩa tiền (A-232, <see cref="FolioRules.MoneyOf"/>): Charges = Tiền DV; Paid = −(tiền thật đã thu ròng + công nợ) giữ dấu sổ như trước; Deposit = −đặt cọc; Receivable = −công nợ (giữ dấu sổ: thu âm).
        var money = FolioRules.MoneyOf(lines.Select(x => (x.Nature, x.PaymentKind, x.Total)));
        var roomPosted = lines.Where(x => x.Nature == 0 && x.BindingCode is RoomDay or RoomHour or EalIn or EalOut).Sum(x => x.Total);
        return new FolioListMoney(money.Service, roomPosted, 0m - money.Paid, 0m - money.Deposit, 0m - money.Receivable);
    }
}
