using App.Modules.PMS.Application;
using App.Modules.PMS.Persistence;

namespace App.Tests.PMS.Modules.Folio;

/// <summary>
/// HÀM THUẦN tiền của bill (A-232, F-08-03 R-08-03-13): <c>FolioRules.MoneyOf</c> là định nghĩa DUY NHẤT của Tiền DV · tiền thật đã thu ròng (Thanh toán + Đặt cọc − Hoàn tiền, KHÔNG công nợ) · công nợ · số dư · trần hoàn.
/// Kiểm từng tổ hợp Thanh toán / Đặt cọc / Hoàn tiền / Công nợ / dịch vụ âm (giảm giá), trần hoàn không âm và bằng số nhỏ hơn giữa số thừa và tiền thật, cộng được theo bill, câu báo trần.
/// </summary>
public sealed class FolioMoneyTests
{
    private const byte Pay = 0;
    private const byte Deposit = 1;
    private const byte Refund = 2;
    private const byte Receivable = 3;

    private static (byte Nature, byte? PaymentKind, decimal Total) Service(decimal total) => (0, null, total);

    private static (byte Nature, byte? PaymentKind, decimal Total) Row(byte kind, decimal total) => (1, kind, total);

    private static FolioMoney Money(params (byte Nature, byte? PaymentKind, decimal Total)[] rows) => FolioRules.MoneyOf(rows);

    [Fact]
    public void Rong_BangKhong_TranHoanKhong()
    {
        var money = Money();

        money.Should().Be(FolioMoney.Zero);
        money.RefundableMax.Should().Be(0m);
        money.Paid.Should().Be(0m);
    }

    [Fact]
    public void DichVuVaThanhToan_KhachTraDu_TienThatBangSoDaThu_KhongThua()
    {
        var money = Money(Service(100_000m), Row(Pay, -100_000m));

        (money.Service, money.CashNet, money.Deposit, money.Receivable, money.Balance).Should().Be((100_000m, 100_000m, 0m, 0m, 0m));
        money.RefundableMax.Should().Be(0m, "bill không thừa ⇒ không có gì để hoàn dù đã thu tiền thật");
    }

    [Fact]
    public void ThanhToanTrongPaymentKind_TinhLaThanhToan()
    {
        var money = FolioRules.MoneyOf([((byte)0, (byte?)null, 70_000m), ((byte)1, null, -100_000m)]);   // dòng Payment cũ chưa có loại (null) = Thanh toán

        money.CashNet.Should().Be(100_000m);
        money.Balance.Should().Be(-30_000m);
        money.RefundableMax.Should().Be(30_000m);
    }

    [Fact]
    public void DatCoc_TinhVaoTienThat_VaTachRiengPhanCoc()
    {
        var money = Money(Row(Deposit, -50_000m), Row(Pay, -20_000m));

        (money.CashNet, money.Deposit).Should().Be((70_000m, 50_000m));
        money.RefundableMax.Should().Be(70_000m, "không có dịch vụ: số thừa 70.000 = tiền thật 70.000");
    }

    [Fact]
    public void HoanTien_DaGhi_TruKhoiTienThat()
    {
        var money = Money(Row(Pay, -100_000m), Row(Refund, 40_000m));

        money.CashNet.Should().Be(60_000m);
        money.Balance.Should().Be(-60_000m);
        money.RefundableMax.Should().Be(60_000m);
    }

    [Fact]
    public void CongNo_KhongTinhVaoTienThat_VaKhongChoPhepHoan()
    {
        var money = Money(Service(100_000m), Row(Receivable, -100_000m), Service(-30_000m));   // công nợ 100.000 + giảm giá 30.000 ⇒ bill thừa 30.000 nhưng không có tiền thật

        (money.CashNet, money.Receivable, money.Balance).Should().Be((0m, 100_000m, -30_000m));
        money.RefundableMax.Should().Be(0m);
        money.Paid.Should().Be(100_000m, "«Tiền thanh toán» trên màn = tiền thật + công nợ (GIỮ NGUYÊN)");
    }

    [Fact]
    public void GiamGiaMaKhongCoTienThat_BillThua_KhongHoanDuoc()
    {
        var money = Money(Service(-30_000m));

        (money.Service, money.CashNet, money.Balance).Should().Be((-30_000m, 0m, -30_000m));
        money.RefundableMax.Should().Be(0m);
    }

    [Theory]
    [InlineData(80_000, 30_000, 30_000)]    // số thừa 80.000 (phần lớn do giảm giá), tiền thật 30.000 ⇒ trần = tiền thật
    [InlineData(20_000, 100_000, 20_000)]   // số thừa 20.000 nhỏ hơn tiền thật 100.000 ⇒ trần = số thừa
    [InlineData(50_000, 50_000, 50_000)]
    public void TranHoan_LaSoNhoHonGiuaSoThuaVaTienThat(int surplus, int cash, int expected)
    {
        // Dịch vụ âm (giảm giá) bù cho phần thừa không phải tiền thật: thừa = cash + discount ⇒ discount = surplus − cash (có thể âm ⇒ dịch vụ dương).
        var money = Money(Row(Pay, -cash), Service(-(surplus - cash)));

        money.Balance.Should().Be(-surplus);
        money.CashNet.Should().Be(cash);
        money.RefundableMax.Should().Be(expected);
    }

    [Fact]
    public void TranHoan_KhongBaoGioAm()
    {
        FolioMoney[] cases =
        [
            Money(Service(100_000m), Row(Pay, -10_000m)),                       // còn nợ
            Money(Row(Pay, -30_000m), Row(Refund, 50_000m)),                    // hoàn quá tiền thật (dữ liệu cũ) ⇒ CashNet âm
            Money(Service(10_000m), Row(Refund, 5_000m)),
            Money(Row(Receivable, -5_000m)),
            Money(Row(Pay, 20_000m), Service(-1m)),                             // dòng thanh toán đảo dấu
        ];

        foreach (var money in cases)
            money.RefundableMax.Should().BeGreaterThanOrEqualTo(0m);
    }

    [Fact]
    public void GomTienKhongPhuThuocThuTuDong_VaCongDuocTheoBill()
    {
        (byte, byte?, decimal)[] first = [Service(100_000m), Row(Pay, -60_000m)];
        (byte, byte?, decimal)[] second = [Row(Deposit, -30_000m), Row(Refund, 10_000m), Row(Receivable, -5_000m), Service(-20_000m)];

        var whole = FolioRules.MoneyOf(first.Concat(second).Select(x => (x.Item1, x.Item2, x.Item3)));
        var parts = FolioRules.MoneyOf(first.Select(x => (x.Item1, x.Item2, x.Item3))) + FolioRules.MoneyOf(second.Select(x => (x.Item1, x.Item2, x.Item3)));
        var reversed = FolioRules.MoneyOf(first.Concat(second).Reverse().Select(x => (x.Item1, x.Item2, x.Item3)));

        parts.Should().Be(whole, "cộng hai tập dòng = hàm trên hợp hai tập");
        reversed.Should().Be(whole);
        (whole.Service, whole.CashNet, whole.Deposit, whole.Receivable, whole.Balance).Should().Be((80_000m, 80_000m, 30_000m, 5_000m, -5_000m));
    }

    [Fact]
    public void Paid_BangTruTongNature1_ChoMoiLoai()
    {
        (byte, byte?, decimal)[] rows = [Service(10_000m), Row(Pay, -4_000m), Row(Deposit, -3_000m), Row(Refund, 1_000m), Row(Receivable, -2_000m)];

        var money = FolioRules.MoneyOf(rows.Select(x => (x.Item1, x.Item2, x.Item3)));

        money.Paid.Should().Be(0m - rows.Where(x => x.Item1 == 1).Sum(x => x.Item3), "«Tiền thanh toán» = −Σ Total Nature 1 như màn Folio đang hiện");
    }

    [Fact]
    public void ReceiptTotals_DuaTrenCungHam_BanInTachCongNo()
    {
        var (service, paid, receivable, balance) = FolioRules.ReceiptTotals([(0, null, 1_155_000m), (1, (byte?)0, -600_000m), (1, (byte?)1, -200_000m), (1, (byte?)2, 50_000m), (1, (byte?)3, -300_000m)]);
        var money = Money(Service(1_155_000m), Row(Pay, -600_000m), Row(Deposit, -200_000m), Row(Refund, 50_000m), Row(Receivable, -300_000m));

        (service, paid, receivable, balance).Should().Be((money.Service, money.CashNet, money.Receivable, money.Balance));
        (paid, receivable).Should().Be((750_000m, 300_000m), "bản in: Đã thanh toán KHÔNG gồm công nợ, công nợ tách riêng");
    }

    [Fact]
    public void OrderMoney_CongTheoBill_BoTrang100()
    {
        FolioBillTotal bill(int? folio, int page, params (byte Nature, byte? PaymentKind, decimal Total)[] rows) => new(folio, page, FolioRules.MoneyOf(rows), rows.Length);
        List<FolioBillTotal> bills =
        [
            bill(5, 1, Service(100_000m), Row(Pay, -30_000m)),
            bill(null, 1, Service(-20_000m)),
            bill(null, FolioRules.CancelledPage, Row(Pay, -999_000m), Row(Deposit, -1_000m)),   // trang huỷ 100: KHÔNG tính vào đơn dù còn dòng (R-08-08-16)
            bill(null, 2, Row(Deposit, -50_000m)),
        ];

        var order = FolioRules.OrderMoney(bills);

        (order.Service, order.CashNet, order.Deposit, order.Balance).Should().Be((80_000m, 80_000m, 50_000m, 0m));
        order.RefundableMax.Should().Be(0m, "đơn cân bằng ⇒ không còn gì thừa dù đã thu tiền thật");
        bills[0].Total.Should().Be(70_000m, "FolioBillTotal.Total = Money.Balance");
    }

    [Fact]
    public void FolioBillTotal_BanDungChiCoSoDu_KhongCoTienThat()
    {
        var bill = new FolioBillTotal(null, 1, -5_000m, 2);

        (bill.Total, bill.Money.CashNet, bill.Money.RefundableMax, bill.Count).Should().Be((-5_000m, 0m, 0m, 2));
    }

    [Fact]
    public void CauBaoTran_DungNguyenVan_BillVaDon_KemGoiYCongNoKhiCo()
    {
        var withDebt = Money(Service(100_000m), Row(Receivable, -100_000m), Service(-30_000m), Row(Pay, -10_000m));   // thừa 40.000, tiền thật 10.000, công nợ 100.000
        var noDebt = Money(Service(-30_000m), Row(Pay, -10_000m));

        FolioRules.MsgRefundCap(noDebt, wholeOrder: false).Should().Be("Hoàn tiền vượt số tiền thật đã thu của bill: chỉ hoàn được tối đa 10.000");
        FolioRules.MsgRefundCap(withDebt, wholeOrder: false).Should().Be("Hoàn tiền vượt số tiền thật đã thu của bill: chỉ hoàn được tối đa 10.000. Phần thừa đến từ công nợ đối tác: hãy huỷ khoản công nợ rồi ghi lại số đúng");
        FolioRules.MsgRefundCap(noDebt, wholeOrder: true).Should().Be("Hoàn tiền vượt số tiền thật đã thu của đơn: chỉ hoàn được tối đa 10.000");
        FolioRules.MsgRefundCap(withDebt, wholeOrder: true).Should().Be("Hoàn tiền vượt số tiền thật đã thu của đơn: chỉ hoàn được tối đa 10.000. Phần thừa đến từ công nợ đối tác: hãy đảo khoản công nợ trong cùng lần điều chỉnh rồi ghi dòng cân công nợ đúng số");
        FolioRules.MsgRefundCap(Money(), wholeOrder: false).Should().EndWith("tối đa 0", "trần không âm, định dạng FormatMoney");
        // «Bổ sung A-232 (ii)»: giảm giá vượt tiền DV (tiền DV âm) thì huỷ / đảo công nợ cũng không hoàn được ⇒ KHÔNG nối câu công nợ.
        var negativeService = Money(Service(100_000m), Row(Receivable, -20_000m), Service(-200_000m));
        negativeService.Receivable.Should().Be(20_000m);
        FolioRules.MsgRefundCap(negativeService, wholeOrder: false).Should().Be("Hoàn tiền vượt số tiền thật đã thu của bill: chỉ hoàn được tối đa 0");
        FolioRules.MsgRefundCap(negativeService, wholeOrder: true).Should().Be("Hoàn tiền vượt số tiền thật đã thu của đơn: chỉ hoàn được tối đa 0");
        FolioRules.MsgRefundCap(Money(Service(0m), Row(Receivable, -20_000m)), wholeOrder: false).Should().EndWith("ghi lại số đúng", "tiền DV đúng 0 vẫn nối (không âm)");
        FolioRules.MsgBillPrefix(null, 1).Should().Be("Bill (sổ quỹ chung, trang 1): ");
        FolioRules.MsgBillPrefix(77, 2).Should().Be("Bill (Folio phòng chưa xếp, trang 2): ");
    }
}
