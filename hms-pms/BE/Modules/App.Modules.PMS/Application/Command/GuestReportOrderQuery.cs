using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using PTCore.AspNetCore.ModelBinders;

namespace App.Modules.PMS.Application.Command;

/// <summary>Bộ lọc Báo cáo theo đơn (F-15-19, M6): khoảng ngày chọn đơn, Tính theo, Trạng thái đơn, Đối tác, Số phòng (R-15-19-6…13).</summary>
public class GuestReportOrderQuery : GuestReportPagedQuery
{
    /// <summary>Từ ngày.</summary>
    public DateTime? FromDate { get; set; }

    /// <summary>Đến ngày (≤ D).</summary>
    public DateTime? ToDate { get; set; }

    /// <summary>Tính theo: 0 Ngày trả (mặc định), 1 Ngày nhận, 2 Ngày ghi giao dịch.</summary>
    public int BasisMode { get; set; }

    /// <summary>Trạng thái đơn: 0 Tất cả, 1 Đang ở (Checkin), 2 Đã trả phòng (Checkout).</summary>
    public int OrderStatus { get; set; }

    /// <summary>Đối tác của ĐƠN (rỗng = mọi đối tác).</summary>
    [ModelBinder(BinderType = typeof(CommaSeparatedIntListBinder))]
    [JsonConverter(typeof(CommaSeparatedListJsonConverter))]
    public List<int> PartnerIds { get; set; } = [];

    /// <summary>Số phòng (khớp đúng Room.Code, ≤ 50 ký tự).</summary>
    public string? RoomCode { get; set; }
}
