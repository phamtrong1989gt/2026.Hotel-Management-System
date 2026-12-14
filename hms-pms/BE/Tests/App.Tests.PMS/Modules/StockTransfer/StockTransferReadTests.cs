using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.StockTransfer;

/// <summary>Đường đọc của màn Chuyển kho: danh sách lọc / sắp / phân trang (R-12-07-25 / 26), xem phiếu, ô chọn sản phẩm, ngữ cảnh và tồn; khách sạn chéo (R-12-07-2).</summary>
public sealed class StockTransferReadTests : IDisposable
{
    private readonly StockTransferRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private int Transfer(int from, int to, int product, DateTime date, int hotelId = 1, string quantity = "1.0", int user = StockTransferRig.ActorId)
        => _rig.Base.SeedRaw("StockTransfer",
            ("HotelId", hotelId), ("FromWarehouseId", from), ("ToWarehouseId", to), ("ProductId", product), ("Quantity", quantity), ("Date", StockTransferRig.Text(date)),
            ("Note", null), ("CreatedDate", "2026-11-21 08:00:00"), ("CreatedUser", user));

    private (int First, int Second, int Third, int Snack) SeedList()
    {
        var snack = _rig.SeedProduct(1, "LAC", "Lạc rang", _rig.Bottle);
        var first = Transfer(_rig.Main, _rig.Bar, _rig.Beer, new DateTime(2026, 11, 19), quantity: "5.0");
        var second = Transfer(_rig.Bar, _rig.Main, snack, new DateTime(2026, 11, 20), quantity: "7.0");
        var third = Transfer(_rig.Closed, _rig.Bar, _rig.Beer, new DateTime(2026, 11, 20), quantity: "2.0");
        Transfer(_rig.OtherWarehouse, _rig.OtherWarehouse + 1, _rig.OtherProduct, new DateTime(2026, 11, 21), hotelId: 2);
        return (first, second, third, snack);
    }

    private async Task<List<int>> Ids(StockTransferSearchPagedCommand command)
    {
        var request = _rig.Request();
        var response = await request.Service.SearchPagedAsync(command);
        response.Status.Should().BeTrue(response.Message + request.Errors);
        return response.Data.Select(x => x.Id).ToList();
    }

    private static StockTransferSearchPagedCommand Search() => new() { PageIndex = 1 };

    [Fact]
    public async Task MacDinh_NgayGiamRoiSoPhieuGiam_ChiKhachSanCuaMinh_KemTenVaCoNgung()
    {
        var (first, second, third, _) = SeedList();
        var request = _rig.Request();

        var response = await request.Service.SearchPagedAsync(Search());

        response.Status.Should().BeTrue(response.Message + request.Errors);
        response.Data.Select(x => x.Id).Should().Equal(third, second, first);
        response.Total.Should().Be(3);
        var row = response.Data[0];
        row.ProductCode.Should().Be("BIA333");
        row.ProductName.Should().Be("Bia 333 lon");
        row.FromWarehouseName.Should().Be("Kho cũ");
        row.FromWarehouseActive.Should().BeFalse();
        row.ToWarehouseName.Should().Be("Quầy bar");
        row.ToWarehouseActive.Should().BeTrue();
    }

    [Fact]
    public async Task Loc_SanPham_KhoNguonNhieu_KhoDichNhieu_KetHop()
    {
        var (first, second, third, snack) = SeedList();

        (await Ids(new() { PageIndex = 1, ProductId = snack })).Should().Equal(second);
        (await Ids(new() { PageIndex = 1, FromWarehouseId = [_rig.Main, _rig.Closed] })).Should().Equal(third, first);
        (await Ids(new() { PageIndex = 1, ToWarehouseId = [_rig.Main] })).Should().Equal(second);
        (await Ids(new() { PageIndex = 1, FromWarehouseId = [] , ToWarehouseId = [_rig.Bar], ProductId = _rig.Beer })).Should().Equal(third, first);
    }

    [Fact]
    public async Task Loc_KhoangNgay_GomHaiDauMut_ChoPhepMotDau()
    {
        var (first, second, third, _) = SeedList();
        var d19 = new DateOnly(2026, 11, 19);
        var d20 = new DateOnly(2026, 11, 20);

        (await Ids(new() { PageIndex = 1, DateFrom = d20 })).Should().Equal(third, second);
        (await Ids(new() { PageIndex = 1, DateTo = d19 })).Should().Equal(first);
        (await Ids(new() { PageIndex = 1, DateFrom = d19, DateTo = d20 })).Should().Equal(third, second, first);
        (await Ids(new() { PageIndex = 1, DateFrom = d20, DateTo = d20 })).Should().Equal(third, second);
    }

    [Fact]
    public async Task TuNgayLonHonDenNgay_ChanKhongDoc()
    {
        SeedList();

        var response = await _rig.Request().Service.SearchPagedAsync(new() { PageIndex = 1, DateFrom = new DateOnly(2026, 11, 21), DateTo = new DateOnly(2026, 11, 20) });

        response.Status.Should().BeFalse();
        response.Message.Should().Be("Từ ngày không được lớn hơn Đến ngày.");
        response.Field.Should().Be("DateFrom");
        response.Data.Should().BeNull();
    }

    [Theory]
    [InlineData(0, null, null, null)]
    [InlineData(null, -1, null, null)]
    [InlineData(null, null, 0, null)]
    [InlineData(null, null, null, -1)]
    public async Task BoLocNgoaiMien_TuChoi(int? productId, int? warehouseId, int? id, int? createdUser)
    {
        var response = await _rig.Request().Service.SearchPagedAsync(new() { PageIndex = 1, ProductId = productId, ToWarehouseId = warehouseId is { } w ? [w] : null, Id = id, CreatedUser = createdUser });

        response.Status.Should().BeFalse();
        response.Message.Should().Be("Bộ lọc không hợp lệ.");
    }

    [Fact]
    public async Task DoiThuTu_TheoCotChoPhep_CotLaVeMacDinh()
    {
        var (first, second, third, _) = SeedList();

        (await Ids(new() { PageIndex = 1, SortBy = "Id", SortType = "asc" })).Should().Equal(first, second, third);
        (await Ids(new() { PageIndex = 1, SortBy = "Date", SortType = "asc" })).Should().Equal(first, third, second);
        (await Ids(new() { PageIndex = 1, SortBy = "HotelId", SortType = "asc" })).Should().Equal(third, second, first);
    }

    [Theory]
    [InlineData(0, 50)]
    [InlineData(20, 20)]
    [InlineData(1000, 100)]
    public async Task CoTrang_MacDinh50_ToiDa100(int requested, int expected)
    {
        for (var i = 0; i < 105; i++)
            Transfer(_rig.Main, _rig.Bar, _rig.Beer, StockTransferRig.Today);

        var response = await _rig.Request().Service.SearchPagedAsync(new() { PageIndex = 1, PageSize = requested });

        response.Data.Should().HaveCount(expected);
        response.Total.Should().Be(105);
    }

    [Fact]
    public async Task TrangVuotTong_RongKemTongSoDong()
    {
        SeedList();

        var response = await _rig.Request().Service.SearchPagedAsync(new() { PageIndex = 9 });

        response.Status.Should().BeTrue();
        response.Data.Should().BeEmpty();
        response.Total.Should().Be(3);
    }

    [Fact]
    public async Task XemPhieu_KemDonVi_VaHaiDongSoKhoDungThuTu()
    {
        var id = Transfer(_rig.Main, _rig.Bar, _rig.Beer, StockTransferRig.Today, quantity: "10.0");
        var export = _rig.Movement(_rig.Beer, _rig.Main, 1, 10m);
        var import = _rig.Movement(_rig.Beer, _rig.Bar, 0, 10m);
        _rig.Movement(_rig.Beer, _rig.Bar, 0, 3m);   // dòng không thuộc phiếu
        _rig.Base.Execute($"UPDATE \"StockMovement\" SET TransferId = {id} WHERE Id IN ({export}, {import})");
        var request = _rig.Request();

        var response = await request.Service.GetById(id);

        response.Status.Should().BeTrue(response.Message + request.Errors);
        response.Data.UnitName.Should().Be("chai");
        response.Data.FromWarehouseName.Should().Be("Kho chính");
        var movements = await _rig.Request().Service.GetMovements(id);
        movements.Status.Should().BeTrue(movements.Message);
        movements.Data.Select(x => (x.Type, x.WarehouseName, x.Quantity, x.StockChange)).Should().Equal(
            (EStockMovementType.Export, "Kho chính", 10m, -10m),
            (EStockMovementType.Import, "Quầy bar", 10m, 10m));
    }

    [Fact]
    public async Task XemPhieu_KhongCon_HoacCuaKhachSanKhac_DuLieuKhongTonTai()
    {
        var other = Transfer(_rig.OtherWarehouse, _rig.OtherWarehouse + 1, _rig.OtherProduct, StockTransferRig.Today, hotelId: 2);

        var missing = await _rig.Request().Service.GetById(9999);
        var foreign = await _rig.Request().Service.GetById(other);

        missing.Message.Should().Be("Dữ liệu không tồn tại");
        foreign.Status.Should().BeFalse();
        foreign.Message.Should().Be("Dữ liệu không tồn tại");
        foreign.Data.Should().BeNull();
        var line = _rig.Movement(_rig.OtherProduct, _rig.OtherWarehouse, 1, 1m, hotelId: 2);
        _rig.Base.Execute($"UPDATE \"StockMovement\" SET TransferId = {other} WHERE Id = {line}");
        var foreignMovements = await _rig.Request().Service.GetMovements(other);
        foreignMovements.Status.Should().BeFalse();
        foreignMovements.Message.Should().Be("Dữ liệu không tồn tại");
        foreignMovements.Data.Should().BeNull();
    }

    [Fact]
    public async Task OChonSanPham_ChiTheoDoiKhoVaDangSuDung_CuaKhachSanMinh_TimTheoMaHoacTen_ToiDa20()
    {
        _rig.SeedProduct(1, "NT", "Không theo dõi", _rig.Bottle, tracked: false);
        _rig.SeedProduct(1, "NG", "Đã ngừng", _rig.Bottle, active: false);
        for (var i = 0; i < 25; i++)
            _rig.SeedProduct(1, $"SP{i:00}", $"Hàng {i:00}", _rig.Bottle);

        var all = await _rig.Request().Service.SearchProducts(new StockTransferProductLookupCommand());
        var byCode = await _rig.Request().Service.SearchProducts(new StockTransferProductLookupCommand { Key = " bia33 " });
        var byName = await _rig.Request().Service.SearchProducts(new StockTransferProductLookupCommand { Key = "ngừng" });

        all.Data.Should().HaveCount(20);
        all.Data.Select(x => x.Code).Should().BeInAscendingOrder().And.NotContain("NT").And.NotContain("NG");
        var beer = byCode.Data.Should().ContainSingle().Subject;
        beer.Id.Should().Be(_rig.Beer, "sản phẩm cùng mã của khách sạn 2 không lọt");
        beer.DisplayName.Should().Be("BIA333 · Bia 333 lon");
        beer.UnitName.Should().Be("chai");
        byName.Data.Should().BeEmpty();
    }

    [Fact]
    public async Task OLocNapSan_MoiSanPhamKeCaDaNgung_ChuLaTen_KhongCat20_ChiKhachSanCuaMinh()
    {
        var untracked = _rig.SeedProduct(1, "NT", "Không theo dõi", _rig.Bottle, tracked: false);
        var stopped = _rig.SeedProduct(1, "NG", "Đã ngừng", _rig.Bottle, active: false);
        var both = _rig.SeedProduct(1, "NN", "Cả hai", _rig.Bottle, tracked: false, active: false);
        var oldBeer = _rig.SeedProduct(1, "BIA999", "Bia cũ", _rig.Bottle, active: false);   // tên sản phẩm là DUY NHẤT trong khách sạn (UX_Product_HotelId_Name)
        var old = Transfer(_rig.Main, _rig.Bar, stopped, new DateTime(2026, 11, 1));

        var all = await _rig.Request().Service.GetFilterOptions();
        var form = await _rig.Request().Service.SearchProducts(new StockTransferProductLookupCommand());

        all.Status.Should().BeTrue(all.Message);
        all.Data.Products.Select(x => (x.Id, x.Name)).Should().BeEquivalentTo(new[]
        {
            (_rig.Beer, "Bia 333 lon"),
            (oldBeer, "Bia cũ (đã ngừng)"),
            (untracked, "Không theo dõi (không theo dõi kho)"),
            (stopped, "Đã ngừng (đã ngừng)"),
            (both, "Cả hai (đã ngừng, không theo dõi kho)"),
        }, "chữ hiện là tên kèm đuôi tình trạng; sản phẩm cùng mã của khách sạn 2 không lọt");
        form.Data.Select(x => x.Id).Should().Equal(new[] { _rig.Beer }, "ô chọn của hộp vẫn chỉ sản phẩm còn chuyển được");
        (await Ids(new() { PageIndex = 1, ProductId = stopped })).Should().Equal(old);

        for (var i = 0; i < 25; i++)
            _rig.SeedProduct(1, $"SP{i:00}", $"Hàng {i:00}", _rig.Bottle, active: false);
        (await _rig.Request().Service.GetFilterOptions()).Data.Products.Should().HaveCount(30, "danh sách nạp sẵn không cắt 20 mục");
    }

    [Fact]
    public async Task OLocNapSan_NguoiTao_ChiNguoiDaTaoPhieuCuaKhachSan_MoiNguoiMotMuc()
    {
        Transfer(_rig.Main, _rig.Bar, _rig.Beer, new DateTime(2026, 11, 1), user: 7);
        Transfer(_rig.Main, _rig.Bar, _rig.Beer, new DateTime(2026, 11, 2), user: 7);
        Transfer(_rig.Bar, _rig.Main, _rig.Beer, new DateTime(2026, 11, 3), user: 8);
        Transfer(_rig.Bar, _rig.Main, _rig.Beer, new DateTime(2026, 11, 4), user: 9);
        Transfer(_rig.OtherWarehouse, _rig.OtherWarehouse + 1, _rig.OtherProduct, new DateTime(2026, 11, 5), hotelId: 2, user: 10);
        var names = new NamedStockUserMappingService(new() { [7] = "Lan", [8] = "Lan", [10] = "Khách sạn 2" });

        var options = await _rig.Request(userNames: names).Service.GetFilterOptions();

        options.Status.Should().BeTrue(options.Message);
        options.Data.Creators.Select(x => (x.Id, x.Name)).Should().Equal((7, "Lan"), (8, "Lan"), (9, "9"));
        var other = await _rig.Request(StockTransferRig.Dept2, names).Service.GetFilterOptions();
        other.Data.Creators.Select(x => x.Id).Should().Equal(10);
    }

    [Fact]
    public async Task Loc_SoPhieu_VaNguoiTao()
    {
        var mine = Transfer(_rig.Main, _rig.Bar, _rig.Beer, new DateTime(2026, 11, 19), user: 7);
        var theirs = Transfer(_rig.Main, _rig.Bar, _rig.Beer, new DateTime(2026, 11, 20), user: 8);
        var foreign = Transfer(_rig.OtherWarehouse, _rig.OtherWarehouse + 1, _rig.OtherProduct, new DateTime(2026, 11, 21), hotelId: 2, user: 7);

        (await Ids(new() { PageIndex = 1, Id = theirs })).Should().Equal(theirs);
        (await Ids(new() { PageIndex = 1, CreatedUser = 7 })).Should().Equal(mine);
        (await Ids(new() { PageIndex = 1, Id = mine, CreatedUser = 8 })).Should().BeEmpty();
        (await Ids(new() { PageIndex = 1, Id = foreign })).Should().BeEmpty("phiếu khách sạn khác");
    }

    [Fact]
    public async Task NguCanhHop_NgayHeThong_VaMoiKhoCuaKhachSan()
    {
        var response = await _rig.Request().Service.GetFormContext();

        response.Data.SystemDate.Should().Be(StockTransferRig.Today);
        response.Data.Warehouses.Select(x => (x.Id, x.IsActive, x.IsMain)).Should().BeEquivalentTo(new[]
        {
            (_rig.Main, true, true), (_rig.Bar, true, false), (_rig.Closed, false, false),
        });
    }

    [Fact]
    public async Task NguCanhHop_ChuaCoNgayHeThong_NgayTrong_TonTrong()
    {
        _rig.Base.Execute("DELETE FROM \"TimeSystem\"");

        var context = await _rig.Request().Service.GetFormContext();
        var stock = await _rig.Request().Service.GetStock(new StockTransferStockQuery { ProductId = _rig.Beer, FromWarehouseId = _rig.Main });

        context.Data.SystemDate.Should().BeNull();
        stock.Status.Should().BeTrue(stock.Message);
        stock.Data.FromStock.Should().BeNull();
        stock.Data.UnitName.Should().Be("chai");
    }

    [Fact]
    public async Task Ton_KhoKhachSanKhacTrong_KhoChuaCoDongLa0_SanPhamKhachSanKhacKhongThay()
    {
        _rig.Movement(_rig.Beer, _rig.Main, 0, 5.5m);

        var stock = await _rig.Request().Service.GetStock(new StockTransferStockQuery { ProductId = _rig.Beer, FromWarehouseId = _rig.OtherWarehouse, ToWarehouseId = _rig.Bar });
        var foreign = await _rig.Request().Service.GetStock(new StockTransferStockQuery { ProductId = _rig.OtherProduct });

        stock.Data.FromStock.Should().BeNull();
        stock.Data.ToStock.Should().Be(0m);
        foreign.Status.Should().BeFalse();
        foreign.Message.Should().Be("Dữ liệu không tồn tại");
    }
}
