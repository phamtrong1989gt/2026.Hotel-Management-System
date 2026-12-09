namespace App.Modules.PMS.Application.DTO;

/// <summary>Ngữ cảnh màn hoá đơn (R-09-01-57, R-09-02-14, R-09-02-35): ngày hệ thống, thiết lập, cấu hình hiệu lực + khả năng bộ chuyển đổi.</summary>
public class EInvoiceContextDTO
{
    /// <summary>Ngày hệ thống (VW-01).</summary>
    public DateTime? SystemDate { get; set; }

    /// <summary>Trần dòng.</summary>
    public int MaxLinesPerInvoice { get; set; }

    /// <summary>Trần đơn.</summary>
    public int MaxOrdersPerInvoice { get; set; }

    /// <summary>Ngưỡng lập chậm.</summary>
    public int? LateInvoiceWarnDays { get; set; }

    /// <summary>Số lần phát hành tối đa.</summary>
    public int MaxIssueAttempts { get; set; }

    /// <summary>Có cấu hình hiệu lực.</summary>
    public bool HasActiveConfig { get; set; }

    /// <summary>Mã cấu hình hiệu lực.</summary>
    public int? ProviderConfigId { get; set; }

    /// <summary>Mã nhà cung cấp.</summary>
    public string? ProviderCode { get; set; }

    /// <summary>Cấu hình nhãn Thử.</summary>
    public bool IsTestEnvironment { get; set; }

    /// <summary>Có bộ chuyển đổi.</summary>
    public bool HasAdapter { get; set; }

    /// <summary>Một bước (OneStep) — hiện nút Ký và phát hành.</summary>
    public bool IsOneStep { get; set; }

    /// <summary>Có xem trước nháp.</summary>
    public bool SupportsPreviewDraft { get; set; }

    /// <summary>Có tra cứu.</summary>
    public bool SupportsQuery { get; set; }

    /// <summary>Có huỷ.</summary>
    public bool SupportsCancel { get; set; }

    /// <summary>Có điều chỉnh.</summary>
    public bool SupportsAdjust { get; set; }

    /// <summary>Có thay thế.</summary>
    public bool SupportsReplace { get; set; }

    /// <summary>Thanh cảnh báo (chưa cấu hình / thiếu bộ chuyển đổi / chế độ Thử).</summary>
    public List<string> Warnings { get; set; } = [];
}
