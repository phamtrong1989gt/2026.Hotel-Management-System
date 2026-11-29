using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh Đóng ca của chủ ca (POST Close; K27 <c>CloseShift</c>; R-10-02-7…27): hai kết cục do máy chủ quyết theo CF-05. <c>Difference</c> KHÔNG có trong lệnh — máy chủ tự tính.</summary>
public class CloseShiftCommand
{
    /// <summary>Tiền mặt đếm thực tế — số nguyên đồng từ 0, tối đa 13 chữ số (R-10-02-6); phải bằng số đã Xem chênh lệch (R-10-02-23).</summary>
    public decimal? CountedCash { get; set; }

    /// <summary><c>ExpectedCash</c> đã trả ở lần Xem cuối — máy chủ tính lại và so (R-10-02-22).</summary>
    public decimal? ExpectedCashSeen { get; set; }

    /// <summary>Lý do chênh lệch — bắt buộc 1–500 ký tự khi chênh lệch khác 0 (R-10-02-21).</summary>
    [MaxLength(500, ErrorMessage = "Lý do tối đa 500 ký tự.")]
    public string? DifferenceReason { get; set; }

    /// <summary>Ghi chú đóng ca (tuỳ chọn), tối đa 500 ký tự (R-10-02-36).</summary>
    [MaxLength(500, ErrorMessage = "Ghi chú tối đa 500 ký tự.")]
    public string? CloseNote { get; set; }

    /// <summary>Mã chống gửi trùng (R-10-02-34).</summary>
    [Required(ErrorMessage = "Mã yêu cầu không được để trống")]
    [MaxLength(64, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string RequestId { get; set; } = string.Empty;
}
