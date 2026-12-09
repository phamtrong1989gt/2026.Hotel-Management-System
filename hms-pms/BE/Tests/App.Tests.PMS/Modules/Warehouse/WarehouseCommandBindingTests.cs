using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using Newtonsoft.Json;
using PTCore.Application.Mapping;
using PTCore.AspNetCore.ModelBinders;
using WarehouseEntity = App.Modules.PMS.Domain.Warehouse;

namespace App.Tests.PMS.Modules.Warehouse;

/// <summary>
/// Khóa luật «mặc định chỉ khi THÊM» (R-02-16-10, R-02-16-13; generate-module.md «Tập trường lệnh»): lệnh SỬA kho KHÔNG được lặng lẽ bật lại kho đang Ngừng sử dụng khi client gọi API thẳng mà bỏ trường <c>isActive</c>.
/// Giải mã JSON bằng ĐÚNG cấu hình MVC của host (<c>AddAppMvc</c>: Newtonsoft + <see cref="NonNullableDefaultsContractResolver"/>) rồi kiểm DataAnnotations như bộ kiểm ModelState — thiếu hoặc <c>null</c> phải bị từ chối đúng trường;
/// ánh xạ lệnh Sửa → entity giữ ĐÚNG <c>IsActive</c> (kể cả <c>false</c>) và không đụng <c>HotelId</c> / cột kiểm toán; lệnh Thêm mặc định bật và KHÔNG có <c>HotelId</c> (khách sạn suy từ vai trò — A-83).
/// </summary>
public sealed class WarehouseCommandBindingTests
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

    /// <summary>JSON Sửa thiếu (hoặc <c>null</c>) <c>isActive</c> ⇒ giữ <c>null</c> và bị từ chối đúng trường; đủ (kể cả <c>false</c>) ⇒ hợp lệ, Mã / Tên cắt khoảng trắng; ánh xạ sang entity giữ đúng <c>IsActive = false</c> và không đụng HotelId / audit; lệnh Thêm mặc định bật.</summary>
    [Fact]
    public void Sua_ThieuIsActive_BiTuChoi_AnhXaGiuDungFalse_ThemMacDinhBat_KhongCoHotelId()
    {
        var noActive = JsonConvert.DeserializeObject<EditWarehouseCommand>("""{"id":1,"expectedUpdatedDate":"2026-01-01T00:00:00","code":"KHO01","name":"Kho A"}""", MvcJson)!;
        noActive.IsActive.Should().BeNull("KHÔNG lặng lẽ thành true / false");
        var activeError = Validate(noActive).Should().ContainSingle().Subject;
        activeError.MemberNames.Should().Contain(nameof(EditWarehouseCommand.IsActive));
        activeError.ErrorMessage.Should().Be("Trạng thái không được để trống");

        var nullActive = JsonConvert.DeserializeObject<EditWarehouseCommand>("""{"id":1,"expectedUpdatedDate":"2026-01-01T00:00:00","code":"KHO01","name":"Kho A","isActive":null}""", MvcJson)!;
        Validate(nullActive).Should().ContainSingle(e => e.MemberNames.Contains(nameof(EditWarehouseCommand.IsActive)));

        var full = JsonConvert.DeserializeObject<EditWarehouseCommand>("""{"id":5,"expectedUpdatedDate":"2026-01-01T00:00:00","code":"  KHO02 ","name":" Kho B ","isActive":false}""", MvcJson)!;
        Validate(full).Should().BeEmpty();
        (full.Code, full.Name, full.IsActive).Should().Be(("KHO02", "Kho B", false), "Mã / Tên cắt khoảng trắng ở setter; IsActive = false giữ nguyên");

        var noStamp = JsonConvert.DeserializeObject<EditWarehouseCommand>("""{"id":5,"code":"KHO02","name":"Kho B","isActive":false}""", MvcJson)!;
        noStamp.ExpectedUpdatedDate.Should().BeNull();
        Validate(noStamp).Should().ContainSingle(e => e.MemberNames.Contains(nameof(EditWarehouseCommand.ExpectedUpdatedDate)))
            .Which.ErrorMessage.Should().Be(App.Modules.PMS.Application.CatalogEditStamp.ExpectedRequiredMessage, "thiếu mốc khoá lạc quan ⇒ từ chối, không ghi đè mù (A-140 C2)");

        var mapper = PTCoreMapping.CreateMapper(new PmsMappingProfile());
        var existing = new WarehouseEntity { Id = 5, HotelId = 2, Code = "KHO01", Name = "Kho A", IsActive = true, CreatedUser = 9 };
        mapper.Map(full, existing);
        (existing.Code, existing.Name, existing.IsActive).Should().Be(("KHO02", "Kho B", false), "false không rơi về mặc định true của entity");
        (existing.HotelId, existing.CreatedUser).Should().Be((2, 9), "HotelId và cột kiểm toán không bị lệnh đụng tới");

        var create = JsonConvert.DeserializeObject<CreateWarehouseCommand>("""{"code":"KHO03","name":"Kho C","hotelId":99}""", MvcJson)!;
        Validate(create).Should().BeEmpty();
        create.IsActive.Should().BeTrue("mặc định bật CHỈ ở lệnh THÊM");
        typeof(CreateWarehouseCommand).GetProperty("HotelId").Should().BeNull("HotelId KHÔNG có trong lệnh Thêm — máy chủ suy từ vai trò (A-83)");
        typeof(EditWarehouseCommand).GetProperty("HotelId").Should().BeNull("HotelId KHÔNG có trong lệnh Sửa");
        var created = mapper.Map<WarehouseEntity>(create);
        created.HotelId.Should().Be(0, "HotelId do repository có phạm vi gán lúc thêm, không lấy từ lệnh");
    }

    /// <summary>Độ dài + bắt buộc ở lệnh (đường API qua MVC): Mã > 50 / Tên > 200 / trống bị từ chối kèm câu của F-02-16; độ dài đếm SAU khi cắt khoảng trắng.</summary>
    [Fact]
    public void Them_MaTenTrongHoacQuaDai_BiTuChoi_BienHopLe()
    {
        Validate(new CreateWarehouseCommand { Code = "  ", Name = "Kho A" }).Should().ContainSingle().Which.ErrorMessage.Should().Be("Mã không được để trống");
        Validate(new CreateWarehouseCommand { Code = "KHO01", Name = "" }).Should().ContainSingle().Which.ErrorMessage.Should().Be("Tên không được để trống");
        Validate(new CreateWarehouseCommand { Code = new string('K', 51), Name = "Kho A" }).Should().ContainSingle().Which.ErrorMessage.Should().Be("Mã tối đa 50 ký tự");
        Validate(new CreateWarehouseCommand { Code = "KHO01", Name = new string('T', 201) }).Should().ContainSingle().Which.ErrorMessage.Should().Be("Tên tối đa 200 ký tự");
        Validate(new CreateWarehouseCommand { Code = " " + new string('K', 50) + " ", Name = " " + new string('T', 200) + " " }).Should().BeEmpty("độ dài tính sau khi cắt khoảng trắng");
    }
}
