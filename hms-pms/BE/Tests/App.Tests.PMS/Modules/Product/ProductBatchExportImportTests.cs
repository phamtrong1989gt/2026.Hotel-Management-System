using App.Modules.PMS.Application;
using App.Modules.PMS.Application.DTO;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.Product;

/// <summary>Hàng loạt (R-02-11-27), cột tra cứu của «Xuất đã chọn» (R47.K) và hai lượt Nhập Excel cùng kết quả (R-02-11-26, bài học #15).</summary>
public sealed class ProductBatchExportImportTests : IDisposable
{
    private readonly ProductServiceRig _rig = new();

    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task XoaHangLoat_DongConThamChieuBiChan_DongConLaiXoaCaLienKet()
    {
        var unit = _rig.SeedUnit("LON");
        var minibar = _rig.SeedService(1, "MINIBAR");
        var used = await _rig.CreateAsync(ProductServiceRig.Dept1, ProductServiceRig.New(unit, "BIA", false, minibar));
        var free = await _rig.CreateAsync(ProductServiceRig.Dept1, ProductServiceRig.New(unit, "NUOC", false, minibar));
        _rig.SeedStockMovement(1, used.Id);

        var response = await _rig.Request(ProductServiceRig.Dept1).Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [used.Id, free.Id], ConfirmIrreversible = true });

        response.Data!.SuccessIds.Should().Equal(free.Id);
        response.Data.Failed.Select(f => (f.Id, f.Code)).Should().Equal((used.Id, "IN_USE"));
        _rig.Rows("SELECT Id FROM \"Product\"").Should().Equal(used.Id.ToString());
        _rig.Rows("SELECT ProductId FROM \"ProductsService\"").Should().Equal(used.Id.ToString());
    }

    [Fact]
    public async Task DatSuDungHangLoat_DongKhongCoDichVuHopLeBiChan_NgungSuDungKhongBiChan()
    {
        var unit = _rig.SeedUnit("LON");
        var minibar = _rig.SeedService(1, "MINIBAR");
        var bar = _rig.SeedService(1, "BAR");
        var good = await _rig.CreateAsync(ProductServiceRig.Dept1, ProductServiceRig.New(unit, "BIA", false, minibar));
        var orphan = await _rig.CreateAsync(ProductServiceRig.Dept1, ProductServiceRig.New(unit, "NUOC", false, bar));
        _rig.Execute($"DELETE FROM \"ProductsService\" WHERE ProductId = {orphan.Id}");

        var off = await _rig.Request(ProductServiceRig.Dept1).Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [good.Id, orphan.Id] });
        var on = await _rig.Request(ProductServiceRig.Dept1).Service.BatchActivateAsync(new BatchActionRequest { SelectedIds = [good.Id, orphan.Id] });

        off.Data!.SuccessCount.Should().Be(2);
        on.Data!.SuccessIds.Should().Equal(good.Id);
        on.Data.Failed.Select(f => (f.Id, f.Code)).Should().Equal((orphan.Id, "SERVICE_REQUIRED"));
        _rig.Rows("SELECT Code, Status FROM \"Product\" ORDER BY Code").Should().Equal("BIA|1", "NUOC|0");
    }

    [Fact]
    public async Task XuatDongDaChon_DienTenDonViVaDichVu_SanPhamKhongLienKetHienNhan()
    {
        var unit = _rig.SeedUnit("LON");
        var minibar = _rig.SeedService(1, "MINIBAR");
        var linked = await _rig.CreateAsync(ProductServiceRig.Dept1, ProductServiceRig.New(unit, "BIA", false, minibar));
        // Chế độ «dòng đã chọn» chỉ map entity → DTO: cột tra cứu còn TRỐNG trước khi enricher chạy.
        var rows = new List<ProductDTO> { new() { Id = linked.Id, UnitId = unit }, new() { Id = 999, UnitId = unit } };

        var enricher = (IExportRowsEnricher<ProductDTO>)_rig.Request(ProductServiceRig.Dept1).Service;
        await enricher.EnrichExportRowsAsync(rows);

        rows.Select(r => (r.UnitName, r.ServiceNames, r.HasNoService)).Should().Equal(("Don vi LON", "Dich vu MINIBAR", false), ("Don vi LON", "Chưa gắn dịch vụ", true));
    }

    [Fact]
    public async Task Nhap_HaiLuotCungKetQua_ApMoiLuatCuaThem_GhiDungKhachSan()
    {
        _rig.SeedUnit("LON");
        _rig.SeedUnit("CU", active: false);
        _rig.SeedService(1, "MINIBAR");
        _rig.SeedService(1, "BAR");
        _rig.SeedService(1, "PHONG", billType: 0);
        _rig.SeedService(2, "RIENG2");
        object?[][] rows =
        [
            ["OK1", "Bia", "LON", 25000, 18000, 1, 10, 200, "MINIBAR; BAR", null],          // hợp lệ, Trạng thái trống ⇒ Sử dụng
            ["OK2", "Nuoc", "LON", "1.234.000", "0", "Không", "1,5", null, "BAR", 0],       // chữ nhiều dấu nghìn + ngưỡng thập phân
            ["E1", "L1", "LON", 25000, 18000, null, null, null, "BAR", 1],                  // thiếu cờ kho
            ["E2", "L2", "LON", "24.000", 18000, 1, null, null, "BAR", 1],                  // chữ không rõ nghìn / thập phân
            ["E3", "L3", "LON", 25000.5, 18000, 1, null, null, "BAR", 1],                   // giá lẻ (ô số)
            ["E4", "L4", "LON", 25000, 18000, 1, 10, 5, "BAR", 1],                          // tối đa < tối thiểu
            ["E5", "L5", "LON", 25000, 18000, 1, null, null, "PHONG", 1],                   // dịch vụ BillType 0
            ["E6", "L6", "LON", 25000, 18000, 1, null, null, "RIENG2", 1],                  // dịch vụ của khách sạn khác
            ["E7", "L7", "CU", 25000, 18000, 1, null, null, "BAR", 1],                      // đơn vị ngừng sử dụng
            ["E8", "L8", "LON", 25000, 18000, 1, null, null, null, 1],                      // không có dịch vụ
        ];
        bool[] expected = [true, true, false, false, false, false, false, false, false, false];

        var checker = _rig.Request(ProductServiceRig.Dept1);
        using var first = ProductServiceRig.ImportFile(checker.Import, rows);
        var dryRun = await checker.Import.ImportAsync(first, dryRun: true);
        _rig.Count("SELECT COUNT(*) FROM \"Product\"").Should().Be(0, "lượt Kiểm tra không ghi");
        var writer = _rig.Request(ProductServiceRig.Dept1);
        using var second = ProductServiceRig.ImportFile(writer.Import, rows);
        var real = await writer.Import.ImportAsync(second, dryRun: false);

        var detail = string.Join(" ; ", real.Data!.Rows.Select(r => $"{r.Row}:{r.Ok}:{r.Message}")) + " // " + writer.Errors;
        dryRun.Data!.Rows.Select(r => r.Ok).Should().Equal(expected, string.Join(" ; ", dryRun.Data.Rows.Select(r => r.Message)));
        real.Data.Rows.Select(r => r.Ok).Should().Equal(expected, detail);
        dryRun.Data.Rows[2].Message.Should().Contain("Chọn Có hoặc Không cho ô Theo dõi tồn kho");
        _rig.Rows("SELECT Code, HotelId, Price, MinimumInventory, UseWarehouse, Status FROM \"Product\" ORDER BY Code").Should().Equal("OK1|1|25000|10|1|1", "OK2|1|1234000|1.5|0|0");
        _rig.Count("SELECT COUNT(*) FROM \"ProductsService\"").Should().Be(3);
    }

    /// <summary>
    /// «Kiểm tra» = «Nhập» khi dòng trên bị loại (R-02-11-26, bài học #15): <c>CatalogImportBase.WithDuplicateCheck</c> chỉ ghi nhớ Mã / Tên ở <c>ImportSpec.RowAccepted</c> (dòng được nhận —
    /// lõi db0bbca 2026-11-28, _pending «nhap-excel-kiem-tra-ghi-nho-ma-cua-dong-bi-loai» đã xong), nên dòng dưới cùng Mã không bị báo trùng ở lượt Kiểm tra và được ghi ở lượt Nhập (decisions #20).
    /// </summary>
    [Fact]
    public async Task Nhap_DongTrenLoiRoiDongDuoiCungMa_KiemTraVaNhapCungNhanDongDuoi()
    {
        _rig.SeedUnit("LON");
        _rig.SeedService(1, "BAR");
        object?[][] rows =
        [
            ["TRUNG", "Ten A", "LON", 25000, 18000, null, null, null, "BAR", 1],   // dòng 1 lỗi: thiếu cờ kho
            ["TRUNG", "Ten B", "LON", 25000, 18000, 1, null, null, "BAR", 1],      // dòng 2 hợp lệ, cùng Mã
        ];
        var checker = _rig.Request(ProductServiceRig.Dept1);
        using var first = ProductServiceRig.ImportFile(checker.Import, rows);
        var dryRun = await checker.Import.ImportAsync(first, dryRun: true);
        var writer = _rig.Request(ProductServiceRig.Dept1);
        using var second = ProductServiceRig.ImportFile(writer.Import, rows);
        var real = await writer.Import.ImportAsync(second, dryRun: false);

        dryRun.Data!.Rows.Select(r => r.Ok).Should().Equal([false, true], string.Join(" ; ", dryRun.Data.Rows.Select(r => r.Message)));
        dryRun.Data.Rows[0].Message.Should().Contain("Chọn Có hoặc Không cho ô Theo dõi tồn kho");
        (dryRun.Data.Rows[1].Message ?? "").Should().NotContain("trùng", "dòng trên bị loại không được ghi nhớ cho kiểm trùng trong tệp");
        real.Data!.Rows.Select(r => r.Ok).Should().Equal([false, true], string.Join(" ; ", real.Data.Rows.Select(r => r.Message)) + " // " + writer.Errors);
        _rig.Rows("SELECT Code, Name FROM \"Product\"").Should().Equal("TRUNG|Ten B");
    }
}
