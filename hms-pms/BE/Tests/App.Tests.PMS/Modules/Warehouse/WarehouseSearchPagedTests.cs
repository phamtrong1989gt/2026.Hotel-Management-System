using App.Modules.PMS.Application.Command;

namespace App.Tests.PMS.Modules.Warehouse;

/// <summary>
/// (f) DANH SÁCH (R-02-16-19; model.yaml listStandard.pageSize { default 50, max 100 } + search.sortableFields): <c>SearchPagedAsync</c> kẹp cỡ trang bằng <c>ListStandard.ClampPageSize</c> của lõi (không gửi / ≤ 0 ⇒ 50; vượt ⇒ 100), sắp mặc định Mã tăng dần
/// (entity <c>Warehouse</c> chưa có <c>[SearchDefaultSort]</c> nên dịch vụ tự đặt), <c>SortType</c> không phân biệt hoa thường, cột sắp ngoài danh sách cho phép rơi về mặc định, lọc Mã / Tên / Trạng thái (so khớp «chứa» ở SQLite phân biệt hoa thường — SQL Server theo collation); hàng chip <c>Count</c> bỏ qua cột chip và dùng CHUNG bộ lọc.
/// <c>ResponseService</c> THẬT nên <c>Total</c> / phân trang là của lõi.
/// </summary>
public sealed class WarehouseSearchPagedTests : IDisposable
{
    private readonly WarehouseServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    /// <summary>Nạp HÀNG LOẠT kho của khách sạn 1 bằng SQL thô trong MỘT giao dịch: Mã <c>{prefix}001…</c>, Tên <c>Ten {prefix}001…</c>, đang Sử dụng.</summary>
    private void SeedMany(int hotelId, int count, string prefix)
    {
        using var transaction = _rig.Connection.BeginTransaction();
        for (var i = 1; i <= count; i++)
        {
            var code = prefix + i.ToString("D3", System.Globalization.CultureInfo.InvariantCulture);
            using var command = _rig.Connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = $"INSERT INTO \"Warehouse\" (HotelId, Code, Name, IsActive, CreatedDate, CreatedUser) VALUES ({hotelId}, '{code}', 'Ten {code}', 1, '2026-01-01 00:00:00', 0)";
            command.ExecuteNonQuery();
        }
        transaction.Commit();
    }

    /// <summary>Cỡ trang: không gửi (0) ⇒ 50; 500 ⇒ cắt về 100; 20 ⇒ 20; trang 2 của cỡ 50 trả 50 dòng kế; tổng dòng đúng; chỉ kho của khách sạn 1 (khách sạn 2 không lọt).</summary>
    [Fact]
    public async Task CoTrang_KepMacDinh50_ToiDa100_ChiKhoCuaKhachSanMinh()
    {
        SeedMany(1, 120, "K");
        SeedMany(2, 30, "X");

        var byDefault = await _rig.Request(WarehouseServiceRig.Dept1).Service.SearchPagedAsync(new WarehouseSearchPagedCommand { PageIndex = 1, PageSize = 0 });
        byDefault.Data!.Should().HaveCount(50, "không gửi cỡ trang ⇒ 50 (R-02-16-19)");
        byDefault.Total.Should().Be(120, "chỉ 120 kho của khách sạn 1");

        var clamped = await _rig.Request(WarehouseServiceRig.Dept1).Service.SearchPagedAsync(new WarehouseSearchPagedCommand { PageIndex = 1, PageSize = 500 });
        clamped.Data!.Should().HaveCount(100, "vượt trần ⇒ cắt về 100");

        var small = await _rig.Request(WarehouseServiceRig.Dept1).Service.SearchPagedAsync(new WarehouseSearchPagedCommand { PageIndex = 1, PageSize = 20 });
        small.Data!.Should().HaveCount(20);

        var second = await _rig.Request(WarehouseServiceRig.Dept1).Service.SearchPagedAsync(new WarehouseSearchPagedCommand { PageIndex = 2, PageSize = 0 });
        second.Data!.Select(x => x.Code).Should().StartWith(["K051"]).And.HaveCount(50, "trang 2 của cỡ 50 bắt đầu từ dòng thứ 51 theo Mã tăng dần");
    }

    /// <summary>Sắp xếp: mặc định Mã TĂNG dần; <c>SortType</c> không phân biệt hoa thường ("DESC" ⇒ giảm dần theo cột gửi); cột ngoài danh sách cho phép (Password) rơi về Mã tăng dần; sắp theo Tên giảm dần.</summary>
    [Fact]
    public async Task SapXep_MacDinhMaTangDan_SortTypeKhongPhanBietHoaThuong_CotLaRoiVeMacDinh()
    {
        foreach (var code in new[] { "KHO-C", "KHO-A", "KHO-B" })
            await _rig.CreateWarehouseAsync(WarehouseServiceRig.Dept1, code, "Ten " + (char)('Z' - (code[^1] - 'A')));   // Tên ngược thứ tự Mã: A → Z, B → Y, C → X

        var byDefault = await _rig.Request(WarehouseServiceRig.Dept1).Service.SearchPagedAsync(new());
        byDefault.Data!.Select(x => x.Code).Should().Equal("KHO-A", "KHO-B", "KHO-C");

        var codeDesc = await _rig.Request(WarehouseServiceRig.Dept1).Service.SearchPagedAsync(new WarehouseSearchPagedCommand { SortBy = "Code", SortType = "DESC" });
        codeDesc.Data!.Select(x => x.Code).Should().Equal("KHO-C", "KHO-B", "KHO-A");

        var nameAsc = await _rig.Request(WarehouseServiceRig.Dept1).Service.SearchPagedAsync(new WarehouseSearchPagedCommand { SortBy = "Name", SortType = "ASC" });
        nameAsc.Data!.Select(x => x.Code).Should().Equal(["KHO-C", "KHO-B", "KHO-A"], "Tên đảo thứ tự Mã ⇒ sắp theo Tên tăng dần cho thứ tự ngược lại");

        var unknown = await _rig.Request(WarehouseServiceRig.Dept1).Service.SearchPagedAsync(new WarehouseSearchPagedCommand { SortBy = "Password", SortType = "desc" });
        unknown.Data!.Select(x => x.Code).Should().Equal("KHO-A", "KHO-B", "KHO-C");
    }

    /// <summary>Lọc Mã / Tên (chứa, không phân biệt hoa thường) và Trạng thái; hàng chip <c>Count</c> bỏ qua cột chip: «Tất cả» = Sử dụng + Không sử dụng, theo cùng bộ lọc Mã / Tên với SearchPaged ("số chip = số dòng lưới").</summary>
    [Fact]
    public async Task Loc_MaTenTrangThai_VaHangChipCount_BoQuaCotChipDungChungBoLoc()
    {
        // Lọc «chứa» của SQLite (EF dịch Contains → instr) PHÂN BIỆT hoa thường; không phân biệt là việc của collation SQL Server (Vietnamese_100_CI_AS, R-02-16-4) — nên test dùng chuỗi cùng hoa thường với dữ liệu.
        var bar = await _rig.CreateWarehouseAsync(WarehouseServiceRig.Dept1, "BAR-01", "Kho quay bar");
        await _rig.CreateWarehouseAsync(WarehouseServiceRig.Dept1, "BAR-02", "Kho bar tang 2");
        await _rig.CreateWarehouseAsync(WarehouseServiceRig.Dept1, "TANG-01", "Kho tang 1");
        await _rig.Request(WarehouseServiceRig.Dept1).Service.Edit(WarehouseServiceRig.EditOf(bar, "BAR-01", "Kho quay bar", isActive: false));

        var byCode = await _rig.Request(WarehouseServiceRig.Dept1).Service.SearchPagedAsync(new WarehouseSearchPagedCommand { Code = "BAR" });
        byCode.Data!.Select(x => x.Code).Should().Equal("BAR-01", "BAR-02");

        var byName = await _rig.Request(WarehouseServiceRig.Dept1).Service.SearchPagedAsync(new WarehouseSearchPagedCommand { Name = "tang" });
        byName.Data!.Select(x => x.Code).Should().BeEquivalentTo(["BAR-02", "TANG-01"]);

        var inactive = await _rig.Request(WarehouseServiceRig.Dept1).Service.SearchPagedAsync(new WarehouseSearchPagedCommand { IsActive = false });
        inactive.Data!.Select(x => x.Code).Should().Equal("BAR-01");

        // Chip: bộ lọc Mã = "BAR", cột chip IsActive = true bị bỏ qua ⇒ vẫn đếm đủ hai nhóm.
        var chips = await _rig.Request(WarehouseServiceRig.Dept1).Service.Count(new WarehouseCountCommand { Code = "BAR", IsActive = true });
        chips.Data!.Single(c => c.Status is null).Count.Should().Be(2, "«Tất cả» = tổng hai nhóm theo bộ lọc Mã");
        var allChips = await _rig.Request(WarehouseServiceRig.Dept1).Service.Count(new());
        allChips.Data!.Single(c => c.Status is null).Count.Should().Be(3);
        allChips.Data.Where(c => c.Status is not null).Sum(c => c.Count).Should().Be(3, "Sử dụng + Không sử dụng = Tất cả");
    }
}
