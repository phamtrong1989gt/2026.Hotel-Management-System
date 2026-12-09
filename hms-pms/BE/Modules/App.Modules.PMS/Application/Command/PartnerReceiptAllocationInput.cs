namespace App.Modules.PMS.Application.Command;

/// <summary>Một dòng phân bổ của lệnh lập phiếu (R-08-11-24…26): dòng số 0 bị bỏ; dòng trùng <c>TransactionId</c> được cộng dồn trước khi so phần còn nợ (decisions #15).</summary>
public class PartnerReceiptAllocationInput
{
    /// <summary>Giao dịch Receivable gốc của đối tác.</summary>
    public int? TransactionId { get; set; }

    /// <summary>Số phân bổ (nguyên đồng, 0 tới phần còn nợ).</summary>
    public decimal? Amount { get; set; }
}
