// reservation.batch.util.ts — HÀM THUẦN của khung lô ĐỢT 4 (A-137; F-06-11 / 12 / 13): chọn phòng-đơn (≤ CF-10), nút lô theo quyền (fail-closed: quyền Chạy lô + Xem trước + quyền lệnh
// đơn lẻ gốc — R-06-11-6), thân lệnh LUÔN đủ trường (lessons #13), khoá nút Xác nhận (cảnh báo chưa đọc, lý do, mọi dòng chặn — R-06-11-23), phí huỷ (R-06-11-15), Thử lại / Tiếp tục,
// trùng phòng gợi ý (F-06-12), chính sách trùng bắt buộc (R-06-13-14). Không gọi API, không Angular — test node `scripts/tests/reservation-batch.test.mjs`.
import { RESERVATION_STATUS } from './reservation.model';
import {
  BATCH_FEE_MAX, BATCH_HOLD_CODE, BATCH_LEVEL, BATCH_OP, BATCH_REASON_MAX, BATCH_RESULT, BATCH_STATUS, BatchAddRoomLine, BatchAssignLine, BatchFeeLine, BatchItemDTO, BatchOp,
  BatchPreviewDTO, BatchPreviewPayload, BatchResultDTO, BatchRunPayload, ImportPreviewDTO,
} from './reservation.batch.model';

type RoomLike = { id: number; status: number; roomId?: number | null };

/** Quyền lệnh đơn lẻ gốc của từng loại lô (R-06-11-6, R-06-12-24, R-06-13-28). */
export const BATCH_ROW_ACTION: Record<number, string> = {
  [BATCH_OP.CheckIn]: 'CheckIn', [BATCH_OP.CheckOut]: 'CheckOut', [BATCH_OP.Cancel]: 'Cancel', [BATCH_OP.NoShow]: 'NoShow',
  [BATCH_OP.AddRooms]: 'AddRoom', [BATCH_OP.ChangeCheckOutDate]: 'EditRoom', [BATCH_OP.AutoAssign]: 'AssignRoom', [BATCH_OP.ImportGuests]: 'ManageGuest',
};

/** Phòng-đơn chọn được cho lô: đơn không chỉ đọc và phòng-đơn Booked / Checkin (nhóm Cuối không vào lô — F-06-11 «Tiền điều kiện»). */
export function selectableRoom(room: Pick<RoomLike, 'status'>, readOnly: boolean): boolean {
  return !readOnly && (room.status === RESERVATION_STATUS.Booked || room.status === RESERVATION_STATUS.Checkin);
}

/** Bật / tắt chọn MỘT phòng-đơn; vượt CF-10 ⇒ KHÔNG thêm, trả `limit` (ERR-LIMIT — R-06-11-4). */
export function toggleSelection(selected: ReadonlySet<number>, id: number, max: number): { selected: Set<number>; error: 'limit' | null } {
  const next = new Set(selected);
  if (next.has(id)) {
    next.delete(id);
    return { selected: next, error: null };
  }
  if (next.size >= Math.max(1, max)) return { selected: next, error: 'limit' };
  next.add(id);
  return { selected: next, error: null };
}

/**
 * Ô «chọn tất cả» ở tiêu đề cột tick (#121 — dev CHỐT 2026-12-09): phạm vi = phòng-đơn CHỌN ĐƯỢC của TRANG đang xem (`pageIds`). `shown` = có phòng chọn được · `all` = đã chọn đủ cả trang ·
 * `some` = mới chọn một phần (ô «một phần»). Phòng đã chọn ở trang khác không tính. Hàm THUẦN.
 */
export function pageSelectionState(pageIds: readonly number[], selected: ReadonlySet<number>): { shown: boolean; all: boolean; some: boolean } {
  const picked = pageIds.filter((id) => selected.has(id)).length;
  return { shown: pageIds.length > 0, all: pageIds.length > 0 && picked === pageIds.length, some: picked > 0 && picked < pageIds.length };
}

/**
 * Bật / tắt cả trang (#121): bật = thêm theo thứ tự dòng cho tới trần CF-10, còn phòng không vào được ⇒ `limit` (cùng câu ERR-LIMIT của chọn từng phòng); tắt = bỏ ĐÚNG phòng của trang này,
 * GIỮ phòng đã chọn ở trang khác. Hàm THUẦN (không sửa tập truyền vào).
 */
export function togglePageSelection(selected: ReadonlySet<number>, pageIds: readonly number[], on: boolean, max: number): { selected: Set<number>; error: 'limit' | null } {
  let next = new Set(selected);
  let error: 'limit' | null = null;
  for (const id of pageIds) {
    if (next.has(id) === on) continue;
    const step = toggleSelection(next, id, max);
    next = step.selected;
    error = step.error ?? error;
  }
  return { selected: next, error };
}

/** Phòng-đơn đã chọn hợp lệ cho loại lô (theo trạng thái đầu vào — R-06-11-1 bảng loại); máy chủ vẫn xếp Bỏ qua / Chặn từng dòng. */
export function eligibleIds(op: BatchOp, rooms: readonly RoomLike[], selected: ReadonlySet<number>): number[] {
  const want = (s: number) => op === BATCH_OP.CheckOut ? s === RESERVATION_STATUS.Checkin
    : op === BATCH_OP.ChangeCheckOutDate ? s === RESERVATION_STATUS.Booked || s === RESERVATION_STATUS.Checkin
    : s === RESERVATION_STATUS.Booked;
  return rooms.filter((r) => selected.has(r.id) && want(r.status)).map((r) => r.id).sort((a, b) => a - b);
}

/**
 * Nút lô hiện khi: đơn không chỉ đọc, có quyền Xem trước + Chạy lô (BatchPreview, BatchRun) VÀ quyền lệnh đơn lẻ gốc (R-06-11-6). Thiếu một khoá ⇒ ẩn (fail-closed).
 * `has` = hàm kiểm quyền theo tên action (khoá chưa seed ⇒ false).
 */
export function batchOpAllowed(op: BatchOp, readOnly: boolean, has: (action: string) => boolean): boolean {
  if (readOnly) return false;
  if (op === BATCH_OP.ImportGuests) return has('ImportGuestsPreview') && has('ImportGuestsApply') && has('ManageGuest');
  if (op === BATCH_OP.AutoAssign) return has('SuggestRooms') && has('BatchRun') && has('AssignRoom');
  return has('BatchPreview') && has('BatchRun') && has(BATCH_ROW_ACTION[op]);
}

/** Lý do chung (trim; trống ⇒ null). */
export function cleanReason(value: unknown): string | null {
  const text = typeof value === 'string' ? value.trim() : '';
  return text.length === 0 ? null : text;
}

/** Ngày `yyyy-MM-dd` từ chuỗi ngày / ngày-giờ (phần ngày, không đổi múi). */
export function dayPart(value: string | null | undefined): string | null {
  return typeof value === 'string' && /^\d{4}-\d{2}-\d{2}/.test(value) ? value.slice(0, 10) : null;
}

/** Phí huỷ hợp lệ: số nguyên đồng 0..9.999.999.999.999 (R-06-11-15). */
export function feeValid(amount: unknown): boolean {
  return typeof amount === 'number' && Number.isInteger(amount) && amount >= 0 && amount <= BATCH_FEE_MAX;
}

/**
 * Một lần gõ ô Phí huỷ (ô tiền của lõi): có lỗi ô (vd `moneyInput` khi chuỗi xấu — mô hình null) hoặc số sai ⇒ `bad` (GIỮ phí đã nhập trước, khoá Chạy — lessons #18);
 * ô trống ⇒ `blank` (bỏ phí dòng); số đúng ⇒ `ok` kèm giá trị.
 */
export function feeInputState(value: unknown, errors: Record<string, unknown> | null | undefined): { kind: 'bad' | 'blank' | 'ok'; value: number | null } {
  if (errors && Object.keys(errors).length > 0) return { kind: 'bad', value: null };
  if (value === null || value === undefined || value === '') return { kind: 'blank', value: null };
  return feeValid(value) ? { kind: 'ok', value: value as number } : { kind: 'bad', value: null };
}

/** «Áp một số cho mọi dòng»: mọi dòng chạy được (Hợp lệ / Cảnh báo) có phòng-đơn nhận cùng phí; số sai ⇒ giữ nguyên. */
export function applyFeeToAll(preview: Pick<BatchPreviewDTO, 'rows'> | null, amount: number, current: Record<number, number>): Record<number, number> {
  if (!preview || !feeValid(amount)) return { ...current };
  const next = { ...current };
  for (const row of preview.rows) if (row.reservationRoomId && (row.level === BATCH_LEVEL.Valid || row.level === BATCH_LEVEL.Warning)) next[row.reservationRoomId] = amount;
  return next;
}

/** Danh sách phí gửi máy chủ (chỉ phí > 0 hợp lệ; 0 = không ghi phí). */
export function feeLines(fees: Record<number, number>): BatchFeeLine[] {
  return Object.entries(fees).map(([id, amount]) => ({ reservationRoomId: Number(id), amount })).filter((x) => feeValid(x.amount) && x.amount > 0).sort((a, b) => a.reservationRoomId - b.reservationRoomId);
}

export interface BatchParams {
  reservationRoomIds?: number[]; addRoomLines?: BatchAddRoomLine[]; assignments?: BatchAssignLine[]; newCheckOutDate?: string | null; actualCheckOutTime?: string | null;
  actualCheckInTime?: string | null; actualCheckOutChangeReason?: unknown; reason?: unknown; fees?: Record<number, number>;
}

/** Thân lệnh xem trước — đủ MỌI trường, trường không dùng của loại gửi rỗng / null (lessons #13). */
export function buildPreview(reservationId: number, op: BatchOp, p: BatchParams): BatchPreviewPayload {
  return {
    reservationId, operationType: op,
    reservationRoomIds: [...(p.reservationRoomIds ?? [])].sort((a, b) => a - b),
    addRoomLines: op === BATCH_OP.AddRooms ? (p.addRoomLines ?? []).map((l) => ({ ...l })) : [],
    assignments: op === BATCH_OP.AutoAssign ? [...(p.assignments ?? [])].sort((a, b) => a.reservationRoomId - b.reservationRoomId) : [],
    newCheckOutDate: op === BATCH_OP.ChangeCheckOutDate ? dayPart(p.newCheckOutDate ?? null) : null,
    actualCheckOutTime: op === BATCH_OP.CheckOut ? p.actualCheckOutTime ?? null : null,
    actualCheckInTime: op === BATCH_OP.CheckIn ? p.actualCheckInTime ?? null : null,   // dev chốt 2026-12-04 (decisions #101): giờ nhận thực tế chung
    actualCheckOutChangeReason: op === BATCH_OP.CheckOut ? cleanReason(p.actualCheckOutChangeReason) : null,
    reason: cleanReason(p.reason),
    fees: op === BATCH_OP.Cancel || op === BATCH_OP.NoShow ? feeLines(p.fees ?? {}) : [],
  };
}

/** Thân lệnh Chạy = thân xem trước + đã xác nhận cảnh báo + RequestId của ý định. */
export function buildRun(preview: BatchPreviewPayload, acknowledged: boolean, requestId: string): BatchRunPayload {
  return { ...preview, acknowledgedWarnings: acknowledged, requestId };
}

/**
 * Ô tham số làm CŨ bản xem trước (đổi ⇒ phải xem trước lại). LÝ DO không nằm đây (review R4 A-146): lý do không đổi dòng / mức của xem trước — máy chủ kiểm lý do lại khi Chạy
 * (R-06-11-13) — nên gõ / sửa lý do ở bước Xem trước KHÔNG bắt xem trước lại; thân Chạy lấy lý do HIỆN TẠI (`runPayloadOf`).
 */
export const BATCH_STALE_FIELDS = ['actualCheckOutTime', 'actualCheckOutChangeReason', 'newCheckOutDate', 'actualCheckInTime'] as const;

/** Thân lệnh Chạy từ thân đã xem trước: lý do = lý do ĐANG nhập (không phải lúc xem trước), phí = phí đang nhập (rỗng khi không có cột phí), + xác nhận cảnh báo + RequestId. */
export function runPayloadOf(preview: BatchPreviewPayload, reason: unknown, fees: BatchFeeLine[], acknowledged: boolean, requestId: string): BatchRunPayload {
  return buildRun({ ...preview, reason: cleanReason(reason), fees }, acknowledged, requestId);
}

/**
 * Lý do khoá nút «Xác nhận và chạy» (null = mở): chưa xem trước · mọi dòng bị chặn / bỏ qua · còn cảnh báo chưa tích «Tôi đã đọc» · lý do bắt buộc mà trống · lý do quá 500 · đang xử lý (R-06-11-23, -13).
 * `stale` = tham số đổi sau lần xem trước ⇒ phải xem trước lại.
 */
export function runBlockKey(preview: BatchPreviewDTO | null, stale: boolean, acknowledged: boolean, reason: unknown, busy: boolean):
  'busy' | 'noPreview' | 'stale' | 'allBlocked' | 'ack' | 'reason' | 'reasonLong' | null {
  if (busy) return 'busy';
  if (!preview) return 'noPreview';
  if (stale) return 'stale';
  if (preview.runnableCount <= 0) return 'allBlocked';
  if (preview.warnings.length > 0 && !acknowledged) return 'ack';
  const text = cleanReason(reason);
  if (preview.reasonRequired && !text) return 'reason';
  if (text && text.length > BATCH_REASON_MAX) return 'reasonLong';
  return null;
}

/** Thử lại được: lô Hoàn tất có lỗi, còn dòng Lỗi, không đang chạy ở phiên khác. */
export function retryAllowed(result: Pick<BatchResultDTO, 'status' | 'errors' | 'runningElsewhere'> | null): boolean {
  return !!result && !result.runningElsewhere && result.status === BATCH_STATUS.CompletedWithErrors && result.errors > 0;
}

/**
 * Tiếp tục được: lô Dừng do ERR-DAY (R-06-11-29) HOẶC lô kẹt Đang chạy (phiên chạy bị bỏ dở — máy chủ chỉ chạy khi «nhận» được lô; review #28 đợt 4 major 4), và biết ngày hệ thống hiện tại để xác nhận.
 */
export function resumeAllowed(result: Pick<BatchResultDTO, 'status' | 'currentSystemDate'> | null): boolean {
  return !!result && (result.status === BATCH_STATUS.StoppedByDayError || result.status === BATCH_STATUS.Running) && !!dayPart(result.currentSystemDate ?? null);
}

/** Nhãn kết quả một dòng: HOLD tách «Chờ quyết định» khỏi Bỏ qua (R-06-11-28); Chưa xử lý mang ERR-DAY ⇒ «Chưa xử lý (ERR-DAY)». */
export function itemKey(item: Pick<BatchItemDTO, 'result' | 'resultCode'>): 'processed' | 'skipped' | 'held' | 'error' | 'notProcessed' | 'dayStopped' {
  if (item.result === BATCH_RESULT.Processed) return 'processed';
  if (item.result === BATCH_RESULT.Skipped) return item.resultCode === BATCH_HOLD_CODE ? 'held' : 'skipped';
  if (item.result === BATCH_RESULT.Error) return 'error';
  return item.resultCode === 'ERR-DAY' ? 'dayStopped' : 'notProcessed';
}

/** Kết quả máy chủ trả có đúng là lô của ý định đang làm (loại + đơn) — điều kiện ERR-DUP được coi là thành công (lessons #22). */
export function resultMatches(result: Pick<BatchResultDTO, 'operationType' | 'reservationId'> | null, op: BatchOp, reservationId: number): boolean {
  return !!result && result.operationType === op && result.reservationId === reservationId;
}

/** Phòng bị chọn cho HAI dòng gợi ý trở lên (F-06-12 ROOM_DUPLICATE) — khoá Áp dụng tới khi sửa. */
export function duplicateRooms(lines: readonly { roomId: number | null | undefined }[]): Set<number> {
  const seen = new Set<number>();
  const dup = new Set<number>();
  for (const l of lines) {
    if (!l.roomId) continue;
    if (seen.has(l.roomId)) dup.add(l.roomId);
    seen.add(l.roomId);
  }
  return dup;
}

/** Nhãn «thông nhau» của dòng gợi ý SAU khi sửa tay: tính lại theo phòng đang chọn (R-06-12-11) — phòng đó có phòng thông nhau trống (cờ của GetEmptyRooms); không còn ⇒ bỏ nhãn. */
export function connectedAfterEdit(roomId: number, options: readonly { roomId: number; isConnected: boolean }[]): boolean {
  return options.find((o) => o.roomId === roomId)?.isConnected ?? false;
}

/** Dòng gợi ý gửi áp dụng: chỉ dòng được chọn VÀ có phòng. */
export function assignmentsOf(lines: readonly { reservationRoomId: number; roomId: number | null; checked: boolean }[]): BatchAssignLine[] {
  return lines.filter((l) => l.checked && !!l.roomId).map((l) => ({ reservationRoomId: l.reservationRoomId, roomId: l.roomId as number }));
}

/** Lý do khoá nút Áp dụng nhập khách: chưa có tệp · không dòng hợp lệ / cảnh báo · chưa chọn chính sách trùng (bắt buộc, KHÔNG mặc định — R-06-13-14). */
export function importApplyBlock(preview: Pick<ImportPreviewDTO, 'fileKey' | 'validCount' | 'warningCount'> | null, policy: number | null | undefined, busy: boolean): 'busy' | 'noFile' | 'noRows' | 'policy' | null {
  if (busy) return 'busy';
  if (!preview?.fileKey) return 'noFile';
  if (preview.validCount + preview.warningCount <= 0) return 'noRows';
  if (policy === null || policy === undefined) return 'policy';
  return null;
}

/** Tệp chọn được: đuôi .csv / .xlsx và ≤ 2 MB (máy chủ kiểm lại mẫu cả tệp — R-06-13-4). */
export function importFileIssue(name: string, size: number, maxBytes: number): 'type' | 'size' | null {
  const lower = (name || '').toLowerCase();
  if (!lower.endsWith('.csv') && !lower.endsWith('.xlsx')) return 'type';
  return size > maxBytes ? 'size' : null;
}

/** Ô của một dòng «Thêm nhiều phòng» (R-06-11-19); `left` = CF-10 trừ số phòng-đơn hiện có. Trả khoá lỗi đầu tiên hoặc null. */
export function addRoomLineIssue(line: BatchAddRoomLine, left: number, systemDay: string | null, hourly: boolean): 'type' | 'quantity' | 'dates' | 'past' | 'order' | 'guests' | null {
  if (!line.roomTypeId) return 'type';
  if (!Number.isInteger(line.quantity) || (line.quantity as number) < 1 || (line.quantity as number) > Math.max(left, 0)) return 'quantity';
  if (!line.checkInTime || !line.checkOutTime) return 'dates';
  const inDay = dayPart(line.checkInTime);
  if (systemDay && inDay && inDay < systemDay) return 'past';
  if (hourly ? line.checkOutTime <= line.checkInTime : (dayPart(line.checkOutTime) ?? '') <= (inDay ?? '')) return 'order';
  if ([line.adults, line.childrens, line.babies].some((n) => n !== null && n !== undefined && (!Number.isInteger(n) || n < 0 || n > 100))) return 'guests';
  return null;
}
