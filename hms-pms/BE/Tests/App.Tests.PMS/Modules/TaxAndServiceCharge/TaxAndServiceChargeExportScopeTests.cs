using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using PTCore.Domain.Core;
using PTCore.Modules.Platform.Application.Excel;
using PTCore.Persistence.Base;
using LevelEntity = App.Modules.PMS.Domain.TaxAndServiceCharge;

namespace App.Tests.PMS.Modules.TaxAndServiceCharge;

/// <summary>Xuất Excel đi qua phạm vi khách sạn: «Xuất đã chọn» có Id của khách sạn khác ⇒ 403, không sinh tệp, không trả một phần (R-02-13-1).</summary>
public sealed class TaxAndServiceChargeExportScopeTests : IDisposable
{
    private readonly TaxAndServiceChargeRig _rig = new();

    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task Export_SelectedIdsChuaIdKhachSanKhac_403_KhongSinhTep()
    {
        var own = await _rig.CreateLevelAsync(TaxAndServiceChargeRig.Dept1, ETaxServiceChargeType.ServiceCharge, 3m);
        var foreign = await _rig.CreateLevelAsync(TaxAndServiceChargeRig.Dept2, ETaxServiceChargeType.ServiceCharge, 3m);

        var request = _rig.Request(TaxAndServiceChargeRig.Dept1);
        var excel = new Mock<IExcelExportService>();
        excel.Setup(x => x.GetExportConfig("TaxAndServiceCharge", "export")).Returns(new AutoExportConfig { Columns = [new ColumnSettingExportExcelSettings { PropertyName = "Percentage", Header = "Mức (%)" }] });
        var services = new ServiceCollection().AddSingleton<IEntityBaseRepository<LevelEntity>>(request.Repository).BuildServiceProvider();
        var export = new ExportService(services, request.Response, excel.Object, NullLogger<ExportService>.Instance, Options.Create(new ExportExcelSettings()), request.Log);

        var result = await export.ExportAsync<LevelEntity, TaxAndServiceChargeDTO, TaxAndServiceChargeSearchPagedCommand>(
            new ExportRequest<TaxAndServiceChargeSearchPagedCommand> { SelectedIds = [own, foreign] }, request.Service, module: "TaxAndServiceCharge", action: "export");

        result.Status.Should().BeFalse();
        result.Data.Should().BeNull("không sinh tệp");
        request.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("GetByIdsAsync có phạm vi: một Id khách sạn khác ⇒ 403, không trả một phần");
        (await _rig.Request(TaxAndServiceChargeRig.Dept1).Repository.GetByIdsAsync([own])).Should().ContainSingle(x => x.Id == own);
    }

    [Fact]
    public void CauHinhXuat_CotKhopThuocTinhDto()
    {
        var path = Path.Combine(RepoPaths.Api, "Export", "TaxAndServiceCharge", "export.json");
        File.Exists(path).Should().BeTrue("export.json là nguồn cột của Xuất Excel (R47)");
        var columns = System.Text.Json.JsonDocument.Parse(File.ReadAllText(path)).RootElement.GetProperty("Columns").EnumerateArray().Select(c => c.GetProperty("PropertyName").GetString()).ToList();

        columns.Should().Equal("Type", "Percentage", "Status", "CreatedDate", "UpdatedDate");
        typeof(TaxAndServiceChargeDTO).GetProperties().Select(p => p.Name).Should().Contain(columns!, "mọi cột xuất là thuộc tính của DTO");
    }
}
