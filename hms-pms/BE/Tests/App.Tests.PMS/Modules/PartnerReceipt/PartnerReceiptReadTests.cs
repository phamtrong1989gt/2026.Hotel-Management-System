using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using FluentAssertions;

namespace App.Tests.PMS.Modules.PartnerReceipt;

/// <summary>
/// Đọc của F-08-11: M1 (đối tác có công nợ khác 0, kể cả Ngừng sử dụng; lọc Mã / Tên; sắp công nợ giảm dần; chỉ khách sạn đã chọn), M2 (KPI, CanReceive), M3 (dịch vụ chọn được), M6, VW-20 (R-08-11-43…46).
/// </summary>
public sealed class PartnerReceiptReadTests : IDisposable
{
    private readonly PartnerReceiptRig _rig = new();

    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task DanhSach_ChiDoiTacConNo_KeCaNgung_SapCongNoGiam_LocMa()
    {
        var stopped = _rig.SeedPartner("C0500", "Công ty Ngừng", active: false);
        _rig.SeedReceivable(_rig.SeedOrder(_rig.PartnerA, "A1"), 80m, PartnerReceiptRig.Today.AddDays(-3));
        _rig.SeedReceivable(_rig.SeedOrder(stopped, "S1"), 400m, PartnerReceiptRig.Today.AddDays(-100));
        var paid = _rig.SeedReceivable(_rig.SeedOrder(_rig.PartnerB, "B1"), 50m, PartnerReceiptRig.Today);
        (await _rig.Request().Service.Create(_rig.Create(_rig.PartnerB, 50m, "pb", null, null, (paid, 50m)))).Status.Should().BeTrue();
        _rig.SeedReceivable(_rig.SeedOrder(_rig.PartnerOther, "H2", hotelId: 2), 999m, PartnerReceiptRig.Today, hotelId: 2);

        var all = await _rig.Request().Service.SearchPagedAsync(new PartnerDebtSearchPagedCommand());
        var filtered = await _rig.Request().Service.SearchPagedAsync(new PartnerDebtSearchPagedCommand { Code = "c0123" });

        all.Data.Select(x => (x.Id, x.Debt)).Should().Equal((stopped, 400m), (_rig.PartnerA, 80m));   // B hết nợ không hiện; khách sạn 2 không hiện
        all.Total.Should().Be(2);
        all.Data[0].Status.Should().BeFalse("Ngừng sử dụng mà còn nợ vẫn hiện (R-08-11-5)");
        all.Data[0].AgeOver90.Should().Be(400m);
        filtered.Data.Select(x => x.Id).Should().Equal(_rig.PartnerA);
    }

    [Fact]
    public async Task HopCongNo_CanReceive_TheoKhachLeVaCongNo_DoiTacKhachSanKhac_TuChoi()
    {
        _rig.SeedReceivable(_rig.SeedOrder(_rig.PartnerA, "A1"), 80m, PartnerReceiptRig.Today);

        var a = await _rig.Request().Service.GetPartnerDebt(_rig.PartnerA);
        var b = await _rig.Request().Service.GetPartnerDebt(_rig.PartnerB);
        var other = await _rig.Request().Service.GetPartnerDebt(_rig.PartnerOther);

        a.Data.CanReceive.Should().BeTrue();
        a.Data.SystemDate.Should().Be(PartnerReceiptRig.Today);
        b.Data.CanReceive.Should().BeFalse("công nợ 0 ⇒ nút Thu công nợ khoá (R-08-11-41)");
        other.Status.Should().BeFalse();
    }

    [Fact]
    public async Task NguCanhLapPhieu_ChiDichVuPaymentKhongTienMat_DangDung()
    {
        _rig.SeedReceivable(_rig.SeedOrder(_rig.PartnerA, "A1"), 80m, PartnerReceiptRig.Today);

        var context = await _rig.Request().Service.GetCreateContext(_rig.PartnerA);

        context.Data.Services.Select(x => x.Id).Should().BeEquivalentTo([_rig.TransferService, _rig.RefService]);   // không Tiền mặt, không Đặt cọc / Công nợ (R-08-11-15)
        context.Data.Services.Single(x => x.Id == _rig.RefService).RequirePaymentRef.Should().BeTrue();
        context.Data.Receivables.Should().ContainSingle().Which.Outstanding.Should().Be(80m);
        context.Data.SystemDate.Should().Be(PartnerReceiptRig.Today);
    }

    [Fact]
    public async Task ChiTietPhieu_DongPhanBo_DuChuaPhanBo()
    {
        var tx = _rig.SeedReceivable(_rig.SeedOrder(_rig.PartnerA, "BK-77"), 100m, PartnerReceiptRig.Today.AddDays(-2));
        var created = await _rig.Request().Service.Create(_rig.Create(_rig.PartnerA, 90m, "d1", null, null, (tx, 70m)));

        var detail = await _rig.Request().Service.GetById(created.Data.ReceiptId);

        detail.Data.Allocations.Should().ContainSingle().Which.BookingReference.Should().Be("BK-77");
        detail.Data.AllocatedAmount.Should().Be(70m);
        detail.Data.Unallocated.Should().Be(20m);
        detail.Data.PartnerCode.Should().Be("C0123");
    }

    [Fact]
    public async Task Vw20_KiemThamSo_AsOfDate_LocDon()
    {
        var order1 = _rig.SeedOrder(_rig.PartnerA, "A1");
        var order2 = _rig.SeedOrder(_rig.PartnerA, "A2");
        _rig.SeedReceivable(order1, 100m, PartnerReceiptRig.Today.AddDays(-10));
        _rig.SeedReceivable(order2, 50m, PartnerReceiptRig.Today);
        var view = _rig.Request().DebtView;

        (await view.GetAsync(new PartnerDebtViewQuery(_rig.PartnerA, ReservationIds: []))).ErrorMessage.Should().Be("Danh sách đơn không được rỗng");
        (await view.GetAsync(new PartnerDebtViewQuery(_rig.PartnerA, ReservationIds: Enumerable.Range(1, 101).ToList()))).ErrorMessage.Should().Be("Danh sách đơn tối đa 100 mã");
        (await view.GetAsync(new PartnerDebtViewQuery(_rig.PartnerA, FromDate: PartnerReceiptRig.Today, ToDate: PartnerReceiptRig.Today.AddDays(-1)))).ErrorMessage.Should().Be("Từ ngày không được lớn hơn đến ngày");
        (await view.GetAsync(new PartnerDebtViewQuery(_rig.PartnerA, FromDate: PartnerReceiptRig.Today.AddDays(-366), ToDate: PartnerReceiptRig.Today))).ErrorMessage.Should().Be("Khoảng ngày tối đa là 366 ngày, hai đầu tính cả");

        var past = await view.GetAsync(new PartnerDebtViewQuery(_rig.PartnerA, AsOfDate: PartnerReceiptRig.Today.AddDays(-1)));
        var future = await view.GetAsync(new PartnerDebtViewQuery(_rig.PartnerA, AsOfDate: PartnerReceiptRig.Today.AddDays(30), ReservationIds: [order2, order2]));

        past.Ledger!.Debt.Should().Be(100m);
        future.Ledger!.Debt.Should().Be(150m, "AsOfDate sau ngày hệ thống ⇒ ngày hệ thống (R-08-11-44)");
        future.Lines.Select(x => x.ReservationId).Should().Equal(order2);   // lọc đơn chỉ thu hẹp dòng, không đổi công nợ (R-08-11-45)
    }
}
