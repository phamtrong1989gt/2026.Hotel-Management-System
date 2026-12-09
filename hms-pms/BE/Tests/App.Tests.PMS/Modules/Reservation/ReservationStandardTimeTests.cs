using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using System.Globalization;

namespace App.Tests.PMS.Modules.Reservation;

/// <summary>
/// ĐỔI 2026-12-04 theo dev (decisions #103 — THAY #98 «không cho nhập giờ»): THUÊ NGÀY «cho phép chọn giờ thủ công, chỉ là để MẶC ĐỊNH được lấy từ cấu hình» — máy chủ DÙNG giờ client gửi;
/// CHỈ khi thiếu giờ (phần giờ 00:00 — client cũ / chỉ gửi ngày) mới ghép giờ CHUẨN CF-07 (<c>Hotel.SettingCheckInTime</c> / <c>SettingCheckOutTime</c>, đọc LÚC LƯU; trống / sai ⇒ 14:00 / 12:00).
/// Áp cho Tạo đơn (K01), Thêm phòng (K03), Sửa phòng-đơn (thiếu giờ + ngày giữ nguyên ⇒ giữ mốc đang lưu), Tạo đơn theo phòng (Sơ đồ phòng). Thuê GIỜ giữ giờ gửi.
/// Đột biến: xem STATE «103-be-mut».
/// </summary>
public sealed class ReservationStandardTimeTests : IDisposable
{
    private readonly ReservationRig _rig = new();

    private string Stamps(string where = "1 = 1")
        => string.Join(" | ", _rig.Base.Rows($"SELECT CheckInTime, CheckOutTime FROM \"ReservationRoom\" WHERE {where} ORDER BY Id").Select(r => string.Join("-", r.Split('|').Select(Hm))));

    private static string Hm(string value) => DateTime.Parse(value, CultureInfo.InvariantCulture).ToString("dd HH:mm", CultureInfo.InvariantCulture);

    private void HotelTimes(string? checkIn, string? checkOut)
        => _rig.Base.Execute($"UPDATE \"Hotel\" SET SettingCheckInTime = {Sql(checkIn)}, SettingCheckOutTime = {Sql(checkOut)} WHERE Id = 1");

    private static string Sql(string? value) => value is null ? "''" : $"'{value}'";

    [Fact]
    public async Task TaoDon_ThueNgay_GioChonTay_LuuDungGioGui()
    {
        var command = _rig.Create(rooms: 2, nights: 2);
        command.CheckInTime = ReservationRig.Today.AddHours(9);              // khách báo nhận sớm
        command.CheckOutTime = ReservationRig.Today.AddDays(2).AddHours(18);  // trả muộn
        var r = _rig.Request();
        var result = await r.Service.CreateReservation(command, true);

        result.Status.Should().BeTrue(r.Errors + result.Message);
        Stamps().Should().Be("21 09:00-23 18:00 | 21 09:00-23 18:00", "giờ chọn tay được GIỮ (#103 — trước #98 ép 14:00 / 12:00)");
    }

    [Fact]
    public async Task TaoDon_ThueNgay_ThieuGio_LayGioChuanCauHinhLucLuu_DongRiengCoGio()
    {
        HotelTimes("13:00", "11:00");
        var command = _rig.Create(nights: 1);
        command.CheckInTime = ReservationRig.Today;                           // chỉ ngày (client cũ) ⇒ giờ chuẩn
        command.CheckOutTime = ReservationRig.Today.AddDays(1);
        command.Lines![0].CheckOutTime = ReservationRig.Today.AddDays(2).AddHours(20);   // ngày riêng của dòng CÓ giờ ⇒ giữ
        var result = await _rig.Request().Service.CreateReservation(command, true);

        result.Status.Should().BeTrue(result.Message);
        Stamps().Should().Be("21 13:00-23 20:00");
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("x", "25:99")]
    public async Task TaoDon_ThueNgay_ThieuGio_CauHinhTrongHoacSai_MacDinh14Va12(string? checkIn, string? checkOut)
    {
        HotelTimes(checkIn, checkOut);
        var command = _rig.Create(nights: 1);
        command.CheckInTime = ReservationRig.Today;
        command.CheckOutTime = ReservationRig.Today.AddDays(1);
        (await _rig.Request().Service.CreateReservation(command, true)).Status.Should().BeTrue();
        Stamps().Should().Be("21 14:00-22 12:00");
    }

    [Fact]
    public async Task TaoDon_ThueGio_GiuGioGui()
    {
        var hourly = _rig.Create(requestId: "h-1");
        hourly.RentalType = ERentalType.Hour;
        hourly.CheckInTime = ReservationRig.Today.AddHours(9);
        hourly.CheckOutTime = ReservationRig.Today.AddHours(12);
        var r = _rig.Request();
        var result = await r.Service.CreateReservation(hourly, true);

        result.Status.Should().BeTrue(r.Errors + result.Message);
        Stamps().Should().Be("21 09:00-21 12:00", "thuê giờ: giờ nhận + số giờ do người dùng nhập");
    }

    [Fact]
    public async Task ThemPhong_ThueNgay_GioChonTay_Giu_ThieuGio_GioChuan()
    {
        var (reservation, _) = _rig.SeedBooking("BK-2026-00001");
        HotelTimes("15:00", "10:30");
        var r = _rig.Request();
        var manual = await r.Service.AddRoom(new AddReservationRoomCommand
        {
            ReservationId = reservation, ExpectedStatus = EReservationRoomStatus.Booked, ExpectedDate = "2026-11-21", RoomTypeId = _rig.Type,
            CheckInTime = ReservationRig.Today.AddHours(16), CheckOutTime = ReservationRig.Today.AddDays(2).AddHours(19), RequestId = "ar-1",
        }, true);
        manual.Status.Should().BeTrue(r.Errors + manual.Message);
        Stamps($"Id = {manual.Data.ReservationRoomId}").Should().Be("21 16:00-23 19:00");

        _rig.Base.Execute($"UPDATE \"Reservation\" SET UpdatedDate = NULL WHERE Id = {reservation}");
        var dateOnly = await _rig.Request().Service.AddRoom(new AddReservationRoomCommand
        {
            ReservationId = reservation, ExpectedStatus = EReservationRoomStatus.Booked, ExpectedDate = "2026-11-21", RoomTypeId = _rig.Type,
            CheckInTime = ReservationRig.Today.AddDays(3), CheckOutTime = ReservationRig.Today.AddDays(4), RequestId = "ar-2",
        }, true);
        dateOnly.Status.Should().BeTrue(dateOnly.Message);
        Stamps($"Id = {dateOnly.Data.ReservationRoomId}").Should().Be("24 15:00-25 10:30", "thiếu giờ ⇒ giờ chuẩn của khách sạn");
    }

    [Fact]
    public async Task SuaPhongDon_GioChonTay_Giu_ThieuGioNgayGiu_MocDangLuu()
    {
        var (_, room) = _rig.SeedBooking("BK-2026-00001", checkIn: ReservationRig.Today.AddHours(13));   // mốc cũ 13:00
        var r = _rig.Request();
        var result = await r.Service.EditRoom(new EditReservationRoomCommand
        {
            ReservationRoomId = room, ExpectedStatus = EReservationRoomStatus.Booked, ExpectedDate = "2026-11-21", CheckInTime = ReservationRig.Today, CheckOutTime = ReservationRig.Today.AddDays(3).AddHours(18),
            Adults = 2, Childrens = 0, Babies = 0, RequestId = "er-1",
        }, true);

        result.Status.Should().BeTrue(r.Errors + result.Message);
        Stamps($"Id = {room}").Should().Be("21 13:00-24 18:00", "ngày nhận chỉ có ngày (không đổi) ⇒ giữ 13:00 đang lưu; giờ trả chọn tay 18:00 ⇒ GIỮ (#103)");
    }

    [Fact]
    public async Task TaoDonTheoPhong_ThueNgay_GioChonTay_Giu()
    {
        HotelTimes("13:00", "11:00");
        var r = _rig.Request();
        var result = await r.Service.CreateByRoomAsync(new CreateReservationByRoomCommand
        {
            PartnerId = _rig.Partner, PaymentId = _rig.Payment, RentalType = ERentalType.Day, OrdererFullName = "Nguyễn Văn A", OrdererPhone = "0903111222",
            CheckInTime = ReservationRig.Today.AddHours(16), CheckOutTime = ReservationRig.Today.AddDays(2).AddHours(23), RoomIds = [_rig.Room101], RequestId = "br-1",
        }, true);

        result.Status.Should().BeTrue(r.Errors + result.Message);
        Stamps().Should().Be("21 16:00-23 23:00", "Sơ đồ phòng: cùng luật — giữ giờ gửi");
    }

    [Fact]
    public void Luat_StayStamp_EditStamp()
    {
        var at9 = new DateTime(2026, 12, 1, 9, 0, 0);
        var dateOnly = new DateTime(2026, 12, 1);
        ReservationRules.StayStamp(ERentalType.Day, at9, new TimeOnly(14, 0)).Should().Be(at9, "giờ chọn tay giữ nguyên (#103)");
        ReservationRules.StayStamp(ERentalType.Day, dateOnly, new TimeOnly(14, 0)).Should().Be(new DateTime(2026, 12, 1, 14, 0, 0), "thiếu giờ ⇒ giờ chuẩn");
        ReservationRules.StayStamp(ERentalType.Hour, dateOnly, new TimeOnly(14, 0)).Should().Be(dateOnly);
        var stored = new DateTime(2026, 12, 1, 13, 0, 0);
        ReservationRules.EditStamp(ERentalType.Day, at9, stored, new TimeOnly(14, 0)).Should().Be(at9, "giờ gửi ⇒ dùng");
        ReservationRules.EditStamp(ERentalType.Day, dateOnly, stored, new TimeOnly(14, 0)).Should().Be(stored, "thiếu giờ, cùng ngày ⇒ giữ mốc đang lưu");
        ReservationRules.EditStamp(ERentalType.Day, dateOnly.AddDays(1), stored, new TimeOnly(14, 0)).Should().Be(new DateTime(2026, 12, 2, 14, 0, 0), "thiếu giờ, đổi ngày ⇒ giờ chuẩn");
        ReservationRules.EditStamp(ERentalType.Hour, at9, stored, new TimeOnly(14, 0)).Should().Be(at9);
        ReservationRules.StandardTimes("13:30", "11:15").Should().Be((new TimeOnly(13, 30), new TimeOnly(11, 15)));
        ReservationRules.StandardTimes("", null).Should().Be((new TimeOnly(14, 0), new TimeOnly(12, 0)));
    }

    public void Dispose() => _rig.Dispose();
}
