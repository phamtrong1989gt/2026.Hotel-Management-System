namespace App.Modules.PMS.Application.DTO;

/// <summary>Một dòng bảng Vướng (F-11-02 / F-11-03 M1; R-11-02-27). Tên người thực hiện dịch bằng lõi khi dựng lượt xem trước; trống ⇒ giao diện hiện «Không xác định».</summary>
public class NightAuditIssueDTO
{
    /// <summary>Mã kiểm.</summary>
    public string CheckCode { get; set; } = string.Empty;

    /// <summary>Module đăng ký.</summary>
    public string Module { get; set; } = string.Empty;

    /// <summary>Mã vướng.</summary>
    public string IssueCode { get; set; } = string.Empty;

    /// <summary>Mức: <c>BLOCK</c> · <c>HIGH</c> · <c>REASON</c> · <c>WARN</c>.</summary>
    public string Level { get; set; } = string.Empty;

    /// <summary>Thông điệp (của module đăng ký, hiện nguyên văn).</summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>Nhóm / đối tượng (mã đơn, mã ca …).</summary>
    public string? GroupKey { get; set; }

    /// <summary>Người thực hiện (mã người dùng của lõi).</summary>
    public int? ActorUser { get; set; }

    /// <summary>Tên người thực hiện.</summary>
    public string? ActorName { get; set; }

    /// <summary>Thời điểm ghi (UTC+7).</summary>
    public DateTime? ActedAt { get; set; }

    /// <summary>Lối mở chỗ sửa (đường dẫn tương đối) — trống khi không có.</summary>
    public string? FixLink { get; set; }

    /// <summary>Không có lối sửa trong ứng dụng ⇒ «Cần hỗ trợ kỹ thuật» (R-11-02-16).</summary>
    public bool NeedsSupport { get; set; }

    /// <summary>Tổng số vướng thật của kiểm (cho câu «Hiện [n] trong [N] vướng của [NA-nn]»).</summary>
    public int CheckTotal { get; set; }

    /// <summary>Số dòng chi tiết đã trả của kiểm (≤ 200) — «Xem đầy đủ» chỉ khi <see cref="CheckTotal"/> lớn hơn số này (R-11-02-8).</summary>
    public int CheckDetailCount { get; set; }
}
