using Microsoft.EntityFrameworkCore;

namespace App.Tests.PMS.Modules.Zone;

/// <summary>
/// Đọc mốc khoá lạc quan của MỘT bản ghi danh mục (<c>UpdatedDate ?? CreatedDate</c> — <c>CatalogEditStamp.Of</c>) thẳng từ CSDL thử, BỎ bộ lọc phạm vi khách sạn và không theo dõi —
/// đóng vai giao diện «gửi lại mốc vừa nạp» cho các test Sửa có sẵn (A-140 C2). Test lệch mốc gán <c>ExpectedUpdatedDate</c> tường minh nên không đi qua đây.
/// </summary>
public static class EditStampReader
{
    /// <summary>Hàm làm gì: mốc hiện tại của bản ghi <paramref name="id"/> thuộc bảng <typeparamref name="TEntity"/>. Trả về: mốc, hoặc null khi không có bản ghi. Tác dụng phụ: một câu SELECT.</summary>
    /// <typeparam name="TEntity">Thực thể danh mục (có <c>Id</c>, <c>CreatedDate</c>, <c>UpdatedDate</c>).</typeparam>
    /// <param name="db">Context của request.</param>
    /// <param name="id">Id bản ghi.</param>
    /// <returns>Mốc hoặc null.</returns>
    public static DateTime? Of<TEntity>(DbContext db, int id) where TEntity : class
        => db.Set<TEntity>().IgnoreQueryFilters().AsNoTracking()
            .Where(x => EF.Property<int>(x, "Id") == id)
            .Select(x => (DateTime?)(EF.Property<DateTime?>(x, "UpdatedDate") ?? EF.Property<DateTime>(x, "CreatedDate")))
            .FirstOrDefault();
}
