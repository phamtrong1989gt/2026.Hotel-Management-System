using App.Modules.PMS.Persistence.HotelScope;
using PTCore.Application;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>Phần dùng chung của ĐỢT 2 (A-113): ERR-DAY, đêm đã có tiền phòng (VW-06), tính lại giá (VW-08), kiểm phòng trống (INV-15), bill qua VW-22. Tồn theo đêm: <c>ReservationService.Stock.cs</c> (decisions #95).</summary>
public partial class ReservationService
{
    /// <summary>Một dòng giá được tính lại: dòng, giá cũ, giá mới, cờ NET mới.</summary>
    private sealed record PriceChange(ReservationRoomPrice Row, decimal Old, decimal New, bool? IsNET);

    /// <summary>So <c>ExpectedDate</c> (<c>yyyy-MM-dd</c>) với ngày hệ thống đọc DƯỚI khoá: thiếu ⇒ từ chối theo ô; lệch ⇒ <c>ERR-DAY</c> (KHÔNG lưu theo RequestId — R-06-04-8).</summary>
    private static Attempt<TResult>? CheckDay<TResult>(string? expectedDate, DateTime systemDate) where TResult : class, ICommandRequestResult, new()
    {
        if (!ReservationRules.TryParseDate(expectedDate, out var expected))
            return StopAt<TResult>("ExpectedDate", "Thiếu ngày hệ thống đã hiện");
        return expected.Date == systemDate.Date ? null : Stop<TResult>(ReservationRules.CodeErrDay, ReservationEditRules.MsgDayChanged(expected, systemDate));
    }

    /// <summary>Các đêm phòng-đơn giữ chỗ: thuê ngày [nhận, trả); thuê giờ cùng ngày ⇒ đúng ngày nhận.</summary>
    private static List<DateTime> HeldNights(ERentalType rental, DateTime checkIn, DateTime checkOut)
        => rental == ERentalType.Hour && checkIn.Date == checkOut.Date ? [checkIn.Date] : ReservationEditRules.Nights(checkIn, checkOut);

    /// <summary>
    /// Đêm ĐÃ có giao dịch tiền phòng của phòng-đơn (R-06-04-14, R-06-07-23) — danh sách Folio CÔNG BỐ ở VW-06 (<see cref="FolioRoomFacts.ChargedNights"/>, decisions #35 đã chốt):
    /// KHÔNG suy luận phần bù của <c>MissingNights</c>, KHÔNG đọc bảng <c>Transaction</c> (A-113 mục 2). Thuê giờ không có đêm ⇒ rỗng.
    /// </summary>
    private async Task<HashSet<DateTime>> PaidNightsAsync(ReservationRoom room, CancellationToken ct)
    {
        if (room.RentalType != ERentalType.Day)
            return [];
        var facts = await _folioBalance.GetRoomFactsAsync(room.Id, room.CheckOutTime, false, ct);
        return facts?.ChargedNights is { } nights ? nights.Select(x => x.Date).ToHashSet() : [];
    }

    /// <summary>Đêm đầu tiên (theo thứ tự) trong <paramref name="nights"/> đã có tiền phòng; null nếu không có.</summary>
    private async Task<DateTime?> FirstChargedNightAsync(ReservationRoom room, IEnumerable<DateTime> nights, DateTime systemDate, CancellationToken ct)
    {
        var list = nights.Select(x => x.Date).OrderBy(x => x).ToList();
        if (list.Count == 0 || list[0] > systemDate.Date)
            return null;   // đêm sau ngày hệ thống chưa thể có ROOM_DAY
        var paid = await PaidNightsAsync(room, ct);
        return list.Where(paid.Contains).Select(x => (DateTime?)x).FirstOrDefault();
    }

    /// <summary>
    /// Tính lại giá VW-08 (R-06-04-16, -18, -20; R-06-06-19) CHỈ cho dòng giá hiệu lực có <c>Date</c> ≥ ngày hệ thống của phòng-đơn Booked / Checkin thuê ngày, BỎ QUA đêm giá tay
    /// (<c>ReservationRoomPrice.IsManual</c> — ĐỔI 2026-12-03 theo dev, UI-06-01-14: trước đây bỏ qua CẢ phòng-đơn <c>IsDefaultPrice</c> = false; dữ liệu cũ được điền IsManual bằng script cùng lượt),
    /// TRỪ đêm đã có tiền phòng (VW-06). Thiếu giá ⇒ <c>Changes</c> null kèm câu liệt kê đêm thiếu.
    /// </summary>
    private async Task<(List<PriceChange>? Changes, string? Missing)> RepriceAsync(ReservationRoom room, int hotelId, int typeId, int groupId, DateTime systemDate, string? typeName, string? groupName, CancellationToken ct)
    {
        var plan = await PlanRepriceAsync(room, hotelId, typeId, groupId, systemDate, typeName, groupName, ct);
        return plan.Missing.Count > 0 ? (null, string.Join(Environment.NewLine, plan.Missing.Take(ReservationRules.MaxMissingNights))) : (plan.Changes, null);
    }

    /// <summary>Kế hoạch tính lại giá của MỘT phòng-đơn: dòng tính lại được, câu thiếu giá, đêm thiếu giá, đêm GIỮ NGUYÊN (đã có tiền phòng / giá tay / trước ngày hệ thống).</summary>
    private sealed record RepricePlan(List<PriceChange> Changes, List<string> Missing, List<DateTime> MissingDates, List<(ReservationRoomPrice Row, string Reason)> Kept);

    /// <summary>Lý do một đêm giữ nguyên khi tính lại giá (xem trước «Ảnh hưởng khi lưu» — dev 2026-12-03, GAP-3).</summary>
    internal const string KeptPosted = "Posted";
    internal const string KeptManual = "Manual";
    internal const string KeptPast = "Past";

    /// <summary>
    /// Hàm làm gì: lập kế hoạch tính lại giá VW-08 — CÙNG luật cho lệnh ghi (<see cref="RepriceAsync"/>) và xem trước (PreviewChange, dev 2026-12-03 GAP-3): chỉ dòng hiệu lực <c>Date</c> ≥ ngày hệ thống,
    /// không giá tay, chưa có tiền phòng, của phòng-đơn Booked / Checkin thuê ngày. Tham số: phòng-đơn, khách sạn, loại / nhóm áp giá, ngày hệ thống, tên để ghép câu. Trả về: kế hoạch (không ghi). Tác dụng phụ: không.
    /// </summary>
    private async Task<RepricePlan> PlanRepriceAsync(ReservationRoom room, int hotelId, int typeId, int groupId, DateTime systemDate, string? typeName, string? groupName, CancellationToken ct)
    {
        if (room.RentalType != ERentalType.Day || room.Status is not (EReservationRoomStatus.Booked or EReservationRoomStatus.Checkin))
            return new RepricePlan([], [], [], []);
        var paid = await PaidNightsAsync(room, ct);
        var all = await _prices.GetAllAsync(x => x.ReservationRoomId == room.Id && x.IsEffective, ct);
        var kept = new List<(ReservationRoomPrice Row, string Reason)>();
        var rows = new List<ReservationRoomPrice>();
        foreach (var row in all.OrderBy(x => x.Date))
        {
            if (row.Date.Date < systemDate.Date) kept.Add((row, KeptPast));
            else if (paid.Contains(row.Date.Date)) kept.Add((row, KeptPosted));
            else if (row.IsManual) kept.Add((row, KeptManual));   // đêm giá tay giữ nguyên (R-06-04-16 ĐỔI 2026-12-03)
            else rows.Add(row);
        }

        var changes = new List<PriceChange>();
        var missing = new List<string>();
        var missingDates = new List<DateTime>();
        // VW-08 theo KHOẢNG một lần (QuoteAsync như AddRoom), không tra từng đêm (review #28 đợt 2)
        var quoted = rows.Count == 0 ? [] : (await QuoteAsync(hotelId, typeId, groupId, ERentalType.Day, rows[0].Date.Date, rows[^1].Date.Date.AddDays(1), 0, ct)).Nights.ToDictionary(x => x.Date.Date);
        foreach (var row in rows)
        {
            var result = quoted.GetValueOrDefault(row.Date.Date);
            if (result?.Price is not { } price)
            {
                missing.Add($"Chưa có giá của loại phòng {typeName}, nhóm đối tác {groupName}, đêm {ReservationRules.ShowDate(row.Date)}. Cập nhật bảng giá hoặc nhập giá thủ công.");
                missingDates.Add(row.Date.Date);
            }
            else
                changes.Add(new PriceChange(row, row.Price, price, result!.IsNET));
        }

        return new RepricePlan(changes, missing, missingDates, kept);
    }

    /// <summary>Ghi các dòng giá đã tính lại (chỉ dòng thật sự đổi) — KHÔNG lưu; trả số dòng đổi.</summary>
    private int ApplyPrices(IEnumerable<PriceChange> changes)
    {
        var count = 0;
        foreach (var change in changes.Where(x => x.Old != x.New || x.Row.IsNET != x.IsNET))
        {
            change.Row.Price = change.New;
            change.Row.IsNET = change.IsNET;
            _prices.Update(change.Row);
            count++;
        }

        return count;
    }

    // Tồn cho MỘT phòng-đơn (StockCheckAsync) chuyển sang ReservationService.Stock.cs — ĐỔI 2026-12-04 theo dev: chặn cứng HET_PHONG, CF-16 không còn nới (decisions #95).

    /// <summary>
    /// Kiểm một phòng cho khoảng [<paramref name="from"/>, <paramref name="to"/>) theo thứ tự R-06-03-4 (dùng lại cho thêm phòng, đổi ngày, đổi phòng): cùng khách sạn → Sử dụng → đúng loại (khi có <paramref name="typeId"/>)
    /// → không khoá hiệu lực → không trùng lịch kèm đệm CF-17 (INV-15, <c>ERR-ROOM</c> nêu mã đơn). Trả từ chối hoặc null.
    /// </summary>
    private async Task<Attempt<TResult>?> CheckRoomFreeAsync<TResult>(int roomId, int? typeId, DateTime from, DateTime to, int excludeReservationRoomId, DateTime systemDate, Hotel hotel, CancellationToken ct)
        where TResult : class, ICommandRequestResult, new()
    {
        // Khác khách sạn ⇒ HotelAccessDeniedException ⇒ RunWriteAsync trả HOTEL_MISMATCH (403); không còn ⇒ từ chối theo ô (A-146 — trước đây ném thẳng thành «lỗi hệ thống»).
        if (!await _rooms.ExistsInSameHotelAsync(roomId, ct))
            return StopAt<TResult>("RoomId", ReservationRules.MsgNotFound);
        var target = await _rooms.FirstOrDefaultAsync(x => x.Id == roomId, cancellationToken: ct);
        if (target is null)
            return StopAt<TResult>("RoomId", ReservationRules.MsgNotFound);
        if (!target.Status)
            return StopAt<TResult>("RoomId", string.Format(ReservationRules.MsgRoomInactive, target.Code));
        if (typeId is { } type && target.RoomTypeId != type)
            return StopAt<TResult>("RoomId", string.Format(ReservationRules.MsgRoomType, target.Code));
        if (await _availability.FindBlockAsync(target.Id, from, to, systemDate, ct) is { } block)
            return StopAt<TResult>("RoomId", string.Format(ReservationRules.MsgRoomBlocked, target.Code, block.Reason, ReservationRules.ShowDate(from), ReservationRules.ShowDate(to)));
        if (await _availability.FindConflictAsync(target.Id, from, to, excludeReservationRoomId, hotel.CleaningBufferMinutes, ct) is { } conflict)
        {
            var holder = await _reservations.FirstOrDefaultAsync(x => x.Id == conflict.ReservationId, cancellationToken: ct);
            return Stop<TResult>(ReservationRules.CodeErrRoom, $"{ReservationRules.MsgRoomTaken} ({holder?.BookingReference})");
        }

        return null;
    }

    /// <summary>
    /// Bill CÒN SỐ DƯ khác 0 của đơn qua VW-22 (<see cref="IFolioBalanceView.GetBillsAsync"/>), lọc theo Folio (<paramref name="folios"/>; chứa null = sổ quỹ chung). Không đọc bảng <c>Transaction</c>.
    /// </summary>
    private async Task<(List<FolioBillBalance> Bills, string? Error)> BillsAsync(int reservationId, IReadOnlyCollection<int?> folios, CancellationToken ct)
    {
        var result = new List<FolioBillBalance>();
        for (var page = 1; ; page++)
        {
            var chunk = await _folioBalance.GetBillsAsync(new FolioBillQuery([reservationId], null, page, 100), ct);
            if (!chunk.IsAccepted)   // VW-22 từ chối ⇒ KHÔNG im lặng coi như hết bill (review #28 đợt 2): trả câu của Folio để hộp chặn
                return (result, chunk.ErrorMessage ?? ReservationEditRules.MsgBillsUnavailable);
            result.AddRange(chunk.Items.Where(x => folios.Contains(x.FolioReservationRoomId)));
            if (chunk.Items.Count == 0 || page * 100 >= chunk.Total)
                break;
        }

        return (result, null);
    }

    /// <summary>Dựng dòng bill hiển thị (chỉ bill có số dư khác 0).</summary>
    private async Task<List<ReservationBillDTO>> BillRowsAsync(IEnumerable<FolioBillBalance> bills, CancellationToken ct)
    {
        var list = bills.Where(x => x.Balance != 0).OrderBy(x => x.FolioReservationRoomId is null).ThenBy(x => x.FolioReservationRoomId).ThenBy(x => x.Page).ToList();
        var roomIds = list.Where(x => x.FolioReservationRoomId is not null).Select(x => x.FolioReservationRoomId!.Value).Distinct().ToList();
        var folioRooms = roomIds.Count == 0 ? [] : await _reservationRooms.GetAllAsync(x => roomIds.Contains(x.Id), ct);
        var physicalIds = folioRooms.Where(x => x.RoomId is not null).Select(x => x.RoomId!.Value).Distinct().ToList();
        var codes = physicalIds.Count == 0 ? [] : (await _rooms.GetAllAsync(x => physicalIds.Contains(x.Id), ct)).ToDictionary(x => x.Id, x => x.Code);
        string NameOf(int? folio)
        {
            if (folio is not { } id)
                return "Sổ quỹ chung";
            var room = folioRooms.FirstOrDefault(x => x.Id == id);
            return room?.RoomId is { } physical && codes.TryGetValue(physical, out var code) ? $"Phòng {code}" : $"Phòng-đơn {id}";
        }

        return list.Select(x => new ReservationBillDTO { FolioReservationRoomId = x.FolioReservationRoomId, FolioName = NameOf(x.FolioReservationRoomId), Page = x.Page, Balance = x.Balance, HasDeposit = x.HasDeposit }).ToList();
    }

    /// <summary>Câu vướng của cổng Folio (giữ nguyên thông điệp bên trả vướng — R-06-07-11, -12).</summary>
    private static string IssueText(FolioGateIssue issue) => issue.Message;

    /// <summary>Ghi một dòng nhật ký «trường: cũ → mới» dưới đơn (A-67) khi giá trị đổi.</summary>
    private async Task LogChangeAsync(int reservationId, string prefix, string field, string? oldValue, string? newValue)
    {
        if (!string.Equals(oldValue, newValue, StringComparison.Ordinal))
            await LogAsync(reservationId, $"{prefix}: {field}: {ChangeLogText.Quote(oldValue)} → {ChangeLogText.Quote(newValue)}");
    }
}
