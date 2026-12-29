using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Tests.PMS.Modules.Reservation;

namespace App.Tests.PMS.Modules.Folio;

/// <summary>
/// Xem trước tiền phòng (F-08-06) báo giá CẢ TẬP phòng một lượt (decisions #106), với VW-08 giá giờ và phụ phí THẬT: đúng giá của từng loại phòng và nhóm khách, giống hệt khi xem riêng từng phòng,
/// và số câu truy vấn không tăng theo số phòng. Hai loại phòng A, B; hai đơn thuộc hai nhóm khách 1, 2.
/// </summary>
public sealed class FolioRoomChargePriceBatchTests : IDisposable
{
    private const string Stamp = "2026-01-01 00:00:00";

    private static readonly DateTime Morning = FolioRig.Today.AddHours(8);

    private readonly FolioRig _rig = new();
    private readonly int _typeA;
    private readonly int _typeB;
    private readonly int _order1;
    private readonly int _order2;

    /// <summary>Gieo bốn dịch vụ tiền phòng (không thuế phí để thành tiền = giá), bảng giá giờ, phụ phí và giá ngày.</summary>
    public FolioRoomChargePriceBatchTests()
    {
        _rig.SetHotel();
        foreach (var binding in new[] { FolioRules.BindingRoomDay, FolioRules.BindingRoomHour, FolioRules.BindingEarlyIn, FolioRules.BindingLateOut })
            _rig.SeedBound(binding);
        _rig.SetStatus(_rig.Room, (int)EReservationRoomStatus.Checkout);   // chỉ tính các phòng gieo trong test
        _typeA = _rig.Base.SeedRoomType(1, "LA", "Loại A");
        _typeB = _rig.Base.SeedRoomType(1, "LB", "Loại B");
        var group1 = Group("N1");
        var group2 = Group("N2");
        _order1 = _rig.Reservation;
        _order2 = _rig.SeedOtherBooking(1, "BK-2").Reservation;
        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET Status = {(int)EReservationRoomStatus.Checkout} WHERE ReservationId = {_order2}");
        _rig.Base.Execute($"UPDATE \"Reservation\" SET PartnerGroupId = {group1} WHERE Id = {_order1}");
        _rig.Base.Execute($"UPDATE \"Reservation\" SET PartnerGroupId = {group2} WHERE Id = {_order2}");
        _rig.Base.SeedRaw("TicketPriceHourSetting", ("HotelId", 1), ("HourTierMode", 0), ("HourToDayAfterHours", 3), ("CreatedDate", Stamp));

        HourTable(_typeA, group1, (2, 200_000m), (4, 400_000m));
        HourTable(_typeB, group1, (2, 250_000m), (4, 450_000m));
        HourTable(_typeB, group2, (2, 270_000m));
        _rig.Base.SeedRaw("TicketPriceForDay", ("HotelId", 1), ("RoomTypeId", _typeA), ("PartnerGroupId", group1), ("Date", FolioRig.Text(FolioRig.Today)), ("Price", "900000.0"), ("CreatedDate", Stamp));
        SurchargeTable(_typeA, group1, (0, 2, 50_000m), (0, 6, 90_000m), (1, 3, 60_000m));
        SurchargeTable(_typeB, group1, (0, 2, 55_000m), (1, 3, 65_000m));
        SurchargeTable(_typeB, group2, (0, 2, 57_000m));
    }

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task TienGio_MoiPhongDungGiaCuaLoaiPhongVaNhomKhach()
    {
        SeedStays(FolioRules.BindingRoomHour);

        (await RowsAsync(FolioRules.BindingRoomHour)).Select(x => (x.RowCode, x.Price, x.PriceBasis, x.ChargedHours, x.Notice)).Should().Equal([
            (null, 200_000m, HourPriceResult.HourPriceBasis, 1, null),
            (null, 400_000m, HourPriceResult.HourPriceBasis, 3, null),
            (null, 250_000m, HourPriceResult.HourPriceBasis, 1, null),
            (null, 900_000m, HourPriceResult.DayPriceBasis, 10, null),
            (FolioRules.RowMissingPrice, null, null, null, null),
            (FolioRules.RowMissingTier, null, null, null, null),
            (null, 270_000m, HourPriceResult.HourPriceBasis, 1, null),
            (null, 400_000m, HourPriceResult.HourPriceBasis, 5, HourPriceResult.AboveHighestTier),
            (FolioRules.RowDuplicate, 250_000m, HourPriceResult.HourPriceBasis, 1, null),
            (FolioRules.RowNoCheckout, 200_000m, HourPriceResult.HourPriceBasis, 0, null),
        ]);
    }

    [Fact]
    public async Task PhuPhi_MoiPhongDungGia_PhongKhongVuotPhutAnHanKhongLietKe()
    {
        SeedStays(FolioRules.BindingEarlyIn);
        SeedStays(FolioRules.BindingLateOut);

        (await RowsAsync(FolioRules.BindingEarlyIn)).Select(x => (x.RowCode, x.Price, x.ChargedHours, x.Minutes)).Should().Equal([
            (null, 50_000m, 2, 120), (null, 90_000m, 6, 360), (null, 55_000m, 2, 120), (FolioRules.RowMissingTier, null, null, 120), (null, 57_000m, 2, 120)]);
        (await RowsAsync(FolioRules.BindingLateOut)).Select(x => (x.RowCode, x.Price, x.ChargedHours, x.Minutes)).Should().Equal([
            (null, 60_000m, 3, 180), (null, 65_000m, 3, 180), (FolioRules.RowMissingTier, null, null, 180)]);
    }

    [Theory]
    [InlineData(FolioRules.BindingRoomDay)]
    [InlineData(FolioRules.BindingRoomHour)]
    [InlineData(FolioRules.BindingEarlyIn)]
    [InlineData(FolioRules.BindingLateOut)]
    public async Task XemCaKhachSan_GiongXemRiengTungPhong(string binding)
    {
        var stays = SeedStays(binding).Where(x => x.Fixed).Select(x => x.Id).ToList();

        var all = (await RowsAsync(binding)).Where(x => stays.Contains(x.ReservationRoomId)).ToList();

        var single = new List<FolioRoomChargeRowDTO>();
        foreach (var id in stays)
            single.AddRange(await RowsAsync(binding, id));
        all.Should().NotBeEmpty();
        all.Should().BeEquivalentTo(single, o => o.WithStrictOrdering());
    }

    [Theory]
    [InlineData(FolioRules.BindingRoomDay)]
    [InlineData(FolioRules.BindingRoomHour)]
    [InlineData(FolioRules.BindingEarlyIn)]
    [InlineData(FolioRules.BindingLateOut)]
    public async Task SoTruyVan_KhongTangTheoSoPhong(string binding)
    {
        SeedStays(binding);
        var few = await CountQueriesAsync(binding);
        for (var i = 0; i < 4; i++)
            SeedStays(binding);

        var many = await CountQueriesAsync(binding);

        many.Rows.Should().Be(few.Rows * 5, "gấp năm số phòng");
        many.Queries.Should().Be(few.Queries, "gấp năm số phòng mà không thêm truy vấn nào");
    }

    [Fact]
    public async Task TraGia_MotLuotChoCaTap_KhongCoPhongThiKhongTra()
    {
        var hour = new FakeHourPriceLookup();
        var fee = new FakeEarlyLatePriceLookup();
        async Task PreviewAsync(string binding) => (await _rig.Request(hourPrices: hour, earlyLatePrices: fee).Service.RoomChargePreview(new FolioRoomChargePreviewQuery { BindingCode = binding })).Status.Should().BeTrue();

        await PreviewAsync(FolioRules.BindingRoomHour);
        await PreviewAsync(FolioRules.BindingEarlyIn);
        (hour.Rounds, fee.Rounds).Should().Be((0, 0));

        SeedStays(FolioRules.BindingRoomHour);
        SeedStays(FolioRules.BindingEarlyIn);
        await PreviewAsync(FolioRules.BindingRoomHour);
        await PreviewAsync(FolioRules.BindingEarlyIn);

        (hour.Rounds, hour.Calls.Count).Should().Be((1, 10));
        (fee.Rounds, fee.Calls.Count).Should().Be((1, 5), "phòng không vượt phút ân hạn thì không tra");
    }

    /// <summary>Số dòng và số câu truy vấn của một lần xem trước cả khách sạn.</summary>
    private async Task<(int Rows, int Queries)> CountQueriesAsync(string binding)
    {
        var counter = new ReservationSqlCounter();
        var request = _rig.Request(realPrices: true, interceptor: counter);
        counter.Enabled = true;
        var r = await request.Service.RoomChargePreview(new FolioRoomChargePreviewQuery { BindingCode = binding });
        r.Status.Should().BeTrue(r.Message + request.Errors);
        counter.Commands.Should().NotBeEmpty();
        return (r.Data.CountAll, counter.Commands.Count);
    }

    /// <summary>Mọi dòng xem trước của một biến thể, hoặc của riêng phòng <paramref name="only"/>.</summary>
    private async Task<List<FolioRoomChargeRowDTO>> RowsAsync(string binding, int? only = null)
    {
        var request = _rig.Request(realPrices: true);
        var r = await request.Service.RoomChargePreview(new FolioRoomChargePreviewQuery { BindingCode = binding, ReservationRoomId = only, PageSize = 100 });
        r.Status.Should().BeTrue(r.Message + request.Errors);
        return r.Data.Rows;
    }

    /// <summary>Gieo một bộ phòng của biến thể (đủ nhánh có giá, thiếu giá, thiếu mốc, trùng). <c>Fixed</c> = kết quả không phụ thuộc đồng hồ.</summary>
    private List<(int Id, bool Fixed)> SeedStays(string binding)
    {
        switch (binding)
        {
            case FolioRules.BindingRoomHour:
                var charged = Hourly(_order1, _typeB, 60);
                _rig.SeedTransaction(_order1, charged, _rig.WaterService, 1m, useRoom: charged, bindingCode: binding, createdDate: FolioRig.Text(Morning.AddMinutes(5)));
                var hourly = new[]
                {
                    Hourly(_order1, _typeA, 60), Hourly(_order1, _typeA, 190), Hourly(_order1, _typeB, 60), Hourly(_order1, _typeA, 600), Hourly(_order1, _typeB, 600), Hourly(_order2, _typeA, 60), Hourly(_order2, _typeB, 60),
                    Hourly(_order1, _typeA, 310), charged,
                }.Select(x => (x, true)).ToList();
                // Vào ở thời điểm sau đồng hồ thật: chưa có giờ ra thì tạm tính 0 phút dù test chạy lúc nào.
                hourly.Add((Stay(_order1, _typeA, rental: 1, actualIn: PTCore.Common.AppClock.Now.AddDays(1)), false));
                return Renumber(hourly);

            case FolioRules.BindingEarlyIn:
                // Số phút đến sớm so với 14:00; dòng cuối đúng bằng phút ân hạn (10) nên không liệt kê.
                return new[] { (_order1, _typeA, 120), (_order1, _typeA, 360), (_order1, _typeB, 120), (_order2, _typeA, 120), (_order2, _typeB, 120), (_order1, _typeA, 10) }
                    .Select(x => (Stay(x.Item1, x.Item2, actualIn: FolioRig.Today.AddHours(14).AddMinutes(-x.Item3)), true)).ToList();

            case FolioRules.BindingLateOut:
                // Số phút về muộn so với 12:00; dòng cuối đúng bằng phút ân hạn (10) nên không liệt kê.
                return new[] { (_order1, _typeA, 180), (_order1, _typeB, 180), (_order2, _typeB, 180), (_order1, _typeA, 10) }
                    .Select(x => (Stay(x.Item1, x.Item2, checkOut: FolioRig.Today.AddHours(12), actualIn: FolioRig.Today.AddDays(-1).AddHours(14), actualOut: FolioRig.Today.AddHours(12).AddMinutes(x.Item3)), true)).ToList();

            default:
                var priced = Stay(_order1, _typeA);
                _rig.SeedNight(priced, 1_000_000m);
                return [(priced, true), (Stay(_order2, _typeB), true)];
        }
    }

    /// <summary>Phòng đã trùng được gieo trước để có giao dịch; đưa về cuối bằng cách đổi mã, để thứ tự dòng (theo mã phòng-đơn) khớp thứ tự khai trong test.</summary>
    private List<(int Id, bool Fixed)> Renumber(List<(int Id, bool Fixed)> stays)
    {
        var next = (int)_rig.Base.Count("SELECT MAX(Id) FROM \"ReservationRoom\"");
        return stays.Select(x =>
        {
            var id = ++next;
            _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET Id = {id} WHERE Id = {x.Id}");
            _rig.Base.Execute($"UPDATE \"Transaction\" SET UseReservationRoomId = {id}, FolioReservationRoomId = {id} WHERE UseReservationRoomId = {x.Id}");
            return (id, x.Fixed);
        }).ToList();
    }

    private int Hourly(int order, int type, int minutes) => Stay(order, type, rental: 1, actualIn: Morning, actualOut: Morning.AddMinutes(minutes));

    private int Stay(int order, int type, int rental = 0, DateTime? checkOut = null, DateTime? actualIn = null, DateTime? actualOut = null)
    {
        var id = _rig.SeedStay(order, rental: rental, checkOut: checkOut, actualIn: actualIn, actualOut: actualOut);
        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET RoomTypeId = {type} WHERE Id = {id}");
        return id;
    }

    private int Group(string code) => _rig.Base.SeedRaw("PartnerGroup", ("HotelId", 1), ("Code", code), ("Name", "Nhóm " + code), ("Status", 1), ("CreatedDate", Stamp));

    /// <summary>Bảng giá giờ đang bật; hôm nay của giàn là thứ Bảy, các thứ khác giá 1 đồng để lấy sai cột là lộ.</summary>
    private void HourTable(int type, int group, params (int Hour, decimal Price)[] tiers)
    {
        var header = _rig.Base.SeedRaw("TicketPriceForHour", ("HotelId", 1), ("RoomTypeId", type), ("PartnerGroupId", group), ("Name", $"G{type}-{group}"), ("IsActive", 1), ("CreatedDate", Stamp));
        foreach (var (hour, price) in tiers)
            _rig.Base.SeedRaw("TicketPriceForHourItem", [("TicketPriceForHourId", header), ("Hour", hour), .. Prices(price)]);
    }

    /// <summary>Bảng phụ phí đang bật (loại 0 đến sớm, 1 về muộn).</summary>
    private void SurchargeTable(int type, int group, params (int Kind, int Hour, decimal Price)[] tiers)
    {
        var header = _rig.Base.SeedRaw("TicketPriceEALCheckIn", ("HotelId", 1), ("RoomTypeId", type), ("PartnerGroupId", group), ("Name", $"P{type}-{group}"), ("IsActive", 1), ("CreatedDate", Stamp));
        foreach (var (kind, hour, price) in tiers)
            _rig.Base.SeedRaw("TicketPriceEALCheckInItem", [("TicketPriceEALCheckInId", header), ("Type", kind), ("Hour", hour), .. Prices(price)]);
    }

    private static (string, object?)[] Prices(decimal saturday)
        => [.. new[] { "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Sunday" }.Select(x => ("Price" + x, (object?)"1.0")), ("PriceSaturday", FolioRig.Num(saturday))];
}
