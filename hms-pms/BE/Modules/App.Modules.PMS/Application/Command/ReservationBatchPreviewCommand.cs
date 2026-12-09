using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh XEM TRƯỚC một lô trên phòng-đơn của MỘT đơn (F-06-11 M06-F11-PREVIEW, F-06-12 áp dụng gợi ý): không ghi, không giữ khoá, không giữ chỗ (R-06-11-22).
/// Tham số theo loại: Check-out — <see cref="ActualCheckOutTime"/> (+ lý do khi sửa); Huỷ / NoShow — <see cref="Reason"/> + <see cref="Fees"/>; Thêm nhiều phòng — <see cref="AddRoomLines"/>;
/// Đổi ngày trả — <see cref="NewCheckOutDate"/>; Xếp phòng tự động — <see cref="Assignments"/>. <c>HotelId</c> KHÔNG do client gửi.
/// </summary>
public class ReservationBatchPreviewCommand
{
    /// <summary>Đơn đặt phòng.</summary>
    public int ReservationId { get; set; }

    /// <summary>Loại thao tác (bắt buộc; Nhập danh sách khách dùng lệnh riêng).</summary>
    [Required(ErrorMessage = "Chưa chọn loại thao tác")]
    public EReservationBatchOperation? OperationType { get; set; }

    /// <summary>Phòng-đơn đã chọn (1..CF-10; Check-in / Check-out / Huỷ / NoShow / Đổi ngày trả).</summary>
    public List<int> ReservationRoomIds { get; set; } = [];

    /// <summary>Bảng dòng của «Thêm nhiều phòng».</summary>
    public List<ReservationBatchAddRoomLine> AddRoomLines { get; set; } = [];

    /// <summary>Dòng gợi ý được áp dụng của «Xếp phòng tự động».</summary>
    public List<ReservationBatchAssignLine> Assignments { get; set; } = [];

    /// <summary>Ngày trả mới chung (Đổi ngày trả).</summary>
    public DateTime? NewCheckOutDate { get; set; }

    /// <summary>Giờ rời thực chung (Check-out; trống = giờ máy chủ UTC+7).</summary>
    public DateTime? ActualCheckOutTime { get; set; }

    /// <summary>Giờ nhận thực tế chung (Check-in lô — dev chốt 2026-12-04, decisions #101; trống = giờ máy chủ lúc chạy từng dòng). Không sau hiện tại, không trước ngày hệ thống.</summary>
    public DateTime? ActualCheckInTime { get; set; }

    /// <summary>Lý do sửa giờ rời thực (bắt buộc khi khác mặc định — R-06-11-10).</summary>
    [MaxLength(500, ErrorMessage = "Lý do tối đa 500 ký tự")]
    public string? ActualCheckOutChangeReason { get; set; }

    /// <summary>Lý do chung: Huỷ / NoShow (R-06-11-13) hoặc rời sớm / rút ngày trả (R-06-11-11).</summary>
    [MaxLength(500, ErrorMessage = "Lý do tối đa 500 ký tự")]
    public string? Reason { get; set; }

    /// <summary>Phí huỷ từng dòng (Huỷ / NoShow).</summary>
    public List<ReservationBatchFeeLine> Fees { get; set; } = [];
}
