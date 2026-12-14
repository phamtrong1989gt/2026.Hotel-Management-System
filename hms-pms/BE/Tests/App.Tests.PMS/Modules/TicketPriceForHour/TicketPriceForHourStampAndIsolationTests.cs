using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Rig = App.Tests.PMS.Modules.TicketPriceForHour.TicketPriceForHourRig;

namespace App.Tests.PMS.Modules.TicketPriceForHour;

/// <summary>A-142 / A-143: khoá lạc quan và khách sạn của hộp Tham số giá giờ; hàm thuần so bản chụp mốc (dùng chung với phụ phí). Khoá lạc quan của BẢNG giá: <c>TicketPriceForHourTableTests</c>.</summary>
public sealed class TicketPriceForHourStampAndIsolationTests : IDisposable
{
    private readonly Rig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    /// <summary>Tham số giá giờ: GetSetting trả khách sạn + mốc; mốc lệch / hộp mở lúc chưa có dòng mà nay đã có ⇒ ERR-STATE (không ghi đè); khách sạn của hộp khác khách sạn đang làm việc ⇒ từ chối, không ghi.</summary>
    [Fact]
    public async Task ThamSo_MocVaKhachSan()
    {
        var initial = (await _rig.Request().Settings.GetAsync()).Data!;
        (initial.HotelId, initial.CreatedDate, initial.UpdatedDate).Should().Be((1, (DateTime?)null, (DateTime?)null));

        _rig.SeedSetting(EHourTierMode.SmallestNotBelow, 3);
        var read = (await _rig.Request().Settings.GetAsync()).Data!;
        read.HotelId.Should().Be(1);
        var stamp = CatalogEditStamp.Of(read.UpdatedDate, read.CreatedDate!.Value);

        var openedEmpty = await _rig.Request().Settings.SaveAsync(new SaveTicketPriceHourSettingCommand { HourTierMode = EHourTierMode.LargestNotAbove, HotelId = 1 });
        (openedEmpty.Status, openedEmpty.Message, openedEmpty.Field).Should().Be((false, TicketPriceForHourRules.MsgSettingConflict, CatalogEditStamp.Field));
        var stale = await _rig.Request().Settings.SaveAsync(new SaveTicketPriceHourSettingCommand { HourTierMode = EHourTierMode.LargestNotAbove, HotelId = 1, ExpectedUpdatedDate = stamp.AddSeconds(-1) });
        stale.Field.Should().Be(CatalogEditStamp.Field);

        var otherHotel = _rig.Request(Rig.Dept2);
        var wrong = await otherHotel.Settings.SaveAsync(new SaveTicketPriceHourSettingCommand { HourTierMode = EHourTierMode.LargestNotAbove, HotelId = 1, ExpectedUpdatedDate = stamp });
        (wrong.Status, wrong.Message, wrong.Field).Should().Be((false, TicketPriceForHourRules.MsgSettingHotelChanged, nameof(SaveTicketPriceHourSettingCommand.HotelId)));
        _rig.Count("SELECT COUNT(*) FROM \"TicketPriceHourSetting\" WHERE HotelId = 2").Should().Be(0, "không ghi tham số sang khách sạn đang làm việc mới");
        otherHotel.Events.Events.Should().BeEmpty();

        var ok = await _rig.Request().Settings.SaveAsync(new SaveTicketPriceHourSettingCommand { HourTierMode = EHourTierMode.LargestNotAbove, HourToDayAfterHours = 3, HotelId = 1, ExpectedUpdatedDate = stamp });
        ok.Status.Should().BeTrue(ok.Message);
        _rig.SettingStamp()!.Value.Should().BeAfter(stamp);
        _rig.Rows("SELECT HourTierMode FROM \"TicketPriceHourSetting\" WHERE HotelId = 1").Should().Equal("1");
    }

    /// <summary>A-143: HotelId BẮT BUỘC. Hộp mở ở khách sạn 1 lúc CHƯA có dòng (mốc trống) rồi người dùng đổi sang khách sạn 2 (cũng chưa có dòng):
    /// thiếu HotelId ⇒ từ chối (bộ kiểm lệnh + dịch vụ); HotelId = 1 ≠ khách sạn đang làm việc ⇒ từ chối; cả hai KHÔNG chèn dòng nào ở khách sạn 2.</summary>
    [Fact]
    public async Task ThamSo_HotelIdBatBuoc_KhongChenNhamKhachSan2()
    {
        var missing = new SaveTicketPriceHourSettingCommand { HourTierMode = EHourTierMode.LargestNotAbove, HourToDayAfterHours = 2 };
        var results = new List<System.ComponentModel.DataAnnotations.ValidationResult>();
        System.ComponentModel.DataAnnotations.Validator.TryValidateObject(missing, new(missing), results, validateAllProperties: true);
        results.Select(x => (x.ErrorMessage, x.MemberNames.Single())).Should().Equal((TicketPriceForHourRules.MsgSettingHotelMissing, nameof(SaveTicketPriceHourSettingCommand.HotelId)));

        var noHotel = _rig.Request(Rig.Dept2);
        var rejected = await noHotel.Settings.SaveAsync(missing);
        (rejected.Status, rejected.Message, rejected.Field).Should().Be((false, TicketPriceForHourRules.MsgSettingHotelMissing, nameof(SaveTicketPriceHourSettingCommand.HotelId)));
        noHotel.Events.Events.Should().BeEmpty();

        var otherHotel = _rig.Request(Rig.Dept2);
        var wrong = await otherHotel.Settings.SaveAsync(new SaveTicketPriceHourSettingCommand { HourTierMode = EHourTierMode.LargestNotAbove, HourToDayAfterHours = 2, HotelId = 1 });
        (wrong.Status, wrong.Message, wrong.Field).Should().Be((false, TicketPriceForHourRules.MsgSettingHotelChanged, nameof(SaveTicketPriceHourSettingCommand.HotelId)));
        otherHotel.Events.Events.Should().BeEmpty();

        _rig.Count("SELECT COUNT(*) FROM \"TicketPriceHourSetting\"").Should().Be(0, "không có dòng nào ở khách sạn 2 (cũng không ở khách sạn 1)");
        _rig.Logs().Should().BeEmpty();
    }

    /// <summary>Hàm thuần SameTier: khớp đủ tám cột; lệch một cột / thiếu bản chụp ⇒ false.</summary>
    [Fact]
    public void SameTier_HamThuan()
    {
        var snapshot = new TicketPriceItemExpected { Hour = 2, PriceMonday = 1, PriceTuesday = 2, PriceWednesday = 3, PriceThursday = 4, PriceFriday = 5, PriceSaturday = 6, PriceSunday = 7 };
        RatePriceRules.SameTier(snapshot, 2, 1, 2, 3, 4, 5, 6, 7).Should().BeTrue();
        RatePriceRules.SameTier(snapshot, 3, 1, 2, 3, 4, 5, 6, 7).Should().BeFalse("giờ lệch");
        RatePriceRules.SameTier(snapshot, 2, 1, 2, 3, 4, 5, 6, 8).Should().BeFalse("giá Chủ nhật lệch");
        RatePriceRules.SameTier(snapshot, 2, 1.00m, 2, 3, 4, 5, 6, 7).Should().BeTrue("decimal so theo giá trị, không theo số chữ số lẻ");
        RatePriceRules.SameTier(null, 2, 1, 2, 3, 4, 5, 6, 7).Should().BeFalse();
        RatePriceRules.SameTier(new TicketPriceItemExpected { Hour = 2 }, 2, 1, 2, 3, 4, 5, 6, 7).Should().BeFalse("thiếu giá");
    }
}
