namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh K55 «Ghi đền bù từ khiếu nại» (POST Compensate; F-13-02 R-13-02-3…19). <c>Price</c> = <see cref="Amount"/>, <c>Quantity</c> −1, dịch vụ gán <c>COMPENSATION</c> do máy chủ gán; ghi qua Folio (CMD-02 Normal) — KHÔNG ghi thẳng <c>Transaction</c>.
/// </summary>
public class CompensateComplaintCommand : ComplaintStateCommand
{
    /// <summary><c>TransactionId</c> giao diện đã thấy (trống, hoặc mã giao dịch đền bù đã huỷ — R-13-02-18).</summary>
    public int? ExpectedTransactionId { get; set; }

    /// <summary>Phòng liên quan (phòng-đơn bất kỳ của đơn — R-13-02-8).</summary>
    public int? UseReservationRoomId { get; set; }

    /// <summary>Folio chịu ghi (trống = sổ quỹ chung — R-13-02-9).</summary>
    public int? FolioReservationRoomId { get; set; }

    /// <summary>Trang (bill) — R-13-02-10.</summary>
    public int? Page { get; set; }

    /// <summary>Số tiền đền bù dương, nguyên đồng (R-13-02-11).</summary>
    public decimal? Amount { get; set; }

    /// <summary>Lý do đền bù 1–500 ký tự (vào <c>Transaction.Note</c> — R-13-02-14).</summary>
    public string? Reason { get; set; }

    /// <summary>Ngày hệ thống giao diện đã đọc (VW-01) — bắt buộc (R-13-02-15).</summary>
    public DateTime? ExpectedDate { get; set; }
}
