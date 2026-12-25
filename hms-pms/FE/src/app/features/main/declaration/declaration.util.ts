// declaration.util.ts — HÀM THUẦN của module Khai báo lưu trú (#37; không Angular / DOM — test node `scripts/tests/declaration-util.test.mjs`).
// Gồm: quyền fail-closed, dừng sau await (lessons #25), ngày / khoảng ngày (R-07-01-37, R-07-07-7), thân lệnh ĐỦ trường (lessons #13), dấu RequestId KHÔNG chứa dữ liệu cá nhân
// (DEV CHỐT 4 — chữ tự do / từ khoá chỉ vào dấu dưới dạng băm), ô văn bản có chuỗi ≥ 9 chữ số (R-07-03-20, decisions #15), kết quả từng dòng, tải file lô, thời gian quá hạn, danh sách khách lưu trú.

import {
  DECLARATION_DEADLINE_STATE, DECLARATION_ERROR_CODES, DECLARATION_EXPORT_MAX, DECLARATION_EXPORT_RESULT, DECLARATION_GUEST_LIST_MAX, DECLARATION_MAX_RANGE_DAYS, DECLARATION_PROCESS_MAX, DECLARATION_ROOM_CODE_MAX, DECLARATION_STATUS, DECLARATION_TEXT_MAX,
  DeclarationExportBatchDTO, DeclarationExportCommand, DeclarationExportFilter, DeclarationGuestListCommand, DeclarationItemDTO, DeclarationProcessAction, DeclarationProcessCommand,
  DeclarationProcessResultDTO, DeclarationRowResultDTO, DECLARATION_EXCLUSION_REASON_CODES,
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
 * «Làm mới dữ liệu» của màn gộp: khoảng Ngày đến đang lọc ở LƯỢT TẢI gần nhất; không lọc ngày ⇒ 31 ngày gần nhất tới ngày hệ thống; chỉ «Từ» ⇒ tới ngày hệ thống; chỉ «Đến» ⇒ 31 ngày
 * tính lùi từ «Đến». Trả khoảng để gửi, hoặc lý do khoá nút (thiếu ngày hệ thống → đang chạy → khoảng ngược / quá 31 ngày).
 */
export function mergedRefreshRange(from: unknown, to: unknown, systemDate: unknown, running: boolean):
  { block: 'noSystemDate' | 'running' | 'required' | 'inverted' | 'tooLarge'; range: null } | { block: null; range: { from: string; to: string } } {
  const today = toDateOnly(systemDate);
  if (!today) return { block: 'noSystemDate', range: null };
  if (running) return { block: 'running', range: null };
  const f = toDateOnly(from);
  const t = toDateOnly(to);
  const end = t ?? (f && f > today ? f : today);
  const start = f ?? addDays(end, -(DECLARATION_MAX_RANGE_DAYS - 1));
  const err = rangeError(start, end);
  return err ? { block: err, range: null } : { block: null, range: { from: start, to: end } };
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
    onlyCheckinReverted: selectAll && filter.onlyCheckinReverted ? true : null,
    overdueOnly: selectAll && filter.overdueOnly ? true : null,
    exportId: selectAll ? filter.exportId ?? null : null,
    requestId,
  };
}

/** Dấu nội dung lệnh Xuất cho RequestIntent: mã thao tác + Id (hoặc «all» + bộ lọc). Từ khoá có thể là họ tên nên CHỈ vào dạng băm (DEV CHỐT 4); thiếu nó thì đổi từ khoá rồi xuất lại nhận lô cũ. */
export function exportFingerprint(cmd: Omit<DeclarationExportCommand, 'requestId'>): string {
  return ['export', cmd.selectAllByFilter ? 'all' : cmd.ids.join(','), cmd.arrivalDateFrom ?? '', cmd.arrivalDateTo ?? '', cmd.guestKind ?? '', cmd.onlyCheckinReverted ? 'r' : '', cmd.overdueOnly ? 'o' : '', cmd.exportId ?? '', textDigest(cmd.keyword)].join('|');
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

/** Khoá chữ lý do loại hồ sơ khi máy chủ không kèm câu — KHÔNG hiện mã thô (dev 2026-12-24); mã lạ ⇒ câu chung. */
export function exclusionReasonKey(code: string | null | undefined): string {
  return code && (DECLARATION_EXCLUSION_REASON_CODES as readonly string[]).includes(code) ? `declaration.result.reasons.${code}` : 'declaration.result.reasons.other';
}

/** Họ tên / mã đặt phòng của các dòng lưới theo Id hồ sơ — để hộp «Kết quả xuất» chỉ ra hồ sơ nào bị loại (chỉ trong bộ nhớ). */
export function exportLabelsOf(rows: readonly { id: number; fullName?: string | null; bookingReference?: string | null }[]): { names: Record<number, string>; bookingReferences: Record<number, string> } {
  const names: Record<number, string> = {};
  const bookingReferences: Record<number, string> = {};
  for (const r of rows) {
    if (r.fullName) names[r.id] = r.fullName;
    if (r.bookingReference) bookingReferences[r.id] = r.bookingReference;
  }
  return { names, bookingReferences };
}

/** Một dòng «Hồ sơ bị loại» ở hộp Kết quả xuất: họ tên (của máy chủ, thiếu thì của lưới) · mã đặt phòng (của lưới) · lý do ĐỌC ĐƯỢC. */
export interface ExcludedExportRow extends DeclarationRowResultDTO { name: string; bookingReference: string; }

/**
 * Dựng các dòng «Hồ sơ bị loại» (dev 2026-12-24): bỏ cột mã hồ sơ; tên = máy chủ → lưới → «—»; lý do = câu của máy chủ (bỏ mã gợi ý đầu câu), thiếu thì chữ theo mã (`reasonText`), không bao giờ là mã thô.
 * Hàm thuần: `reasonText` là hàm dịch của nơi gọi.
 */
export function excludedExportRows(rows: readonly DeclarationRowResultDTO[], labels: { names?: Record<number, string>; bookingReferences?: Record<number, string> }, reasonText: (code: string | null) => string): ExcludedExportRow[] {
  return rows.map((r) => ({
    ...r,
    name: r.fullName || labels.names?.[r.id] || '—',
    bookingReference: labels.bookingReferences?.[r.id] ?? '—',
    message: messageText(r.message) || reasonText(r.reasonCode),
  }));
}

/** Dựng các dòng của bảng M11: dòng bị loại trước, rồi theo Id. */
export function processResultRows(rows: readonly DeclarationRowResultDTO[], names: Record<number, string>): ProcessResultRow[] {
  return [...rows]
    .sort((a, b) => (a.ok === b.ok ? a.id - b.id : a.ok ? 1 : -1))
    .map((r) => ({ ...r, name: names[r.id] || '—', message: messageText(r.message) }));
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

/** Bộ lọc ĐANG GÕ ở hộp danh sách giao công an (chưa chắc đã Xem). */
export interface GuestListFilterState { from: string | null; to: string | null; nationalityKind: number; declarationState: number | null; roomCode: string | null; }

/** Bộ lọc ĐÃ Xem (cái mà lưới đang hiện và Xuất / In dùng). */
export interface GuestListAppliedFilter { range: { from: string; to: string }; nationalityKind: number; declarationState: number | null; roomCode: string | null; }

/**
 * Bộ lọc đang gõ KHÁC bộ đã Xem? (dev 2026-12-24, S8): lưới và nút Xuất / In đang theo bộ ĐÃ Xem, nên khi Từ ngày / Đến ngày / Quốc tịch / Trạng thái / Số phòng đã đổi mà chưa bấm Xem thì kết quả CŨ —
 * Xuất / In phải khoá và hộp nhắc «Bộ lọc đã đổi — bấm Xem để cập nhật». Chưa Xem lần nào (`applied` null) ⇒ false (đã có lý do «chưa Xem»). Hàm thuần.
 */
export function guestListFilterStale(applied: GuestListAppliedFilter | null, current: GuestListFilterState): boolean {
  if (!applied) return false;
  const range = guestListRange('range', null, current.from, current.to);
  if (!range || range.from !== applied.range.from || range.to !== applied.range.to) return true;
  if (current.nationalityKind !== applied.nationalityKind) return true;
  if ((current.declarationState ?? null) !== (applied.declarationState ?? null)) return true;
  return ((current.roomCode ?? '').trim() || null) !== (applied.roomCode ?? null);
}

/** Lý do khoá «Xuất Excel» / «In» (UI-07-07-6): đang xử lý · chưa Xem · bộ lọc đã đổi chưa Xem lại · không có dòng · vượt 5.000. Dùng được ⇒ null. */
export function guestListOutputBlock(viewed: boolean, total: number, running: boolean, stale = false): 'notViewed' | 'stale' | 'empty' | 'tooMany' | 'running' | null {
  if (running) return 'running';
  if (!viewed) return 'notViewed';
  if (stale) return 'stale';
  if (total <= 0) return 'empty';
  return total > DECLARATION_GUEST_LIST_MAX ? 'tooMany' : null;
}

// ── Màn gộp: bộ lọc, tham số mở màn, chữ trong ô ──

/** Nút bật / tắt giữ ở tham số URL ⇒ đọc lại là chuỗi 'true'. */
export function isOn(value: unknown): boolean {
  return value === true || value === 'true';
}

/** Tham số chip Trạng thái (chuỗi «1,2» từ URL hoặc mảng từ chip) ⇒ danh sách số. */
export function statusList(value: unknown): number[] {
  const raw = Array.isArray(value) ? value : String(value ?? '').split(',');
  return raw.filter((x) => `${x}`.trim() !== '').map((x) => Number(x)).filter((x) => Number.isInteger(x));
}

/** Chỉ đúng chip «Sẵn sàng» đang chọn ⇒ đầu trang mới có «Xuất tất cả theo bộ lọc (N)» (decisions #23). */
export function isReadyOnly(value: unknown): boolean {
  const list = statusList(value);
  return list.length === 1 && list[0] === DECLARATION_STATUS.Ready;
}

/** Bộ lọc của LƯỢT TẢI (chụp lúc gọi máy chủ) — phần «Xuất tất cả» gửi theo. */
export function gridFilterOf(params: Record<string, unknown>): DeclarationExportFilter {
  const num = (v: unknown): number | null => (v === undefined || v === null || v === '' || !Number.isFinite(Number(v)) ? null : Number(v));
  return {
    arrivalDateFrom: toDateOnly(params['arrivalDateFrom']),
    arrivalDateTo: toDateOnly(params['arrivalDateTo']),
    guestKind: num(params['guestKind']),
    keyword: typeof params['keyword'] === 'string' && params['keyword'].trim() ? params['keyword'].trim() : null,
    onlyCheckinReverted: isOn(params['onlyCheckinReverted']) ? true : null,
    overdueOnly: isOn(params['overdueOnly']) ? true : null,
    exportId: num(params['exportId']),
  };
}

/** Tham số gọi `Count` để lấy đúng số N máy chủ sẽ xuất khi bấm «Xuất tất cả» (cùng bộ lọc + `exportableOnly`). */
export function exportCountParams(filter: DeclarationExportFilter): Record<string, unknown> {
  const out: Record<string, unknown> = { status: DECLARATION_STATUS.Ready, exportableOnly: true };
  for (const [k, v] of Object.entries(filter)) if (v !== null && v !== undefined) out[k] = v;
  return out;
}

export type DeclarationBox = 'batches' | 'police' | 'personal';

/**
 * Đọc ý muốn mở màn trên URL (đường cũ chuyển hướng về): `tab=overdue` ⇒ bật Quá hạn; `box` / `view` ⇒ mở hộp. Tác dụng phụ: XOÁ `tab` · `box` · `view` khỏi `params`
 * (không gửi máy chủ, không nằm lại trên URL).
 */
export function takeScreenIntent(params: Record<string, unknown>): { box: DeclarationBox | null; view: number } {
  if (params['tab'] === 'overdue') params['overdueOnly'] = true;
  const box = params['box'];
  const view = Number(params['view'] ?? 0);
  delete params['tab'];
  delete params['box'];
  delete params['view'];
  return {
    box: box === 'batches' || box === 'police' || box === 'personal' ? box : null,
    view: view === 1 || view === 2 ? view : 0,
  };
}

/** Đường của các màn cũ (`declaration/<con>`) ⇒ URL màn gộp giữ đúng ý (bộ lọc còn dùng được giữ lại). */
export function declarationRedirectUrl(url: string): string {
  const [path, query = ''] = url.split('#')[0].split('?');
  const marker = '/declaration/';
  const at = path.indexOf(marker);
  if (at < 0) return url;
  const base = `${path.slice(0, at)}/declaration`;
  const sub = path.slice(at + marker.length).replace(/\/+$/, '');
  const source = new URLSearchParams(query);
  const target = new URLSearchParams();
  const keep = (...keys: string[]): void => { for (const k of keys) { const v = source.get(k); if (v) target.set(k, v); } };
  switch (sub) {
    case 'overdue': keep('guestKind'); target.set('overdueOnly', 'true'); break;
    case 'export': keep('arrivalDateFrom', 'arrivalDateTo', 'guestKind', 'keyword'); target.set('status', String(DECLARATION_STATUS.Ready)); break;
    case 'process': keep('arrivalDateFrom', 'arrivalDateTo', 'keyword', 'exportId'); target.set('status', source.get('status') || String(DECLARATION_STATUS.Exported)); break;
    case 'export/batches': target.set('box', 'batches'); break;
    case 'personal-data': target.set('box', 'personal'); break;
    case 'personal-data/pending': target.set('box', 'personal'); target.set('view', '1'); break;
    case 'personal-data/expired': target.set('box', 'personal'); target.set('view', '2'); break;
    case 'guest-list': target.set('box', 'police'); break;
  }
  const q = target.toString();
  return q ? `${base}?${q}` : base;
}

/** Ô «Còn thiếu / Lỗi»: hồ sơ Lỗi hiện câu cổng / máy chủ, còn lại hiện các mục còn thiếu; không có gì ⇒ ''. */
export function issueText(row: Pick<DeclarationItemDTO, 'status' | 'errorMessage' | 'missingLabels'>): string {
  return row.status === DECLARATION_STATUS.Error ? messageText(row.errorMessage) : (row.missingLabels ?? []).join(', ');
}

/**
 * Ô «Thời gian»: hồ sơ Đã khai báo / hết hiệu lực / được miễn (máy chủ trả `minutesOverdue` null) ⇒ trống; chưa xác định hạn ⇒ nói rõ; còn lại trễ / còn bao lâu.
 */
export function timeCell(row: Pick<DeclarationItemDTO, 'status' | 'isObsolete' | 'deadlineState' | 'deadline' | 'minutesOverdue'>): { kind: 'none' | 'undetermined' | 'overdue' | 'remaining'; hours: number; minutes: number } {
  const blank = { hours: 0, minutes: 0 };
  if (row.status === DECLARATION_STATUS.Declared || row.isObsolete) return { kind: 'none', ...blank };
  if (row.deadlineState === DECLARATION_DEADLINE_STATE.Undetermined || !row.deadline) return { kind: 'undetermined', ...blank };
  if (row.minutesOverdue === null || row.minutesOverdue === undefined) return { kind: 'none', ...blank };
  return overdueParts(row.minutesOverdue, row.deadline);
}

/** Mã lỗi hồ sơ ⇒ khoá tên đọc được (không hiện mã trên màn). Trống ⇒ ''. */
export function errorCodeKey(code: string | null | undefined): string {
  if (!code) return '';
  return (DECLARATION_ERROR_CODES as readonly string[]).includes(code) ? `declaration.errorCodes.${code}` : 'declaration.errorCodes.other';
}
