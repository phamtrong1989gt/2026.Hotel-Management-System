using System.Reflection;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Controllers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace App.Tests.PMS.Modules.Service;

/// <summary>
/// Bỏ gán dịch vụ cấu hình (HotelServiceBinding decisions #5, A-142 / A-143 — rereview đợt 2): <c>DELETE DeleteBinding/{bindingCode}?expectedServiceId=5&amp;hotelId=…</c> đi qua ĐÚNG đường bind + kiểm lệnh của MVC
/// (tham số <c>[FromQuery] DeleteHotelServiceBindingCommand</c> của <see cref="HotelServiceBindingController.DeleteBinding"/>; khuôn <c>ProductQueryBindingTests</c> / <c>CustomerSearchBindingTests</c>, thêm
/// <c>AddDataAnnotations</c> để <c>[Required]</c> chạy như host thật). Đột biến bắt được: bỏ <c>[FromQuery]</c> (thân rỗng ⇒ không đọc được query), đổi tên / kiểu <c>ExpectedServiceId</c>,
/// bỏ <c>[Required]</c> (thiếu trường lọt xuống dịch vụ thay vì bị <c>[ApiController]</c> trả 400 ở tầng API).
/// </summary>
public sealed class HotelServiceBindingBindingTests
{
    private static readonly IServiceProvider Mvc = new ServiceCollection().AddLogging().AddMvcCore().AddDataAnnotations().Services.BuildServiceProvider();

    /// <summary>Hàm làm gì: buộc + kiểm tham số <see cref="DeleteHotelServiceBindingCommand"/> của action DeleteBinding từ chuỗi query như MVC làm khi nhận request. Tham số: <paramref name="query"/> chuỗi query (có «?»).
    /// Trả về: model đã buộc và ModelState (đã chạy kiểm DataAnnotations). Tác dụng phụ: không.</summary>
    /// <param name="query">Chuỗi query (có «?»).</param>
    /// <returns>Model đã buộc và ModelState.</returns>
    private static async Task<(DeleteHotelServiceBindingCommand? Model, ModelStateDictionary State)> BindDeleteAsync(string query)
    {
        var method = typeof(HotelServiceBindingController).GetMethod(nameof(HotelServiceBindingController.DeleteBinding))!;
        var parameter = method.GetParameters().Single(p => p.ParameterType == typeof(DeleteHotelServiceBindingCommand));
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
        http.Request.Method = HttpMethods.Delete;
        http.Request.QueryString = new QueryString(query);
        var controllerContext = new ControllerContext(new ActionContext(http, new RouteData(), new ControllerActionDescriptor { Parameters = [descriptor] }))
        {
            ValueProviderFactories = [new QueryStringValueProviderFactory()],
        };
        var valueProvider = await CompositeValueProvider.CreateAsync(controllerContext);
        var result = await Mvc.GetRequiredService<ParameterBinder>().BindModelAsync(controllerContext, binder, valueProvider, descriptor, metadata, value: null, container: null);
        return (result.Model as DeleteHotelServiceBindingCommand, controllerContext.ModelState);
    }

    [Fact]
    public async Task DeleteBinding_ExpectedServiceIdTrenQuery_DocDung()
    {
        var (model, state) = await BindDeleteAsync("?expectedServiceId=5&hotelId=3");

        state.IsValid.Should().BeTrue("giao diện gửi ?expectedServiceId=5 — phải đọc được qua [FromQuery]");
        (model!.ExpectedServiceId, model.HotelId).Should().Be((5, 3));
    }

    [Theory]
    [InlineData("?hotelId=3")]
    [InlineData("?expectedServiceId=&hotelId=3")]
    public async Task DeleteBinding_ThieuExpectedServiceId_TuChoiOTangApi(string query)
    {
        var (model, state) = await BindDeleteAsync(query);

        model?.ExpectedServiceId.Should().BeNull();
        state.IsValid.Should().BeFalse("thiếu dịch vụ đang gán của dòng ⇒ [ApiController] trả 400, KHÔNG xuống dịch vụ (không bỏ gán mù)");
        state[nameof(DeleteHotelServiceBindingCommand.ExpectedServiceId)]!.Errors.Should().ContainSingle()
            .Which.ErrorMessage.Should().Be("Thiếu dịch vụ đang gán của dòng — hãy tải lại rồi làm lại");
    }

    [Fact]
    public async Task DeleteBinding_ExpectedServiceIdKhongPhaiSo_TuChoi()
    {
        var (_, state) = await BindDeleteAsync("?expectedServiceId=abc");

        state.IsValid.Should().BeFalse("giá trị không đọc được thành số ⇒ lỗi bind, không coi là «Chưa gán»");
    }

    [Fact]
    public void DeleteBinding_ThamSoLenhLaFromQuery_ControllerLaApiController()
    {
        var parameter = typeof(HotelServiceBindingController).GetMethod(nameof(HotelServiceBindingController.DeleteBinding))!
            .GetParameters().Single(p => p.ParameterType == typeof(DeleteHotelServiceBindingCommand));

        parameter.GetCustomAttribute<FromQueryAttribute>().Should().NotBeNull("DELETE không có thân — lệnh đi trên query");
        typeof(HotelServiceBindingController).GetCustomAttribute<ApiControllerAttribute>().Should().NotBeNull("ModelState lỗi ⇒ 400 tự động ở tầng API");
    }
}
