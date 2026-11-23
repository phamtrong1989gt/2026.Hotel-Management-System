namespace App.Modules.PMS.Application.DTO;

/// <summary>Một dòng «phòng thông nhau» của phòng đang mở (F-02-07 M5): phòng ĐANG MỞ, phòng KIA và mã / khu vực / tầng / loại phòng của phòng kia (R-02-07 mục «Xem danh sách»). Không có ô tìm, không lọc Trạng thái (bảng không có <c>Status</c>).</summary>
public class RoomConnectionDTO
{
    /// <summary>Phòng đang mở.</summary>
    public int RoomId { get; set; }

    /// <summary>Phòng kia của cặp (không phải thứ tự lưu — máy chủ đã đảo về phía người dùng).</summary>
    public int OtherRoomId { get; set; }

    /// <summary>Mã phòng kia.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên khu vực của phòng kia.</summary>
    public string ZoneName { get; set; } = string.Empty;

    /// <summary>Tên tầng của phòng kia.</summary>
    public string FloorName { get; set; } = string.Empty;

    /// <summary>Tên loại phòng của phòng kia.</summary>
    public string RoomTypeName { get; set; } = string.Empty;

    /// <summary>Phòng kia đang Sử dụng (true) hay đã Ngừng sử dụng (false — cặp đã gắn vẫn hiện).</summary>
    public bool OtherStatus { get; set; }
}
