using App.Modules.PMS.Application;
using Allocation = App.Modules.PMS.Domain.PartnerReceiptAllocation;
using Receipt = App.Modules.PMS.Domain.PartnerReceipt;

namespace App.Tests.PMS.Modules.PartnerReceipt;

/// <summary>
/// Công thức công nợ đối tác (R-08-11-10…14, 23) — hàm thuần <see cref="PartnerDebtMath"/>. Mỗi nhánh tiền một ca (bài học #29): tổng có dấu, trang 100, dòng đối ứng theo ngày,
/// phiếu đã đảo thôi tính, phân bổ chỉ của phiếu chưa đảo, tuổi nợ bốn thẻ, đề xuất phân bổ cũ nhất trước + trần 200.
/// </summary>
public sealed class PartnerDebtMathTests
{
    private static readonly DateTime D = new(2026, 11, 21);

    private static FolioReceivableRow Root(int id, decimal amount, DateTime date, int page = 1) => new(id, 10, 1, "BK-" + id, date, -amount, page, null, null);

    private static FolioReceivableRow Counter(int id, int rootId, decimal amount, DateTime date) => new(id, 10, 1, "BK-" + rootId, date, amount, 1, rootId, PartnerDebtMath.ReferentEdit);

    private static Receipt Receipt(int id, decimal amount, DateTime date) => new() { Id = id, PartnerId = 1, Kind = PartnerReceiptRules.KindReceipt, Amount = amount, DateSystem = date };

    private static Receipt Reversal(int id, int of, decimal amount, DateTime date) => new() { Id = id, PartnerId = 1, Kind = PartnerReceiptRules.KindReversal, Amount = amount, ReversesReceiptId = of, DateSystem = date };

    private static Allocation Alloc(int receiptId, int tx, decimal amount) => new() { PartnerReceiptId = receiptId, TransactionId = tx, Amount = amount };

    [Fact]
    public void CongNo_BangSoDoiTongCoDau_TruPhieuThu_PhanConNoTheoTungGiaoDich()
    {
        var ledger = PartnerDebtMath.Compute(1, [Root(1, 100, D.AddDays(-5)), Root(2, 50, D.AddDays(-2))], [Receipt(7, 40, D)], [Alloc(7, 1, 30)], D);

        Assert.Equal(110m, ledger.Debt);                 // 150 − 40
        Assert.Equal(10m, ledger.Unallocated);           // 40 − 30
        Assert.Equal([70m, 50m], ledger.Lines.Select(x => x.Outstanding));
        Assert.Equal(ledger.Debt, ledger.Lines.Sum(x => x.Outstanding) - ledger.Unallocated);   // R-08-11-12
    }

    [Fact]
    public void Trang100_KhongVaoTong_DongDoiUng_TinhTheoNgay()
    {
        var rows = new[] { Root(1, 100, D.AddDays(-10)), Root(2, 70, D.AddDays(-3), page: 100), Counter(3, 1, 100, D.AddDays(-1)) };

        var before = PartnerDebtMath.Compute(1, rows, [], [], D.AddDays(-2));   // trước ngày đảo dấu: vẫn tính gốc (R-08-11-13)
        var after = PartnerDebtMath.Compute(1, rows, [], [], D);

        Assert.Equal(100m, before.Debt);
        Assert.Equal(100m, Assert.Single(before.Lines).Outstanding);
        Assert.Equal(0m, after.Debt);
        var line = Assert.Single(after.Lines);   // dòng đối ứng không thành khoản nợ riêng (R-08-11-11)
        Assert.Equal(100m, line.ReversedAmount);
        Assert.Equal(0m, line.Outstanding);
        Assert.Contains(2, after.KnownTransactionIds);   // dòng huỷ vẫn «thuộc đối tác» (phân biệt ERR-STATE / ALLOCATION_INVALID)
    }

    [Fact]
    public void PhieuDaDao_ThoiTinh_PhanBoTraLai_TruocNgayDaoVanTinh()
    {
        var rows = new[] { Root(1, 100, D.AddDays(-10)) };
        var receipts = new[] { Receipt(7, 60, D.AddDays(-3)), Reversal(8, 7, 60, D.AddDays(-1)) };
        var allocations = new[] { Alloc(7, 1, 60) };

        var mid = PartnerDebtMath.Compute(1, rows, receipts, allocations, D.AddDays(-2));
        var now = PartnerDebtMath.Compute(1, rows, receipts, allocations, D);

        Assert.Equal(40m, mid.Debt);
        Assert.Equal(40m, Assert.Single(mid.Lines).Outstanding);
        Assert.Equal(100m, now.Debt);                          // R-08-11-37: công nợ trở lại như trước phiếu gốc
        Assert.Equal(100m, Assert.Single(now.Lines).Outstanding);
        Assert.Equal(0m, now.Unallocated);
    }

    [Fact]
    public void TuoiNo_BonThe_BienGiua()
    {
        var rows = new[] { Root(1, 1, D.AddDays(-30)), Root(2, 2, D.AddDays(-31)), Root(3, 4, D.AddDays(-60)), Root(4, 8, D.AddDays(-61)), Root(5, 16, D.AddDays(-90)), Root(6, 32, D.AddDays(-91)), Root(7, 64, D) };

        var ledger = PartnerDebtMath.Compute(1, rows, [], [], D);

        Assert.Equal(65m, ledger.Age0To30);
        Assert.Equal(6m, ledger.Age31To60);
        Assert.Equal(24m, ledger.Age61To90);
        Assert.Equal(32m, ledger.AgeOver90);
        Assert.Equal(127m, ledger.Debt);
    }

    [Fact]
    public void DeXuatPhanBo_CuNhatTruoc_ToiDaPhanConNo_Tran200()
    {
        var lines = Enumerable.Range(1, 250).Select(i => new PartnerDebtLine(1000 - i, 1, "BK", D.AddDays(-i), i, 10, 0, 0, 10)).ToList();

        var small = PartnerDebtMath.SuggestOldestFirst(lines, 25);
        var big = PartnerDebtMath.SuggestOldestFirst(lines, 1_000_000);

        Assert.Equal(new Dictionary<int, decimal> { [750] = 10, [751] = 10, [752] = 5 }, small);   // ngày cũ nhất (i = 250 ⇒ Id 750) trước
        Assert.Equal(PartnerReceiptRules.MaxAllocationLines, big.Count);
        Assert.All(big.Values, x => Assert.Equal(10m, x));
    }
}
