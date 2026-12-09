using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Domain;

/// <summary>Mức độ khiếu nại (<c>Complaint.Severity</c>, <c>tinyint</c>; MOD-13, BR-M13-008, R-13-01-9, enums.md ◐ — tên giá trị trong mã do AI đặt, SRS chỉ ghi nhãn tiếng Việt); bắt buộc, không có mặc định; giá trị mới chỉ thêm ở cuối — CR-02.</summary>
public enum EComplaintSeverity : byte
{
    /// <summary>Thấp.</summary>
    [Display(Name = "Thấp")]
    Low = 0,

    /// <summary>Trung bình.</summary>
    [Display(Name = "Trung bình")]
    Medium = 1,

    /// <summary>Cao — đếm ở thẻ "trong đó mức Cao" của danh sách (BR-M13-047, R-13-04-16).</summary>
    [Display(Name = "Cao")]
    High = 2,
}
