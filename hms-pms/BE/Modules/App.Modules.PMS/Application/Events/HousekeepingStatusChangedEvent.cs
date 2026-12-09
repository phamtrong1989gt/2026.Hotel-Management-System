using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.Events;

/// <summary>
/// EV-16 «trạng thái buồng phòng đã đổi» (F-05-03 R-05-03-11, DC-10): MOD-05 phát mỗi lần <c>Room.HousekeepingStatus</c> ĐỔI giá trị (cập nhật tay, đổi nhanh, dòng lô, nhận EV-08 / EV-04 / EV-10), TRONG giao dịch ghi.
/// Chưa có bên nhận (EP-04); phát qua <see cref="IEventPublisher"/> H3 — outbox của lõi chờ A-55. Đổi riêng ghi chú KHÔNG phát.
/// </summary>
/// <param name="HotelId">Khách sạn.</param>
/// <param name="RoomId">Phòng.</param>
/// <param name="OldStatus">Trạng thái cũ.</param>
/// <param name="NewStatus">Trạng thái mới.</param>
/// <param name="ChangedAt">Mốc ghi vào <c>HousekeepingUpdatedAt</c>.</param>
/// <param name="Source">Nguồn đổi (UpdateHousekeeping · Check-out · Đổi phòng · Đóng ngày).</param>
/// <param name="BatchId">Lô (khi là dòng của lô), ngược lại null.</param>
public sealed record HousekeepingStatusChangedEvent(int HotelId, int RoomId, EHousekeepingStatus OldStatus, EHousekeepingStatus NewStatus, DateTime ChangedAt, string Source, int? BatchId = null);
