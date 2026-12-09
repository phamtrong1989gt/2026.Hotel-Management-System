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

    /// <summary>Theo dõi tồn kho mới (R-02-11-9 / 18). Đổi true → false khi còn tồn khác 0 ở bất kỳ kho nào ⇒ bị từ chối STOCK_REMAINS (R-02-11-30).</summary>
    [Required(ErrorMessage = "Chọn Có hoặc Không cho ô Theo dõi tồn kho")]
    public bool? UseWarehouse { get; set; }

    /// <summary>
    /// Mốc của sản phẩm (hộp Đổi giá — giá / cờ kho là tiền) lúc người dùng mở hộp (<c>UpdatedDate</c>, chưa sửa lần nào thì <c>CreatedDate</c>) — lệch lúc lưu ⇒ ERR-STATE «Dữ liệu đã được người khác thay đổi…» (<c>Field = ExpectedUpdatedDate</c>), KHÔNG ghi (A-140 C2 / A-141; dev chốt theo đề xuất reviewer 2026-12-03, A-142).
    /// Giao diện gửi lại NGUYÊN chuỗi nhận từ máy chủ; <c>DateTime?</c> + <c>[Required]</c>: thiếu ⇒ từ chối (lessons #13, không mặc định).
    /// </summary>
    [Required(ErrorMessage = CatalogEditStamp.ExpectedRequiredMessage)]
    public DateTime? ExpectedUpdatedDate { get; set; }
}
