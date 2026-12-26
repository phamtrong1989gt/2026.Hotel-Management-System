// reservation.command.model.ts — lệnh ghi + DTO của form TẠO ĐƠN (F-06-02) và KHÁCH TRONG PHÒNG (F-06-09) + xuất (F-06-01 M4). Khớp Command / DTO ở BE (kiểm bằng reservation-wiring.test.mjs, lessons #13).

import type { TimeMarksDTO } from './time-marks.util';

export interface ReservationOptionDTO { id: number; code: string; name: string }
export interface ReservationFormContextDTO {
  /** Mốc giờ máy chủ (A-233). */
  timeMarks?: TimeMarksDTO | null;
  systemDate?: string | null; checkInTimeStandard?: string | null; checkOutTimeStandard?: string | null; maxRoomsPerReservation: number; overbookingLimit?: number | null; minutesBlock: number;
  hasRoomDayBinding: boolean; hasRoomHourBinding: boolean; payments: ReservationOptionDTO[]; bookingStatuses: ReservationOptionDTO[];
  /** Đối tác mặc định «Khách lẻ» (đang Sử dụng, nhóm đang Sử dụng) — form điền sẵn nhóm + đối tác; null nếu không có (dev chốt 2026-12-03). */
  defaultPartner?: { id: number; name: string; partnerGroupId: number; partnerGroupName?: string | null } | null;   // partnerGroupIsOta (#105 S2) đã bỏ — decisions #107 mục 8
  /** Ô «Phương thức cọc» (R-06-02-37): dịch vụ Payment + PaymentKind Deposit đang Sử dụng, theo Tên. */
  depositServices?: ReservationDepositServiceDTO[] | null;
  /** Dịch vụ chọn sẵn: gán HSB DEPOSIT (còn hợp lệ) ⇒ nó; một mục ⇒ mục đó; còn lại null. */
  defaultDepositServiceId?: number | null;
}
/** Một mục «Phương thức cọc» (R-06-02-37): `requirePaymentRef` ⇒ ô Mã tham chiếu hiện + bắt buộc; `isCash` ⇒ cần ca mở (máy chủ kiểm). */
export interface ReservationDepositServiceDTO { id: number; name: string; isCash: boolean; requirePaymentRef: boolean }
/** Tồn MỘT đêm của loại phòng (BE `ReservationStockNightDTO` — THÊM 2026-12-04 theo dev, decisions #102 mục 1). */
export interface ReservationStockNightDTO { night: string; totalRooms: number; available: number }
export interface ReservationAvailabilityDTO {
  roomTypeId: number; roomTypeName?: string | null; guestNumber: number; totalRooms: number; heldRooms: number; available: number;
  /** Loại «Không lưu trú» — hộp Đổi loại phòng chỉ liệt kê loại cùng kiểu (R-06-04-34). */
  isNonLodging?: boolean;
  /** Tồn TỪNG ĐÊM [nhận, trả) — tooltip cột «Còn trống» (#102 mục 1); `available` = nhỏ nhất của danh sách. */
  nights?: ReservationStockNightDTO[] | null;
}
export interface ReservationPriceNightDTO { date: string; price?: number | null; isNET?: boolean | null; reason?: string | null }
export interface ReservationPriceQuoteDTO { nights: ReservationPriceNightDTO[]; missingMessage?: string | null; missingCode?: string | null }
/** decisions #95 (2026-12-04): `HET_PHONG` ⇒ mỗi loại phòng thiếu một mục (gắn lỗi vào ô Số phòng của dòng). Khớp BE `ReservationStockShortageDTO`. */
export interface ReservationStockShortageDTO { lineIndex?: number | null; field: string; roomTypeId: number; roomTypeName?: string | null; requested: number; available: number; from: string; to: string; message: string }
export interface ReservationSaveResultDTO { reservationId: number; bookingReference: string; reservationRoomIds: number[]; warnings: string[]; isDuplicate: boolean; resultCode: string; depositTransactionId?: number | null; stockShortages?: ReservationStockShortageDTO[] | null }
export interface ReservationGuestSaveResultDTO {
  reservationRoomId: number; reservationRoomCustomerId?: number | null; customerId?: number | null; outcome?: string | null; nameMismatch: boolean; candidateIds: number[]; messages: string[];
  isDuplicate: boolean; resultCode: string;
  /** Nhóm B (dev 2026-12-03, GAP-1): tóm tắt ứng viên trùng — họ tên, số giấy tờ đầy đủ, quốc tịch, liên hệ (BE ReservationGuestCandidateDTO). */
  candidates?: ReservationGuestCandidateDTO[];
}
export interface ReservationGuestCandidateDTO {
  id: number; fullName?: string | null; identificationCard?: string | null; identificationType?: number | null; nationalityId?: number | null; phone?: string | null; email?: string | null; birthday?: string | null;
}
/** Nhóm B (GAP-1b): mục ô «Chọn khách có sẵn» (SearchGuestCustomers — quyền ManageGuest): `label` = «Họ tên · số giấy tờ · điện thoại». */
export interface ReservationGuestCustomerOption {
  id: number; fullName: string; identificationCard?: string | null; identificationType?: number | null; nationalityId?: number | null; phone?: string | null; email?: string | null; label: string;
}
/** Nhóm B (GAP-3 / GAP-4): xem trước đổi nhóm đối tác / đối tác / loại phòng (PreviewChange — BE ReservationChangePreviewDTO). */
export interface ReservationChangePreviewNightDTO { reservationRoomId: number; roomCode?: string | null; roomTypeName?: string | null; date: string; oldPrice: number; newPrice?: number | null; reason?: string | null }
export interface ReservationChangePreviewDTO {
  mode?: string | null; systemDate?: string | null; blockCode?: string | null; blockMessage?: string | null; everHadReceivable: boolean;
  currentPartnerGroupId?: number | null; currentPartnerGroupName?: string | null; newPartnerGroupId?: number | null; newPartnerGroupName?: string | null; partnerOutsideGroup: boolean; partnerName?: string | null;
  affectedRooms: number; recalculatedNights: number; oldTotal: number; newTotal: number; changed: ReservationChangePreviewNightDTO[]; kept: ReservationChangePreviewNightDTO[];
  missingDates: string[]; missingMessage?: string | null; unassignRoomCode?: string | null; stockWarning?: string | null; stockError?: string | null;
}

/** Một dòng loại phòng của lệnh tạo đơn (R-06-02-6/8/12/26). Mọi trường LUÔN có mặt (không bỏ trường). */
export interface CreateReservationLinePayload {
  roomTypeId: number; count: number; adults: number | null; checkInTime: string | null; checkOutTime: string | null;
  useManualPrice: boolean; manualPrice: number | null; manualPriceReason: string | null;
}

/** Lệnh tạo đơn K01 (R-06-02-1…35). Bool (isVisitors, autoMoveToMain, isHold, isBreakfast) LUÔN gửi (lessons #13). KHÔNG hotelId. */
export interface CreateReservationPayload {
  partnerId: number | null; partnerGroupId: number | null; paymentId: number | null; bookingStatusId: number | null; ordererCustomerId: number | null;
  ordererFullName: string | null; ordererPhone: string | null; ordererEmail: string | null; isVisitors: boolean; bookingName: string | null; colorVisitors: string | null;
  onlineCode: string | null; rentalType: number | null; checkInTime: string | null; checkOutTime: string | null; autoMoveToMain: boolean; isHold: boolean; holdUntil: string | null;
  isBreakfast: boolean; note: string | null; lines: CreateReservationLinePayload[]; requestId: string;
  /** Đặt cọc (R-06-02-36): số tiền > 0 nguyên đồng; không cọc ⇒ CẢ BA null (gửi tường minh). Phương thức / mã tham chiếu chỉ đi kèm khi có tiền. */
  depositAmount: number | null; depositServiceId: number | null; depositPaymentRef: string | null;
}

export interface AddGuestPayload { reservationRoomId: number; customerId: number; checkInTime: string | null; expectedStatus: number; requestId: string }
export interface AddNewGuestPayload {
  reservationRoomId: number; forceCreate: boolean; grantEmailConsent: boolean; grantSmsConsent: boolean; checkInTime: string | null; expectedStatus: number; requestId: string;
  fullName: string; sex: number | null; nationalityId: number | null; identificationCard: string | null; identificationType: number | null; phone: string | null; email: string | null;
  address: string | null; birthday: string | null; guestClassId: number | null; note: string | null;
}
export interface UpdateGuestTimePayload { reservationRoomCustomerId: number; checkInTime: string | null; checkOutTime: string | null; expectedStatus: number; requestId: string }
export interface RemoveGuestPayload { reservationRoomCustomerId: number; checkOutTime: string | null; expectedStatus: number; requestId: string }
export interface ToggleNoIdPayload { reservationRoomCustomerId: number; noIdDocument: boolean; reason: string | null; expectedStatus: number; requestId: string }

/** Lệnh xuất danh sách phòng-đơn (R-06-01-19): cùng bộ lọc của bảng + lý do tuỳ chọn. #116 (W1): + `roomCode` / `guestName` (= ReservationRoomSearchCommand.RoomCode / GuestName — lọc cột Phòng, ô «Tìm tên khách»). */
export interface ExportRoomsPayload { reservationId: number; status: number | null; roomTypeId: number | null; floorId: number | null; keyword: string | null; roomCode: string | null; guestName: string | null; unassigned: boolean | null; noGuest: boolean | null; blockedRoom: boolean | null; reason: string | null }
