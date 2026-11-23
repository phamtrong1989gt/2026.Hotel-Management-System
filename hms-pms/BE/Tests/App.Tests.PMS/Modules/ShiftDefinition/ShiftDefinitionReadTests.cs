using System.Text.Json;
using System.Text.RegularExpressions;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using PTCore.Application;

namespace App.Tests.PMS.Modules.ShiftDefinition;

/// <summary>
/// HÀNH VI đọc danh mục ca (R-10-09-12 / 21): thứ tự mặc định <c>Order</c>, <c>StartTime</c>, <c>Id</c> tăng dần; phân trang ở máy chủ (50 / tối đa 100); lọc Tên + Trạng thái; hàng chip đếm ĐỦ ba nhóm bỏ cột chip; <c>IsOvernight</c> / <c>UsedCount</c> TÍNH RA;
/// cột sắp lạ về mặc định; <c>GetById</c> nạp bản ghi mới nhất (mốc <c>UpdatedDate</c>); «Xuất đã chọn» điền cột tính ra qua <see cref="IExportRowsEnricher{TDTO}"/> (lessons #11).
/// </summary>
public sealed class ShiftDefinitionReadTests : IDisposable
{
    private readonly ShiftDefinitionRig _rig = new();

    /// <summary>Hàm làm gì: dọn giàn test. Trả về: không.</summary>
    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task DanhSach_MacDinhSapOrderRoiGioBatDauRoiMa_BaCotTinhRa_ChiKhachSanCuaVaiTro()
    {
        var late = _rig.SeedDefinition(1, "Dem", "22:00", "06:00", order: 3);
        var sameOrderLater = _rig.SeedDefinition(1, "Chieu", "14:00", "22:00", order: 2);
        var sameOrderEarlier = _rig.SeedDefinition(1, "Sang", "06:00", "14:00", order: 2);
        var sameAll = _rig.SeedDefinition(1, "Sang 2", "06:00", "14:00", order: 2);
        _rig.SeedDefinition(1, "Dau", "23:00", "23:30", order: 0, active: false);
        _rig.SeedDefinition(2, "Khach san khac", order: 0);
        _rig.SeedShift(1, late);
        _rig.SeedShift(1, late);

        var response = await _rig.Request(ShiftDefinitionRig.Dept1).Service.SearchPagedAsync(new());

        response.Status.Should().BeTrue(response.Message);
        response.Data!.Select(x => x.Name).Should().Equal(["Dau", "Sang", "Sang 2", "Chieu", "Dem"], "Order tăng dần, rồi StartTime, rồi Id (R-10-09-21)");
        (response.Data.Select(x => x.Id).ToList()).Should().ContainInOrder(sameOrderEarlier, sameAll, sameOrderLater, late);
        var night = response.Data.Single(x => x.Name == "Dem");
        (night.StartTime, night.EndTime, night.IsOvernight, night.UsedCount).Should().Be(("22:00", "06:00", true, 2), "ba cột tính ra: giờ HH:mm, qua nửa đêm, số ca làm việc đã chọn");
        response.Data.Single(x => x.Name == "Sang").IsOvernight.Should().BeFalse();
        response.Data.Single(x => x.Name == "Dau").IsActive.Should().BeFalse("danh sách có cả ca Ngừng dùng");
        response.Total.Should().Be(5, "đếm tổng ở máy chủ");
    }

    [Fact]
    public async Task DanhSach_PhanTrangOMayChu_MacDinh50_Tran100_CotSapLaVeMacDinh()
    {
        for (var i = 1; i <= 120; i++) _rig.SeedDefinition(1, $"Ca {i:000}", order: i);

        var firstPage = await _rig.Request(ShiftDefinitionRig.Dept1).Service.SearchPagedAsync(new() { PageIndex = 1 });
        var big = await _rig.Request(ShiftDefinitionRig.Dept1).Service.SearchPagedAsync(new() { PageIndex = 1, PageSize = 5000 });
        var secondPage = await _rig.Request(ShiftDefinitionRig.Dept1).Service.SearchPagedAsync(new() { PageIndex = 3, PageSize = 50 });
        var weirdSort = await _rig.Request(ShiftDefinitionRig.Dept1).Service.SearchPagedAsync(new() { PageIndex = 1, SortBy = "Password; DROP", SortType = "desc" });
        var computedSort = await _rig.Request(ShiftDefinitionRig.Dept1).Service.SearchPagedAsync(new() { PageIndex = 1, SortBy = "UsedCount", SortType = "desc" });

        (firstPage.Data!.Count, firstPage.Total).Should().Be((50, 120), "mặc định 50 dòng");
        big.Data!.Count.Should().Be(100, "tối đa 100 dòng mỗi trang");
        secondPage.Data!.Count.Should().Be(20);
        weirdSort.Data!.First().Name.Should().Be("Ca 001", "cột sắp lạ bị bỏ ⇒ thứ tự mặc định (ListStandard)");
        computedSort.Data!.First().Name.Should().Be("Ca 001", "cột TÍNH RA không sắp được ở máy chủ ⇒ về mặc định");
    }

    [Fact]
    public async Task DanhSach_SapTheoCotChoPhep_TheoChieu()
    {
        _rig.SeedDefinition(1, "B", order: 1);
        _rig.SeedDefinition(1, "C", order: 2);
        _rig.SeedDefinition(1, "A", order: 3);

        var byName = await _rig.Request(ShiftDefinitionRig.Dept1).Service.SearchPagedAsync(new() { PageIndex = 1, SortBy = "Name", SortType = "asc" });
        var byNameDesc = await _rig.Request(ShiftDefinitionRig.Dept1).Service.SearchPagedAsync(new() { PageIndex = 1, SortBy = "Name", SortType = "desc" });

        byName.Data!.Select(x => x.Name).Should().Equal(["A", "B", "C"]);
        byNameDesc.Data!.Select(x => x.Name).Should().Equal(["C", "B", "A"]);
    }

    [Fact]
    public async Task DanhSach_LocTenChua_VaTrangThai_HangChipDemDuBaNhomBoCotChip()
    {
        _rig.SeedDefinition(1, "Ca Sang", order: 1);
        _rig.SeedDefinition(1, "Ca Chieu", order: 2, active: false);
        _rig.SeedDefinition(1, "Ca Dem", order: 3);
        _rig.SeedDefinition(1, "Tang Ca", order: 4, active: false);
        _rig.SeedDefinition(2, "Ca Khac", order: 5);

        var active = await _rig.Request(ShiftDefinitionRig.Dept1).Service.SearchPagedAsync(new() { IsActive = true });
        var inactive = await _rig.Request(ShiftDefinitionRig.Dept1).Service.SearchPagedAsync(new() { IsActive = false });
        var byName = await _rig.Request(ShiftDefinitionRig.Dept1).Service.SearchPagedAsync(new() { Name = "Chieu" });

        active.Data!.Select(x => x.Name).Should().Equal(["Ca Sang", "Ca Dem"]);
        inactive.Data!.Select(x => x.Name).Should().Equal(["Ca Chieu", "Tang Ca"]);
        byName.Data!.Select(x => x.Name).Should().Equal(["Ca Chieu"], "lọc CHỨA chuỗi (không phân biệt hoa thường do collation SQL Server của CSDL thật — SQLite thử phân biệt)");

        // hàng chip: đếm của khách sạn, BỎ lọc IsActive để mỗi chip đếm nhóm của nó (kể cả khi chip đang chọn)
        var chips = await _rig.Request(ShiftDefinitionRig.Dept1).Service.Count(new() { IsActive = true });
        chips.Data!.Single(c => c.Status is null).Count.Should().Be(4, "Tất cả = tổng hai nhóm của khách sạn (không tính khách sạn khác)");
        chips.Data.Single(c => c.Status == EFlagStatus.On).Count.Should().Be(2);
        chips.Data.Single(c => c.Status == EFlagStatus.Off).Count.Should().Be(2);

        var filtered = await _rig.Request(ShiftDefinitionRig.Dept1).Service.Count(new() { Name = "Ca " });
        filtered.Data!.Single(c => c.Status is null).Count.Should().Be(3, "chip theo bộ lọc Tên đang bật ('Tang Ca' không chứa 'Ca ')");
    }

    [Fact]
    public async Task GetById_NapBanGhiMoiNhat_MocUpdatedDate_UsedCount_KhongConThiKhongTonTai()
    {
        var id = _rig.SeedDefinition(1, "Ca Sang", updatedDate: "2026-03-04 05:06:07.1234567");
        _rig.SeedShift(1, id);

        var got = await _rig.Request(ShiftDefinitionRig.Dept1).Service.GetById(id);

        got.Status.Should().BeTrue(got.Message);
        (got.Data!.Name, got.Data.UsedCount).Should().Be(("Ca Sang", 1));
        got.Data.UpdatedDate.Should().Be(new DateTime(2026, 3, 4, 5, 6, 7).AddTicks(1234567), "mốc ExpectedUpdatedDate giữ ĐỦ 100 ns");
        var missing = await _rig.Request(ShiftDefinitionRig.Dept1).Service.GetById(999);
        (missing.Status, missing.Message).Should().Be((false, "Dữ liệu không tồn tại"));
    }

    [Fact]
    public async Task XuatDaChon_DichVuLaIExportRowsEnricher_DienUsedCountVaIsOvernight()
    {
        var id = _rig.SeedDefinition(1, "Dem", "22:00", "06:00");
        _rig.SeedShift(1, id);
        _rig.SeedShift(1, id);
        var request = _rig.Request(ShiftDefinitionRig.Dept1);

        request.Service.Should().BeAssignableTo<IExportRowsEnricher<ShiftDefinitionDTO>>("export.json có cột tính ra ⇒ dịch vụ PHẢI bổ sung cột cho «Xuất đã chọn» (lessons #11)");
        var rows = new List<ShiftDefinitionDTO> { new() { Id = id, Name = "Dem", StartTime = "22:00", EndTime = "06:00" } };
        await ((IExportRowsEnricher<ShiftDefinitionDTO>)request.Service).EnrichExportRowsAsync(rows);

        rows.Single().UsedCount.Should().Be(2);
    }

    /// <summary>
    /// <c>export.json</c> đọc bằng JSON THẬT (không dò chuỗi): khoá cấp sheet / cột CHỈ trong tập lõi 6.0.0 đọc được; mọi <c>PropertyName</c> là thuộc tính CÓ THẬT của <see cref="ShiftDefinitionDTO"/> (bắt cột thừa / sai chính tả); <c>Format</c> đúng cú pháp VÀ hợp kiểu
    /// (<c>#bool(Có,Không)</c> chỉ cho cột bool, `dd/MM/yyyy[ HH:mm]` chỉ cho cột ngày giờ; cột chữ / số KHÔNG Format); không cột trùng; và ĐÚNG danh sách + thứ tự cột của `model.yaml` → `export.columns` (spec ↔ cấu hình xuất).
    /// </summary>
    [Fact]
    public async Task ExportJson_MoiCotLaThuocTinhDtoCoThat_FormatDungCuPhapVaHopKieu_KhopModelYaml()
    {
        var path = Path.Combine(RepoPaths.Api, "Export", "ShiftDefinition", "export.json");
        File.Exists(path).Should().BeTrue("cấu hình xuất ở App.Api.PMS/Export/ShiftDefinition (chép ra thư mục chạy bằng dòng chung của csproj host)");
        using var doc = JsonDocument.Parse(await File.ReadAllTextAsync(path));
        var root = doc.RootElement;

        root.EnumerateObject().Select(p => p.Name).Should().BeSubsetOf(["SheetName", "FileName", "Columns"], "chỉ khoá lõi 6.0.0 đọc được (R47.H)");
        root.GetProperty("SheetName").GetString().Should().NotBeNullOrWhiteSpace();
        root.GetProperty("FileName").GetString().Should().NotBeNullOrWhiteSpace();

        var dto = typeof(ShiftDefinitionDTO).GetProperties().ToDictionary(p => p.Name, p => p.PropertyType);
        var columns = root.GetProperty("Columns").EnumerateArray().ToList();
        columns.Should().NotBeEmpty();
        var names = new List<string>();
        foreach (var column in columns)
        {
            column.EnumerateObject().Select(p => p.Name).Should().BeSubsetOf(["PropertyName", "Header", "Format"], "khoá cột lạ bị lõi bỏ qua im lặng");
            var name = column.GetProperty("PropertyName").GetString()!;
            column.GetProperty("Header").GetString().Should().NotBeNullOrWhiteSpace($"cột {name} thiếu tiêu đề");
            dto.Should().ContainKey(name, $"cột xuất «{name}» không phải thuộc tính của ShiftDefinitionDTO (thừa / sai chính tả)");
            names.Add(name);

            var type = Nullable.GetUnderlyingType(dto[name]) ?? dto[name];
            var format = column.TryGetProperty("Format", out var f) ? f.GetString() : null;
            if (type == typeof(bool))
                format.Should().MatchRegex(@"^#bool\([^,()]+,[^,()]+\)$",$"cột bool «{name}» phải có Format #bool(đúng,sai)");
            else if (type == typeof(DateTime))
                format.Should().MatchRegex(@"^dd/MM/yyyy( HH:mm)?$", $"cột ngày giờ «{name}»");
            else
                format.Should().BeNull($"cột «{name}» ({type.Name}) không được có Format (#bool chỉ cho bool; enum / chữ / số để trống)");
        }

        names.Should().OnlyHaveUniqueItems();
        var yaml = await File.ReadAllTextAsync(Path.Combine(RepoPaths.Contracts, "modules", "ShiftDefinition", "model.yaml"));
        var specColumns = Regex.Matches(yaml[yaml.IndexOf("export:", StringComparison.Ordinal)..], @"property:\s*(\w+)").Select(m => m.Groups[1].Value).ToList();
        names.Should().Equal(specColumns, "export.json phải khớp model.yaml → export.columns (cùng cột, cùng thứ tự)");
    }
}
