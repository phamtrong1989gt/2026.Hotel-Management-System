using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh ĐỔI GIÁ, GIÁ NHẬP VÀ CỜ KHO của một sản phẩm (M02-F11-EDIT_PRICING, quyền riêng <c>Product/EditPricing</c> — R-02-11-16…18, 28). Cả ba ô bắt buộc (<c>?</c> + <c>[Required]</c>) — thiếu ⇒ từ chối, không mặc định.
/// Câu hỏi xác nhận «Giá và cờ kho mới chỉ áp dụng cho giao dịch phát sinh sau khi lưu» là bước của giao diện (R-02-11-17).
/// </summary>
public class EditProductPricingCommand
{
    /// <summary>Id sản phẩm.</summary>
    [Range(1, int.MaxValue, ErrorMessage = "Id sản phẩm không hợp lệ")]
    public int Id { get; set; }

    /// <summary>Giá bán mới, số nguyên đồng (R-02-11-7).</summary>
    [Required(ErrorMessage = "Giá bán không được để trống")]
    public decimal? Price { get; set; }

    /// <summary>Giá nhập mới, số nguyên đồng (R-02-11-7).</summary>
    [Required(ErrorMessage = "Giá nhập không được để trống")]
    public decimal? ImportPrice { get; set; }

    /// <summary>Theo dõi tồn kho mới (R-02-11-9 / 18).</summary>
    [Required(ErrorMessage = "Chọn Có hoặc Không cho ô Theo dõi tồn kho")]
    public bool? UseWarehouse { get; set; }
}
