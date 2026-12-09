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

namespace App.Tests.PMS.Modules.RoomPlan;

/// <summary>
/// Ô lọc CHỌN NHIỀU của Sơ đồ phòng ở query GET (A-131 mục 1 — review #29 blocker): danh sách đến dạng «1,2» (nối dấu phẩy) HOẶC khoá lặp (`?a=1&amp;a=2`, dạng FE gửi).
/// Test buộc QUA ĐƯỜNG BIND THẬT của MVC (ModelBinderFactory + ParameterBinder trên tham số của action <see cref="RoomPlanController"/>), khuôn OperationsReportQueryBindingTests:
/// bỏ <c>[ModelBinder]</c> khỏi một trường ⇒ binder mặc định đọc «1,2» là MỘT số sai ⇒ ModelState lỗi ⇒ đỏ (đột biến, lessons #3).
/// Vắng <c>BaseStatuses</c> ⇒ binder trả [] ⇒ luật «rỗng = cả năm ô nền» (RoomPlanRules.Matches).
/// </summary>
public sealed class RoomPlanQueryBindingTests
{
    private static readonly IServiceProvider Mvc = new ServiceCollection().AddLogging().AddMvcCore().Services.BuildServiceProvider();

    /// <summary>Hàm làm gì: buộc tham số kiểu <typeparamref name="T"/> của action <paramref name="action"/> từ chuỗi truy vấn như MVC làm khi nhận GET. Trả về: mô hình + ModelState.</summary>
    private static async Task<(T? Model, ModelStateDictionary State)> BindAsync<T>(string action, string query) where T : class
    {
        var method = typeof(RoomPlanController).GetMethod(action)!;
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
    public async Task GetSummary_LoaiKhuTang_NhanDauPhayVaKhoaLap()
    {
        var (model, state) = await BindAsync<RoomPlanFilterQuery>(nameof(RoomPlanController.GetSummary), "?roomTypeIds=1,2&zoneIds=3&zoneIds=4&floorIds=5,6&bookingReference=BK");
        state.IsValid.Should().BeTrue("«1,2» là danh sách — binder mặc định đọc thành một số sai ⇒ 400");
        model!.RoomTypeIds.Should().Equal(1, 2);
        model.ZoneIds.Should().Equal(3, 4);
        model.FloorIds.Should().Equal(5, 6);
        model.BookingReference.Should().Be("BK");
    }

    [Fact]
    public async Task GetRooms_HopChon_NhanDauPhay_VangBaseStatuses_LaCaNamNen()
    {
        var (model, state) = await BindAsync<RoomPlanRoomsQuery>(nameof(RoomPlanController.GetRooms),
            "?floorId=7&roomTypeIds=1,2&baseStatuses=0,3&housekeepingStatuses=0&housekeepingStatuses=3&urgentOnly=true&pageIndex=2&pageSize=50");
        state.IsValid.Should().BeTrue();
        model!.RoomTypeIds.Should().Equal(1, 2);
        model.BaseStatuses.Should().Equal(ERoomPlanStatus.Vacant, ERoomPlanStatus.OutOfOrder);
        model.HousekeepingStatuses.Should().Equal(EHousekeepingStatus.Dirty, EHousekeepingStatus.Inspected);
        (model.FloorId, model.UrgentOnly, model.PageIndex).Should().Be((7, true, 2));

        var (absent, state2) = await BindAsync<RoomPlanRoomsQuery>(nameof(RoomPlanController.GetRooms), "?floorId=7");
        state2.IsValid.Should().BeTrue();
        absent!.BaseStatuses.Should().BeEmpty("vắng khoá ⇒ [] (binder lõi)");
        absent.HousekeepingStatuses.Should().BeEmpty();
        foreach (var status in Enum.GetValues<ERoomPlanStatus>())
        {
            var state3 = new App.Modules.PMS.Application.RoomPlanRoomState { Status = status, Room = new App.Modules.PMS.Domain.Room { HousekeepingStatus = EHousekeepingStatus.Clean } };
            App.Modules.PMS.Application.RoomPlanRules.Matches(state3, absent.BaseStatuses, absent.HousekeepingStatuses, absent.UrgentOnly)
                .Should().BeTrue($"vắng BaseStatuses = đủ năm ô nền ({status})");
        }
    }

    [Fact]
    public async Task GetCalendar_SearchRooms_CheckRooms_NhanDauPhay()
    {
        var (cal, s1) = await BindAsync<RoomPlanCalendarQuery>(nameof(RoomPlanController.GetCalendar), "?fromDate=2026-12-01&days=15&roomTypeIds=4,5");
        s1.IsValid.Should().BeTrue();
        cal!.RoomTypeIds.Should().Equal(4, 5);

        var (search, s2) = await BindAsync<RoomPlanSearchRoomQuery>(nameof(RoomPlanController.SearchRooms), "?keyword=10&roomTypeIds=4,5");
        s2.IsValid.Should().BeTrue();
        search!.RoomTypeIds.Should().Equal(4, 5);

        var (check, s3) = await BindAsync<RoomPlanRoomCheckQuery>(nameof(RoomPlanController.CheckRooms), "?roomIds=3,4&checkInTime=2026-12-02T14:00&checkOutTime=2026-12-03T12:00");
        s3.IsValid.Should().BeTrue();
        check!.RoomIds.Should().Equal(3, 4);
    }

    [Fact]
    public void MoiDanhSachCuaQueryGet_GanBinderDauPhay()
    {
        var types = new[] { typeof(RoomPlanFilterQuery), typeof(RoomPlanRoomsQuery), typeof(RoomPlanCalendarQuery), typeof(RoomPlanSearchRoomQuery), typeof(RoomPlanRoomCheckQuery) };
        var lists = types.SelectMany(t => t.GetProperties().Where(p => p.PropertyType.IsGenericType && p.PropertyType.GetGenericTypeDefinition() == typeof(List<>)).Select(p => (t, p))).ToList();
        lists.Should().HaveCount(11, "Filter 3 · Rooms 3 kế thừa + 2 riêng · Calendar 1 · Search 1 · Check 1");
        foreach (var (t, p) in lists)
        {
            var binder = p.GetCustomAttribute<ModelBinderAttribute>();
            binder.Should().NotBeNull($"{t.Name}.{p.Name} thiếu binder dấu phẩy");
            var element = p.PropertyType.GetGenericArguments()[0];
            binder!.BinderType.Should().Be(element == typeof(int) ? typeof(CommaSeparatedIntListBinder) : typeof(CommaSeparatedEnumListBinder<>).MakeGenericType(element), $"{t.Name}.{p.Name}");
            p.GetCustomAttribute<JsonConverterAttribute>()!.ConverterType.Should().Be(typeof(CommaSeparatedListJsonConverter), $"{t.Name}.{p.Name}");
        }
    }
}
