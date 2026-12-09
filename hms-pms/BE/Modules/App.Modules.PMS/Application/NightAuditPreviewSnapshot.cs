using App.Modules.PMS.Application.DTO;

namespace App.Modules.PMS.Application;

/// <summary>Bản lưu tạm của MỘT lượt xem trước (R-11-02-7): mọi dòng Vướng chi tiết đã sắp (mức nặng trước, rồi module, rồi mã kiểm) để đổi trang / lọc đọc cùng một kết quả. KHÔNG là bảng nghiệp vụ.</summary>
public sealed class NightAuditPreviewSnapshot
{
    /// <summary>Mã lượt.</summary>
    public string RunId { get; set; } = string.Empty;

    /// <summary>Cổng.</summary>
    public NightAuditGate Gate { get; set; }

    /// <summary>Mọi dòng Vướng chi tiết.</summary>
    public List<NightAuditIssueDTO> Issues { get; set; } = [];
}
