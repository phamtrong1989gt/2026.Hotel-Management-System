using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh Duyệt (POST Approve; K29) / Từ chối (POST Reject; K30) yêu cầu đóng ca — DÙNG CHUNG cho hai endpoint, HƯỚNG do endpoint quyết (R-10-03-1…14). Người quyết định PHẢI khác chủ ca (R-10-03-4).</summary>
public class DecideShiftCloseRequestCommand
{
    /// <summary>Mã yêu cầu đóng ca.</summary>
    public int? CloseRequestId { get; set; }

    /// <summary>Ghi chú duyệt / lý do từ chối — bắt buộc 1–500 ký tự sau khi bỏ khoảng trắng đầu cuối (R-10-03-5).</summary>
    [MaxLength(500, ErrorMessage = "Ghi chú tối đa 500 ký tự.")]
    public string? DecisionNote { get; set; }

    /// <summary>Mã chống gửi trùng (R-10-03-21).</summary>
    [Required(ErrorMessage = "Mã yêu cầu không được để trống")]
    [MaxLength(64, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string RequestId { get; set; } = string.Empty;
}
