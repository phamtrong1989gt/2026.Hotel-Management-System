using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Tham số Sao chép giá ngày (R-04-01-29/30/32/33): nhóm và khoảng ngày nguồn, nhóm đích và ngày đầu khoảng đích (ngày đầu đích phải bằng ngày đầu nguồn — chép trên cùng khoảng ngày), loại phòng, điều chỉnh, xử lý ô đích đã có giá.
/// Enum để kiểu cho phép trống + bắt buộc: client bỏ trường thì bị từ chối, không lặng lẽ nhận giá trị mặc định. KHÔNG có <c>HotelId</c> và không có cờ gồm thuế phí (R-04-01-38).
/// </summary>
public class CopyDayPriceCommand
{
    /// <summary>Chép từ nhóm.</summary>
    [Required(ErrorMessage = "Bạn chưa chọn nhóm đối tác để chép từ")]
    [Range(1, int.MaxValue, ErrorMessage = "Bạn chưa chọn nhóm đối tác để chép từ")]
    public int? SourcePartnerGroupId { get; set; }

    /// <summary>Từ ngày nguồn.</summary>
    [Required(ErrorMessage = "Bạn chưa chọn khoảng ngày nguồn")]
    public DateTime? SourceFromDate { get; set; }

    /// <summary>Đến ngày nguồn (tính cả; khoảng nguồn tối đa 92 ngày).</summary>
    [Required(ErrorMessage = "Bạn chưa chọn khoảng ngày nguồn")]
    public DateTime? SourceToDate { get; set; }

    /// <summary>Chép đến nhóm.</summary>
    [Required(ErrorMessage = "Bạn chưa chọn nhóm đối tác để chép đến")]
    [Range(1, int.MaxValue, ErrorMessage = "Bạn chưa chọn nhóm đối tác để chép đến")]
    public int? TargetPartnerGroupId { get; set; }

    /// <summary>Ngày đầu khoảng đích — phải trùng ngày đầu nguồn (R-04-01-30).</summary>
    [Required(ErrorMessage = "Bạn chưa chọn ngày bắt đầu khoảng đích")]
    public DateTime? TargetFromDate { get; set; }

    /// <summary>Loại phòng cần chép (ít nhất một).</summary>
    [Required(ErrorMessage = "Bạn chưa chọn loại phòng nào")]
    [MinLength(1, ErrorMessage = "Bạn chưa chọn loại phòng nào")]
    public List<int> RoomTypeIds { get; set; } = [];

    /// <summary>Cách điều chỉnh.</summary>
    [Required(ErrorMessage = "Lựa chọn điều chỉnh không hợp lệ")]
    public EDayPriceAdjustMode? AdjustMode { get; set; }

    /// <summary>Hướng điều chỉnh — bắt buộc khi có điều chỉnh.</summary>
    public EDayPriceAdjustDirection? AdjustDirection { get; set; }

    /// <summary>Giá trị điều chỉnh (phần trăm hoặc số tiền) — bắt buộc khi có điều chỉnh.</summary>
    public decimal? AdjustValue { get; set; }

    /// <summary>Xử lý ô đích đã có giá.</summary>
    [Required(ErrorMessage = "Lựa chọn điều chỉnh không hợp lệ")]
    public EDayPriceOverwriteMode? OverwriteMode { get; set; }
}
