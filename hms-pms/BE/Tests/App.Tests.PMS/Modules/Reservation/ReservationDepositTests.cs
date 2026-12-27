using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.Reservation;

/// <summary>
/// Đặt cọc lúc tạo đơn (F-06-02 R-06-02-36…39, dev chốt 2026-12-03): MỘT giao dịch tạo đơn + ghi cọc qua Folio THẬT (luật K15 dùng chung), sổ quỹ chung trang 1, phương thức người dùng chọn,
/// chọn sẵn theo HSB <c>DEPOSIT</c>. Đột biến đã chạy (bản sao ngoài git — ghi ở ket-qua-dat-coc.md): bỏ ném khi cọc bị chặn (một giao dịch) ⇒ <c>TienMatKhongCoCa_KhongTaoDon</c> đỏ;
/// bỏ đòi ca của tiền mặt ⇒ cùng test đỏ; bỏ chọn sẵn theo HSB ⇒ <c>NguCanh_ChonSanTheoHsbDeposit</c> đỏ.
/// </summary>
public sealed class ReservationDepositTests : IDisposable
{
    private readonly ReservationRig _rig = new();

    public void Dispose() => _rig.Dispose();

    private CreateReservationCommand WithDeposit(decimal? amount, int? serviceId, string? paymentRef = null, string requestId = "req-dep")
    {
        var command = _rig.Create(requestId: requestId);
        command.DepositAmount = amount;
        command.DepositServiceId = serviceId;
        command.DepositPaymentRef = paymentRef;
        return command;
    }

    private long DepositRows() => _rig.Base.Count("SELECT COUNT(*) FROM \"Transaction\" WHERE Nature = 1 AND PaymentKind = 1");

    [Fact]
    public async Task CoCoc_GhiSoQuyChungTrang1_TongAm_CungGiaoDich()
    {
        var bank = _rig.SeedPaymentService("CK", requireRef: true);
        var r = _rig.Request();

        var result = await r.Service.CreateReservation(WithDeposit(500_000m, bank, " FT123 "), true);

        result.Status.Should().BeTrue(r.Errors + result.Message);
        _rig.Reservations().Should().Be(1);
        var reservation = result.Data.ReservationId;
        result.Data.DepositTransactionId.Should().NotBeNull();
        var room = _rig.Base.Count($"SELECT Id FROM \"ReservationRoom\" WHERE ReservationId = {reservation}");
        _rig.Base.Rows($"SELECT ReservationId, IFNULL(FolioReservationRoomId, 'chung'), IFNULL(UseReservationRoomId, '-'), Page, Nature, PaymentKind, CAST(Total AS REAL), CAST(Price AS REAL), ServiceId, PaymentRef, IsCash, IFNULL(BindingCode, '-'), substr(DateSystem, 1, 10) FROM \"Transaction\"")
            .Should().Equal($"{reservation}|chung|{room}|1|1|1|-500000|-500000|{bank}|FT123|0|-|2026-11-21");   // đơn một phòng: cọc đính phòng đó (dev 2026-12-11, «Trả cho phòng»)
        _rig.Base.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action = 'PostPayment'").Should().Be(1, "Folio ghi nhật ký PostPayment trên Transaction");
        _rig.Base.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'Create: tạo đơn % đặt cọc 500.000 vào sổ quỹ chung trang 1 (giao dịch %'").Should().Be(1, "dòng nhật ký tạo đơn nêu cọc — dạng vi «500.000» (review Tạo đơn #27)");
        _rig.Requests().Should().Be(1, "idempotent theo RequestId của lệnh tạo đơn — KHÔNG RequestId thứ hai");
    }

    [Fact]
    public async Task TienMatKhongCoCa_KhongTaoDon_LoiOPhuongThuc_KhongGhiGi()
    {
        var cash = _rig.SeedPaymentService("TM", cash: true);
        var r = _rig.Request();

        var result = await r.Service.CreateReservation(WithDeposit(200_000m, cash), true);

        result.Status.Should().BeFalse();
        (result.Data.ResultCode, result.Field, result.Message).Should().Be(("CA_CHUA_MO", nameof(CreateReservationCommand.DepositServiceId), "Bạn chưa mở ca"));
        _rig.Reservations().Should().Be(0, "một giao dịch — cọc lỗi thì không tạo đơn");
        _rig.ReservationRooms().Should().Be(0);
        _rig.Prices().Should().Be(0);
        _rig.Transactions().Should().Be(0);
        _rig.Requests().Should().Be(0, "lỗi cọc KHÔNG lưu theo RequestId — sửa rồi gửi lại được");
        _rig.Logs().Should().Be(0);
        r.Events.Published.Should().BeEmpty();
    }

    [Fact]
    public async Task TienMatCaChoDuyet_KhongTaoDon()
    {
        var cash = _rig.SeedPaymentService("TM", cash: true);
        _rig.SeedShift(status: 2);

        var result = await _rig.Request().Service.CreateReservation(WithDeposit(200_000m, cash), true);

        (result.Status, result.Data.ResultCode, result.Field).Should().Be((false, "CA_CHO_DUYET", nameof(CreateReservationCommand.DepositServiceId)));
        _rig.Reservations().Should().Be(0);
    }

    [Fact]
    public async Task TienMatCoCaMo_GanCa_KhoaCaSauCung()
    {
        var cash = _rig.SeedPaymentService("TM", cash: true);
        var shift = _rig.SeedShift();
        var r = _rig.Request();

        var result = await r.Service.CreateReservation(WithDeposit(300_000m, cash), true);

        result.Status.Should().BeTrue(r.Errors + result.Message);
        _rig.Base.Rows("SELECT ShiftId, IsCash FROM \"Transaction\"").Should().Equal($"{shift}|1");
        var shiftLock = r.Journal.FindIndex(x => x.StartsWith($"shift:{shift}:S"));
        shiftLock.Should().BeGreaterThan(r.Journal.FindIndex(x => x.StartsWith("catalog:")), "A-146: khoá ca (S) là khoá CUỐI, sau danh mục / đơn / phòng của đơn");
        r.Journal[shiftLock].Should().EndWith("tx=True");
    }

    [Fact]
    public async Task GuiLaiCungRequestId_MotDonMotGiaoDichCoc()
    {
        var bank = _rig.SeedPaymentService("CK");

        var first = await _rig.Request().Service.CreateReservation(WithDeposit(100_000m, bank), true);
        var again = await _rig.Request().Service.CreateReservation(WithDeposit(100_000m, bank), true);

        first.Status.Should().BeTrue(first.Message);
        (again.Status, again.Data.ResultCode, again.Data.ReservationId, again.Data.DepositTransactionId).Should().Be((true, "ERR-DUP", first.Data.ReservationId, first.Data.DepositTransactionId));
        _rig.Reservations().Should().Be(1);
        DepositRows().Should().Be(1);
    }

    [Fact]
    public async Task DichVuSaiLoai_BindingMissing_KhongTaoDon()
    {
        var payment = _rig.SeedPaymentService("TT", kind: 0);   // thanh toán thường, không phải Deposit
        var stopped = _rig.SeedPaymentService("NG", active: false);

        var wrongKind = await _rig.Request().Service.CreateReservation(WithDeposit(100_000m, payment, requestId: "a"), true);
        var inactive = await _rig.Request().Service.CreateReservation(WithDeposit(100_000m, stopped, requestId: "b"), true);

        (wrongKind.Status, wrongKind.Data.ResultCode, wrongKind.Field, wrongKind.Message).Should().Be((false, "BINDING_MISSING", nameof(CreateReservationCommand.DepositServiceId), "Khách sạn chưa cấu hình dịch vụ đặt cọc"));
        (inactive.Data.ResultCode, inactive.Field).Should().Be(("BINDING_MISSING", nameof(CreateReservationCommand.DepositServiceId)));
        _rig.Reservations().Should().Be(0);
        _rig.Transactions().Should().Be(0);
    }

    [Fact]
    public async Task DichVuKhachSanKhac_TuChoi_KhongTaoDon()
    {
        var foreign = _rig.SeedPaymentService("CK2", hotelId: 2);

        var result = await _rig.Request().Service.CreateReservation(WithDeposit(100_000m, foreign), true);

        result.Status.Should().BeFalse();
        _rig.Reservations().Should().Be(0);
        _rig.Transactions().Should().Be(0);
    }

    [Fact]
    public async Task MaThamChieu_ThieuHoacTrung_LoiOMaThamChieu_KhongTaoDon()
    {
        var bank = _rig.SeedPaymentService("CK", requireRef: true);
        var (old, _) = _rig.SeedBooking("BK-2026-09999");
        _rig.Base.Execute($"INSERT INTO \"Transaction\" (HotelId, ReservationId, ServiceId, ServiceName, IsDiscountTrans, Nature, PaymentKind, IsCash, BillType, Page, Price, Quantity, TaxRate, ServiceRate, TotalDiscount, TotalFirstTax, TotalService, TotalTax, Total, IsNET, DateSystem, PostMode, HasRealCash, PaymentRef, CreatedDate, CreatedUser) " +
            $"VALUES (1, {old}, {bank}, 'CK', 0, 1, 1, 0, 0, 1, '-1.0', '1.0', '0.0', '0.0', '0.0', '-1.0', '0.0', '0.0', '-1.0', 0, '2026-11-20 00:00:00', 0, 1, 'FT9', '2026-01-01 00:00:00', 0)");

        var missing = await _rig.Request().Service.CreateReservation(WithDeposit(100_000m, bank, "  ", requestId: "a"), true);
        var duplicate = await _rig.Request().Service.CreateReservation(WithDeposit(100_000m, bank, "FT9", requestId: "b"), true);

        (missing.Status, missing.Field, missing.Message).Should().Be((false, nameof(CreateReservationCommand.DepositPaymentRef), "Hãy nhập mã tham chiếu thanh toán"));
        (duplicate.Status, duplicate.Data.ResultCode, duplicate.Field).Should().Be((false, "WARN_DUP_PAYMENTREF", nameof(CreateReservationCommand.DepositPaymentRef)));
        _rig.Reservations().Should().Be(1, "chỉ đơn gieo sẵn");
        _rig.Transactions().Should().Be(1, "chỉ giao dịch gieo sẵn");
    }

    [Fact]
    public async Task KiemHinhDang_TruocKhoa_VaPhuongThucKhongTien_BoQua()
    {
        var bank = _rig.SeedPaymentService("CK");
        var r = _rig.Request();

        var noService = await r.Service.CreateReservation(WithDeposit(100_000m, null, requestId: "a"), true);
        var fraction = await _rig.Request().Service.CreateReservation(WithDeposit(100.5m, bank, requestId: "b"), true);
        var negative = await _rig.Request().Service.CreateReservation(WithDeposit(-1m, bank, requestId: "c"), true);
        var serviceOnly = await _rig.Request().Service.CreateReservation(WithDeposit(null, bank, requestId: "d"), true);

        (noService.Status, noService.Field, noService.Message).Should().Be((false, nameof(CreateReservationCommand.DepositServiceId), "Chọn phương thức cọc"));
        r.Journal.Should().BeEmpty("kiểm hình dạng chạy TRƯỚC mọi khoá");
        (fraction.Status, fraction.Field).Should().Be((false, nameof(CreateReservationCommand.DepositAmount)));
        (negative.Status, negative.Field).Should().Be((false, nameof(CreateReservationCommand.DepositAmount)));
        serviceOnly.Status.Should().BeTrue(serviceOnly.Message);
        serviceOnly.Data.DepositTransactionId.Should().BeNull();
        _rig.Reservations().Should().Be(1, "chỉ lệnh không nhập tiền được tạo — phương thức không có tiền thì bỏ qua");
        _rig.Transactions().Should().Be(0);
    }

    [Fact]
    public async Task DiemNoiChuaDangKy_CoTien_BindingMissing()
    {
        var bank = _rig.SeedPaymentService("CK");

        var result = await _rig.Request(withoutDeposit: true).Service.CreateReservation(WithDeposit(100_000m, bank), true);

        (result.Status, result.Field, result.Message).Should().Be((false, nameof(CreateReservationCommand.DepositServiceId), "Khách sạn chưa cấu hình dịch vụ đặt cọc"));
        _rig.Reservations().Should().Be(0);
    }

    [Fact]
    public async Task NguCanh_ChonSanTheoHsbDeposit()
    {
        var a = _rig.SeedPaymentService("A_TM", cash: true);
        var b = _rig.SeedPaymentService("B_CK", requireRef: true, binding: HotelServiceBindingCodes.Deposit);
        _rig.SeedPaymentService("C_TT", kind: 0);
        _rig.SeedPaymentService("D_NG", active: false);
        _rig.SeedPaymentService("E_KS2", hotelId: 2);

        var context = (await _rig.Request().Service.GetFormContext()).Data!;

        context.DepositServices.Select(x => (x.Id, x.IsCash, x.RequirePaymentRef)).Should().Equal((a, true, false), (b, false, true));
        context.DefaultDepositServiceId.Should().Be(b, "dịch vụ gán HSB DEPOSIT được chọn sẵn dù không đứng đầu danh sách");
    }

    [Fact]
    public async Task NguCanh_KhongHsb_MotMucThiChonMucDo_NhieuMucThiTrong()
    {
        var only = _rig.SeedPaymentService("A_TM", cash: true);
        var single = (await _rig.Request().Service.GetFormContext()).Data!;
        _rig.SeedPaymentService("B_CK");
        var many = (await _rig.Request().Service.GetFormContext()).Data!;
        var withoutPoster = (await _rig.Request(withoutDeposit: true).Service.GetFormContext()).Data!;

        single.DefaultDepositServiceId.Should().Be(only);
        many.DepositServices.Should().HaveCount(2);
        many.DefaultDepositServiceId.Should().BeNull("nhiều mục, không gán DEPOSIT ⇒ người dùng chọn");
        withoutPoster.DepositServices.Should().BeEmpty();
    }

    [Fact]
    public async Task NguCanh_HsbDepositDaNgung_KhongChonSan()
    {
        _rig.SeedPaymentService("B_CK");   // Id 1 đã gán ROOM_DAY ở giàn ⇒ dịch vụ gán DEPOSIT gieo sau (khoá duy nhất (HotelId, ServiceId))
        _rig.SeedPaymentService("C_CK");
        var stopped = _rig.SeedPaymentService("A_NG", binding: HotelServiceBindingCodes.Deposit);
        _rig.Base.Execute($"UPDATE \"Service\" SET Status = 0 WHERE Id = {stopped}");

        var context = (await _rig.Request().Service.GetFormContext()).Data!;

        context.DepositServices.Select(x => x.Id).Should().NotContain(stopped);
        context.DefaultDepositServiceId.Should().BeNull("dịch vụ gán DEPOSIT không còn hợp lệ ⇒ không chọn sẵn");
    }

    [Fact]
    public async Task NguCanh_TraSoNgayTre_DongHoTruNgayHeThong()
    {
        var context = (await _rig.Request().Service.GetFormContext()).Data!;

        context.LagDays.Should().Be((PTCore.Common.AppClock.Now.Date - context.SystemDate!.Value.Date).Days).And.NotBe(0);
    }
}
