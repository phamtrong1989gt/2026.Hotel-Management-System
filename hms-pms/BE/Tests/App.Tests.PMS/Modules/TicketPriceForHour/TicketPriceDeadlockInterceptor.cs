using App.Tests.PMS.Modules.Complaint;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace App.Tests.PMS.Modules.TicketPriceForHour;

/// <summary>
/// Giả SQL Server chọn lượt lưu làm NẠN NHÂN DEADLOCK 1205 (A-142): <see cref="Times"/> lần lưu đầu tiên thoả <see cref="When"/> ném <see cref="DbUpdateException"/> bọc <see cref="FakeDeadlockException"/> — như EF Core bọc lỗi thật.
/// Dùng chung cho giá theo giờ và phụ phí đến sớm / về muộn.
/// </summary>
public sealed class TicketPriceDeadlockInterceptor : SaveChangesInterceptor
{
    /// <summary>Điều kiện trên bộ theo dõi thay đổi để ném (vd có dòng Added / Modified / Deleted của bảng cần thử).</summary>
    public required Func<ChangeTracker, bool> When { get; init; }

    /// <summary>Số lần ném; mặc định một lần (lượt chạy lại sẽ qua).</summary>
    public int Times { get; init; } = 1;

    /// <summary>Số lần đã ném.</summary>
    public int Count { get; private set; }

    /// <summary>Đã ném chưa.</summary>
    public bool Fired => Count > 0;

    /// <inheritdoc />
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        if (Count < Times && When(eventData.Context!.ChangeTracker))
        {
            Count++;
            throw new DbUpdateException("deadlock victim (giả)", new FakeDeadlockException());
        }
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }
}
