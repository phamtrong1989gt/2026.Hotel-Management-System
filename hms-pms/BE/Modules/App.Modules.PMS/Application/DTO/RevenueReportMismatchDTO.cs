using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Một nhóm lệch dữ liệu gốc (Tổng cộng ≠ thuần + phí + thuế — R-15-04-21, R-15-08-13): KHÔNG chặn, hiện ở dải cảnh báo (≤ 20).</summary>
public class RevenueReportMismatchDTO
{
    /// <summary>Ngày.</summary>
    public DateTime Date { get; set; }

    /// <summary>Dịch vụ.</summary>
    public int ServiceId { get; set; }

    /// <summary>Tên dịch vụ.</summary>
    public string ServiceName { get; set; } = string.Empty;

    /// <summary>Thuế suất (khoá nhóm).</summary>
    public decimal TaxRate { get; set; }

    /// <summary>Người ghi.</summary>
    public int CreatedUser { get; set; }

    /// <summary>Số lệch (Tổng cộng − ba khoản).</summary>
    public decimal Amount { get; set; }

    /// <summary>Tên người ghi (lõi) — FE hiện «Hệ thống» khi CreatedUser = 0 (R-15-04-32).</summary>
    public MinApplicationUserDTO? CreatedUserObject { get; set; }
}
