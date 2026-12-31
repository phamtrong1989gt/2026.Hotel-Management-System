using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Persistence;

namespace App.Modules.PMS.Application;

/// <summary>
/// Kết quả đếm tham chiếu DC-12 tới các loại phòng của MỘT lô (R-02-04-11/12/13/20): mỗi bảng chi-doc một từ điển «RoomTypeId → số» lấy bằng <c>CountByRoomTypeAsync</c> — MỘT truy vấn gom cho mỗi bảng, RIÊNG <c>RoomMoveHistory</c> chạy HAI GROUP BY (cột From rồi cột To) nên tổng cộng 8 truy vấn đếm — rồi gói lại để dịch vụ hỏi tổng / số phòng đang Sử dụng / danh sách theo từng bảng.
/// Tám bảng (thêm <c>ChannelRoomMap</c> — ghép Hotel Link, R-16-02-9): <c>Room</c> (kèm số đang Sử dụng), <c>ReservationRoom</c>, <c>RoomMoveHistory</c> (đếm theo HÀNG — một dòng có From HOẶC To = Id tính MỘT), <c>TicketPriceForDay</c>, <c>TicketPriceForHour</c>, <c>TicketPriceEALCheckIn</c>, <c>NightAuditAvailability</c> (tám cột tham chiếu).
/// Thêm bảng tham chiếu mới (QP-5 chưa chốt nơi giữ danh sách) là thêm MỘT từ điển + MỘT dòng ở <see cref="ToItems"/> / <see cref="Total"/>.
/// </summary>
internal sealed class RoomTypeReferenceCounts
{
    /// <summary>Tên bảng hiện trong kết quả đếm — phòng (<c>Room.RoomTypeId</c>).</summary>
    public const string TableRoom = "Room";

    /// <summary>Tên bảng hiện trong kết quả đếm — phòng-đơn (<c>ReservationRoom.RoomTypeId</c>, kể cả lịch sử).</summary>
    public const string TableReservationRoom = "ReservationRoom";

    /// <summary>Tên bảng hiện trong kết quả đếm — lịch sử đổi phòng (<c>RoomMoveHistory.FromRoomTypeId</c> / <c>ToRoomTypeId</c>).</summary>
    public const string TableRoomMoveHistory = "RoomMoveHistory";

    /// <summary>Tên bảng hiện trong kết quả đếm — giá theo ngày (<c>TicketPriceForDay.RoomTypeId</c>).</summary>
    public const string TableTicketPriceForDay = "TicketPriceForDay";

    /// <summary>Tên bảng hiện trong kết quả đếm — giá theo giờ (<c>TicketPriceForHour.RoomTypeId</c>).</summary>
    public const string TableTicketPriceForHour = "TicketPriceForHour";

    /// <summary>Tên bảng hiện trong kết quả đếm — phụ phí đến sớm / về muộn (<c>TicketPriceEALCheckIn.RoomTypeId</c>).</summary>
    public const string TableTicketPriceEALCheckIn = "TicketPriceEALCheckIn";

    /// <summary>Tên bảng hiện trong kết quả đếm — số phòng trống đã chốt khi đóng ngày (<c>NightAuditAvailability.RoomTypeId</c>).</summary>
    public const string TableNightAuditAvailability = "NightAuditAvailability";

    /// <summary>Tên bảng hiện trong kết quả đếm — ghép loại phòng Hotel Link (<c>ChannelRoomMap.RoomTypeId</c>).</summary>
    public const string TableChannelRoomMap = "ChannelRoomMap";

    private readonly Dictionary<int, RoomTypeRoomCount> _rooms;
    private readonly Dictionary<int, int> _reservationRooms;
    private readonly Dictionary<int, int> _roomMoves;
    private readonly Dictionary<int, int> _pricesPerDay;
    private readonly Dictionary<int, int> _pricesPerHour;
    private readonly Dictionary<int, int> _earlyLate;
    private readonly Dictionary<int, int> _audits;
    private readonly Dictionary<int, int> _channelMaps;

    /// <summary>
    /// Hàm làm gì: gói tám kết quả đếm gom nhóm đã lấy từ repository. Trả về: không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="rooms">Phòng theo loại phòng (tổng, đang Sử dụng).</param>
    /// <param name="reservationRooms">Phòng-đơn theo loại phòng.</param>
    /// <param name="roomMoves">Dòng lịch sử đổi phòng theo loại phòng (theo hàng).</param>
    /// <param name="pricesPerDay">Dòng giá theo ngày theo loại phòng.</param>
    /// <param name="pricesPerHour">Tiêu đề giá theo giờ theo loại phòng.</param>
    /// <param name="earlyLate">Tiêu đề phụ phí đến sớm / về muộn theo loại phòng.</param>
    /// <param name="audits">Dòng số phòng trống đã chốt theo loại phòng.</param>
    public RoomTypeReferenceCounts(
        Dictionary<int, RoomTypeRoomCount> rooms,
        Dictionary<int, int> reservationRooms,
        Dictionary<int, int> roomMoves,
        Dictionary<int, int> pricesPerDay,
        Dictionary<int, int> pricesPerHour,
        Dictionary<int, int> earlyLate,
        Dictionary<int, int> audits,
        Dictionary<int, int> channelMaps)
    {
        _rooms = rooms;
        _reservationRooms = reservationRooms;
        _roomMoves = roomMoves;
        _pricesPerDay = pricesPerDay;
        _pricesPerHour = pricesPerHour;
        _earlyLate = earlyLate;
        _audits = audits;
        _channelMaps = channelMaps;
    }

    /// <summary>Hàm làm gì: tổng số bản ghi (mọi bảng, mọi trạng thái) đang trỏ tới một loại phòng — nền của chặn xoá IN_USE (R-02-04-13). Trả về: 0 khi không có.</summary>
    /// <param name="roomTypeId">Id loại phòng.</param>
    /// <returns>Tổng số bản ghi tham chiếu.</returns>
    public int Total(int roomTypeId)
        => Rooms(roomTypeId) + Get(_reservationRooms, roomTypeId) + Get(_roomMoves, roomTypeId) + Get(_pricesPerDay, roomTypeId)
           + Get(_pricesPerHour, roomTypeId) + Get(_earlyLate, roomTypeId) + Get(_audits, roomTypeId) + Get(_channelMaps, roomTypeId);

    /// <summary>Hàm làm gì: số phòng ĐANG Sử dụng của một loại phòng — nền của chặn Ngừng sử dụng CHILD_ACTIVE (R-02-04-11). Trả về: 0 khi không có.</summary>
    /// <param name="roomTypeId">Id loại phòng.</param>
    /// <returns>Số phòng đang Sử dụng.</returns>
    public int ActiveRooms(int roomTypeId) => _rooms.TryGetValue(roomTypeId, out var c) ? c.Active : 0;

    /// <summary>
    /// Hàm làm gì: dựng danh sách «bảng — số bản ghi» của MỘT loại phòng, CHỈ bảng có tổng &gt; 0, theo thứ tự Room · ReservationRoom · RoomMoveHistory · TicketPriceForDay · TicketPriceForHour · TicketPriceEALCheckIn · NightAuditAvailability;
    /// <c>ActiveCount</c> (số phòng đang Sử dụng) CHỈ điền ở phần tử <c>Room</c> [AI-PROPOSED — api.yaml CountReferences].
    /// </summary>
    /// <param name="roomTypeId">Id loại phòng.</param>
    /// <returns>Các phần tử cho giao diện (rỗng = không còn tham chiếu).</returns>
    public List<RoomTypeReferenceCountDTO> ToItems(int roomTypeId)
    {
        var items = new List<RoomTypeReferenceCountDTO>();
        Add(items, TableRoom, Rooms(roomTypeId), ActiveRooms(roomTypeId));
        Add(items, TableReservationRoom, Get(_reservationRooms, roomTypeId), 0);
        Add(items, TableRoomMoveHistory, Get(_roomMoves, roomTypeId), 0);
        Add(items, TableTicketPriceForDay, Get(_pricesPerDay, roomTypeId), 0);
        Add(items, TableTicketPriceForHour, Get(_pricesPerHour, roomTypeId), 0);
        Add(items, TableTicketPriceEALCheckIn, Get(_earlyLate, roomTypeId), 0);
        Add(items, TableNightAuditAvailability, Get(_audits, roomTypeId), 0);
        Add(items, TableChannelRoomMap, Get(_channelMaps, roomTypeId), 0);
        return items;
    }

    /// <summary>Hàm làm gì: tổng số phòng (mọi trạng thái) của một loại phòng. Trả về: 0 khi không có.</summary>
    /// <param name="roomTypeId">Id loại phòng.</param>
    /// <returns>Tổng số phòng.</returns>
    private int Rooms(int roomTypeId) => _rooms.TryGetValue(roomTypeId, out var c) ? c.Total : 0;

    /// <summary>Hàm làm gì: lấy số đếm của một loại phòng trong một từ điển gom nhóm. Trả về: 0 khi không có.</summary>
    /// <param name="counts">Từ điển «RoomTypeId → số».</param>
    /// <param name="roomTypeId">Id loại phòng.</param>
    /// <returns>Số đếm.</returns>
    private static int Get(Dictionary<int, int> counts, int roomTypeId) => counts.TryGetValue(roomTypeId, out var c) ? c : 0;

    /// <summary>Hàm làm gì: thêm một phần tử vào danh sách khi số đếm &gt; 0. Trả về: không.</summary>
    /// <param name="items">Danh sách đang dựng.</param>
    /// <param name="table">Tên bảng.</param>
    /// <param name="count">Số bản ghi của bảng.</param>
    /// <param name="active">Số phòng đang Sử dụng (chỉ phần tử Room).</param>
    private static void Add(List<RoomTypeReferenceCountDTO> items, string table, int count, int active)
    {
        if (count > 0)
            items.Add(new RoomTypeReferenceCountDTO { TableName = table, Count = count, ActiveCount = active });
    }
}
