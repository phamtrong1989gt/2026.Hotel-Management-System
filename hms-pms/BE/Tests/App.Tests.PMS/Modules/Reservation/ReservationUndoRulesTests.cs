using App.Modules.PMS.Application;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.Reservation;

/// <summary>Luật THUẦN của hoàn tác (ĐỢT 3, A-127): loại theo trạng thái, cùng ngày hệ thống, CF-48 (biên đúng hạn), khôi phục <c>StatusDateSystem</c> của hoàn tác Check-in (R-06-10-12), câu phí huỷ.</summary>
public sealed class ReservationUndoRulesTests
{
    [Theory]
    [InlineData(EReservationRoomStatus.Checkin, "UndoCheckIn")]
    [InlineData(EReservationRoomStatus.Checkout, "UndoCheckOut")]
    [InlineData(EReservationRoomStatus.Cancel, "UndoCancel")]
    [InlineData(EReservationRoomStatus.NoShow, "UndoCancel")]
    [InlineData(EReservationRoomStatus.Booked, null)]
    public void KindOf_TheoTrangThai(EReservationRoomStatus status, string? kind) => ReservationUndoRules.KindOf(status).Should().Be(kind);

    [Fact]
    public void SameSystemDay_TheoNgayHeThong_KhongTheoGio()
    {
        ReservationUndoRules.SameSystemDay(new DateOnly(2026, 11, 21), new DateTime(2026, 11, 21, 23, 59, 0)).Should().BeTrue();
        ReservationUndoRules.SameSystemDay(new DateOnly(2026, 11, 20), new DateTime(2026, 11, 21)).Should().BeFalse();
        ReservationUndoRules.SameSystemDay(null, new DateTime(2026, 11, 21)).Should().BeFalse();
    }

    [Fact]
    public void WithinUndoWindow_DungHanVanDuoc_QuaMotGiayThiChan_MocTrongLaQuaHan()
    {
        var at = new DateTime(2026, 11, 21, 10, 0, 0);
        ReservationUndoRules.WithinUndoWindow(at, at.AddMinutes(15), 15).Should().BeTrue("đúng hạn vẫn được (R-06-10-4)");
        ReservationUndoRules.WithinUndoWindow(at, at.AddMinutes(15).AddSeconds(1), 15).Should().BeFalse();
        ReservationUndoRules.WithinUndoWindow(null, at, 15).Should().BeFalse("mốc trống ⇒ quá hạn (R-06-10-5)");
        ReservationUndoRules.UndoWindowMinutes(null).Should().Be(15);
        ReservationUndoRules.UndoWindowMinutes(40).Should().Be(40);
    }

    [Fact]
    public void RestoreCheckInStatusDate_NhoHonNgayHeThongThiGiu_ConLaiVeTrong()
    {
        var today = new DateTime(2026, 11, 21);
        ReservationUndoRules.RestoreCheckInStatusDate(new DateOnly(2026, 11, 19), today).Should().Be(new DateOnly(2026, 11, 19));
        ReservationUndoRules.RestoreCheckInStatusDate(new DateOnly(2026, 11, 21), today).Should().BeNull("bằng ngày hệ thống ⇒ trống (GATE-06)");
        ReservationUndoRules.RestoreCheckInStatusDate(new DateOnly(2026, 11, 22), today).Should().BeNull();
        ReservationUndoRules.RestoreCheckInStatusDate(null, today).Should().BeNull();
    }

    [Fact]
    public void MsgCancelFee_SoTienPhanNghin() => ReservationUndoRules.MsgCancelFee(1_250_000m).Should().StartWith("Phòng-đơn còn phí huỷ 1,250,000;");
}
