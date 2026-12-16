using Newtonsoft.Json;

namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Bộ đếm «Cần chú ý» của Gói B (R-15-10-35…40). Thuộc tính của nguồn mà vai trò KHÔNG mở được thì KHÔNG có trong phản hồi (R-15-10-41): màn coi thiếu thuộc tính là «không có quyền».
/// </summary>
public class OperationsReportAttentionDTO
{
    /// <summary>Số ĐƠN đến trong ngày D còn phòng-đơn chưa xếp phòng (R-15-10-35).</summary>
    public int UnassignedArrivals { get; set; }

    /// <summary>Số phòng-đơn đang ở có ngày trả trước D (R-15-10-36).</summary>
    public int OverdueStays { get; set; }

    [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
    public int? UrgentCleanRooms { get; set; }

    [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
    public int? NightAuditLagDays { get; set; }

    [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
    public int? OpenShifts { get; set; }

    [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
    public int? PendingCloseRequests { get; set; }

    [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
    public int? OverdueHolds { get; set; }

    [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
    public int? OpenComplaints { get; set; }

    [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
    public int? HighComplaints { get; set; }

    /// <summary>Số dòng «Dưới định mức» của báo cáo Tồn kho ngày D (R-15-10-40).</summary>
    public int StockBelowMinimum { get; set; }

    /// <summary>Số dòng «Âm» của báo cáo Tồn kho ngày D.</summary>
    public int StockNegative { get; set; }
}
