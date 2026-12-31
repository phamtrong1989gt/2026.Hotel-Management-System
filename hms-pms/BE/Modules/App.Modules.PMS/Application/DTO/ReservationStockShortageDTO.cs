namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// MỘT loại phòng không đủ phòng trống THẬT cho lệnh tạo đơn (mã <c>HET_PHONG</c> — ĐỔI 2026-12-04 theo dev «phòng nào không đủ thì KHÔNG THỂ tạo đơn được», decisions #95; thay cảnh báo «Vượt [N] phòng trống» / CF-16).
/// Số phòng yêu cầu cộng dồn theo (loại phòng, từng đêm) trên mọi dòng của lệnh (A-109) và so với Tồn VW-02 đọc DƯỚI khoá tồn; thiếu ở BẤT KỲ đêm nào ⇒ một mục.
/// </summary>
public class ReservationStockShortageDTO
{
    /// <summary>Chỉ số (từ 0) của dòng đầu tiên cùng loại phòng chạm đêm thiếu trong <c>CreateReservationCommand.Lines</c>; null khi lệnh không có dòng (tạo đơn theo phòng — ô <c>RoomIds</c>).</summary>
    public int? LineIndex { get; set; }

    /// <summary>Ô của lệnh để giao diện gắn lỗi: <c>Lines[i].Count</c> (tạo đơn theo loại — ô Số phòng của dòng) hoặc <c>RoomIds</c> (tạo đơn theo phòng).</summary>
    public string Field { get; set; } = string.Empty;

    public int RoomTypeId { get; set; }
    public string? RoomTypeName { get; set; }

    /// <summary>Số phòng yêu cầu ở đêm căng nhất của loại (cộng mọi dòng cùng loại).</summary>
    public int Requested { get; set; }

    /// <summary>Số phòng trống THẬT còn đặt được cho CẢ khoảng (nhỏ nhất theo đêm, không âm — dữ liệu đã đặt vượt từ trước hiện 0).</summary>
    public int Available { get; set; }

    /// <summary>Ngày nhận nhỏ nhất của các dòng cùng loại.</summary>
    public DateTime From { get; set; }

    /// <summary>Thời điểm đầu tiên thiếu phòng — NỘI BỘ (không trả ra API): cổng đơn kênh dùng để viết «đêm nào thiếu».</summary>
    internal DateTime ShortAt { get; set; }

    /// <summary>Ngày trả lớn nhất của các dòng cùng loại.</summary>
    public DateTime To { get; set; }

    /// <summary>Câu «Loại [tên] chỉ còn n phòng trống từ dd/MM đến dd/MM» (<see cref="ReservationRules.MsgNoRooms"/>).</summary>
    public string Message { get; set; } = string.Empty;
}
