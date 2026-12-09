using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;

namespace App.Tests.PMS.Modules.Folio;

/// <summary>
/// HÀNH VI xem trước tiền MỘT dòng (GET AmountPreview — dev 2026-12-03: mọi hộp chọn dịch vụ hiện Trước thuế phí · Phí · Thuế suất · Tiền thuế · Tổng giống dòng bill). Khoá chính: số xem trước PHẢI BẰNG số lệnh ghi
/// thật lưu xuống (cùng FolioMath.Compute, cùng luật chọn giá / thuế suất) — IsNET tách ngược · không IsNET cộng thêm · phí phục vụ · làm tròn nửa xa số 0 · bán theo sản phẩm · snapshot khi Huỷ và ghi lại ·
/// khoản giảm (đền bù / giảm giá số tiền / %) · chưa đủ dữ liệu · cô lập khách sạn · chỉ đọc. Đột biến đã chạy: xem báo cáo vòng vibe 2026-12-03.
/// </summary>
public sealed class FolioAmountPreviewTests : IDisposable
{
    private readonly FolioRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private async Task<FolioAmountPreviewDTO> PreviewAsync(FolioAmountPreviewQuery query)
    {
        var request = _rig.Request(FolioRig.Owner);
        var response = await request.Service.AmountPreview(query);
        response.Status.Should().BeTrue(response.Message + request.Errors);
        return response.Data;
    }

    private static (decimal?, decimal?, decimal?, decimal?, decimal?) Parts(FolioAmountPreviewDTO d) => (d.TotalDiscount, d.TotalFirstTax, d.TotalService, d.TotalTax, d.Total);

    [Fact]
    public async Task KhongIsNET_CongThuePhi_ChietKhau_BangDungDongLenhGhiLuu()
    {
        var service = _rig.SeedService(_rig.RevenueType, "GIAT", "Giặt ủi", price: 100_000m, tax: 10m, charge: 5m);

        var preview = await PreviewAsync(new FolioAmountPreviewQuery { ServiceId = service, Quantity = 2m, DiscountRate = 10m });
        var request = _rig.Request(FolioRig.Owner);
        var id = await _rig.PostAsync(request, service, 2m, "amt-1", discountRate: 10m);
        var row = (await request.RowsAsync()).Single(x => x.Id == id);

        preview.Ready.Should().BeTrue(preview.Message);
        preview.IsNET.Should().BeFalse();
        (preview.TaxRate, preview.ServiceRate, preview.Price, preview.Quantity).Should().Be((10m, 5m, 100_000m, 2m));
        Parts(preview).Should().Be((20_000m, 180_000m, 9_000m, 18_900m, 207_900m));
        Parts(preview).Should().Be((row.TotalDiscount, row.TotalFirstTax, row.TotalService, row.TotalTax, row.Total), "xem trước PHẢI bằng dòng lệnh ghi lưu xuống");
    }

    [Fact]
    public async Task IsNET_SoLuongThapPhan_TachNguoc_NhuViDuSrs_VaBangDongGhi()
    {
        var service = _rig.SeedService(_rig.RevenueType, "NET", "Dịch vụ NET", price: 99_999m, tax: 10m, charge: 5m, net: true);

        var preview = await PreviewAsync(new FolioAmountPreviewQuery { ServiceId = service, Quantity = 0.5m });
        var request = _rig.Request(FolioRig.Owner);
        var id = await _rig.PostAsync(request, service, 0.5m, "amt-net");
        var row = (await request.RowsAsync()).Single(x => x.Id == id);

        preview.IsNET.Should().BeTrue();
        Parts(preview).Should().Be((0m, 43_290m, 2_165m, 4_545m, 50_000m));   // R-08-02-12
        Parts(preview).Should().Be((row.TotalDiscount, row.TotalFirstTax, row.TotalService, row.TotalTax, row.Total));
    }

    [Theory]
    [InlineData(12_345, 0.5, 8, 0, false, 6_173, 494, 6_667)]     // 6,172.5 ⇒ 6,173 (nửa lên); thuế 493.84 ⇒ 494
    [InlineData(33_333, 1, 8, 0, false, 33_333, 2_667, 36_000)]   // thuế 2,666.64 ⇒ 2,667
    [InlineData(10_001, 1, 10, 0, true, 9_092, 909, 10_001)]      // tách ngược: thuế 909.18 ⇒ 909, giá thuần = phần còn lại
    public async Task LamTron_NuaXaSo0_TheoTungThanhPhan(int price, double quantity, int tax, int charge, bool net, int first, int taxAmount, int total)
    {
        var service = _rig.SeedService(_rig.RevenueType, "R" + price, "Làm tròn", price: price, tax: tax, charge: charge, net: net);

        var preview = await PreviewAsync(new FolioAmountPreviewQuery { ServiceId = service, Quantity = (decimal)quantity });

        (preview.TotalFirstTax, preview.TotalTax, preview.Total).Should().Be((first, taxAmount, total));
        (preview.TotalFirstTax + preview.TotalService + preview.TotalTax).Should().Be(preview.Total, "CK_Transaction_Total");
    }

    [Fact]
    public async Task GiaNhapTay_ChiDungKhiDichVuChoSuaGia()
    {
        var locked = _rig.SeedService(_rig.RevenueType, "KHOA", "Giá khoá", price: 50_000m);
        var editable = _rig.SeedService(_rig.RevenueType, "SUA", "Giá sửa được", price: 50_000m, editPrice: true);

        var a = await PreviewAsync(new FolioAmountPreviewQuery { ServiceId = locked, Quantity = 1m, Price = 70_000m });
        var b = await PreviewAsync(new FolioAmountPreviewQuery { ServiceId = editable, Quantity = 1m, Price = 70_000m });

        (a.Price, a.Total).Should().Be((50_000m, 50_000m), "IsAllowEditPrice tắt ⇒ giá niêm yết (R-08-02-10)");
        (b.Price, b.Total).Should().Be((70_000m, 70_000m));
    }

    [Fact]
    public async Task BanTheoSanPham_GiaLaTongDongSanPham_BangDongGhi()
    {
        var service = _rig.SeedService(_rig.RevenueType, "MINI", "Minibar", tax: 10m, charge: 5m, billItems: true);
        var coke = _rig.SeedProduct("COKE", "Coca", 15_000m, service);
        var nuts = _rig.SeedProduct("NUTS", "Hạt", 33_333m, service);
        List<FolioProductLine> lines = [new() { ProductId = coke, Quantity = 2m }, new() { ProductId = nuts, Quantity = 0.5m }];

        var preview = await PreviewAsync(new FolioAmountPreviewQuery { ServiceId = service, Products = lines });
        var request = _rig.Request(FolioRig.Owner);
        var response = await request.Service.PostService(_rig.Service(service, 0m, "amt-items", products: lines));
        response.Status.Should().BeTrue(response.Message + request.Errors);
        var row = (await request.RowsAsync()).Single(x => x.ServiceId == service);

        (preview.Price, preview.Quantity).Should().Be((46_667m, 1m));   // 30,000 + làm tròn(16,666.5) = 16,667
        Parts(preview).Should().Be((row.TotalDiscount, row.TotalFirstTax, row.TotalService, row.TotalTax, row.Total));
    }

    [Theory]
    [InlineData(false, -100_000, -5_000, -10_500, -115_500)]
    [InlineData(true, -86_580, -4_329, -9_091, -100_000)]
    public async Task KhoanGiam_SoLuongAm1_NhuGiamGiaToanDonSrs(bool net, int first, int service, int tax, int total)
    {
        var discount = _rig.SeedService(_rig.RevenueType, "GG", "Giảm giá", tax: 10m, charge: 5m, net: net, discount: true);

        var preview = await PreviewAsync(new FolioAmountPreviewQuery { Kind = FolioService.PreviewReduce, ServiceId = discount, Amount = 100_000m });

        (preview.Price, preview.Quantity).Should().Be((100_000m, -1m));
        (preview.TotalFirstTax, preview.TotalService, preview.TotalTax, preview.Total).Should().Be((first, service, tax, total));   // R-08-02-42
    }

    [Fact]
    public async Task DenBu_KhongChonDichVu_LayDichVuGanCompensation()
    {
        _rig.SeedService(_rig.RevenueType, "DB", "Đền bù", tax: 10m, binding: FolioRules.BindingCompensation);

        var preview = await PreviewAsync(new FolioAmountPreviewQuery { Kind = FolioService.PreviewReduce, BindingCode = "compensation", Amount = 200_000m });

        preview.ServiceName.Should().Be("Đền bù");
        (preview.TotalFirstTax, preview.TotalTax, preview.Total).Should().Be((-200_000m, -20_000m, -220_000m));
    }

    [Fact]
    public async Task GiamPhanTram_CoSoLaTongBill_ChiDichVuIsNET()
    {
        var net = _rig.SeedService(_rig.RevenueType, "GGN", "Giảm NET", tax: 10m, charge: 5m, net: true, discount: true);
        var notNet = _rig.SeedService(_rig.RevenueType, "GGK", "Giảm không NET", tax: 10m, discount: true);
        _rig.SeedTransaction(_rig.Reservation, _rig.Room, _rig.WaterService, 150_000m);
        _rig.SeedTransaction(_rig.Reservation, _rig.Room, _rig.WaterService, 50_000m);
        _rig.SeedTransaction(_rig.Reservation, _rig.Room, _rig.WaterService, 999_000m, page: 2);   // bill khác (trang 2) không vào cơ sở
        FolioAmountPreviewQuery Query(int id) => new() { Kind = FolioService.PreviewReducePercent, ServiceId = id, Percent = 12.5m, ReservationId = _rig.Reservation, FolioReservationRoomId = _rig.Room, Page = 1 };

        var ok = await PreviewAsync(Query(net));
        var blocked = await PreviewAsync(Query(notNet));

        ok.Basis.Should().Be(200_000m);
        (ok.Price, ok.Total).Should().Be((25_000m, -25_000m), "12.5% của 200,000 ⇒ 25,000, IsNET ⇒ Tổng = −số giảm");
        (ok.TotalFirstTax + ok.TotalService + ok.TotalTax).Should().Be(ok.Total);
        blocked.Ready.Should().BeFalse();
        blocked.Message.Should().Be(FolioRules.MsgDiscountNotNet);
    }

    [Fact]
    public async Task HuyVaGhiLai_CungDichVu_DungSnapshotThueCuaGiaoDichCu_DoiDichVuThiTheoDichVuMoi()
    {
        var service = _rig.SeedService(_rig.RevenueType, "SPA", "Spa", price: 100_000m, tax: 10m);
        var request = _rig.Request(FolioRig.Owner);
        var old = await _rig.PostAsync(request, service, 1m, "amt-old");
        using (var cmd = _rig.Base.Connection.CreateCommand())
        {
            cmd.CommandText = $"UPDATE \"Service\" SET \"TaxRate\" = '8.0', \"Price\" = '120000.0' WHERE \"Id\" = {service}";
            cmd.ExecuteNonQuery();
        }

        var replace = await PreviewAsync(new FolioAmountPreviewQuery { ServiceId = service, TransactionId = old, Quantity = 1m });
        var fresh = await PreviewAsync(new FolioAmountPreviewQuery { ServiceId = service, Quantity = 1m });

        (replace.TaxRate, replace.Price, replace.Total).Should().Be((10m, 100_000m, 110_000m), "cùng dịch vụ ⇒ snapshot của giao dịch cũ (R-08-04-33)");
        (fresh.TaxRate, fresh.Price, fresh.Total).Should().Be((8m, 120_000m, 129_600m));
    }

    [Fact]
    public async Task ChuaDuDuLieu_KhongTinh_CoLyDo_KhongGhiGi()
    {
        var before = _rig.Transactions();

        var noQuantity = await PreviewAsync(new FolioAmountPreviewQuery { ServiceId = _rig.WaterService });
        var negative = await PreviewAsync(new FolioAmountPreviewQuery { ServiceId = _rig.WaterService, Quantity = -1m });
        var noAmount = await PreviewAsync(new FolioAmountPreviewQuery { Kind = FolioService.PreviewReduce, ServiceId = _rig.WaterService });

        noQuantity.Ready.Should().BeFalse();
        noQuantity.Message.Should().Be(FolioRules.MsgQuantityZero);
        noQuantity.Total.Should().BeNull();
        negative.Message.Should().Be(FolioRules.MsgQuantityNegative);
        noAmount.Message.Should().Be(FolioRules.MsgAmountZero);
        _rig.Transactions().Should().Be(before, "xem trước chỉ đọc");
        _rig.Requests().Should().Be(0);
    }

    [Fact]
    public async Task DenBu_ChuaGanDichVu_CauCuaLenhGhi()
    {
        var response = await _rig.Request(FolioRig.Owner).Service.AmountPreview(new FolioAmountPreviewQuery { Kind = FolioService.PreviewReduce, BindingCode = FolioRules.BindingCompensation, Amount = 1_000m });

        response.Status.Should().BeFalse();
        response.Message.Should().Be("Khách sạn chưa cấu hình dịch vụ đền bù");
    }

    [Fact]
    public async Task DichVuKhachSanKhac_DuLieuKhongTonTai()
    {
        var other = _rig.SeedService(_rig.RevenueType, "H2", "Khách sạn 2", price: 10_000m, hotelId: 2);
        var request = _rig.Request(FolioRig.Owner);

        var response = await request.Service.AmountPreview(new FolioAmountPreviewQuery { ServiceId = other, Quantity = 1m });

        response.Status.Should().BeFalse();
        response.Message.Should().Be(FolioRules.MsgNotFound);
    }
}
