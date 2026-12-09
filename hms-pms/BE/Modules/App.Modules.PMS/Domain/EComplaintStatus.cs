using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Domain;

/// <summary>Trạng thái khiếu nại (<c>Complaint.Status</c>, <c>tinyint</c>; MOD-13, BR-M13-007, SM-08, CR-02, CR-11, enums.md ◐). Giá trị 2 thêm ở cuối theo CR-02 nên thứ tự số khác thứ tự luồng (Open 0, InProgress 2, Resolved 1); giá trị mới chỉ thêm ở cuối, không đổi số.
/// Nhóm «Chưa xử lý xong» = Open + InProgress, nhóm «Đã đóng» = Resolved; mọi kiểm tra viết theo nhóm, gặp giá trị chưa khai nhóm thì từ chối an toàn (R-13-03-3).</summary>
public enum EComplaintStatus : byte
{
    /// <summary>Mới ghi nhận (KN.Mo) — nhóm Chưa xử lý xong; khi thêm luôn là 0.</summary>
    [Display(Name = "Mới ghi nhận")]
    Open = 0,

    /// <summary>Đã xử lý xong (KN.DaXong) — nhóm Đã đóng; có <c>ResolvedNote</c> và <c>ResolvedDate</c>; không xoá dòng (BR-M13-006).</summary>
    [Display(Name = "Đã xử lý xong")]
    Resolved = 1,

    /// <summary>Đang xử lý (KN.DangXuLy) — nhóm Chưa xử lý xong; luôn có <c>AssignedUserId</c>.</summary>
    [Display(Name = "Đang xử lý")]
    InProgress = 2,
}
