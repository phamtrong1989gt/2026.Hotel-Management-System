using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh CMD-09 «ghi đồng ý bật» (không endpoint — gọi qua <c>ICustomerCommands</c> từ form thêm khách và MOD-06; R-03-04-15…20). Một lệnh = MỘT kênh.
/// </summary>
public class GrantCustomerConsentCommand
{
    /// <summary>Khách sạn của đơn / form gọi — PHẢI bằng khách sạn của ngữ cảnh.</summary>
    public int? HotelId { get; set; }

    /// <summary>Khách cùng khách sạn.</summary>
    public int CustomerId { get; set; }

    /// <summary>Kênh: Email hoặc SMS.</summary>
    public ENotificationChannel? Channel { get; set; }

    /// <summary>Chỉ nhận <c>true</c> (tắt đồng ý chỉ làm ở hộp thoại).</summary>
    public bool? IsAllowed { get; set; }

    /// <summary>Chỉ <see cref="EConsentSource.GuestForm"/> hoặc <see cref="EConsentSource.CheckIn"/>.</summary>
    public EConsentSource? ConsentSource { get; set; }

    /// <summary>Mã ý định thao tác, sinh một lần mỗi ý định (≤ 64 — DC-08).</summary>
    public string RequestId { get; set; } = string.Empty;
}
