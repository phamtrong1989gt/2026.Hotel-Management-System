namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh K20 «Thu công nợ đối tác» (POST Create — R-08-11-15…34). <c>HotelId</c> / <c>Kind</c> / <c>DateSystem</c> KHÔNG có (máy chủ gán).
/// <c>RequestId</c> do giao diện sinh MỘT lần khi mở hộp (R-08-11-32); <c>ExpectedDate</c> = ngày hệ thống người dùng thấy (R-08-11-33).
/// </summary>
public class CreatePartnerReceiptCommand
{
    /// <summary>Đối tác nhận phiếu (khác Khách lẻ, cùng khách sạn).</summary>
    public int? PartnerId { get; set; }

    /// <summary>Dịch vụ thanh toán (Payment, không tiền mặt, đang dùng).</summary>
    public int? ServiceId { get; set; }

    /// <summary>Số tiền phiếu (nguyên đồng 1..9,999,999,999,999).</summary>
    public decimal? Amount { get; set; }

    /// <summary>Mã tham chiếu (≤ 50; bắt buộc khi dịch vụ có <c>RequirePaymentRef</c>).</summary>
    public string? PaymentRef { get; set; }

    /// <summary>Ghi chú (≤ 500).</summary>
    public string? Note { get; set; }

    /// <summary>Dòng phân bổ (≤ 200 dòng khác 0).</summary>
    public List<PartnerReceiptAllocationInput>? Allocations { get; set; }

    /// <summary>Người dùng đã xác nhận ghi dù trùng mã tham chiếu (R-08-11-21). Bỏ trường = false ⇒ chỉ hiện lại cảnh báo (an toàn).</summary>
    public bool ConfirmDuplicateRef { get; set; }

    /// <summary>Ngày hệ thống lúc mở hộp (bắt buộc).</summary>
    public DateTime? ExpectedDate { get; set; }

    /// <summary>Mã ý định chống gửi trùng (≤ 64).</summary>
    public string? RequestId { get; set; }
}
