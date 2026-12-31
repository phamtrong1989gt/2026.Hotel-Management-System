namespace App.Modules.PMS.Application.HotelLink;

/// <summary>Định danh một khách sạn khi gọi Hotel Link. <see cref="ToString"/> không in khoá.</summary>
public sealed class HotelLinkCredential
{
    public HotelLinkCredential(int hotelId, string propertyCode, string authKey)
    {
        HotelId = hotelId;
        PropertyCode = propertyCode;
        AuthKey = authKey;
    }

    /// <summary>Id khách sạn của PMS — khoá giãn cách giữa các lần gọi.</summary>
    public int HotelId { get; }

    /// <summary>Mã khách sạn trên Hotel Link.</summary>
    public string PropertyCode { get; }

    public string AuthKey { get; }

    public override string ToString() => $"Hotel Link {PropertyCode} (khách sạn {HotelId})";
}
