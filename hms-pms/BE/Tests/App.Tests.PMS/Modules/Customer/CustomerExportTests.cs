using System.Text.Json;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using OfficeOpenXml;
using PTCore.Application;
using PTCore.Domain.Core;
using PTCore.Modules.Platform.Application.Excel;
using PTCore.Persistence.Base;
using CustomerEntity = App.Modules.PMS.Domain.Customer;

namespace App.Tests.PMS.Modules.Customer;

/// <summary>Xuất Excel khách (R-03-03-62/64): cột cấm không thể xuất hiện, chỉ khách sạn đang mở, bỏ khách ẩn danh hoá, nhật ký không chứa dữ liệu cá nhân. Chạy khung xuất THẬT của lõi với <c>export.json</c> thật.</summary>
public sealed class CustomerExportTests : IDisposable
{
    private const string Card = "079123456789";

    private readonly CustomerServiceRig _rig = new();

    public void Dispose() => _rig.Dispose();

    [Fact]
    public void CotXuat_DungMuoiMotCot_DongXuatKhongCoSoGiayToVaNgaySinh()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Export", "Customer", "export.json");
        using var json = JsonDocument.Parse(File.ReadAllText(path));
        var columns = json.RootElement.GetProperty("Columns").EnumerateArray().Select(x => x.GetProperty("PropertyName").GetString()).ToList();

        columns.Should().Equal("FullName", "Sex", "NationalityName", "IdentificationType", "Phone", "Email", "Address", "GuestClassName", "Note", "CreatedDate", "UpdatedDate");
        typeof(CustomerExportRowDTO).GetProperties().Select(x => x.Name).Should().NotContain([nameof(CustomerEntity.IdentificationCard), nameof(CustomerEntity.Birthday)]);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task XuatThat_KhongCoSoGiayToNgaySinh_BoKhachAnDanh_NhatKyKhongCoDuLieuCaNhan(bool selected)
    {
        var command = CustomerServiceRig.NewCustomer("Nguyen Van Bimat", Card, "0901000111");
        command.Birthday = new DateTime(1987, 3, 4);
        command.GuestClassId = CustomerServiceRig.Vip;
        var kept = await _rig.CreateAsync(CustomerServiceRig.Dept1, command);
        var anonymized = await _rig.CreateAsync(CustomerServiceRig.Dept1, CustomerServiceRig.NewCustomer("Se An Danh"));
        _rig.MarkAnonymized(anonymized);
        await _rig.CreateAsync(CustomerServiceRig.Dept2, CustomerServiceRig.NewCustomer("Khach Khach San Hai"));

        var body = selected
            ? new ExportRequest<CustomerSearchPagedCommand> { SelectedIds = [kept, anonymized] }
            : new ExportRequest<CustomerSearchPagedCommand> { Search = new CustomerSearchPagedCommand() };
        var (request, file) = await ExportAsync(body);

        file.Status.Should().BeTrue(file.Message + request.Errors);
        using var package = new ExcelPackage(new MemoryStream(file.Data!.Content));
        var cells = package.Workbook.Worksheets[0].Cells.Select(x => x.Text).ToList();
        cells.Should().Contain(["Họ tên", "Nguyen Van Bimat", "0901000111", "Việt Nam", "Khach VIP", "Căn cước công dân", "Nam"]);
        cells.Should().NotContain(x => x.Contains(Card) || x.Contains("1987"));
        cells.Should().NotContain(["Số giấy tờ", "Ngày sinh", "ĐÃ ẨN DANH", "Khach Khach San Hai"]);

        var line = _rig.ActivityLog().Where(x => x.Contains("ExportCustomer:")).Should().ContainSingle().Which;
        line.Should().Contain("khách sạn #1").And.Contain("số dòng: 1").And.Contain(selected ? "đã chọn 2 dòng" : "không lọc").And.NotContain("Bimat").And.NotContain(Card);
    }

    [Fact]
    public async Task XuatTheoBoLoc_TimNhanh_NhatKyChiGhiCoLoc_VaIdKhachSanKhac_KhongSinhTep()
    {
        await _rig.CreateAsync(CustomerServiceRig.Dept1, CustomerServiceRig.NewCustomer("Nguyen Van Bimat", phone: "0901000111"));
        await _rig.CreateAsync(CustomerServiceRig.Dept1, CustomerServiceRig.NewCustomer("Nguoi Khac"));
        var foreign = await _rig.CreateAsync(CustomerServiceRig.Dept2, CustomerServiceRig.NewCustomer("Khach Hai"));

        var (request, file) = await ExportAsync(new ExportRequest<CustomerSearchPagedCommand> { Search = new CustomerSearchPagedCommand { PhoneKeyword = "+84901000111", Sex = ESex.Male } });
        file.Status.Should().BeTrue(file.Message + request.Errors);
        _rig.ActivityLog().Single(x => x.Contains("ExportCustomer:")).Should().Contain("tìm theo điện thoại: có; giới tính: Nam").And.Contain("số dòng: 1").And.NotContain("901000111");

        var (filtered, advanced) = await ExportAsync(new ExportRequest<CustomerSearchPagedCommand> { Search = new CustomerSearchPagedCommand { Filter = """{"op":"and","items":[{"field":"phone","operator":"contains","value":"901000111"}]}""" } });
        advanced.Status.Should().BeTrue(advanced.Message + filtered.Errors);
        _rig.ActivityLog().Last(x => x.Contains("ExportCustomer:")).Should().Contain("lọc nâng cao: có").And.Contain("số dòng: 1").And.NotContain("901000111");

        var (denied, none) = await ExportAsync(new ExportRequest<CustomerSearchPagedCommand> { SelectedIds = [foreign] });
        none.Status.Should().BeFalse();
        none.Data.Should().BeNull("không sinh tệp");
        denied.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>();
        _rig.ActivityLog().Count(x => x.Contains("ExportCustomer:")).Should().Be(2, "chỉ hai lần xuất thành công — lần bị từ chối không ghi «đã xuất»");
    }

    private async Task<(CustomerRequest Request, APIResponse<ExportFileDto> File)> ExportAsync(ExportRequest<CustomerSearchPagedCommand> body)
    {
        var request = _rig.Request(CustomerServiceRig.Dept1);
        var env = new Mock<IWebHostEnvironment>();
        env.SetupGet(x => x.ContentRootPath).Returns(AppContext.BaseDirectory);
        env.SetupGet(x => x.WebRootPath).Returns(AppContext.BaseDirectory);
        var services = new ServiceCollection().AddSingleton<IEntityBaseRepository<CustomerEntity>>(request.Repository).BuildServiceProvider();
        var export = new ExportService(services, request.Response, new ExcelExportService(env.Object), NullLogger<ExportService>.Instance, Options.Create(new ExportExcelSettings()), request.Log);

        // Đúng thứ tự của CustomerController.Export.
        await request.Export.PrepareAsync(body);
        var file = await export.ExportAsync<CustomerEntity, CustomerExportRowDTO, CustomerSearchPagedCommand>(body, request.Export, module: "Customer", action: "export");
        if (file.Status)
            await request.Export.LogAsync(body);
        return (request, file);
    }
}
