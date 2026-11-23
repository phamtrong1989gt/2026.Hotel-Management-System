using System.Text.RegularExpressions;
using App.Modules.PMS.Persistence;

namespace App.Tests.PMS.Architecture;

/// <summary>
/// GATE: danh sách bảng DC-12 (<see cref="HotelReferenceTables.All"/>) PHẢI khớp DDL ở <c>_contracts/_architecture/sql-table/*.sql</c> — MỌI bảng có cột <c>HotelId int</c> (cả <c>int NOT NULL</c> lẫn <c>int NULL</c> của MOD-14), TRỪ chính <c>Hotel</c> (R-02-01-37).
/// Thêm bảng theo khách sạn mà quên thêm vào danh sách ⇒ Ngừng sử dụng khách sạn bỏ sót tham chiếu ⇒ đỏ ở đây. Danh sách tạm suy từ DDL vì QP-5 (nơi giữ danh sách logic) CHƯA có khoá ở <c>sql-table/_config.json</c> — khi dev chốt QP-5 thì đổi nguồn của gate.
/// </summary>
public sealed class HotelReferenceTablesTests
{
    private static readonly Regex HotelIdColumn = new(@"^\s*HotelId\s+int\b", RegexOptions.Multiline | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    /// <summary>Hàm làm gì: tên bảng (theo tên tệp) của mọi tệp DDL có cột <c>HotelId int</c>, trừ <c>Hotel</c>. Tham số: <paramref name="files"/> — (tên tệp, nội dung). Trả về: tên bảng sắp theo chữ cái. Tác dụng phụ: không.</summary>
    /// <param name="files">Cặp (đường dẫn hoặc tên tệp, nội dung DDL).</param>
    /// <returns>Tên các bảng tham chiếu khách sạn.</returns>
    internal static List<string> TablesWithHotelId(IEnumerable<(string File, string Sql)> files)
        => files.Where(f => HotelIdColumn.IsMatch(f.Sql))
            .Select(f => Path.GetFileNameWithoutExtension(f.File))
            .Where(name => !string.Equals(name, "Hotel", StringComparison.Ordinal))
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToList();

    [Fact]
    public void DanhSach_KhopDdl_MoiBangCoCotHotelId_TruHotel()
    {
        var dir = Path.Combine(RepoPaths.Contracts, "_architecture", "sql-table");
        Directory.Exists(dir).Should().BeTrue("không thấy thư mục DDL — gate sẽ xanh giả");
        var expected = TablesWithHotelId(Directory.EnumerateFiles(dir, "*.sql").Select(f => (f, File.ReadAllText(f))));

        expected.Count.Should().BeGreaterThan(30, "bộ quét phải thấy nhiều bảng — ít hơn nghĩa là bộ quét hỏng (xanh giả)");
        HotelReferenceTables.All.Should().OnlyHaveUniqueItems();
        HotelReferenceTables.All.OrderBy(n => n, StringComparer.Ordinal).Should().Equal(expected,
            "danh sách DC-12 ở HotelReferenceTables.cs phải = mọi bảng có cột HotelId ở sql-table/*.sql (trừ Hotel) — thêm / bớt bảng thì sửa MỘT chỗ ở HotelReferenceTables");
    }

    [Fact]
    public void BoQuet_BatDuocBangMoi_BoQuaHotelVaChuThich()
    {
        var found = TablesWithHotelId(
        [
            ("sql-table/Room.sql", "CREATE TABLE dbo.Room (\n    Id int,\n    HotelId int NOT NULL, -- khách sạn\n)"),
            ("sql-table/Notification.sql", "CREATE TABLE dbo.Notification (\n    Id int,\n    HotelId        int             NULL -- mẫu chung\n)"),
            ("sql-table/Hotel.sql", "CREATE TABLE dbo.Hotel (\n    Id int,\n    HotelId int NOT NULL\n)"),                  // Hotel luôn bị loại
            ("sql-table/Unit.sql", "CREATE TABLE dbo.Unit (\n    Id int,\n    -- HotelId int NOT NULL (không có)\n)"),          // chỉ nhắc trong chú thích
            ("sql-table/Floor.sql", "CREATE TABLE dbo.Floor (\n    Id int,\n    FloorHotelId int\n)"),                           // tên cột khác
        ]);

        found.Should().Equal("Notification", "Room");
    }
}
