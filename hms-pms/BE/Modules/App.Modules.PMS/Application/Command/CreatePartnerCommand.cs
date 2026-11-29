using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh thêm đối tác (POST Create) — ĐƯỜNG THÊM DUY NHẤT: hộp thoại của F-03-02, MỖI DÒNG của Nhập Excel (<c>PartnerImportService</c>) và «Tạo đối tác từ khách này» của module Customer (R-03-03-56).
/// Tập trường = cột nghiệp vụ của <c>Partner</c> + <see cref="HotelId"/> (chỉ đối chiếu) + <see cref="ConfirmWarnings"/>; KHÔNG có <c>IsDefault</c> (hệ thống đặt — R-03-02-22) và 4 cột kiểm toán (máy chủ điền).
/// <para>[Rule] Mã và Tên bỏ khoảng trắng đầu / cuối ngay khi gán (R-03-02-4/6); ô tuỳ chọn cắt khoảng trắng, rỗng ⇒ <c>null</c>.</para>
/// </summary>
public class CreatePartnerCommand
{
    private string _code = string.Empty;
    private string _name = string.Empty;
    private string? _taxCode;
    private string? _phone;
    private string? _email;
    private string? _address;

    /// <summary>Khách sạn giao diện đang XEM — chỉ là LỰA CHỌN để đối chiếu (A-88): khác khách sạn của vai trò ⇒ 403 (HOTEL_MISMATCH, R-03-02-1). Trống = khách sạn của vai trò. KHÔNG bao giờ ghi vào bản ghi.</summary>
    public int? HotelId { get; set; }

    /// <summary>Nhóm nguồn khách cùng khách sạn, đang Sử dụng (R-03-02-3).</summary>
    [Range(1, int.MaxValue, ErrorMessage = "Bắt buộc nhập")]
    public int PartnerGroupId { get; set; }

    /// <summary>Mã đối tác — bắt buộc, ≤ 50 (R-03-02-4).</summary>
    [Required(ErrorMessage = "Bắt buộc nhập")]
    [MaxLength(50, ErrorMessage = "Tối đa 50 ký tự")]
    public string Code
    {
        get => _code;
        set => _code = value?.Trim() ?? string.Empty;
    }

    /// <summary>Tên đối tác — bắt buộc, ≤ 200 (R-03-02-6); KHÔNG chặn trùng (R-03-02-7).</summary>
    [Required(ErrorMessage = "Bắt buộc nhập")]
    [MaxLength(200, ErrorMessage = "Tối đa 200 ký tự")]
    public string Name
    {
        get => _name;
        set => _name = value?.Trim() ?? string.Empty;
    }

    /// <summary>Mã số thuế — tuỳ chọn, ≤ 20 (R-03-02-11; thiếu / sai số chữ số chỉ cảnh báo — R-03-02-13).</summary>
    [MaxLength(20, ErrorMessage = "Tối đa 20 ký tự")]
    public string? TaxCode
    {
        get => _taxCode;
        set => _taxCode = PartnerRules.Clean(value);
    }

    /// <summary>Điện thoại — tuỳ chọn, ≤ 20 (R-03-02-11).</summary>
    [MaxLength(20, ErrorMessage = "Tối đa 20 ký tự")]
    public string? Phone
    {
        get => _phone;
        set => _phone = PartnerRules.Clean(value);
    }

    /// <summary>Email — tuỳ chọn, ≤ 100, có nhập thì đúng dạng (R-03-02-12, kiểm ở dịch vụ).</summary>
    [MaxLength(100, ErrorMessage = "Tối đa 100 ký tự")]
    public string? Email
    {
        get => _email;
        set => _email = PartnerRules.Clean(value);
    }

    /// <summary>Địa chỉ — tuỳ chọn, ≤ 200 (R-03-02-11/32).</summary>
    [MaxLength(200, ErrorMessage = "Tối đa 200 ký tự")]
    public string? Address
    {
        get => _address;
        set => _address = PartnerRules.Clean(value);
    }

    /// <summary>Trạng thái — mặc định true (Sử dụng) khi thêm (R-03-02-18).</summary>
    public bool Status { get; set; } = true;

    /// <summary>true = người dùng đã chọn «Vẫn tạo mới» ở hộp cảnh báo trùng mềm (R-03-02-9); trống / false mà có đối tác trùng ⇒ không ghi.</summary>
    public bool? ConfirmWarnings { get; set; }
}
