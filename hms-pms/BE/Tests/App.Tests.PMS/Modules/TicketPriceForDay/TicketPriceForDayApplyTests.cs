using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain.HotelScope;

namespace App.Tests.PMS.Modules.TicketPriceForDay;

/// <summary>Áp dụng giá: một giao dịch, so giá lúc Tìm kiếm, ngữ cảnh, nhật ký, EV-22 (R-04-01-8, 19, 23…26, 45, 46).</summary>
public sealed class TicketPriceForDayApplyTests : IDisposable
{
    private readonly DayPriceRig _rig = new();
    private readonly int _group;
    private readonly int _roomA;
    private readonly int _roomB;
    private static readonly DateTime D0 = DayPriceRig.Monday;
    private static readonly DateTime D1 = D0.AddDays(1);
    private static readonly DateTime D2 = D0.AddDays(2);

    public TicketPriceForDayApplyTests()
    {
        _group = _rig.SeedGroup("Khách lẻ");
        _roomA = _rig.SeedRoomType("DLX");
        _roomB = _rig.SeedRoomType("STE");
    }

    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task ApDung_CapNhatVaTaoMoi_TrongMotLenh_DatNET_NhatKy_MotSuKien()
    {
        _rig.SeedPrice(_group, _roomA, D0, 500000m, isNet: null);
        var request = _rig.Request();

        var response = await request.Service.ApplyAsync(DayPriceRig.Apply(_group, [_roomA, _roomB], D0, D2,
            (_roomA, D0, 500000m, 700000m), (_roomB, D2, null, 0m)));

        response.Status.Should().BeTrue(response.Message + " " + request.Errors);
        response.Data!.CreatedCount.Should().Be(1);
        response.Data.UpdatedCount.Should().Be(1);
        _rig.Cells().Should().Equal(
            $"1|{_group}|{_roomA}|2026-11-16|700000|1",
            $"1|{_group}|{_roomB}|2026-11-18|0|1");
        _rig.Rows($"SELECT CreatedUser, IFNULL(UpdatedUser, 'null') FROM TicketPriceForDay ORDER BY RoomTypeId").Should().Equal($"0|{DayPriceRig.ActorId}", $"{DayPriceRig.ActorId}|null");

        // Một dòng cho MỖI trường đổi của mỗi ô, ObjectId = Id ô, đơn vị của vai trò (R-04-01-46).
        _rig.FieldLogActions().Should().Equal(
            "Giá: 500,000 → 700,000 (ngày 16/11/2026, loại phòng 'DLX', nhóm 'Khách lẻ')",
            "Giá đã gồm thuế phí: (trống) → Có (ngày 16/11/2026, loại phòng 'DLX', nhóm 'Khách lẻ')",
            "Giá: (trống) → 0 (ngày 18/11/2026, loại phòng 'STE', nhóm 'Khách lẻ')",
            "Giá đã gồm thuế phí: (trống) → Có (ngày 18/11/2026, loại phòng 'STE', nhóm 'Khách lẻ')");
        _rig.Rows("SELECT DISTINCT DepartmentId FROM \"Log\"").Should().Equal(DayPriceRig.Dept1.ToString());
        _rig.Rows("SELECT l.ObjectId FROM \"Log\" l JOIN TicketPriceForDay p ON p.Id = CAST(l.ObjectId AS INTEGER) WHERE l.Action LIKE 'Giá:%'").Should().HaveCount(2);

        var published = request.Events.Published.Should().ContainSingle().Subject;
        published.HotelId.Should().Be(1);
        published.PriceSet.Should().Be(RatePriceChangedEvent.Day);
        published.RoomTypeIds.Should().Equal(_roomA, _roomB);
        published.PartnerGroupId.Should().Be(_group);
        published.FromDate.Should().Be(D0);
        published.ToDate.Should().Be(D2);
    }

    [Theory]
    [InlineData(600000, 500000)]   // lúc Tìm kiếm thấy 600,000 nhưng nay là 500,000
    [InlineData(null, 500000)]     // lúc Tìm kiếm trống nhưng nay đã có bản ghi
    public async Task ApDung_MotOLech_HuyCaLenh_KhongGhi(int? oldSeen, int current)
    {
        _rig.SeedPrice(_group, _roomA, D0, current);
        var request = _rig.Request();

        var response = await request.Service.ApplyAsync(DayPriceRig.Apply(_group, [_roomA], D0, D2,
            (_roomA, D1, null, 900000m), (_roomA, D0, oldSeen, 700000m)));

        response.Status.Should().BeFalse();
        response.Message.Should().Be(DayPriceMessages.PriceChanged);
        _rig.Cells().Should().Equal($"1|{_group}|{_roomA}|2026-11-16|{current}|1");
        _rig.LogActions().Should().BeEmpty();
        request.Events.Published.Should().BeEmpty();
    }

    [Fact]
    public async Task ApDung_OLucTimCoGiaNayDaBiXoa_BaoGiaDaDoi()
    {
        var response = await _rig.Request().Service.ApplyAsync(DayPriceRig.Apply(_group, [_roomA], D0, D2, (_roomA, D0, 500000m, 700000m)));

        response.Message.Should().Be(DayPriceMessages.PriceChanged);
        _rig.Cells().Should().BeEmpty();
    }

    [Fact]
    public async Task ApDung_NguoiKhacTaoTruocKhiLuu_TrungKhoa_BaoGiaDaDoi_KhongLoLoi()
    {
        var race = new ConcurrentWriteInterceptor(
            $"INSERT INTO TicketPriceForDay (HotelId, PartnerGroupId, RoomTypeId, \"Date\", Price, IsNET, CreatedDate, CreatedUser) VALUES (1, {_group}, {_roomA}, '2026-11-16 00:00:00', '111.0', 1, '2026-11-16 00:00:00', 0)");
        var request = _rig.Request(interceptors: race);

        var response = await request.Service.ApplyAsync(DayPriceRig.Apply(_group, [_roomA], D0, D2, (_roomA, D0, null, 700000m)));

        race.Fired.Should().Be(1);
        response.Status.Should().BeFalse();
        response.Message.Should().Be(DayPriceMessages.PriceChanged, request.Errors);
        _rig.Cells().Should().BeEmpty("cả giao dịch bị huỷ");
        _rig.LogActions().Should().BeEmpty();
        request.Events.Published.Should().BeEmpty();
    }

    [Fact]
    public async Task ApDung_NguoiKhacDoiGiaGiuaLucNapVaLucLuu_CapNhatCoDieuKien_BaoGiaDaDoi()
    {
        var id = _rig.SeedPrice(_group, _roomA, D0, 500000m);
        var race = new ConcurrentWriteInterceptor($"UPDATE TicketPriceForDay SET Price = '999.0' WHERE Id = {id}");
        var request = _rig.Request(interceptors: race);

        var response = await request.Service.ApplyAsync(DayPriceRig.Apply(_group, [_roomA], D0, D2, (_roomA, D0, 500000m, 700000m)));

        race.Fired.Should().Be(1);
        response.Message.Should().Be(DayPriceMessages.PriceChanged, request.Errors);
        _rig.Cells().Should().Equal($"1|{_group}|{_roomA}|2026-11-16|500000|1");
        _rig.LogActions().Should().BeEmpty();
    }

    [Fact]
    public async Task ApDung_BenNhanSuKienNem_HuyCaGiaVaNhatKy()
    {
        var request = _rig.Request();
        request.Events.Fail = true;

        var response = await request.Service.ApplyAsync(DayPriceRig.Apply(_group, [_roomA], D0, D2, (_roomA, D0, null, 700000m)));

        response.Status.Should().BeFalse();
        _rig.Cells().Should().BeEmpty();
        _rig.LogActions().Should().BeEmpty();
    }

    [Fact]
    public async Task ApDung_KhongCoO_HoacKhongOThatSuDoi_BaoKhongCoThayDoi_KhongPhatSuKien()
    {
        _rig.SeedPrice(_group, _roomA, D0, 500000m);
        var request = _rig.Request();

        var empty = await request.Service.ApplyAsync(DayPriceRig.Apply(_group, [_roomA], D0, D2));
        var same = await request.Service.ApplyAsync(DayPriceRig.Apply(_group, [_roomA], D0, D2, (_roomA, D0, 500000m, 500000m)));

        empty.Message.Should().Be(DayPriceMessages.NoChange);
        same.Message.Should().Be(DayPriceMessages.NoChange);
        _rig.LogActions().Should().BeEmpty();
        request.Events.Published.Should().BeEmpty();
    }

    [Fact]
    public async Task ApDung_OGiaBangNhungCoNetTrong_GhiLaiThanhNET()
    {
        _rig.SeedPrice(_group, _roomA, D0, 500000m, isNet: false);

        var response = await _rig.Request().Service.ApplyAsync(DayPriceRig.Apply(_group, [_roomA], D0, D2, (_roomA, D0, 500000m, 500000m)));

        response.Status.Should().BeTrue();
        _rig.Cells().Should().Equal($"1|{_group}|{_roomA}|2026-11-16|500000|1");
        _rig.FieldLogActions().Should().Equal("Giá đã gồm thuế phí: Không → Có (ngày 16/11/2026, loại phòng 'DLX', nhóm 'Khách lẻ')");
    }

    [Theory]
    [InlineData(-1, false)]   // loại phòng ngoài ngữ cảnh
    [InlineData(-1, true)]    // ngày trước khoảng
    [InlineData(3, true)]     // ngày sau khoảng
    public async Task ApDung_ONgoaiNguCanh_TuChoiCaLenh(int dayOffset, bool dateOutside)
    {
        var cell = dateOutside ? (_roomA, D0.AddDays(dayOffset), (decimal?)null, 700000m) : (_roomB, D0, (decimal?)null, 700000m);

        var response = await _rig.Request().Service.ApplyAsync(DayPriceRig.Apply(_group, [_roomA], D0, D2, (_roomA, D1, null, 1m), cell));

        response.Message.Should().Be(DayPriceMessages.ContextMismatch);
        _rig.Cells().Should().BeEmpty();
    }

    [Fact]
    public async Task ApDung_OLapHaiLan_TuChoi()
    {
        var response = await _rig.Request().Service.ApplyAsync(DayPriceRig.Apply(_group, [_roomA], D0, D2, (_roomA, D0, null, 1m), (_roomA, D0.AddHours(5), null, 2m)));

        response.Message.Should().Be(DayPriceMessages.ContextMismatch);
        _rig.Cells().Should().BeEmpty();
    }

    [Theory]
    [InlineData("-1", false)]
    [InlineData("0.5", false)]
    [InlineData("10000000000000", false)]
    [InlineData("9999999999999", true)]
    [InlineData("0", true)]
    public async Task ApDung_MienGia(string price, bool accepted)
    {
        var value = decimal.Parse(price, System.Globalization.CultureInfo.InvariantCulture);

        var response = await _rig.Request().Service.ApplyAsync(DayPriceRig.Apply(_group, [_roomA], D0, D2, (_roomA, D0, null, value)));

        response.Status.Should().Be(accepted);
        if (!accepted) response.Message.Should().Be(DayPriceMessages.PriceInvalid);
        _rig.Cells().Should().HaveCount(accepted ? 1 : 0);
    }

    [Theory]
    [InlineData(91, true)]    // 92 ngày tính cả hai đầu
    [InlineData(92, false)]   // 93 ngày
    public async Task ApDung_Tran92Ngay(int lastOffset, bool accepted)
    {
        var response = await _rig.Request().Service.ApplyAsync(DayPriceRig.Apply(_group, [_roomA], D0, D0.AddDays(lastOffset), (_roomA, D0, null, 1m)));

        response.Status.Should().Be(accepted);
        if (!accepted) response.Message.Should().Be(DayPriceMessages.RangeTooLarge);
    }

    [Fact]
    public async Task ApDung_LoaiPhongHoacNhomKhachSanKhac_Chan403_KhongGhi()
    {
        var foreignRoom = _rig.SeedRoomType("X", DayPriceRig.Dept2);
        var foreignGroup = _rig.SeedGroup("Nhóm khách sạn 2", DayPriceRig.Dept2);

        var byRoom = _rig.Request();
        await byRoom.Service.ApplyAsync(DayPriceRig.Apply(_group, [foreignRoom], D0, D2, (foreignRoom, D0, null, 1m)));
        var byGroup = _rig.Request();
        await byGroup.Service.ApplyAsync(DayPriceRig.Apply(foreignGroup, [_roomA], D0, D2, (_roomA, D0, null, 1m)));

        byRoom.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("bộ lọc HotelScopeViolationFilter đổi thành 403");
        byGroup.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>();
        _rig.Cells().Should().BeEmpty();
    }

    [Fact]
    public async Task ApDung_ThamChieuKhongTonTai_TuChoi()
    {
        var response = await _rig.Request().Service.ApplyAsync(DayPriceRig.Apply(9999, [_roomA], D0, D2, (_roomA, D0, null, 1m)));

        response.Message.Should().Be(DayPriceMessages.ReferenceInvalid);
        _rig.Cells().Should().BeEmpty();
    }

    [Fact]
    public async Task ApDung_KhachSanKhac_KhongDungOCuaKhachSanNay()
    {
        _rig.SeedPrice(_group, _roomA, D0, 500000m);
        var group2 = _rig.SeedGroup("G2", DayPriceRig.Dept2);
        var room2 = _rig.SeedRoomType("R2", DayPriceRig.Dept2);

        var response = await _rig.Request(DayPriceRig.Dept2).Service.ApplyAsync(DayPriceRig.Apply(group2, [room2], D0, D2, (room2, D0, null, 1m)));

        response.Status.Should().BeTrue();
        _rig.Cells().Should().Equal($"1|{_group}|{_roomA}|2026-11-16|500000|1", $"2|{group2}|{room2}|2026-11-16|1|1");
    }
}
