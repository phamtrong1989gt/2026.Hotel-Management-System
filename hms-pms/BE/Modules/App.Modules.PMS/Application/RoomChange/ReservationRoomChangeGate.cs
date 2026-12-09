using System.Globalization;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;

namespace App.Modules.PMS.Application.RoomChange;

/// <summary>
/// Bản THẬT của <see cref="IRoomChangeGate"/> (GATE-08; MOD-06 · F-06-03 R-06-03-18, dev 2026-12-09 «toàn vẹn danh mục»): đọc phòng-đơn của khách sạn đang mở để chặn / cảnh báo khi ĐỔI LOẠI PHÒNG, NGỪNG SỬ DỤNG hoặc KHOÁ phòng. CHỈ ĐỌC, không ghi.
/// <para>[Rule] Phòng-đơn Checkin ⇒ vướng mức Chặn «Phòng [mã phòng] đang có khách (đơn [BookingReference])»; phòng-đơn Booked giao khoảng xét ⇒ Cảnh báo «Phòng [mã phòng] có đơn [BookingReference] từ [ngày nhận] đến [ngày trả] trùng khoảng xét».
/// Với KHOÁ phòng, Checkin mà khoá bắt đầu từ ngày trả trở đi (kể cả đã quá hạn) chỉ là Cảnh báo «… đang có khách, dự kiến trả ngày [ngày trả] (đơn [BookingReference])». Khoảng xét: khoá = [ngày bắt đầu, ngày cuối dự kiến + 1) (cuối trống = vô hạn); đổi loại / ngừng sử dụng = [ngày hệ thống, vô hạn).</para>
/// <para>[Rule] Phòng-đơn Booked chiếm [ngày nhận, ngày trả) (thuê giờ: đúng ngày nhận); chỉ xét đơn còn ngày trả sau ngày hệ thống; nhiều phòng-đơn của CÙNG một đơn trên cùng phòng gộp thành MỘT dòng (từ ngày nhận nhỏ nhất đến ngày trả lớn nhất).
/// Ngày hệ thống lấy từ <see cref="ITimeSystemRepository.GetBusinessDateAsync"/> của khách sạn, KHÔNG đồng hồ máy; chưa có ngày hệ thống ⇒ NÉM lỗi để dịch vụ coi MỌI phòng là Chặn «Không kiểm tra được phòng này; hãy thử lại» (R-02-05-10, R-02-06-14).
/// Mọi repository đọc đều có phạm vi khách sạn: ngữ cảnh khách sạn rỗng ⇒ NÉM (fail-closed), phòng-đơn / đơn / phòng của khách sạn khác không bao giờ vào kết quả.
/// Lưu ý: fail-closed chỉ nói về PHẠM VI ĐỌC, không phải về danh sách phòng gửi vào — Id phòng không thuộc khách sạn đang mở (không thấy dòng nào, hoặc chỉ thấy một phần) bị BỎ QUA, không có mục kết quả ⇒ coi là Hợp lệ (<c>AllValid</c> khi không thấy phòng nào).
/// An toàn vì dịch vụ gọi cổng (Room, RoomBlock) đã nạp từng phòng bằng repository có phạm vi TRƯỚC khi gọi — phòng của khách sạn khác bị chặn 403 ở đó, không bao giờ tới cổng; cổng KHÔNG tự thay lớp chặn đó.</para>
/// </summary>
public sealed class ReservationRoomChangeGate : IRoomChangeGate
{
    private readonly IReservationRoomRepository _stays;
    private readonly IReservationRepository _reservations;
    private readonly IRoomRepository _rooms;
    private readonly ITimeSystemRepository _timeSystem;

    /// <summary>Hàm làm gì: khởi tạo cổng thật. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="stays">Phòng-đơn (có phạm vi khách sạn).</param>
    /// <param name="reservations">Đơn đặt phòng (lấy mã đặt phòng).</param>
    /// <param name="rooms">Phòng (lấy mã phòng, chỉ phòng của khách sạn đang mở).</param>
    /// <param name="timeSystem">Ngày hệ thống của khách sạn.</param>
    public ReservationRoomChangeGate(
        IReservationRoomRepository stays,
        IReservationRepository reservations,
        IRoomRepository rooms,
        ITimeSystemRepository timeSystem)
    {
        _stays = stays;
        _reservations = reservations;
        _rooms = rooms;
        _timeSystem = timeSystem;
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Phòng đang Checkin ⇒ Chặn (không có khoảng khoá nên luôn chặn); phòng-đơn Booked giao [ngày hệ thống, vô hạn) ⇒ Cảnh báo gộp theo đơn. Loại thay đổi (đổi loại / ngừng sử dụng) cùng một luật.</remarks>
    public async Task<RoomGateResult> CheckAsync(IReadOnlyCollection<int> roomIds, ERoomChangeKind kind, CancellationToken ct = default)
    {
        var data = await LoadAsync(roomIds, ct);
        if (data is null)
            return RoomGateResult.AllValid();

        var items = new List<RoomGateItem>();
        foreach (var (roomId, code) in data.RoomCodes)
        {
            var blocked = data.CheckinOrders(roomId)
                .Select(o => BlockedLine(code, o.Reference))
                .ToList();
            if (blocked.Count > 0)
            {
                items.Add(new RoomGateItem(roomId, ERoomGateVerdict.Blocked, string.Join("; ", blocked)));
                continue;
            }

            var warnings = data.BookedOrders(roomId, data.SystemDate, null)
                .Select(o => BookedLine(code, o))
                .ToList();
            if (warnings.Count > 0)
                items.Add(new RoomGateItem(roomId, ERoomGateVerdict.Warning, string.Join("; ", warnings)));
        }
        return new RoomGateResult(items);
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Checkin mà khoá bắt đầu TRƯỚC ngày trả ⇒ Chặn; bắt đầu từ ngày trả trở đi (kể cả quá hạn) ⇒ Cảnh báo nêu ngày trả; Booked giao [ngày bắt đầu, ngày cuối dự kiến + 1) ⇒ Cảnh báo, MỖI đơn một dòng trong <see cref="RoomBlockGateItem.Orders"/>.</remarks>
    public async Task<RoomBlockGateResult> CheckBlockAsync(IReadOnlyCollection<int> roomIds, DateTime startDate, DateTime? plannedEndDate, CancellationToken ct = default)
    {
        var data = await LoadAsync(roomIds, ct);
        if (data is null)
            return RoomBlockGateResult.AllValid();

        var blockFrom = startDate.Date;
        DateTime? blockTo = plannedEndDate?.Date.AddDays(1);   // nửa mở: ngày cuối dự kiến tính cả ngày đó; trống = không giới hạn

        var items = new List<RoomBlockGateItem>();
        foreach (var (roomId, code) in data.RoomCodes)
        {
            var blocked = new List<string>();
            var warnings = new List<RoomBlockOrderWarning>();

            foreach (var order in data.CheckinOrders(roomId))
            {
                // Khoá bắt đầu trước ngày trả ⇒ Chặn; từ ngày trả trở đi (kể cả khách đã quá hạn trả) ⇒ Cảnh báo kèm ngày trả.
                if (blockFrom < order.To)
                    blocked.Add(BlockedLine(code, order.Reference));
                else
                    warnings.Add(new RoomBlockOrderWarning(order.Reference, order.From, order.To, ReturnWarningLine(code, order)));
            }

            if (blocked.Count > 0)
            {
                items.Add(new RoomBlockGateItem(roomId, ERoomGateVerdict.Blocked, string.Join("; ", blocked)));
                continue;
            }

            foreach (var order in data.BookedOrders(roomId, blockFrom, blockTo))
                warnings.Add(new RoomBlockOrderWarning(order.Reference, order.From, order.To, BookedLine(code, order)));

            if (warnings.Count > 0)
                items.Add(new RoomBlockGateItem(roomId, ERoomGateVerdict.Warning, null, warnings.OrderBy(w => w.FromDate).ThenBy(w => w.ReservationCode, StringComparer.Ordinal).ToList()));
        }
        return new RoomBlockGateResult(items);
    }

    /// <summary>
    /// Hàm làm gì: nạp dữ liệu cho một lần kiểm — ngày hệ thống, phòng của khách sạn đang mở (mã phòng), phòng-đơn Booked / Checkin của các phòng đó và mã đặt phòng của các đơn. Chưa có ngày hệ thống ⇒ NÉM <see cref="InvalidOperationException"/>.
    /// Tham số: <paramref name="roomIds"/> — các phòng; <paramref name="ct"/> — token huỷ. Trả về: dữ liệu, hoặc <c>null</c> khi không có phòng nào để kiểm (danh sách rỗng, hoặc không Id nào thuộc khách sạn đang mở — người gọi coi là Hợp lệ, xem ghi chú ở đầu lớp); Id không thuộc khách sạn đang mở trong một danh sách lẫn lộn bị bỏ qua. Tác dụng phụ: bốn lần đọc CSDL (không ghi).
    /// </summary>
    /// <param name="roomIds">Các Id phòng cần kiểm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Dữ liệu đã nạp hoặc null.</returns>
    private async Task<GateData?> LoadAsync(IReadOnlyCollection<int> roomIds, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(roomIds);
        var ids = roomIds.Distinct().ToList();
        if (ids.Count == 0)
            return null;

        var systemDate = (await _timeSystem.GetBusinessDateAsync(ct))?.Date
            ?? throw new InvalidOperationException("Khách sạn chưa có ngày hệ thống — không kiểm tra được phòng (GATE-08).");

        var rooms = await _rooms.GetAllAsync(x => ids.Contains(x.Id), ct);   // chỉ phòng của khách sạn đang mở
        if (rooms.Count == 0)
            return null;
        var roomCodes = rooms.OrderBy(x => x.Id).ToDictionary(x => x.Id, x => x.Code);
        var roomIdList = roomCodes.Keys.ToList();

        var stays = await _stays.GetAllAsync(x => x.RoomId != null && roomIdList.Contains(x.RoomId.Value)
            && (x.Status == EReservationRoomStatus.Booked || x.Status == EReservationRoomStatus.Checkin), ct);
        var reservationIds = stays.Select(x => x.ReservationId).Distinct().ToList();
        var references = reservationIds.Count == 0
            ? new Dictionary<int, string>()
            : (await _reservations.GetByIdsAsync(reservationIds, ct)).ToDictionary(x => x.Id, x => x.BookingReference);

        return new GateData(systemDate, roomCodes, stays, references);
    }

    /// <summary>Hàm làm gì: dòng Chặn «Phòng [mã phòng] đang có khách (đơn [BookingReference])» (R-06-03-18 a).</summary>
    private static string BlockedLine(string roomCode, string reference) => $"Phòng {roomCode} đang có khách (đơn {reference})";

    /// <summary>Hàm làm gì: dòng Cảnh báo «Phòng [mã phòng] đang có khách, dự kiến trả ngày [ngày trả] (đơn [BookingReference])» (R-06-03-18 a).</summary>
    private static string ReturnWarningLine(string roomCode, OrderSpan order) => $"Phòng {roomCode} đang có khách, dự kiến trả ngày {Display(order.To)} (đơn {order.Reference})";

    /// <summary>Hàm làm gì: dòng Cảnh báo «Phòng [mã phòng] có đơn [BookingReference] từ [ngày nhận] đến [ngày trả] trùng khoảng xét» (R-06-03-18 b).</summary>
    private static string BookedLine(string roomCode, OrderSpan order) => $"Phòng {roomCode} có đơn {order.Reference} từ {Display(order.From)} đến {Display(order.To)} trùng khoảng xét";

    /// <summary>Hàm làm gì: ngày thành chữ <c>dd/MM/yyyy</c>.</summary>
    private static string Display(DateTime date) => date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);

    /// <summary>Một đơn trên một phòng sau khi gộp các phòng-đơn: mã đặt phòng, ngày nhận nhỏ nhất, ngày trả lớn nhất (ngày hiển thị).</summary>
    private sealed record OrderSpan(string Reference, DateTime From, DateTime To);

    /// <summary>Dữ liệu một lần kiểm đã nạp và các phép lọc theo phòng.</summary>
    private sealed class GateData
    {
        private readonly IReadOnlyList<ReservationRoom> _stays;
        private readonly IReadOnlyDictionary<int, string> _references;

        public GateData(DateTime systemDate, IReadOnlyDictionary<int, string> roomCodes, IReadOnlyList<ReservationRoom> stays, IReadOnlyDictionary<int, string> references)
        {
            SystemDate = systemDate;
            RoomCodes = roomCodes;
            _stays = stays;
            _references = references;
        }

        /// <summary>Ngày hệ thống của khách sạn (00:00).</summary>
        public DateTime SystemDate { get; }

        /// <summary>Phòng của khách sạn đang mở: Id → mã phòng (theo Id tăng).</summary>
        public IReadOnlyDictionary<int, string> RoomCodes { get; }

        /// <summary>Các đơn đang Checkin trên phòng (gộp theo đơn); ngày trả = ngày của giờ trả dự kiến lớn nhất, kể cả khi đã quá hạn.</summary>
        public IEnumerable<OrderSpan> CheckinOrders(int roomId)
            => Merge(_stays.Where(s => s.RoomId == roomId && s.Status == EReservationRoomStatus.Checkin))
                .OrderBy(o => o.From).ThenBy(o => o.Reference, StringComparer.Ordinal);

        /// <summary>
        /// Các đơn Booked trên phòng giao khoảng [<paramref name="from"/>, <paramref name="to"/>) (to trống = vô hạn), CÒN ngày trả sau ngày hệ thống, gộp theo đơn.
        /// Phòng-đơn Booked chiếm [ngày nhận, ngày trả); thuê giờ chiếm đúng ngày nhận; ngày trả ≤ ngày nhận thì chiếm ngày nhận (cùng cách tính của sơ đồ phòng, R-05-01-33).
        /// </summary>
        public IEnumerable<OrderSpan> BookedOrders(int roomId, DateTime from, DateTime? to)
            => Merge(_stays.Where(s => s.RoomId == roomId && s.Status == EReservationRoomStatus.Booked && Overlaps(s, from, to)))
                .OrderBy(o => o.From).ThenBy(o => o.Reference, StringComparer.Ordinal);

        private bool Overlaps(ReservationRoom stay, DateTime from, DateTime? to)
        {
            var (spanFrom, spanTo) = Span(stay);
            return spanTo > SystemDate && spanTo > from && (to is null || spanFrom < to.Value);
        }

        private IEnumerable<OrderSpan> Merge(IEnumerable<ReservationRoom> stays)
            => stays.GroupBy(s => s.ReservationId).Select(g => new OrderSpan(
                _references.TryGetValue(g.Key, out var reference) ? reference : $"#{g.Key}",
                g.Min(s => s.CheckInTime.Date),
                g.Max(s => ShownEnd(s))));

        private static (DateTime From, DateTime To) Span(ReservationRoom stay)
        {
            var from = stay.CheckInTime.Date;
            if (stay.RentalType == ERentalType.Hour)
                return (from, from.AddDays(1));
            var to = stay.CheckOutTime.Date;
            return (from, to > from ? to : from.AddDays(1));
        }

        private static DateTime ShownEnd(ReservationRoom stay)
        {
            var from = stay.CheckInTime.Date;
            var to = stay.CheckOutTime.Date;
            return to > from ? to : from;
        }
    }
}
