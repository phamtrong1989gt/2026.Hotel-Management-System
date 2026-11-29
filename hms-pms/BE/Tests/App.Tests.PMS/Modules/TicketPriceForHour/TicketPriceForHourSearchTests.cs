using App.Api.PMS.Persistence;
using App.Modules.PMS.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using HeaderEntity = App.Modules.PMS.Domain.TicketPriceForHour;
using Rig = App.Tests.PMS.Modules.TicketPriceForHour.TicketPriceForHourRig;

namespace App.Tests.PMS.Modules.TicketPriceForHour;

/// <summary>Danh sách, chip, tìm tên và ô chọn (R-04-02-2/3/24/25/29).</summary>
public sealed class TicketPriceForHourSearchTests : IDisposable
{
    private readonly Rig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    /// <summary>R-04-02-24: mặc định 50 dòng, tối đa 100, Id giảm dần; sắp theo cột cho phép; cột lạ rơi về mặc định; lọc loại phòng / nhóm / Hoạt động.</summary>
    [Fact]
    public async Task DanhSach_PhanTrang_SapXep_Loc()
    {
        for (var i = 1; i <= 105; i++)
            _rig.Execute($"INSERT INTO \"TicketPriceForHour\" (Id, HotelId, PartnerGroupId, RoomTypeId, Name, IsActive, CreatedDate, CreatedUser) VALUES ({i}, 1, {(i % 2 == 0 ? Rig.Ota : Rig.Walkin)}, {(i <= 3 ? Rig.Suite : Rig.Deluxe)}, 'T{i:000}', 0, '2026-01-01 00:00:00', 0)");

        var first = await _rig.Request().Service.SearchPagedAsync(new());
        (first.Data!.Count, first.Total).Should().Be((50, (long?)105));
        first.Data[0].Id.Should().Be(105);
        (first.Data[0].RoomTypeName, first.Data[0].PartnerGroupName, first.Data[0].ItemCount).Should().Be(("Deluxe", "Khach le", null));
        (await _rig.Request().Service.SearchPagedAsync(new() { PageSize = 500 })).Data.Should().HaveCount(100);
        (await _rig.Request().Service.SearchPagedAsync(new() { SortBy = "Name", SortType = "asc" })).Data![0].Name.Should().Be("T001");
        (await _rig.Request().Service.SearchPagedAsync(new() { SortBy = "HotelId", SortType = "asc" })).Data![0].Id.Should().Be(105);
        (await _rig.Request().Service.SearchPagedAsync(new() { RoomTypeId = Rig.Suite })).Data!.Select(x => x.Id).Should().Equal(3, 2, 1);
        (await _rig.Request().Service.SearchPagedAsync(new() { RoomTypeId = Rig.Suite, PartnerGroupId = Rig.Ota })).Data!.Select(x => x.Id).Should().Equal(2);
        _rig.Execute("UPDATE \"TicketPriceForHour\" SET IsActive = 1 WHERE Id = 7");
        (await _rig.Request().Service.SearchPagedAsync(new() { IsActive = true })).Data!.Select(x => x.Id).Should().Equal(7);

        var chips = (await _rig.Request().Service.Count(new() { IsActive = true })).Data!;
        chips.Single(x => x.Status is null).Count.Should().Be(105, "chip bỏ qua cột chip nhưng giữ bộ lọc khác");
    }

    /// <summary>R-04-02-25 (phần kiểm được): từ khoá cắt khoảng trắng; trống sau khi cắt = không lọc; <c>%</c>, <c>_</c>, <c>[</c> là ký tự thường; áp cả cho hàng chip.</summary>
    [Fact]
    public async Task TimTen_CatKhoangTrang_KyTuDacBietLaKyTuThuong()
    {
        await _rig.CreateHeaderAsync("Gia 50% cuoi tuan");
        await _rig.CreateHeaderAsync("Gia 500 ngay_le", Rig.Suite);

        (await Names("  50%  ")).Should().Equal("Gia 50% cuoi tuan");
        (await Names("y_l")).Should().Equal("Gia 500 ngay_le");
        (await Names("_")).Should().Equal("Gia 500 ngay_le");
        (await Names("[a]")).Should().BeEmpty();
        (await Names("   ")).Should().HaveCount(2);
        (await _rig.Request().Service.Count(new() { Name = "50%" })).Data!.Single(x => x.Status is null).Count.Should().Be(1);
    }

    /// <summary>R-04-02-25 trên SQL Server (dịch câu, không cần CSDL): so bằng bảng so sánh bỏ dấu, đổi «đ» thành «d» ở cả cột lẫn từ khoá.</summary>
    [Fact]
    public void TimTen_CauSqlServer_BoDauVaChuDGach()
    {
        var options = new DbContextOptionsBuilder<OperationalContext>().UseSqlServer("Server=offline.invalid,1433;Database=NoDb;User Id=x;Password=x;Connect Timeout=1;TrustServerCertificate=true").Options;
        using var db = new OperationalContext(options);
        var request = _rig.Request();
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var repository = new TicketPriceForHourRepository(db, cache, request.Hotel);

        var sql = db.Set<HeaderEntity>().IgnoreQueryFilters().Where(repository.NameContains("Đặc biệt")).ToQueryString();

        sql.Should().Contain("COLLATE Latin1_General_100_CI_AI").And.Contain("REPLACE(").And.Contain("N'đ', N'd'");
        sql.Should().Contain("Dặc biệt").And.NotContain("Đặc", "từ khoá cũng đổi Đ thành D trước khi gửi xuống CSDL");
    }

    /// <summary>R-04-02-2/3/29: ô chọn chỉ khách sạn đang mở, ô «đang Sử dụng» bỏ mục đã ngừng; nhóm đang Sử dụng chưa có tiêu đề bật mang nhãn «(chưa có giá giờ)».</summary>
    [Fact]
    public async Task OChon_TheoKhachSan_NhanChuaCoGiaGio()
    {
        var header = await _rig.CreateHeaderAsync("A", Rig.Suite);
        _rig.Execute($"UPDATE \"TicketPriceForHour\" SET IsActive = 1 WHERE Id = {header}");

        var filter = (await _rig.Request().Service.SearchPartnerGroups(new())).Data!;
        filter.Select(x => (x.Id, x.DisplayName)).Should().BeEquivalentTo([(Rig.Ota, "Kenh OTA (chưa có giá giờ)"), (Rig.Walkin, "Khach le"), (Rig.StoppedGroup, "Nhom cu")]);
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
