using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;

namespace App.Tests.PMS.Modules.TicketPriceForDay;

/// <summary>Ô chọn và lưới (R-04-01-3, 14…17, 39).</summary>
public sealed class TicketPriceForDayReadTests : IDisposable
{
    private readonly DayPriceRig _rig = new();
    private static readonly DateTime Mon = DayPriceRig.Monday;

    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task OChon_ChiBanGhiDangSuDungCuaKhachSan_CoCoDaCoGia_ThuTu()
    {
        var priced = _rig.SeedGroup("B nhóm");
        var empty = _rig.SeedGroup("A nhóm");
        _rig.SeedGroup("Ngừng", status: false);
        _rig.SeedGroup("KS2", DayPriceRig.Dept2);
        var second = _rig.SeedRoomType("AAA", order: 2);
        var first = _rig.SeedRoomType("ZZZ", order: 1);
        _rig.SeedRoomType("OFF", status: false);
        _rig.SeedRoomType("KS2R", DayPriceRig.Dept2);
        _rig.SeedPrice(priced, second, Mon.AddYears(-1), 0m);

        var response = await _rig.Request().Service.GetOptionsAsync();

        response.Data!.RoomTypes.Select(x => x.Id).Should().Equal(first, second);
        response.Data.PartnerGroups.Select(x => (x.Id, x.HasPrice)).Should().Equal((empty, false), (priced, true));
    }

    [Fact]
    public async Task Luoi_HangLoaiPhongDangSuDung_OTrongKhacGia0_KhongTaoBanGhi()
    {
        var group = _rig.SeedGroup("Khách lẻ");
        var roomA = _rig.SeedRoomType("B", order: 1);
        var roomB = _rig.SeedRoomType("A", order: 2);
        var off = _rig.SeedRoomType("OFF", status: false);
        _rig.SeedPrice(group, roomA, Mon, 0m);
        _rig.SeedPrice(group, roomB, Mon.AddDays(1), 800000m);
        var before = _rig.Cells();

        var response = await _rig.Request().Service.GetGridAsync(new DayPriceContextCommand { PartnerGroupId = group, RoomTypeIds = [roomB, off, roomA], FromDate = Mon, ToDate = Mon.AddDays(2) });

        response.Status.Should().BeTrue(response.Message);
        response.Data!.Dates.Should().Equal("2026-11-16", "2026-11-17", "2026-11-18");
        response.Data.Rows.Select(x => x.RoomTypeId).Should().Equal(roomA, roomB);
        response.Data.Rows[0].Prices.Should().Equal(0m, null, null);
        response.Data.Rows[1].Prices.Should().Equal(null, 800000m, null);
        response.Data.HasAnyPrice.Should().BeTrue();
        _rig.Cells().Should().Equal(before);
    }

    [Fact]
    public async Task Luoi_ChuaCoGia_HasAnyPriceSai()
    {
        var group = _rig.SeedGroup("Khách lẻ");
        var room = _rig.SeedRoomType("A");

        var response = await _rig.Request().Service.GetGridAsync(new DayPriceContextCommand { PartnerGroupId = group, RoomTypeIds = [room], FromDate = Mon, ToDate = Mon });

        response.Data!.HasAnyPrice.Should().BeFalse();
        response.Data.Rows.Should().ContainSingle();
    }

    [Theory]
    [InlineData("rooms", DayPriceMessages.NoRoomType)]
    [InlineData("group", DayPriceMessages.NoPartnerGroup)]
    [InlineData("from", DayPriceMessages.NoDateRange)]
    [InlineData("to", DayPriceMessages.NoDateRange)]
    [InlineData("reversed", DayPriceMessages.DateRangeInvalid)]
    [InlineData("tooLong", DayPriceMessages.RangeTooLarge)]
    public async Task Luoi_ThieuDieuKien(string scenario, string message)
    {
        var command = new DayPriceContextCommand { PartnerGroupId = _rig.SeedGroup("G"), RoomTypeIds = [_rig.SeedRoomType("A")], FromDate = Mon, ToDate = Mon };
        switch (scenario)
        {
            case "rooms": command.RoomTypeIds = []; break;
            case "group": command.PartnerGroupId = null; break;
            case "from": command.FromDate = null; break;
            case "to": command.ToDate = null; break;
            case "reversed": command.ToDate = Mon.AddDays(-1); break;
            case "tooLong": command.ToDate = Mon.AddDays(92); break;
        }

        var response = await _rig.Request().Service.GetGridAsync(command);

        response.Status.Should().BeFalse();
        response.Message.Should().Be(message);
    }
}
