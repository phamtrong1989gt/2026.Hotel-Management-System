using System.ComponentModel.DataAnnotations;
using System.Data;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Tests.PMS.Modules.CatalogStamp;
using PTCore.Domain.Core;
using Rig = App.Tests.PMS.Modules.BookingStatus.BookingStatusServiceRig;

namespace App.Tests.PMS.Modules.BookingStatus;

/// <summary>
/// Đợt sửa A-140 cho nguồn đặt phòng: C2 khoá lạc quan (Đặt Ngừng sử dụng hàng loạt rồi lưu hộp Sửa mở từ trước ⇒ ERR-STATE, không bật lại; người khác ghi chen ⇒ ERR-STATE),
/// C5 nội dung nhật ký từng trường, C3 xoá đơn SERIALIZABLE + xoá hàng loạt đếm tham chiếu TRONG giao dịch của lô (đơn chen vào sau khi lô đã nạp ⇒ IN_USE, không xoá).
/// </summary>
public sealed class BookingStatusEditGuardTests : IDisposable
{
    private readonly Rig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private EditBookingStatusCommand Command(int id, string code, string name, bool status = true, DateTime? stamp = null)
        => new() { Id = id, Code = code, Name = name, Status = status, ExpectedUpdatedDate = stamp ?? _rig.StampOf(id) };

    [Fact]
    public async Task Sua_SauKhiNgungHangLoat_MocCu_ErrState_KhongBatLai()
    {
        var id = await _rig.CreateAsync(Rig.Dept1, "OTA", "Booking OTA");
        var opened = _rig.StampOf(id);   // hộp Sửa mở với Trạng thái = Sử dụng
        var off = await _rig.Request(Rig.Dept1).Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [id] });
        off.Data!.SuccessIds.Should().Equal(id);
        var logs = _rig.LogsOf(id).Count;

        var stale = await _rig.Request(Rig.Dept1).Service.Edit(Command(id, "OTA", "Booking OTA moi", status: true, stamp: opened));

        (stale.Status, stale.Message, stale.Field).Should().Be((false, CatalogEditStamp.StateChangedMessage, "ExpectedUpdatedDate"));
        _rig.Rows("SELECT Name, Status FROM \"BookingStatus\"").Should().Equal(["Booking OTA|0"], "không lặng lẽ bật lại nguồn vừa bị ngừng (lessons #20)");
        _rig.LogsOf(id).Should().HaveCount(logs);

        var fresh = await _rig.Request(Rig.Dept1).Service.Edit(Command(id, "OTA", "Booking OTA moi", status: false));
        fresh.Status.Should().BeTrue(fresh.Message);
    }

    [Fact]
    public async Task Sua_NguoiKhacGhiChenSauKhiKiem_ErrState_KhongGhiDe_KhongNhatKy()
    {
        var id = await _rig.CreateAsync(Rig.Dept1, "OTA", "Booking OTA");
        var logs = _rig.LogsOf(id).Count;
        CatalogTransactionProbe? probe = null;
        var request = _rig.Request(Rig.Dept1, inner => probe = new CatalogTransactionProbe(inner));
        probe!.BeforeTransaction = () => _rig.ExecuteSql($"UPDATE \"BookingStatus\" SET Status = 0, UpdatedDate = '2030-01-01 00:00:00' WHERE Id = {id}");

        var response = await request.Service.Edit(Command(id, "OTA", "Doi ten"));

        (response.Status, response.Message, response.Field).Should().Be((false, CatalogEditStamp.StateChangedMessage, "ExpectedUpdatedDate"));
        _rig.Rows("SELECT Name, Status FROM \"BookingStatus\"").Should().Equal("Booking OTA|0");
        _rig.LogsOf(id).Should().HaveCount(logs, "giao dịch ghi đã huỷ cả dòng nhật ký");
    }

    [Fact]
    public async Task Sua_ThieuMoc_TuChoi()
    {
        var id = await _rig.CreateAsync(Rig.Dept1, "OTA", "Booking OTA");
        var command = new EditBookingStatusCommand { Id = id, Code = "OTA", Name = "Doi ten", Status = true };

        var errors = new List<ValidationResult>();
        Validator.TryValidateObject(command, new ValidationContext(command), errors, validateAllProperties: true).Should().BeFalse();
        errors.Should().Contain(e => e.MemberNames.Contains(nameof(EditBookingStatusCommand.ExpectedUpdatedDate)));

        var response = await _rig.Request(Rig.Dept1).Service.Edit(command);
        (response.Status, response.Message).Should().Be((false, CatalogEditStamp.ExpectedRequiredMessage));
        _rig.Rows("SELECT Name FROM \"BookingStatus\"").Should().Equal("Booking OTA");
    }

    [Fact]
    public async Task NhatKySua_DoiHaiTruong_DungHaiDong_KhongDoi_KhongDongNaoKhongUpdate()
    {
        var id = await _rig.CreateAsync(Rig.Dept1, "OTA", "Booking OTA");
        var afterCreate = _rig.LogsOf(id).Count;

        var changed = await _rig.Request(Rig.Dept1).Service.Edit(Command(id, "OTA", "Kenh OTA", status: false));

        changed.Status.Should().BeTrue(changed.Message);
        _rig.LogsOf(id).Skip(afterCreate).Should().Equal("Tên: 'Booking OTA' → 'Kenh OTA'", "Trạng thái: Sử dụng → Ngừng sử dụng");

        var before = _rig.Rows($"SELECT UpdatedDate, UpdatedUser FROM \"BookingStatus\" WHERE Id = {id}");
        var same = await _rig.Request(Rig.Dept1).Service.Edit(Command(id, "OTA", "Kenh OTA", status: false));

        same.Status.Should().BeTrue(same.Message);
        _rig.LogsOf(id).Skip(afterCreate).Should().HaveCount(2, "không trường nào đổi ⇒ 0 dòng nhật ký");
        _rig.Rows($"SELECT UpdatedDate, UpdatedUser FROM \"BookingStatus\" WHERE Id = {id}").Should().Equal(before, "không đổi gì ⇒ không UPDATE (mốc giữ nguyên)");
    }

    [Fact]
    public async Task XoaDon_DemLaiTrongGiaoDichSerializable_DonChenVao_BiChan()
    {
        var id = await _rig.CreateAsync(Rig.Dept1, "OTA", "Booking OTA");
        CatalogTransactionProbe? probe = null;
        var request = _rig.Request(Rig.Dept1, inner => probe = new CatalogTransactionProbe(inner));
        probe!.BeforeTransaction = () => _rig.SeedReservation(1, id);

        var response = await request.Service.Delete(id);

        response.Status.Should().BeFalse();
        response.Message.Should().Be("Không thể xoá vì đã có 1 bản ghi khác sử dụng");
        probe.Requested.Should().Equal([IsolationLevel.Serializable], "đếm lại + xoá trong MỘT giao dịch SERIALIZABLE (A-140 C3)");
        _rig.Rows("SELECT COUNT(*) FROM \"BookingStatus\"").Should().Equal("1");
    }

    [Fact]
    public async Task XoaHangLoat_DonChenVaoSauKhiLoDaNap_DemTrongGiaoDich_InUse_KhongXoa()
    {
        var used = await _rig.CreateAsync(Rig.Dept1, "OTA", "Booking OTA");
        var free = await _rig.CreateAsync(Rig.Dept1, "WEB", "Website");
        CatalogTransactionProbe? probe = null;
        var request = _rig.Request(Rig.Dept1, inner => probe = new CatalogTransactionProbe(inner));
        // Đơn đặt phòng gán nguồn được tạo SAU khi lô đã nạp và qua bước kiểm ngoài giao dịch, TRƯỚC giao dịch xoá của lô.
        probe!.BeforeTransaction = () => _rig.SeedReservation(1, used);

        var deleted = await request.Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [used, free], ConfirmIrreversible = true });

        deleted.Data!.SuccessIds.Should().Equal(free);
        deleted.Data.Failed.Select(f => (f.Id, f.Code, f.Message)).Should().Equal((used, "IN_USE", "Không thể xoá vì đã có 1 bản ghi khác sử dụng"));
        probe.Requested.First().Should().Be(IsolationLevel.Serializable, "giao dịch của lô atomic chạy SERIALIZABLE (AtomicIsolationLevel)");
        _rig.Rows("SELECT Code FROM \"BookingStatus\"").Should().Equal("OTA");
    }

    [Fact]
    public async Task Json_MocTraVeQuaMvc_GuiLaiNguyenChuoi_SuaKhop()
    {
        var id = await _rig.CreateAsync(Rig.Dept1, "OTA", "Booking OTA");
        (await _rig.Request(Rig.Dept1).Service.Edit(Command(id, "OTA", "Booking OTA 2"))).Status.Should().BeTrue("lần sửa đầu để UpdatedDate có đủ 7 chữ số lẻ");
        var dto = (await _rig.Request(Rig.Dept1).Service.GetById(id)).Data!;
        var raw = CatalogMvcJson.RawDate(dto, "updatedDate");   // chuỗi giao diện nhận (DateTimeZoneHandling.Local)

        var command = CatalogMvcJson.Read<EditBookingStatusCommand>($$"""{"id":{{id}},"code":"OTA2","name":"Booking OTA 2","status":true,"expectedUpdatedDate":"{{raw}}"}""");
        var response = await _rig.Request(Rig.Dept1).Service.Edit(command);

        response.Status.Should().BeTrue($"mốc đi vòng JSON của MVC phải khớp theo tick ({raw}): {response.Message}");
    }

    [Fact]
    public async Task Sua_MocDangLuuOTuongLai_MocMoiVanTang_CuCongMotTick()
    {
        var id = await _rig.CreateAsync(Rig.Dept1, "OTA", "Booking OTA");
        _rig.ExecuteSql($"UPDATE \"BookingStatus\" SET UpdatedDate = '2100-01-01 00:00:00' WHERE Id = {id}");   // đồng hồ máy chủ lùi / mốc ở tương lai
        var old = _rig.StampOf(id);

        (await _rig.Request(Rig.Dept1).Service.Edit(Command(id, "OTA", "Booking OTA 2"))).Status.Should().BeTrue();

        _rig.StampOf(id).Should().Be(old.AddTicks(1), "mốc mới KHÔNG được lùi về giờ hiện tại (khoá lạc quan sẽ hỏng)");
    }

    [Fact]
    public async Task BatTatHangLoat_MocDangLuuOTuongLai_MocMoiVanTang()
    {
        var on = await _rig.CreateAsync(Rig.Dept1, "OTA", "Booking OTA");
        var off = await _rig.CreateAsync(Rig.Dept1, "WEB", "Website", status: false);
        _rig.ExecuteSql($"UPDATE \"BookingStatus\" SET UpdatedDate = '2100-01-01 00:00:00' WHERE Id IN ({on}, {off})");
        var oldOn = _rig.StampOf(on);
        var oldOff = _rig.StampOf(off);

        (await _rig.Request(Rig.Dept1).Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [on] })).Data!.SuccessIds.Should().Equal(on);
        (await _rig.Request(Rig.Dept1).Service.BatchActivateAsync(new BatchActionRequest { SelectedIds = [off] })).Data!.SuccessIds.Should().Equal(off);

        _rig.StampOf(on).Should().Be(oldOn.AddTicks(1), "Ngừng hàng loạt: mốc KHÔNG lùi về ctx.Now");
        _rig.StampOf(off).Should().Be(oldOff.AddTicks(1), "Sử dụng hàng loạt: mốc KHÔNG lùi về ctx.Now");
    }
}
