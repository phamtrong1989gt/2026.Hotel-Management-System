using App.Modules.PMS.Application;
using App.Modules.PMS.Domain;
using App.Tests.PMS.Modules.Room;

namespace App.Tests.PMS.Modules.Complaint;

/// <summary>
/// Danh sách của ô «Phòng / đơn» (F-13-01 R-13-01-5 / 6): chưa gõ ⇒ đơn đang ở của khách sạn đang mở; 1 ký tự ⇒ rỗng; từ 2 ký tự ⇒ mã đặt phòng / người đặt / số phòng;
/// tối đa 20; nhãn «phòng · mã đơn · khách · trạng thái»; khách sạn khác không lọt (kể cả khi chuỗi trống).
/// </summary>
public sealed class ComplaintReservationOptionsTests : IDisposable
{
    private readonly ComplaintRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task ChuaGo_ChiDonDangO_CuaKhachSanDangMo()
    {
        var (booked, bookedRoom) = _rig.Folio.SeedOtherBooking(1, "BK-9");
        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET Status = 1 WHERE Id = {bookedRoom}");

        foreach (var key in new[] { null, "", "   " })
        {
            var options = await Options(key);
            options.Select(x => x.Id).Should().Equal(_rig.Reservation);
            options[0].Name.Should().Be("305 · BK-1 · Khách · In-house");
        }
        (await Options("BK-9")).Select(x => x.Id).Should().Equal([booked], "gõ thì tìm mọi trạng thái đơn (R-13-01-4)");
    }

    [Fact]
    public async Task KhachSanKhac_KhongLot_KeCaKhiChuaGo()
    {
        foreach (var key in new[] { null, "BK", "OTHER" })
            (await Options(key)).Select(x => x.Id).Should().NotContain(_rig.OtherReservation);

        var other = await _rig.Request(departmentId: RoomServiceRig.Dept2).Service.ReservationOptions(null);
        other.Data.Select(x => x.Id).Should().Equal(_rig.OtherReservation);
        var searched = await _rig.Request(departmentId: RoomServiceRig.Dept2).Service.ReservationOptions("305");
        searched.Data.Should().BeEmpty("phòng 305 là của khách sạn 1");
    }

    [Fact]
    public async Task MotKyTu_Rong_TuHaiKyTu_TheoSoPhongVaMa_QuaDai_TuChoi()
    {
        (await Options("3")).Should().BeEmpty();
        (await Options("30")).Select(x => x.Id).Should().Equal(_rig.Reservation);
        (await Options("K-1")).Select(x => x.Id).Should().Equal(_rig.Reservation);

        var tooLong = await _rig.Request().Service.ReservationOptions(new string('x', 101));
        tooLong.Status.Should().BeFalse();
        tooLong.Message.Should().Be(ComplaintRules.MsgKeywordTooLong);
    }

    [Fact]
    public async Task ToiDaHaiMuoi_SapTheoMaDatPhongGiamDan()
    {
        for (var i = 0; i < 24; i++)
            _rig.Folio.SeedOtherBooking(1, $"MM-{i:00}");

        var staying = await Options(null);
        var searched = await Options("MM-");

        staying.Should().HaveCount(ComplaintRules.MaxReservationOptions);
        staying[0].Name.Should().Contain("MM-23");
        searched.Should().HaveCount(ComplaintRules.MaxReservationOptions);
        searched[^1].Name.Should().Contain("MM-04");
    }

    [Fact]
    public async Task Nhan_DoanLayTenDatPhong_NhieuPhongGopLai_TrungVoiGetReservation()
    {
        _rig.Base.Execute($"UPDATE \"Reservation\" SET IsVisitors = 1, BookingName = 'Đoàn ABC' WHERE Id = {_rig.Reservation}");
        var (zone, floor, type) = _rig.Base.SeedBasics(1, "M");
        foreach (var code in new[] { "501", "502", "503", "504", "505" })
        {
            var room = _rig.Base.SeedRoom(1, zone, floor, type, code);
            _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET RoomId = {room} WHERE Id = {_rig.Folio.SeedRoom(_rig.Reservation)}");
        }

        var all = await Options(null);
        var matched = await Options("505");

        all.Single().Name.Should().Be("305, 501, 502, 503 +2 · BK-1 · Đoàn ABC · In-house");
        matched.Single().Name.Should().StartWith("505, 305,", "phòng khớp chuỗi đứng trước");
        var detail = await _rig.Request().Service.GetReservation(_rig.Reservation);
        detail.Data.Label.Should().Be(all.Single().Name);
    }

    [Fact]
    public void Nhan_KhongPhongDangO_BoPhongHuy_ChuaXepPhongLaGachNgang()
    {
        var reservation = new App.Modules.PMS.Domain.Reservation { BookingReference = "BK-7", OrdererFullName = "Lê Văn B", Status = EReservationRoomStatus.Booked };

        ComplaintRules.ReservationLabel(reservation, [(EReservationRoomStatus.Cancel, "101"), (EReservationRoomStatus.Booked, "102")], null).Should().Be("102 · BK-7 · Lê Văn B · Booked");
        ComplaintRules.ReservationLabel(reservation, [(EReservationRoomStatus.Booked, null)], null).Should().Be("— · BK-7 · Lê Văn B · Booked");
    }

    private async Task<List<App.Modules.PMS.Application.DTO.ComplaintReservationChoiceDTO>> Options(string? key)
    {
        var request = _rig.Request();
        var response = await request.Service.ReservationOptions(key);
        response.Status.Should().BeTrue(response.Message + " " + request.Errors);
        return response.Data;
    }
}
