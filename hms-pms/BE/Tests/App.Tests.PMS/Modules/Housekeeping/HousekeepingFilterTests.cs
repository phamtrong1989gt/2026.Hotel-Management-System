using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using FluentAssertions;

namespace App.Tests.PMS.Modules.Housekeeping;

/// <summary>
/// HÀNH VI ô lọc cột + «Tra cứu nâng cao» của lưới buồng phòng và danh sách chọn của ô lọc (decisions #25): bộ lọc chỉ VÀ thêm vào tập hiển thị của khách sạn đang mở, không nới được.
/// </summary>
public sealed class HousekeepingFilterTests : IDisposable
{
    private readonly HousekeepingRig _rig = new();

    /// <summary>Hàm làm gì: dọn giàn test.</summary>
    public void Dispose() => _rig.Dispose();

    private async Task<List<string>> Codes(HousekeepingSearchPagedCommand command)
        => (await _rig.Request(HousekeepingRig.Dept1).Service.SearchPagedAsync(command)).Data.Select(x => x.Code).ToList();

    [Fact]
    public async Task OLocCot_GhiChu_NgayCapNhat_Va_ChipTheoCungBoLoc()
    {
        var a = _rig.SeedRoom(1, "A", "101");
        var b = _rig.SeedSibling(1, a, "102");
        var c = _rig.SeedSibling(1, a, "103");
        _rig.SetHousekeeping(a, 2, "khách cần thêm khăn", new DateTime(2026, 11, 30, 23, 0, 0));
        _rig.SetHousekeeping(b, 0, "vỡ ly", new DateTime(2026, 12, 1, 18, 30, 0));

        (await Codes(new HousekeepingSearchPagedCommand { HousekeepingNote = "  khăn " })).Should().Equal("101");
        (await Codes(new HousekeepingSearchPagedCommand { HousekeepingUpdatedAtFrom = new DateOnly(2026, 12, 1), HousekeepingUpdatedAtTo = new DateOnly(2026, 12, 1) }))
            .Should().Equal(["102"], "ngày «đến» gồm cả ngày; phòng chưa từng cập nhật không khớp");

        var chips = await _rig.Request(HousekeepingRig.Dept1).Service.Count(new HousekeepingCountCommand { HousekeepingNote = "vỡ", HousekeepingStatus = [EHousekeepingStatus.Clean] });
        chips.Data.Single(x => x.Status is null).Count.Should().Be(1);

        var selected = await _rig.Request(HousekeepingRig.Dept1).Service.SelectAll(new HousekeepingSearchPagedCommand { HousekeepingNote = "khăn" });
        selected.Data.Rooms.Select(x => x.RoomId).Should().Equal([a], "«chọn tất cả» theo đúng tập hàng lưới hiện");
        c.Should().BePositive();
    }

    [Fact]
    public async Task TraCuuNangCao_CongBoTruong_ApBoLoc_KhongNoiDuocTapHienThi()
    {
        var a = _rig.SeedRoom(1, "A", "101");
        _rig.SeedSibling(1, a, "102");
        _rig.SeedSibling(1, a, "103", active: false);
        _rig.SeedRoom(2, "B", "201");
        _rig.SetHousekeeping(a, 2);

        var first = new HousekeepingSearchPagedCommand { FilterMeta = true };
        await Codes(first);
        first.SearchState().Fields!.Select(x => x.Name).Should().Equal(
            "code", "zoneId", "floorId", "roomTypeId", "housekeepingStatus", "housekeepingNote", "housekeepingUpdatedAt");

        var filtered = new HousekeepingSearchPagedCommand { Filter = """{"op":"and","items":[{"field":"housekeepingStatus","operator":"eq","value":2}]}""" };
        (await Codes(filtered)).Should().Equal("101");
        filtered.SearchState().Applied.Should().BeTrue();

        var everything = new HousekeepingSearchPagedCommand
        {
            Filter = """{"op":"or","items":[{"field":"code","operator":"contains","value":"1"},{"field":"code","operator":"contains","value":"2"}]}""",
        };
        (await Codes(everything)).Should().Equal(["101", "102"], "«hoặc» không kéo được phòng ngừng sử dụng hay khách sạn khác");
    }

    [Fact]
    public async Task DanhSachChon_ChiKhuVucHotelCuaKhachSanDangMo_TangThuHepTheoKhuVuc()
    {
        _rig.SeedRoom(1, "A", "101");
        _rig.SeedRoom(1, "C", "301");
        var spaZone = _rig.Base.SeedZone(1, "SPA", "Khu Spa", type: 2);
        _rig.Base.SeedFloor(1, spaZone, "S1", "Tầng spa");
        _rig.SeedRoom(2, "B", "201");
        var service = _rig.Request(HousekeepingRig.Dept1).Service;

        var zones = (await service.SearchZones(new HousekeepingLookupCommand())).Data;
        zones.Should().HaveCount(2, "không khu Spa, không khu của khách sạn khác");

        var floors = (await service.SearchFloors(new HousekeepingLookupCommand())).Data;
        floors.Select(x => x.DisplayName).Should().Equal(["Tang A", "Tang C"], "chỉ tên, như ô trên lưới");

        (await service.SearchFloors(new HousekeepingLookupCommand { ZoneId = zones[0].Id })).Data.Should().HaveCount(1);
        (await service.SearchFloors(new HousekeepingLookupCommand { ZoneId = spaZone })).Data.Should().BeEmpty();
        (await service.SearchRoomTypes(new HousekeepingLookupCommand())).Data.Should().HaveCount(2);

        _rig.Base.SeedFloor(1, zones[1].Id, "T9", "Tang A");
        (await service.SearchFloors(new HousekeepingLookupCommand())).Data.Select(x => x.DisplayName)
            .Should().BeEquivalentTo(["Tang A · Khu A", "Tang A · Khu C", "Tang C"], "tên tầng trùng thì kèm khu vực");
    }
}
