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
/// <param name="ChargedNights">CÔNG BỐ cho module khác (Reservation #28 đợt 2, decisions #35): các đêm (phần ngày <c>DateSystem</c>) ĐÃ có giao dịch GỐC <c>ROOM_DAY</c> hiệu lực theo phòng phát sinh —
/// CÙNG tập «đã trả» mà <c>MissingNights</c> dùng (đêm miễn giá 0 / đêm đã cắt KHÔNG có giao dịch thì không nằm ở đây). Thuê giờ ⇒ rỗng. Trống (null) chỉ khi bên tạo bản ghi không điền.</param>
/// <param name="HasRoomHour">CÔNG BỐ (Reservation #28 đợt 3, decisions #38; R-06-14-14): có giao dịch <c>ROOM_HOUR</c> hiệu lực theo phòng phát sinh (dòng nhắc tiền giờ khi hoàn tác Check-out).</param>
/// <param name="CancelFeeTotal">CÔNG BỐ (Reservation #28 đợt 3, decisions #38; R-06-15-5): tổng <c>Total</c> các giao dịch <c>CANCEL_FEE</c> hiệu lực theo phòng phát sinh; trống khi không có (hoàn tác Huỷ / NoShow bị chặn <c>CON_PHI_HUY</c> khi có).</param>
public sealed record FolioRoomFacts(int ReservationRoomId, bool IsClosed, bool RoomFeeEnough, IReadOnlyList<DateTime> MissingNights, int EffectiveCount, DateTime? ChargedToTime, decimal RoomHourTotal,
    bool HasHourOrSurcharge, bool HasEalOut, bool AllowManualHourPrice, IReadOnlyList<DateTime>? ChargedNights = null,
    bool HasRoomHour = false, decimal? CancelFeeTotal = null);
