using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Khoá hàng TX-12 của buồng phòng (<see cref="IHousekeepingRowLock"/>) — dùng <c>RowLockExtensions.LockRowsAsync</c> của lõi trong giao dịch đang mở (bộ lọc khách sạn trung tâm áp lên trên nên hàng khách sạn khác không bao giờ bị khoá / lộ).
/// Đặt ở repository lô vì cùng DbContext Operational và KHÔNG được sửa <c>RoomRepository</c> của module Phòng. Chỉ chạy trên SQL Server thật; test dùng bản giả.
/// </summary>
public partial class BatchOperationRepository : IHousekeepingRowLock
{
    /// <inheritdoc />
    public async Task<bool> LockRoomAsync(int roomId, TimeSpan timeout, CancellationToken ct = default)
    {
        var result = await _context.LockRowsAsync<Room>(x => x.Id == roomId, RowLockMode.Exclusive, timeout, ct);   // hotel-scope-ok: LockRowsAsync chạy qua bộ lọc truy vấn khách sạn
        if (result.IsBusy)
            throw new HousekeepingLockTimeoutException(result.Error);
        return result.Row is not null;
    }
}
