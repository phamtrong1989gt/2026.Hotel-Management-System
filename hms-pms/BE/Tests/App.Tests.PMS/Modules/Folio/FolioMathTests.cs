using App.Modules.PMS.Application;

namespace App.Tests.PMS.Modules.Folio;

/// <summary>Hàm tính thuế phí DUY NHẤT (R-08-02-15) và chia ba thành phần có chặn trần (R-08-02-29, còn dùng ở Điều chỉnh sau Check-out) — ví dụ số của SRS ở R-08-02-12 và R-08-02-42. Hàm thuần, không đọc CSDL. (Hàm «phân bổ phần dư lớn nhất» của Điều chỉnh một phần đã gỡ cùng lệnh, Folio decisions #55 / #68.)</summary>
public sealed class FolioMathTests
{
    [Fact]
    public void GiaDaGomThuePhi_SoLuongThapPhan_TachNguoc_NhuViDuSrs()
    {
        // R-08-02-12: giá 99,999, số lượng 0.5, phí 5%, thuế 10%, IsNET ⇒ Total 50,000, phí 2,165, thuế 4,545, giá thuần 43,290.
        var a = FolioMath.Compute(99_999m, 0.5m, 0, 0, taxRate: 10m, serviceRate: 5m, isNet: true);

        a.Total.Should().Be(50_000m);
        a.TotalService.Should().Be(2_165m);
        a.TotalTax.Should().Be(4_545m);
        a.TotalFirstTax.Should().Be(43_290m);
        (a.TotalFirstTax + a.TotalService + a.TotalTax).Should().Be(a.Total);   // CK_Transaction_Total
    }

    [Theory]
    [InlineData(true, -86_580, -4_329, -9_091, -100_000)]
    [InlineData(false, -100_000, -5_000, -10_500, -115_500)]
    public void GiamGiaToanDon_SoLuongAm_CaBonTienAm_NhuViDuSrs(bool isNet, int first, int service, int tax, int total)
    {
        var a = FolioMath.Compute(100_000m, -1, 0, 0, taxRate: 10m, serviceRate: 5m, isNet: isNet);

        (a.TotalFirstTax, a.TotalService, a.TotalTax, a.Total).Should().Be((first, service, tax, total));
    }

    [Fact]
    public void ChietKhauPhanTram_TruVaoGia_RoiTinhPhiVaThue_MangDauCuaGiaNhanSoLuong()
    {
        var a = FolioMath.Compute(20_000m, 3m, discountRate: 10m, 0, taxRate: 10m, serviceRate: 0, isNet: false);

        a.TotalDiscount.Should().Be(6_000m);
        a.TotalFirstTax.Should().Be(54_000m);
        a.TotalTax.Should().Be(5_400m);
        a.Total.Should().Be(59_400m);
    }

    [Fact]
    public void LamTronNuaLen_DoiXungChoSoAm_DongDaoDauBangDungSoAmCuaGoc()
    {
        FolioMath.Round(2.5m).Should().Be(3m);
        FolioMath.Round(-2.5m).Should().Be(-3m);
        var original = FolioMath.Compute(33_333m, 0.5m, 0, 0, 8m, 5m, false);
        var reversal = FolioMath.Compute(33_333m, -0.5m, 0, 0, 8m, 5m, false);
        reversal.Total.Should().Be(-original.Total);
        reversal.TotalTax.Should().Be(-original.TotalTax);
    }

    [Fact]
    public void ChanTranTungThanhPhan_PhanDuDonSangThanhPhanConCho_TongBangDungShare()
    {
        // Lệch ±1 đồng do làm tròn: thuế theo tỷ lệ 35 vượt phần còn lại 34 ⇒ 1 đồng dồn sang giá thuần còn chỗ (còn dùng ở Điều chỉnh sau Check-out — F-08-08).
        var (first, service, tax) = FolioMath.SplitCapped(100m, 60m, 5m, 35m, remainFirst: 61m, remainService: 5m, remainTax: 34m);

        tax.Should().Be(34m);
        first.Should().Be(61m);
        service.Should().Be(5m);
        (first + service + tax).Should().Be(100m);
        var (f2, s2, t2) = FolioMath.SplitCapped(100m, 60m, 5m, 35m, 100m, 100m, 100m);
        (f2, s2, t2).Should().Be((60m, 5m, 35m));
    }
}
