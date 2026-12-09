using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using Newtonsoft.Json;
using PTCore.Application.Mapping;
using PTCore.AspNetCore.ModelBinders;
using ZoneEntity = App.Modules.PMS.Domain.Zone;

namespace App.Tests.PMS.Modules.Zone;

/// <summary>
/// Khóa luật «mặc định chỉ khi THÊM» (R-02-02-7, R-02-02-15; generate-module.md «Tập trường lệnh»): lệnh SỬA khu vực KHÔNG được lặng lẽ bật lại khu vực đang Ngừng sử dụng hay đổi Loại khi client gọi API thẳng mà bỏ trường <c>status</c> / <c>type</c>.
/// Giải mã JSON bằng ĐÚNG cấu hình MVC của host (<c>AddAppMvc</c>: Newtonsoft + <see cref="NonNullableDefaultsContractResolver"/>) rồi kiểm DataAnnotations như bộ kiểm ModelState — thiếu hoặc <c>null</c> phải bị từ chối đúng trường;
/// ánh xạ lệnh Sửa → entity giữ ĐÚNG <c>Status</c> / <c>Type</c> (kể cả <c>false</c>) và không đụng <c>HotelId</c> / cột kiểm toán; lệnh Thêm mặc định Loại = Khác, Trạng thái = bật.
/// </summary>
public sealed class ZoneCommandBindingTests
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

    /// <summary>JSON Sửa thiếu (hoặc <c>null</c>) <c>status</c> / <c>type</c> ⇒ giữ <c>null</c> và bị từ chối đúng trường; đủ cả hai (kể cả <c>false</c> / Hotel = 0) ⇒ hợp lệ; ánh xạ sang entity giữ đúng giá trị; lệnh Thêm mặc định Khác + bật.</summary>
    [Fact]
    public void Sua_ThieuStatusHoacType_BiTuChoi_AnhXaGiuDungStatusVaType_ThemMacDinhKhacVaBat()
    {
        var noStatus = JsonConvert.DeserializeObject<EditZoneCommand>("""{"expectedUpdatedDate":"2026-01-02T03:04:05.1234567","id":1,"code":"KV01","name":"Khu A","type":0}""", MvcJson)!;
        noStatus.Status.Should().BeNull("KHÔNG lặng lẽ thành true / false");
        var statusError = Validate(noStatus).Should().ContainSingle().Subject;
        statusError.MemberNames.Should().Contain(nameof(EditZoneCommand.Status));
        statusError.ErrorMessage.Should().Be("Trạng thái không được để trống");

        var nullStatus = JsonConvert.DeserializeObject<EditZoneCommand>("""{"expectedUpdatedDate":"2026-01-02T03:04:05.1234567","id":1,"code":"KV01","name":"Khu A","type":0,"status":null}""", MvcJson)!;
        Validate(nullStatus).Should().ContainSingle(e => e.MemberNames.Contains(nameof(EditZoneCommand.Status)));

        var noType = JsonConvert.DeserializeObject<EditZoneCommand>("""{"expectedUpdatedDate":"2026-01-02T03:04:05.1234567","id":1,"code":"KV01","name":"Khu A","status":true}""", MvcJson)!;
        noType.Type.Should().BeNull("KHÔNG lặng lẽ thành Hotel (= 0, mặc định của enum)");
        var typeError = Validate(noType).Should().ContainSingle().Subject;
        typeError.MemberNames.Should().Contain(nameof(EditZoneCommand.Type));
        typeError.ErrorMessage.Should().Be("Loại khu vực không được để trống");

        var full = JsonConvert.DeserializeObject<EditZoneCommand>("""{"expectedUpdatedDate":"2026-01-02T03:04:05.1234567","id":5,"code":"  KV02 ","name":" Khu B ","type":1,"status":false}""", MvcJson)!;
        Validate(full).Should().BeEmpty();
        (full.Code, full.Name, full.Type, full.Status).Should().Be(("KV02", "Khu B", EZoneType.Kitchen, false), "Mã / Tên cắt khoảng trắng ở setter; Status = false giữ nguyên");

        var mapper = PTCoreMapping.CreateMapper(new PmsMappingProfile());
        var existing = new ZoneEntity { Id = 5, HotelId = 2, Code = "KV01", Name = "Khu A", Type = EZoneType.Hotel, Status = true, CreatedUser = 9 };
        mapper.Map(full, existing);
        (existing.Code, existing.Name, existing.Type, existing.Status).Should().Be(("KV02", "Khu B", EZoneType.Kitchen, false), "false không rơi về mặc định true của entity");
        (existing.HotelId, existing.CreatedUser).Should().Be((2, 9), "HotelId và cột kiểm toán không bị lệnh đụng tới");

        var create = JsonConvert.DeserializeObject<CreateZoneCommand>("""{"code":"KV03","name":"Khu C"}""", MvcJson)!;
        Validate(create).Should().BeEmpty();
        (create.Type, create.Status).Should().Be((EZoneType.Other, true), "mặc định Khác + bật CHỈ ở lệnh THÊM");
    }

    /// <summary>(A-140 C2) Lệnh Sửa thiếu <c>expectedUpdatedDate</c> ⇒ MVC từ chối dưới khoá <c>ExpectedUpdatedDate</c> (không mặc định); có mốc 7 chữ số lẻ ⇒ giải mã ĐÚNG tick (giao diện gửi lại NGUYÊN chuỗi — so bằng Ticks).</summary>
    [Fact]
    public void Sua_ThieuMocExpectedUpdatedDate_BiTuChoi_CoMocGiuDungTick()
    {
        var noStamp = JsonConvert.DeserializeObject<EditZoneCommand>("""{"id":1,"code":"KV01","name":"Khu A","type":0,"status":true}""", MvcJson)!;
        noStamp.ExpectedUpdatedDate.Should().BeNull();
        var error = Validate(noStamp).Should().ContainSingle().Subject;
        error.MemberNames.Should().Equal(nameof(EditZoneCommand.ExpectedUpdatedDate));
        error.ErrorMessage.Should().Be(CatalogEditStamp.ExpectedRequiredMessage);

        var stamped = JsonConvert.DeserializeObject<EditZoneCommand>("""{"expectedUpdatedDate":"2026-01-02T03:04:05.1234567","id":1,"code":"KV01","name":"Khu A","type":0,"status":true}""", MvcJson)!;
        Validate(stamped).Should().BeEmpty();
        stamped.ExpectedUpdatedDate!.Value.Ticks.Should().Be(new DateTime(2026, 1, 2, 3, 4, 5).AddTicks(1234567).Ticks);
    }
}
