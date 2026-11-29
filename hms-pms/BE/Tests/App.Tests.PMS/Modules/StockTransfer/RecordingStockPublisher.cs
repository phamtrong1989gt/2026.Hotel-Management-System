using App.Modules.PMS.Application.Events;

namespace App.Tests.PMS.Modules.StockTransfer;

/// <summary>Bộ phát sự kiện GIẢ: ghi mọi <see cref="StockNegativeEvent"/> cùng trạng thái lúc phát (có đang trong giao dịch, số dòng sổ kho đã lưu) và có thể ném để thử rollback.</summary>
public sealed class RecordingStockPublisher : IEventPublisher
{
    private readonly Func<bool> _inTransaction;
    private readonly Func<long> _movementCount;

    /// <summary>Hàm làm gì: dựng bộ phát giả. Tham số: hàm hỏi «đang trong giao dịch» và «số dòng sổ kho» (đọc trong cùng giao dịch). Trả về: không.</summary>
    /// <param name="inTransaction">Đang trong giao dịch.</param>
    /// <param name="movementCount">Số dòng sổ kho hiện có.</param>
    public RecordingStockPublisher(Func<bool> inTransaction, Func<long> movementCount)
    {
        _inTransaction = inTransaction;
        _movementCount = movementCount;
    }

    /// <summary>Các sự kiện đã phát kèm «đang trong giao dịch» và số dòng sổ kho lúc phát.</summary>
    public List<(StockNegativeEvent Event, bool InTransaction, long Movements)> Events { get; } = [];

    /// <summary>Bên nhận ném (mô phỏng lỗi ở bên nhận).</summary>
    public bool Fail { get; set; }

    /// <inheritdoc />
    public Task PublishAsync<TEvent>(TEvent @event, CancellationToken ct = default) where TEvent : class
    {
        if (@event is StockNegativeEvent negative)
            Events.Add((negative, _inTransaction(), _movementCount()));
        return Fail ? throw new InvalidOperationException("bên nhận lỗi (thử)") : Task.CompletedTask;
    }
}
