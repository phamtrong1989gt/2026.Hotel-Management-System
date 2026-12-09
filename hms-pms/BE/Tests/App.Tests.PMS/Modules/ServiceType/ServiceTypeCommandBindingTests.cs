using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using Newtonsoft.Json;
using PTCore.Application.Mapping;
using PTCore.AspNetCore.ModelBinders;
using ServiceTypeEntity = App.Modules.PMS.Domain.ServiceType;

namespace App.Tests.PMS.Modules.ServiceType;

/// <summary>
/// Khóa luật «chọn Có / Không, KHÔNG điền sẵn» của lệnh Thêm / Sửa loại dịch vụ (R-02-09-8/9, prep-prompt dev chốt 2026-11-22): host dùng Newtonsoft nên kiểu không-null bị client bỏ trường sẽ lặng lẽ thành 0 / <c>false</c>. Giải mã JSON bằng ĐÚNG cấu hình MVC của host
/// (<c>AddAppMvc</c>: Newtonsoft + <see cref="NonNullableDefaultsContractResolver"/>) rồi kiểm DataAnnotations + <c>IValidatableObject</c> như bộ kiểm ModelState của MVC — Bản chất / Gắn phòng / Trạng thái thiếu hoặc <c>null</c> phải bị từ chối đúng trường;
/// lệnh hợp lệ ánh xạ sang entity giữ ĐÚNG giá trị (kể cả <c>PaymentKind = null</c> khi đổi sang Doanh thu).
/// </summary>
public sealed class ServiceTypeCommandBindingTests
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

    /// <summary>JSON Thêm KHÔNG có (hoặc <c>null</c>) Bản chất / Gắn phòng ⇒ giữ <c>null</c> (không rơi về 0 / <c>false</c>) và bị từ chối đúng trường.</summary>
    [Theory]
    [InlineData("""{"code":"PHONG","name":"Phòng","requireRoom":true}""", "Nature", "Bản chất không được để trống")]
    [InlineData("""{"code":"PHONG","name":"Phòng","nature":0}""", "RequireRoom", "Gắn phòng không được để trống")]
    [InlineData("""{"code":"PHONG","name":"Phòng","nature":0,"requireRoom":null}""", "RequireRoom", "Gắn phòng không được để trống")]
    public void Them_ThieuBanChatHoacGanPhong_BiTuChoi_KhongRoiVeMacDinh(string json, string field, string message)
    {
        var command = JsonConvert.DeserializeObject<CreateServiceTypeCommand>(json, MvcJson)!;

        var error = Validate(command).Should().ContainSingle().Subject;
        error.MemberNames.Should().Contain(field);
        error.ErrorMessage.Should().Be(message);
        (field == "Nature" ? command.Nature is null : command.RequireRoom is null).Should().BeTrue("KHÔNG lặng lẽ thành 0 / false");
    }

    /// <summary>JSON Sửa KHÔNG có <c>status</c> / <c>requireRoom</c> ⇒ bị từ chối (lệnh Sửa không được lặng lẽ bật lại hay đổi Gắn phòng).</summary>
    [Theory]
    [InlineData("""{"expectedUpdatedDate":"2026-01-02T03:04:05.1234567","id":1,"code":"PHONG","name":"Phòng","nature":0,"requireRoom":true}""", "Status", "Trạng thái không được để trống")]
    [InlineData("""{"expectedUpdatedDate":"2026-01-02T03:04:05.1234567","id":1,"code":"PHONG","name":"Phòng","nature":0,"status":true}""", "RequireRoom", "Gắn phòng không được để trống")]
    public void Sua_ThieuTrangThaiHoacGanPhong_BiTuChoi(string json, string field, string message)
    {
        var command = JsonConvert.DeserializeObject<EditServiceTypeCommand>(json, MvcJson)!;

        var error = Validate(command).Should().ContainSingle().Subject;
        error.MemberNames.Should().Contain(field);
        error.ErrorMessage.Should().Be(message);
    }

    /// <summary>Lệnh Thêm Thanh toán hợp lệ giải mã đúng (số nguyên → enum, Mã cắt khoảng trắng, Trạng thái mặc định bật khi THÊM); Bản chất ngoài {0, 1} bị từ chối.</summary>
    [Fact]
    public void Them_HopLe_GiaiMaDung_VaBanChatNgoaiMienBiTuChoi()
    {
        var ok = JsonConvert.DeserializeObject<CreateServiceTypeCommand>("""{"code":"  TIENMAT ","name":" Tiền mặt ","nature":1,"requireRoom":false,"paymentKind":3}""", MvcJson)!;
        Validate(ok).Should().BeEmpty();
        (ok.Code, ok.Name, ok.Nature, ok.RequireRoom, ok.PaymentKind, ok.Status).Should().Be(("TIENMAT", "Tiền mặt", EServiceTypeNature.Payment, false, EServiceTypePaymentKind.Receivable, true));

        var bad = JsonConvert.DeserializeObject<CreateServiceTypeCommand>("""{"code":"X","name":"X","nature":2,"requireRoom":true}""", MvcJson)!;
        Validate(bad).Should().ContainSingle(e => e.ErrorMessage == "Bản chất không hợp lệ" && e.MemberNames.Contains("Nature"));
    }

    /// <summary>Ánh xạ lệnh Sửa → entity giữ ĐÚNG giá trị: <c>false</c> không rơi về mặc định <c>true</c>; đổi sang Doanh thu GHI ĐÈ <c>PaymentKind</c> thành <c>null</c>; <c>HotelId</c> và cột kiểm toán không bị đụng.</summary>
    [Fact]
    public void AnhXa_LenhSuaSangEntity_GiuDungGiaTri_PaymentKindNullGhiDe_HotelIdNguyen()
    {
        var mapper = PTCoreMapping.CreateMapper(new PmsMappingProfile());
        var existing = new ServiceTypeEntity { Id = 5, HotelId = 2, Code = "TM", Name = "Tien mat", Nature = EServiceTypeNature.Payment, RequireRoom = false, PaymentKind = EServiceTypePaymentKind.Deposit, Status = true, CreatedUser = 9 };
        var command = new EditServiceTypeCommand { Id = 5, Code = "PHONG", Name = "Phong", Nature = EServiceTypeNature.Revenue, RequireRoom = true, PaymentKind = null, Status = false };

        mapper.Map(command, existing);

        (existing.Code, existing.Name, existing.Nature, existing.RequireRoom, existing.PaymentKind, existing.Status).Should().Be(("PHONG", "Phong", EServiceTypeNature.Revenue, true, null, false));
        (existing.Id, existing.HotelId, existing.CreatedUser).Should().Be((5, 2, 9));
    }

    /// <summary>(A-140 C2) Lệnh Sửa thiếu <c>expectedUpdatedDate</c> ⇒ MVC từ chối dưới khoá <c>ExpectedUpdatedDate</c> (không mặc định); có mốc 7 chữ số lẻ ⇒ giải mã ĐÚNG tick (giao diện gửi lại NGUYÊN chuỗi — so bằng Ticks).</summary>
    [Fact]
    public void Sua_ThieuMocExpectedUpdatedDate_BiTuChoi_CoMocGiuDungTick()
    {
        var noStamp = JsonConvert.DeserializeObject<EditServiceTypeCommand>("""{"id":1,"code":"PHONG","name":"Phòng","nature":0,"requireRoom":true,"status":true}""", MvcJson)!;
        noStamp.ExpectedUpdatedDate.Should().BeNull();
        var error = Validate(noStamp).Should().ContainSingle().Subject;
        error.MemberNames.Should().Equal(nameof(EditServiceTypeCommand.ExpectedUpdatedDate));
        error.ErrorMessage.Should().Be(CatalogEditStamp.ExpectedRequiredMessage);

        var stamped = JsonConvert.DeserializeObject<EditServiceTypeCommand>("""{"expectedUpdatedDate":"2026-01-02T03:04:05.1234567","id":1,"code":"PHONG","name":"Phòng","nature":0,"requireRoom":true,"status":true}""", MvcJson)!;
        Validate(stamped).Should().BeEmpty();
        stamped.ExpectedUpdatedDate!.Value.Ticks.Should().Be(new DateTime(2026, 1, 2, 3, 4, 5).AddTicks(1234567).Ticks);
    }
}
