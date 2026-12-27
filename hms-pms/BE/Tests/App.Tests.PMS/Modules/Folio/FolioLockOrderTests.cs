using App.Modules.PMS.Application.Command;
using App.Tests.PMS.Modules.Complaint;
namespace App.Tests.PMS.Modules.Folio;

/// <summary>
/// Test NỐI DÂY khoá TX-05 / TX-07 (bài học #3 — có ĐỘT BIẾN chứng minh): thứ tự khoá cố định <c>TimeSystem</c> (chia sẻ) → <c>Reservation</c> (độc quyền cho mọi lệnh ghi tiền — A-238) → <c>Shift</c> chia sẻ của người ghi → giao dịch gốc theo <c>Id</c> tăng dần, mọi khoá TRONG giao dịch (R-08-02-20, R-08-04-24);
/// lệch ngày hệ thống ⇒ <c>ERR-DAY</c> KHÔNG ghi và KHÔNG lưu theo <c>RequestId</c>; quá hạn khoá hoặc bế tắc 1205 ⇒ <c>ERR-BUSY</c> không lưu.
/// </summary>
public sealed class FolioLockOrderTests : IDisposable
{
    private readonly FolioRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task GhiTienMat_KhoaTheoThuTu_ThoiGian_Don_Ca_TrongGiaoDich()
    {
        var shiftId = await _rig.Shift.OpenAsync(FolioRig.Owner, 1_000_000m);
        var request = _rig.Request(FolioRig.Owner);

        (await request.Service.PostPayment(_rig.Payment(_rig.CashService, 100_000m))).Status.Should().BeTrue(request.Errors);

        request.Journal.Should().HaveCount(3);
        request.Journal[0].Should().StartWith("time:").And.EndWith("tx=True");
        request.Journal[1].Should().Be($"reservation:{_rig.Reservation}:X:tx=True", "thu tiền cũng thêm dòng rồi đọc lại cả bill ⇒ khoá chia sẻ là bế tắc khi hai quầy cùng ghi một đơn (A-238)");
        request.Journal[2].Should().Be($"shift:{shiftId}:S:tx=True");
    }

    [Fact]
    public async Task Huy_KhoaDonDocQuyenKhiCoRefund_RoiGiaoDichGocTangDan_SauCa()
    {
        var shiftId = await _rig.Shift.OpenAsync(FolioRig.Owner, 1_000_000m);
        var refundType = _rig.Base.SeedRaw("ServiceType", ("HotelId", 1), ("Code", "HT"), ("Name", "Hoàn tiền"), ("Nature", 1), ("RequireRoom", 0), ("PaymentKind", 2), ("Status", 1), ("CreatedDate", "2026-01-01 00:00:00"), ("CreatedUser", 0));
        var refund = _rig.Base.SeedRaw("Service", ("HotelId", 1), ("ServiceTypeId", refundType), ("Code", "HTTM"), ("Name", "Hoàn tiền mặt"), ("Price", "0.0"), ("TaxRate", "0.0"), ("ServiceCharge", "0.0"), ("IsNET", 0), ("BillType", 0),
            ("IsAllowEditPrice", 0), ("IsDiscountTrans", 0), ("IsCash", 1), ("RequirePaymentRef", 0), ("Status", 1), ("CreatedDate", "2026-01-01 00:00:00"), ("CreatedUser", 0));
        var seed = _rig.Request(FolioRig.Owner);
        (await seed.Service.PostPayment(_rig.Payment(_rig.CashService, 300_000m, requestId: "p1"))).Status.Should().BeTrue();
        var refunded = await seed.Service.PostPayment(_rig.Payment(refund, 100_000m, kind: 2, requestId: "p2"));
        refunded.Status.Should().BeTrue(refunded.Message);
        var request = _rig.Request(FolioRig.Owner);

        var response = await request.Service.CancelTransaction(_rig.Cancel("c1", "Sai", refunded.Data.TransactionIds.Single()));

        response.Status.Should().BeTrue(response.Message + request.Errors);
        request.Journal[0].Should().StartWith("time:");
        request.Journal[1].Should().Be($"reservation:{_rig.Reservation}:X:tx=True");   // Refund ⇒ ĐỘC QUYỀN ngay từ đầu (R-08-04-24)
        request.Journal[2].Should().Be($"shift:{shiftId}:S:tx=True");
        request.Journal[3].Should().StartWith("transactions:").And.EndWith("tx=True");
    }

    [Fact]
    public async Task Refund_KhoaDonDocQuyen_RoiMoiDocSoDu_TranTheoBill()
    {
        await _rig.Shift.OpenAsync(FolioRig.Owner, 1_000_000m);
        var refundType = _rig.Base.SeedRaw("ServiceType", ("HotelId", 1), ("Code", "HT"), ("Name", "Hoàn tiền"), ("Nature", 1), ("RequireRoom", 0), ("PaymentKind", 2), ("Status", 1), ("CreatedDate", "2026-01-01 00:00:00"), ("CreatedUser", 0));
        var refund = _rig.Base.SeedRaw("Service", ("HotelId", 1), ("ServiceTypeId", refundType), ("Code", "HTCK"), ("Name", "Hoàn chuyển khoản"), ("Price", "0.0"), ("TaxRate", "0.0"), ("ServiceCharge", "0.0"), ("IsNET", 0), ("BillType", 0),
            ("IsAllowEditPrice", 0), ("IsDiscountTrans", 0), ("IsCash", 0), ("RequirePaymentRef", 0), ("Status", 1), ("CreatedDate", "2026-01-01 00:00:00"), ("CreatedUser", 0));
        var request = _rig.Request(FolioRig.Owner);
        (await request.Service.PostPayment(_rig.Payment(_rig.CardService, 100_000m, requestId: "p1"))).Status.Should().BeTrue();

        var tooMuch = await request.Service.PostPayment(_rig.Payment(refund, 150_000m, kind: 2, requestId: "p2"));

        tooMuch.Status.Should().BeFalse();
        tooMuch.Data.ResultCode.Should().Be("REFUND_CAP");
        tooMuch.Message.Should().Contain("100.000");
        request.Journal.Should().Contain($"reservation:{_rig.Reservation}:X:tx=True");
        _rig.Transactions().Should().Be(1);
    }

    [Fact]
    public async Task LechNgayHeThong_ErrDay_KhongGhi_KhongLuuRequestId()
    {
        var request = _rig.Request(FolioRig.Owner, systemDate: FolioRig.Today.AddDays(1));

        var response = await request.Service.PostPayment(_rig.Payment(_rig.CardService, 100_000m));

        response.Status.Should().BeFalse();
        response.Data.ResultCode.Should().Be("ERR-DAY");
        _rig.Transactions().Should().Be(0);
        _rig.Requests().Should().Be(0);
    }

    [Fact]
    public async Task BeTac1205_ErrBusy_KhongGhi_KhongLuu_BamLaiGhiDuoc()
    {
        var request = _rig.Request(FolioRig.Owner);
        request.Locks.OnRoomsLock = _ => throw new FakeDeadlockException();

        var busy = await request.Service.PostPayment(_rig.Payment(_rig.CardService, 100_000m));

        busy.Status.Should().BeFalse();
        busy.Data.ResultCode.Should().Be("ERR-BUSY", "CSDL đã hoàn tác hết ⇒ báo đang bận để bấm lại, không báo lỗi chung chung (A-238)");
        _rig.Transactions().Should().Be(0);
        _rig.Requests().Should().Be(0);

        var retry = await _rig.Request(FolioRig.Owner).Service.PostPayment(_rig.Payment(_rig.CardService, 100_000m));
        retry.Status.Should().BeTrue(retry.Message);
        _rig.Transactions().Should().Be(1);
    }

    [Fact]
    public async Task BeTac1205_XoaThongTinKhach_ErrBusy()
    {
        var request = _rig.Request(FolioRig.Owner);
        request.Locks.OnReservationLock = _ => throw new FakeDeadlockException();

        var busy = await request.Service.ClearPageInfo(new ClearFolioPageInfoCommand { ReservationId = _rig.Reservation, Reason = "Hết hạn" });

        busy.Status.Should().BeFalse();
        busy.Message.Should().Be("Hệ thống đang bận, thử lại sau ít phút", "nạn nhân bế tắc phải bấm lại được, không báo lỗi chung (A-238)");
    }

    [Fact]
    public async Task QuaHanKhoaTimeSystem_ErrBusy_KhongGhi_KhongLuuRequestId()
    {
        var request = _rig.Request(FolioRig.Owner);
        request.Locks.TimeoutOnSystemDate = true;

        var response = await request.Service.PostPayment(_rig.Payment(_rig.CardService, 100_000m));

        response.Status.Should().BeFalse();
        response.Data.ResultCode.Should().Be("ERR-BUSY");
        _rig.Transactions().Should().Be(0);
        _rig.Requests().Should().Be(0);
    }
}
