using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain;
using App.Tests.PMS.Modules.Reservation;

namespace App.Tests.PMS.Modules.RoomPlan;

/// <summary>
/// HÀNH VI K02 sau khi hộp tạo đơn giống «Thêm mới» (F-05-04 ĐỔI 2026-12-08; R-05-04-16, 19, 38…40): số khách / giá tay theo TỪNG PHÒNG gắn đúng phòng khi máy chủ xếp phòng theo Id;
/// đặt cọc cần thêm quyền <c>Reservation/Create</c> (chặn trước mọi khoá / ghi) và đi đúng luật Folio; hồ sơ khách, khách đoàn, tạm giữ, nhóm đối tác đi vào CÙNG luật tạo đơn K01.
/// </summary>
public sealed class RoomPlanCreateByRoomExtrasTests : IDisposable
{
    private readonly RoomPlanRig _rig = new();
    private ReservationRig R => _rig.Booking;
    private static DateTime D => RoomPlanRig.Today;

    public void Dispose() => _rig.Dispose();

    private CreateReservationByRoomCommand Command(params int[] rooms) => new()
    {
        PartnerId = R.Partner, PartnerGroupId = R.Group, PaymentId = R.Payment, RentalType = ERentalType.Day, OrdererFullName = "Nguyễn Văn A", OrdererPhone = "0903111222",
        CheckInTime = D.AddHours(14), CheckOutTime = D.AddDays(2).AddHours(12), RoomIds = [.. rooms], RequestId = "rp-x",
    };

    private long Rows(string where) => R.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE {where}");

    [Fact]
    public async Task SoKhachVaGiaTay_TheoTungPhong_GanDungPhong_DuGuiNguocThuTuId()
    {
        var (service, inner, _) = _rig.Request();
        var command = Command(R.Room102, R.Room101);
        command.Rooms =
        [
            new CreateReservationByRoomLine { RoomId = R.Room102, Adults = 3, UseManualPrice = true, ManualPrice = 700_000m, ManualPriceReason = "Khách quen" },
            new CreateReservationByRoomLine { RoomId = R.Room101, Adults = 1 },
        ];

        var result = await service.CreateReservation(command, true);

        result.Status.Should().BeTrue(inner.Errors + result.Message);
        Rows($"RoomId = {R.Room101} AND Adults = 1 AND IsDefaultPrice = 1").Should().Be(1, "101 giữ số khách của 101 và giá bảng giá");
        Rows($"RoomId = {R.Room102} AND Adults = 3 AND IsDefaultPrice = 0").Should().Be(1, "102 giữ số khách + giá tay của 102");
        R.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoomPrice\" WHERE RoomId = {R.Room102} AND IsManual = 1 AND CAST(Price AS REAL) = 700000").Should().Be(2, "hai đêm giá tay của 102");
        R.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoomPrice\" WHERE RoomId = {R.Room101} AND IsManual = 0").Should().Be(2, "101 không bị giá tay của phòng khác");
    }

    [Fact]
    public async Task LoiCuaDong_TraVeDungMucPhong_KhongTheoThuTuId()
    {
        var (service, inner, _) = _rig.Request();
        var command = Command(R.Room102, R.Room101);
        command.Rooms =
        [
            new CreateReservationByRoomLine { RoomId = R.Room102, UseManualPrice = true, ManualPrice = 700_000m },
            new CreateReservationByRoomLine { RoomId = R.Room101 },
        ];

        var result = await service.CreateReservation(command, true);

        result.Status.Should().BeFalse();
        result.Field.Should().Be("Rooms[0].ManualPriceReason", "102 là mục thứ 0 của lệnh dù là dòng thứ hai khi xếp theo Id");
        R.Reservations().Should().Be(0);
        inner.Journal.Should().BeEmpty("kiểm đầu vào trước khoá");
    }

    [Fact]
    public async Task MucPhongNgoaiDanhSachHoacTrung_TuChoiTruocKhoa()
    {
        foreach (var lines in new[]
        {
            new List<CreateReservationByRoomLine> { new() { RoomId = R.Room102, Adults = 1 } },
            new List<CreateReservationByRoomLine> { new() { RoomId = R.Room101, Adults = 1 }, new() { RoomId = R.Room101, Adults = 2 } },
        })
        {
            var (service, inner, _) = _rig.Request();
            var command = Command(R.Room101);
            command.RequestId = $"rp-bad-{lines.Count}";
            command.Rooms = lines;

            var result = await service.CreateReservation(command, true);

            result.Status.Should().BeFalse();
            result.Field.Should().Be(nameof(command.Rooms));
            inner.Journal.Should().BeEmpty();
        }

        R.Reservations().Should().Be(0);
    }

    [Fact]
    public async Task GiaTayCuaMotPhong_ThieuQuyen_ChanTruocKhoa()
    {
        var (service, inner, _) = _rig.Request();
        var command = Command(R.Room101, R.Room102);
        command.Rooms = [new CreateReservationByRoomLine { RoomId = R.Room102, UseManualPrice = true, ManualPrice = 1m, ManualPriceReason = "x" }];

        var result = await service.CreateReservation(command, false, true);

        result.Data.ResultCode.Should().Be("MANUAL_PRICE_FORBIDDEN", "giá tay ở MỤC theo phòng cũng cần Reservation/SetManualPrice");
        R.Reservations().Should().Be(0);
        inner.Journal.Should().BeEmpty();
    }

    [Fact]
    public async Task DatCoc_ThieuQuyenTaoDon_TuChoi_KhongKhoaKhongGhi()
    {
        var bank = R.SeedPaymentService("CK");
        var (service, inner, _) = _rig.Request();
        var command = Command(R.Room101);
        (command.DepositAmount, command.DepositServiceId) = (500_000m, bank);

        var result = await service.CreateReservation(command, true);

        result.Status.Should().BeFalse("mặc định fail-closed: không truyền quyền cọc là không được cọc");
        result.Data.ResultCode.Should().Be(ReservationService.CodeByRoomDepositForbidden);
        result.Message.Should().Be(ReservationService.MsgByRoomDepositForbidden);
        inner.Journal.Should().BeEmpty("chặn trước mọi khoá");
        R.Reservations().Should().Be(0);
        R.Transactions().Should().Be(0);
    }

    [Fact]
    public async Task DatCoc_CoQuyen_GhiGiaoDichCungDon()
    {
        var bank = R.SeedPaymentService("CK");
        var (service, inner, _) = _rig.Request();
        var command = Command(R.Room101, R.Room102);
        (command.DepositAmount, command.DepositServiceId) = (500_000m, bank);

        var result = await service.CreateReservation(command, false, true);

        result.Status.Should().BeTrue(inner.Errors + result.Message);
        result.Data.DepositTransactionId.Should().NotBeNull();
        R.Base.Count($"SELECT COUNT(*) FROM \"Transaction\" WHERE ReservationId = {result.Data.ReservationId} AND ServiceId = {bank} AND CAST(Total AS REAL) = -500000").Should().Be(1);
    }

    [Fact]
    public async Task GuiLaiCungRequestId_CoCoc_MotDon_MotGiaoDich()
    {
        var bank = R.SeedPaymentService("CK");
        CreateReservationByRoomCommand WithDeposit()
        {
            var command = Command(R.Room101);
            (command.DepositAmount, command.DepositServiceId) = (500_000m, bank);
            return command;
        }

        var (service, inner, _) = _rig.Request();
        var first = await service.CreateReservation(WithDeposit(), false, true);
        first.Status.Should().BeTrue(inner.Errors + first.Message);
        var (again, _, _) = _rig.Request();

        var replay = await again.CreateReservation(WithDeposit(), false, true);

        (replay.Status, replay.Data.ResultCode, replay.Data.ReservationId).Should().Be((true, "ERR-DUP", first.Data.ReservationId));
        replay.Data.BookingReference.Should().Be(first.Data.BookingReference, "giao diện nêu mã đơn đã tạo");
        (R.Reservations(), R.Transactions()).Should().Be((1L, 1L), "không thu cọc lần hai");
    }

    [Fact]
    public async Task LoiSauKhiDaGhiCoc_HoanTacHet_KhongDonKhongGiaoDich()
    {
        var bank = R.SeedPaymentService("CK");
        var (service, inner, _) = _rig.Request();
        var depositWritten = 0;
        inner.Events.Reject = e =>
        {
            if (e is not ReservationRoomAssignedEvent)
                return null;
            depositWritten = inner.Db.Set<App.Modules.PMS.Domain.Transaction>().Count();
            return new EventRejectedException("HK_FAILED", "Bên nhận từ chối");
        };
        var command = Command(R.Room101);
        (command.DepositAmount, command.DepositServiceId) = (500_000m, bank);

        var result = await service.CreateReservation(command, false, true);

        (result.Status, result.Data.ResultCode).Should().Be((false, "HK_FAILED"));
        depositWritten.Should().Be(1, "lỗi xảy ra SAU khi cọc đã ghi trong giao dịch");
        (R.Reservations(), R.ReservationRooms(), R.Transactions(), R.Requests()).Should().Be((0L, 0L, 0L, 0L));
    }

    [Fact]
    public async Task GuiLaiSauKhiPhongNgungSuDung_VanNhanErrDup()
    {
        var (service, inner, _) = _rig.Request();
        var first = await service.CreateReservation(Command(R.Room101), false);
        first.Status.Should().BeTrue(inner.Errors + first.Message);
        R.Base.Execute($"UPDATE \"Room\" SET Status = 0 WHERE Id = {R.Room101}");
        var (again, _, _) = _rig.Request();

        var replay = await again.CreateReservation(Command(R.Room101), false);

        (replay.Status, replay.Data.ResultCode, replay.Data.ReservationId).Should().Be((true, "ERR-DUP", first.Data.ReservationId));
        R.Reservations().Should().Be(1);
    }

    [Fact]
    public async Task GuiLaiKhiLanDauConChay_ErrDup_KhongPhaiErrRoom()
    {
        var (service, inner, _) = _rig.Request();
        var winner = 0;
        inner.Locks.OnAvailability = async () =>
        {
            // Lần gửi đầu giữ khoá tồn trước và ghi xong; lần gửi lại chỉ được cấp khoá SAU đó (chạy trên CÙNG giao dịch nên đọc thấy dòng của lần đầu).
            var one = await _rig.Booking.Request(join: inner.Db.Database.CurrentTransaction).Service.CreateByRoomAsync(Command(R.Room101), false);
            one.Status.Should().BeTrue(one.Message);
            winner = one.Data.ReservationId;
        };

        var late = await service.CreateReservation(Command(R.Room101), false);

        (late.Status, late.Data.ResultCode, late.Data.ReservationId).Should().Be((true, "ERR-DUP", winner));
        R.Reservations().Should().Be(1);
    }

    [Fact]
    public async Task NhatKyTao_GiaTayTheoPhong_NeuMaPhongKemGia()
    {
        var (service, inner, _) = _rig.Request();
        var command = Command(R.Room102, R.Room101);
        command.Rooms =
        [
            new CreateReservationByRoomLine { RoomId = R.Room102, UseManualPrice = true, ManualPrice = 800_000m, ManualPriceReason = "Khách quen" },
            new CreateReservationByRoomLine { RoomId = R.Room101, UseManualPrice = true, ManualPrice = 700_000m, ManualPriceReason = "Khách quen" },
        ];

        var result = await service.CreateReservation(command, true);

        result.Status.Should().BeTrue(inner.Errors + result.Message);
        R.Base.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE '%giá nhập tay mỗi đêm: phòng ''101'' 700,000, phòng ''102'' 800,000%'")
            .Should().Be(1, "hai phòng cùng loại, hai giá ⇒ nhật ký nói rõ giá nào của phòng nào");
    }

    [Fact]
    public async Task DatCocTienMatChuaMoCa_LuatNhuThemMoi_KhongTaoDon()
    {
        var cash = R.SeedPaymentService("TMC", cash: true);
        var (service, _, _) = _rig.Request();
        var command = Command(R.Room101);
        (command.DepositAmount, command.DepositServiceId) = (200_000m, cash);

        var result = await service.CreateReservation(command, false, true);

        (result.Status, result.Data.ResultCode, result.Field).Should().Be((false, "CA_CHUA_MO", nameof(command.DepositServiceId)));
        R.Reservations().Should().Be(0, "một giao dịch — cọc bị chặn thì không tạo đơn");
        R.ReservationRooms().Should().Be(0);
    }

    [Fact]
    public async Task HoSoKhach_KhachDoan_TamGiu_NhomDoiTac_GhiVaoDon()
    {
        var (service, inner, _) = _rig.Request();
        inner.Customers.Add(1, 55, "Khách Hồ Sơ");
        var command = Command(R.Room101);
        (command.OrdererCustomerId, command.IsVisitors, command.BookingName, command.IsHold, command.HoldUntil) = (55, true, "Đoàn A", true, D.AddDays(1).AddHours(18));

        var result = await service.CreateReservation(command, false);

        result.Status.Should().BeTrue(inner.Errors + result.Message);
        R.Base.Count($"SELECT COUNT(*) FROM \"Reservation\" WHERE OrdererCustomerId = 55 AND IsVisitors = 1 AND BookingName = 'Đoàn A' AND IsHold = 1 AND HoldUntil IS NOT NULL AND PartnerGroupId = {R.Group}")
            .Should().Be(1);
    }

    [Fact]
    public async Task LuatK01_VanChay_HanGiuQuaKhu_VaHoSoKhongThuocKhachSan()
    {
        var (service, _, _) = _rig.Request();
        var past = Command(R.Room101);
        (past.IsHold, past.HoldUntil) = (true, D.AddDays(-1));
        var rejected = await service.CreateReservation(past, false);
        (rejected.Status, rejected.Field).Should().Be((false, nameof(past.HoldUntil)));

        var (again, _, _) = _rig.Request();
        var stranger = Command(R.Room101);
        (stranger.RequestId, stranger.OrdererCustomerId) = ("rp-x2", 999);
        var denied = await again.CreateReservation(stranger, false);
        (denied.Status, denied.Data.ResultCode).Should().Be((false, "HOTEL_MISMATCH"));

        R.Reservations().Should().Be(0);
    }
}
