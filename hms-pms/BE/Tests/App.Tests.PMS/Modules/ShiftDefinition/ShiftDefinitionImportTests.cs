using App.Modules.PMS.Application.Import;
using Microsoft.Extensions.Logging.Abstractions;
using OfficeOpenXml;
using PTCore.Modules.Platform.Application.Excel;

namespace App.Tests.PMS.Modules.ShiftDefinition;

/// <summary>
/// NHẬP EXCEL danh mục ca (prep-prompt mục 5; R85): mỗi dòng đi qua CÙNG kiểm đầu vào của lệnh Thêm (R-10-09-4…9) với <c>RequestId</c> sinh MỚI mỗi dòng; <c>HotelId</c> = khách sạn của vai trò (tệp không có cột khách sạn);
/// lượt Kiểm tra (<c>dryRun</c>) KHÔNG ghi và báo trùng Tên trong khách sạn của vai trò (kể cả ca Ngừng dùng) lẫn giữa các dòng trong tệp; ô giờ nhận «H:mm», «HH:mm:ss», số thập phân của Excel.
/// </summary>
public sealed class ShiftDefinitionImportTests : IDisposable
{
    private readonly ShiftDefinitionRig _rig = new();

    /// <summary>Hàm làm gì: dọn giàn test. Trả về: không.</summary>
    public void Dispose() => _rig.Dispose();

    private static MemoryStream File(ShiftDefinitionImportService import, params object?[][] rows)
    {
        var spec = import.GetImportSpec();
        var excel = new ExcelImportService(NullLogger<ExcelImportService>.Instance);
        using var package = new ExcelPackage(new MemoryStream(excel.BuildTemplate(spec)));
        var sheet = package.Workbook.Worksheets[0];
        var row = spec.Notes.Count + 1 + 3;   // tiêu đề + dòng chú thích + dòng ví dụ (cùng cách RoomServiceRig.ImportFile)
        foreach (var cells in rows)
        {
            for (var c = 0; c < cells.Length; c++) sheet.Cells[row, c + 1].Value = cells[c];
            row++;
        }

        return new MemoryStream(package.GetAsByteArray());
    }

    [Fact]
    public async Task Nhap_GhiHotelIdCuaVaiTro_MoiDongQuaCungKiemDauVao_RequestIdMoiMoiDong_ThuTuTrongLaMaxCongMot()
    {
        _rig.SeedDefinition(1, "Co san", order: 4);
        var request = _rig.Request(ShiftDefinitionRig.Dept1);
        var file = File(request.Import,
            ["Ca sang", "06:00", "14:00", 1],
            ["  Ca dem  ", "22:00", "06:00", null],
            ["Ca chieu", "14:00", "22:00", 5]);

        var result = await request.Import.ImportAsync(file, dryRun: false);

        result.Status.Should().BeTrue(result.Message + request.Errors);
        (result.Data!.Success, result.Data.Failed).Should().Be((3, 0), string.Join(" | ", result.Data.Rows.Select(r => r.Message)));
        _rig.Base.Rows("SELECT Name, StartTime, EndTime, IsActive, \"Order\", HotelId FROM \"ShiftDefinition\" WHERE Name <> 'Co san' ORDER BY Id")
            .Should().Equal(["Ca sang|06:00:00|14:00:00|1|1|1", "Ca dem|22:00:00|06:00:00|1|5|1", "Ca chieu|14:00:00|22:00:00|1|5|1"],
                "HotelId = khách sạn của vai trò; Thứ tự bỏ trống = lớn nhất + 1 (R-10-09-9)");
        _rig.Base.Count("SELECT COUNT(DISTINCT RequestId) FROM \"CommandRequest\"").Should().Be(3, "mỗi dòng một RequestId mới");
        _rig.Base.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'Thêm ca %'").Should().Be(3, "mỗi dòng một dòng nhật ký như lệnh Thêm");
    }

    [Fact]
    public async Task Nhap_DongSai_BaoLoiTheoDong_DongKhacVanGhi_KhongLuuRequestIdCuaDongLoi()
    {
        _rig.SeedDefinition(1, "Ca Cu", active: false);
        var request = _rig.Request(ShiftDefinitionRig.Dept1);
        var file = File(request.Import,
            ["Ca tot", "06:00", "14:00", 1],
            ["Gio sai", "25:00", "14:00", 1],
            ["Gio bang", "06:00", "06:00", 1],
            ["ca cu", "07:00", "15:00", 1],
            ["Thu tu sai", "06:00", "14:00", 10000]);

        var result = await request.Import.ImportAsync(file, dryRun: false);

        (result.Data!.Success, result.Data.Failed).Should().Be((1, 4));
        var messages = result.Data.Rows.ToDictionary(r => r.Values.Values.First(), r => r.Message);
        messages["Gio sai"].Should().Contain("Giờ phải từ 00:00 đến 23:59.");
        messages["Gio bang"].Should().Contain("Giờ kết thúc phải khác giờ bắt đầu.");
        messages["ca cu"].Should().Contain("Đã có ca tên ca cu ở khách sạn này.", "trùng ca Ngừng dùng, không phân biệt hoa thường");
        messages["Thu tu sai"].Should().Contain("Thứ tự phải là số nguyên từ 0 đến 9999.");
        _rig.Base.Rows("SELECT Name FROM \"ShiftDefinition\" ORDER BY Id").Should().Equal(["Ca Cu", "Ca tot"]);
        _rig.RequestCount().Should().Be(1, "chỉ dòng thành công lưu CommandRequest");
    }

    [Fact]
    public async Task Nhap_KiemTra_DryRun_KhongGhi_BaoTrungTrongKhachSanCuaVaiTro_VaGiuaCacDongTrongTep_KhachSanKhacKhongBaoTrung()
    {
        _rig.SeedDefinition(1, "Ca Co San", active: false);
        _rig.SeedDefinition(2, "Ca Cua B");
        var request = _rig.Request(ShiftDefinitionRig.Dept1);
        var file = File(request.Import,
            ["ca co san", "06:00", "14:00", 1],
            ["Ca Cua B", "06:00", "14:00", 2],
            ["Ca Moi", "06:00", "14:00", 3],
            ["CA MOI", "07:00", "15:00", 4]);

        var result = await request.Import.ImportAsync(file, dryRun: true);

        var rows = result.Data!.Rows;
        rows[0].Ok.Should().BeFalse("trùng ca Ngừng dùng của khách sạn của vai trò (kể cả khác hoa thường)");
        rows[0].Message.Should().Contain("đã tồn tại");
        rows[1].Ok.Should().BeTrue("tên trùng với ca của khách sạn KHÁC không phải trùng");
        rows[2].Ok.Should().BeTrue();
        rows[3].Ok.Should().BeFalse("trùng dòng phía trên trong tệp");
        rows[3].Message.Should().Contain("trùng một dòng phía trên");
        _rig.DefinitionCount().Should().Be(2, "dryRun KHÔNG ghi");
        _rig.RequestCount().Should().Be(0);
    }

    [Theory]
    [InlineData("6:00", "06:00:00")]
    [InlineData("06:30:00", "06:30:00")]
    [InlineData("0.25", "06:00:00")]
    [InlineData("0,5", "12:00:00")]
    public async Task Nhap_OGio_NhanNhieuDangVaChuanHoaVeHHmm(string cell, string stored)
    {
        var request = _rig.Request(ShiftDefinitionRig.Dept1);
        var file = File(request.Import, ["Ca", cell, "23:00", 1]);

        var result = await request.Import.ImportAsync(file, dryRun: false);

        (result.Data!.Success, result.Data.Failed).Should().Be((1, 0), string.Join(" | ", result.Data.Rows.Select(r => r.Message)));
        _rig.Base.Rows("SELECT StartTime FROM \"ShiftDefinition\"").Should().Equal([stored]);
    }

    [Fact]
    public async Task Nhap_TepKhongDungMauHoacTrong_BaoLoiCapTep_KhongGhi()
    {
        var request = _rig.Request(ShiftDefinitionRig.Dept1);
        var empty = await request.Import.ImportAsync(File(request.Import), dryRun: false);

        (empty.Status == false || empty.Data!.Total == 0).Should().BeTrue("tệp không có dòng dữ liệu ⇒ không ghi gì");
        _rig.DefinitionCount().Should().Be(0);
    }

    [Fact]
    public void MauNhap_CoBonCot_TenGioBatDauGioKetThucThuTu()
    {
        var spec = _rig.Request(ShiftDefinitionRig.Dept1).Import.GetImportSpec();

        spec.Columns.Select(c => c.Header).Should().Equal(["Tên ca", "Giờ bắt đầu", "Giờ kết thúc", "Thứ tự"]);
        spec.Columns.Where(c => c.Required).Select(c => c.Header).Should().Equal(["Tên ca", "Giờ bắt đầu", "Giờ kết thúc"]);
    }
}
