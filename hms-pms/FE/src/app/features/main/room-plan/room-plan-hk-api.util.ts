// =============================================================================
// room-plan-hk-api.util.ts — HÀM THUẦN đổi KẾT QUẢ CỦA API BUỒNG PHÒNG (module Housekeeping, CHỈ GỌI — decisions #24) sang dòng kết quả `HkRowResult` của phần trình bày `parts/`
// và ngược lại (lệnh Thử lại / Tiếp tục). Không Angular, không mạng; test `scripts/tests/room-plan-hk-api.util.test.mjs`.
//   · Update / QuickUpdate: `UpdateOutcome` (housekeeping.util) ⇒ một dòng (OK ⇒ done · NO_CHANGE / ROOM_INACTIVE ⇒ skipped · ERR-STATE / ERR-BUSY / NOT_FOUND ⇒ error · lỗi chung ⇒ null);
//   · BatchUpdate / BatchRetry / BatchResume: `HousekeepingBatchResultDTO` ⇒ các dòng (Processed ⇒ done · Skipped ⇒ skipped · Error ⇒ error · NotProcessed (ERR-DAY) ⇒ pending);
//   · hoàn tác = QuickUpdate đảo chiều với giá trị mong đợi = giá trị vừa đặt (R-05-03-40).
// =============================================================================

import { BATCH_ERROR, BATCH_NOT_PROCESSED, BATCH_PROCESSED, BATCH_SKIPPED, BATCH_STOPPED_BY_DAY, HK_CODE } from '../housekeeping/housekeeping.model';
import type { HousekeepingBatchItemDTO, HousekeepingBatchResultDTO, HousekeepingBatchRowCommand, HousekeepingQuickUpdateCommand } from '../housekeeping/housekeeping.model';
import { toDateOnly } from '../housekeeping/housekeeping.util';
import type { UpdateOutcome } from '../housekeeping/housekeeping.util';
import type { RoomPlanRoomDetailDTO } from './room-plan.model';
import type { HkErrorCode, HkRowResult, HkSkipReason, RoomPlanHkDetail, RoomPlanHkRoom } from './parts/room-plan-hk.util';

/** Phòng + buồng phòng đang hiện của nó (giá trị mong đợi của lệnh). */
export interface HkRoomRef { id: number; code: string; housekeepingStatus: number; }

/**
 * Hàm làm gì: dòng kết quả MỘT phòng từ kết cục của Update / QuickUpdate.
 * @param room phòng (buồng phòng TRƯỚC khi đổi); @param target giá trị muốn đặt; @param outcome kết cục đã đọc (`readUpdateOutcome`).
 * @returns dòng; null khi lỗi chung (mạng / quyền / máy chủ — nơi gọi khôi phục + báo lỗi). Tác dụng phụ: không.
 */
export function rowOfUpdate(room: HkRoomRef, target: number, outcome: UpdateOutcome): HkRowResult | null {
  const base = { roomId: room.id, code: room.code, from: room.housekeepingStatus };
  switch (outcome.kind) {
    case 'ok': return { ...base, outcome: 'done', skipReason: '', errorCode: '', to: target };
    case 'noChange': return { ...base, outcome: 'skipped', skipReason: 'noChange', errorCode: '', to: outcome.status ?? target };
    case 'inactive': return { ...base, outcome: 'skipped', skipReason: 'outOfSet', errorCode: '', to: room.housekeepingStatus };
    case 'errState': return { ...base, outcome: 'error', skipReason: '', errorCode: 'ERR-STATE', to: outcome.status ?? room.housekeepingStatus };
    case 'busy': return { ...base, outcome: 'error', skipReason: '', errorCode: 'ERR-BUSY', to: room.housekeepingStatus };
    case 'notFound': return { ...base, outcome: 'error', skipReason: '', errorCode: 'NOT_FOUND', to: room.housekeepingStatus };
    default: return null;
  }
}

/**
 * Hàm làm gì: lệnh HOÀN TÁC một lần đổi nhanh = QuickUpdate đảo chiều; giá trị mong đợi = giá trị VỪA ĐẶT (R-05-03-40) — người khác đã đổi tiếp ⇒ máy chủ trả ERR-STATE, không ghi đè.
 * @param roomId mã phòng; @param justSet giá trị vừa đặt; @param original giá trị trước đó (đích của hoàn tác).
 * @returns lệnh QuickUpdate. Tác dụng phụ: không.
 */
export function undoCommand(roomId: number, justSet: number, original: number): HousekeepingQuickUpdateCommand {
  return { roomId, housekeepingStatus: original, expectedHousekeepingStatus: justSet };
}

/** Mã lỗi của dòng lô. ERR-ROW (lỗi bất ngờ của dòng / dòng của lô kẹt) và mọi mã lạ ⇒ ERR-ROW «lỗi khi xử lý, thử lại được» — không được nói «đang đóng ngày». */
function errorCodeOf(code: string | null | undefined): HkErrorCode {
  switch (code) {
    case HK_CODE.errState: return 'ERR-STATE';
    case HK_CODE.errBusy: return 'ERR-BUSY';
    case HK_CODE.notFound: return 'NOT_FOUND';
    case HK_CODE.errDay: return 'ERR-DAY';
    default: return 'ERR-ROW';
  }
}

/** Lý do bỏ qua của dòng lô: ngừng sử dụng · phòng không còn (hoặc không thuộc khu lưu trú) · đã đúng sẵn. */
function skipReasonOf(code: string | null | undefined): HkSkipReason {
  if (code === HK_CODE.roomInactive) return 'outOfSet';
  return code === HK_CODE.notFound ? 'notFound' : 'noChange';
}

/**
 * Hàm làm gì: một dòng của bảng kết quả lô ⇒ dòng kết quả của phần trình bày (giữ Lô + STT để Thử lại / Tiếp tục gửi đúng dòng — R-05-03-19, 21).
 * @param item dòng của máy chủ; @param target buồng phòng đích của lô; @param fromOf buồng phòng của phòng TRƯỚC lô (undefined ⇒ dùng `currentStatus`).
 * @returns dòng kết quả. Tác dụng phụ: không.
 */
export function rowOfBatchItem(item: HousekeepingBatchItemDTO, target: number, fromOf: (roomId: number) => number | undefined): HkRowResult {
  const current = typeof item.currentStatus === 'number' ? item.currentStatus : undefined;
  const from = fromOf(item.roomId) ?? current ?? target;
  const keep = { roomId: item.roomId, code: item.roomCode, batchId: item.batchId, itemNo: item.itemNo, from };
  // Máy chủ dựng bảng với buồng phòng HIỆN TẠI: lệch đích nghĩa là phòng đã đổi sau lần ghi đó.
  const moved = current !== undefined && current !== target;
  switch (item.result) {
    case BATCH_PROCESSED: return { ...keep, outcome: moved ? 'changed' : 'done', skipReason: '', errorCode: '', to: current ?? target };
    case BATCH_SKIPPED: {
      const skipReason = skipReasonOf(item.resultCode);
      if (skipReason === 'noChange' && moved) return { ...keep, outcome: 'changed', skipReason: '', errorCode: '', to: current };
      return { ...keep, outcome: 'skipped', skipReason, errorCode: '', to: current ?? from };
    }
    case BATCH_ERROR: return { ...keep, outcome: 'error', skipReason: '', errorCode: errorCodeOf(item.resultCode), to: current ?? from };
    case BATCH_NOT_PROCESSED: return { ...keep, outcome: 'pending', skipReason: '', errorCode: 'ERR-DAY', to: current ?? from };
    default: return { ...keep, outcome: 'error', skipReason: '', errorCode: 'ERR-ROW', to: current ?? from };
  }
}

/**
 * Hàm làm gì: các dòng kết quả của MỘT bảng kết quả lô (có thể lọc theo mã phòng — Thử lại / Tiếp tục chỉ lấy lại đúng các phòng đã gửi).
 * @param result bảng kết quả của máy chủ; @param target buồng phòng đích; @param fromOf buồng phòng trước lô; @param only chỉ các mã phòng này (vắng = tất cả).
 * @returns dòng theo thứ tự Lô rồi STT (máy chủ đã sắp). Tác dụng phụ: không.
 */
export function rowsOfBatch(result: HousekeepingBatchResultDTO | null | undefined, target: number, fromOf: (roomId: number) => number | undefined, only?: readonly number[]): HkRowResult[] {
  const keep = only ? new Set(only) : null;
  return (result?.items ?? []).filter((x) => !keep || keep.has(x.roomId)).map((x) => rowOfBatchItem(x, target, fromOf));
}

/**
 * Hàm làm gì: dòng gửi kèm Thử lại / Tiếp tục cho các phòng đã chọn — giá trị mong đợi = buồng phòng ĐANG LƯU của dòng (`to`: ERR-STATE đã mang giá trị máy chủ; dòng chưa xử lý mang giá trị cũ).
 * @param rows kết quả hiện có; @param ids mã phòng được gửi. @returns lệnh dòng (bỏ dòng thiếu Lô / STT). Tác dụng phụ: không.
 */
export function rowCommandsOf(rows: readonly HkRowResult[], ids: readonly number[]): HousekeepingBatchRowCommand[] {
  const want = new Set(ids);
  return rows.filter((r) => want.has(r.roomId) && typeof r.batchId === 'number' && typeof r.itemNo === 'number')
    .map((r) => ({ batchId: r.batchId as number, itemNo: r.itemNo as number, expectedHousekeepingStatus: r.to }));
}

/**
 * Hàm làm gì: các thay đổi buồng phòng CẦN PHẢN ÁNH lên dữ liệu đang hiện sau một lần ghi: dòng done ⇒ giá trị đích; ERR-STATE / đã đổi sau đó ⇒ giá trị người khác đặt.
 * @param rows kết quả. @returns cặp (phòng, giá trị mới). Tác dụng phụ: không.
 */
export function changesOf(rows: readonly HkRowResult[]): { roomId: number; value: number }[] {
  return rows.filter((r) => r.outcome === 'done' || r.outcome === 'changed' || (r.outcome === 'error' && r.errorCode === 'ERR-STATE')).map((r) => ({ roomId: r.roomId, value: r.to }));
}

/** Trạng thái đích máy chủ ĐÃ chạy (`batches[].targetStatus`); bảng không kê lô ⇒ đích vừa gửi. */
export function targetOfBatch(result: HousekeepingBatchResultDTO, fallback: number): number {
  const target = result.batches?.[0]?.targetStatus;
  return typeof target === 'number' ? target : fallback;
}

/** Bảng đọc lại giữa lúc lô còn chạy: chỉ giữ dòng ĐÃ có kết quả (hoặc «Chưa xử lý (ERR-DAY)»), dòng đang chạy dở giữ như đang hiện. */
export function finishedItems(result: HousekeepingBatchResultDTO): HousekeepingBatchResultDTO {
  return { ...result, items: (result.items ?? []).filter((x) => x.result !== BATCH_NOT_PROCESSED || x.resultCode === HK_CODE.errDay) };
}

/** Lô dừng vì ngày hệ thống đổi giữa chừng (còn dòng chưa xử lý ERR-DAY ⇒ hiện «Tiếp tục»). */
export function stoppedByDay(rows: readonly HkRowResult[]): boolean {
  return rows.some((r) => r.outcome === 'pending');
}

/**
 * Hàm làm gì: điền mã phòng cho dòng máy chủ trả mã rỗng (phòng không còn) bằng mã đã biết lúc gửi.
 * @param rows kết quả; @param codeOf mã đã biết theo phòng. @returns các dòng. Tác dụng phụ: không.
 */
export function withCodes(rows: readonly HkRowResult[], codeOf: (roomId: number) => string | undefined): HkRowResult[] {
  return rows.map((r) => (r.code ? r : { ...r, code: codeOf(r.roomId) || String(r.roomId) }));
}

/**
 * Hàm làm gì: ngày mong đợi của phần lô đang DỪNG do đổi ngày — «ngày cũ» của hộp xác nhận «Tiếp tục» (R-05-03-21).
 * @param result bảng kết quả. @returns yyyy-MM-dd; null khi không lô nào dừng. Tác dụng phụ: không.
 */
export function stoppedDateOf(result: HousekeepingBatchResultDTO | null | undefined): string | null {
  return toDateOnly(result?.batches?.find((b) => b.status === BATCH_STOPPED_BY_DAY)?.expectedDate);
}

/** Lệnh gửi lại không thành: câu của máy chủ ('' khi lỗi mạng — câu kỹ thuật của HTTP không được hiện) và bảng đã đọc lại (nếu đọc được). */
export interface HkBatchRefusal { serverMessage: string; rows?: HkRowResult[]; }

/** Câu máy chủ của một lỗi gửi lại; '' khi không phải máy chủ từ chối. */
export function refusalText(error: unknown): string {
  return (error as Partial<HkBatchRefusal> | null)?.serverMessage ?? '';
}

/** Câu «Dữ liệu không tồn tại» của máy chủ (`ResponseMessages.NotFound` = `RoomPlanRules.MsgNotFound`). GetRoomDetail từ chối KHÔNG kèm mã nên câu là dấu hiệu duy nhất; test đọc tệp BE để giữ hai bên khớp. */
export const ROOM_PLAN_NOT_FOUND_MESSAGE = 'Dữ liệu không tồn tại';

/**
 * Hàm làm gì: chi tiết buồng phòng cho hộp «kèm ghi chú» từ GetRoomDetail (RoomPlan): phòng đang hiện + trạng thái / nhãn nâng cao mới nhất của máy chủ, ghi chú, «Cập nhật lần cuối».
 * @param room phòng đang hiện trên màn; @param d chi tiết của máy chủ. @returns chi tiết cho hộp. Tác dụng phụ: không.
 */
export function hkDetailOf(room: RoomPlanHkRoom, d: RoomPlanRoomDetailDTO): RoomPlanHkDetail {
  return {
    room: { ...room, status: d.status, displayStatus: d.displayStatus, arrivalToday: d.arrivalToday ?? room.arrivalToday, housekeepingStatus: d.housekeepingStatus, advancedNoteNames: d.advancedNoteNames ?? [], outOfSetReason: d.outOfSetReason ?? null },
    note: d.housekeepingNote ?? '',
    updatedAt: d.housekeepingUpdatedAt ?? null,
  };
}
