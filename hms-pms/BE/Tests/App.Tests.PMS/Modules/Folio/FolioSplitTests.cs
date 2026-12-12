using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using PTCore.Common;
using Entity = App.Modules.PMS.Domain.Transaction;

namespace App.Tests.PMS.Modules.Folio;

/// <summary>
/// «Chia cho các phòng» (F-08-05 R-08-05-27…36): tách MỘT phiếu Thanh toán / Đặt cọc thành nhiều phần ở các bill khác. Sổ chỉ ghi thêm; phần giữ ngày, ca, hình thức, mã tham chiếu;
/// tổng số dư đơn, thu / chi của ca và số đếm niêm phong không đổi.
/// </summary>
public sealed class FolioSplitTests : IDisposable
{
    private readonly FolioRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private SplitFolioPaymentCommand Split(string requestId, int id, params (int Folio, int Page, decimal Amount)[] parts) => new()
    {
        ReservationId = _rig.Reservation, TransactionId = id, Parts = [.. parts.Select(x => new SplitFolioPart { FolioKey = x.Folio, Page = x.Page, Amount = x.Amount })],
        ExpectedDate = FolioRig.Today, RequestId = requestId,
    };

    private static async Task<Entity> RowAsync(FolioRequest request, int id) => (await request.RowsAsync()).Single(x => x.Id == id);

    private async Task<int> PayAsync(FolioRequest request, decimal amount, int service = 0, byte kind = 0, string requestId = "pay", string? paymentRef = null)
    {
        var response = await request.Service.PostPayment(_rig.Payment(service == 0 ? _rig.CardService : service, amount, kind: kind, requestId: requestId, folioRoom: null, paymentRef: paymentRef));
        response.Status.Should().BeTrue(response.Message + request.Errors);
        return response.Data.TransactionIds.Single();
    }

    /// <summary>Số dư từng bill còn dòng hiệu lực: (Folio, trang) → số dư.</summary>
    private async Task<Dictionary<(int?, int), decimal>> BalancesAsync(FolioRequest request)
        => (await request.RowsAsync()).Where(x => x.Page != FolioRules.CancelledPage).GroupBy(x => (x.FolioReservationRoomId, x.Page)).ToDictionary(g => g.Key, g => g.Sum(x => x.Total));

    private long SealCount() => _rig.Base.Count("SELECT COUNT(*) FROM \"Transaction\" WHERE PostMode IS NULL OR PostMode <> 2");

    [Fact]
    public async Task Chia_DatCocChoHaiPhong_PhanConLaiOLaiSoChung_GiuNgayCaMaThamChieu_ThuChiCaKhongDoi()
    {
        var other = _rig.SeedRoom(_rig.Reservation);
        var shift = await _rig.Shift.OpenAsync(FolioRig.Owner, 1_000_000m);
        var request = _rig.Request(FolioRig.Owner);
        await _rig.PostAsync(request, _rig.WaterService, 3m, "s1");
        await _rig.PostAsync(request, _rig.WaterService, 2m, "s2", folioRoom: other);
        var paid = await PayAsync(request, 150_000m, _rig.CashService, requestId: "pay", paymentRef: "PT-1");
        var original = await RowAsync(request, paid);
        var cashBefore = await request.Cash.AggregateAsync(shift);
        var sealBefore = SealCount();

        var response = await request.Service.SplitPayment(Split("sp-1", paid, (_rig.Room, 1, 60_000m), (other, 1, 40_000m)));

        response.Status.Should().BeTrue(response.Message + request.Errors);
        response.Data.CancelledIds.Should().Equal([paid]);
        response.Data.TransactionIds.Should().HaveCount(3, "hai phần chuyển đi + phần còn lại ở sổ chung");
        var rows = await request.RowsAsync();
        var source = rows.Single(x => x.Id == paid);
        (source.Page, source.ReferentType, source.Total).Should().Be((100, FolioRules.ReferentSplit, -150_000m), "phiếu gốc không bị sửa số tiền");
        var reversal = rows.Single(x => x.Id == source.ReferentId);
        (reversal.Page, reversal.ReferentType, reversal.ReferentId, reversal.Total, reversal.PostMode, reversal.ShiftId, reversal.DateSystem)
            .Should().Be((100, FolioRules.ReferentSplit, paid, 150_000m, FolioRules.PostModeSplit, shift, original.DateSystem));

        var parts = rows.Where(x => response.Data.TransactionIds.Contains(x.Id)).OrderBy(x => x.Id).ToList();
        parts.Select(x => (x.FolioReservationRoomId, x.Page, x.Total)).Should().Equal([(_rig.Room, 1, -60_000m), (other, 1, -40_000m), ((int?)null, 1, -50_000m)]);
        foreach (var part in parts)
            (part.DateSystem, part.ShiftId, part.ServiceId, part.IsCash, part.PaymentKind, part.PaymentRef, part.ReferentType, part.ReferentId, part.HasRealCash, part.Quantity, part.Price)
                .Should().Be((original.DateSystem, original.ShiftId, original.ServiceId, true, original.PaymentKind, "PT-1", (byte)3, paid, true, 1m, part.Total));

        var balances = await BalancesAsync(request);
        balances[(_rig.Room, 1)].Should().Be(0);
        balances[(other, 1)].Should().Be(0);
        balances[(null, 1)].Should().Be(-50_000m);
        var cashAfter = await request.Cash.AggregateAsync(shift);
        (cashAfter.CashIn, cashAfter.CashOut, cashAfter.Reversals.RealCount).Should().Be((cashBefore.CashIn, cashBefore.CashOut, cashBefore.Reversals.RealCount), "chia KHÔNG phải tiền vào / ra");
        SealCount().Should().Be(sealBefore, "niêm phong ngày không đếm dòng do lệnh chia sinh ra");
        (await request.Service.GetTransaction(paid)).Data.ReplacedById.Should().NotBeNull("mở phiếu gốc thấy phần đã thay");
        _rig.Base.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action = 'SplitPayment'").Should().Be(1);
    }

    [Fact]
    public async Task Chia_HetSoTien_KhongConPhanOLai_VaChiaTiepMotPhan_SoDuVaSoDemDung()
    {
        var other = _rig.SeedRoom(_rig.Reservation);
        var request = _rig.Request(FolioRig.Owner);
        var paid = await PayAsync(request, 100_000m, kind: 0);
        var sealBefore = SealCount();

        var first = await request.Service.SplitPayment(Split("a", paid, (_rig.Room, 1, 60_000m), (other, 1, 40_000m)));
        first.Status.Should().BeTrue(first.Message + request.Errors);
        first.Data.TransactionIds.Should().HaveCount(2);

        var again = await request.Service.SplitPayment(Split("b", first.Data.TransactionIds[0], (other, 1, 25_000m)));
        again.Status.Should().BeTrue(again.Message + request.Errors);

        var balances = await BalancesAsync(request);
        (balances[(_rig.Room, 1)], balances[(other, 1)]).Should().Be((-35_000m, -65_000m));
        (await request.RowsAsync()).Sum(x => x.Total).Should().Be(-100_000m, "tổng mọi dòng (kể cả trang 100) đúng bằng tiền đã thu");
        SealCount().Should().Be(sealBefore);
    }

    [Fact]
    public async Task Chia_PhanHuyTrongNgay_SoDuTroVeDung()
    {
        var request = _rig.Request(FolioRig.Owner);
        var paid = await PayAsync(request, 100_000m);
        var split = await request.Service.SplitPayment(Split("a", paid, (_rig.Room, 1, 60_000m)));
        split.Status.Should().BeTrue(split.Message + request.Errors);

        var cancel = await request.Service.CancelTransaction(_rig.Cancel("c", "ghi nhầm", split.Data.TransactionIds[0]));

        cancel.Status.Should().BeTrue(cancel.Message + request.Errors);
        (await BalancesAsync(request)).Should().Equal(new Dictionary<(int?, int), decimal> { [(null, 1)] = -40_000m });
    }

    [Fact]
    public async Task Chia_TongVuotSoTien_HoacPhanSai_BiTuChoi_KhongGhiGi()
    {
        var request = _rig.Request(FolioRig.Owner);
        var paid = await PayAsync(request, 100_000m);
        var rowsBefore = _rig.Transactions();
        SplitFolioPaymentCommand[] wrong =
        [
            Split("over", paid, (_rig.Room, 1, 100_001m)),
            Split("zero", paid, (_rig.Room, 1, 0m)),
            Split("odd", paid, (_rig.Room, 1, 10.5m)),
            Split("twice", paid, (_rig.Room, 1, 10_000m), (_rig.Room, 1, 20_000m)),
            Split("none", paid),
            Split("same", paid, (0, 1, 10_000m)),
            Split("page", paid, (_rig.Room, 100, 10_000m)),
        ];

        foreach (var command in wrong)
        {
            var response = await request.Service.SplitPayment(command);
            response.Status.Should().BeFalse(command.RequestId + " phải bị từ chối: " + response.Message);
        }

        _rig.Transactions().Should().Be(rowsBefore);
        (await RowAsync(request, paid)).Page.Should().Be(1);
    }

    private SplitFolioPaymentCommand SplitWithRooms(string requestId, int id, params (int Folio, int Page, decimal Amount, int? UseRoom)[] parts) => new()
    {
        ReservationId = _rig.Reservation, TransactionId = id, ExpectedDate = FolioRig.Today, RequestId = requestId,
        Parts = [.. parts.Select(x => new SplitFolioPart { FolioKey = x.Folio, Page = x.Page, Amount = x.Amount, UseRoomKey = x.UseRoom })],
    };

    [Fact]
    public async Task Chia_HaiPhanCungMotPhongCungMotBill_VietKhacNhau_BiTuChoi_KhongGhiGi()
    {
        var other = _rig.SeedRoom(_rig.Reservation);
        var request = _rig.Request(FolioRig.Owner);
        var paid = await PayAsync(request, 100_000m);
        var rowsBefore = _rig.Transactions();

        // (other, 1, trống) quy về phòng other, trùng (other, 1, other): cùng một phòng ở cùng một bill ⇒ hai dòng trùng đích.
        var same = await request.Service.SplitPayment(SplitWithRooms("dup", paid, (other, 1, 10_000m, null), (other, 1, 20_000m, other)));

        same.Status.Should().BeFalse(same.Message);
        same.Message.Should().Contain(FolioRules.MsgSplitDuplicate, "từ chối đúng như các trùng đích khác, không phải lỗi khác");
        _rig.Transactions().Should().Be(rowsBefore, "từ chối ⇒ không ghi gì");
        (await RowAsync(request, paid)).Page.Should().Be(1, "phiếu gốc còn nguyên");
    }

    [Fact]
    public async Task Chia_CungBillNhungKhacPhongThucTe_VanDuoc_KhongGanPhongLaDongKhac()
    {
        var other = _rig.SeedRoom(_rig.Reservation);
        var request = _rig.Request(FolioRig.Owner);
        var paid = await PayAsync(request, 100_000m);

        // (other, 1, trống) = phòng other; (other, 1, 0) = không gắn phòng; (0, 2, Room) = phòng chính ở bill khác: ba đích khác nhau.
        var response = await request.Service.SplitPayment(SplitWithRooms("ok", paid, (other, 1, 10_000m, null), (other, 1, 20_000m, 0), (0, 2, 30_000m, _rig.Room)));

        response.Status.Should().BeTrue(response.Message + request.Errors);
        response.Data.TransactionIds.Should().HaveCount(4, "ba phần + phần còn lại ở sổ chung");
    }

    [Fact]
    public async Task Chia_KhongPhaiPhieuThuHopLe_NOT_EFFECTIVE()
    {
        var refund = _rig.SeedPaymentService("HT", 2);
        var request = _rig.Request(FolioRig.Owner);
        var charge = await _rig.PostAsync(request, _rig.WaterService, 1m, "s1");
        var paid = await PayAsync(request, 100_000m);
        (await request.Service.SplitPayment(Split("c", paid, (_rig.Room, 1, 30_000m)))).Status.Should().BeTrue("chia được trước khi có hoàn tiền");
        var refundId = await PayAsync(request, 10_000m, refund, kind: 2, requestId: "h");
        var rowsBefore = _rig.Transactions();

        var onCharge = await request.Service.SplitPayment(Split("a", charge, (0, 1, 1_000m)));
        var onRefund = await request.Service.SplitPayment(Split("b", refundId, (_rig.Room, 1, 1_000m)));
        var onSplit = await request.Service.SplitPayment(Split("d", paid, (_rig.Room, 1, 30_000m)));

        await _rig.AssertRejectedAsync(request, onCharge, "NOT_EFFECTIVE", rowsBefore);
        await _rig.AssertRejectedAsync(request, onRefund, "NOT_EFFECTIVE", rowsBefore);
        await _rig.AssertRejectedAsync(request, onSplit, "NOT_EFFECTIVE", rowsBefore);
    }

    [Fact]
    public async Task Chia_PhongDaTraPhong_FOLIO_CLOSED()
    {
        var closedRoom = _rig.SeedRoom(_rig.Reservation, status: 4);
        var request = _rig.Request(FolioRig.Owner);
        var paid = await PayAsync(request, 100_000m);
        var rowsBefore = _rig.Transactions();

        var response = await request.Service.SplitPayment(Split("a", paid, (closedRoom, 1, 10_000m)));

        await _rig.AssertRejectedAsync(request, response, "FOLIO_CLOSED", rowsBefore);
    }

    [Fact]
    public async Task Chia_BillCoHoanTienDuaTrenPhieu_SIGN_RULE()
    {
        var refund = _rig.SeedPaymentService("HT", 2);
        var request = _rig.Request(FolioRig.Owner);
        var paid = await PayAsync(request, 100_000m);
        await PayAsync(request, 80_000m, refund, kind: 2, requestId: "h");
        var rowsBefore = _rig.Transactions();

        var response = await request.Service.SplitPayment(Split("a", paid, (_rig.Room, 1, 50_000m)));

        await _rig.AssertRejectedAsync(request, response, "SIGN_RULE", rowsBefore);
    }

    [Fact]
    public async Task Chia_GuiLaiCungMaYeuCau_ChiGhiMotLan_VaPhieuDaBiChuyenThiERR_STATE()
    {
        var request = _rig.Request(FolioRig.Owner);
        var paid = await PayAsync(request, 100_000m);

        var first = await request.Service.SplitPayment(Split("same", paid, (_rig.Room, 1, 10_000m)));
        var rows = _rig.Transactions();
        var second = await request.Service.SplitPayment(Split("same", paid, (_rig.Room, 1, 10_000m)));

        first.Status.Should().BeTrue(first.Message + request.Errors);
        second.Status.Should().BeTrue();
        _rig.Transactions().Should().Be(rows);

        var other = await PayAsync(request, 5_000m, requestId: "p2");
        var stale = Split("stale", other, (_rig.Room, 1, 1_000m));
        stale.ExpectedPage = 2;
        (await request.Service.SplitPayment(stale)).Status.Should().BeFalse("người khác đã chuyển phiếu đi nơi khác");
    }
}
