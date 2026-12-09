using System.ComponentModel.DataAnnotations;
using System.Data;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Tests.PMS.Modules.CatalogStamp;
using Rig = App.Tests.PMS.Modules.GuestClass.GuestClassServiceRig;

namespace App.Tests.PMS.Modules.GuestClass;

/// <summary>
/// Đợt sửa A-140 cho hạng khách: C2 khoá lạc quan (<c>ExpectedUpdatedDate</c> lệch ⇒ ERR-STATE, không ghi; người khác ghi chen giữa lúc kiểm và lúc lưu ⇒ ERR-STATE nhờ concurrency token),
/// C5 nội dung nhật ký từng trường (đổi 2 trường ⇒ đúng 2 dòng; không đổi ⇒ 0 dòng, không UPDATE), riêng <c>IsHighlighted</c> bắt buộc ở lệnh Sửa (lessons #13), C3 xoá đơn đếm lại trong giao dịch SERIALIZABLE.
/// </summary>
public sealed class GuestClassEditGuardTests : IDisposable
{
    private readonly Rig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private EditGuestClassCommand Command(int id, string name, bool highlighted = false, bool status = true, DateTime? stamp = null)
        => new() { Id = id, Code = "VIP", Name = name, IsHighlighted = highlighted, Status = status, ExpectedUpdatedDate = stamp ?? _rig.StampOf(id) };

    [Fact]
    public async Task Sua_MocCu_ErrState_KhongGhi_KhongNhatKy()
    {
        var id = await _rig.CreateAsync(Rig.Dept1, "VIP", "Khach VIP");
        var opened = _rig.StampOf(id);   // hai người cùng mở hộp với CÙNG mốc

        var first = await _rig.Request(Rig.Dept1).Service.Edit(Command(id, "Nguoi thu nhat", stamp: opened));
        first.Status.Should().BeTrue(first.Message);
        var logs = _rig.LogsOf(id).Count;

        var stale = await _rig.Request(Rig.Dept1).Service.Edit(Command(id, "Nguoi thu hai", highlighted: true, stamp: opened));

        (stale.Status, stale.Message, stale.Field).Should().Be((false, CatalogEditStamp.StateChangedMessage, "ExpectedUpdatedDate"));
        _rig.Rows("SELECT Name, IsHighlighted FROM \"GuestClass\"").Should().Equal("Nguoi thu nhat|0");
        _rig.LogsOf(id).Should().HaveCount(logs, "bị từ chối ⇒ không dòng nhật ký nào");
    }

    [Fact]
    public async Task Sua_LuuGiuHop_DungMocTraVe_LanHaiVanQua()
    {
        var id = await _rig.CreateAsync(Rig.Dept1, "VIP", "Khach VIP");
        var first = await _rig.Request(Rig.Dept1).Service.Edit(Command(id, "Lan mot"));
        first.Status.Should().BeTrue(first.Message);

        // «Lưu» giữ hộp: giao diện thay dto bằng phản hồi (có id) ⇒ lần sau gửi mốc MỚI của phản hồi.
        var second = await _rig.Request(Rig.Dept1).Service.Edit(Command(id, "Lan hai", stamp: first.Data!.UpdatedDate!.Value));

        second.Status.Should().BeTrue(second.Message);
        second.Data!.UpdatedDate.Should().BeAfter(first.Data.UpdatedDate!.Value, "mốc mới luôn lớn hơn mốc cũ");
    }

    [Fact]
    public async Task Sua_NguoiKhacGhiChenSauKhiKiem_ErrState_KhongGhiDe_KhongNhatKy()
    {
        var id = await _rig.CreateAsync(Rig.Dept1, "VIP", "Khach VIP");
        var logs = _rig.LogsOf(id).Count;
        CatalogTransactionProbe? probe = null;
        var request = _rig.Request(Rig.Dept1, inner => probe = new CatalogTransactionProbe(inner));
        probe!.BeforeTransaction = () => _rig.ExecuteSql($"UPDATE \"GuestClass\" SET Name = 'Nguoi khac', UpdatedDate = '2030-01-01 00:00:00' WHERE Id = {id}");

        var response = await request.Service.Edit(Command(id, "Cua toi"));

        (response.Status, response.Message, response.Field).Should().Be((false, CatalogEditStamp.StateChangedMessage, "ExpectedUpdatedDate"));
        _rig.Rows("SELECT Name FROM \"GuestClass\"").Should().Equal("Nguoi khac");
        _rig.LogsOf(id).Should().HaveCount(logs, "giao dịch ghi đã huỷ cả dòng nhật ký");
    }

    [Fact]
    public async Task Sua_ThieuMoc_TuChoi()
    {
        var id = await _rig.CreateAsync(Rig.Dept1, "VIP", "Khach VIP");
        var command = new EditGuestClassCommand { Id = id, Code = "VIP", Name = "Doi ten", IsHighlighted = false, Status = true };

        var errors = new List<ValidationResult>();
        Validator.TryValidateObject(command, new ValidationContext(command), errors, validateAllProperties: true).Should().BeFalse();
        errors.Should().Contain(e => e.MemberNames.Contains(nameof(EditGuestClassCommand.ExpectedUpdatedDate)));

        var response = await _rig.Request(Rig.Dept1).Service.Edit(command);
        (response.Status, response.Message).Should().Be((false, CatalogEditStamp.ExpectedRequiredMessage));
        _rig.Rows("SELECT Name FROM \"GuestClass\"").Should().Equal("Khach VIP");
    }

    [Fact]
    public async Task Sua_ThieuNoiBat_TuChoi_KhongLangLeTatCo()
    {
        var id = await _rig.CreateAsync(Rig.Dept1, "VIP", "Khach VIP");
        (await _rig.Request(Rig.Dept1).Service.Edit(Command(id, "Khach VIP", highlighted: true))).Status.Should().BeTrue();
        var command = new EditGuestClassCommand { Id = id, Code = "VIP", Name = "Doi ten", Status = true, ExpectedUpdatedDate = _rig.StampOf(id) };
        command.IsHighlighted.Should().BeNull("lệnh sửa không có mặc định cho Nổi bật");

        var errors = new List<ValidationResult>();
        Validator.TryValidateObject(command, new ValidationContext(command), errors, validateAllProperties: true).Should().BeFalse();
        errors.Should().Contain(e => e.MemberNames.Contains(nameof(EditGuestClassCommand.IsHighlighted)));

        var response = await _rig.Request(Rig.Dept1).Service.Edit(command);
        (response.Status, response.Field).Should().Be((false, nameof(EditGuestClassCommand.IsHighlighted)));
        _rig.Rows("SELECT Name, IsHighlighted FROM \"GuestClass\"").Should().Equal("Khach VIP|1");
    }

    [Fact]
    public async Task NhatKySua_DoiHaiTruong_DungHaiDong_KhongDoi_KhongDongNaoKhongUpdate()
    {
        var id = await _rig.CreateAsync(Rig.Dept1, "VIP", "Khach VIP");
        var afterCreate = _rig.LogsOf(id).Count;

        var changed = await _rig.Request(Rig.Dept1).Service.Edit(Command(id, "Khach Vang", highlighted: true));

        changed.Status.Should().BeTrue(changed.Message);
        _rig.LogsOf(id).Skip(afterCreate).Should().Equal("Tên: 'Khach VIP' → 'Khach Vang'", "Nổi bật: Không → Có");

        var stamp = _rig.StampOf(id);
        var before = _rig.Rows($"SELECT UpdatedDate, UpdatedUser FROM \"GuestClass\" WHERE Id = {id}");
        var same = await _rig.Request(Rig.Dept1).Service.Edit(Command(id, "Khach Vang", highlighted: true, stamp: stamp));

        same.Status.Should().BeTrue(same.Message);
        _rig.LogsOf(id).Skip(afterCreate).Should().HaveCount(2, "không trường nào đổi ⇒ 0 dòng nhật ký");
        _rig.Rows($"SELECT UpdatedDate, UpdatedUser FROM \"GuestClass\" WHERE Id = {id}").Should().Equal(before, "không đổi gì ⇒ không UPDATE (mốc giữ nguyên)");
    }

    [Fact]
    public async Task XoaDon_DemLaiTrongGiaoDichSerializable_ThamChieuChenVao_BiChan()
    {
        var id = await _rig.CreateAsync(Rig.Dept1, "VIP", "Khach VIP");
        CatalogTransactionProbe? probe = null;
        var request = _rig.Request(Rig.Dept1, inner => probe = new CatalogTransactionProbe(inner));
        probe!.BeforeTransaction = () => _rig.SeedCustomer(1, id);   // khách gán hạng chen vào sau khi hộp xác nhận đã đếm 0

        var response = await request.Service.Delete(id);

        response.Status.Should().BeFalse();
        response.Message.Should().Be("Không thể xoá vì đã có 1 bản ghi khác sử dụng");
        probe.Requested.Should().Equal([IsolationLevel.Serializable], "đếm lại + xoá trong MỘT giao dịch SERIALIZABLE (A-140 C3)");
        _rig.Rows("SELECT COUNT(*) FROM \"GuestClass\"").Should().Equal("1");
    }

    [Fact]
    public void Next_BatBien_LuonTang()
    {
        var created = new DateTime(2026, 12, 1, 10, 0, 0).AddTicks(1234567);
        var updated = created.AddMinutes(5);
        CatalogEditStamp.Next(null, created, created).Should().Be(created.AddTicks(1), "bằng mốc cũ ⇒ cũ + 1 tick");
        CatalogEditStamp.Next(updated, created, updated.AddSeconds(-30)).Should().Be(updated.AddTicks(1), "sớm hơn mốc cũ (đồng hồ lùi) ⇒ cũ + 1 tick");
        CatalogEditStamp.Next(updated, created, updated.AddSeconds(1)).Should().Be(updated.AddSeconds(1), "muộn hơn ⇒ giờ hiện tại");
        CatalogEditStamp.Next(null, created, created.AddDays(1)).Should().Be(created.AddDays(1), "chưa sửa ⇒ so với CreatedDate");
        var future = new DateTime(2100, 1, 1);
        CatalogEditStamp.Next(future, created).Should().Be(future.AddTicks(1), "bản AppClock: mốc đang lưu ở tương lai ⇒ cũ + 1 tick");
        CatalogEditStamp.Of(null, created).Should().Be(created);
        CatalogEditStamp.Matches(null, created, DateTime.SpecifyKind(created, DateTimeKind.Local)).Should().BeTrue("so theo tick, không theo Kind");
    }

    [Fact]
    public async Task Json_MocTraVeQuaMvc_GuiLaiNguyenChuoi_SuaKhop()
    {
        var id = await _rig.CreateAsync(Rig.Dept1, "VIP", "Khach VIP");
        (await _rig.Request(Rig.Dept1).Service.Edit(Command(id, "Khach VIP 2"))).Status.Should().BeTrue("lần sửa đầu để UpdatedDate có đủ 7 chữ số lẻ");
        var dto = (await _rig.Request(Rig.Dept1).Service.GetById(id)).Data!;
        var raw = CatalogMvcJson.RawDate(dto, "updatedDate");   // chuỗi giao diện nhận (DateTimeZoneHandling.Local)

        var command = CatalogMvcJson.Read<EditGuestClassCommand>($$"""{"id":{{id}},"code":"VIP","name":"Khach VIP 3","isHighlighted":false,"status":true,"expectedUpdatedDate":"{{raw}}"}""");
        var response = await _rig.Request(Rig.Dept1).Service.Edit(command);

        response.Status.Should().BeTrue($"mốc đi vòng JSON của MVC phải khớp theo tick ({raw}): {response.Message}");
    }

    [Fact]
    public async Task Sua_MocDangLuuOTuongLai_MocMoiVanTang_CuCongMotTick()
    {
        var id = await _rig.CreateAsync(Rig.Dept1, "VIP", "Khach VIP");
        _rig.ExecuteSql($"UPDATE \"GuestClass\" SET UpdatedDate = '2100-01-01 00:00:00' WHERE Id = {id}");   // đồng hồ máy chủ lùi / mốc ở tương lai
        var old = _rig.StampOf(id);

        (await _rig.Request(Rig.Dept1).Service.Edit(Command(id, "Khach VIP 2"))).Status.Should().BeTrue();

        _rig.StampOf(id).Should().Be(old.AddTicks(1), "mốc mới KHÔNG được lùi về giờ hiện tại (khoá lạc quan sẽ hỏng)");
    }
}
