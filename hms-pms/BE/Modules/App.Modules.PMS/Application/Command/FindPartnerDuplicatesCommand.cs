using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh tìm đối tác trùng mềm cho hộp cảnh báo M4 (POST FindDuplicates; R-03-02-8…10). <see cref="Id"/> có = đang sửa: loại trừ chính nó và chỉ tìm khi Tên / Mã số thuế / Điện thoại ĐỔI so với giá trị đang lưu.
/// Giá trị cắt khoảng trắng đầu cuối như lúc lưu.
/// </summary>
public class FindPartnerDuplicatesCommand
{
    private string? _name;
    private string? _taxCode;
    private string? _phone;

    /// <summary>Id đối tác đang sửa; trống = đang thêm.</summary>
    [Range(1, int.MaxValue, ErrorMessage = "Id đối tác không hợp lệ")]
    public int? Id { get; set; }

    /// <summary>Tên đang nhập.</summary>
    [MaxLength(200, ErrorMessage = "Tối đa 200 ký tự")]
    public string? Name
    {
        get => _name;
        set => _name = PartnerRules.Clean(value);
    }

    /// <summary>Mã số thuế đang nhập.</summary>
    [MaxLength(20, ErrorMessage = "Tối đa 20 ký tự")]
    public string? TaxCode
    {
        get => _taxCode;
        set => _taxCode = PartnerRules.Clean(value);
    }

    /// <summary>Điện thoại đang nhập.</summary>
    [MaxLength(20, ErrorMessage = "Tối đa 20 ký tự")]
    public string? Phone
    {
        get => _phone;
        set => _phone = PartnerRules.Clean(value);
    }
}
