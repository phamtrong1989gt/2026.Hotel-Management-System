namespace App.Modules.PMS.Application.DTO;

/// <summary>Một mã kiểm chọn được ở bộ lọc Rà soát (danh mục NA, cột Rà soát khác «Không» — R-11-06-8).</summary>
public class NightAuditScanCheckOptionDTO
{
    /// <summary>Mã kiểm <c>NA-nn</c>.</summary>
    public string CheckCode { get; set; } = string.Empty;

    /// <summary>Module chủ.</summary>
    public string Module { get; set; } = string.Empty;

    /// <summary>DAILY (theo ngày) · CURRENT (hiện tại).</summary>
    public string Kind { get; set; } = string.Empty;

    /// <summary>Đã có kiểm đăng ký hỗ trợ chế độ Scan (false = lượt chạy hiện dòng UNSUPPORTED).</summary>
    public bool Supported { get; set; }
}
