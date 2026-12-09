using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh đặt trạng thái cho nhiều phòng (POST BatchUpdate — K65 M3; F-05-03 R-05-03-15…23): MỘT <c>RequestId</c> mỗi ý định (giữ khi bấm lại), ngày hệ thống lúc xác nhận, trạng thái đích, danh sách phòng.</summary>
public class HousekeepingBatchCommand
{
    /// <summary>Mã ý định (≤ 56 ký tự — decisions #5; dịch vụ kiểm).</summary>
    [Required(ErrorMessage = "Mã yêu cầu không được để trống")]
    [MaxLength(64, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string RequestId { get; set; } = string.Empty;

    /// <summary>Trạng thái đích (R-05-03-16).</summary>
    [Required(ErrorMessage = "Trạng thái đích không được để trống")]
    public EHousekeepingStatus? TargetStatus { get; set; }

    /// <summary>Ngày hệ thống D lúc xác nhận (R-05-03-18).</summary>
    [Required(ErrorMessage = "Thiếu ngày hệ thống của lần xác nhận")]
    public DateTime? ExpectedDate { get; set; }

    /// <summary>Các phòng đã chọn (1 … 1000 — trần ở máy chủ, review #30 mục 6).</summary>
    [MaxLength(1000, ErrorMessage = "Mỗi lần đặt trạng thái tối đa 1000 phòng")]
    public List<HousekeepingBatchItemCommand> Items { get; set; } = [];
}
