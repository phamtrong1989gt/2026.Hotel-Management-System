using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh Áp dụng sao chép giá (M04-F01-COPY_PRICE): tham số sao chép + mã băm của bảng người dùng đã xem trước (R-04-01-37).</summary>
public class ApplyCopyDayPriceCommand : CopyDayPriceCommand
{
    /// <summary><c>PreviewDigest</c> nhận ở bước Xem trước.</summary>
    [Required(ErrorMessage = "Dữ liệu giá đã thay đổi sau lúc xem trước, hãy xem trước lại")]
    [MaxLength(64, ErrorMessage = "Dữ liệu giá đã thay đổi sau lúc xem trước, hãy xem trước lại")]
    public string PreviewDigest { get; set; } = string.Empty;
}
