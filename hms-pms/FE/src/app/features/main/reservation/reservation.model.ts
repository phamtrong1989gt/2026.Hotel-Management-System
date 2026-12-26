// reservation.model.ts — DTO / lệnh của module Đặt phòng (MOD-06 đợt 1; khớp BE ReservationService, api.yaml). KHÔNG có HotelId (máy chủ suy từ vai trò, A-83).
import type { TimeMarksDTO } from './time-marks.util';

export const RESERVATION_PAGE_SIZE = 50;
export const RESERVATION_KEYWORD_MIN = 2;
export const RESERVATION_KEYWORD_MAX = 100;
export const RESERVATION_MAX_RANGE_DAYS = 366;
/**
 * Quyền của controller Reservation (R67): sso-095 đợt 1 + sso-101 đợt 2 + sso-111 đợt 3 + sso-117 đợt 4 (BatchPreview · BatchRun · BatchRetry · BatchLog · SuggestRooms · ImportGuestsPreview · ImportGuestsApply). ShortenStay · EditActualCheckOut · CancelHoldAny gắn THAM SỐ lệnh (máy chủ kiểm bằng
 * PermissionFilter.Holds, decisions #33); UndoCheckIn · UndoCheckOut · UndoCancel (đợt 3, A-127) là quyền RIÊNG của từng action hoàn tác.
 */
export const RESERVATION_ROLE_ACTIONS = [
  'Index', 'Detail', 'Export', 'Create', 'AssignRoom', 'CheckIn', 'ManageGuest',
  'Edit', 'AddRoom', 'EditRoom', 'ChangePriceGroup', 'ChangePartner', 'ChangeRoomType', 'ChangeRoom', 'CheckOut', 'Cancel', 'NoShow', 'ChargeCancelFee',
  'ShortenStay', 'EditActualCheckOut', 'CancelHoldAny',
  'UndoCheckIn', 'UndoCheckOut', 'UndoCancel',
  'BatchPreview', 'BatchRun', 'BatchRetry', 'BatchLog', 'SuggestRooms', 'ImportGuestsPreview', 'ImportGuestsApply',
  // Hộp chi tiết đơn thiết kế lại 2026-12-03 (sso-121, R-06-04-17 đổi — UI-06-01-14): sửa giá TỪNG ĐÊM (PreviewRoomPrices + EditRoomPrices).
  'EditRoomPrice',
  // Review hộp Tạo đơn 2026-12-04 #1 (sso-122, R-06-02-12 M06-F02-SET_MANUAL_PRICE): nhập giá tay khi Tạo đơn / Thêm phòng — máy chủ đọc bằng PermissionFilter.Holds, FE ẩn ✎.
  'SetManualPrice',
] as const;

/** Trạng thái đơn / phòng-đơn (EReservationRoomStatus). */
export const RESERVATION_STATUS = { NoShow: 0, Booked: 1, Cancel: 2, Checkin: 3, Checkout: 4 } as const;
export const RESERVATION_STATUS_KEYS: Record<number, string> = { 0: 'noShow', 1: 'booked', 2: 'cancel', 3: 'checkin', 4: 'checkout' };

export interface ReservationDTO {
  id: number; bookingReference: string; status: number; partnerId: number; partnerName?: string | null; partnerGroupName?: string | null;
  ordererFullName: string; ordererPhone?: string | null; ordererEmail?: string | null; bookingName?: string | null; onlineCode?: string | null;
  rentalType: number; isVisitors: boolean; isHold: boolean; holdUntil?: string | null; isHoldOverdue: boolean; note?: string | null; arrival?: string | null; departure?: string | null;
  createdDate: string; createdUser: number; createdUserObject?: unknown; updatedDate?: string | null; updatedUser?: number | null; updatedUserObject?: unknown;
  /**
   * Cột thêm của DANH SÁCH (dev 2026-12-03, R-06-01-9 — chỉ SearchPaged điền, đọc theo lô cho cả trang): Nguồn đặt phòng · số phòng-đơn còn hiệu lực (Huỷ / NoShow hết ⇒ mọi phòng-đơn) ·
   * khách dự kiến (NL + TE) · tiền phòng dự kiến (= RoomPlanned của GetMoneySummary) · có phòng theo giờ · số dư Folio (VW-06, > 0 còn phải thu). Tuỳ chọn: bản API cũ chưa trả.
   */
  bookingStatusName?: string | null; roomCount?: number | null; guestCount?: number | null; folioBalance?: number | null;
  /**
   * decisions #130 (dev 2026-12-10, dòng phụ «Phòng · Khách» của cột Lưu trú): mã phòng thật của các phòng-đơn ĐÃ gán, cùng phạm vi `roomCount`, sắp tự nhiên, máy chủ cắt tối đa 10 mã ·
   * số phòng-đơn còn hiệu lực CHƯA gán phòng. Tuỳ chọn: bản API cũ chưa trả ⇒ cột giữ dòng «N phòng · M khách».
   */
  roomCodes?: string[] | null; unassignedRoomCount?: number | null;
  /** decisions #94.2: dấu «Đến hôm nay» / «Đi hôm nay» theo ngày hệ thống (nút chính Check-in); tên trạng thái SRS (tệp xuất). */
  isArrivalToday?: boolean | null; isDepartureToday?: boolean | null; statusName?: string | null;
  /** decisions #94.6 — khối tiền theo bảng Transaction do MÁY CHỦ tính (giữ dấu sổ): Tổng tiền dịch vụ (gồm tiền phòng đã ghi) · Tổng tiền đã thu (cọc · công nợ đối tác) · Tổng = DV + Đã thu. */
  serviceAmount?: number | null; roomPostedAmount?: number | null; paidAmount?: number | null; depositAmount?: number | null; receivableAmount?: number | null; totalAmount?: number | null;
}

/** Một chip của GET Reservation/Count (StatusCountDTO lõi): `status` null = «Tất cả». */
export interface ReservationStatusCountDTO { status: number | null; count: number }

export interface ReservationDetailDTO extends ReservationDTO {
  partnerGroupId: number; paymentId?: number | null; paymentName?: string | null; bookingStatusId?: number | null;
  ordererCustomerId?: number | null; autoMoveToMain: boolean; isBreakfast: boolean; colorVisitors?: string | null; readOnly: boolean; exportLimit: number;
  /** Người đặt đã ẩn danh (BE ReservationDetailDTO.OrdererAnonymized) ⇒ dải đầu hiện «Đã ẩn danh». */
  ordererAnonymized?: boolean;
  /** Mốc giờ máy chủ (A-233) — hộp khách mở từ hộp đơn dùng. */
  timeMarks?: TimeMarksDTO | null;
}

export interface ReservationRoomDTO {
  id: number; reservationId: number; roomTypeId: number; roomTypeName?: string | null; roomId?: number | null; roomCode?: string | null; floorName?: string | null;
  status: number; rentalType: number; checkInTime: string; checkOutTime: string; nights: number; adults: number; childrens: number; babies: number;
  isBreakfast: boolean; note?: string | null; isDefaultPrice: boolean; price: number; actualCheckInTime?: string | null; guestCount: number;
  /** Loại phòng «Không lưu trú» (hội trường — R-02-04-22): không bắt có khách, không nhắc thiếu khách. */
  isNonLodging?: boolean;
  representativeGuestName?: string | null; needsReassign: boolean; folioBalance?: number | null;
  /** (#113) Folio CỦA phòng-đơn (VW-06, không trang 100 — decisions #94.6): «Tiền DV» = Σ phí giữ dấu · «Đã TT» = Σ thanh toán ĐỔI DẤU (số dương) · tiền phòng đã ghi trong «Tiền DV»; null khi máy chủ không đọc. */
  folioCharges?: number | null; folioPaid?: number | null; folioRoomPosted?: number | null;
  /** Đợt 2: giờ rời thực (Check-out) và lần sửa cuối — gửi lại NGUYÊN VĂN làm ExpectedUpdatedDate khi sửa phòng-đơn (R-06-04-7). */
  actualCheckOutTime?: string | null; updatedDate?: string | null;
  /** Đợt 3: ngày hệ thống của lần đổi trạng thái gần nhất — mục hoàn tác chỉ hiện khi bằng ngày hệ thống (R-06-10-22, R-06-14-22, R-06-15-22). */
  statusDateSystem?: string | null;
}

/** `cancel` / `noShow`: số RIÊNG (BE 2026-12-03; tuỳ chọn — bản API cũ chỉ có `cancelOrNoShow`). */
/** #114b: `roomTypes` = MỌI loại phòng của đơn (danh mục ô lọc cột «Loại phòng»); máy chủ cũ chưa trả ⇒ undefined. */
export interface ReservationRoomCountsDTO { roomTypes?: { id: number; code?: string | null; name: string }[] | null; total: number; booked: number; checkin: number; checkout: number; cancelOrNoShow: number; cancel?: number | null; noShow?: number | null; unassigned: number; noGuest: number; adults: number; childrens: number; babies: number }
export interface ReservationRoomPriceDTO { date: string; price: number; isNET?: boolean | null }
export interface ReservationHoldAlertDTO { count: number }
export interface ReservationVipGuestDTO { customerId: number; fullName?: string | null; guestClassName?: string | null; reservationRoomId?: number | null; isOrderer: boolean }

export interface ReservationGuestDTO {
  id: number; reservationRoomId: number; customerId: number; fullName?: string | null; identificationCard?: string | null; identificationType?: number | null;
  documentState: 'Enough' | 'NoDocument' | 'Missing'; documentReason?: string | null; phone?: string | null; email?: string | null; address?: string | null;
  birthday?: string | null; sex?: number | null; guestClassName?: string | null; consentEmail: boolean; consentSms: boolean; checkInTime: string; checkOutTime?: string | null; noIdDocument: boolean; isAnonymized: boolean;
}
/** `capacity`: sức chứa của loại phòng (BE 2026-12-03 — FE đọc số, không bóc từ câu `capacityWarning`). */
export interface ReservationRoomGuestsDTO { reservationRoomId: number; guests: ReservationGuestDTO[]; hint?: string | null; capacityWarning?: string | null; capacity?: number | null; canWrite: boolean }

/** dev 2026-12-03 (review vệ tinh A — G3): + loại phòng của phòng trống (hộp Đổi phòng hỏi Cách tính giá chỉ khi khác loại). */
export interface ReservationEmptyRoomDTO { roomId: number; code: string; floorName?: string | null; zoneName?: string | null; housekeepingStatus: number; isConnected: boolean; roomTypeId?: number | null; roomTypeName?: string | null }
/** dev 2026-12-03 (G2): + tên loại + Tồn VW-02 (có thể âm; chỉ GetEmptyRooms). */
export interface ReservationEmptyRoomsDTO { reservationRoomId: number; currentRoomId?: number | null; rooms: ReservationEmptyRoomDTO[]; message?: string | null; roomTypeName?: string | null; available?: number | null }
export interface ReservationCheckInPrecheckDTO {
  /** Mốc giờ máy chủ (A-233). */
  timeMarks?: TimeMarksDTO | null;
  reservationRoomId: number; canCheckIn: boolean; blockCode?: string | null; blockMessage?: string | null; openGuestPanel: boolean; systemDate?: string | null; expectedRoomId?: number | null;
  warnings: string[]; guests: ReservationGuestDTO[]; consentCandidateIds: number[]; vipGuests: ReservationVipGuestDTO[];
  /** dev chốt 2026-12-04 (decisions #101): giờ nhận thực tế mặc định = giờ máy chủ lúc mở hộp; giờ chuẩn nhận phòng «HH:mm». */
  defaultActualCheckInTime?: string | null; checkInTimeStandard?: string | null;
  /** Phút ân hạn của khách sạn (R-06-05-31) — trong khoảng này không báo phụ phí đến sớm. */
  minutesBlock?: number;
}
export interface ReservationRoomSaveResultDTO {
  reservationRoomId: number; reservationId: number; status: number; roomId?: number | null; systemDate?: string | null; consentMessages: string[]; warnings?: string[]; isDuplicate: boolean; resultCode: string;
}

/** Lệnh gán phòng (R-06-03-10): gửi ĐỦ expectedStatus / expectedRoomId. */
export interface AssignRoomPayload { reservationRoomId: number; roomId: number; expectedStatus: number; expectedRoomId: number | null; requestId: string }
/** Lệnh Check-in (R-06-05-17/24): acknowledgedWarnings luôn gửi (bool KHÔNG bỏ trường, lessons #13). */
export interface CheckInPayload { reservationRoomId: number; expectedStatus: number; expectedRoomId: number | null; expectedDate: string; acknowledgedWarnings: boolean; consentCustomerIds: number[]; actualCheckInTime: string | null; requestId: string }
