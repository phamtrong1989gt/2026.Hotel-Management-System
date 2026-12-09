using Microsoft.Extensions.Logging;

namespace App.Modules.PMS.Application.RoomChange;

/// <summary>
/// Bản MẶC ĐỊNH của <see cref="IRoomChangeGate"/>: «chưa có bên đăng ký ⇒ mọi phòng Hợp lệ, ghi log» (A-90 mục 4 — lệch có chủ đích chữ R-02-05-10 «không trả được ⇒ chặn», vì làm đúng chữ sẽ khoá mọi đổi loại / ngừng sử dụng tới khi có MOD-06 #28).
/// Từ 2026-12-09 KHÔNG còn đăng ký ở <c>PmsModule</c> (bản thật <see cref="ReservationRoomChangeGate"/> thay thế, R-06-03-18); giữ lại làm cổng «cho qua» cho test.
/// </summary>
public sealed class AllowAllRoomChangeGate : IRoomChangeGate
{
    private readonly ILogger<AllowAllRoomChangeGate> _logger;

    /// <summary>Hàm làm gì: khởi tạo cổng mặc định. Tham số: <paramref name="logger"/> — log kỹ thuật. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="logger">Log kỹ thuật.</param>
    public AllowAllRoomChangeGate(ILogger<AllowAllRoomChangeGate> logger)
    {
        _logger = logger;
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Không đọc dữ liệu nào; ghi MỘT dòng log mức Information nêu loại thay đổi và số phòng.</remarks>
    public Task<RoomGateResult> CheckAsync(IReadOnlyCollection<int> roomIds, ERoomChangeKind kind, CancellationToken ct = default)
    {
        _logger.LogInformation("GATE-08 chưa có bên đăng ký (MOD-06 #28): cho qua {Count} phòng, loại thay đổi {Kind}", roomIds.Count, kind);
        return Task.FromResult(RoomGateResult.AllValid());
    }

    /// <inheritdoc />
    /// <remarks>[Rule] (A-91 mục 3 — lệch chữ R-02-06-14 có chủ đích) Không đọc dữ liệu nào: mọi phòng Hợp lệ, KHÔNG cảnh báo; ghi MỘT dòng log mức Information nêu số phòng và khoảng ngày khoá.</remarks>
    public Task<RoomBlockGateResult> CheckBlockAsync(IReadOnlyCollection<int> roomIds, DateTime startDate, DateTime? plannedEndDate, CancellationToken ct = default)
    {
        _logger.LogInformation("GATE-08 chưa có bên đăng ký (MOD-06 #28): cho qua {Count} phòng, khoá từ {Start:yyyy-MM-dd} đến {End:yyyy-MM-dd}", roomIds.Count, startDate, plannedEndDate);
        return Task.FromResult(RoomBlockGateResult.AllValid());
    }
}
