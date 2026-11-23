using App.Modules.PMS.Application.RoomChange;

namespace App.Tests.PMS.Modules.RoomBlock;

/// <summary>
/// Cổng GATE-08 GIẢ của test khoá phòng (<see cref="IRoomChangeGate.CheckBlockAsync"/>): trả kết quả do test viết sẵn (Hợp lệ / Cảnh báo kèm đơn / Chặn theo phòng), trả <c>null</c> hoặc NÉM lỗi (cổng hỏng ⇒ phải bị coi là Chặn — R-02-06-14)
/// và ghi lại MỌI lời gọi để kiểm «cổng chạy MỘT lần cho cả tập». Hàm kịch bản chạy GIỮA bước kiểm «đã có khoá cùng loại» và bước ghi — chỗ để test chèn khoá song song (chỉ mục duy nhất vỡ).
/// </summary>
public sealed class ScriptedBlockGate : IRoomChangeGate
{
    private readonly Func<IReadOnlyCollection<int>, DateTime, DateTime?, RoomBlockGateResult?> _handler;

    /// <summary>Hàm làm gì: dựng cổng giả với hàm kịch bản (có thể trả null hoặc ném). Tham số: <paramref name="handler"/> — nhận (các phòng, ngày bắt đầu, ngày cuối) trả kết quả.</summary>
    /// <param name="handler">Hàm kịch bản.</param>
    public ScriptedBlockGate(Func<IReadOnlyCollection<int>, DateTime, DateTime?, RoomBlockGateResult?> handler)
    {
        _handler = handler;
    }

    /// <summary>Các lời gọi <c>CheckBlockAsync</c> đã nhận: (tập phòng, ngày bắt đầu, ngày cuối dự kiến).</summary>
    public List<(int[] RoomIds, DateTime Start, DateTime? End)> Calls { get; } = [];

    /// <summary>Hàm làm gì: cổng luôn Hợp lệ. Trả về: cổng giả.</summary>
    /// <returns>Cổng giả.</returns>
    public static ScriptedBlockGate Valid() => new((_, _, _) => RoomBlockGateResult.AllValid());

    /// <summary>Hàm làm gì: cổng luôn trả MỘT mức cho mọi phòng (kèm đơn trùng khi Cảnh báo). Trả về: cổng giả.</summary>
    /// <param name="verdict">Mức trả cho mọi phòng.</param>
    /// <param name="message">Thông điệp.</param>
    /// <param name="orders">Đơn trùng (Cảnh báo).</param>
    /// <returns>Cổng giả.</returns>
    public static ScriptedBlockGate Always(ERoomGateVerdict verdict, string message, params RoomBlockOrderWarning[] orders)
        => new((ids, _, _) => new RoomBlockGateResult(ids.Select(id => new RoomBlockGateItem(id, verdict, message, orders))));

    /// <inheritdoc />
    public Task<RoomGateResult> CheckAsync(IReadOnlyCollection<int> roomIds, ERoomChangeKind kind, CancellationToken ct = default)
        => Task.FromResult(RoomGateResult.AllValid());

    /// <inheritdoc />
    public Task<RoomBlockGateResult> CheckBlockAsync(IReadOnlyCollection<int> roomIds, DateTime startDate, DateTime? plannedEndDate, CancellationToken ct = default)
    {
        Calls.Add(([.. roomIds], startDate, plannedEndDate));
        return Task.FromResult(_handler(roomIds, startDate, plannedEndDate)!);
    }
}
