using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh Điều chỉnh một phần (POST AdjustPartial; F-08-02 R-08-02-26…30, M6): chọn MỘT hoặc nhiều giao dịch Revenue hiệu lực CÙNG bill.
/// <see cref="Mode"/>: <c>quantity</c> (một giao dịch <c>BillType</c> 0 — <see cref="Quantity"/>) · <c>products</c> (một giao dịch <c>BillType</c> 1 — <see cref="Products"/>) · <c>percent</c> (<see cref="Percent"/>) · <c>amount</c> (<see cref="Amount"/>) — hai kiểu cuối cho một hoặc nhiều dòng <c>BillType</c> 0.
/// Lý do bắt buộc, lưu ở <c>Note</c> của dòng điều chỉnh. Giao dịch gốc KHÔNG đổi.
/// </summary>
public class AdjustFolioPartialCommand
{
    /// <summary>Id đơn.</summary>
    [Required(ErrorMessage = "Vui lòng chọn đơn")]
    public int? ReservationId { get; set; }

    /// <summary>Mã các giao dịch gốc (≥ 1).</summary>
    public List<int>? TransactionIds { get; set; }

    /// <summary>Kiểu điều chỉnh (bắt buộc): <c>quantity</c> · <c>products</c> · <c>percent</c> · <c>amount</c>.</summary>
    [Required(ErrorMessage = "Vui lòng chọn kiểu điều chỉnh")]
    public string? Mode { get; set; }

    /// <summary>Số lượng điều chỉnh q (kiểu <c>quantity</c>): 0 &lt; q ≤ số lượng còn lại.</summary>
    public decimal? Quantity { get; set; }

    /// <summary>Phần trăm giảm (kiểu <c>percent</c>): 0 &lt; p ≤ 100, ≤ 3 chữ số thập phân.</summary>
    public decimal? Percent { get; set; }

    /// <summary>Số tiền giảm (kiểu <c>amount</c>): số nguyên đồng dương, không vượt tổng còn lại.</summary>
    public decimal? Amount { get; set; }

    /// <summary>Số lượng trả lại theo sản phẩm (kiểu <c>products</c>).</summary>
    public List<FolioProductLine>? Products { get; set; }

    /// <summary>Lý do (1..500).</summary>
    public string? Reason { get; set; }

    /// <summary>Ngày hệ thống người dùng thấy lúc mở hộp (R-08-02-19).</summary>
    [Required(ErrorMessage = "Lệnh thiếu ngày hệ thống hoặc ngày không hợp lệ, hãy tải lại màn hình rồi làm lại")]
    public DateTime? ExpectedDate { get; set; }

    /// <summary>Mã chống gửi trùng (R-08-02-18).</summary>
    [Required(ErrorMessage = "Mã yêu cầu không được để trống")]
    [MaxLength(64, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string RequestId { get; set; } = string.Empty;
}
