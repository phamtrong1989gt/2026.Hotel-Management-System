using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using Newtonsoft.Json;
using PTCore.Application.Mapping;
using PTCore.AspNetCore.ModelBinders;
using AdvancedNoteEntity = App.Modules.PMS.Domain.AdvancedNote;

namespace App.Tests.PMS.Modules.AdvancedNote;

/// <summary>
/// Khóa luật «mặc định chỉ khi THÊM» (R-01-05-7; generate-module «Tập trường lệnh»): lệnh SỬA ghi chú nâng cao KHÔNG được lặng lẽ BẬT LẠI ghi chú đang Ngừng sử dụng khi client gọi API thẳng mà bỏ trường <c>status</c>.
/// Giải mã JSON bằng ĐÚNG cấu hình MVC của host (<c>AddAppMvc</c>: Newtonsoft + <see cref="NonNullableDefaultsContractResolver"/>) rồi kiểm DataAnnotations như bộ kiểm ModelState — thiếu hoặc <c>null</c> phải bị từ chối đúng trường;
/// Loại trống là HỢP LỆ (= «Chưa phân loại», R-01-05-10); ánh xạ lệnh Sửa → entity giữ ĐÚNG <c>Status</c> (kể cả <c>false</c>) và <c>Type</c> (kể cả null) mà không đụng cột kiểm toán; lệnh Thêm mặc định bật + Loại trống; Mã / Tên cắt khoảng trắng ở setter.
/// </summary>
public sealed class AdvancedNoteCommandBindingTests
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

    /// <summary>JSON Sửa thiếu (hoặc <c>null</c>) <c>status</c> ⇒ giữ <c>null</c> và bị từ chối đúng trường; đủ (kể cả <c>false</c>, Loại trống) ⇒ hợp lệ; ánh xạ sang entity giữ đúng giá trị; lệnh Thêm mặc định bật + Loại trống; sai tập ký tự của Mã bị từ chối.</summary>
    [Fact]
    public void Sua_ThieuStatus_BiTuChoi_LoaiTrongHopLe_AnhXaGiuDungStatusVaType_ThemMacDinhBatVaLoaiTrong()
    {
        var noStatus = JsonConvert.DeserializeObject<EditAdvancedNoteCommand>("""{"id":1,"expectedUpdatedDate":"2026-12-01T10:00:00.1234567","code":"GN01","name":"Phòng hướng biển"}""", MvcJson)!;
        noStatus.Status.Should().BeNull("KHÔNG lặng lẽ thành true / false");
        var statusError = Validate(noStatus).Should().ContainSingle().Subject;
        statusError.MemberNames.Should().Contain(nameof(EditAdvancedNoteCommand.Status));
        statusError.ErrorMessage.Should().Be("Trạng thái không được để trống");

        var nullStatus = JsonConvert.DeserializeObject<EditAdvancedNoteCommand>("""{"id":1,"expectedUpdatedDate":"2026-12-01T10:00:00.1234567","code":"GN01","name":"Phòng hướng biển","status":null}""", MvcJson)!;
        Validate(nullStatus).Should().ContainSingle(e => e.MemberNames.Contains(nameof(EditAdvancedNoteCommand.Status)));

        var full = JsonConvert.DeserializeObject<EditAdvancedNoteCommand>("""{"id":5,"expectedUpdatedDate":"2026-12-01T10:00:00.1234567","code":"  GN02 ","name":" Cần dọn kỹ ","type":null,"status":false}""", MvcJson)!;
        Validate(full).Should().BeEmpty("Loại trống hợp lệ");
        (full.Code, full.Name, full.Type, full.Status).Should().Be(("GN02", "Cần dọn kỹ", null, false), "Mã / Tên cắt khoảng trắng ở setter; Status = false giữ nguyên");

        var mapper = PTCoreMapping.CreateMapper(new PmsMappingProfile());
        var existing = new AdvancedNoteEntity { Id = 5, Code = "GN01", Name = "Phòng hướng biển", Type = EAdvancedNoteType.GuestFacing, Status = true, CreatedUser = 9 };
        mapper.Map(full, existing);
        (existing.Code, existing.Name, existing.Type, existing.Status).Should().Be(("GN02", "Cần dọn kỹ", null, false), "false không rơi về mặc định true của entity; Loại trống ghi đè NULL");
        existing.CreatedUser.Should().Be(9, "cột kiểm toán không bị lệnh đụng tới");

        var create = JsonConvert.DeserializeObject<CreateAdvancedNoteCommand>("""{"code":"GN03","name":"Yên tĩnh"}""", MvcJson)!;
        Validate(create).Should().BeEmpty();
        (create.Type, create.Status).Should().Be((null, true), "Loại trống + bật CHỈ ở lệnh THÊM");

        var badCode = JsonConvert.DeserializeObject<CreateAdvancedNoteCommand>("""{"code":"GN 03","name":"Yên tĩnh","type":1}""", MvcJson)!;
        var codeError = Validate(badCode).Should().ContainSingle().Subject;
        codeError.ErrorMessage.Should().Be("Mã chỉ gồm chữ không dấu, chữ số, gạch dưới và gạch nối");
        badCode.Type.Should().Be(EAdvancedNoteType.InternalOnly);
    }
}
