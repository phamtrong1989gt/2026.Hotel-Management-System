using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Controllers;
using App.Modules.PMS.Domain;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Newtonsoft.Json;
using PTCore.Domain.Core;
using PTCore.AspNetCore.ModelBinders;

namespace App.Tests.PMS.Modules.TaxAndServiceCharge;

/// <summary>
/// Bind THẬT ô lọc «Loại» chọn nhiều (A-140 C4; lessons #3): (1) <c>GET SearchPaged?type=0,1</c> đi qua ĐƯỜNG BIND CỦA MVC (ModelBinderFactory + ParameterBinder, đọc thuộc tính <c>[FromQuery]</c> của action
/// và <c>[ModelBinder]</c> của trường) ⇒ [Thuế, Phí dịch vụ]; (2) thân <c>POST Export</c> <c>{"search":{"type":"0,1"}}</c> giải mã bằng thiết lập Newtonsoft của host (<c>[JsonConverter]</c> của trường) ⇒ cùng danh sách,
/// rồi lọc đúng ở dịch vụ. Đột biến: bỏ <c>[ModelBinder]</c> ⇒ «0,1» là MỘT giá trị sai ⇒ ModelState lỗi ⇒ (1) ĐỎ; bỏ <c>[JsonConverter]</c> ⇒ Newtonsoft ném khi giải mã chuỗi vào danh sách ⇒ (2) ĐỎ.
/// </summary>
public sealed class TaxAndServiceChargeQueryBindingTests : IDisposable
{
    private static readonly IServiceProvider Mvc = new ServiceCollection().AddLogging().AddMvcCore().Services.BuildServiceProvider();

    /// <summary>Cùng thiết lập giải mã JSON của host (MvcServiceExtensions — khuôn <c>TaxAndServiceChargeCommandBindingTests</c>).</summary>
    private static readonly JsonSerializerSettings MvcJson = new()
    {
        ContractResolver = new NonNullableDefaultsContractResolver(),
        ReferenceLoopHandling = ReferenceLoopHandling.Ignore,
        DateTimeZoneHandling = DateTimeZoneHandling.Local,
    };

    private readonly TaxAndServiceChargeRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task SearchPaged_QueryType_0_1_BindThat_LocDung()
    {
        var both = await BindQueryAsync("?type=0,1&pageSize=50");
        var onlyCharge = await BindQueryAsync("?type=1");

        both.Type.Should().Equal(ETaxServiceChargeType.Tax, ETaxServiceChargeType.ServiceCharge);
        onlyCharge.Type.Should().Equal(ETaxServiceChargeType.ServiceCharge);

        var tax = _rig.SeedLevel(1, 0, 8m);
        var charge = _rig.SeedLevel(1, 1, 6m);
        (await IdsAsync(both)).Should().BeEquivalentTo([tax, charge]);
        (await IdsAsync(onlyCharge)).Should().Equal(charge);
    }

    [Fact]
    public async Task ExportBody_TypeChuoi_0_1_GiaiMaThanh_DanhSach()
    {
        var request = JsonConvert.DeserializeObject<ExportRequest<TaxAndServiceChargeSearchPagedCommand>>("""{"selectedIds":[],"search":{"type":"0,1","status":true}}""", MvcJson)!;

        request.Search!.Type.Should().Equal(ETaxServiceChargeType.Tax, ETaxServiceChargeType.ServiceCharge);
        request.Search.Status.Should().BeTrue();

        var tax = _rig.SeedLevel(1, 0, 8m);
        var charge = _rig.SeedLevel(1, 1, 6m);
        _rig.SeedLevel(1, 1, 3m, active: false);
        (await IdsAsync(request.Search)).Should().BeEquivalentTo([tax, charge], "Xuất theo bộ lọc dùng CÙNG lệnh tìm");
    }

    private async Task<List<int>> IdsAsync(TaxAndServiceChargeSearchPagedCommand command)
    {
        var response = await _rig.Request(TaxAndServiceChargeRig.Dept1).Service.SearchPagedAsync(command);
        response.Status.Should().BeTrue(response.Message);
        return response.Data!.Select(x => x.Id).ToList();
    }

    /// <summary>Hàm làm gì: buộc tham số lệnh tìm của <c>TaxAndServiceChargeController.SearchPaged</c> từ chuỗi truy vấn như MVC làm khi nhận GET; khẳng định ModelState hợp lệ. Trả về: lệnh đã buộc.</summary>
    /// <param name="query">Chuỗi truy vấn (bắt đầu bằng «?»).</param>
    /// <returns>Lệnh tìm đã buộc.</returns>
    private static async Task<TaxAndServiceChargeSearchPagedCommand> BindQueryAsync(string query)
    {
        var parameter = typeof(TaxAndServiceChargeController).GetMethod(nameof(TaxAndServiceChargeController.SearchPaged))!.GetParameters().Single(p => p.ParameterType == typeof(TaxAndServiceChargeSearchPagedCommand));
        var metadataProvider = (ModelMetadataProvider)Mvc.GetRequiredService<IModelMetadataProvider>();
        var metadata = metadataProvider.GetMetadataForParameter(parameter);
        var descriptor = new ControllerParameterDescriptor
        {
            Name = parameter.Name!,
            ParameterType = parameter.ParameterType,
            ParameterInfo = parameter,
            BindingInfo = BindingInfo.GetBindingInfo(parameter.GetCustomAttributes(inherit: true), metadata),
        };
        var binder = Mvc.GetRequiredService<IModelBinderFactory>().CreateBinder(new ModelBinderFactoryContext { Metadata = metadata, BindingInfo = descriptor.BindingInfo, CacheToken = descriptor });
        var http = new DefaultHttpContext { RequestServices = Mvc };
        http.Request.QueryString = new QueryString(query);
        var controllerContext = new ControllerContext(new ActionContext(http, new RouteData(), new ControllerActionDescriptor { Parameters = [descriptor] }))
        {
            ValueProviderFactories = [new QueryStringValueProviderFactory()],
        };
        var valueProvider = await CompositeValueProvider.CreateAsync(controllerContext);
        var result = await Mvc.GetRequiredService<ParameterBinder>().BindModelAsync(controllerContext, binder, valueProvider, descriptor, metadata, value: null, container: null);

        controllerContext.ModelState.IsValid.Should().BeTrue(string.Join("; ", controllerContext.ModelState.Where(e => e.Value!.Errors.Count > 0).Select(e => e.Key + ": " + string.Join(",", e.Value!.Errors.Select(x => x.ErrorMessage)))));
        result.IsModelSet.Should().BeTrue();
        return (TaxAndServiceChargeSearchPagedCommand)result.Model!;
    }
}
