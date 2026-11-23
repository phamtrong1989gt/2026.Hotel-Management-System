using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain.HotelScope;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using PTCore.Domain.Core;
using PTCore.Modules.Platform.Application.Excel;
using PTCore.Persistence.Base;
using RoomTypeEntity = App.Modules.PMS.Domain.RoomType;

namespace App.Tests.PMS.Modules.RoomType;

/// <summary>
/// Các hàm THEO ID / THEO LÔ đọc chéo khách sạn (A-84 mục 3 — «hàm theo Id ⇒ 403 cho bản ghi khách sạn khác»; điều phối chốt 2026-11-22, đồng bộ với Zone và ServiceType): <c>CountReferences</c> / <c>CountReferencesBatch</c> gặp Id loại phòng của khách sạn khác ⇒
/// <c>HotelAccessDeniedException</c> (⇒ 403 qua <c>HotelScopeViolationFilter</c>), KHÔNG đếm gì — kể cả <c>NightAuditAvailability</c> vốn không có <c>HotelId</c>; <c>GetNextOrder</c> chỉ nhìn khách sạn của vai trò; Xuất «dòng đã chọn» chứa Id khách sạn khác ⇒ 403.
/// Xuất chạy bằng <c>ExportService</c> THẬT của lõi (chỉ giả bộ đọc cấu hình cột); nó lấy <c>IEntityBaseRepository&lt;RoomType&gt;</c> từ DI — ở đây là chính repository CÓ PHẠM VI của request.
/// </summary>
public sealed class RoomTypeCrossHotelTests : IDisposable
{
    private readonly RoomTypeServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    /// <summary>
    /// CountReferences / CountReferencesBatch gặp Id của khách sạn KHÁC ⇒ thất bại + 403, không trả số đếm (kể cả số của bảng không HotelId); Id không còn ⇒ rỗng / bỏ qua; Id của mình đếm bình thường;
    /// GetNextOrder tính theo khách sạn của VAI TRÒ (không lẫn khách sạn khác) và fail-closed khi vai trò thuộc đơn vị chưa gán khách sạn.
    /// </summary>
    [Fact]
    public async Task CountReferences_CountReferencesBatch_GetNextOrder_VaiTroKhachSanKhac_403_IdLaRong_NextOrderTheoVaiTro()
    {
        var own = await _rig.CreateRoomTypeAsync(RoomTypeServiceRig.Dept1, "HP01", "Hang A", order: 7);
        var foreign = await _rig.CreateRoomTypeAsync(RoomTypeServiceRig.Dept2, "HP02", "Hang B", order: 2);
        _rig.SeedRoom(hotelId: 1, roomTypeId: own, code: "101", active: true);
        _rig.SeedRoom(hotelId: 2, roomTypeId: foreign, code: "201", active: true);
        _rig.SeedNightAuditAvailability(nightAuditLogId: 1, roomTypeId: foreign);   // bảng KHÔNG có HotelId — số đếm của Id khách sạn khác không được lộ

        var single = _rig.Request(RoomTypeServiceRig.Dept1);
        var singleResult = await single.Service.CountReferences(foreign);
        singleResult.Status.Should().BeFalse();
        singleResult.Data.Should().BeNull("không trả số đếm của khách sạn khác");
        single.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("Id loại phòng khách sạn khác ⇒ 403 trước khi đếm");

        var batch = _rig.Request(RoomTypeServiceRig.Dept1);
        var batchResult = await batch.Service.CountReferencesBatch(new BatchActionRequest { SelectedIds = [own, foreign] });
        batchResult.Status.Should().BeFalse();
        batchResult.Data.Should().BeNull("không trả một phần");
        batch.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>();

        var gone = await _rig.Request(RoomTypeServiceRig.Dept1).Service.CountReferences(9999);
        gone.Status.Should().BeTrue();
        gone.Data.Should().BeEmpty("Id không còn ⇒ không có gì để đếm");
        var ok = await _rig.Request(RoomTypeServiceRig.Dept1).Service.CountReferencesBatch(new BatchActionRequest { SelectedIds = [own, 9999] });
        ok.Data!.Select(x => (x.Code, x.Count, x.ActiveRoomCount)).Should().Equal(("HP01", 1, 1));
        var own1 = await _rig.Request(RoomTypeServiceRig.Dept1).Service.CountReferences(own);
        own1.Data!.Should().ContainSingle().Which.Should().BeEquivalentTo(new RoomTypeReferenceCountDTO { TableName = "Room", Count = 1, ActiveCount = 1 });

        (await _rig.Request(RoomTypeServiceRig.Dept1).Service.GetNextOrder()).Data!.Order.Should().Be(8, "khách sạn 1: lớn nhất 7 + 1");
        (await _rig.Request(RoomTypeServiceRig.Dept2).Service.GetNextOrder()).Data!.Order.Should().Be(3, "vai trò khách sạn 2 chỉ thấy Thứ tự của khách sạn 2 (2 + 1), không lẫn 7 của khách sạn 1");
        var unmapped = _rig.Request(999);   // đơn vị chưa gán khách sạn
        var next = await unmapped.Service.GetNextOrder();
        next.Status.Should().BeFalse("fail-closed: không có khách sạn ⇒ không trả số");
        unmapped.Hotel.Violation.Should().BeOfType<HotelContextRequiredException>();
    }

    /// <summary>Xuất «dòng đã chọn» (ExportService THẬT) có Id loại phòng của khách sạn khác ⇒ thất bại + <c>HotelAccessDeniedException</c> (403), KHÔNG sinh tệp; chỉ Id của mình thì repository đọc được bình thường.</summary>
    [Fact]
    public async Task Export_SelectedIdsChuaIdKhachSanKhac_403_KhongSinhTep()
    {
        var own = await _rig.CreateRoomTypeAsync(RoomTypeServiceRig.Dept1, "HP01", "Hang A");
        var foreign = await _rig.CreateRoomTypeAsync(RoomTypeServiceRig.Dept2, "HP02", "Hang B");

        var request = _rig.Request(RoomTypeServiceRig.Dept1);
        var excel = new Mock<IExcelExportService>();
        excel.Setup(x => x.GetExportConfig("RoomType", "export")).Returns(new AutoExportConfig { Columns = [new ColumnSettingExportExcelSettings { PropertyName = "Code", Header = "Mã" }] });
        var services = new ServiceCollection().AddSingleton<IEntityBaseRepository<RoomTypeEntity>>(request.Repository).BuildServiceProvider();
        var export = new ExportService(services, request.Response, excel.Object, NullLogger<ExportService>.Instance, Options.Create(new ExportExcelSettings()), request.Log);

        var result = await export.ExportAsync<RoomTypeEntity, RoomTypeDTO, RoomTypeSearchPagedCommand>(
            new ExportRequest<RoomTypeSearchPagedCommand> { SelectedIds = [own, foreign] }, request.Service, module: "RoomType", action: "export");

        result.Status.Should().BeFalse();
        result.Data.Should().BeNull("không sinh tệp");
        request.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("GetByIdsAsync có phạm vi: một Id khách sạn khác ⇒ 403, không trả một phần");
        (await _rig.Request(RoomTypeServiceRig.Dept1).Repository.GetByIdsAsync([own])).Should().ContainSingle(x => x.Id == own);
    }

    /// <summary>
    /// Xuất THEO BỘ LỌC (ExportService THẬT) trên 105 dòng — LỚN HƠN trần cỡ trang 100 của dịch vụ (R-02-04-17): <c>ExportService</c> đòi mỗi trang 1000 dòng nhưng <c>SearchPagedAsync</c> kẹp về 100, nên phải lặp trang đủ 105 dòng, KHÔNG cắt ở 100, đúng thứ tự mặc định, chỉ khách sạn của vai trò (3 dòng khách sạn 2 không vào);
    /// có bộ lọc thì chỉ các dòng khớp. Bộ ghi tệp được giả để bắt các dòng đưa vào.
    /// </summary>
    [Fact]
    public async Task Export_TheoBoLoc_105Dong_DuKhongCatOTranCoTrang100()
    {
        _rig.SeedRoomTypes(hotelId: 1, count: 105);
        _rig.SeedRoomTypes(hotelId: 2, count: 3);

        async Task<List<RoomTypeDTO>> ExportRowsAsync(RoomTypeSearchPagedCommand search)
        {
            var request = _rig.Request(RoomTypeServiceRig.Dept1);
            List<RoomTypeDTO>? captured = null;
            var excel = new Mock<IExcelExportService>();
            excel.Setup(x => x.GetExportConfig("RoomType", "export")).Returns(new AutoExportConfig { Columns = [new ColumnSettingExportExcelSettings { PropertyName = "Code", Header = "Mã" }] });
            excel.Setup(x => x.BuildExcel(It.IsAny<IEnumerable<RoomTypeDTO>>(), It.IsAny<AutoExportConfig>()))
                .Callback<IEnumerable<RoomTypeDTO>, AutoExportConfig>((rows, _) => captured = rows.ToList())
                .Returns([1, 2, 3]);
            var services = new ServiceCollection().AddSingleton<IEntityBaseRepository<RoomTypeEntity>>(request.Repository).BuildServiceProvider();
            var export = new ExportService(services, request.Response, excel.Object, NullLogger<ExportService>.Instance, Options.Create(new ExportExcelSettings()), request.Log);

            var result = await export.ExportAsync<RoomTypeEntity, RoomTypeDTO, RoomTypeSearchPagedCommand>(
                new ExportRequest<RoomTypeSearchPagedCommand> { Search = search }, request.Service, module: "RoomType", action: "export");

            result.Status.Should().BeTrue(result.Message + " " + request.Errors);
            return captured ?? throw new InvalidOperationException("Bộ ghi tệp không được gọi");
        }

        var all = await ExportRowsAsync(new RoomTypeSearchPagedCommand());
        all.Should().HaveCount(105, "không cắt ở trần cỡ trang 100 — lặp trang đủ 105 dòng của khách sạn 1");
        all.Select(x => x.Code).Should().OnlyHaveUniqueItems().And.Equal(Enumerable.Range(1, 105).Select(i => $"LP{i:D3}"), "thứ tự mặc định Thứ tự rồi Mã, không trùng dòng ở biên trang");

        var filtered = await ExportRowsAsync(new RoomTypeSearchPagedCommand { Name = "Loai 10" });
        filtered.Select(x => x.Code).Should().Equal(Enumerable.Range(100, 6).Select(i => $"LP{i:D3}"), "chỉ dòng khớp bộ lọc Tên (LP100…LP105)");
    }
}
