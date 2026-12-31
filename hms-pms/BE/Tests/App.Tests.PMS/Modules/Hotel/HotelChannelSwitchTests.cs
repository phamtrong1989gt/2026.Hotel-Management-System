using App.Modules.PMS.Application;
using FluentAssertions;

namespace App.Tests.PMS.Modules.Hotel;

/// <summary>Cổng công tắc kênh bán cho màn Cấu hình Hotel Link: cùng luật với <c>Hotel/ChannelSync</c>, nhật ký dưới đối tượng khách sạn.</summary>
public sealed class HotelChannelSwitchTests
{
    [Fact]
    public async Task Bat_RoiTat_GhiCotVaNhatKyDuoiKhachSan()
    {
        using var rig = new HotelServiceRig();
        var id = await rig.CreateAsync();

        var on = await ((IHotelChannelSwitch)rig.Service).SetAsync(id, true, "Bật ở màn Cấu hình Hotel Link");

        on.Status.Should().BeTrue(on.Message);
        on.Data!.ChannelSyncEnabled.Should().BeTrue();
        rig.Rows("SELECT \"Object\" FROM \"Log\" WHERE Action LIKE 'Kết nối kênh bán:%Lý do: Bật ở màn Cấu hình Hotel Link'").Should().Equal("Hotel");

        var off = await ((IHotelChannelSwitch)rig.Service).SetAsync(id, false, "Tắt ở màn Cấu hình Hotel Link");
        off.Data!.ChannelSyncEnabled.Should().BeFalse();
    }

    [Fact]
    public async Task ChuaNoiDuocKenh_KhongChoBat()
    {
        using var rig = new HotelServiceRig(channelAvailable: false);
        var id = await rig.CreateAsync();

        var result = await ((IHotelChannelSwitch)rig.Service).SetAsync(id, true, "Bật");

        result.Status.Should().BeFalse();
        result.Message.Should().Be(HotelRules.ChannelSyncUnavailableMessage);
        rig.Rows("SELECT Action FROM \"Log\" WHERE Action LIKE 'Kết nối kênh bán:%'").Should().BeEmpty();
    }
}
