namespace App.Modules.PMS.Application.HotelLink;

/// <summary>Mã thông báo đang dùng.</summary>
/// <param name="Type">Loại (<c>Bearer</c>).</param>
/// <param name="Value">Giá trị.</param>
/// <param name="RefreshAt">Từ mốc này thì xin mã mới.</param>
public sealed record HotelLinkToken(string Type, string Value, DateTime RefreshAt)
{
    public override string ToString() => $"{Type} {HotelLinkRedactor.Mask}";
}
