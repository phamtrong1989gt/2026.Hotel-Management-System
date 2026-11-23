using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain.HotelScope;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using PTCore.Domain.Core;
using PTCore.Modules.Platform.Application.Excel;
using PTCore.Persistence.Base;
using PartnerGroupEntity = App.Modules.PMS.Domain.PartnerGroup;

namespace App.Tests.PMS.Modules.PartnerGroup;

/// <summary>
/// Xuất Excel «dòng đã chọn» CHỈ trong khách sạn của vai trò: <c>ExportService</c> THẬT của lõi (chỉ giả bộ đọc cấu hình cột) lấy <c>IEntityBaseRepository&lt;PartnerGroup&gt;</c> từ DI — ở đây là chính repository CÓ PHẠM VI nên Id nhóm của khách sạn khác ⇒
/// <c>HotelAccessDeniedException</c> (403), KHÔNG sinh tệp (chế độ bộ lọc đi qua <c>SearchPagedAsync</c> nên theo ô lọc Khách sạn — đã khóa ở <see cref="PartnerGroupCrossHotelReadTests"/>).
/// </summary>
public sealed class PartnerGroupExportScopeTests : IDisposable
{
    private readonly PartnerGroupServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    /// <summary>Xuất «dòng đã chọn» có Id nhóm của khách sạn khác ⇒ thất bại + 403, KHÔNG sinh tệp; chỉ Id của mình thì repository đọc được bình thường.</summary>
    [Fact]
    public async Task Export_SelectedIdsChuaIdKhachSanKhac_403_KhongSinhTep()
    {
        var own = await _rig.CreateGroupAsync(PartnerGroupServiceRig.Dept1, "OTA", "Khach OTA");
        var foreign = await _rig.CreateGroupAsync(PartnerGroupServiceRig.Dept2, "OTA", "Khach OTA");

        var request = _rig.Request(PartnerGroupServiceRig.Dept1);
        var excel = new Mock<IExcelExportService>();
        excel.Setup(x => x.GetExportConfig("PartnerGroup", "export")).Returns(new AutoExportConfig { Columns = [new ColumnSettingExportExcelSettings { PropertyName = "Code", Header = "Mã" }] });
        var services = new ServiceCollection().AddSingleton<IEntityBaseRepository<PartnerGroupEntity>>(request.Repository).BuildServiceProvider();
        var export = new ExportService(services, request.Response, excel.Object, NullLogger<ExportService>.Instance, Options.Create(new ExportExcelSettings()), request.Log);

        var result = await export.ExportAsync<PartnerGroupEntity, PartnerGroupDTO, PartnerGroupSearchPagedCommand>(
            new ExportRequest<PartnerGroupSearchPagedCommand> { SelectedIds = [own, foreign] }, request.Service, module: "PartnerGroup", action: "export");

        result.Status.Should().BeFalse();
        result.Data.Should().BeNull("không sinh tệp");
        request.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("GetByIdsAsync có phạm vi: một Id khách sạn khác ⇒ 403, không trả một phần");
        (await _rig.Request(PartnerGroupServiceRig.Dept1).Repository.GetByIdsAsync([own])).Should().ContainSingle(x => x.Id == own);
    }
}
