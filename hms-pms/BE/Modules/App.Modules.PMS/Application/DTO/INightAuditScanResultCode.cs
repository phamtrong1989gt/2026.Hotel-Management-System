namespace App.Modules.PMS.Application.DTO;

/// <summary>Dữ liệu trả của Rà soát mang MÃ từ chối (review #24 đợt 3 mục 5): trống khi thành công; SCAN_RUN_EXPIRED · PAGE_INVALID · SCAN_TOO_LARGE · SCAN_DAY_DONE … khi từ chối.</summary>
public interface INightAuditScanResultCode
{
    /// <summary>Mã từ chối (trống = thành công).</summary>
    string? ResultCode { get; set; }
}
