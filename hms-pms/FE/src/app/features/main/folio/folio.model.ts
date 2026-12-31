// folio.model.ts — kiểu dữ liệu + hằng của module Folio (MOD-08 · F-08-01, 02, 03, 04, 10 đợt 1 — A-110; F-08-05, 07, 09 + M11 / M12 / M14 đợt 2 — A-111; module #31; _contracts/modules/Folio/api.yaml). KHÔNG Angular.
import type { TimeMarksDTO } from '../reservation/time-marks.util';
import type { ApiResponseData } from '@core/models/app.model';

/** Cỡ trang danh sách thẻ Folio (R-08-01-3): cố định 10, máy chủ không nhận giá trị khác. */
export const FOLIO_CARD_PAGE_SIZE = 10;

/** Đơn có tới ngần này Folio thì cột Folio không cần ô tìm / lọc: mọi thẻ nhìn thấy ngay không phải cuộn, kể cả ở 1366×633 (A-259). */
export const FOLIO_LIST_PLAIN_MAX = 5;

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

/** Hành động của controller `Folio` ở SSO (sso-098 đợt 1 + sso-099 đợt 2 + sso-116 đợt 3): mười quyền đợt 1 (DEV CHỐT 8; «Điều chỉnh một phần» / `AdjustPartial` đã gỡ, dev 2026-12-08) + sáu quyền đợt 2 (A-111 · 5; «Huỷ và ghi lại» đã bỏ, dev 2026-12-11) + hai quyền đợt 3 (A-136: PostRoomCharge, Adjust); KHÔNG Export / Import / Delete. */
export const FOLIO_ROLE_ACTIONS = [
  'Index', 'Detail', 'SavePageInfo', 'ClearPageInfo', 'PostService', 'PostCompensation', 'PostDiscount', 'PostPayment', 'CancelTransaction', 'Edit',
  'MoveTransaction', 'ReceiptView', 'ReceiptPrint', 'CheckoutCondition', 'PostPaymentOnBehalf', 'PostPaymentAllBills',
  'PostRoomCharge', 'Adjust',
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
  /** Huỷ khoản công nợ đối tác làm công nợ SAU huỷ nhỏ hơn 0 (R-08-11-54): FE dịch ra câu có tên dòng (`folio.code.*`). */
  DebtNegativeAfterCancel: 'DEBT_NEGATIVE_AFTER_CANCEL',
  /** Khoản công nợ đã có phiếu thu phân bổ (R-08-11-39): FE dịch ra câu có tên dòng (`folio.code.*`). */
  ReceivableAllocated: 'RECEIVABLE_ALLOCATED',
  AdjustExceeds: 'ADJUST_EXCEEDS',
  AdjustmentPair: 'ADJUSTMENT_PAIR',
} as const;

/** Loại giao dịch thanh toán (EPaymentKind) của hộp thanh toán — ĐÚNG số máy chủ nhận ở `Kind`. */
export const FOLIO_PAYMENT_KIND = { Payment: 0, Deposit: 1, Refund: 2, Receivable: 3 } as const;
export type FolioPaymentKind = (typeof FOLIO_PAYMENT_KIND)[keyof typeof FOLIO_PAYMENT_KIND];

/** Kiểu điều chỉnh một phần (api.yaml: Mode) — tập CỐ ĐỊNH do FE tự cấp (GAP G2, khoá `folioAdjustMode`). */
export const FOLIO_ADJUST_MODES = ['quantity', 'products', 'percent', 'amount'] as const;
export type FolioAdjustMode = (typeof FOLIO_ADJUST_MODES)[number];

/** Loại ngữ cảnh của GetPostContext (`Kind`). */
export type FolioContextKind = 'service' | 'compensation' | 'discount' | 'payment';

/** Kiểu chuyển của `MoveTransaction` (Mode): đổi trang trong cùng Folio hoặc sang Folio khác (api.yaml). */
export type FolioMoveMode = 'page' | 'folio';

/** `EReferentType` Split: phiếu đã chia và dòng đảo của nó (trang Huỷ). */
export const FOLIO_REFERENT_SPLIT = 4;
/** Loại liên kết của giao dịch (`ReferentType`): 2 = dòng điều chỉnh một phần của giao dịch gốc (`ReferentId`). */
export const FOLIO_REFERENT_ADJUST = 2;

/** `ReservationRoom.Status` mà khối «Điều kiện trả phòng» hiện (R-08-09-67): Booked (1) và Checkin (3). */
export const FOLIO_CHECKOUT_STATUSES: readonly number[] = [1, 3];

/** Trần số bill của một lệnh thanh toán các bill còn số dư (R-08-03-28). */
export const FOLIO_MAX_BILLS = 200;

/** `ReservationRoom.Status` hiện cho ô lọc Trạng thái phòng của thẻ Folio (EReservationRoomStatus; cùng bảng với Đặt phòng). */
export const FOLIO_ROOM_STATUS_KEYS = ['noShow', 'booked', 'cancel', 'checkin', 'checkout'] as const;

export interface FolioServiceTypeTotalDTO { serviceTypeId: number; serviceTypeName: string; count: number; total: number }

export interface FolioCardDTO {
  folioKey: number; code: string; roomCode?: string | null; roomStatus?: number | null; balance: number; isClosed: boolean;
  /** Tiền dịch vụ trừ tiền đã trả ĐÍNH phòng (dương = còn thiếu, âm = thu thừa; sổ quỹ chung = 0) — ô «Trả cho phòng» (R-08-03-41). */
  roomDue?: number;
}

export interface FolioPageTabDTO { page: number; balance: number; count: number; hasInfo: boolean }

export interface FolioOverviewDTO {
  billsWithInfoCount: number; reservationId: number; bookingReference: string; bookingName?: string | null; ordererFullName: string; autoMoveToMain: boolean;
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
  /** Huỷ được dù Folio đã đóng sổ (phí huỷ của phòng-đơn Cancel / NoShow trong ngày — R-08-04-8); máy chủ vẫn kiểm lại. */
  canCancelWhenClosed?: boolean;
}

export interface FolioItemDTO { id: number; productId: number; productName: string; warehouseId?: number | null; quantity: number; price: number; total: number; remainingQuantity?: number | null }

export interface FolioTransactionDetailDTO extends FolioTransactionDTO {
  items: FolioItemDTO[]; relatedIds: number[]; replacedById?: number | null; folioName: string; remainingQuantity?: number | null; remainingTotal?: number | null;
  discountRate?: number | null; discountPrice?: number | null;
}

/** Kết quả SearchTransactions: KHÔNG phải phân trang chuẩn — mang cả dòng nhóm theo loại dịch vụ (D3). */
export interface FolioTransactionPageDTO {
  rows: FolioTransactionDTO[]; total: number; pageIndex: number; pageSize: number; groups: FolioServiceTypeTotalDTO[]; discountTotal: number;
}

export interface FolioBillDTO {
  folioReservationRoomId?: number | null; folioName: string; page: number; revenueTotal: number; paymentTotal: number; balance: number; count: number; hasInfo: boolean; isFolioClosed: boolean; hasDeposit: boolean;
  /** Trần HOÀN TIỀN của bill do MÁY CHỦ trả (A-232, R-08-03-13): min(số khách đang thừa, tiền thật đã thu ròng — không công nợ); ≥ 0. Hộp Hoàn tiền dùng đúng số này, KHÔNG tự tính từ `balance`. */
  refundableMax: number;
}

export interface FolioProductOptionDTO {
  productId: number; name: string; price: number;
  /** Tồn ở kho mà dịch vụ bán từ đó; null = sản phẩm không theo dõi kho. */
  stock?: number | null;
  /** Tên đơn vị tính; null = sản phẩm chưa khai đơn vị. */
  unitName?: string | null;
}

/** Dịch vụ doanh thu KHÔNG ghi được ở hộp «Thêm dịch vụ» — hộp chỉ hiện mờ kèm nơi ghi được (dev «2b»); không bao giờ gửi từ hộp này. */
export interface FolioElsewhereServiceDTO {
  id: number; name: string; serviceTypeId: number; serviceTypeName: string; route: 'compensation' | 'roomCharge' | 'cancelFee' | 'discount'; bindingCode?: string | null;
}

export interface FolioServiceOptionDTO {
  id: number; code: string; name: string; serviceTypeId: number; serviceTypeName: string; price: number; taxRate: number; serviceCharge: number; isNET: boolean;
  billType: number; isAllowEditPrice: boolean; requireRoom: boolean; isCash: boolean; requirePaymentRef: boolean; validFrom?: string | null; validTo?: string | null;
  products: FolioProductOptionDTO[];
}

/**
 * Một LOẠI dịch vụ ghi được (v2.8, dev 2026-12-10): gom từ `FolioPostContextDTO.services` theo `serviceTypeId` / `serviceTypeName` — KHÔNG có API riêng, không đổi hợp đồng.
 * Mỗi loại là một nút ở thanh ghi của M1; `count` = số dịch vụ ghi được của loại (quyết định hộp M5 một cột / hai cột).
 */
export interface FolioServiceType { id: number; name: string; count: number }

export interface FolioPostContextDTO {
  systemDate?: string | null; maxPage: number; maxQuantity: number; services: FolioServiceOptionDTO[]; rooms: FolioCardDTO[]; bills: FolioBillDTO[];
  canOpen: boolean; blockedReason?: string | null; compensationServiceId?: number | null; hasNonDefaultPartner: boolean;
  elsewhereServices?: FolioElsewhereServiceDTO[];
}

export interface FolioPageInfoDTO {
  hasRow: boolean; reservationId: number; folioReservationRoomId?: number | null; page: number; receiverName?: string | null; receiverAddress?: string | null;
  receiverTaxCode?: string | null; receiverPhone?: string | null; receiverEmail?: string | null; note?: string | null; version?: string | null; taxCodeWarning?: string | null; isReadOnly: boolean;
}

export interface FolioPageInfoSaveResultDTO { isDuplicate: boolean; resultCode: string; changed: boolean; deleted: boolean; info?: FolioPageInfoDTO | null }

export interface FolioClearResultDTO { deleted: number }

export interface FolioPostResultDTO {
  isDuplicate: boolean; resultCode: string; transactionIds: number[]; cancelledIds: number[]; billBalance: number; dateSystem: string; warnings: string[]; blockedIds: number[]; recomputedTotal?: number | null;
}

export interface FolioSettingDTO { hasRow: boolean; maxPage: number; maxQuantity: number; allowManualHourPrice: boolean; version?: string | null; updatedUser?: number | null; hotelName?: string | null }

export interface FolioSettingSaveResultDTO { isDuplicate: boolean; resultCode: string; changed: boolean; setting?: FolioSettingDTO | null }

/** Một dòng đơn của danh sách chọn đơn (route `folio`) — chỉ các cột cần (ReservationDTO của Đặt phòng). */
export interface FolioReservationRow {
  id: number; bookingReference: string; status: number; ordererFullName: string; bookingName?: string | null; partnerName?: string | null; rentalType: number;
  createdDate: string; createdUser: number; createdUserObject?: unknown;
  /** Tổng số dư các Folio của đơn do `Reservation/SearchPaged` trả: > 0 khách còn nợ · < 0 đang thừa. */
  folioBalance?: number | null;
  ordererPhone?: string | null;
  arrival?: string | null;
  departure?: string | null;
  roomCount?: number;
  guestCount?: number;
  /** Tiền dịch vụ / đã thu (giữ dấu sổ: thu âm) của `Reservation/SearchPaged`. */
  serviceAmount?: number;
  paidAmount?: number;
  isArrivalToday?: boolean;
  isDepartureToday?: boolean;
  /** Ghép thêm từ `Folio/GetOrderSummaries`. */
  roomCodes?: string[];
  unassignedRooms?: number;
  hiddenOwingCount?: number;
  hiddenOwingAmount?: number;
}

/** Một dòng của `GET api/main/Folio/GetOrderSummaries`. */
export interface FolioOrderSummaryDTO { reservationId: number; roomCodes: string[]; unassignedRooms: number; hiddenOwingCount: number; hiddenOwingAmount: number }

/** Một dòng đếm của `GET api/main/Reservation/Count`: `status` = mã lối tắt (null = tất cả). */
export interface FolioShortcutCountDTO {
  status: number | null;
  count: number;
}

// ── Đợt 2: Phiếu thanh toán (M20) · Điều kiện trả phòng (M24) ──
export interface FolioReceiptFolioDTO { folioKey: number; label: string; roomStatus?: number | null; pages: number[] }
export interface FolioReceiptInfoDTO { receiverName?: string | null; receiverAddress?: string | null; receiverTaxCode?: string | null; receiverPhone?: string | null; receiverEmail?: string | null; note?: string | null }
export interface FolioReceiptItemDTO { productName: string; quantity: number; price: number; total: number }
export interface FolioReceiptLineDTO { id: number; dateSystem: string; serviceName: string; quantity: number; price: number; totalDiscount: number; total: number; items: FolioReceiptItemDTO[] }
/** Dòng thanh toán: đúng MỘT trong hai số có giá trị, đều không âm. `isVoid` = dòng «Huỷ …», không có tiền trao tay. */
export interface FolioReceiptPaymentDTO { id: number; dateSystem: string; name: string; amount?: number | null; refundAmount?: number | null; isVoid: boolean }
/** Dòng phần tổng: `key` = mã ở `FolioReceiptTotalKeys` (BE), nhãn `folio.receipt.total.<key>`; số không âm. */
export interface FolioReceiptTotalDTO { key: string; amount: number; strong: boolean }
export interface FolioReceiptSectionDTO { page: number; info?: FolioReceiptInfoDTO | null; lines: FolioReceiptLineDTO[]; payments: FolioReceiptPaymentDTO[]; totals: FolioReceiptTotalDTO[] }
export interface FolioReceiptBodyDTO {
  title: string; disclaimer: string; hotelName: string; bookingReference: string; customerName: string; ordererFullName: string; folioKey: number; roomCode?: string | null;
  checkInTime?: string | null; checkOutTime?: string | null; page?: number | null; isPartial: boolean; printedAt: string; isEmpty: boolean; emptyMessage?: string | null;
  sections: FolioReceiptSectionDTO[]; totals: FolioReceiptTotalDTO[]; serviceFeeAmount: number; taxAmount: number;
}
export interface FolioReceiptDTO { folios: FolioReceiptFolioDTO[]; body?: FolioReceiptBodyDTO | null }
export interface FolioPrintResultDTO { logged: boolean }

export interface FolioGateIssueDTO { code: string; message: string; level: string; folioReservationRoomId?: number | null; page: number; balance: number }
export interface FolioCheckoutConditionDTO {
  applicable: boolean; notApplicableReason?: string | null; gate: string; reservationRoomId: number; roomStatus: number; orderBalance: number; bills: FolioBillDTO[]; roomFeeEnough: boolean;
  moreBillCount?: number; missingNights: string[]; issues: FolioGateIssueDTO[]; hasBlock: boolean; systemDate?: string | null;
}

// ── Tham số đọc (khớp từng thuộc tính của Query / Command ở BE) ──
export interface FolioBillParams { reservationId: number; balanceSign?: string | null; onlyOpenFolios: boolean; pageIndex: number; pageSize: number }

export interface FolioReceiptParams { reservationId: number; folioKey?: number | null; page?: number | null }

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
  discountRate: number | null; discountPrice: number | null; note: string | null; products: FolioProductLinePayload[] | null; expectedDate: string | null; requestId: string;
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
  /** «Trả cho phòng» (R-08-03-41): `ROOM` kèm `payForRoomId` · `DUE_ROOMS` · `NONE`; null = máy chủ giữ cách cũ. */
  payFor: string | null; payForRoomId: number | null;
}

export interface CancelTransactionPayload {
  reservationId: number; transactionIds: number[]; reason: string | null; realCash: { transactionId: number; hasRealCash: boolean }[]; expectedDate: string | null; requestId: string;
}

// ── Đợt 2: thân lệnh ghi (LUÔN đủ trường — lessons #13) ──
/** «Chia cho các phòng» (`SplitPayment`): tách một phiếu thu / đặt cọc sang các bill khác; phần không chia ở lại bill cũ. */
export interface SplitPaymentPayload {
  reservationId: number; transactionId: number;
  /** `useRoomKey` = phòng được TÍNH phần này (R-08-05-38): dùng cho phần ở lại bill đang giữ phiếu. */
  parts: { folioKey: number; page: number; amount: number; useRoomKey?: number }[];
  expectedFolioKey: number; expectedPage: number; expectedDate: string | null; requestId: string;
}

export interface MoveTransactionPayload {
  reservationId: number; transactionIds: number[]; mode: FolioMoveMode; targetPage: number | null; targetFolioKey: number | null; expectedFolioKey: number | null; expectedPage: number | null;
  note: string | null; expectedDate: string | null; requestId: string;
}

export interface ReceiptPrintPayload { reservationId: number; folioKey: number | null; page: number | null }

export interface PostPaymentOnBehalfPayload {
  reservationId: number; serviceId: number | null; folioReservationRoomId: number | null; page: number | null; amount: number | null; paymentRef: string | null; reason: string | null;
  confirmDuplicateRef: boolean; expectedDate: string | null; requestId: string;
  payFor: string | null; payForRoomId: number | null;
}

export interface ExpectedBillPayload { folioReservationRoomId: number | null; page: number; balance: number }

export interface PostPaymentAllBillsPayload {
  reservationId: number; paymentServiceId: number | null; refundServiceId: number | null; paymentRef: string | null; confirmDuplicateRef: boolean; expectedBillBalances: ExpectedBillPayload[];
  expectedDate: string | null; requestId: string;
}

export interface SaveSettingPayload { maxPage: number | null; maxQuantity: number | null; allowManualHourPrice: boolean | null; expectedUpdatedDate: string | null; requestId: string }

// ── Đợt 3 (A-136): tính tiền phòng hàng loạt (F-08-06) · ghi dịch vụ theo số phòng (M7) · điều chỉnh sau Check-out (F-08-08) ──
/** Mã gán của bốn loại tiền phòng hệ thống (R-08-06-4), theo thứ tự liệt kê ở hộp «Tiền phòng». */
export const FOLIO_ROOM_CHARGE_BINDINGS = ['ROOM_DAY', 'ROOM_HOUR', 'EAL_IN', 'EAL_OUT'] as const;
export type FolioRoomChargeBinding = (typeof FOLIO_ROOM_CHARGE_BINDINGS)[number];

/** Mã dòng của lô / xem trước (api.yaml; FolioRules.Dot3). */
export const FOLIO_ROW_CODES = { Valid: 'HOP_LE', Duplicate: 'TRUNG', NoCheckout: 'CHUA_CO_GIO_RA', Reconfirm: 'CAN_XAC_NHAN_LAI', ErrDay: 'ERR-DAY', Blocked: 'ROWS_BLOCKED', NotEligible: 'NOT_ELIGIBLE' } as const;

/** Kết quả một dòng lô (`EBatchItemResult`). */
export const FOLIO_BATCH_RESULT = { NotProcessed: 0, Processed: 1, Skipped: 2, Error: 3 } as const;

/** Trạng thái lô (`EBatchStatus`, SM-09). */
export const FOLIO_BATCH_STATUS = { Running: 1, Completed: 2, CompletedWithErrors: 3, StoppedByDayError: 4 } as const;

/** Trần số dòng của một lần tạo ở phạm vi khách sạn (máy chủ tự chia lô). */
export const FOLIO_BATCH_LINES_MAX = 1000;

/** Mã chống lặp của lô: ≤ 48 ký tự, không «#» (khoá con «mã#k.n» ≤ 64 — DC-08). */
export const FOLIO_BATCH_REQUEST_ID_MAX = 48;

export interface FolioRoomChargeRowDTO {
  reservationRoomId: number; reservationId: number; bookingReference: string; roomCode?: string | null; floorId?: number | null; rentalType: number; folioReservationRoomId?: number | null;
  inTime: string; chargedToTime?: string | null; minutes?: number | null; chargedHours?: number | null; price?: number | null; isNET: boolean; totalTax: number; totalService: number;
  totalFirstTax?: number | null; total?: number | null; priceBasis?: string | null; notice?: string | null; rowCode?: string | null; rowMessage?: string | null; selectable: boolean;
}

export interface FolioRoomChargePreviewDTO {
  bindingCode: string; title: string; systemDate?: string | null; serviceId?: number | null; serviceName?: string | null; notConfiguredMessage?: string | null; taxRate?: number; serviceRate?: number; rows: FolioRoomChargeRowDTO[];
  totalCount: number; countAll: number; countValid: number; countError: number; countDuplicate: number; countViewOnly: number; canCommit: boolean; selection: FolioRoomChargeRowDTO[];
  selectionTotal: number; selectionBatchCount: number; maxRowsPerBatch: number;
  /** ROOM_HOUR / EAL_OUT: phòng-đơn DUY NHẤT còn thiếu giờ ra và mốc mặc định của ô «Giờ ra» (R-08-06-10). */
  checkoutRoomId?: number | null; defaultCheckoutTime?: string | null;
  /** Mốc giờ máy chủ (A-233): cận ô «Giờ ra». */
  timeMarks?: TimeMarksDTO | null;
}

export interface FolioRoomChargeParams {
  bindingCode: string; reservationId?: number | null; reservationRoomId?: number | null; checkoutTime?: string | null; booking?: string | null; rowFilter?: string | null; selectAll?: boolean;
  pageIndex: number; pageSize: number;
}

export interface FolioRoomChargeLinePayload { reservationRoomId: number; expectedTotal: number; expectedPriceBasis: string | null }

export interface PostRoomChargePayload {
  bindingCode: string; reservationId: number | null; checkoutTime: string | null; page: number | null; note: string | null; lines: FolioRoomChargeLinePayload[]; retryOfRequestId: string | null;
  expectedDate: string | null; requestId: string;
}

export interface FolioBatchRowDTO {
  batchNo: number; itemNo: number; inputIndex: number; reservationRoomId: number; reservationId?: number | null; folioReservationRoomId?: number | null; page?: number | null; result: number;
  resultCode?: string | null; message?: string | null; transactionId?: number | null; total?: number | null;
}

export interface FolioBatchResultDTO {
  isDuplicate: boolean; resultCode: string; batchRequestId?: string | null; status: number; expectedDate?: string | null; batchCount: number; rows: FolioBatchRowDTO[];
  countProcessed: number; countSkipped: number; countError: number; countNotProcessed: number; total: number;
}

export interface FolioServiceByRoomLinePayload { roomId: number | null; reservationRoomId: number | null; serviceId: number | null; productId: number | null; quantity: number | null; page: number | null }

export interface PostServiceByRoomPayload {
  preview: boolean; reservationId: number | null; page: number | null; lines: FolioServiceByRoomLinePayload[]; retryOfRequestId: string | null; expectedDate: string | null; requestId: string | null;
}

export type FolioAdjustLineKind = 'edit' | 'add' | 'reverse';

export interface FolioAdjustLinePayload {
  kind: FolioAdjustLineKind; rootId: number | null; mode: FolioAdjustMode | null; quantity: number | null; amount: number | null; percent: number | null; products: FolioProductLinePayload[] | null;
  serviceId: number | null; price: number | null; useReservationRoomId: number | null; hasRealCash: boolean | null; page: number | null;
}

export interface FolioAdjustBalancePayload { page: number | null; kind: number; serviceId: number | null; amount: number | null; paymentRef: string | null }

export interface AdjustAfterPayload {
  preview: boolean; reservationId: number; page: number | null; lines: FolioAdjustLinePayload[]; balances: FolioAdjustBalancePayload[]; reason: string | null; expectedDate: string | null;
  requestId: string | null;
}

export interface FolioAdjustLineDTO {
  kind: string; index: number; rootId?: number | null; serviceId: number; serviceName: string; page: number; quantity: number; price: number; totalFirstTax: number; totalService: number;
  totalTax: number; taxRate?: number; serviceRate?: number; total: number; transactionId?: number | null;
}

export interface FolioAdjustBillDTO { page: number; balanceBefore: number; sum: number; balancingTotal: number; suggestedKind?: number | null; suggestedAmount: number; balanceAfter: number }

export interface FolioAdjustResultDTO {
  isDuplicate: boolean; resultCode: string; eligible: boolean; notEligibleMessage?: string | null; systemDate?: string | null; defaultPage?: number | null; orderBalance: number;
  canUseReceivable: boolean; maxLines: number; lines: FolioAdjustLineDTO[]; bills: FolioAdjustBillDTO[]; transactionIds: number[];
}

/**
 * Lượt nạp ĐẦU của M21 (H6, ui-design.md v2.2 — 2026-12-06): ngữ cảnh dịch vụ doanh thu + dịch vụ phương thức của ba loại dòng cân (0 · 2 · 3) và bản xem trước KHÔNG dòng
 * (điều kiện mở + bill mặc định). M1 nạp TRƯỚC khi mở hộp (`openWhenReady`) ⇒ bị chặn thì chỉ hộp thông báo; được mở thì hộp dùng lại kết quả (`takeReady`), không gọi lần hai.
 * Ngữ cảnh lỗi ⇒ null (hộp vẫn mở, danh sách trống — như trước); `head` = phản hồi nguyên của Adjust chế độ xem trước.
 */
export interface FolioAdjustAfterStart {
  revenue: FolioPostContextDTO | null; payment: FolioPostContextDTO | null; refund: FolioPostContextDTO | null; debt: FolioPostContextDTO | null;
  head: ApiResponseData<FolioAdjustResultDTO>;
}

// ── Khối tóm tắt tiền của hộp chọn dịch vụ (dev 2026-12-03; GET AmountPreview — máy chủ tính bằng CHUNG FolioMath.Compute, FE KHÔNG tính thuế phí) ──
/** Kiểu dòng xem trước: 0 ghi dịch vụ · 1 khoản giảm theo số tiền (SL −1) · 2 giảm giá phần trăm của bill. */
export const FOLIO_AMOUNT_KIND = { charge: 0, reduce: 1, percent: 2 } as const;

/** Tham số GET AmountPreview (khớp FolioAmountPreviewQuery của máy chủ). */
export interface FolioAmountQuery {
  kind: number; serviceId: number | null; bindingCode: string | null; price: number | null; quantity: number | null; discountRate: number | null;
  discountPrice: number | null; products: FolioProductLinePayload[] | null; amount: number | null; percent: number | null; reservationId: number | null; folioReservationRoomId: number | null; page: number | null;
}

/** Kết quả xem trước MỘT dòng (như một dòng bill). ready = false ⇒ số trống, lý do ở message. */
export interface FolioAmountPreviewDTO {
  ready: boolean; message?: string | null; serviceId?: number | null; serviceName?: string | null; isNET: boolean; taxRate: number; serviceRate: number; price?: number | null;
  quantity?: number | null; basis?: number | null; totalDiscount?: number | null; totalFirstTax?: number | null; totalService?: number | null; totalTax?: number | null; total?: number | null;
}
