using App.Modules.PMS.Application;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.EInvoice;

/// <summary>
/// Gom tiền phòng theo đêm liền nhau (quyết định #37) ở những ca khó: phòng xen kẽ, ngày trùng, đêm đứt quãng, đổi giá giữa chừng. Luật thuần của dựng dòng, không giả lập gì.
/// Bất biến chung: tổng tiền các dòng bằng tổng giao dịch nguồn và MỖI giao dịch nằm ở đúng MỘT dòng (không rơi, không nhân đôi).
/// </summary>
public sealed class EInvoiceRoomGroupingTests
{
    private static readonly DateTime Day = new(2026, 11, 10);

    private static EInvoiceSourceRow Night(int transactionId, int room, int dayOffset, decimal total = 500_000m)
        => new(transactionId, new EInvoiceBillKey(1, null, 1), room, $"R{room}", ServiceId: 7, "Tiền phòng", "TIENPHONG", "đêm", BillType: 0, [], Quantity: 1m, TaxRate: 0m, total,
            IsDiscountTrans: false, Day.AddDays(dayOffset), ETaxRateType.Percent0, FolioRules.BindingRoomDay);

    private static List<EInvoiceBuiltLine> Build(bool group, params EInvoiceSourceRow[] rows)
    {
        var lines = EInvoiceLineBuilder.Build(rows, merge: false, groupRoom: group);
        Assert.Equal(rows.Sum(x => x.Total), lines.Sum(x => x.AmountBeforeTax + x.TaxAmount));
        var covered = lines.SelectMany(EInvoiceLineAdjuster.SourceIds).Order().ToList();
        Assert.Equal(rows.Select(x => x.TransactionId).Order().ToList(), covered);
        return lines;
    }

    [Fact]
    public void PhongXenKe_MoiPhongMotChuoiRieng_KhongTronNhau()
    {
        var lines = Build(true, Night(1, 101, 0), Night(2, 102, 0), Night(3, 101, 1), Night(4, 102, 1));

        Assert.Equal(2, lines.Count);
        Assert.All(lines, x => Assert.Equal(2m, x.Quantity));
        Assert.Contains("R101", lines[0].Description);
        Assert.Equal(new[] { 1, 3 }, EInvoiceLineAdjuster.SourceIds(lines[0]).Order().ToArray());
        Assert.Contains("R102", lines[1].Description);
        Assert.Equal(new[] { 2, 4 }, EInvoiceLineAdjuster.SourceIds(lines[1]).Order().ToArray());
    }

    [Fact]
    public void NgayTrung_HaiGiaoDichCungPhongCungNgay_KhongGomVaoMotDem_VaKhongMatDong()
    {
        var lines = Build(true, Night(1, 101, 0), Night(2, 101, 0), Night(3, 101, 1));

        Assert.Equal(2, lines.Count);
        Assert.Equal(new[] { 2m, 1m }, lines.Select(x => x.Quantity).ToArray());   // chuỗi 2 đêm (giao dịch 1, 3) và một đêm lẻ (giao dịch 2) — không đêm nào bị đếm hai lần
        Assert.Equal(1_500_000m, lines.Sum(x => x.AmountBeforeTax));
    }

    [Fact]
    public void DemDutQuang_ChiGomNhungDemLienNhau()
    {
        var gap = Build(true, Night(1, 101, 0), Night(2, 101, 1), Night(3, 101, 3), Night(4, 101, 4));
        var lonely = Build(true, Night(5, 101, 0), Night(6, 101, 2));

        Assert.Equal(new[] { 2m, 2m }, gap.Select(x => x.Quantity).ToArray());
        Assert.Equal(new[] { 1m, 1m }, lonely.Select(x => x.Quantity).ToArray());
        Assert.Equal(5, lonely[0].TransactionId);   // dòng một đêm giữ mã giao dịch gốc
    }

    [Fact]
    public void DoiGiaGiuaChung_CatChuoi()
    {
        var lines = Build(true, Night(1, 101, 0), Night(2, 101, 1, 600_000m), Night(3, 101, 2));

        Assert.Equal(3, lines.Count);
        Assert.All(lines, x => Assert.Equal(1m, x.Quantity));
    }

    [Fact]
    public void TatGom_MoiDemMotDong_VaChuoiGomCoMotDongHonKemTheoSoDem()
    {
        var rows = new[] { Night(1, 101, 0), Night(2, 101, 1), Night(3, 101, 2) };

        var apart = Build(false, rows);
        var grouped = Build(true, rows);

        Assert.Equal(3, apart.Count);
        var line = Assert.Single(grouped);
        Assert.Equal(3m, line.Quantity);
        Assert.Equal(500_000m, line.UnitPrice);
    }
}
