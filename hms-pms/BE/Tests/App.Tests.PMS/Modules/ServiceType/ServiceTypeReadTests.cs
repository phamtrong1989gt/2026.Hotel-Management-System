using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain.HotelScope;
using PTCore.Domain.Core;
using ServiceTypeEntity = App.Modules.PMS.Domain.ServiceType;

namespace App.Tests.PMS.Modules.ServiceType;

/// <summary>
/// Test HÀNH VI NHẮM ĐÍCH của đường ĐỌC trên CSDL SQLite thật: (1) SearchPaged kẹp cỡ trang 50 / 100 (R-02-09-22), thứ tự mặc định Mã tăng dần, cột sắp lạ bị bỏ, <c>SortType</c> không phân biệt hoa thường, chỉ khách sạn đang làm việc;
/// (2) Xuất Excel HAI chế độ qua <c>ExportService</c> THẬT của lõi — theo bộ lọc (đọc hết MỌI trang dù trần cỡ trang của dịch vụ là 100) và «Xuất đã chọn» (<c>SelectedIds</c> đọc bằng <c>GetByIdsAsync</c> có phạm vi: Id của khách sạn khác ⇒ 403, không sinh tệp, không nhật ký xuất).
/// </summary>
public sealed class ServiceTypeReadTests : IDisposable
{
    private readonly ServiceTypeRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private void SeedBothHotels()
    {
        _rig.AddServiceTypes(ServiceTypeRig.Hotel1, 120, "C");
        _rig.AddServiceTypes(ServiceTypeRig.Hotel2, 5, "K");
    }

    // ═══ SearchPaged ═════════════════════════════════════════════════════════════

    /// <summary>
    /// Cỡ trang: không gửi (0) ⇒ 50; vượt trần ⇒ 100; Total chỉ đếm khách sạn 1 (120, không cộng 5 dòng của khách sạn 2). Thứ tự mặc định Mã tăng dần; <c>SortBy = Name</c> + <c>SortType = "DESC"</c> (HOA) vẫn đảo thứ tự; cột sắp lạ rơi về mặc định, không lỗi.
    /// </summary>
    [Fact]
    public async Task SearchPaged_KepCoTrang50Va100_ThuTuMacDinhTheoMa_SortTypeKhongPhanBietHoaThuong_ChiKhachSanCuaMinh()
    {
        SeedBothHotels();
        using var request = _rig.As(ServiceTypeRig.Dept1);

        var byDefault = await request.Service.SearchPagedAsync(new ServiceTypeSearchPagedCommand { PageIndex = 1, PageSize = 0 });
        byDefault.Status.Should().BeTrue(byDefault.Message + " " + request.Errors);
        byDefault.Data.Should().HaveCount(50, "không gửi cỡ trang ⇒ mặc định 50 (R-02-09-22)");
        byDefault.Total.Should().Be(120, "chỉ khách sạn đang làm việc");
        byDefault.Data!.First().Code.Should().Be("C001", "mặc định Mã tăng dần");

        var clamped = await request.Service.SearchPagedAsync(new ServiceTypeSearchPagedCommand { PageIndex = 1, PageSize = 500 });
        clamped.Data.Should().HaveCount(100, "vượt trần ⇒ kẹp về 100");

        var secondPage = await request.Service.SearchPagedAsync(new ServiceTypeSearchPagedCommand { PageIndex = 2, PageSize = 100 });
        secondPage.Data!.Select(x => x.Code).Should().Equal(Enumerable.Range(101, 20).Select(i => "C" + i.ToString("D3")), "trang 2 nối liền trang 1, vẫn chỉ khách sạn 1");

        var desc = await request.Service.SearchPagedAsync(new ServiceTypeSearchPagedCommand { PageIndex = 1, PageSize = 10, SortBy = "Name", SortType = "DESC" });
        desc.Data!.First().Code.Should().Be("C120", "SortType «DESC» viết HOA vẫn là giảm dần");

        var asc = await request.Service.SearchPagedAsync(new ServiceTypeSearchPagedCommand { PageIndex = 1, PageSize = 10, SortBy = "Name", SortType = "ASC" });
        asc.Data!.First().Code.Should().Be("C001");

        var unknown = await request.Service.SearchPagedAsync(new ServiceTypeSearchPagedCommand { PageIndex = 1, PageSize = 10, SortBy = "HotelId; DROP TABLE ServiceType", SortType = "desc" });
        unknown.Status.Should().BeTrue("cột sắp lạ không báo lỗi");
        unknown.Data!.First().Code.Should().Be("C001", "cột lạ rơi về thứ tự mặc định (Mã tăng dần)");
    }

    // ═══ Xuất Excel — hai chế độ ═════════════════════════════════════════════════

    /// <summary>
    /// Chế độ BỘ LỌC: xuất đủ 120 dòng của khách sạn 1 (ba lượt đọc trang vì dịch vụ kẹp 100 dòng/trang) — không thiếu, không lẫn 5 dòng khách sạn 2; nhật ký xuất ghi đúng số. Chế độ <c>SelectedIds</c>: id của mình ⇒ đủ dòng đã chọn;
    /// có id của khách sạn KHÁC ⇒ thất bại, repository ghi <c>HotelAccessDeniedException</c> (⇒ 403 qua bộ lọc), KHÔNG thêm nhật ký xuất.
    /// </summary>
    [Fact]
    public async Task Export_HaiCheDo_BoLocDocHetMoiTrang_SelectedIdsChuaIdKhachSanKhac_403KhongSinhTep()
    {
        SeedBothHotels();
        var own = _rig.Rows("SELECT Id FROM ServiceType WHERE HotelId = 1 ORDER BY Id LIMIT 2").Select(int.Parse).ToList();
        var other = _rig.Rows("SELECT Id FROM ServiceType WHERE HotelId = 2 ORDER BY Id LIMIT 1").Select(int.Parse).Single();
        string[] ExportLogs() => _rig.Rows("SELECT Action FROM \"Log\" WHERE Action LIKE 'Kết xuất dữ liệu%' ORDER BY Id").ToArray();

        using (var byFilter = _rig.As(ServiceTypeRig.Dept1))
        {
            var response = await byFilter.Exporter.ExportAsync<ServiceTypeEntity, ServiceTypeDTO, ServiceTypeSearchPagedCommand>(
                new ExportRequest<ServiceTypeSearchPagedCommand> { Search = new ServiceTypeSearchPagedCommand() }, byFilter.Service, module: "ServiceType");
            response.Status.Should().BeTrue(response.Message + " " + byFilter.Errors);
            response.Data!.FileName.Should().StartWith("DanhSachLoaiDichVu_");
        }
        ExportLogs().Should().ContainSingle().Which.Should().Contain("120 bản ghi").And.Contain("toàn bộ kết quả lọc", "đọc đủ mọi trang của khách sạn 1, không lẫn khách sạn 2");

        using (var selected = _rig.As(ServiceTypeRig.Dept1))
        {
            var response = await selected.Exporter.ExportAsync<ServiceTypeEntity, ServiceTypeDTO, ServiceTypeSearchPagedCommand>(
                new ExportRequest<ServiceTypeSearchPagedCommand> { SelectedIds = own }, selected.Service, module: "ServiceType");
            response.Status.Should().BeTrue(response.Message);
            selected.HotelCtx.Violation.Should().BeNull();
        }
        ExportLogs().Last().Should().Contain("2 bản ghi").And.Contain("dòng đã chọn");

        using (var leaking = _rig.As(ServiceTypeRig.Dept1))
        {
            var response = await leaking.Exporter.ExportAsync<ServiceTypeEntity, ServiceTypeDTO, ServiceTypeSearchPagedCommand>(
                new ExportRequest<ServiceTypeSearchPagedCommand> { SelectedIds = [.. own, other] }, leaking.Service, module: "ServiceType");
            response.Status.Should().BeFalse("danh sách có Id của khách sạn khác ⇒ từ chối, không sinh tệp");
            leaking.HotelCtx.Violation.Should().BeOfType<HotelAccessDeniedException>("GetByIdsAsync có phạm vi ném ⇒ HotelScopeViolationFilter trả 403");
        }
        ExportLogs().Should().HaveCount(2, "lượt bị từ chối không ghi nhật ký xuất");
    }
}
