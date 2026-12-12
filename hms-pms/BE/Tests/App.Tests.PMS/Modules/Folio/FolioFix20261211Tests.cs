using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using Microsoft.EntityFrameworkCore;
using Moq;
using PTCore.Common;
using PTCore.Tests.TestHelpers;

namespace App.Tests.PMS.Modules.Folio;

/// <summary>
/// HỒI QUY đợt sửa 2026-12-11 (dev duyệt «có lỗi thì fix đi»): lỗi 1, 2, 3, 4, 5, 6 (phụ thu nhận sớm), 7, 11, 12 của Folio.
/// Mỗi ca ĐỎ trước khi sửa. Đồng hồ cố định = ngày hệ thống 21/11/2026 15:00 (collection «AppClockGlobal»).
/// </summary>
[Collection("AppClockGlobal")]
public sealed class FolioFix20261211Tests : IDisposable
{
    private const string Yesterday = "2026-11-20 00:00:00";
    private readonly FolioRig _rig = new();
    private readonly AppClockScope _clock = new(DateTimeKind.Local);

    public FolioFix20261211Tests()
    {
        _rig.SetHotel();
        SetNow(FolioRig.Today.AddHours(15));
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _clock.Dispose();
        _rig.Dispose();
    }

    private static void SetNow(DateTime now) => AppClock.SetInstance(new FixedClock(now));

    private sealed class FixedClock(DateTime now) : IClock
    {
        public DateTime Now => now;
        public DateTime UtcNow => now.ToUniversalTime();
        public DateTimeKind Kind => DateTimeKind.Local;
    }

    // ─────────── Lỗi 1 — giờ ra mặc định của hộp tính tiền giờ ───────────

    [Fact]
    public async Task Loi1_MotPhongThueGioChuaCoGioRa_XemTruocTraGioRaMacDinh_GuiLaiThiGhiDuoc()
    {
        _rig.SeedBound(FolioRules.BindingRoomHour);
        var hourly = _rig.SeedStay(_rig.Reservation, rental: 1, actualIn: FolioRig.Today.AddHours(10));
        var request = _rig.Request(hourPrices: new FakeHourPriceLookup());

        var first = await request.Service.RoomChargePreview(new FolioRoomChargePreviewQuery { BindingCode = "ROOM_HOUR", ReservationId = _rig.Reservation });

        first.Status.Should().BeTrue(first.Message);
        first.Data.Rows.Single().RowCode.Should().Be(FolioRules.RowNoCheckout);
        first.Data.CheckoutRoomId.Should().Be(hourly, "một phòng-đơn duy nhất thiếu giờ ra ⇒ hộp hiện ô «Giờ ra»");
        first.Data.DefaultCheckoutTime.Should().Be(FolioRig.Today.AddHours(15), "cùng cách tính giờ trả của hộp Check-out: ngày hệ thống + giờ hiện tại, không trước giờ nhận");

        var timed = await request.Service.RoomChargePreview(new FolioRoomChargePreviewQuery
        {
            BindingCode = "ROOM_HOUR", ReservationId = _rig.Reservation, ReservationRoomId = hourly, CheckoutTime = first.Data.DefaultCheckoutTime,
        });
        var row = timed.Data.Rows.Single();
        row.Selectable.Should().BeTrue(row.RowMessage);

        var posted = await request.Service.PostRoomCharge(new PostFolioRoomChargeCommand
        {
            BindingCode = "ROOM_HOUR", ReservationId = _rig.Reservation, Page = 1, ExpectedDate = FolioRig.Today, RequestId = "rc-1", CheckoutTime = first.Data.DefaultCheckoutTime,
            Lines = [new FolioRoomChargeLine { ReservationRoomId = hourly, ExpectedTotal = row.Total, ExpectedPriceBasis = row.PriceBasis }],
        });
        posted.Status.Should().BeTrue(posted.Message + request.Errors);
        _rig.Transactions().Should().Be(1);
    }

    [Fact]
    public async Task Loi1_NhieuPhongThieuGioRa_KhongGoiYGio_PhuThuVeMuonMotPhong_CoGio()
    {
        _rig.SeedBound(FolioRules.BindingRoomHour);
        _rig.SeedBound(FolioRules.BindingLateOut);
        _rig.SeedStay(_rig.Reservation, rental: 1, actualIn: FolioRig.Today.AddHours(10));
        _rig.SeedStay(_rig.Reservation, rental: 1, actualIn: FolioRig.Today.AddHours(11));
        var leaving = _rig.SeedStay(_rig.Reservation, checkOut: FolioRig.Today.AddHours(12), actualIn: FolioRig.Today.AddDays(-1).AddHours(14));
        var request = _rig.Request(hourPrices: new FakeHourPriceLookup(), earlyLatePrices: new FakeEarlyLatePriceLookup());

        var hours = await request.Service.RoomChargePreview(new FolioRoomChargePreviewQuery { BindingCode = "ROOM_HOUR", ReservationId = _rig.Reservation });
        var late = await request.Service.RoomChargePreview(new FolioRoomChargePreviewQuery { BindingCode = "EAL_OUT", ReservationId = _rig.Reservation });

        hours.Data.Rows.Should().HaveCount(2);
        hours.Data.CheckoutRoomId.Should().BeNull("nhiều phòng: nhập giờ theo từng phòng");
        hours.Data.DefaultCheckoutTime.Should().BeNull();
        late.Data.CheckoutRoomId.Should().Be(leaving);
        late.Data.DefaultCheckoutTime.Should().Be(FolioRig.Today.AddHours(15));
    }

    // ─────────── Lỗi 3 — đền bù không được lớn hơn tiền dịch vụ còn lại ───────────

    private PostFolioCompensationCommand Compensation(decimal amount, string requestId) => new()
    {
        ReservationId = _rig.Reservation, UseReservationRoomId = _rig.Room, FolioReservationRoomId = _rig.Room, Page = 1, Amount = amount, Reason = "Làm vỡ ly",
        ExpectedDate = FolioRig.Today, RequestId = requestId,
    };

    private int SeedCompensation() => _rig.SeedService(_rig.RevenueType, "DENBU", "Đền bù", net: true, binding: "COMPENSATION");

    private async Task<(FolioRequest Request, int Service, int Compensation)> CompensatedAsync()
    {
        SeedCompensation();
        var request = _rig.Request(FolioRig.Owner);
        var service = await _rig.PostAsync(request, _rig.WaterService, 25m, "svc");   // 500,000
        var posted = await request.Service.PostCompensation(Compensation(500_000m, "c-1"));
        posted.Status.Should().BeTrue(posted.Message + request.Errors);
        return (request, service, posted.Data.TransactionIds.Single());
    }

    [Fact]
    public async Task Loi3_HuyDongDichVuKhiConDenBu_Chan_HuyCaHaiMotLanThiDuoc()
    {
        var (request, service, compensation) = await CompensatedAsync();

        var alone = await request.Service.CancelTransaction(_rig.Cancel("x-1", "Ghi nhầm", service));

        alone.Status.Should().BeFalse("huỷ dòng dịch vụ còn đền bù ⇒ bill âm 500,000 ⇒ rút tiền khống");
        alone.Data.ResultCode.Should().Be(FolioRules.CodeCompensationOver, alone.Message);
        alone.Message.Should().Contain("huỷ dòng đền bù").And.Contain("500,000");
        _rig.Transactions().Should().Be(2, "từ chối ⇒ không ghi gì");

        var both = await request.Service.CancelTransaction(_rig.Cancel("x-2", "Ghi nhầm", service, compensation));
        both.Status.Should().BeTrue(both.Message + request.Errors);
    }

    [Fact]
    public async Task Loi3_ChuyenGiaoDich_DaBiChanSanBoiDieuKienDau_ChuyenCungDenBuThiDuoc()
    {
        var (request, service, compensation) = await CompensatedAsync();

        var alone = await request.Service.MoveTransaction(_rig.Move("m-1", "page", 2, null, service));

        alone.Status.Should().BeFalse("bill trang 1 còn mỗi dòng đền bù");
        alone.Data.ResultCode.Should().Be(FolioRules.CodeSignRule, alone.Message);   // R-08-05-12 đã chặn sẵn (không phải lỗi mới)

        var both = await request.Service.MoveTransaction(_rig.Move("m-2", "page", 2, null, service, compensation));
        both.Status.Should().BeTrue(both.Message + request.Errors);
    }

    [Fact]
    public async Task Loi3_DieuChinhMotPhanGiamDichVuDuoiDenBu_Chan()
    {
        var (request, service, _) = await CompensatedAsync();

        var adjusted = await request.Service.AdjustPartial(new AdjustFolioPartialCommand
        {
            ReservationId = _rig.Reservation, TransactionIds = [service], Mode = "amount", Amount = 100_000m, Reason = "Giảm giá", ExpectedDate = FolioRig.Today, RequestId = "a-1",
        });

        adjusted.Status.Should().BeFalse("tiền dịch vụ còn 400,000 < đền bù 500,000");
        adjusted.Data.ResultCode.Should().Be(FolioRules.CodeCompensationOver, adjusted.Message);
        _rig.Transactions().Should().Be(2);
    }

    [Fact]
    public async Task Loi3_DieuChinhSauDongNgayGiamDichVuDaDenBu_Chan_CaXemTruoc()
    {
        var compensation = SeedCompensation();
        _rig.SetStatus(_rig.Room, (int)EReservationRoomStatus.Checkout);
        var root = _rig.SeedTransaction(_rig.Reservation, _rig.Room, _rig.WaterService, 500_000m, useRoom: _rig.Room, dateSystem: Yesterday);
        _rig.SeedTransaction(_rig.Reservation, _rig.Room, compensation, -500_000m, useRoom: _rig.Room, bindingCode: "COMPENSATION", dateSystem: Yesterday);
        var refund = _rig.SeedPaymentService("HT", 2);

        var preview = await _rig.Request().Service.Adjust(AfterClose(null, true, [Edit(root, 500_000m)]));
        var write = await _rig.Request().Service.Adjust(AfterClose("adj-1", false, [Edit(root, 500_000m)], Balance(2, refund, 500_000m)));

        preview.Status.Should().BeFalse();
        preview.Data.ResultCode.Should().Be(FolioRules.CodeCompensationOver, preview.Message);
        write.Data.ResultCode.Should().Be(FolioRules.CodeCompensationOver, write.Message);
        _rig.Transactions().Should().Be(2);
    }

    // ─────────── Lỗi 4 — S = 0 không được có dòng cân; dòng add thành tiền 0 bị từ chối ───────────

    private AdjustFolioAfterCloseCommand AfterClose(string? requestId, bool preview, FolioAdjustLine[] lines, params FolioAdjustBalanceLine[] balances) => new()
    {
        Preview = preview, ReservationId = _rig.Reservation, ExpectedDate = FolioRig.Today, RequestId = requestId, Reason = "Khách phản ánh giá", Lines = [.. lines], Balances = [.. balances],
    };

    private static FolioAdjustLine Edit(int root, decimal amount) => new() { Kind = "edit", RootId = root, Mode = "amount", Amount = amount };

    private static FolioAdjustBalanceLine Balance(byte kind, int service, decimal amount, int page = 1) => new() { Kind = kind, ServiceId = service, Amount = amount, Page = page };

    private int ClosedRoot(decimal total = 100_000m)
    {
        _rig.SetStatus(_rig.Room, (int)EReservationRoomStatus.Checkout);
        return _rig.SeedTransaction(_rig.Reservation, _rig.Room, _rig.WaterService, total, useRoom: _rig.Room, dateSystem: Yesterday);
    }

    [Fact]
    public async Task Loi4_DongBoSungThanhTien0_BiTuChoi()
    {
        ClosedRoot();
        var refund = _rig.SeedPaymentService("HT", 2);

        var write = await _rig.Request().Service.Adjust(AfterClose("adj-1", false, [new FolioAdjustLine { Kind = "add", ServiceId = _rig.WaterService, Quantity = 1m, Price = 0m }],
            Balance(0, _rig.CardService, 5_000_000m), Balance(2, refund, 5_000_000m)));

        write.Status.Should().BeFalse("dòng 0 đồng + thu rồi hoàn 5 triệu = ca chi không có doanh thu");
        write.Data.ResultCode.Should().Be("AMOUNT_ZERO", write.Message);
        _rig.Transactions().Should().Be(1);
    }

    [Fact]
    public async Task Loi4_ChenhLechBang0_KhongDuocCoDongCan_CaXemTruoc()
    {
        var root = ClosedRoot();
        var refund = _rig.SeedPaymentService("HT", 2);
        FolioAdjustLine[] lines = [Edit(root, 100_000m), new FolioAdjustLine { Kind = "add", ServiceId = _rig.WaterService, Quantity = 5m }];   // −100,000 + 100,000 = 0

        var preview = await _rig.Request().Service.Adjust(AfterClose(null, true, lines, Balance(0, _rig.CardService, 5_000_000m), Balance(2, refund, 5_000_000m)));
        var write = await _rig.Request().Service.Adjust(AfterClose("adj-1", false, lines, Balance(0, _rig.CardService, 5_000_000m), Balance(2, refund, 5_000_000m)));

        preview.Status.Should().BeFalse("S = 0 ⇒ không có dòng cân (R-08-08-16)");
        write.Data.ResultCode.Should().Be(FolioRules.CodeBillNotZero, write.Message);
        _rig.Transactions().Should().Be(1);
    }

    // ─────────── Lỗi 5 — dòng cân mang phòng của dòng được điều chỉnh ───────────

    private async Task<IReadOnlyList<FolioGateIssue>> GateAsync(FolioRequest request, int room)
        => await request.Gate.CheckCheckoutAsync(new FolioCheckoutGateRequest(_rig.Reservation, room, FolioRig.Today.AddDays(2), false, null));

    [Fact]
    public async Task Loi5_GiamKhoanDaThu_HoanTien_DongHoanMangPhong_KhongBaoThuThua()
    {
        var root = _rig.SeedTransaction(_rig.Reservation, _rig.Room, _rig.WaterService, 500_000m, useRoom: _rig.Room, dateSystem: Yesterday);
        _rig.SeedTransaction(_rig.Reservation, _rig.Room, _rig.CardService, -500_000m, useRoom: _rig.Room, nature: 1, paymentKind: 0, dateSystem: Yesterday);
        var refund = _rig.SeedPaymentService("HT", 2);
        var request = _rig.Request();

        var write = await request.Service.Adjust(AfterClose("adj-1", false, [Edit(root, 100_000m)], Balance(2, refund, 100_000m)));

        write.Status.Should().BeTrue(write.Message + request.Errors);
        var rows = await request.RowsAsync();
        rows.Single(x => x.PaymentKind == 2).UseReservationRoomId.Should().Be(_rig.Room);
        (await GateAsync(request, _rig.Room)).Select(x => x.Code).Should().NotContain("LECH_THANH_TOAN_PHONG");
    }

    [Fact]
    public async Task Loi5_NhieuPhong_DongCanTachTheoPhong_VaDaoDauThanhToanGiuPhong()
    {
        var second = _rig.SeedRoom(_rig.Reservation);
        var a = _rig.SeedTransaction(_rig.Reservation, _rig.Room, _rig.WaterService, 100_000m, useRoom: _rig.Room, dateSystem: Yesterday);
        var b = _rig.SeedTransaction(_rig.Reservation, second, _rig.WaterService, 100_000m, useRoom: second, dateSystem: Yesterday);
        var paidA = _rig.SeedTransaction(_rig.Reservation, _rig.Room, _rig.CardService, -100_000m, useRoom: _rig.Room, nature: 1, paymentKind: 0, dateSystem: Yesterday);
        _rig.SeedTransaction(_rig.Reservation, second, _rig.CardService, -100_000m, useRoom: second, nature: 1, paymentKind: 0, dateSystem: Yesterday);
        var refund = _rig.SeedPaymentService("HT", 2);
        var request = _rig.Request();

        var write = await request.Service.Adjust(AfterClose("adj-1", false, [Edit(a, 30_000m), Edit(b, 20_000m)], Balance(2, refund, 50_000m)));

        write.Status.Should().BeTrue(write.Message + request.Errors);
        var refunds = (await request.RowsAsync()).Where(x => x.PaymentKind == 2).Select(x => (x.UseReservationRoomId, x.Total)).ToList();
        refunds.Should().BeEquivalentTo(new[] { ((int?)_rig.Room, 30_000m), ((int?)second, 20_000m) });
        (await GateAsync(request, _rig.Room)).Select(x => x.Code).Should().NotContain("LECH_THANH_TOAN_PHONG");
        (await GateAsync(request, second)).Select(x => x.Code).Should().NotContain("LECH_THANH_TOAN_PHONG");

        var again = _rig.Request();
        var reverse = await again.Service.Adjust(AfterClose("adj-2", false, [new FolioAdjustLine { Kind = "reverse", RootId = paidA }], Balance(0, _rig.CardService, 100_000m)));
        reverse.Status.Should().BeTrue(reverse.Message + again.Errors);
        var added = (await again.RowsAsync()).Where(x => reverse.Data.TransactionIds.Contains(x.Id)).ToList();
        added.Should().HaveCount(2).And.OnlyContain(x => x.UseReservationRoomId == _rig.Room, "dòng đảo và dòng cân thuộc phòng của khoản bị đảo");
    }

    // ─────────── Lỗi 6 — đồng hồ chưa tới ngày hệ thống ───────────

    [Fact]
    public async Task Loi6_NhanPhongTruocNuaDem_NgayHeThongDiTruoc_PhuThuNhanSomVanLietKe()
    {
        _rig.SeedBound(FolioRules.BindingEarlyIn);
        var early = _rig.SeedStay(_rig.Reservation, actualIn: FolioRig.Today.AddDays(-1).AddHours(8));
        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET StatusDateSystem = '2026-11-21' WHERE Id = {early}");
        SetNow(FolioRig.Today.AddDays(-1).AddHours(23));
        var request = _rig.Request(earlyLatePrices: new FakeEarlyLatePriceLookup());

        var preview = await request.Service.RoomChargePreview(new FolioRoomChargePreviewQuery { BindingCode = "EAL_IN", ReservationId = _rig.Reservation });

        preview.Data.Rows.Select(x => x.ReservationRoomId).Should().Contain(early, "giờ nhận thực = đồng hồ thật (20/11), nhận phòng của ngày hệ thống 21/11");
    }

    // ─────────── Lỗi 7 — phí huỷ chỉ một lần cho một phòng ───────────

    [Fact]
    public async Task Loi7_PhiHuyLanHai_TuChoiNeuSoDaGhi_HuyPhiCuThiGhiDuoc()
    {
        _rig.SeedBound("CANCEL_FEE");
        _rig.SetStatus(_rig.Room, (int)EReservationRoomStatus.Booked);
        var request = _rig.Request(FolioRig.Owner);
        FolioCancelFeeRequest Fee(string id, decimal amount) => new(_rig.Reservation, _rig.Room, amount, _rig.Room, 1, FolioRig.Today, id);

        var first = await request.Service.PostCancelFeeAsync(Fee("f-1", 300_000m));
        var second = await request.Service.PostCancelFeeAsync(Fee("f-2", 200_000m));
        var again = await request.Service.PostCancelFeeAsync(Fee("f-1", 300_000m));

        first.Status.Should().BeTrue(first.Message + request.Errors);
        second.Status.Should().BeFalse("phòng đã ghi phí huỷ 300,000 (R-06-11-16)");
        second.Message.Should().Contain("300,000");
        again.Status.Should().BeTrue("gửi lại cùng mã vẫn trả kết quả cũ");
        _rig.Transactions().Should().Be(1);

        var cancel = await request.Service.CancelTransaction(_rig.Cancel("x-1", "Ghi nhầm", first.Data.TransactionIds.Single()));
        cancel.Status.Should().BeTrue(cancel.Message + request.Errors);
        var third = await request.Service.PostCancelFeeAsync(Fee("f-3", 200_000m));
        third.Status.Should().BeTrue(third.Message + request.Errors);
    }

    // ─────────── Lỗi 11 — dấu «Đã thanh toán» / «Công nợ» của phiếu ───────────

    [Fact]
    public void Loi11_DaoKhoanThuChuyenCongNo_DaThanhToanCoDau_CacSoCongKhop()
    {
        var reversedPayment = FolioRules.ReceiptTotals([(0, null, 5_500_000m), (1, (byte?)0, 500_000m), (1, (byte?)2, 5_000_000m)]);
        var reversedDebt = FolioRules.ReceiptTotals([(0, null, 1_000_000m), (1, (byte?)3, 2_000_000m)]);

        reversedPayment.Paid.Should().Be(-5_500_000m, "đảo khoản thu: đã thanh toán ròng âm, không in −4,500,000");
        (reversedPayment.Service - reversedPayment.Paid - reversedPayment.Receivable).Should().Be(reversedPayment.Balance);
        reversedDebt.Receivable.Should().Be(-2_000_000m);
        (reversedDebt.Service - reversedDebt.Paid - reversedDebt.Receivable).Should().Be(reversedDebt.Balance);
    }

    // ─────────── Lỗi 12 — hai request y hệt gửi cùng lúc ───────────

    /// <summary>Kho <c>CommandRequest</c> «thấy muộn»: lần tra ĐẦU trả rỗng (lần gửi kia chưa commit), các lần sau trả thật.</summary>
    private static ICommandRequestRepository LateReplay(ICommandRequestRepository inner)
    {
        var calls = 0;
        var mock = new Mock<ICommandRequestRepository>();
        mock.Setup(x => x.GetByRequestIdAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns((string id, CancellationToken ct) => calls++ == 0 ? Task.FromResult<CommandRequest?>(null) : inner.GetByRequestIdAsync(id, ct));
        mock.Setup(x => x.AddAsync(It.IsAny<CommandRequest>(), It.IsAny<CancellationToken>())).Returns((CommandRequest row, CancellationToken ct) => inner.AddAsync(row, ct));
        mock.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).Returns((CancellationToken ct) => inner.SaveChangesAsync(ct));
        return mock.Object;
    }

    [Fact]
    public async Task Loi12_LanGuiThuHaiChayKhiLanDauVuaCommit_TraKetQuaLanDau()
    {
        var request = _rig.Request(FolioRig.Owner);
        var service = await _rig.PostAsync(request, _rig.WaterService, 1m, "svc");
        var first = await request.Service.CancelTransaction(_rig.Cancel("x-1", "Ghi nhầm", service));
        first.Status.Should().BeTrue(first.Message + request.Errors);
        var late = _rig.Request(FolioRig.Owner, wrapCommandRequests: LateReplay);

        var second = await late.Service.CancelTransaction(_rig.Cancel("x-1", "Ghi nhầm", service));

        second.Status.Should().BeTrue("lần gửi thứ hai trả đúng kết quả lần đầu, không báo lỗi: " + second.Message + late.Errors);
        second.Data.IsDuplicate.Should().BeTrue();
        _rig.Transactions().Should().Be(2);
    }

    // ─────────── Review 2026-12-12 — đơn có đền bù ⇒ Huỷ / Điều chỉnh một phần lấy khoá Reservation ĐỘC QUYỀN (R-08-04-45, R-08-04-24) ───────────

    private string ReservationLock(char mode) => $"reservation:{_rig.Reservation}:{mode}:tx=True";

    /// <summary>Đơn có dịch vụ 500,000 + đền bù 500,000 và THÊM một dịch vụ 500,000 nữa (huỷ / giảm dòng này không làm đền bù vượt dịch vụ còn lại).</summary>
    private async Task<(FolioRequest Request, int Spare)> CompensatedWithSpareServiceAsync()
    {
        var (request, _, _) = await CompensatedAsync();
        var spare = await _rig.PostAsync(request, _rig.WaterService, 25m, "svc-2");
        request.Journal.Clear();
        return (request, spare);
    }

    private AdjustFolioPartialCommand AdjustPartial(string requestId, int id) => new()
    {
        ReservationId = _rig.Reservation, TransactionIds = [id], Mode = "amount", Amount = 100_000m, Reason = "Giảm giá", ExpectedDate = FolioRig.Today, RequestId = requestId,
    };

    [Fact]
    public async Task DuaLuong_HuyDichVuKhiDonCoDenBu_XinKhoaReservationDocQuyen()
    {
        var (request, spare) = await CompensatedWithSpareServiceAsync();

        var cancelled = await request.Service.CancelTransaction(_rig.Cancel("x-lock", "Ghi nhầm", spare));

        cancelled.Status.Should().BeTrue(cancelled.Message + request.Errors);
        request.Journal.Should().Contain(ReservationLock('X'), "hai lệnh huỷ dịch vụ đồng thời không được cộng lại làm đền bù vượt dịch vụ").And.NotContain(ReservationLock('S'));
    }

    [Fact]
    public async Task DuaLuong_DieuChinhMotPhanKhiDonCoDenBu_XinKhoaReservationDocQuyen()
    {
        var (request, spare) = await CompensatedWithSpareServiceAsync();

        var adjusted = await request.Service.AdjustPartial(AdjustPartial("a-lock", spare));

        adjusted.Status.Should().BeTrue(adjusted.Message + request.Errors);
        request.Journal.Should().Contain(ReservationLock('X')).And.NotContain(ReservationLock('S'));
    }

    [Fact]
    public async Task DuaLuong_DonKhongCoDenBu_HuyVaDieuChinhVanKhoaChiaSe_KhongLamChamBillThuong()
    {
        var request = _rig.Request(FolioRig.Owner);
        var first = await _rig.PostAsync(request, _rig.WaterService, 25m, "svc-1");
        var second = await _rig.PostAsync(request, _rig.WaterService, 25m, "svc-2");
        request.Journal.Clear();

        var adjusted = await request.Service.AdjustPartial(AdjustPartial("a-s", first));
        var cancelled = await request.Service.CancelTransaction(_rig.Cancel("x-s", "Ghi nhầm", second));

        (adjusted.Status && cancelled.Status).Should().BeTrue(adjusted.Message + cancelled.Message + request.Errors);
        request.Journal.Should().Contain(ReservationLock('S')).And.NotContain(ReservationLock('X'));
    }

    [Fact]
    public async Task DuaLuong_DenBuDaHuy_KhongTinhLaDenBuHieuLuc_KhoaChiaSe()
    {
        var (request, service, compensation) = await CompensatedAsync();
        (await request.Service.CancelTransaction(_rig.Cancel("x-both", "Ghi nhầm", service, compensation))).Status.Should().BeTrue(request.Errors);
        var other = await _rig.PostAsync(request, _rig.WaterService, 1m, "svc-3");
        request.Journal.Clear();

        var cancelled = await request.Service.CancelTransaction(_rig.Cancel("x-after", "Ghi nhầm", other));

        cancelled.Status.Should().BeTrue(cancelled.Message + request.Errors);
        request.Journal.Should().Contain(ReservationLock('S')).And.NotContain(ReservationLock('X'), "dòng đền bù đã huỷ (trang 100) không còn hiệu lực");
    }

    [Fact]
    public async Task DuaLuong_DenBuVuaGhiGiuaLucDocVaLucDuocKhoa_KhoaChiaSeKhongDu_ERR_STATE_KhongGhiGi()
    {
        var compensationService = SeedCompensation();
        var request = _rig.Request(FolioRig.Owner);
        var service = await _rig.PostAsync(request, _rig.WaterService, 25m, "svc-1");
        var parked = _rig.SeedTransaction(_rig.Reservation, _rig.Room, compensationService, -500_000m, useRoom: _rig.Room, bindingCode: "COMPENSATION", page: FolioRules.CancelledPage);   // chưa hiệu lực lúc đọc trước khoá
        request.Journal.Clear();
        request.Locks.OnRoomsLock = _ => request.Db.Database.ExecuteSql($"UPDATE \"Transaction\" SET Page = 1 WHERE Id = {parked}");   // lệnh ghi đền bù khác commit ngay trước khi khoá được cấp
        var rowsBefore = _rig.Transactions();

        var cancelled = await request.Service.CancelTransaction(_rig.Cancel("x-race", "Ghi nhầm", service));

        cancelled.Status.Should().BeFalse();
        cancelled.Data.ResultCode.Should().Be("ERR-STATE", cancelled.Message);
        request.Journal.Should().Contain(ReservationLock('S'));
        _rig.Transactions().Should().Be(rowsBefore, "không ghi gì");
    }
}
