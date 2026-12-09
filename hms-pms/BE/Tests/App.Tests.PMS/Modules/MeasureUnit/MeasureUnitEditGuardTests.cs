using System.ComponentModel.DataAnnotations;
using System.Data;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Tests.PMS.Modules.CatalogStamp;
using Rig = App.Tests.PMS.Modules.MeasureUnit.MeasureUnitServiceRig;

namespace App.Tests.PMS.Modules.MeasureUnit;

/// <summary>
/// Đợt sửa A-140 cho đơn vị tính: C2 khoá lạc quan (<c>ExpectedUpdatedDate</c> lệch ⇒ ERR-STATE, không ghi; người khác ghi chen giữa lúc kiểm và lúc lưu ⇒ ERR-STATE nhờ concurrency token),
/// C5 nội dung nhật ký từng trường (đổi 2 trường ⇒ đúng 2 dòng; không đổi ⇒ 0 dòng, không UPDATE), C3 xoá đơn đếm lại trong giao dịch SERIALIZABLE.
/// </summary>
public sealed class MeasureUnitEditGuardTests : IDisposable
{
    private readonly Rig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private EditUnitCommand Command(int id, string code, string name, bool status = true, DateTime? stamp = null)
        => new() { Id = id, Code = code, Name = name, Status = status, ExpectedUpdatedDate = stamp ?? _rig.StampOf(id) };

    [Fact]
    public async Task Sua_MocCu_ErrState_KhongGhi_KhongNhatKy()
    {
        var id = await _rig.CreateAsync(Rig.Dept1, "LON", "Lon");
        var opened = _rig.StampOf(id);

        var first = await _rig.Request(Rig.Dept1).Service.Edit(Command(id, "LON", "Lon nho", stamp: opened));
        first.Status.Should().BeTrue(first.Message);
        var logs = _rig.LogsOf(id).Count;

        var stale = await _rig.Request(Rig.Dept1).Service.Edit(Command(id, "LON", "Lon to", status: false, stamp: opened));

        (stale.Status, stale.Message, stale.Field).Should().Be((false, CatalogEditStamp.StateChangedMessage, "ExpectedUpdatedDate"));
        _rig.Rows("SELECT Name, Status FROM \"Unit\"").Should().Equal("Lon nho|1");
        _rig.LogsOf(id).Should().HaveCount(logs, "bị từ chối ⇒ không dòng nhật ký nào");
    }

    [Fact]
    public async Task Sua_LuuGiuHop_DungMocTraVe_LanHaiVanQua()
    {
        var id = await _rig.CreateAsync(Rig.Dept1, "LON", "Lon");
        var first = await _rig.Request(Rig.Dept1).Service.Edit(Command(id, "LON", "Lan mot"));
        first.Status.Should().BeTrue(first.Message);

        var second = await _rig.Request(Rig.Dept1).Service.Edit(Command(id, "LON", "Lan hai", stamp: first.Data!.UpdatedDate!.Value));

        second.Status.Should().BeTrue(second.Message);
    }

    [Fact]
    public async Task Sua_NguoiKhacGhiChenSauKhiKiem_ErrState_KhongGhiDe_KhongNhatKy()
    {
        var id = await _rig.CreateAsync(Rig.Dept1, "LON", "Lon");
        var logs = _rig.LogsOf(id).Count;
        CatalogTransactionProbe? probe = null;
        var request = _rig.Request(Rig.Dept1, inner => probe = new CatalogTransactionProbe(inner));
        probe!.BeforeTransaction = () => _rig.ExecuteSql($"UPDATE \"Unit\" SET Code = 'CHAI', UpdatedDate = '2030-01-01 00:00:00' WHERE Id = {id}");

        var response = await request.Service.Edit(Command(id, "LON", "Lon 2"));

        (response.Status, response.Message, response.Field).Should().Be((false, CatalogEditStamp.StateChangedMessage, "ExpectedUpdatedDate"));
        _rig.Rows("SELECT Code FROM \"Unit\"").Should().Equal("CHAI");
        _rig.LogsOf(id).Should().HaveCount(logs, "giao dịch ghi đã huỷ cả dòng nhật ký");
    }

    [Fact]
    public async Task Sua_ThieuMoc_TuChoi()
    {
        var id = await _rig.CreateAsync(Rig.Dept1, "LON", "Lon");
        var command = new EditUnitCommand { Id = id, Code = "LON", Name = "Doi ten", Status = true };

        var errors = new List<ValidationResult>();
        Validator.TryValidateObject(command, new ValidationContext(command), errors, validateAllProperties: true).Should().BeFalse();
        errors.Should().Contain(e => e.MemberNames.Contains(nameof(EditUnitCommand.ExpectedUpdatedDate)));

        var response = await _rig.Request(Rig.Dept1).Service.Edit(command);
        (response.Status, response.Message).Should().Be((false, CatalogEditStamp.ExpectedRequiredMessage));
        _rig.Rows("SELECT Name FROM \"Unit\"").Should().Equal("Lon");
    }

    [Fact]
    public async Task NhatKySua_DoiHaiTruong_DungHaiDong_KhongDoi_KhongDongNaoKhongUpdate()
    {
        var id = await _rig.CreateAsync(Rig.Dept1, "LON", "Lon");
        var afterCreate = _rig.LogsOf(id).Count;

        var changed = await _rig.Request(Rig.Dept1).Service.Edit(Command(id, "LON", "Lon 2", status: false));

        changed.Status.Should().BeTrue(changed.Message);
        _rig.LogsOf(id).Skip(afterCreate).Should().Equal("Tên: 'Lon' → 'Lon 2'", "Trạng thái: Sử dụng → Ngừng sử dụng");

        var before = _rig.Rows($"SELECT UpdatedDate, UpdatedUser FROM \"Unit\" WHERE Id = {id}");
        var same = await _rig.Request(Rig.Dept1).Service.Edit(Command(id, "LON", "Lon 2", status: false));

        same.Status.Should().BeTrue(same.Message);
        _rig.LogsOf(id).Skip(afterCreate).Should().HaveCount(2, "không trường nào đổi ⇒ 0 dòng nhật ký");
        _rig.Rows($"SELECT UpdatedDate, UpdatedUser FROM \"Unit\" WHERE Id = {id}").Should().Equal(before, "không đổi gì ⇒ không UPDATE (mốc giữ nguyên)");
    }

    [Fact]
    public async Task XoaDon_DemLaiTrongGiaoDichSerializable_ThamChieuChenVao_BiChan()
    {
        var id = await _rig.CreateAsync(Rig.Dept1, "LON", "Lon");
        CatalogTransactionProbe? probe = null;
        var request = _rig.Request(Rig.Dept1, inner => probe = new CatalogTransactionProbe(inner));
        probe!.BeforeTransaction = () => _rig.SeedProduct(1, "SP01", id);   // sản phẩm gắn đơn vị chen vào sau khi hộp xác nhận đã đếm 0

        var response = await request.Service.Delete(id);

        response.Status.Should().BeFalse();
        response.Message.Should().Be("Không thể xoá vì đã có 1 bản ghi khác sử dụng");
        probe.Requested.Should().Equal([IsolationLevel.Serializable], "đếm lại + xoá trong MỘT giao dịch SERIALIZABLE (A-140 C3)");
        _rig.Rows("SELECT COUNT(*) FROM \"Unit\"").Should().Equal("1");
    }

    [Fact]
    public async Task Json_MocTraVeQuaMvc_GuiLaiNguyenChuoi_SuaKhop()
    {
        var id = await _rig.CreateAsync(Rig.Dept1, "LON", "Lon");
        (await _rig.Request(Rig.Dept1).Service.Edit(Command(id, "LON", "Lon 2"))).Status.Should().BeTrue("lần sửa đầu để UpdatedDate có đủ 7 chữ số lẻ");
        var dto = (await _rig.Request(Rig.Dept1).Service.GetById(id)).Data!;
        var raw = CatalogMvcJson.RawDate(dto, "updatedDate");   // chuỗi giao diện nhận (DateTimeZoneHandling.Local)

        var command = CatalogMvcJson.Read<EditUnitCommand>($$"""{"id":{{id}},"code":"LON","name":"Lon 2","status":true,"expectedUpdatedDate":"{{raw}}"}""");
        var response = await _rig.Request(Rig.Dept1).Service.Edit(command);

        response.Status.Should().BeTrue($"mốc đi vòng JSON của MVC phải khớp theo tick ({raw}): {response.Message}");
    }

    [Fact]
    public async Task Sua_MocDangLuuOTuongLai_MocMoiVanTang_CuCongMotTick()
    {
        var id = await _rig.CreateAsync(Rig.Dept1, "LON", "Lon");
        _rig.ExecuteSql($"UPDATE \"Unit\" SET UpdatedDate = '2100-01-01 00:00:00' WHERE Id = {id}");   // đồng hồ máy chủ lùi / mốc ở tương lai
        var old = _rig.StampOf(id);

        (await _rig.Request(Rig.Dept1).Service.Edit(Command(id, "LON", "Lon 2"))).Status.Should().BeTrue();

        _rig.StampOf(id).Should().Be(old.AddTicks(1), "mốc mới KHÔNG được lùi về giờ hiện tại (khoá lạc quan sẽ hỏng)");
    }
}
