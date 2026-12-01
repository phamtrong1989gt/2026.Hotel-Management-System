using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using Microsoft.EntityFrameworkCore;
using Entity = App.Modules.PMS.Domain.Transaction;
using ItemEntity = App.Modules.PMS.Domain.TransactionItem;

namespace App.Tests.PMS.Modules.Folio;

/// <summary>
/// HÀNH VI Điều chỉnh một phần (K13; R-08-02-26…30): bốn kiểu, vượt số lượng còn lại, CỘNG DỒN theo ProductId (vòng sửa #31 major 1), tổng phân bổ = D, ADJUST_MIN_QTY, AMOUNT_ZERO, dòng cuối lấy phần còn lại, chặn trần từng thành phần.
/// Đột biến đã chạy (báo cáo vòng sửa): tách dòng cùng sản phẩm · bỏ nhánh «làm hết» · bỏ Allocate +1 · bỏ kiểm vượt tổng · bỏ ADJUST_MIN_QTY · bỏ AMOUNT_ZERO · bỏ dồn dư SplitCapped.
/// </summary>
public sealed class FolioAdjustTests : IDisposable
{
    private readonly FolioRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private AdjustFolioPartialCommand Adjust(string requestId, string mode, params int[] ids) => new()
    {
        ReservationId = _rig.Reservation, TransactionIds = [.. ids], Mode = mode, Reason = "Khách trả lại", ExpectedDate = FolioRig.Today, RequestId = requestId,
    };

    private async Task<(int Service, int P1, int P2)> BillItemServiceAsync()
    {
        var service = _rig.SeedService(_rig.RevenueType, "BUFFET", "Quầy bar", billItems: true);
        return (service, _rig.SeedProduct("P1", "Bia", 5_000m, service), _rig.SeedProduct("P2", "Nước ngọt", 7_000m, service));
    }

    [Fact]
    public async Task Quantity_TraTungPhan_VuotConLaiBiChan_DongCuoiLayPhanConLai_TongBangDungGoc()
    {
        var service = _rig.SeedService(_rig.RevenueType, "HANG", "Hàng", price: 3_333m, tax: 10m);
        var request = _rig.Request(FolioRig.Owner);
        var rootId = await _rig.PostAsync(request, service, 3m, "root");
        var root = (await request.RowsAsync()).Single();
        root.Total.Should().Be(10_999m);

        for (var i = 1; i <= 3; i++)
        {
            var command = Adjust("adj-" + i, "quantity", rootId);
            command.Quantity = 1m;
            var response = await request.Service.AdjustPartial(command);
            response.Status.Should().BeTrue(response.Message + request.Errors);
        }

        var rows = await request.RowsAsync();
        var adjustments = rows.Where(x => x.ReferentId == rootId).ToList();
        adjustments.Should().HaveCount(3).And.OnlyContain(x => x.ReferentType == 2 && x.Quantity == -1m && x.Page == 1 && x.ShiftId == null);
        adjustments.Sum(x => x.Total).Should().Be(-root.Total, "dòng làm hết số lượng lấy PHẦN CÒN LẠI nên nhiều lần trả cộng đúng bằng gốc (R-08-02-27)");
        adjustments.Sum(x => x.TotalTax).Should().Be(-root.TotalTax);
        rows.Single(x => x.Id == rootId).Total.Should().Be(10_999m, "giao dịch gốc KHÔNG đổi");

        var over = Adjust("adj-4", "quantity", rootId);
        over.Quantity = 0.001m;
        var overResponse = await request.Service.AdjustPartial(over);
        overResponse.Status.Should().BeFalse();
        overResponse.Data.ResultCode.Should().Be("ADJUST_EXCEEDS");
    }

    [Fact]
    public async Task Quantity_VuotSoLuongConLai_BiChan_KhongGhi()
    {
        var request = _rig.Request(FolioRig.Owner);
        var rootId = await _rig.PostAsync(request, _rig.WaterService, 2m, "root");
        var command = Adjust("adj-1", "quantity", rootId);
        command.Quantity = 2.5m;

        var response = await request.Service.AdjustPartial(command);

        await _rig.AssertRejectedAsync(request, response, "ADJUST_EXCEEDS", 1);
    }

    [Fact]
    public async Task Quantity_RaDongBangKhong_BiChan_AMOUNT_ZERO_KhongTruSoLuongConLai()
    {
        var service = _rig.SeedService(_rig.RevenueType, "RE", "Rẻ", price: 1m);
        var request = _rig.Request(FolioRig.Owner);
        var rootId = await _rig.PostAsync(request, service, 100m, "root");
        var command = Adjust("adj-1", "quantity", rootId);
        command.Quantity = 0.001m;

        var response = await request.Service.AdjustPartial(command);

        await _rig.AssertRejectedAsync(request, response, "AMOUNT_ZERO", 1);
    }

    [Fact]
    public async Task Products_CungMotSanPhamTachHaiDong_CongDonNenVuotConLaiBiChan()
    {
        var (service, p1, _) = await BillItemServiceAsync();
        var request = _rig.Request(FolioRig.Owner);
        var created = await request.Service.PostService(_rig.Service(service, 0, "root", products: [new FolioProductLine { ProductId = p1, Quantity = 2m }]));
        created.Status.Should().BeTrue(created.Message + request.Errors);
        var rootId = created.Data.TransactionIds.Single();
        var before = _rig.Transactions();

        var tooMuch = Adjust("adj-1", "products", rootId);
        tooMuch.Products = [new FolioProductLine { ProductId = p1, Quantity = 2m }, new FolioProductLine { ProductId = p1, Quantity = 2m }];
        var rejected = await request.Service.AdjustPartial(tooMuch);

        await _rig.AssertRejectedAsync(request, rejected, "ADJUST_EXCEEDS", before);
        rejected.Message.Should().Contain("Bia");
    }

    [Fact]
    public async Task Products_TraMotPhan_DongAmDungGia_ConLaiGiamDan_TraHetRoiVuotBiChan()
    {
        var (service, p1, p2) = await BillItemServiceAsync();
        var request = _rig.Request(FolioRig.Owner);
        var created = await request.Service.PostService(_rig.Service(service, 0, "root", products: [new FolioProductLine { ProductId = p1, Quantity = 2m }, new FolioProductLine { ProductId = p2, Quantity = 1m }]));
        var rootId = created.Data.TransactionIds.Single();
        (await request.RowsAsync()).Single().Total.Should().Be(17_000m);

        var split = Adjust("adj-1", "products", rootId);
        split.Products = [new FolioProductLine { ProductId = p1, Quantity = 1m }, new FolioProductLine { ProductId = p1, Quantity = 1m }];
        var first = await request.Service.AdjustPartial(split);
        first.Status.Should().BeTrue(first.Message + request.Errors);

        var adjustment = (await request.RowsAsync()).Single(x => x.Id == first.Data.TransactionIds.Single());
        adjustment.Quantity.Should().Be(-1m);
        adjustment.Price.Should().Be(10_000m);
        adjustment.Total.Should().Be(-10_000m);
        var items = await request.Db.Set<ItemEntity>().AsNoTracking().Where(x => x.TransactionId == adjustment.Id).ToListAsync();
        items.Should().ContainSingle().Which.Should().Match<ItemEntity>(x => x.ProductId == p1 && x.Quantity == -2m && x.Price == 5_000m && x.Total == -10_000m);

        var again = Adjust("adj-2", "products", rootId);
        again.Products = [new FolioProductLine { ProductId = p1, Quantity = 1m }];
        var exceeded = await request.Service.AdjustPartial(again);
        exceeded.Status.Should().BeFalse();
        exceeded.Data.ResultCode.Should().Be("ADJUST_EXCEEDS");
    }

    [Fact]
    public async Task Percent_NhieuGoc_TongPhanBoBangDungD_KhongGocNaoGiamQuaConLai()
    {
        var request = _rig.Request(FolioRig.Owner);
        var a = _rig.SeedService(_rig.RevenueType, "A", "A", price: 10_000m);
        var b = _rig.SeedService(_rig.RevenueType, "B", "B", price: 20_000m);
        var rootA = await _rig.PostAsync(request, a, 1m, "ra");
        var rootB = await _rig.PostAsync(request, b, 1m, "rb");
        var command = Adjust("adj-1", "amount", rootA, rootB);
        command.Amount = 10_001m;

        var response = await request.Service.AdjustPartial(command);

        response.Status.Should().BeTrue(response.Message + request.Errors);
        var rows = (await request.RowsAsync()).Where(x => x.ReferentType == 2).ToList();
        rows.Sum(x => x.Total).Should().Be(-10_001m, "tổng phân bổ = D (phần dư lớn nhất)");
        rows.Should().OnlyContain(x => Math.Abs(x.Total) <= 20_000m);
        rows.Single(x => x.ReferentId == rootA).Total.Should().Be(-3_334m);
        rows.Single(x => x.ReferentId == rootB).Total.Should().Be(-6_667m);
        rows.Should().OnlyContain(x => x.Quantity < 0m && x.Quantity >= -1m);
    }

    [Fact]
    public async Task Amount_VuotTongConLai_BiChan_ADJUST_EXCEEDS()
    {
        var request = _rig.Request(FolioRig.Owner);
        var a = _rig.SeedService(_rig.RevenueType, "A", "A", price: 10_000m);
        var b = _rig.SeedService(_rig.RevenueType, "B", "B", price: 20_000m);
        var rootA = await _rig.PostAsync(request, a, 1m, "ra");
        var rootB = await _rig.PostAsync(request, b, 1m, "rb");
        var command = Adjust("adj-1", "amount", rootA, rootB);
        command.Amount = 30_001m;

        var response = await request.Service.AdjustPartial(command);

        await _rig.AssertRejectedAsync(request, response, "ADJUST_EXCEEDS", 2);
    }

    [Fact]
    public async Task Percent_GocChiConSoLuongToiThieu_ChuaGiamHet_ADJUST_MIN_QTY()
    {
        var service = _rig.SeedService(_rig.RevenueType, "DAT", "Đắt", price: 1_000_000m);
        var request = _rig.Request(FolioRig.Owner);
        var rootId = await _rig.PostAsync(request, service, 0.001m, "root");
        var command = Adjust("adj-1", "percent", rootId);
        command.Percent = 50m;

        var response = await request.Service.AdjustPartial(command);

        await _rig.AssertRejectedAsync(request, response, "ADJUST_MIN_QTY", 1);
    }

    [Fact]
    public async Task GocKhongHopLe_DieuChinhDongDieuChinh_VaKhacBill_BiChan()
    {
        var request = _rig.Request(FolioRig.Owner);
        var rootId = await _rig.PostAsync(request, _rig.WaterService, 2m, "root");
        var other = await _rig.PostAsync(request, _rig.WaterService, 1m, "other", page: 2);
        var one = Adjust("adj-1", "quantity", rootId);
        one.Quantity = 1m;
        var made = await request.Service.AdjustPartial(one);
        made.Status.Should().BeTrue(made.Message);

        var onAdjustment = Adjust("adj-2", "quantity", made.Data.TransactionIds.Single());
        onAdjustment.Quantity = 1m;
        var twoBills = Adjust("adj-3", "percent", rootId, other);
        twoBills.Percent = 10m;

        var first = await request.Service.AdjustPartial(onAdjustment);
        var second = await request.Service.AdjustPartial(twoBills);

        first.Data.ResultCode.Should().Be("ADJUST_SOURCE_INVALID");
        second.Data.ResultCode.Should().Be("ADJUST_SOURCE_INVALID");
    }

    [Fact]
    public void ChanTranTungThanhPhan_PhanDuDonSangThanhPhanConCho_TongBangDungShare()
    {
        // Lệch ±1 đồng do làm tròn: thuế theo tỷ lệ 35 vượt phần còn lại 34 ⇒ 1 đồng dồn sang giá thuần còn chỗ.
        var (first, service, tax) = FolioMath.SplitCapped(100m, 60m, 5m, 35m, remainFirst: 61m, remainService: 5m, remainTax: 34m);

        tax.Should().Be(34m);
        first.Should().Be(61m);
        service.Should().Be(5m);
        (first + service + tax).Should().Be(100m);
        var (f2, s2, t2) = FolioMath.SplitCapped(100m, 60m, 5m, 35m, 100m, 100m, 100m);
        (f2, s2, t2).Should().Be((60m, 5m, 35m));
    }
}
