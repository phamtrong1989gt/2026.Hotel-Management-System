using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Controllers;
using App.Modules.PMS.Domain;
using Newtonsoft.Json;
using PTCore.AspNetCore.ModelBinders;

namespace App.Tests.PMS.Modules.Service;

/// <summary>
/// Ràng buộc lệnh (không cần CSDL): lệnh SỬA KHÔNG mang bốn trường giá thuế phí + ServiceTypeId (R-02-10-5/15 — tách khỏi ChangePricing), Status bắt buộc không mặc định, IsCash / RequirePaymentRef nullable (không gửi ⇒ giữ),
/// lệnh THÊM mặc định đúng, lệnh Đổi giá bắt buộc cả bốn ô, lọc Đơn vị chọn nhiều gắn bộ ràng buộc danh sách phân tách bằng dấu phẩy (R75).
/// </summary>
public sealed class ServiceCommandBindingTests
{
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
    public void LenhSua_KhongCoBonTruongGiaThueSuatPhiVaLoaiDichVu_TachKhoiChangePricing()
    {
        var properties = typeof(EditServiceCommand).GetProperties().Select(p => p.Name).ToList();

        properties.Should().NotContain(["Price", "TaxRate", "ServiceCharge", "IsNET", "ServiceTypeId", "HotelId"],
            "giá / thuế / phí / IsNET chỉ đổi qua ChangePricing (R-02-10-15), loại dịch vụ bất biến (R-02-10-5), HotelId do máy chủ gán (R-02-10-1)");
        typeof(CreateServiceCommand).GetProperties().Select(p => p.Name).Should().NotContain("HotelId").And.Contain(["ServiceTypeId", "Price", "TaxRate", "ServiceCharge", "IsNET"]);
        typeof(ChangeServicePricingCommand).GetProperties().Select(p => p.Name).Should().BeEquivalentTo("Id", "ExpectedUpdatedDate", "Price", "TaxRate", "ServiceCharge", "IsNET");
    }

    [Fact]
    public void LenhSua_ThieuStatus_BiTuChoi_IsCashVaRequirePaymentRefKhongGuiThiLaNull()
    {
        var noStatus = JsonConvert.DeserializeObject<EditServiceCommand>("""{"id":1,"code":"TP","name":"Tien phong"}""", MvcJson)!;

        (noStatus.Status, noStatus.BillType, noStatus.IsAllowEditPrice, noStatus.IsDiscountTrans).Should().Be(((bool?)null, (EBillType?)null, (bool?)null, (bool?)null), "KHÔNG lặng lẽ thành true / false / Default");
        (noStatus.IsCash, noStatus.RequirePaymentRef).Should().Be(((bool?)null, (bool?)null), "không gửi ⇒ giữ giá trị đang lưu (R-02-10-24/28)");
        var errors = Validate(noStatus).ToDictionary(e => e.MemberNames.Single(), e => e.ErrorMessage);
        errors.Should().BeEquivalentTo(new Dictionary<string, string?>
        {
            [nameof(EditServiceCommand.Status)] = "Trạng thái không được để trống",
            [nameof(EditServiceCommand.BillType)] = "Cách ghi bill không được để trống",
            [nameof(EditServiceCommand.IsAllowEditPrice)] = "Cho sửa giá không được để trống",
            [nameof(EditServiceCommand.IsDiscountTrans)] = "Giao dịch Discount không được để trống",
            [nameof(EditServiceCommand.ExpectedUpdatedDate)] = CatalogEditStamp.ExpectedRequiredMessage,
        }, "bỏ trường ⇒ từ chối dưới đúng ô, không TẮT cờ / đổi BillItems → Default ngầm");

        var full = JsonConvert.DeserializeObject<EditServiceCommand>("""{"id":5,"code":"  TP ","name":" Tien phong ","status":false,"billType":1,"isAllowEditPrice":false,"isDiscountTrans":false,"isCash":false,"expectedUpdatedDate":"2026-12-03T10:00:00.1234567"}""", MvcJson)!;
        Validate(full).Should().BeEmpty();
        (full.Code, full.Name, full.Status, full.IsCash, full.BillType, full.IsAllowEditPrice).Should().Be(("TP", "Tien phong", false, (bool?)false, (EBillType?)EBillType.BillItems, (bool?)false), "cắt khoảng trắng ở setter; false giữ nguyên");
    }

    [Fact]
    public void LenhThem_MacDinhBatVaDefault_LoaiVaCacOSoLaNullable()
    {
        var create = JsonConvert.DeserializeObject<CreateServiceCommand>("""{"code":"TP","name":"Tien phong"}""", MvcJson)!;

        (create.Status, create.BillType, create.IsAllowEditPrice, create.IsDiscountTrans).Should().Be((true, App.Modules.PMS.Domain.EBillType.Default, false, false));
        (create.ServiceTypeId, create.Price, create.TaxRate, create.ServiceCharge, create.IsNET, create.IsCash).Should().Be(((int?)null, (decimal?)null, (decimal?)null, (decimal?)null, (bool?)null, (bool?)null), "thiếu ⇒ máy chủ báo REQUIRED / suy theo Nature, KHÔNG mặc định lặng lẽ về 0");
        Validate(create).Should().ContainSingle(e => e.MemberNames.Contains(nameof(CreateServiceCommand.ServiceTypeId)), "thiếu loại dịch vụ ⇒ [Required]");
    }

    [Fact]
    public void LenhDoiGia_BatBuocCaBonO()
    {
        var empty = JsonConvert.DeserializeObject<ChangeServicePricingCommand>("""{"id":3}""", MvcJson)!;

        Validate(empty).SelectMany(e => e.MemberNames).Should().BeEquivalentTo(nameof(ChangeServicePricingCommand.Price), nameof(ChangeServicePricingCommand.TaxRate), nameof(ChangeServicePricingCommand.ServiceCharge), nameof(ChangeServicePricingCommand.IsNET), nameof(ChangeServicePricingCommand.ExpectedUpdatedDate));
    }

    [Fact]
    public void LocDonVi_ChonNhieu_GanBoRangBuocDanhSachPhanTachDauPhay()
    {
        var property = typeof(ServiceSearchPagedCommand).GetProperty(nameof(ServiceSearchPagedCommand.UnitIds))!;

        property.GetCustomAttributes(typeof(Microsoft.AspNetCore.Mvc.ModelBinderAttribute), false).Cast<Microsoft.AspNetCore.Mvc.ModelBinderAttribute>()
            .Should().ContainSingle().Which.BinderType.Should().Be(typeof(CommaSeparatedIntListBinder));
        var parsed = JsonConvert.DeserializeObject<ServiceSearchPagedCommand>("""{"unitIds":"3,5"}""", MvcJson)!;
        parsed.UnitIds.Should().Equal(3, 5);
    }

    /// <summary>(A-131 / A-140 C4, review 2026-12-03) Ô lọc Đơn vị qua đường bind THẬT của <see cref="ServiceController.SearchPaged"/>: «?unitIds=1,2» và khoá lặp đều thành [1, 2]; vắng khoá ⇒ [] — bỏ binder ⇒ ModelState lỗi ⇒ đỏ.</summary>
    /// <param name="query">Chuỗi truy vấn giao diện gửi.</param>
    [Theory]
    [InlineData("?unitIds=1,2&pageIndex=1&pageSize=20")]
    [InlineData("?unitIds=1&unitIds=2&pageIndex=1&pageSize=20")]
    public async Task LocDonVi_BindThatQuaController_NhanDauPhayVaKhoaLap(string query)
    {
        var (model, state) = await App.Tests.PMS.Modules.Zone.QueryBinding.BindAsync<ServiceController, ServiceSearchPagedCommand>(nameof(ServiceController.SearchPaged), query);
        state.IsValid.Should().BeTrue("«1,2» là danh sách — binder mặc định đọc thành một giá trị sai ⇒ 400");
        model!.UnitIds.Should().Equal(1, 2);

        var (absent, state2) = await App.Tests.PMS.Modules.Zone.QueryBinding.BindAsync<ServiceController, ServiceSearchPagedCommand>(nameof(ServiceController.SearchPaged), "?pageIndex=1");
        state2.IsValid.Should().BeTrue();
        absent!.UnitIds.Should().BeEmpty();
    }
}
