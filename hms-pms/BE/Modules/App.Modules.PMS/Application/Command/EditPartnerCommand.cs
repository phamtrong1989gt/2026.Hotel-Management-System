using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh sửa đối tác (PUT Edit). Tập trường = tập Thêm + <c>Id</c>; <see cref="HotelId"/> chỉ để đối chiếu (khách sạn của bản ghi bất biến — R-03-02-1); KHÔNG có <c>IsDefault</c> (R-03-02-22/24).
/// <para>[Rule] <see cref="Status"/> là <c>bool?</c> + <c>[Required]</c> (KHÔNG mặc định — lessons #13): client bỏ trường ⇒ bị từ chối, không lặng lẽ bật lại đối tác đã Ngừng sử dụng.</para>
/// </summary>
public class EditPartnerCommand
{
    private string _code = string.Empty;
    private string _name = string.Empty;
    private string? _taxCode;
    private string? _phone;
    private string? _email;
    private string? _address;

    /// <summary>Id đối tác cần sửa.</summary>
    [Range(1, int.MaxValue, ErrorMessage = "Id đối tác không hợp lệ")]
    public int Id { get; set; }

    /// <summary>Khách sạn giao diện đang XEM — chỉ để đối chiếu (A-88): khác khách sạn của vai trò ⇒ 403. KHÔNG bao giờ ghi vào bản ghi.</summary>
    public int? HotelId { get; set; }

    /// <summary>Nhóm nguồn khách; đổi sang nhóm khác thì nhóm mới phải đang Sử dụng (R-03-02-3/17).</summary>
    [Range(1, int.MaxValue, ErrorMessage = "Bắt buộc nhập")]
    public int PartnerGroupId { get; set; }

    /// <summary>Mã đối tác — bắt buộc, ≤ 50; sửa được (R-03-02-5).</summary>
    [Required(ErrorMessage = "Bắt buộc nhập")]
    [MaxLength(50, ErrorMessage = "Tối đa 50 ký tự")]
    public string Code
    {
        get => _code;
        set => _code = value?.Trim() ?? string.Empty;
    }

    /// <summary>Tên đối tác — bắt buộc, ≤ 200.</summary>
    [Required(ErrorMessage = "Bắt buộc nhập")]
    [MaxLength(200, ErrorMessage = "Tối đa 200 ký tự")]
    public string Name
    {
        get => _name;
        set => _name = value?.Trim() ?? string.Empty;
    }

    /// <summary>Mã số thuế — tuỳ chọn, ≤ 20.</summary>
    [MaxLength(20, ErrorMessage = "Tối đa 20 ký tự")]
    public string? TaxCode
    {
        get => _taxCode;
        set => _taxCode = PartnerRules.Clean(value);
    }

    /// <summary>Điện thoại — tuỳ chọn, ≤ 20.</summary>
    [MaxLength(20, ErrorMessage = "Tối đa 20 ký tự")]
    public string? Phone
    {
        get => _phone;
        set => _phone = PartnerRules.Clean(value);
    }

    /// <summary>Email — tuỳ chọn, ≤ 100; chỉ kiểm dạng khi ĐỔI so với giá trị đang lưu (R-03-02-12).</summary>
    [MaxLength(100, ErrorMessage = "Tối đa 100 ký tự")]
    public string? Email
    {
        get => _email;
        set => _email = PartnerRules.Clean(value);
    }

    /// <summary>Địa chỉ — tuỳ chọn, ≤ 200.</summary>
    [MaxLength(200, ErrorMessage = "Tối đa 200 ký tự")]
    public string? Address
    {
        get => _address;
        set => _address = PartnerRules.Clean(value);
    }

    /// <summary>Trạng thái — bắt buộc gửi; đối tác mặc định không tắt được (R-03-02-24).</summary>
    [Required(ErrorMessage = "Bắt buộc nhập")]
    public bool? Status { get; set; }

    /// <summary>true = người dùng đã chọn «Vẫn lưu» ở hộp cảnh báo trùng mềm (R-03-02-10).</summary>
    public bool? ConfirmWarnings { get; set; }

    /// <summary>
    /// Mốc của đối tác lúc người dùng mở hộp Sửa (<c>UpdatedDate</c>, chưa sửa lần nào thì <c>CreatedDate</c>) — lệch lúc lưu (người khác đã sửa / bật-tắt hàng loạt) ⇒ ERR-STATE «Dữ liệu đã được người khác thay đổi…»
    /// (<c>Field = ExpectedUpdatedDate</c>), giao diện nạp lại (A-140 C2, A-141; <see cref="CatalogEditStamp"/>). Giao diện gửi lại NGUYÊN chuỗi nhận từ máy chủ; <c>DateTime?</c> + <c>[Required]</c>: thiếu ⇒ từ chối (không mặc định). KHÔNG lưu.
    /// </summary>
    [Required(ErrorMessage = CatalogEditStamp.ExpectedRequiredMessage)]
    public DateTime? ExpectedUpdatedDate { get; set; }
}
