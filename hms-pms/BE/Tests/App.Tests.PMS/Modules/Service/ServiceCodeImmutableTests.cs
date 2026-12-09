namespace App.Tests.PMS.Modules.Service;

/// <summary>Mã dịch vụ KHÔNG đổi được sau khi tạo (R-02-10-42, dev 2026-12-09): đổi Mã ở Sửa ⇒ CODE_IMMUTABLE dưới ô <c>Code</c>, không ghi nhật ký; giữ Mã thì sửa Tên được.</summary>
public sealed class ServiceCodeImmutableTests : IDisposable
{
    private readonly ServiceServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task Sua_DoiMa_BiChan_KhongGhi_GiuMaThiSuaTenDuoc()
    {
        var unit = _rig.SeedUnit("DEM", "Dem");
        var type = _rig.SeedType(1, "PHONG", 0, requireRoom: true);
        var id = await _rig.CreateRevenueAsync(ServiceServiceRig.Dept1, type, unit, "PH01");
        var logs = _rig.Count($"SELECT COUNT(*) FROM \"Log\" WHERE ObjectId = '{id}'");

        var current = (await _rig.Request(ServiceServiceRig.Dept1).Service.GetById(id)).Data!;
        var edit = ServiceServiceRig.EditOf(current);
        edit.Code = "PH02";
        var changed = await _rig.Request(ServiceServiceRig.Dept1).Service.Edit(edit);
        (changed.Status, changed.Field, changed.Message).Should().Be((false, "Code", "Mã không đổi được sau khi tạo"));
        _rig.Rows($"SELECT Code FROM \"Service\" WHERE Id = {id}").Should().Equal("PH01");
        _rig.Count($"SELECT COUNT(*) FROM \"Log\" WHERE ObjectId = '{id}'").Should().Be(logs, "bị chặn ⇒ không ghi nhật ký");

        var rename = ServiceServiceRig.EditOf(current);
        rename.Name = "Phong moi";
        var saved = await _rig.Request(ServiceServiceRig.Dept1).Service.Edit(rename);
        saved.Status.Should().BeTrue(saved.Message);
    }
}
