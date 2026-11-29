namespace App.Modules.PMS.Application.DTO;

/// <summary>Một dòng «theo ngày kinh doanh» của báo cáo bàn giao (R-10-05-20): nhóm theo <c>Transaction.DateSystem</c>.</summary>
public class ShiftDayRowDTO
{
    /// <summary>Ngày kinh doanh.</summary>
    public DateTime Date { get; set; }

    /// <summary>Thu tiền mặt (<c>HasRealCash</c>).</summary>
    public decimal CashIn { get; set; }

    /// <summary>Chi tiền mặt (<c>HasRealCash</c>).</summary>
    public decimal CashOut { get; set; }

    /// <summary>Sửa sổ (không có tiền mặt thật) — tổng có dấu.</summary>
    public decimal Settle { get; set; }

    /// <summary>Thu không tiền mặt.</summary>
    public decimal NonCashIn { get; set; }

    /// <summary>Chi không tiền mặt.</summary>
    public decimal NonCashOut { get; set; }
}
