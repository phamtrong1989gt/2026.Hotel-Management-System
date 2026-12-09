using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh ĐỔI GIÁ, THUẾ, PHÍ của MỘT dịch vụ Revenue (M02-F10-EDIT_PRICING, R-02-10-15…17; quyền riêng <c>ChangePricing</c>). Cả bốn ô BẮT BUỘC (nullable + <c>[Required]</c> — thiếu ⇒ từ chối, không mặc định về 0 / false).
/// </summary>
public class ChangeServicePricingCommand
{
    /// <summary>Id dịch vụ.</summary>
    [Range(1, int.MaxValue, ErrorMessage = "Id dịch vụ không hợp lệ")]
    public int Id { get; set; }

    /// <summary>Giá niêm yết mới, số nguyên đồng 0…9,999,999,999,999 (R-02-10-9).</summary>
    [Required(ErrorMessage = "Giá không được để trống")]
    public decimal? Price { get; set; }

    /// <summary>Thuế suất (%) mới, 0…100, ≤ 2 chữ số thập phân (R-02-10-10).</summary>
    [Required(ErrorMessage = "Thuế suất không được để trống")]
    public decimal? TaxRate { get; set; }

    /// <summary>Phí dịch vụ (%) mới, 0…100, ≤ 2 chữ số thập phân (R-02-10-11).</summary>
    [Required(ErrorMessage = "Phí dịch vụ không được để trống")]
    public decimal? ServiceCharge { get; set; }

    /// <summary>Giá đã gồm thuế phí mới (R-02-10-14); false bị chặn khi dịch vụ đang gán CANCEL_FEE / COMPENSATION (R-02-10-18).</summary>
    [Required(ErrorMessage = "Giá đã gồm thuế phí không được để trống")]
    public bool? IsNET { get; set; }

    /// <summary>
    /// Mốc của dịch vụ (hộp Đổi giá — giá / thuế / phí là tiền) lúc người dùng mở hộp (<c>UpdatedDate</c>, chưa sửa lần nào thì <c>CreatedDate</c>) — lệch lúc lưu ⇒ ERR-STATE «Dữ liệu đã được người khác thay đổi…» (<c>Field = ExpectedUpdatedDate</c>), KHÔNG ghi (A-140 C2 / A-141; dev chốt theo đề xuất reviewer 2026-12-03, A-142).
    /// Giao diện gửi lại NGUYÊN chuỗi nhận từ máy chủ; <c>DateTime?</c> + <c>[Required]</c>: thiếu ⇒ từ chối (lessons #13, không mặc định).
    /// </summary>
    [Required(ErrorMessage = CatalogEditStamp.ExpectedRequiredMessage)]
    public DateTime? ExpectedUpdatedDate { get; set; }
}
