using App.Api.PMS.Persistence;
using App.Modules.PMS.Application;
using Microsoft.EntityFrameworkCore;
using PTCore.Persistence.Base;
using CustomerEntity = App.Modules.PMS.Domain.Customer;

namespace App.Tests.PMS.Modules.Customer;

/// <summary>
/// #110 A7 (B-7 — dev chốt 2026-12-05): tìm nhanh khách (<see cref="CustomerQueries.QuickSearch"/> — dùng chung VW-09 SearchGuestCustomers / SearchCustomers của Reservation, danh sách khách)
/// so HỌ TÊN không phân biệt dấu bằng bộ lọc SẴN CÓ của lõi <see cref="AccentInsensitiveFilter"/> (như ô tìm đối tác). CSDL dev dùng collation <c>SQL_Latin1_General_CP1_CI_AS</c> (phân biệt
/// dấu) ⇒ trước khi sửa «Nguyen» không ra «Nguyễn». Kiểm SQL THẬT của SQL Server, KHÔNG cần CSDL (provider <c>UseSqlServer</c> chuỗi kết nối giả + <c>ToQueryString</c> — khuôn
/// <c>TicketPriceForHourSearchTests.TimTen_CauSqlServer_BoDauVaChuDGach</c>); việc bảng so sánh <c>Latin1_General_100_CI_AI</c> coi «Nguyen» = «Nguyễn» do lõi kiểm trên SQL Server thật
/// (<c>AccentInsensitiveFilterSqlServerTests</c>, LocalDB). SQLite không kiểm được bỏ dấu (instr bỏ qua COLLATE) ⇒ ca thứ hai chỉ canh vế không phân biệt hoa thường còn giữ.
/// </summary>
public sealed class CustomerQuickSearchAccentTests
{
    private static OperationalContext SqlServerOffline() => new(new DbContextOptionsBuilder<OperationalContext>()
        .UseSqlServer("Server=offline.invalid,1433;Database=NoDb;User Id=x;Password=x;Connect Timeout=1;TrustServerCertificate=true").Options);

    [Fact]
    public void TimNhanh_KhongDau_Nguyen_HoTenSoBangBangSoSanhBoDau_TrenSqlServer()
    {
        using var db = SqlServerOffline();

        var sql = db.Set<CustomerEntity>().IgnoreQueryFilters().Where(CustomerQueries.QuickSearch("Nguyen", true)).ToQueryString();

        sql.Should().MatchRegex(@"\[FullName\] COLLATE " + AccentInsensitiveFilter.Collation, "họ tên so bằng bảng so sánh KHÔNG phân biệt hoa thường và dấu ⇒ «Nguyen» khớp «Nguyễn» (B-7)");
        sql.Should().Contain("N'%Nguyen%'", "từ khoá gửi nguyên văn (giữ hoa thường, đã cắt khoảng trắng) — cột mới là chỗ bỏ dấu");
        sql.Should().Contain("LOWER(", "vế cũ không phân biệt hoa thường còn giữ (CSDL thử SQLite)");
    }

    [Fact]
    public void TimNhanh_TuKhoaTrong_KhongThemDieuKienBoDau()
    {
        using var db = SqlServerOffline();

        var sql = db.Set<CustomerEntity>().IgnoreQueryFilters().Where(CustomerQueries.QuickSearch("ab", true)).ToQueryString();
        sql.Should().Contain("COLLATE " + AccentInsensitiveFilter.Collation);

        FluentActions.Invoking(() => CustomerQueries.QuickSearch("   ", true)).Should().NotThrow("từ khoá toàn khoảng trắng ⇒ bộ lọc lõi trả null, không ghép");
    }
}
