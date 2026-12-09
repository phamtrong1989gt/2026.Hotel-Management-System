using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>Tra bill đã lập hoá đơn (M5; F-09-06 R-09-06-28): mã đặt phòng HOẶC mã giao dịch (cần ít nhất một). KHÔNG có <c>HotelId</c> (A-83).</summary>
public class EInvoiceLockSearchCommand
{
    /// <summary>Mã đặt phòng (khớp đủ chuỗi trong khách sạn).</summary>
    [MaxLength(50, ErrorMessage = "Mã đặt phòng tối đa 50 ký tự")]
    public string? BookingReference { get; set; }

    /// <summary>Mã một giao dịch — quy ra bill chứa nó (VW-05).</summary>
    public int? TransactionId { get; set; }
}
