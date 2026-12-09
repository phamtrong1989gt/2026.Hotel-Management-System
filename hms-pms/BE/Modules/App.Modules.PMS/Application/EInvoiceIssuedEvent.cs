namespace App.Modules.PMS.Application;

/// <summary>Nội dung EV-12 (hoá đơn sang Đã phát hành — R-09-02-16): mã hoá đơn, số, người mua, email, mã tra cứu, mã khách (khi người mua là khách). MOD-14 nhận để gửi email (F-14-04).</summary>
/// <param name="EInvoiceId">Mã hoá đơn.</param>
/// <param name="HotelId">Khách sạn.</param>
/// <param name="InvoiceNumber">Số hoá đơn.</param>
/// <param name="BuyerName">Tên người mua.</param>
/// <param name="BuyerEmail">Email người mua (trống vẫn phát).</param>
/// <param name="LookupCode">Mã tra cứu.</param>
/// <param name="CustomerId">Mã khách khi <c>BuyerSourceType</c> 2.</param>
public sealed record EInvoiceIssuedEvent(int EInvoiceId, int HotelId, string? InvoiceNumber, string BuyerName, string? BuyerEmail, string? LookupCode, int? CustomerId);
