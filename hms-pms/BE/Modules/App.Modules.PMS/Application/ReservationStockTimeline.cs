using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>
/// Tồn THEO KHOẢNG THỜI GIAN (ĐỔI 2026-12-04 theo dev, Reservation decisions #104 — «khách A trả muộn 15:00 ngày X, khách B muốn nhận sớm 10:00 ngày X thì phòng đó chưa trả ⇒ 10 phòng chỉ còn 9»).
/// Hàm THUẦN (không đọc / ghi dữ liệu, KHÔNG đọc đồng hồ — nơi gọi truyền GIỜ NGHIỆP VỤ HIỆN TẠI). Mỗi phòng-đơn THUÊ NGÀY Booked / Checkin chiếm [giờ nhận, giờ trả + đệm dọn CF-17);
/// Checkin quá hạn chiếm tới HẾT NGÀY HỆ THỐNG (0:00 hôm sau) nếu muộn hơn — ĐỔI 2026-12-04 theo dev (decisions #107 mục 1): quá hạn ⇔ giờ trả dự kiến &lt; giờ nghiệp vụ hiện tại
/// (ngày hệ thống + giờ đồng hồ), thay «ngày trả dự kiến ≤ ngày hệ thống» (#102 mục 2); thuê GIỜ không chiếm Tồn (#95.1). Khoá phòng hiệu lực các đêm [f, e) ⇒ [f + giờ nhận chuẩn, e + giờ trả chuẩn) (ranh giới «đêm»).
/// Phòng trống tại thời điểm t = phòng dùng được − phòng bị khoá tại t − phòng-đơn chiếm t; Tồn của một cửa sổ = NHỎ NHẤT theo t (quét theo mốc — O(n log n)).
/// Mọi đơn đúng giờ chuẩn và đệm &lt; (giờ nhận chuẩn − giờ trả chuẩn) ⇒ KẾT QUẢ Y HỆT Tồn theo đêm <see cref="ReservationStockMath.Nightly"/> (test đối chiếu ngẫu nhiên).
/// </summary>
public static class ReservationStockTimeline
{
    /// <summary>
    /// Khoảng chiếm của MỘT phòng-đơn hoặc null (thuê giờ, trạng thái không giữ phòng, khoảng rỗng). Checkin quá hạn ⇒ tới max(giờ trả + đệm, 0:00 sau ngày hệ thống) — chọn «tới hết ngày hệ thống»
    /// (#102 mục 2) thay «giờ hiện tại + đệm» để khớp luật dev đã chốt: còn giữ phòng đêm ngày hệ thống tới khi Check-out / gia hạn. Quá hạn so GIỜ NGHIỆP VỤ (#107 mục 1).
    /// </summary>
    /// <param name="room">Phòng-đơn.</param>
    /// <param name="businessNow">Giờ nghiệp vụ hiện tại (ngày hệ thống + giờ đồng hồ — <see cref="ReservationActualTimeRules.BusinessNow"/>).</param>
    /// <param name="buffer">Đệm dọn CF-17.</param>
    /// <returns>Khoảng [từ, đến) hoặc null.</returns>
    public static (DateTime From, DateTime To)? HeldSpan(ReservationRoom room, DateTime businessNow, TimeSpan buffer)
    {
        if (room.RentalType == ERentalType.Hour || room.Status is not (EReservationRoomStatus.Booked or EReservationRoomStatus.Checkin))
            return null;   // thuê GIỜ không chiếm Tồn (#95.1) — kể cả ở quá giờ (#107 mục 4: chỉ giữ PHÒNG THẬT qua HoldsRoom)
        var to = HeldUntil(room, businessNow, buffer);
        return room.CheckInTime < to ? (room.CheckInTime, to) : null;
    }

    /// <summary>
    /// Mốc HẾT chiếm của MỘT phòng-đơn (đã gồm đệm): giờ trả + đệm; Checkin quá hạn (<see cref="ReservationStockMath.IsOverdueStay"/> — giờ trả dự kiến &lt; giờ nghiệp vụ hiện tại, #107 mục 1)
    /// ⇒ tới 0:00 SAU ngày hệ thống nếu muộn hơn. Một luật cho Tồn (<see cref="HeldSpan"/>) và trùng PHÒNG THẬT (<see cref="HoldsRoom"/> — decisions #106 mục 5; mọi kiểu thuê — #107 mục 4).
    /// </summary>
    /// <param name="room">Phòng-đơn.</param>
    /// <param name="businessNow">Giờ nghiệp vụ hiện tại.</param>
    /// <param name="buffer">Đệm dọn CF-17.</param>
    /// <returns>Mốc hết chiếm (không gồm).</returns>
    public static DateTime HeldUntil(ReservationRoom room, DateTime businessNow, TimeSpan buffer)
        => HeldUntil(room.CheckOutTime, room.Status == EReservationRoomStatus.Checkin, businessNow, buffer);

    /// <summary>
    /// Mốc HẾT chiếm theo giờ trả dự kiến và việc khách ĐANG Ở (Checkin) hay SẼ ở lại sau lệnh (hoàn tác Check-out — #107 mục 2, 3): đang ở + giờ trả &lt; <paramref name="businessNow"/>
    /// (<see cref="ReservationStockMath.IsOverdue"/>) ⇒ max(giờ trả + đệm, 0:00 sau ngày hệ thống); còn lại giờ trả + đệm.
    /// </summary>
    /// <param name="checkOut">Giờ trả dự kiến.</param>
    /// <param name="staying">Đang ở (Checkin) hoặc sẽ quay lại Checkin.</param>
    /// <param name="businessNow">Giờ nghiệp vụ hiện tại.</param>
    /// <param name="buffer">Đệm dọn CF-17.</param>
    /// <returns>Mốc hết chiếm (không gồm).</returns>
    public static DateTime HeldUntil(DateTime checkOut, bool staying, DateTime businessNow, TimeSpan buffer)
    {
        var to = checkOut + buffer;
        var sysNext = businessNow.Date.AddDays(1);
        return staying && ReservationStockMath.IsOverdue(checkOut, businessNow) && sysNext > to ? sysNext : to;
    }

    /// <summary>
    /// Phòng-đơn <paramref name="holder"/> giữ PHÒNG THẬT chồng khoảng [<paramref name="from"/>, <paramref name="to"/>) — INV-15 / R-06-03-7 kể cả đệm CF-17, MỌI kiểu thuê (khác Tồn: thuê giờ vẫn
    /// chiếm phòng thật). SỬA 2026-12-04 (review độc lập, decisions #106 mục 5): khách Checkin quá hạn giữ phòng tới hết ngày hệ thống (<see cref="HeldUntil(ReservationRoom, DateTime, TimeSpan)"/>),
    /// trước đây chỉ tới giờ trả dự kiến ⇒ Xếp phòng mời / nhận phòng đang có khách. ĐỔI 2026-12-04 theo dev (#107 mục 1, 4): quá hạn ⇔ giờ trả &lt; giờ nghiệp vụ hiện tại (khách trả 12:00,
    /// bây giờ 08:00 ⇒ chiếm như thường, sau 12:00 + đệm phòng đã xếp / bán được); khách THUÊ GIỜ ở quá giờ cũng giữ phòng tới hết ngày hệ thống. Không quá hạn ⇒ y hệt <see cref="ReservationRules.Overlaps"/>.
    /// </summary>
    /// <param name="holder">Phòng-đơn đang giữ phòng (Booked / Checkin).</param>
    /// <param name="from">Giờ nhận của khoảng cần.</param>
    /// <param name="to">Giờ trả của khoảng cần.</param>
    /// <param name="businessNow">Giờ nghiệp vụ hiện tại.</param>
    /// <param name="bufferMinutes">CF-17 (phút).</param>
    /// <returns>true nếu trùng.</returns>
    public static bool HoldsRoom(ReservationRoom holder, DateTime from, DateTime to, DateTime businessNow, int bufferMinutes)
    {
        var buffer = TimeSpan.FromMinutes(Math.Max(bufferMinutes, 0));
        return from < HeldUntil(holder, businessNow, buffer) && holder.CheckInTime < to + buffer;
    }

    /// <summary>Khoảng thời gian của MỘT khoá phòng hiệu lực: các đêm [f, e) ⇒ [f + giờ nhận chuẩn, e + giờ trả chuẩn); khoá mở (không hạn) ⇒ tới <see cref="DateTime.MaxValue"/>; hiệu lực rỗng ⇒ null.</summary>
    /// <param name="block">Khoá phòng.</param>
    /// <param name="systemDate">Ngày hệ thống.</param>
    /// <param name="settings">Giờ chuẩn.</param>
    /// <returns>Khoảng [từ, đến) hoặc null.</returns>
    public static (DateTime From, DateTime To)? BlockSpan(RoomBlock block, DateTime systemDate, ReservationStockSettings settings)
    {
        var effFrom = RoomBlockRules.EffectiveFrom(block.StartDate);
        var effTo = RoomBlockRules.EffectiveTo(block.PlannedEndDate, block.ActualEndDate, systemDate);
        if (effTo is { } end && end <= effFrom)
            return null;   // hiệu lực rỗng không chặn (R-06-03-9)
        var from = effFrom.Date + settings.StdIn.ToTimeSpan();
        if (effTo is not { } stop)
            return (from, DateTime.MaxValue);
        var lastNightEnd = stop.TimeOfDay == TimeSpan.Zero ? stop.Date : stop.Date.AddDays(1);
        var to = lastNightEnd + settings.StdOut.ToTimeSpan();
        return to > from ? (from, to) : null;
    }

    /// <summary>Gộp các khoảng chồng / nối nhau (khoá của CÙNG một phòng chỉ trừ một lần).</summary>
    /// <param name="spans">Các khoảng.</param>
    /// <returns>Khoảng rời nhau, tăng dần.</returns>
    public static List<(DateTime From, DateTime To)> Merge(IEnumerable<(DateTime From, DateTime To)> spans)
    {
        var result = new List<(DateTime From, DateTime To)>();
        foreach (var (from, to) in spans.Where(x => x.To > x.From).OrderBy(x => x.From))
        {
            if (result.Count > 0 && result[^1].To >= from)
                result[^1] = (result[^1].From, to > result[^1].To ? to : result[^1].To);
            else
                result.Add((from, to));
        }

        return result;
    }

    /// <summary>Phần của <paramref name="next"/> KHÔNG nằm trong <paramref name="previous"/> (0–2 khoảng) — đêm / giờ THÊM khi đổi ngày, giờ hoặc gia hạn phòng-đơn.</summary>
    /// <param name="next">Khoảng mới.</param>
    /// <param name="previous">Khoảng cũ.</param>
    /// <returns>Các khoảng thêm.</returns>
    public static List<(DateTime From, DateTime To)> Subtract((DateTime From, DateTime To) next, (DateTime From, DateTime To) previous)
    {
        if (next.To <= next.From)
            return [];
        if (previous.To <= previous.From || previous.To <= next.From || previous.From >= next.To)
            return [next];
        var result = new List<(DateTime From, DateTime To)>();
        if (next.From < previous.From)
            result.Add((next.From, previous.From));
        if (previous.To < next.To)
            result.Add((previous.To, next.To));
        return result;
    }

    /// <summary>
    /// Ranh giới cửa sổ TỪNG ĐÊM của một đơn [nhận, trả) (tooltip «trống từng đêm» — #102 mục 1 / #104): đêm đầu từ GIỜ NHẬN THẬT, đêm i ≥ 1 từ (ngày nhận + i) + giờ nhận chuẩn, đêm cuối tới
    /// GIỜ TRẢ THẬT + đệm ⇒ các cửa sổ phủ kín khoảng của đơn; nhận sớm / trả muộn rơi vào đêm đầu / đêm cuối. Trả về: ranh giới tăng dần (≥ 2 phần tử; trả ≤ nhận ⇒ một thời điểm) và đêm của từng cửa sổ.
    /// </summary>
    /// <param name="checkIn">Giờ nhận.</param>
    /// <param name="checkOut">Giờ trả.</param>
    /// <param name="settings">Giờ chuẩn + đệm.</param>
    /// <returns>(ranh giới, đêm của mỗi cửa sổ).</returns>
    public static (List<DateTime> Bounds, List<DateTime> Nights) NightBounds(DateTime checkIn, DateTime checkOut, ReservationStockSettings settings)
    {
        var end = checkOut + settings.Buffer;
        var bounds = new List<DateTime> { checkIn };
        var nights = new List<DateTime> { checkIn.Date };
        if (end <= checkIn)
            return (bounds, nights);
        var count = Math.Max((checkOut.Date - checkIn.Date).Days, 1);
        for (var i = 1; i < count; i++)
        {
            var at = checkIn.Date.AddDays(i) + settings.StdIn.ToTimeSpan();
            if (at <= bounds[^1] || at >= end)
                continue;
            bounds.Add(at);
            nights.Add(checkIn.Date.AddDays(i));
        }

        bounds.Add(end);
        return (bounds, nights);
    }

    /// <summary>
    /// QUÉT THEO MỐC cho MỘT loại phòng: cửa sổ [bounds[i], bounds[i+1]); mỗi cửa sổ trả thời điểm ít phòng trống nhất. Có <paramref name="demand"/> ⇒ CHỈ xét thời điểm có nhu cầu &gt; 0
    /// và báo thiếu khi nhu cầu &gt; phòng trống (cộng dồn nhu cầu mọi dòng — A-109). Một ranh giới (hoặc đến ≤ từ) ⇒ xét đúng MỘT thời điểm. Tác dụng phụ: không.
    /// </summary>
    /// <param name="totalRooms">Số phòng dùng được của loại.</param>
    /// <param name="blocked">Khoảng khoá (đã gộp theo từng phòng).</param>
    /// <param name="held">Khoảng chiếm của phòng-đơn.</param>
    /// <param name="demand">Nhu cầu (rỗng = chỉ đọc Tồn).</param>
    /// <param name="bounds">Ranh giới cửa sổ tăng dần.</param>
    /// <returns>Mỗi cửa sổ một kết quả.</returns>
    public static List<ReservationStockWindow> Sweep(int totalRooms, IReadOnlyCollection<(DateTime From, DateTime To)> blocked, IReadOnlyCollection<(DateTime From, DateTime To)> held,
        IReadOnlyCollection<ReservationStockSpan> demand, IReadOnlyList<DateTime> bounds)
    {
        var windows = Math.Max(bounds.Count - 1, 1);
        var start = bounds[0];
        var end = bounds.Count > 1 ? bounds[^1] : bounds[0];
        var instant = end <= start;
        var demandOnly = demand.Count > 0;
        var (b, h, d) = (0, 0, 0);
        var events = new List<(DateTime At, int Blocked, int Held, int Demand)>();

        void Add(DateTime from, DateTime to, int kb, int kh, int kd)
        {
            if (to <= from)
                return;
            if (instant)
            {
                if (from <= start && start < to) { b += kb; h += kh; d += kd; }
                return;
            }

            if (to <= start || from >= end)
                return;
            if (from <= start) { b += kb; h += kh; d += kd; }
            else events.Add((from, kb, kh, kd));
            if (to < end)
                events.Add((to, -kb, -kh, -kd));
        }

        foreach (var (from, to) in blocked) Add(from, to, 1, 0, 0);
        foreach (var (from, to) in held) Add(from, to, 0, 1, 0);
        foreach (var span in demand.Where(x => x.Count > 0)) Add(span.From, span.To, 0, 0, span.Count);
        events.Sort((x, y) => x.At.CompareTo(y.At));

        var evaluated = new bool[windows];
        var free = new int[windows];
        var total = new int[windows];
        var holding = new int[windows];
        var requested = new int[windows];
        var shortAt = new DateTime?[windows];

        void Evaluate(int w, DateTime at)
        {
            if (demandOnly && d <= 0)
                return;
            var f = totalRooms - b - h;
            if (!evaluated[w] || f < free[w])
                (free[w], total[w], holding[w]) = (f, totalRooms - b, h);
            evaluated[w] = true;
            requested[w] = Math.Max(requested[w], d);
            if (d > 0 && d > f && shortAt[w] is null)
                shortAt[w] = at;
        }

        if (instant)
            Evaluate(0, start);
        else
        {
            var (at, i, w) = (start, 0, 0);
            while (at < end)
            {
                for (; i < events.Count && events[i].At <= at; i++)
                    (b, h, d) = (b + events[i].Blocked, h + events[i].Held, d + events[i].Demand);
                while (w < windows - 1 && at >= bounds[w + 1])
                    w++;
                Evaluate(w, at);
                var nextEvent = i < events.Count ? events[i].At : end;
                var nextBound = w < windows - 1 ? bounds[w + 1] : end;
                at = nextEvent < nextBound ? nextEvent : nextBound;
            }
        }

        return [.. Enumerable.Range(0, windows).Select(w => new ReservationStockWindow(evaluated[w], total[w], holding[w], free[w], requested[w], shortAt[w] is not null, shortAt[w]))];
    }

    /// <summary>
    /// Hàm làm gì: Tồn từng loại phòng cho đơn [nhận, trả) theo khoảng thời gian (ô Tồn / GetAvailability, phòng trống của Xếp phòng): Tồn = nhỏ nhất theo thời điểm của cả khoảng; kèm Tồn
    /// TỪNG ĐÊM theo cửa sổ <see cref="NightBounds"/> (đêm thắt cổ chai). Tham số: loại phòng (sắp Order rồi Name), phòng dùng được, khoá của các phòng, phòng-đơn đã nạp, khoảng, ngày hệ thống,
    /// giờ chuẩn + đệm. Trả về: mỗi loại một dòng. Tác dụng phụ: không.
    /// </summary>
    /// <param name="types">Loại phòng.</param>
    /// <param name="rooms">Phòng dùng được.</param>
    /// <param name="blocks">Khoá phòng.</param>
    /// <param name="held">Phòng-đơn.</param>
    /// <param name="checkIn">Giờ nhận.</param>
    /// <param name="checkOut">Giờ trả.</param>
    /// <param name="businessNow">Giờ nghiệp vụ hiện tại (ngày hệ thống + giờ đồng hồ — #107 mục 1).</param>
    /// <param name="settings">Giờ chuẩn + đệm.</param>
    /// <returns>Tồn từng loại.</returns>
    public static List<ReservationAvailabilityDTO> ByWindow(IEnumerable<RoomType> types, IEnumerable<Room> rooms, IEnumerable<RoomBlock> blocks, IEnumerable<ReservationRoom> held,
        DateTime checkIn, DateTime checkOut, DateTime businessNow, ReservationStockSettings settings)
    {
        var (bounds, nights) = NightBounds(checkIn, checkOut, settings);
        var shape = Shape(types, rooms, blocks, held, businessNow, settings);
        var result = new List<ReservationAvailabilityDTO>();
        foreach (var type in shape.Types)
        {
            var windows = Sweep(shape.Total(type.Id), shape.Blocked(type.Id), shape.Held(type.Id), [], bounds);
            var worst = windows.Select((w, i) => (w, i)).OrderBy(x => x.w.Available).First().w;   // OrderBy ổn định ⇒ đêm SỚM NHẤT trong các đêm ít trống nhất (như GetByRoomTypeAsync)
            result.Add(new ReservationAvailabilityDTO
            {
                RoomTypeId = type.Id, RoomTypeName = type.Name, GuestNumber = type.GuestNumber, IsNonLodging = type.IsNonLodging, TotalRooms = worst.TotalRooms, HeldRooms = worst.HeldRooms, Available = worst.Available,
                Nights = [.. windows.Select((w, i) => new ReservationStockNightDTO { Night = nights[Math.Min(i, nights.Count - 1)], TotalRooms = w.TotalRooms, Available = w.Available })],
            });
        }

        return result;
    }

    /// <summary>
    /// Hàm làm gì: kiểm NHU CẦU của một loại phòng (cộng dồn mọi dòng — A-109) theo khoảng thời gian: thiếu khi ở một thời điểm nhu cầu &gt; phòng trống. Tham số: loại, phòng, khoá, phòng-đơn,
    /// nhu cầu, ngày hệ thống, giờ chuẩn + đệm. Trả về: kết quả quét trên [từ nhỏ nhất, đến lớn nhất) của nhu cầu (chỉ thời điểm có nhu cầu). Tác dụng phụ: không.
    /// </summary>
    /// <param name="type">Loại phòng (null ⇒ không còn ⇒ 0 phòng).</param>
    /// <param name="rooms">Phòng dùng được.</param>
    /// <param name="blocks">Khoá phòng.</param>
    /// <param name="held">Phòng-đơn.</param>
    /// <param name="demand">Nhu cầu.</param>
    /// <param name="businessNow">Giờ nghiệp vụ hiện tại (ngày hệ thống + giờ đồng hồ — #107 mục 1).</param>
    /// <param name="settings">Giờ chuẩn + đệm.</param>
    /// <returns>Kết quả quét.</returns>
    public static ReservationStockWindow Demand(RoomType? type, IEnumerable<Room> rooms, IEnumerable<RoomBlock> blocks, IEnumerable<ReservationRoom> held,
        IReadOnlyCollection<ReservationStockSpan> demand, DateTime businessNow, ReservationStockSettings settings)
    {
        var spans = demand.Where(x => x.To > x.From && x.Count > 0).ToList();
        if (spans.Count == 0)
            return new ReservationStockWindow(false, 0, 0, 0, 0, false, null);
        List<DateTime> bounds = [spans.Min(x => x.From), spans.Max(x => x.To)];
        if (type is null)
            return Sweep(0, [], [], spans, bounds)[0];
        var shape = Shape([type], rooms, blocks, held, businessNow, settings);
        return Sweep(shape.Total(type.Id), shape.Blocked(type.Id), shape.Held(type.Id), spans, bounds)[0];
    }

    /// <summary>
    /// Hàm làm gì (ĐỀ BÀI «tồn phòng» 2026-12-26 — F-02-05 R-02-05-10 / R-02-05-14, F-02-06 R-02-06-13, F-06-03 R-06-03-18 mục d): kiểm các lệnh làm GIẢM phòng bán (ngừng sử dụng / xoá / đổi loại phòng, khoá phòng) có làm một loại phòng
    /// THIẾU chỗ cho các đơn đã đặt không — cùng phép tính Tồn của <see cref="Sweep"/> / <c>Shape</c> với lệnh tạo đơn (KHÔNG có phép tính tồn thứ hai). Hình TRƯỚC = Tồn hiện tại; hình SAU = bỏ các phòng ngừng / đổi loại khỏi tập phòng,
    /// bỏ khỏi tập phòng-đơn các phòng-đơn đã xếp vào phòng đổi loại (đơn đi theo phòng sang loại khác), thêm các khoá sắp ghi. Với mỗi loại bị ảnh hưởng (loại hiện tại của phòng bị bớt / đổi loại + loại của phòng nhận khoá mới + loại ĐÃ ĐẶT của phòng-đơn đang xếp vào phòng bị bớt):
    /// tồn(t) = tổng phòng − số khoảng khoá phủ t − số khoảng chiếm phủ t, xét tại <paramref name="businessNow"/> và mọi mốc <c>From</c> / <c>To</c> (sau <paramref name="businessNow"/>, khác <see cref="DateTime.MaxValue"/>) của khoảng khoá / khoảng chiếm ở CẢ hai hình;
    /// mốc «thiếu» ⇔ tồnSau(t) &lt; 0 VÀ tồnSau(t) &lt; tồnTrước(t) (không trách thay đổi cho chỗ đã thiếu sẵn). Tham số: loại phòng (kể cả loại Ngừng), phòng của Tồn TRƯỚC thay đổi (đang Sử dụng, khu vực loại Hotel), mọi khoá của các phòng đó,
    /// phòng-đơn có thể giữ chỗ, thay đổi, giờ nghiệp vụ hiện tại, giờ chuẩn + đệm. Trả về: mỗi loại thiếu một mục (theo Order rồi Name): <c>FirstShortAt</c> = mốc thiếu sớm nhất, <c>ShortBy</c> = −tồnSau lớn nhất trên các mốc thiếu; rỗng = không loại nào thiếu.
    /// Phòng trong thay đổi mà không thuộc tập phòng của Tồn ⇒ bỏ qua (không ảnh hưởng Tồn). Tác dụng phụ: không (không đọc đồng hồ, không đọc dữ liệu).
    /// </summary>
    /// <param name="types">Loại phòng (kể cả loại đã Ngừng).</param>
    /// <param name="rooms">Phòng của Tồn TRƯỚC thay đổi.</param>
    /// <param name="blocks">Khoá của các phòng đó.</param>
    /// <param name="held">Phòng-đơn có thể giữ chỗ (Booked / Checkin, chưa lọc kiểu thuê).</param>
    /// <param name="change">Thay đổi làm giảm phòng bán.</param>
    /// <param name="businessNow">Giờ nghiệp vụ hiện tại.</param>
    /// <param name="settings">Giờ chuẩn + đệm.</param>
    /// <returns>Các loại phòng bị thiếu.</returns>
    public static List<ReservationSupplyShortage> SupplyCut(IEnumerable<RoomType> types, IEnumerable<Room> rooms, IEnumerable<RoomBlock> blocks, IEnumerable<ReservationRoom> held,
        ReservationSupplyChange change, DateTime businessNow, ReservationStockSettings settings)
    {
        var typeList = types.ToList();
        var roomList = rooms.ToList();
        var blockList = blocks.ToList();
        var heldList = held.ToList();
        var roomById = roomList.GroupBy(x => x.Id).ToDictionary(g => g.Key, g => g.First());
        var removed = change.RemovedRoomIds.Where(roomById.ContainsKey).ToHashSet();
        var retyped = change.RetypedRoomIds.Where(roomById.ContainsKey).ToHashSet();
        var added = change.AddedBlocks.Where(x => roomById.ContainsKey(x.RoomId)).ToList();
        // Loại bị ảnh hưởng gồm cả loại ĐÃ ĐẶT của phòng-đơn đang xếp vào phòng bị BỚT: đơn đặt loại B xếp ở phòng loại A, bớt phòng A ⇒ đơn rơi về loại B (StockTypeOf) ⇒ chính loại B có thể thiếu.
        var affected = removed.Concat(retyped).Select(id => roomById[id].RoomTypeId).Concat(added.Select(x => roomById[x.RoomId].RoomTypeId))
            .Concat(heldList.Where(x => x.RoomId is { } assigned && removed.Contains(assigned)).Select(x => x.RoomTypeId)).ToHashSet();
        if (affected.Count == 0)
            return [];

        var before = Shape(typeList, roomList, blockList, heldList, businessNow, settings);
        var after = Shape(typeList, roomList.Where(x => !removed.Contains(x.Id) && !retyped.Contains(x.Id)), blockList.Concat(added),
            heldList.Where(x => x.RoomId is null || !retyped.Contains(x.RoomId.Value)), businessNow, settings);   // đơn xếp vào phòng đổi loại đi theo phòng; đơn xếp vào phòng ngừng / xoá rơi về loại đã đặt (StockTypeOf)

        var result = new List<ReservationSupplyShortage>();
        foreach (var type in before.Types.Where(x => affected.Contains(x.Id)))
        {
            var points = before.Blocked(type.Id).Concat(before.Held(type.Id)).Concat(after.Blocked(type.Id)).Concat(after.Held(type.Id))
                .SelectMany(x => new[] { x.From, x.To })
                .Where(x => x > businessNow && x != DateTime.MaxValue)
                .Append(businessNow).Distinct().Order().ToList();
            List<DateTime> bounds = [.. points, points[^1].AddTicks(1)];   // cửa sổ i = [mốc i, mốc i + 1): không có mốc nào nằm trong cửa sổ ⇒ tồn của cửa sổ = tồn tại mốc i
            var stockBefore = Sweep(before.Total(type.Id), before.Blocked(type.Id), before.Held(type.Id), [], bounds);
            var stockAfter = Sweep(after.Total(type.Id), after.Blocked(type.Id), after.Held(type.Id), [], bounds);
            var shortAt = Enumerable.Range(0, points.Count).Where(i => stockAfter[i].Available < 0 && stockAfter[i].Available < stockBefore[i].Available).ToList();
            if (shortAt.Count > 0)
                result.Add(new ReservationSupplyShortage(type.Id, type.Name, points[shortAt[0]], shortAt.Max(i => -stockAfter[i].Available)));
        }

        return result;
    }

    /// <summary>
    /// Loại phòng mà Tồn ĐẾM một phòng-đơn (R-06-03-15, R-06-06-28): loại của PHÒNG đã xếp nếu phòng đó thuộc tập phòng của Tồn (<paramref name="roomTypeByRoomId"/> — phòng đang Sử dụng ở khu vực loại Hotel),
    /// không thì loại đã đặt. MỘT nguồn cho phép quét Tồn (<c>Shape</c>) và cho lệnh Đổi phòng (R-06-06-34 — so loại này với loại đích để biết loại đích có giữ THÊM phòng-đơn không). Hàm thuần.
    /// </summary>
    /// <param name="room">Phòng-đơn.</param>
    /// <param name="roomTypeByRoomId">Loại phòng theo Id của các phòng thuộc tập Tồn.</param>
    /// <returns>Id loại phòng.</returns>
    public static int StockTypeOf(ReservationRoom room, IReadOnlyDictionary<int, int> roomTypeByRoomId)
        => room.RoomId is { } id && roomTypeByRoomId.TryGetValue(id, out var actual) ? actual : room.RoomTypeId;

    /// <summary>Phòng / khoá / phòng-đơn theo loại (loại của phòng-đơn theo <see cref="StockTypeOf"/> — như Tồn theo đêm).
    /// Khoá phòng theo NGÀY hệ thống (phần ngày của <paramref name="businessNow"/>); quá hạn của phòng-đơn theo GIỜ nghiệp vụ (#107 mục 1).</summary>
    private static StockShape Shape(IEnumerable<RoomType> types, IEnumerable<Room> rooms, IEnumerable<RoomBlock> blocks, IEnumerable<ReservationRoom> held, DateTime businessNow,
        ReservationStockSettings settings)
    {
        var systemDate = businessNow.Date;
        var ordered = types.OrderBy(x => x.Order).ThenBy(x => x.Name).ToList();
        var roomList = rooms.ToList();
        var roomType = roomList.ToDictionary(x => x.Id, x => x.RoomTypeId);
        var totals = roomList.GroupBy(x => x.RoomTypeId).ToDictionary(g => g.Key, g => g.Count());
        var blocked = blocks.Where(x => roomType.ContainsKey(x.RoomId)).GroupBy(x => x.RoomId)
            .SelectMany(g => Merge(g.Select(x => BlockSpan(x, systemDate, settings)).Where(x => x is not null).Select(x => x!.Value)).Select(s => (Type: roomType[g.Key], Span: s)))
            .GroupBy(x => x.Type).ToDictionary(g => g.Key, g => g.Select(x => x.Span).ToList());
        var holding = held.Select(x => (Type: StockTypeOf(x, roomType), Span: HeldSpan(x, businessNow, settings.Buffer)))
            .Where(x => x.Span is not null).GroupBy(x => x.Type).ToDictionary(g => g.Key, g => g.Select(x => x.Span!.Value).ToList());
        return new StockShape(ordered, totals, blocked, holding);
    }

    /// <summary>Dữ liệu đã chia theo loại phòng cho một lượt quét.</summary>
    private sealed record StockShape(List<RoomType> Types, Dictionary<int, int> Totals, Dictionary<int, List<(DateTime From, DateTime To)>> BlockedByType,
        Dictionary<int, List<(DateTime From, DateTime To)>> HeldByType)
    {
        public int Total(int typeId) => Totals.GetValueOrDefault(typeId);

        public List<(DateTime From, DateTime To)> Blocked(int typeId) => BlockedByType.GetValueOrDefault(typeId) ?? [];

        public List<(DateTime From, DateTime To)> Held(int typeId) => HeldByType.GetValueOrDefault(typeId) ?? [];
    }
}
