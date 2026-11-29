using App.Modules.PMS.Application;

namespace App.Tests.PMS.Modules.TicketPriceForDay;

/// <summary>Tra giá VW-08 phần giá ngày: một ngày và khoảng ngày ≤ 720 (R-04-01-2, 3, 6, 40…44).</summary>
public sealed class DayPriceLookupTests : IDisposable
{
    private readonly DayPriceRig _rig = new();
    private readonly int _group;
    private readonly int _otherGroup;
    private readonly int _roomA;
    private readonly int _roomB;
    private static readonly DateTime Mon = DayPriceRig.Monday;

    public DayPriceLookupTests()
    {
        _group = _rig.SeedGroup("Khách lẻ", status: false);   // đã Ngừng sử dụng vẫn tra được
        _otherGroup = _rig.SeedGroup("Công ty");
        _roomA = _rig.SeedRoomType("DLX", status: false);
        _roomB = _rig.SeedRoomType("STE");
    }

    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task MotNgay_CoGia0_TraGia_KhongLyDo()
    {
        _rig.SeedPrice(_group, _roomA, Mon, 0m, isNet: null);

        var result = await _rig.Request().Lookup.GetDayPriceAsync(new DayPriceQuery(1, _roomA, _group, Mon.AddHours(13)));

        result.IsAccepted.Should().BeTrue();
        result.Price.Should().Be(0m);
        result.IsNET.Should().BeNull();
        result.PriceBasis.Should().Be("Day");
        result.Reason.Should().BeNull();
    }

    [Fact]
    public async Task MotNgay_ThieuGia_KhongLayGiaNhomKhac()
    {
        _rig.SeedPrice(_otherGroup, _roomA, Mon, 500000m);

        var result = await _rig.Request().Lookup.GetDayPriceAsync(new DayPriceQuery(1, _roomA, _group, Mon));

        result.IsAccepted.Should().BeTrue();
        result.Price.Should().BeNull();
        result.Reason.Should().Be("THIEU_GIA");
        result.Message.Should().Be("Thiếu giá ngày 16/11/2026 của loại phòng 'DLX', nhóm nguồn khách 'Khách lẻ'");
    }

    [Theory]
    [InlineData("hotel")]
    [InlineData("ratePlan")]
    [InlineData("minutes")]
    [InlineData("eal")]
    [InlineData("rentalType")]
    [InlineData("noDate")]
    [InlineData("unknownRoom")]
    [InlineData("foreignRoom")]
    [InlineData("foreignGroup")]
    public async Task SaiDauVao_TuChoiCaLoiGoi(string scenario)
    {
        var foreignRoom = _rig.SeedRoomType("X", DayPriceRig.Dept2);
        var foreignGroup = _rig.SeedGroup("KS2", DayPriceRig.Dept2);
        var query = new DayPriceQuery(1, _roomA, _group, Mon);
        query = scenario switch
        {
            "hotel" => query with { HotelId = 2 },
            "ratePlan" => query with { RatePlanId = 1 },
            "minutes" => query with { Minutes = 60 },
            "eal" => query with { EalType = "EarlyCheckIn" },
            "rentalType" => query with { RentalType = "Hour" },
            "noDate" => query with { Date = null },
            "unknownRoom" => query with { RoomTypeId = 9999 },
            "foreignRoom" => query with { RoomTypeId = foreignRoom },
            _ => query with { PartnerGroupId = foreignGroup },
        };

        var result = await _rig.Request().Lookup.GetDayPriceAsync(query);

        result.IsAccepted.Should().BeFalse();
        result.ErrorCode.Should().Be("INPUT_INVALID");
        result.Price.Should().BeNull();
    }

    [Fact]
    public async Task Khoang_DuMoiCap_SapTheoLoaiRoiNgay_TrungMaGop_KhopTraMotNgay()
    {
        _rig.SeedPrice(_group, _roomB, Mon, 800000m);
        _rig.SeedPrice(_group, _roomA, Mon.AddDays(1), 500000m, isNet: false);

        var result = await _rig.Request().Lookup.GetDayPriceRangeAsync(new DayPriceRangeQuery(1, [_roomB, _roomA, _roomB], _group, Mon, Mon.AddDays(1)));

        result.IsAccepted.Should().BeTrue();
        result.Rows.Should().Equal(
            new DayPriceRangeRow(_roomA, Mon, null, null, "THIEU_GIA"),
            new DayPriceRangeRow(_roomA, Mon.AddDays(1), 500000m, false, null),
            new DayPriceRangeRow(_roomB, Mon, 800000m, true, null),
            new DayPriceRangeRow(_roomB, Mon.AddDays(1), null, null, "THIEU_GIA"));
        foreach (var row in result.Rows)
        {
            var single = await _rig.Request().Lookup.GetDayPriceAsync(new DayPriceQuery(1, row.RoomTypeId, _group, row.Date));
            (single.Price, single.IsNET, single.Reason).Should().Be((row.Price, row.IsNET, row.Reason));
        }
    }

    [Theory]
    [InlineData(719, true)]    // 720 ngày tính cả hai đầu
    [InlineData(720, false)]   // 721 ngày
    public async Task Khoang_Tran720Ngay(int lastOffset, bool accepted)
    {
        var result = await _rig.Request().Lookup.GetDayPriceRangeAsync(new DayPriceRangeQuery(1, [_roomA], _group, Mon, Mon.AddDays(lastOffset)));

        result.IsAccepted.Should().Be(accepted);
        result.Rows.Should().HaveCount(accepted ? 720 : 0);
        if (!accepted)
        {
            result.ErrorCode.Should().Be("RANGE_TOO_LARGE_720");
            result.ErrorMessage.Should().Be("Khoảng ngày tối đa 720 ngày");
        }
    }

    [Fact]
    public async Task Khoang_DanhSachRong_HoacNgayNguoc_TuChoi()
    {
        var empty = await _rig.Request().Lookup.GetDayPriceRangeAsync(new DayPriceRangeQuery(1, [], _group, Mon, Mon));
        var reversed = await _rig.Request().Lookup.GetDayPriceRangeAsync(new DayPriceRangeQuery(1, [_roomA], _group, Mon, Mon.AddDays(-1)));

        (empty.IsAccepted, empty.ErrorCode, empty.Rows.Count).Should().Be((false, "INPUT_INVALID", 0));
        (reversed.IsAccepted, reversed.ErrorCode, reversed.Rows.Count).Should().Be((false, "INPUT_INVALID", 0));
    }
}
