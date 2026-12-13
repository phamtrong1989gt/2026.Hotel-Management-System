namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Số liệu giao dịch của MỘT ca do <c>ITransactionCashReader</c> trả (R-10-02-17 / 19 / 20, R-10-05-17…20 / 24): <c>CashIn</c> = |Σ <c>Total</c> âm|, <c>CashOut</c> = Σ <c>Total</c> dương của nhóm <c>IsCash</c> và <c>HasRealCash</c> = 1;
/// bảng theo phương thức, theo ngày, danh sách sửa sổ và phần đảo dấu. Chưa có #31 Folio ⇒ đọc thẳng bảng Transaction (A-104 mục 2).
/// </summary>
public class ShiftCashAggregateDTO
{
    /// <summary>Tổng thu tiền mặt (thật).</summary>
    public decimal CashIn { get; set; }

    /// <summary>Tổng chi tiền mặt (thật).</summary>
    public decimal CashOut { get; set; }

    /// <summary>Số giao dịch của ca.</summary>
    public int TransactionCount { get; set; }

    /// <summary>Số giao dịch làm nên <see cref="CashIn"/> (tiền mặt thật, <c>Total</c> âm).</summary>
    public int CashInCount { get; set; }

    /// <summary>Số giao dịch làm nên <see cref="CashOut"/> (tiền mặt thật, <c>Total</c> dương).</summary>
    public int CashOutCount { get; set; }

    /// <summary>Tổng hợp theo phương thức.</summary>
    public List<ShiftMethodRowDTO> Methods { get; set; } = [];

    /// <summary>Tổng hợp theo ngày kinh doanh.</summary>
    public List<ShiftDayRowDTO> Days { get; set; } = [];

    /// <summary>Dòng sửa sổ (<c>HasRealCash</c> = 0).</summary>
    public List<ShiftSettleRowDTO> Settles { get; set; } = [];

    /// <summary>Phần 5d: giao dịch đảo dấu tiền mặt.</summary>
    public ShiftReversalDTO Reversals { get; set; } = new();
}
