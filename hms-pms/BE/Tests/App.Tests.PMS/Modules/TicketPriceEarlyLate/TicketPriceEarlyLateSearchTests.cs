using App.Api.PMS.Persistence;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Rig = App.Tests.PMS.Modules.TicketPriceEarlyLate.TicketPriceEarlyLateRig;

namespace App.Tests.PMS.Modules.TicketPriceEarlyLate;

/// <summary>
/// Danh sách, hàng chip và ô chọn (R-04-03-25/26/30). Phần «không phân biệt hoa thường và dấu» của R-04-03-26 chạy bằng bảng so sánh của SQL Server nên ở đây chỉ khoá CÂU SQL dịch ra (không CSDL);
/// hành vi bỏ dấu thật CHƯA kiểm được bằng bài thử SQLite.
/// </summary>
public sealed class TicketPriceEarlyLateSearchTests : IDisposable
{
    private readonly Rig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    /// <summary>Mặc định Id giảm dần; lọc loại phòng / nhóm / Hoạt động; hàng chip đếm theo cờ, bỏ cột chip; tên tra cứu được gắn; cỡ trang bị cắt về 100.</summary>
    [Fact]
    public async Task DanhSach_LocSapDem_GanTen()
    {
        var a = await _rig.CreateHeaderAsync("A");
        var b = await _rig.CreateHeaderAsync("B", Rig.Suite);
        var c = await _rig.CreateHeaderAsync("C", Rig.Suite, Rig.Ota);
        _rig.Execute($"UPDATE \"TicketPriceEALCheckIn\" SET IsActive = 1 WHERE Id = {b}");

        var all = await _rig.Request().Service.SearchPagedAsync(new() { PageSize = 1000 });
        all.Data!.Select(x => x.Id).Should().Equal(c, b, a);
        (all.Data![0].RoomTypeName, all.Data![0].PartnerGroupName).Should().Be(("Suite", "Kenh OTA"));

        (await _rig.Request().Service.SearchPagedAsync(new() { RoomTypeId = Rig.Suite })).Data!.Select(x => x.Id).Should().Equal(c, b);
        (await _rig.Request().Service.SearchPagedAsync(new() { PartnerGroupId = Rig.Walkin })).Data!.Select(x => x.Id).Should().Equal(b, a);
        (await _rig.Request().Service.SearchPagedAsync(new() { IsActive = true })).Data!.Select(x => x.Id).Should().Equal(b);
        (await _rig.Request().Service.SearchPagedAsync(new() { SortBy = "Name", SortType = "asc" })).Data!.Select(x => x.Name).Should().Equal("A", "B", "C");

        var chips = (await _rig.Request().Service.Count(new() { RoomTypeId = Rig.Suite, IsActive = true })).Data!;
        chips.Single(x => x.Status is null).Count.Should().Be(2, "chip bỏ qua cột chip nhưng giữ bộ lọc khác");
    }

    /// <summary>R-04-03-26 (phần kiểm được): từ khoá cắt khoảng trắng; trống sau khi cắt = không lọc; <c>%</c>, <c>_</c>, <c>[</c> là ký tự thường; áp cả cho hàng chip.</summary>
    [Fact]
    public async Task TimTen_CatKhoangTrang_KyTuDacBietLaKyTuThuong()
    {
        await _rig.CreateHeaderAsync("Giam 50% cuoi tuan");
        await _rig.CreateHeaderAsync("Giam 500 ngay_le", Rig.Suite);

        (await Names("  50%  ")).Should().Equal("Giam 50% cuoi tuan");
        (await Names("y_l")).Should().Equal("Giam 500 ngay_le");
        (await Names("_")).Should().Equal("Giam 500 ngay_le");
        (await Names("[a]")).Should().BeEmpty();
        (await Names("   ")).Should().HaveCount(2);
        (await _rig.Request().Service.Count(new() { Name = "50%" })).Data!.Single(x => x.Status is null).Count.Should().Be(1);
    }

    /// <summary>R-04-03-26 trên SQL Server (dịch câu, không cần CSDL): so bằng bảng so sánh không phân biệt hoa thường và dấu, đổi «đ» thành «d» ở cả cột lẫn từ khoá.</summary>
    [Fact]
    public void TimTen_CauSqlServer_BoDauVaChuDGach()
    {
        var options = new DbContextOptionsBuilder<OperationalContext>().UseSqlServer("Server=offline.invalid,1433;Database=NoDb;User Id=x;Password=x;Connect Timeout=1;TrustServerCertificate=true").Options;
        using var db = new OperationalContext(options);
        var request = _rig.Request();
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var repository = new TicketPriceEALCheckInRepository(db, cache, request.Hotel);

        var sql = db.Set<TicketPriceEALCheckIn>().IgnoreQueryFilters().Where(repository.NameContains("Đặc biệt")).ToQueryString();

        sql.Should().Contain("COLLATE Latin1_General_100_CI_AI").And.Contain("REPLACE(").And.Contain("N'đ', N'd'");
        sql.Should().Contain("Dặc biệt").And.NotContain("Đặc", "từ khoá cũng đổi Đ thành D trước khi gửi xuống CSDL");
    }

    /// <summary>R-04-03-2/3/30: ô chọn chỉ khách sạn đang mở, ô «đang Sử dụng» bỏ nhóm đã ngừng; nhóm đang Sử dụng chưa có tiêu đề bật (mọi loại phòng) mang nhãn «(chưa có phụ phí)».</summary>
    [Fact]
    public async Task OChon_TheoKhachSan_NhanChuaCoPhuPhi()
    {
        var header = await _rig.CreateHeaderAsync("A", Rig.Suite);
        _rig.Execute($"UPDATE \"TicketPriceEALCheckIn\" SET IsActive = 1 WHERE Id = {header}");

        var filter = (await _rig.Request().Service.SearchPartnerGroups(new())).Data!;
        filter.Select(x => (x.Id, x.DisplayName)).Should().BeEquivalentTo([(Rig.Ota, "Kenh OTA (chưa có phụ phí)"), (Rig.Walkin, "Khach le"), (Rig.StoppedGroup, "Nhom cu")]);
        (await _rig.Request().Service.SearchActivePartnerGroups(new())).Data!.Select(x => x.Id).Should().BeEquivalentTo([Rig.Ota, Rig.Walkin]);
        (await _rig.Request().Service.SearchPartnerGroups(new() { Key = "ota" })).Data!.Select(x => x.Id).Should().Equal(Rig.Ota);

        _rig.Execute($"UPDATE \"RoomType\" SET Status = 0 WHERE Id = {Rig.Suite}");
        (await _rig.Request().Service.SearchRoomTypes(new())).Data!.Select(x => x.DisplayName).Should().Equal("DLX - Deluxe", "SUT - Suite");
        (await _rig.Request().Service.SearchActiveRoomTypes(new())).Data!.Select(x => x.Id).Should().Equal(Rig.Deluxe);
        (await _rig.Request(Rig.Dept2).Service.SearchRoomTypes(new())).Data!.Select(x => x.Id).Should().Equal(Rig.OtherHotelRoomType);
    }

    /// <summary>Tên các tiêu đề khớp từ khoá.</summary>
    private async Task<List<string>> Names(string keyword) => (await _rig.Request().Service.SearchPagedAsync(new() { Name = keyword })).Data!.Select(x => x.Name).ToList();
}
