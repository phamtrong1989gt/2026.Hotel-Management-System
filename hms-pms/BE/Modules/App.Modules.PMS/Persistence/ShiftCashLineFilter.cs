using System.Linq.Expressions;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Lời đọc một trang «Chi tiết tiền mặt trong ca» đã chuẩn hoá (GET GetCashLines; decisions #52): chữ đã cắt khoảng trắng (trống = null = không lọc), <see cref="SortBy"/> là một trong
/// <see cref="SortTime"/> · <see cref="SortWho"/> · <see cref="SortAmount"/>, trang từ 1 và cỡ trang đã kẹp.
/// </summary>
/// <param name="Who">Thu / hoàn: mã đơn, tên người đặt, số phòng; nộp két / chi: người nhận.</param>
/// <param name="Content">Thu / hoàn: phương thức / nội dung; nộp két / chi: lý do.</param>
/// <param name="Ref">Mã tham chiếu thanh toán (chỉ thu / hoàn).</param>
/// <param name="Amount">Số tiền dương cần bằng đúng.</param>
/// <param name="SortBy">Cột sắp.</param>
/// <param name="Ascending">true = tăng dần.</param>
/// <param name="PageIndex">Trang (từ 1).</param>
/// <param name="PageSize">Cỡ trang.</param>
public sealed record ShiftCashLineFilter(string? Who, string? Content, string? Ref, decimal? Amount, string SortBy, bool Ascending, int PageIndex, int PageSize)
{
    /// <summary>Sắp theo giờ ghi (mặc định).</summary>
    public const string SortTime = "time";

    /// <summary>Sắp theo mã đơn (thu / hoàn) hoặc người nhận (nộp két / chi).</summary>
    public const string SortWho = "who";

    /// <summary>Sắp theo số tiền.</summary>
    public const string SortAmount = "amount";

    /// <summary>Có ít nhất một ô lọc đang có giá trị.</summary>
    public bool IsFiltered => Who is not null || Content is not null || Ref is not null || Amount is not null;

    /// <summary>Số dòng bỏ qua trước trang cần đọc.</summary>
    public int Skip => (int)Math.Min((long)(PageIndex - 1) * PageSize, int.MaxValue);

    /// <summary>
    /// Hàm làm gì: sắp theo <paramref name="key"/> rồi theo mã dòng, cùng một chiều <see cref="Ascending"/> — hai dòng cùng giá trị không đổi chỗ giữa các trang. Tác dụng phụ: không (chưa truy vấn).
    /// </summary>
    /// <typeparam name="TRow">Kiểu dòng.</typeparam>
    /// <typeparam name="TKey">Kiểu cột sắp.</typeparam>
    /// <param name="rows">Truy vấn cần sắp.</param>
    /// <param name="key">Cột sắp.</param>
    /// <param name="id">Mã dòng.</param>
    /// <returns>Truy vấn đã sắp.</returns>
    public IOrderedQueryable<TRow> Sort<TRow, TKey>(IQueryable<TRow> rows, Expression<Func<TRow, TKey>> key, Expression<Func<TRow, int>> id)
        => Ascending ? rows.OrderBy(key).ThenBy(id) : rows.OrderByDescending(key).ThenByDescending(id);
}
