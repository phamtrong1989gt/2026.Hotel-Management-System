namespace App.Modules.PMS.Application;

/// <summary>Kết quả một lượt đẩy. <see cref="Lease"/> = vé đang cầm sau lần gia hạn cuối, bên gọi nhả bằng vé này.</summary>
public sealed record ChannelPushReport(IReadOnlyList<ChannelPushCell> Cells, ChannelPushStop Stop, string? Message, DateTime Lease)
{
    /// <summary>Có đoạn chỉ đẩy ô giảm vì không kéo được đơn.</summary>
    public bool DecreaseOnly { get; init; }

    public int Count(ChannelCellState state) => Cells.Count(x => x.State == state);
}
