using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh đổi khiếu nại theo so-sánh-rồi-ghi (R-13-01-19, R-13-03-16): mã khiếu nại + <c>Status</c> và mốc (<c>UpdatedDate</c>, hoặc <c>CreatedDate</c> khi chưa sửa lần nào) mà giao diện đã thấy.
/// Dùng THẲNG cho K52 «Bắt đầu xử lý» (POST Start — không hộp, mỗi lần bấm một <c>RequestId</c>, R-13-03-8) và làm lớp cha của các lệnh đổi khác.
/// </summary>
public class ComplaintStateCommand
{
    /// <summary>Mã khiếu nại.</summary>
    [Required(ErrorMessage = "Dữ liệu không tồn tại")]
    public int? Id { get; set; }

    /// <summary>Trạng thái giao diện đã thấy.</summary>
    [Required(ErrorMessage = "Khiếu nại đã thay đổi so với lúc bạn mở, vui lòng tải lại rồi làm lại.")]
    public EComplaintStatus? ExpectedStatus { get; set; }

    /// <summary>Mốc giao diện đã thấy (UpdatedDate, hoặc CreatedDate khi chưa sửa lần nào).</summary>
    [Required(ErrorMessage = "Khiếu nại đã thay đổi so với lúc bạn mở, vui lòng tải lại rồi làm lại.")]
    public DateTime? ExpectedUpdatedDate { get; set; }

    /// <summary>Mã ý định do giao diện sinh MỘT lần (DC-08).</summary>
    [Required(ErrorMessage = "Mã yêu cầu không được để trống")]
    [MaxLength(64, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string RequestId { get; set; } = string.Empty;
}
