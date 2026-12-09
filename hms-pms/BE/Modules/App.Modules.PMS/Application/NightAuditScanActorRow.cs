namespace App.Modules.PMS.Application;

/// <summary>Một ô đếm vướng theo (ngày, kiểm, người) của lượt rà soát — tổng THẬT, không bị cắt ở 200 dòng chi tiết (R-11-06-18); người trống = «Không xác định».</summary>
public sealed class NightAuditScanActorRow
{
    /// <summary>Ngày D (trống với kiểm «Hiện tại»).</summary>
    public DateTime? Date { get; set; }

    /// <summary>Mã kiểm.</summary>
    public string CheckCode { get; set; } = string.Empty;

    /// <summary>Module.</summary>
    public string Module { get; set; } = string.Empty;

    /// <summary>Người thực hiện.</summary>
    public int? UserId { get; set; }

    /// <summary>Tên người thực hiện (dịch lúc chạy).</summary>
    public string? UserName { get; set; }

    /// <summary>Số vướng.</summary>
    public int Count { get; set; }
}
