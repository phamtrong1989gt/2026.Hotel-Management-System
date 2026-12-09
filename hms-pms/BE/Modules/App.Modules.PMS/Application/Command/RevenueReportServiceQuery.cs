using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using PTCore.AspNetCore.ModelBinders;

namespace App.Modules.PMS.Application.Command;

/// <summary>Bộ lọc Doanh thu theo nhóm dịch vụ (F-15-04, M5): ViewMode 0 loại dịch vụ / 1 dịch vụ, Loại dịch vụ, Giảm giá toàn đơn, Chia theo ngày (R-15-04-11…13, 28).</summary>
public class RevenueReportServiceQuery : RevenueReportRangeQuery
{
    /// <summary>Loại dịch vụ (rỗng = mọi loại).</summary>
    [ModelBinder(BinderType = typeof(CommaSeparatedIntListBinder))]
    [JsonConverter(typeof(CommaSeparatedListJsonConverter))]
    public List<int> ServiceTypeIds { get; set; } = [];

    /// <summary>Giảm giá toàn đơn: 0 Tất cả, 1 Chỉ khoản giảm, 2 Trừ khoản giảm.</summary>
    public int DiscountFilter { get; set; }

    /// <summary>Chia theo ngày.</summary>
    public bool GroupByDate { get; set; }
}
