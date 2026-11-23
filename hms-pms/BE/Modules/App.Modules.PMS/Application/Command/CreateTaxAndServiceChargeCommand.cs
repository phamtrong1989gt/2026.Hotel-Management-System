using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh THÊM mức thuế phí (F-02-13, ADD) — KHÔNG có <c>HotelId</c> (máy chủ gán từ vai trò — A-83). <see cref="Type"/> và <see cref="Percentage"/> là kiểu «chưa chọn» (<c>?</c> + <c>[Required]</c>): client bỏ trường ⇒ lỗi, KHÔNG lặng lẽ thành Thuế / 0
/// (lessons #13). Miền Mức THEO Loại (Tax 0 / 5 / 8 / 10; ServiceCharge 0–100, ≤ 2 chữ số thập phân) do dịch vụ kiểm bằng <c>TaxAndServiceChargeRules</c> — KHÔNG <c>[Range]</c> ở đây (một miền chung sẽ che câu «Thuế suất chỉ nhận 0, 5, 8 hoặc 10»).
/// Cũng là lệnh của mỗi dòng Nhập Excel (<c>TaxAndServiceChargeImportService</c>).
/// </summary>
public class CreateTaxAndServiceChargeCommand
{
    /// <summary>Loại mức: 0 = Thuế, 1 = Phí dịch vụ — bắt buộc, KHÔNG mặc định (R-02-13-2).</summary>
    [Required(ErrorMessage = "Loại không được để trống")]
    public ETaxServiceChargeType? Type { get; set; }

    /// <summary>Số phần trăm (5 nghĩa là 5%) — bắt buộc; miền theo <see cref="Type"/> (R-02-13-3/4).</summary>
    [Required(ErrorMessage = "Mức (%) không được để trống")]
    public decimal? Percentage { get; set; }

    /// <summary>Trạng thái — mặc định Sử dụng khi THÊM (R-02-13-9).</summary>
    public bool Status { get; set; } = true;
}
