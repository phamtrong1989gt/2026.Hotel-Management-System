// housekeeping.model.ts — kiểu dữ liệu của module Buồng phòng (MOD-05 · F-05-03, module #30; screens.yaml HousekeepingList / HousekeepingForm / HousekeepingBatchDialog / HousekeepingResumeConfirm).
// Khớp DTO / Command của BE (api.yaml baseRoute api/main/Housekeeping). Module KHÔNG sở hữu bảng: chỉ ba cột buồng phòng của Room là ghi được (R-05-03-3). Không Xuất / Nhập Excel (A-117 mục 5).

/** Cỡ trang mặc định của lưới (DC-14). */
export const HOUSEKEEPING_PAGE_SIZE = 50;

/** Một mục của ô lọc Khu vực / Tầng / Loại phòng (GET SearchZones · SearchFloors · SearchRoomTypes, quyền Housekeeping/Index — decisions #25); `zoneId` chỉ có ở tầng. */
export interface HousekeepingOptionDTO {
  id: number;
  displayName: string;
  zoneId?: number | null;
}

/** Độ dài tối đa của ghi chú buồng phòng SAU khi cắt đầu cuối (R-05-03-7). */
export const HOUSEKEEPING_NOTE_MAX = 500;

/** Số dòng mỗi trang của bảng kết quả lô (UI-05-03-8). */
export const HOUSEKEEPING_RESULT_PAGE = 100;

/** Năm trạng thái buồng phòng (EHousekeepingStatus — R-05-03-4; giá trị mới chỉ thêm ở cuối, R-05-03-34). */
export const HK_DIRTY = 0;
export const HK_CLEANING = 1;
export const HK_CLEAN = 2;
export const HK_INSPECTED = 3;
export const HK_DND = 4;

/** Thứ tự năm nút đổi nhanh (Sơ đồ phòng — R-05-03-14, -40). Thêm giá trị mới PHẢI thêm đồng thời ở đây (R-05-03-34). */
export const HK_QUICK_ORDER: readonly number[] = [HK_DIRTY, HK_CLEANING, HK_CLEAN, HK_INSPECTED, HK_DND];

/** Biểu tượng theo trạng thái (pill ở lưới + nút đổi nhanh) [AI-PROPOSED]. */
export const HK_STATUS_ICONS: Record<number, string> = {
  [HK_DIRTY]: 'report',
  [HK_CLEANING]: 'cleaning_services',
  [HK_CLEAN]: 'check_circle',
  [HK_INSPECTED]: 'verified',
  [HK_DND]: 'do_not_disturb_on',
};

/** Màu pill theo trạng thái (token màu của khung) [AI-PROPOSED]. */
export const HK_STATUS_COLORS: Record<number, string> = {
  [HK_DIRTY]: 'warn',
  [HK_CLEANING]: 'info',
  [HK_CLEAN]: 'success',
  [HK_INSPECTED]: 'primary',
  [HK_DND]: 'muted',
};

/** Kết quả một dòng lô (EBatchItemResult). */
export const BATCH_NOT_PROCESSED = 0;
export const BATCH_PROCESSED = 1;
export const BATCH_SKIPPED = 2;
export const BATCH_ERROR = 3;

/** Trạng thái lô (EBatchStatus — SM-09). */
export const BATCH_RUNNING = 1;
export const BATCH_COMPLETED = 2;
export const BATCH_COMPLETED_WITH_ERRORS = 3;
export const BATCH_STOPPED_BY_DAY = 4;

/** Mã kết quả của máy chủ (F-05-03 «Ngoại lệ & mã lỗi»). */
export const HK_CODE = {
  ok: 'OK',
  noChange: 'NO_CHANGE',
  roomInactive: 'ROOM_INACTIVE',
  errState: 'ERR-STATE',
  errBusy: 'ERR-BUSY',
  errDay: 'ERR-DAY',
  errDup: 'ERR-DUP',
  notFound: 'NOT_FOUND',
  batchStateInvalid: 'BATCH_STATE_INVALID',
  rowFailed: 'ERR-ROW',
  batchRunning: 'BATCH_RUNNING',
  requestIdConflict: 'REQUEST_ID_CONFLICT',
  itemsIncomplete: 'ITEMS_INCOMPLETE',
} as const;

/** Một phòng ở lưới / hộp M1 (HousekeepingRoomDTO). */
export interface HousekeepingRoomDTO {
  id: number;
  code: string;
  zoneId: number;
  zoneName?: string | null;
  floorId: number;
  floorName?: string | null;
  roomTypeId: number;
  roomTypeName?: string | null;
  status: boolean;
  housekeepingStatus: number;
  housekeepingNote?: string | null;
  housekeepingUpdatedAt?: string | Date | null;
  advancedNoteNames?: string[];
}

/** Lệnh cập nhật MỘT phòng (POST Update) — LUÔN gửi đủ trường (lessons #13). */
export class HousekeepingUpdateCommand {
  roomId: number | null = null;
  housekeepingStatus: number | null = null;
  housekeepingNote: string | null = null;
  expectedHousekeepingStatus: number | null = null;
}

/** Lệnh đổi nhanh (POST QuickUpdate). */
export interface HousekeepingQuickUpdateCommand {
  roomId: number;
  housekeepingStatus: number;
  expectedHousekeepingStatus: number;
}

/** Kết quả Update / QuickUpdate. */
export interface HousekeepingUpdateResultDTO {
  roomId: number;
  resultCode: string;
  housekeepingStatus?: number | null;
  housekeepingNote?: string | null;
  housekeepingUpdatedAt?: string | Date | null;
}

/** Ngữ cảnh hộp lô (GET GetContext). */
export interface HousekeepingContextDTO {
  systemDate?: string | Date | null;
  batchSize: number;
  chunkSize: number;
}

/** Một phòng đưa vào lệnh lô: Id, mã và trạng thái đang hiện (giá trị mong đợi — R-05-03-16). */
export interface HousekeepingSelectionDTO {
  roomId: number;
  code: string;
  housekeepingStatus: number;
}

/** Một phòng của lệnh lô. */
export interface HousekeepingBatchItemCommand {
  roomId: number;
  expectedHousekeepingStatus: number;
}

/** Lệnh lô (POST BatchUpdate). */
export interface HousekeepingBatchCommand {
  requestId: string;
  targetStatus: number | null;
  expectedDate: string | null;
  items: HousekeepingBatchItemCommand[];
}

/** Một dòng gửi kèm Thử lại / Tiếp tục. */
export interface HousekeepingBatchRowCommand {
  batchId: number;
  itemNo: number;
  expectedHousekeepingStatus: number | null;
}

/** Lệnh Thử lại dòng lỗi (POST BatchRetry). */
export interface HousekeepingBatchRetryCommand {
  requestId: string;
  batchRequestId: string;
  items: HousekeepingBatchRowCommand[];
}

/** Lệnh Tiếp tục (POST BatchResume). */
export interface HousekeepingBatchResumeCommand {
  requestId: string;
  batchRequestId: string;
  expectedDate: string | null;
  items: HousekeepingBatchRowCommand[];
}

/** Một lô con của bảng kết quả. */
export interface HousekeepingBatchInfoDTO {
  batchNo: number;
  batchId: number;
  status: number;
  expectedDate?: string | Date | null;
  targetStatus: number;
}

/** Một dòng của bảng kết quả lô. */
export interface HousekeepingBatchItemDTO {
  batchNo: number;
  batchId: number;
  itemNo: number;
  roomId: number;
  roomCode: string;
  result: number;
  resultCode?: string | null;
  currentStatus?: number | null;
}

/** Bảng kết quả gộp của một ý định lô. */
export interface HousekeepingBatchResultDTO {
  requestId: string;
  resultCode: string;
  isDuplicate: boolean;
  systemDate?: string | Date | null;
  batches: HousekeepingBatchInfoDTO[];
  items: HousekeepingBatchItemDTO[];
  processedCount: number;
  skippedCount: number;
  errorCount: number;
  notProcessedCount: number;
}

/** Dữ liệu mở hộp lô M3: các phòng đã chọn (Id + mã + trạng thái đang hiện = giá trị mong đợi — R-05-03-16). */
export interface HousekeepingBatchDialogData {
  rooms: HousekeepingSelectionDTO[];
  roleKey: Record<string, string>;
}
