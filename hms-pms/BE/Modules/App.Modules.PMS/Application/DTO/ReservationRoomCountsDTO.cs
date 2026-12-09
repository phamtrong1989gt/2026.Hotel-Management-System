namespace App.Modules.PMS.Application.DTO;

/// <summary>Ô đếm đầu bảng Danh sách phòng + tổng số khách của đơn (R-06-01-13).</summary>
public class ReservationRoomCountsDTO
{
    public int Total { get; set; }
    public int Booked { get; set; }
    public int Checkin { get; set; }
    public int Checkout { get; set; }
    public int CancelOrNoShow { get; set; }

    /// <summary>Số phòng-đơn Huỷ (2) — tách riêng cho chip của hộp chi tiết (2026-12-03); <see cref="CancelOrNoShow"/> = <see cref="Cancel"/> + <see cref="NoShow"/> (giữ cho bên gọi cũ).</summary>
    public int Cancel { get; set; }

    /// <summary>Số phòng-đơn Không đến (0).</summary>
    public int NoShow { get; set; }
    public int Unassigned { get; set; }
    public int NoGuest { get; set; }
    public int Adults { get; set; }
    public int Childrens { get; set; }
    public int Babies { get; set; }

    /// <summary>
    /// #114b (dev CHỐT 2026-12-06): loại phòng CÓ trong các phòng-đơn khớp lệnh (hộp chi tiết gọi chỉ <c>ReservationId</c> ⇒ MỌI phòng-đơn của đơn, không phụ thuộc trang đang xem) — danh mục
    /// ô lọc cột «Loại phòng» của lưới «Phòng &amp; giá». Không trùng, sắp theo tên rồi Id; <c>Code</c> để trống (dòng phòng-đơn không mang mã loại).
    /// </summary>
    public List<ReservationOptionDTO> RoomTypes { get; set; } = [];
}
