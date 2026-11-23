using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Cài đặt <see cref="IHotelReferenceCounter"/> (DC-12, R-02-01-37): MỘT câu <c>SELECT 'Bảng' AS TableName, COUNT(*) AS Count FROM [dbo].[Bảng] WHERE HotelId = @p UNION ALL …</c> chạy trên <see cref="HotelLookupDbContext"/> RIÊNG (qua <c>IDbContextFactory</c>) —
/// KHÔNG qua <c>OperationalContext</c> của request, KHÔNG <c>IgnoreQueryFilters</c>; chỉ ĐỌC và chỉ trả số đếm theo bảng (không lộ dữ liệu).
/// <para><b>An toàn SQL:</b> Id khách sạn đi qua tham số (<c>FromSql</c> + <see cref="FormattableString"/>, một tham số dùng chung); tên bảng chỉ lấy từ danh sách hằng <see cref="HotelReferenceTables"/> và bị kiểm là định danh an toàn
/// (<c>^[A-Za-z][A-Za-z0-9_]*$</c>) trước khi ghép — không có đầu vào của người dùng trong phần chữ của câu lệnh.</para>
/// <para><b>Fail-closed:</b> mọi lỗi (mất kết nối, bảng chưa có trong CSDL) ⇒ ném <see cref="HotelReferenceCountException"/>, KHÔNG nuốt, KHÔNG bỏ qua bảng thiếu, KHÔNG trả kết quả một phần (huỷ <see cref="OperationCanceledException"/> đi thẳng, không bọc).</para>
/// </summary>
public sealed class HotelReferenceCounter : IHotelReferenceCounter
{
    private static readonly Regex SafeIdentifier = new("^[A-Za-z][A-Za-z0-9_]*$", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private readonly IDbContextFactory<HotelLookupDbContext> _factory;
    private readonly IReadOnlyList<string> _tables;

    /// <summary>
    /// Hàm làm gì: khởi tạo bộ đếm. Tham số: <paramref name="factory"/> — nhà máy context RIÊNG; <paramref name="tables"/> — danh sách bảng cần đếm (mặc định <see cref="HotelReferenceTables.All"/>; test truyền danh sách nhỏ).
    /// Trả về: không. Tác dụng phụ: không (ném <see cref="ArgumentException"/> nếu tên bảng không phải định danh an toàn).
    /// </summary>
    /// <param name="factory">Nhà máy <see cref="HotelLookupDbContext"/>.</param>
    /// <param name="tables">Danh sách bảng; <c>null</c> = <see cref="HotelReferenceTables.All"/>.</param>
    public HotelReferenceCounter(IDbContextFactory<HotelLookupDbContext> factory, IReadOnlyList<string>? tables = null)
    {
        _factory = factory;
        _tables = tables ?? HotelReferenceTables.All;
        foreach (var table in _tables)
            if (!SafeIdentifier.IsMatch(table))
                throw new ArgumentException($"Tên bảng '{table}' không phải định danh an toàn.", nameof(tables));
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Một lượt đọc; bảng có số đếm 0 bị loại; danh sách bảng rỗng ⇒ trả rỗng, không chạm CSDL. [Side-effect] Không ghi.</remarks>
    public async Task<IReadOnlyList<HotelReferenceCount>> CountAsync(int hotelId, CancellationToken cancellationToken = default)
    {
        if (_tables.Count == 0) return [];
        try
        {
            await using var db = await _factory.CreateDbContextAsync(cancellationToken);
            var rows = await db.Set<HotelReferenceCountRow>()
                .FromSql(BuildQuery(hotelId))
                .AsNoTracking()
                .ToListAsync(cancellationToken);
            return rows.Where(r => r.Count > 0)
                .OrderBy(r => r.TableName, StringComparer.Ordinal)
                .Select(r => new HotelReferenceCount(r.TableName, r.Count))
                .ToList();
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new HotelReferenceCountException(hotelId, ex);
        }
    }

    /// <summary>
    /// Hàm làm gì: dựng câu đếm dạng <see cref="FormattableString"/> — phần chữ chỉ gồm tên bảng đã kiểm + chỗ giữ tham số <c>{0}</c> (Id khách sạn, một tham số dùng chung cho mọi nhánh).
    /// Tham số: <paramref name="hotelId"/> — Id khách sạn. Trả về: câu lệnh + tham số. Tác dụng phụ: không.
    /// </summary>
    /// <param name="hotelId">Id khách sạn.</param>
    /// <returns>Câu đếm có tham số.</returns>
    private FormattableString BuildQuery(int hotelId)
    {
        var sql = new StringBuilder();
        foreach (var table in _tables)
        {
            if (sql.Length > 0) sql.Append(" UNION ALL ");
            sql.Append("SELECT '").Append(table).Append("' AS TableName, COUNT(*) AS [Count] FROM [dbo].[").Append(table).Append("] WHERE [HotelId] = {0}");
        }
        return FormattableStringFactory.Create(sql.ToString(), hotelId);
    }
}
