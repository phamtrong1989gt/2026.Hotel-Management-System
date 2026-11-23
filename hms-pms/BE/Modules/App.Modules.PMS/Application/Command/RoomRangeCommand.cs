using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh Tạo theo dải (POST PreviewRange · CreateRange; R-02-05-21…27). Mã phòng thứ k (k từ 0) = tiền tố + (số bắt đầu + k × bước nhảy) đệm số 0 bên trái tới đủ số chữ số. Số lượng 1–1000 mỗi lần; mã tối đa 50 ký tự (vượt ⇒ dòng Chặn).
/// Mọi số khai kiểu <c>int?</c> + <c>[Required]</c> (không âm thầm 0 khi client bỏ trường). Cùng một lệnh cho Xem trước (không ghi) và Tạo (ghi sau khi KIỂM LẠI ở máy chủ).
/// </summary>
public class RoomRangeCommand
{
    private string _prefix = string.Empty;

    /// <summary>Khu vực — bắt buộc, loại <c>Hotel</c>, đang Sử dụng (R-02-05-25).</summary>
    [Required(ErrorMessage = "Khu vực không được để trống")]
    [Range(1, int.MaxValue, ErrorMessage = "Khu vực không hợp lệ")]
    public int? ZoneId { get; set; }

    /// <summary>Tầng — bắt buộc, thuộc khu vực đã chọn.</summary>
    [Required(ErrorMessage = "Tầng không được để trống")]
    [Range(1, int.MaxValue, ErrorMessage = "Tầng không hợp lệ")]
    public int? FloorId { get; set; }

    /// <summary>Loại phòng — bắt buộc, đang Sử dụng, cùng khách sạn.</summary>
    [Required(ErrorMessage = "Loại phòng không được để trống")]
    [Range(1, int.MaxValue, ErrorMessage = "Loại phòng không hợp lệ")]
    public int? RoomTypeId { get; set; }

    /// <summary>Tiền tố — có thể trống, tối đa 40 ký tự (R-02-05-21); bỏ khoảng trắng đầu / cuối.</summary>
    [MaxLength(40, ErrorMessage = "Tiền tố tối đa 40 ký tự")]
    public string Prefix
    {
        get => _prefix;
        set => _prefix = value?.Trim() ?? string.Empty;
    }

    /// <summary>Số bắt đầu — từ 0 (R-02-05-22).</summary>
    [Required(ErrorMessage = "Số bắt đầu không được để trống")]
    [Range(0, 999999999, ErrorMessage = "Số bắt đầu phải từ 0")]
    public int? StartNumber { get; set; }

    /// <summary>Số lượng — 1 đến 1000 mỗi lần (R-02-05-22: «Tối đa 1000 phòng mỗi lần»).</summary>
    [Required(ErrorMessage = "Số lượng không được để trống")]
    [Range(1, 1000, ErrorMessage = "Tối đa 1000 phòng mỗi lần")]
    public int? Count { get; set; }

    /// <summary>Bước nhảy — từ 1 (R-02-05-22).</summary>
    [Required(ErrorMessage = "Bước nhảy không được để trống")]
    [Range(1, 1000000, ErrorMessage = "Bước nhảy phải từ 1")]
    public int? Step { get; set; }

    /// <summary>Số chữ số — từ 1 (R-02-05-22); trần 20 [AI-PROPOSED: mã tối đa 50 ký tự nên số chữ số &gt; 20 vô nghĩa].</summary>
    [Required(ErrorMessage = "Số chữ số không được để trống")]
    [Range(1, 20, ErrorMessage = "Số chữ số phải từ 1 đến 20")]
    public int? Digits { get; set; }
}
