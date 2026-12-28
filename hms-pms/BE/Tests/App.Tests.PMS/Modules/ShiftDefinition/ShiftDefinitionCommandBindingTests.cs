using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Application.Command;
using Newtonsoft.Json;
using PTCore.AspNetCore.ModelBinders;

namespace App.Tests.PMS.Modules.ShiftDefinition;

/// <summary>
/// NỐI DÂY lệnh với cấu hình JSON THẬT của host (<c>AddAppMvc</c>: Newtonsoft + <see cref="NonNullableDefaultsContractResolver"/>, múi giờ Local) rồi DataAnnotations như ModelState (lessons #13; R-10-09-15 / 16):
/// lệnh SỬA thiếu <c>order</c> / <c>expectedUpdatedDate</c> / <c>id</c> bị từ chối đúng trường (không lặng lẽ về 0 / bỏ khoá lạc quan); <c>confirmUsed</c> thiếu ⇒ <c>false</c>; Tên cắt khoảng trắng ở setter;
/// <c>ExpectedUpdatedDate</c> đi vòng JSON GIỮ NGUYÊN số tick (datetime2 chính xác 100 ns); <c>requestId</c> bắt buộc ≤ 64 ở cả bốn lệnh ghi.
/// </summary>
public sealed class ShiftDefinitionCommandBindingTests
{
    /// <summary>Cấu hình giải mã y hệt <c>AddAppMvc</c>: Newtonsoft, camelCase + <see cref="NonNullableDefaultsContractResolver"/>, bỏ vòng tham chiếu, múi giờ Local.</summary>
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

    [Fact]
    public void Sua_ThieuOrderHoacMocHoacId_BiTuChoiDungTruong_ConfirmUsedThieuLaFalse()
    {
        var noOrder = JsonConvert.DeserializeObject<EditShiftDefinitionCommand>("""{"id":1,"name":"A","startTime":"06:00","endTime":"14:00","expectedUpdatedDate":"2026-01-01T00:00:00","requestId":"R"}""", MvcJson)!;
        noOrder.Order.Should().BeNull("KHÔNG lặng lẽ thành 0");
        Validate(noOrder).Should().ContainSingle().Which.MemberNames.Should().Contain(nameof(EditShiftDefinitionCommand.Order));

        var noMark = JsonConvert.DeserializeObject<EditShiftDefinitionCommand>("""{"id":1,"name":"A","startTime":"06:00","endTime":"14:00","order":1,"requestId":"R"}""", MvcJson)!;
        noMark.ExpectedUpdatedDate.Should().BeNull("không bỏ khoá lạc quan");
        Validate(noMark).Should().ContainSingle().Which.MemberNames.Should().Contain(nameof(EditShiftDefinitionCommand.ExpectedUpdatedDate));

        var noId = JsonConvert.DeserializeObject<EditShiftDefinitionCommand>("""{"name":"A","startTime":"06:00","endTime":"14:00","order":1,"expectedUpdatedDate":"2026-01-01T00:00:00","requestId":"R"}""", MvcJson)!;
        Validate(noId).Should().ContainSingle().Which.MemberNames.Should().Contain(nameof(EditShiftDefinitionCommand.Id));

        var full = JsonConvert.DeserializeObject<EditShiftDefinitionCommand>("""{"id":5,"name":"  Ca sáng ","startTime":"06:00","endTime":"14:00","order":0,"expectedUpdatedDate":"2026-01-01T00:00:00","requestId":"R"}""", MvcJson)!;
        Validate(full).Should().BeEmpty("Order = 0 là giá trị hợp lệ");
        (full.Name, full.Order, full.ConfirmUsed).Should().Be(("Ca sáng", 0, false), "tên cắt khoảng trắng ở setter; ConfirmUsed thiếu ⇒ false (R-10-09-13)");

        var confirm = JsonConvert.DeserializeObject<EditShiftDefinitionCommand>("""{"id":5,"name":"A","startTime":"06:00","endTime":"14:00","order":1,"confirmUsed":true,"expectedUpdatedDate":"2026-01-01T00:00:00","requestId":"R"}""", MvcJson)!;
        confirm.ConfirmUsed.Should().BeTrue();
    }

    [Fact]
    public void Sua_NullTuongMinh_BiTuChoiNhuThieu()
    {
        var nullOrder = JsonConvert.DeserializeObject<EditShiftDefinitionCommand>("""{"id":1,"name":"A","startTime":"06:00","endTime":"14:00","order":null,"expectedUpdatedDate":"2026-01-01T00:00:00","requestId":"R"}""", MvcJson)!;
        Validate(nullOrder).Should().ContainSingle(e => e.MemberNames.Contains(nameof(EditShiftDefinitionCommand.Order)));
        var nullMark = JsonConvert.DeserializeObject<EditShiftDefinitionCommand>("""{"id":1,"name":"A","startTime":"06:00","endTime":"14:00","order":1,"expectedUpdatedDate":null,"requestId":"R"}""", MvcJson)!;
        Validate(nullMark).Should().ContainSingle(e => e.MemberNames.Contains(nameof(EditShiftDefinitionCommand.ExpectedUpdatedDate)));
    }

    [Fact]
    public void MocExpectedUpdatedDate_DiVongJson_GiuNguyenTick()
    {
        var stamp = new DateTime(2026, 3, 4, 5, 6, 7, DateTimeKind.Unspecified).AddTicks(1234567);   // kiểu như giá trị đọc từ datetime2

        var json = JsonConvert.SerializeObject(new { id = 1, name = "A", startTime = "06:00", endTime = "14:00", order = 1, expectedUpdatedDate = stamp, requestId = "R" }, MvcJson);
        var command = JsonConvert.DeserializeObject<EditShiftDefinitionCommand>(json, MvcJson)!;

        command.ExpectedUpdatedDate!.Value.Ticks.Should().Be(stamp.Ticks, "máy chủ so ĐÚNG tick: giá trị Local sau giải mã phải cùng tick với giá trị đã gửi ra (decisions #16)");
    }

    [Fact]
    public void Them_ThieuGioHoacRequestId_BiTuChoi_ThuTuBoTrongDuoc_TenCatKhoangTrang()
    {
        var create = JsonConvert.DeserializeObject<CreateShiftDefinitionCommand>("""{"name":"  Ca dem ","startTime":"22:00","endTime":"06:00","requestId":"R-1"}""", MvcJson)!;
        Validate(create).Should().BeEmpty("Order bỏ trống hợp lệ ở lệnh THÊM (máy chủ đặt max + 1)");
        (create.Name, create.Order).Should().Be(("Ca dem", null));

        var noTimes = JsonConvert.DeserializeObject<CreateShiftDefinitionCommand>("""{"name":"A","requestId":"R-1"}""", MvcJson)!;
        Validate(noTimes).Select(e => e.MemberNames.Single()).Should().BeEquivalentTo([nameof(CreateShiftDefinitionCommand.StartTime), nameof(CreateShiftDefinitionCommand.EndTime)]);
        Validate(noTimes).Select(e => e.ErrorMessage).Distinct().Should().Equal(["Giờ phải từ 00:00 đến 23:59."]);

        var noRequest = JsonConvert.DeserializeObject<CreateShiftDefinitionCommand>("""{"name":"A","startTime":"06:00","endTime":"14:00"}""", MvcJson)!;
        Validate(noRequest).Should().ContainSingle().Which.MemberNames.Should().Contain(nameof(CreateShiftDefinitionCommand.RequestId));

        var longRequest = new CreateShiftDefinitionCommand { Name = "A", StartTime = "06:00", EndTime = "14:00", RequestId = new string('r', 65) };
        Validate(longRequest).Should().ContainSingle().Which.ErrorMessage.Should().Be("Mã yêu cầu tối đa 64 ký tự");

        var badOrder = new CreateShiftDefinitionCommand { Name = "A", StartTime = "06:00", EndTime = "14:00", Order = 10000, RequestId = "R" };
        Validate(badOrder).Should().ContainSingle().Which.ErrorMessage.Should().Be("Thứ tự phải là số nguyên từ 0 đến 9999.");

        var longName = new CreateShiftDefinitionCommand { Name = new string('n', 101), StartTime = "06:00", EndTime = "14:00", RequestId = "R" };
        Validate(longName).Should().ContainSingle().Which.ErrorMessage.Should().Be("Tên ca từ 1 đến 100 ký tự.");
    }

    [Fact]
    public void NgungDungDungLai_LenhChiMangCoXacNhan_ThieuIdHoacMocHoacRequestId_BiTuChoi()
    {
        typeof(SetShiftDefinitionActiveCommand).GetProperties().Where(p => p.PropertyType == typeof(bool)).Select(p => p.Name).Should().Equal([nameof(SetShiftDefinitionActiveCommand.ConfirmUsed)],
            "hướng đổi do ENDPOINT quyết định — cờ bool bị bỏ trường sẽ lặng lẽ đảo trạng thái (lessons #13); riêng ConfirmUsed bị bỏ trường chỉ làm máy chủ HỎI LẠI (R-10-09-24)");
        JsonConvert.DeserializeObject<SetShiftDefinitionActiveCommand>("{}", MvcJson)!.ConfirmUsed.Should().BeFalse("thiếu cờ = chưa xác nhận");

        var empty = JsonConvert.DeserializeObject<SetShiftDefinitionActiveCommand>("{}", MvcJson)!;

        Validate(empty).Select(e => e.MemberNames.Single()).Should().BeEquivalentTo(
            [nameof(SetShiftDefinitionActiveCommand.Id), nameof(SetShiftDefinitionActiveCommand.ExpectedUpdatedDate), nameof(SetShiftDefinitionActiveCommand.RequestId)]);
    }
}
