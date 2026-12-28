using App.Modules.PMS.Application;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using K = App.Modules.PMS.Application.FolioReceiptTotalKeys;

namespace App.Tests.PMS.Modules.Folio;

/// <summary>
/// Nội dung phiếu đưa cho khách (F-08-07 R-08-07-8, R-08-07-9; dev 2026-12-28 «các con số phải là dương»): không số nào âm, số còn lại vẫn khớp sổ, điều chỉnh gộp vào dòng gốc.
/// </summary>
public sealed class FolioReceiptBuilderTests
{
    private static readonly DateTime Day = new(2026, 12, 22);

    private static Transaction Service(int id, decimal price, decimal quantity = 1, decimal discount = 0, decimal fee = 0, decimal tax = 0, int day = 0, string name = "Minibar", bool products = false) => new()
    {
        Id = id, DateSystem = Day.AddDays(day), ServiceName = name, Nature = 0, Quantity = quantity, Price = price, TotalDiscount = discount, TotalService = fee, TotalTax = tax, Total = (price * quantity) - discount, IsNET = true,
        BillType = (byte)(products ? EBillType.BillItems : EBillType.Default),
    };

    private static Transaction Money(int id, byte? kind, decimal total, int day = 0, string name = "Tiền mặt") => new()
    {
        Id = id, DateSystem = Day.AddDays(day), ServiceName = name, Nature = 1, PaymentKind = kind, Quantity = 1, Price = Math.Abs(total), Total = total,
    };

    /// <summary>Giảm giá toàn đơn như sổ ghi: số lượng −1, giá dương, tiền âm.</summary>
    private static Transaction Discount(int id, decimal amount, bool compensation = false) => new()
    {
        Id = id, DateSystem = Day, ServiceName = "Giảm giá", Nature = 0, Quantity = -1, Price = amount, Total = -amount, IsDiscountTrans = !compensation, BindingCode = compensation ? FolioRules.BindingCompensation : null,
    };

    /// <summary>Dòng điều chỉnh / đảo như sổ ghi: trỏ về dòng gốc, <c>ReferentType</c> Edit, số lượng âm.</summary>
    private static Transaction Edit(int id, Transaction root, decimal total, decimal quantity = -1, decimal? price = null, decimal discount = 0, decimal tax = 0) => new()
    {
        Id = id, DateSystem = Day.AddDays(2), ServiceName = root.ServiceName, Nature = root.Nature, PaymentKind = root.PaymentKind, Quantity = quantity, Price = price ?? root.Price, TotalDiscount = discount, TotalTax = tax,
        Total = total, TotalFirstTax = total, IsNET = root.IsNET, ReferentId = root.Id, ReferentType = 2, BillType = root.BillType,
    };

    private static TransactionItem Item(int id, int transactionId, int product, decimal quantity, decimal price) => new()
    {
        Id = id, TransactionId = transactionId, ProductId = product, ProductName = "SP" + product, Quantity = quantity, Price = price, Total = quantity * price,
    };

    private static (List<FolioReceiptLineDTO> Lines, List<FolioReceiptPaymentDTO> Payments, FolioReceiptSums Sums) Build(params Transaction[] rows) => FolioReceiptBuilder.Build(rows, []);

    private static (string Key, decimal Amount)[] Totals(params Transaction[] rows) => [.. FolioReceiptBuilder.Totals(Build(rows).Sums).Select(x => (x.Key, x.Amount))];

    // ───────────── Hai bảng và phần tổng ─────────────

    [Fact]
    public void ViDuDacTa_MoiSoDuong_CongNoTachRieng_ConPhaiTraKhopSo()
    {
        Totals(Service(1, 1_155_000m), Money(2, 0, -600_000m), Money(3, 1, -200_000m), Money(4, 2, 50_000m), Money(5, 3, -205_000m)).Should().Equal(
            (K.Service, 1_155_000m), (K.Payable, 1_155_000m), (K.Paid, 800_000m), (K.Refunded, 50_000m), (K.Receivable, 205_000m), (K.Remaining, 200_000m));
    }

    [Fact]
    public void GiamGiaVaDenBu_KhongThanhDongCuaBang_CongVaoGiamGia_SoDuong()
    {
        Transaction[] rows = [Service(1, 1_000_000m), Discount(2, 50_000m), Discount(3, 20_000m, compensation: true), Money(4, 0, -930_000m)];

        Build(rows).Lines.Should().ContainSingle().Which.Total.Should().Be(1_000_000m, "dòng giảm giá không nằm trong bảng dịch vụ");
        Totals(rows).Should().Equal((K.Service, 1_000_000m), (K.Discount, 70_000m), (K.Payable, 930_000m), (K.Paid, 930_000m), (K.Remaining, 0m));
    }

    [Fact]
    public void ThanhToan_ThuOCotSoTien_HoanOCotHoanLai_KhongSoAm()
    {
        var payments = Build(Money(1, null, -500_000m), Money(2, 1, -200_000m), Money(3, 2, 100_000m), Money(4, 3, -300_000m)).Payments;

        payments.Select(x => (x.Amount, x.RefundAmount)).Should().Equal((500_000m, null), (200_000m, null), (null, 100_000m), (300_000m, null));
        payments.Where(x => x.IsVoid).Should().BeEmpty("thu và hoàn tiền thật đều có tiền trao tay");
        payments.Select(x => x.Name).Should().OnlyContain(x => x == "Tiền mặt", "dòng thường giữ nguyên tên dịch vụ");
    }

    [Fact]
    public void KhachTraThua_DoiNhanThayViInSoAm()
        => Totals(Service(1, 100_000m), Money(2, 0, -150_000m)).Should().Equal((K.Service, 100_000m), (K.Payable, 100_000m), (K.Paid, 150_000m), (K.RemainingBack, 50_000m));

    [Fact]
    public void ChiCoDatCoc_BoDongBangKhong_VanCoSoConLai()
        => Totals(Money(1, 1, -300_000m)).Should().Equal((K.Paid, 300_000m), (K.RemainingBack, 300_000m));

    [Fact]
    public void ChuaTraDongNao_ChiTienDichVu_VaConPhaiTra_DongConLaiIndam()
    {
        var totals = FolioReceiptBuilder.Totals(Build(Service(1, 80_000m)).Sums);

        totals.Select(x => (x.Key, x.Strong)).Should().Equal((K.Service, false), (K.Payable, true), (K.Remaining, true));
    }

    [Fact]
    public void XepTheoNgayRoiMa_KhongNhomTheoLoai()
        => Build(Service(5, 1m, day: 1), Service(9, 1m), Service(3, 1m, day: 1), Service(8, 1m)).Lines.Select(x => x.Id).Should().Equal(8, 9, 3, 5);

    [Fact]
    public void PhiVaThue_ChiCuaCacDongTrongBang_SauDieuChinh()
    {
        var root = Service(1, 100_000m, fee: 5_000m, tax: 8_000m);
        var sums = Build(root, Edit(2, root, -50_000m, quantity: -0.5m, tax: -4_000m), Discount(3, 10_000m)).Sums;

        (sums.Fee, sums.Tax).Should().Be((5_000m, 4_000m));
    }

    // ───────────── Gộp điều chỉnh vào dòng gốc ─────────────

    [Fact]
    public void BotTronSoLuong_GiamSoLuong_KhongThemDong()
    {
        var root = Service(1, 20_000m, quantity: 3);

        var line = Build(root, Edit(2, root, -20_000m, quantity: -1)).Lines.Should().ContainSingle().Subject;

        (line.Quantity, line.Price, line.TotalDiscount, line.Total).Should().Be((2m, 20_000m, 0m, 40_000m));
    }

    [Fact]
    public void BotTronSoLuong_LechLamTronMotDong_VanGiamSoLuong_ChietKhauCungGiam()
    {
        var root = Service(1, 33_333m, quantity: 3, discount: 10_000m);   // 89.999

        var line = Build(root, Edit(2, root, -30_000m, quantity: -1, discount: -3_333m)).Lines.Single();

        (line.Quantity, line.TotalDiscount, line.Total).Should().Be((2m, 6_667m, 59_999m));
    }

    [Fact]
    public void GiamMotPhanTien_GiuSoLuongVaDonGia_PhanGiamVaoChietKhau_CongVanKhop()
    {
        var root = Service(1, 1_500_000m);

        var line = Build(root, Edit(2, root, -500_000m, quantity: -0.333m)).Lines.Single();

        (line.Quantity, line.Price, line.TotalDiscount, line.Total).Should().Be((1m, 1_500_000m, 500_000m, 1_000_000m));
        ((line.Quantity * line.Price) - line.TotalDiscount).Should().Be(line.Total, "khách nhẩm SL × đơn giá − chiết khấu phải ra thành tiền");
    }

    [Fact]
    public void GiamNuaTien_KhongInNuaDem()
    {
        var root = Service(1, 1_000_000m);

        var line = Build(root, Edit(2, root, -500_000m, quantity: -0.5m)).Lines.Single();

        (line.Quantity, line.TotalDiscount).Should().Be((1m, 500_000m), "đúng tỷ lệ nhưng «0,5 đêm» không đọc được");
    }

    /// <summary>Dòng sổ thật do <see cref="FolioMath.Compute"/> tính; <paramref name="isNet"/> = giá đã gồm phí và thuế.</summary>
    private static Transaction Computed(int id, decimal price, decimal quantity, decimal discountRate, decimal taxRate, decimal serviceRate, bool isNet)
    {
        var x = FolioMath.Compute(price, quantity, discountRate, 0m, taxRate, serviceRate, isNet);
        return new Transaction
        {
            Id = id, DateSystem = Day, ServiceName = "Tiền phòng", Nature = 0, Quantity = quantity, Price = price, IsNET = isNet, BillType = (byte)EBillType.Default,
            TotalDiscount = x.TotalDiscount, TotalFirstTax = x.TotalFirstTax, TotalService = x.TotalService, TotalTax = x.TotalTax, Total = x.Total,
        };
    }

    /// <summary>Dòng điều chỉnh giảm <paramref name="rate"/> phần tiền của gốc, chia theo tỷ lệ như lệnh Điều chỉnh sau Check-out.</summary>
    private static Transaction Share(int id, Transaction root, decimal rate)
    {
        var row = Edit(id, root, 0m, quantity: -Math.Round(root.Quantity * rate, 3), discount: -FolioMath.Round(root.TotalDiscount * rate));
        (row.TotalFirstTax, row.TotalService, row.TotalTax) = (-FolioMath.Round(root.TotalFirstTax * rate), -FolioMath.Round(root.TotalService * rate), -FolioMath.Round(root.TotalTax * rate));
        row.Total = row.TotalFirstTax + row.TotalService + row.TotalTax;
        return row;
    }

    [Theory]
    [InlineData(1, 0, false)]   // một đêm, giảm nửa tiền ⇒ vào chiết khấu
    [InlineData(1, 0, true)]
    [InlineData(1, 10, false)]   // gốc đã có chiết khấu
    [InlineData(1, 10, true)]
    [InlineData(4, 10, false)]   // giảm nửa của bốn ⇒ bớt trọn hai
    [InlineData(4, 10, true)]
    public void GiamNuaTien_CoThuePhi_KhachNhamRaDung_CaGiaGomLanChuaGomThue(int quantity, int discountRate, bool isNet)
    {
        var root = Computed(1, 1_000_000m, quantity, discountRate, taxRate: 10m, serviceRate: 5m, isNet);

        var content = Build(root, Share(2, root, 0.5m));
        var line = content.Lines.Single();

        line.Total.Should().Be(root.Total - FolioMath.Round(root.TotalFirstTax / 2) - FolioMath.Round(root.TotalService / 2) - FolioMath.Round(root.TotalTax / 2));
        var byHand = (line.Quantity * line.Price) - line.TotalDiscount + (isNet ? 0m : content.Sums.Fee + content.Sums.Tax);
        byHand.Should().BeApproximately(line.Total, 3m, "SL × đơn giá − chiết khấu (cộng phí, thuế ghi ở câu cuối phiếu khi giá chưa gồm) = thành tiền");
    }

    [Fact]
    public void DieuChinhHet_KhongInDongNao_KhongTinhVaoTong()
    {
        var root = Service(1, 100_000m);
        var paid = Money(3, 0, -100_000m);
        Transaction[] rows = [root, Edit(2, root, -100_000m), paid, Edit(4, paid, 100_000m)];

        var content = Build(rows);

        content.Lines.Should().BeEmpty();
        content.Payments.Should().BeEmpty();
        Totals(rows).Should().Equal((K.Remaining, 0m));
    }

    [Fact]
    public void DichVuMienPhi_ThanhTien0_VanIn_ViKhachCoDung()
    {
        var line = Build(Service(1, 50_000m, discount: 50_000m)).Lines.Should().ContainSingle().Subject;

        (line.Price, line.TotalDiscount, line.Total).Should().Be((50_000m, 50_000m, 0m), "chỉ dòng bị ĐIỀU CHỈNH về 0 mới bỏ");
    }

    [Fact]
    public void BanTheoSanPham_BotTungSanPham_SanPhamTraHetThiBo_DonGiaLaTongConLai()
    {
        var root = Service(1, 70_000m, products: true);
        var edit = Edit(2, root, -40_000m, price: 40_000m);

        var line = FolioReceiptBuilder.Build([root, edit], [Item(1, 1, 7, 2, 20_000m), Item(2, 1, 8, 1, 30_000m), Item(3, 2, 7, -2, 20_000m), Item(4, 99, 5, 1, 1m)]).Lines.Single();

        (line.Quantity, line.Price, line.TotalDiscount, line.Total).Should().Be((1m, 30_000m, 0m, 30_000m));
        line.Items.Select(x => (x.ProductName, x.Quantity, x.Total)).Should().Equal(("SP8", 1m, 30_000m));
    }

    // ───────────── Điều chỉnh mà dòng gốc không cùng trang ─────────────

    [Fact]
    public void DieuChinhKhongCoDongGoc_GiamDoanhThu_ThanhDongDieuChinhGiam()
    {
        var elsewhere = Service(99, 200_000m);

        Totals(Service(1, 500_000m), Edit(2, elsewhere, -200_000m)).Should().Equal(
            (K.Service, 500_000m), (K.Adjustment, 200_000m), (K.Payable, 300_000m), (K.Remaining, 300_000m));
    }

    [Fact]
    public void ChiConDieuChinhVaHoanTien_DoiNhanPhaiThanhToan()
    {
        var elsewhere = Service(99, 200_000m);

        Totals(Edit(1, elsewhere, -50_000m), Money(2, 2, 50_000m)).Should().Equal(
            (K.Adjustment, 50_000m), (K.PayableBack, 50_000m), (K.Refunded, 50_000m), (K.Remaining, 0m));
    }

    [Fact]
    public void DaoKhoanThu_KhongCoDongGoc_ThanhDongHuyKhoanThu_KhongTruVaoKhachDaTra()
    {
        var elsewhere = Money(99, 0, -500_000m);
        Transaction[] rows = [Edit(1, elsewhere, 500_000m), Money(2, 0, -500_000m, name: "Chuyển khoản")];

        Build(rows).Payments.Select(x => (x.Name, x.Amount, x.RefundAmount, x.IsVoid)).Should().Equal(("Chuyển khoản", 500_000m, null, false), ("Huỷ khoản thu: Tiền mặt", null, 500_000m, true));
        Totals(rows).Should().Equal((K.Paid, 500_000m), (K.RefundedOrVoided, 500_000m), (K.Remaining, 0m));
    }

    [Fact]
    public void DaoKhoanHoanVaDaoCongNo_KhongCoDongGoc_CoTenRieng_VanCongKhop()
    {
        Transaction[] rows = [Edit(1, Money(98, 2, 30_000m), -30_000m), Edit(2, Money(99, 3, -400_000m), 400_000m)];

        Build(rows).Payments.Select(x => (x.Name, x.Amount, x.RefundAmount, x.IsVoid)).Should().Equal(("Huỷ khoản hoàn: Tiền mặt", 30_000m, null, true), ("Huỷ ghi nợ công ty: Tiền mặt", null, 400_000m, true));
        Totals(rows).Should().Equal((K.Paid, 30_000m), (K.ReceivableBack, 400_000m), (K.Remaining, 370_000m));
    }

    [Fact]
    public void DieuChinhTroVaoDieuChinhKhac_HoacTroVong_KhongMatTien()
    {
        var root = Service(1, 100_000m);
        var first = Edit(2, root, -10_000m, quantity: -0.1m);
        var second = Edit(3, first, -5_000m, quantity: -0.05m);
        var loop = Edit(4, root, -1_000m);
        loop.ReferentId = 4;

        var sums = Build(root, first, second, loop).Sums;

        (sums.Service, sums.Adjustment, sums.Money.Service).Should().Be((90_000m, 6_000m, 84_000m));
    }

    [Fact]
    public void DieuChinhKhacBanChatVoiDongGoc_KhongGop_TienKhongLanSangBangKia()
    {
        var paid = Money(1, 0, -100_000m);
        var wrong = Edit(2, paid, -40_000m);
        wrong.Nature = 0;

        var (lines, payments, sums) = Build(paid, wrong);

        lines.Should().BeEmpty();
        payments.Should().ContainSingle().Which.Amount.Should().Be(100_000m, "khoản thu giữ nguyên, phần giảm doanh thu đứng riêng");
        sums.Adjustment.Should().Be(40_000m);
    }

    // ───────────── Bất biến trên nhiều tập dòng sinh ngẫu nhiên ─────────────

    [Fact]
    public void MoiTapDong_KhongSoNaoAm_VaTongKhopSo()
    {
        var random = new Random(20261228);
        for (var round = 0; round < 2_000; round++)
        {
            List<Transaction> rows = [];
            for (var id = 1; id <= random.Next(1, 12); id++)
            {
                var amount = random.Next(1, 3_000) * 1_000m;
                var target = rows.Where(x => x.ReferentType is null && !x.IsDiscountTrans && x.BindingCode is null && rows.All(y => y.ReferentId != x.Id)).OrderBy(_ => random.Next()).FirstOrDefault();
                rows.Add(random.Next(9) switch
                {
                    0 => Discount(id, amount),
                    1 => Discount(id, amount, compensation: true),
                    2 when target is not null => Edit(id, target, -target.Total, quantity: -target.Quantity, discount: -target.TotalDiscount),
                    3 when target is { Nature: 0 } => Edit(id, target, -Math.Ceiling(target.Total / 3m), quantity: -Math.Round(target.Quantity / 3m, 3), discount: -Math.Round(target.TotalDiscount / 3m)),
                    4 => Edit(id, random.Next(2) == 0 ? Service(900 + id, amount) : Money(900 + id, (byte)random.Next(4), 0), random.Next(2) == 0 ? -amount : amount),
                    5 => Money(id, 2, amount),
                    6 => Money(id, 3, -amount),
                    7 => Money(id, (byte)random.Next(2), -amount),
                    _ => Service(id, amount, random.Next(1, 5), discount: random.Next(3) == 0 ? 1_000m : 0m),
                });
            }

            var (lines, payments, sums) = FolioReceiptBuilder.Build(rows, []);
            var totals = FolioReceiptBuilder.Totals(sums);

            lines.SelectMany(x => new[] { x.Quantity, x.Price, x.TotalDiscount, x.Total }).Where(x => x < 0).Should().BeEmpty($"lượt {round}");
            lines.Where(x => Math.Abs((x.Quantity * x.Price) - x.TotalDiscount - x.Total) > 3m * x.Quantity).Should().BeEmpty($"lượt {round}: khách nhẩm SL × đơn giá − chiết khấu phải ra thành tiền");
            payments.Where(x => (x.Amount == null) == (x.RefundAmount == null) || (x.Amount ?? 0) < 0 || (x.RefundAmount ?? 0) < 0).Should().BeEmpty($"lượt {round}: mỗi dòng đúng một số, không âm");
            totals.Where(x => x.Amount < 0).Should().BeEmpty($"lượt {round}");
            totals.Count.Should().BeLessThanOrEqualTo(8, "mẫu in riêng chỉ chứa tám dòng tổng");
            decimal Of(string key, string back) => totals.Where(x => x.Key == key).Sum(x => x.Amount) - totals.Where(x => x.Key == back).Sum(x => x.Amount);
            decimal One(params string[] keys) => totals.Where(x => keys.Contains(x.Key)).Sum(x => x.Amount);
            var payable = Of(K.Payable, K.PayableBack);
            One(K.Service).Should().Be(lines.Sum(x => x.Total));
            payable.Should().Be(One(K.Service) - One(K.Discount) - One(K.Adjustment), $"lượt {round}: phần tổng cộng khớp từ trên xuống");
            var remaining = payable - One(K.Paid) + One(K.Refunded, K.RefundedOrVoided) - Of(K.Receivable, K.ReceivableBack);
            remaining.Should().Be(Of(K.Remaining, K.RemainingBack), $"lượt {round}");
            remaining.Should().Be(rows.Sum(x => x.Total), $"lượt {round}: số còn lại của phiếu = số dư của sổ");
        }
    }

    [Fact]
    public void CongHaiTrang_MoiSoCongRieng_CoKhoanHuyOMotTrangLaDu()
    {
        var first = new FolioReceiptSums(new FolioMoney(1m, 2m, 3m, 4m, 5m), 10m, 20m, 30m, 40m, true, 50m, 60m);
        var second = new FolioReceiptSums(new FolioMoney(100m, 200m, 300m, 400m, 500m), 1_000m, 2_000m, 3_000m, 4_000m, false, 5_000m, 6_000m);

        (first + second).Should().Be(new FolioReceiptSums(new FolioMoney(101m, 202m, 303m, 404m, 505m), 1_010m, 2_020m, 3_030m, 4_040m, true, 5_050m, 6_060m));
        (second + first).Should().Be(first + second);
    }

    [Fact]
    public void MoiMaDongTong_CoNhanTiengViet()
    {
        var keys = typeof(K).GetFields().Where(x => x.IsLiteral).Select(x => (string)x.GetRawConstantValue()!).ToList();

        keys.Should().HaveCount(12).And.OnlyHaveUniqueItems();
        keys.Select(K.Label).Should().OnlyHaveUniqueItems().And.NotContain(string.Empty);
        ((Action)(() => K.Label("la"))).Should().Throw<ArgumentOutOfRangeException>();
    }
}
