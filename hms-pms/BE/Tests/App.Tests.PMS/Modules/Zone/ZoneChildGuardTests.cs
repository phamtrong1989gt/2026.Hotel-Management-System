using App.Modules.PMS.Domain;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.Zone;

/// <summary>
/// (d) CHẶN THEO CON (R-02-02-10/11/14): đổi Loại sang khác Hotel khi còn phòng ⇒ ZONE_HAS_ROOMS (dưới ô Loại); Ngừng sử dụng khi còn tầng / phòng ĐANG Sử dụng ⇒ CHILD_ACTIVE nêu số tầng + số phòng (dưới ô Trạng thái); Xoá (đơn và hàng loạt) khi còn tầng / phòng (mọi trạng thái) ⇒ IN_USE.
/// Đếm qua repository CÓ PHẠM VI nên chỉ tính tầng / phòng của khách sạn của vai trò (tầng / phòng khách sạn khác trỏ cùng <c>ZoneId</c> không bị tính). Tầng / phòng nạp bằng SQL thô (module Tầng / Phòng chưa có).
/// </summary>
public sealed class ZoneChildGuardTests : IDisposable
{
    private readonly ZoneServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    /// <summary>ZONE_HAS_ROOMS: còn phòng (kể cả đã ngừng) ⇒ không đổi Loại sang Bếp; đổi tên / giữ Loại Hotel vẫn được; phòng của khách sạn khác không tính; Xoá bị chặn IN_USE kèm đúng số (đơn lẻ và hàng loạt); CountReferences nêu bảng + số.</summary>
    [Fact]
    public async Task DoiLoaiKhiConPhong_ZONE_HAS_ROOMS_VaXoaBiChan_IN_USE()
    {
        var zone = await _rig.CreateZoneAsync(ZoneServiceRig.Dept1, "KV01", "Khu A", EZoneType.Hotel);
        var free = await _rig.CreateZoneAsync(ZoneServiceRig.Dept1, "KV02", "Khu B", EZoneType.Hotel);
        _rig.SeedRoom(hotelId: 1, zoneId: zone, code: "101", active: false);   // phòng ĐÃ NGỪNG vẫn chặn đổi Loại (mọi trạng thái)
        _rig.SeedRoom(hotelId: 2, zoneId: free, code: "X99", active: true);     // phòng của khách sạn KHÁC trỏ cùng ZoneId — không tính

        var change = await _rig.Request(ZoneServiceRig.Dept1).Service.Edit(new() { Id = zone, Code = "KV01", Name = "Khu A", Type = EZoneType.Kitchen, Status = true });
        change.Status.Should().BeFalse();
        change.Field.Should().Be("Type");
        change.Message.Should().Be("Khu vực đang có phòng, không thể đổi sang loại khác Hotel");
        _rig.Rows($"SELECT Type FROM \"Zone\" WHERE Id = {zone}").Should().Equal("0");

        var rename = await _rig.Request(ZoneServiceRig.Dept1).Service.Edit(new() { Id = zone, Code = "KV01", Name = "Khu A moi", Type = EZoneType.Hotel, Status = true });
        rename.Status.Should().BeTrue("Loại không đổi ⇒ không kiểm phòng");

        var otherHotelRoomIgnored = await _rig.Request(ZoneServiceRig.Dept1).Service.Edit(new() { Id = free, Code = "KV02", Name = "Khu B", Type = EZoneType.Kitchen, Status = true });
        otherHotelRoomIgnored.Status.Should().BeTrue("phòng của khách sạn khác không tính vào ZONE_HAS_ROOMS");

        var remove = await _rig.Request(ZoneServiceRig.Dept1).Service.Delete(zone);
        remove.Status.Should().BeFalse();
        remove.Message.Should().Be("Không thể xoá vì đã có 1 bản ghi khác sử dụng");
        _rig.Count($"SELECT COUNT(*) FROM \"Zone\" WHERE Id = {zone}").Should().Be(1, "giữ bản ghi khi còn tham chiếu");

        var refs = await _rig.Request(ZoneServiceRig.Dept1).Service.CountReferences(zone);
        var room = refs.Data!.Should().ContainSingle().Subject;
        (room.TableName, room.Count, room.ActiveCount).Should().Be(("Room", 1, 0));

        // Xoá hàng loạt: cùng luật — dòng còn phòng bị loại IN_USE, dòng chỉ còn phòng của khách sạn khác (không tính) xoá được, Id không còn ⇒ NOT_FOUND.
        var batch = await _rig.Request(ZoneServiceRig.Dept1).Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [zone, free, 9999], ConfirmIrreversible = true });
        batch.Data!.SuccessIds.Should().Equal(free);
        batch.Data.Failed.Should().ContainSingle(f => f.Id == zone && f.Code == "IN_USE" && f.Message == "Không thể xoá vì đã có 1 bản ghi khác sử dụng");
        batch.Data.Failed.Should().ContainSingle(f => f.Id == 9999 && f.Code == "NOT_FOUND");
        _rig.Rows("SELECT Code FROM \"Zone\" ORDER BY Code").Should().Equal("KV01");
    }

    /// <summary>CHILD_ACTIVE: Sửa Ngừng sử dụng khi còn tầng / phòng ĐANG Sử dụng ⇒ chặn nêu «N tầng và M phòng»; chỉ còn con đã ngừng ⇒ qua (không ép xác nhận); hàng loạt: dòng bị chặn thất bại CHILD_ACTIVE, dòng khác vẫn xử lý; CountReferencesBatch nêu số từng dòng.</summary>
    [Fact]
    public async Task NgungSuDung_ConTangPhongDangSuDung_CHILD_ACTIVE_Sua_VaHangLoat()
    {
        var busy = await _rig.CreateZoneAsync(ZoneServiceRig.Dept1, "KV01", "Khu A");
        var quiet = await _rig.CreateZoneAsync(ZoneServiceRig.Dept1, "KV02", "Khu B");
        var empty = await _rig.CreateZoneAsync(ZoneServiceRig.Dept1, "KV03", "Khu C");
        var single = await _rig.CreateZoneAsync(ZoneServiceRig.Dept1, "KV04", "Khu D");
        _rig.SeedFloor(1, busy, "T1", active: true);
        _rig.SeedRoom(1, busy, "101", active: true);
        _rig.SeedRoom(1, busy, "102", active: true);
        _rig.SeedRoom(1, busy, "103", active: false);
        _rig.SeedFloor(1, quiet, "T2", active: false);   // chỉ còn con đã ngừng
        _rig.SeedRoom(1, single, "201", active: true);

        var blocked = await _rig.Request(ZoneServiceRig.Dept1).Service.Edit(new() { Id = single, Code = "KV04", Name = "Khu D", Type = EZoneType.Hotel, Status = false });
        blocked.Status.Should().BeFalse();
        blocked.Field.Should().Be("Status");
        blocked.Message.Should().Be("Khu vực còn 0 tầng và 1 phòng đang Sử dụng, không thể ngừng sử dụng");
        _rig.Rows($"SELECT Status FROM \"Zone\" WHERE Id = {single}").Should().Equal("1");

        var counts = await _rig.Request(ZoneServiceRig.Dept1).Service.CountReferencesBatch(new BatchActionRequest { SelectedIds = [busy, quiet, empty] });
        counts.Data!.Select(x => (x.Code, x.Count, x.ActiveCount)).Should().Equal(("KV01", 4, 3), ("KV02", 1, 0));   // KV03 không có tham chiếu ⇒ vắng mặt

        var batch = await _rig.Request(ZoneServiceRig.Dept1).Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [busy, quiet, empty, 9999] });
        batch.Data!.SuccessIds.Should().BeEquivalentTo([quiet, empty]);
        batch.Data.Failed.Should().ContainSingle(f => f.Id == busy && f.Code == "CHILD_ACTIVE" && f.Message == "Khu vực còn 1 tầng và 2 phòng đang Sử dụng, không thể ngừng sử dụng");
        batch.Data.Failed.Should().ContainSingle(f => f.Id == 9999 && f.Code == "NOT_FOUND");
        _rig.Rows("SELECT Code, Status FROM \"Zone\" ORDER BY Code").Should().Equal("KV01|1", "KV02|0", "KV03|0", "KV04|1");

        var single2 = await _rig.Request(ZoneServiceRig.Dept1).Service.Edit(new() { Id = quiet, Code = "KV02", Name = "Khu B", Type = EZoneType.Hotel, Status = true });
        single2.Status.Should().BeTrue("bật lại làm được ngay, không điều kiện");
        var stopQuiet = await _rig.Request(ZoneServiceRig.Dept1).Service.Edit(new() { Id = quiet, Code = "KV02", Name = "Khu B", Type = EZoneType.Hotel, Status = false });
        stopQuiet.Status.Should().BeTrue("chỉ còn con đã ngừng ⇒ máy chủ không ép xác nhận (cảnh báo M4 là của giao diện)");
    }
}
