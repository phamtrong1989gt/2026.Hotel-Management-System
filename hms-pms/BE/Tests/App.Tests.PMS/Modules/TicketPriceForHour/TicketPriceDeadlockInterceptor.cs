using App.Tests.PMS.Modules.Complaint;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace App.Tests.PMS.Modules.TicketPriceForHour;

/// <summary>
/// Giả SQL Server chọn lượt lưu làm NẠN NHÂN DEADLOCK 1205 (A-142): lần lưu đầu tiên thoả <see cref="When"/> ném <see cref="DbUpdateException"/> bọc <see cref="FakeDeadlockException"/> — như EF Core bọc lỗi thật.
/// Dùng chung cho giá theo giờ và phụ phí đến sớm / về muộn.
/// </summary>
public sealed class TicketPriceDeadlockInterceptor : SaveChangesInterceptor
{
    /// <summary>Điều kiện trên bộ theo dõi thay đổi để ném (vd có dòng Added / Modified / Deleted của bảng cần thử).</summary>
    public required Func<ChangeTracker, bool> When { get; init; }

    /// <summary>Đã ném chưa.</summary>
    public bool Fired { get; private set; }

    /// <inheritdoc />
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        if (!Fired && When(eventData.Context!.ChangeTracker))
        {
            Fired = true;
            throw new DbUpdateException("deadlock victim (giả)", new FakeDeadlockException());
        }
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }
}
