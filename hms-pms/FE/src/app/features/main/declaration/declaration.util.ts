// declaration.util.ts — HÀM THUẦN của module Khai báo lưu trú (#37; không Angular / DOM — test node `scripts/tests/declaration-util.test.mjs`).
// Gồm: quyền fail-closed, dừng sau await (lessons #25), ngày / khoảng ngày (R-07-01-37, R-07-07-7), thân lệnh ĐỦ trường (lessons #13), dấu RequestId KHÔNG chứa dữ liệu cá nhân
// (DEV CHỐT 4 — chữ tự do / từ khoá chỉ vào dấu dưới dạng băm), ô văn bản có chuỗi ≥ 9 chữ số (R-07-03-20, decisions #15), kết quả từng dòng, tải file lô, thời gian quá hạn, danh sách khách lưu trú.

import {
  DECLARATION_EXPORT_MAX, DECLARATION_EXPORT_RESULT, DECLARATION_GUEST_LIST_MAX, DECLARATION_MAX_RANGE_DAYS, DECLARATION_PROCESS_MAX, DECLARATION_ROOM_CODE_MAX, DECLARATION_TEXT_MAX,
  DeclarationExportBatchDTO, DeclarationExportCommand, DeclarationExportFilter, DeclarationGuestListCommand, DeclarationProcessAction, DeclarationProcessCommand,
  DeclarationProcessResultDTO, DeclarationRowResultDTO,
} from './declaration.model';

// ───────────────────────────── Quyền / vòng đời ─────────────────────────────

/** Quyền của controller FAIL-CLOSED (RD-75): hành động khai mà DB chưa có RoleAction nhận khoá giả ⇒ nút ẩn. Chỉ áp khi phần mềm đã đăng ký controller. */
export function failClosedRoleKeys<T extends Record<string, string | number>>(roleKey: T, declared: boolean, actions: readonly string[]): T {
  const keys = roleKey as Record<string, string | number>;
  if (declared) for (const a of actions) keys[a] ??= `__no-role-${a}__`;
  return roleKey;
}

/** Dừng sau một `await` (lessons #25): hộp đã đóng, khách sạn / vai trò đã đổi, hoặc hộp «bỏ thay đổi» đang mở. */
export function mustStop(destroyed: boolean, turnBefore: unknown, turnNow: unknown, unsavedDialogOpen: boolean): boolean {
  return destroyed || unsavedDialogOpen || turnBefore !== turnNow;
}

// ───────────────────────────── Ngày ─────────────────────────────

/** Hai chữ số. */
const pad = (n: number): string => String(n).padStart(2, '0');

/** Giá trị ngày (Date · 'yyyy-MM-dd' · 'yyyy-MM-ddTHH:mm…' · 'yyyy-MM-dd HH:mm:ss') ⇒ 'yyyy-MM-dd' theo giờ địa phương; không đọc được ⇒ null. */
export function toDateOnly(value: unknown): string | null {
  if (value instanceof Date) return Number.isNaN(value.getTime()) ? null : `${value.getFullYear()}-${pad(value.getMonth() + 1)}-${pad(value.getDate())}`;
  if (typeof value !== 'string') return null;
  const m = /^(\d{4})-(\d{2})-(\d{2})/.exec(value.trim());
  return m ? `${m[1]}-${m[2]}-${m[3]}` : null;
}

/** 'yyyy-MM-dd' ⇒ 'dd/MM/yyyy' (không đọc được ⇒ ''). */
export function formatDmy(value: unknown): string {
  const d = toDateOnly(value);
  return d ? `${d.slice(8, 10)}/${d.slice(5, 7)}/${d.slice(0, 4)}` : '';
}

/** Giờ 'HH:mm' của một chuỗi ngày giờ (không có ⇒ ''). */
export function formatHm(value: unknown): string {
  const m = typeof value === 'string' ? /[T ](\d{2}):(\d{2})/.exec(value) : null;
  return m ? `${m[1]}:${m[2]}` : '';
}

/** Số ngày lịch của khoảng [from, to] tính cả hai đầu (from > to ⇒ số âm hoặc 0); thiếu một đầu ⇒ null. */
export function rangeDays(from: unknown, to: unknown): number | null {
  const f = toDateOnly(from);
  const t = toDateOnly(to);
  if (!f || !t) return null;
  const ms = Date.UTC(+t.slice(0, 4), +t.slice(5, 7) - 1, +t.slice(8, 10)) - Date.UTC(+f.slice(0, 4), +f.slice(5, 7) - 1, +f.slice(8, 10));
  return Math.round(ms / 86400000) + 1;
}

/** Cộng / trừ ngày cho 'yyyy-MM-dd'. */
export function addDays(day: string, delta: number): string {
  const d = new Date(Date.UTC(+day.slice(0, 4), +day.slice(5, 7) - 1, +day.slice(8, 10) + delta));
  return `${d.getUTCFullYear()}-${pad(d.getUTCMonth() + 1)}-${pad(d.getUTCDate())}`;
}

/** Lỗi của một khoảng ngày bắt buộc ≤ 31 ngày (RANGE_REQUIRED · RANGE_INVERTED · RANGE_TOO_LARGE của BE), hợp lệ ⇒ null. */
export function rangeError(from: unknown, to: unknown): 'required' | 'inverted' | 'tooLarge' | null {
  const days = rangeDays(from, to);
  if (days === null) return 'required';
  if (days < 1) return 'inverted';
  return days > DECLARATION_MAX_RANGE_DAYS ? 'tooLarge' : null;
}

/** Khoảng ngày của lưới ĐANG LỌC sai (Từ > Đến; một đầu trống thì không sai) — chặn gọi máy chủ. */
export function filterRangeInverted(from: unknown, to: unknown): boolean {
  const days = rangeDays(from, to);
  return days !== null && days < 1;
}

/**
 * Lý do khoá nút «Làm mới dữ liệu» (R-07-01-37, UI-07-01-2): khách sạn chưa có ngày hệ thống · đang chạy · khoảng trống / ngược / > 31 ngày. Dùng được ⇒ null.
 * Tham số: ô lọc ngày đến của LƯỢT TẢI gần nhất; ngày hệ thống; cờ đang chạy.
 */
export function refreshBlockReason(from: unknown, to: unknown, systemDate: unknown, running: boolean): 'noSystemDate' | 'running' | 'required' | 'inverted' | 'tooLarge' | null {
  if (!toDateOnly(systemDate)) return 'noSystemDate';
  if (running) return 'running';
  return rangeError(from, to);
}

/**
 * Khoảng ngày của «Mở Làm mới dữ liệu» (UI-07-04-8, NA-31): đến = ngày hệ thống; từ = ngày Check-in sớm nhất của phòng chưa có hồ sơ, không quá 31 ngày trước.
 * Không có ngày hệ thống ⇒ null.
 */
export function refreshRangeFor(earliestCheckIn: unknown, systemDate: unknown): { from: string; to: string } | null {
  const to = toDateOnly(systemDate);
  if (!to) return null;
  const floor = addDays(to, -(DECLARATION_MAX_RANGE_DAYS - 1));
  const earliest = toDateOnly(earliestCheckIn);
  const from = earliest && earliest > floor ? (earliest > to ? to : earliest) : floor;
  return { from, to };
}

// ───────────────────────────── Thông điệp ─────────────────────────────

/** Mã gợi ý đứng đầu thông điệp BE («MÃ: câu») — không có ⇒ ''. */
export function messageCode(message: unknown): string {
  const m = typeof message === 'string' ? /^([A-Z][A-Z0-9_]{2,}):\s/.exec(message) : null;
  return m ? m[1] : '';
}

/** Câu của thông điệp BE bỏ mã gợi ý đầu («RANGE_TOO_LARGE: Khoảng …» ⇒ «Khoảng …»). */
export function messageText(message: unknown): string {
  if (typeof message !== 'string') return '';
  const code = messageCode(message);
  return code ? message.slice(code.length + 1).trim() : message;
}

// ───────────────────────────── Dấu RequestId (không bí mật) ─────────────────────────────

/** Băm djb2 (hex) — chỉ để so «cùng nội dung», KHÔNG đảo ngược được; chuỗi rỗng ⇒ ''. Dùng cho chữ tự do / từ khoá (có thể chứa họ tên). */
export function textDigest(text: string | null | undefined): string {
  const s = text ?? '';
  if (s === '') return '';
  let h = 5381;
  for (let i = 0; i < s.length; i++) h = ((h * 33) ^ s.charCodeAt(i)) >>> 0;
  return `${s.length}.${h.toString(16)}`;
}

/** Danh sách Id duy nhất, tăng dần. */
export function uniqueIds(ids: readonly unknown[]): number[] {
  return [...new Set(ids.map((x) => Number(x)).filter((x) => Number.isInteger(x) && x > 0))].sort((a, b) => a - b);
}

// ───────────────────────────── F-07-02 Xuất ─────────────────────────────

/** Lý do khoá nút «Xuất file khai báo (n)» (UI-07-02-2): chưa chọn · quá 500 · đang xử lý. Dùng được ⇒ null. */
export function exportBlockReason(selected: number, running: boolean): 'none' | 'tooMany' | 'running' | null {
  if (running) return 'running';
  if (selected <= 0) return 'none';
  return selected > DECLARATION_EXPORT_MAX ? 'tooMany' : null;
}

/** Số lô sẽ tạo (cắt 500 hồ sơ mỗi lô — R-07-02-6). */
export function exportBatchCount(count: number): number {
  return count > 0 ? Math.ceil(count / DECLARATION_EXPORT_MAX) : 0;
}

/** Thân lệnh Xuất ĐỦ bảy trường (lessons #13): chọn từng dòng ⇒ bộ lọc bỏ trống; «tất cả theo bộ lọc» ⇒ Ids rỗng + bộ lọc của LƯỢT TẢI gần nhất. */
export function buildExportCommand(ids: readonly number[], selectAll: boolean, filter: DeclarationExportFilter, requestId: string): DeclarationExportCommand {
  return {
    ids: selectAll ? [] : uniqueIds(ids),
    selectAllByFilter: selectAll,
    arrivalDateFrom: selectAll ? toDateOnly(filter.arrivalDateFrom) : null,
    arrivalDateTo: selectAll ? toDateOnly(filter.arrivalDateTo) : null,
    guestKind: selectAll && filter.guestKind !== null && filter.guestKind !== undefined && `${filter.guestKind}` !== '' ? Number(filter.guestKind) : null,
    keyword: selectAll && filter.keyword?.trim() ? filter.keyword.trim() : null,
    requestId,
  };
}

/** Dấu nội dung lệnh Xuất cho RequestIntent: CHỈ mã thao tác + Id (hoặc «all» + khoảng ngày / loại khách) — KHÔNG từ khoá tự do (A-130; DEV CHỐT 4). */
export function exportFingerprint(cmd: Omit<DeclarationExportCommand, 'requestId'>): string {
  return ['export', cmd.selectAllByFilter ? 'all' : cmd.ids.join(','), cmd.arrivalDateFrom ?? '', cmd.arrivalDateTo ?? '', cmd.guestKind ?? ''].join('|');
}

/** Trạng thái file của một lô ở thời điểm `now` (UI-07-02 lưới lô): còn tải · đã xoá · hết hạn · không có file. */
export function batchFileState(batch: Pick<DeclarationExportBatchDTO, 'result' | 'fileName' | 'fileExpiresAt' | 'fileDeletedAt'>, now: Date): 'available' | 'deleted' | 'expired' | 'none' {
  if (batch.fileDeletedAt) return 'deleted';
  if (!batch.fileName || batch.result === DECLARATION_EXPORT_RESULT.Creating || batch.result === DECLARATION_EXPORT_RESULT.Failed) return 'none';
  const expires = batch.fileExpiresAt ? new Date(batch.fileExpiresAt) : null;
  if (!expires || Number.isNaN(expires.getTime()) || expires.getTime() <= now.getTime()) return 'expired';
  return 'available';
}

/** Lô tải được: máy chủ cho (`CanDownload`) VÀ file còn ở thời điểm `now` (R-07-02-22). */
export function canDownloadBatch(batch: DeclarationExportBatchDTO, now: Date): boolean {
  return batch.canDownload === true && batchFileState(batch, now) === 'available';
}

// ───────────────────────────── F-07-03 Xử lý ─────────────────────────────

/** Chuỗi từ 9 chữ số liên tiếp (giống `DeclarationRules.ContainsIdNumber` — R-07-03-20). */
export function containsIdNumber(text: string | null | undefined): boolean {
  return !!text && /\d{9,}/.test(text);
}

/** Lệnh cần ô văn bản bắt buộc (Báo lỗi, Khai báo lại); Xác nhận tuỳ chọn; Thử lại không có ô. */
export function processTextRequired(action: DeclarationProcessAction): boolean {
  return action === 'reportError' || action === 'redeclare';
}

/**
 * Lỗi ô văn bản của hộp xử lý theo thứ tự của BE (ProcessAsync): bắt buộc · quá 500 · có chuỗi số giấy tờ chưa tick «Đây không phải số giấy tờ». Hợp lệ ⇒ null.
 * Thử lại bỏ qua ô.
 */
export function processTextError(action: DeclarationProcessAction, text: string | null | undefined, notIdNumberConfirmed: boolean): 'required' | 'tooLong' | 'idNumber' | null {
  if (action === 'retry') return null;
  const t = (text ?? '').trim();
  if (processTextRequired(action) && t === '') return 'required';
  if (t.length > DECLARATION_TEXT_MAX) return 'tooLong';
  return containsIdNumber(t) && !notIdNumberConfirmed ? 'idNumber' : null;
}

/** Lý do khoá lệnh xử lý theo số dòng đã chọn (R-07-03-27): chưa chọn · quá 100. */
export function processSelectionReason(selected: number): 'none' | 'tooMany' | null {
  if (selected <= 0) return 'none';
  return selected > DECLARATION_PROCESS_MAX ? 'tooMany' : null;
}

/** Thân lệnh xử lý ĐỦ bốn trường (lessons #13); Thử lại không gửi chữ; chữ trống ⇒ null. */
export function buildProcessCommand(action: DeclarationProcessAction, ids: readonly number[], text: string | null | undefined, notIdNumberConfirmed: boolean, requestId: string): DeclarationProcessCommand {
  const t = action === 'retry' ? '' : (text ?? '').trim();
  return { ids: uniqueIds(ids), text: t === '' ? null : t, notIdNumberConfirmed: action === 'retry' ? false : notIdNumberConfirmed === true, requestId };
}

/** Dấu nội dung lệnh xử lý cho RequestIntent: CHỈ mã thao tác + Id — KHÔNG ghi chú / lý do tự do (A-130; DEV CHỐT 4). */
export function processFingerprint(action: DeclarationProcessAction, cmd: Omit<DeclarationProcessCommand, 'requestId'>): string {
  return [action, cmd.ids.join(',')].join('|');
}

/** Tóm tắt kết quả từng dòng: số đã xử lý · số bị loại · có cần mở hộp M11 không (chỉ khi có dòng bị loại — UI-07-03-5). */
export function processSummary(result: DeclarationProcessResultDTO | null | undefined): { processed: number; excluded: number; showDialog: boolean } {
  const rows = result?.rows ?? [];
  const excluded = rows.filter((r) => !r.ok).length;
  const processed = typeof result?.processedCount === 'number' ? result.processedCount : rows.filter((r) => r.ok).length;
  return { processed, excluded, showDialog: excluded > 0 };
}

/** Một dòng bảng kết quả M11 kèm họ tên LẤY TỪ LƯỚI (máy chủ không trả tên — DEV CHỐT 4). */
export interface ProcessResultRow extends DeclarationRowResultDTO { name: string; }

/** Dựng các dòng của bảng M11: dòng bị loại trước, rồi theo Id. */
export function processResultRows(rows: readonly DeclarationRowResultDTO[], names: Record<number, string>): ProcessResultRow[] {
  return [...rows]
    .sort((a, b) => (a.ok === b.ok ? a.id - b.id : a.ok ? 1 : -1))
    .map((r) => ({ ...r, name: names[r.id] ?? '', message: messageText(r.message) }));
}

// ───────────────────────────── F-07-04 Quá hạn ─────────────────────────────

/** Ô «Thời gian» (UI-07-04-3): quá hạn / còn hạn kèm giờ, phút; chưa xác định ⇒ không có số. */
export function overdueParts(minutesOverdue: number | null | undefined, deadline: unknown): { kind: 'overdue' | 'remaining' | 'undetermined'; hours: number; minutes: number } {
  if (!deadline || minutesOverdue === null || minutesOverdue === undefined || !Number.isFinite(minutesOverdue)) return { kind: 'undetermined', hours: 0, minutes: 0 };
  const total = Math.abs(Math.trunc(minutesOverdue));
  return { kind: minutesOverdue > 0 ? 'overdue' : 'remaining', hours: Math.floor(total / 60), minutes: total % 60 };
}

// ───────────────────────────── F-07-07 Danh sách khách lưu trú ─────────────────────────────

/** Khoảng ngày của bộ lọc theo kiểu lọc (Một ngày ⇒ from = to = ngày lưu trú). Thiếu ngày ⇒ null. */
export function guestListRange(mode: 'day' | 'range', day: unknown, from: unknown, to: unknown): { from: string; to: string } | null {
  if (mode === 'day') {
    const d = toDateOnly(day);
    return d ? { from: d, to: d } : null;
  }
  const f = toDateOnly(from);
  const t = toDateOnly(to);
  return f && t ? { from: f, to: t } : null;
}

/** Lỗi bộ lọc trước khi bấm Xem (ô ngày đang dùng trống · Từ sau Đến · quá 31 ngày · số phòng quá dài). Hợp lệ ⇒ null. */
export function guestListFilterError(mode: 'day' | 'range', day: unknown, from: unknown, to: unknown, roomCode: string | null | undefined): 'required' | 'inverted' | 'tooLarge' | 'roomTooLong' | null {
  const range = guestListRange(mode, day, from, to);
  if (!range) return 'required';
  const err = rangeError(range.from, range.to);
  if (err) return err;
  return (roomCode ?? '').trim().length > DECLARATION_ROOM_CODE_MAX ? 'roomTooLong' : null;
}

/** Thân lệnh danh sách khách lưu trú (đủ trường); `logView` chỉ true ở lần bấm Xem (decisions #16 — đổi trang không ghi nhật ký). */
export function buildGuestListCommand(range: { from: string; to: string }, nationalityKind: unknown, declarationState: unknown, roomCode: unknown, logView: boolean, pageIndex: number, pageSize: number): DeclarationGuestListCommand {
  const state = declarationState === null || declarationState === undefined || `${declarationState}` === '' ? null : Number(declarationState);
  const room = typeof roomCode === 'string' && roomCode.trim() ? roomCode.trim() : null;
  return {
    fromDate: range.from, toDate: range.to,
    nationalityKind: Number.isInteger(Number(nationalityKind)) ? Number(nationalityKind) : 0,
    declarationState: Number.isInteger(state) ? state : null,
    roomCode: room, logView, pageIndex, pageSize,
  };
}

/** Lý do khoá «Xuất Excel» / «In» (UI-07-07-6): chưa Xem · không có dòng · vượt 5.000 · đang xử lý. Dùng được ⇒ null. */
export function guestListOutputBlock(viewed: boolean, total: number, running: boolean): 'notViewed' | 'empty' | 'tooMany' | 'running' | null {
  if (running) return 'running';
  if (!viewed) return 'notViewed';
  if (total <= 0) return 'empty';
  return total > DECLARATION_GUEST_LIST_MAX ? 'tooMany' : null;
}
