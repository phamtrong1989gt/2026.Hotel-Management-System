using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain.HotelScope;
using Newtonsoft.Json;
using PTCore.AspNetCore.ModelBinders;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.RoomType;

/// <summary>
/// (e) MIỀN GIÁ TRỊ Ở MÁY CHỦ (R-02-04-7/8, PRD §10): Sức chứa ngoài 1..20 và Thứ tự ngoài 0..9999 (hoặc bỏ trống) bị TỪ CHỐI — cả ở đường API (JSON giải mã bằng ĐÚNG cấu hình Newtonsoft của host rồi kiểm DataAnnotations như ModelState của MVC: bỏ trường KHÔNG lặng lẽ thành 0)
/// lẫn ở đường gọi thẳng dịch vụ (Nhập Excel, đường nội bộ) — dưới ĐÚNG ô (<c>GuestNumber</c> / <c>Order</c>), không ghi gì; biên 1 / 20 và 0 / 9999 hợp lệ.
/// </summary>
public sealed class RoomTypeFieldRangeTests : IDisposable
{
    /// <summary>Cấu hình giải mã y hệt <c>AddAppMvc</c>: Newtonsoft, camelCase + bỏ qua null cho thuộc tính tham chiếu không-null, bỏ vòng tham chiếu, múi giờ Local.</summary>
    private static readonly JsonSerializerSettings MvcJson = new()
    {
        ContractResolver = new NonNullableDefaultsContractResolver(),
        ReferenceLoopHandling = ReferenceLoopHandling.Ignore,
        DateTimeZoneHandling = DateTimeZoneHandling.Local,
    };

    private readonly RoomTypeServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private static List<ValidationResult> Validate(object command)
    {
        var errors = new List<ValidationResult>();
        Validator.TryValidateObject(command, new ValidationContext(command), errors, validateAllProperties: true);
        return errors;
    }

    /// <summary>JSON bỏ trường / ngoài miền bị DataAnnotations từ chối đúng trường; dịch vụ cũng từ chối (Thêm và Sửa) và không ghi; biên hợp lệ lưu đúng giá trị.</summary>
    [Fact]
    public async Task SucChuaVaThuTu_NgoaiMien_BiTuChoiOMayChu_BoTrongKhongThanhKhong()
    {
        // ── Đường API: giải mã JSON như MVC rồi kiểm thuộc tính ──
        var noGuests = JsonConvert.DeserializeObject<CreateRoomTypeCommand>("""{"code":"A","name":"B","order":1}""", MvcJson)!;
        noGuests.GuestNumber.Should().BeNull("KHÔNG lặng lẽ thành 0");
        Validate(noGuests).Should().ContainSingle(e => e.MemberNames.Contains("GuestNumber") && e.ErrorMessage == "Sức chứa phải là số nguyên từ 1 đến 20");

        var noOrder = JsonConvert.DeserializeObject<CreateRoomTypeCommand>("""{"code":"A","name":"B","guestNumber":2}""", MvcJson)!;
        noOrder.Order.Should().BeNull("KHÔNG lặng lẽ thành 0");
        Validate(noOrder).Should().ContainSingle(e => e.MemberNames.Contains("Order") && e.ErrorMessage == "Thứ tự phải là số nguyên từ 0 đến 9999");

        var outOfRange = JsonConvert.DeserializeObject<CreateRoomTypeCommand>("""{"code":"A","name":"B","guestNumber":21,"order":10000}""", MvcJson)!;
        Validate(outOfRange).Select(e => e.ErrorMessage).Should().BeEquivalentTo("Sức chứa phải là số nguyên từ 1 đến 20", "Thứ tự phải là số nguyên từ 0 đến 9999");

        var valid = JsonConvert.DeserializeObject<CreateRoomTypeCommand>("""{"code":"  A ","name":" B ","guestNumber":1,"order":0}""", MvcJson)!;
        Validate(valid).Should().BeEmpty();
        (valid.Code, valid.Name, valid.GuestNumber, valid.Order, valid.Status).Should().Be(("A", "B", 1, 0, true));

        // ── Đường dịch vụ (không qua MVC): từ chối đúng ô, không ghi ──
        (int? Guests, int? Order, string Field)[] bad =
        [
            (0, 1, "GuestNumber"), (21, 1, "GuestNumber"), (null, 1, "GuestNumber"),
            (2, -1, "Order"), (2, 10000, "Order"), (2, null, "Order"),
        ];
        foreach (var (guests, order, field) in bad)
        {
            var created = await _rig.Request(RoomTypeServiceRig.Dept1).Service.Create(new() { Code = "R1", Name = "Loai R1", GuestNumber = guests, Order = order, Status = true });
            created.Status.Should().BeFalse($"Sức chứa {guests} / Thứ tự {order} bị từ chối");
            created.Field.Should().Be(field);
        }
        _rig.Count("SELECT COUNT(*) FROM \"RoomType\"").Should().Be(0, "mọi lệnh ngoài miền không ghi gì");

        // ── Biên hợp lệ ──
        (await _rig.Request(RoomTypeServiceRig.Dept1).Service.Create(new() { Code = "MIN", Name = "Bien thap", GuestNumber = 1, Order = 0, Status = true })).Status.Should().BeTrue();
        var max = await _rig.Request(RoomTypeServiceRig.Dept1).Service.Create(new() { Code = "MAX", Name = "Bien cao", GuestNumber = 20, Order = 9999, Status = true });
        max.Status.Should().BeTrue();
        _rig.Rows("SELECT Code, GuestNumber, \"Order\" FROM \"RoomType\" ORDER BY Code").Should().Equal("MAX|20|9999", "MIN|1|0");

        // ── Sửa: ngoài miền bị từ chối, bản ghi không đổi ──
        var editGuests = await _rig.Request(RoomTypeServiceRig.Dept1).Service.Edit(new() { Id = max.Data!.Id, Code = "MAX", Name = "Bien cao", GuestNumber = 21, Order = 9999, Status = true });
        editGuests.Status.Should().BeFalse();
        editGuests.Field.Should().Be("GuestNumber");
        var editOrder = await _rig.Request(RoomTypeServiceRig.Dept1).Service.Edit(new() { Id = max.Data.Id, Code = "MAX", Name = "Bien cao", GuestNumber = 20, Order = 10000, Status = true });
        editOrder.Status.Should().BeFalse();
        editOrder.Field.Should().Be("Order");
        _rig.Rows("SELECT Code, GuestNumber, \"Order\" FROM \"RoomType\" WHERE Code = 'MAX'").Should().Equal("MAX|20|9999");
    }

    /// <summary>
    /// THỨ TỰ kiểm của Sửa (PRD §5 / api.yaml): NOT_FOUND và 403 khách sạn khác ĐỨNG TRƯỚC kiểm định dạng (Trạng thái bắt buộc) và miền Sức chứa / Thứ tự; sau đó mới tới định dạng → miền → trùng. Lệnh sai ở mọi chỗ mà Id không còn ⇒ «Dữ liệu không tồn tại», Id khách sạn khác ⇒ 403 chứ không phải lỗi miền.
    /// </summary>
    [Fact]
    public async Task Sua_KiemNotFoundVaKhachSanKhacTruocDinhDangVaMien_RoiMoiToiDinhDangVaMien()
    {
        var own = await _rig.CreateRoomTypeAsync(RoomTypeServiceRig.Dept1, "STD", "Standard", order: 1);
        var foreign = await _rig.CreateRoomTypeAsync(RoomTypeServiceRig.Dept2, "DLX", "Deluxe", order: 2);

        var missing = await _rig.Request(RoomTypeServiceRig.Dept1).Service.Edit(new() { Id = 9999, Code = "X", Name = "X", GuestNumber = 99, Order = -5, Status = null });
        missing.Status.Should().BeFalse();
        missing.Message.Should().Be(ResponseMessages.NotFound, "NOT_FOUND đứng TRƯỚC định dạng và miền (PRD §5)");

        var foreignRequest = _rig.Request(RoomTypeServiceRig.Dept1);
        var foreignEdit = await foreignRequest.Service.Edit(new() { Id = foreign, Code = "DLX", Name = "Deluxe", GuestNumber = 99, Order = -5, Status = null });
        foreignEdit.Status.Should().BeFalse();
        foreignRequest.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("khách sạn khác ⇒ 403 chứ không phải lỗi định dạng / miền");
        _rig.Rows($"SELECT GuestNumber, \"Order\", Status FROM \"RoomType\" WHERE Id = {foreign}").Should().Equal("2|2|1");

        var noStatus = await _rig.Request(RoomTypeServiceRig.Dept1).Service.Edit(new() { Id = own, Code = "STD", Name = "Standard", GuestNumber = 99, Order = 1, Status = null });
        (noStatus.Field, noStatus.Message).Should().Be(("Status", "Trạng thái không được để trống"), "định dạng đứng TRƯỚC miền: Trạng thái trống báo trước dù Sức chứa cũng sai");

        var badRange = await _rig.Request(RoomTypeServiceRig.Dept1).Service.Edit(new() { Id = own, Code = "STD", Name = "Standard", GuestNumber = 99, Order = 1, Status = true });
        badRange.Field.Should().Be("GuestNumber");
        _rig.Rows($"SELECT GuestNumber, \"Order\", Status FROM \"RoomType\" WHERE Id = {own}").Should().Equal("2|1|1");
    }
}
