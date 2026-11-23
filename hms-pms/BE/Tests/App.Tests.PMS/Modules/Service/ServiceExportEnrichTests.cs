using App.Modules.PMS.Application;
using App.Modules.PMS.Application.DTO;
using PTCore.Application;

namespace App.Tests.PMS.Modules.Service;

/// <summary>
/// R47.K — xuất «dòng đã chọn» (<c>SelectedIds</c>): lõi chỉ map entity → DTO nên ba cột tra cứu của <c>export.json</c> (Loại dịch vụ · Đơn vị · Kho xuất) ra TRỐNG nếu dịch vụ không cài <see cref="IExportRowsEnricher{TDTO}"/>;
/// lõi nhận enricher bằng chính dịch vụ truyền vào làm <c>searchService</c> (<c>searchService is IExportRowsEnricher&lt;TDTO&gt;</c>) nên phải CÀI interface và hàm phải thật sự điền tên.
/// </summary>
public sealed class ServiceExportEnrichTests : IDisposable
{
    private readonly ServiceServiceRig _rig = new();

    public void Dispose() => _rig.Dispose();

    [Fact]
    public void ServiceService_CaiIExportRowsEnricher_ChoServiceDTO()
    {
        typeof(IExportRowsEnricher<ServiceDTO>).IsAssignableFrom(typeof(ServiceService)).Should().BeTrue("lõi chỉ gọi enricher khi dịch vụ truyền vào cài interface (ExportService.cs: searchService is IExportRowsEnricher)");
        _rig.Request(ServiceServiceRig.Dept1).Service.Should().BeAssignableTo<IExportRowsEnricher<ServiceDTO>>();
    }

    [Fact]
    public async Task XuatDongDaChon_DienTenLoaiDonViKho_VaNhanHieuLuc_ChiTrongKhachSanCuaVaiTro()
    {
        var unit = _rig.SeedUnit("DEM", "Dem");
        var type = _rig.SeedType(1, "MINIBAR", 0);
        var warehouse = _rig.SeedWarehouse(1, "QUAY");
        var service = _rig.SeedService(1, type, "NUOC", unit, billType: 1, warehouseId: warehouse);
        _rig.SeedProductLink(1, service);
        // Chế độ «dòng đã chọn» chỉ map entity → DTO: các thuộc tính phẳng còn TRỐNG trước khi enricher chạy.
        var rows = new List<ServiceDTO> { new() { Id = service, ServiceTypeId = type, UnitId = unit, WarehouseId = warehouse, BillType = App.Modules.PMS.Domain.EBillType.BillItems, Code = "NUOC" } };
        rows[0].ServiceTypeName.Should().BeEmpty();
        rows[0].UnitName.Should().BeEmpty();
        rows[0].WarehouseName.Should().BeEmpty();

        var enricher = (IExportRowsEnricher<ServiceDTO>)_rig.Request(ServiceServiceRig.Dept1).Service;
        await enricher.EnrichExportRowsAsync(rows);

        (rows[0].ServiceTypeName, rows[0].UnitName, rows[0].WarehouseName).Should().Be(("Loai MINIBAR", "Dem", "Kho QUAY"), "cột Loại dịch vụ · Đơn vị · Kho xuất của export.json phải có tên");
        (rows[0].NoProduct, rows[0].ProductCount).Should().Be((false, 1));

        await enricher.EnrichExportRowsAsync([]);   // danh sách rỗng ⇒ không làm gì, không ném
    }
}
