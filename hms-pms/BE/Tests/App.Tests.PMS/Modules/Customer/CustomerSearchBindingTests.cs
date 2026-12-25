using System.Reflection;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Controllers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Newtonsoft.Json;
using PTCore.AspNetCore.ModelBinders;

namespace App.Tests.PMS.Modules.Customer;

/// <summary>
/// A-131(1) lấy <see cref="CustomerSearchPagedCommand"/> làm MẪU «danh sách trên query GET gắn binder dấu phẩy của lõi» — test này chứng minh bằng ĐÚNG đường bind của MVC qua tham số <c>[FromQuery]</c>
/// của <see cref="CustomerController.SearchPaged"/> (không gọi binder trực tiếp): <c>?nationalityId=1,2</c>, lặp khoá, vắng mặt, và thân JSON chuỗi / mảng (khuôn OperationsReportQueryBindingTests).
/// Đột biến bắt được: bỏ <c>[ModelBinder]</c> ⇒ «1,2» không đọc được thành số ⇒ ModelState lỗi (test đỏ).
/// </summary>
public sealed class CustomerSearchBindingTests
{
    private static readonly IServiceProvider Mvc = new ServiceCollection().AddLogging().AddMvcCore().Services.BuildServiceProvider();

    /// <summary>Bind tham số <see cref="CustomerSearchPagedCommand"/> của action SearchPaged từ chuỗi query như MVC làm khi nhận request.</summary>
    /// <param name="query">Chuỗi query (có «?»).</param>
    /// <returns>Model đã bind và ModelState.</returns>
    private static async Task<(CustomerSearchPagedCommand? Model, ModelStateDictionary State)> BindAsync(string query)
    {
        var method = typeof(CustomerController).GetMethod(nameof(CustomerController.SearchPaged))!;
        var parameter = method.GetParameters().Single(p => p.ParameterType == typeof(CustomerSearchPagedCommand));
        var metadataProvider = (ModelMetadataProvider)Mvc.GetRequiredService<IModelMetadataProvider>();
        var metadata = metadataProvider.GetMetadataForParameter(parameter);
        var descriptor = new ControllerParameterDescriptor
        {
            Name = parameter.Name!,
            ParameterType = parameter.ParameterType,
            ParameterInfo = parameter,
            BindingInfo = BindingInfo.GetBindingInfo(parameter.GetCustomAttributes(), metadata),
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
        return (result.Model as CustomerSearchPagedCommand, controllerContext.ModelState);
    }

    [Fact]
    public async Task QuocTich_DauPhay_QuaController()
    {
        var (model, state) = await BindAsync("?nationalityId=1,2&nameKeyword=an&pageIndex=2&pageSize=20");
        state.IsValid.Should().BeTrue("«1,2» là danh sách — binder mặc định đọc thành một số sai ⇒ 400");
        model!.NationalityId.Should().Equal(1, 2);
        (model.NameKeyword, model.PageIndex, model.PageSize).Should().Be(("an", 2, 20));
    }

    [Fact]
    public async Task OLocTungCot_BinderNhanDuThamSo_VangThiKhongLoc()
    {
        var (model, state) = await BindAsync("?phoneKeyword=0901&emailKeyword=a%40b&cardKeyword=B12&keyword=an");
        state.IsValid.Should().BeTrue();
        (model!.PhoneKeyword, model.EmailKeyword, model.CardKeyword, model.Keyword).Should().Be(("0901", "a@b", "B12", "an"));

        var (absent, state2) = await BindAsync("?pageIndex=1&nameKeyword=&phoneKeyword=&emailKeyword=&cardKeyword=");
        state2.IsValid.Should().BeTrue("ô lọc trống không được thành lỗi bắt buộc");
        (absent!.PhoneKeyword, absent.EmailKeyword, absent.CardKeyword, absent.Keyword).Should().Be((null, null, null, null));
    }

    [Fact]
    public async Task QuocTich_LapKhoa_VaVangMat()
    {
        var (repeated, state) = await BindAsync("?nationalityId=1&nationalityId=2,3");
        state.IsValid.Should().BeTrue();
        repeated!.NationalityId.Should().Equal(1, 2, 3);

        var (absent, state2) = await BindAsync("?pageIndex=1");
        state2.IsValid.Should().BeTrue();
        absent!.NationalityId.Should().BeEmpty("vắng = không lọc quốc tịch");
    }

    [Fact]
    public void QuocTich_GanDuHaiBoGhep_VaThanJson()
    {
        var property = typeof(CustomerSearchPagedCommand).GetProperty(nameof(CustomerSearchPagedCommand.NationalityId))!;
        property.GetCustomAttribute<ModelBinderAttribute>()!.BinderType.Should().Be(typeof(CommaSeparatedIntListBinder));
        property.GetCustomAttribute<JsonConverterAttribute>()!.ConverterType.Should().Be(typeof(CommaSeparatedListJsonConverter));

        JsonConvert.DeserializeObject<CustomerSearchPagedCommand>("""{"nationalityId":"1,2"}""")!.NationalityId.Should().Equal(1, 2);
        JsonConvert.DeserializeObject<CustomerSearchPagedCommand>("""{"nationalityId":[3,4]}""")!.NationalityId.Should().Equal(3, 4);
    }
}
