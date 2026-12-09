using Newtonsoft.Json;
using PTCore.AspNetCore.ModelBinders;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh Xuất / In (LF-M15-02): báo cáo + ĐÚNG bộ lọc của lần Xem gần nhất (R-15-01-37). Chỉ trường của báo cáo được chọn có nghĩa.</summary>
public class RevenueReportOutputCommand
{
    /// <summary>Báo cáo.</summary>
    public ERevenueReportKind Report { get; set; }

    /// <summary>Từ ngày (báo cáo theo khoảng).</summary>
    public DateTime? FromDate { get; set; }

    /// <summary>Đến ngày (báo cáo theo khoảng).</summary>
    public DateTime? ToDate { get; set; }

    /// <summary>Cách xem.</summary>
    public int ViewMode { get; set; }

    /// <summary>Loại phòng (F-15-01).</summary>
    [JsonConverter(typeof(CommaSeparatedListJsonConverter))]
    public List<int> RoomTypeIds { get; set; } = [];

    /// <summary>Loại dịch vụ (F-15-04).</summary>
    [JsonConverter(typeof(CommaSeparatedListJsonConverter))]
    public List<int> ServiceTypeIds { get; set; } = [];

    /// <summary>Giảm giá toàn đơn (F-15-04).</summary>
    public int DiscountFilter { get; set; }

    /// <summary>Chia theo ngày (F-15-04).</summary>
    public bool GroupByDate { get; set; }

    /// <summary>Nhóm nguồn khách (F-15-13).</summary>
    [JsonConverter(typeof(CommaSeparatedListJsonConverter))]
    public List<int> PartnerGroupIds { get; set; } = [];

    /// <summary>Chưa xếp nhóm (F-15-13).</summary>
    public bool IncludeUngrouped { get; set; }

    /// <summary>Đối tác (F-15-13).</summary>
    [JsonConverter(typeof(CommaSeparatedListJsonConverter))]
    public List<int> PartnerIds { get; set; } = [];

    /// <summary>Ngày kinh doanh đã đóng (F-15-08).</summary>
    public DateTime? Date { get; set; }
}
