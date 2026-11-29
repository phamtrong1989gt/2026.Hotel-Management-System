namespace App.Modules.PMS.Application.DTO;

/// <summary>Một dòng «Sửa sổ (không có tiền mặt thật)» (R-10-02-19, R-10-05-19 / 24): giao dịch tiền mặt <c>HasRealCash</c> = 0 — KHÔNG vào thu / chi / kỳ vọng.</summary>
public class ShiftSettleRowDTO
{
    /// <summary>Mã giao dịch.</summary>
    public int TransactionId { get; set; }

    /// <summary>Ngày kinh doanh của giao dịch.</summary>
    public DateTime DateSystem { get; set; }

    /// <summary>Tên phương thức.</summary>
    public string ServiceName { get; set; } = string.Empty;

    /// <summary>Số tiền có dấu.</summary>
    public decimal Total { get; set; }
}
