using System.Reflection;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Controllers;
using App.Modules.PMS.Domain;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace App.Tests.PMS.Modules.AdvancedNote;

/// <summary>
/// Ô lọc Loại CHỌN NHIỀU của danh sách ghi chú nâng cao (R-01-05-18, decisions #7; A-140 C4): <c>?type=0,1</c> (nối dấu phẩy) HOẶC khoá lặp (<c>?type=0&amp;type=1</c>) phải vào <c>Type</c> = [GuestFacing, InternalOnly]
/// cho CẢ <c>SearchPaged</c> lẫn <c>Count</c> của <see cref="AdvancedNoteController"/>. Buộc QUA ĐƯỜNG BIND THẬT của MVC (ModelBinderFactory + ParameterBinder trên tham số của action — khuôn RoomPlanQueryBindingTests):
/// bỏ <c>[ModelBinder]</c> khỏi <c>AdvancedNoteSearchPagedCommand.Type</c> ⇒ binder mặc định đọc «0,1» là MỘT giá trị enum sai ⇒ ModelState lỗi ⇒ đỏ (đột biến, lessons #3).
/// </summary>
public sealed class AdvancedNoteSearchBinderTests
{
    private static readonly IServiceProvider Mvc = new ServiceCollection().AddLogging().AddMvcCore().Services.BuildServiceProvider();

    /// <summary>Hàm làm gì: buộc tham số kiểu <typeparamref name="T"/> của action <paramref name="action"/> từ chuỗi truy vấn như MVC làm khi nhận GET. Trả về: mô hình + ModelState. Tác dụng phụ: không.</summary>
    /// <typeparam name="T">Kiểu lệnh tìm của action.</typeparam>
    /// <param name="action">Tên action của controller.</param>
    /// <param name="query">Chuỗi truy vấn (có dấu «?»).</param>
    /// <returns>Mô hình đã buộc và ModelState.</returns>
    private static async Task<(T? Model, ModelStateDictionary State)> BindAsync<T>(string action, string query) where T : class
    {
        var method = typeof(AdvancedNoteController).GetMethod(action)!;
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

    [Theory]
    [InlineData("?type=0,1&status=true&typeUnclassified=true")]
    [InlineData("?type=0&type=1&status=true&typeUnclassified=true")]
    public async Task SearchPaged_LoaiDauPhayVaKhoaLap_VaoDanhSachEnum(string query)
    {
        var (model, state) = await BindAsync<AdvancedNoteSearchPagedCommand>(nameof(AdvancedNoteController.SearchPaged), query);

        state.IsValid.Should().BeTrue("«0,1» là danh sách — binder mặc định đọc thành một giá trị enum sai ⇒ 400");
        model!.Type.Should().Equal(EAdvancedNoteType.GuestFacing, EAdvancedNoteType.InternalOnly);
        (model.Status, model.TypeUnclassified).Should().Be((true, true));
    }

    [Fact]
    public async Task Count_LoaiDauPhay_VaoDanhSachEnum_VangKhoa_LaRong()
    {
        var (model, state) = await BindAsync<AdvancedNoteCountCommand>(nameof(AdvancedNoteController.Count), "?type=1,0&code=GN");
        state.IsValid.Should().BeTrue();
        model!.Type.Should().Equal(EAdvancedNoteType.InternalOnly, EAdvancedNoteType.GuestFacing);
        model.Code.Should().Be("GN");

        var (absent, absentState) = await BindAsync<AdvancedNoteCountCommand>(nameof(AdvancedNoteController.Count), "?code=GN");
        absentState.IsValid.Should().BeTrue();
        absent!.Type.Should().BeEmpty("vắng khoá ⇒ [] = không lọc theo Loại");
    }
}
