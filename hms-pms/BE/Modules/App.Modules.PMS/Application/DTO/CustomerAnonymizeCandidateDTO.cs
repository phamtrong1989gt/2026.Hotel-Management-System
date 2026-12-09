namespace App.Modules.PMS.Application.DTO;

/// <summary>Một khách đủ điều kiện ẩn danh hoá theo lô (không còn vướng chặn — R-03-05-29) kèm số cảnh báo.</summary>
public class CustomerAnonymizeCandidateDTO
{
    /// <summary>Mã khách.</summary>
    public int Id { get; set; }

    /// <summary>Họ tên.</summary>
    public string FullName { get; set; } = string.Empty;

    /// <summary>Số giấy tờ nguyên văn (D90).</summary>
    public string? IdentificationCard { get; set; }

    /// <summary>Điện thoại.</summary>
    public string? Phone { get; set; }

    /// <summary>Email.</summary>
    public string? Email { get; set; }

    /// <summary>Ngày tạo hồ sơ.</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Số vướng mức Cảnh báo.</summary>
    public int WarningCount { get; set; }
}
