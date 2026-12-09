namespace App.Modules.PMS.Application.DTO;

/// <summary>Một dòng tệp xuất Rà soát (R-11-06-30): mã kiểm, mã vướng, mức khi Đóng ngày, ngày, thông điệp, mã đối tượng, người thực hiện, thời điểm ghi cùng tổng thật của kiểm trong ngày.</summary>
public class NightAuditScanExportRowDTO
{
    /// <summary>Mã kiểm.</summary>
    public string CheckCode { get; set; } = string.Empty;

    /// <summary>Module.</summary>
    public string Module { get; set; } = string.Empty;

    /// <summary>Mã vướng.</summary>
    public string IssueCode { get; set; } = string.Empty;

    /// <summary>Mức (chữ).</summary>
    public string Level { get; set; } = string.Empty;

    /// <summary>Ngày D.</summary>
    public DateTime? Date { get; set; }

    /// <summary>Thông điệp.</summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>Mã đối tượng.</summary>
    public string? GroupKey { get; set; }

    /// <summary>Người thực hiện.</summary>
    public string? ActorName { get; set; }

    /// <summary>Thời điểm ghi.</summary>
    public DateTime? ActedAt { get; set; }

    /// <summary>Tổng số vướng thật của kiểm trong ngày.</summary>
    public int CheckTotal { get; set; }
}
