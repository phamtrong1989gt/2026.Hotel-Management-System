using App.Modules.PMS.Persistence;
using App.Tests.PMS.Modules.Shift;

namespace App.Tests.PMS.Modules.ShiftCashMovement;

/// <summary>Khoá TX-14 giả có MÓC chạy ngay TRƯỚC khoá độc quyền hàng ca — giả «Đóng ca / người khác đổi ca trong lúc lệnh chờ khoá» (R-10-08-20) để thử nhánh ERR-STATE.</summary>
public sealed class HookedShiftRowLock : IShiftRowLock
{
    private readonly FakeShiftRowLock _inner;
    private readonly Func<Task> _beforeShiftLock;

    /// <summary>Bọc <paramref name="inner"/>; <paramref name="beforeShiftLock"/> chạy trong giao dịch đang mở, trước khi khoá hàng ca.</summary>
    /// <param name="inner">Khoá giả ghi thứ tự.</param>
    /// <param name="beforeShiftLock">Việc chạy trước khoá hàng ca.</param>
    public HookedShiftRowLock(FakeShiftRowLock inner, Func<Task> beforeShiftLock)
    {
        _inner = inner;
        _beforeShiftLock = beforeShiftLock;
    }

    /// <inheritdoc />
    public Task<bool> LockSystemTimeSharedAsync(TimeSpan timeout, CancellationToken ct = default) => _inner.LockSystemTimeSharedAsync(timeout, ct);

    /// <inheritdoc />
    public async Task<bool> LockShiftAsync(int shiftId, TimeSpan timeout, CancellationToken ct = default)
    {
        await _beforeShiftLock();
        return await _inner.LockShiftAsync(shiftId, timeout, ct);
    }

    /// <inheritdoc />
    public Task LockHotelShiftsAsync(TimeSpan timeout, CancellationToken ct = default) => _inner.LockHotelShiftsAsync(timeout, ct);
}
