using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Trường chung của lệnh Thêm / Sửa cấu hình nhà cung cấp (R-09-04-3…8, -19, -33). Không <c>HotelId</c> (A-83).
/// [Security] <see cref="ApiSecret"/> và <see cref="Keys"/> CHỈ đi vào — không có trong bất kỳ phản hồi nào; lớp KHÔNG ghi đè <c>ToString</c>.
/// </summary>
public abstract class EInvoiceProviderCommandBase
{
    /// <summary>Mã nhà cung cấp chọn trong danh sách bộ chuyển đổi.</summary>
    [Required(ErrorMessage = "Nhà cung cấp không được để trống")]
    [MaxLength(EInvoiceProviderConfig.ProviderCodeMaxLength, ErrorMessage = "Nhà cung cấp tối đa 50 ký tự")]
    public string? ProviderCode { get; set; }

    /// <summary>Mẫu số.</summary>
    [Required(ErrorMessage = "Mẫu số không được để trống")]
    [MaxLength(EInvoiceProviderConfig.TemplateNoMaxLength, ErrorMessage = "Mẫu số tối đa 20 ký tự")]
    public string? TemplateNo { get; set; }

    /// <summary>Ký hiệu.</summary>
    [Required(ErrorMessage = "Ký hiệu không được để trống")]
    [MaxLength(EInvoiceProviderConfig.SeriesSymbolMaxLength, ErrorMessage = "Ký hiệu tối đa 20 ký tự")]
    public string? SeriesSymbol { get; set; }

    /// <summary>Địa chỉ kết nối.</summary>
    [Required(ErrorMessage = "Địa chỉ kết nối không được để trống")]
    [MaxLength(EInvoiceProviderConfig.ApiEndpointMaxLength, ErrorMessage = "Địa chỉ kết nối tối đa 500 ký tự")]
    public string? ApiEndpoint { get; set; }

    /// <summary>Tên đăng nhập (gửi nguyên ô; trống = không có).</summary>
    [MaxLength(EInvoiceProviderConfig.ApiUsernameMaxLength, ErrorMessage = "Tên đăng nhập tối đa 200 ký tự")]
    public string? ApiUsername { get; set; }

    /// <summary>Khoá bí mật: <c>null</c> = giữ · <c>""</c> = xoá · khác = thay (R-09-04-9).</summary>
    [MaxLength(EInvoiceProviderConfig.ApiSecretMaxLength, ErrorMessage = "Khoá bí mật tối đa 1000 ký tự")]
    public string? ApiSecret { get; set; }

    /// <summary>Khoá riêng của bộ chuyển đổi.</summary>
    public List<EInvoiceProviderKeyInput?>? Keys { get; set; }

    /// <summary>Nhãn môi trường — bắt buộc chọn, không mặc định (R-09-04-19).</summary>
    [Required(ErrorMessage = "Môi trường không được để trống")]
    public EInvoiceEnvironment? EnvironmentLabel { get; set; }

    /// <summary>Hiệu lực từ (giờ Việt Nam).</summary>
    [Required(ErrorMessage = "Hiệu lực từ không được để trống")]
    public DateTime? EffectiveFrom { get; set; }

    /// <summary>Mã ý định thao tác (R-09-04-33).</summary>
    [Required(ErrorMessage = "Mã yêu cầu không được để trống")]
    [MaxLength(CommandRequestGuard.RequestIdMaxLength, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string RequestId { get; set; } = string.Empty;
}
