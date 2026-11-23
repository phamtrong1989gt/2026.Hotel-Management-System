using App.Modules.PMS.Application;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.TaxAndServiceCharge;

/// <summary>Luật THUẦN của mức thuế phí (<c>TaxAndServiceChargeRules</c>): miền Mức theo Loại (R-02-13-3/4/11), nhận ra mức mặc định của khách sạn (R-02-13-10), câu báo chặn, chuẩn hoá số.</summary>
public sealed class TaxAndServiceChargeRulesTests
{
    private const ETaxServiceChargeType Tax = ETaxServiceChargeType.Tax;
    private const ETaxServiceChargeType Charge = ETaxServiceChargeType.ServiceCharge;

    [Theory]
    [InlineData(0)]
    [InlineData(5)]
    [InlineData(8)]
    [InlineData(10)]
    [InlineData(10.00)]
    public void Thue_ChiNhan_0_5_8_10(double percentage)
        => TaxAndServiceChargeRules.ValidatePercentage(Tax, (decimal)percentage).Should().BeNull();

    [Theory]
    [InlineData(1)]
    [InlineData(7)]
    [InlineData(9.99)]
    [InlineData(5.5)]
    [InlineData(100)]
    [InlineData(-5)]
    [InlineData(11)]
    public void Thue_NgoaiBonMuc_BiTuChoi_CauThueSuat(double percentage)
        => TaxAndServiceChargeRules.ValidatePercentage(Tax, (decimal)percentage).Should().Be("Thuế suất chỉ nhận 0, 5, 8 hoặc 10");

    [Theory]
    [InlineData(0)]
    [InlineData(5)]
    [InlineData(7.5)]
    [InlineData(7.55)]
    [InlineData(12.3)]
    [InlineData(100)]
    public void PhiDichVu_0Den100_ToiDa2ChuSoThapPhan_HopLe(double percentage)
        => TaxAndServiceChargeRules.ValidatePercentage(Charge, (decimal)percentage).Should().BeNull();

    [Theory]
    [InlineData(-0.01)]
    [InlineData(100.01)]
    [InlineData(250)]
    [InlineData(5.555)]
    [InlineData(0.001)]
    public void PhiDichVu_NgoaiKhoangHoacQua2ChuSoThapPhan_BiTuChoi_CauPhanTram(double percentage)
        => TaxAndServiceChargeRules.ValidatePercentage(Charge, (decimal)percentage).Should().Be("Mức phần trăm phải từ 0 đến 100, tối đa 2 chữ số thập phân");

    [Fact]
    public void LoaiNgoaiMien_BiTuChoi_CauLoaiKhongHopLe()
        => TaxAndServiceChargeRules.ValidatePercentage((ETaxServiceChargeType)7, 5m).Should().Be("Loại không hợp lệ");

    [Fact]
    public void NhanRaMucMacDinh_SoTheoCap_LoaiVaMuc_KhongNhamGiuaThueVaPhi()
    {
        // Hotel: thuế mặc định 10, phí dịch vụ mặc định 5.
        TaxAndServiceChargeRules.IsHotelDefault(Tax, 10m, 10m, 5m).Should().BeTrue();
        TaxAndServiceChargeRules.IsHotelDefault(Charge, 5m, 10m, 5m).Should().BeTrue();
        TaxAndServiceChargeRules.IsHotelDefault(Tax, 5m, 10m, 5m).Should().BeFalse("5 là phí dịch vụ mặc định, KHÔNG phải thuế mặc định — so theo cặp");
        TaxAndServiceChargeRules.IsHotelDefault(Charge, 10m, 10m, 5m).Should().BeFalse("10 là thuế mặc định, KHÔNG phải phí dịch vụ mặc định");
        TaxAndServiceChargeRules.IsHotelDefault(Tax, 8m, 10m, 5m).Should().BeFalse();
    }

    [Fact]
    public void NhanRaMucMacDinh_CotMacDinhTrong_KhongCoMucMacDinhLoaiDo()
    {
        TaxAndServiceChargeRules.IsHotelDefault(Tax, 10m, null, 5m).Should().BeFalse("khách sạn chưa đặt thuế mặc định");
        TaxAndServiceChargeRules.IsHotelDefault(Charge, 5m, 10m, null).Should().BeFalse("khách sạn chưa đặt phí dịch vụ mặc định");
        TaxAndServiceChargeRules.IsHotelDefault(Tax, 0m, null, null).Should().BeFalse("0 KHÔNG bị coi là «chưa đặt»");
        TaxAndServiceChargeRules.IsHotelDefault(Tax, 0m, 0m, null).Should().BeTrue("thuế mặc định 0 là một mức mặc định thật");
    }

    [Fact]
    public void NhanRaMucMacDinh_SoThapPhan_KhongPhanBietSoChuSo()
    {
        TaxAndServiceChargeRules.IsHotelDefault(Charge, 7.5m, null, 7.500m).Should().BeTrue("7,5 = 7,500 (cột Hotel lưu nhiều chữ số hơn)");
        TaxAndServiceChargeRules.IsHotelDefault(Charge, 7.5m, null, 7.51m).Should().BeFalse();
    }

    [Fact]
    public void CauChanMacDinh_TheoLoai_NguyenVanChucNang()
    {
        TaxAndServiceChargeRules.DefaultLockedMessage(Tax).Should().Be("Mức này đang là mức thuế mặc định của khách sạn, chọn mức mặc định khác ở tab 1 trước");
        TaxAndServiceChargeRules.DefaultLockedMessage(Charge).Should().Be("Mức này đang là mức phí dịch vụ mặc định của khách sạn, chọn mức mặc định khác ở tab 1 trước");
    }

    [Fact]
    public void ChuanHoaSo_BoSoKhongThua_GiaTriKhongDoi_VaHienThiToiDa2ChuSo()
    {
        var normalized = TaxAndServiceChargeRules.Normalize(5.00m);
        normalized.Should().Be(5m);
        normalized.ToString(System.Globalization.CultureInfo.InvariantCulture).Should().Be("5", "5,00 ⇒ «5» để so chữ trên SQLite và nhật ký cùng một dạng");
        TaxAndServiceChargeRules.Normalize(7.50m).ToString(System.Globalization.CultureInfo.InvariantCulture).Should().Be("7.5");
        TaxAndServiceChargeRules.FormatPercentage(5m).Should().Be("5");
        TaxAndServiceChargeRules.FormatPercentage(7.5m).Should().Be("7.5");
        TaxAndServiceChargeRules.FormatPercentage(7.55m).Should().Be("7.55");
    }
}
