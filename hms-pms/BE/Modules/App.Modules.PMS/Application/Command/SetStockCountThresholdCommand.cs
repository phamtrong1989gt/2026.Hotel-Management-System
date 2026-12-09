using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>Đặt ngưỡng CF-21 (R-12-06-26…30). Quyền <c>StockSetting/Edit</c> (DEV CHỐT 6, A-132).</summary>
public class SetStockCountThresholdCommand
{
    /// <summary>Công tắc «Dùng ngưỡng duyệt» — bool? + [Required] (lessons #13: client bỏ trường không được lặng lẽ tắt ngưỡng).</summary>
    [Required(ErrorMessage = "Thiếu trạng thái công tắc Dùng ngưỡng duyệt.")]
    public bool? UseThreshold { get; set; }

    /// <summary>Ngưỡng (số nguyên đồng ≥ 0, ≤ 13 chữ số) — chỉ đọc khi bật.</summary>
    public decimal? Threshold { get; set; }

    /// <summary>Mã ý định thao tác (DC-08), bắt buộc, ≤ 64.</summary>
    [Required(ErrorMessage = "Mã yêu cầu không được để trống")]
    [MaxLength(64, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string RequestId { get; set; } = string.Empty;
}
