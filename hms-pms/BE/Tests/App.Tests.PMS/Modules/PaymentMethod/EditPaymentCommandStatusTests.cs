using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using Newtonsoft.Json;
using PTCore.Application.Mapping;
using PTCore.AspNetCore.ModelBinders;

namespace App.Tests.PMS.Modules.PaymentMethod;

/// <summary>
/// Khóa luật «mặc định <c>true</c> chỉ khi THÊM» (generate-module.md «Tập trường lệnh»; _pending lenh-sua-status-mac-dinh-true): lệnh SỬA hình thức thanh toán KHÔNG được lặng lẽ bật lại bản ghi đang «Ngừng sử dụng»
/// khi client gọi API thẳng mà bỏ trường <c>Status</c>. Giải mã JSON bằng ĐÚNG cấu hình MVC của host (<c>MvcServiceExtensions.AddAppMvc</c>: Newtonsoft + <see cref="NonNullableDefaultsContractResolver"/>),
/// rồi kiểm DataAnnotations như bộ kiểm ModelState của MVC — thiếu trường / <c>null</c> phải bị từ chối; <c>false</c> và <c>true</c> đi qua nguyên giá trị.
/// </summary>
public sealed class EditPaymentCommandStatusTests
{
    /// <summary>Cấu hình giải mã y hệt <c>AddAppMvc</c>: Newtonsoft, camelCase + bỏ qua null cho thuộc tính tham chiếu không-null, bỏ vòng tham chiếu, múi giờ Local.</summary>
    private static readonly JsonSerializerSettings MvcJson = new()
    {
        ContractResolver = new NonNullableDefaultsContractResolver(),
        ReferenceLoopHandling = ReferenceLoopHandling.Ignore,
        DateTimeZoneHandling = DateTimeZoneHandling.Local,
    };

    /// <summary>Hàm làm gì: giải mã thân JSON thành lệnh sửa như bộ nhập JSON của MVC. Tham số: <paramref name="json"/> — thân yêu cầu. Trả về: lệnh đã giải mã (giải mã hỏng ⇒ ngoại lệ ⇒ test đỏ).</summary>
    private static EditPaymentCommand Decode(string json) => JsonConvert.DeserializeObject<EditPaymentCommand>(json, MvcJson)!;

    /// <summary>Hàm làm gì: kiểm DataAnnotations toàn bộ thuộc tính như ModelState của MVC. Tham số: <paramref name="command"/> — lệnh cần kiểm. Trả về: danh sách lỗi (rỗng = hợp lệ).</summary>
    private static List<ValidationResult> Validate(EditPaymentCommand command)
    {
        var errors = new List<ValidationResult>();
        Validator.TryValidateObject(command, new ValidationContext(command), errors, validateAllProperties: true);
        return errors;
    }

    /// <summary>Hàm làm gì: JSON KHÔNG có <c>status</c> (hoặc <c>status: null</c>) ⇒ bị từ chối ở đúng trường Status, KHÔNG rơi về true. Trả về: không (xUnit).</summary>
    [Theory]
    [InlineData("""{"id":1,"expectedUpdatedDate":"2026-12-01T10:00:00.1234567","code":"TIEN_MAT","name":"Tiền mặt"}""")]
    [InlineData("""{"id":1,"expectedUpdatedDate":"2026-12-01T10:00:00.1234567","code":"TIEN_MAT","name":"Tiền mặt","status":null}""")]
    public void ThieuTruongStatus_BiTuChoi_KhongRoiVeTrue(string json)
    {
        var command = Decode(json);

        Assert.Null(command.Status);   // KHÔNG lặng lẽ thành true (hay false)
        var errors = Validate(command);
        var error = Assert.Single(errors);
        Assert.Contains(nameof(EditPaymentCommand.Status), error.MemberNames);
        Assert.Equal("Trạng thái không được để trống", error.ErrorMessage);
    }

    /// <summary>Hàm làm gì: <c>status: false</c> ⇒ hợp lệ và giữ nguyên false (đặt Ngừng sử dụng). Trả về: không (xUnit).</summary>
    [Fact]
    public void StatusFalse_HopLe_GiuNguyenFalse()
    {
        var command = Decode("""{"id":1,"expectedUpdatedDate":"2026-12-01T10:00:00.1234567","code":"TIEN_MAT","name":"Tiền mặt","status":false}""");

        Assert.Empty(Validate(command));
        Assert.False(command.Status);
    }

    /// <summary>Hàm làm gì: <c>status: true</c> ⇒ hợp lệ và giữ nguyên true. Trả về: không (xUnit).</summary>
    [Fact]
    public void StatusTrue_HopLe_GiuNguyenTrue()
    {
        var command = Decode("""{"id":1,"expectedUpdatedDate":"2026-12-01T10:00:00.1234567","code":"TIEN_MAT","name":"Tiền mặt","status":true}""");

        Assert.Empty(Validate(command));
        Assert.True(command.Status);
    }

    /// <summary>
    /// Hàm làm gì: kiểu <c>bool?</c> của lệnh phải đi qua ánh xạ Mapster (cấu hình dùng chung của lõi + <see cref="PmsMappingProfile"/>) sang <c>Payment.Status</c> kiểu <c>bool</c> mà KHÔNG đổi giá trị —
    /// đặc biệt <c>false</c> không được rơi về mặc định <c>true</c> của entity (lỗi này sẽ làm lệnh Sửa không bao giờ ngừng được bản ghi). Trả về: không (xUnit).
    /// </summary>
    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public void AnhXa_LenhSuaSangEntity_GiuDungStatus(bool commandStatus, bool entityStatusBefore)
    {
        var mapper = PTCoreMapping.CreateMapper(new PmsMappingProfile());
        var existing = new Payment { Id = 1, Code = "TIEN_MAT", Name = "Tiền mặt", Status = entityStatusBefore };
        var command = new EditPaymentCommand { Id = 1, Code = "TIEN_MAT", Name = "Tiền mặt", Status = commandStatus };

        mapper.Map(command, existing);

        Assert.Equal(commandStatus, existing.Status);
    }

    /// <summary>A-140 C2: JSON Sửa thiếu (hoặc null) <c>expectedUpdatedDate</c> ⇒ bị [Required] từ chối đúng trường — không lặng lẽ bỏ khoá lạc quan. Trả về: không (xUnit).</summary>
    [Theory]
    [InlineData("""{"id":1,"code":"TIEN_MAT","name":"Tiền mặt","status":true}""")]
    [InlineData("""{"id":1,"code":"TIEN_MAT","name":"Tiền mặt","status":true,"expectedUpdatedDate":null}""")]
    public void ThieuMocExpectedUpdatedDate_BiTuChoi(string json)
    {
        var command = Decode(json);

        Assert.Null(command.ExpectedUpdatedDate);
        var error = Assert.Single(Validate(command));
        Assert.Contains(nameof(EditPaymentCommand.ExpectedUpdatedDate), error.MemberNames);
        Assert.Equal(App.Modules.PMS.Application.CatalogEditStamp.ExpectedRequiredMessage, error.ErrorMessage);
    }
}
