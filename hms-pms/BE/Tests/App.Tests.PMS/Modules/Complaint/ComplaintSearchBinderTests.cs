using System.Globalization;
using System.Reflection;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.Primitives;
using Newtonsoft.Json;
using PTCore.AspNetCore.ModelBinders;

namespace App.Tests.PMS.Modules.Complaint;

/// <summary>
/// Chip trạng thái CHỌN NHIỀU (R-13-04-4; review #41 major 1): <c>Status</c> của lệnh tìm phải gắn bộ ghép danh sách của lõi — nhận cả «0,2» lẫn lặp khoá (<c>Status=0&amp;Status=2</c>) — và bộ đổi JSON; giá trị chưa khai nhóm bị bộ ghép từ chối (lõi 7.2.3) và dịch vụ vẫn chặn lớp hai (Enum.IsDefined).
/// </summary>
public sealed class ComplaintSearchBinderTests
{
    private static readonly PropertyInfo StatusProperty = typeof(ComplaintSearchPagedCommand).GetProperty(nameof(ComplaintSearchPagedCommand.Status))!;

    [Fact]
    public void Status_GanBoGhepDanhSachEnum_VaBoDoiJson()
    {
        StatusProperty.GetCustomAttribute<ModelBinderAttribute>()!.BinderType.Should().Be(typeof(CommaSeparatedEnumListBinder<EComplaintStatus>));
        StatusProperty.GetCustomAttribute<JsonConverterAttribute>()!.ConverterType.Should().Be(typeof(CommaSeparatedListJsonConverter));
    }

    [Theory]
    [InlineData("0,2")]
    [InlineData("0", "2")]
    [InlineData("0", "2,0")]
    public async Task BoGhep_NhanDauPhayVaLapKhoa(params string[] values)
    {
        var bound = await BindAsync(values);
        bound.Distinct().Should().BeEquivalentTo([EComplaintStatus.Open, EComplaintStatus.InProgress]);
    }

    /// <summary>Lõi 7.2.3: bộ ghép danh sách enum từ chối giá trị chưa khai ngay lúc ghép (400 nêu giá trị + trường) — số lạ không còn lọt xuống dịch vụ.</summary>
    [Theory]
    [InlineData("7")]
    [InlineData("0,7")]
    [InlineData("KhongCo")]
    public async Task GiaTriChuaKhaiNhom_BoGhepTuChoi(string value)
    {
        var context = await BindContextAsync([value]);
        context.Result.IsModelSet.Should().BeFalse();
        context.ModelState.ErrorCount.Should().BeGreaterThan(0);
        context.ModelState["Status"]!.Errors.Should().NotBeEmpty("lỗi gắn đúng trường Status");
    }

    /// <summary>Lớp phòng thủ CR-11 vẫn giữ ở dịch vụ: lời gọi không qua bộ ghép (nội bộ / JSON) mang giá trị chưa khai ⇒ từ chối an toàn.</summary>
    [Fact]
    public async Task GiaTriChuaKhaiNhom_DichVuVanTuChoi()
    {
        using var rig = new ComplaintRig();
        var page = await rig.Request().Service.SearchPagedAsync(new ComplaintSearchPagedCommand { Status = [(EComplaintStatus)7], PageIndex = 1, PageSize = 20 }, canViewDetail: true);
        page.Status.Should().BeFalse("CR-11: giá trị trạng thái chưa khai nhóm ⇒ từ chối an toàn");
    }

    private static async Task<List<EComplaintStatus>> BindAsync(string[] values)
    {
        var context = await BindContextAsync(values);
        context.Result.IsModelSet.Should().BeTrue();
        return (List<EComplaintStatus>)context.Result.Model!;
    }

    private static async Task<DefaultModelBindingContext> BindContextAsync(string[] values)
    {
        var query = new QueryCollection(new Dictionary<string, StringValues> { ["Status"] = new StringValues(values) });
        var context = new DefaultModelBindingContext
        {
            ModelName = "Status",
            ModelState = new ModelStateDictionary(),
            ValueProvider = new QueryStringValueProvider(BindingSource.Query, query, CultureInfo.InvariantCulture),
        };
        await new CommaSeparatedEnumListBinder<EComplaintStatus>().BindModelAsync(context);
        return context;
    }
}
