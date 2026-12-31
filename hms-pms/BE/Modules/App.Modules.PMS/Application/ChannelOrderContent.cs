namespace App.Modules.PMS.Application;

/// <summary>Nội dung đã CHUẨN HOÁ của một phiên bản đơn kênh — lưu ở <c>ChannelOrder.Content</c> (R-16-06-11). Thứ tự thuộc tính là một phần của <c>VersionHash</c>: chỉ THÊM ở cuối.</summary>
public sealed class ChannelOrderContent
{
    public string? GuestName { get; set; }

    public string? Phone { get; set; }

    public string? Email { get; set; }

    public string? Country { get; set; }

    public string? SourceCode { get; set; }

    public List<ChannelOrderRoomLine> Rooms { get; set; } = [];

    public decimal? TotalAmount { get; set; }

    public string CurrencyCode { get; set; } = "VND";

    public decimal? Deposit { get; set; }

    public decimal? TaxFee { get; set; }

    public decimal? TaxFeeOnArrival { get; set; }

    public string? Discount { get; set; }

    public string? PayAtHotel { get; set; }

    public decimal? PaymentFee { get; set; }

    public List<ChannelOrderExtra> Extras { get; set; } = [];

    public string? Note { get; set; }
}
