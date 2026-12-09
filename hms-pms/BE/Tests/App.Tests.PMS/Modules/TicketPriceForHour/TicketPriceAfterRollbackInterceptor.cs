using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace App.Tests.PMS.Modules.TicketPriceForHour;

/// <summary>
/// Giả «người khác ĐÃ COMMIT» một thay đổi: ngay SAU lần rollback đầu tiên của giao dịch dịch vụ, chạy <see cref="After"/> (ngoài giao dịch ⇒ giữ lại).
/// Dùng cùng <see cref="TicketPriceForHourRaceInterceptor"/>: lượt chen trong giao dịch làm DELETE chạm 0 dòng rồi bị rollback theo; bước này ghi lại thay đổi đó cho thật,
/// để nhánh bắt <c>DbUpdateConcurrencyException</c> đọc lại đúng trạng thái sau cùng (A-143). Dùng chung cho giá theo giờ và phụ phí đến sớm / về muộn.
/// </summary>
public sealed class TicketPriceAfterRollbackInterceptor : DbTransactionInterceptor
{
    /// <summary>Việc chạy sau rollback (vd xoá hẳn dòng qua kết nối của rig).</summary>
    public required Action After { get; init; }

    /// <summary>Đã chạy chưa.</summary>
    public bool Fired { get; private set; }

    /// <inheritdoc />
    public override void TransactionRolledBack(DbTransaction transaction, TransactionEndEventData eventData)
    {
        Run();
        base.TransactionRolledBack(transaction, eventData);
    }

    /// <inheritdoc />
    public override Task TransactionRolledBackAsync(DbTransaction transaction, TransactionEndEventData eventData, CancellationToken cancellationToken = default)
    {
        Run();
        return base.TransactionRolledBackAsync(transaction, eventData, cancellationToken);
    }

    /// <summary>Chạy <see cref="After"/> đúng một lần.</summary>
    private void Run()
    {
        if (Fired) return;
        Fired = true;
        After();
    }
}
