using App.Modules.PMS.Application;

namespace App.Tests.PMS.Modules.Folio;

/// <summary>Hàm tính thuế phí DUY NHẤT (R-08-02-15) và phân bổ phần dư lớn nhất (R-08-02-29) — ví dụ số của SRS ở R-08-02-12 và R-08-02-42. Hàm thuần, không đọc CSDL.</summary>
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

    [Theory]
    [InlineData(100, new[] { 3, 3, 3 }, new[] { 100, 100, 100 })]
    [InlineData(10, new[] { 1, 1, 1 }, new[] { 10, 10, 10 })]
    [InlineData(1, new[] { 5, 5, 5 }, new[] { 10, 10, 10 })]
    public void PhanBo_TongDungBangD_KhongGocNaoGiamQuaConLai(int total, int[] ids, int[] remains)
    {
        var pool = ids.Select((id, index) => (Id: id * 10 + index, Remain: (decimal)remains[index])).ToList();

        var shares = FolioMath.Allocate(total, pool);

        shares.Values.Sum().Should().Be(total);
        pool.Should().OnlyContain(x => shares[x.Id] <= x.Remain);
    }

    [Fact]
    public void PhanBo_HoaThiGocIdLonHonDuocTruoc()
    {
        var shares = FolioMath.Allocate(1, [(1, 10m), (2, 10m)]);

        shares[2].Should().Be(1m);
        shares[1].Should().Be(0m);
    }
}
