namespace App.Modules.PMS.Application.Command;

/// <summary>Cặp (mã giao dịch, <c>HasRealCash</c>) của lệnh huỷ (R-08-04-18): chỉ nhận <c>false</c> cho giao dịch tiền mặt thuộc ca đã chốt số đếm.</summary>
public class FolioRealCashFlag
{
    /// <summary>Id giao dịch gốc.</summary>
    public int TransactionId { get; set; }

    /// <summary>Có trả hoặc nhận tiền mặt thật (mặc định true).</summary>
    public bool HasRealCash { get; set; } = true;
}
