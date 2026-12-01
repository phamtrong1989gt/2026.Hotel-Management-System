namespace App.Modules.PMS.Application;

/// <summary>Ngữ cảnh GATE-04 (huỷ hoặc NoShow) do MOD-06 truyền (F-08-09 R-08-09-38).</summary>
/// <param name="ReservationId">Id đơn.</param>
/// <param name="ReservationRoomIds">Các phòng-đơn được chọn để huỷ hoặc NoShow.</param>
public sealed record FolioCancelGateRequest(int ReservationId, IReadOnlyCollection<int> ReservationRoomIds);
