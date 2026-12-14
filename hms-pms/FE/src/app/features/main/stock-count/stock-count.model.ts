// stock-count.model.ts — kiểu dữ liệu + hằng số của module Kiểm kê (#39 — MOD-12 F-12-04, F-12-06; api.yaml baseRoute api/main/StockCount). Tên trường = camelCase của DTO máy chủ.
// THEO KHÁCH SẠN (H1, A-83): KHÔNG có HotelId ở lệnh nào. ĐẾM MÙ (DEV CHỐT 1, A-132): `stockHidden` = máy chủ KHÔNG trả tồn sổ / lệch / vượt ngưỡng của dòng.

/** Cỡ trang mặc định (R-12-04-44, R-12-06-31). */
export const STOCK_COUNT_PAGE_SIZE = 50;
/** Cỡ trang được chọn (tối đa 100 — DC-14). */
export const STOCK_COUNT_PAGE_SIZES = [20, 50, 100];
/** Lý do kiểm kê tối đa (R-12-04-5). */
export const STOCK_COUNT_REASON_MAX = 400;
/** Ghi chú dòng tối đa (R-12-04-6). */
export const STOCK_COUNT_NOTE_MAX = 400;
/** Ghi chú duyệt / lý do từ chối tối đa (R-12-06-7, 17). */
export const STOCK_COUNT_RESOLVE_MAX = 500;
/** Số đếm tối đa (R-12-04-15). */
export const STOCK_COUNT_QUANTITY_MAX = 9999999.999;
/** Số chữ số thập phân của số đếm. */
export const STOCK_COUNT_DECIMALS = 3;
/** Ngưỡng CF-21 tối đa (13 chữ số — R-12-06-27). */
export const STOCK_COUNT_THRESHOLD_MAX = 9999999999999;
/** Trần dòng của phiếu = trần một lệnh Xác nhận tồn mới / Duyệt (máy chủ MaxExpectedLines — A-131). */
export const STOCK_COUNT_CONFIRM_MAX = 1000;
/** Số dòng tối đa của một lệnh Lưu nháp (một trang — máy chủ chặn > 100). */
export const STOCK_COUNT_DRAFT_LINES_MAX = 100;

/** `EStockCountStatus` (SM-10; giá trị khớp máy chủ). */
export const STOCK_COUNT_STATUS = { Draft: 0, PendingApproval: 1, Posted: 2, Rejected: 3 } as const;
/** Thứ tự chip M1 (Tất cả · Nháp · Chờ duyệt · Đã ghi · Từ chối — UI-12-04-8). */
export const STOCK_COUNT_LIST_ORDER: readonly number[] = [0, 1, 2, 3];
/** Khoá i18n của trạng thái phiếu. */
export const STOCK_COUNT_STATUS_KEYS: Record<number, string> = { 0: 'draft', 1: 'pending', 2: 'posted', 3: 'rejected' };

/** `EStockCountLineResult` (R-12-04-26…30). */
export const STOCK_COUNT_LINE_RESULT = { NotPosted: 0, Posted: 1, Matched: 2, StockChanged: 3, Skipped: 4 } as const;
/** Khoá i18n của kết quả dòng. */
export const STOCK_COUNT_LINE_RESULT_KEYS: Record<number, string> = { 0: 'notPosted', 1: 'posted', 2: 'matched', 3: 'stockChanged', 4: 'skipped' };

/** Pill Trạng thái phiếu (Nháp xám · Chờ duyệt cam · Đã ghi xanh · Từ chối đỏ — có chữ, UI M1). */
export const STOCK_COUNT_STATUS_PILL = {
  0: { text: 'Nháp', textKey: 'stock-count.statusName.draft', icon: 'edit_note', color: 'muted' as const },
  1: { text: 'Chờ duyệt', textKey: 'stock-count.statusName.pending', icon: 'hourglass_top', color: 'warn' as const },
  2: { text: 'Đã ghi', textKey: 'stock-count.statusName.posted', icon: 'task_alt', color: 'success' as const },
  3: { text: 'Từ chối', textKey: 'stock-count.statusName.rejected', icon: 'block', color: 'error' as const },
};

/** Quyền của controller StockCount (sso-113) — FAIL-CLOSED (RD-75). `StockSetting/Edit` kiểm riêng (controller khác). */
export const STOCK_COUNT_ROLE_ACTIONS = ['Index', 'Detail', 'Create', 'Edit', 'Post', 'Delete', 'Approve', 'Reject'] as const;
/** Controller ẨN của ngưỡng CF-21 (DEV CHỐT 6). */
export const STOCK_SETTING_CONTROLLER = 'StockSetting';

/** Mã kết quả máy chủ trả (StockCountRules / CommandRequestGuard / StockTransferRules). */
export const STOCK_COUNT_RESULT = {
  Ok: 'OK', Dup: 'ERR-DUP', State: 'ERR-STATE', Day: 'ERR-DAY', Busy: 'ERR-BUSY', Input: 'ERR-INPUT', NoDate: 'NO_SYSTEM_DATE', NotFound: 'NOT_FOUND',
  CountInvalid: 'COUNT_INVALID', SubmitAfterDay: 'SUBMIT_AFTER_DAY', ApproveAfterDay: 'APPROVE_AFTER_DAY',
} as const;

export interface MinUserRef { id: number; userName?: string; displayName?: string }

/** Một dòng M1 (StockCountDTO). */
export interface StockCountDTO {
  id: number;
  countDate: string;
  warehouseId: number;
  warehouseName: string;
  warehouseActive: boolean;
  status: number;
  reason: string;
  lineCount: number;
  diffLineCount: number | null;
  isOverdue: boolean;
  thresholdAtSubmit: number | null;
  createdDate: string;
  createdUser: number;
  createdUserObject?: MinUserRef | null;
  submittedUser: number | null;
  submittedUserObject?: MinUserRef | null;
  submittedDate: string | null;
  resolvedUser: number | null;
  resolvedUserObject?: MinUserRef | null;
  resolvedDate: string | null;
  resolveNote: string | null;
  updatedDate: string | null;
  updatedUser: number | null;
}

/** Đầu phiếu M3 / M5 (StockCountDetailDTO). */
export interface StockCountDetailDTO extends StockCountDTO {
  pendingLineCount: number;
  missingCountLineCount: number;
  stockChangedLineCount: number;
  doneLineCount: number;
  systemDate: string | null;
  canResolve: boolean;
  resolveBlockedMessage: string | null;
  currentThreshold: number | null;
  /** Số dòng có lệch đang hiện ở màn xem (R-12-06-36; null = phiếu Nháp). */
  viewDiffLineCount: number | null;
  /** Số dòng vượt ngưỡng (null = phiếu Nháp). */
  overThresholdLineCount: number | null;
}

/** Một dòng lưới M3 / M5 (StockCountLineDTO). */
export interface StockCountLineDTO {
  id: number;
  stockCountId: number;
  productId: number;
  productCode: string;
  productName: string;
  unitName: string;
  expectedStock: number | null;
  countedQuantity: number | null;
  unitPrice: number | null;
  result: number;
  stockAtPosting: number | null;
  difference: number | null;
  stockMovementId: number | null;
  resultMessage: string | null;
  note: string | null;
  stockHidden: boolean;
  expectedDifference: number | null;
  differenceValue: number | null;
  overThreshold: boolean | null;
  currentStock: number | null;
  currentDifference: number | null;
  currentDifferenceValue: number | null;
  stockDiffers: boolean;
  updatedDate: string | null;
}

export interface StockCountWarehouseDTO { id: number; code: string; name: string; isActive: boolean; isMain: boolean }

/** Ngữ cảnh (GetFormContext). */
export interface StockCountFormContextDTO {
  systemDate: string | null;
  warehouses: StockCountWarehouseDTO[];
  threshold: number | null;
  useThreshold: boolean;
  userId: number;
}

export interface StockCountProductOptionDTO { id: number; code: string; name: string; displayName: string; unitName: string }

/** Kết quả / lỗi của một dòng trong lệnh ghi. */
export interface StockCountLineResultDTO {
  lineId: number;
  productId: number;
  productName?: string | null;
  result: number;
  stockAtPosting: number | null;
  difference: number | null;
  stockMovementId: number | null;
  message: string | null;
}

/** Kết quả mọi lệnh ghi phiếu (StockCountSaveResultDTO). */
export interface StockCountSaveResultDTO {
  id: number;
  status: number | null;
  updatedDate: string | null;
  isDuplicate?: boolean;
  resultCode?: string;
  systemDate?: string | null;
  movedToPending?: boolean;
  addedCount?: number;
  postedCount?: number;
  matchedCount?: number;
  stockChangedCount?: number;
  skippedCount?: number;
  notPostedCount?: number;
  lines?: StockCountLineResultDTO[];
}

/** Phần chung của lệnh so sánh-rồi-ghi (R-12-04-35). */
export interface StockCountStatePayload {
  id: number;
  expectedStatus: number;
  expectedUpdatedDate: string | null;
  requestId: string;
}

export interface StockCountDraftLinePayload { lineId: number; countedQuantity: number | null; note: string | null }
export interface StockCountExpectedStockPayload { lineId: number; expectedStock: number }

export interface CreateStockCountPayload {
  warehouseId: number | null;
  reason: string;
  productId: number | null;
  expectedDate: string | null;
  requestId: string;
}

export interface SaveStockCountDraftPayload extends StockCountStatePayload { lines: StockCountDraftLinePayload[] }
export interface AddStockCountLinePayload extends StockCountStatePayload { productId: number | null }
export interface RemoveStockCountLinePayload extends StockCountStatePayload { lineId: number }
export interface PostStockCountPayload extends StockCountStatePayload { expectedDate: string | null; lines: StockCountExpectedStockPayload[] }
export interface ApproveStockCountPayload extends PostStockCountPayload { note: string }
export interface RejectStockCountPayload extends StockCountStatePayload { expectedDate: string | null; note: string }
export interface SetStockCountThresholdPayload { useThreshold: boolean; threshold: number | null; requestId: string }

export interface StockCountSettingResultDTO { threshold: number | null; reminder: string | null; isDuplicate?: boolean; resultCode?: string }

/** Dữ liệu mở hộp lập phiếu từ màn tồn kho #38 (R-12-04-8). */
export interface StockCountPrefill { productId: number | null; warehouseId: number | null }
