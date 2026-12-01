using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh lưu cấu hình Folio (POST Edit; F-08-10 R-08-10-10): ba giá trị lưu CHUNG một lượt. Cả ba là BẮT BUỘC (nullable + <c>[Required]</c> — bài học #13: client bỏ trường không được lặng lẽ tắt cờ / đặt về 0). Không mang <c>ExpectedDate</c> (R-08-10-15).</summary>
public class SaveFolioSettingCommand
{
    /// <summary>CF-08: số trang tối đa 1..99 (R-08-10-4).</summary>
    [Required(ErrorMessage = "Số trang tối đa phải là số nguyên từ 1 đến 99")]
    public int? MaxPage { get; set; }

    /// <summary>CF-43: số lượng tối đa 1..9,999.999, tối đa 3 chữ số thập phân (R-08-10-7).</summary>
    [Required(ErrorMessage = "Số lượng tối đa phải từ 1 đến 9,999.999")]
    public decimal? MaxQuantity { get; set; }

    /// <summary>CF-46 (bắt buộc).</summary>
    [Required(ErrorMessage = "Vui lòng chọn cho nhập tay tiền giờ hay không.")]
    public bool? AllowManualHourPrice { get; set; }

    /// <summary><c>UpdatedDate ?? CreatedDate</c> của dòng lúc mở hộp (trống khi chưa có dòng) — R-08-10-13. FE gửi lại NGUYÊN CHUỖI đã nhận.</summary>
    public DateTime? ExpectedUpdatedDate { get; set; }

    /// <summary>Mã chống gửi trùng (R-08-10-12).</summary>
    [Required(ErrorMessage = "Mã yêu cầu không được để trống")]
    [MaxLength(64, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string RequestId { get; set; } = string.Empty;
}
