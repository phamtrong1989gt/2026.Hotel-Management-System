using App.Modules.PMS.Application.Events;

namespace App.Modules.PMS.Application;

/// <summary>
/// Bên NHẬN EV-10 «đã đóng ngày» của MOD-11 (K36, F-10-07 R-10-07-2; A-126): ghi mốc <c>Action</c> Close vào <c>ShiftDayCut</c> qua <see cref="ShiftDayCutRecorder"/> — giao dịch riêng, idempotent, KHÔNG ném (A-123).
/// </summary>
public sealed class ShiftDayClosedHandler : IEventHandler<NightAuditClosedEvent>
{
    private readonly ShiftDayCutRecorder _recorder;

    /// <summary>Hàm làm gì: dựng bên nhận. Tham số: bộ ghi mốc. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="recorder">Bộ ghi mốc.</param>
    public ShiftDayClosedHandler(ShiftDayCutRecorder recorder) => _recorder = recorder;

    /// <summary>Hàm làm gì: nhận EV-10. Tham số: sự kiện; token huỷ. Trả về: tác vụ hoàn tất (không ném lỗi nghiệp vụ / kỹ thuật). Tác dụng phụ: tối đa một dòng <c>ShiftDayCut</c>.</summary>
    /// <param name="event">EV-10.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tác vụ hoàn tất.</returns>
    public Task HandleAsync(NightAuditClosedEvent @event, CancellationToken ct = default)
        => _recorder.RecordAsync(ShiftDayCutRules.FromClosed(@event), ct);
}
