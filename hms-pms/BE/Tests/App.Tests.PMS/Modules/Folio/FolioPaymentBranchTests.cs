using App.Modules.PMS.Application.Command;

namespace App.Tests.PMS.Modules.Folio;

/// <summary>
/// HÀNH VI các nhánh tiền còn lại của K15 / K13 (vòng sửa nhỏ #31): trần Receivable theo BILL, đối tác của công nợ (mặc định Khách lẻ · khác khách sạn), trần hoàn tiền, cảnh báo trùng mã tham chiếu rồi «Vẫn ghi», ca chờ duyệt đóng chặn tiền mặt, đơn không còn phòng mở chặn đền bù / giảm giá.
/// Mỗi nhánh có ĐỘT BIẾN (bỏ kiểm ⇒ đỏ) — xem báo cáo vòng sửa nhỏ.
/// </summary>
public sealed class FolioPaymentBranchTests : IDisposable
{
    private readonly FolioRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private int PaymentService(string code, byte kind, bool cash = false)
    {
        var type = _rig.Base.SeedRaw("ServiceType", ("HotelId", 1), ("Code", "K" + code), ("Name", "Loại " + code), ("Nature", 1), ("RequireRoom", 0), ("PaymentKind", kind), ("Status", 1), ("CreatedDate", "2026-01-01 00:00:00"), ("CreatedUser", 0));
        return _rig.SeedService(type, code, "Phương thức " + code, isCash: cash);
    }

    private int SetPartner(bool isDefault, int hotelId = 1)
    {
        var group = _rig.Base.SeedRaw("PartnerGroup", ("HotelId", hotelId), ("Code", "G" + hotelId + isDefault), ("Name", "Nhóm " + hotelId + isDefault), ("Status", 1), ("CreatedDate", "2026-01-01 00:00:00"), ("CreatedUser", 0));
        var partner = _rig.Base.SeedRaw("Partner", ("HotelId", hotelId), ("PartnerGroupId", group), ("Code", "C" + hotelId + isDefault), ("Name", "Công ty " + hotelId + isDefault), ("IsDefault", isDefault ? 1 : 0), ("Status", 1), ("CreatedDate", "2026-01-01 00:00:00"), ("CreatedUser", 0));
        _rig.Base.Execute($"UPDATE \"Reservation\" SET PartnerId = {partner} WHERE Id = {_rig.Reservation}");
        return partner;
    }

    [Fact]
    public async Task CongNo_VuotSoKhachConNoCuaBill_RECEIVABLE_CAP_VaGhiDuocDungSoNo()
    {
        var receivable = PaymentService("CN", 3);
        SetPartner(isDefault: false);
        var request = _rig.Request(FolioRig.Owner);
        await _rig.PostAsync(request, _rig.WaterService, 2m, "svc");   // nợ 40,000

        var tooMuch = await request.Service.PostPayment(_rig.Payment(receivable, 50_000m, kind: 3, requestId: "r-1"));
        await _rig.AssertRejectedAsync(request, tooMuch, "RECEIVABLE_CAP", 1);
        tooMuch.Message.Should().Contain("40,000");
        var exact = await request.Service.PostPayment(_rig.Payment(receivable, 40_000m, kind: 3, requestId: "r-2"));
        var again = await request.Service.PostPayment(_rig.Payment(receivable, 1m, kind: 3, requestId: "r-3"));

        exact.Status.Should().BeTrue(exact.Message + request.Errors);
        exact.Data.BillBalance.Should().Be(0m);
        var row = (await request.RowsAsync()).Single(x => x.PaymentKind == 3);
        (row.Total, row.IsCash, row.Nature).Should().Be((-40_000m, false, (byte)1));
        again.Data.ResultCode.Should().Be("RECEIVABLE_CAP", "bill đã về 0 ⇒ không còn số khách nợ");
    }

    [Fact]
    public async Task CongNo_DoiTacMacDinhKhachLe_PARTNER_DEFAULT_KhacKhachSan_PARTNER_HOTEL_MISMATCH()
    {
        var receivable = PaymentService("CN", 3);
        var request = _rig.Request(FolioRig.Owner);
        await _rig.PostAsync(request, _rig.WaterService, 2m, "svc");

        var byDefault = await request.Service.PostPayment(_rig.Payment(receivable, 10_000m, kind: 3, requestId: "r-1"));   // đối tác của đơn = Khách lẻ mặc định
        SetPartner(isDefault: false, hotelId: 2);
        var otherHotel = await request.Service.PostPayment(_rig.Payment(receivable, 10_000m, kind: 3, requestId: "r-2"));

        await _rig.AssertRejectedAsync(request, byDefault, "PARTNER_DEFAULT", 1);
        byDefault.Message.Should().Contain("Khách lẻ");
        await _rig.AssertRejectedAsync(request, otherHotel, "PARTNER_HOTEL_MISMATCH", 1);
    }

    [Fact]
    public async Task HoanTien_VuotSoKhachDangThua_REFUND_CAP_VaGhiDuocDungSoThua()
    {
        var refund = PaymentService("HT", 2);
        var request = _rig.Request(FolioRig.Owner);
        (await request.Service.PostPayment(_rig.Payment(_rig.CardService, 100_000m, requestId: "p"))).Status.Should().BeTrue();

        var tooMuch = await request.Service.PostPayment(_rig.Payment(refund, 150_000m, kind: 2, requestId: "h-1"));
        await _rig.AssertRejectedAsync(request, tooMuch, "REFUND_CAP", 1);
        tooMuch.Message.Should().Contain("100,000");
        var exact = await request.Service.PostPayment(_rig.Payment(refund, 100_000m, kind: 2, requestId: "h-2"));

        exact.Status.Should().BeTrue(exact.Message + request.Errors);
        exact.Data.BillBalance.Should().Be(0m);
        (await request.RowsAsync()).Single(x => x.PaymentKind == 2).Total.Should().Be(100_000m, "hoàn tiền mang dấu DƯƠNG");
    }

    [Fact]
    public async Task MaThamChieuTrung_CanhBaoMem_RoiXacNhanVanGhi()
    {
        var request = _rig.Request(FolioRig.Owner);
        (await request.Service.PostPayment(_rig.Payment(_rig.CardService, 10_000m, paymentRef: "TX-1", requestId: "p-1"))).Status.Should().BeTrue();

        var warned = await request.Service.PostPayment(_rig.Payment(_rig.CardService, 5_000m, paymentRef: "TX-1", requestId: "p-2"));
        await _rig.AssertRejectedAsync(request, warned, "WARN_DUP_PAYMENTREF", 1);
        warned.Message.Should().Contain("TX-1").And.Contain("21/11/2026");
        var confirm = _rig.Payment(_rig.CardService, 5_000m, paymentRef: "TX-1", requestId: "p-2");
        confirm.ConfirmDuplicateRef = true;
        var confirmed = await request.Service.PostPayment(confirm);

        confirmed.Status.Should().BeTrue(confirmed.Message + request.Errors);
        _rig.Transactions().Should().Be(2);
        var different = await request.Service.PostPayment(_rig.Payment(_rig.CardService, 1_000m, paymentRef: "TX-2", requestId: "p-3"));
        different.Status.Should().BeTrue("mã khác không bị cảnh báo");
        _rig.Requests().Should().Be(3, "cảnh báo mềm KHÔNG lưu theo RequestId nên «Vẫn ghi» dùng lại cùng RequestId");
    }

    [Fact]
    public async Task CaChoDuyetDong_ChanTienMat_CA_CHO_DUYET_NhungChuyenKhoanVanGhiKhongGanCa()
    {
        var shiftId = await _rig.Shift.OpenAsync(FolioRig.Owner, 1_000_000m);
        _rig.Base.Execute($"UPDATE \"Shift\" SET Status = 2 WHERE Id = {shiftId}");   // PendingClose
        var request = _rig.Request(FolioRig.Owner);

        var cash = await request.Service.PostPayment(_rig.Payment(_rig.CashService, 100_000m, requestId: "c-1"));
        var card = await request.Service.PostPayment(_rig.Payment(_rig.CardService, 100_000m, requestId: "c-2"));

        await _rig.AssertRejectedAsync(request, cash, "CA_CHO_DUYET", 1);   // chỉ dòng chuyển khoản đã ghi
        card.Status.Should().BeTrue(card.Message + request.Errors);
        (await request.RowsAsync()).Single().ShiftId.Should().BeNull("ca chờ duyệt đóng không còn nhận giao dịch mới");
    }

    [Fact]
    public async Task DonKhongConPhongMo_ChanDenBuVaGiamGia_NO_OPEN_ROOM()
    {
        _rig.SeedService(_rig.RevenueType, "DENBU", "Đền bù", net: true, binding: "COMPENSATION");
        var discount = _rig.SeedService(_rig.RevenueType, "GG", "Giảm giá", net: true, discount: true);
        var request = _rig.Request(FolioRig.Owner);
        await _rig.PostAsync(request, _rig.WaterService, 2m, "svc");
        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET Status = 4 WHERE ReservationId = {_rig.Reservation}");

        var compensation = await request.Service.PostCompensation(new PostFolioCompensationCommand
        {
            ReservationId = _rig.Reservation, UseReservationRoomId = _rig.Room, FolioReservationRoomId = _rig.Room, Page = 1, Amount = 1_000m, Reason = "Vỡ ly", ExpectedDate = FolioRig.Today, RequestId = "c-1",
        });
        var discounted = await request.Service.PostDiscount(new PostFolioDiscountCommand
        {
            ReservationId = _rig.Reservation, ServiceId = discount, FolioReservationRoomId = _rig.Room, Page = 1, IsPercent = false, Amount = 1_000m, Reason = "Giảm", ExpectedDate = FolioRig.Today, RequestId = "d-1",
        });

        await _rig.AssertRejectedAsync(request, compensation, "NO_OPEN_ROOM", 1);
        await _rig.AssertRejectedAsync(request, discounted, "NO_OPEN_ROOM", 1);
        compensation.Message.Should().Contain("Điều chỉnh sau Check-out");
    }
}
