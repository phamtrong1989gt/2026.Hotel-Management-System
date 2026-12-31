// reservation.detail.model.ts — DTO / lệnh của hộp CHI TIẾT ĐƠN thiết kế lại 2026-12-03 (ui-design-detail.md; dev chốt UI-06-01-10…15). Khớp DTO / Command THẬT ở
// BE/Modules/App.Modules.PMS/Application/{DTO,Command} (B1 GetPriceGrid · B2 PreviewRoomPrices / EditRoomPrices · B3 GetMoneySummary · B4 GetTransactions · B5 GetHistory).
// Ngày giờ là chuỗi ISO `yyyy-MM-ddTHH:mm:ss` (một đêm = `…T00:00:00`); enum là SỐ.

/** Mã khoá ô giá / lý do loại đêm — MỘT hàm luật ở máy chủ cho cả lưới và lệnh (ReservationPriceGridRules). */
export const PRICE_LOCK = { None: 'NONE', Posted: 'POSTED', Past: 'PAST', Final: 'FINAL', Hourly: 'HOURLY', NotInStay: 'NOT_IN_STAY' } as const;

/** Loại giao dịch thanh toán (PaymentKind): 0 Thanh toán · 1 Đặt cọc · 2 Hoàn tiền · 3 Công nợ đối tác. */
export const PAYMENT_KIND = { Payment: 0, Deposit: 1, Refund: 2, PartnerDebt: 3 } as const;

/** Loại mục lịch sử (B5 `kinds`). */
export const HISTORY_KINDS = ['LOG', 'MONEY', 'PRICE', 'MOVE', 'BATCH'] as const;
export type HistoryKind = (typeof HISTORY_KINDS)[number];

export interface ReservationPriceGridCellDTO { date: string; price: number; isNET?: boolean | null; isManual: boolean; isPosted: boolean; lockReason: string }

export interface ReservationPriceGridRowDTO {
  reservationRoomId: number; roomId?: number | null; roomCode?: string | null; roomTypeId: number; roomTypeName?: string | null; status: number; rentalType: number;
  checkInTime: string; checkOutTime: string; isDefaultPrice: boolean; hasManualNights: boolean; folioBalance?: number | null;
  /** (#113) «Tiền DV» · «Đã TT» (số dương) · tiền phòng đã ghi của Folio phòng-đơn — như ReservationRoomDTO (cùng nguồn VW-06); null khi chưa đọc được. */
  folioCharges?: number | null; folioPaid?: number | null; folioRoomPosted?: number | null;
  /** Gửi lại NGUYÊN VĂN ở `items[].expectedUpdatedDate` (R-06-04-7 — chặn sửa chồng). */
  updatedDate?: string | null;
  /** NONE · FINAL · HOURLY. */
  rowLockReason: string; editable: boolean; cells: ReservationPriceGridCellDTO[]; rowTotal: number;
}

export interface ReservationPriceGridDayTotalDTO { date: string; total: number }

/** B1 `GetPriceGrid` — cùng bộ lọc / phân trang với `SearchRooms`; `nights` LIÊN TIẾP min→max của trang. */
export interface ReservationPriceGridDTO {
  reservationId: number; systemDate?: string | null; nights: string[]; rows: ReservationPriceGridRowDTO[];
  footerByDate: ReservationPriceGridDayTotalDTO[]; footerTotal: number; total: number; pageIndex: number; pageSize: number;
}

/** Một đêm của lệnh sửa giá: `price` null = tra lại bảng giá (nguồn = bảng giá, bỏ giá tay). */
export interface EditRoomPricesNight { date: string; price: number | null }
/** Một phòng-đơn của lệnh: trạng thái + lần sửa cuối đã đọc (máy chủ từ chối ERR-STATE khi lệch). */
export interface EditRoomPricesItem { reservationRoomId: number; expectedStatus: number | null; expectedUpdatedDate: string | null; nights: EditRoomPricesNight[] }
/** Thân CHUNG của PreviewRoomPrices / EditRoomPrices (EditRoomPricesCommand): lý do ≤ 500 bắt buộc khi Lưu; ngày hệ thống lúc bật Sửa giá; RequestId ≤ 64. */
export interface EditRoomPricesPayload { reservationId: number; items: EditRoomPricesItem[]; reason: string | null; expectedDate: string | null; requestId: string | null }

export interface ReservationRoomPriceChangeDTO {
  reservationRoomId: number; roomCode?: string | null; date: string; oldPrice: number; newPrice: number; oldIsManual: boolean; source: string; isNET?: boolean | null;
}
export interface ReservationRoomPriceExcludedDTO { reservationRoomId: number; roomCode?: string | null; date: string; reason: string; message: string }
export interface ReservationRoomPricesResultDTO {
  reservationId: number; systemDate?: string | null; changes: ReservationRoomPriceChangeDTO[]; excluded: ReservationRoomPriceExcludedDTO[];
  missingRate: ReservationRoomPriceExcludedDTO[]; diff: number; changedNights: number; changedRooms: number; isDuplicate: boolean; resultCode: string;
}

/** B3 `GetMoneySummary/{id}` — ô Tiền của dải đầu (quyền Reservation/Detail — UI-06-01-13). */
export interface ReservationMoneySummaryDTO {
  reservationId: number; roomPlanned: number; roomPosted: number; roomNotPosted: number; hasHourlyRooms: boolean; paidNet: number; depositTotal: number;
  paymentTotal: number; refundTotal: number; partnerDebtTotal: number; balance: number; expectedToCollect: number; systemDate?: string | null;
}

/** Một phòng-đơn của «Việc hôm nay». */
export interface ReservationTodayWorkRoomDTO { reservationRoomId: number; roomCode?: string | null; roomTypeName?: string | null; status: number; statusDateSystem?: string | null; due?: number | null }

/** Một việc của «Việc hôm nay»: `kind` = số của EReservationTodayWork; `required` = còn thì Đóng ngày bị chặn; `sharedFolio` = tiền của việc có cả sổ quỹ chung của đơn (loại 9; loại 0 / 1 khi `closesOrder` và sổ quỹ chung còn nợ).
 * Chỉ loại 0 / 1 (trả phòng): `closesOrder` = các phòng phải trả là những phòng còn mở cuối cùng của đơn; `amount` và `rooms[].due` DƯƠNG = khách còn nợ, ÂM = hết nợ mà còn dư tiền phải hoàn cho khách (`refundable` = hoàn thẳng đúng số đó được); `held` = tiền của khách đơn đang giữ ở bill khác khi việc còn nợ, nằm ở `heldFolioReservationRoomId` (trống = sổ quỹ chung).
 * Chỉ loại 11 (mọi bill đã cân, tiền tính cho phòng còn lệch): `rooms[].due` = số lệch của từng phòng (DƯƠNG = còn thiếu, ÂM = thu thừa), `folioReservationRoomId` = Folio nên mở (trống = sổ quỹ chung), `closesOrder` như loại 0 / 1.
 * Chỉ loại 10 (khai báo lưu trú): `since` = hạn sớm nhất, `late` = đã quá hạn đó, `guestCount` = khách chưa khai báo, `needsRefresh` = có khách chưa có hồ sơ (phải «Làm mới dữ liệu» ở màn Khai báo). */
export interface ReservationTodayWorkItemDTO { kind: number; required: boolean; amount?: number | null; since?: string | null; rooms: ReservationTodayWorkRoomDTO[]; sharedFolio?: boolean; closesOrder?: boolean; refundable?: boolean; held?: number | null; heldFolioReservationRoomId?: number | null; folioReservationRoomId?: number | null; late?: boolean; guestCount?: number; needsRefresh?: boolean }

/** `GetTodayWork/{id}` — nhãn «Hôm nay: n việc» ở đầu hộp (quyền Reservation/Detail — R-06-01-30). `isRelevant` false ⇒ không vẽ nhãn. */
export interface ReservationTodayWorkDTO { reservationId: number; systemDate?: string | null; isRelevant: boolean; items: ReservationTodayWorkItemDTO[] }

export interface ReservationUserRefDTO { id: number; displayName?: string | null }

/** B4 `GetTransactions/{reservationId}` — một giao dịch của đơn (CHỈ XEM), cùng dấu với sổ: dịch vụ (`nature` 0) DƯƠNG, thanh toán (`nature` 1) ÂM; dòng đã huỷ `isCancelled`, trang 100. */
export interface ReservationTransactionDTO {
  id: number; folioKey: number; useReservationRoomId?: number | null; page: number; nature: number; paymentKind?: number | null; serviceName: string; paymentRef?: string | null;
  quantity: number; price: number; discount: number; taxFee: number; taxRate: number; serviceRate: number; total: number; isCancelled: boolean; dateSystem: string; createdDate: string;
  createdUser: number; createdUserObject?: ReservationUserRefDTO | null; note?: string | null;
}
/** Một Folio của đơn: `key` 0 = sổ quỹ chung; còn lại = mã phòng-đơn (trùng số Folio ở màn Folio), kèm số phòng và trạng thái phòng-đơn. */
export interface ReservationFolioDTO { key: number; roomCode?: string | null; status?: number | null }
export interface ReservationTransactionListDTO { reservationId: number; folios: ReservationFolioDTO[]; items: ReservationTransactionDTO[]; truncated: boolean }

export interface ReservationHistoryChangeDTO { field: string; label: string; oldValue?: string | null; newValue?: string | null }
/** B5 — một mục dòng thời gian (máy chủ đã tách câu nhật ký; FE KHÔNG phân tích chuỗi). */
export interface ReservationHistoryItemDTO {
  key: string; at: string; kind: string; action: string; title: string; reservationRoomId?: number | null; roomLabel?: string | null; detail: string;
  changes: ReservationHistoryChangeDTO[]; reason?: string | null; createdUser: number; createdUserObject?: ReservationUserRefDTO | null;
  batchId?: number | null; batchStatus?: number | null; batchTotal?: number | null; batchProcessed?: number | null; batchErrors?: number | null;
}
export interface ReservationHistoryPageDTO { reservationId: number; items: ReservationHistoryItemDTO[]; hasMore: boolean; nextCursor?: string | null; allowedKinds: string[] }
