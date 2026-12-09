using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using Newtonsoft.Json;
using PTCore.Application.Mapping;
using PTCore.AspNetCore.ModelBinders;
using RoomTypeEntity = App.Modules.PMS.Domain.RoomType;

namespace App.Tests.PMS.Modules.RoomType;

/// <summary>
/// Khóa luật «mặc định chỉ khi THÊM» và miền số của lệnh SỬA loại phòng (R-02-04-7/8/14): host dùng Newtonsoft nên kiểu không-null bị client bỏ trường sẽ lặng lẽ thành 0 / <c>false</c> — lệnh SỬA KHÔNG được lặng lẽ bật lại loại phòng đang Ngừng sử dụng,
/// hay đưa Sức chứa / Thứ tự về 0 khi client gọi API thẳng mà bỏ <c>status</c> / <c>guestNumber</c> / <c>order</c>. Giải mã JSON bằng ĐÚNG cấu hình MVC của host (<c>AddAppMvc</c>: Newtonsoft + <see cref="NonNullableDefaultsContractResolver"/>) rồi kiểm DataAnnotations như bộ kiểm ModelState —
/// thiếu hoặc <c>null</c> phải bị từ chối đúng trường; ánh xạ lệnh Sửa → entity giữ ĐÚNG <c>Status</c> (kể cả <c>false</c>) / Sức chứa / Thứ tự và không đụng <c>HotelId</c> / cột kiểm toán; lệnh Thêm mặc định bật.
/// </summary>
public sealed class RoomTypeCommandBindingTests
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

    /// <summary>
    /// JSON Sửa thiếu (hoặc <c>null</c>) <c>status</c> / <c>guestNumber</c> / <c>order</c> ⇒ giữ <c>null</c> và bị từ chối đúng trường với đúng câu; Sức chứa / Thứ tự ngoài miền bị <c>[Range]</c> từ chối; đủ trường (kể cả <c>false</c> / biên 1 / 20 / 0 / 9999) ⇒ hợp lệ;
    /// ánh xạ sang entity giữ đúng giá trị (<c>false</c> không rơi về mặc định <c>true</c>), <c>HotelId</c> và cột kiểm toán không bị lệnh đụng tới; lệnh Thêm mặc định bật.
    /// </summary>
    [Fact]
    public void Sua_ThieuStatusSucChuaHoacThuTu_BiTuChoi_AnhXaGiuDungStatus_ThemMacDinhBat()
    {
        var noStatus = JsonConvert.DeserializeObject<EditRoomTypeCommand>("""{"expectedUpdatedDate":"2026-01-02T03:04:05.1234567","id":1,"code":"STD","name":"Standard","guestNumber":2,"order":1}""", MvcJson)!;
        noStatus.Status.Should().BeNull("KHÔNG lặng lẽ thành true / false");
        var statusError = Validate(noStatus).Should().ContainSingle().Subject;
        statusError.MemberNames.Should().Contain(nameof(EditRoomTypeCommand.Status));
        statusError.ErrorMessage.Should().Be("Trạng thái không được để trống");

        var nullStatus = JsonConvert.DeserializeObject<EditRoomTypeCommand>("""{"expectedUpdatedDate":"2026-01-02T03:04:05.1234567","id":1,"code":"STD","name":"Standard","guestNumber":2,"order":1,"status":null}""", MvcJson)!;
        Validate(nullStatus).Should().ContainSingle(e => e.MemberNames.Contains(nameof(EditRoomTypeCommand.Status)));

        var noGuests = JsonConvert.DeserializeObject<EditRoomTypeCommand>("""{"expectedUpdatedDate":"2026-01-02T03:04:05.1234567","id":1,"code":"STD","name":"Standard","order":1,"status":true}""", MvcJson)!;
        noGuests.GuestNumber.Should().BeNull("KHÔNG lặng lẽ thành 0");
        Validate(noGuests).Should().ContainSingle(e => e.MemberNames.Contains(nameof(EditRoomTypeCommand.GuestNumber)) && e.ErrorMessage == "Sức chứa phải là số nguyên từ 1 đến 20");

        var noOrder = JsonConvert.DeserializeObject<EditRoomTypeCommand>("""{"expectedUpdatedDate":"2026-01-02T03:04:05.1234567","id":1,"code":"STD","name":"Standard","guestNumber":2,"status":true}""", MvcJson)!;
        noOrder.Order.Should().BeNull("KHÔNG lặng lẽ thành 0");
        Validate(noOrder).Should().ContainSingle(e => e.MemberNames.Contains(nameof(EditRoomTypeCommand.Order)) && e.ErrorMessage == "Thứ tự phải là số nguyên từ 0 đến 9999");

        var outOfRange = JsonConvert.DeserializeObject<EditRoomTypeCommand>("""{"expectedUpdatedDate":"2026-01-02T03:04:05.1234567","id":1,"code":"STD","name":"Standard","guestNumber":0,"order":10000,"status":true}""", MvcJson)!;
        Validate(outOfRange).Select(e => e.ErrorMessage).Should().BeEquivalentTo("Sức chứa phải là số nguyên từ 1 đến 20", "Thứ tự phải là số nguyên từ 0 đến 9999");

        var full = JsonConvert.DeserializeObject<EditRoomTypeCommand>("""{"expectedUpdatedDate":"2026-01-02T03:04:05.1234567","id":5,"code":"  DLX ","name":" Deluxe ","guestNumber":20,"order":0,"status":false}""", MvcJson)!;
        Validate(full).Should().BeEmpty();
        (full.Code, full.Name, full.GuestNumber, full.Order, full.Status).Should().Be(("DLX", "Deluxe", 20, 0, false), "Mã / Tên cắt khoảng trắng ở setter của lệnh; Status = false và biên giữ nguyên");

        var mapper = PTCoreMapping.CreateMapper(new PmsMappingProfile());
        var existing = new RoomTypeEntity { Id = 5, HotelId = 2, Code = "STD", Name = "Standard", GuestNumber = 2, Order = 9, Status = true, CreatedUser = 9 };
        mapper.Map(full, existing);
        (existing.Code, existing.Name, existing.GuestNumber, existing.Order, existing.Status).Should().Be(("DLX", "Deluxe", 20, 0, false), "false và Thứ tự 0 không rơi về mặc định của entity");
        (existing.HotelId, existing.CreatedUser).Should().Be((2, 9), "HotelId và cột kiểm toán không bị lệnh đụng tới");

        var create = JsonConvert.DeserializeObject<CreateRoomTypeCommand>("""{"code":"STD","name":"Standard","guestNumber":2,"order":1}""", MvcJson)!;
        Validate(create).Should().BeEmpty();
        create.Status.Should().BeTrue("mặc định bật CHỈ ở lệnh THÊM");
        var created = mapper.Map<RoomTypeEntity>(create);
        (created.Code, created.GuestNumber, created.Order, created.Status, created.HotelId).Should().Be(("STD", 2, 1, true, 0), "HotelId do repository đặt, không do lệnh");
    }

    /// <summary>(A-140 C2) Lệnh Sửa thiếu <c>expectedUpdatedDate</c> ⇒ MVC từ chối dưới khoá <c>ExpectedUpdatedDate</c> (không mặc định); có mốc 7 chữ số lẻ ⇒ giải mã ĐÚNG tick (giao diện gửi lại NGUYÊN chuỗi — so bằng Ticks).</summary>
    [Fact]
    public void Sua_ThieuMocExpectedUpdatedDate_BiTuChoi_CoMocGiuDungTick()
    {
        var noStamp = JsonConvert.DeserializeObject<EditRoomTypeCommand>("""{"id":1,"code":"STD","name":"Standard","guestNumber":2,"order":1,"status":true}""", MvcJson)!;
        noStamp.ExpectedUpdatedDate.Should().BeNull();
        var error = Validate(noStamp).Should().ContainSingle().Subject;
        error.MemberNames.Should().Equal(nameof(EditRoomTypeCommand.ExpectedUpdatedDate));
        error.ErrorMessage.Should().Be(CatalogEditStamp.ExpectedRequiredMessage);

        var stamped = JsonConvert.DeserializeObject<EditRoomTypeCommand>("""{"expectedUpdatedDate":"2026-01-02T03:04:05.1234567","id":1,"code":"STD","name":"Standard","guestNumber":2,"order":1,"status":true}""", MvcJson)!;
        Validate(stamped).Should().BeEmpty();
        stamped.ExpectedUpdatedDate!.Value.Ticks.Should().Be(new DateTime(2026, 1, 2, 3, 4, 5).AddTicks(1234567).Ticks);
    }
}
