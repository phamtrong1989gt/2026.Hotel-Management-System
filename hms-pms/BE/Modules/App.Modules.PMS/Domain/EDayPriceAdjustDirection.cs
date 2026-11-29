using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Domain;

/// <summary>Hướng điều chỉnh giá khi sao chép giá ngày (R-04-01-32). Chỉ là tham số của lệnh, KHÔNG lưu CSDL.</summary>
public enum EDayPriceAdjustDirection : byte
{
    /// <summary>Cộng vào giá nguồn.</summary>
    [Display(Name = "Cộng")]
    Add = 0,

    /// <summary>Trừ khỏi giá nguồn.</summary>
    [Display(Name = "Trừ")]
    Subtract = 1,
}
