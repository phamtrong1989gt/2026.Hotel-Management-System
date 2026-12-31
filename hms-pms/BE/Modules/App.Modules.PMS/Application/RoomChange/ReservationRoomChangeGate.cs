using System.Globalization;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;

namespace App.Modules.PMS.Application.RoomChange;

/// <summary>
/// Bản THẬT của <see cref="IRoomChangeGate"/> (GATE-08; MOD-06 · F-06-03 R-06-03-18, dev 2026-12-09 «toàn vẹn danh mục»): đọc phòng-đơn của khách sạn đang mở để chặn / cảnh báo khi ĐỔI LOẠI PHÒNG, NGỪNG SỬ DỤNG hoặc KHOÁ phòng. CHỈ ĐỌC, không ghi.
/// <para>[Rule] Phòng-đơn Checkin ⇒ vướng mức Chặn «Phòng [mã phòng] đang có khách (đơn [BookingReference])»; phòng-đơn Booked giao khoảng xét ⇒ Cảnh báo «Phòng [mã phòng] có đơn [BookingReference] từ [ngày nhận] đến [ngày trả]» (khoá phòng thêm «… trùng với thời gian khoá»).
/// Với KHOÁ phòng, Checkin mà khoá bắt đầu từ ngày trả trở đi (kể cả đã quá hạn) chỉ là Cảnh báo «… đang có khách, dự kiến trả ngày [ngày trả] (đơn [BookingReference])». Khoảng xét: khoá = [ngày bắt đầu, ngày cuối dự kiến + 1) (cuối trống = vô hạn); đổi loại / ngừng sử dụng = [ngày hệ thống, vô hạn).</para>
/// <para>[Rule] Phòng-đơn Booked chiếm [ngày nhận, ngày trả) (thuê giờ: đúng ngày nhận); chỉ xét đơn còn ngày trả sau ngày hệ thống; nhiều phòng-đơn của CÙNG một đơn trên cùng phòng gộp thành MỘT dòng (từ ngày nhận nhỏ nhất đến ngày trả lớn nhất).
/// Ngày hệ thống lấy từ <see cref="ITimeSystemRepository.GetBusinessDateAsync"/> của khách sạn, KHÔNG đồng hồ máy; chưa có ngày hệ thống ⇒ NÉM lỗi để dịch vụ coi MỌI phòng là Chặn «Không kiểm tra được phòng này; hãy thử lại» (R-02-05-10, R-02-06-14).
/// Mọi repository đọc đều có phạm vi khách sạn: ngữ cảnh khách sạn rỗng ⇒ NÉM (fail-closed), phòng-đơn / đơn / phòng của khách sạn khác không bao giờ vào kết quả.
/// Lưu ý: fail-closed chỉ nói về PHẠM VI ĐỌC, không phải về danh sách phòng gửi vào — Id phòng không thuộc khách sạn đang mở (không thấy dòng nào, hoặc chỉ thấy một phần) bị BỎ QUA, không có mục kết quả ⇒ coi là Hợp lệ (<c>AllValid</c> khi không thấy phòng nào).
/// An toàn vì dịch vụ gọi cổng (Room, RoomBlock) đã nạp từng phòng bằng repository có phạm vi TRƯỚC khi gọi — phòng của khách sạn khác bị chặn 403 ở đó, không bao giờ tới cổng; cổng KHÔNG tự thay lớp chặn đó.</para>
/// <para>[Rule] Từ 2026-12-26 (đề bài «tồn phòng», dev «ok làm theo mặc định»; R-02-05-10, R-02-06-13, R-06-03-18 mục d): sau luật từng phòng ở trên, các phòng KHÔNG bị Chặn còn đi qua MỘT hàm kiểm tồn theo loại phòng
/// (<see cref="IReservationAvailability.CheckSupplyCutAsync"/>, cùng phép quét Tồn theo thời gian với lệnh tạo đơn). Ngừng sử dụng / đổi loại làm loại phòng thiếu chỗ cho đơn đã đặt ⇒ MỌI phòng của loại đó trong tập là Chặn (thay cả dòng Cảnh báo cũ);
/// khoá phòng làm loại phòng thiếu chỗ ⇒ vẫn là Cảnh báo (phòng hỏng thật vẫn phải khoá được) kèm một ghi chú thiếu tồn (<see cref="RoomBlockGateItem.Notes"/>). Lỗi của hàm kiểm tồn (kể cả chưa có ngày hệ thống) nổi lên để dịch vụ coi MỌI phòng là Chặn.
/// Hàm kiểm tồn CHỈ đúng khi nơi gọi đã giữ khoá tồn của khách sạn (<c>IRoomStockLock</c>) trong giao dịch đang mở.</para>
/// </summary>
public sealed class ReservationRoomChangeGate : IRoomChangeGate
{
    private readonly IReservationRoomRepository _stays;
    private readonly IReservationRepository _reservations;
    private readonly IRoomRepository _rooms;
    private readonly ITimeSystemRepository _timeSystem;
    private readonly IReservationAvailability _availability;
    private readonly IHotelRepository _hotels;
    private readonly IHotelContext _hotelContext;

    /// <summary>Hàm làm gì: khởi tạo cổng thật. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="stays">Phòng-đơn (có phạm vi khách sạn).</param>
    /// <param name="reservations">Đơn đặt phòng (lấy mã đặt phòng).</param>
    /// <param name="rooms">Phòng (lấy mã phòng, chỉ phòng của khách sạn đang mở).</param>
    /// <param name="timeSystem">Ngày hệ thống của khách sạn.</param>
    /// <param name="availability">VW-02 — hàm kiểm tồn khi giảm phòng bán.</param>
    /// <param name="hotels">Repository khách sạn (giờ chuẩn + đệm dọn của Tồn).</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn của request.</param>
    public ReservationRoomChangeGate(
        IReservationRoomRepository stays,
        IReservationRepository reservations,
        IRoomRepository rooms,
        ITimeSystemRepository timeSystem,
        IReservationAvailability availability,
        IHotelRepository hotels,
        IHotelContext hotelContext)
    {
        _stays = stays;
        _reservations = reservations;
        _rooms = rooms;
        _timeSystem = timeSystem;
        _availability = availability;
        _hotels = hotels;
        _hotelContext = hotelContext;
    }

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] Phòng đang Checkin ⇒ Chặn (không có khoảng khoá nên luôn chặn); phòng-đơn Booked giao [ngày hệ thống, vô hạn) ⇒ Cảnh báo gộp theo đơn. Loại thay đổi (đổi loại / ngừng sử dụng) cùng một luật.
    /// Phòng KHÔNG bị Chặn (đang Sử dụng) còn qua kiểm tồn theo loại: loại phòng thiếu ⇒ mọi phòng của loại đó trong tập (chưa bị Chặn) là Chặn «Loại phòng [tên loại] không còn đủ phòng cho các đơn đã đặt: thiếu [n] phòng từ ngày [dd/MM/yyyy]»; phòng đang Checkin không vào tập tính.
    /// </remarks>
    public async Task<RoomGateResult> CheckAsync(IReadOnlyCollection<int> roomIds, ERoomChangeKind kind, CancellationToken ct = default)
    {
        var data = await LoadAsync(roomIds, ct);
        if (data is null)
            return RoomGateResult.AllValid();

        var items = new Dictionary<int, RoomGateItem>();
        var cut = new List<int>();   // phòng đang Sử dụng KHÔNG bị Chặn sau luật từng phòng — tập đưa vào hàm kiểm tồn
        foreach (var (roomId, code) in data.RoomCodes)
        {
            var blocked = data.CheckinOrders(roomId)
                .Select(o => BlockedLine(code, o.Reference))
                .ToList();
            if (blocked.Count > 0)
            {
                items[roomId] = new RoomGateItem(roomId, ERoomGateVerdict.Blocked, string.Join("; ", blocked));
                continue;
            }

            var warnings = data.BookedOrders(roomId, data.SystemDate, null)
                .Select(o => BookedLine(code, o))
                .ToList();
            if (warnings.Count > 0)
                items[roomId] = new RoomGateItem(roomId, ERoomGateVerdict.Warning, string.Join("; ", warnings));
            if (data.IsActive(roomId))
                cut.Add(roomId);
        }

        if (cut.Count > 0)
        {
            var change = kind == ERoomChangeKind.ChangeRoomType ? new ReservationSupplyChange([], cut, []) : new ReservationSupplyChange(cut, [], []);
            // Phòng bị chặn vì một loại thiếu: phòng CỦA loại đó; với ngừng sử dụng / xoá thêm phòng đang có phòng-đơn đã xếp mà loại ĐÃ ĐẶT là loại thiếu (đơn rơi về loại đã đặt — đơn đặt loại B xếp ở phòng loại A).
            // Đổi loại thì đơn đi theo phòng nên không xét loại đã đặt.
            var fallsBack = kind != ERoomChangeKind.ChangeRoomType;
            foreach (var shortage in await _availability.CheckSupplyCutAsync(change, await StockSettingsAsync(ct), ct))
                foreach (var roomId in cut.Where(id => data.RoomTypeOf(id) == shortage.RoomTypeId || (fallsBack && data.BookedTypesOf(id).Contains(shortage.RoomTypeId))))
                    items[roomId] = new RoomGateItem(roomId, ERoomGateVerdict.Blocked, SupplyBlockedLine(shortage));   // thay cả dòng Cảnh báo cũ
        }

        return new RoomGateResult(items.Values);
    }

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] Checkin mà khoá bắt đầu TRƯỚC ngày trả ⇒ Chặn; bắt đầu từ ngày trả trở đi (kể cả quá hạn) ⇒ Cảnh báo nêu ngày trả; Booked giao [ngày bắt đầu, ngày cuối dự kiến + 1) ⇒ Cảnh báo, MỖI đơn một dòng trong <see cref="RoomBlockGateItem.Orders"/>.
    /// Phòng KHÔNG bị Chặn (đang Sử dụng) còn qua kiểm tồn theo loại với một khoá giả [ngày bắt đầu, ngày cuối dự kiến]: loại phòng thiếu ⇒ mọi phòng của loại đó trong tập (chưa bị Chặn) thành Cảnh báo kèm ghi chú «Sau khi khoá, loại phòng [tên loại] thiếu [n] phòng từ ngày [dd/MM/yyyy] cho các đơn đã đặt» (<see cref="RoomBlockGateItem.Notes"/>).
    /// </remarks>
    public async Task<RoomBlockGateResult> CheckBlockAsync(IReadOnlyCollection<int> roomIds, DateTime startDate, DateTime? plannedEndDate, CancellationToken ct = default)
    {
        var data = await LoadAsync(roomIds, ct);
        if (data is null)
            return RoomBlockGateResult.AllValid();

        var blockFrom = startDate.Date;
        DateTime? blockTo = plannedEndDate?.Date.AddDays(1);   // nửa mở: ngày cuối dự kiến tính cả ngày đó; trống = không giới hạn

        var items = new Dictionary<int, RoomBlockGateItem>();
        var toBlock = new List<int>();   // phòng đang Sử dụng KHÔNG bị Chặn sau luật từng phòng — tập đưa vào hàm kiểm tồn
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
                    warnings.Add(new RoomBlockOrderWarning(order.Reference, order.From, order.To, ReturnWarningLine(code, order), IsDeparting: true));
            }

            if (blocked.Count > 0)
            {
                items[roomId] = new RoomBlockGateItem(roomId, ERoomGateVerdict.Blocked, string.Join("; ", blocked));
                continue;
            }

            foreach (var order in data.BookedOrders(roomId, blockFrom, blockTo))
                warnings.Add(new RoomBlockOrderWarning(order.Reference, order.From, order.To, BlockOverlapLine(code, order)));

            if (warnings.Count > 0)
                items[roomId] = new RoomBlockGateItem(roomId, ERoomGateVerdict.Warning, null, warnings.OrderBy(w => w.FromDate).ThenBy(w => w.ReservationCode, StringComparer.Ordinal).ToList());
            if (data.IsActive(roomId))
                toBlock.Add(roomId);
        }

        if (toBlock.Count > 0)
        {
            var added = toBlock.Select(id => new RoomBlock { RoomId = id, StartDate = startDate, PlannedEndDate = plannedEndDate }).ToList();   // khoá giả: chưa lưu, ActualEndDate trống
            foreach (var shortage in await _availability.CheckSupplyCutAsync(new ReservationSupplyChange([], [], added), await StockSettingsAsync(ct), ct))
                foreach (var roomId in toBlock.Where(id => data.RoomTypeOf(id) == shortage.RoomTypeId))
                {
                    var note = SupplyWarningNote(shortage);
                    items[roomId] = items.TryGetValue(roomId, out var current)
                        ? current with { Notes = [.. current.Notes ?? [], note] }
                        : new RoomBlockGateItem(roomId, ERoomGateVerdict.Warning, null, null, [note]);
                }
        }

        return new RoomBlockGateResult(items.Values);
    }

    /// <summary>Hàm làm gì: giờ chuẩn + đệm dọn của khách sạn đang mở cho phép quét Tồn (<see cref="ReservationStockSettings.Of"/>; thiếu cấu hình ⇒ 14:00 / 12:00, đệm 0) — cùng cách <c>ReservationService</c> / <c>RoomPlanService</c> lấy. Tác dụng phụ: một lần đọc khách sạn.</summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tham số Tồn.</returns>
    private async Task<ReservationStockSettings> StockSettingsAsync(CancellationToken ct)
    {
        var hotelId = await _hotelContext.RequireHotelIdAsync(ct);
        return ReservationStockSettings.Of(await _hotels.FirstOrDefaultAsync(x => x.Id == hotelId, cancellationToken: ct));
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
            ?? throw new InvalidOperationException("Khách sạn chưa có ngày hệ thống — không kiểm tra được phòng.");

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

        return new GateData(systemDate, roomCodes, stays, references, rooms.ToDictionary(x => x.Id, x => (x.RoomTypeId, x.Status)));
    }

    /// <summary>Hàm làm gì: dòng Chặn «Phòng [mã phòng] đang có khách (đơn [BookingReference])» (R-06-03-18 a).</summary>
    private static string BlockedLine(string roomCode, string reference) => $"Phòng {roomCode} đang có khách (đơn {reference})";

    /// <summary>Hàm làm gì: dòng Cảnh báo «Phòng [mã phòng] đang có khách, dự kiến trả ngày [ngày trả] (đơn [BookingReference])» (R-06-03-18 a).</summary>
    private static string ReturnWarningLine(string roomCode, OrderSpan order) => $"Phòng {roomCode} đang có khách, dự kiến trả ngày {Display(order.To)} (đơn {order.Reference})";

    /// <summary>Hàm làm gì: dòng Cảnh báo khi KHOÁ phòng «Phòng [mã phòng] có đơn [BookingReference] từ [ngày nhận] đến [ngày trả] trùng với thời gian khoá» (R-06-03-18 b).</summary>
    private static string BlockOverlapLine(string roomCode, OrderSpan order) => $"Phòng {roomCode} có đơn {order.Reference} từ {Display(order.From)} đến {Display(order.To)} trùng với thời gian khoá";

    /// <summary>Hàm làm gì: dòng Cảnh báo khi đổi loại / ngừng sử dụng phòng «Phòng [mã phòng] có đơn [BookingReference] từ [ngày nhận] đến [ngày trả]» (R-06-03-18 b): xét mọi đơn từ ngày hệ thống trở đi nên không nêu khoảng.</summary>
    private static string BookedLine(string roomCode, OrderSpan order) => $"Phòng {roomCode} có đơn {order.Reference} từ {Display(order.From)} đến {Display(order.To)}";

    /// <summary>Hàm làm gì: dòng Chặn «Loại phòng [tên loại] không còn đủ phòng cho các đơn đã đặt: thiếu [n] phòng từ ngày [dd/MM/yyyy]» (R-02-05-10, đề bài «tồn phòng» 2026-12-26).</summary>
    private static string SupplyBlockedLine(ReservationSupplyShortage shortage)
        => $"Loại phòng {shortage.RoomTypeName} không còn đủ phòng cho các đơn đã đặt: thiếu {shortage.ShortBy} phòng từ ngày {Display(shortage.FirstShortAt)}";

    /// <summary>Hàm làm gì: ghi chú Cảnh báo «Sau khi khoá, loại phòng [tên loại] thiếu [n] phòng từ ngày [dd/MM/yyyy] cho các đơn đã đặt» (R-02-06-13, R-06-03-18 mục d).</summary>
    private static string SupplyWarningNote(ReservationSupplyShortage shortage)
        => $"Sau khi khoá, loại phòng {shortage.RoomTypeName} thiếu {shortage.ShortBy} phòng từ ngày {Display(shortage.FirstShortAt)} cho các đơn đã đặt";

    /// <summary>Hàm làm gì: ngày thành chữ <c>dd/MM/yyyy</c>.</summary>
    private static string Display(DateTime date) => date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);

    /// <summary>Một đơn trên một phòng sau khi gộp các phòng-đơn: mã đặt phòng, ngày nhận nhỏ nhất, ngày trả lớn nhất (ngày hiển thị).</summary>
    private sealed record OrderSpan(string Reference, DateTime From, DateTime To);

    /// <summary>Dữ liệu một lần kiểm đã nạp và các phép lọc theo phòng.</summary>
    private sealed class GateData
    {
        private readonly IReadOnlyList<ReservationRoom> _stays;
        private readonly IReadOnlyDictionary<int, string> _references;
        private readonly IReadOnlyDictionary<int, (int RoomTypeId, bool Status)> _roomFacts;

        public GateData(DateTime systemDate, IReadOnlyDictionary<int, string> roomCodes, IReadOnlyList<ReservationRoom> stays, IReadOnlyDictionary<int, string> references,
            IReadOnlyDictionary<int, (int RoomTypeId, bool Status)> roomFacts)
        {
            SystemDate = systemDate;
            RoomCodes = roomCodes;
            _stays = stays;
            _references = references;
            _roomFacts = roomFacts;
        }

        /// <summary>Phòng có đang Sử dụng không — chỉ phòng đang Sử dụng nằm trong tập bán nên mới vào hàm kiểm tồn.</summary>
        public bool IsActive(int roomId) => _roomFacts.TryGetValue(roomId, out var facts) && facts.Status;

        /// <summary>Loại phòng hiện tại của phòng.</summary>
        public int RoomTypeOf(int roomId) => _roomFacts[roomId].RoomTypeId;

        /// <summary>Loại ĐÃ ĐẶT của các phòng-đơn thuê ngày đang xếp vào phòng (Booked / Checkin) — phòng rời tập bán thì các phòng-đơn này tính về loại đã đặt (<see cref="ReservationStockTimeline.StockTypeOf"/>); thuê giờ không chiếm Tồn nên không kể.</summary>
        public IEnumerable<int> BookedTypesOf(int roomId)
            => _stays.Where(s => s.RoomId == roomId && s.RentalType != ERentalType.Hour).Select(s => s.RoomTypeId).Distinct();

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
