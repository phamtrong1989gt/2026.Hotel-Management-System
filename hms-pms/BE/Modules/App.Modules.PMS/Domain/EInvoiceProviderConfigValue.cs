using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using App.Modules.PMS.Domain.HotelScope;
using PTCore.Domain.Core;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Giá trị MỘT khoá riêng của nhà cung cấp trong một cấu hình (MOD-09 · F-09-04, module #33): duy nhất (<see cref="ProviderConfigId"/>, <see cref="KeyName"/>); «Xoá giá trị» đặt cột trống, giữ dòng (R-09-04-9).
/// Entity THEO KHÁCH SẠN: cài <see cref="IHotelScoped"/> (cùng khách sạn với cấu hình cha — R-09-04-1). Cột theo <c>_architecture/sql-table/EInvoiceProviderConfigValue.sql</c>.
/// </summary>
/// <remarks>[Security] <see cref="Value"/> là CỘT MÃ HOÁ của lõi (<c>ValueEnc</c>) áp cho MỌI khoá riêng, kể cả khoá không bí mật (hệ quả đã chấp nhận — R-09-04-9). Cùng luật như <see cref="EInvoiceProviderConfig.ApiSecret"/>.</remarks>
public class EInvoiceProviderConfigValue : IAggregateRoot, IHotelScoped
{
    /// <summary>Độ dài tối đa của tên khoá.</summary>
    public const int KeyNameMaxLength = 50;

    /// <summary>Độ dài tối đa của giá trị (bản rõ, ký tự).</summary>
    public const int ValueMaxLength = 2000;

    /// <summary>Độ dài cột <c>ValueEnc</c> (byte, gồm phần thêm của bản mã).</summary>
    public const int ValueColumnBytes = 6144;

    /// <summary>Khoá chính (IDENTITY).</summary>
    public int Id { get; set; }

    /// <summary>Khách sạn — bằng khách sạn của cấu hình cha, bất biến.</summary>
    public int HotelId { get; set; }

    /// <summary>Cấu hình cha (<see cref="EInvoiceProviderConfig"/>) cùng khách sạn.</summary>
    public int ProviderConfigId { get; set; }

    /// <summary>Tên khoá riêng, thuộc danh sách của bộ chuyển đổi (R-09-04-7).</summary>
    [Required]
    [MaxLength(KeyNameMaxLength)]
    public string KeyName { get; set; } = string.Empty;

    /// <summary>Giá trị khoá — CỘT MÃ HOÁ <c>ValueEnc</c>; <c>null</c> = chưa đặt hoặc đã xoá.</summary>
    [EncryptedColumn(ValueColumnBytes)]
    [Column("ValueEnc")]
    public string? Value { get; set; }

    /// <summary>Ngày tạo (AUD4, A-59).</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người tạo — 0 = Hệ thống.</summary>
    public int CreatedUser { get; set; }

    /// <summary>Ngày sửa gần nhất.</summary>
    public DateTime? UpdatedDate { get; set; }

    /// <summary>Người sửa gần nhất.</summary>
    public int? UpdatedUser { get; set; }
}
