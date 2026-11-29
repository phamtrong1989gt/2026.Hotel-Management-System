using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Phần chung 12 ô nhập của hồ sơ khách (lớp cha của lệnh Thêm, Sửa và CMD-04) — bộ gán CHUẨN HOÁ ngay khi nhận nên giới hạn độ dài tính SAU chuẩn hoá (R-03-03-6/9/19):
/// họ tên cắt + gộp khoảng trắng; số giấy tờ chữ hoa, bỏ trắng và «-»; điện thoại giữ nguyên văn (chỉ khoảng trắng ⇒ trống); email / địa chỉ / ghi chú cắt hai đầu; ngày sinh chỉ lấy phần ngày.
/// </summary>
public abstract class CustomerInputCommand
{
    private string _fullName = string.Empty;
    private string? _identificationCard;
    private string? _phone;
    private string? _email;
    private string? _address;
    private string? _note;
    private DateTime? _birthday;

    /// <summary>Họ tên — bắt buộc, ≤ 100 (R-03-03-6).</summary>
    [Required(ErrorMessage = CustomerRules.RequiredMessage)]
    [MaxLength(100, ErrorMessage = "Tối đa 100 ký tự")]
    public string FullName
    {
        get => _fullName;
        set => _fullName = CustomerRules.NormalizeFullName(value);
    }

    /// <summary>Giới tính — bắt buộc (R-03-03-7); <c>null</c> = chưa chọn.</summary>
    [Required(ErrorMessage = CustomerRules.RequiredMessage)]
    public ESex? Sex { get; set; }

    /// <summary>Quốc tịch — bắt buộc (R-03-03-8).</summary>
    [Range(1, int.MaxValue, ErrorMessage = CustomerRules.RequiredMessage)]
    public int NationalityId { get; set; }

    /// <summary>Số giấy tờ — tuỳ chọn, ≤ 50 sau chuẩn hoá (R-03-03-19).</summary>
    [MaxLength(50, ErrorMessage = "Tối đa 50 ký tự")]
    public string? IdentificationCard
    {
        get => _identificationCard;
        set => _identificationCard = CustomerRules.NormalizeIdentificationCard(value);
    }

    /// <summary>Loại giấy tờ — đi cùng số giấy tờ (R-03-03-22).</summary>
    public EIdentificationType? IdentificationType { get; set; }

    /// <summary>Điện thoại — tuỳ chọn, ≤ 20, lưu nguyên văn (R-03-03-11).</summary>
    [MaxLength(20, ErrorMessage = "Tối đa 20 ký tự")]
    public string? Phone
    {
        get => _phone;
        set => _phone = CustomerRules.BlankToNull(value);
    }

    /// <summary>Email — tuỳ chọn, ≤ 100 (R-03-03-14; dạng kiểm ở dịch vụ vì Sửa chỉ kiểm khi đổi — R-03-03-15).</summary>
    [MaxLength(100, ErrorMessage = "Tối đa 100 ký tự")]
    public string? Email
    {
        get => _email;
        set => _email = CustomerRules.Clean(value);
    }

    /// <summary>Địa chỉ — tuỳ chọn, ≤ 200.</summary>
    [MaxLength(200, ErrorMessage = "Tối đa 200 ký tự")]
    public string? Address
    {
        get => _address;
        set => _address = CustomerRules.Clean(value);
    }

    /// <summary>Ngày sinh — tuỳ chọn, chỉ phần ngày (R-03-03-10).</summary>
    public DateTime? Birthday
    {
        get => _birthday;
        set => _birthday = value?.Date;
    }

    /// <summary>Hạng khách — tuỳ chọn, chọn mới phải đang Sử dụng (R-03-03-16).</summary>
    public int? GuestClassId { get; set; }

    /// <summary>Nhân viên chăm sóc — người dùng của lõi (R-03-03-16).</summary>
    public int? CareStaffId { get; set; }

    /// <summary>Ghi chú nội bộ — tuỳ chọn, ≤ 2000.</summary>
    [MaxLength(2000, ErrorMessage = "Tối đa 2000 ký tự")]
    public string? Note
    {
        get => _note;
        set => _note = CustomerRules.Clean(value);
    }
}
