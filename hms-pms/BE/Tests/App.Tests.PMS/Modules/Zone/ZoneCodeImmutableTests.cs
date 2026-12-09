using App.Modules.PMS.Domain;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.Zone;

/// <summary>
/// Mã khu vực KHÔNG đổi được sau khi tạo (R-02-02-20, dev 2026-12-09 «toàn vẹn danh mục»): lệnh Sửa mang Mã khác mã đang lưu (kể cả chỉ khác hoa thường) ⇒ từ chối «Mã không đổi được sau khi tạo»
/// dưới ô <c>Code</c> (CODE_IMMUTABLE), không ghi, không nhật ký; giữ nguyên Mã thì Tên / Loại / Trạng thái vẫn sửa được.
/// </summary>
public sealed class ZoneCodeImmutableTests : IDisposable
{
    private readonly ZoneServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task Sua_DoiMa_BiChan_KhongGhi_GiuMaThiSuaTenDuoc()
    {
        var id = await _rig.CreateZoneAsync(ZoneServiceRig.Dept1, "KV01", "Khu A");
        var logs = _rig.Count("SELECT COUNT(*) FROM \"Log\"");

        var changed = await _rig.Request(ZoneServiceRig.Dept1).EditStamped(new() { Id = id, Code = "KV02", Name = "Khu A", Type = EZoneType.Hotel, Status = true });
        (changed.Status, changed.Field, changed.Message).Should().Be((false, "Code", "Mã không đổi được sau khi tạo"));
        var caseOnly = await _rig.Request(ZoneServiceRig.Dept1).EditStamped(new() { Id = id, Code = "kv01", Name = "Khu A", Type = EZoneType.Hotel, Status = true });
        (caseOnly.Status, caseOnly.Field).Should().Be((false, "Code"), "chỉ đổi hoa thường cũng là đổi Mã");
        _rig.Rows($"SELECT Code, Name FROM \"Zone\" WHERE Id = {id}").Should().Equal("KV01|Khu A");
        _rig.Count("SELECT COUNT(*) FROM \"Log\"").Should().Be(logs, "bị chặn ⇒ không ghi nhật ký");

        var rename = await _rig.Request(ZoneServiceRig.Dept1).EditStamped(new() { Id = id, Code = "KV01", Name = "Khu A moi", Type = EZoneType.Hotel, Status = true });
        rename.Status.Should().BeTrue(rename.Message);
        _rig.Rows($"SELECT Code, Name FROM \"Zone\" WHERE Id = {id}").Should().Equal("KV01|Khu A moi");
    }
}
