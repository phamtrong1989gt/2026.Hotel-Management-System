namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Xem trước ảnh hưởng của MỘT thao tác nhạy cảm (dev 2026-12-03, GAP-3 / GAP-4 của `ui-review-ve-tinh-B.md`): đổi nhóm đối tác (<c>PriceGroup</c>), đổi đối tác (<c>Partner</c>), đổi loại phòng (<c>RoomType</c>).
/// KHÔNG khoá, KHÔNG ghi; cùng hàm lập kế hoạch giá với lệnh ghi. Thiếu ô đích ⇒ chỉ trả điều kiện chặn (mở hộp).
/// </summary>
public class ReservationChangePreviewQuery
{
    /// <summary>Thao tác: <c>PriceGroup</c> · <c>Partner</c> · <c>RoomType</c>.</summary>
    public string? Mode { get; set; }

    /// <summary>Đơn.</summary>
    public int ReservationId { get; set; }

    /// <summary>Phòng-đơn (chỉ <c>RoomType</c>).</summary>
    public int? ReservationRoomId { get; set; }

    /// <summary>Nhóm đối tác mới (<c>PriceGroup</c>) hoặc nhóm chọn ở ô 1 của hộp Đổi đối tác gộp (<c>Partner</c> — đối tác không thuộc ⇒ <c>PartnerOutsideGroup</c>, dev 2026-12-04).</summary>
    public int? PartnerGroupId { get; set; }

    /// <summary>Đối tác mới (<c>Partner</c>).</summary>
    public int? PartnerId { get; set; }

    /// <summary>Loại phòng mới (<c>RoomType</c>).</summary>
    public int? RoomTypeId { get; set; }

    /// <summary>Cách tính giá khi đổi loại phòng: 0 giữ giá đã bán, 1 tính lại theo loại mới từ ngày hệ thống.</summary>
    public int? PriceMode { get; set; }
}
