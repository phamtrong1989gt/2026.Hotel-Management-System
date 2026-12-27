using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Tests.PMS.Modules.Reservation;

namespace App.Tests.PMS.Modules.RoomPlan;

/// <summary>
/// HÀNH VI K02 «Tạo đơn kéo thả» (F-05-04; A-119 mục 6): tạo đơn QUA dịch vụ THẬT của #28 (CMD-01 theo phòng — <see cref="IReservationByRoomCreator"/>), gán phòng ngay lúc tạo, ERR-ROOM không tạo gì,
/// phòng ngoài tập cho thuê, bảng màu, IDOR, ERR-DUP, kiểm ô. Đếm dòng bằng SQL thật (không khoá giả cho dữ liệu).
/// </summary>
public sealed class RoomPlanCreateTests : IDisposable
{
    private readonly RoomPlanRig _rig = new();
    private ReservationRig R => _rig.Booking;
    private static DateTime D => RoomPlanRig.Today;

    private CreateReservationByRoomCommand Command(params int[] rooms) => new()
    {
        PartnerId = R.Partner, PaymentId = R.Payment, RentalType = ERentalType.Day, OrdererFullName = "Nguyễn Văn A", OrdererPhone = "0903111222",
        CheckInTime = D.AddHours(14), CheckOutTime = D.AddDays(2).AddHours(12), RoomIds = [.. rooms], Adults = 2, Childrens = 1, Babies = 0, ColorVisitors = "#1976d2", RequestId = "rp-1",
    };

    [Fact]
    public async Task TaoDon_HaiPhong_MotDon_PhongDonCoRoomId_GiaCoRoomId_PhatEv01VaEv02()
    {
        var (service, inner, _) = _rig.Request();
        var result = await service.CreateReservation(Command(R.Room102, R.Room101), false);

        result.Status.Should().BeTrue(inner.Errors + result.Message);
        R.Reservations().Should().Be(1, "MỘT đơn (R-05-04-22)");
        R.ReservationRooms().Should().Be(2);
        R.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Status = 1 AND RoomId = {R.Room101} AND Childrens = 1").Should().Be(1, "gán phòng ngay lúc tạo");
        R.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE RoomId = {R.Room102}").Should().Be(1);
        R.Base.Count("SELECT COUNT(*) FROM \"ReservationRoomPrice\" WHERE RoomId IS NULL").Should().Be(0, "dòng giá cũng mang RoomId");
        R.Prices().Should().Be(4, "hai phòng × hai đêm — giá do MOD-06 chốt");
        R.Base.Count("SELECT COUNT(*) FROM \"Reservation\" WHERE IsVisitors = 0 AND ColorVisitors = '#1976D2'").Should().Be(1, "lệnh không bật Khách đoàn; màu chuẩn hoá theo bảng màu");
        inner.Events.Published.Should().ContainSingle(x => x.Event is ReservationCreatedEvent);
        inner.Events.Published.Count(x => x.Event is ReservationRoomAssignedEvent).Should().Be(2, "EV-02 mỗi phòng của đơn");
        inner.Events.Published.Should().OnlyContain(x => x.InTransaction);
        var order = new[] { R.Room101, R.Room102 }.Order();
        inner.Journal.Take(3).Select(x => x.Split(':')[0]).Should().Equal(["date", "availability", "rooms"], "TX-01: TimeSystem → Tồn → Room (cùng thứ tự K01 / K04)");
        inner.Journal[2].Should().Be($"rooms:{string.Join(',', order)}:Exclusive", "khoá Room ĐỘC QUYỀN theo Id tăng dần");
        R.Logs().Should().BeGreaterThan(0, "nhật ký Create do CMD-01 ghi (R-05-04-33)");
    }

    [Fact]
    public async Task HaiPhongKhacLoai_MoiPhongDon_DungLoaiCuaPhong_GiaGanDungPhong()
    {
        var typeB = R.Base.SeedRoomType(1, "LPB", "Loại B");
        var room103 = R.Base.SeedRoom(1, R.Zone, R.Floor, typeB, "103");
        var (service, inner, _) = _rig.Request();

        var result = await service.CreateReservation(Command(room103, R.Room101), false);
        result.Status.Should().BeTrue(inner.Errors + result.Message);
        R.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE RoomId = {R.Room101} AND RoomTypeId = {R.Type}").Should().Be(1, "phòng của đơn của 101 mang loại của 101 (R-05-04-8)");
        R.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE RoomId = {room103} AND RoomTypeId = {typeB}").Should().Be(1, "phòng của đơn của 103 mang loại B — dòng i ↔ phòng i");
        R.Base.Count("SELECT COUNT(*) FROM \"ReservationRoom\" rr JOIN \"Room\" r ON r.Id = rr.RoomId WHERE rr.RoomTypeId <> r.RoomTypeId").Should().Be(0, "không phòng của đơn nào lệch loại với phòng được gán");
        R.Base.Count("SELECT COUNT(*) FROM \"ReservationRoomPrice\" p JOIN \"ReservationRoom\" rr ON rr.Id = p.ReservationRoomId WHERE p.RoomId IS NULL OR p.RoomId <> rr.RoomId")
            .Should().Be(0, "dòng giá mang đúng phòng của phòng của đơn của nó");
        R.Prices().Should().Be(4, "hai phòng × hai đêm — giá theo loại của từng dòng do MOD-06 tra");
    }

    [Fact]
    public async Task VuotCf10_ErrLimit_TruocKhiDocVaKhoa_KhongTaoGi()
    {
        R.Base.Execute("UPDATE \"Hotel\" SET MaxRoomsPerReservation = 1 WHERE Id = 1");
        var (service, inner, _) = _rig.Request();

        var result = await service.CreateReservation(Command(R.Room101, R.Room102), false);
        result.Status.Should().BeFalse();
        result.Data.ResultCode.Should().Be("ERR-LIMIT", "CF-10 = 1 mà chọn 2 phòng");
        inner.Journal.Should().BeEmpty("trần CF-10 kiểm TRƯỚC khoá TimeSystem / Tồn / Room (review #29)");
        R.Reservations().Should().Be(0);
        inner.Events.Published.Should().BeEmpty();
    }

    [Fact]
    public async Task MotPhongDaCoDon_ErrRoom_KhongTaoDonNao()
    {
        R.SeedBooking("BK-X", roomId: R.Room102, checkIn: D.AddDays(1).AddHours(14));
        var before = R.Reservations();
        var (service, inner, _) = _rig.Request();

        var result = await service.CreateReservation(Command(R.Room101, R.Room102), false);
        result.Status.Should().BeFalse();
        result.Data.ResultCode.Should().Be("ERR-ROOM", "R-05-04-23: một phòng bị giữ ⇒ không đơn nào");
        result.Message.Should().Contain("102");
        R.Reservations().Should().Be(before);
        inner.Events.Published.Should().BeEmpty();
    }

    [Fact]
    public async Task PhongBiKhoaHieuLuc_ErrRoom()
    {
        _rig.SeedBlock(R.Room101, start: D.AddDays(1), plannedEnd: D.AddDays(3));
        var (service, _, _) = _rig.Request();
        var result = await service.CreateReservation(Command(R.Room101), false);
        result.Data.ResultCode.Should().Be("ERR-ROOM", "khoá giao khoảng nửa mở chặn cứng (R-05-04-23)");
        R.Reservations().Should().Be(0);
    }

    [Fact]
    public async Task PhongNgoaiTapChoThue_TuChoi_KhongGoiCmd01()
    {
        R.Base.Execute($"UPDATE \"Room\" SET Status = 0 WHERE Id = {R.Room101}");
        var (service, inner, _) = _rig.Request();
        var result = await service.CreateReservation(Command(R.Room101), false);
        result.Data.ResultCode.Should().Be(RoomPlanRules.CodeRoomOutOfSet, "R-05-04-36");
        R.Requests().Should().Be(0, "không tới CMD-01");
        inner.Journal.Should().BeEmpty("không lấy khoá nào");
    }

    [Fact]
    public async Task MauNgoaiBangMau_TuChoi()
    {
        var (service, _, _) = _rig.Request();
        var command = Command(R.Room101);
        command.ColorVisitors = "#123456";
        var result = await service.CreateReservation(command, false);
        result.Status.Should().BeFalse();
        result.Field.Should().Be(nameof(command.ColorVisitors), "R-05-04-18");
        R.Reservations().Should().Be(0);
    }

    [Fact]
    public async Task PhongKhachSanKhac_TuChoi403_KhongTaoGi()
    {
        var (service, inner, _) = _rig.Request();
        var result = await service.CreateReservation(Command(R.OtherRoom), false);
        result.Status.Should().BeFalse();
        inner.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("R-05-04-2: IDOR");
        R.Reservations().Should().Be(0);
    }

    [Fact]
    public async Task GuiLaiCungRequestId_ErrDup_KhongTaoDonThuHai()
    {
        var (service, _, _) = _rig.Request();
        var first = await service.CreateReservation(Command(R.Room101), false);
        first.Status.Should().BeTrue(first.Message);

        var (again, _, _) = _rig.Request();
        var replay = await again.CreateReservation(Command(R.Room101), false);
        replay.Data.ReservationId.Should().Be(first.Data.ReservationId, "R-05-04-26: trả kết quả lần đầu");
        replay.Data.ResultCode.Should().Be("ERR-DUP");
        R.Reservations().Should().Be(1);
    }

    [Fact]
    public async Task ThieuLienHeNguoiDat_LoiNhapCuaCmd01_KhongTaoGi()
    {
        var (service, inner, _) = _rig.Request();
        var command = Command(R.Room101);
        command.OrdererPhone = null;
        var result = await service.CreateReservation(command, false);
        result.Status.Should().BeFalse("R-05-04-13: điện thoại hoặc email — MOD-06 kiểm ở máy chủ");
        R.Reservations().Should().Be(0);
        inner.Journal.Should().BeEmpty("kiểm đầu vào TRƯỚC khi lấy khoá");
    }

    [Fact]
    public async Task KiemO_LyDoTungPhong_VaTranCf10()
    {
        R.SeedBooking("BK-Y", roomId: R.Room102, checkIn: D.AddHours(14));
        R.Base.Execute("UPDATE \"Hotel\" SET MaxRoomsPerReservation = 1 WHERE Id = 1");
        var room103 = R.Base.SeedRoom(1, R.Zone, R.Floor, R.Type, "103");
        var (service, _, _) = _rig.Request();

        var check = await service.CheckRooms(new RoomPlanRoomCheckQuery { RoomIds = [R.Room101, R.Room102, room103], CheckInTime = D.AddHours(14), CheckOutTime = D.AddDays(1).AddHours(12) });
        check.Status.Should().BeTrue(check.Message);
        check.Data[0].Bookable.Should().BeTrue();
        check.Data[1].Message.Should().Be("Phòng 102 không thể đặt trong khoảng ngày đã chọn: phòng đã có đơn");
        check.Data[2].ReasonCode.Should().Be(RoomPlanRules.CodeRoomLimit, "phòng thứ CF-10 + 1 (R-05-04-7)");

        var past = await service.CheckRooms(new RoomPlanRoomCheckQuery { RoomIds = [R.Room101], CheckInTime = D.AddDays(-1).AddHours(14), CheckOutTime = D.AddDays(1).AddHours(12) });
        past.Data[0].Message.Should().EndWith(RoomPlanRules.ReasonPast);
    }

    [Fact]
    public async Task KiemO_PhongKhachSanKhac_403()
    {
        var (service, inner, _) = _rig.Request();
        var check = await service.CheckRooms(new RoomPlanRoomCheckQuery { RoomIds = [R.OtherRoom], CheckInTime = D.AddHours(14), CheckOutTime = D.AddDays(1).AddHours(12) });
        check.Status.Should().BeFalse();
        inner.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>();
    }

    [Fact]
    public async Task NguCanhHop_DoiTacMacDinh_VaTamMau()
    {
        var (service, _, _) = _rig.Request();
        var context = await service.GetCreateContext();
        context.Status.Should().BeTrue(context.Message);
        context.Data.DefaultPartner!.Id.Should().Be(R.Partner, "R-05-04-9: «Khách lẻ» của chính khách sạn");
        context.Data.Palette.Should().HaveCount(8);
        context.Data.Payments.Should().ContainSingle(x => x.Id == R.Payment);
        (await service.SearchPartners(new ReservationLookupCommand { Key = "K" })).Data.Should().BeEmpty("dưới 2 ký tự chưa tìm");
    }

    public void Dispose() => _rig.Dispose();
}
