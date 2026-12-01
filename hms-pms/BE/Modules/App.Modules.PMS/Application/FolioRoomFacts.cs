namespace App.Modules.PMS.Application;

/// <summary>VW-06 theo PHÒNG-ĐƠN (F-08-09 R-08-09-8 điểm b–h): tình trạng tiền phòng, đóng sổ, số giao dịch hiệu lực, giờ ra đã tính, công nợ và cờ giờ / phụ phí. Tính theo PHÒNG PHÁT SINH (<c>UseReservationRoomId</c>), không theo Folio chứa.</summary>
/// <param name="ReservationRoomId">Id phòng-đơn.</param>
/// <param name="IsClosed">Folio của phòng-đơn đóng sổ (phòng-đơn nhóm Cuối).</param>
/// <param name="RoomFeeEnough">Đã ghi đủ tiền phòng (thuê ngày: mọi đêm cần; thuê giờ: có <c>ROOM_HOUR</c> sau giờ nhận thực).</param>
/// <param name="MissingNights">Các đêm còn thiếu tiền phòng (thuê ngày).</param>
/// <param name="EffectiveCount">Số giao dịch còn hiệu lực theo phòng phát sinh, ở mọi Folio của đơn.</param>
/// <param name="ChargedToTime"><c>ChargedToTime</c> mới nhất của <c>ROOM_HOUR</c> / <c>EAL_OUT</c> hiệu lực; trống khi chưa có.</param>
/// <param name="RoomHourTotal">Tổng <c>Total</c> các giao dịch <c>ROOM_HOUR</c> hiệu lực của phòng-đơn.</param>
/// <param name="HasHourOrSurcharge">Có giao dịch <c>ROOM_HOUR</c>, <c>EAL_IN</c> hoặc <c>EAL_OUT</c> hiệu lực.</param>
/// <param name="HasEalOut">Có giao dịch <c>EAL_OUT</c> hiệu lực (phụ phí về muộn).</param>
/// <param name="AllowManualHourPrice">Cờ <c>FolioSetting.AllowManualHourPrice</c> của khách sạn (chưa có dòng ⇒ false).</param>
public sealed record FolioRoomFacts(int ReservationRoomId, bool IsClosed, bool RoomFeeEnough, IReadOnlyList<DateTime> MissingNights, int EffectiveCount, DateTime? ChargedToTime, decimal RoomHourTotal,
    bool HasHourOrSurcharge, bool HasEalOut, bool AllowManualHourPrice);
