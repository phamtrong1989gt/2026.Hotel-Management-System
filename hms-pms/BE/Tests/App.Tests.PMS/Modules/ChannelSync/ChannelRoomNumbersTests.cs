using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using App.Tests.PMS.Modules.ChannelOrder;
using App.Tests.PMS.Modules.EInvoiceProvider;
using FluentAssertions;

namespace App.Tests.PMS.Modules.ChannelSync;

/// <summary>Công thức số đẩy (R-16-04-1, -2) và khung «vì sao còn N phòng» (R-16-05-10).</summary>
[Collection(EInvoiceRig.EncryptionCollection)]
public sealed class ChannelRoomNumbersTests
{
    /// <summary>Sáu phòng loại DLX; đêm ngày hệ thống: một khoá, một đơn đặt, một đơn kênh chờ, giữ lại một.</summary>
    private static async Task<ChannelSyncRig> FiveParts()
    {
        var rig = new ChannelSyncRig(defaults: false);
        var third = rig.AddRoom(rig.Type, "103");
        foreach (var code in new[] { "104", "105", "106" })
            rig.AddRoom(rig.Type, code);
        rig.Block(third, 0, 3);
        rig.Base.Rig.SeedBooking("BK-1", roomId: rig.Base.Rig.Room101);
        await rig.Base.Pull(ChannelOrderRig.Booking("HL-CHO", arrivalOffset: 0, nights: 1, guest: "Chờ"));
        rig.Sql("UPDATE \"ChannelRoomMap\" SET ReserveRooms = 1");
        rig.Base.Order("HL-CHO").Status.Should().Be(EChannelOrderStatus.NeedAction, "thiếu mặc định nên đơn còn chờ");
        return rig;
    }

    [Fact]
    public async Task SoDay_QuyTruKhoa_GiuCho_DonKenhCho_GiuLai()
    {
        using var rig = await FiveParts();

        var set = (await rig.Side().Numbers.GetAsync(ChannelSyncRig.Day(0), ChannelSyncRig.Day(5)))!;

        var tonight = set.Numbers.Single(x => x.Night == ChannelSyncRig.Day(0));
        (tonight.Total, tonight.Blocked, tonight.Held, tonight.ChannelHold, tonight.Reserve, tonight.Free, tonight.Value).Should().Be((6, 1, 1, 1, 1, 3, 2));
        var later = set.Numbers.Single(x => x.Night == ChannelSyncRig.Day(5));
        later.Value.Should().Be(5, "hết khoá, hết đơn: 6 − giữ lại 1");
    }

    [Fact]
    public async Task SoDay_KhongAm_KhiBanVuot()
    {
        using var rig = new ChannelSyncRig();
        foreach (var reference in new[] { "A", "B", "C" })
            rig.Base.Rig.SeedBooking(reference);

        var number = (await rig.Side().Numbers.GetAsync(ChannelSyncRig.Today, ChannelSyncRig.Today))!.Numbers.Single();

        (number.Free, number.Value).Should().Be((-1, 0));
    }

    [Fact]
    public async Task LoaiDaGhepMaNgungDung_Day0_LoaiChuaGhepNeuTen()
    {
        using var rig = new ChannelSyncRig();
        var stopped = rig.AddType("OLD", 3, active: false);
        rig.AddType("NEW", 1, mapped: false);

        var set = (await rig.Side().Numbers.GetAsync(ChannelSyncRig.Today, ChannelSyncRig.Today))!;

        var number = set.Numbers.Single(x => x.RoomTypeId == stopped);
        (number.Total, number.Free, number.Value).Should().Be((3, 3, 0));
        set.Unmapped.Should().Equal("NEW");
    }

    [Fact]
    public async Task KhungGiuCho_TongDongBangQuyTruConTrong_MoiDem()
    {
        using var rig = await FiveParts();
        var other = rig.AddType("SUP", 3);
        var suite = rig.AddRoom(other, "S9");
        // Hai khoá chồng một phòng (chỉ trừ một lần), đơn chưa xếp phòng, đơn xếp phòng loại KHÁC, thuê giờ (không tính), khách ở quá hạn.
        rig.Block(suite, 0, 4);
        rig.Block(suite, 1, 6, "Sơn lại", type: 1);
        rig.Base.Rig.SeedBooking("BK-2", checkIn: ChannelSyncRig.Day(1).AddHours(14), days: 3);
        var booking = rig.Base.Rig.SeedBooking("BK-3", roomId: suite, days: 1);
        booking.Room.Should().BePositive();
        rig.Base.Rig.SeedRoom(booking.Reservation, status: 1, rental: 1);
        rig.Base.Rig.SeedRoom(booking.Reservation, status: 3, roomId: rig.Base.Rig.Room102, checkIn: ChannelSyncRig.Day(-3).AddHours(14), days: 2);
        await rig.Base.Pull(ChannelOrderRig.Booking("HL-HAI", arrivalOffset: 2, nights: 2, quantity: 2));
        var numbers = rig.Side().Numbers;

        for (var offset = 0; offset <= 6; offset++)
        {
            var set = (await numbers.GetAsync(ChannelSyncRig.Day(offset), ChannelSyncRig.Day(offset)))!;
            foreach (var number in set.Numbers)
            {
                var holds = (await rig.Side().Numbers.GetHoldsAsync(number.RoomTypeId, number.Night))!;
                holds.Lines.Count.Should().Be(number.Total - number.Free, $"loại {number.RoomTypeId} đêm +{offset}");
                holds.Lines.Count(x => x.Kind == ChannelHoldKind.Blocked).Should().Be(number.Blocked);
                holds.Lines.Count(x => x.Kind == ChannelHoldKind.ChannelOrder).Should().Be(number.ChannelHold);
                holds.Lines.Count(x => x.Kind is ChannelHoldKind.Booked or ChannelHoldKind.InHouse).Should().Be(number.Held);
            }
        }

        var overdue = (await numbers.GetHoldsAsync(rig.Type, ChannelSyncRig.Today))!;
        overdue.Lines.Should().Contain(x => x.Kind == ChannelHoldKind.InHouse, "khách ở quá hạn vẫn giữ đêm ngày hệ thống");
    }

    [Fact]
    public async Task Holds_TenKhachChiChoNguoiXemDuocDatPhong_LyDoKhoaLuonHien()
    {
        using var rig = await FiveParts();
        var command = new ChannelSyncHoldsCommand { RoomTypeId = rig.Type, Date = ChannelSyncRig.Today };

        var hidden = (await rig.Side().Service.Holds(command)).Data!;
        rig.Base.Rig.Base.Users.Actions.Add("Reservation/Index");
        var shown = (await rig.Side().Service.Holds(command)).Data!;

        (hidden.Total - hidden.Free).Should().Be(hidden.Rows.Count).And.Be(3);
        hidden.Rows.Where(x => x.Status != 99).Should().OnlyContain(x => x.Guest == null);
        hidden.Rows.Single(x => x.Status == 99).Guest.Should().Be("Sửa điều hoà");
        shown.Rows.Should().Contain(x => x.Code == "BK-1" && x.Guest == "Khách" && x.Room == "101" && x.Status == 1);
        shown.Rows.Should().Contain(x => x.ChannelOrder && x.Code == "HL-CHO" && x.Guest != null && x.Guest.Contains("Chờ"));
    }
}
