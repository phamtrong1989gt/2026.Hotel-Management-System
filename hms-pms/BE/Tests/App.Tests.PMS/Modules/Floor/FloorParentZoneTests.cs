using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.Floor;

/// <summary>
/// (d) CHẶN THEO KHU VỰC CHA (R-02-03-11, PARENT_INACTIVE; PRD 9.6 / 9.7; decisions #5 / #16): THÊM tầng dưới khu vực Ngừng sử dụng ⇒ «Khu vực [Mã] đã ngừng sử dụng» dưới ô Khu vực (không ghi);
/// BẬT LẠI tầng (Sửa) khi khu vực cha đang Ngừng sử dụng ⇒ «Hãy dùng lại khu vực [Mã] trước» dưới ô Trạng thái; Đặt Sử dụng hàng loạt chặn THEO DÒNG (dòng dưới khu vực đang Sử dụng vẫn bật). Khu vực không đổi khi sửa (R-02-03-2).
/// Ô chọn của hộp Thêm (<c>SearchActiveZones</c>) CHỈ liệt kê khu vực đang Sử dụng, ô lọc (<c>SearchZones</c>) liệt kê mọi trạng thái — và chỉ khu vực của khách sạn của vai trò.
/// </summary>
public sealed class FloorParentZoneTests : IDisposable
{
    private readonly FloorServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    /// <summary>
    /// Thêm dưới khu vực Ngừng sử dụng bị chặn đúng câu + đúng ô, không ghi; khu vực đang Sử dụng thì thêm được; SearchActiveZones không có khu vực ngừng, SearchZones có; từ khoá lọc theo Mã hoặc Tên không phân biệt hoa thường,
    /// khu vực khách sạn khác không bao giờ xuất hiện; nhãn «Mã - Tên».
    /// </summary>
    [Fact]
    public async Task ThemDuoiKhuVucNgungSuDung_PARENT_INACTIVE_VaOChonKhuVucChiLayKhuVucCuaKhachSan()
    {
        var active = _rig.SeedZone(1, "KV-A", "Khu phong nghi");
        var stopped = _rig.SeedZone(1, "KV-B", "Khu bep", active: false);
        _rig.SeedZone(2, "KV-X", "Khu cua khach san khac");

        var blocked = await _rig.Request(FloorServiceRig.Dept1).Service.Create(FloorServiceRig.NewFloor(stopped, "T01"));
        blocked.Status.Should().BeFalse();
        blocked.Field.Should().Be("ZoneId");
        blocked.Message.Should().Be("Khu vực KV-B đã ngừng sử dụng");
        _rig.Count("SELECT COUNT(*) FROM \"Floor\"").Should().Be(0, "bị chặn ⇒ không ghi");
        _rig.Count("SELECT COUNT(*) FROM \"Log\"").Should().Be(0, "bị chặn ⇒ không có nhật ký");

        var created = await _rig.Request(FloorServiceRig.Dept1).Service.Create(FloorServiceRig.NewFloor(active, "T01", "Tang 1"));
        created.Status.Should().BeTrue(created.Message);
        created.Data!.ZoneId.Should().Be(active);
        created.Data.ZoneName.Should().Be("Khu phong nghi", "DTO mang tên khu vực phẳng");

        var all = await _rig.Request(FloorServiceRig.Dept1).Service.SearchZones(new());
        all.Data!.Select(x => (x.Code, x.DisplayName)).Should().Equal(("KV-A", "KV-A - Khu phong nghi"), ("KV-B", "KV-B - Khu bep"));
        var onlyActive = await _rig.Request(FloorServiceRig.Dept1).Service.SearchActiveZones(new());
        onlyActive.Data!.Select(x => x.Code).Should().Equal("KV-A");

        (await _rig.Request(FloorServiceRig.Dept1).Service.SearchZones(new() { Key = "BEP" })).Data!.Select(x => x.Code).Should().Equal(["KV-B"], "lọc theo Tên, không phân biệt hoa thường");
        (await _rig.Request(FloorServiceRig.Dept1).Service.SearchZones(new() { Key = "kv-a" })).Data!.Select(x => x.Code).Should().Equal(["KV-A"], "lọc theo Mã, không phân biệt hoa thường");
        (await _rig.Request(FloorServiceRig.Dept1).Service.SearchActiveZones(new() { Key = "bep" })).Data.Should().BeEmpty("khu vực Ngừng sử dụng không vào ô chọn của hộp Thêm");
        (await _rig.Request(FloorServiceRig.Dept1).Service.SearchZones(new() { Key = "khac" })).Data.Should().BeEmpty("khu vực của khách sạn khác không bao giờ xuất hiện");
        (await _rig.Request(FloorServiceRig.Dept2).Service.SearchZones(new())).Data!.Select(x => x.Code).Should().Equal("KV-X");
    }

    /// <summary>
    /// Bật lại tầng khi khu vực cha Ngừng sử dụng bị chặn đúng câu + đúng ô và KHÔNG đổi gì; sửa Mã / Tên / Thứ tự (giữ nguyên Trạng thái) vẫn được dưới khu vực ngừng; ngừng sử dụng tầng đang Sử dụng dưới khu vực ngừng vẫn được;
    /// dùng lại khu vực rồi thì bật lại được; <c>ZoneId</c> không đổi sau mọi lần sửa.
    /// </summary>
    [Fact]
    public async Task BatLaiTangKhiKhuVucChaNgung_PARENT_INACTIVE_DungLaiKhuVucThiBatDuoc_KhuVucKhongDoi()
    {
        var zone = _rig.SeedZone(1, "KV-A", "Khu A");
        var floor = await _rig.CreateFloorAsync(FloorServiceRig.Dept1, zone, "T01", "Tang 1", order: 2);
        (await _rig.Request(FloorServiceRig.Dept1).Service.Edit(FloorServiceRig.Edit(floor, "T01", "Tang 1", 2, status: false))).Status.Should().BeTrue();   // tầng ngừng (chưa có phòng)
        _rig.SetZoneStatus(zone, active: false);   // quản trị viên khác ngừng khu vực (Zone cho phép vì tầng đã ngừng)

        var rowBefore = _rig.Rows($"SELECT Status, UpdatedDate, UpdatedUser FROM \"Floor\" WHERE Id = {floor}");
        var reactivate = await _rig.Request(FloorServiceRig.Dept1).Service.Edit(FloorServiceRig.Edit(floor, "T01", "Tang 1", 2, status: true));
        reactivate.Status.Should().BeFalse();
        reactivate.Field.Should().Be("Status");
        reactivate.Message.Should().Be("Hãy dùng lại khu vực KV-A trước");
        _rig.Rows($"SELECT Status, UpdatedDate, UpdatedUser FROM \"Floor\" WHERE Id = {floor}").Should().Equal(rowBefore, "bị chặn ⇒ tầng vẫn Ngừng sử dụng, không ghi gì (Trạng thái · UpdatedDate · UpdatedUser nguyên vẹn)");
        var rename = await _rig.Request(FloorServiceRig.Dept1).Service.Edit(FloorServiceRig.Edit(floor, "T01B", "Tang 1 moi", 5, status: false));
        rename.Status.Should().BeTrue("không bật lại ⇒ không phụ thuộc trạng thái khu vực cha");

        _rig.SetZoneStatus(zone, active: true);
        var again = await _rig.Request(FloorServiceRig.Dept1).Service.Edit(FloorServiceRig.Edit(floor, "T01B", "Tang 1 moi", 5, status: true));
        again.Status.Should().BeTrue(again.Message);
        again.Data!.ZoneId.Should().Be(zone, "khu vực của tầng KHÔNG đổi khi sửa (R-02-03-2)");
        _rig.Rows($"SELECT ZoneId, Status FROM \"Floor\" WHERE Id = {floor}").Should().Equal([$"{zone}|1"]);

        _rig.SetZoneStatus(zone, active: false);   // khu vực ngừng lúc tầng đang Sử dụng (dữ liệu lệch tạm thời): ngừng sử dụng tầng vẫn được
        (await _rig.Request(FloorServiceRig.Dept1).Service.Edit(FloorServiceRig.Edit(floor, "T01B", "Tang 1 moi", 5, status: false))).Status.Should().BeTrue("tắt tầng không cần khu vực cha đang Sử dụng");
        _rig.Rows($"SELECT ZoneId FROM \"Floor\" WHERE Id = {floor}").Should().Equal([$"{zone}"]);
    }

    /// <summary>
    /// BatchActivate: dòng dưới khu vực Ngừng sử dụng ⇒ PARENT_INACTIVE «Hãy dùng lại khu vực [Mã] trước» THEO DÒNG, dòng dưới khu vực đang Sử dụng vẫn bật (điền người sửa), dòng đã Sử dụng tính xong không ghi lại,
    /// Id khách sạn khác / không có ⇒ NOT_FOUND; MỘT dòng nhật ký tổng kết cho cả lô (decisions #9).
    /// </summary>
    [Fact]
    public async Task BatchActivate_ChanTheoDong_PARENT_INACTIVE_DongKhacVanBat_MotDongNhatKy()
    {
        var zoneOn = _rig.SeedZone(1, "KV-A", "Khu A");
        var zoneOff = _rig.SeedZone(1, "KV-B", "Khu B");
        var zoneOther = _rig.SeedZone(2, "KV-C", "Khu C");
        var underOn = await _rig.CreateFloorAsync(FloorServiceRig.Dept1, zoneOn, "T01", "Tang 1", order: 1);
        var underOff = await _rig.CreateFloorAsync(FloorServiceRig.Dept1, zoneOff, "T02", "Tang 2", order: 2);
        var alreadyActive = await _rig.CreateFloorAsync(FloorServiceRig.Dept1, zoneOn, "T03", "Tang 3", order: 3);
        var foreign = await _rig.CreateFloorAsync(FloorServiceRig.Dept2, zoneOther, "T04", "Tang 4", order: 4);
        foreach (var id in new[] { underOn, underOff })
        {
            var code = id == underOn ? "T01" : "T02";
            var name = id == underOn ? "Tang 1" : "Tang 2";
            (await _rig.Request(FloorServiceRig.Dept1).Service.Edit(FloorServiceRig.Edit(id, code, name, id == underOn ? 1 : 2, status: false))).Status.Should().BeTrue();
        }
        _rig.SetZoneStatus(zoneOff, active: false);

        var result = await _rig.Request(FloorServiceRig.Dept1).Service.BatchActivateAsync(new BatchActionRequest { SelectedIds = [underOn, underOff, alreadyActive, foreign, 9999] });

        result.Data!.SuccessIds.Should().BeEquivalentTo([underOn, alreadyActive], "dòng đã Sử dụng cũng tính là xong (idempotent)");
        result.Data.Failed.Should().ContainSingle(f => f.Id == underOff && f.Code == "PARENT_INACTIVE" && f.Message == "Hãy dùng lại khu vực KV-B trước");
        result.Data.Failed.Select(f => (f.Id, f.Code)).Should().Contain([(foreign, "NOT_FOUND"), (9999, "NOT_FOUND")]);
        _rig.Rows("SELECT Code, Status FROM \"Floor\" WHERE HotelId = 1 ORDER BY Code").Should().Equal("T01|1", "T02|0", "T03|1");
        _rig.Rows($"SELECT IFNULL(UpdatedUser, '') FROM \"Floor\" WHERE Id = {underOn}").Should().Equal([$"{FloorServiceRig.ActorId}"], "dòng bật được điền người sửa");
        _rig.Rows($"SELECT IFNULL(UpdatedUser, '') FROM \"Floor\" WHERE Id = {alreadyActive}").Should().Equal([""], "dòng đã Sử dụng không ghi lại");
        _rig.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'BatchActivate Floor:%'").Should().Be(1, "MỘT dòng nhật ký tổng kết của lô");
    }
}
