using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.PartnerReceipt;

/// <summary>
/// K20 «Thu công nợ đối tác» (R-08-11-15…34, 49) — test HÀNH VI trên CSDL thật (SQLite) + repository có phạm vi H1 + điểm nối Folio thật. Mỗi nhánh tiền một ca có số cụ thể (bài học #29):
/// trần công nợ (vượt / bằng), phần còn nợ từng giao dịch, CỘNG DỒN dòng trùng, tổng phân bổ ≤ số tiền, ≤ 200 dòng, số nguyên đồng, Khách lẻ, IDOR khách sạn / đối tác, RequestId, khoá TX-19, ERR-STATE dưới khoá.
/// </summary>
public sealed class PartnerReceiptCreateTests : IDisposable
{
    private readonly PartnerReceiptRig _rig = new();

    public void Dispose() => _rig.Dispose();

    private (int Order, int Old, int New) SeedDebt(int partnerId, decimal oldAmount = 100m, decimal newAmount = 50m, string reference = "PR-1")
    {
        var order = _rig.SeedOrder(partnerId, reference);
        return (order, _rig.SeedReceivable(order, oldAmount, PartnerReceiptRig.Today.AddDays(-40)), _rig.SeedReceivable(order, newAmount, PartnerReceiptRig.Today.AddDays(-5)));
    }

    private void ShouldRefuse(APIResponse<PartnerReceiptSaveResultDTO> response, string? code, string requestId, string? field = null)
    {
        response.Status.Should().BeFalse();
        if (code is not null)
            response.Data.ResultCode.Should().Be(code, response.Message);
        if (field is not null)
            response.Field.Should().Be(field);
        _rig.Receipts().Should().Be(0, "từ chối thì không ghi phiếu");
        _rig.Allocations().Should().Be(0);
        _rig.Requests(requestId).Should().Be(0, "mã từ chối không lưu theo RequestId");
    }

    [Fact]
    public async Task Thu_ThanhCong_GhiPhieuVaPhanBo_CongNoGiam_KhoaDungThuTu_KhongGhiTransaction()
    {
        var (_, old, recent) = SeedDebt(_rig.PartnerA);
        var transactions = _rig.Transactions();
        var request = _rig.Request();

        var response = await request.Service.Create(_rig.Create(_rig.PartnerA, 120m, "c1", null, null, (recent, 20m), (old, 100m)));

        response.Status.Should().BeTrue(response.Message + request.Errors);
        response.Data.ResultCode.Should().Be("OK");
        response.Data.AllocatedAmount.Should().Be(120m);
        response.Data.DebtAfter.Should().Be(30m);
        _rig.Base.Rows($"SELECT HotelId, PartnerId, Kind, CAST(Amount AS REAL), ReversesReceiptId IS NULL, DateSystem FROM \"PartnerReceipt\" WHERE Id = {response.Data.ReceiptId}")
            .Should().Equal($"1|{_rig.PartnerA}|0|120|1|2026-11-21 00:00:00");
        _rig.Base.Rows($"SELECT TransactionId || ':' || CAST(Amount AS INTEGER) || ':' || HotelId FROM \"PartnerReceiptAllocation\" ORDER BY TransactionId").Should().Equal($"{old}:100:1", $"{recent}:20:1");
        _rig.Transactions().Should().Be(transactions, "phiếu thu KHÔNG phải Transaction, không gắn ca (R-08-11-6)");
        request.Journal.Should().Equal("time:S:tx=True", $"partner:{_rig.PartnerA}:X:tx=True", $"transactions:{old},{recent}:tx=True");   // TX-19 (R-08-11-29)
        _rig.Base.Rows("SELECT ResultCode FROM \"CommandRequest\" WHERE RequestId = 'c1'").Should().Equal("OK");
        _rig.Base.Rows($"SELECT Action FROM \"Log\" WHERE ObjectId = '{response.Data.ReceiptId}'").Should().ContainSingle(x => x.StartsWith("CreatePartnerReceipt") && x.Contains("số tiền 120 ·") && x.Contains("2 dòng phân bổ"));

        var debt = await _rig.Request().Service.GetPartnerDebt(_rig.PartnerA);
        debt.Data.Debt.Should().Be(30m);
        debt.Data.Unallocated.Should().Be(0m);
        var lines = await _rig.Request().Service.SearchReceivablesAsync(new PartnerReceivableSearchPagedCommand { PartnerId = _rig.PartnerA, OnlyOutstanding = false });
        lines.Data.Select(x => (x.TransactionId, x.Outstanding)).Should().Equal((old, 0m), (recent, 30m));
    }

    [Fact]
    public async Task SoTienBangCongNo_DuocGhi_PhanDuChuaPhanBo()
    {
        SeedDebt(_rig.PartnerA);

        var response = await _rig.Request().Service.Create(_rig.Create(_rig.PartnerA, 150m, "eq"));

        response.Status.Should().BeTrue(response.Message);
        response.Data.DebtAfter.Should().Be(0m);
        (await _rig.Request().Service.GetPartnerDebt(_rig.PartnerA)).Data.Unallocated.Should().Be(150m, "phân bổ ít hơn số tiền ⇒ dư chưa phân bổ (R-08-11-28)");
    }

    [Fact]
    public async Task SoTienVuotCongNo_Chan_KhongGhi()
    {
        SeedDebt(_rig.PartnerA);

        var response = await _rig.Request().Service.Create(_rig.Create(_rig.PartnerA, 151m, "over"));

        ShouldRefuse(response, PartnerReceiptRules.CodeAmountExceedsDebt, "over", "Amount");
        response.Message.Should().Be("Số tiền vượt công nợ còn lại 150");
    }

    [Fact]
    public async Task PhanBoVuotPhanConNoCuaGiaoDich_Chan()
    {
        var (_, old, _) = SeedDebt(_rig.PartnerA);

        var response = await _rig.Request().Service.Create(_rig.Create(_rig.PartnerA, 120m, "a1", null, null, (old, 101m)));

        ShouldRefuse(response, PartnerReceiptRules.CodeAllocationInvalid, "a1");
        response.Message.Should().Be("Số phân bổ từ 0 đến phần còn nợ của giao dịch 100");
    }

    [Fact]
    public async Task DongTrungGiaoDich_CongDonTruocKhiSoTran_Chan()
    {
        var (_, old, _) = SeedDebt(_rig.PartnerA);

        var response = await _rig.Request().Service.Create(_rig.Create(_rig.PartnerA, 120m, "dup", null, null, (old, 60m), (old, 60m)));

        ShouldRefuse(response, PartnerReceiptRules.CodeAllocationInvalid, "dup");   // 60 + 60 = 120 > 100 (bài học #29 — kiểm từng dòng riêng sẽ lọt)
    }

    [Fact]
    public async Task DongTrungGiaoDich_HopLe_GhiMotDongCongDon()
    {
        var (_, old, _) = SeedDebt(_rig.PartnerA);

        var response = await _rig.Request().Service.Create(_rig.Create(_rig.PartnerA, 60m, "dup2", null, null, (old, 30m), (old, 30m), (old, 0m)));

        response.Status.Should().BeTrue(response.Message);
        _rig.Base.Rows("SELECT CAST(Amount AS REAL) FROM \"PartnerReceiptAllocation\"").Should().Equal("60");
    }

    [Fact]
    public async Task TongPhanBoVuotSoTienPhieu_Chan()
    {
        var (_, old, recent) = SeedDebt(_rig.PartnerA);

        var response = await _rig.Request().Service.Create(_rig.Create(_rig.PartnerA, 50m, "sum", null, null, (old, 30m), (recent, 21m)));

        ShouldRefuse(response, PartnerReceiptRules.CodeAllocationExceedsAmount, "sum");
        _rig.Request().Journal.Should().BeEmpty();
    }

    [Fact]
    public async Task Qua200DongPhanBo_Chan_KhongLayKhoa()
    {
        var request = _rig.Request();
        var command = _rig.Create(_rig.PartnerA, 1_000m, "many");
        command.Allocations = Enumerable.Range(1, 201).Select(i => new PartnerReceiptAllocationInput { TransactionId = i, Amount = 1m }).ToList();

        var response = await request.Service.Create(command);

        ShouldRefuse(response, PartnerReceiptRules.CodeAllocationTooMany, "many");
        request.Journal.Should().BeEmpty("kiểm TRƯỚC khoá");
    }

    [Theory]
    [InlineData(0, "AMOUNT_ZERO")]
    [InlineData(10.5, null)]
    [InlineData(-5, null)]
    [InlineData(10_000_000_000_000, null)]
    public async Task SoTienKhongHopLe_Chan(decimal amount, string? code)
    {
        SeedDebt(_rig.PartnerA);

        var response = await _rig.Request().Service.Create(_rig.Create(_rig.PartnerA, amount, "amt"));

        ShouldRefuse(response, code, "amt", "Amount");
    }

    [Fact]
    public async Task SoPhanBoLe_Chan()
    {
        var (_, old, _) = SeedDebt(_rig.PartnerA);

        var response = await _rig.Request().Service.Create(_rig.Create(_rig.PartnerA, 50m, "odd", null, null, (old, 10.5m)));

        ShouldRefuse(response, PartnerReceiptRules.CodeAllocationInvalid, "odd");
    }

    [Fact]
    public async Task KhachLe_Chan_NoDebt()
    {
        SeedDebt(_rig.DefaultPartner);

        var response = await _rig.Request().Service.Create(_rig.Create(_rig.DefaultPartner, 10m, "kl"));

        ShouldRefuse(response, PartnerReceiptRules.CodeNoDebt, "kl");
    }

    [Fact]
    public async Task DoiTacKhacKhachSan_TuChoi_KhongGhi()
    {
        var order = _rig.SeedOrder(_rig.PartnerOther, "H2-1", hotelId: 2);
        _rig.SeedReceivable(order, 100m, PartnerReceiptRig.Today.AddDays(-3), hotelId: 2);

        var response = await _rig.Request().Service.Create(_rig.Create(_rig.PartnerOther, 10m, "idor"));

        ShouldRefuse(response, PartnerReceiptRules.CodeHotelMismatch, "idor");
    }

    [Fact]
    public async Task GiaoDichCuaDoiTacKhac_Chan()
    {
        SeedDebt(_rig.PartnerA);
        var (_, otherOld, _) = SeedDebt(_rig.PartnerB, reference: "PR-B");
        var hotel2 = _rig.SeedReceivable(_rig.SeedOrder(_rig.PartnerOther, "H2-2", hotelId: 2), 100m, PartnerReceiptRig.Today, hotelId: 2);

        var sameHotel = await _rig.Request().Service.Create(_rig.Create(_rig.PartnerA, 10m, "x1", null, null, (otherOld, 10m)));
        var otherHotel = await _rig.Request().Service.Create(_rig.Create(_rig.PartnerA, 10m, "x2", null, null, (hotel2, 10m)));

        ShouldRefuse(sameHotel, PartnerReceiptRules.CodeAllocationInvalid, "x1");
        ShouldRefuse(otherHotel, PartnerReceiptRules.CodeAllocationInvalid, "x2");
    }

    [Fact]
    public async Task DichVuTienMat_Chan_DichVuDatCoc_Chan()
    {
        SeedDebt(_rig.PartnerA);

        var cash = await _rig.Request().Service.Create(_rig.Create(_rig.PartnerA, 10m, "cash", _rig.Folio.CashService));
        var deposit = await _rig.Request().Service.Create(_rig.Create(_rig.PartnerA, 10m, "dep", _rig.DepositService));

        ShouldRefuse(cash, PartnerReceiptRules.CodeCashNotSupported, "cash", "ServiceId");
        cash.Message.Should().StartWith("Thu công nợ bằng tiền mặt chưa hỗ trợ");
        ShouldRefuse(deposit, PartnerReceiptRules.CodeServiceInvalid, "dep", "ServiceId");
    }

    [Fact]
    public async Task MaThamChieuBatBuoc_TheoCoDichVu()
    {
        SeedDebt(_rig.PartnerA);

        var missing = await _rig.Request().Service.Create(_rig.Create(_rig.PartnerA, 10m, "ref0", _rig.RefService, "   "));
        ShouldRefuse(missing, PartnerReceiptRules.CodePaymentRefRequired, "ref0", "PaymentRef");

        var ok = await _rig.Request().Service.Create(_rig.Create(_rig.PartnerA, 10m, "ref1", _rig.RefService, " FT150 "));
        ok.Status.Should().BeTrue(ok.Message);
        _rig.Base.Rows("SELECT PaymentRef FROM \"PartnerReceipt\"").Should().Equal("FT150");
    }

    [Fact]
    public async Task TrungMaThamChieu_CanhBaoMem_XacNhanThiGhi()
    {
        SeedDebt(_rig.PartnerA);
        (await _rig.Request().Service.Create(_rig.Create(_rig.PartnerA, 10m, "r1", null, "FT1"))).Status.Should().BeTrue();

        var warn = await _rig.Request().Service.Create(_rig.Create(_rig.PartnerA, 10m, "r2", null, "FT1"));
        warn.Status.Should().BeFalse();
        warn.Data.ResultCode.Should().Be("WARN_DUP_PAYMENTREF");
        _rig.Receipts().Should().Be(1);
        _rig.Requests("r2").Should().Be(0, "cảnh báo không lưu ⇒ gửi lại CÙNG RequestId sau khi xác nhận");

        var confirmed = _rig.Create(_rig.PartnerA, 10m, "r2", null, "FT1");
        confirmed.ConfirmDuplicateRef = true;
        (await _rig.Request().Service.Create(confirmed)).Status.Should().BeTrue();
        _rig.Receipts().Should().Be(2);
    }

    [Fact]
    public async Task NgayHeThongDaDoi_ErrDay_ThieuNgay_ErrInput()
    {
        SeedDebt(_rig.PartnerA);
        var noDate = _rig.Create(_rig.PartnerA, 10m, "nd");
        noDate.ExpectedDate = null;
        var request = _rig.Request();

        var day = await _rig.Request(systemDate: PartnerReceiptRig.Today.AddDays(1)).Service.Create(_rig.Create(_rig.PartnerA, 10m, "day"));
        var input = await request.Service.Create(noDate);

        ShouldRefuse(day, "ERR-DAY", "day");
        ShouldRefuse(input, "ERR-INPUT", "nd");
        request.Journal.Should().BeEmpty("ERR-INPUT từ chối trước khi lấy khoá (R-08-11-33)");
    }

    [Fact]
    public async Task GuiLaiCungRequestId_ErrDup_KhongGhiLanHai()
    {
        SeedDebt(_rig.PartnerA);

        var first = await _rig.Request().Service.Create(_rig.Create(_rig.PartnerA, 40m, "same"));
        var second = await _rig.Request().Service.Create(_rig.Create(_rig.PartnerA, 40m, "same"));

        first.Data.ResultCode.Should().Be("OK");
        second.Status.Should().BeTrue();
        second.Data.ResultCode.Should().Be("ERR-DUP");
        second.Data.IsDuplicate.Should().BeTrue();
        second.Data.ReceiptId.Should().Be(first.Data.ReceiptId);
        _rig.Receipts().Should().Be(1);
    }

    [Fact]
    public async Task CongNoDoiDuoiKhoa_ErrState_LuuTheoRequestId_KhongGhi()
    {
        SeedDebt(_rig.PartnerA);
        var request = _rig.Request();
        request.Locks.BeforePartnerLock = () => request.Db.Database.ExecuteSqlRawAsync(
            $"INSERT INTO \"PartnerReceipt\" (HotelId, PartnerId, ServiceId, Kind, Amount, DateSystem, CreatedDate, CreatedUser) VALUES (1, {_rig.PartnerA}, {_rig.TransferService}, 0, 120, '2026-11-21 00:00:00', '2026-11-21 08:00:00', 9)");

        var response = await request.Service.Create(_rig.Create(_rig.PartnerA, 50m, "race"));

        response.Status.Should().BeFalse();
        response.Data.ResultCode.Should().Be("ERR-STATE");
        response.Message.Should().Be("Số tiền vượt công nợ còn lại 30");   // R-08-11-19: X tính lại dưới khoá
        _rig.Base.Rows("SELECT CAST(Amount AS REAL) FROM \"PartnerReceipt\"").Should().Equal(["120"], "chỉ còn phiếu của phiên xen; lệnh này không ghi phiếu 50");
        _rig.Base.Rows("SELECT ResultCode FROM \"CommandRequest\" WHERE RequestId = 'race'").Should().Equal("ERR-STATE");
    }

    [Fact]
    public async Task ChoKhoaQuaHan_ErrBusy_KhongLuu()
    {
        SeedDebt(_rig.PartnerA);
        var request = _rig.Request();
        request.Locks.TimeoutOnSystemDate = true;

        var response = await request.Service.Create(_rig.Create(_rig.PartnerA, 10m, "busy"));

        ShouldRefuse(response, "ERR-BUSY", "busy");
    }
}
