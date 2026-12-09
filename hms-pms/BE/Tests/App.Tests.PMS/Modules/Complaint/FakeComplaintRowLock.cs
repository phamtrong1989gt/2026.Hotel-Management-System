using CategoryRow = App.Modules.PMS.Domain.ComplaintCategory;
using App.Modules.PMS.Persistence;

namespace App.Tests.PMS.Modules.Complaint;

/// <summary>
/// Khoá hàng <c>Complaint</c> GIẢ cho SQLite (khoá thật chỉ chạy SQL Server): ghi thứ tự vào nhật ký chung với khoá giả của Folio (<c>complaint:{id}:tx=…</c>) để test chứng minh khoá Complaint là khoá CUỐI và nằm TRONG giao dịch;
/// <see cref="BeforeLock"/> chạy NGAY TRƯỚC khi khoá (giả lập phiên khác đổi khiếu nại sau khi Folio đã ghi); <see cref="Timeout"/> = true ⇒ ném như quá hạn khoá.
/// Khoá loại (A-145): ghi <c>category:{id}:tx=…</c>, <see cref="BeforeCategoryLock"/> chạy ngay trước (giả lập phiên khác xoá / ngừng loại SAU lần kiểm đầu), rồi đọc lại loại qua <c>readCategory</c> (bộ lọc khách sạn của DbContext giàn).
/// </summary>
public sealed class FakeComplaintRowLock : IComplaintRowLock
{
    private readonly List<string> _journal;
    private readonly Func<bool> _inTransaction;
    private readonly Func<int, CancellationToken, Task<CategoryRow?>>? _readCategory;

    /// <summary>Hàm làm gì: dựng khoá giả. Tham số: <paramref name="journal"/> — nhật ký thứ tự khoá chung; <paramref name="inTransaction"/> — đang trong giao dịch. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="journal">Nhật ký thứ tự khoá.</param>
    /// <param name="inTransaction">Đang trong giao dịch.</param>
    /// <param name="readCategory">Đọc loại khiếu nại theo mã (cùng DbContext / bộ lọc khách sạn) — dùng cho khoá loại giả.</param>
    public FakeComplaintRowLock(List<string> journal, Func<bool> inTransaction, Func<int, CancellationToken, Task<CategoryRow?>>? readCategory = null)
    {
        _journal = journal;
        _inTransaction = inTransaction;
        _readCategory = readCategory;
    }

    /// <summary>Việc chạy ngay trước khi khoá (một lần).</summary>
    public Func<Task>? BeforeLock { get; set; }

    /// <summary>Việc chạy ngay trước khi khoá loại khiếu nại (một lần) — giả lập phiên khác xoá / ngừng loại hoặc bế tắc 1205.</summary>
    public Func<Task>? BeforeCategoryLock { get; set; }

    /// <summary>Giả lập quá hạn khoá.</summary>
    public bool Timeout { get; set; }

    /// <inheritdoc />
    public async Task<bool> LockComplaintAsync(int complaintId, TimeSpan timeout, CancellationToken ct = default)
    {
        if (BeforeLock is { } hook)
        {
            BeforeLock = null;
            await hook();
        }
        _journal.Add($"complaint:{complaintId}:tx={_inTransaction()}");
        if (Timeout)
            throw new ComplaintLockTimeoutException();
        return true;
    }

    /// <inheritdoc />
    public async Task<CategoryRow?> LockCategoryAsync(int categoryId, TimeSpan timeout, CancellationToken ct = default)
    {
        if (BeforeCategoryLock is { } hook)
        {
            BeforeCategoryLock = null;
            await hook();
        }
        _journal.Add($"category:{categoryId}:tx={_inTransaction()}");
        if (Timeout)
            throw new ComplaintLockTimeoutException();
        return _readCategory is null ? null : await _readCategory(categoryId, ct);
    }
}
