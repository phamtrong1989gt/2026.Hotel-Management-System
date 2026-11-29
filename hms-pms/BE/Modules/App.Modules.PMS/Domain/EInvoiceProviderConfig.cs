using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using App.Modules.PMS.Domain.HotelScope;
using PTCore.Domain.Core;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Dòng cấu hình nhà cung cấp hoá đơn điện tử của MỘT khách sạn (MOD-09 · F-09-04, module #33). Đổi nhà cung cấp là THÊM dòng mới (R-09-04-13); KHÔNG có thao tác xoá (R-09-04-15). Khoá riêng của nhà cung cấp ở <see cref="EInvoiceProviderConfigValue"/>.
/// Entity THEO KHÁCH SẠN: cài <see cref="IHotelScoped"/>, repository kế thừa <c>HotelScopedRepository</c>. Cột theo <c>_architecture/sql-table/EInvoiceProviderConfig.sql</c>; không khoá ngoại vật lý (A-60).
/// </summary>
/// <remarks>
/// [Security] <see cref="ApiSecret"/> là CỘT MÃ HOÁ của lõi (<c>ApiSecretEnc</c>, AES-256-GCM; R-09-04-9): CSDL chỉ chứa bản mã; KHÔNG đưa vào DTO trả ra, KHÔNG ghi log / nhật ký / câu lỗi, KHÔNG lọc / sắp theo cột (chỉ <c>!= null</c>).
/// Ghi: null = giữ nguyên · chuỗi rỗng = xoá (quy ước ở dịch vụ).
/// </remarks>
public class EInvoiceProviderConfig : IAggregateRoot, IHotelScoped
{
    /// <summary>Độ dài tối đa của mã nhà cung cấp.</summary>
    public const int ProviderCodeMaxLength = 50;

    /// <summary>Độ dài tối đa của mẫu số.</summary>
    public const int TemplateNoMaxLength = 20;

    /// <summary>Độ dài tối đa của ký hiệu.</summary>
    public const int SeriesSymbolMaxLength = 20;

    /// <summary>Độ dài tối đa của địa chỉ kết nối.</summary>
    public const int ApiEndpointMaxLength = 500;

    /// <summary>Độ dài tối đa của tên đăng nhập.</summary>
    public const int ApiUsernameMaxLength = 200;

    /// <summary>Độ dài tối đa của khoá bí mật (bản rõ, ký tự).</summary>
    public const int ApiSecretMaxLength = 1000;

    /// <summary>Độ dài cột <c>ApiSecretEnc</c> (byte, gồm phần thêm của bản mã).</summary>
    public const int ApiSecretColumnBytes = 3072;

    /// <summary>Khoá chính (IDENTITY).</summary>
    public int Id { get; set; }

    /// <summary>Khách sạn (A-10) — do repository có phạm vi đóng dấu từ ngữ cảnh (A-83), bất biến (R-09-04-1).</summary>
    public int HotelId { get; set; }

    /// <summary>Mã nhà cung cấp trong danh sách bộ chuyển đổi đã cài; khoá sau khi có hoá đơn dùng (R-09-04-5, -16).</summary>
    [Required]
    [MaxLength(ProviderCodeMaxLength)]
    public string ProviderCode { get; set; } = string.Empty;

    /// <summary>Mẫu số hoá đơn mặc định; khoá sau khi có hoá đơn dùng.</summary>
    [Required]
    [MaxLength(TemplateNoMaxLength)]
    public string TemplateNo { get; set; } = string.Empty;

    /// <summary>Ký hiệu hoá đơn mặc định; khoá sau khi có hoá đơn dùng.</summary>
    [Required]
    [MaxLength(SeriesSymbolMaxLength)]
    public string SeriesSymbol { get; set; } = string.Empty;

    /// <summary>Địa chỉ kết nối tuyệt đối <c>https://</c> (ngoại lệ máy cục bộ khi Thử — R-09-04-4).</summary>
    [Required]
    [MaxLength(ApiEndpointMaxLength)]
    public string ApiEndpoint { get; set; } = string.Empty;

    /// <summary>Tên đăng nhập (không bí mật, hiện và ghi nhật ký — R-09-04-36); bắt buộc theo bộ chuyển đổi.</summary>
    [MaxLength(ApiUsernameMaxLength)]
    public string? ApiUsername { get; set; }

    /// <summary>Khoá hoặc mật khẩu — CỘT MÃ HOÁ <c>ApiSecretEnc</c>; <c>null</c> = chưa đặt (R-09-04-9, -38).</summary>
    [EncryptedColumn(ApiSecretColumnBytes)]
    [Column("ApiSecretEnc")]
    public string? ApiSecret { get; set; }

    /// <summary>Đang hoạt động (R-09-04-11).</summary>
    public bool IsActive { get; set; }

    /// <summary>Bắt đầu hiệu lực, giờ Việt Nam UTC+7.</summary>
    public DateTime EffectiveFrom { get; set; }

    /// <summary>Kết thúc hiệu lực (trống = đang mở); lớn hơn <see cref="EffectiveFrom"/>.</summary>
    public DateTime? EffectiveTo { get; set; }

    /// <summary>Nhãn môi trường; trống (dòng có từ trước) được coi là Thử (R-09-04-19).</summary>
    public EInvoiceEnvironment? EnvironmentLabel { get; set; }

    /// <summary>Ngày tạo (AUD4, A-59).</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người tạo — 0 = Hệ thống.</summary>
    public int CreatedUser { get; set; }

    /// <summary>Ngày sửa gần nhất.</summary>
    public DateTime? UpdatedDate { get; set; }

    /// <summary>Người sửa gần nhất.</summary>
    public int? UpdatedUser { get; set; }
}
