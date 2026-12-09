using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Newtonsoft.Json;
using PTCore.Application.Mapping;
using PTCore.AspNetCore.ModelBinders;
using LevelEntity = App.Modules.PMS.Domain.TaxAndServiceCharge;

namespace App.Tests.PMS.Modules.TaxAndServiceCharge;

/// <summary>Ràng buộc lệnh (lessons #13): Loại / Mức / Trạng thái của lệnh Sửa và Loại / Mức của lệnh Thêm là kiểu nullable + <c>[Required]</c> — client bỏ trường ⇒ lỗi, KHÔNG lặng lẽ thành Thuế / 0 / tắt cờ; ánh xạ DTO không mất cờ.</summary>
public sealed class TaxAndServiceChargeCommandBindingTests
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
    public void Sua_ThieuLoaiMucHoacTrangThai_BiTuChoi_DuTruongThiHopLe()
    {
        var noType = JsonConvert.DeserializeObject<EditTaxAndServiceChargeCommand>("""{"id":1,"expectedUpdatedDate":"2026-01-01T00:00:00","percentage":5,"status":true}""", MvcJson)!;
        noType.Type.Should().BeNull("KHÔNG lặng lẽ thành Thuế (= 0, mặc định của enum)");
        Validate(noType).Should().ContainSingle().Which.ErrorMessage.Should().Be("Loại không được để trống");

        var noPercentage = JsonConvert.DeserializeObject<EditTaxAndServiceChargeCommand>("""{"id":1,"expectedUpdatedDate":"2026-01-01T00:00:00","type":1,"status":true}""", MvcJson)!;
        noPercentage.Percentage.Should().BeNull("KHÔNG lặng lẽ thành 0");
        Validate(noPercentage).Should().ContainSingle().Which.ErrorMessage.Should().Be("Mức (%) không được để trống");

        var noStatus = JsonConvert.DeserializeObject<EditTaxAndServiceChargeCommand>("""{"id":1,"expectedUpdatedDate":"2026-01-01T00:00:00","type":1,"percentage":5}""", MvcJson)!;
        noStatus.Status.Should().BeNull("KHÔNG lặng lẽ bật lại mức đang Ngừng sử dụng");
        Validate(noStatus).Should().ContainSingle().Which.ErrorMessage.Should().Be("Trạng thái không được để trống");

        var nullStatus = JsonConvert.DeserializeObject<EditTaxAndServiceChargeCommand>("""{"id":1,"expectedUpdatedDate":"2026-01-01T00:00:00","type":1,"percentage":5,"status":null}""", MvcJson)!;
        Validate(nullStatus).Should().ContainSingle(e => e.MemberNames.Contains(nameof(EditTaxAndServiceChargeCommand.Status)));

        var full = JsonConvert.DeserializeObject<EditTaxAndServiceChargeCommand>("""{"id":4,"expectedUpdatedDate":"2026-01-01T00:00:00","type":1,"percentage":7.5,"status":false}""", MvcJson)!;
        Validate(full).Should().BeEmpty();
        (full.Type, full.Percentage, full.Status).Should().Be((ETaxServiceChargeType.ServiceCharge, 7.5m, false), "Status = false giữ nguyên, không rơi về mặc định");

        var noStamp = JsonConvert.DeserializeObject<EditTaxAndServiceChargeCommand>("""{"id":4,"type":1,"percentage":7.5,"status":false}""", MvcJson)!;
        noStamp.ExpectedUpdatedDate.Should().BeNull();
        Validate(noStamp).Should().ContainSingle(e => e.MemberNames.Contains(nameof(EditTaxAndServiceChargeCommand.ExpectedUpdatedDate)))
            .Which.ErrorMessage.Should().Be(App.Modules.PMS.Application.CatalogEditStamp.ExpectedRequiredMessage, "thiếu mốc khoá lạc quan ⇒ từ chối, không ghi đè mù (A-140 C2)");
    }

    [Fact]
    public void Them_ThieuLoaiHoacMuc_BiTuChoi_ChiTrangThaiCoMacDinhBat()
    {
        var noType = JsonConvert.DeserializeObject<CreateTaxAndServiceChargeCommand>("""{"percentage":5}""", MvcJson)!;
        noType.Type.Should().BeNull();
        Validate(noType).Should().ContainSingle().Which.ErrorMessage.Should().Be("Loại không được để trống");

        var noPercentage = JsonConvert.DeserializeObject<CreateTaxAndServiceChargeCommand>("""{"type":0}""", MvcJson)!;
        noPercentage.Percentage.Should().BeNull();
        Validate(noPercentage).Should().ContainSingle().Which.ErrorMessage.Should().Be("Mức (%) không được để trống");

        var ok = JsonConvert.DeserializeObject<CreateTaxAndServiceChargeCommand>("""{"type":0,"percentage":8}""", MvcJson)!;
        Validate(ok).Should().BeEmpty();
        (ok.Type, ok.Percentage, ok.Status).Should().Be((ETaxServiceChargeType.Tax, 8m, true), "mặc định Sử dụng CHỈ ở lệnh THÊM (R-02-13-9)");
    }

    [Fact]
    public void AnhXa_ThucTheSangDto_GiuDuTruong_KhongCoHotelIdTrongDto()
    {
        var mapper = PTCoreMapping.CreateMapper(new PmsMappingProfile());
        var entity = new LevelEntity { Id = 3, HotelId = 2, Type = ETaxServiceChargeType.ServiceCharge, Percentage = 7.5m, Status = false, CreatedUser = 9 };

        var dto = mapper.Map<TaxAndServiceChargeDTO>(entity);

        (dto.Id, dto.Type, dto.Percentage, dto.Status, dto.CreatedUser, dto.IsHotelDefault).Should().Be((3, ETaxServiceChargeType.ServiceCharge, 7.5m, false, 9, false), "IsHotelDefault do dịch vụ tính, mặc định false");
        typeof(TaxAndServiceChargeDTO).GetProperty("HotelId").Should().BeNull("DTO không lộ HotelId (A-83)");
    }

    [Fact]
    public void TimKiem_ChiLocLoaiVaTrangThai_KhongOTimMaTen()
    {
        typeof(TaxAndServiceChargeSearchPagedCommand).GetProperty("Code").Should().BeNull("bảng không có Code (R-02-13-5)");
        typeof(TaxAndServiceChargeSearchPagedCommand).GetProperty("Name").Should().BeNull("bảng không có Name (R-02-13-5)");
        typeof(TaxAndServiceChargeSearchPagedCommand).GetProperty("Type")!.PropertyType.Should().Be<List<ETaxServiceChargeType>>();
        typeof(TaxAndServiceChargeSearchPagedCommand).GetProperty("Status")!.PropertyType.Should().Be<bool?>();
    }
}
