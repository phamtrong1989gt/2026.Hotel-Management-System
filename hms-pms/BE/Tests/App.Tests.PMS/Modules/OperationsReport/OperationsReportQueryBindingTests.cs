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
using Newtonsoft.Json;
using PTCore.AspNetCore.ModelBinders;

namespace App.Tests.PMS.Modules.OperationsReport;

/// <summary>
/// Ô lọc CHỌN NHIỀU của Báo cáo vận hành (A-131 mục 1 — lỗi cùng loại đã gặp ở #46): FE gửi danh sách dạng «1,2» (nối dấu phẩy) ở query GET và mảng / chuỗi ở thân POST Xuất / In.
/// Test buộc QUA ĐƯỜNG BIND THẬT của MVC (ModelBinderFactory + ParameterBinder trên tham số của action <see cref="OperationsReportController"/>) — không gọi thẳng binder, nên
/// bỏ thuộc tính <c>[ModelBinder]</c> khỏi một trường ⇒ binder mặc định đọc «1,2» là MỘT số sai ⇒ ModelState lỗi (400 của [ApiController]) ⇒ test đỏ (đột biến, lessons #3).
/// </summary>
public sealed class OperationsReportQueryBindingTests
{
    private static readonly IServiceProvider Mvc = new ServiceCollection().AddLogging().AddMvcCore().Services.BuildServiceProvider();

    /// <summary>Hàm làm gì: buộc tham số kiểu <typeparamref name="T"/> của action <paramref name="action"/> từ chuỗi truy vấn như MVC làm khi nhận GET. Trả về: mô hình + ModelState.</summary>
    private static async Task<(T? Model, ModelStateDictionary State)> BindAsync<T>(string action, string query) where T : class
    {
        var method = typeof(OperationsReportController).GetMethod(action)!;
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

    [Fact]
    public async Task KhachDenDi_TrangThaiVaLoaiPhong_NhanDauPhay()
    {
        var (model, state) = await BindAsync<OperationsReportArrivalQuery>(nameof(OperationsReportController.GetArrivalDeparture),
            "?date=2026-12-01&tab=1&statuses=2,3&roomTypeIds=5,7,9&keyword=ab&groupByReservation=true&pageIndex=2&pageSize=20");

        state.IsValid.Should().BeTrue("«2,3» là danh sách — binder mặc định đọc thành một số sai ⇒ 400");
        model!.Statuses.Should().Equal(2, 3);
        model.RoomTypeIds.Should().Equal(5, 7, 9);
        (model.Tab, model.GroupByReservation, model.PageIndex, model.PageSize).Should().Be((1, true, 2, 20));
    }

    [Fact]
    public async Task KhachDenDi_LapKhoaVaVangMat()
    {
        var (repeated, state) = await BindAsync<OperationsReportArrivalQuery>(nameof(OperationsReportController.GetArrivalDeparture), "?statuses=0&statuses=1,2");
        state.IsValid.Should().BeTrue();
        repeated!.Statuses.Should().Equal(0, 1, 2);

        var (absent, state2) = await BindAsync<OperationsReportArrivalQuery>(nameof(OperationsReportController.GetArrivalDeparture), "?tab=0");
        state2.IsValid.Should().BeTrue();
        (absent!.Statuses ?? []).Should().BeEmpty("vắng = mặc định của thẻ (R-15-06-12) — dịch vụ coi rỗng như null");
        (absent.RoomTypeIds ?? []).Should().BeEmpty();
    }

    [Fact]
    public async Task PhongDonCuaDon_KeThuaBinder()
    {
        var (model, state) = await BindAsync<OperationsReportArrivalRoomsQuery>(nameof(OperationsReportController.GetArrivalDepartureRooms), "?reservationId=9&statuses=1,2&roomTypeIds=4,6");
        state.IsValid.Should().BeTrue();
        (model!.ReservationId, model.Statuses, model.RoomTypeIds).Should().BeEquivalentTo((9, new List<int> { 1, 2 }, new List<int> { 4, 6 }));
    }

    [Fact]
    public async Task TonKho_Kho_NhanDauPhay()
    {
        var (model, state) = await BindAsync<OperationsReportStockQuery>(nameof(OperationsReportController.GetStock), "?fromDate=2026-12-01&toDate=2026-12-05&warehouseIds=3,8&onlyWarning=true");
        state.IsValid.Should().BeTrue();
        model!.WarehouseIds.Should().Equal(3, 8);
        model.OnlyWarning.Should().BeTrue();
    }

    [Fact]
    public async Task BienDongKho_Kho_NhanDauPhay()
    {
        var (model, state) = await BindAsync<OperationsReportStockMovementQuery>(nameof(OperationsReportController.GetStockMovements), "?productId=11&warehouseIds=3,8");
        state.IsValid.Should().BeTrue();
        (model!.ProductId, model.WarehouseIds).Should().BeEquivalentTo((11, new List<int> { 3, 8 }));
    }

    [Fact]
    public void ThanXuatIn_NhanMangVaChuoiDauPhay()
    {
        var fromArray = JsonConvert.DeserializeObject<OperationsReportOutputCommand>("""{"report":3,"statuses":[2,3],"roomTypeIds":[5],"warehouseIds":[]}""")!;
        (fromArray.Report, fromArray.Statuses, fromArray.RoomTypeIds, fromArray.WarehouseIds).Should().BeEquivalentTo((EOperationsReportKind.ArrivalDeparture, new List<int> { 2, 3 }, new List<int> { 5 }, new List<int>()));

        var fromText = JsonConvert.DeserializeObject<OperationsReportOutputCommand>("""{"report":5,"statuses":"2,3","roomTypeIds":"5,7","warehouseIds":"3,8"}""")!;
        (fromText.Statuses, fromText.RoomTypeIds, fromText.WarehouseIds).Should().BeEquivalentTo((new List<int> { 2, 3 }, new List<int> { 5, 7 }, new List<int> { 3, 8 }));
    }

    [Fact]
    public void MoiDanhSachSo_GanDuHaiBoGhep()
    {
        var types = new[] { typeof(OperationsReportArrivalQuery), typeof(OperationsReportStockQuery), typeof(OperationsReportStockMovementQuery), typeof(OperationsReportOutputCommand) };
        var lists = types.SelectMany(t => t.GetProperties().Where(p => p.PropertyType == typeof(List<int>)).Select(p => (t, p))).ToList();
        lists.Should().HaveCount(7, "ArrivalQuery 2 · StockQuery 1 · StockMovementQuery 1 · OutputCommand 3");
        foreach (var (t, p) in lists)
        {
            p.GetCustomAttribute<ModelBinderAttribute>()?.BinderType.Should().Be(typeof(CommaSeparatedIntListBinder), $"{t.Name}.{p.Name}");
            p.GetCustomAttribute<ModelBinderAttribute>().Should().NotBeNull($"{t.Name}.{p.Name} thiếu binder dấu phẩy");
            p.GetCustomAttribute<JsonConverterAttribute>()!.ConverterType.Should().Be(typeof(CommaSeparatedListJsonConverter), $"{t.Name}.{p.Name}");
        }
    }
}
