namespace App.Modules.PMS.Application.DTO;

/// <summary>Một phần của <c>CheckSummary</c> (R-11-04-15): mã kiểm, mức (<c>R</c> · <c>W</c> · <c>H</c>), số vướng, số theo người, lý do rút gọn. <see cref="Parsed"/> false ⇒ hiện nguyên văn <see cref="Raw"/>.</summary>
public class NightAuditSummaryLineDTO
{
    /// <summary>Mã kiểm.</summary>
    public string? CheckCode { get; set; }

    /// <summary>Mức: <c>R</c> · <c>W</c> · <c>H</c>.</summary>
    public string? Level { get; set; }

    /// <summary>Số vướng.</summary>
    public int IssueCount { get; set; }

    /// <summary>Số vướng theo người.</summary>
    public List<NightAuditUserCountDTO> ByUser { get; set; } = [];

    /// <summary>Lý do (chỉ mức R).</summary>
    public string? Reason { get; set; }

    /// <summary>Nguyên văn phần.</summary>
    public string Raw { get; set; } = string.Empty;

    /// <summary>Đọc được theo khuôn năm trường.</summary>
    public bool Parsed { get; set; }
}
