using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain.HotelScope;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using PTCore.Domain.Core;
using PTCore.Modules.Platform.Application.Excel;
using PTCore.Persistence.Base;
using PaymentEntity = App.Modules.PMS.Domain.Payment;

namespace App.Tests.PMS.Modules.PaymentMethod;

/// <summary>
/// Hình thức thanh toán THEO KHÁCH SẠN (A-97; R-01-07-3/4/5/8/9/16/19…23): người dùng khách sạn A chỉ thấy / sửa / xoá / đếm / xuất / nhập hình thức của khách sạn A; Mã và Tên duy nhất TRONG khách sạn; đếm tham chiếu <c>Reservation.PaymentId</c> chỉ trong khách sạn;
/// <c>HotelId</c> do máy chủ gán và không đổi khi sửa; thao tác hàng loạt không đụng dòng khách sạn khác; đơn vị chưa gán khách sạn ⇒ fail-closed; chỉ mục EF đúng tên DDL.
/// </summary>
public sealed class PaymentMethodHotelScopeTests : IDisposable
{
    private const int Dept1 = PaymentMethodServiceRig.Dept1;
    private const int Dept2 = PaymentMethodServiceRig.Dept2;

    private readonly PaymentMethodServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    [Fact]
    public void ChiMucEf_DuyNhatTheoKhachSan_DungTenDdl()
    {
        using var db = _rig.ModelContext();

        var indexes = db.Model.FindEntityType(typeof(PaymentEntity))!.GetIndexes()
            .Select(i => $"{i.GetDatabaseName()}|{i.IsUnique}|{string.Join(",", i.Properties.Select(p => p.Name))}")
            .ToList();

        indexes.Should().BeEquivalentTo("UX_Payment_HotelId_Code|True|HotelId,Code", "UX_Payment_HotelId_Name|True|HotelId,Name");
    }

    [Fact]
    public async Task DanhSachVaChip_ChiThayKhachSanCuaVaiTro_HotelIdDoMayChuGan()
    {
        await _rig.CreateAsync(Dept1, "TIEN_MAT", "Tien mat");
        await _rig.CreateAsync(Dept2, "THE", "The");
        await _rig.CreateAsync(Dept2, "QR", "Quet ma", status: false);

        var page = await _rig.Request(Dept1).Service.SearchPagedAsync(new PaymentSearchPagedCommand { PageIndex = 1 });

        page.Status.Should().BeTrue(page.Message);
        page.Data!.Select(x => x.Code).Should().Equal("TIEN_MAT");
        var chips = await _rig.Request(Dept1).Service.Count(new PaymentCountCommand());
        chips.Data!.Single(x => x.Status == null).Count.Should().Be(1);
        _rig.Rows("SELECT Code, HotelId FROM \"Payment\" ORDER BY Id").Should().Equal("TIEN_MAT|1", "THE|2", "QR|2");
    }

    [Fact]
    public async Task MaVaTen_DuyNhatTrongKhachSan_KhachSanKhacDungLaiDuoc()
    {
        var own = await _rig.CreateAsync(Dept1, "TIEN_MAT", "Tien mat quay");
        await _rig.CreateAsync(Dept2, "TIEN_MAT", "Tien mat quay");   // cùng Mã + Tên ở khách sạn khác: hợp lệ (chỉ mục (HotelId, Code) / (HotelId, Name))
        await _rig.CreateAsync(Dept2, "THE", "The");

        var sameCode = await _rig.Request(Dept1).Service.Create(new CreatePaymentCommand { Code = "TIEN_MAT", Name = "Khac" });
        sameCode.Status.Should().BeFalse();
        sameCode.Field.Should().Be("Code");
        var sameName = await _rig.Request(Dept1).Service.Create(new CreatePaymentCommand { Code = "KHAC", Name = "Tien mat quay" });
        sameName.Status.Should().BeFalse();
        sameName.Field.Should().Be("Name");
        var reuseOnEdit = await _rig.Request(Dept1).Service.Edit(new EditPaymentCommand { Id = own, Code = "TIEN_MAT", Name = "The", Status = true, ExpectedUpdatedDate = _rig.Stamp(own) });
        reuseOnEdit.Status.Should().BeTrue("Tên chỉ có ở khách sạn khác thì sửa sang được (Mã khoá sau khi tạo — R-01-07-6): " + reuseOnEdit.Message);

        _rig.Rows("SELECT HotelId, Code FROM \"Payment\" ORDER BY Id").Should().Equal("1|TIEN_MAT", "2|TIEN_MAT", "2|THE");
    }

    [Fact]
    public async Task BanGhiKhachSanKhac_DocTheoIdSuaXoaDem_403_KhongDoiGi()
    {
        var own = await _rig.CreateAsync(Dept1, "THE", "The");
        var foreign = await _rig.CreateAsync(Dept2, "THE", "The");

        var actions = new Dictionary<string, Func<PaymentMethodRequest, Task<bool>>>
        {
            ["GetById"] = async r => (await r.Service.GetById(foreign)).Status,
            ["Edit"] = async r => (await r.Service.Edit(new EditPaymentCommand { Id = foreign, Code = "THE", Name = "Bi doi", Status = false, ExpectedUpdatedDate = _rig.Stamp(foreign) })).Status,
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

        _rig.Rows($"SELECT HotelId, Code, Name, Status, IFNULL(UpdatedUser, '') FROM \"Payment\" WHERE Id = {foreign}").Should().Equal("2|THE|The|1|");
    }

    [Fact]
    public async Task XuatDongDaChon_CoIdKhachSanKhac_403_KhongSinhTep()
    {
        var own = await _rig.CreateAsync(Dept1, "THE", "The");
        var foreign = await _rig.CreateAsync(Dept2, "THE", "The");
        var request = _rig.Request(Dept1);
        var excel = new Mock<IExcelExportService>();
        excel.Setup(x => x.GetExportConfig("PaymentMethod", "export")).Returns(new AutoExportConfig { Columns = [new ColumnSettingExportExcelSettings { PropertyName = "Code", Header = "Mã" }] });
        var services = new ServiceCollection().AddSingleton<IEntityBaseRepository<PaymentEntity>>(request.Repository).BuildServiceProvider();
        var export = new ExportService(services, request.Response, excel.Object, NullLogger<ExportService>.Instance, Options.Create(new ExportExcelSettings()), request.Log);

        var result = await export.ExportAsync<PaymentEntity, PaymentDTO, PaymentSearchPagedCommand>(
            new ExportRequest<PaymentSearchPagedCommand> { SelectedIds = [own, foreign] }, request.Service, module: "PaymentMethod", action: "export");

        result.Status.Should().BeFalse();
        result.Data.Should().BeNull("không sinh tệp");
        request.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("một Id khách sạn khác ⇒ 403, không trả một phần");
    }

    [Fact]
    public async Task Sua_GiuNguyenHotelId_DemThamChieuVaXoa_ChiTrongKhachSan()
    {
        var own = await _rig.CreateAsync(Dept1, "THE", "The");
        var edit = _rig.Request(Dept1);
        var edited = await edit.Service.Edit(new EditPaymentCommand { Id = own, Code = "THE", Name = "Doi ten", Status = true, ExpectedUpdatedDate = _rig.Stamp(own) });
        edited.Status.Should().BeTrue(edited.Message + edit.Errors);
        _rig.Rows("SELECT HotelId, Name FROM \"Payment\"").Should().Equal("1|Doi ten");

        _rig.SeedReservation(1, own);
        _rig.SeedReservation(2, own);    // dữ liệu lệch của khách sạn khác: KHÔNG được tính (đếm trong khách sạn đang mở — R-01-07-9, R-01-07-11)
        _rig.SeedReservation(1, null);   // đơn chưa gán hình thức: không tính
        var count = await _rig.Request(Dept1).Service.CountReferences(own);
        count.Data!.Select(x => (x.TableName, x.Count)).Should().Equal(("Reservation", 1));
        var blocked = await _rig.Request(Dept1).Service.Delete(own);
        blocked.Status.Should().BeFalse();
        blocked.Message.Should().Be("Không thể xoá vì đã có 1 bản ghi khác sử dụng");

        var free = await _rig.CreateAsync(Dept1, "QR", "Quet ma");
        _rig.SeedReservation(2, free);   // chỉ khách sạn khác trỏ tới ⇒ không chặn
        (await _rig.Request(Dept1).Service.CountReferences(free)).Data.Should().BeEmpty();
        (await _rig.Request(Dept1).Service.Delete(free)).Status.Should().BeTrue();
        (await _rig.Request(Dept1).Service.CountReferences(free)).Data.Should().BeEmpty("không còn bản ghi ⇒ rỗng, không lỗi");
        _rig.Rows("SELECT Code FROM \"Payment\"").Should().Equal("THE");
    }

    [Fact]
    public async Task DemTheoLo_ChiDongDangSuDung_ChiDonCungKhachSan()
    {
        var used = await _rig.CreateAsync(Dept1, "THE", "The");
        var onlyForeign = await _rig.CreateAsync(Dept1, "QR", "Quet ma");
        var stopped = await _rig.CreateAsync(Dept1, "VOUCHER", "Voucher", status: false);
        _rig.SeedReservation(1, used);
        _rig.SeedReservation(1, used);
        _rig.SeedReservation(2, used);
        _rig.SeedReservation(2, onlyForeign);
        _rig.SeedReservation(1, stopped);

        var result = await _rig.Request(Dept1).Service.CountReferencesBatch(new BatchActionRequest { SelectedIds = [used, onlyForeign, stopped, 9999] });

        result.Status.Should().BeTrue(result.Message);
        result.Data!.Select(x => (x.Id, x.Code, x.Count)).Should().Equal((used, "THE", 2));
    }

    [Fact]
    public async Task HangLoat_DongKhachSanKhacNotFound_ConThamChieuTrongKhachSanThiInUse()
    {
        var used = await _rig.CreateAsync(Dept1, "THE", "The");
        var onlyForeign = await _rig.CreateAsync(Dept1, "QR", "Quet ma");
        var foreign = await _rig.CreateAsync(Dept2, "THE", "The");
        _rig.SeedReservation(1, used);
        _rig.SeedReservation(2, onlyForeign);   // đơn của khách sạn khác không chặn xoá
        var before = _rig.Rows($"SELECT HotelId, Status, IFNULL(UpdatedUser, '') FROM \"Payment\" WHERE Id = {foreign}");

        var deactivated = await _rig.Request(Dept1).Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [used, foreign] });
        deactivated.Data!.SuccessIds.Should().Equal(used);
        deactivated.Data.Failed.Select(f => (f.Id, f.Code)).Should().Equal((foreign, "NOT_FOUND"));
        var activated = await _rig.Request(Dept1).Service.BatchActivateAsync(new BatchActionRequest { SelectedIds = [used, foreign] });
        activated.Data!.SuccessIds.Should().Equal(used);
        var deleted = await _rig.Request(Dept1).Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [used, onlyForeign, foreign], ConfirmIrreversible = true });

        deleted.Data!.SuccessIds.Should().Equal(onlyForeign);
        deleted.Data.Failed.Select(f => (f.Id, f.Code)).Should().BeEquivalentTo([(used, "IN_USE"), (foreign, "NOT_FOUND")]);
        deleted.Data.Failed.Single(f => f.Id == used).Message.Should().Be("Không thể xoá vì đã có 1 bản ghi khác sử dụng");
        _rig.Rows($"SELECT HotelId, Status, IFNULL(UpdatedUser, '') FROM \"Payment\" WHERE Id = {foreign}").Should().Equal(before, "hàng của khách sạn khác không bị đụng");
        _rig.Rows("SELECT Id FROM \"Payment\" ORDER BY Id").Should().Equal($"{used}", $"{foreign}");
    }

    [Fact]
    public async Task NhapExcel_TrungChiXetTrongKhachSan_GhiHotelIdCuaVaiTro()
    {
        await _rig.CreateAsync(Dept1, "TIEN_MAT", "Tien mat quay");
        await _rig.CreateAsync(Dept2, "THE", "The");

        var check = _rig.Request(Dept2);
        using var dryFile = PaymentMethodServiceRig.ImportFile(check.Import,
            ["TIEN_MAT", "Tien mat quay", 1],   // chỉ khách sạn 1 có ⇒ hợp lệ ở khách sạn 2
            ["THE", "Khac", 1],                 // trùng Mã của khách sạn 2
            ["QR", "The", 1]);                  // trùng Tên của khách sạn 2
        var dry = await check.Import.ImportAsync(dryFile, dryRun: true);
        dry.Status.Should().BeTrue(dry.Message);
        dry.Data!.Rows.Select(r => r.Ok).Should().Equal(true, false, false);
        _rig.Rows("SELECT COUNT(*) FROM \"Payment\"").Should().Equal(["2"], "lượt Kiểm tra không ghi");

        var commit = _rig.Request(Dept2);
        using var file = PaymentMethodServiceRig.ImportFile(commit.Import, ["TIEN_MAT", "Tien mat quay", 0], ["THE", "Khac", 1], ["QR", "Quet ma", null]);
        var imported = await commit.Import.ImportAsync(file, dryRun: false);

        imported.Status.Should().BeTrue(imported.Message + commit.Errors);
        imported.Data!.Rows.Select(r => r.Ok).Should().Equal(true, false, true);
        _rig.Rows("SELECT Code, HotelId, Status, CreatedUser FROM \"Payment\" ORDER BY Id").Should().Equal("TIEN_MAT|1|1|7", "THE|2|1|7", "TIEN_MAT|2|0|7", "QR|2|1|7");
    }

    [Fact]
    public async Task DonViChuaGanKhachSan_FailClosed()
    {
        var existing = await _rig.CreateAsync(Dept1, "THE", "The");

        var actions = new Dictionary<string, Func<PaymentMethodRequest, Task<bool>>>
        {
            ["SearchPaged"] = async r => (await r.Service.SearchPagedAsync(new PaymentSearchPagedCommand { PageIndex = 1 })).Status,
            ["Count"] = async r => (await r.Service.Count(new PaymentCountCommand())).Status,
            ["Create"] = async r => (await r.Service.Create(new CreatePaymentCommand { Code = "X", Name = "X" })).Status,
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
        using var file = PaymentMethodServiceRig.ImportFile(write.Import, ["QR", "Quet ma", 1]);
        var imported = await write.Import.ImportAsync(file, dryRun: false);
        (imported.Data?.Success ?? 0).Should().Be(0);
        write.Hotel.Violation.Should().BeOfType<HotelContextRequiredException>();
        _rig.Rows("SELECT Code, HotelId, Status FROM \"Payment\"").Should().Equal("THE|1|1");
    }
}
