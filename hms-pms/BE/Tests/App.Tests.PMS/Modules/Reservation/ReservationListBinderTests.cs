using System.Reflection;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Controllers;
using App.Modules.PMS.Domain;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Newtonsoft.Json;
using PTCore.AspNetCore.ModelBinders;

namespace App.Tests.PMS.Modules.Reservation;

/// <summary>
/// Hồi quy lỗi dev báo 2026-12-04 trên trang danh sách đơn: «Giá trị của trường status không hợp lệ.» khi CHỌN NHIỀU ở ô lọc cột Trạng thái.
/// Gốc: lưới lõi gửi mảng ô lọc thành <c>status=1,3</c> (<c>convertArrayParamsToString</c>; GET Count của hàng chip cùng tham số) nhưng
/// <c>List&lt;EReservationRoomStatus&gt; Status</c> chưa gắn bộ ghép danh sách của lõi ⇒ binder enum mặc định của ASP.NET đọc CẢ chuỗi «1,3» bằng
/// <c>Enum.Parse</c> như cờ (OR): «1,2» ⇒ [Checkin] (lọc SAI, không báo lỗi); «2,4» ⇒ 6 không tồn tại ⇒ ModelState lỗi ⇒ 400 (FE dịch thành câu trên)
/// — xem <see cref="TaiHien_KhongGanBinder_DauPhayBiDocNhuCo"/>. Bộ dựng MVC ở đây có AddDataAnnotations như API thật (thiếu nó enum rơi về SimpleTypeModelBinder, không kiểm IsDefined).
/// Cùng gốc ở PartnerId / PartnerGroupId / Shortcut. Test buộc QUA ĐƯỜNG BIND THẬT của MVC (khuôn RoomPlanQueryBindingTests) rồi chạy danh sách + đếm,
/// so ĐÚNG tập IN với mọi tổ hợp 2–3 trạng thái. Đột biến đã chạy: gỡ <c>[ModelBinder]</c> khỏi Status ⇒ các ca tổ hợp đỏ.
/// </summary>
public sealed class ReservationListBinderTests : IDisposable
{
    private const string Stamp = "2026-01-01 00:00:00";
    private static readonly IServiceProvider Mvc = new ServiceCollection().AddLogging().AddMvcCore().AddDataAnnotations().Services.BuildServiceProvider();
    private readonly ReservationRig _rig = new();

    public void Dispose() => _rig.Dispose();

    /// <summary>Mọi tổ hợp 2 và 3 trong 5 trạng thái (10 + 10), dạng «a,b[,c]» như FE gửi.</summary>
    public static TheoryData<string> StatusCombos()
    {
        var all = Enum.GetValues<EReservationRoomStatus>().Select(s => ((int)s).ToString()).ToArray();
        var data = new TheoryData<string>();
        for (var i = 0; i < all.Length; i++)
        {
            for (var j = i + 1; j < all.Length; j++)
            {
                data.Add($"{all[i]},{all[j]}");
                for (var k = j + 1; k < all.Length; k++) data.Add($"{all[i]},{all[j]},{all[k]}");
            }
        }

        return data;
    }

    [Fact]
    public void MoiDanhSach_GanBoGhepVaBoDoiJson()
    {
        var lists = typeof(ReservationSearchPagedCommand).GetProperties().Where(p => p.PropertyType.IsGenericType && p.PropertyType.GetGenericTypeDefinition() == typeof(List<>)).ToList();
        lists.Select(p => p.Name).Should().BeEquivalentTo(["Status", "PartnerId", "PartnerGroupId", "Shortcut"]);
        foreach (var prop in lists)
        {
            var element = prop.PropertyType.GetGenericArguments()[0];
            var expected = element.IsEnum ? typeof(CommaSeparatedEnumListBinder<>).MakeGenericType(element) : typeof(CommaSeparatedIntListBinder);
            prop.GetCustomAttribute<ModelBinderAttribute>().Should().NotBeNull($"{prop.Name} thiếu [ModelBinder] ⇒ 400 «Giá trị của trường {prop.Name} không hợp lệ.»");
            prop.GetCustomAttribute<ModelBinderAttribute>()!.BinderType.Should().Be(expected, $"{prop.Name}: query «1,3» phải qua bộ ghép danh sách của lõi");
            prop.GetCustomAttribute<JsonConverterAttribute>()!.ConverterType.Should().Be(typeof(CommaSeparatedListJsonConverter), $"{prop.Name}: thân Export gửi «1,3»");
        }
    }

    /// <summary>TÁI HIỆN gốc lỗi trên kiểu KHÔNG gắn binder (hình dạng command của bản API Debug đang chạy — đã dò bằng phản chiếu tệp dll): binder enum mặc định
    /// (EnumTypeModelBinder — cần siêu dữ liệu DataAnnotations như AddControllers của API) đọc CẢ chuỗi «a,b» bằng Enum.Parse như cờ (OR) rồi kiểm Enum.IsDefined.</summary>
    [Fact]
    public async Task TaiHien_KhongGanBinder_DauPhayBiDocNhuCo()
    {
        var (_, badState) = await BindAsync<BareStatusQuery>(null, "?status=2,4");
        badState.IsValid.Should().BeFalse("2|4 = 6 không tồn tại ⇒ 400 «Giá trị của trường status không hợp lệ.» — đúng câu dev thấy");
        badState.Keys.Should().Contain(k => k.Equals("Status", StringComparison.OrdinalIgnoreCase));

        var (wrong, okState) = await BindAsync<BareStatusQuery>(null, "?status=1,2");
        okState.IsValid.Should().BeTrue();
        wrong!.Status.Should().Equal([EReservationRoomStatus.Checkin], "1|2 = 3 tồn tại ⇒ KHÔNG báo lỗi nhưng lọc SAI (chỉ Check-in)");
    }

    [Theory]
    [MemberData(nameof(StatusCombos))]
    public async Task OLocTrangThai_ChonNhieu_MoiToHop_DungTapIN_DanhSachVaDem(string combo)
    {
        var expected = combo.Split(',').Select(v => (EReservationRoomStatus)byte.Parse(v)).OrderBy(s => s).ToArray();
        var ids = Enum.GetValues<EReservationRoomStatus>().ToDictionary(s => s, s => Order($"BK-2026-0000{(int)s + 1}", s));
        var expectedIds = expected.Select(s => ids[s]).OrderBy(x => x).ToArray();
        var r = _rig.Request();
        var repeated = string.Join('&', combo.Split(',').Select(v => $"status={v}"));

        foreach (var query in new[] { $"?status={combo}", $"?{repeated}", $"?status={Uri.EscapeDataString(combo)}" })
        {
            var (model, state) = await BindAsync<ReservationSearchPagedCommand>(nameof(ReservationController.SearchPaged), $"{query}&pageIndex=1&pageSize=50");
            state.IsValid.Should().BeTrue($"{query}: không được 400");
            model!.Status!.OrderBy(s => s).Should().Equal(expected, query);
            var rows = (await r.Service.SearchPagedAsync(model)).Data!;
            rows.Select(x => x.Id).OrderBy(x => x).Should().Equal(expectedIds, $"{query}: đúng tập IN");
            rows.Select(x => x.Status).Distinct().OrderBy(s => s).Should().Equal(expected);

            var (countModel, countState) = await BindAsync<ReservationSearchPagedCommand>(nameof(ReservationController.Count), query);
            countState.IsValid.Should().BeTrue($"{query}: GET Count không được 400");
            (await r.Service.CountAsync(countModel!)).Data![0].Count.Should().Be(expected.Length, $"{query}: chip «Tất cả» đếm đúng tập IN");
        }

        var advanced = new ReservationSearchPagedCommand { PageSize = 50, Filter = $"{{\"op\":\"and\",\"items\":[{{\"field\":\"status\",\"operator\":\"in\",\"value\":[{combo}]}}]}}" };
        var viaFilter = (await r.Service.SearchPagedAsync(advanced)).Data!;
        advanced.SearchState().Error.Should().BeNull();
        viaFilter.Select(x => x.Id).OrderBy(x => x).Should().Equal(expectedIds, "đường tra cứu nâng cao (filter JSON mảng) cùng tập");
    }

    [Fact]
    public async Task OLocDoiTacVaNhomDoiTac_ChonNhieu_DungTapIN_DanhSachVaDem()
    {
        int Partner(string code, int group) => _rig.Base.SeedRaw("Partner", ("HotelId", 1), ("PartnerGroupId", group), ("Code", code), ("Name", code), ("IsDefault", 0), ("Status", 1), ("CreatedDate", Stamp), ("CreatedUser", 0));
        int Group(string code) => _rig.Base.SeedRaw("PartnerGroup", ("HotelId", 1), ("Code", code), ("Name", code), ("Status", 1), ("CreatedDate", Stamp), ("CreatedUser", 0));
        var groups = new[] { _rig.Group, Group("OTA"), Group("CORP") };
        var partners = new[] { _rig.Partner, Partner("P2", groups[1]), Partner("P3", groups[2]) };
        var orders = partners.Select((p, i) => Order($"BK-2026-0000{i + 1}", EReservationRoomStatus.Booked, p)).ToArray();
        for (var i = 0; i < orders.Length; i++) _rig.Base.Execute($"UPDATE \"Reservation\" SET PartnerGroupId = {groups[i]} WHERE Id = {orders[i]}");
        var r = _rig.Request();

        foreach (var (key, values) in new[] { ("partnerId", partners), ("partnerGroupId", groups) })
        {
            foreach (var pick in new[] { new[] { 0, 1 }, [0, 2], [1, 2], [0, 1, 2] })
            {
                var joined = string.Join(',', pick.Select(i => values[i]));
                var expectedIds = pick.Select(i => orders[i]).OrderBy(x => x).ToArray();
                foreach (var query in new[] { $"?{key}={joined}", "?" + string.Join('&', pick.Select(i => $"{key}={values[i]}")) })
                {
                    var (model, state) = await BindAsync<ReservationSearchPagedCommand>(nameof(ReservationController.SearchPaged), query);
                    state.IsValid.Should().BeTrue(query);
                    (await r.Service.SearchPagedAsync(model!)).Data!.Select(x => x.Id).OrderBy(x => x).Should().Equal(expectedIds, $"{query}: đúng tập IN");
                    var (countModel, countState) = await BindAsync<ReservationSearchPagedCommand>(nameof(ReservationController.Count), query);
                    countState.IsValid.Should().BeTrue(query);
                    (await r.Service.CountAsync(countModel!)).Data![0].Count.Should().Be(pick.Length, $"{query}: chip «Tất cả»");
                }
            }
        }
    }

    [Fact]
    public async Task LoiTat_ChonNhieuVaRong_BindDung()
    {
        var (model, state) = await BindAsync<ReservationSearchPagedCommand>(nameof(ReservationController.SearchPaged), "?shortcut=1,5&status=&partnerId=&partnerGroupId=");
        state.IsValid.Should().BeTrue("«Tất cả» gửi tham số rỗng");
        model!.Shortcut.Should().Equal(EReservationShortcut.ArrivalToday, EReservationShortcut.Owing);
        model.Status.Should().BeEmpty();
        model.PartnerId.Should().BeEmpty();
        model.PartnerGroupId.Should().BeEmpty();
    }

    [Fact]
    public async Task Status_Rong_KhongLoc_DanhSachKhongDoi()
    {
        Order("BK-2026-00001", EReservationRoomStatus.Booked);
        Order("BK-2026-00002", EReservationRoomStatus.Cancel);
        var (model, _) = await BindAsync<ReservationSearchPagedCommand>(nameof(ReservationController.SearchPaged), "?status=");
        (await _rig.Request().Service.SearchPagedAsync(model!)).Data.Should().HaveCount(2);
    }

    [Fact]
    public void ThanXuat_JsonChuoiDauPhay_DocThanhDanhSach()
    {
        var command = JsonConvert.DeserializeObject<ReservationSearchPagedCommand>("{\"status\":\"2,4\",\"partnerId\":\"5,6\",\"partnerGroupId\":[7,8],\"shortcut\":\"2\"}")!;
        command.Status.Should().Equal(EReservationRoomStatus.Cancel, EReservationRoomStatus.Checkout);
        command.PartnerId.Should().Equal(5, 6);
        command.PartnerGroupId.Should().Equal(7, 8);
        command.Shortcut.Should().Equal(EReservationShortcut.DepartureToday);
    }

    [Theory]
    [InlineData("{\"op\":\"and\",\"items\":[{\"field\":\"status\",\"operator\":\"in\",\"value\":[\"2\",\"4\"]}]}", true)]
    [InlineData("{\"op\":\"and\",\"items\":[{\"field\":\"status\",\"operator\":\"in\",\"value\":[0]}]}", true)]
    [InlineData("{\"op\":\"and\",\"items\":[{\"field\":\"status\",\"operator\":\"eq\",\"value\":\"Booked\"}]}", true)]
    [InlineData("{\"op\":\"and\",\"items\":[{\"field\":\"status\",\"operator\":\"in\",\"value\":[]}]}", false)]
    [InlineData("{\"op\":\"and\",\"items\":[{\"field\":\"status\",\"operator\":\"in\",\"value\":[\"\"]}]}", false)]
    [InlineData("{\"op\":\"and\",\"items\":[{\"field\":\"status\",\"operator\":\"in\",\"value\":\"2,4\"}]}", false)]
    [InlineData("{\"op\":\"and\",\"items\":[{\"field\":\"status\",\"operator\":\"eq\",\"value\":\"2,4\"}]}", false)]
    [InlineData("{\"op\":\"and\",\"items\":[{\"field\":\"status\",\"operator\":\"eq\",\"value\":\"Đã đặt\"}]}", false)]
    public async Task DuongFilterNangCao_TrangThai_HopLeHoacTuChoiRo(string filter, bool accepted)
    {
        Order("BK-2026-00001", EReservationRoomStatus.Booked);
        var command = new ReservationSearchPagedCommand { Filter = filter };

        await _rig.Request().Service.SearchPagedAsync(command);

        if (accepted) command.SearchState().Error.Should().BeNull();
        else command.SearchState().Error.Should().NotBeNullOrEmpty("lõi từ chối RÕ (tầng web trả lỗi, không trả dữ liệu chưa lọc)");
    }

    private int Order(string reference, EReservationRoomStatus status, int partnerId = 0)
    {
        var (reservation, room) = _rig.SeedBooking(reference, partnerId: partnerId);
        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET Status = {(int)status} WHERE Id = {room}");
        _rig.Base.Execute($"UPDATE \"Reservation\" SET Status = {(int)status} WHERE Id = {reservation}");
        return reservation;
    }

    /// <summary>Hàm làm gì: buộc tham số kiểu <typeparamref name="T"/> từ chuỗi truy vấn như MVC làm khi nhận GET — theo tham số của action <paramref name="action"/>
    /// của <see cref="ReservationController"/>, hoặc (null) như một tham số [FromQuery] trần. Trả về: mô hình + ModelState.</summary>
    private static async Task<(T? Model, ModelStateDictionary State)> BindAsync<T>(string? action, string query) where T : class
    {
        var metadataProvider = (ModelMetadataProvider)Mvc.GetRequiredService<IModelMetadataProvider>();
        ModelMetadata metadata;
        ParameterDescriptor descriptor;
        if (action is null)
        {
            metadata = metadataProvider.GetMetadataForType(typeof(T));
            descriptor = new ParameterDescriptor { Name = "model", ParameterType = typeof(T), BindingInfo = new BindingInfo { BindingSource = BindingSource.Query } };
        }
        else
        {
            var parameter = typeof(ReservationController).GetMethod(action)!.GetParameters().Single(p => p.ParameterType == typeof(T));
            metadata = metadataProvider.GetMetadataForParameter(parameter);
            descriptor = new ControllerParameterDescriptor
            {
                Name = parameter.Name!,
                ParameterType = parameter.ParameterType,
                ParameterInfo = parameter,
                BindingInfo = BindingInfo.GetBindingInfo(parameter.GetCustomAttributes(), metadata),
            };
        }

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

    /// <summary>Kiểu đối chứng: danh sách enum KHÔNG gắn binder (hình dạng của command trước khi sửa).</summary>
    public sealed class BareStatusQuery
    {
        /// <summary>Trạng thái.</summary>
        public List<EReservationRoomStatus>? Status { get; set; }
    }
}
