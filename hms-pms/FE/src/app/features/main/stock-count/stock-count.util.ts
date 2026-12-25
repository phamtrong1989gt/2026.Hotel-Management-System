// stock-count.util.ts — HÀM THUẦN của module Kiểm kê (#39): kiểm ô (R-12-04-5/6/15, R-12-06-7/17/27), đếm mù (DEV CHỐT 1), theo dõi số đếm đã sửa theo trang (R-12-04-18),
// thân lệnh so sánh-rồi-ghi (R-12-04-35), tồn đã hiện của Xác nhận tồn mới / Duyệt (R-12-04-34, R-12-06-11), quyền người thứ hai (R-12-06-4), phân loại kết cục lệnh, đọc tham số mở từ màn tồn kho #38.
// KHÔNG gọi Angular / HTTP — test bằng node (scripts/tests/stock-count-util.test.mjs).
import {
  STOCK_COUNT_DECIMALS, STOCK_COUNT_LINE_RESULT, STOCK_COUNT_NOTE_MAX, STOCK_COUNT_QUANTITY_MAX, STOCK_COUNT_REASON_MAX, STOCK_COUNT_RESOLVE_MAX, STOCK_COUNT_RESULT, STOCK_COUNT_STATUS,
  STOCK_COUNT_STATUS_KEYS, STOCK_COUNT_THRESHOLD_MAX,
  PostStockCountPayload, StockCountDTO, StockCountDetailDTO, StockCountDraftLinePayload, StockCountExpectedStockPayload, StockCountLineDTO, StockCountPrefill, StockCountStatePayload,
  StockCountWarehouseDTO,
} from './stock-count.model';

/** Số hữu hạn từ giá trị ô (chuỗi rỗng / null ⇒ null). */
export function numberOrNull(v: unknown): number | null {
  if (v === null || v === undefined || v === '') return null;
  const n = typeof v === 'number' ? v : Number(v);
  return Number.isFinite(n) ? n : null;
}

/** Id > 0 hoặc null. */
export function idOrNull(v: unknown): number | null {
  const n = numberOrNull(v);
  return n !== null && Number.isInteger(n) && n > 0 ? n : null;
}

/** Số đếm (R-12-04-15): trống hợp lệ khi lưu nháp; 0…9,999,999.999, tối đa 3 chữ số thập phân. */
export function countError(v: unknown): 'countInvalid' | null {
  if (v === null || v === undefined || v === '') return null;
  const n = numberOrNull(v);
  if (n === null || n < 0 || n > STOCK_COUNT_QUANTITY_MAX) return 'countInvalid';
  const scaled = n * 10 ** STOCK_COUNT_DECIMALS;
  return Math.abs(scaled - Math.round(scaled)) > 1e-6 ? 'countInvalid' : null;
}

/** Chữ đã cắt (null / không phải chuỗi ⇒ ''). */
export function trimmed(v: unknown): string {
  return typeof v === 'string' ? v.trim() : '';
}

/** Lý do kiểm kê (R-12-04-5). */
export function reasonIssue(v: unknown): 'required' | 'tooLong' | null {
  const t = trimmed(v);
  if (t === '') return 'required';
  return t.length > STOCK_COUNT_REASON_MAX ? 'tooLong' : null;
}

/** Ghi chú dòng ≤ 400 (R-12-04-6). */
export function lineNoteTooLong(v: unknown): boolean {
  return trimmed(v).length > STOCK_COUNT_NOTE_MAX;
}

/** Ghi chú duyệt / lý do từ chối (R-12-06-7, 17). */
export function resolveNoteIssue(v: unknown): 'required' | 'tooLong' | null {
  const t = trimmed(v);
  if (t === '') return 'required';
  return t.length > STOCK_COUNT_RESOLVE_MAX ? 'tooLong' : null;
}

/** Ngưỡng CF-21 khi bật công tắc (R-12-06-27): số nguyên ≥ 0, ≤ 13 chữ số. */
export function thresholdIssue(v: unknown): 'invalid' | 'tooLong' | null {
  const n = numberOrNull(v);
  if (n === null || n < 0 || !Number.isInteger(n)) return 'invalid';
  return n > STOCK_COUNT_THRESHOLD_MAX ? 'tooLong' : null;
}

/** Khoá i18n của một trạng thái phiếu. */
export function statusKey(status: unknown): string {
  return STOCK_COUNT_STATUS_KEYS[Number(status)] ?? 'draft';
}

/** Dòng còn cần ghi (Chưa ghi / Tồn đã đổi — R-12-04-20). */
export function needsPosting(result: unknown): boolean {
  return result === STOCK_COUNT_LINE_RESULT.NotPosted || result === STOCK_COUNT_LINE_RESULT.StockChanged;
}

/** Ô Số đếm / Ghi chú / Bỏ dòng sửa được: CHỈ phiếu Nháp và dòng cần ghi (R-12-04-17). */
export function lineEditable(status: unknown, result: unknown): boolean {
  return status === STOCK_COUNT_STATUS.Draft && needsPosting(result);
}

/** ĐẾM MÙ (DEV CHỐT 1): dòng mà máy chủ KHÔNG trả tồn sổ ⇒ ô tồn / lệch / giá trị lệch hiện «—» (không tự tính từ dữ liệu khác). */
export function stockShown(line: Pick<StockCountLineDTO, 'stockHidden' | 'expectedStock'>): boolean {
  return !line.stockHidden && line.expectedStock !== null && line.expectedStock !== undefined;
}

/** Bản sửa chưa lưu của một dòng (giá trị ô Số đếm / Ghi chú đang hiện). */
export interface LineEdit { countedQuantity: number | null; note: string | null }

/** Giá trị đang hiện của một dòng: bản sửa nếu có, không thì giá trị đã lưu. */
export function currentOf(line: Pick<StockCountLineDTO, 'id' | 'countedQuantity' | 'note'>, edits: ReadonlyMap<number, LineEdit>): LineEdit {
  return edits.get(line.id) ?? { countedQuantity: line.countedQuantity ?? null, note: line.note ?? null };
}

/** Các dòng THẬT SỰ đổi so với giá trị đã lưu (R-12-04-18 «số đếm, ghi chú của các dòng đã sửa trong trang») — đúng thân lệnh Lưu nháp. */
export function changedLines(lines: readonly Pick<StockCountLineDTO, 'id' | 'countedQuantity' | 'note'>[], edits: ReadonlyMap<number, LineEdit>): StockCountDraftLinePayload[] {
  const out: StockCountDraftLinePayload[] = [];
  for (const line of lines) {
    const edit = edits.get(line.id);
    if (!edit) continue;
    const note = trimmed(edit.note) || null;
    const savedNote = trimmed(line.note) || null;
    if (edit.countedQuantity !== (line.countedQuantity ?? null) || note !== savedNote) out.push({ lineId: line.id, countedQuantity: edit.countedQuantity, note });
  }
  return out;
}

/** Có dòng nào đang có số đếm / ghi chú sai ⇒ chặn Lưu nháp, Ghi phiếu và đổi trang (R-12-04-18). */
export function hasInvalidEdit(edits: ReadonlyMap<number, LineEdit>, badInputs: ReadonlySet<number>): boolean {
  if (badInputs.size > 0) return true;
  for (const e of edits.values()) if (countError(e.countedQuantity) || lineNoteTooLong(e.note)) return true;
  return false;
}

/** Phần chung của lệnh so sánh-rồi-ghi theo đầu phiếu ĐÃ NẠP (R-12-04-35). */
export function statePayload(count: Pick<StockCountDTO, 'id' | 'status' | 'updatedDate'>, requestId: string): StockCountStatePayload {
  return { id: count.id, expectedStatus: count.status, expectedUpdatedDate: count.updatedDate ?? null, requestId };
}

/** Thân lệnh Ghi phiếu (Lines rỗng — R-12-04-21) / Xác nhận tồn mới (Lines = tồn lúc ghi đã hiện — R-12-04-34). */
export function postPayload(count: Pick<StockCountDTO, 'id' | 'status' | 'updatedDate'>, systemDate: string | null, lines: StockCountExpectedStockPayload[], requestId: string): PostStockCountPayload {
  return { ...statePayload(count, requestId), expectedDate: systemDate, lines };
}

/** Xác nhận tồn mới: dòng Tồn đã đổi ĐÃ HIỆN ⇒ ExpectedStock = tồn lúc ghi đã hiện (R-12-04-34). */
export function confirmItems(lines: readonly Pick<StockCountLineDTO, 'id' | 'result' | 'stockAtPosting'>[]): StockCountExpectedStockPayload[] {
  return lines
    .filter((l) => l.result === STOCK_COUNT_LINE_RESULT.StockChanged && typeof l.stockAtPosting === 'number')
    .map((l) => ({ lineId: l.id, expectedStock: l.stockAtPosting as number }));
}

/** Một dòng của bảng «Xác nhận tồn mới và ghi lại» (D5b, dev chốt review UX 2026-12-24): Sản phẩm · tồn lúc đếm · tồn lúc ghi · số đếm · lệch mới. */
export interface StockCountConfirmRow {
  id: number;
  productName: string;
  expected: number | null;
  atPosting: number | null;
  counted: number | null;
  /** Lệch mới = số đếm − tồn lúc ghi; thiếu một trong hai ⇒ null. */
  diff: number | null;
}

/** Dòng Tồn đã đổi → dòng bảng xác nhận (cùng phép tính «lệch mới» của câu cũ: số đếm − tồn lúc ghi). */
export function confirmRows(lines: readonly Pick<StockCountLineDTO, 'id' | 'productName' | 'expectedStock' | 'stockAtPosting' | 'countedQuantity'>[]): StockCountConfirmRow[] {
  return lines.map((l) => ({
    id: l.id, productName: l.productName, expected: l.expectedStock, atPosting: l.stockAtPosting, counted: l.countedQuantity,
    diff: l.countedQuantity !== null && l.stockAtPosting !== null ? l.countedQuantity - l.stockAtPosting : null,
  }));
}

/** Duyệt: dòng cần ghi ĐÃ HIỆN ở màn ⇒ ExpectedStock = tồn hiện tại đã hiện; dòng chưa hiện không gửi (máy chủ dùng giá trị đã lưu — R-12-06-11). */
export function approveItems(seen: ReadonlyMap<number, Pick<StockCountLineDTO, 'id' | 'result' | 'currentStock'>>): StockCountExpectedStockPayload[] {
  const out: StockCountExpectedStockPayload[] = [];
  for (const l of seen.values()) if (needsPosting(l.result) && typeof l.currentStock === 'number') out.push({ lineId: l.id, expectedStock: l.currentStock });
  return out;
}

/** Người xem là người lập hoặc người gửi (R-12-06-4) — khoá Duyệt / Từ chối ở giao diện (máy chủ kiểm lại). */
export function isOwner(detail: Pick<StockCountDTO, 'createdUser' | 'submittedUser'>, userId: unknown): boolean {
  const me = Number(userId);
  return Number.isFinite(me) && (me === detail.createdUser || me === detail.submittedUser);
}

/** Nút Duyệt bật: phiếu Chờ duyệt, người thứ hai, có ngày hệ thống, chưa quá ngày (R-12-06-4, 8). */
export function approveAllowed(detail: Pick<StockCountDetailDTO, 'status' | 'canResolve' | 'isOverdue' | 'systemDate'>): boolean {
  return detail.status === STOCK_COUNT_STATUS.PendingApproval && detail.canResolve && !detail.isOverdue && !!detail.systemDate;
}

/** Nút Từ chối bật: phiếu Chờ duyệt, người thứ hai (phiếu qua ngày vẫn Từ chối được — R-12-06-9). */
export function rejectAllowed(detail: Pick<StockCountDetailDTO, 'status' | 'canResolve'>): boolean {
  return detail.status === STOCK_COUNT_STATUS.PendingApproval && detail.canResolve;
}

/** Nút Ghi phiếu bật (R-12-04-9, 20): Nháp, có ngày hệ thống, có dòng. Thiếu hoặc sai số đếm KHÔNG khoá nút — bấm thì chỉ ra ô lỗi (dev duyệt 2026-12-14, L6). */
export function postAllowed(detail: Pick<StockCountDetailDTO, 'status' | 'systemDate' | 'lineCount'>): boolean {
  return detail.status === STOCK_COUNT_STATUS.Draft && !!detail.systemDate && detail.lineCount > 0;
}

/** Số dòng còn chưa đếm kể cả số vừa gõ chưa lưu: số của máy chủ, chỉnh theo bản sửa của các dòng cần ghi đang hiện (R-12-04-15). */
export function missingNow(serverMissing: number, lines: readonly Pick<StockCountLineDTO, 'id' | 'countedQuantity' | 'result'>[], edits: ReadonlyMap<number, LineEdit>): number {
  let missing = serverMissing;
  for (const line of lines) {
    const edit = edits.get(line.id);
    if (!edit || !needsPosting(line.result)) continue;
    const saved = line.countedQuantity ?? null;
    if (saved === null && edit.countedQuantity !== null) missing--;
    else if (saved !== null && edit.countedQuantity === null) missing++;
  }
  return Math.max(0, missing);
}

/** Bộ lọc dòng của màn đếm (L4). */
export type StockCountCountFilter = 'all' | 'missing' | 'changed';
/** Bộ lọc dòng của màn xem (L4; «Tồn đã đổi» bổ sung 2026-12-14). */
export type StockCountViewFilter = 'all' | 'diff' | 'changed' | 'over';

/** Trang đang xem không còn dòng nào vì đã vượt trang cuối ⇒ số trang cuối cần nạp lại; còn lại null. */
export function pageBeyondEnd(page: number, pageSize: number, total: number, rows: number): number | null {
  if (rows > 0 || page <= 1) return null;
  const last = Math.max(1, Math.ceil(total / pageSize));
  return last < page ? last : null;
}

/** Đang lọc «Chưa đếm»: các dòng của trang đang xem đã có số đếm rời khỏi tập lọc ở máy chủ, nên trang SAU phải lùi lại để không nhảy qua dòng chưa xem. */
export function pageAfterCounted(target: number, current: number, pageSize: number, counted: number): number {
  return target > current && counted > 0 ? Math.max(current, target - Math.ceil(counted / pageSize)) : target;
}

/** Tham số chung của một trang dòng (bỏ từ khoá trống). */
function pageQuery(stockCountId: number, key: string, pageIndex: number, pageSize: number): Record<string, unknown> {
  const q: Record<string, unknown> = { stockCountId, pageIndex, pageSize };
  if (key.trim()) q['key'] = key.trim();
  return q;
}

/** Tham số GET SearchLines của màn đếm: chip «Chưa đếm» = notCounted, «Tồn đã đổi» = result (R-12-04-44). */
export function countLineQuery(stockCountId: number, filter: StockCountCountFilter, key: string, pageIndex: number, pageSize: number): Record<string, unknown> {
  const q = pageQuery(stockCountId, key, pageIndex, pageSize);
  if (filter === 'missing') q['notCounted'] = true;
  if (filter === 'changed') q['result'] = STOCK_COUNT_LINE_RESULT.StockChanged;
  return q;
}

/** Tham số GET SearchLines của màn xem: chip «Có lệch» = hasDifference, «Tồn đã đổi» = result, «Vượt ngưỡng» = overThreshold (R-12-06-36). */
export function viewLineQuery(stockCountId: number, filter: StockCountViewFilter, key: string, pageIndex: number, pageSize: number): Record<string, unknown> {
  const q = pageQuery(stockCountId, key, pageIndex, pageSize);
  if (filter === 'diff') q['hasDifference'] = true;
  if (filter === 'changed') q['result'] = STOCK_COUNT_LINE_RESULT.StockChanged;
  if (filter === 'over') q['overThreshold'] = true;
  return q;
}

/** Chữ nút dòng của danh sách. */
export type StockCountListAction = 'count' | 'review' | 'view';

/** Nút dòng theo trạng thái (L2): Nháp ⇒ «Đếm» (người được sửa / ghi); Chờ duyệt ⇒ «Duyệt» (người được Duyệt / Từ chối); còn lại ⇒ «Xem». */
export function listActionKind(status: unknown, can: { count: boolean; resolve: boolean }): StockCountListAction {
  if (status === STOCK_COUNT_STATUS.Draft && can.count) return 'count';
  if (status === STOCK_COUNT_STATUS.PendingApproval && can.resolve) return 'review';
  return 'view';
}

/** Đường dẫn cũ «…/stock-count/approve» (danh sách duyệt đã gộp — L1) → danh sách phiếu: có `?id=` ⇒ chỉ mang id (mở đúng phiếu theo trạng thái thật); không ⇒ lọc «Chờ duyệt». */
export function stockCountApproveUrl(url: string): string {
  const [path, query = ''] = url.split('?');
  const id = idOrNull(new URLSearchParams(query).get('id'));
  const base = path.replace(/\/approve\/?$/, '');
  return id === null ? `${base}?status=${STOCK_COUNT_STATUS.PendingApproval}` : `${base}?id=${id}`;
}

/** Xoá phiếu nháp hiện (R-12-04-39): Nháp và chưa có dòng Đã ghi / Khớp / Bỏ qua. */
export function deleteAllowed(detail: Pick<StockCountDetailDTO, 'status' | 'doneLineCount'>): boolean {
  return detail.status === STOCK_COUNT_STATUS.Draft && detail.doneLineCount === 0;
}

/** Kho mặc định của hộp lập phiếu: kho điền sẵn nếu còn dùng, không thì Kho chính đang dùng, không thì kho đang dùng đầu tiên (R-12-04-3). */
export function defaultWarehouseId(warehouses: readonly StockCountWarehouseDTO[], preferred: number | null): number | null {
  const active = warehouses.filter((w) => w.isActive);
  if (preferred !== null && active.some((w) => w.id === preferred)) return preferred;
  return active.find((w) => w.isMain)?.id ?? active[0]?.id ?? null;
}

/** Đọc tham số mở từ màn tồn kho #38 (`?productId=&warehouseId=` — R-12-04-8); lạ ⇒ null. */
export function prefillOf(query: Record<string, unknown>): StockCountPrefill | null {
  const productId = idOrNull(query['productId']);
  if (productId === null) return null;
  return { productId, warehouseId: idOrNull(query['warehouseId']) };
}

/** Kiểu kết cục của một lần gửi lệnh (đọc từ readCommandOutcome của features/shared). */
export type StockCountOutcomeKind = 'ok' | 'dup' | 'state' | 'day' | 'busy' | 'field' | 'lines' | 'error';

/** Phân loại kết cục theo mã máy chủ. */
export function outcomeKind(ok: boolean, code: string, field: string, hasLineErrors: boolean): StockCountOutcomeKind {
  if (ok) return code === STOCK_COUNT_RESULT.Dup ? 'dup' : 'ok';
  if (code === STOCK_COUNT_RESULT.State) return 'state';
  if (code === STOCK_COUNT_RESULT.Day || code === STOCK_COUNT_RESULT.Input) return 'day';
  if (code === STOCK_COUNT_RESULT.Busy) return 'busy';
  if (hasLineErrors) return 'lines';
  return field !== '' ? 'field' : 'error';
}

/** ERR-DUP chỉ coi là «xong đúng lần đang làm» khi chính nơi này đã gửi mã đó, cùng nội dung và bản ghi trả về khớp (lessons #22 — isSameDuplicate). */
export function dupAccepted(attempt: { ownRepeat: boolean; sameContent: boolean }, matches: boolean): boolean {
  return attempt.ownRepeat && attempt.sameContent && matches;
}

/** Dừng sau một await (lessons #25): hộp đã đóng, khách sạn đổi, hoặc hộp «bỏ thay đổi» đang mở. */
export function mustStop(destroyed: boolean, turn: unknown, now: unknown, unsavedOpen: boolean): boolean {
  return destroyed || turn !== now || unsavedOpen;
}

/** Dấu nội dung ổn định của một thân lệnh (bỏ requestId) — khoá của lần chờ RequestId. */
export function fingerprintOf(draft: object): string {
  const clean = (v: unknown): unknown => {
    if (Array.isArray(v)) return v.map(clean);
    if (v && typeof v === 'object') return Object.fromEntries(Object.keys(v).filter((k) => k !== 'requestId').sort().map((k) => [k, clean((v as Record<string, unknown>)[k])]));
    return v;
  };
  return JSON.stringify(clean(draft));
}

/** Tham số câu tóm tắt sau Ghi phiếu / Duyệt (UI M4: «Đã ghi X dòng · Khớp Y · Tồn đã đổi Z · Bỏ qua W»). */
export function summaryParams(saved: { postedCount?: number; matchedCount?: number; stockChangedCount?: number; skippedCount?: number; notPostedCount?: number } | null): Record<string, number> {
  return {
    posted: saved?.postedCount ?? 0, matched: saved?.matchedCount ?? 0, changed: saved?.stockChangedCount ?? 0, skipped: saved?.skippedCount ?? 0, notPosted: saved?.notPostedCount ?? 0,
  };
}

/** yyyy-MM-dd → dd/MM/yyyy (lạ ⇒ ''). */
export function formatDmy(v: unknown): string {
  const m = typeof v === 'string' ? /^(\d{4})-(\d{2})-(\d{2})/.exec(v.trim()) : null;
  return m ? `${m[3]}/${m[2]}/${m[1]}` : '';
}

/** Ngày thuần yyyy-MM-dd của một chuỗi ngày máy chủ (lạ ⇒ null) — gửi làm ExpectedDate. */
export function dateOnly(v: unknown): string | null {
  const m = typeof v === 'string' ? /^(\d{4}-\d{2}-\d{2})/.exec(v.trim()) : null;
  return m ? m[1] : null;
}

/** Lỗi dưới dòng do máy chủ trả (COUNT_INVALID / Lưu nháp sai): LineId → câu. */
export function lineErrorsOf(lines: readonly { lineId: number; message: string | null }[] | null | undefined): Map<number, string> {
  const map = new Map<number, string>();
  for (const l of lines ?? []) if (l.message) map.set(l.lineId, l.message);
  return map;
}

/** Kết cục một lần gõ ô Số đếm (A-139 (4)): ô báo lỗi (`moneyInput` của lõi, `countInvalid` của màn) ⇒ `bad`, GIỮ bản sửa cũ (không coi null của chuỗi xấu là «xoá số đếm» — lessons #18). */
export function countInputState(value: unknown, errors: Record<string, unknown> | null | undefined): { bad: boolean; value: number | null } {
  // `countRequired` (ô trống sau khi bấm Ghi phiếu) không phải chuỗi xấu: xoá số đếm vẫn là một bản sửa.
  if (errors && Object.keys(errors).some((k) => k !== 'countRequired')) return { bad: true, value: null };
  const n = numberOrNull(value);
  if (n === null && value !== null && value !== undefined && value !== '') return { bad: true, value: null };
  return countError(n) ? { bad: true, value: null } : { bad: false, value: n };
}

/** Sau Lưu nháp NGẦM thành công: mốc sửa / trạng thái mới của phiếu lấy từ kết quả — lệnh kế tiếp gửi đúng mốc, không ERR-STATE (review #39 major 4). */
export function applySavedStamp<T extends { updatedDate: string | null; status: number }>(detail: T, saved: { updatedDate?: string | null; status?: number | null } | null | undefined): T {
  if (!saved) return detail;
  return { ...detail, updatedDate: saved.updatedDate ?? detail.updatedDate, status: typeof saved.status === 'number' ? saved.status : detail.status };
}

/** Sau Lưu nháp: ghi giá trị đã lưu vào dòng đang hiện và bỏ bản sửa của các dòng đó (không nạp lại trang cũ — review #39 minor 9). */
export function mergeSavedLines<T extends { id: number; countedQuantity: number | null; note: string | null }>(lines: readonly T[], saved: readonly StockCountDraftLinePayload[], edits: Map<number, LineEdit>): T[] {
  const byId = new Map(saved.map((x) => [x.lineId, x]));
  for (const id of byId.keys()) edits.delete(id);
  return lines.map((l) => {
    const s = byId.get(l.id);
    return s ? { ...l, countedQuantity: s.countedQuantity, note: s.note } : l;
  });
}
