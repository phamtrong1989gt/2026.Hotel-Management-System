using App.Modules.PMS.Application.Events;

namespace App.Modules.PMS.Application;

/// <summary>
/// Bên NHẬN EV-11 «đã mở lại ngày» của MOD-11 (K36, F-10-07 R-10-07-2; A-126): ghi mốc <c>Action</c> Reopen vào <c>ShiftDayCut</c> qua <see cref="ShiftDayCutRecorder"/>; dòng Close cũ GIỮ NGUYÊN (chỉ ghi thêm — R-10-07-5),
/// báo cáo bàn giao bỏ mốc Close có Reopen liền sau (R-10-05-21) và GATE-06 lấy dòng có <c>NightAuditLogId</c> lớn nhất (R-10-07-4).
/// </summary>
public sealed class ShiftDayReopenedHandler : IEventHandler<NightAuditReopenedEvent>
{
    private readonly ShiftDayCutRecorder _recorder;

    /// <summary>Hàm làm gì: dựng bên nhận. Tham số: bộ ghi mốc. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="recorder">Bộ ghi mốc.</param>
    public ShiftDayReopenedHandler(ShiftDayCutRecorder recorder) => _recorder = recorder;

    /// <summary>Hàm làm gì: nhận EV-11. Tham số: sự kiện; token huỷ. Trả về: tác vụ hoàn tất (không ném lỗi nghiệp vụ / kỹ thuật). Tác dụng phụ: tối đa một dòng <c>ShiftDayCut</c>.</summary>
    /// <param name="event">EV-11.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tác vụ hoàn tất.</returns>
    public Task HandleAsync(NightAuditReopenedEvent @event, CancellationToken ct = default)
        => _recorder.RecordAsync(ShiftDayCutRules.FromReopened(@event), ct);
}
