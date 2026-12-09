using App.Modules.PMS.Persistence;

namespace App.Tests.PMS.Modules.Reservation;

/// <summary>«Nhận» lô GIẢ (SQLite không có khoá hàng): đếm lời gọi, lô bận (lần chạy khác đang giữ ⇒ false), móc gọi theo số thứ tự lời nhận (giả lập đổi ngày giữa chừng).</summary>
public sealed class FakeReservationBatchClaim : IReservationBatchClaim
{
    /// <summary>Lô đang bị lần chạy khác giữ.</summary>
    public HashSet<int> BusyBatches { get; } = [];

    /// <summary>Số lời nhận.</summary>
    public int Claims { get; private set; }

    /// <summary>Móc gọi TRƯỚC khi trả kết quả: (lô, số thứ tự lời nhận từ 1).</summary>
    public Action<int, int>? OnClaim { get; set; }

    /// <inheritdoc />
    public Task<bool> TryClaimBatchAsync(int batchId, CancellationToken ct = default)
    {
        Claims++;
        OnClaim?.Invoke(batchId, Claims);
        return Task.FromResult(!BusyBatches.Contains(batchId));
    }
}
