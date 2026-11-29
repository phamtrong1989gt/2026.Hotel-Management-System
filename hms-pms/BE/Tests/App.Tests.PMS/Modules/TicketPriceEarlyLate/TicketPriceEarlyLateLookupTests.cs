using App.Modules.PMS.Application;
using App.Modules.PMS.Domain;
using Rig = App.Tests.PMS.Modules.TicketPriceEarlyLate.TicketPriceEarlyLateRig;

namespace App.Tests.PMS.Modules.TicketPriceEarlyLate;

/// <summary>Tra phụ phí nội bộ (R-04-03-13, 32…38): số giờ tính, hai chế độ chọn mốc, vượt mốc, thiếu mốc, giá theo thứ, đầu vào sai, khách sạn khác.</summary>
public sealed class TicketPriceEarlyLateLookupTests : IDisposable
{
    /// <summary>Thứ hai 2026-11-23.</summary>
    private static readonly DateTime Monday = new(2026, 11, 23, 9, 30, 0);

    private readonly Rig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    /// <summary>Chế độ 0 (mặc định, chưa có tham số): mốc nhỏ nhất không nhỏ hơn số giờ tính; số giờ tính = ceil((phút − ân hạn) / 60); chỉ xét mốc cùng loại; IsNET của mốc; vượt mốc cao nhất ⇒ mốc cao nhất + ghi chú.</summary>
    /// <param name="minutes">Số phút lệch.</param>
    /// <param name="charged">Số giờ tính mong đợi.</param>
    /// <param name="itemHour">Mốc được chọn.</param>
    /// <param name="notice">Ghi chú.</param>
    [Theory]
    [InlineData(11, 1, 2, null)]
    [InlineData(70, 1, 2, null)]
    [InlineData(130, 2, 2, null)]
    [InlineData(131, 3, 5, null)]
    [InlineData(310, 5, 5, null)]
    [InlineData(311, 6, 5, "VUOT_MOC_CAO_NHAT")]
    public async Task CheDo0(int minutes, int charged, int itemHour, string? notice)
    {
        await SeedActiveAsync();

        var result = await LookupAsync(minutes);

        (result.Success, result.ChargedHours, result.ItemHour, result.Notice, result.PriceBasis, result.IsNET).Should().Be((true, charged, itemHour, notice, "EAL", true));
        result.Price.Should().Be(itemHour * 1000 + 1, "giá Thứ hai của mốc được chọn");
    }

    /// <summary>Chế độ 1: mốc lớn nhất không vượt quá số giờ tính; số giờ tính nhỏ hơn mốc nhỏ nhất ⇒ THIEU_MOC_GIO kèm số giờ và loại; vượt mốc cao nhất vẫn trả mốc cao nhất.</summary>
    [Fact]
    public async Task CheDo1_VaThieuMocDuoiMocNhoNhat()
    {
        await SeedActiveAsync();
        _rig.SetHourTierMode(EHourTierMode.LargestNotAbove);

        var below = await LookupAsync(70);   // 1 giờ, mốc nhỏ nhất 2
        (below.Reason, below.Price, below.ChargedHours, below.Type).Should().Be(("THIEU_MOC_GIO", null, 1, ETicketPriceEALCheckInItemType.CheckInSom));
        below.Message.Should().Contain("CheckIn sớm").And.Contain("1");

        var middle = await LookupAsync(250);   // 4 giờ → mốc 2
        (middle.ChargedHours, middle.ItemHour, middle.Notice).Should().Be((4, 2, null));
        var exact = await LookupAsync(310);   // 5 giờ → mốc 5
        exact.ItemHour.Should().Be(5);
        var above = await LookupAsync(2000);
        (above.ItemHour, above.Notice).Should().Be((5, "VUOT_MOC_CAO_NHAT"));
    }

    /// <summary>Loại không có mốc, tiêu đề tắt, hoặc cặp không có tiêu đề ⇒ THIEU_MOC_GIO — không thay bằng giá của cặp khác (R-04-03-4/13/36).</summary>
    [Fact]
    public async Task ThieuMoc_LoaiKhongCoMoc_TieuDeTat_CapKhac()
    {
        var header = await SeedActiveAsync();

        (await LookupAsync(70, ealType: 1)).Reason.Should().Be("THIEU_MOC_GIO");
        (await LookupAsync(70, roomTypeId: Rig.Suite)).Reason.Should().Be("THIEU_MOC_GIO");
        (await LookupAsync(70, partnerGroupId: Rig.Ota)).Reason.Should().Be("THIEU_MOC_GIO");
        _rig.Execute($"UPDATE \"TicketPriceEALCheckIn\" SET IsActive = 0 WHERE Id = {header}");
        (await LookupAsync(70)).Reason.Should().Be("THIEU_MOC_GIO");
    }

    /// <summary>Giá theo thứ trong tuần của ngày truyền vào (R-04-03-37), đủ bảy thứ; giá 0 là giá hợp lệ.</summary>
    [Fact]
    public async Task GiaTheoThu_VaGiaKhong()
    {
        await SeedActiveAsync();

        var prices = new List<decimal?>();
        for (var day = 0; day < 7; day++)
            prices.Add((await LookupAsync(70, date: Monday.AddDays(day))).Price);
        prices.Should().Equal(2001, 2002, 2003, 2004, 2005, 2006, 2007);

        _rig.Execute("UPDATE \"TicketPriceEALCheckInItem\" SET PriceMonday = 0");
        var free = await LookupAsync(70);
        (free.Success, free.Price).Should().Be((true, 0m));
    }

    /// <summary>R-04-03-33/38: số phút tính ≤ 0, thiếu đầu vào, EalType ngoài 0 / 1, RatePlanId có giá trị ⇒ INPUT_INVALID; loại phòng / nhóm / HotelId không thuộc khách sạn ⇒ REF_INVALID; không trả giá.</summary>
    [Fact]
    public async Task DauVaoSai_VaKhachSanKhac()
    {
        await SeedActiveAsync();
        var valid = new EarlyLatePriceRequest(1, Rig.Deluxe, Rig.Walkin, 0, 70, Monday);
        var invalid = new[]
        {
            valid with { Minutes = Rig.MinutesBlock }, valid with { Minutes = 0 }, valid with { Minutes = -5 }, valid with { Minutes = null },
            valid with { EalType = null }, valid with { EalType = 2 }, valid with { EalType = -1 }, valid with { RatePlanId = 3 },
            valid with { RoomTypeId = null }, valid with { PartnerGroupId = null }, valid with { Date = null },
        };
        foreach (var request in invalid)
        {
            var result = await _rig.Request().Lookup.LookupAsync(request);
            (result.Reason, result.Price).Should().Be(("INPUT_INVALID", null), request.ToString());
        }

        var foreign = new[] { valid with { RoomTypeId = Rig.OtherHotelRoomType }, valid with { PartnerGroupId = Rig.OtherHotelGroup }, valid with { HotelId = 2 }, valid with { RoomTypeId = 999 } };
        foreach (var request in foreign)
            (await _rig.Request().Lookup.LookupAsync(request)).Reason.Should().Be("REF_INVALID", request.ToString());

        (await _rig.Request(Rig.Dept2).Lookup.LookupAsync(valid)).Reason.Should().Be("REF_INVALID", "ngữ cảnh khách sạn 2 không tra được giá của khách sạn 1");
        (await _rig.Request().Lookup.LookupAsync(valid)).Success.Should().BeTrue();
        _rig.Count("SELECT COUNT(*) FROM \"TicketPriceEALCheckInItem\"").Should().Be(2, "tra giá không ghi gì");
    }

    /// <summary>Một lần tra: gọi dịch vụ của khách sạn 1.</summary>
    private Task<EarlyLatePriceResult> LookupAsync(int minutes, int ealType = 0, int roomTypeId = Rig.Deluxe, int partnerGroupId = Rig.Walkin, DateTime? date = null)
        => _rig.Request().Lookup.LookupAsync(new EarlyLatePriceRequest(1, roomTypeId, partnerGroupId, ealType, minutes, date ?? Monday));

    /// <summary>Tiêu đề đang bật có hai mốc đến sớm 2 giờ (giá gốc 2000) và 5 giờ (giá gốc 5000).</summary>
    private async Task<int> SeedActiveAsync()
    {
        var header = await _rig.CreateHeaderAsync("A");
        await _rig.CreateItemAsync(header, 2, price: 2000);
        await _rig.CreateItemAsync(header, 5, price: 5000);
        await _rig.ActivateAsync(header, "A");
        return header;
    }
}
