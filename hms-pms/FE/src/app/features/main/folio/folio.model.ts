// folio.model.ts — kiểu dữ liệu + hằng của module Folio (MOD-08 · F-08-01, 02, 03, 04, 10, module #31 ĐỢT 1 — A-110; _contracts/modules/Folio/api.yaml). KHÔNG Angular.

/** Cỡ trang danh sách thẻ Folio (R-08-01-3): cố định 10, máy chủ không nhận giá trị khác. */
export const FOLIO_CARD_PAGE_SIZE = 10;

/** Cỡ trang bảng giao dịch (R-08-01-11): mặc định 50, tối đa 100. */
export const FOLIO_ROW_PAGE_SIZE = 50;

/** Tối đa giao dịch một lệnh huỷ / điều chỉnh (R-08-04-4, R-08-02-26). */
export const FOLIO_MAX_SELECTED = 200;

/** Trang 100 = trang HỦY (R-08-01-7): dòng xám, khoá hộp chọn. */
export const FOLIO_CANCELLED_PAGE = 100;

/** Độ dài tối đa lý do / ghi chú của lệnh ghi (R-08-02-*, R-08-04-*). */
export const FOLIO_TEXT_MAX = 500;

/** Lý do giảm giá kiểu Phần trăm tối đa 450 ký tự (R-08-02-44: máy chủ nối thêm chuỗi phần trăm vào lý do). */
export const FOLIO_PERCENT_REASON_MAX = 450;

/** Số tiền tối đa 13 chữ số nguyên đồng (DC-11). */
export const FOLIO_MONEY_MAX = 9_999_999_999_999;

/** Chu kỳ tự làm mới (giây): danh sách Folio · ô tổng hợp; đơn từ 20 phòng-đơn trở lên dùng chu kỳ dài (R-08-01-15, OQ-M08-024). */
export const FOLIO_REFRESH = { list: 20, totals: 5, bigList: 60, bigTotals: 30, bigRooms: 20 } as const;

/** Số ngày hệ thống trễ từ mức này trở lên mới hiện dải cảnh báo (R-08-01-16). */
export const FOLIO_DELAY_WARN_DAYS = 2;

/** Hành động của controller `Folio` ở SSO (script sso-098): mười một quyền (DEV CHỐT 8); KHÔNG Export / Import / Delete. */
export const FOLIO_ROLE_ACTIONS = [
  'Index', 'Detail', 'SavePageInfo', 'ClearPageInfo', 'PostService', 'AdjustPartial', 'PostCompensation', 'PostDiscount', 'PostPayment', 'CancelTransaction', 'Edit',
] as const;

/** Mã kết quả của lệnh ghi (api.yaml / FolioRules). */
export const FOLIO_CODES = {
  Ok: 'OK',
  Dup: 'ERR-DUP',
  State: 'ERR-STATE',
  Busy: 'ERR-BUSY',
  Day: 'ERR-DAY',
  DuplicateRef: 'WARN_DUP_PAYMENTREF',
  NoOpenShift: 'CA_CHUA_MO',
  ShiftPending: 'CA_CHO_DUYET',
  RefundCap: 'REFUND_CAP',
  ReceivableCap: 'RECEIVABLE_CAP',
  CompensationCap: 'COMPENSATION_CAP',
  MaxPageInUse: 'MAX_PAGE_IN_USE',
  AmountZero: 'AMOUNT_ZERO',
  AdjustExceeds: 'ADJUST_EXCEEDS',
} as const;

/** Loại giao dịch thanh toán (EPaymentKind) của hộp thanh toán — ĐÚNG số máy chủ nhận ở `Kind`. */
export const FOLIO_PAYMENT_KIND = { Payment: 0, Deposit: 1, Refund: 2, Receivable: 3 } as const;
export type FolioPaymentKind = (typeof FOLIO_PAYMENT_KIND)[keyof typeof FOLIO_PAYMENT_KIND];

/** Kiểu điều chỉnh một phần (api.yaml: Mode) — tập CỐ ĐỊNH do FE tự cấp (GAP G2, khoá `folioAdjustMode`). */
export const FOLIO_ADJUST_MODES = ['quantity', 'products', 'percent', 'amount'] as const;
export type FolioAdjustMode = (typeof FOLIO_ADJUST_MODES)[number];

/** Loại ngữ cảnh của GetPostContext (`Kind`). */
export type FolioContextKind = 'service' | 'compensation' | 'discount' | 'payment';

/** `ReservationRoom.Status` hiện cho ô lọc Trạng thái phòng của thẻ Folio (EReservationRoomStatus; cùng bảng với Đặt phòng). */
export const FOLIO_ROOM_STATUS_KEYS = ['noShow', 'booked', 'cancel', 'checkin', 'checkout'] as const;

export interface FolioServiceTypeTotalDTO { serviceTypeId: number; serviceTypeName: string; count: number; total: number }

export interface FolioCardDTO { folioKey: number; code: string; roomCode?: string | null; roomStatus?: number | null; balance: number; isClosed: boolean }

export interface FolioPageTabDTO { page: number; balance: number; count: number; hasInfo: boolean }

export interface FolioOverviewDTO {
  reservationId: number; bookingReference: string; bookingName?: string | null; ordererFullName: string; autoMoveToMain: boolean;
  totalBalance: number; totalPaid: number; totalRoom: number; totalCancelFee: number; totalCompensation: number; totalService: number; partnerDebt: number;
  byServiceType: FolioServiceTypeTotalDTO[]; folioTotal: number; folios: FolioCardDTO[]; countZero: number; countNegative: number; countPositive: number;
  selectedFolioKey?: number | null; pages: FolioPageTabDTO[]; maxPage: number; systemDate?: string | null; delayDays: number;
}

export interface FolioTransactionDTO {
  id: number; reservationId: number; useReservationRoomId?: number | null; folioReservationRoomId?: number | null; roomId?: number | null; roomCode?: string | null;
  serviceId: number; serviceName: string; serviceTypeId: number; serviceTypeName: string; bindingCode?: string | null; nature: number; paymentKind?: number | null;
  isCash: boolean; sourceShiftClosed: boolean; isDiscountTrans: boolean; billType: number; page: number; price: number; quantity: number; taxRate: number; serviceRate: number;
  totalDiscount: number; totalFirstTax: number; totalService: number; totalTax: number; total: number; referentId?: number | null; referentType?: number | null;
  dateSystem: string; shiftId?: number | null; paymentRef?: string | null; postMode?: number | null; hasRealCash: boolean; note?: string | null;
  createdDate: string; createdUser: number; createdUserName?: string | null; isCancelled: boolean; canSelect: boolean;
}

export interface FolioItemDTO { id: number; productId: number; productName: string; warehouseId?: number | null; quantity: number; price: number; total: number }

export interface FolioTransactionDetailDTO extends FolioTransactionDTO { items: FolioItemDTO[]; relatedIds: number[]; replacedById?: number | null; folioName: string }

/** Kết quả SearchTransactions: KHÔNG phải phân trang chuẩn — mang cả dòng nhóm theo loại dịch vụ (D3). */
export interface FolioTransactionPageDTO {
  rows: FolioTransactionDTO[]; total: number; pageIndex: number; pageSize: number; groups: FolioServiceTypeTotalDTO[]; discountTotal: number;
}

export interface FolioBillDTO { folioReservationRoomId?: number | null; folioName: string; page: number; revenueTotal: number; paymentTotal: number; balance: number; count: number; hasInfo: boolean }

export interface FolioProductOptionDTO { productId: number; name: string; price: number }

export interface FolioServiceOptionDTO {
  id: number; code: string; name: string; serviceTypeId: number; serviceTypeName: string; price: number; taxRate: number; serviceCharge: number; isNET: boolean;
  billType: number; isAllowEditPrice: boolean; requireRoom: boolean; isCash: boolean; requirePaymentRef: boolean; validFrom?: string | null; validTo?: string | null;
  products: FolioProductOptionDTO[];
}

export interface FolioPostContextDTO {
  systemDate?: string | null; maxPage: number; maxQuantity: number; services: FolioServiceOptionDTO[]; rooms: FolioCardDTO[]; bills: FolioBillDTO[];
  canOpen: boolean; blockedReason?: string | null; compensationServiceId?: number | null; hasNonDefaultPartner: boolean;
}

export interface FolioPageInfoDTO {
  hasRow: boolean; reservationId: number; folioReservationRoomId?: number | null; page: number; receiverName?: string | null; receiverAddress?: string | null;
  receiverTaxCode?: string | null; receiverPhone?: string | null; receiverEmail?: string | null; note?: string | null; version?: string | null; taxCodeWarning?: string | null; isReadOnly: boolean;
}

export interface FolioPageInfoSaveResultDTO { isDuplicate: boolean; resultCode: string; changed: boolean; deleted: boolean; info?: FolioPageInfoDTO | null }

export interface FolioClearResultDTO { deleted: number }

export interface FolioPostResultDTO {
  isDuplicate: boolean; resultCode: string; transactionIds: number[]; cancelledIds: number[]; billBalance: number; dateSystem: string; warnings: string[];
}

export interface FolioSettingDTO { hasRow: boolean; maxPage: number; maxQuantity: number; allowManualHourPrice: boolean; version?: string | null; updatedUser?: number | null; hotelName?: string | null }

export interface FolioSettingSaveResultDTO { isDuplicate: boolean; resultCode: string; changed: boolean; setting?: FolioSettingDTO | null }

/** Một dòng đơn của danh sách chọn đơn (route `folio`) — chỉ các cột cần (ReservationDTO của Đặt phòng). */
export interface FolioReservationRow {
  id: number; bookingReference: string; status: number; ordererFullName: string; bookingName?: string | null; partnerName?: string | null; rentalType: number;
  createdDate: string; createdUser: number; createdUserObject?: unknown;
}

// ── Tham số đọc (khớp từng thuộc tính của Query / Command ở BE) ──
export interface FolioOverviewParams {
  reservationId: number; search?: string | null; roomStatus?: number | null; showZero: boolean; showNegative: boolean; showPositive: boolean; folioKey?: number | null;
  pageIndex: number; pageSize: number;
}

export interface FolioTransactionParams {
  reservationId: number; folioKey: number; page?: number | null; useReservationRoomId?: number | null; serviceId?: number | null; dateFrom?: string | null; dateTo?: string | null;
  pageIndex: number; pageSize: number;
}

// ── Thân lệnh ghi (khớp từng thuộc tính của Command ở BE; LUÔN đủ trường — lessons #13) ──
export interface FolioProductLinePayload { productId: number; quantity: number; price: number | null }

export interface SavePageInfoPayload {
  reservationId: number; folioReservationRoomId: number | null; page: number; receiverName: string | null; receiverAddress: string | null; receiverTaxCode: string | null;
  receiverPhone: string | null; receiverEmail: string | null; note: string | null; expectedUpdatedDate: string | null; requestId: string;
}

export interface ClearPageInfoPayload { reservationId: number; reason: string | null }

export interface PostServicePayload {
  reservationId: number; serviceId: number | null; useReservationRoomId: number | null; folioReservationRoomId: number | null; page: number | null; quantity: number | null; price: number | null;
  priceReason: string | null; discountRate: number | null; discountPrice: number | null; note: string | null; products: FolioProductLinePayload[] | null; expectedDate: string | null; requestId: string;
}

export interface AdjustPartialPayload {
  reservationId: number; transactionIds: number[]; mode: FolioAdjustMode | null; quantity: number | null; percent: number | null; amount: number | null;
  products: FolioProductLinePayload[] | null; reason: string | null; expectedDate: string | null; requestId: string;
}

export interface PostCompensationPayload {
  reservationId: number; useReservationRoomId: number | null; folioReservationRoomId: number | null; page: number | null; amount: number | null; reason: string | null;
  expectedDate: string | null; requestId: string;
}

export interface PostDiscountPayload {
  reservationId: number; serviceId: number | null; useReservationRoomId: number | null; folioReservationRoomId: number | null; page: number | null; isPercent: boolean | null;
  amount: number | null; percent: number | null; reason: string | null; expectedDate: string | null; requestId: string;
}

export interface PostPaymentPayload {
  reservationId: number; kind: FolioPaymentKind; serviceId: number | null; folioReservationRoomId: number | null; page: number | null; amount: number | null;
  paymentRef: string | null; note: string | null; confirmDuplicateRef: boolean; expectedDate: string | null; requestId: string;
}

export interface CancelTransactionPayload {
  reservationId: number; transactionIds: number[]; reason: string | null; realCash: { transactionId: number; hasRealCash: boolean }[]; expectedDate: string | null; requestId: string;
}

export interface SaveSettingPayload { maxPage: number | null; maxQuantity: number | null; allowManualHourPrice: boolean | null; expectedUpdatedDate: string | null; requestId: string }
