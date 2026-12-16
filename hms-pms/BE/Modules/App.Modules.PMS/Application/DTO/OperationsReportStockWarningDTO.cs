namespace App.Modules.PMS.Application.DTO;

/// <summary>Số dòng cảnh báo của báo cáo Tồn kho ngày D (R-15-10-40).</summary>
public class OperationsReportStockWarningDTO
{
    /// <summary>Số dòng Tình trạng «Dưới định mức».</summary>
    public int BelowMinimum { get; set; }

    /// <summary>Số dòng Tình trạng «Âm».</summary>
    public int Negative { get; set; }
}
