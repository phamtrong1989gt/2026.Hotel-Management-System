using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.Floor;

/// <summary>Mã tầng KHÔNG đổi được sau khi tạo (R-02-03-20, dev 2026-12-09): đổi Mã ⇒ CODE_IMMUTABLE dưới ô <c>Code</c>, không ghi; giữ Mã thì sửa Tên / Thứ tự được.</summary>
public sealed class FloorCodeImmutableTests : IDisposable
{
    private readonly FloorServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task Sua_DoiMa_BiChan_KhongGhi_GiuMaThiSuaTenDuoc()
    {
        var zone = _rig.SeedZone(1, "KV-A", "Khu A");
        var floor = await _rig.CreateFloorAsync(FloorServiceRig.Dept1, zone, "T01", "Tang 1", order: 2);
        var logs = _rig.Count("SELECT COUNT(*) FROM \"Log\"");

        var changed = await _rig.Request(FloorServiceRig.Dept1).EditStamped(FloorServiceRig.Edit(floor, "T02", "Tang 1", 2, status: true));
        (changed.Status, changed.Field, changed.Message).Should().Be((false, "Code", "Mã không đổi được sau khi tạo"));
        _rig.Rows($"SELECT Code FROM \"Floor\" WHERE Id = {floor}").Should().Equal("T01");
        _rig.Count("SELECT COUNT(*) FROM \"Log\"").Should().Be(logs, "bị chặn ⇒ không ghi nhật ký");

        var rename = await _rig.Request(FloorServiceRig.Dept1).EditStamped(FloorServiceRig.Edit(floor, "T01", "Tang 1 moi", 3, status: true));
        rename.Status.Should().BeTrue(rename.Message);
    }
}
