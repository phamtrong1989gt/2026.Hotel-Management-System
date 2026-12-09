using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh Commit tiền phòng hệ thống theo LÔ (POST PostRoomCharge; F-08-06 K14 — R-08-06-17…28): lô <c>TINH_TIEN_PHONG</c> chia CF-10 dòng, mỗi dòng MỘT giao dịch TX-05 riêng (partial-commit), dòng lỗi không chặn dòng khác.
/// Gửi lại CÙNG <see cref="RequestId"/> ⇒ chỉ chạy dòng chưa có kết quả, lô đã xong ⇒ bảng kết quả cũ (ERR-DUP). Thử lại dòng Lỗi / Tiếp tục sau ERR-DAY ⇒ <see cref="RetryOfRequestId"/> = mã lô gốc + <see cref="RequestId"/> MỚI + đủ dòng như lần đầu.
/// </summary>
public class PostFolioRoomChargeCommand
{
    /// <summary>Mã gán của biến thể (ROOM_DAY · ROOM_HOUR · EAL_IN · EAL_OUT).</summary>
    [Required(ErrorMessage = "Vui lòng chọn loại tiền phòng")]
    [MaxLength(20)]
    public string? BindingCode { get; set; }

    /// <summary>Phạm vi một đơn: lô vượt CF-10 dòng ⇒ ERR-LIMIT (R-08-06-23); trống = toàn khách sạn (tự chia lô).</summary>
    public int? ReservationId { get; set; }

    /// <summary>Giờ ra tính tiền do hộp Check-out truyền (R-08-06-9 a) — chỉ khi lệnh có ĐÚNG một dòng.</summary>
    public DateTime? CheckoutTime { get; set; }

    /// <summary>Trang áp cho mọi dòng (1..CF-08, ≠ 100 — R-08-06-20).</summary>
    [Required(ErrorMessage = "Vui lòng chọn trang")]
    public int? Page { get; set; }

    /// <summary>Ghi chú dùng chung (≤ 500).</summary>
    [MaxLength(500, ErrorMessage = "Ghi chú tối đa 500 ký tự")]
    public string? Note { get; set; }

    /// <summary>Các dòng (≥ 1; ≤ 1000 ở phạm vi khách sạn, ≤ CF-10 ở phạm vi đơn).</summary>
    public List<FolioRoomChargeLine>? Lines { get; set; }

    /// <summary>Thử lại / tiếp tục lô có mã gốc này (trống = lần xác nhận mới hoặc gửi lại).</summary>
    [MaxLength(48)]
    public string? RetryOfRequestId { get; set; }

    /// <summary>Ngày hệ thống lúc mở hộp xác nhận (BẮT BUỘC — R-08-06-25).</summary>
    [Required(ErrorMessage = "Lệnh thiếu ngày hệ thống hoặc ngày không hợp lệ, hãy tải lại màn hình rồi làm lại")]
    public DateTime? ExpectedDate { get; set; }

    /// <summary>Mã chống lặp của lô (≤ 48, không «#»).</summary>
    [Required(ErrorMessage = "Mã yêu cầu không được để trống")]
    [MaxLength(48, ErrorMessage = "Mã yêu cầu của lô tối đa 48 ký tự")]
    public string RequestId { get; set; } = string.Empty;
}
