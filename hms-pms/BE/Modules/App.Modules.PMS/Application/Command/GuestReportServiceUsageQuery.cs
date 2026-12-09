using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using PTCore.AspNetCore.ModelBinders;

namespace App.Modules.PMS.Application.Command;

/// <summary>Bộ lọc Danh sách dịch vụ sử dụng (F-15-17, M4): Loại dịch vụ, Dịch vụ, Người ghi, Mã đơn hoặc số phòng, hộp huỷ, mốc đọc khi lật trang (R-15-17-8…13, 30).</summary>
public class GuestReportServiceUsageQuery : GuestReportRangeQuery
{
    /// <summary>Loại dịch vụ Nature Revenue (rỗng = mọi loại).</summary>
    [ModelBinder(BinderType = typeof(CommaSeparatedIntListBinder))]
    [JsonConverter(typeof(CommaSeparatedListJsonConverter))]
    public List<int> ServiceTypeIds { get; set; } = [];

    /// <summary>Dịch vụ Nature Revenue (rỗng = mọi dịch vụ của các loại đã chọn).</summary>
    [ModelBinder(BinderType = typeof(CommaSeparatedIntListBinder))]
    [JsonConverter(typeof(CommaSeparatedListJsonConverter))]
    public List<int> ServiceIds { get; set; } = [];

    /// <summary>Người ghi (mã người dùng lõi, ≤ 100; rỗng = mọi người).</summary>
    [ModelBinder(BinderType = typeof(CommaSeparatedIntListBinder))]
    [JsonConverter(typeof(CommaSeparatedListJsonConverter))]
    public List<int> CreatedUserIds { get; set; } = [];

    /// <summary>Mã đơn hoặc số phòng (≤ 50 ký tự).</summary>
    public string? Keyword { get; set; }

    /// <summary>Gồm giao dịch đã huỷ và dòng đảo dấu (mặc định tắt ⇒ Page ≠ 100).</summary>
    public bool IncludeCancelled { get; set; }

    /// <summary>Mốc đọc của lần Xem (lật trang); trống ⇒ lần gọi đầu: tính hàng Tổng với mốc mới.</summary>
    public int? ReadMark { get; set; }
}
