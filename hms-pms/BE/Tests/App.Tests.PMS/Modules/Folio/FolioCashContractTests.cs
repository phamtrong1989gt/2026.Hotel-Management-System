using App.Modules.PMS.Application.Command;
using Microsoft.EntityFrameworkCore;
using Entity = App.Modules.PMS.Domain.Transaction;

namespace App.Tests.PMS.Modules.Folio;

/// <summary>
/// HỢP ĐỒNG TIỀN MẶT với ca (A-110 mục 6; R-08-03-10, R-08-04-21, R-10-02-17 / 19): Folio là bên GHI đầu tiên của <c>Transaction.ShiftId</c> / <c>IsCash</c> / <c>HasRealCash</c> / dấu <c>Total</c>, nên số của <c>TransactionCashReader</c> (giữ nguyên <c>ShiftCashAggregateDTO</c>, đếm mù A-108) phải khớp sau khi ghi và huỷ qua Folio.
/// Ca được mở / đóng bằng <c>ShiftService</c> THẬT; khoá hàng là bản giả ghi lại thứ tự.
/// </summary>
public sealed class FolioCashContractTests : IDisposable
{
    private readonly FolioRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private async Task<List<Entity>> RowsAsync(FolioRequest request) => await request.Db.Set<Entity>().AsNoTracking().OrderBy(x => x.Id).ToListAsync();

    private async Task<(int ShiftA, int TransactionId)> PayCashAndCloseAsync(decimal amount)
    {
        var shiftA = await _rig.Shift.OpenAsync(FolioRig.Owner, 1_000_000m);
        var request = _rig.Request(FolioRig.Owner);
        var paid = await request.Service.PostPayment(_rig.Payment(_rig.CashService, amount));
        paid.Status.Should().BeTrue(paid.Message + request.Errors);
        var closed = await _rig.Shift.Request(FolioRig.Owner).Service.Close(new CloseShiftCommand { CountedCash = 1_000_000m + amount, ExpectedCashSeen = 1_000_000m + amount, RequestId = "close-a" });
        closed.Status.Should().BeTrue(closed.Message);
        return (shiftA, paid.Data.TransactionIds.Single());
    }

    [Fact]
    public async Task GhiThanhToanTienMat_GanCaMoCuaNguoiGhi_DauAm_VaAggregateCuaCaKhop()
    {
        var shiftId = await _rig.Shift.OpenAsync(FolioRig.Owner, 1_000_000m);
        var request = _rig.Request(FolioRig.Owner);

        var response = await request.Service.PostPayment(_rig.Payment(_rig.CashService, 300_000m));

        response.Status.Should().BeTrue(response.Message + request.Errors);
        var row = (await RowsAsync(request)).Single();
        row.ShiftId.Should().Be(shiftId);
        row.IsCash.Should().BeTrue();
        row.HasRealCash.Should().BeTrue();
        row.Nature.Should().Be(1);
        row.Total.Should().Be(-300_000m);   // DC-09: thanh toán mang dấu ÂM
        row.Price.Should().Be(-300_000m);
        row.CreatedUser.Should().Be(FolioRig.Owner);
        var aggregate = await request.Cash.AggregateAsync(shiftId);
        aggregate.CashIn.Should().Be(300_000m);
        aggregate.CashOut.Should().Be(0m);
        aggregate.TransactionCount.Should().Be(1);
    }

    [Fact]
    public async Task HoanTienMat_DauDuong_VaoCashOut_CuaCaNguoiGhi()
    {
        var shiftId = await _rig.Shift.OpenAsync(FolioRig.Owner, 1_000_000m);
        var request = _rig.Request(FolioRig.Owner);
        (await request.Service.PostPayment(_rig.Payment(_rig.CashService, 500_000m, requestId: "pay"))).Status.Should().BeTrue();

        // Hoàn tiền cần dịch vụ Refund: gieo một dịch vụ tiền mặt kiểu Refund (PaymentKind 2).
        var refundType = _rig.Base.SeedRaw("ServiceType", ("HotelId", 1), ("Code", "HT"), ("Name", "Hoàn tiền"), ("Nature", 1), ("RequireRoom", 0), ("PaymentKind", 2), ("Status", 1), ("CreatedDate", "2026-01-01 00:00:00"), ("CreatedUser", 0));
        var refund = _rig.Base.SeedRaw("Service", ("HotelId", 1), ("ServiceTypeId", refundType), ("Code", "HTTM"), ("Name", "Hoàn tiền mặt"), ("Price", "0.0"), ("TaxRate", "0.0"), ("ServiceCharge", "0.0"), ("IsNET", 0), ("BillType", 0),
            ("IsAllowEditPrice", 0), ("IsDiscountTrans", 0), ("IsCash", 1), ("RequirePaymentRef", 0), ("Status", 1), ("CreatedDate", "2026-01-01 00:00:00"), ("CreatedUser", 0));
        var response = await request.Service.PostPayment(_rig.Payment(refund, 200_000m, kind: 2, requestId: "refund"));

        response.Status.Should().BeTrue(response.Message + request.Errors);
        var aggregate = await request.Cash.AggregateAsync(shiftId);
        aggregate.CashIn.Should().Be(500_000m);
        aggregate.CashOut.Should().Be(200_000m);   // Refund dấu DƯƠNG = chi
        _rig.Transactions().Should().Be(2);
    }

    [Fact]
    public async Task Huy_GiaoDichCuaCaDaDong_DongDaoDauVaoCaNguoiHuy_CaDaDongKhongDoi()
    {
        _rig.Shift.SetSetting(1, shared: false);   // mỗi người một két (CF-44 mặc định BẬT — decisions Shift #49): ca B mở với tiền đầu ca riêng, không bắt khớp số bàn giao của ca A
        var (shiftA, transactionId) = await PayCashAndCloseAsync(300_000m);
        var shiftB = await _rig.Shift.OpenAsync(FolioRig.Manager, 500_000m);
        var request = _rig.Request(FolioRig.Manager);

        var response = await request.Service.CancelTransaction(_rig.Cancel("cancel-1", "Nhập nhầm số tiền", transactionId));

        response.Status.Should().BeTrue(response.Message + request.Errors);
        var rows = await RowsAsync(request);
        var original = rows.Single(x => x.Id == transactionId);
        var reversal = rows.Single(x => x.Id != transactionId);
        reversal.Total.Should().Be(300_000m);
        reversal.Page.Should().Be(100);
        reversal.ReferentType.Should().Be(1);
        reversal.ReferentId.Should().Be(transactionId);
        reversal.ShiftId.Should().Be(shiftB);   // R-10-02-19: vào ca của NGƯỜI HUỶ
        reversal.HasRealCash.Should().BeTrue();
        original.Page.Should().Be(100);
        original.ReferentType.Should().Be(0);
        original.ReferentId.Should().Be(reversal.Id);
        original.ShiftId.Should().Be(shiftA);   // gốc giữ ca của chính nó
        original.Total.Should().Be(-300_000m);  // không cột tiền nào của gốc đổi (R-08-04-44)

        var closed = await request.Cash.AggregateAsync(shiftA);
        closed.CashIn.Should().Be(300_000m);    // ca đã đóng KHÔNG đổi
        closed.CashOut.Should().Be(0m);
        var open = await request.Cash.AggregateAsync(shiftB);
        open.CashOut.Should().Be(300_000m);
        open.CashIn.Should().Be(0m);
    }

    [Fact]
    public async Task Huy_KhongCoTienMatThat_CaDaDong_DongDaoDauSangKhoiSuaSo()
    {
        _rig.Shift.SetSetting(1, shared: false);   // mỗi người một két (CF-44 mặc định BẬT — decisions Shift #49)
        var (_, transactionId) = await PayCashAndCloseAsync(300_000m);
        var shiftB = await _rig.Shift.OpenAsync(FolioRig.Manager, 500_000m);
        var request = _rig.Request(FolioRig.Manager);
        var command = _rig.Cancel("cancel-2", "Khách chưa trả tiền thật", transactionId);
        command.RealCash = [new FolioRealCashFlag { TransactionId = transactionId, HasRealCash = false }];

        var response = await request.Service.CancelTransaction(command);

        response.Status.Should().BeTrue(response.Message + request.Errors);
        var reversal = (await RowsAsync(request)).Single(x => x.Id != transactionId);
        reversal.HasRealCash.Should().BeFalse();
        reversal.ShiftId.Should().Be(shiftB);
        var aggregate = await request.Cash.AggregateAsync(shiftB);
        aggregate.CashOut.Should().Be(0m);         // R-08-04-19: KHÔNG vào tiền kỳ vọng
        aggregate.Settles.Should().ContainSingle(x => x.TransactionId == reversal.Id);
    }

    [Fact]
    public async Task Huy_GuiHasRealCashFalse_ChoCaDangMo_BiTuChoi()
    {
        var shiftId = await _rig.Shift.OpenAsync(FolioRig.Owner, 1_000_000m);
        var request = _rig.Request(FolioRig.Owner);
        var paid = await request.Service.PostPayment(_rig.Payment(_rig.CashService, 100_000m));
        var id = paid.Data.TransactionIds.Single();
        var command = _rig.Cancel("cancel-3", "Sai", id);
        command.RealCash = [new FolioRealCashFlag { TransactionId = id, HasRealCash = false }];

        var response = await request.Service.CancelTransaction(command);

        response.Status.Should().BeFalse();
        response.Data.ResultCode.Should().Be("HASREALCASH_INVALID");
        (await RowsAsync(request)).Should().ContainSingle();
        (await request.Cash.AggregateAsync(shiftId)).CashIn.Should().Be(100_000m);
    }

    [Fact]
    public async Task GhiTienMat_ChuaMoCa_CaChuaMo_KhongGhiGi_NhungChuyenKhoanKhongCanCa()
    {
        var request = _rig.Request(FolioRig.Owner);

        var cash = await request.Service.PostPayment(_rig.Payment(_rig.CashService, 100_000m, requestId: "cash"));
        var card = await request.Service.PostPayment(_rig.Payment(_rig.CardService, 100_000m, requestId: "card"));

        cash.Status.Should().BeFalse();
        cash.Data.ResultCode.Should().Be("CA_CHUA_MO");
        card.Status.Should().BeTrue(card.Message + request.Errors);
        var row = (await RowsAsync(request)).Single();
        row.IsCash.Should().BeFalse();
        row.ShiftId.Should().BeNull();
        _rig.Requests().Should().Be(1);   // chỉ lần Thành công được lưu theo RequestId (R-08-03-21)
    }

    [Fact]
    public async Task GuiLaiCungRequestId_ErrDup_KhongGhiLanHai()
    {
        await _rig.Shift.OpenAsync(FolioRig.Owner, 1_000_000m);
        var request = _rig.Request(FolioRig.Owner);

        var first = await request.Service.PostPayment(_rig.Payment(_rig.CashService, 100_000m, requestId: "same"));
        var second = await request.Service.PostPayment(_rig.Payment(_rig.CashService, 100_000m, requestId: "same"));

        first.Status.Should().BeTrue();
        second.Status.Should().BeTrue();
        second.Data.IsDuplicate.Should().BeTrue();
        second.Data.ResultCode.Should().Be("ERR-DUP");
        _rig.Transactions().Should().Be(1);
    }
}
