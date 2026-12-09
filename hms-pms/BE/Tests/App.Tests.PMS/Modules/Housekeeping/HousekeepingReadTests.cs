using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using FluentAssertions;

namespace App.Tests.PMS.Modules.Housekeeping;

/// <summary>
/// HÀNH VI phần đọc (SearchPaged / Count / GetById / SelectAll / GetContext — F-05-03 R-05-03-6, -13, -16; decisions #1, #11; lessons #19): CHỈ tập hiển thị (Sử dụng ∧ khu vực loại Hotel) của khách sạn đang mở;
/// hàng chip bỏ lọc chính nó; M1 kèm tên nhãn Ghi chú nâng cao mọi Type.
/// </summary>
public sealed class HousekeepingReadTests : IDisposable
{
    private readonly HousekeepingRig _rig = new();

    /// <summary>Hàm làm gì: dọn giàn test.</summary>
    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task Luoi_Chip_ChonTatCa_ChiTapHienThiCuaKhachSanDangMo()
    {
        var a = _rig.SeedRoom(1, "A", "101");
        var b = _rig.SeedSibling(1, a, "102");
        _rig.SeedSibling(1, a, "103", active: false);                          // ngừng sử dụng ⇒ ẩn
        var spaZone = _rig.Base.SeedZone(1, "SPA", "Khu Spa", type: 2);
        var spaFloor = _rig.Base.SeedFloor(1, spaZone, "S1", "Tầng spa");
        var spaType = _rig.Base.SeedRoomType(1, "SPAT", "Phòng spa");
        _rig.Base.SeedRoom(1, spaZone, spaFloor, spaType, "S01");             // khu vực không phải Hotel ⇒ ẩn
        _rig.SeedRoom(2, "B", "201");                                          // khách sạn khác ⇒ ẩn
        _rig.SetHousekeeping(b, 2);

        var list = await _rig.Request(HousekeepingRig.Dept1).Service.SearchPagedAsync(new HousekeepingSearchPagedCommand());
        list.Data.Select(x => x.Code).Should().Equal("101", "102");
        list.Data[0].ZoneName.Should().NotBeNullOrEmpty();

        var filtered = await _rig.Request(HousekeepingRig.Dept1).Service.SearchPagedAsync(new HousekeepingSearchPagedCommand { HousekeepingStatus = [EHousekeepingStatus.Clean] });
        filtered.Data.Select(x => x.Code).Should().Equal("102");

        var chips = await _rig.Request(HousekeepingRig.Dept1).Service.Count(new HousekeepingCountCommand { HousekeepingStatus = [EHousekeepingStatus.Clean] });
        chips.Data.Single(x => x.Status is null).Count.Should().Be(2, "chip bỏ lọc chính nó");
        chips.Data.Single(x => x.Status == EHousekeepingStatus.Dirty).Count.Should().Be(1);
        chips.Data.Single(x => x.Status == EHousekeepingStatus.Clean).Count.Should().Be(1);

        var all = await _rig.Request(HousekeepingRig.Dept1).Service.SelectAll(new HousekeepingSearchPagedCommand());
        all.Data.Rooms.Select(x => $"{x.Code}:{(int)x.HousekeepingStatus}").Should().Equal("101:0", "102:2");
        all.Data.Truncated.Should().BeFalse();
    }

    [Fact]
    public async Task HopM1_TenViTri_NhanGhiChuNangCaoMoiType_PhongNgungSuDungKhongMo()
    {
        var a = _rig.SeedRoom(1, "A", "101");
        var inactive = _rig.SeedSibling(1, a, "102", active: false);
        var n1 = _rig.Base.SeedNote("GN1", "Gần thang máy", type: null);
        var n2 = _rig.Base.SeedNote("GN2", "Giường phụ", type: 1);
        _rig.Base.SeedRaw("RoomAdvancedNote", ("RoomId", a), ("AdvancedNoteId", n1));
        _rig.Base.SeedRaw("RoomAdvancedNote", ("RoomId", a), ("AdvancedNoteId", n2));

        var got = await _rig.Request(HousekeepingRig.Dept1).Service.GetById(a);
        got.Status.Should().BeTrue();
        got.Data.AdvancedNoteNames.Should().BeEquivalentTo(["Gần thang máy", "Giường phụ"]);
        got.Data.RoomTypeName.Should().NotBeNullOrEmpty();

        (await _rig.Request(HousekeepingRig.Dept1).Service.GetById(inactive)).Status.Should().BeFalse("phòng ngừng sử dụng ⇒ «Dữ liệu không tồn tại»");
    }

    [Fact]
    public async Task NguCanh_NgayHeThong_Cf10_Cf11()
    {
        var ctx = await _rig.Request(HousekeepingRig.Dept1).Service.GetContext();
        ctx.Data.SystemDate.Should().Be(HousekeepingRig.Today);
        ctx.Data.BatchSize.Should().Be(100);
        ctx.Data.ChunkSize.Should().Be(50);
    }
}
