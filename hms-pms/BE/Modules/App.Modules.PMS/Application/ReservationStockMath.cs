using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>
/// Phép tính VW-02 THUẦN (không đọc / ghi dữ liệu — test được độc lập) dùng bởi <see cref="ReservationAvailability.GetNightlyAsync"/>. ĐỔI 2026-12-04 theo dev (Reservation decisions #102):
/// <list type="number">
/// <item>(mục 3) CỘNG DỒN THEO MỐC thay đếm lồng «loại × đêm × phòng-đơn»: mỗi phòng-đơn +1 ở đêm đầu, −1 ở đêm ngay sau đêm cuối trên mảng hiệu của loại; khoá phòng HIỆU LỰC
/// (gộp khoảng theo TỪNG phòng — một phòng nhiều khoá chồng nhau chỉ trừ một lần) trừ tổng theo cùng cách; rồi cộng dồn tiền tố theo đêm.
/// Kết quả Y HỆT cách cũ (test đối chiếu ngẫu nhiên giữ hàm cũ làm chuẩn — <c>ReservationStockMathTests</c>). Độ phức tạp O(phòng + khoá·log + phòng-đơn + loại × đêm).</item>
/// <item>(mục 2) Phòng-đơn ĐANG Ở (Checkin) thuê ngày ở QUÁ HẠN (chưa Check-out / chưa gia hạn) giữ THÊM đêm của NGÀY HỆ THỐNG
/// (CHỈ đêm đó — đêm sau ngày hệ thống không tính) cho tới khi Check-out / gia hạn. Booked quá hạn KHÔNG giữ thêm (NoShow / nhả theo luật hiện có).</item>
/// <item>ĐỔI 2026-12-04 theo dev (decisions #107 mục 1 — thay «ngày trả dự kiến ≤ ngày hệ thống» của #102): QUÁ HẠN ⇔ giờ trả dự kiến &lt; GIỜ NGHIỆP VỤ HIỆN TẠI
/// (ngày hệ thống + giờ đồng hồ — <see cref="ReservationActualTimeRules.BusinessNow"/>; nơi gọi truyền vào, KHÔNG đọc đồng hồ ở đây). Khách trả 12:00 hôm nay, bây giờ 08:00 ⇒ CHƯA quá hạn
/// ⇒ không giữ đêm ngày hệ thống (sáng nay vẫn bán / xếp được phòng đó cho đêm nay).</item>
/// </list>
/// Thuê GIỜ không chiếm Tồn (#95.1); chỉ Booked / Checkin giữ phòng. Loại phòng của phòng-đơn = loại của PHÒNG đã xếp (nếu phòng thuộc tập phòng đang xét), không thì loại đã đặt.
/// </summary>
public static class ReservationStockMath
{
    /// <summary>
    /// Hàm làm gì: Tồn từng (loại phòng, đêm) trên [from.Date, from.Date + max(số ngày, 1)). Tham số: loại phòng cần trả (sắp theo Order rồi Name), phòng dùng được (đang Sử dụng, khu cho thuê),
    /// khoá phòng (mọi khoá của các phòng đó — hàm tự lọc hiệu lực theo NGÀY của <paramref name="businessNow"/>), phòng-đơn đã nạp (Booked / Checkin chồng khoảng + Checkin quá hạn), khoảng,
    /// giờ nghiệp vụ hiện tại (#107). Trả về: mỗi (loại, đêm) một dòng, theo thứ tự loại rồi đêm. Tác dụng phụ: không.
    /// </summary>
    /// <param name="types">Loại phòng.</param>
    /// <param name="rooms">Phòng dùng được.</param>
    /// <param name="blocks">Khoá phòng của các phòng đó.</param>
    /// <param name="held">Phòng-đơn có thể giữ phòng.</param>
    /// <param name="from">Ngày nhận.</param>
    /// <param name="to">Ngày trả.</param>
    /// <param name="businessNow">Giờ nghiệp vụ hiện tại = ngày hệ thống + giờ đồng hồ (<see cref="ReservationActualTimeRules.BusinessNow"/>); phần NGÀY = ngày hệ thống.</param>
    /// <returns>Tồn theo (loại, đêm).</returns>
    public static List<ReservationNightAvailabilityDTO> Nightly(IEnumerable<RoomType> types, IEnumerable<Room> rooms, IEnumerable<RoomBlock> blocks, IEnumerable<ReservationRoom> held,
        DateTime from, DateTime to, DateTime businessNow)
    {
        var systemDate = businessNow.Date;
        var ordered = types.OrderBy(x => x.Order).ThenBy(x => x.Name).ToList();
        if (ordered.Count == 0)
            return [];
        var start = from.Date;
        var count = Math.Max((to.Date - start).Days, 1);
        var index = new Dictionary<int, int>();
        for (var i = 0; i < ordered.Count; i++)
            index.TryAdd(ordered[i].Id, i);

        var totals = new int[ordered.Count];
        var blockedDiff = new int[ordered.Count][];
        var heldDiff = new int[ordered.Count][];
        for (var i = 0; i < ordered.Count; i++)
        {
            blockedDiff[i] = new int[count + 1];
            heldDiff[i] = new int[count + 1];
        }

        // ── Phòng + khoá: mỗi phòng gộp các khoảng khoá hiệu lực rồi trừ MỘT lần mỗi đêm ──
        var roomType = new Dictionary<int, int>();
        foreach (var room in rooms)
        {
            roomType[room.Id] = room.RoomTypeId;
            if (index.TryGetValue(room.RoomTypeId, out var ti))
                totals[ti]++;
        }

        foreach (var perRoom in blocks.Where(b => BlockEffectiveOver(b, from, to, systemDate)).GroupBy(b => b.RoomId))
        {
            if (!roomType.TryGetValue(perRoom.Key, out var typeId) || !index.TryGetValue(typeId, out var ti))
                continue;
            var spans = perRoom.Select(b => BlockSpan(b, start, count, systemDate)).Where(s => s.From < s.To).OrderBy(s => s.From).ToList();
            var (curFrom, curTo) = (-1, -1);
            foreach (var (s, e) in spans)
            {
                if (curTo >= s)
                {
                    curTo = Math.Max(curTo, e);
                    continue;
                }

                Mark(blockedDiff[ti], curFrom, curTo);
                (curFrom, curTo) = (s, e);
            }

            Mark(blockedDiff[ti], curFrom, curTo);
        }

        // ── Phòng-đơn giữ phòng: [đêm nhận, đêm trả) (cùng ngày ⇒ đêm nhận); Checkin quá hạn + đêm ngày hệ thống ──
        var sys = systemDate;
        foreach (var h in held)
        {
            if (h.RentalType == ERentalType.Hour || h.Status is not (EReservationRoomStatus.Booked or EReservationRoomStatus.Checkin))
                continue;   // thuê GIỜ không chiếm Tồn (#95.1) — kể cả khi ở quá giờ (#107 mục 4 chỉ giữ PHÒNG THẬT)
            var typeId = h.RoomId is { } id && roomType.TryGetValue(id, out var actual) ? actual : h.RoomTypeId;
            if (!index.TryGetValue(typeId, out var ti))
                continue;
            var a = h.CheckInTime.Date;
            var b = h.CheckInTime.Date == h.CheckOutTime.Date ? a.AddDays(1) : h.CheckOutTime.Date;
            Mark(heldDiff[ti], Clip(a, start, count), Clip(b, start, count));
            if (IsOverdueStay(h, businessNow) && !(a <= sys && sys < b))   // quá hạn theo GIỜ nghiệp vụ (#107 mục 1)
                Mark(heldDiff[ti], Clip(sys, start, count), Clip(sys.AddDays(1), start, count));
        }

        var result = new List<ReservationNightAvailabilityDTO>(ordered.Count * count);
        for (var ti = 0; ti < ordered.Count; ti++)
        {
            var type = ordered[ti];
            var (blocked, holding) = (0, 0);
            for (var n = 0; n < count; n++)
            {
                blocked += blockedDiff[ti][n];
                holding += heldDiff[ti][n];
                var total = totals[ti] - blocked;
                result.Add(new ReservationNightAvailabilityDTO
                {
                    RoomTypeId = type.Id, RoomTypeName = type.Name, GuestNumber = type.GuestNumber, Night = start.AddDays(n), TotalRooms = total, HeldRooms = holding, Available = total - holding,
                });
            }
        }

        return result;
    }

    /// <summary>
    /// Phòng-đơn ĐANG Ở quá hạn — ĐỔI 2026-12-04 theo dev (decisions #107 mục 1; thay «thuê ngày, ngày trả dự kiến ≤ ngày hệ thống» của #102 mục 2): Checkin và giờ trả dự kiến
    /// &lt; <paramref name="businessNow"/> (<see cref="IsOverdue"/>) ⇒ còn giữ tới hết ngày hệ thống tới khi Check-out / gia hạn. MỌI kiểu thuê (#107 mục 4): Tồn tự bỏ thuê giờ TRƯỚC khi hỏi
    /// (<see cref="Nightly"/>, <see cref="ReservationStockTimeline.HeldSpan"/> — #95.1); PHÒNG THẬT (INV-15, <see cref="ReservationStockTimeline.HoldsRoom"/>) giữ cả khách thuê giờ ở quá giờ.
    /// </summary>
    /// <param name="room">Phòng-đơn.</param>
    /// <param name="businessNow">Giờ nghiệp vụ hiện tại (ngày hệ thống + giờ đồng hồ — <see cref="ReservationActualTimeRules.BusinessNow"/>).</param>
    /// <returns>true nếu đang ở quá hạn.</returns>
    public static bool IsOverdueStay(ReservationRoom room, DateTime businessNow)
        => room.Status == EReservationRoomStatus.Checkin && IsOverdue(room.CheckOutTime, businessNow);

    /// <summary>
    /// MỘT định nghĩa «quá hạn» cho mọi nơi (decisions #107 mục 1): giờ trả dự kiến <paramref name="checkOut"/> &lt; giờ nghiệp vụ hiện tại <paramref name="businessNow"/>. Ngày trả &lt; ngày hệ thống
    /// ⇒ luôn quá hạn (giờ nghiệp vụ ≥ 0:00 ngày hệ thống); ngày trả &gt; ngày hệ thống ⇒ không bao giờ (giờ nghiệp vụ &lt; 0:00 hôm sau).
    /// </summary>
    /// <param name="checkOut">Giờ trả dự kiến.</param>
    /// <param name="businessNow">Giờ nghiệp vụ hiện tại.</param>
    /// <returns>true nếu đã qua giờ trả.</returns>
    public static bool IsOverdue(DateTime checkOut, DateTime businessNow) => checkOut < businessNow;

    /// <summary>Khoá phòng HIỆU LỰC giao [from, to) (R-06-03-8/9; hiệu lực rỗng không chặn) — CÙNG định nghĩa cho Tồn, kiểm từng phòng và tập phòng bị khoá.</summary>
    /// <param name="block">Khoá phòng.</param>
    /// <param name="from">Từ.</param>
    /// <param name="to">Đến (không gồm).</param>
    /// <param name="systemDate">Ngày hệ thống.</param>
    /// <returns>true nếu khoá chặn khoảng.</returns>
    public static bool BlockEffectiveOver(RoomBlock block, DateTime from, DateTime to, DateTime systemDate)
    {
        var effFrom = RoomBlockRules.EffectiveFrom(block.StartDate);
        var effTo = RoomBlockRules.EffectiveTo(block.PlannedEndDate, block.ActualEndDate, systemDate);
        if (effTo is { } end && end <= effFrom)
            return false;   // hiệu lực rỗng không chặn (R-06-03-9)
        return effFrom < to && (effTo is null || from < effTo);
    }

    /// <summary>
    /// Hàm làm gì (A2-3, review 2026-12-25; F-06-03 R-06-03-8, sửa 2026-12-26): đổi một khoảng lưu trú [giờ nhận, giờ trả) về khoảng NGÀY [ngày nhận, ngày trả) để so với khoá phòng — phép so «khoá chặn khoảng lưu trú» dùng NGÀY, KHÔNG dùng giờ
    /// (khoá bắt đầu đúng ngày trả không chặn). Nhận và trả cùng ngày (hoặc ngày trả không sau ngày nhận) ⇒ chiếm đúng ngày nhận. Tác dụng phụ: không.
    /// </summary>
    /// <param name="from">Giờ nhận.</param>
    /// <param name="to">Giờ trả.</param>
    /// <returns>(ngày nhận, ngày trả không tính) — luôn có ngày trả &gt; ngày nhận.</returns>
    public static (DateTime From, DateTime To) StayDays(DateTime from, DateTime to)
    {
        var day = from.Date;
        return (day, to.Date > day ? to.Date : day.AddDays(1));
    }

    /// <summary>Khoảng chỉ số đêm [From, To) khoá phủ: đêm n bị phủ ⇔ hiệu lực-từ &lt; n + 1 ngày VÀ n &lt; hiệu lực-đến (cùng phép so của <see cref="BlockEffectiveOver"/> trên một đêm).</summary>
    private static (int From, int To) BlockSpan(RoomBlock block, DateTime start, int count, DateTime systemDate)
    {
        var effFrom = RoomBlockRules.EffectiveFrom(block.StartDate);
        var effTo = RoomBlockRules.EffectiveTo(block.PlannedEndDate, block.ActualEndDate, systemDate);
        var first = effFrom.Date;   // n + 1 ngày > effFrom ⇔ n ≥ effFrom.Date
        var s = Clip(first, start, count);
        if (effTo is not { } end)
            return (s, count);
        var stop = end.TimeOfDay == TimeSpan.Zero ? end.Date : end.Date.AddDays(1);   // n < end ⇔ n < ⌈end⌉
        return (s, Clip(stop, start, count));
    }

    /// <summary>Chỉ số đêm của <paramref name="day"/> kẹp vào [0, count].</summary>
    private static int Clip(DateTime day, DateTime start, int count)
    {
        var days = (day.Date - start).TotalDays;
        return days <= 0 ? 0 : days >= count ? count : (int)days;
    }

    /// <summary>+1 ở <paramref name="from"/>, −1 ở <paramref name="to"/> (bỏ qua khoảng rỗng).</summary>
    private static void Mark(int[] diff, int from, int to)
    {
        if (from < 0 || from >= to)
            return;
        diff[from]++;
        diff[to]--;
    }
}
