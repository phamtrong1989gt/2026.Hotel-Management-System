using System.Globalization;
using System.Reflection;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Controllers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.Primitives;
using Newtonsoft.Json;
using PTCore.AspNetCore.ModelBinders;

namespace App.Tests.PMS.Modules.RevenueReport;

/// <summary>
/// Ràng buộc danh sách mã của query GET (A-131 mục 1; review #46 blocker): FE gửi «?roomTypeIds=3,1» (putIds) — MỌI thuộc tính <c>List&lt;int&gt;</c> của MỌI tham số [FromQuery] của controller phải gắn
/// <see cref="CommaSeparatedIntListBinder"/> (+ <see cref="CommaSeparatedListJsonConverter"/>), và lệnh Xuất / In (body JSON) nhận cả «"3,1"» lẫn mảng. Đi QUA controller bằng phản chiếu ⇒ thêm action / thuộc tính mới
/// mà quên binder ⇒ đỏ (đột biến: bỏ binder ⇒ ca theo tên thuộc tính đỏ).
/// </summary>
public sealed class RevenueReportBindingTests
{
    /// <summary>Mọi (action, kiểu query, thuộc tính List&lt;int&gt;) của controller.</summary>
    public static IEnumerable<object[]> QueryLists()
        => typeof(RevenueReportController).GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly)
            .SelectMany(m => m.GetParameters().Where(p => p.GetCustomAttribute<FromQueryAttribute>() is not null).Select(p => (Action: m.Name, p.ParameterType)))
            .SelectMany(x => x.ParameterType.GetProperties().Where(p => p.PropertyType == typeof(List<int>)).Select(p => new object[] { x.Action, x.ParameterType.Name, p.Name }));

    [Fact]
    public void Controller_CoDuDanhSachCanKiem()
        => QueryLists().Select(x => $"{x[1]}.{x[2]}").Distinct().Should().BeEquivalentTo(
            "RevenueReportOccupancyQuery.RoomTypeIds", "RevenueReportOccupancyDetailQuery.RoomTypeIds", "RevenueReportServiceQuery.ServiceTypeIds",
            "RevenueReportSourceQuery.PartnerGroupIds", "RevenueReportSourceQuery.PartnerIds", "RevenueReportPartnerQuery.PartnerGroupIds");

    [Theory]
    [MemberData(nameof(QueryLists))]
    public async Task QueryGet_DauPhay_VaLapKhoa_DeuNhanDu(string action, string type, string property)
    {
        var info = typeof(RevenueReportOccupancyQuery).Assembly.GetType("App.Modules.PMS.Application.Command." + type)!.GetProperty(property)!;
        var binder = info.GetCustomAttribute<ModelBinderAttribute>();
        binder.Should().NotBeNull($"{action}: ?{property}=3,1 không có binder ⇒ ASP.NET bỏ qua «3,1» và lọc thành «mọi bản ghi»");
        binder!.BinderType.Should().Be(typeof(CommaSeparatedIntListBinder));
        info.GetCustomAttribute<JsonConverterAttribute>()!.ConverterType.Should().Be(typeof(CommaSeparatedListJsonConverter));

        (await BindAsync((IModelBinder)Activator.CreateInstance(binder.BinderType!)!, property, "3,1")).Should().Equal(3, 1);
        (await BindAsync((IModelBinder)Activator.CreateInstance(binder.BinderType!)!, property, "3", "1")).Should().Equal(3, 1);
        (await BindAsync((IModelBinder)Activator.CreateInstance(binder.BinderType!)!, property)).Should().BeEmpty();
    }

    [Fact]
    public void LenhXuatIn_BodyJson_NhanChuoiDauPhayVaMang()
    {
        var command = JsonConvert.DeserializeObject<RevenueReportOutputCommand>("""{"report":0,"roomTypeIds":"3,1","serviceTypeIds":[4,5],"partnerGroupIds":"7","partnerIds":""}""")!;
        command.RoomTypeIds.Should().Equal(3, 1);
        command.ServiceTypeIds.Should().Equal(4, 5);
        command.PartnerGroupIds.Should().Equal(7);
        command.PartnerIds.Should().BeEmpty();
    }

    private static async Task<List<int>> BindAsync(IModelBinder binder, string name, params string[] values)
    {
        var query = values.Length == 0 ? new QueryCollection() : new QueryCollection(new Dictionary<string, StringValues> { [name] = new StringValues(values) });
        var context = new DefaultModelBindingContext { ModelName = name, ValueProvider = new QueryStringValueProvider(BindingSource.Query, query, CultureInfo.InvariantCulture) };
        await binder.BindModelAsync(context);
        context.Result.IsModelSet.Should().BeTrue();
        return (List<int>)context.Result.Model!;
    }
}
