namespace App.Modules.PMS.Application.DTO;

/// <summary>Một dòng bảng tiền mặt theo ca (R-15-18-26, 27).</summary>
public class GuestReportShiftRowDTO
{
    /// <summary>Mã ca (null = «Không gắn ca» / hàng Tổng).</summary>
    public int? ShiftId { get; set; }

    /// <summary>Nhãn dòng.</summary>
    public string Label { get; set; } = string.Empty;

    /// <summary>Dòng «Sửa sổ không có tiền thật» (HasRealCash = 0).</summary>
    public bool NoRealCash { get; set; }

    /// <summary>Thu (số dương).</summary>
    public decimal CashIn { get; set; }

    /// <summary>Chi (số dương).</summary>
    public decimal CashOut { get; set; }

    /// <summary>Thực thu tiền mặt = Thu − Chi.</summary>
    public decimal NetCash { get; set; }
}
