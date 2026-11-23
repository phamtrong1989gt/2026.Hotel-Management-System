using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh thêm loại dịch vụ (POST Create) — cũng là lệnh ghi MỖI DÒNG của Nhập Excel (<c>ServiceTypeImportService</c>). Tập trường = cột nghiệp vụ của <c>ServiceType</c>, bỏ khoá chính, <c>HotelId</c> (máy chủ đặt từ ngữ cảnh khách sạn của vai trò — R-02-09-1, A-83)
/// và 4 cột kiểm toán (máy chủ điền — R-02-09-20).
/// <para>[Rule] Mã và Tên được BỎ KHOẢNG TRẮNG ĐẦU / CUỐI ngay khi gán (BR-M02-151) nên mọi kiểm tra sau đó (bắt buộc, độ dài, trùng) chạy trên giá trị đã cắt — kể cả khi gọi thẳng API. KHÔNG luật tập ký tự cho Mã (nguồn không đặt).</para>
/// <para>[Rule] <see cref="Nature"/> và <see cref="RequireRoom"/> khai kiểu CHO PHÉP «chưa chọn» (<c>?</c> + <c>[Required]</c>), KHÔNG <c>required</c> và KHÔNG mặc định: host dùng Newtonsoft nên client bỏ trường mà kiểu không-null lặng lẽ cho 0 / <c>false</c>
/// (R-02-09-8/9, prep-prompt dev chốt 2026-11-22). Luật chéo trường Bản chất ↔ Loại thanh toán cài ở <see cref="Validate"/> (<see cref="ServiceTypeRules"/>).</para>
/// </summary>
public class CreateServiceTypeCommand : IValidatableObject
{
    private string _code = string.Empty;
    private string _name = string.Empty;

    /// <summary>Mã loại dịch vụ — bắt buộc, ≤ 50, KHÔNG luật tập ký tự (R-02-09-2, BR-M02-005/151); cắt khoảng trắng đầu / cuối khi gán.</summary>
    [Required(ErrorMessage = "Mã không được để trống")]
    [MaxLength(50, ErrorMessage = "Mã tối đa 50 ký tự")]
    public string Code
    {
        get => _code;
        set => _code = value?.Trim() ?? string.Empty;
    }

    /// <summary>Tên loại dịch vụ — bắt buộc, ≤ 200 tính SAU khi cắt khoảng trắng (R-02-09-3, BR-M02-006/151).</summary>
    [Required(ErrorMessage = "Tên không được để trống")]
    [MaxLength(200, ErrorMessage = "Tên tối đa 200 ký tự")]
    public string Name
    {
        get => _name;
        set => _name = value?.Trim() ?? string.Empty;
    }

    /// <summary>Bản chất — bắt buộc chọn, ∈ {0 Doanh thu, 1 Thanh toán}, KHÔNG mặc định (R-02-09-8, BR-M02-056); ngoài miền bị <see cref="Validate"/> từ chối.</summary>
    [Required(ErrorMessage = "Bản chất không được để trống")]
    public EServiceTypeNature? Nature { get; set; }

    /// <summary>Gắn phòng — BẮT BUỘC chọn Có / Không, KHÔNG điền sẵn ở máy chủ (R-02-09-9, BR-M02-056/154); <c>null</c> = chưa chọn ⇒ bị từ chối.</summary>
    [Required(ErrorMessage = "Gắn phòng không được để trống")]
    public bool? RequireRoom { get; set; }

    /// <summary>Loại thanh toán — bắt buộc ∈ {0..3} khi Bản chất = Thanh toán, PHẢI trống khi Doanh thu (R-02-09-10, BR-M02-057, A-62); thiếu / thừa / ngoài miền ⇒ «Loại thanh toán không hợp lệ».</summary>
    public EServiceTypePaymentKind? PaymentKind { get; set; }

    /// <summary>Sử dụng / Ngừng sử dụng — mặc định bật khi THÊM (R-02-09-15).</summary>
    public bool Status { get; set; } = true;

    /// <summary>
    /// Hàm làm gì: kiểm luật chéo trường Bản chất ↔ Loại thanh toán (R-02-09-8…10) — chạy sau khi các kiểm tra thuộc tính đạt (cơ chế của <c>Validator</c> / ASP.NET), nên Bản chất đã có giá trị. Tham số: <paramref name="validationContext"/> — ngữ cảnh kiểm (không dùng).
    /// Trả về: lỗi mang tên trường <c>PaymentKind</c> / <c>Nature</c>; rỗng = hợp lệ. Tác dụng phụ: không.
    /// </summary>
    /// <param name="validationContext">Ngữ cảnh kiểm của <c>Validator</c>.</param>
    /// <returns>Các lỗi chéo trường.</returns>
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext) => ServiceTypeRules.Validate(Nature, PaymentKind);
}
