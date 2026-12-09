namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Truy vấn tab Lịch sử của hộp chi tiết đơn (GET GetHistory; quyền Detail — mục LOG / PRICE thêm quyền <c>ActivityLogs/Index</c>, mục BATCH thêm <c>Reservation/BatchLog</c>; BE lọc theo quyền):
/// dòng thời gian gộp nhật ký <c>adm.Log</c> của đơn, lịch sử đổi phòng và lô thao tác hàng loạt (DT-6, ui-design-detail 2.6).
/// </summary>
public class ReservationHistoryQuery
{
    /// <summary>Đơn.</summary>
    public int ReservationId { get; set; }

    /// <summary>Loại cần lấy, ngăn bằng dấu phẩy: <c>LOG</c> · <c>PRICE</c> · <c>MOVE</c> · <c>BATCH</c>; trống = mọi loại người dùng được xem. Giá trị lạ ⇒ từ chối.</summary>
    public string? Kinds { get; set; }

    /// <summary>Chỉ mục của MỘT phòng-đơn (trống = mọi phòng-đơn).</summary>
    public int? ReservationRoomId { get; set; }

    /// <summary>Con trỏ «tải thêm» lấy từ <c>nextCursor</c> của lần trước (chuỗi mờ — giao diện không tự dựng); trống = trang đầu (mới nhất).</summary>
    public string? Cursor { get; set; }

    /// <summary>Số mục mỗi lượt: 1..100 (0 = 50).</summary>
    public int Take { get; set; }
}
