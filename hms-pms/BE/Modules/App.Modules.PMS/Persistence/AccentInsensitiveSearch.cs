using System.Linq.Expressions;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Query;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Điều kiện «cột chữ chứa từ khoá» KHÔNG phân biệt hoa thường và KHÔNG phân biệt dấu tiếng Việt, dịch được sang SQL Server (R-04-02-25, R-04-03-26). Dùng chung cho các repository bảng giá của module PMS.
/// <para>Lõi chưa có hàm tìm bỏ dấu phía CSDL (đã dò <c>PTCore.Common</c> / <c>PTCore.Persistence</c>) nên đặt ở module.</para>
/// </summary>
public static class AccentInsensitiveSearch
{
    /// <summary>Bảng so sánh không phân biệt hoa thường và dấu của SQL Server.</summary>
    public const string Collation = "Latin1_General_100_CI_AI";

    /// <summary>
    /// Hàm làm gì: dựng điều kiện «<paramref name="column"/> chứa <paramref name="keyword"/>». Cả cột lẫn từ khoá đổi <c>đ / Đ</c> thành <c>d / D</c> (bảng so sánh bỏ dấu không coi «đ» là «d» có dấu), rồi so bằng <see cref="Collation"/>.
    /// <c>Contains</c> dịch thành tìm chuỗi con có thoát ký tự đại diện nên <c>% _ [</c> là ký tự thường. Chỉ chạy trên SQL Server (SQLite của bài thử phải khai bảng so sánh cùng tên và so theo byte).
    /// Tham số: <paramref name="column"/> — biểu thức chọn cột chữ; <paramref name="keyword"/> — từ khoá đã cắt khoảng trắng, khác rỗng. Trả về: biểu thức lọc. Tác dụng phụ: không (chưa truy vấn).
    /// </summary>
    /// <typeparam name="TEntity">Kiểu thực thể được lọc.</typeparam>
    /// <param name="column">Cột chữ cần tìm.</param>
    /// <param name="keyword">Từ khoá đã cắt khoảng trắng đầu / cuối.</param>
    /// <returns>Điều kiện lọc.</returns>
    public static Expression<Func<TEntity, bool>> Contains<TEntity>(Expression<Func<TEntity, string>> column, string keyword)
    {
        ArgumentNullException.ThrowIfNull(column);
        ArgumentNullException.ThrowIfNull(keyword);
        var folded = keyword.Normalize(NormalizationForm.FormC).Replace('đ', 'd').Replace('Đ', 'D');
        Expression<Func<string, bool>> match = value => EF.Functions.Collate(value.Replace("đ", "d").Replace("Đ", "D"), Collation).Contains(folded);
        var body = ReplacingExpressionVisitor.Replace(match.Parameters[0], column.Body, match.Body);
        return Expression.Lambda<Func<TEntity, bool>>(body, column.Parameters);
    }
}
