using App.Modules.PMS.Domain;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.Zone;

/// <summary>
/// Ca cạnh biên «khu vực CHỈ có tầng đang Sử dụng, 0 phòng» (A-140, review lô 3: ba đột biến bỏ phần đếm TẦNG ở CHILD_ACTIVE / CountReferences / IN_USE đều SỐNG vì mọi ca cũ đều có phòng — lessons #3).
/// Mỗi luật phải thấy được tầng một mình: Sửa Ngừng ⇒ CHILD_ACTIVE «1 tầng và 0 phòng»; Ngừng hàng loạt ⇒ CHILD_ACTIVE; Xoá đơn / hàng loạt ⇒ IN_USE «1 bản ghi»; CountReferences ⇒ dòng Floor.
/// </summary>
public sealed class ZoneFloorOnlyGuardTests : IDisposable
{
    private readonly ZoneServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    /// <summary>Khu vực chỉ có MỘT tầng đang Sử dụng (không phòng): mọi đường chặn đều đếm tầng; bản ghi giữ nguyên, Status vẫn 1.</summary>
    [Fact]
    public async Task ChiCoTangDangSuDung_KhongPhong_MoiDuongChanDeuDemTang()
    {
        var zone = await _rig.CreateZoneAsync(ZoneServiceRig.Dept1, "KV01", "Khu A");
        _rig.SeedFloor(hotelId: 1, zoneId: zone, code: "T1", active: true);

        var stop = await _rig.Request(ZoneServiceRig.Dept1).EditStamped(new() { Id = zone, Code = "KV01", Name = "Khu A", Type = EZoneType.Hotel, Status = false });
        stop.Status.Should().BeFalse("còn tầng đang Sử dụng ⇒ CHILD_ACTIVE dù không có phòng");
        stop.Field.Should().Be("Status");
        stop.Message.Should().Be("Khu vực còn 1 tầng và 0 phòng đang Sử dụng, không thể ngừng sử dụng");

        var batchStop = await _rig.Request(ZoneServiceRig.Dept1).Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [zone] });
        batchStop.Data!.SuccessIds.Should().BeEmpty();
        batchStop.Data.Failed.Should().ContainSingle(f => f.Id == zone && f.Code == "CHILD_ACTIVE" && f.Message == "Khu vực còn 1 tầng và 0 phòng đang Sử dụng, không thể ngừng sử dụng");
        _rig.Rows($"SELECT Status FROM \"Zone\" WHERE Id = {zone}").Should().Equal("1");

        var remove = await _rig.Request(ZoneServiceRig.Dept1).Service.Delete(zone);
        remove.Status.Should().BeFalse();
        remove.Message.Should().Be("Không thể xoá vì đã có 1 bản ghi khác sử dụng");

        var batchRemove = await _rig.Request(ZoneServiceRig.Dept1).Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [zone], ConfirmIrreversible = true });
        batchRemove.Data!.SuccessIds.Should().BeEmpty();
        batchRemove.Data.Failed.Should().ContainSingle(f => f.Id == zone && f.Code == "IN_USE" && f.Message == "Không thể xoá vì đã có 1 bản ghi khác sử dụng");
        _rig.Count($"SELECT COUNT(*) FROM \"Zone\" WHERE Id = {zone}").Should().Be(1, "giữ bản ghi khi còn tầng");

        var refs = await _rig.Request(ZoneServiceRig.Dept1).Service.CountReferences(zone);
        var floor = refs.Data!.Should().ContainSingle().Subject;
        (floor.TableName, floor.Count, floor.ActiveCount).Should().Be(("Floor", 1, 1));

        var batchRefs = await _rig.Request(ZoneServiceRig.Dept1).Service.CountReferencesBatch(new BatchActionRequest { SelectedIds = [zone] });
        batchRefs.Data!.Select(x => (x.Code, x.Count, x.ActiveCount)).Should().Equal(("KV01", 1, 1));
    }

    /// <summary>Tầng đã NGỪNG (0 phòng): Ngừng khu vực qua được (chỉ còn con đã ngừng), nhưng Xoá vẫn bị IN_USE vì đếm MỌI trạng thái.</summary>
    [Fact]
    public async Task ChiCoTangDaNgung_NgungDuoc_NhungXoaVanBiChan()
    {
        var zone = await _rig.CreateZoneAsync(ZoneServiceRig.Dept1, "KV01", "Khu A");
        _rig.SeedFloor(hotelId: 1, zoneId: zone, code: "T1", active: false);

        (await _rig.Request(ZoneServiceRig.Dept1).EditStamped(new() { Id = zone, Code = "KV01", Name = "Khu A", Type = EZoneType.Hotel, Status = false })).Status.Should().BeTrue();
        var remove = await _rig.Request(ZoneServiceRig.Dept1).Service.Delete(zone);
        remove.Message.Should().Be("Không thể xoá vì đã có 1 bản ghi khác sử dụng");
    }
}
