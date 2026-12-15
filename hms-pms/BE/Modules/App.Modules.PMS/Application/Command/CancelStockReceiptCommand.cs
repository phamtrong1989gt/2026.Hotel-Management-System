using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh HUỶ phiếu nhập kho (POST Cancel; K81 <c>CancelStockReceipt</c>, R-12-03-26, A-197). Không mang <c>ExpectedDate</c> (dòng Xuất đối ứng luôn mang ngày hệ thống lúc huỷ — R-12-03-12). <c>HotelId</c> do máy chủ suy từ vai trò.
/// <para>[Rule] <see cref="Id"/> khai kiểu «chưa chọn» và KHÔNG <c>[Required]</c> để dịch vụ trả đúng một câu; <see cref="Reason"/> bắt buộc sau khi bỏ khoảng trắng đầu cuối (dịch vụ kiểm). <see cref="RequestId"/> sinh MỘT lần mỗi ý định huỷ (R-12-03-15).</para>
/// </summary>
public class CancelStockReceiptCommand
{
    private string? _reason;

    /// <summary>Số phiếu cần huỷ (phiếu khách sạn khác coi như không tìm thấy — R-12-03-26).</summary>
    public int? Id { get; set; }

    /// <summary>Lý do huỷ ≤ 500, bắt buộc (R-12-03-26); bỏ khoảng trắng đầu / cuối ngay khi gán để trần của khung (R78) đo đúng giá trị dịch vụ lưu.</summary>
    [MaxLength(500, ErrorMessage = "Lý do huỷ tối đa 500 ký tự.")]
    public string? Reason
    {
        get => _reason;
        set => _reason = value?.Trim();
    }

    /// <summary>Mã ý định thao tác (≤ 64) — chống gửi trùng (R-12-03-15).</summary>
    [Required(ErrorMessage = "Mã yêu cầu không được để trống")]
    [MaxLength(64, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string RequestId { get; set; } = string.Empty;
}
