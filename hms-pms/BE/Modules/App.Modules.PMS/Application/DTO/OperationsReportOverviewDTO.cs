using Newtonsoft.Json;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Phần Gói B của Dashboard (F-15-10 M9; GET <c>GetOverview</c> — R-15-10-33): Khách đến và đi, Tình trạng phòng, bộ đếm «Cần chú ý».</summary>
public class OperationsReportOverviewDTO
{
    /// <summary>«Số liệu lúc» (giờ Việt Nam).</summary>
    public DateTime DataAt { get; set; }

    /// <summary>Ngày hệ thống D.</summary>
    public DateTime SystemDate { get; set; }

    /// <summary>Ngày xem.</summary>
    public DateTime Date { get; set; }

    /// <summary>Khách đến / đi của Ngày xem (R-15-10-34).</summary>
    public OperationsReportMovementDTO Movement { get; set; } = new();

    /// <summary>Tình trạng phòng hiện tại (R-15-10-37); vai trò không mở được Sơ đồ phòng ⇒ KHÔNG có thuộc tính (R-15-10-41).</summary>
    [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
    public OperationsReportRoomMixDTO? RoomMix { get; set; }

    /// <summary>Bộ đếm «Cần chú ý».</summary>
    public OperationsReportAttentionDTO Attention { get; set; } = new();
}
