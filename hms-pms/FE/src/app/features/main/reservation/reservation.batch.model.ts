// reservation.batch.model.ts — ĐỢT 4 (A-137) khung lô F-06-11 / F-06-12 / F-06-13: DTO / thân lệnh khớp BE (ReservationBatchService, api.yaml khối đợt 4). KHÔNG HotelId (máy chủ suy từ vai trò).

/** Loại lô (EReservationBatchOperation — số theo BE). */
export const BATCH_OP = { CheckIn: 0, CheckOut: 1, Cancel: 2, NoShow: 3, AddRooms: 4, ChangeCheckOutDate: 5, AutoAssign: 6, ImportGuests: 7 } as const;
export type BatchOp = (typeof BATCH_OP)[keyof typeof BATCH_OP];
/** Khoá i18n theo loại. */
export const BATCH_OP_KEYS: Record<number, string> = { 0: 'checkIn', 1: 'checkOut', 2: 'cancel', 3: 'noShow', 4: 'addRooms', 5: 'changeCheckOut', 6: 'autoAssign', 7: 'importGuests' };
/** Năm loại mở từ phòng-đơn ĐÃ CHỌN ở bảng Danh sách phòng (Thêm nhiều phòng mở bằng nút riêng — R-06-11-1, -18). */
export const BATCH_SELECTION_OPS: BatchOp[] = [BATCH_OP.CheckIn, BATCH_OP.CheckOut, BATCH_OP.Cancel, BATCH_OP.NoShow, BATCH_OP.ChangeCheckOutDate];

/** Mức một dòng xem trước (EReservationBatchRowLevel). */
export const BATCH_LEVEL = { Valid: 0, Warning: 1, Block: 2, Skip: 3 } as const;
/** Kết quả dòng (EBatchItemResult). */
export const BATCH_RESULT = { NotProcessed: 0, Processed: 1, Skipped: 2, Error: 3 } as const;
/** Trạng thái lô (EBatchStatus). */
export const BATCH_STATUS = { AwaitingConfirm: 0, Running: 1, Completed: 2, CompletedWithErrors: 3, StoppedByDayError: 4 } as const;
export const BATCH_STATUS_KEYS: Record<number, string> = { 0: 'awaiting', 1: 'running', 2: 'completed', 3: 'completedWithErrors', 4: 'stoppedByDay' };
/** Chính sách trùng hồ sơ (ECustomerDuplicatePolicy) — KHÔNG có mặc định (R-06-13-14). */
export const DUPLICATE_POLICY = { UseExisting: 0, Hold: 1, ForceCreate: 2 } as const;
export const DUPLICATE_POLICY_KEYS: Record<number, string> = { 0: 'useExisting', 1: 'hold', 2: 'forceCreate' };

export const BATCH_HOLD_CODE = 'HOLD';
export const BATCH_REASON_MAX = 500;
export const BATCH_FEE_MAX = 9_999_999_999_999;
export const BATCH_IMPORT_PAGE_SIZE = 100;
export const BATCH_IMPORT_MAX_BYTES = 2 * 1024 * 1024;

export interface BatchAddRoomLine {
  roomTypeId: number | null; quantity: number | null; checkInTime: string | null; checkOutTime: string | null;
  adults: number | null; childrens: number | null; babies: number | null; isBreakfast: boolean;
}
export interface BatchAssignLine { reservationRoomId: number; roomId: number }
export interface BatchFeeLine { reservationRoomId: number; amount: number }

/** Thân lệnh xem trước / chạy — LUÔN đủ trường (lessons #13). */
export interface BatchPreviewPayload {
  reservationId: number; operationType: number; reservationRoomIds: number[]; addRoomLines: BatchAddRoomLine[]; assignments: BatchAssignLine[];
  newCheckOutDate: string | null; actualCheckOutTime: string | null; actualCheckOutChangeReason: string | null; reason: string | null; fees: BatchFeeLine[];
  /** dev chốt 2026-12-04 (decisions #101): giờ nhận thực tế chung của Check-in lô (null ⇒ giờ máy chủ lúc chạy). */
  actualCheckInTime: string | null;
}
export interface BatchRunPayload extends BatchPreviewPayload { acknowledgedWarnings: boolean; requestId: string }
export interface BatchRetryPayload { batchId: number; acknowledgedWarnings: boolean; requestId: string }
export interface BatchResumePayload { batchId: number; confirmedDate: string; requestId: string }

export interface BatchPreviewRowDTO {
  itemNo: number; reservationRoomId?: number | null; roomCode?: string | null; roomTypeId?: number | null; level: number; code?: string | null; message?: string | null;
  warnings: string[]; feeAmount?: number | null; balance?: number | null;
}
export interface BatchPreviewDTO {
  reservationId: number; bookingReference: string; operationType: number; systemDate?: string | null; hasCancelFeeBinding: boolean; reasonRequired: boolean;
  rows: BatchPreviewRowDTO[]; warnings: string[]; runnableCount: number;
}
export interface BatchItemDTO {
  batchId: number; itemNo: number; reservationRoomId?: number | null; roomCode?: string | null; result: number; resultCode?: string | null; message?: string | null;
  feeAmount?: number | null; customerId?: number | null; holdContent?: string | null;
  /** dev 2026-12-03 (review vệ tinh A — G7): họ tên khách đã gán (lô nhập; không số giấy tờ). */
  customerName?: string | null;
}
export interface BatchResultDTO {
  batchIds: number[]; operationType: number; reservationId: number; status: number; expectedDate?: string | null; currentSystemDate?: string | null;
  processed: number; skipped: number; held: number; errors: number; notProcessed: number; runningElsewhere: boolean; items: BatchItemDTO[]; isDuplicate: boolean; resultCode: string;
}
export interface BatchLogRowDTO {
  batchId: number; operationType: number; status: number; expectedDate?: string | null; createdDate: string; createdUser: number; createdUserName?: string | null; updatedDate?: string | null;
  total: number; processed: number; errors: number;
}

export interface SuggestionRowDTO { reservationRoomId: number; roomTypeId: number; checkInTime: string; checkOutTime: string; roomId: number; roomCode: string; isConnected: boolean }
export interface SuggestionDTO { reservationId: number; systemDate?: string | null; rows: SuggestionRowDTO[]; missingReservationRoomIds: number[]; message?: string | null }

export interface ImportRowDTO {
  rowNo: number; reservationRoomId?: number | null; roomCode?: string | null; roomOrder?: string | null; fullName?: string | null; identificationCard?: string | null;
  level: number; code?: string | null; message?: string | null;
}
export interface ImportPreviewDTO {
  fileKey: string; totalRows: number; validCount: number; warningCount: number; errorCount: number; pageIndex: number; pageSize: number; filteredRows: number; rows: ImportRowDTO[];
}
export interface ImportPreviewPayload { reservationId: number; fileKey: string; pageIndex: number; level: number | null }
export interface ImportApplyPayload { reservationId: number; fileKey: string; duplicatePolicy: number | null; requestId: string }
