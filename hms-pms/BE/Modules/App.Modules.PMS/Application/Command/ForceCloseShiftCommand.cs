using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh Đóng cưỡng bức (POST ForceClose; K31 <c>ForceCloseShift</c>; R-10-04-1…31): quản lý đóng ca <c>Open</c> của người KHÁC; không áp CF-05, không người duyệt.</summary>
public class ForceCloseShiftCommand
{
    /// <summary>Mã ca cần đóng.</summary>
    public int? ShiftId { get; set; }

    /// <summary>Tiền mặt đếm thực tế — bắt buộc, số nguyên đồng từ 0, tối đa 13 chữ số (R-10-04-6).</summary>
    public decimal? CountedCash { get; set; }

    /// <summary><c>ExpectedCash</c> đã trả ở lần Xem chênh lệch của quản lý (R-10-04-11).</summary>
    public decimal? ExpectedCashSeen { get; set; }

    /// <summary>Lý do đóng cưỡng bức — bắt buộc 1–500 ký tự sau khi bỏ khoảng trắng đầu cuối (R-10-04-7).</summary>
    [MaxLength(500, ErrorMessage = "Lý do tối đa 500 ký tự.")]
    public string? ForceReason { get; set; }

    /// <summary>Mã chống gửi trùng (R-10-04-14).</summary>
    [Required(ErrorMessage = "Mã yêu cầu không được để trống")]
    [MaxLength(64, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string RequestId { get; set; } = string.Empty;
}
