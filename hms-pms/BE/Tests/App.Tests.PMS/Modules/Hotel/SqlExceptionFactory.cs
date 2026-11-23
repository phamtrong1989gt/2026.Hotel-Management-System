using System.Reflection;
using Microsoft.Data.SqlClient;

namespace App.Tests.PMS.Modules.Hotel;

/// <summary>
/// Dựng <see cref="SqlException"/> mang <see cref="SqlException.Number"/> tuỳ ý (2601 / 2627 = vi phạm chỉ mục duy nhất của SQL Server) bằng phản chiếu — <c>SqlException</c> không có hàm tạo công khai. SQLite báo vi phạm duy nhất bằng kiểu khác (<c>SqliteException</c>; từ 2026-11-22 <c>DbUpdateExceptionExtensions.IsUniqueViolation</c> của lõi nhận cả hai, nên ca SQLite THẬT cũng vào nhánh «duy nhất» — hàm này còn dùng để khoá hành vi với <c>SqlException</c> 2601 / 2627); muốn thử nhánh «chỉ mục duy nhất bắt race ⇒ <c>MSG_DUPLICATE</c>» đúng như SQL Server thật sẽ ném (hoặc khoá hành vi với <c>SqlException</c>) thì dùng hàm này.
/// Phụ thuộc cấu trúc nội bộ của <c>Microsoft.Data.SqlClient</c> — đổi gói mà hàm này vỡ thì test dùng nó đỏ rõ ràng (không xanh giả).
/// </summary>
public static class SqlExceptionFactory
{
    private const BindingFlags NonPublic = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;

    /// <summary>Hàm làm gì: tạo <see cref="SqlException"/> có <c>Number</c> = <paramref name="number"/>. Tham số: <paramref name="number"/> — mã lỗi SQL Server. Trả về: ngoại lệ thật kiểu <c>SqlException</c>.</summary>
    /// <param name="number">Mã lỗi SQL Server (vd 2601).</param>
    /// <returns>Ngoại lệ có <c>Number</c> đúng.</returns>
    public static SqlException Create(int number)
    {
        var errorCtor = typeof(SqlError).GetConstructors(NonPublic).OrderByDescending(c => c.GetParameters().Length).First();
        var error = errorCtor.Invoke(Arguments(errorCtor, number));

        var collection = Activator.CreateInstance(typeof(SqlErrorCollection), nonPublic: true)!;
        typeof(SqlErrorCollection).GetMethod("Add", NonPublic)!.Invoke(collection, [error]);

        var exceptionCtor = typeof(SqlException).GetConstructors(NonPublic).First(c => c.GetParameters().Any(p => p.ParameterType == typeof(SqlErrorCollection)));
        var args = exceptionCtor.GetParameters().Select(p =>
            p.ParameterType == typeof(string) ? "Cannot insert duplicate key row (thử)" :
            p.ParameterType == typeof(SqlErrorCollection) ? collection :
            p.ParameterType == typeof(Guid) ? Guid.NewGuid() :
            p.ParameterType.IsValueType ? Activator.CreateInstance(p.ParameterType) : null).ToArray();
        return (SqlException)exceptionCtor.Invoke(args);
    }

    private static object?[] Arguments(ConstructorInfo ctor, int number)
    {
        var first = true;
        return ctor.GetParameters().Select(p =>
        {
            if (p.ParameterType == typeof(int) && first) { first = false; return (object?)number; }
            if (p.ParameterType == typeof(string)) return "thử";
            return p.ParameterType.IsValueType ? Activator.CreateInstance(p.ParameterType) : null;
        }).ToArray();
    }
}
