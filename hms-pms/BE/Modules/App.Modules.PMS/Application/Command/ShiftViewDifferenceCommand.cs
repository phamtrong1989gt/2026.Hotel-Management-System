using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh Xem chênh lệch — bước con của K27 (POST ViewDifference — chủ ca) và bước một của đóng cưỡng bức (POST ForceViewDifference — quản lý, mang <see cref="ShiftId"/>); R-10-02-6…15, R-10-04-11 / 12.
/// <c>RequestId</c> riêng, sinh mới khi sửa số đếm / bấm Đếm lại, giữ khi gửi lại (R-10-02-12).
/// </summary>
public class ShiftViewDifferenceCommand
{
    /// <summary>Mã ca — CHỈ lệnh của quản lý (ForceViewDifference); lệnh của chủ ca bỏ trống (ca chưa đóng của chính mình).</summary>
    public int? ShiftId { get; set; }

    /// <summary>Số tiền mặt đếm thực tế — số nguyên đồng từ 0, tối đa 13 chữ số (R-10-02-6).</summary>
    public decimal? CountedCash { get; set; }

    /// <summary>Mã lệnh Đóng ca vừa bị ERR-STATE do <c>ExpectedCash</c> đổi — để KHÔNG tính một lượt đếm lại (R-10-02-14); chỉ lệnh của chủ ca.</summary>
    [MaxLength(64, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string? RejectedCloseRequestId { get; set; }

    /// <summary>Mã chống gửi trùng (R-10-02-12).</summary>
    [Required(ErrorMessage = "Mã yêu cầu không được để trống")]
    [MaxLength(64, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string RequestId { get; set; } = string.Empty;
}
