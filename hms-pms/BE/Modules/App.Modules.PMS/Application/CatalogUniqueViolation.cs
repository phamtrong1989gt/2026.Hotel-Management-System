using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Dịch VI PHẠM CHỈ MỤC DUY NHẤT <c>(HotelId, Code)</c> / <c>(HotelId, Name)</c> của danh mục theo khách sạn (hai request cùng thêm / sửa trùng, cả hai qua bước kiểm trước — khe hở tranh chấp) thành phong bì «… đã tồn tại»
/// KÈM khoá trường (<c>"Code"</c> / <c>"Name"</c>) như bước kiểm trước của <c>DuplicateValidator</c>, để giao diện đặt lỗi dưới ĐÚNG ô (review toàn bộ danh mục 2026-12-03, A-145; GuestClass · MeasureUnit · BookingStatus · PaymentMethod).
/// Trường đọc từ TÊN chỉ mục (SQL Server 2601 / 2627: <c>unique index 'UX_&lt;Bảng&gt;_HotelId_Name'</c>) hoặc danh sách cột (SQLite: <c>UNIQUE constraint failed: Bảng.HotelId, Bảng.Name</c>) — KHÔNG đọc phần
/// «duplicate key value» (giá trị người dùng gõ có thể chứa chữ <c>_Name</c>). Không nhận ra ⇒ câu chung của module, không khoá trường (như trước). Hàm thuần, không đụng CSDL.
/// </summary>
public static class CatalogUniqueViolation
{
    /// <summary>Tên chỉ mục / ràng buộc trong câu lỗi SQL Server (2601 «with unique index '…'», 2627 «… constraint '…'»).</summary>
    private static readonly Regex SqlServerIndex = new(@"(?:unique index|constraint)\s+'(?<name>[^']+)'", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    /// <summary>Danh sách cột trong câu lỗi SQLite (CSDL của bài thử).</summary>
    private static readonly Regex SqliteColumns = new(@"UNIQUE constraint failed:\s*(?<cols>[^\r\n']+)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    /// <summary>
    /// Hàm làm gì: tìm trường bị trùng trong chuỗi ngoại lệ. Tham số: <paramref name="exception"/> — ngoại lệ lưu của EF (đã biết là vi phạm duy nhất).
    /// Trả về: <c>"Code"</c>, <c>"Name"</c> hoặc <c>null</c> khi không nhận ra. Tác dụng phụ: không.
    /// </summary>
    /// <param name="exception">Ngoại lệ lưu.</param>
    /// <returns>Tên thuộc tính trùng, hoặc null.</returns>
    public static string? FieldOf(DbUpdateException exception)
    {
        for (Exception? e = exception; e is not null; e = e.InnerException)
        {
            var index = SqlServerIndex.Match(e.Message);
            if (index.Success)
            {
                var name = index.Groups["name"].Value;
                if (name.EndsWith("_Code", StringComparison.OrdinalIgnoreCase)) return "Code";
                if (name.EndsWith("_Name", StringComparison.OrdinalIgnoreCase)) return "Name";
            }
            var columns = SqliteColumns.Match(e.Message);
            if (columns.Success)
            {
                var cols = columns.Groups["cols"].Value.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
                if (cols.Any(c => c.EndsWith(".Code", StringComparison.OrdinalIgnoreCase))) return "Code";
                if (cols.Any(c => c.EndsWith(".Name", StringComparison.OrdinalIgnoreCase))) return "Name";
            }
        }
        return null;
    }

    /// <summary>
    /// Hàm làm gì: dựng phong bì từ chối cho vi phạm duy nhất — trường nhận ra ⇒ câu y như bước kiểm trước (<c>"{nhãn} '{giá trị}' đã tồn tại"</c>) + khoá trường; không nhận ra ⇒ <paramref name="fallback"/> không khoá trường.
    /// Tác dụng phụ: không.
    /// </summary>
    /// <typeparam name="T">Kiểu dữ liệu của phong bì.</typeparam>
    /// <param name="exception">Ngoại lệ lưu (vi phạm duy nhất).</param>
    /// <param name="fallback">Câu chung của module («Mã hoặc Tên … đã tồn tại»).</param>
    /// <param name="codeLabel">Nhãn của Mã (vd «Mã hạng khách»).</param>
    /// <param name="code">Mã của lệnh (đã cắt khoảng trắng).</param>
    /// <param name="nameLabel">Nhãn của Tên (vd «Tên hạng khách»).</param>
    /// <param name="name">Tên của lệnh (đã cắt khoảng trắng).</param>
    /// <returns>Phong bì lỗi.</returns>
    public static APIResponse<T> Reply<T>(DbUpdateException exception, string fallback, string codeLabel, string? code, string nameLabel, string? name)
        => FieldOf(exception) switch
        {
            "Code" => APIResponseWith<T>.WithMessage(false, $"{codeLabel} '{code?.Trim()}' đã tồn tại", "Code"),
            "Name" => APIResponseWith<T>.WithMessage(false, $"{nameLabel} '{name?.Trim()}' đã tồn tại", "Name"),
            _ => APIResponseWith<T>.WithMessage(false, fallback),
        };
}
