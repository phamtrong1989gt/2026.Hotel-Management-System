namespace App.Modules.PMS.Application.DTO;

/// <summary>Một dòng tổng số vướng của lượt rà soát (R-11-06-18): theo mã kiểm (<see cref="CheckCode"/>) hoặc theo người (<see cref="UserId"/>; trống = «Không xác định»).</summary>
public class NightAuditScanCountDTO
{
    /// <summary>Khoá hiển thị (mã kiểm · module, hoặc mã người).</summary>
    public string Key { get; set; } = string.Empty;

    /// <summary>Mã kiểm (tổng theo mã kiểm).</summary>
    public string? CheckCode { get; set; }

    /// <summary>Module (tổng theo mã kiểm).</summary>
    public string? Module { get; set; }

    /// <summary>Người thực hiện (tổng theo người).</summary>
    public int? UserId { get; set; }

    /// <summary>Tên người thực hiện.</summary>
    public string? UserName { get; set; }

    /// <summary>Số vướng thật.</summary>
    public int Count { get; set; }
}
