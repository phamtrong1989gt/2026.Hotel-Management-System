using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using Newtonsoft.Json;
using PTCore.Application.Mapping;
using PTCore.AspNetCore.ModelBinders;
using FloorEntity = App.Modules.PMS.Domain.Floor;

namespace App.Tests.PMS.Modules.Floor;

/// <summary>
/// Khóa luật «mặc định chỉ khi THÊM», miền số và BẤT BIẾN khu vực của lệnh SỬA tầng (R-02-03-2/8/15; decisions #1 / #17): host dùng Newtonsoft nên kiểu không-null bị client bỏ trường sẽ lặng lẽ thành 0 / <c>false</c> — lệnh SỬA KHÔNG được lặng lẽ bật lại tầng đang Ngừng sử dụng,
/// hay đưa Thứ tự về 0 khi client gọi API thẳng mà bỏ <c>status</c> / <c>order</c>; lệnh THÊM không được lặng lẽ cho khu vực 0. Giải mã JSON bằng ĐÚNG cấu hình MVC của host (<c>AddAppMvc</c>: Newtonsoft + <see cref="NonNullableDefaultsContractResolver"/>) rồi kiểm DataAnnotations như bộ kiểm ModelState —
/// thiếu hoặc <c>null</c> phải bị từ chối đúng trường; <c>zoneId</c> gửi kèm lệnh Sửa bị BỎ QUA (lệnh không có thuộc tính này) nên ánh xạ không thể đổi <c>Floor.ZoneId</c>.
/// </summary>
public sealed class FloorCommandBindingTests
{
    /// <summary>Cấu hình giải mã y hệt <c>AddAppMvc</c>: Newtonsoft, camelCase + bỏ qua null cho thuộc tính tham chiếu không-null, bỏ vòng tham chiếu, múi giờ Local.</summary>
    private static readonly JsonSerializerSettings MvcJson = new()
    {
        ContractResolver = new NonNullableDefaultsContractResolver(),
        ReferenceLoopHandling = ReferenceLoopHandling.Ignore,
        DateTimeZoneHandling = DateTimeZoneHandling.Local,
    };

    private static List<ValidationResult> Validate(object command)
    {
        var errors = new List<ValidationResult>();
        Validator.TryValidateObject(command, new ValidationContext(command), errors, validateAllProperties: true);
        return errors;
    }

    /// <summary>
    /// JSON Sửa thiếu (hoặc <c>null</c>) <c>status</c> / <c>order</c> ⇒ giữ <c>null</c> và bị từ chối đúng trường với đúng câu; Thứ tự ngoài miền bị <c>[Range]</c> từ chối; đủ trường (kể cả <c>false</c> / biên 0 / 9999) ⇒ hợp lệ;
    /// JSON Sửa kèm <c>zoneId</c> lạ ⇒ không có thuộc tính nào nhận; ánh xạ sang entity giữ đúng <c>Status</c> (kể cả <c>false</c>) / Thứ tự, KHÔNG đụng <c>ZoneId</c> / <c>HotelId</c> / cột kiểm toán; lệnh Thêm: thiếu <c>zoneId</c> / <c>order</c> ⇒ từ chối đúng trường, mặc định bật.
    /// </summary>
    [Fact]
    public void Sua_ThieuStatusHoacThuTu_BiTuChoi_ZoneIdLaBiBoQua_ThemThieuKhuVucBiTuChoi_ThemMacDinhBat()
    {
        var noStatus = JsonConvert.DeserializeObject<EditFloorCommand>("""{"expectedUpdatedDate":"2026-01-02T03:04:05.1234567","id":1,"code":"T01","name":"Tang 1","order":1}""", MvcJson)!;
        noStatus.Status.Should().BeNull("KHÔNG lặng lẽ thành true / false");
        var statusError = Validate(noStatus).Should().ContainSingle().Subject;
        statusError.MemberNames.Should().Contain(nameof(EditFloorCommand.Status));
        statusError.ErrorMessage.Should().Be("Trạng thái không được để trống");

        var nullStatus = JsonConvert.DeserializeObject<EditFloorCommand>("""{"expectedUpdatedDate":"2026-01-02T03:04:05.1234567","id":1,"code":"T01","name":"Tang 1","order":1,"status":null}""", MvcJson)!;
        Validate(nullStatus).Should().ContainSingle(e => e.MemberNames.Contains(nameof(EditFloorCommand.Status)));

        var noOrder = JsonConvert.DeserializeObject<EditFloorCommand>("""{"expectedUpdatedDate":"2026-01-02T03:04:05.1234567","id":1,"code":"T01","name":"Tang 1","status":true}""", MvcJson)!;
        noOrder.Order.Should().BeNull("KHÔNG lặng lẽ thành 0");
        Validate(noOrder).Should().ContainSingle(e => e.MemberNames.Contains(nameof(EditFloorCommand.Order)) && e.ErrorMessage == "Thứ tự phải là số nguyên từ 0 đến 9999");

        var outOfRange = JsonConvert.DeserializeObject<EditFloorCommand>("""{"expectedUpdatedDate":"2026-01-02T03:04:05.1234567","id":1,"code":"T01","name":"Tang 1","order":10000,"status":true}""", MvcJson)!;
        Validate(outOfRange).Should().ContainSingle(e => e.ErrorMessage == "Thứ tự phải là số nguyên từ 0 đến 9999");

        var full = JsonConvert.DeserializeObject<EditFloorCommand>("""{"expectedUpdatedDate":"2026-01-02T03:04:05.1234567","id":5,"zoneId":99,"hotelId":7,"code":"  T05 ","name":" Tang 5 ","order":0,"status":false}""", MvcJson)!;
        Validate(full).Should().BeEmpty();
        (full.Code, full.Name, full.Order, full.Status).Should().Be(("T05", "Tang 5", 0, false), "Mã / Tên cắt khoảng trắng ở setter của lệnh; Status = false và biên 0 giữ nguyên");
        typeof(EditFloorCommand).GetProperty("ZoneId").Should().BeNull("lệnh Sửa KHÔNG có ZoneId — giá trị lạ bị bỏ qua (khu vực bất biến, R-02-03-2)");
        typeof(EditFloorCommand).GetProperty("HotelId").Should().BeNull("HotelId do máy chủ suy từ vai trò (A-83)");

        var mapper = PTCoreMapping.CreateMapper(new PmsMappingProfile());
        var existing = new FloorEntity { Id = 5, HotelId = 2, ZoneId = 3, Code = "T01", Name = "Tang 1", Order = 9, Status = true, CreatedUser = 9 };
        mapper.Map(full, existing);
        (existing.Code, existing.Name, existing.Order, existing.Status).Should().Be(("T05", "Tang 5", 0, false), "false và Thứ tự 0 không rơi về mặc định của entity");
        (existing.HotelId, existing.ZoneId, existing.CreatedUser).Should().Be((2, 3, 9), "HotelId, ZoneId và cột kiểm toán không bị lệnh đụng tới");

        var noZone = JsonConvert.DeserializeObject<CreateFloorCommand>("""{"code":"T01","name":"Tang 1","order":1}""", MvcJson)!;
        noZone.ZoneId.Should().BeNull("KHÔNG lặng lẽ thành khu vực 0");
        Validate(noZone).Should().ContainSingle(e => e.MemberNames.Contains(nameof(CreateFloorCommand.ZoneId)) && e.ErrorMessage == "Khu vực không được để trống");
        var zeroZone = JsonConvert.DeserializeObject<CreateFloorCommand>("""{"zoneId":0,"code":"T01","name":"Tang 1","order":1}""", MvcJson)!;
        Validate(zeroZone).Should().ContainSingle(e => e.MemberNames.Contains(nameof(CreateFloorCommand.ZoneId)));
        var noCreateOrder = JsonConvert.DeserializeObject<CreateFloorCommand>("""{"zoneId":3,"code":"T01","name":"Tang 1"}""", MvcJson)!;
        Validate(noCreateOrder).Should().ContainSingle(e => e.MemberNames.Contains(nameof(CreateFloorCommand.Order)));

        var create = JsonConvert.DeserializeObject<CreateFloorCommand>("""{"zoneId":3,"hotelId":7,"code":"T01","name":"Tang 1","order":1}""", MvcJson)!;
        Validate(create).Should().BeEmpty();
        create.Status.Should().BeTrue("mặc định bật CHỈ ở lệnh THÊM");
        var created = mapper.Map<FloorEntity>(create);
        (created.ZoneId, created.Code, created.Order, created.Status, created.HotelId).Should().Be((3, "T01", 1, true, 0), "HotelId do repository đặt, không do lệnh");
    }

    /// <summary>(A-140 C2) Lệnh Sửa thiếu <c>expectedUpdatedDate</c> ⇒ MVC từ chối dưới khoá <c>ExpectedUpdatedDate</c> (không mặc định); có mốc 7 chữ số lẻ ⇒ giải mã ĐÚNG tick (giao diện gửi lại NGUYÊN chuỗi — so bằng Ticks).</summary>
    [Fact]
    public void Sua_ThieuMocExpectedUpdatedDate_BiTuChoi_CoMocGiuDungTick()
    {
        var noStamp = JsonConvert.DeserializeObject<EditFloorCommand>("""{"id":1,"code":"T01","name":"Tang 1","order":1,"status":true}""", MvcJson)!;
        noStamp.ExpectedUpdatedDate.Should().BeNull();
        var error = Validate(noStamp).Should().ContainSingle().Subject;
        error.MemberNames.Should().Equal(nameof(EditFloorCommand.ExpectedUpdatedDate));
        error.ErrorMessage.Should().Be(CatalogEditStamp.ExpectedRequiredMessage);

        var stamped = JsonConvert.DeserializeObject<EditFloorCommand>("""{"expectedUpdatedDate":"2026-01-02T03:04:05.1234567","id":1,"code":"T01","name":"Tang 1","order":1,"status":true}""", MvcJson)!;
        Validate(stamped).Should().BeEmpty();
        stamped.ExpectedUpdatedDate!.Value.Ticks.Should().Be(new DateTime(2026, 1, 2, 3, 4, 5).AddTicks(1234567).Ticks);
    }
}
