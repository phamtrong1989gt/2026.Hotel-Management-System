using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using Newtonsoft.Json;
using PTCore.Application.Mapping;
using PTCore.AspNetCore.ModelBinders;
using PartnerGroupEntity = App.Modules.PMS.Domain.PartnerGroup;

namespace App.Tests.PMS.Modules.PartnerGroup;

/// <summary>
/// Khóa luật «mặc định chỉ khi THÊM» (R-03-01-10, R-03-01-16; lessons #13): lệnh SỬA nhóm đối tác KHÔNG được lặng lẽ tắt cờ Nhóm OTA hay BẬT LẠI nhóm đang Ngừng sử dụng khi client gọi API thẳng mà bỏ trường <c>isOta</c> / <c>status</c>.
/// Giải mã JSON bằng ĐÚNG cấu hình MVC của host (<c>AddAppMvc</c>: Newtonsoft + <see cref="NonNullableDefaultsContractResolver"/>) rồi kiểm DataAnnotations như bộ kiểm ModelState — thiếu hoặc <c>null</c> phải bị từ chối đúng trường; ánh xạ lệnh → entity giữ ĐÚNG
/// giá trị (kể cả <c>false</c>) và KHÔNG BAO GIỜ ghi <c>HotelId</c> từ lệnh (mass-assignment) / đụng cột kiểm toán; lệnh Thêm mặc định không OTA + bật.
/// </summary>
public sealed class PartnerGroupCommandBindingTests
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

    /// <summary>JSON Sửa thiếu (hoặc <c>null</c>) <c>isOta</c> / <c>status</c> ⇒ giữ <c>null</c> và bị từ chối đúng trường; đủ cả hai (kể cả <c>false</c>) ⇒ hợp lệ; Mã / Tên cắt khoảng trắng; lệnh Thêm mặc định không OTA + bật.</summary>
    [Fact]
    public void Sua_ThieuIsOtaHoacStatus_BiTuChoi_ThemMacDinhKhongOtaVaBat()
    {
        var noOta = JsonConvert.DeserializeObject<EditPartnerGroupCommand>("""{"id":1,"expectedUpdatedDate":"2026-01-01T00:00:00","code":"OTA","name":"Khach OTA","status":true}""", MvcJson)!;
        noOta.IsOta.Should().BeNull("KHÔNG lặng lẽ thành false");
        var otaError = Validate(noOta).Should().ContainSingle().Subject;
        otaError.MemberNames.Should().Contain(nameof(EditPartnerGroupCommand.IsOta));
        otaError.ErrorMessage.Should().Be("Nhóm OTA không được để trống");

        var noStatus = JsonConvert.DeserializeObject<EditPartnerGroupCommand>("""{"id":1,"expectedUpdatedDate":"2026-01-01T00:00:00","code":"OTA","name":"Khach OTA","isOta":true}""", MvcJson)!;
        noStatus.Status.Should().BeNull("KHÔNG lặng lẽ thành true / false");
        var statusError = Validate(noStatus).Should().ContainSingle().Subject;
        statusError.MemberNames.Should().Contain(nameof(EditPartnerGroupCommand.Status));
        statusError.ErrorMessage.Should().Be("Trạng thái không được để trống");

        var nullBoth = JsonConvert.DeserializeObject<EditPartnerGroupCommand>("""{"id":1,"expectedUpdatedDate":"2026-01-01T00:00:00","code":"OTA","name":"Khach OTA","isOta":null,"status":null}""", MvcJson)!;
        Validate(nullBoth).Should().HaveCount(2);

        var full = JsonConvert.DeserializeObject<EditPartnerGroupCommand>("""{"id":5,"expectedUpdatedDate":"2026-01-01T00:00:00","code":"  DAI_LY ","name":" Dai ly ","isOta":false,"status":false}""", MvcJson)!;
        Validate(full).Should().BeEmpty();
        (full.Code, full.Name, full.IsOta, full.Status).Should().Be(("DAI_LY", "Dai ly", false, false), "Mã / Tên cắt khoảng trắng ở setter; false giữ nguyên");

        var noStamp = JsonConvert.DeserializeObject<EditPartnerGroupCommand>("""{"id":5,"code":"DAI_LY","name":"Dai ly","isOta":false,"status":false}""", MvcJson)!;
        noStamp.ExpectedUpdatedDate.Should().BeNull();
        Validate(noStamp).Should().ContainSingle(e => e.MemberNames.Contains(nameof(EditPartnerGroupCommand.ExpectedUpdatedDate)))
            .Which.ErrorMessage.Should().Be(App.Modules.PMS.Application.CatalogEditStamp.ExpectedRequiredMessage, "thiếu mốc khoá lạc quan ⇒ từ chối, không ghi đè mù (A-140 C2)");

        var create = JsonConvert.DeserializeObject<CreatePartnerGroupCommand>("""{"code":"KHACH_LE","name":"Khach le"}""", MvcJson)!;
        Validate(create).Should().BeEmpty();
        (create.IsOta, create.Status, create.HotelId).Should().Be((false, true, null), "mặc định không OTA + bật CHỈ ở lệnh THÊM; HotelId trống = khách sạn của vai trò");
    }

    /// <summary>Ánh xạ lệnh Sửa → entity giữ ĐÚNG <c>IsOta</c> / <c>Status</c> (kể cả false) và KHÔNG ghi <c>HotelId</c> từ lệnh (mang 99 vẫn không đổi) hay cột kiểm toán; ánh xạ lệnh Thêm → entity cũng KHÔNG ghi <c>HotelId</c>.</summary>
    [Fact]
    public void AnhXa_KhongGhiHotelIdTuLenh_GiuDungCoFalse()
    {
        var mapper = PTCoreMapping.CreateMapper(new PmsMappingProfile());
        var edit = JsonConvert.DeserializeObject<EditPartnerGroupCommand>("""{"id":5,"expectedUpdatedDate":"2026-01-01T00:00:00","hotelId":99,"code":"DAI_LY","name":"Dai ly","isOta":false,"status":false}""", MvcJson)!;
        edit.HotelId.Should().Be(99, "lệnh mang HotelId — dịch vụ đối chiếu (403), mapper không ghi");

        var existing = new PartnerGroupEntity { Id = 5, HotelId = 2, Code = "OTA", Name = "Khach OTA", IsOta = true, Status = true, CreatedUser = 9 };
        mapper.Map(edit, existing);
        (existing.Code, existing.Name, existing.IsOta, existing.Status).Should().Be(("DAI_LY", "Dai ly", false, false), "false không rơi về mặc định của entity");
        (existing.HotelId, existing.CreatedUser).Should().Be((2, 9), "HotelId và cột kiểm toán không bị lệnh đụng tới");

        var create = JsonConvert.DeserializeObject<CreatePartnerGroupCommand>("""{"hotelId":99,"code":"OTA","name":"Khach OTA","isOta":true}""", MvcJson)!;
        var entity = mapper.Map<PartnerGroupEntity>(create);
        (entity.HotelId, entity.IsOta, entity.Status).Should().Be((0, true, true), "HotelId do repository có phạm vi gán, KHÔNG lấy từ lệnh");
    }
}
