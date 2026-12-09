using System.ComponentModel.DataAnnotations;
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

namespace App.Tests.PMS.Modules.GuestReport;

/// <summary>
/// Ràng buộc danh sách mã của query GET + body Xuất / In (DEV CHỐT 1, A-131 mục 1): FE gửi «?roomTypeIds=1,2» — MỌI thuộc tính <c>List&lt;int&gt;</c> của MỌI tham số [FromQuery] của controller phải gắn
/// <see cref="CommaSeparatedIntListBinder"/> + <see cref="CommaSeparatedListJsonConverter"/>; lệnh Xuất / In nhận cả «"1,2"» lẫn mảng; Report là enum NULLABLE + [Required] (bài học #13, review #47).
/// Đi QUA controller bằng phản chiếu ⇒ thêm action / thuộc tính mới mà quên binder ⇒ đỏ.
/// </summary>
public sealed class GuestReportBindingTests
{
    /// <summary>Mọi (action, kiểu query, thuộc tính List&lt;int&gt;) của controller.</summary>
    public static IEnumerable<object[]> QueryLists()
        => typeof(GuestReportController).GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly)
            .SelectMany(m => m.GetParameters().Where(p => p.GetCustomAttribute<FromQueryAttribute>() is not null).Select(p => (Action: m.Name, p.ParameterType)))
            .SelectMany(x => x.ParameterType.GetProperties().Where(p => p.PropertyType == typeof(List<int>)).Select(p => new object[] { x.Action, x.ParameterType.Name, p.Name }));

    [Fact]
    public void Controller_CoDuDanhSachCanKiem()
        => QueryLists().Select(x => $"{x[1]}.{x[2]}").Distinct().Should().BeEquivalentTo(
            "GuestReportCancelQuery.RoomTypeIds", "GuestReportStayQuery.RoomTypeIds", "GuestReportServiceUsageQuery.ServiceTypeIds", "GuestReportServiceUsageQuery.ServiceIds",
            "GuestReportServiceUsageQuery.CreatedUserIds", "GuestReportPaymentQuery.ServiceIds", "GuestReportPaymentQuery.PaymentKinds", "GuestReportOrderQuery.PartnerIds",
            "GuestReportOrderRowsQuery.ReservationIds");

    [Theory]
    [MemberData(nameof(QueryLists))]
    public async Task QueryGet_DauPhay_VaLapKhoa_DeuNhanDu(string action, string type, string property)
    {
        var info = typeof(GuestReportCancelQuery).Assembly.GetType("App.Modules.PMS.Application.Command." + type)!.GetProperty(property)!;
        var binder = info.GetCustomAttribute<ModelBinderAttribute>();
        binder.Should().NotBeNull($"{action}: ?{property}=1,2 không có binder ⇒ ASP.NET bỏ qua «1,2» và lọc thành «mọi bản ghi»");
        binder!.BinderType.Should().Be(typeof(CommaSeparatedIntListBinder));
        info.GetCustomAttribute<JsonConverterAttribute>()!.ConverterType.Should().Be(typeof(CommaSeparatedListJsonConverter));

        (await BindAsync((IModelBinder)Activator.CreateInstance(binder.BinderType!)!, property, "1,2")).Should().Equal(1, 2);
        (await BindAsync((IModelBinder)Activator.CreateInstance(binder.BinderType!)!, property, "1", "2")).Should().Equal(1, 2);
        (await BindAsync((IModelBinder)Activator.CreateInstance(binder.BinderType!)!, property)).Should().BeEmpty();
    }

    [Fact]
    public void LenhXuatIn_BodyJson_NhanChuoiDauPhayVaMang_ReportNullableBatBuoc()
    {
        var command = JsonConvert.DeserializeObject<GuestReportOutputCommand>("""{"report":4,"roomTypeIds":"1,2","serviceIds":[3],"paymentKinds":"2","partnerIds":"","createdUserIds":"7"}""")!;
        command.Report.Should().Be(App.Modules.PMS.Domain.EGuestReportKind.GuestPayments);
        command.RoomTypeIds.Should().Equal(1, 2);
        command.ServiceIds.Should().Equal(3);
        command.PaymentKinds.Should().Equal(2);
        command.PartnerIds.Should().BeEmpty();
        command.CreatedUserIds.Should().Equal(7);

        JsonConvert.DeserializeObject<GuestReportOutputCommand>("""{"fromDate":"2026-11-18"}""")!.Report.Should().BeNull("client bỏ trường ⇒ KHÔNG lặng lẽ thành báo cáo 0");
        var report = typeof(GuestReportOutputCommand).GetProperty(nameof(GuestReportOutputCommand.Report))!;
        report.PropertyType.Should().Be(typeof(App.Modules.PMS.Domain.EGuestReportKind?));
        report.GetCustomAttribute<RequiredAttribute>().Should().NotBeNull();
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
