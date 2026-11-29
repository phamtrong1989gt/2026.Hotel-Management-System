using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh «Tạo đối tác từ khách này» (POST CreatePartner — R-03-03-55…57). Bảy ô của hộp thoại; luật lưu là CỦA module Partner (<c>CreatePartnerCommand</c>), <c>Status</c> luôn Sử dụng (R-03-03-56).
/// Bộ gán cắt khoảng trắng như lệnh thêm đối tác.
/// </summary>
public class CreatePartnerFromCustomerCommand
{
    private string _code = string.Empty;
    private string _name = string.Empty;
    private string? _phone;
    private string? _taxCode;
    private string? _email;
    private string? _address;

    /// <summary>Khách nguồn — máy chủ kiểm lại khách sạn, trạng thái ẩn danh / gộp (R-03-03-55).</summary>
    [Range(1, int.MaxValue, ErrorMessage = CustomerRules.RequiredMessage)]
    public int CustomerId { get; set; }

    /// <summary>Khách sạn đang xem — chỉ để đối chiếu (403 khi khác).</summary>
    public int? HotelId { get; set; }

    /// <summary>Nhóm nguồn khách cùng khách sạn, đang Sử dụng (không điền sẵn).</summary>
    [Range(1, int.MaxValue, ErrorMessage = CustomerRules.RequiredMessage)]
    public int PartnerGroupId { get; set; }

    /// <summary>Mã đối tác (giao diện điền sẵn «KH» + Id khách).</summary>
    [Required(ErrorMessage = CustomerRules.RequiredMessage)]
    [MaxLength(50, ErrorMessage = "Tối đa 50 ký tự")]
    public string Code
    {
        get => _code;
        set => _code = value?.Trim() ?? string.Empty;
    }

    /// <summary>Tên đối tác (điền sẵn họ tên khách).</summary>
    [Required(ErrorMessage = CustomerRules.RequiredMessage)]
    [MaxLength(200, ErrorMessage = "Tối đa 200 ký tự")]
    public string Name
    {
        get => _name;
        set => _name = value?.Trim() ?? string.Empty;
    }

    /// <summary>Điện thoại (điền sẵn).</summary>
    [MaxLength(20, ErrorMessage = "Tối đa 20 ký tự")]
    public string? Phone
    {
        get => _phone;
        set => _phone = CustomerRules.Clean(value);
    }

    /// <summary>Mã số thuế.</summary>
    [MaxLength(20, ErrorMessage = "Tối đa 20 ký tự")]
    public string? TaxCode
    {
        get => _taxCode;
        set => _taxCode = CustomerRules.Clean(value);
    }

    /// <summary>Email.</summary>
    [MaxLength(100, ErrorMessage = "Tối đa 100 ký tự")]
    public string? Email
    {
        get => _email;
        set => _email = CustomerRules.Clean(value);
    }

    /// <summary>Địa chỉ.</summary>
    [MaxLength(200, ErrorMessage = "Tối đa 200 ký tự")]
    public string? Address
    {
        get => _address;
        set => _address = CustomerRules.Clean(value);
    }

    /// <summary>true = «Vẫn tạo mới» ở hộp cảnh báo trùng đối tác.</summary>
    public bool? ConfirmWarnings { get; set; }
}
