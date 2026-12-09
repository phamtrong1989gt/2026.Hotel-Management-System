using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Một lô con của bảng kết quả gộp (R-05-03-20): số thứ tự lô, Id, trạng thái SM-09, ngày mong đợi, trạng thái đích.</summary>
public class HousekeepingBatchInfoDTO
{
    /// <summary>Số thứ tự lô (1..n) trong ý định.</summary>
    public int BatchNo { get; set; }

    /// <summary>Id lô.</summary>
    public int BatchId { get; set; }

    /// <summary>Trạng thái lô.</summary>
    public EBatchStatus Status { get; set; }

    /// <summary>Ngày hệ thống mong đợi của lô.</summary>
    public DateTime? ExpectedDate { get; set; }

    /// <summary>Trạng thái đích của lô.</summary>
    public EHousekeepingStatus TargetStatus { get; set; }
}
