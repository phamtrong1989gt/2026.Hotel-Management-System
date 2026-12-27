using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.Folio;

/// <summary>
/// HÀNH VI «Chuyển / Chia không được làm tiền thật đã thu của bill âm thêm» (A-235, F-08-05 R-08-05-12 (c)) — chặn lách trần hoàn A-232: bill giảm giá lớn hơn tiền DV, thu rồi hoàn, chuyển dòng thu đi rồi hoàn thêm.
/// Sổ quỹ chung = MAIN; «bill X» = Folio phòng chính trang 1 (Chuyển) hoặc MAIN trang 1 (Chia).
/// </summary>
public sealed class FolioCashNegativeTests : IDisposable
{
    private const string Tail = " vì bill đã hoàn tiền: hãy chuyển cả dòng hoàn tiền đi cùng, hoặc chia phiếu để phần đã hoàn ở lại";

    private readonly FolioRig _rig = new();
    private readonly int _refund;

    public FolioCashNegativeTests()
    {
        _rig.SetHotel();
        _refund = _rig.SeedPaymentService("HT", 2);
    }

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    // ───────────── gieo sổ ─────────────

    private int Discount(decimal amount, int? folio, int page = 1) => _rig.SeedTransaction(_rig.Reservation, folio, _rig.WaterService, -amount, page: page);

    /// <summary>Dòng tiền gieo thẳng (không qua cửa trần hoàn): kind 0 Thanh toán, 2 Hoàn tiền (số tiền dương = tiền VÀO bill), 3 Công nợ.</summary>
    private int Seeded(byte kind, decimal amount, int? folio, int page = 1)
        => _rig.SeedTransaction(_rig.Reservation, folio, _rig.CardService, kind == 2 ? amount : -amount, page: page, nature: 1, paymentKind: kind);

    private async Task<int> PayAsync(FolioRequest request, decimal amount, int? folio, string id, bool refund = false)
    {
        var response = await request.Service.PostPayment(_rig.Payment(refund ? _refund : _rig.CardService, amount, kind: (byte)(refund ? 2 : 0), requestId: id, folioRoom: folio));
        response.Status.Should().BeTrue(response.Message + request.Errors);
        return response.Data.TransactionIds.Single();
    }

    /// <summary>Ca lách: thanh toán 300.000 → giảm giá 1.000.000 → hoàn 300.000 (cả ba ở cùng một bill).</summary>
    private async Task<(int Paid, int Refunded)> RefundedBillAsync(FolioRequest request, int? folio)
    {
        var paid = await PayAsync(request, 300_000m, folio, "p");
        Discount(1_000_000m, folio);
        var refunded = await PayAsync(request, 300_000m, folio, "h", refund: true);
        return (paid, refunded);
    }

    private static string Moved(string folio, int page, string amount) => $"Chuyển làm tiền thật đã thu của bill ({(folio == "MAIN" ? "sổ quỹ chung" : "Folio phòng chưa xếp")}, trang {page}) âm {amount}" + Tail;

    private static string MovedInto(string folio, int page, string amount)
        => $"Chuyển làm tiền thật đã thu của bill ({(folio == "MAIN" ? "sổ quỹ chung" : "Folio phòng chưa xếp")}, trang {page}) âm {amount} vì bill này chưa thu đủ cho dòng hoàn tiền chuyển đến: hãy chuyển cả dòng thu tiền đi cùng";

    private static string Divided(string folio, int page, string amount) => $"Chia làm tiền thật đã thu của bill ({(folio == "MAIN" ? "sổ quỹ chung" : "Folio phòng chưa xếp")}, trang {page}) âm {amount}" + Tail;

    private SplitFolioPaymentCommand Split(string requestId, int id, params (int Folio, int Page, decimal Amount, int? UseRoom)[] parts) => new()
    {
        ReservationId = _rig.Reservation, TransactionId = id, ExpectedDate = FolioRig.Today, RequestId = requestId,
        Parts = [.. parts.Select(x => new SplitFolioPart { FolioKey = x.Folio, Page = x.Page, Amount = x.Amount, UseRoomKey = x.UseRoom })],
    };

    /// <summary>Từ chối đúng mã, đúng câu, đúng dòng gây; không thêm dòng, không dòng nào đổi chỗ.</summary>
    private async Task AssertBlockedAsync(FolioRequest request, APIResponse<FolioPostResultDTO> response, string message, int culprit, List<(int, int?, int, decimal)> ledger)
    {
        await _rig.AssertRejectedAsync(request, response, "SIGN_RULE", ledger.Count);
        response.Message.Should().Be(message);
        response.Data.BlockedIds.Should().Equal([culprit]);
        (await LedgerAsync(request)).Should().Equal(ledger);
    }

    private static async Task<List<(int, int?, int, decimal)>> LedgerAsync(FolioRequest request)
        => (await request.RowsAsync()).OrderBy(x => x.Id).Select(x => (x.Id, x.FolioReservationRoomId, x.Page, x.Total)).ToList();

    private async Task AssertOkAsync(FolioRequest request, Task<APIResponse<FolioPostResultDTO>> command)
    {
        var response = await command;
        response.Status.Should().BeTrue(response.Message + request.Errors);
    }

    // ───────────── Chuyển ─────────────

    [Fact]
    public async Task Chuyen_DongThuKhoiBillDaHoan_SIGN_RULE_ChuyenTrangVaChuyenFolio_KhongGhi()
    {
        var request = _rig.Request(FolioRig.Owner);
        var (paid, _) = await RefundedBillAsync(request, _rig.Room);
        var ledger = await LedgerAsync(request);

        var toPage = await request.Service.MoveTransaction(_rig.Move("a", "page", 2, null, paid));
        var toFolio = await request.Service.MoveTransaction(_rig.Move("b", "folio", null, 0, paid));

        await AssertBlockedAsync(request, toPage, Moved(_rig.Room.ToString(), 1, "300.000"), paid, ledger);
        await AssertBlockedAsync(request, toFolio, Moved(_rig.Room.ToString(), 1, "300.000"), paid, ledger);
    }

    [Fact]
    public async Task Chuyen_CaDongThuVaDongHoan_Duoc()
    {
        var request = _rig.Request(FolioRig.Owner);
        var (paid, refunded) = await RefundedBillAsync(request, _rig.Room);

        await AssertOkAsync(request, request.Service.MoveTransaction(_rig.Move("a", "page", 2, null, paid, refunded)));

        (await LedgerAsync(request)).Where(x => x.Item3 == 2).Select(x => x.Item1).Should().Equal(paid, refunded);
    }

    [Fact]
    public async Task Chuyen_RiengDongHoanSangBillChuaThuDongNao_SIGN_RULE_BillDich()
    {
        var request = _rig.Request(FolioRig.Owner);
        Discount(500_000m, _rig.Room, page: 2);   // đứng TRƯỚC dòng hoàn theo Id ⇒ điều kiện dấu (a) của bill đích vẫn qua
        var (_, refunded) = await RefundedBillAsync(request, _rig.Room);
        var ledger = await LedgerAsync(request);

        var response = await request.Service.MoveTransaction(_rig.Move("a", "page", 2, null, refunded));

        await AssertBlockedAsync(request, response, MovedInto(_rig.Room.ToString(), 2, "300.000"), refunded, ledger);
    }

    [Fact]
    public async Task Chuyen_BillVonDaAm_LenhKhongLamThapHon_Duoc()
    {
        var request = _rig.Request(FolioRig.Owner);
        var revenue = _rig.SeedTransaction(_rig.Reservation, _rig.Room, _rig.WaterService, 50_000m);
        Discount(1_000_000m, _rig.Room);
        Seeded(2, 300_000m, _rig.Room);                       // bill đã âm tiền thật 300.000 từ dữ liệu cũ
        var paid = Seeded(0, 100_000m, _rig.Room, page: 2);

        await AssertOkAsync(request, request.Service.MoveTransaction(_rig.Move("a", "page", 3, null, revenue)));   // tiền thật giữ nguyên −300.000
        await AssertOkAsync(request, request.Service.MoveTransaction(_rig.Move("b", "page", 1, null, paid)));      // vẫn âm (−200.000) nhưng CAO hơn trước

        (await LedgerAsync(request)).Single(x => x.Item1 == paid).Item3.Should().Be(1);
    }

    [Fact]
    public async Task Chuyen_GiuaHaiBillChuaCoHoanTien_KhongDoiHanhVi()
    {
        var request = _rig.Request(FolioRig.Owner);
        var paid = await PayAsync(request, 300_000m, _rig.Room, "p");
        Discount(1_000_000m, _rig.Room);

        await AssertOkAsync(request, request.Service.MoveTransaction(_rig.Move("a", "page", 2, null, paid)));
        await AssertOkAsync(request, request.Service.MoveTransaction(_rig.Move("b", "folio", null, 0, paid)));
    }

    [Fact]
    public async Task Chuyen_DongCongNo_KhongTinhVaoTienThat_Duoc()
    {
        var request = _rig.Request(FolioRig.Owner);
        Discount(1_000_000m, _rig.Room);
        var receivable = Seeded(3, 300_000m, _rig.Room);
        Seeded(2, 300_000m, _rig.Room);

        await AssertOkAsync(request, request.Service.MoveTransaction(_rig.Move("a", "page", 2, null, receivable)));
    }

    [Fact]
    public async Task Chuyen_CongNoLonKhongCheDuocPhanTienThatAm_SIGN_RULE()
    {
        var request = _rig.Request(FolioRig.Owner);
        var (paid, _) = await RefundedBillAsync(request, _rig.Room);
        Seeded(3, 500_000m, _rig.Room);
        var ledger = await LedgerAsync(request);

        var response = await request.Service.MoveTransaction(_rig.Move("a", "page", 2, null, paid));

        await AssertBlockedAsync(request, response, Moved(_rig.Room.ToString(), 1, "300.000"), paid, ledger);
    }

    // ───────────── «Chia cho các phòng» ─────────────

    /// <summary>MAIN: thu 500.000 → giảm giá 1.000.000 → hoàn 300.000.</summary>
    private async Task<int> RefundedReceiptAsync(FolioRequest request)
    {
        var paid = await PayAsync(request, 500_000m, null, "p");
        Discount(1_000_000m, null);
        await PayAsync(request, 300_000m, null, "h", refund: true);
        return paid;
    }

    [Fact]
    public async Task Chia_PhanDaHoanOLaiBill_Duoc()
    {
        var request = _rig.Request(FolioRig.Owner);
        var paid = await RefundedReceiptAsync(request);

        await AssertOkAsync(request, request.Service.SplitPayment(Split("a", paid, (_rig.Room, 1, 200_000m, null))));

        (await LedgerAsync(request)).Where(x => x.Item3 == 1 && x.Item2 == null).Sum(x => x.Item4).Should().Be(-1_000_000m, "bill cũ còn đúng 300.000 tiền thật khớp 300.000 đã hoàn");
    }

    [Theory]
    [InlineData(200_001, "1")]
    [InlineData(500_000, "300.000")]
    public async Task Chia_PhanDaHoanRoiKhoiBill_SIGN_RULE_KhongGhi(int moved, string negative)
    {
        var request = _rig.Request(FolioRig.Owner);
        var paid = await RefundedReceiptAsync(request);
        var ledger = await LedgerAsync(request);

        var response = await request.Service.SplitPayment(Split("a", paid, (_rig.Room, 1, moved, null)));

        await AssertBlockedAsync(request, response, Divided("MAIN", 1, negative), paid, ledger);
    }

    [Fact]
    public async Task Chia_BillVonDaAm_PhanChiOLaiBillChiDoiPhong_Duoc_ChuyenDiThiChan()
    {
        var request = _rig.Request(FolioRig.Owner);
        var paid = await PayAsync(request, 100_000m, null, "p");
        Discount(1_000_000m, null);
        Seeded(2, 300_000m, null);   // tiền thật MAIN = −200.000 từ trước
        var ledger = await LedgerAsync(request);

        var away = await request.Service.SplitPayment(Split("a", paid, (_rig.Room, 1, 100_000m, null)));
        await AssertBlockedAsync(request, away, Divided("MAIN", 1, "300.000"), paid, ledger);

        await AssertOkAsync(request, request.Service.SplitPayment(Split("b", paid, (0, 1, 100_000m, _rig.Room))));
    }

    [Fact]
    public async Task Chuyen_DongHoanSangBillDaDuTienThat_Duoc()
    {
        var request = _rig.Request(FolioRig.Owner);
        Discount(500_000m, _rig.Room, page: 2);   // đứng TRƯỚC dòng hoàn theo Id ⇒ điều kiện dấu (a) của bill đích qua
        Seeded(0, 300_000m, _rig.Room, page: 2);  // bill đích có đúng 300.000 tiền thật
        var (_, refunded) = await RefundedBillAsync(request, _rig.Room);

        await AssertOkAsync(request, request.Service.MoveTransaction(_rig.Move("a", "page", 2, null, refunded)));

        (await LedgerAsync(request)).Single(x => x.Item1 == refunded).Item3.Should().Be(2);
    }

    // ───────────── Đặt cọc cũng là tiền thật · chia nhiều mảnh ─────────────

    /// <summary>Đặt cọc 300.000 → giảm giá 1.000.000 → hoàn 300.000, gieo thẳng để chỉ điều kiện (c) quyết định.</summary>
    private int RefundedDeposit(int? folio)
    {
        var deposit = Seeded(1, 300_000m, folio);
        Discount(1_000_000m, folio);
        Seeded(2, 300_000m, folio);
        return deposit;
    }

    [Fact]
    public async Task Chuyen_PhieuDatCocKhoiBillDaHoan_SIGN_RULE()
    {
        var request = _rig.Request(FolioRig.Owner);
        var deposit = RefundedDeposit(_rig.Room);
        var ledger = await LedgerAsync(request);

        var response = await request.Service.MoveTransaction(_rig.Move("a", "page", 2, null, deposit));

        await AssertBlockedAsync(request, response, Moved(_rig.Room.ToString(), 1, "300.000"), deposit, ledger);
    }

    [Fact]
    public async Task Chia_PhieuDatCocTrenBillDaHoan_SIGN_RULE()
    {
        var request = _rig.Request(FolioRig.Owner);
        var deposit = RefundedDeposit(null);
        var ledger = await LedgerAsync(request);

        var response = await request.Service.SplitPayment(Split("a", deposit, (_rig.Room, 1, 100_000m, null)));

        await AssertBlockedAsync(request, response, Divided("MAIN", 1, "100.000"), deposit, ledger);
    }

    [Fact]
    public async Task Chia_NhieuManhVaoNhieuBill_TongVuotPhanConLaiThiChan_DungBangThiDuoc()
    {
        var other = _rig.SeedRoom(_rig.Reservation);
        var request = _rig.Request(FolioRig.Owner);
        var paid = await RefundedReceiptAsync(request);   // thu 500.000, đã hoàn 300.000 ⇒ chỉ 200.000 được rời bill
        var ledger = await LedgerAsync(request);

        var over = await request.Service.SplitPayment(Split("a", paid, (_rig.Room, 1, 120_000m, null), (other, 1, 50_000m, null), (0, 2, 30_001m, null)));
        await AssertBlockedAsync(request, over, Divided("MAIN", 1, "1"), paid, ledger);

        await AssertOkAsync(request, request.Service.SplitPayment(Split("b", paid, (_rig.Room, 1, 120_000m, null), (other, 1, 50_000m, null), (0, 2, 30_000m, null))));
        (await LedgerAsync(request)).Where(x => x.Item3 != FolioRules.CancelledPage && x.Item4 < 0 && x.Item1 != paid)
            .Select(x => (x.Item2, x.Item3, x.Item4)).Should().Contain([(_rig.Room, 1, -120_000m), (other, 1, -50_000m), (null, 2, -30_000m), (null, 1, -300_000m)]);
    }

    // ───────────── Hàm thuần ─────────────

    [Fact]
    public void TienThatAm_ChiBillBiCham_ThuTuFolioTrang_CongNoKhongTinh()
    {
        FolioCashRow Row(int id, int page, decimal total, byte kind = 0) => new(id, 7, page, 1, kind, total);
        FolioCashRow[] before = [Row(1, 1, -100m), Row(2, 2, -100m), Row(3, 1, 100m, 2), Row(4, 2, 100m, 2), Row(5, 1, -900m, 3)];
        FolioCashRow[] after = [Row(1, 3, -100m), Row(2, 3, -100m), Row(3, 1, 100m, 2), Row(4, 2, 100m, 2), Row(5, 1, -900m, 3)];

        var found = FolioRules.FindCashNegative(before, after, [(7, 3), (7, 2), (7, 1), (7, 1)]);

        found.Should().NotBeNull();
        (found!.Value.FolioReservationRoomId, found.Value.Page, found.Value.CashNet).Should().Be((7, 1, -100m), "bill đầu tiên theo (Folio, trang); công nợ 900 không bù được");
        found.Value.TransactionIds.Should().Equal(1);
        FolioRules.FindCashNegative(before, after, [(7, 3)]).Should().BeNull("bill âm mà không bị chạm thì không kiểm");
    }
}
