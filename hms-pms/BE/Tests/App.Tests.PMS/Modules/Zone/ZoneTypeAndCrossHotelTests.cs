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
using ZoneEntity = App.Modules.PMS.Domain.Zone;

namespace App.Tests.PMS.Modules.Zone;

/// <summary>
/// Hai nhóm kiểm nhắm đích còn thiếu của review độc lập vòng hai: (d) miền của Loại (TYPE_INVALID — R-02-02-7) ở Thêm và Sửa + THỨ TỰ kiểm của Sửa (NOT_FOUND / 403 TRƯỚC định dạng và miền Loại — PRD §5.5);
/// (e) các hàm THEO ID / THEO LÔ đọc chéo khách sạn: <c>CountReferences</c> / <c>CountReferencesBatch</c> và Xuất «dòng đã chọn» chứa Id khách sạn khác ⇒ <c>HotelAccessDeniedException</c> (⇒ 403 qua <c>HotelScopeViolationFilter</c>), không trả dữ liệu.
/// Xuất chạy bằng <c>ExportService</c> THẬT của lõi (chỉ giả bộ đọc cấu hình cột); nó lấy <c>IEntityBaseRepository&lt;Zone&gt;</c> từ DI — ở đây là chính repository CÓ PHẠM VI của request.
/// </summary>
public sealed class ZoneTypeAndCrossHotelTests : IDisposable
{
    private readonly ZoneServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    /// <summary>TYPE_INVALID ở Thêm và Sửa (giá trị ngoài 0..3) ⇒ lỗi dưới ô Loại, không ghi; Sửa kiểm NOT_FOUND và 403 khách sạn khác TRƯỚC miền Loại / định dạng.</summary>
    [Fact]
    public async Task TypeInvalid_ThemVaSua_TuChoiDuoiOLoai_SuaKiemNotFoundVaKhachSanKhacTruoc()
    {
        var own = await _rig.CreateZoneAsync(ZoneServiceRig.Dept1, "KV01", "Khu A");
        var foreign = await _rig.CreateZoneAsync(ZoneServiceRig.Dept2, "KV02", "Khu B");

        var created = await _rig.Request(ZoneServiceRig.Dept1).Service.Create(new CreateZoneCommand { Code = "KV09", Name = "Khu 9", Type = (EZoneType)9 });
        created.Status.Should().BeFalse();
        (created.Field, created.Message).Should().Be(("Type", "Loại khu vực không hợp lệ"));
        _rig.Count("SELECT COUNT(*) FROM \"Zone\" WHERE Code = 'KV09'").Should().Be(0);

        var edited = await _rig.Request(ZoneServiceRig.Dept1).Service.Edit(new() { Id = own, Code = "KV01", Name = "Khu A", Type = (EZoneType)4, Status = true });
        edited.Status.Should().BeFalse();
        (edited.Field, edited.Message).Should().Be(("Type", "Loại khu vực không hợp lệ"));
        _rig.Rows($"SELECT Type FROM \"Zone\" WHERE Id = {own}").Should().Equal(["0"], "Loại không đổi");

        var missing = await _rig.Request(ZoneServiceRig.Dept1).Service.Edit(new() { Id = 9999, Code = "KV99", Name = "Khu 99", Type = (EZoneType)9, Status = null });
        missing.Message.Should().Be(ResponseMessages.NotFound, "NOT_FOUND đứng TRƯỚC kiểm định dạng và miền Loại (PRD §5.5)");

        var noStatus = await _rig.Request(ZoneServiceRig.Dept1).Service.Edit(new() { Id = own, Code = "KV01", Name = "Khu A", Type = EZoneType.Hotel, Status = null });
        (noStatus.Field, noStatus.Message).Should().Be(("Status", "Trạng thái không được để trống"), "đường gọi thẳng dịch vụ (không qua [Required] của MVC) cũng bị chặn");

        var foreignRequest = _rig.Request(ZoneServiceRig.Dept1);
        var foreignEdit = await foreignRequest.Service.Edit(new() { Id = foreign, Code = "KV02", Name = "Khu B", Type = (EZoneType)9, Status = true });
        foreignEdit.Status.Should().BeFalse();
        foreignRequest.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("khách sạn khác ⇒ 403 chứ không phải TYPE_INVALID (PRD §5.5 bước 1)");
        _rig.Rows($"SELECT Type FROM \"Zone\" WHERE Id = {foreign}").Should().Equal("0");
    }

    /// <summary>CountReferences / CountReferencesBatch gặp Id khu vực của khách sạn KHÁC ⇒ 403 (không trả số đếm); Id không còn ⇒ danh sách rỗng; Id của mình đếm bình thường.</summary>
    [Fact]
    public async Task CountReferences_VaCountReferencesBatch_IdKhachSanKhac_403_IdLaRong()
    {
        var own = await _rig.CreateZoneAsync(ZoneServiceRig.Dept1, "KV01", "Khu A");
        var foreign = await _rig.CreateZoneAsync(ZoneServiceRig.Dept2, "KV02", "Khu B");
        _rig.SeedRoom(hotelId: 1, zoneId: own, code: "101", active: true);
        _rig.SeedRoom(hotelId: 2, zoneId: foreign, code: "201", active: true);

        var single = _rig.Request(ZoneServiceRig.Dept1);
        var singleResult = await single.Service.CountReferences(foreign);
        singleResult.Status.Should().BeFalse();
        singleResult.Data.Should().BeNull("không trả số đếm của khách sạn khác");
        single.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>();

        var batch = _rig.Request(ZoneServiceRig.Dept1);
        var batchResult = await batch.Service.CountReferencesBatch(new BatchActionRequest { SelectedIds = [own, foreign] });
        batchResult.Status.Should().BeFalse();
        batchResult.Data.Should().BeNull("không trả một phần");
        batch.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>();

        var gone = await _rig.Request(ZoneServiceRig.Dept1).Service.CountReferences(9999);
        gone.Status.Should().BeTrue();
        gone.Data.Should().BeEmpty("Id không còn ⇒ không có gì để đếm");
        var ok = await _rig.Request(ZoneServiceRig.Dept1).Service.CountReferencesBatch(new BatchActionRequest { SelectedIds = [own, 9999] });
        ok.Data!.Select(x => (x.Code, x.Count, x.ActiveCount)).Should().Equal(("KV01", 1, 1));
        var own1 = await _rig.Request(ZoneServiceRig.Dept1).Service.CountReferences(own);
        own1.Data!.Should().ContainSingle().Which.Should().BeEquivalentTo(new ZoneReferenceCountDTO { TableName = "Room", Count = 1, ActiveCount = 1 });
    }

    /// <summary>Xuất «dòng đã chọn» (ExportService THẬT) có Id khu vực của khách sạn khác ⇒ thất bại + <c>HotelAccessDeniedException</c> (403), KHÔNG sinh tệp; chỉ Id của mình thì repository đọc được bình thường.</summary>
    [Fact]
    public async Task Export_SelectedIdsChuaIdKhachSanKhac_403_KhongSinhTep()
    {
        var own = await _rig.CreateZoneAsync(ZoneServiceRig.Dept1, "KV01", "Khu A");
        var foreign = await _rig.CreateZoneAsync(ZoneServiceRig.Dept2, "KV02", "Khu B");

        var request = _rig.Request(ZoneServiceRig.Dept1);
        var excel = new Mock<IExcelExportService>();
        excel.Setup(x => x.GetExportConfig("Zone", "export")).Returns(new AutoExportConfig { Columns = [new ColumnSettingExportExcelSettings { PropertyName = "Code", Header = "Mã" }] });
        var services = new ServiceCollection().AddSingleton<IEntityBaseRepository<ZoneEntity>>(request.Repository).BuildServiceProvider();
        var export = new ExportService(services, request.Response, excel.Object, NullLogger<ExportService>.Instance, Options.Create(new ExportExcelSettings()), request.Log);

        var result = await export.ExportAsync<ZoneEntity, ZoneDTO, ZoneSearchPagedCommand>(
            new ExportRequest<ZoneSearchPagedCommand> { SelectedIds = [own, foreign] }, request.Service, module: "Zone", action: "export");

        result.Status.Should().BeFalse();
        result.Data.Should().BeNull("không sinh tệp");
        request.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("GetByIdsAsync có phạm vi: một Id khách sạn khác ⇒ 403, không trả một phần");
        (await _rig.Request(ZoneServiceRig.Dept1).Repository.GetByIdsAsync([own])).Should().ContainSingle(x => x.Id == own);
    }
}
