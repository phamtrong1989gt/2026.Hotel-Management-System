using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh SO SÁNH-RỒI-GHI dùng chung của phiếu kiểm kê (R-12-04-35, R-12-06-20): số phiếu + trạng thái / mốc sửa màn đã đọc + <c>RequestId</c> (R-12-04-38). Dùng trực tiếp cho AddAllLines · RefreshStock · Delete; các lệnh khác kế thừa.
/// </summary>
public class StockCountStateCommand
{
    /// <summary>Số phiếu.</summary>
    [Required(ErrorMessage = "Thiếu số phiếu.")]
    public int? Id { get; set; }

    /// <summary>Trạng thái phiếu màn đã đọc — kiểu ? + [Required] (lessons #13: client bỏ trường không được lặng lẽ thành Nháp).</summary>
    [Required(ErrorMessage = "Thiếu trạng thái phiếu đã đọc; tải lại phiếu rồi làm lại.")]
    public EStockCountStatus? ExpectedStatus { get; set; }

    /// <summary>Mốc sửa của phiếu màn đã đọc (null = phiếu chưa sửa lần nào).</summary>
    public DateTime? ExpectedUpdatedDate { get; set; }

    /// <summary>Mã ý định thao tác (DC-08), bắt buộc, ≤ 64.</summary>
    [Required(ErrorMessage = "Mã yêu cầu không được để trống")]
    [MaxLength(64, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string RequestId { get; set; } = string.Empty;
}
