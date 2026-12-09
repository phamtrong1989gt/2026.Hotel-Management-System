using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Application.Command;
using Newtonsoft.Json;
using PTCore.AspNetCore.ModelBinders;

namespace App.Tests.PMS.Modules.ComplaintCategory;

/// <summary>
/// Khoá luật «MẶC ĐỊNH <c>Status = true</c> CHỈ Ở LỆNH THÊM» (generate-module «Tập trường lệnh»; _pending lenh-sua-status-mac-dinh-true): client gọi thẳng API Sửa mà BỎ trường <c>Status</c> không được lặng lẽ BẬT LẠI
/// bản ghi đang «Ngừng sử dụng». Kiểm đúng đường host dùng: JSON body đọc bằng Newtonsoft với <see cref="NonNullableDefaultsContractResolver"/> (cấu hình y như <c>AddAppMvc</c>) rồi DataAnnotations (<see cref="Validator"/> — cùng thuộc tính
/// <c>[Required]</c> mà MVC chạy để trả 400). Thiếu trường / null ⇒ bị từ chối với câu «Trạng thái không được để trống»; <c>false</c> và <c>true</c> tường minh ⇒ hợp lệ, giữ nguyên giá trị; lệnh THÊM vẫn mặc định bật.
/// </summary>
public sealed class EditComplaintCategoryCommandStatusTests
{
    private const string MissingMessage = "Trạng thái không được để trống";

    /// <summary>Hàm làm gì: cấu hình JSON y như <c>AddAppMvc</c> (camelCase + <see cref="NonNullableDefaultsContractResolver"/>, bỏ vòng tham chiếu). Trả về: cấu hình mới. Tác dụng phụ: không.</summary>
    private static JsonSerializerSettings MvcSettings() => new()
    {
        ContractResolver = new NonNullableDefaultsContractResolver(),
        ReferenceLoopHandling = ReferenceLoopHandling.Ignore,
    };

    /// <summary>Hàm làm gì: giải mã thân JSON thành lệnh sửa như MVC rồi chạy DataAnnotations trên mọi thuộc tính. Trả về: lệnh đã giải mã + danh sách lỗi kiểm. Tác dụng phụ: không.</summary>
    /// <param name="json">Thân JSON của PUT Edit.</param>
    private static (EditComplaintCategoryCommand Command, List<ValidationResult> Errors) Bind(string json)
    {
        var command = JsonConvert.DeserializeObject<EditComplaintCategoryCommand>(json, MvcSettings())!;
        var errors = new List<ValidationResult>();
        Validator.TryValidateObject(command, new ValidationContext(command), errors, validateAllProperties: true);
        return (command, errors);
    }

    /// <summary>Thân JSON KHÔNG có <c>status</c> ⇒ <c>Status</c> là null và bị [Required] từ chối (không lặng lẽ thành true).</summary>
    [Fact]
    public void ThieuTruongStatus_BiTuChoi()
    {
        var (command, errors) = Bind("""{"id":5,"expectedUpdatedDate":"2026-12-01T10:00:00.1234567","code":"A1","name":"Thái độ nhân viên"}""");

        command.Status.Should().BeNull("lệnh sửa không có mặc định cho Status");
        errors.Should().ContainSingle(e => e.ErrorMessage == MissingMessage && e.MemberNames.Contains(nameof(EditComplaintCategoryCommand.Status)));
    }

    /// <summary>Thân JSON <c>"status": null</c> (FE bỏ trống ô) ⇒ cũng bị từ chối, không rơi về mặc định.</summary>
    [Fact]
    public void StatusNull_BiTuChoi()
    {
        var (command, errors) = Bind("""{"id":5,"expectedUpdatedDate":"2026-12-01T10:00:00.1234567","code":"A1","name":"Thái độ nhân viên","status":null}""");

        command.Status.Should().BeNull();
        errors.Should().ContainSingle(e => e.ErrorMessage == MissingMessage);
    }

    /// <summary>Thân JSON <c>"status": false</c> ⇒ hợp lệ và giữ nguyên <c>false</c> (Ngừng sử dụng).</summary>
    [Fact]
    public void StatusFalse_HopLe_GiuNguyenFalse()
    {
        var (command, errors) = Bind("""{"id":5,"expectedUpdatedDate":"2026-12-01T10:00:00.1234567","code":"A1","name":"Thái độ nhân viên","status":false}""");

        errors.Should().BeEmpty();
        command.Status.Should().BeFalse();
    }

    /// <summary>Thân JSON <c>"status": true</c> ⇒ hợp lệ và giữ nguyên <c>true</c> (Sử dụng).</summary>
    [Fact]
    public void StatusTrue_HopLe_GiuNguyenTrue()
    {
        var (command, errors) = Bind("""{"id":5,"expectedUpdatedDate":"2026-12-01T10:00:00.1234567","code":"A1","name":"Thái độ nhân viên","status":true}""");

        errors.Should().BeEmpty();
        command.Status.Should().BeTrue();
    }

    /// <summary>Lệnh THÊM giữ nguyên mặc định bật (R-01-06-7): thân JSON không có <c>status</c> ⇒ <c>Status = true</c> và hợp lệ — mặc định chỉ đúng khi thêm.</summary>
    [Fact]
    public void LenhThem_KhongCoStatus_MacDinhBat()
    {
        var command = JsonConvert.DeserializeObject<CreateComplaintCategoryCommand>("""{"code":"A1","name":"Thái độ nhân viên"}""", MvcSettings())!;
        var errors = new List<ValidationResult>();
        Validator.TryValidateObject(command, new ValidationContext(command), errors, validateAllProperties: true);

        errors.Should().BeEmpty();
        command.Status.Should().BeTrue();
    }

    /// <summary>A-140 C2: thân JSON Sửa thiếu (hoặc null) <c>expectedUpdatedDate</c> ⇒ bị [Required] từ chối đúng trường — không lặng lẽ bỏ khoá lạc quan; có mốc ⇒ giữ đúng tick.</summary>
    [Fact]
    public void ThieuMocExpectedUpdatedDate_BiTuChoi_CoMoc_GiuDungTick()
    {
        var (missing, errors) = Bind("""{"id":5,"code":"A1","name":"Thái độ nhân viên","status":true}""");
        missing.ExpectedUpdatedDate.Should().BeNull();
        errors.Should().ContainSingle(e => e.MemberNames.Contains(nameof(EditComplaintCategoryCommand.ExpectedUpdatedDate)) && e.ErrorMessage == App.Modules.PMS.Application.CatalogEditStamp.ExpectedRequiredMessage);

        var (nulled, nullErrors) = Bind("""{"id":5,"code":"A1","name":"Thái độ nhân viên","status":true,"expectedUpdatedDate":null}""");
        nulled.ExpectedUpdatedDate.Should().BeNull();
        nullErrors.Should().ContainSingle(e => e.MemberNames.Contains(nameof(EditComplaintCategoryCommand.ExpectedUpdatedDate)));

        var (stamped, _) = Bind("""{"id":5,"code":"A1","name":"Thái độ nhân viên","status":true,"expectedUpdatedDate":"2026-12-01T10:00:00.1234567"}""");
        stamped.ExpectedUpdatedDate!.Value.Ticks.Should().Be(new DateTime(2026, 12, 1, 10, 0, 0).AddTicks(1234567).Ticks, "giữ đủ 7 chữ số lẻ — so theo tick");
    }
}
