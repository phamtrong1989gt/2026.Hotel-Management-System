using App.Modules.PMS.Application;

namespace App.Tests.PMS.Modules.TicketPriceForDay;

/// <summary>Xoá giá: chọn theo thứ trong ngữ cảnh, đếm tham chiếu theo lô, nhật ký giá cũ, EV-22 (R-04-01-27, 28, 45, 46).</summary>
public sealed class TicketPriceForDayDeleteTests : IDisposable
{
    private readonly DayPriceRig _rig = new();
    private readonly int _group;
    private readonly int _otherGroup;
    private readonly int _roomA;
    private readonly int _roomB;
    private static readonly DateTime Mon = DayPriceRig.Monday;
    private static readonly DateTime Tue = Mon.AddDays(1);
    private static readonly DateTime Sun = Mon.AddDays(6);

    public TicketPriceForDayDeleteTests()
    {
        _group = _rig.SeedGroup("Khách lẻ");
        _otherGroup = _rig.SeedGroup("Công ty");
        _roomA = _rig.SeedRoomType("DLX");
        _roomB = _rig.SeedRoomType("STE");
    }

    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task Xoa_ChiOKhopThuTrongNguCanh_NhatKyGiaCu_MotSuKien()
    {
        _rig.SeedPrice(_group, _roomA, Mon, 500000m);
        _rig.SeedPrice(_group, _roomA, Tue, 600000m);       // thứ ba — không tick
        _rig.SeedPrice(_group, _roomA, Sun, 800000m, isNet: null);
        _rig.SeedPrice(_group, _roomA, Mon.AddDays(7), 1m);  // thứ hai ngoài khoảng
        _rig.SeedPrice(_group, _roomB, Mon, 2m);             // loại phòng ngoài ngữ cảnh
        _rig.SeedPrice(_otherGroup, _roomA, Mon, 3m);        // nhóm khác
        var request = _rig.Request();

        var response = await request.Service.DeletePricesAsync(DayPriceRig.Delete(_group, [_roomA], Mon, Sun, DayOfWeek.Monday, DayOfWeek.Sunday));

        response.Status.Should().BeTrue(response.Message + " " + request.Errors);
        response.Data!.DeletedCount.Should().Be(2);
        _rig.Cells().Should().Equal(
            $"1|{_group}|{_roomA}|2026-11-17|600000|1",
            $"1|{_group}|{_roomA}|2026-11-23|1|1",
            $"1|{_group}|{_roomB}|2026-11-16|2|1",
            $"1|{_otherGroup}|{_roomA}|2026-11-16|3|1");
        _rig.FieldLogActions().Should().Equal(
            "Giá: 500.000 → (trống) (ngày 16/11/2026, loại phòng 'DLX', nhóm 'Khách lẻ')",
            "Giá đã gồm thuế phí: Có → (trống) (ngày 16/11/2026, loại phòng 'DLX', nhóm 'Khách lẻ')",
            "Giá: 800.000 → (trống) (ngày 22/11/2026, loại phòng 'DLX', nhóm 'Khách lẻ')");
        var published = request.Events.Published.Should().ContainSingle().Subject;
        published.RoomTypeIds.Should().Equal(_roomA);
        published.FromDate.Should().Be(Mon);
        published.ToDate.Should().Be(Sun);
    }

    [Fact]
    public async Task Xoa_ChuaTickThu_HoacKhongOKhop_BaoDungCau()
    {
        _rig.SeedPrice(_group, _roomA, Mon, 500000m);

        var noDay = await _rig.Request().Service.DeletePricesAsync(DayPriceRig.Delete(_group, [_roomA], Mon, Sun));
        var nothing = await _rig.Request().Service.DeletePricesAsync(DayPriceRig.Delete(_group, [_roomA], Mon, Sun, DayOfWeek.Friday));

        noDay.Message.Should().Be(DayPriceMessages.NoWeekday);
        nothing.Message.Should().Be(DayPriceMessages.NothingToDelete);
        _rig.Cells().Should().HaveCount(1);
    }

    [Fact]
    public async Task Xoa_DemThamChieuTheoLo100_MotOConThamChieu_KhongXoaONao()
    {
        var rooms = new List<int> { _roomA, _roomB };
        for (var i = 0; i < 60; i++)
        {
            _rig.SeedPrice(_group, _roomA, Mon.AddDays(i), 1m);
            _rig.SeedPrice(_group, _roomB, Mon.AddDays(i), 1m);
        }

        var counter = new FakeReferenceCounter { ReferencedBatch = 2 };   // chỉ lô THỨ HAI có tham chiếu
        var request = _rig.Request(counter: counter);

        var response = await request.Service.DeletePricesAsync(DayPriceRig.Delete(_group, rooms, Mon, Mon.AddDays(59), Enum.GetValues<DayOfWeek>()));

        counter.BatchSizes.Should().Equal(100, 20);
        response.Status.Should().BeFalse();
        response.Message.Should().Be("Không thể xoá vì còn 3 bản ghi tham chiếu (FolioLine: 3)");
        _rig.Cells().Should().HaveCount(120);
        _rig.LogActions().Should().BeEmpty();
        request.Events.Published.Should().BeEmpty();
    }

    [Fact]
    public async Task Xoa_NguoiKhacDoiGiaGiuaChung_KhongXoaONao()
    {
        var first = _rig.SeedPrice(_group, _roomA, Mon, 500000m);
        _rig.SeedPrice(_group, _roomA, Tue, 600000m);
        var race = new ConcurrentWriteInterceptor($"UPDATE TicketPriceForDay SET Price = '999.0' WHERE Id = {first}");
        var request = _rig.Request(interceptors: race);

        var response = await request.Service.DeletePricesAsync(DayPriceRig.Delete(_group, [_roomA], Mon, Sun, DayOfWeek.Monday, DayOfWeek.Tuesday));

        race.Fired.Should().Be(1);
        response.Message.Should().Be(DayPriceMessages.PriceChanged, request.Errors);
        _rig.Cells().Should().HaveCount(2);
        _rig.LogActions().Should().BeEmpty();
    }

    [Theory]
    [InlineData(1, false)]
    [InlineData(3, false)]
    [InlineData(2, true)]
    public async Task Xoa_ChiXoaKhiSoODangCoDungSoDaXacNhan(int expected, bool deleted)
    {
        _rig.SeedPrice(_group, _roomA, Mon, 500000m);
        _rig.SeedPrice(_group, _roomA, Tue, 600000m);
        var command = DayPriceRig.Delete(_group, [_roomA], Mon, Sun, DayOfWeek.Monday, DayOfWeek.Tuesday);
        command.ExpectedCount = expected;
        var request = _rig.Request();

        var response = await request.Service.DeletePricesAsync(command);

        response.Status.Should().Be(deleted, response.Message + " " + request.Errors);
        _rig.Cells().Should().HaveCount(deleted ? 0 : 2);
        if (!deleted) response.Message.Should().Be(DayPriceMessages.PriceChanged);
    }

    [Fact]
    public async Task Xoa_KhachSanKhac_KhongChamDuLieu()
    {
        _rig.SeedPrice(_group, _roomA, Mon, 500000m);
        var request = _rig.Request(DayPriceRig.Dept2);

        var response = await request.Service.DeletePricesAsync(DayPriceRig.Delete(_group, [_roomA], Mon, Sun, DayOfWeek.Monday));

        response.Status.Should().BeFalse();
        request.Hotel.Violation.Should().NotBeNull("nhóm của khách sạn khác ⇒ 403");
        _rig.Cells().Should().HaveCount(1);
    }
}
