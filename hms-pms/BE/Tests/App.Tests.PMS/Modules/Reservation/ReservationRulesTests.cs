using App.Modules.PMS.Application;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.Reservation;

/// <summary>Hàm thuần của module Đặt phòng: cỡ trang, từ khoá, khoảng ngày, điện thoại / email, giấy tờ, khoảng chiếm phòng, trạng thái đơn.</summary>
public sealed class ReservationRulesTests
{
    [Theory]
    [InlineData(0, true)]
    [InlineData(20, true)]
    [InlineData(50, true)]
    [InlineData(100, true)]
    [InlineData(30, false)]
    [InlineData(101, false)]
    public void CoTrang_ChiNhan20_50_100(int size, bool ok) => (ReservationRules.CheckPageSize(size) is null).Should().Be(ok);

    [Fact]
    public void TuKhoa_MotKyTuChuaTim_HaiKyTuMoiTim()
    {
        ReservationRules.CheckKeyword(" a ", out var one).Should().BeNull();
        one.Should().BeNull("đúng 1 ký tự thì chưa tìm (R-06-01-5)");
        ReservationRules.CheckKeyword(" ha ", out var two).Should().BeNull();
        two.Should().Be("ha");
        ReservationRules.CheckKeyword(new string('x', 101), out _).Should().Be(ReservationRules.MsgSearchLong);
        ReservationRules.PhoneDigits("0903 111").Should().Be("0903111");
        ReservationRules.PhoneDigits("a1").Should().BeNull("chỉ so điện thoại khi có từ 2 chữ số");
    }

    [Fact]
    public void KhoangNgay_DuHaiDau_KhongDao_Toi366Ngay()
    {
        var d = new DateOnly(2026, 1, 1);
        ReservationRules.CheckRange(null, null).Should().BeNull();
        ReservationRules.CheckRange(d, null).Should().Be(ReservationRules.MsgRangeIncomplete);
        ReservationRules.CheckRange(d.AddDays(1), d).Should().Be(ReservationRules.MsgRangeReversed);
        ReservationRules.CheckRange(d, d.AddDays(365)).Should().BeNull("366 ngày tính cả hai đầu");
        ReservationRules.CheckRange(d, d.AddDays(366)).Should().Be(ReservationRules.MsgRangeTooLong);
    }

    [Theory]
    [InlineData("0903.111.222", true)]
    [InlineData("+84 903 111 222", true)]
    [InlineData("(028) 3822-1234", true)]
    [InlineData("090a111", false)]
    [InlineData("090+3111", false)]
    [InlineData("012345678901234567890", false)]
    public void DienThoai_KyTuVaCauTruc(string phone, bool ok) => (ReservationRules.CheckPhone(phone, out _) is null).Should().Be(ok);

    [Theory]
    [InlineData("a@b.vn", true)]
    [InlineData("a@b", false)]
    [InlineData("a@@b.vn", false)]
    [InlineData("a b@c.vn", false)]
    [InlineData("@c.vn", false)]
    [InlineData("a@.vn", false)]
    public void Email_DinhDang(string email, bool ok) => (ReservationRules.CheckEmail(email, out _) is null).Should().Be(ok);

    [Fact]
    public void GiayTo_DuKhiCoSoVaLoai_ThieuKemLyDo()
    {
        ReservationRules.DocumentOf("079", EIdentificationType.CitizenId, noIdDocument: true).State.Should().Be(ReservationRules.DocEnough, "đủ thì cờ NoIdDocument bị bỏ qua");
        ReservationRules.DocumentOf(null, null, true).State.Should().Be(ReservationRules.DocNoDocument);
        ReservationRules.DocumentOf(null, null, false).Should().Be((ReservationRules.DocMissing, "thiếu số và loại giấy tờ"));
        ReservationRules.DocumentOf("079", null, false).Reason.Should().Be("thiếu loại giấy tờ");
    }

    [Fact]
    public void KhoangChiem_NuaMo_CongDemDonPhong()
    {
        var a = new DateTime(2026, 11, 21, 14, 0, 0);
        var b = new DateTime(2026, 11, 22, 12, 0, 0);
        ReservationRules.Overlaps(a, b, b, b.AddDays(1), 0).Should().BeFalse("trả đúng lúc người sau nhận: không giao (nửa mở)");
        ReservationRules.Overlaps(a, b, b, b.AddDays(1), 30).Should().BeTrue("đệm CF-17 làm hai khoảng giao nhau");
        ReservationRules.Overlaps(a, b, a.AddHours(1), b.AddHours(-1), 0).Should().BeTrue();
    }

    [Fact]
    public void MaDatPhong_VaTrangThaiDon()
    {
        ReservationRules.FormatBookingReference(2026, 123).Should().Be("BK-2026-00123");
        ReservationRules.FormatBookingReference(2026, 123456).Should().Be("BK-2026-123456", "vượt 99999 thì tăng độ dài");
        ReservationService.DeriveStatus([EReservationRoomStatus.Booked, EReservationRoomStatus.Checkin]).Should().Be(EReservationRoomStatus.Checkin);
        ReservationService.DeriveStatus([EReservationRoomStatus.Booked, EReservationRoomStatus.Checkout]).Should().Be(EReservationRoomStatus.Checkin);
        ReservationService.DeriveStatus([EReservationRoomStatus.Booked, EReservationRoomStatus.Booked]).Should().Be(EReservationRoomStatus.Booked);
        ReservationService.DeriveStatus([EReservationRoomStatus.Checkout, EReservationRoomStatus.Cancel]).Should().Be(EReservationRoomStatus.Checkout);
        ReservationRules.Nights(ERentalType.Day, new DateTime(2026, 11, 21, 14, 0, 0), new DateTime(2026, 11, 23, 12, 0, 0)).Should().Be(2);
        ReservationRules.Nights(ERentalType.Hour, new DateTime(2026, 11, 21, 9, 0, 0), new DateTime(2026, 11, 21, 11, 0, 0)).Should().Be(0);
    }
}
