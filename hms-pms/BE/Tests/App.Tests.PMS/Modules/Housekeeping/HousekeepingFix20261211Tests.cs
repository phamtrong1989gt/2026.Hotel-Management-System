using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain;
using FluentAssertions;

namespace App.Tests.PMS.Modules.Housekeeping;

/// <summary>
/// HỒI QUY lỗi 9 (dev duyệt 2026-12-11): ngày hệ thống TRỄ đồng hồ ⇒ giờ rời thực (theo ngày hệ thống) sớm hơn lần đánh «Đã dọn» (giờ máy), trả phòng xong vẫn «Đã dọn».
/// Luật: so và đóng dấu trên cùng đồng hồ — giờ máy thật của lúc trả (R-05-03-24 / 26).
/// </summary>
public sealed class HousekeepingFix20261211Tests : IDisposable
{
    private static readonly DateTime ActualBySystemDay = new(2026, 12, 1, 11, 30, 0);
    private static readonly DateTime MarkedClean = new(2026, 12, 11, 9, 0, 0);
    private static readonly DateTime CheckedOutAt = new(2026, 12, 11, 14, 0, 0);
    private readonly HousekeepingRig _rig = new();

    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task Loi9_NgayHeThongTre_DaDonTruocLucTra_TraXongVanVeBan_MocLaGioMayThat()
    {
        var room = _rig.SeedRoom(1, "A", "101");
        _rig.SetHousekeeping(room, 2, null, MarkedClean);
        var req = _rig.Request(HousekeepingRig.Dept1);

        await req.CheckedOut.HandleAsync(new ReservationRoomCheckedOutEvent(1, 900, 901, room, HousekeepingRig.Today, ActualBySystemDay, EHousekeepingStatus.Clean) { CheckedOutAt = CheckedOutAt });

        _rig.Housekeeping(room).Should().StartWith("0||2026-12-11 14:00:00", "Bẩn, mốc = giờ máy thật của lúc trả");
    }

    [Fact]
    public async Task Loi9_HoanTac_SoCungDongHo_TraVeTrangThaiCu_CapNhatSauLucTraThiGiuNguyen()
    {
        var restored = _rig.SeedRoom(1, "A", "101");
        var touched = _rig.SeedSibling(1, restored, "102");
        _rig.SetHousekeeping(restored, 0, null, CheckedOutAt);                     // chính lần trả đặt Bẩn
        _rig.SetHousekeeping(touched, 3, null, CheckedOutAt.AddMinutes(10));       // buồng phòng cập nhật SAU lúc trả
        var req = _rig.Request(HousekeepingRig.Dept1);

        foreach (var room in new[] { restored, touched })
            await req.CheckOutUndone.HandleAsync(new ReservationRoomCheckOutUndoneEvent(1, 900, 901, room, HousekeepingRig.Today, ActualBySystemDay, EHousekeepingStatus.Clean, "bấm nhầm", "u-1")
            {
                CheckedOutAt = CheckedOutAt,
            });

        _rig.Status(restored).Should().Be((int)EHousekeepingStatus.Clean, "trước đây: mốc giờ máy 11/12 > giờ rời theo ngày hệ thống 01/12 ⇒ không trả về");
        _rig.Status(touched).Should().Be(3);
    }
}
