// room-plan.model.ts — DTO / truy vấn / lệnh của module Sơ đồ phòng (MOD-05 · F-05-01 / 02 / 04, module #29; khớp BE RoomPlanController + DTO / Command RoomPlan*, api.yaml 10 endpoint).
// KHÔNG có HotelId (máy chủ suy khách sạn từ vai trò đang dùng — A-83). Enum gửi / nhận dạng SỐ (đúng giá trị C#). Ngày giờ máy chủ trả chuỗi ISO không múi giờ.

/** Quyền của controller RoomPlan (R67; script sso-107 — DEV CHỐT 5: chỉ hai mã). */
export const ROOM_PLAN_ROLE_ACTIONS = ['Index', 'CreateReservation'] as const;

/** Cỡ trang phòng của một nhóm tầng (DC-14, R-05-01-38 — máy chủ kẹp ≤ 50). */
export const ROOM_PLAN_PAGE_SIZE = 50;
/** Khoảng xem được nhận của Lịch phòng (R-05-01-18). */
export const ROOM_PLAN_DAYS = [7, 15, 31] as const;
/** Khoảng xem mặc định (F-05-01 M1: mặc định 31). */
export const ROOM_PLAN_DEFAULT_DAYS = 31;
/** Chu kỳ tự nạp mặc định khi máy chủ chưa trả (R-05-01-17). */
export const ROOM_PLAN_REFRESH_SECONDS = 30;
/** Số lần GetRooms chạy CÙNG LÚC khi nạp mọi tầng (decisions #18: tối đa 4 — máy chủ không có hàng đợi tuần tự, cổng gateway không đổi). */
export const ROOM_PLAN_LOAD_CONCURRENCY = 4;
/** Số phòng tối đa của MỘT lô đổi buồng phòng (máy chủ: `HousekeepingRules.BatchItemsMax` = 1000, lỗi `MsgItemsTooMany`) — «Chọn tất cả theo bộ lọc» chặn TRƯỚC khi gom (review RP-06). */
export const ROOM_PLAN_BATCH_MAX = 1000;
/** Mã đặt phòng của ô lọc Bảng phòng: 2–20 ký tự (R-05-02-29; RoomPlanRules.BookingReferenceMin / Max). */
export const ROOM_PLAN_BOOKING_REF_MIN = 2;
export const ROOM_PLAN_BOOKING_REF_MAX = 20;
/** Ô Tìm phòng: 1–50 ký tự (R-05-01-39). */
export const ROOM_PLAN_KEYWORD_MAX = 50;
/** Số phòng tối đa mỗi lần CheckRooms (RoomPlanRules — MsgTooManyRooms). */
export const ROOM_PLAN_CHECK_MAX = 100;
/** Trạng thái NỀN của phòng tại một ngày (ERoomPlanStatus). */
export const ROOM_PLAN_STATUS = { Vacant: 0, Occupied: 1, Reserved: 2, OutOfOrder: 3, DueOut: 4 } as const;
/** Trạng thái HIỂN THỊ — chín giá trị (ERoomPlanDisplayStatus; R-05-01-4…13). */
export const ROOM_PLAN_DISPLAY = { OutOfOrder: 0, DueOut: 1, Occupied: 2, Reserved: 3, Dirty: 4, Cleaning: 5, Clean: 6, Inspected: 7, DoNotDisturb: 8 } as const;
/** Khoá i18n của chín trạng thái hiển thị (theo giá trị số). */
export const ROOM_PLAN_DISPLAY_KEYS: Record<number, string> = { 0: 'outOfOrder', 1: 'dueOut', 2: 'occupied', 3: 'reserved', 4: 'dirty', 5: 'cleaning', 6: 'clean', 7: 'inspected', 8: 'doNotDisturb' };
/** Trạng thái buồng phòng (EHousekeepingStatus của Room — R-05-03-4). */
export const ROOM_PLAN_HOUSEKEEPING = { Dirty: 0, Cleaning: 1, Clean: 2, Inspected: 3, DoNotDisturb: 4 } as const;
export const ROOM_PLAN_HOUSEKEEPING_KEYS: Record<number, string> = { 0: 'dirty', 1: 'cleaning', 2: 'clean', 3: 'inspected', 4: 'doNotDisturb' };
/** Trạng thái phòng-đơn (EReservationRoomStatus). */
export const ROOM_PLAN_RR_STATUS = { NoShow: 0, Booked: 1, Cancel: 2, Checkin: 3, Checkout: 4 } as const;
export const ROOM_PLAN_RR_STATUS_KEYS: Record<number, string> = { 0: 'noShow', 1: 'booked', 2: 'cancel', 3: 'checkin', 4: 'checkout' };
/** Hình thức thuê (ERentalType): 0 Theo ngày · 1 Theo giờ. */
export const ROOM_PLAN_RENTAL = { Day: 0, Hour: 1 } as const;
/** Loại khoá phòng (ERoomBlockType): 0 Hỏng tạm thời · 1 Ngừng phục vụ. */
export const ROOM_PLAN_BLOCK_KEYS: Record<number, string> = { 0: 'outOfOrder', 1: 'outOfService' };
/** Lý do phòng nằm ngoài tập cho thuê (ERoomPlanOutOfSetReason). */
export const ROOM_PLAN_OUT_OF_SET_KEYS: Record<number, string> = { 0: 'inactive', 1: 'nonHotelZone' };

/** Mã kết quả / lỗi máy chủ (RoomPlanRules + CMD-01 của MOD-06 — hiện NGUYÊN VĂN câu máy chủ). */
export const ROOM_PLAN_CODES = {
  NoSystemDate: 'NO_SYSTEM_DATE',
  DateOutOfRange: 'DATE_OUT_OF_RANGE',
  RangeInvalid: 'RANGE_INVALID',
  NotFound: 'NOT_FOUND',
  TooManyBookings: 'TOO_MANY_BOOKINGS',
  NoBookingMatch: 'NO_BOOKING_MATCH',
  CellNotBookable: 'CELL_NOT_BOOKABLE',
  RoomLimit: 'ROOM_LIMIT',
  RoomOutOfSet: 'ROOM_OUT_OF_SET',
  Ok: 'OK',
  Dup: 'ERR-DUP',
  State: 'ERR-STATE',
  Busy: 'ERR-BUSY',
  Room: 'ERR-ROOM',
  Limit: 'ERR-LIMIT',
} as const;

// ── Ngữ cảnh / bộ lọc ────────────────────────────────────────────────────────

export interface RoomPlanOptionDTO { id: number; code: string; name: string; guestNumber: number; }
export interface RoomPlanFloorOptionDTO { id: number; zoneId: number; name: string; order: number; }

/** GET GetContext — ngày hệ thống D (trống ⇒ khoá cả màn, R-05-01-3), cận ngày đầu D ± 366, khoảng xem, cỡ trang, chu kỳ tự nạp, danh mục lọc. */
export interface RoomPlanContextDTO {
  systemDate?: string | null;
  defaultFromDate?: string | null;
  minFromDate?: string | null;
  maxFromDate?: string | null;
  allowedDays: number[];
  pageSize: number;
  refreshSeconds: number;
  /** CF-10 — số phòng tối đa của một đơn (chặn chọn phòng thứ CF-10 + 1 trên Lịch — ROOM_LIMIT). */
  maxRoomsPerReservation: number;
  roomTypes: RoomPlanOptionDTO[];
  zones: RoomPlanOptionDTO[];
  floors: RoomPlanFloorOptionDTO[];
}

/** Bộ lọc chung (RoomPlanFilterQuery): rỗng = tất cả. */
export interface RoomPlanFilterQuery {
  roomTypeIds: number[];
  zoneIds: number[];
  floorIds: number[];
  bookingReference?: string | null;
}

/** Truy vấn phòng của MỘT nhóm tầng (RoomPlanRoomsQuery). `baseStatuses` vắng = năm ô nền. */
export interface RoomPlanRoomsQuery extends RoomPlanFilterQuery {
  floorId?: number | null;
  outOfSet: boolean;
  baseStatuses?: number[] | null;
  housekeepingStatuses: number[];
  urgentOnly: boolean;
  fromDate?: string | null;
  days?: number | null;
  pageIndex: number;
  pageSize: number;
}

/** GET GetCalendar (RoomPlanCalendarQuery). */
export interface RoomPlanCalendarQuery { fromDate: string; days: number; roomTypeIds: number[]; }

/** GET SearchRooms (RoomPlanSearchRoomQuery). */
export interface RoomPlanSearchRoomQuery { keyword: string; roomTypeIds: number[]; pageIndex: number; pageSize: number; }

/** GET CheckRooms (RoomPlanRoomCheckQuery). */
export interface RoomPlanRoomCheckQuery { roomIds: number[]; checkInTime: string; checkOutTime: string; }

// ── Ô đếm / nhóm ─────────────────────────────────────────────────────────────

export interface RoomPlanCountsDTO {
  vacant: number; occupied: number; reserved: number; outOfOrder: number; dueOut: number; total: number;
  dirty: number; cleaning: number; clean: number; inspected: number; doNotDisturb: number; urgentClean: number;
}

export interface RoomPlanGroupDTO {
  zoneId: number; zoneCode: string; zoneName: string; floorId: number; floorName: string; floorOrder: number; roomCount: number; bookingMatchCount?: number | null;
}

/** Một dòng `DisplayTotals` của GetSummary: số phòng của MỘT trạng thái hiển thị (0 Hỏng … 8 Không làm phiền; api.yaml, thêm 2026-12-06). */
export interface RoomPlanDisplayCountDTO { displayStatus: number; count: number; }

/** GET GetSummary. `bookingResultCode`: null khi khớp / không lọc (bản mẫu dùng 'OK'). `displayTotals`: ĐÚNG chín dòng; vắng khi máy chủ chạy bản cũ (FE hiện «—», không tự đếm). */
export interface RoomPlanSummaryDTO {
  systemDate: string;
  counts: RoomPlanCountsDTO;
  displayTotals?: RoomPlanDisplayCountDTO[] | null;
  groups: RoomPlanGroupDTO[];
  outOfSetCount: number;
  bookingResultCode?: string | null;
  bookingMessage?: string | null;
}

// ── Phòng / thanh đơn / khoá ─────────────────────────────────────────────────

export interface RoomPlanBarDTO {
  reservationRoomId: number; reservationId: number; status: number; rentalType: number; checkInTime: string; checkOutTime: string;
  bookingReference: string; onlineCode?: string | null; bookingName?: string | null; ordererFullName?: string | null; ordererPhone?: string | null;
  partnerName?: string | null; colorVisitors?: string | null; needsReassign: boolean;
}

export interface RoomPlanBlockSpanDTO {
  blockId: number; type: number; reason: string; startDate: string; plannedEndDate?: string | null; effectiveFrom: string; effectiveTo?: string | null; isOverdue: boolean;
}

export interface RoomPlanRoomDTO {
  id: number; code: string; roomTypeId: number; roomTypeName?: string | null; zoneId: number; floorId: number;
  status: number; displayStatus: number; housekeepingStatus: number; hasHousekeepingNote: boolean; arrivalToday: boolean; urgentClean: boolean; needsReassign: boolean;
  blockType?: number | null; blockReason?: string | null; blockOverdue: boolean; stillOccupiedUntil?: string | null; outOfSetReason?: number | null;
  decidingPartnerName?: string | null; decidingOrdererName?: string | null; advancedNoteNames: string[]; bars: RoomPlanBarDTO[]; blockSpans: RoomPlanBlockSpanDTO[];
}

export interface RoomPlanRoomHitDTO { roomId: number; code: string; zoneId: number; zoneName?: string | null; floorId: number; floorName?: string | null; outOfSet: boolean; pageIndex: number; }

// ── Lịch: công suất + chưa gán phòng ────────────────────────────────────────

export interface RoomPlanDayDTO { date: string; heldRooms: number; totalRooms: number; percent?: number | null; isPast: boolean; }
export interface RoomPlanUnassignedCellDTO { date: string; dayCount: number; hourCount: number; }
export interface RoomPlanUnassignedRowDTO { roomTypeId: number; code: string; name: string; cells: RoomPlanUnassignedCellDTO[]; }

export interface RoomPlanCalendarDTO { systemDate: string; fromDate: string; days: number; occupancy: RoomPlanDayDTO[]; unassigned: RoomPlanUnassignedRowDTO[]; }

// ── Chi tiết phòng (M3) ──────────────────────────────────────────────────────

export interface RoomPlanDetailReservationDTO {
  reservationRoomId: number; reservationId: number; bookingReference: string; partnerName?: string | null; ordererFullName?: string | null;
  status: number; rentalType: number; checkInTime: string; checkOutTime: string; guestNames: string[]; needsReassign: boolean;
}

export interface RoomPlanRoomDetailDTO {
  id: number; code: string; roomTypeName?: string | null; zoneName?: string | null; floorName?: string | null;
  status: number; displayStatus: number; housekeepingStatus: number; housekeepingNote?: string | null; housekeepingUpdatedAt?: string | null;
  arrivalToday: boolean; outOfSetReason?: number | null; advancedNoteNames: string[]; reservations: RoomPlanDetailReservationDTO[]; block?: RoomPlanBlockSpanDTO | null;
}

// ── Hộp tạo đơn (M5) ─────────────────────────────────────────────────────────

/** GET CheckRooms — kết quả kiểm từng phòng (không giữ chỗ). */
export interface RoomPlanRoomCheckDTO {
  roomId: number; code: string; roomTypeId: number; roomTypeName?: string | null; guestNumber: number; bookable: boolean; reasonCode?: string | null; message?: string | null;
}

/** Số khách + giá tay của MỘT phòng trong lệnh K02 (CreateReservationByRoomLine). */
export interface CreateReservationByRoomLine {
  roomId: number;
  adults: number | null;
  useManualPrice: boolean;
  manualPrice: number | null;
  manualPriceReason: string | null;
}

/** POST CreateReservation — thân của CreateReservationByRoomCommand mà hộp tạo đơn gửi (ĐỔI 2026-12-08 — R-05-04-21; không gửi trẻ em / em bé / màu đoàn). */
export interface CreateReservationByRoomCommand {
  partnerGroupId: number | null;
  partnerId: number | null;
  paymentId: number | null;
  bookingStatusId: number | null;
  ordererCustomerId: number | null;
  ordererFullName: string | null;
  ordererPhone: string | null;
  ordererEmail: string | null;
  isVisitors: boolean;
  bookingName: string | null;
  onlineCode: string | null;
  rentalType: number | null;
  checkInTime: string | null;
  checkOutTime: string | null;
  isHold: boolean;
  holdUntil: string | null;
  isBreakfast: boolean;
  note: string | null;
  depositAmount: number | null;
  depositServiceId: number | null;
  depositPaymentRef: string | null;
  roomIds: number[];
  rooms: CreateReservationByRoomLine[];
  requestId: string;
}

/** Kết quả CMD-01 (ReservationSaveResultDTO của MOD-06). */
export interface RoomPlanSaveResultDTO {
  reservationId: number;
  bookingReference: string;
  reservationRoomIds: number[];
  warnings: string[];
  isDuplicate: boolean;
  resultCode: string;
}
