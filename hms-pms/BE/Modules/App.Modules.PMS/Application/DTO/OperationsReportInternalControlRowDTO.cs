using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Một dòng Đền bù và điều chỉnh (R-15-12-16…19); hàng Tổng: Label = «Tổng».</summary>
public class OperationsReportInternalControlRowDTO
{
    /// <summary>Nhãn dòng (người / tháng / người · tháng / «Tổng»).</summary>
    public string? Label { get; set; }

    /// <summary>Người ghi (CreatedUser) — trống ở Theo tháng.</summary>
    public int? UserId { get; set; }

    /// <summary>Tên người ghi (lõi).</summary>
    public MinApplicationUserDTO? UserObject { get; set; }

    /// <summary>Tháng (ngày 1) — trống ở Theo người.</summary>
    public DateTime? Month { get; set; }

    /// <summary>Số giao dịch đền bù.</summary>
    public int CompensationCount { get; set; }

    /// <summary>Đền bù — Tổng cộng (số đối Σ Total).</summary>
    public decimal CompensationTotal { get; set; }

    /// <summary>Đền bù — Trong đó doanh thu thuần (số đối Σ TotalFirstTax).</summary>
    public decimal CompensationNet { get; set; }

    /// <summary>Số giao dịch điều chỉnh.</summary>
    public int AdjustmentCount { get; set; }

    /// <summary>Điều chỉnh — Tổng cộng.</summary>
    public decimal AdjustmentTotal { get; set; }

    /// <summary>Điều chỉnh — Trong đó doanh thu thuần.</summary>
    public decimal AdjustmentNet { get; set; }

    /// <summary>Giảm trừ = đền bù + điều chỉnh.</summary>
    public decimal Deduction { get; set; }

    /// <summary>Doanh thu phòng (mẫu số).</summary>
    public decimal RoomRevenue { get; set; }

    /// <summary>Tỷ lệ % (null ⇒ «-»).</summary>
    public decimal? Percent { get; set; }
}
