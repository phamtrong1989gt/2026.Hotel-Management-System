using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Domain;

/// <summary>Cách xử lý ô đích ĐÃ có giá khi sao chép giá ngày (R-04-01-33). Chỉ là tham số của lệnh, KHÔNG lưu CSDL.</summary>
public enum EDayPriceOverwriteMode : byte
{
    /// <summary>Chỉ ghi ô đích chưa có bản ghi (mặc định).</summary>
    [Display(Name = "Bỏ qua")]
    SkipExisting = 0,

    /// <summary>Ghi đè cả ô đích đã có.</summary>
    [Display(Name = "Ghi đè")]
    Overwrite = 1,
}
