using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Rig = App.Tests.PMS.Modules.TicketPriceForHour.TicketPriceForHourRig;

namespace App.Tests.PMS.Modules.TicketPriceForHour;

/// <summary>Tham số giá giờ: đọc mặc định, tạo / cập nhật một dòng, miền giá trị, cảnh báo mềm, khoá khách sạn (R-04-02-30…33, 41, 42, 44).</summary>
public sealed class TicketPriceHourSettingTests : IDisposable
{
    private const string Columns = "SELECT HotelId, HourTierMode, IFNULL(HourToDayAfterHours, ''), CreatedUser, IFNULL(UpdatedUser, '') FROM \"TicketPriceHourSetting\" ORDER BY HotelId";

    private readonly Rig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    /// <summary>R-04-02-30: chưa có dòng ⇒ mặc định; lưu lần đầu tạo dòng (kể cả bằng mặc định), nhật ký, EV-22 để trống loại phòng và nhóm.</summary>
    [Fact]
    public async Task ChuaCoDong_MacDinh_LuuLanDauTaoDong()
    {
        var initial = (await _rig.Request().Settings.GetAsync()).Data!;
        (initial.HourTierMode, initial.HourToDayAfterHours, initial.IsDefault).Should().Be((EHourTierMode.SmallestNotBelow, null, true));

        var request = _rig.Request();
        var response = await request.Settings.SaveAsync(Command(EHourTierMode.SmallestNotBelow, null));

        response.Status.Should().BeTrue(response.Message + request.Errors);
        _rig.Rows(Columns).Should().Equal($"1|0||{Rig.ActorId}|");
        _rig.Logs().Should().Equal("TicketPriceForHour|0|Cách chọn mốc: (trống) → 'Mốc nhỏ nhất không nhỏ hơn số giờ tính'");
        var raised = request.Events.Events.Should().ContainSingle().Subject;
        (raised.HotelId, raised.PriceSet, raised.PartnerGroupId, raised.FromDate, raised.ToDate).Should().Be((1, "Hour", null, null, null));
        raised.RoomTypeIds.Should().BeEmpty();
        response.Data!.IsDefault.Should().BeFalse();
    }

    /// <summary>R-04-02-30/42/44: đã có dòng thì cập nhật cùng dòng, ghi trường đổi; không đổi ⇒ không ghi, không nhật ký, không EV-22.</summary>
    [Fact]
    public async Task DaCoDong_CapNhat_KhongDoiThiKhongGhi()
    {
        _rig.SeedSetting(EHourTierMode.SmallestNotBelow);
        var request = _rig.Request();

        (await request.Settings.SaveAsync(Command(EHourTierMode.LargestNotAbove, 3))).Status.Should().BeTrue(request.Errors);

        _rig.Rows(Columns).Should().Equal($"1|1|3|0|{Rig.ActorId}");
        _rig.Logs().Should().Equal(
            "TicketPriceForHour|0|Cách chọn mốc: 'Mốc nhỏ nhất không nhỏ hơn số giờ tính' → 'Mốc lớn nhất không vượt quá số giờ tính'",
            "TicketPriceForHour|0|Số giờ chuyển giá ngày: (trống) → 3");
        request.Events.Events.Should().ContainSingle();

        var same = _rig.Request();
        (await same.Settings.SaveAsync(Command(EHourTierMode.LargestNotAbove, 3))).Status.Should().BeTrue();
        same.Events.Events.Should().BeEmpty();
        _rig.Logs().Should().HaveCount(2);

        (await _rig.Request().Settings.SaveAsync(Command(EHourTierMode.LargestNotAbove, null))).Status.Should().BeTrue();
        _rig.Logs().Last().Should().Be("TicketPriceForHour|0|Số giờ chuyển giá ngày: 3 → (trống)");
        (await _rig.Request().Settings.GetAsync()).Data!.HourToDayAfterHours.Should().BeNull();
    }

    /// <summary>R-04-02-31: cách chọn ngoài 0 / 1 và số giờ ngoài 1..24 bị từ chối đúng ô, không ghi (bộ kiểm lệnh và dịch vụ).</summary>
    [Theory]
    [InlineData(null, 3, "Cách chọn mốc không hợp lệ", "HourTierMode")]
    [InlineData(2, 3, "Cách chọn mốc không hợp lệ", "HourTierMode")]
    [InlineData(0, 0, "Số giờ chuyển giá ngày phải là số nguyên từ 1 đến 24", "HourToDayAfterHours")]
    [InlineData(0, 25, "Số giờ chuyển giá ngày phải là số nguyên từ 1 đến 24", "HourToDayAfterHours")]
    public async Task GiaTriSai_KhongGhi(int? mode, int? afterHours, string message, string field)
    {
        var command = new SaveTicketPriceHourSettingCommand { HourTierMode = mode is { } value ? (EHourTierMode)value : null, HourToDayAfterHours = afterHours, HotelId = 1 };

        var results = new List<System.ComponentModel.DataAnnotations.ValidationResult>();
        System.ComponentModel.DataAnnotations.Validator.TryValidateObject(command, new(command), results, validateAllProperties: true);
        results.Select(x => (x.ErrorMessage, x.MemberNames.Single())).Should().Equal((message, field));

        var request = _rig.Request();
        var response = await request.Settings.SaveAsync(command);
        (response.Status, response.Message).Should().Be((false, message));
        _rig.Count("SELECT COUNT(*) FROM \"TicketPriceHourSetting\"").Should().Be(0);
        request.Events.Events.Should().BeEmpty();
    }

    /// <summary>Biên hợp lệ 1 và 24 (R-04-02-30).</summary>
    [Theory]
    [InlineData(1)]
    [InlineData(24)]
    public async Task BienHopLe(int afterHours)
        => (await _rig.Request().Settings.SaveAsync(Command(EHourTierMode.SmallestNotBelow, afterHours))).Data!.HourToDayAfterHours.Should().Be(afterHours);

    /// <summary>R-04-02-1/30: mỗi khách sạn một dòng riêng; khách sạn B không đọc / ghi đè dòng của A.</summary>
    [Fact]
    public async Task MoiKhachSanMotDong_KhongChamKhachSanKhac()
    {
        _rig.SeedSetting(EHourTierMode.LargestNotAbove, 5);

        (await _rig.Request(Rig.Dept2).Settings.GetAsync()).Data!.IsDefault.Should().BeTrue();
        (await _rig.Request(Rig.Dept2).Settings.SaveAsync(Command(EHourTierMode.SmallestNotBelow, 2, hotelId: 2))).Status.Should().BeTrue();

        _rig.Rows(Columns).Should().Equal("1|1|5|0|", $"2|0|2|{Rig.ActorId}|");
    }

    /// <summary>R-04-02-33 (a): đếm cặp đang bật chưa có ô giá ngày nào, đúng câu; cặp có giá ngày, tiêu đề tắt, khách sạn khác không tính; N trống ⇒ không cảnh báo.</summary>
    [Fact]
    public async Task CanhBao_CapChuaCoGiaNgay()
    {
        await _rig.CreateActiveAsync("A", Rig.Deluxe, Rig.Walkin, 1);
        await _rig.CreateActiveAsync("B", Rig.Suite, Rig.Walkin, 1);
        await _rig.CreateActiveAsync("C", Rig.Suite, Rig.Ota, 1);
        await _rig.CreateHeaderAsync("Tat", Rig.Deluxe, Rig.Ota);
        _rig.SeedDayPrice(Rig.Suite, Rig.Walkin, Rig.Monday, 100);
        _rig.SeedDayPrice(Rig.Deluxe, Rig.Walkin, Rig.Monday, 100, hotelId: 2);

        var warnings = (await _rig.Request().Settings.SaveAsync(Command(EHourTierMode.SmallestNotBelow, 3))).Data!.Warnings!;

        warnings.MissingDayPricePairCount.Should().Be(2);
        warnings.MissingDayPriceMessage.Should().Be("Có 2 cặp đang bật giá giờ nhưng chưa có giá ngày: khách ở lâu đến mức vượt mốc cao nhất của cặp đủ 3 giờ sẽ bị báo thiếu giá ngày");
        warnings.MissingDayPricePairs.Select(x => (x.RoomTypeName, x.PartnerGroupName)).Should().Equal(("Deluxe", "Khach le"), ("Suite", "Kenh OTA"));
        warnings.HasWarnings.Should().BeTrue();

        var none = (await _rig.Request().Settings.SaveAsync(Command(EHourTierMode.SmallestNotBelow, null))).Data!.Warnings!;
        (none.HasWarnings, none.MissingDayPricePairCount, none.MissingDayPriceMessage).Should().Be((false, 0, null));
    }

    /// <summary>R-04-02-33 (a): liệt kê tối đa 10 cặp nhưng đếm đủ.</summary>
    [Fact]
    public async Task CanhBao_LietKeToiDa10Cap()
    {
        for (var i = 0; i < 11; i++)
        {
            _rig.SeedRoomType(110 + i, 1, $"R{i:00}", $"Phong {i:00}");
            await _rig.CreateActiveAsync($"H{i:00}", 110 + i, Rig.Walkin, 1);
        }

        var warnings = (await _rig.Request().Settings.SaveAsync(Command(EHourTierMode.SmallestNotBelow, 1))).Data!.Warnings!;

        warnings.MissingDayPricePairCount.Should().Be(11);
        warnings.MissingDayPricePairs.Should().HaveCount(10);
        warnings.MissingDayPricePairs.Select(x => x.RoomTypeName).Should().Equal(Enumerable.Range(0, 10).Select(i => $"Phong {i:00}"));
    }

    /// <summary>R-04-02-33 (b): chỉ cách chọn 1 — nêu tiêu đề giá giờ bật có mốc nhỏ nhất &gt; 1 và tiêu đề phụ phí bật có MỘT loại mốc mà mốc nhỏ nhất &gt; 1.</summary>
    [Fact]
    public async Task CanhBao_MocNhoNhatLonHon1_ChiCheDo1()
    {
        await _rig.CreateActiveAsync("Gio tu 2", Rig.Deluxe, Rig.Walkin, 2, 4);
        await _rig.CreateActiveAsync("Gio tu 1", Rig.Suite, Rig.Walkin, 1, 4);
        var empty = await _rig.CreateActiveAsync("Gio het moc", Rig.Suite, Rig.Ota, 6);
        _rig.Execute($"DELETE FROM \"TicketPriceForHourItem\" WHERE TicketPriceForHourId = {empty}");
        var off = await _rig.CreateHeaderAsync("Gio tat", Rig.Deluxe, Rig.Ota);
        await _rig.CreateItemAsync(off, 5);
        SeedSurcharge(900, "Phu phi mot loai tu 2", 1, Rig.Deluxe, Rig.Walkin, active: 1, (0, 0), (1, 2));
        SeedSurcharge(901, "Phu phi du", 1, Rig.Suite, Rig.Walkin, active: 1, (0, 1), (1, 1), (1, 3));
        SeedSurcharge(902, "Phu phi tat", 1, Rig.Suite, Rig.Ota, active: 0, (0, 4));
        SeedSurcharge(903, "Phu phi khach san B", 2, Rig.OtherHotelRoomType, Rig.OtherHotelGroup, active: 1, (0, 4));

        var warnings = (await _rig.Request().Settings.SaveAsync(Command(EHourTierMode.LargestNotAbove, null))).Data!.Warnings!;

        warnings.HourHeaderNames.Should().Equal("Gio tu 2");
        warnings.EalHeaderNames.Should().Equal("Phu phi mot loai tu 2");

        var other = (await _rig.Request().Settings.SaveAsync(Command(EHourTierMode.SmallestNotBelow, null))).Data!.Warnings!;
        other.HasWarnings.Should().BeFalse();
    }

    /// <summary>Hai người cùng tạo dòng đầu tiên ⇒ chỉ mục duy nhất theo khách sạn chặn, câu «hãy tải lại», rollback.</summary>
    [Fact]
    public async Task TaoDongThoi_ChiMucDuyNhat_BaoTaiLai()
    {
        var interceptor = new TicketPriceForHourRaceInterceptor
        {
            When = tracker => tracker.Entries<TicketPriceHourSetting>().Any(e => e.State == EntityState.Added),
            Competitor = "INSERT INTO \"TicketPriceHourSetting\" (HotelId, HourTierMode, CreatedDate, CreatedUser) VALUES (1, 0, '2026-01-01 00:00:00', 0)",
        };
        var request = _rig.Request(interceptors: interceptor);

        var response = await request.Settings.SaveAsync(Command(EHourTierMode.LargestNotAbove, 2));

        interceptor.Fired.Should().BeTrue();
        (response.Status, response.Message).Should().Be((false, "Tham số giá giờ vừa được người khác lưu, hãy tải lại và thử lại"), request.Errors);
        _rig.Logs().Should().BeEmpty();
        request.Events.Events.Should().BeEmpty();
    }

    /// <summary>R-04-02-41: bên nhận từ chối ⇒ rollback dòng và nhật ký.</summary>
    [Fact]
    public async Task PhatSuKienLoi_Rollback()
    {
        var request = _rig.Request();
        request.Events.Fail = true;

        (await request.Settings.SaveAsync(Command(EHourTierMode.LargestNotAbove, 2))).Status.Should().BeFalse();

        _rig.Count("SELECT COUNT(*) FROM \"TicketPriceHourSetting\"").Should().Be(0);
        _rig.Logs().Should().BeEmpty();
    }

    /// <summary>Lệnh lưu tham số.</summary>
    private SaveTicketPriceHourSettingCommand Command(EHourTierMode mode, int? afterHours, int hotelId = 1) => new() { HourTierMode = mode, HourToDayAfterHours = afterHours, HotelId = hotelId, ExpectedUpdatedDate = _rig.SettingStamp(hotelId) };   // mốc + khách sạn lúc «mở hộp» (A-142, A-143)

    /// <summary>Nạp một tiêu đề phụ phí kèm các mốc (loại, giờ).</summary>
    private void SeedSurcharge(int id, string name, int hotelId, int roomTypeId, int partnerGroupId, int active, params (int Type, int Hour)[] items)
    {
        _rig.Execute($"INSERT INTO \"TicketPriceEALCheckIn\" (Id, HotelId, PartnerGroupId, RoomTypeId, Name, IsActive, CreatedDate, CreatedUser) VALUES ({id}, {hotelId}, {partnerGroupId}, {roomTypeId}, '{name}', {active}, '2026-01-01 00:00:00', 0)");
        foreach (var (type, hour) in items)
            _rig.Execute($"INSERT INTO \"TicketPriceEALCheckInItem\" (TicketPriceEALCheckInId, Type, Hour, PriceMonday, PriceTuesday, PriceWednesday, PriceThursday, PriceFriday, PriceSaturday, PriceSunday, IsNET) VALUES ({id}, {type}, {hour}, 1, 1, 1, 1, 1, 1, 1, 1)");
    }
}
