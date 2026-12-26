// reservation.edit.model.ts — DTO đọc + thân lệnh ghi của ĐỢT 2 (A-113): sửa đơn / xác nhận đặt phòng / thêm và cập nhật phòng-đơn (F-06-04), ba thao tác nhạy cảm (F-06-04 M3–M4),
// đổi phòng (F-06-06), Check-out (F-06-07), Huỷ / NoShow một phòng-đơn + phí huỷ (F-06-08). Tên trường KHỚP thuộc tính Command / DTO ở BE (kiểm bằng reservation-wiring.test.mjs, lessons #13):
// mọi trường LUÔN có mặt trong thân lệnh (bool / enum không bỏ trường). KHÔNG hotelId (máy chủ suy từ vai trò, A-83).

/** Lý do (D85): cắt khoảng trắng, ≤ 500 ký tự (ReservationEditRules.ReasonMaxLength). */
import type { TimeMarksDTO } from './time-marks.util';

export const RESERVATION_REASON_MAX = 500;
/** Ghi chú phòng-đơn ≤ 1000 ký tự (OQ-M06-018, A-113 mục 3). */
export const RESERVATION_ROOM_NOTE_MAX = 1000;
/** Ghi chú đơn ≤ 2000 ký tự (UpdateReservationCommand.Note). */
export const RESERVATION_NOTE_MAX = 2000;
/** Số khách mỗi ô 0…100 (R-06-04-26). */
export const RESERVATION_GUEST_MAX = 100;
/** Trần số tiền phí huỷ (ReservationEditRules.MaxFee). */
export const RESERVATION_FEE_MAX = 9_999_999_999_999;
/** Cách tính giá khi đổi loại phòng / đổi phòng khác loại: 0 giữ giá đã bán · 1 tính lại theo loại mới từ ngày hệ thống. */
export const RESERVATION_PRICE_MODE = { Keep: 0, Recalculate: 1 } as const;

/** Một bill còn số dư của Folio phòng-đơn / sổ quỹ chung (VW-22). */
export interface ReservationBillDTO { folioReservationRoomId?: number | null; folioName: string; page: number; balance: number; hasDeposit: boolean }

/** Dữ liệu hộp Check-out (GetCheckOutPrecheck — chỉ đọc). */
export interface ReservationCheckOutPrecheckDTO {
  /** Mốc giờ máy chủ (A-233). */
  timeMarks?: TimeMarksDTO | null;
  reservationRoomId: number; reservationId: number; bookingReference: string; expectedRoomId?: number | null; roomCode?: string | null; rentalType: number;
  systemDate?: string | null; checkInTime: string; checkOutTime: string; defaultCheckOutTime: string; actualTimeLocked: boolean; isEarlyDeparture: boolean;
  earlyCheckOutDate?: string | null; earlyCutNights: number; canSameDayCheckout: boolean; bills: ReservationBillDTO[]; blocks: string[]; warnings: string[];
  blockCode?: string | null; blockMessage?: string | null;
  /** dev 2026-12-03 (review vệ tinh A — G5): tên loại, giờ chuẩn trả, tiền phòng đã ghi / đêm thiếu (VW-06), tiền giờ — chỉ đọc. */
  roomTypeName?: string | null; checkOutTimeStandard?: string | null; roomFeeEnough?: boolean | null; chargedNightCount?: number; missingNights?: string[]; roomHourTotal?: number | null;
  /** Phút ân hạn và câu «về muộn chưa có phụ phí» (R-06-07-48) — câu này cũng nằm trong `warnings`, hộp bỏ khi hiện khối phụ phí. */
  minutesBlock?: number; lateFeeWarning?: string | null;
}

/** Dữ liệu hộp Huỷ / NoShow (GetCancelPrecheck — chỉ đọc). */
export interface ReservationCancelPrecheckDTO {
  reservationRoomId: number; reservationId: number; bookingReference: string; roomCode?: string | null; systemDate?: string | null; checkInTime: string;
  bills: ReservationBillDTO[]; hasCancelFeeBinding: boolean; isHold: boolean; isCreator: boolean; reasonRequired: boolean; noShowAllowed: boolean;
  defaultFolioReservationRoomId?: number | null; defaultPage: number; suggestedFee: number; blocks: string[]; blockCode?: string | null; blockMessage?: string | null;
}

/** Một dòng Lịch sử đổi phòng (RoomMoveHistory, khối IV hộp đơn — F-06-06 M4). */
export interface ReservationRoomMoveDTO {
  id: number; reservationRoomId: number; fromRoomId: number; fromRoomCode?: string | null; fromRoomTypeName?: string | null; toRoomId: number; toRoomCode?: string | null;
  toRoomTypeName?: string | null; movedDate: string; movedDateSystem?: string | null; reason: string; createdUser: number;
}

/** Kết quả ghi phí huỷ (FolioPostResultDTO của Folio, trả qua ChargeCancelFee). */
export interface ReservationFeeResultDTO {
  isDuplicate: boolean; resultCode: string; transactionIds: number[]; cancelledIds: number[]; billBalance: number; dateSystem: string; warnings: string[]; blockedIds: number[]; replacementId?: number | null;
}

/** Lệnh Sửa đơn (Edit — R-06-04-4…8, -24, -25, -30). Bool (isVisitors, isBreakfast, autoMoveToMain) LUÔN gửi; expectedUpdatedDate = NGUYÊN VĂN UpdatedDate đã đọc. */
export interface UpdateReservationPayload {
  reservationId: number; expectedStatus: number | null; expectedUpdatedDate: string | null; ordererFullName: string | null; ordererPhone: string | null; ordererEmail: string | null;
  ordererCustomerId: number | null; paymentId: number | null; bookingStatusId: number | null; onlineCode: string | null; isVisitors: boolean; bookingName: string | null; colorVisitors: string | null;
  isBreakfast: boolean; autoMoveToMain: boolean; holdUntil: string | null; note: string | null; requestId: string;
}

/** Lệnh Xác nhận đặt phòng (ConfirmHold — R-06-04-24). */
export interface ConfirmHoldPayload { reservationId: number; expectedStatus: number | null; expectedUpdatedDate: string | null; requestId: string }

/** Lệnh Thêm phòng (AddRoom — K03). Giá nhập tay sau tạo HOÃN (decisions #32): useManualPrice luôn false, hai ô giá trống. */
export interface AddReservationRoomPayload {
  reservationId: number; expectedStatus: number | null; expectedUpdatedDate: string | null; expectedDate: string | null; roomTypeId: number | null; roomId: number | null;
  checkInTime: string | null; checkOutTime: string | null; adults: number | null; childrens: number | null; babies: number | null; isBreakfast: boolean; note: string | null;
  useManualPrice: boolean; manualPrice: number | null; manualPriceReason: string | null; requestId: string;
}

/** Lệnh Cập nhật phòng-đơn (EditRoom — R-06-04-3, -7…14, -23, -26). roomId = phòng đang xếp (đổi phòng của phòng-đơn Checkin đi qua ChangeRoom). */
export interface EditReservationRoomPayload {
  reservationRoomId: number; expectedStatus: number | null; expectedUpdatedDate: string | null; expectedDate: string | null; checkInTime: string | null; checkOutTime: string | null;
  roomId: number | null; adults: number | null; childrens: number | null; babies: number | null; isBreakfast: boolean; note: string | null; shortenStayReason: string | null; requestId: string;
}

/** Lệnh Đổi nhóm nguồn khách (ChangePriceGroup — R-06-04-16). */
export interface ChangePriceGroupPayload {
  reservationId: number; partnerGroupId: number | null; reason: string | null; expectedStatus: number | null; expectedUpdatedDate: string | null; expectedDate: string | null; requestId: string;
}

/** Lệnh Đổi đối tác (ChangePartner — R-06-04-18). */
export interface ChangePartnerPayload {
  /** partnerGroupId (dev 2026-12-04, hộp Đổi đối tác gộp — decisions #100): nhóm chọn ở ô 1; đối tác phải thuộc nhóm (PARTNER_NOT_IN_GROUP); trống = nhóm của đối tác. */
  reservationId: number; partnerId: number | null; partnerGroupId: number | null; reason: string | null; expectedStatus: number | null; expectedUpdatedDate: string | null; expectedDate: string | null; requestId: string;
}

/** Lệnh Đổi loại phòng (ChangeRoomType — R-06-04-20; chỉ phòng-đơn Booked). */
export interface ChangeRoomTypePayload {
  reservationRoomId: number; roomTypeId: number | null; priceMode: number | null; reason: string | null; expectedStatus: number | null; expectedUpdatedDate: string | null;
  expectedDate: string | null; requestId: string;
}

/** Lệnh Đổi phòng (ChangeRoom — K06, TX-02; KHÔNG ExpectedDate — R-06-06-32). */
export interface ChangeRoomPayload {
  reservationRoomId: number; roomId: number | null; expectedStatus: number | null; expectedRoomId: number | null; priceMode: number | null; reason: string | null; requestId: string;
}

/** Lệnh Check-out (K07). actualCheckOutTime CHỈ gửi khi người dùng sửa giờ (khác giờ mặc định) — trống ⇒ máy chủ dùng giờ của nó (R-06-07-6). */
export interface CheckOutPayload {
  reservationRoomId: number; expectedStatus: number | null; expectedRoomId: number | null; expectedDate: string | null; actualCheckOutTime: string | null;
  actualCheckOutChangeReason: string | null; sameDayCheckout: boolean; earlyDepartureReason: string | null; requestId: string;
}

/** Lệnh Huỷ (K08) / NoShow (K09) MỘT phòng-đơn. */
export interface CancelRoomPayload { reservationRoomId: number; expectedStatus: number | null; expectedDate: string | null; reason: string | null; requestId: string }

/** Lệnh Ghi phí huỷ (ChargeCancelFee — TX-05 của Folio, RequestId RIÊNG, gọi TRƯỚC lệnh Huỷ — decisions #34). expectedDate = ngày hệ thống NGUYÊN VĂN đã đọc. */
export interface ChargeCancelFeePayload {
  reservationRoomId: number; feeAmount: number | null; folioReservationRoomId: number | null; page: number | null; expectedDate: string | null; requestId: string;
}
