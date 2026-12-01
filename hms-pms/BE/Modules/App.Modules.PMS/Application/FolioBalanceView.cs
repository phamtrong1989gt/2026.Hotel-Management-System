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
    /// <remarks>[Rule] R-08-09-4…8, 16, 17, 20: <c>Balance</c> = tổng <c>Total</c> mọi giao dịch (kể cả trang 100); <c>AsOfDate</c> trống hoặc sau ngày hệ thống = ngày hệ thống, KHÔNG lỗi. [Side-effect] Chỉ đọc.</remarks>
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
            var cap = asOf.Date;   // sau ngày hệ thống ⇒ ngày hệ thống, không lỗi (R-08-09-7)
            counted = counted.Where(x => x.DateSystem.Date <= cap);
        }

        var folios = new List<FolioFolioBalance> { new(null, counted.Where(x => x.FolioReservationRoomId == null).Sum(x => x.Total), FolioRules.IsOrderCompleted(statuses, bills)) };
        folios.AddRange(rooms.OrderBy(x => x.Id).Select(room => new FolioFolioBalance(room.Id, counted.Where(x => x.FolioReservationRoomId == room.Id).Sum(x => x.Total), !FolioRules.IsOpenGroup(room.Status))));
        var receivables = rows.Where(x => x.Nature == 1 && x.PaymentKind == 3).ToList();
        return new FolioOrderBalance(reservationId, counted.Sum(x => x.Total), folios, FolioRules.IsOrderCompleted(statuses, bills),
            receivables.Where(x => x.Page != FolioRules.CancelledPage).Sum(x => x.Total), receivables.Count > 0);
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
            .Select(g => new FolioBillBalance(g.Key.ReservationId, g.Key.FolioReservationRoomId, g.Key.Page, g.Where(x => x.Nature == 0).Sum(x => x.Total), -g.Where(x => x.Nature == 1).Sum(x => x.Total),
                g.Sum(x => x.Total), g.Count(), g.Any(x => x.Nature == 1 && x.PaymentKind == 1)))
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

        // Giao dịch GỐC tiền phòng: hiệu lực, không phải dòng điều chỉnh một phần, không phải dòng bổ sung F-08-08 (R-08-09-12).
        bool IsRoot(TxRow x) => x.ReferentType != 2 && x.PostMode != 1;
        var missing = new List<DateTime>();
        bool enough;
        if (room.RentalType == ERentalType.Hour)
        {
            enough = rows.Any(x => x.BindingCode == RoomHour && IsRoot(x) && (room.ActualCheckInTime is not { } checkedIn || x.CreatedDate > checkedIn));   // R-08-09-14
        }
        else
        {
            var priceRows = await _prices.GetAllAsync(x => x.ReservationRoomId == reservationRoomId, ct);
            var paid = rows.Where(x => x.BindingCode == RoomDay && IsRoot(x)).Select(x => x.DateSystem.Date).ToHashSet();
            var exempt = priceRows.GroupBy(x => x.Date.Date).Where(g => g.All(x => !x.IsEffective) || g.Any(x => x.IsEffective && x.Price == 0)).Select(g => g.Key).ToHashSet();
            missing = FolioRules.MissingNights(room.CheckInTime, checkoutDate ?? room.CheckOutTime, systemDate ?? DateTime.MaxValue, sameDayCheckout, paid, exempt);
            enough = missing.Count == 0;
        }

        var hourRows = rows.Where(x => x.BindingCode == RoomHour).ToList();
        var charged = rows.Where(x => x.BindingCode is RoomHour or EalOut && x.ChargedToTime != null).Select(x => x.ChargedToTime).DefaultIfEmpty().Max();
        return new FolioRoomFacts(reservationRoomId, !FolioRules.IsOpenGroup(room.Status), enough, missing, rows.Count, charged, hourRows.Sum(x => x.Total),
            rows.Any(x => x.BindingCode is RoomHour or EalIn or EalOut), rows.Any(x => x.BindingCode == EalOut), setting?.AllowManualHourPrice ?? false);
    }

    /// <inheritdoc />
    public async Task<bool> IsOrderCompletedAsync(int reservationId, CancellationToken ct = default)
        => (await GetOrderBalanceAsync(reservationId, null, ct))?.IsCompleted ?? false;
}
