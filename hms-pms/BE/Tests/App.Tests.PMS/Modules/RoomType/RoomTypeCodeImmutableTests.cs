using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.RoomType;

/// <summary>Mã hạng phòng KHÔNG đổi được sau khi tạo (R-02-04-21, dev 2026-12-09): đổi Mã ⇒ CODE_IMMUTABLE dưới ô <c>Code</c>, không ghi; giữ Mã thì sửa Tên được.</summary>
public sealed class RoomTypeCodeImmutableTests : IDisposable
{
    private readonly RoomTypeServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task Sua_DoiMa_BiChan_KhongGhi_GiuMaThiSuaTenDuoc()
    {
        var id = await _rig.CreateRoomTypeAsync(RoomTypeServiceRig.Dept1, "STD", "Standard");
        var logs = _rig.Count("SELECT COUNT(*) FROM \"Log\"");

        var changed = await _rig.Request(RoomTypeServiceRig.Dept1).EditStamped(new() { Id = id, Code = "STD2", Name = "Standard", GuestNumber = 2, Order = 1, Status = true });
        (changed.Status, changed.Field, changed.Message).Should().Be((false, "Code", "Mã không đổi được sau khi tạo"));
        _rig.Rows($"SELECT Code FROM \"RoomType\" WHERE Id = {id}").Should().Equal("STD");
        _rig.Count("SELECT COUNT(*) FROM \"Log\"").Should().Be(logs, "bị chặn ⇒ không ghi nhật ký");

        var rename = await _rig.Request(RoomTypeServiceRig.Dept1).EditStamped(new() { Id = id, Code = "STD", Name = "Standard moi", GuestNumber = 2, Order = 1, Status = true });
        rename.Status.Should().BeTrue(rename.Message);
    }
}
