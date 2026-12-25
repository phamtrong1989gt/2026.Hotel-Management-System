// housekeeping.util.ts — HÀM THUẦN của module Buồng phòng (không Angular / DOM; test node `scripts/tests/housekeeping-util.test.mjs`): chuẩn hoá ghi chú, thân lệnh LUÔN đủ trường (lessons #13),
// đọc kết quả Update / QuickUpdate / lô theo mã của máy chủ, dựng danh sách phòng của lô (giá trị mong đợi = giá trị ĐANG HIỆN — R-05-03-16), dòng Thử lại / Tiếp tục, tổng theo kết quả, chữ «Sao chép danh sách lỗi».
// Nguồn luật: F-05-03 R-05-03-7…21 (đọc ở `_contracts/_architecture/features/`), decisions #4 / #5 của module.
import {
  BATCH_ERROR, BATCH_NOT_PROCESSED, BATCH_PROCESSED, BATCH_RUNNING, BATCH_SKIPPED, BATCH_STOPPED_BY_DAY, HK_CODE, HOUSEKEEPING_NOTE_MAX, HOUSEKEEPING_RESULT_PAGE,
  HousekeepingBatchItemCommand, HousekeepingBatchItemDTO, HousekeepingBatchResultDTO, HousekeepingBatchRowCommand,
  HousekeepingQuickUpdateCommand, HousekeepingSelectionDTO, HousekeepingUpdateCommand,
} from './housekeeping.model';

/**
 * Máy chủ có TỪ CHỐI rõ một lệnh ghi không: 4xx (trừ 408 quá hạn) ⇒ lệnh không chạy, trả mã HTTP; mất mạng / 5xx / lỗi không phải HTTP ⇒ null (KHÔNG biết đã ghi tới đâu).
 * Tham số: lỗi nguyên của lời gọi (RAW_ERROR).
 */
export function refusedStatus(error: unknown): number | null {
  const status = (error as { status?: unknown } | null)?.status;
  return typeof status === 'number' && status >= 400 && status < 500 && status !== 408 ? status : null;
}

/** Kết cục của Update / QuickUpdate cho giao diện. */
export type UpdateOutcomeKind = 'ok' | 'noChange' | 'errState' | 'busy' | 'inactive' | 'notFound' | 'error';

/** Kết cục đã đọc: loại + câu của máy chủ + ba cột buồng phòng sau lệnh (nếu có). */
export interface UpdateOutcome {
  kind: UpdateOutcomeKind;
  message: string;
  status: number | null;
  note: string | null;
}

/** Kết cục của lệnh lô cho giao diện. */
export type BatchOutcomeKind = 'ok' | 'duplicate' | 'stoppedByDay' | 'dayChanged' | 'stateInvalid' | 'running' | 'incomplete' | 'conflict' | 'busy' | 'error';

/** Hàm làm gì: chuẩn hoá ghi chú — cắt khoảng trắng / xuống dòng đầu cuối; rỗng ⇒ null (R-05-03-7). Tham số: chuỗi thô. Trả về: ghi chú hoặc null. */
export function normalizeNote(text: unknown): string | null {
  const trimmed = typeof text === 'string' ? text.trim() : '';
  return trimmed === '' ? null : trimmed;
}

/** Hàm làm gì: số ký tự tính cho bộ đếm «x/500» (SAU khi cắt đầu cuối — R-05-03-7). Tham số: chuỗi thô. Trả về: độ dài. */
export function noteLength(text: unknown): number {
  return normalizeNote(text)?.length ?? 0;
}

/** Hàm làm gì: ghi chú vượt 500 ký tự sau khi cắt ⇒ khoá Lưu. Tham số: chuỗi thô. Trả về: quá dài hay không. */
export function noteTooLong(text: unknown): boolean {
  return noteLength(text) > HOUSEKEEPING_NOTE_MAX;
}

/** Hàm làm gì: giá trị là một trạng thái buồng phòng hợp lệ (số nguyên 0..4). Tham số: giá trị. Trả về: hợp lệ hay không. */
export function isHousekeepingStatus(value: unknown): value is number {
  return typeof value === 'number' && Number.isInteger(value) && value >= 0 && value <= 4;
}

/**
 * Hàm làm gì: thân lệnh Update (M1) — LUÔN đủ bốn trường, trống = null tường minh (lessons #13: không lặng lẽ thành Dirty). Giá trị mong đợi = trạng thái lúc MỞ / TẢI LẠI hộp (R-05-03-8).
 * Tham số: phòng; giá trị form `{ housekeepingStatus, housekeepingNote }`; giá trị mong đợi. Trả về: lệnh.
 */
export function buildUpdatePayload(roomId: number, form: { housekeepingStatus?: unknown; housekeepingNote?: unknown }, expected: number | null): HousekeepingUpdateCommand {
  return {
    roomId,
    housekeepingStatus: isHousekeepingStatus(form?.housekeepingStatus) ? form.housekeepingStatus : null,
    housekeepingNote: normalizeNote(form?.housekeepingNote),
    expectedHousekeepingStatus: isHousekeepingStatus(expected) ? expected : null,
  };
}

/** Hàm làm gì: thân lệnh đổi nhanh (M2) — giá trị mong đợi = giá trị ĐANG HIỆN ở hàng (R-05-03-14). Tham số: hàng; trạng thái của nút. Trả về: lệnh. */
export function buildQuickPayload(row: { id: number; housekeepingStatus: number }, status: number): HousekeepingQuickUpdateCommand {
  return { roomId: row.id, housekeepingStatus: status, expectedHousekeepingStatus: row.housekeepingStatus };
}

/** Lấy `data` / `status` / `message` của phong bì (đã hoặc chưa qua adapter) mà không phụ thuộc Angular. */
function envelope(res: unknown): { ok: boolean; message: string; data: Record<string, unknown> | null } {
  const r = (res ?? {}) as { status?: unknown; message?: unknown; data?: unknown };
  const data = r.data && typeof r.data === 'object' ? (r.data as Record<string, unknown>) : null;
  return { ok: r.status === true, message: typeof r.message === 'string' ? r.message : '', data };
}

/**
 * Hàm làm gì: đọc kết quả Update / QuickUpdate theo mã của máy chủ: OK · NO_CHANGE (Status true) · ERR-STATE (nạp lại) · ERR-BUSY (giữ hộp / nhãn cũ) · ROOM_INACTIVE · NOT_FOUND; còn lại ⇒ lỗi chung.
 * Tham số: phong bì. Trả về: kết cục.
 */
export function readUpdateOutcome(res: unknown): UpdateOutcome {
  const { ok, message, data } = envelope(res);
  const code = typeof data?.['resultCode'] === 'string' ? (data['resultCode'] as string) : '';
  const status = isHousekeepingStatus(data?.['housekeepingStatus']) ? (data!['housekeepingStatus'] as number) : null;
  const note = typeof data?.['housekeepingNote'] === 'string' ? (data['housekeepingNote'] as string) : null;
  const kind: UpdateOutcomeKind = ok
    ? (code === HK_CODE.noChange ? 'noChange' : 'ok')
    : code === HK_CODE.errState ? 'errState'
      : code === HK_CODE.errBusy ? 'busy'
        : code === HK_CODE.roomInactive ? 'inactive'
          : code === HK_CODE.notFound ? 'notFound'
            : 'error';
  return { kind, message, status, note };
}

/**
 * Hàm làm gì: danh sách phòng của lệnh lô theo THỨ TỰ chọn, bỏ trùng phòng (giữ lần đầu) và dòng thiếu Id / trạng thái; giá trị mong đợi = trạng thái ĐANG HIỆN (R-05-03-16).
 * Tham số: các phòng đã chọn. Trả về: các dòng lệnh.
 */
export function buildBatchItems(rooms: readonly HousekeepingSelectionDTO[]): HousekeepingBatchItemCommand[] {
  const seen = new Set<number>();
  const items: HousekeepingBatchItemCommand[] = [];
  for (const room of rooms ?? []) {
    if (!room || !Number.isInteger(room.roomId) || room.roomId <= 0 || !isHousekeepingStatus(room.housekeepingStatus) || seen.has(room.roomId)) continue;
    seen.add(room.roomId);
    items.push({ roomId: room.roomId, expectedHousekeepingStatus: room.housekeepingStatus });
  }
  return items;
}

/** Hàm làm gì: dấu NỘI DUNG của ý định lô cho `RequestIntent` (đích + ngày + phòng / mong đợi) — không chứa bí mật. Tham số: đích; ngày; các dòng. Trả về: chuỗi. */
export function batchFingerprint(target: number | null, expectedDate: string | null, items: readonly HousekeepingBatchItemCommand[]): string {
  return `${target ?? ''}|${expectedDate ?? ''}|${items.map((x) => `${x.roomId}:${x.expectedHousekeepingStatus}`).join(',')}`;
}

/** Hàm làm gì: ngày `yyyy-MM-dd` của chuỗi / Date máy chủ (không lệch múi giờ). Tham số: giá trị. Trả về: chuỗi ngày hoặc null. */
export function toDateOnly(value: unknown): string | null {
  if (value instanceof Date) {
    if (Number.isNaN(value.getTime())) return null;
    const p = (n: number) => String(n).padStart(2, '0');
    return `${value.getFullYear()}-${p(value.getMonth() + 1)}-${p(value.getDate())}`;
  }
  const m = typeof value === 'string' ? /^(\d{4})-(\d{2})-(\d{2})/.exec(value) : null;
  return m ? `${m[1]}-${m[2]}-${m[3]}` : null;
}

/** Hàm làm gì: ngày `dd/MM/yyyy` để hiện (M4). Tham số: giá trị. Trả về: chuỗi hoặc ''. */
export function showDate(value: unknown): string {
  const d = toDateOnly(value);
  return d ? `${d.slice(8, 10)}/${d.slice(5, 7)}/${d.slice(0, 4)}` : '';
}

/**
 * Hàm làm gì: đọc kết quả lệnh lô: Status true + ERR-DUP ⇒ «đã xử lý trước đó» (THÀNH CÔNG, không báo lỗi — lessons #22); Status true + ERR-DAY ⇒ lô dừng do đổi ngày (hiện Tiếp tục);
 * Status false + ERR-DAY ⇒ ngày lại đổi khi Tiếp tục; BATCH_STATE_INVALID / BATCH_RUNNING (lô đang chạy ở yêu cầu khác) / ITEMS_INCOMPLETE ⇒ nạp lại bảng;
 * REQUEST_ID_CONFLICT (mã đã dùng cho lô module khác, hoặc cho NỘI DUNG khác lô buồng phòng đã lưu — máy chủ không ghi gì) ⇒ lỗi RÕ, không phải «chưa rõ kết quả», khép mã (lần sau mã mới); ERR-BUSY ⇒ thử lại sau. Tham số: phong bì. Trả về: loại kết cục.
 */
export function readBatchOutcome(res: unknown): BatchOutcomeKind {
  const { ok, data } = envelope(res);
  const code = typeof data?.['resultCode'] === 'string' ? (data['resultCode'] as string) : '';
  if (ok) {
    if (data?.['isDuplicate'] === true || code === HK_CODE.errDup) return 'duplicate';
    if (code === HK_CODE.errDay) return 'stoppedByDay';
    return 'ok';
  }
  if (code === HK_CODE.errDay) return 'dayChanged';
  if (code === HK_CODE.batchStateInvalid) return 'stateInvalid';
  if (code === HK_CODE.batchRunning) return 'running';
  if (code === HK_CODE.itemsIncomplete) return 'incomplete';
  if (code === HK_CODE.requestIdConflict) return 'conflict';
  if (code === HK_CODE.errBusy) return 'busy';
  return 'error';
}

/** Hàm làm gì: kết cục lô có KHÉP ý định không — đã NHẬN bảng kết quả (kể cả lô dừng vì đổi ngày: phần còn lại đi bằng «Tiếp tục») ⇒ lần gửi sau là ý định mới (lessons #22; cùng luật Sơ đồ phòng). Tham số: kết cục. Trả về: khép hay không. */
export function settlesIntent(kind: BatchOutcomeKind): boolean {
  return kind === 'ok' || kind === 'duplicate' || kind === 'stoppedByDay';
}

/**
 * Hàm làm gì: các dòng bảng nói đã ở trạng thái đích (Đã xử lý · Bỏ qua «Không có thay đổi») mà trạng thái ĐANG LƯU lại khác đích — phòng đã đổi tiếp sau lần ghi đó (bảng phát lại là kết quả của lần gửi trước).
 * Chỉ để BÁO, không bao giờ tự gửi lại (R-05-03-20). Tham số: bảng. Trả về: dòng.
 */
export function changedSince(result: HousekeepingBatchResultDTO | null | undefined): HousekeepingBatchItemDTO[] {
  const target = new Map((result?.batches ?? []).map((b) => [b.batchId, b.targetStatus]));
  return (result?.items ?? []).filter((x) => (x.result === BATCH_PROCESSED || (x.result === BATCH_SKIPPED && x.resultCode === HK_CODE.noChange))
    && target.has(x.batchId) && isHousekeepingStatus(x.currentStatus) && x.currentStatus !== target.get(x.batchId));
}

/** Hàm làm gì: các dòng Lỗi của bảng kết quả (Thử lại). Tham số: bảng. Trả về: dòng. */
export function errorRows(result: HousekeepingBatchResultDTO | null | undefined): HousekeepingBatchItemDTO[] {
  return (result?.items ?? []).filter((x) => x.result === BATCH_ERROR);
}

/** Hàm làm gì: các dòng «Chưa xử lý (ERR-DAY)» (Tiếp tục). Tham số: bảng. Trả về: dòng. */
export function dayStoppedRows(result: HousekeepingBatchResultDTO | null | undefined): HousekeepingBatchItemDTO[] {
  return (result?.items ?? []).filter((x) => x.result === BATCH_NOT_PROCESSED && x.resultCode === HK_CODE.errDay);
}

/** Hàm làm gì: hiện nút «Thử lại [n] dòng lỗi» — có dòng Lỗi và KHÔNG lô nào đang dừng do ERR-DAY (máy chủ từ chối khi còn lô dừng). Tham số: bảng. Trả về: có hay không. */
export function canRetry(result: HousekeepingBatchResultDTO | null | undefined): boolean {
  return errorRows(result).length > 0 && !(result?.batches ?? []).some((b) => b.status === BATCH_STOPPED_BY_DAY);
}

/** Hàm làm gì: hiện nút «Tiếp tục» — có lô Dừng do ERR-DAY (R-05-03-21). Tham số: bảng. Trả về: có hay không. */
export function canResume(result: HousekeepingBatchResultDTO | null | undefined): boolean {
  return (result?.batches ?? []).some((b) => b.status === BATCH_STOPPED_BY_DAY) && dayStoppedRows(result).length > 0;
}

/** Hàm làm gì: bảng còn lô «Đang chạy» (SM-09) — bảng chỉ là ảnh chụp giữa chừng, hộp hiện «Tải lại kết quả». Tham số: bảng. Trả về: có hay không. */
export function hasRunningBatch(result: HousekeepingBatchResultDTO | null | undefined): boolean {
  return (result?.batches ?? []).some((b) => b.status === BATCH_RUNNING);
}

/**
 * Hàm làm gì: các dòng «Chưa xử lý» CHƯA có mã của lô còn «Đang chạy» — việc tiến trình chạy lô chưa kịp làm. Nếu tiến trình đã chết (lô kẹt), máy chủ gỡ lô: các dòng này thành Lỗi ERR-ROW rồi chạy lại cùng lệnh Thử lại;
 * thiếu giá trị đang hiện của chúng thì máy chủ từ chối ITEMS_INCOMPLETE sau khi đã gỡ. Dòng đã có kết quả (Đã xử lý · Bỏ qua · Lỗi) và dòng «Chưa xử lý (ERR-DAY)» KHÔNG thuộc nhóm này (lessons #26). Tham số: bảng. Trả về: dòng.
 */
export function stuckRows(result: HousekeepingBatchResultDTO | null | undefined): HousekeepingBatchItemDTO[] {
  const running = new Set((result?.batches ?? []).filter((b) => b.status === BATCH_RUNNING).map((b) => b.batchId));
  return (result?.items ?? []).filter((x) => running.has(x.batchId) && x.result === BATCH_NOT_PROCESSED && !x.resultCode);
}

/** Hàm làm gì: các dòng gửi kèm «Thử lại» / «Gỡ lô kẹt và chạy tiếp» — dòng Lỗi + dòng chưa chạy của lô Đang chạy (xem `stuckRows`). Tham số: bảng. Trả về: dòng. */
export function retryRows(result: HousekeepingBatchResultDTO | null | undefined): HousekeepingBatchItemDTO[] {
  return [...errorRows(result), ...stuckRows(result)];
}

/**
 * Hàm làm gì: dòng gửi kèm Thử lại / Tiếp tục — giá trị mong đợi = cột «Trạng thái hiện tại» ĐANG HIỆN trong bảng kết quả (R-05-03-19, -21). Tham số: các dòng. Trả về: dòng lệnh.
 */
export function rowCommands(rows: readonly HousekeepingBatchItemDTO[]): HousekeepingBatchRowCommand[] {
  return rows.map((x) => ({ batchId: x.batchId, itemNo: x.itemNo, expectedHousekeepingStatus: isHousekeepingStatus(x.currentStatus) ? x.currentStatus : null }));
}

/** Hàm làm gì: một trang của bảng kết quả (sắp theo Lô rồi STT — máy chủ đã sắp; UI-05-03-8). Tham số: dòng; trang (0-based); cỡ. Trả về: dòng của trang. */
export function pageOf<T>(rows: readonly T[], page: number, size: number = HOUSEKEEPING_RESULT_PAGE): T[] {
  const p = Math.max(0, Math.trunc(page || 0));
  return rows.slice(p * size, p * size + size);
}

/** Hàm làm gì: gọt một ô chữ cho dòng cách nhau bằng tab — mọi tab / xuống dòng thành MỘT dấu cách, cắt đầu cuối (ô không được làm vỡ cột khi dán vào bảng tính). Tham số: giá trị. Trả về: chữ một dòng. */
function oneCell(value: unknown): string {
  return String(value ?? '').replace(/[\t\r\n]+/g, ' ').trim();
}

/**
 * Hàm làm gì: chữ «Sao chép danh sách lỗi» (dev 2026-12-24, Q7) — mỗi dòng Lỗi / Chưa xử lý, các cột cách nhau bằng TAB: «STT · Phòng · Lý do · Mã». STT đánh LIỀN 1..n theo thứ tự dòng được chép
 * (không phải số lô / số dòng trong lô — bảng trên màn đã bỏ cột «Lô» nên số đó không còn nghĩa với người dùng); «Lý do» là câu đọc được (`codeLabel`, mã lạ ⇒ câu chung do nơi gọi quyết định);
 * «Mã» là mã máy chủ NGUYÊN GỐC ở cột riêng cuối dòng để người hỗ trợ tra cứu — KHÔNG trộn vào câu lý do. Dòng không có mã ⇒ cột Lý do và Mã để trống.
 * Tham số: bảng kết quả; hàm nhãn mã (dịch). Trả về: chuỗi nhiều dòng (rỗng khi không có dòng lỗi).
 */
export function errorListText(result: HousekeepingBatchResultDTO | null | undefined, codeLabel: (code: string) => string): string {
  return (result?.items ?? [])
    .filter((x) => x.result === BATCH_ERROR || x.result === BATCH_NOT_PROCESSED)
    .map((x, index) => [index + 1, oneCell(x.roomCode), oneCell(codeLabel(x.resultCode ?? '')), oneCell(x.resultCode)].join('\t'))
    .join('\n');
}
