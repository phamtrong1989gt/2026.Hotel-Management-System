using System.Reflection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace App.Tests.PMS.Modules.Zone;

/// <summary>
/// Buộc tham số <c>[FromQuery]</c> của một action QUA ĐƯỜNG BIND THẬT của MVC (ModelBinderFactory + ParameterBinder) — khuôn <c>RoomPlanQueryBindingTests</c>; dùng chung cho test «?x=0,1» của Zone / ServiceType (A-140 C4).
/// Bỏ <c>[ModelBinder]</c> khỏi trường danh sách enum ⇒ binder mặc định đọc «0,1» là MỘT giá trị sai ⇒ ModelState lỗi ⇒ test đỏ (đột biến, lessons #3).
/// </summary>
public static class QueryBinding
{
    private static readonly IServiceProvider Mvc = new ServiceCollection().AddLogging().AddMvcCore().Services.BuildServiceProvider();

    /// <summary>Hàm làm gì: buộc tham số kiểu <typeparamref name="T"/> của action <paramref name="action"/> trên <typeparamref name="TController"/> từ chuỗi truy vấn như MVC làm khi nhận GET. Trả về: mô hình + ModelState. Tác dụng phụ: không.</summary>
    /// <typeparam name="TController">Controller chứa action.</typeparam>
    /// <typeparam name="T">Kiểu tham số cần buộc.</typeparam>
    /// <param name="action">Tên action.</param>
    /// <param name="query">Chuỗi truy vấn (bắt đầu bằng «?»).</param>
    /// <returns>Mô hình đã buộc và ModelState.</returns>
    public static async Task<(T? Model, ModelStateDictionary State)> BindAsync<TController, T>(string action, string query) where T : class
    {
        var method = typeof(TController).GetMethod(action)!;
        var parameter = method.GetParameters().Single(p => p.ParameterType == typeof(T));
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
        return (result.Model as T, controllerContext.ModelState);
    }
}
