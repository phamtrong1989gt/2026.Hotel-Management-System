using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain;
using Newtonsoft.Json;
using PTCore.AspNetCore.ModelBinders;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh Xuất / In (LF-M15-02): báo cáo + ĐÚNG bộ lọc của lần Xem gần nhất. Chỉ trường của báo cáo được chọn có nghĩa. Report nullable + [Required] (bài học #13 / review #47).</summary>
public class GuestReportOutputCommand
{
    /// <summary>Báo cáo (bắt buộc).</summary>
    [Required]
    public EGuestReportKind? Report { get; set; }

    /// <summary>Từ ngày.</summary>
    public DateTime? FromDate { get; set; }

    /// <summary>Đến ngày.</summary>
    public DateTime? ToDate { get; set; }

    /// <summary>Cách xem (F-15-14, F-15-15).</summary>
    public int ViewMode { get; set; }

    /// <summary>Tính theo (F-15-15, F-15-19).</summary>
    public int BasisMode { get; set; }

    /// <summary>Loại phòng (F-15-15, F-15-16).</summary>
    [JsonConverter(typeof(CommaSeparatedListJsonConverter))]
    public List<int> RoomTypeIds { get; set; } = [];

    /// <summary>Loại dịch vụ (F-15-17).</summary>
    [JsonConverter(typeof(CommaSeparatedListJsonConverter))]
    public List<int> ServiceTypeIds { get; set; } = [];

    /// <summary>Dịch vụ (F-15-17) / hình thức thanh toán (F-15-18).</summary>
    [JsonConverter(typeof(CommaSeparatedListJsonConverter))]
    public List<int> ServiceIds { get; set; } = [];

    /// <summary>Người ghi (F-15-17).</summary>
    [JsonConverter(typeof(CommaSeparatedListJsonConverter))]
    public List<int> CreatedUserIds { get; set; } = [];

    /// <summary>Loại thanh toán (F-15-18).</summary>
    [JsonConverter(typeof(CommaSeparatedListJsonConverter))]
    public List<int> PaymentKinds { get; set; } = [0, 1, 2, 3];

    /// <summary>Đối tác (F-15-19).</summary>
    [JsonConverter(typeof(CommaSeparatedListJsonConverter))]
    public List<int> PartnerIds { get; set; } = [];

    /// <summary>Mã đơn hoặc số phòng (F-15-17, F-15-18).</summary>
    public string? Keyword { get; set; }

    /// <summary>Số phòng (F-15-19).</summary>
    public string? RoomCode { get; set; }

    /// <summary>Mã ca (F-15-18).</summary>
    public int? ShiftId { get; set; }

    /// <summary>Chỉ giao dịch không gắn ca (F-15-18).</summary>
    public bool UnassignedShiftOnly { get; set; }

    /// <summary>Gồm giao dịch đã huỷ (F-15-17, F-15-18).</summary>
    public bool IncludeCancelled { get; set; }

    /// <summary>Trạng thái đơn (F-15-19).</summary>
    public int OrderStatus { get; set; }
}
