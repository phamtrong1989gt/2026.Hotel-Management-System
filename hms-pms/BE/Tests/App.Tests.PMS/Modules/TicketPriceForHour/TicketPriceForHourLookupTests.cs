using App.Modules.PMS.Application;
using App.Modules.PMS.Domain;
using Rig = App.Tests.PMS.Modules.TicketPriceForHour.TicketPriceForHourRig;

namespace App.Tests.PMS.Modules.TicketPriceForHour;

/// <summary>Tra giá giờ nội bộ — phần giá giờ của VW-08 (R-04-02-34…39). Giá gốc của mốc = giờ × 1000, Thứ hai cộng 1 … Chủ nhật cộng 7.</summary>
public sealed class TicketPriceForHourLookupTests : IDisposable
{
    private readonly Rig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    /// <summary>R-04-02-34/35: trừ phút ân hạn rồi làm tròn lên; số giờ tính 0 chọn mốc nhỏ nhất.</summary>
    [Theory]
    [InlineData(0, 0, 1)]
    [InlineData(10, 0, 1)]
    [InlineData(11, 1, 1)]
    [InlineData(70, 1, 1)]
    [InlineData(71, 2, 3)]
    [InlineData(190, 3, 3)]
    [InlineData(191, 4, 5)]
    public async Task SoGioTinh_VaChonMoc_CheDoNhoNhatKhongNhoHon(int minutes, int charged, int applied)
    {
        await _rig.CreateActiveAsync("A", Rig.Deluxe, Rig.Walkin, 1, 3, 5);

        var result = await Lookup(minutes);

        (result.Success, result.ChargedHours, result.AppliedHour, result.Price, result.PriceBasis, result.IsNET, result.Notice)
            .Should().Be((true, (int?)charged, (int?)applied, (decimal?)(applied * 1000 + 1), "Hour", (bool?)true, null), result.Message);
    }

    /// <summary>R-04-02-35 chế độ 1: mốc lớn nhất không vượt quá; số giờ tính 0 vẫn lấy mốc nhỏ nhất; dưới mốc nhỏ nhất ⇒ thiếu mốc.</summary>
    [Theory]
    [InlineData(10, 0, 2)]
    [InlineData(190, 3, 2)]
    [InlineData(250, 4, 4)]
    [InlineData(300, 5, 4)]
    [InlineData(11, 1, null)]
    public async Task CheDoLonNhatKhongVuot(int minutes, int charged, int? applied)
    {
        await _rig.CreateActiveAsync("A", Rig.Deluxe, Rig.Walkin, 2, 4, 6);
        _rig.SeedSetting(EHourTierMode.LargestNotAbove);

        var result = await Lookup(minutes);

        result.ChargedHours.Should().Be(charged);
        result.AppliedHour.Should().Be(applied);
        result.Reason.Should().Be(applied is null ? "THIEU_MOC_GIO" : null);
    }

    /// <summary>R-04-02-34: phút ân hạn đọc ở MỖI lần tra; mốc 0 giá 0 là giá hợp lệ.</summary>
    [Fact]
    public async Task PhutAnHan_DocMoiLanTra_GiaBang0HopLe()
    {
        var id = await _rig.CreateActiveAsync("A", Rig.Deluxe, Rig.Walkin, 1);
        await _rig.CreateItemAsync(id, 0, 0);
        _rig.Execute("UPDATE \"TicketPriceForHourItem\" SET PriceMonday = 0 WHERE Hour = 0");

        var free = await Lookup(5);
        (free.Success, free.Price, free.AppliedHour).Should().Be((true, (decimal?)0m, (int?)0));

        _rig.Execute("UPDATE \"Hotel\" SET MinutesBlock = 0 WHERE Id = 1");
        (await Lookup(5)).AppliedHour.Should().Be(1);
    }

    /// <summary>R-04-02-36: giá lấy theo thứ của ngày truyền vào.</summary>
    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 2)]
    [InlineData(2, 3)]
    [InlineData(3, 4)]
    [InlineData(4, 5)]
    [InlineData(5, 6)]
    [InlineData(6, 7)]
    public async Task GiaTheoThu(int daysAfterMonday, int suffix)
    {
        await _rig.CreateActiveAsync("A", Rig.Deluxe, Rig.Walkin, 1);
        Rig.Monday.DayOfWeek.Should().Be(DayOfWeek.Monday);

        (await Lookup(60, date: Rig.Monday.AddDays(daysAfterMonday).AddHours(23))).Price.Should().Be(1000 + suffix);
    }

    /// <summary>R-04-02-37 (a)(b): vượt mốc cao nhất khi N trống, hoặc chênh nhỏ hơn N ⇒ giá mốc cao nhất kèm lưu ý.</summary>
    [Theory]
    [InlineData(null, 600)]
    [InlineData(3, 250)]
    public async Task VuotMoc_ChuaChuyenGiaNgay_GiaMocCaoNhat(int? afterHours, int minutes)
    {
        await _rig.CreateActiveAsync("A", Rig.Deluxe, Rig.Walkin, 1, 2);
        _rig.SeedSetting(EHourTierMode.SmallestNotBelow, afterHours);
        _rig.SeedDayPrice(Rig.Deluxe, Rig.Walkin, Rig.Monday, 500000);

        var result = await Lookup(minutes);

        (result.Success, result.Price, result.AppliedHour, result.PriceBasis, result.Notice)
            .Should().Be((true, (decimal?)2001m, (int?)2, "Hour", "VUOT_MOC_CAO_NHAT"));
    }

    /// <summary>R-04-02-37 (c): chênh đúng N trở lên ⇒ giá và cờ NET của ô giá ngày đúng cặp, đúng ngày.</summary>
    [Theory]
    [InlineData(251, 5)]
    [InlineData(600, 10)]
    public async Task ChuyenGiaNgay(int minutes, int charged)
    {
        await _rig.CreateActiveAsync("A", Rig.Deluxe, Rig.Walkin, 1, 2);
        _rig.SeedSetting(EHourTierMode.SmallestNotBelow, 3);
        _rig.SeedDayPrice(Rig.Deluxe, Rig.Walkin, Rig.Monday, 500000, isNet: "NULL");
        _rig.SeedDayPrice(Rig.Deluxe, Rig.Walkin, Rig.Monday.AddDays(1), 600000);

        var result = await Lookup(minutes, date: Rig.Monday.AddHours(9));

        (result.Success, result.Price, result.IsNET, result.PriceBasis, result.AppliedHour, result.ChargedHours, result.Notice)
            .Should().Be((true, (decimal?)500000m, null, "Day", null, (int?)charged, null), result.Message);
    }

    /// <summary>R-04-02-37 (c) + R-04-02-4: thiếu ô giá ngày ⇒ THIEU_GIA kèm câu, KHÔNG dùng giá mốc, không mượn giá nhóm / loại phòng / ngày khác.</summary>
    [Fact]
    public async Task ChuyenGiaNgay_ThieuOGia()
    {
        await _rig.CreateActiveAsync("A", Rig.Deluxe, Rig.Walkin, 1, 2);
        _rig.SeedSetting(EHourTierMode.SmallestNotBelow, 3);
        _rig.SeedDayPrice(Rig.Deluxe, Rig.Ota, Rig.Monday, 1);
        _rig.SeedDayPrice(Rig.Suite, Rig.Walkin, Rig.Monday, 2);
        _rig.SeedDayPrice(Rig.Deluxe, Rig.Walkin, Rig.Monday.AddDays(1), 3);

        var result = await Lookup(310);

        (result.Success, result.Price, result.Reason, result.ChargedHours).Should().Be((false, null, "THIEU_GIA", (int?)5));
        result.Message.Should().Be("Thuê giờ từ 5 giờ tính giá ngày nhưng chưa có giá ngày 30/11/2026 của Deluxe, Khach le (số giờ tính 5)");
    }

    /// <summary>R-04-02-13/37/38: không tiêu đề bật, tiêu đề bật không còn mốc ⇒ THIEU_MOC_GIO kèm số giờ.</summary>
    [Fact]
    public async Task KhongTieuDeBat_HoacKhongMoc_ThieuMocGio()
    {
        var off = await _rig.CreateHeaderAsync("Tat");
        await _rig.CreateItemAsync(off, 1);

        var none = await Lookup(71);
        (none.Reason, none.ChargedHours, none.Price).Should().Be(("THIEU_MOC_GIO", (int?)2, null));
        none.Message.Should().Contain("2").And.Contain("Deluxe").And.Contain("Khach le");

        await _rig.ActivateAsync(off);
        _rig.Execute("DELETE FROM \"TicketPriceForHourItem\"");
        _rig.SeedSetting(EHourTierMode.SmallestNotBelow, 1);
        _rig.SeedDayPrice(Rig.Deluxe, Rig.Walkin, Rig.Monday, 500000);
        (await Lookup(600)).Reason.Should().Be("THIEU_MOC_GIO", "không có mốc thì không có mốc cao nhất để chuyển giá ngày");
    }

    /// <summary>R-04-02-39: đầu vào thiếu / sai, gói giá, loại phụ phí, khách sạn khác ⇒ INPUT_INVALID.</summary>
    [Fact]
    public async Task DauVaoSai_TuChoi()
    {
        await _rig.CreateActiveAsync("A", Rig.Deluxe, Rig.Walkin, 1);
        var good = new HourPriceRequest(1, Rig.Deluxe, Rig.Walkin, 60, Rig.Monday);
        var bad = new[]
        {
            good with { RoomTypeId = null }, good with { PartnerGroupId = null }, good with { Minutes = null }, good with { Date = null },
            good with { Minutes = -1 }, good with { RatePlanId = 1 }, good with { EalType = 0 }, good with { EalType = 2 }, good with { HotelId = 2 },
        };

        foreach (var request in bad)
        {
            var result = await _rig.Request().Lookup.LookupAsync(request);
            (result.Reason, result.Price).Should().Be(("INPUT_INVALID", null), request.ToString());
        }

        (await _rig.Request().Lookup.LookupAsync(good)).Success.Should().BeTrue();
    }

    /// <summary>R-04-02-2/39: tham chiếu khác khách sạn / không tồn tại ⇒ REF_INVALID; khách sạn B không tra được giá của A; nhóm đã ngừng vẫn tra được; tra không ghi gì.</summary>
    [Fact]
    public async Task ThamChieu_KhachSan_NhomDaNgung_ChiDoc()
    {
        await _rig.CreateActiveAsync("A", Rig.Deluxe, Rig.StoppedGroup, 1);
        var logs = _rig.Logs().Count;

        (await _rig.Request().Lookup.LookupAsync(new(1, Rig.OtherHotelRoomType, Rig.Walkin, 60, Rig.Monday))).Reason.Should().Be("REF_INVALID");
        (await _rig.Request().Lookup.LookupAsync(new(1, Rig.Deluxe, Rig.OtherHotelGroup, 60, Rig.Monday))).Reason.Should().Be("REF_INVALID");
        (await _rig.Request().Lookup.LookupAsync(new(1, 999, Rig.Walkin, 60, Rig.Monday))).Reason.Should().Be("REF_INVALID");
        (await _rig.Request(Rig.Dept2).Lookup.LookupAsync(new(2, Rig.Deluxe, Rig.StoppedGroup, 60, Rig.Monday))).Reason.Should().Be("REF_INVALID");

        var request = _rig.Request();
        (await request.Lookup.LookupAsync(new(1, Rig.Deluxe, Rig.StoppedGroup, 60, Rig.Monday))).Price.Should().Be(1001);
        request.Events.Events.Should().BeEmpty();
        _rig.Logs().Should().HaveCount(logs);
    }

    /// <summary>R-04-02-3: tra giá chỉ đọc Id, Tên, trạng thái và khách sạn của nhóm nguồn khách — không kéo cột nào khác.</summary>
    [Fact]
    public async Task NhomNguonKhach_ChiDocCotDuocPhep()
    {
        await _rig.CreateActiveAsync("A", Rig.Deluxe, Rig.Walkin, 1);
        var recorder = new TicketPriceForHourCommandRecorder();

        (await _rig.Request(interceptors: recorder).Lookup.LookupAsync(new(1, Rig.Deluxe, Rig.Walkin, 60, Rig.Monday))).Success.Should().BeTrue();

        var queries = recorder.Commands.Where(x => x.Contains("FROM \"PartnerGroup\"")).ToList();
        queries.Should().NotBeEmpty();
        foreach (var column in new[] { "Code", "IsOta", "CreatedDate", "CreatedUser", "UpdatedDate", "UpdatedUser" })
            queries.Should().OnlyContain(x => !x.Contains($"\"{column}\""), "cột {0} không được đọc", column);
    }

    /// <summary>Tra nhiều lời gọi một lượt: mỗi kết quả đúng của lời gọi cùng vị trí và giống hệt tra từng lời; lời gọi sai không làm hỏng lời khác.</summary>
    [Fact]
    public async Task TraMotLuot_DungThuTu_GiongTraTungLoi_LoiSaiKhongAnhHuongLoiKhac()
    {
        await SeedManyAsync();
        var requests = ManyRequests();

        var results = await _rig.Request().Lookup.LookupManyAsync(requests);

        results.Select(x => (x.Reason, x.Price, x.PriceBasis, x.ChargedHours, x.Notice)).Should().Equal([
            (null, 2001m, "Hour", 1, null),
            ("INPUT_INVALID", null, null, null, null),
            (null, 4001m, "Hour", 3, null),
            ("REF_INVALID", null, null, null, null),
            (null, 3002m, "Hour", 1, null),
            ("THIEU_MOC_GIO", null, null, 1, null),
            (null, 500000m, "Day", 10, null),
            (null, 600000m, "Day", 10, null),
            ("THIEU_GIA", null, null, 10, null),
            (null, 4001m, "Hour", 5, "VUOT_MOC_CAO_NHAT"),
            ("INPUT_INVALID", null, null, null, null),
            (null, 2001m, "Hour", 1, null),
        ]);
        for (var i = 0; i < requests.Count; i++)
            results[i].Should().Be(await _rig.Request().Lookup.LookupAsync(requests[i]), "lời gọi {0}", i);
        (await _rig.Request().Lookup.LookupManyAsync([])).Should().BeEmpty();
    }

    /// <summary>Số truy vấn không tăng theo số lời gọi.</summary>
    [Fact]
    public async Task TraMotLuot_SoTruyVanKhongTangTheoSoLoiGoi()
    {
        await SeedManyAsync();
        var requests = ManyRequests();
        async Task<List<string>> QueriesAsync(int times)
        {
            var recorder = new TicketPriceForHourCommandRecorder();
            await _rig.Request(interceptors: recorder).Lookup.LookupManyAsync(Enumerable.Repeat(requests, times).SelectMany(x => x).ToList());
            return recorder.Commands.ToList();
        }

        var once = await QueriesAsync(1);
        once.Should().HaveCount(7, "loại phòng, nhóm, khách sạn, tiêu đề, mốc, tham số, giá ngày — mỗi thứ một lần");
        once.Should().ContainSingle(x => x.Contains("FROM \"TicketPriceForDay\"")).Which.Should().MatchRegex("(?s)WHERE.*\"Date\" (IN|=)", "chỉ đọc giá của các ngày cần, không đọc cả bảng giá ngày");
        (await QueriesAsync(20)).Should().HaveCount(once.Count);
    }

    /// <summary>Hai loại phòng, hai nhóm, chuyển giá ngày từ mốc cao nhất cộng 3 giờ; cặp (Suite, OTA) không có bảng.</summary>
    private async Task SeedManyAsync()
    {
        await _rig.CreateActiveAsync("A", Rig.Deluxe, Rig.Walkin, 2, 4);
        await _rig.CreateActiveAsync("B", Rig.Suite, Rig.Walkin, 3);
        await _rig.CreateActiveAsync("C", Rig.Deluxe, Rig.Ota, 5);
        _rig.SeedSetting(EHourTierMode.SmallestNotBelow, 3);
        _rig.SeedDayPrice(Rig.Deluxe, Rig.Walkin, Rig.Monday, 500000);
        _rig.SeedDayPrice(Rig.Deluxe, Rig.Walkin, Rig.Monday.AddDays(1), 600000);
        _rig.SeedDayPrice(Rig.Suite, Rig.Ota, Rig.Monday, 1);
    }

    /// <summary>Các lời gọi trộn: hợp lệ, sai đầu vào, khác khách sạn, thiếu mốc, chuyển giá ngày (hai ngày, có và thiếu ô giá), vượt mốc, trùng nhau.</summary>
    private static List<HourPriceRequest> ManyRequests()
    {
        var basic = new HourPriceRequest(1, Rig.Deluxe, Rig.Walkin, 60, Rig.Monday);
        return
        [
            basic, basic with { Minutes = null }, basic with { Minutes = 190 }, basic with { RoomTypeId = Rig.OtherHotelRoomType }, basic with { RoomTypeId = Rig.Suite, Date = Rig.Monday.AddDays(1) },
            basic with { RoomTypeId = Rig.Suite, PartnerGroupId = Rig.Ota }, basic with { Minutes = 610 }, basic with { Minutes = 610, Date = Rig.Monday.AddDays(1).AddHours(9) }, basic with { RoomTypeId = Rig.Suite, Minutes = 610 },
            basic with { Minutes = 310 }, basic with { HotelId = 2 }, basic,
        ];
    }

    /// <summary>Tra giá của (Deluxe, Khách lẻ) khách sạn 1.</summary>
    private Task<HourPriceResult> Lookup(int minutes, DateTime? date = null)
        => _rig.Request().Lookup.LookupAsync(new HourPriceRequest(1, Rig.Deluxe, Rig.Walkin, minutes, date ?? Rig.Monday));
}
