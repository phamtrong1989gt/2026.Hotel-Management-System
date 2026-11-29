using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Domain;

/// <summary>Cách điều chỉnh giá khi sao chép giá ngày (R-04-01-32). Chỉ là tham số của lệnh, KHÔNG lưu CSDL.</summary>
public enum EDayPriceAdjustMode : byte
{
    /// <summary>Giữ giá nguồn (mặc định).</summary>
    [Display(Name = "Không điều chỉnh")]
    Keep = 0,

    /// <summary>Cộng / trừ theo phần trăm (0..1000, tối đa hai chữ số thập phân).</summary>
    [Display(Name = "Theo phần trăm")]
    Percent = 1,

    /// <summary>Cộng / trừ một số tiền (nguyên đồng 0..9999999999999).</summary>
    [Display(Name = "Theo số tiền")]
    Amount = 2,
}
