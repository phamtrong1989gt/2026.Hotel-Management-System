using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain.HotelScope;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using PTCore.Domain.Core;
using PTCore.Modules.Platform.Application.Excel;
using PTCore.Persistence.Base;
using BookingStatusEntity = App.Modules.PMS.Domain.BookingStatus;

namespace App.Tests.PMS.Modules.BookingStatus;

/// <summary>
/// Nguồn đặt phòng THEO KHÁCH SẠN (A-97; R-01-04-3/4/5/8/9/15/18…22): người dùng khách sạn A chỉ thấy / sửa / xoá / đếm / xuất / nhập nguồn của khách sạn A; Mã và Tên duy nhất TRONG khách sạn; đếm tham chiếu chỉ trong khách sạn;
/// <c>HotelId</c> do máy chủ gán và không đổi khi sửa; thao tác hàng loạt không đụng dòng khách sạn khác; đơn vị chưa gán khách sạn ⇒ fail-closed.
/// </summary>
public sealed class BookingStatusHotelScopeTests : IDisposable
{
    private const int Dept1 = BookingStatusServiceRig.Dept1;
    private const int Dept2 = BookingStatusServiceRig.Dept2;

    private readonly BookingStatusServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task DanhSachVaChip_ChiThayKhachSanCuaVaiTro_HotelIdDoMayChuGan()
    {
        await _rig.CreateAsync(Dept1, "OTA", "OTA");
        await _rig.CreateAsync(Dept2, "WEBSITE", "Website");
        await _rig.CreateAsync(Dept2, "DIEN_THOAI", "Dien thoai", status: false);

        var page = await _rig.Request(Dept1).Service.SearchPagedAsync(new BookingStatusSearchPagedCommand { PageIndex = 1 });

        page.Status.Should().BeTrue(page.Message);
        page.Data!.Select(x => x.Code).Should().Equal("OTA");
        var chips = await _rig.Request(Dept1).Service.Count(new BookingStatusCountCommand());
        chips.Data!.Single(x => x.Status == null).Count.Should().Be(1);
        _rig.Rows("SELECT Code, HotelId FROM \"BookingStatus\" ORDER BY Id").Should().Equal("OTA|1", "WEBSITE|2", "DIEN_THOAI|2");
    }

    [Fact]
    public async Task MaVaTen_DuyNhatTrongKhachSan_KhachSanKhacDungLaiDuoc()
    {
        var own = await _rig.CreateAsync(Dept1, "OTA", "Kenh OTA");
        await _rig.CreateAsync(Dept2, "OTA", "Kenh OTA");   // cùng Mã + Tên ở khách sạn khác: hợp lệ (chỉ mục (HotelId, Code) / (HotelId, Name))
        await _rig.CreateAsync(Dept2, "WEBSITE", "Website");

        var sameCode = await _rig.Request(Dept1).Service.Create(new CreateBookingStatusCommand { Code = "OTA", Name = "Khac" });
        sameCode.Status.Should().BeFalse();
        sameCode.Field.Should().Be("Code");
        var sameName = await _rig.Request(Dept1).Service.Create(new CreateBookingStatusCommand { Code = "KHAC", Name = "Kenh OTA" });
        sameName.Status.Should().BeFalse();
        sameName.Field.Should().Be("Name");
        var reuseOnEdit = await _rig.Request(Dept1).Service.Edit(new EditBookingStatusCommand { Id = own, ExpectedUpdatedDate = _rig.StampOf(own), Code = "OTA", Name = "Website", Status = true });
        reuseOnEdit.Status.Should().BeTrue("Tên chỉ có ở khách sạn khác thì sửa sang được (Mã khoá sau khi tạo — R-01-04-6): " + reuseOnEdit.Message);

        _rig.Rows("SELECT HotelId, Code FROM \"BookingStatus\" ORDER BY Id").Should().Equal("1|OTA", "2|OTA", "2|WEBSITE");
    }

    [Fact]
    public async Task BanGhiKhachSanKhac_DocTheoIdSuaXoaDem_403_KhongDoiGi()
    {
        var own = await _rig.CreateAsync(Dept1, "OTA", "OTA");
        var foreign = await _rig.CreateAsync(Dept2, "OTA", "OTA");

        var actions = new Dictionary<string, Func<BookingStatusRequest, Task<bool>>>
        {
            ["GetById"] = async r => (await r.Service.GetById(foreign)).Status,
            ["Edit"] = async r => (await r.Service.Edit(new EditBookingStatusCommand { Id = foreign, ExpectedUpdatedDate = _rig.StampOf(foreign), Code = "OTA", Name = "Bi doi", Status = false })).Status,
            ["Delete"] = async r => (await r.Service.Delete(foreign)).Status,
            ["CountReferences"] = async r => (await r.Service.CountReferences(foreign)).Status,
            ["CountReferencesBatch"] = async r => (await r.Service.CountReferencesBatch(new BatchActionRequest { SelectedIds = [own, foreign] })).Status,
        };
        foreach (var (name, act) in actions)
        {
            var request = _rig.Request(Dept1);
            (await act(request)).Should().BeFalse(name);
            request.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>($"{name}: bộ lọc action đổi vi phạm thành 403");
        }

        _rig.Rows($"SELECT HotelId, Code, Name, Status, IFNULL(UpdatedUser, '') FROM \"BookingStatus\" WHERE Id = {foreign}").Should().Equal("2|OTA|OTA|1|");
    }

    [Fact]
    public async Task XuatDongDaChon_CoIdKhachSanKhac_403_KhongSinhTep()
    {
        var own = await _rig.CreateAsync(Dept1, "OTA", "OTA");
        var foreign = await _rig.CreateAsync(Dept2, "OTA", "OTA");
        var request = _rig.Request(Dept1);
        var excel = new Mock<IExcelExportService>();
        excel.Setup(x => x.GetExportConfig("BookingStatus", "export")).Returns(new AutoExportConfig { Columns = [new ColumnSettingExportExcelSettings { PropertyName = "Code", Header = "Mã" }] });
        var services = new ServiceCollection().AddSingleton<IEntityBaseRepository<BookingStatusEntity>>(request.Repository).BuildServiceProvider();
        var export = new ExportService(services, request.Response, excel.Object, NullLogger<ExportService>.Instance, Options.Create(new ExportExcelSettings()), request.Log);

        var result = await export.ExportAsync<BookingStatusEntity, BookingStatusDTO, BookingStatusSearchPagedCommand>(
            new ExportRequest<BookingStatusSearchPagedCommand> { SelectedIds = [own, foreign] }, request.Service, module: "BookingStatus", action: "export");

        result.Status.Should().BeFalse();
        result.Data.Should().BeNull("không sinh tệp");
        request.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("một Id khách sạn khác ⇒ 403, không trả một phần");
    }

    [Fact]
    public async Task Sua_GiuNguyenHotelId_DemThamChieuVaXoa_ChiTrongKhachSan()
    {
        var own = await _rig.CreateAsync(Dept1, "OTA", "OTA");
        var edit = _rig.Request(Dept1);
        var edited = await edit.Service.Edit(new EditBookingStatusCommand { Id = own, ExpectedUpdatedDate = _rig.StampOf(own), Code = "OTA", Name = "Doi ten", Status = true });
        edited.Status.Should().BeTrue(edited.Message + edit.Errors);
        _rig.Rows("SELECT HotelId, Name FROM \"BookingStatus\"").Should().Equal("1|Doi ten");

        _rig.SeedReservation(1, own);
        _rig.SeedReservation(2, own);    // dữ liệu lệch của khách sạn khác: KHÔNG được tính (đếm trong khách sạn đang mở — R-01-04-9, R-01-04-11)
        _rig.SeedReservation(1, null);   // đơn chưa gán nguồn: không tính
        var count = await _rig.Request(Dept1).Service.CountReferences(own);
        count.Data!.Select(x => (x.TableName, x.Count)).Should().Equal(("Reservation", 1));
        var blocked = await _rig.Request(Dept1).Service.Delete(own);
        blocked.Status.Should().BeFalse();
        blocked.Message.Should().Be("Không thể xoá vì đã có 1 bản ghi khác sử dụng");

        var free = await _rig.CreateAsync(Dept1, "WEBSITE", "Website");
        _rig.SeedReservation(2, free);   // chỉ khách sạn khác trỏ tới ⇒ không chặn
        (await _rig.Request(Dept1).Service.CountReferences(free)).Data.Should().BeEmpty();
        (await _rig.Request(Dept1).Service.Delete(free)).Status.Should().BeTrue();
        (await _rig.Request(Dept1).Service.CountReferences(free)).Data.Should().BeEmpty("không còn bản ghi ⇒ rỗng, không lỗi");
        _rig.Rows("SELECT Code FROM \"BookingStatus\"").Should().Equal("OTA");
    }

    [Fact]
    public async Task DemTheoLo_ChiDongDangSuDung_ChiDonCungKhachSan()
    {
        var used = await _rig.CreateAsync(Dept1, "OTA", "OTA");
        var onlyForeign = await _rig.CreateAsync(Dept1, "WEBSITE", "Website");
        var stopped = await _rig.CreateAsync(Dept1, "EMAIL", "Email", status: false);
        _rig.SeedReservation(1, used);
        _rig.SeedReservation(1, used);
        _rig.SeedReservation(2, used);
        _rig.SeedReservation(2, onlyForeign);
        _rig.SeedReservation(1, stopped);

        var result = await _rig.Request(Dept1).Service.CountReferencesBatch(new BatchActionRequest { SelectedIds = [used, onlyForeign, stopped, 9999] });

        result.Status.Should().BeTrue(result.Message);
        result.Data!.Select(x => (x.Id, x.Code, x.Count)).Should().Equal((used, "OTA", 2));
    }

    [Fact]
    public async Task HangLoat_DongKhachSanKhacNotFound_ConThamChieuTrongKhachSanThiInUse()
    {
        var used = await _rig.CreateAsync(Dept1, "OTA", "OTA");
        var onlyForeign = await _rig.CreateAsync(Dept1, "WEBSITE", "Website");
        var foreign = await _rig.CreateAsync(Dept2, "OTA", "OTA");
        _rig.SeedReservation(1, used);
        _rig.SeedReservation(2, onlyForeign);   // đơn của khách sạn khác không chặn xoá
        var before = _rig.Rows($"SELECT HotelId, Status, IFNULL(UpdatedUser, '') FROM \"BookingStatus\" WHERE Id = {foreign}");

        var deactivated = await _rig.Request(Dept1).Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [used, foreign] });
        deactivated.Data!.SuccessIds.Should().Equal(used);
        deactivated.Data.Failed.Select(f => (f.Id, f.Code)).Should().Equal((foreign, "NOT_FOUND"));
        var activated = await _rig.Request(Dept1).Service.BatchActivateAsync(new BatchActionRequest { SelectedIds = [used, foreign] });
        activated.Data!.SuccessIds.Should().Equal(used);
        var deleted = await _rig.Request(Dept1).Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [used, onlyForeign, foreign], ConfirmIrreversible = true });

        deleted.Data!.SuccessIds.Should().Equal(onlyForeign);
        deleted.Data.Failed.Select(f => (f.Id, f.Code)).Should().BeEquivalentTo([(used, "IN_USE"), (foreign, "NOT_FOUND")]);
        deleted.Data.Failed.Single(f => f.Id == used).Message.Should().Be("Không thể xoá vì đã có 1 bản ghi khác sử dụng");
        _rig.Rows($"SELECT HotelId, Status, IFNULL(UpdatedUser, '') FROM \"BookingStatus\" WHERE Id = {foreign}").Should().Equal(before, "hàng của khách sạn khác không bị đụng");
        _rig.Rows("SELECT Id FROM \"BookingStatus\" ORDER BY Id").Should().Equal($"{used}", $"{foreign}");
    }

    [Fact]
    public async Task NhapExcel_TrungChiXetTrongKhachSan_GhiHotelIdCuaVaiTro()
    {
        await _rig.CreateAsync(Dept1, "OTA", "Kenh OTA");
        await _rig.CreateAsync(Dept2, "WEBSITE", "Website");

        var check = _rig.Request(Dept2);
        using var dryFile = BookingStatusServiceRig.ImportFile(check.Import,
            ["OTA", "Kenh OTA", 1],      // chỉ khách sạn 1 có ⇒ hợp lệ ở khách sạn 2
            ["WEBSITE", "Khac", 1],      // trùng Mã của khách sạn 2
            ["EMAIL", "Website", 1]);    // trùng Tên của khách sạn 2
        var dry = await check.Import.ImportAsync(dryFile, dryRun: true);
        dry.Status.Should().BeTrue(dry.Message);
        dry.Data!.Rows.Select(r => r.Ok).Should().Equal(true, false, false);
        _rig.Rows("SELECT COUNT(*) FROM \"BookingStatus\"").Should().Equal(["2"], "lượt Kiểm tra không ghi");

        var commit = _rig.Request(Dept2);
        using var file = BookingStatusServiceRig.ImportFile(commit.Import, ["OTA", "Kenh OTA", 0], ["WEBSITE", "Khac", 1], ["EMAIL", "Email", null]);
        var imported = await commit.Import.ImportAsync(file, dryRun: false);

        imported.Status.Should().BeTrue(imported.Message + commit.Errors);
        imported.Data!.Rows.Select(r => r.Ok).Should().Equal(true, false, true);
        _rig.Rows("SELECT Code, HotelId, Status, CreatedUser FROM \"BookingStatus\" ORDER BY Id").Should().Equal("OTA|1|1|7", "WEBSITE|2|1|7", "OTA|2|0|7", "EMAIL|2|1|7");
    }

    [Fact]
    public async Task DonViChuaGanKhachSan_FailClosed()
    {
        var existing = await _rig.CreateAsync(Dept1, "OTA", "OTA");

        var actions = new Dictionary<string, Func<BookingStatusRequest, Task<bool>>>
        {
            ["SearchPaged"] = async r => (await r.Service.SearchPagedAsync(new BookingStatusSearchPagedCommand { PageIndex = 1 })).Status,
            ["Count"] = async r => (await r.Service.Count(new BookingStatusCountCommand())).Status,
            ["Create"] = async r => (await r.Service.Create(new CreateBookingStatusCommand { Code = "X", Name = "X" })).Status,
            ["CountReferences"] = async r => (await r.Service.CountReferences(existing)).Status,
            ["CountReferencesBatch"] = async r => (await r.Service.CountReferencesBatch(new BatchActionRequest { SelectedIds = [existing] })).Status,
        };
        foreach (var (name, act) in actions)
        {
            var request = _rig.Request(99);
            (await act(request)).Should().BeFalse(name);
            request.Hotel.Violation.Should().BeOfType<HotelContextRequiredException>($"{name}: bộ lọc action đổi vi phạm thành 400");
        }

        var batch = await _rig.Request(99).Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [existing] });
        (batch.Data?.SuccessIds ?? []).Should().BeEmpty("không có khách sạn ⇒ lô không đổi dòng nào");
        var write = _rig.Request(99);
        using var file = BookingStatusServiceRig.ImportFile(write.Import, ["EMAIL", "Email", 1]);
        var imported = await write.Import.ImportAsync(file, dryRun: false);
        (imported.Data?.Success ?? 0).Should().Be(0);
        write.Hotel.Violation.Should().BeOfType<HotelContextRequiredException>();
        _rig.Rows("SELECT Code, HotelId, Status FROM \"BookingStatus\"").Should().Equal("OTA|1|1");
    }
}
