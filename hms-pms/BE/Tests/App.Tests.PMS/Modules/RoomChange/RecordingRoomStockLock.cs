using App.Modules.PMS.Application;
using App.Modules.PMS.Persistence;

namespace App.Tests.PMS.Modules.RoomChange;

/// <summary>
/// Khoá tồn phòng GIẢ của test (<see cref="IRoomStockLock"/>; SQLite không có khoá hàng / khoá ứng dụng): ghi lại MỌI lời gọi (tập phòng + có đang trong giao dịch hay không) vào nhật ký DÙNG CHUNG với cổng giả
/// để test chứng minh THỨ TỰ «khoá TRƯỚC cổng» (đề bài «tồn phòng» 2026-12-26), và giả lập chờ khoá quá hạn (<see cref="ReservationLockTimeoutException"/>) hoặc giao dịch bị CSDL huỷ.
/// </summary>
public sealed class RecordingRoomStockLock : IRoomStockLock
{
    private readonly List<string> _journal;
    private readonly Func<bool> _inTransaction;

    /// <summary>Hàm làm gì: dựng khoá giả. Tham số: nhật ký chung (khoá + cổng), hàm cho biết đang trong giao dịch hay không.</summary>
    /// <param name="journal">Nhật ký chung.</param>
    /// <param name="inTransaction">true khi DbContext của request đang có giao dịch mở.</param>
    public RecordingRoomStockLock(List<string> journal, Func<bool> inTransaction)
    {
        _journal = journal;
        _inTransaction = inTransaction;
    }

    /// <summary>Các lời gọi đã nhận: tập phòng (đã sắp tăng dần).</summary>
    public List<int[]> Calls { get; } = [];

    /// <summary>true ⇒ MỌI lần lấy khoá đều quá hạn chờ (như Đóng ngày đang giữ).</summary>
    public bool Timeout { get; set; }

    /// <summary>Phòng mà lần lấy khoá có chứa nó sẽ quá hạn chờ (các phòng khác vẫn lấy được) — dựng ca «một dòng lô bận, dòng khác chạy tiếp».</summary>
    public int? TimeoutOnRoom { get; set; }

    /// <summary>true ⇒ lần lấy khoá kế tiếp báo giao dịch đã bị CSDL huỷ (bế tắc 1205), rồi tự tắt.</summary>
    public bool AbortNext { get; set; }

    /// <summary>Ngày hệ thống ĐỌC DƯỚI khoá mà <see cref="LockAsync"/> trả về (mặc định null = chưa có dòng ngày hệ thống ⇒ nơi gọi KHÔNG kiểm lệch ngày) — gán khác ngày Khoá phòng đã đọc để dựng ca «Đóng ngày xong trong lúc chờ khoá».</summary>
    public DateTime? DateUnderLock { get; set; }

    /// <summary>Việc chạy MỘT lần ngay sau khi ghi nhật ký, TRƯỚC khi trả khoá — để «người khác» chen vào (như khoá thật nối tiếp hai lệnh).</summary>
    public Func<IReadOnlyCollection<int>, Task>? OnLock { get; set; }

    /// <inheritdoc />
    public async Task<DateTime?> LockAsync(IReadOnlyCollection<int> roomIds, CancellationToken ct = default)
    {
        var ids = roomIds.Distinct().Order().ToArray();
        Calls.Add(ids);
        _journal.Add($"lock:{string.Join(',', ids)}:tx={_inTransaction()}");
        if (Timeout || (TimeoutOnRoom is { } room && ids.Contains(room)))
            throw new ReservationLockTimeoutException();
        if (AbortNext)
        {
            AbortNext = false;
            throw new ReservationTransactionAbortedException();
        }

        if (OnLock is { } hook)
        {
            OnLock = null;
            await hook(ids);
        }

        return DateUnderLock;
    }
}
