using App.Modules.PMS.Application.RoomChange;

namespace App.Tests.PMS.Modules.Room;

/// <summary>Cổng GATE-08 GIẢ của test: trả kết quả do test viết sẵn (Hợp lệ / Cảnh báo / Chặn theo phòng) hoặc ném ngoại lệ (cổng hỏng ⇒ phải bị coi là Chặn — R-02-05-10) và ghi lại MỌI lời gọi để kiểm «cổng chỉ chạy khi đổi loại / tắt Trạng thái, MỘT lần cho cả tập» (R-02-05-36).</summary>
public sealed class ScriptedRoomChangeGate : IRoomChangeGate
{
    private readonly Func<IReadOnlyCollection<int>, ERoomChangeKind, RoomGateResult> _handler;

    /// <summary>Hàm làm gì: dựng cổng giả với hàm trả kết quả. Tham số: <paramref name="handler"/> — nhận (các phòng, loại) trả kết quả (có thể ném).</summary>
    /// <param name="handler">Hàm kịch bản.</param>
    public ScriptedRoomChangeGate(Func<IReadOnlyCollection<int>, ERoomChangeKind, RoomGateResult> handler)
    {
        _handler = handler;
    }

    /// <summary>Nhật ký DÙNG CHUNG với khoá tồn giả (<c>RecordingRoomStockLock</c>) — chứng minh THỨ TỰ «khoá TRƯỚC cổng» (đề bài «tồn phòng» 2026-12-26); null ⇒ không ghi.</summary>
    public List<string>? Journal { get; init; }

    /// <summary>Hàm cho biết lúc cổng được gọi có đang trong giao dịch không (gán sau khi dựng request); kết quả ghi ở <see cref="TransactionStates"/>.</summary>
    public Func<bool>? InTransaction { get; set; }

    /// <summary>Mỗi lời gọi (cả <c>CheckAsync</c> lẫn <c>CheckBlockAsync</c>) đang trong giao dịch hay không — chỉ ghi khi <see cref="InTransaction"/> được gán.</summary>
    public List<bool> TransactionStates { get; } = [];

    /// <summary>Các lời gọi đã nhận: (tập phòng, loại thay đổi).</summary>
    public List<(int[] RoomIds, ERoomChangeKind Kind)> Calls { get; } = [];

    /// <summary>Hàm làm gì: cổng luôn trả MỘT mức cho mọi phòng. Trả về: cổng giả.</summary>
    /// <param name="verdict">Mức trả cho mọi phòng.</param>
    /// <param name="message">Thông điệp.</param>
    /// <returns>Cổng giả.</returns>
    public static ScriptedRoomChangeGate Always(ERoomGateVerdict verdict, string message)
        => new((ids, _) => new RoomGateResult(ids.Select(id => new RoomGateItem(id, verdict, message))));

    /// <inheritdoc />
    /// <remarks>Khoá phòng (#12) có cổng giả riêng (<c>ScriptedBlockGate</c>) — ở đây chỉ giữ cho giao diện còn biên dịch: mọi phòng Hợp lệ.</remarks>
    public Task<RoomBlockGateResult> CheckBlockAsync(IReadOnlyCollection<int> roomIds, DateTime startDate, DateTime? plannedEndDate, CancellationToken ct = default)
        => Task.FromResult(RoomBlockGateResult.AllValid());

    /// <inheritdoc />
    public Task<RoomGateResult> CheckAsync(IReadOnlyCollection<int> roomIds, ERoomChangeKind kind, CancellationToken ct = default)
    {
        Calls.Add(([.. roomIds], kind));
        Journal?.Add($"gate:{kind}:{string.Join(',', roomIds.Order())}");
        if (InTransaction is { } inside)
            TransactionStates.Add(inside());
        return Task.FromResult(_handler(roomIds, kind));
    }
}
