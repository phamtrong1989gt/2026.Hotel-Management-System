using System.Data;
using Microsoft.EntityFrameworkCore;

namespace App.Tests.PMS.Modules.Product;

/// <summary>
/// Tắt «Theo dõi tồn kho» (true → false) bằng Đổi giá khi sản phẩm còn tồn khác 0 ở BẤT KỲ kho nào bị từ chối STOCK_REMAINS dưới ô <c>UseWarehouse</c> (R-02-11-30, dev 2026-12-09 «toàn vẹn danh mục»):
/// tồn = Σ Nhập − Σ Xuất + Σ Điều chỉnh có dấu mọi ngày (kể cả ngày tương lai), mọi kho kể cả kho Ngừng sử dụng, tồn ÂM cũng là khác 0; đếm TRONG cùng giao dịch ghi SERIALIZABLE; bật false → true và sản phẩm khác không bị ảnh hưởng.
/// </summary>
public sealed class ProductUseWarehouseStockTests : IDisposable
{
    private const string Import = "0";
    private const string Export = "1";
    private const string Adjustment = "2";

    private readonly ProductServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private async Task<App.Modules.PMS.Application.DTO.ProductDTO> CreateAsync(string code, bool useWarehouse)
    {
        var unit = _rig.Count("SELECT COUNT(*) FROM \"Unit\" WHERE HotelId = 1") > 0 ? (int)_rig.Count("SELECT MIN(Id) FROM \"Unit\" WHERE HotelId = 1") : _rig.SeedUnit("LON");
        var service = _rig.Count("SELECT COUNT(*) FROM \"Service\" WHERE HotelId = 1") > 0 ? (int)_rig.Count("SELECT MIN(Id) FROM \"Service\" WHERE HotelId = 1") : _rig.SeedService(1, "MINIBAR");
        return await _rig.CreateAsync(ProductServiceRig.Dept1, ProductServiceRig.New(unit, code, useWarehouse, service));
    }

    private async Task<App.Modules.PMS.Application.DTO.ProductDTO> OpenAsync(int id) => (await _rig.Request(ProductServiceRig.Dept1).Service.GetById(id)).Data!;

    private async Task<App.Modules.PMS.Application.DTO.ProductDTO> TurnOffAsync(App.Modules.PMS.Application.DTO.ProductDTO product)
        => (await _rig.Request(ProductServiceRig.Dept1).Service.EditPricing(ProductServiceRig.PricingOf(await OpenAsync(product.Id), product.Price, product.ImportPrice, useWarehouse: false)))
            is { Status: true } ok ? ok.Data! : throw new InvalidOperationException("Tắt thất bại");

    private async Task<PTCore.Domain.Core.APIResponse<App.Modules.PMS.Application.DTO.ProductDTO>> TryTurnOffAsync(int productId)
    {
        var current = await OpenAsync(productId);
        return await _rig.Request(ProductServiceRig.Dept1).Service.EditPricing(ProductServiceRig.PricingOf(current, current.Price, current.ImportPrice, useWarehouse: false));
    }

    private string UseWarehouseOf(int productId) => _rig.Rows($"SELECT UseWarehouse FROM \"Product\" WHERE Id = {productId}").Single();

    [Fact]
    public async Task TatTheoDoiTonKho_ConTonOKhoChinh_TuChoiStockRemains_DuoiOUseWarehouse_KhongGhi()
    {
        var product = await CreateAsync("BIA", useWarehouse: true);   // tạo Kho chính tự động (R-02-11-11)
        _rig.SeedStock(1, product.Id, warehouseId: 1, Import, 5, "2026-01-01");
        var logs = _rig.Count($"SELECT COUNT(*) FROM \"Log\" WHERE ObjectId = '{product.Id}'");
        _rig.Isolations.Clear();

        var response = await TryTurnOffAsync(product.Id);

        (response.Status, response.Field).Should().Be((false, "UseWarehouse"));
        response.Message.Should().Be("Còn tồn ở kho Kho chính (5); hãy xuất hoặc điều chỉnh tồn về 0 trước khi tắt Theo dõi tồn kho");
        UseWarehouseOf(product.Id).Should().Be("1", "bị từ chối ⇒ cờ kho giữ nguyên");
        _rig.Count($"SELECT COUNT(*) FROM \"Log\" WHERE ObjectId = '{product.Id}'").Should().Be(logs, "không ghi nhật ký");
        _rig.Isolations.Should().Contain(IsolationLevel.Serializable, "lệnh tắt đếm tồn TRONG giao dịch ghi SERIALIZABLE (lessons #26)");
    }

    [Fact]
    public async Task TatTheoDoiTonKho_TonONhieuKho_KeCaKhoNgungSuDung_NeuTatCaKhoConTon()
    {
        var product = await CreateAsync("BIA", useWarehouse: true);
        _rig.SeedWarehouse(1, "KHO2", active: false);   // kho đã Ngừng sử dụng vẫn tính tồn
        var second = (int)_rig.Count("SELECT Id FROM \"Warehouse\" WHERE Code = 'KHO2'");
        _rig.SeedStock(1, product.Id, 1, Import, 5, "2026-01-01");
        _rig.SeedStock(1, product.Id, second, Import, 2, "2026-01-02");

        var response = await TryTurnOffAsync(product.Id);

        response.Status.Should().BeFalse();
        response.Message.Should().Contain("Kho chính (5)").And.Contain("Kho KHO2 (2)").And.EndWith("hãy xuất hoặc điều chỉnh tồn về 0 trước khi tắt Theo dõi tồn kho");
    }

    [Fact]
    public async Task TatTheoDoiTonKho_ChiTonOKhoNgungSuDung_VanTuChoi()
    {
        var product = await CreateAsync("BIA", useWarehouse: true);
        _rig.SeedWarehouse(1, "KHO2", active: false);
        var second = (int)_rig.Count("SELECT Id FROM \"Warehouse\" WHERE Code = 'KHO2'");
        _rig.SeedStock(1, product.Id, second, Import, 3, "2026-01-02");

        var response = await TryTurnOffAsync(product.Id);

        (response.Status, response.Message).Should().Be((false, "Còn tồn ở kho Kho KHO2 (3); hãy xuất hoặc điều chỉnh tồn về 0 trước khi tắt Theo dõi tồn kho"));
    }

    [Fact]
    public async Task TatTheoDoiTonKho_TonVeKhong_ChoPhep_GhiCoKhoVaNhatKy()
    {
        var product = await CreateAsync("BIA", useWarehouse: true);
        _rig.SeedStock(1, product.Id, 1, Import, 5, "2026-01-01");
        _rig.SeedStock(1, product.Id, 1, Export, 5, "2026-01-03");   // xuất hết ⇒ tồn 0

        var saved = await TurnOffAsync(product);

        saved.UseWarehouse.Should().BeFalse();
        UseWarehouseOf(product.Id).Should().Be("0");
    }

    [Fact]
    public async Task TatTheoDoiTonKho_DieuChinhCoDau_TinhVaoTon()
    {
        var product = await CreateAsync("BIA", useWarehouse: true);
        _rig.SeedStock(1, product.Id, 1, Import, 5, "2026-01-01");
        _rig.SeedStock(1, product.Id, 1, Adjustment, 1, "2026-01-02");   // +1 ⇒ tồn 6
        var plus = await TryTurnOffAsync(product.Id);
        plus.Message.Should().Contain("Kho chính (6)");

        _rig.SeedStock(1, product.Id, 1, Adjustment, -6, "2026-01-03");   // −6 ⇒ tồn 0
        (await TurnOffAsync(product)).UseWarehouse.Should().BeFalse();
    }

    [Fact]
    public async Task TatTheoDoiTonKho_TonAm_CungLaKhacKhong_VaDongNgayTuongLaiCungTinh()
    {
        var product = await CreateAsync("BIA", useWarehouse: true);
        _rig.SeedStock(1, product.Id, 1, Export, 2, "2026-01-01");   // tồn −2
        var negative = await TryTurnOffAsync(product.Id);
        negative.Message.Should().Contain("Kho chính (-2)");

        var other = await CreateAsync("NUOC", useWarehouse: true);
        _rig.SeedStock(1, other.Id, 1, Import, 3, "2099-01-01");   // dòng ngày tương lai vẫn tính
        var future = await TryTurnOffAsync(other.Id);
        (future.Status, future.Field).Should().Be((false, "UseWarehouse"));
    }

    [Fact]
    public async Task TatTheoDoiTonKho_TonChenVaoDauGiaoDich_BiBatDoDemTrongCungGiaoDich()
    {
        var product = await CreateAsync("BIA", useWarehouse: true);
        var current = await OpenAsync(product.Id);
        _rig.InsideNextTransaction = db => db.Database.ExecuteSqlRaw($"INSERT INTO \"StockMovement\" (HotelId, ProductId, WarehouseId, Type, Quantity, Date, CreatedDate, CreatedUser) VALUES (1, {product.Id}, 1, 0, 4, '2026-01-01 00:00:00', '2026-01-01 00:00:00', 0)");

        var response = await _rig.Request(ProductServiceRig.Dept1).Service.EditPricing(ProductServiceRig.PricingOf(current, current.Price, current.ImportPrice, useWarehouse: false));

        (response.Status, response.Field).Should().Be((false, "UseWarehouse"), "phiếu nhập chen vào ĐẦU giao dịch ghi bị phép đếm TRONG giao dịch bắt, không phải bản đếm cũ ngoài giao dịch");
        response.Message.Should().Contain("Kho chính (4)");
        UseWarehouseOf(product.Id).Should().Be("1");
    }

    [Fact]
    public async Task BatTheoDoiTonKho_KhongBiChan_VaTonCuaSanPhamKhacKhongAnhHuong()
    {
        var off = await CreateAsync("NUOC", useWarehouse: false);
        _rig.SeedStock(1, off.Id, 1, Import, 9, "2026-01-01");   // còn dòng kho cũ nhưng đang không theo dõi ⇒ bật lên vẫn được
        var current = await OpenAsync(off.Id);
        var on = await _rig.Request(ProductServiceRig.Dept1).Service.EditPricing(ProductServiceRig.PricingOf(current, current.Price, current.ImportPrice, useWarehouse: true));
        on.Status.Should().BeTrue(on.Message);

        var other = await CreateAsync("BIA", useWarehouse: true);
        _rig.SeedStock(1, off.Id, 1, Import, 9, "2026-01-02");   // tồn của sản phẩm KHÁC
        (await TurnOffAsync(other)).UseWarehouse.Should().BeFalse("tồn của sản phẩm khác không chặn");
    }

    [Fact]
    public async Task KhongDoiCoKho_KhongKiemTon_VaDoiGiaVanGhiDuocKhiConTon()
    {
        var product = await CreateAsync("BIA", useWarehouse: true);
        _rig.SeedStock(1, product.Id, 1, Import, 5, "2026-01-01");
        var current = await OpenAsync(product.Id);

        var response = await _rig.Request(ProductServiceRig.Dept1).Service.EditPricing(ProductServiceRig.PricingOf(current, 30000, current.ImportPrice, useWarehouse: true));

        response.Status.Should().BeTrue(response.Message);
        response.Data!.Price.Should().Be(30000);
    }
}
