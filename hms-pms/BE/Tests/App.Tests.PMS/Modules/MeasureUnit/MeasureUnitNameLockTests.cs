using System.Data;
using App.Modules.PMS.Application.Command;
using App.Tests.PMS.Modules.CatalogStamp;
using Rig = App.Tests.PMS.Modules.MeasureUnit.MeasureUnitServiceRig;

namespace App.Tests.PMS.Modules.MeasureUnit;

/// <summary>
/// Đơn vị tính ĐÃ DÙNG (còn dịch vụ hoặc sản phẩm tham chiếu) thì KHÔNG đổi được Tên (R-01-03-11, dev 2026-12-09 «toàn vẹn danh mục»): đếm tham chiếu TRONG giao dịch SERIALIZABLE ⇒ UNIT_NAME_LOCKED
/// «Đơn vị tính đã được dùng nên không đổi được Tên» dưới ô <c>Name</c>, không ghi, không nhật ký; đơn vị CHƯA dùng đổi Tên được; đổi Trạng thái của đơn vị đã dùng vẫn được (Tên giữ nguyên);
/// Mã không đổi được sau khi tạo (R-01-03-6); cờ xác nhận đổi tên cũ (<c>ConfirmUnitRename</c>) của client cũ bị bỏ qua, không lỗi (R-01-03-13).
/// </summary>
public sealed class MeasureUnitNameLockTests : IDisposable
{
    private const string NameLocked = "Đơn vị tính đã được dùng nên không đổi được Tên";

    private readonly Rig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private EditUnitCommand Command(int id, string code, string name, bool status = true)
        => new() { Id = id, Code = code, Name = name, Status = status, ExpectedUpdatedDate = _rig.StampOf(id) };

    [Theory]
    [InlineData("service")]
    [InlineData("product")]
    public async Task DoiTen_DonViDaDung_BiKhoa_KhongGhi_KhongNhatKy(string usedBy)
    {
        var id = await _rig.CreateAsync(Rig.Dept1, "LON", "Lon");
        if (usedBy == "service") _rig.SeedService(1, "DV01", id); else _rig.SeedProduct(1, "SP01", id);
        var logs = _rig.LogsOf(id).Count;

        var response = await _rig.Request(Rig.Dept1).Service.Edit(Command(id, "LON", "Lon 2"));

        (response.Status, response.Message, response.Field).Should().Be((false, NameLocked, "Name"));
        _rig.Rows($"SELECT Name FROM \"Unit\" WHERE Id = {id}").Should().Equal("Lon");
        _rig.LogsOf(id).Should().HaveCount(logs, "bị khoá ⇒ không ghi nhật ký");
    }

    [Fact]
    public async Task DonViDaDung_DoiTrangThaiVanDuoc_TenGiuNguyen_ConDonViChuaDungDoiTenDuocTrongSerializable()
    {
        var used = await _rig.CreateAsync(Rig.Dept1, "LON", "Lon");
        _rig.SeedProduct(1, "SP01", used);
        var stop = await _rig.Request(Rig.Dept1).Service.Edit(Command(used, "LON", "Lon", status: false));
        stop.Status.Should().BeTrue("không đổi Tên ⇒ không bị khoá; đơn vị đã dùng vẫn ngừng sử dụng được: " + stop.Message);
        _rig.Rows($"SELECT Name, Status FROM \"Unit\" WHERE Id = {used}").Should().Equal("Lon|0");

        var free = await _rig.CreateAsync(Rig.Dept1, "CHAI", "Chai");
        var request = _rig.Request(Rig.Dept1);
        var rename = await request.Service.Edit(Command(free, "CHAI", "Chai thuy tinh"));
        rename.Status.Should().BeTrue("đơn vị chưa dùng đổi Tên được: " + rename.Message);
        _rig.Rows($"SELECT Name FROM \"Unit\" WHERE Id = {free}").Should().Equal("Chai thuy tinh");
    }

    [Fact]
    public async Task DoiMa_BiChanCodeImmutable_KeCaKhiChuaDung()
    {
        var id = await _rig.CreateAsync(Rig.Dept1, "LON", "Lon");
        var logs = _rig.LogsOf(id).Count;

        var response = await _rig.Request(Rig.Dept1).Service.Edit(Command(id, "LON2", "Lon"));

        (response.Status, response.Message, response.Field).Should().Be((false, "Mã không đổi được sau khi tạo", "Code"));
        _rig.Rows($"SELECT Code FROM \"Unit\" WHERE Id = {id}").Should().Equal("LON");
        _rig.LogsOf(id).Should().HaveCount(logs);
    }

    [Fact]
    public async Task ClientCu_GuiConfirmUnitRename_BiBoQua_DonViDaDungVanBiKhoaTen()
    {
        var id = await _rig.CreateAsync(Rig.Dept1, "LON", "Lon");
        _rig.SeedProduct(1, "SP01", id);
        var raw = CatalogMvcJson.RawDate(new { updatedDate = _rig.StampOf(id) }, "updatedDate");
        var command = CatalogMvcJson.Read<EditUnitCommand>($$"""{"id":{{id}},"code":"LON","name":"Lon 2","status":true,"confirmUnitRename":true,"expectedUpdatedDate":"{{raw}}"}""");

        var response = await _rig.Request(Rig.Dept1).Service.Edit(command);

        (response.Status, response.Message, response.Field).Should().Be((false, NameLocked, "Name"), "cờ xác nhận cũ không còn tác dụng — không có đường «tôi biết rồi, cứ đổi»");
        _rig.Rows($"SELECT Name FROM \"Unit\" WHERE Id = {id}").Should().Equal("Lon");
    }
}
