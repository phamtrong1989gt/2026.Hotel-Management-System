using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain.HotelScope;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using PTCore.Domain.Core;
using PTCore.Modules.Platform.Application.Excel;
using PTCore.Persistence.Base;
using ComplaintCategoryEntity = App.Modules.PMS.Domain.ComplaintCategory;

namespace App.Tests.PMS.Modules.ComplaintCategory;

/// <summary>
/// Loại khiếu nại THEO KHÁCH SẠN (A-97; R-01-06-3/4/5/8/9/10/14/16…20): người dùng khách sạn A chỉ thấy / sửa / xoá / đếm / xuất / nhập loại của khách sạn A; Mã và Tên duy nhất TRONG khách sạn; đếm khiếu nại tham chiếu chỉ trong khách sạn;
/// <c>HotelId</c> do máy chủ gán và không đổi khi sửa; thao tác hàng loạt không đụng dòng khách sạn khác; đơn vị chưa gán khách sạn ⇒ fail-closed.
/// </summary>
public sealed class ComplaintCategoryHotelScopeTests : IDisposable
{
    private const int Dept1 = ComplaintCategoryServiceRig.Dept1;
    private const int Dept2 = ComplaintCategoryServiceRig.Dept2;

    private readonly ComplaintCategoryServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task DanhSachVaChip_ChiThayKhachSanCuaVaiTro_HotelIdDoMayChuGan()
    {
        await _rig.CreateAsync(Dept1, "PHONG", "Phong");
        await _rig.CreateAsync(Dept2, "THAI_DO", "Thai do");
        await _rig.CreateAsync(Dept2, "HOA_DON", "Hoa don", status: false);

        var page = await _rig.Request(Dept1).Service.SearchPagedAsync(new ComplaintCategorySearchPagedCommand { PageIndex = 1 });

        page.Status.Should().BeTrue(page.Message);
        page.Data!.Select(x => x.Code).Should().Equal("PHONG");
        var chips = await _rig.Request(Dept1).Service.Count(new ComplaintCategoryCountCommand());
        chips.Data!.Single(x => x.Status == null).Count.Should().Be(1);
        _rig.Rows("SELECT Code, HotelId FROM \"ComplaintCategory\" ORDER BY Id").Should().Equal("PHONG|1", "THAI_DO|2", "HOA_DON|2");
    }

    [Fact]
    public async Task MaVaTen_DuyNhatTrongKhachSan_KhachSanKhacDungLaiDuoc()
    {
        var own = await _rig.CreateAsync(Dept1, "PHONG", "Loi phong");
        await _rig.CreateAsync(Dept2, "PHONG", "Loi phong");   // cùng Mã + Tên ở khách sạn khác: hợp lệ (chỉ mục (HotelId, Code) / (HotelId, Name))
        await _rig.CreateAsync(Dept2, "THAI_DO", "Thai do");

        var sameCode = await _rig.Request(Dept1).Service.Create(new CreateComplaintCategoryCommand { Code = "PHONG", Name = "Khac" });
        sameCode.Status.Should().BeFalse();
        sameCode.Field.Should().Be("Code");
        var sameName = await _rig.Request(Dept1).Service.Create(new CreateComplaintCategoryCommand { Code = "KHAC", Name = "Loi phong" });
        sameName.Status.Should().BeFalse();
        sameName.Field.Should().Be("Name");
        var reuseOnEdit = await _rig.Request(Dept1).Service.Edit(new EditComplaintCategoryCommand { Id = own, Code = "PHONG", Name = "Thai do", Status = true, ExpectedUpdatedDate = _rig.Stamp(own) });
        reuseOnEdit.Status.Should().BeTrue("Tên chỉ có ở khách sạn khác thì sửa sang được (Mã khoá sau khi tạo — R-01-06-6): " + reuseOnEdit.Message);

        _rig.Rows("SELECT HotelId, Code FROM \"ComplaintCategory\" ORDER BY Id").Should().Equal("1|PHONG", "2|PHONG", "2|THAI_DO");
    }

    [Fact]
    public async Task BanGhiKhachSanKhac_DocTheoIdSuaXoaDem_403_KhongDoiGi()
    {
        var own = await _rig.CreateAsync(Dept1, "PHONG", "Phong");
        var foreign = await _rig.CreateAsync(Dept2, "PHONG", "Phong");

        var actions = new Dictionary<string, Func<ComplaintCategoryRequest, Task<bool>>>
        {
            ["GetById"] = async r => (await r.Service.GetById(foreign)).Status,
            ["Edit"] = async r => (await r.Service.Edit(new EditComplaintCategoryCommand { Id = foreign, Code = "PHONG", Name = "Bi doi", Status = false, ExpectedUpdatedDate = _rig.Stamp(foreign) })).Status,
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

        _rig.Rows($"SELECT HotelId, Code, Name, Status, IFNULL(UpdatedUser, '') FROM \"ComplaintCategory\" WHERE Id = {foreign}").Should().Equal("2|PHONG|Phong|1|");
    }

    [Fact]
    public async Task XuatDongDaChon_CoIdKhachSanKhac_403_KhongSinhTep()
    {
        var own = await _rig.CreateAsync(Dept1, "PHONG", "Phong");
        var foreign = await _rig.CreateAsync(Dept2, "PHONG", "Phong");
        var request = _rig.Request(Dept1);
        var excel = new Mock<IExcelExportService>();
        excel.Setup(x => x.GetExportConfig("ComplaintCategory", "export")).Returns(new AutoExportConfig { Columns = [new ColumnSettingExportExcelSettings { PropertyName = "Code", Header = "Mã" }] });
        var services = new ServiceCollection().AddSingleton<IEntityBaseRepository<ComplaintCategoryEntity>>(request.Repository).BuildServiceProvider();
        var export = new ExportService(services, request.Response, excel.Object, NullLogger<ExportService>.Instance, Options.Create(new ExportExcelSettings()), request.Log);

        var result = await export.ExportAsync<ComplaintCategoryEntity, ComplaintCategoryDTO, ComplaintCategorySearchPagedCommand>(
            new ExportRequest<ComplaintCategorySearchPagedCommand> { SelectedIds = [own, foreign] }, request.Service, module: "ComplaintCategory", action: "export");

        result.Status.Should().BeFalse();
        result.Data.Should().BeNull("không sinh tệp");
        request.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("một Id khách sạn khác ⇒ 403, không trả một phần");
    }

    [Fact]
    public async Task Sua_GiuNguyenHotelId_DemThamChieuVaXoa_ChiTrongKhachSan()
    {
        var own = await _rig.CreateAsync(Dept1, "PHONG", "Phong");
        var edit = _rig.Request(Dept1);
        var edited = await edit.Service.Edit(new EditComplaintCategoryCommand { Id = own, Code = "PHONG", Name = "Doi ten", Status = true, ExpectedUpdatedDate = _rig.Stamp(own) });
        edited.Status.Should().BeTrue(edited.Message + edit.Errors);
        _rig.Rows("SELECT HotelId, Name FROM \"ComplaintCategory\"").Should().Equal("1|Doi ten");

        _rig.SeedComplaint(1, own);
        _rig.SeedComplaint(2, own);    // dữ liệu lệch của khách sạn khác: KHÔNG được tính (đếm trong khách sạn đang mở — R-01-06-9, R-01-06-10)
        var count = await _rig.Request(Dept1).Service.CountReferences(own);
        count.Data!.Select(x => (x.TableName, x.Count)).Should().Equal(("Complaint", 1));
        var blocked = await _rig.Request(Dept1).Service.Delete(own);
        blocked.Status.Should().BeFalse();
        blocked.Message.Should().Be("Không thể xoá vì đã có 1 bản ghi khác sử dụng");

        var free = await _rig.CreateAsync(Dept1, "THAI_DO", "Thai do");
        _rig.SeedComplaint(2, free);   // chỉ khách sạn khác trỏ tới ⇒ không chặn
        (await _rig.Request(Dept1).Service.CountReferences(free)).Data.Should().BeEmpty();
        (await _rig.Request(Dept1).Service.Delete(free)).Status.Should().BeTrue();
        (await _rig.Request(Dept1).Service.CountReferences(free)).Data.Should().BeEmpty("không còn bản ghi ⇒ rỗng, không lỗi");
        _rig.Rows("SELECT Code FROM \"ComplaintCategory\"").Should().Equal("PHONG");
    }

    [Fact]
    public async Task DemTheoLo_ChiDongDangSuDung_ChiKhieuNaiCungKhachSan()
    {
        var used = await _rig.CreateAsync(Dept1, "PHONG", "Phong");
        var onlyForeign = await _rig.CreateAsync(Dept1, "THAI_DO", "Thai do");
        var stopped = await _rig.CreateAsync(Dept1, "HOA_DON", "Hoa don", status: false);
        _rig.SeedComplaint(1, used);
        _rig.SeedComplaint(1, used);
        _rig.SeedComplaint(2, used);
        _rig.SeedComplaint(2, onlyForeign);
        _rig.SeedComplaint(1, stopped);

        var result = await _rig.Request(Dept1).Service.CountReferencesBatch(new BatchActionRequest { SelectedIds = [used, onlyForeign, stopped, 9999] });

        result.Status.Should().BeTrue(result.Message);
        result.Data!.Select(x => (x.Id, x.Code, x.Count)).Should().Equal((used, "PHONG", 2));
    }

    [Fact]
    public async Task HangLoat_DongKhachSanKhacNotFound_ConThamChieuTrongKhachSanThiInUse()
    {
        var used = await _rig.CreateAsync(Dept1, "PHONG", "Phong");
        var onlyForeign = await _rig.CreateAsync(Dept1, "THAI_DO", "Thai do");
        var foreign = await _rig.CreateAsync(Dept2, "PHONG", "Phong");
        _rig.SeedComplaint(1, used);
        _rig.SeedComplaint(2, onlyForeign);   // khiếu nại của khách sạn khác không chặn xoá
        var before = _rig.Rows($"SELECT HotelId, Status, IFNULL(UpdatedUser, '') FROM \"ComplaintCategory\" WHERE Id = {foreign}");

        var deactivated = await _rig.Request(Dept1).Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [used, foreign] });
        deactivated.Data!.SuccessIds.Should().Equal(used);
        deactivated.Data.Failed.Select(f => (f.Id, f.Code)).Should().Equal((foreign, "NOT_FOUND"));
        var activated = await _rig.Request(Dept1).Service.BatchActivateAsync(new BatchActionRequest { SelectedIds = [used, foreign] });
        activated.Data!.SuccessIds.Should().Equal(used);
        var deleted = await _rig.Request(Dept1).Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [used, onlyForeign, foreign], ConfirmIrreversible = true });

        deleted.Data!.SuccessIds.Should().Equal(onlyForeign);
        deleted.Data.Failed.Select(f => (f.Id, f.Code)).Should().BeEquivalentTo([(used, "IN_USE"), (foreign, "NOT_FOUND")]);
        deleted.Data.Failed.Single(f => f.Id == used).Message.Should().Be("Không thể xoá vì đã có 1 bản ghi khác sử dụng");
        _rig.Rows($"SELECT HotelId, Status, IFNULL(UpdatedUser, '') FROM \"ComplaintCategory\" WHERE Id = {foreign}").Should().Equal(before, "hàng của khách sạn khác không bị đụng");
        _rig.Rows("SELECT Id FROM \"ComplaintCategory\" ORDER BY Id").Should().Equal($"{used}", $"{foreign}");
    }

    [Fact]
    public async Task NhapExcel_TrungChiXetTrongKhachSan_GhiHotelIdCuaVaiTro()
    {
        await _rig.CreateAsync(Dept1, "PHONG", "Loi phong");
        await _rig.CreateAsync(Dept2, "THAI_DO", "Thai do");

        var check = _rig.Request(Dept2);
        using var dryFile = ComplaintCategoryServiceRig.ImportFile(check.Import,
            ["PHONG", "Loi phong", 1],   // chỉ khách sạn 1 có ⇒ hợp lệ ở khách sạn 2
            ["THAI_DO", "Khac", 1],      // trùng Mã của khách sạn 2
            ["HOA_DON", "Thai do", 1]);  // trùng Tên của khách sạn 2
        var dry = await check.Import.ImportAsync(dryFile, dryRun: true);
        dry.Status.Should().BeTrue(dry.Message);
        dry.Data!.Rows.Select(r => r.Ok).Should().Equal(true, false, false);
        _rig.Rows("SELECT COUNT(*) FROM \"ComplaintCategory\"").Should().Equal(["2"], "lượt Kiểm tra không ghi");

        var commit = _rig.Request(Dept2);
        using var file = ComplaintCategoryServiceRig.ImportFile(commit.Import, ["PHONG", "Loi phong", 0], ["THAI_DO", "Khac", 1], ["HOA_DON", "Hoa don", null]);
        var imported = await commit.Import.ImportAsync(file, dryRun: false);

        imported.Status.Should().BeTrue(imported.Message + commit.Errors);
        imported.Data!.Rows.Select(r => r.Ok).Should().Equal(true, false, true);
        _rig.Rows("SELECT Code, HotelId, Status, CreatedUser FROM \"ComplaintCategory\" ORDER BY Id").Should().Equal("PHONG|1|1|7", "THAI_DO|2|1|7", "PHONG|2|0|7", "HOA_DON|2|1|7");
    }

    [Fact]
    public async Task DonViChuaGanKhachSan_FailClosed()
    {
        var existing = await _rig.CreateAsync(Dept1, "PHONG", "Phong");

        var actions = new Dictionary<string, Func<ComplaintCategoryRequest, Task<bool>>>
        {
            ["SearchPaged"] = async r => (await r.Service.SearchPagedAsync(new ComplaintCategorySearchPagedCommand { PageIndex = 1 })).Status,
            ["Count"] = async r => (await r.Service.Count(new ComplaintCategoryCountCommand())).Status,
            ["Create"] = async r => (await r.Service.Create(new CreateComplaintCategoryCommand { Code = "X", Name = "X" })).Status,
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
        using var file = ComplaintCategoryServiceRig.ImportFile(write.Import, ["HOA_DON", "Hoa don", 1]);
        var imported = await write.Import.ImportAsync(file, dryRun: false);
        (imported.Data?.Success ?? 0).Should().Be(0);
        write.Hotel.Violation.Should().BeOfType<HotelContextRequiredException>();
        _rig.Rows("SELECT Code, HotelId, Status FROM \"ComplaintCategory\"").Should().Equal("PHONG|1|1");
    }
}
