using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain.HotelScope;
using App.Tests.PMS.Modules.Room;

namespace App.Tests.PMS.Modules.RoomConnection;

/// <summary>
/// HÀNH VI Phòng thông nhau (F-02-07; R-02-07-1…11): cặp lưu theo thứ tự <c>RoomId</c> NHỎ trước, kiểm trùng theo cặp KHÔNG thứ tự, không nối với chính nó, hai phòng cùng khách sạn (khác ⇒ 403) và phòng được chọn đang Sử dụng;
/// đọc cả hai chiều; ô chọn loại phòng đã nối / chính nó / Ngừng sử dụng và phân trang; gỡ xoá thật dòng nối, lần hai ⇒ «Dữ liệu không tồn tại»; mỗi thao tác một dòng nhật ký theo phòng đang mở; KHÔNG sự kiện.
/// </summary>
public sealed class RoomConnectionTests : IDisposable
{
    private readonly RoomServiceRig _rig = new();

    /// <summary>Hàm làm gì: dọn giàn test. Trả về: không.</summary>
    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task Them_GhiTheoThuTuNhoTruoc_CapNguocBiTuChoi_ChinhNo_Ngung_KhachSanKhac_BiTuChoi_DocHaiChieu()
    {
        var (zoneA, floorA, typeA) = _rig.SeedBasics(1, "A");
        var (zoneB, floorB, typeB) = _rig.SeedBasics(2, "B");
        var r1 = _rig.SeedRoom(1, zoneA, floorA, typeA, "101");
        var r2 = _rig.SeedRoom(1, zoneA, floorA, typeA, "102");
        var r3 = _rig.SeedRoom(1, zoneA, floorA, typeA, "103", active: false);
        var other = _rig.SeedRoom(2, zoneB, floorB, typeB, "201");

        var added = await _rig.Request(RoomServiceRig.Dept1).Connection.Create(new CreateRoomConnectionCommand { RoomId = r2, ConnectedRoomId = r1 });   // chọn phòng có Id nhỏ hơn
        added.Status.Should().BeTrue(added.Message);
        (added.Data!.RoomId, added.Data.OtherRoomId, added.Data.Code, added.Data.ZoneName, added.Data.FloorName, added.Data.RoomTypeName).Should().Be((r2, r1, "101", "Khu A", "Tang A", "Loai A"));
        _rig.Rows("SELECT RoomId, ConnectedRoomId FROM \"RoomConnection\"").Should().Equal([$"{r1}|{r2}"], "thứ tự lưu: RoomId nhỏ trước, hoán đổi khi chọn phòng có Id nhỏ hơn (R-02-07-1)");

        foreach (var (a, b) in new[] { (r1, r2), (r2, r1) })
        {
            var dup = await _rig.Request(RoomServiceRig.Dept1).Connection.Create(new CreateRoomConnectionCommand { RoomId = a, ConnectedRoomId = b });
            (dup.Status, dup.Message).Should().Be((false, "Hai phòng này đã thông nhau"), "kiểm trùng theo cặp KHÔNG thứ tự");
        }

        (await _rig.Request(RoomServiceRig.Dept1).Connection.Create(new CreateRoomConnectionCommand { RoomId = r1, ConnectedRoomId = r1 })).Message.Should().Be("Một phòng không thể thông nhau với chính nó");
        var inactive = await _rig.Request(RoomServiceRig.Dept1).Connection.Create(new CreateRoomConnectionCommand { RoomId = r1, ConnectedRoomId = r3 });
        (inactive.Status, inactive.Field, inactive.Message).Should().Be((false, "ConnectedRoomId", "Chỉ chọn được phòng đang sử dụng"));
        var cross = _rig.Request(RoomServiceRig.Dept1);
        (await cross.Connection.Create(new CreateRoomConnectionCommand { RoomId = r1, ConnectedRoomId = other })).Status.Should().BeFalse();
        cross.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("phòng khách sạn khác ⇒ 403 (R-02-07-4)");
        (await _rig.Request(RoomServiceRig.Dept1).Connection.Create(new CreateRoomConnectionCommand { RoomId = r1, ConnectedRoomId = null })).Status.Should().BeFalse();
        _rig.Count("SELECT COUNT(*) FROM \"RoomConnection\"").Should().Be(1);

        var fromSmall = await _rig.Request(RoomServiceRig.Dept1).Connection.GetByRoom(new RoomConnectionListCommand { RoomId = r1 });
        fromSmall.Data!.Select(x => (x.RoomId, x.OtherRoomId, x.Code)).Should().Equal([(r1, r2, "102")], "đọc theo chiều RoomId");
        var fromBig = await _rig.Request(RoomServiceRig.Dept1).Connection.GetByRoom(new RoomConnectionListCommand { RoomId = r2 });
        fromBig.Data!.Select(x => (x.RoomId, x.OtherRoomId, x.Code)).Should().Equal([(r2, r1, "101")], "đọc cả chiều ConnectedRoomId (R-02-07-9)");
        _rig.Count($"SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'Thêm phòng thông nhau:%' AND ObjectId = '{r2}'").Should().Be(1, "MỘT dòng nhật ký theo phòng đang mở (R-02-07-10)");
    }

    [Fact]
    public async Task OChonPhong_LoaiChinhNoPhongDaNoiVaPhongNgung_TimTheoMa_PhanTrang_PhongKhachSanKhac403()
    {
        var (zoneA, floorA, typeA) = _rig.SeedBasics(1, "A");
        var (zoneB, floorB, typeB) = _rig.SeedBasics(2, "B");
        var open = _rig.SeedRoom(1, zoneA, floorA, typeA, "101", order: 1);
        var linked = _rig.SeedRoom(1, zoneA, floorA, typeA, "102", order: 2);
        _rig.SeedRoom(1, zoneA, floorA, typeA, "103", active: false, order: 3);
        _rig.SeedRoom(1, zoneA, floorA, typeA, "104", order: 4);
        _rig.SeedRoom(1, zoneA, floorA, typeA, "105", order: 5);
        var foreign = _rig.SeedRoom(2, zoneB, floorB, typeB, "201");
        (await _rig.Request(RoomServiceRig.Dept1).Connection.Create(new CreateRoomConnectionCommand { RoomId = open, ConnectedRoomId = linked })).Status.Should().BeTrue();

        var all = await _rig.Request(RoomServiceRig.Dept1).Connection.SearchRooms(new RoomConnectionLookupCommand { RoomId = open });
        all.Data!.Select(x => x.Code).Should().Equal("104", "105");
        all.Data[0].DisplayName.Should().Be("104 - Tang A - Loai A");
        all.Total.Should().Be(2, "tổng đếm ở máy chủ");

        var paged = await _rig.Request(RoomServiceRig.Dept1).Connection.SearchRooms(new RoomConnectionLookupCommand { RoomId = open, PageIndex = 2, PageSize = 1 });
        (paged.Data!.Select(x => x.Code).Single(), paged.Total).Should().Be(("105", 2));
        (await _rig.Request(RoomServiceRig.Dept1).Connection.SearchRooms(new RoomConnectionLookupCommand { RoomId = open, Key = "105" })).Data!.Select(x => x.Code).Should().Equal("105");

        var cross = _rig.Request(RoomServiceRig.Dept1);
        (await cross.Connection.SearchRooms(new RoomConnectionLookupCommand { RoomId = foreign })).Status.Should().BeFalse();
        cross.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>();
    }

    [Fact]
    public async Task Go_XoaThatDongNoi_DonDaXepKhongDoi_LanHaiNotFound_KhachSanKhac403_CoNhatKy()
    {
        var (zoneA, floorA, typeA) = _rig.SeedBasics(1, "A");
        var (zoneB, floorB, typeB) = _rig.SeedBasics(2, "B");
        var r1 = _rig.SeedRoom(1, zoneA, floorA, typeA, "101");
        var r2 = _rig.SeedRoom(1, zoneA, floorA, typeA, "102");
        var foreign = _rig.SeedRoom(2, zoneB, floorB, typeB, "201");
        (await _rig.Request(RoomServiceRig.Dept1).Connection.Create(new CreateRoomConnectionCommand { RoomId = r1, ConnectedRoomId = r2 })).Status.Should().BeTrue();

        var removed = await _rig.Request(RoomServiceRig.Dept1).Connection.Delete(r2, r1);   // thứ tự truyền bất kỳ
        removed.Status.Should().BeTrue(removed.Message);
        _rig.Count("SELECT COUNT(*) FROM \"RoomConnection\"").Should().Be(0);
        _rig.Count("SELECT COUNT(*) FROM \"Room\"").Should().Be(3, "phòng nguyên vẹn, chỉ xoá dòng nối");
        _rig.Count($"SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'Gỡ phòng thông nhau:%' AND ObjectId = '{r2}'").Should().Be(1);

        var again = await _rig.Request(RoomServiceRig.Dept1).Connection.Delete(r1, r2);
        (again.Status, again.Message).Should().Be((false, "Dữ liệu không tồn tại"));

        var cross = _rig.Request(RoomServiceRig.Dept1);
        (await cross.Connection.Delete(r1, foreign)).Status.Should().BeFalse();
        cross.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>();
    }

    [Fact]
    public async Task CoLapKhachSan_PhongKhachSanKhac_GetByRoom403_KhongTraCapCuaKhachSanB()
    {
        var (zoneB, floorB, typeB) = _rig.SeedBasics(2, "B");
        _rig.SeedBasics(1, "A");
        var b1 = _rig.SeedRoom(2, zoneB, floorB, typeB, "201");
        var b2 = _rig.SeedRoom(2, zoneB, floorB, typeB, "202");
        (await _rig.Request(RoomServiceRig.Dept2).Connection.Create(new CreateRoomConnectionCommand { RoomId = b1, ConnectedRoomId = b2 })).Status.Should().BeTrue();

        var read = _rig.Request(RoomServiceRig.Dept1);
        var list = await read.Connection.GetByRoom(new RoomConnectionListCommand { RoomId = b1 });
        list.Status.Should().BeFalse();
        list.Data.Should().BeNull("không trả cặp của phòng khách sạn khác");
        read.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("GetByRoom phòng khách sạn khác ⇒ 403 (R-02-07-4)");

        var own = await _rig.Request(RoomServiceRig.Dept2).Connection.GetByRoom(new RoomConnectionListCommand { RoomId = b1 });
        own.Data!.Select(x => x.OtherRoomId).Should().Equal([b2], "cùng yêu cầu của khách sạn B vẫn đọc được");
    }
}
