using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Một khoá phòng (VW-07) — ba cột tính ra EffectiveFrom / EffectiveTo / IsOverdue theo RoomBlockRules của #12 (R-05-01-5, 6, 32; R-05-02-25 (d)).</summary>
public class RoomPlanBlockSpanDTO
{
    /// <summary>Id khoá.</summary>
    public int BlockId { get; set; }

    /// <summary>Loại khoá.</summary>
    public ERoomBlockType Type { get; set; }

    /// <summary>Lý do.</summary>
    public string Reason { get; set; } = string.Empty;

    /// <summary>Ngày bắt đầu.</summary>
    public DateTime StartDate { get; set; }

    /// <summary>Ngày dự kiến kết thúc (chỉ OutOfOrder).</summary>
    public DateTime? PlannedEndDate { get; set; }

    /// <summary>Đầu hiệu lực.</summary>
    public DateTime EffectiveFrom { get; set; }

    /// <summary>Đầu mút nửa mở (null = tới khi đóng).</summary>
    public DateTime? EffectiveTo { get; set; }

    /// <summary>Quá hạn dự kiến.</summary>
    public bool IsOverdue { get; set; }
}
