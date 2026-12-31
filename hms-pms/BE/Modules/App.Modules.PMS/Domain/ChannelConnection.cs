using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using App.Modules.PMS.Domain.HotelScope;
using PTCore.Domain.Core;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Cấu hình kết nối Hotel Link của MỘT khách sạn — <c>dbo.ChannelConnection</c> (MOD-16, F-16-01). Chỉ người dùng ghi; job ghi <see cref="ChannelConnectionState"/>.
/// Nguồn DDL: <c>_architecture/sql-table/ChannelConnection.sql</c>.
/// </summary>
public class ChannelConnection : IAggregateRoot, IHotelScoped
{
    public const int PropertyCodeMaxLength = 100;
    public const int AuthKeyMaxLength = 200;
    public const int AuthKeyColumnBytes = 1024;
    public const int WebhookKeyMaxLength = 64;
    public const string HotelLinkProvider = "HOTELLINK";

    public int Id { get; set; }

    public int HotelId { get; set; }

    [MaxLength(30)]
    public string ProviderCode { get; set; } = HotelLinkProvider;

    /// <summary>Mã khách sạn trên Hotel Link (<c>Credential.HotelId</c>).</summary>
    [MaxLength(PropertyCodeMaxLength)]
    public string? PropertyCode { get; set; }

    /// <summary>Khoá xác thực của khách sạn — CỘT MÃ HOÁ <c>AuthKeyEnc</c>; không hiện lại, không vào nhật ký (R-16-01-4).</summary>
    [EncryptedColumn(AuthKeyColumnBytes)]
    [Column("AuthKeyEnc")]
    public string? AuthKey { get; set; }

    public EChannelMode Mode { get; set; }

    /// <summary>Nguồn đặt phòng mặc định của đơn kênh.</summary>
    public int? BookingStatusId { get; set; }

    /// <summary>Đối tác mặc định của đơn kênh.</summary>
    public int? PartnerId { get; set; }

    /// <summary>Hình thức thanh toán mặc định của đơn kênh.</summary>
    public int? PaymentId { get; set; }

    public bool PushEnabled { get; set; } = true;

    public int PushIntervalMinutes { get; set; } = 5;

    public int PushDays { get; set; } = 365;

    public bool PullEnabled { get; set; } = true;

    public int PullIntervalMinutes { get; set; } = 1;

    public int PullLookbackDays { get; set; } = 3;

    /// <summary>Mã bí mật trong địa chỉ webhook, sinh khi tạo dòng.</summary>
    [MaxLength(WebhookKeyMaxLength)]
    public string WebhookKey { get; set; } = string.Empty;

    public DateTime CreatedDate { get; set; }

    public int CreatedUser { get; set; }

    public DateTime? UpdatedDate { get; set; }

    public int? UpdatedUser { get; set; }
}
