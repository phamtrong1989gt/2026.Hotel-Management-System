// customer-ops.util.ts — HÀM THUẦN của đợt 2 (A-121): ẩn danh hoá F-03-05 (một khách + theo lô), gộp F-03-07, sao chép F-03-08. Không Angular / DOM — test node `scripts/tests/customer-ops.test.mjs`.
// Payload dựng ĐỦ trường của lệnh C# (lessons #13); dấu nội dung của RequestIntent CHỈ chứa Id / mã (không họ tên, số giấy tờ, lý do — dữ liệu cá nhân không vào kho trình duyệt, R-03-03-61).
// Thao tác theo DÒNG ĐANG HIỆN (lessons #19): sao chép chỉ lấy dòng đã chọn thuộc khách sạn của lượt tải gần nhất; lô chỉ lấy khách đã quét.

import {
  CUSTOMER_BATCH_MAX, CUSTOMER_BATCH_RESULT, CUSTOMER_COPY_OUTCOME, CUSTOMER_COPY_RESULT, CUSTOMER_GATE_LEVEL, CUSTOMER_REASON_MAX,
  CustomerAnonymizeBatchItem, CustomerAnonymizeBatchResult, CustomerAnonymizeCandidate, CustomerAnonymizeCandidatePage, CustomerCopyPreview, CustomerCopyPreviewRow, CustomerCopyResult, CustomerCopyResultRow,
  CustomerDTO, CustomerGateIssue, CustomerGateResult, CustomerHotelOption,
} from './customer.model';
import { formatNumberText, resolveNumberLocale } from '@core/utils/number-format.util';
import { dateOnlyText, isRowLocked, positiveIntOrNull } from './customer.util';

// ── LÝ DO (R-03-05-3, R-03-07-6) ─────────────────────────────────────────────

/** Lý do sau khi cắt khoảng trắng hai đầu (máy chủ cắt cùng cách — `CustomerErasureRules.NormalizeReason`). Không phải chuỗi ⇒ ''. */
export function normalizeReason(value: unknown): string {
  return typeof value === 'string' ? value.trim() : '';
}

/** Lỗi của ô Lý do: '' hợp lệ · 'required' trống / toàn khoảng trắng · 'tooLong' quá 500 ký tự sau khi cắt. */
export type ReasonError = '' | 'required' | 'tooLong';

/** Kiểm ô Lý do như máy chủ (1–500 ký tự sau khi cắt). */
export function reasonErrorOf(value: unknown, max: number = CUSTOMER_REASON_MAX): ReasonError {
  const text = normalizeReason(value);
  if (text.length === 0) return 'required';
  return text.length > max ? 'tooLong' : '';
}

/** Lỗi của ô Lý do theo hình dạng control lõi đọc (`{ messageKey, params? }`). */
export type ReasonValidationErrors = Record<string, { messageKey: string; params?: Record<string, unknown> }>;

/**
 * Validator của ô Lý do (dùng như `ValidatorFn`): lỗi mang `messageKey` để control lõi hiện ĐÚNG câu dưới ô (`firstFieldMessageError`).
 * `requiredKey` = câu riêng của thao tác («Bạn phải nhập lý do ẩn danh hoá» / «… gộp khách»).
 */
export function reasonValidator(requiredKey: string): (control: { value: unknown }) => ReasonValidationErrors | null {
  return (control): ReasonValidationErrors | null => {
    switch (reasonErrorOf(control.value)) {
      case 'required': return { reasonRequired: { messageKey: requiredKey } };
      case 'tooLong': return { reasonTooLong: { messageKey: 'customer.reasonTooLong', params: { max: CUSTOMER_REASON_MAX } } };
      default: return null;
    }
  };
}

/** Lỗi bắt buộc theo hình dạng control lõi đọc: khoá `required` mang `{ messageKey }` (ô radio hiện ĐÚNG câu này dưới nhóm; `getAllControlOptions` đọc khoá này để đặt dấu *). */
export type RequiredMessageErrors = { required: { messageKey: string } };

/**
 * Validator của ô «Hồ sơ giữ lại» ở hộp Gộp khách (R-03-07-5: KHÔNG chọn sẵn — người dùng phải tự chọn một trong hai hồ sơ).
 * Ô trống / không phải Id dương ⇒ `{ required: { messageKey } }` (cùng MỘT đối tượng lỗi cho mọi lượt kiểm, để pipe `translate` không thấy tham số «mới»); có Id ⇒ null.
 * Dùng như `ValidatorFn` của ô: ô đỏ + câu lỗi dưới nhóm sau khi chạm hoặc sau «Tiếp tục» (lõi `markAllAsTouched` + `focusFirstInvalid`), thay cho toast.
 *
 * @param requiredKey khoá i18n của câu «Chọn hồ sơ giữ lại»
 * @returns validator đồng bộ
 */
export function keepCustomerValidator(requiredKey: string): (control: { value: unknown }) => RequiredMessageErrors | null {
  const error: RequiredMessageErrors = { required: { messageKey: requiredKey } };
  return (control) => (positiveIntOrNull(control.value) === null ? error : null);
}

// ── GATE-11 (kết quả «Kiểm tra điều kiện» / vướng trả kèm lệnh bị chặn) ───────

const isObject = (v: unknown): v is Record<string, unknown> => v !== null && typeof v === 'object' && !Array.isArray(v);

/** Các vướng hợp lệ trong `payload.issues` (dòng thiếu mã / mức lạ bị bỏ); không có ⇒ []. */
export function issuesOf(payload: unknown): CustomerGateIssue[] {
  const list = isObject(payload) && Array.isArray(payload['issues']) ? payload['issues'] : [];
  return list.filter((x): x is CustomerGateIssue => isObject(x) && typeof x['code'] === 'string' && (x['level'] === CUSTOMER_GATE_LEVEL.block || x['level'] === CUSTOMER_GATE_LEVEL.warn));
}

/** Module đã cắt danh sách vướng (cờ «Danh sách có thể chưa đủ»). */
export function truncatedOf(payload: unknown): string[] {
  const list = isObject(payload) && Array.isArray(payload['truncatedSources']) ? payload['truncatedSources'] : [];
  return list.filter((x): x is string => typeof x === 'string' && x !== '');
}

/** Đọc kết quả «Kiểm tra điều kiện»; phản hồi lạ ⇒ null (giao diện coi như CHƯA kiểm — không mở bước xác nhận). */
export function gateResultOf(payload: unknown): CustomerGateResult | null {
  if (!isObject(payload) || !Array.isArray(payload['issues'])) return null;
  const issues = issuesOf(payload);
  return {
    operation: typeof payload['operation'] === 'number' ? payload['operation'] : 0,
    issues,
    hasBlocking: hasBlockingIssue({ hasBlocking: payload['hasBlocking'], issues }),
    truncatedSources: truncatedOf(payload),
  };
}

/** Có vướng mức CHẶN: cờ máy chủ HOẶC một dòng mức Chặn (fail-closed — một trong hai là đủ). */
export function hasBlockingIssue(result: { hasBlocking?: unknown; issues?: ReadonlyArray<{ level?: unknown }> } | null | undefined): boolean {
  if (!result) return false;
  return result.hasBlocking === true || (result.issues ?? []).some((x) => x.level === CUSTOMER_GATE_LEVEL.block);
}

/** Vướng theo mức (bảng Chặn / Cảnh báo). */
export function issuesAt(issues: ReadonlyArray<CustomerGateIssue>, level: number): CustomerGateIssue[] {
  return issues.filter((x) => x.level === level);
}

/** Khoá i18n của TÊN đọc được của bên báo vướng (`source` = mã module của máy chủ). Mã lạ ⇒ câu chung — mã kỹ thuật không lên chữ chính (dev 2026-12-24 chốt review UX S1a). */
const GATE_SOURCE_KEYS: Readonly<Record<string, string>> = {
  'MOD-03': 'customer.ops.source.customer',
  'MOD-06': 'customer.ops.source.reservation',
  'MOD-07': 'customer.ops.source.declaration',
  'MOD-09': 'customer.ops.source.eInvoice',
  'MOD-13': 'customer.ops.source.complaint',
};

/** Khoá i18n tên đọc được của một mã module báo vướng («MOD-13» ⇒ «Khiếu nại»); mã lạ / trống ⇒ khoá câu chung. */
export function gateSourceKey(source: unknown): string {
  const key = typeof source === 'string' ? source.trim() : '';
  return Object.prototype.hasOwnProperty.call(GATE_SOURCE_KEYS, key) ? GATE_SOURCE_KEYS[key] : 'customer.ops.source.other';
}

/** Số trong CÂU báo kiểu Việt Nam («1.000», «12.000») bằng bộ định dạng số của lõi; không phải số hữu hạn ⇒ ''. */
export function sentenceNumber(n: unknown): string {
  return typeof n === 'number' && Number.isFinite(n) ? formatNumberText(n, resolveNumberLocale('vi'), { min: 0, max: 0 }) : '';
}

/** Khoá theo dõi (`[trackBy]` của g-simple-table) theo `id` ổn định của dòng — ô nhập / công tắc / tick trong bảng không lệch dòng khi lật trang hay đổi danh sách. */
export const trackById = (_index: number, row: { id: number }): number => row.id;

/** Khoá theo dõi dòng kết quả lô / sao chép theo Id khách của dòng (không theo số thứ tự). */
export const trackByCustomerId = (_index: number, row: { customerId: number }): number => row.customerId;

/** Khoá theo dõi dòng Xem trước / kết quả sao chép theo Id khách NGUỒN. */
export const trackBySourceCustomerId = (_index: number, row: { sourceCustomerId: number }): number => row.sourceCustomerId;

/** Khoá theo dõi dòng so sánh hai hồ sơ theo khoá trường. */
export const trackByKey = (_index: number, row: { key: string }): string => row.key;

/** Khoá theo dõi một vướng GATE-11 (không có Id riêng): khách + bên báo + mã + câu — bảng chỉ đọc. */
export const trackGateIssue = (_index: number, row: CustomerGateIssue): string => `${row.customerId}|${row.source}|${row.code}|${row.message}`;

/**
 * Họ tên của các khách ĐÃ CHỌN trong bảng «Lập danh sách» (Id ⇒ họ tên) để bảng KẾT QUẢ lô hiện tên thay cho Id (dev 2026-12-24 chốt D9).
 * Chỉ sống trong bộ nhớ của hộp: không lưu ở storage / URL, không ghi nhật ký (dữ liệu cá nhân — R-03-03-61). Khách không được chọn không vào bảng.
 */
export function batchNamesOf(rows: ReadonlyArray<{ id: number; fullName?: string | null }>, selected: ReadonlySet<number>): Map<number, string> {
  const names = new Map<number, string>();
  for (const row of rows) if (selected.has(row.id)) names.set(row.id, typeof row.fullName === 'string' ? row.fullName : '');
  return names;
}

/** Dòng «Mô tả của các khiếu nại chưa đóng… sẽ bị ẩn danh» khi có vướng `KHIEU_NAI_CHUA_DONG` (R-03-05-9). */
export function hasOpenComplaint(issues: ReadonlyArray<CustomerGateIssue>): boolean {
  return issues.some((x) => x.code === 'KHIEU_NAI_CHUA_DONG');
}

// ── KẾT CỤC LỆNH GHI ─────────────────────────────────────────────────────────

/** Kết cục của một lần gửi lệnh ghi đợt 2 — đọc từ `readCommandOutcome` (request-intent.util) + mã của dữ liệu. */
export type OpsOutcomeKind = 'ok' | 'duplicate' | 'stale' | 'blocked' | 'fieldError' | 'refused' | 'failed';

/** Phân loại kết cục: thành công · kết quả cũ (ERR-DUP) · ERR-STATE · GATE_BLOCKED · lỗi ô (field) · từ chối khác · lỗi chung / mất phản hồi. */
export function opsOutcomeKind(outcome: { ok: boolean; duplicate: boolean; code: string; field: string; rejected: boolean }): OpsOutcomeKind {
  if (outcome.ok) return outcome.duplicate ? 'duplicate' : 'ok';
  if (outcome.code === 'ERR-STATE') return 'stale';
  if (outcome.code === 'GATE_BLOCKED') return 'blocked';
  if (outcome.field !== '') return 'fieldError';
  return outcome.rejected ? 'refused' : 'failed';
}

// ── DẤU NỘI DUNG CHO RequestIntent (chỉ Id / mã) ─────────────────────────────

/** Băm FNV-1a 32 bit (hex) — rút gọn tập Id lớn (lô ≤ 5000) cho dấu nội dung. */
export function fnv1a(text: string): string {
  let h = 0x811c9dc5;
  for (let i = 0; i < text.length; i++) {
    h ^= text.charCodeAt(i);
    h = Math.imul(h, 0x01000193) >>> 0;
  }
  return h.toString(16).padStart(8, '0');
}

/** Tập Id dương, không trùng, tăng dần (cùng cách máy chủ chuẩn hoá `CustomerIds`). */
export function uniqueIds(ids: ReadonlyArray<unknown>): number[] {
  return [...new Set(ids.map(positiveIntOrNull).filter((x): x is number => x !== null))].sort((a, b) => a - b);
}

/** Dấu của một tập Id: số phần tử + băm (không lộ danh sách). */
export function idsFingerprint(ids: ReadonlyArray<unknown>): string {
  const list = uniqueIds(ids);
  return `${list.length}:${fnv1a(list.join(','))}`;
}

/** Dấu ẩn danh hoá một khách (lý do KHÔNG vào dấu — có thể chứa dữ liệu cá nhân). */
export function anonymizeFingerprint(customerId: number): string {
  return `anonymize|${customerId}`;
}

/** Dấu gộp: cặp (giữ, bị gộp). */
export function mergeFingerprint(keepId: number, mergedId: number): string {
  return `merge|${keepId}|${mergedId}`;
}

/** Dấu lô ẩn danh hoá: tập khách đã chọn. */
export function batchFingerprint(ids: ReadonlyArray<unknown>): string {
  return `anonymize-batch|${idsFingerprint(ids)}`;
}

/** Dấu sao chép: nguồn + tập khách + tập «Vẫn tạo». */
export function copyFingerprint(sourceHotelId: number, ids: ReadonlyArray<unknown>, forceIds: ReadonlyArray<unknown>): string {
  return `copy|${sourceHotelId}|${idsFingerprint(ids)}|${idsFingerprint(forceIds)}`;
}

/** Mã gốc của lô hợp lệ cho máy chủ: 1–58 ký tự, không «#» (lô k mang «gốc#k» — R-03-05-34). */
export function isBatchRootId(id: unknown): boolean {
  return typeof id === 'string' && id.length > 0 && id.length <= 58 && !id.includes('#');
}

// ── ẨN DANH HOÁ MỘT KHÁCH (M7) ───────────────────────────────────────────────

/** Thân lệnh `AnonymizeCustomerCommand` — ĐỦ 4 trường (CheckAnonymize gửi cùng hình dạng, máy chủ bỏ qua lý do / mã). */
export interface AnonymizeCustomerPayload {
  customerId: number;
  hotelId: number | null;
  reason: string | null;
  requestId: string | null;
}

/** Dựng lệnh ẩn danh hoá; `reason` / `requestId` null ⇒ lệnh «Kiểm tra điều kiện». */
export function buildAnonymizePayload(customerId: number, hotelId: number | null, reason: unknown, requestId: string | null): AnonymizeCustomerPayload {
  return { customerId, hotelId, reason: reason === null ? null : normalizeReason(reason), requestId };
}

/** Bước của hộp ẩn danh hoá: nhập lý do → xác nhận (UI-03-05-1). */
export type AnonymizeStep = 'reason' | 'confirm';

/** Nút «Xác nhận ẩn danh hoá» dùng được: đã kiểm, không vướng chặn, lý do hợp lệ, đã tick «Tôi hiểu», không đang xử lý (UI-03-05-2/4). */
export function canConfirmAnonymize(state: { gate: CustomerGateResult | null; reason: unknown; acknowledged: boolean; busy: boolean }): boolean {
  return state.gate !== null && !hasBlockingIssue(state.gate) && reasonErrorOf(state.reason) === '' && state.acknowledged && !state.busy;
}

// ── ẨN DANH HOÁ THEO LÔ (M8) ─────────────────────────────────────────────────

/** Thân lệnh một lần quét `AnonymizeBatchPreviewCommand`. */
export interface AnonymizeBatchPreviewPayload {
  hotelId: number | null;
  createdBefore: string;
  afterId: number | null;
  snapshotMaxId: number | null;
}

/** Thân lệnh `AnonymizeBatchCommand`. */
export interface AnonymizeBatchPayload {
  hotelId: number | null;
  customerIds: number[];
  reason: string;
  requestId: string;
}

/** Thân lệnh `RetryAnonymizeBatchCommand` (lý do NHẬP LẠI — decisions #40). */
export interface RetryAnonymizeBatchPayload {
  hotelId: number | null;
  batchRequestId: string;
  reason: string;
}

/** «Tạo trước ngày» hợp lệ: có và không sau hôm nay UTC+7 (CREATED_BEFORE_INVALID). Trả ngày `yyyy-MM-dd` hoặc null. */
export function createdBeforeOf(value: unknown, today: string): string | null {
  const text = dateOnlyText(value);
  return text !== null && text <= today ? text : null;
}

/** Trạng thái quét «Lập danh sách» (dồn qua các lần gọi PreviewAnonymizeBatch). */
export interface ScanState {
  createdBefore: string;
  snapshotMaxId: number | null;
  afterId: number | null;
  scanned: number;
  total: number;
  finished: boolean;
  rows: CustomerAnonymizeCandidate[];
}

/** Bắt đầu quét cho một «Tạo trước ngày». */
export function startScan(createdBefore: string): ScanState {
  return { createdBefore, snapshotMaxId: null, afterId: null, scanned: 0, total: 0, finished: false, rows: [] };
}

/** Lệnh quét kế tiếp của trạng thái. */
export function nextScanPayload(state: ScanState, hotelId: number | null): AnonymizeBatchPreviewPayload {
  return { hotelId, createdBefore: state.createdBefore, afterId: state.afterId, snapshotMaxId: state.snapshotMaxId };
}

/**
 * Gộp một lần quét: thêm dòng (bỏ trùng theo Id), chốt mốc `snapshotMaxId` của lần đầu, tiến `afterId`. Phản hồi lạ hoặc KHÔNG tiến (lastId không lớn hơn) ⇒ coi như quét xong để không lặp vô hạn.
 */
export function applyScanPage(state: ScanState, page: CustomerAnonymizeCandidatePage | null | undefined): ScanState {
  if (!page || typeof page.lastId !== 'number') return { ...state, finished: true };
  const known = new Set(state.rows.map((x) => x.id));
  const rows = [...state.rows, ...(Array.isArray(page.rows) ? page.rows : []).filter((x) => x && typeof x.id === 'number' && !known.has(x.id))];
  const stalled = state.afterId !== null && page.lastId <= state.afterId;
  return {
    createdBefore: state.createdBefore,
    snapshotMaxId: state.snapshotMaxId ?? (typeof page.snapshotMaxId === 'number' ? page.snapshotMaxId : null),
    afterId: page.lastId,
    scanned: Math.max(state.scanned, page.scannedCount ?? 0),
    total: page.totalCount ?? state.total,
    finished: page.isFinished === true || stalled,
    rows,
  };
}

/** Lỗi của tập chọn lô: '' được · 'empty' chưa chọn · 'tooMany' quá 5000 khách (MsgBatchTooLarge). */
export function batchSelectionError(count: number): '' | 'empty' | 'tooMany' {
  if (count <= 0) return 'empty';
  return count > CUSTOMER_BATCH_MAX ? 'tooMany' : '';
}

/**
 * «Tiếp tục» / «Xác nhận» của lô (A-129 mục 4, R-03-05-31): CHỈ khi đã quét XONG (a = b), tập chọn 1–5000 và không đang ghi.
 * Đang quét ⇒ khoá (điều phối chốt fail-closed; chọn tay khi còn quét không còn xác nhận ngay được).
 */
export function canContinueBatch(state: { selected: number; busy: boolean; finished: boolean }): boolean {
  return state.finished && batchSelectionError(state.selected) === '' && !state.busy;
}

/** Chọn chỉ trong các khách ĐÃ QUÉT (Id lạ bị bỏ — lessons #19). */
export function selectedCandidateIds(selected: ReadonlySet<number>, rows: ReadonlyArray<CustomerAnonymizeCandidate>): number[] {
  return uniqueIds(rows.filter((x) => selected.has(x.id)).map((x) => x.id));
}

/** Số khách có cảnh báo trong tập chọn (danh sách cảnh báo gộp ở bước Xác nhận). */
export function warnedCount(selected: ReadonlySet<number>, rows: ReadonlyArray<CustomerAnonymizeCandidate>): number {
  return rows.filter((x) => selected.has(x.id) && (x.warningCount ?? 0) > 0).length;
}

/** Đọc kết quả lô; lạ ⇒ null. */
export function batchResultOf(payload: unknown): CustomerAnonymizeBatchResult | null {
  return isObject(payload) && Array.isArray(payload['items']) ? (payload as unknown as CustomerAnonymizeBatchResult) : null;
}

/** Số dòng theo kết quả (chip lọc Đã xử lý · Bỏ qua · Lỗi · Chưa xử lý). */
export function batchCounts(items: ReadonlyArray<CustomerAnonymizeBatchItem>): { processed: number; skipped: number; error: number; notProcessed: number } {
  const count = (r: number): number => items.filter((x) => x.result === r).length;
  return { processed: count(CUSTOMER_BATCH_RESULT.processed), skipped: count(CUSTOMER_BATCH_RESULT.skipped), error: count(CUSTOMER_BATCH_RESULT.error), notProcessed: count(CUSTOMER_BATCH_RESULT.notProcessed) };
}

/** Dòng theo chip lọc (null = mọi dòng). */
export function filterBatchItems(items: ReadonlyArray<CustomerAnonymizeBatchItem>, result: number | null): CustomerAnonymizeBatchItem[] {
  return result === null ? [...items] : items.filter((x) => x.result === result);
}

/** «Sao chép danh sách lỗi»: mỗi dòng Lỗi «Mã khách · mã lỗi» — KHÔNG họ tên (đã ẩn danh hoá / dữ liệu cá nhân). */
export function batchErrorText(items: ReadonlyArray<CustomerAnonymizeBatchItem>, label: (code: string) => string = (c) => c): string {
  return items.filter((x) => x.result === CUSTOMER_BATCH_RESULT.error).map((x) => `#${x.customerId}\t${x.resultCode ? label(x.resultCode) : ''}`).join('\n');
}

/** Phần tử của một trang (0-based) — bảng phân trang ở trình duyệt. */
export function pageSlice<T>(rows: ReadonlyArray<T>, page: number, size: number): T[] {
  const start = Math.max(0, page) * size;
  return rows.slice(start, start + size);
}

/** Số trang (tối thiểu 1). */
export function pageCountOf(total: number, size: number): number {
  return Math.max(1, Math.ceil(Math.max(0, total) / size));
}

// ── GỘP KHÁCH (M9 + M10) ─────────────────────────────────────────────────────

/** Thân lệnh `MergeCustomerCommand` — ĐỦ 7 trường; mốc `UpdatedDate` gửi lại NGUYÊN CHUỖI máy chủ trả (R-03-07-12). */
export interface MergeCustomerPayload {
  keepCustomerId: number | null;
  mergedCustomerId: number | null;
  hotelId: number | null;
  reason: string | null;
  requestId: string | null;
  expectedKeepUpdatedDate: string | null;
  expectedMergedUpdatedDate: string | null;
}

/** Hồ sơ giữ / bị gộp theo lựa chọn «Giữ hồ sơ này» (KHÔNG tự chọn — R-03-07-5); chọn chưa thuộc cặp ⇒ null. */
export function mergePair<T extends { id: number }>(a: T | null, b: T | null, keepId: number | null): { keep: T; merged: T } | null {
  if (!a || !b || a.id === b.id || keepId === null) return null;
  if (keepId === a.id) return { keep: a, merged: b };
  if (keepId === b.id) return { keep: b, merged: a };
  return null;
}

/** Dựng lệnh gộp (cả «Kiểm tra điều kiện»: `reason` / `requestId` null). */
export function buildMergePayload(
  pair: { keep: Pick<CustomerDTO, 'id' | 'updatedDate'>; merged: Pick<CustomerDTO, 'id' | 'updatedDate'> },
  hotelId: number | null, reason: unknown, requestId: string | null,
): MergeCustomerPayload {
  return {
    keepCustomerId: pair.keep.id,
    mergedCustomerId: pair.merged.id,
    hotelId,
    reason: reason === null ? null : normalizeReason(reason),
    requestId,
    expectedKeepUpdatedDate: typeof pair.keep.updatedDate === 'string' ? pair.keep.updatedDate : null,
    expectedMergedUpdatedDate: typeof pair.merged.updatedDate === 'string' ? pair.merged.updatedDate : null,
  };
}

/** «Tiếp tục» của hộp gộp: đủ hai hồ sơ hợp lệ (khác nhau, không chỉ đọc), đã chọn hồ sơ giữ, lý do hợp lệ, không đang xử lý (UI-03-07-2). */
export function canContinueMerge(state: { a: CustomerDTO | null; b: CustomerDTO | null; keepId: number | null; reason: unknown; busy: boolean }): boolean {
  const pair = mergePair(state.a, state.b, state.keepId);
  return pair !== null && !isRowLocked(pair.keep) && !isRowLocked(pair.merged) && reasonErrorOf(state.reason) === '' && !state.busy;
}

/** Ứng viên của ô tìm hồ sơ còn lại: bỏ hồ sơ A, hồ sơ chỉ đọc và dòng lạ (máy chủ đã lọc `excludeReadOnly` — lọc lại cho chắc). */
export function mergeCandidatesOf(payload: unknown, excludeId: number): CustomerDTO[] {
  const list = Array.isArray(payload) ? payload : [];
  return list.filter((x): x is CustomerDTO => isObject(x) && typeof x['id'] === 'number' && x['id'] !== excludeId && !isRowLocked(x as { isReadOnly?: unknown }));
}

/** Một hàng của bảng so sánh ba cột (Trường · A · B). */
export interface MergeCompareRow {
  key: string;
  a: string;
  b: string;
  differs: boolean;
}

/** Bảng so sánh (UI-03-07-1): họ tên, giấy tờ (loại + số nguyên văn), quốc tịch, điện thoại, email, địa chỉ, ngày sinh, hạng khách, đồng ý Email / SMS, ngày tạo. */
export function mergeCompareRows(a: CustomerDTO, b: CustomerDTO, fmt: { idType: (t: unknown) => string; yesNo: (v: boolean) => string; date: (v: unknown) => string }): MergeCompareRow[] {
  const text = (v: unknown): string => (v === null || v === undefined ? '' : String(v));
  const card = (x: CustomerDTO): string => [x.identificationCard ? fmt.idType(x.identificationType) : '', text(x.identificationCard)].filter((s) => s !== '').join(' ');
  const pick: Array<[string, (x: CustomerDTO) => string]> = [
    ['fullName', (x) => text(x.fullName)],
    ['identificationCard', card],
    ['nationalityId', (x) => text(x.nationalityName)],
    ['phone', (x) => text(x.phone)],
    ['email', (x) => text(x.email)],
    ['address', (x) => text(x.address)],
    ['birthday', (x) => fmt.date(x.birthday)],
    ['guestClassId', (x) => text(x.guestClassName)],
    ['consentEmail', (x) => fmt.yesNo(x.consentEmail === true)],
    ['consentSms', (x) => fmt.yesNo(x.consentSms === true)],
    ['createdDate', (x) => fmt.date(x.createdDate)],
  ];
  return pick.map(([key, get]) => {
    const va = get(a);
    const vb = get(b);
    return { key, a: va, b: vb, differs: va !== vb };
  });
}

// ── SAO CHÉP HỒ SƠ (M12) ─────────────────────────────────────────────────────

/** Thân lệnh `CopyCustomersCommand` — ĐỦ 5 trường (Xem trước gửi cùng hình dạng, máy chủ bỏ qua `forceCreateIds` / `requestId`). */
export interface CopyCustomersPayload {
  hotelId: number | null;
  sourceHotelId: number;
  customerIds: number[];
  forceCreateIds: number[];
  requestId: string | null;
}

/** Nút «Sao chép về khách sạn của tôi» bật khi: dòng đang hiện là khách sạn KHÁC (lý do chỉ đọc đúng `otherHotel` — không «pendingFilter» / «unknownHotel») và đã chọn ≥ 1 khách (R-03-08-2/3). */
export function copyAllowed(lockReason: string, selectedCount: number, canCopyFrom: boolean): boolean {
  return lockReason === 'otherHotel' && selectedCount > 0 && canCopyFrom;
}

/** Khách sạn đang xem có là NGUỒN được phép của «Sao chép» không (cờ `canCopyFrom` của SearchHotels — A-129 mục 3, R-03-08-4); lạ / thiếu ⇒ false (fail-closed). */
export function canCopyFromHotel(hotelOptions: unknown, hotelId: number | null): boolean {
  if (hotelId === null || !Array.isArray(hotelOptions)) return false;
  const row = hotelOptions.find((x) => x !== null && typeof x === 'object' && (x as { id?: unknown }).id === hotelId) as { canCopyFrom?: unknown } | undefined;
  return row?.canCopyFrom === true;
}

/** Khách sạn được phép làm nguồn của «Sao chép»: `canCopyFrom === true` và không phải khách sạn của vai trò; dữ liệu lạ ⇒ [] (fail-closed). */
export function copySourcesOf(hotelOptions: unknown): CustomerHotelOption[] {
  if (!Array.isArray(hotelOptions)) return [];
  return (hotelOptions as CustomerHotelOption[]).filter((x) => x !== null && typeof x === 'object' && x.canCopyFrom === true && x.isCurrent !== true && positiveIntOrNull(x.id) !== null);
}

/** Khách đã chọn THUỘC khách sạn của lượt tải gần nhất (dòng đang hiện — lessons #14 / #19). */
export function copySelection(rows: ReadonlyArray<Pick<CustomerDTO, 'id' | 'hotelId'>>, sourceHotelId: number | null): number[] {
  if (sourceHotelId === null) return [];
  return uniqueIds(rows.filter((x) => x.hotelId === sourceHotelId).map((x) => x.id));
}

/** Dựng lệnh sao chép (Xem trước: `forceCreateIds` [] và `requestId` null). */
export function buildCopyPayload(hotelId: number | null, sourceHotelId: number, customerIds: ReadonlyArray<unknown>, forceCreateIds: ReadonlyArray<unknown>, requestId: string | null): CopyCustomersPayload {
  return { hotelId, sourceHotelId, customerIds: uniqueIds(customerIds), forceCreateIds: uniqueIds(forceCreateIds), requestId };
}

/** Đọc Xem trước; lạ ⇒ null. */
export function copyPreviewOf(payload: unknown): CustomerCopyPreview | null {
  return isObject(payload) && Array.isArray(payload['rows']) ? (payload as unknown as CustomerCopyPreview) : null;
}

/** Đọc kết quả sao chép; lạ ⇒ null. */
export function copyResultOf(payload: unknown): CustomerCopyResult | null {
  return isObject(payload) && Array.isArray(payload['rows']) ? (payload as unknown as CustomerCopyResult) : null;
}

/** Khoá i18n câu «Chi tiết» của dòng Bỏ qua / Lỗi theo mã lý do của máy chủ (`CustomerCopyRules.Code*`): mỗi mã MỘT câu đọc được, không in mã thô lên màn. */
const COPY_RESULT_DETAIL_KEYS: Readonly<Record<string, string>> = {
  SOURCE_MERGED: 'customer.copy.detail.sourceMerged',
  SOURCE_ANONYMIZED: 'customer.copy.detail.sourceAnonymized',
  ALREADY_EXISTS: 'customer.copy.existing',
  DUPLICATE_WARNING: 'customer.copy.detail.duplicateWarning',
  SKIPPED_CHANGED: 'customer.copy.detail.skippedChanged',
  ROW_ERROR: 'customer.copy.detail.rowError',
};

/** Câu chung cho mã lý do lạ / thiếu của dòng Bỏ qua / Lỗi («Không sao chép được»). */
export const COPY_RESULT_DETAIL_UNKNOWN_KEY = 'customer.copy.detail.unknown';

/**
 * Khoá i18n của cột «Chi tiết» ở khối Kết quả sao chép (dev 2026-12-24 chốt R10: không in mã thô «SOURCE_MERGED»).
 * Đã sao có khách mới ⇒ «Đã tạo khách mới» (không hiện Id — S1c); Bỏ qua / Lỗi ⇒ câu đọc được theo mã lý do; mã lạ / thiếu ⇒ câu chung; Đã sao mà không có khách mới ⇒ '' (không có gì để nói).
 *
 * @param row dòng kết quả (chỉ đọc `result`, `code`, `targetCustomerId`)
 * @returns khoá i18n, hoặc '' khi không có chi tiết
 */
export function copyResultDetailKey(row: Pick<CustomerCopyResultRow, 'result' | 'code' | 'targetCustomerId'>): string {
  if (row.result === CUSTOMER_COPY_RESULT.copied) return row.targetCustomerId ? 'customer.copy.copiedTo' : '';
  const code = typeof row.code === 'string' ? row.code.trim() : '';
  return Object.prototype.hasOwnProperty.call(COPY_RESULT_DETAIL_KEYS, code) ? COPY_RESULT_DETAIL_KEYS[code] : COPY_RESULT_DETAIL_UNKNOWN_KEY;
}

/**
 * Mã gốc của dòng Bỏ qua / Lỗi để đặt ở `title` (tooltip) của ô «Chi tiết» — mã không lên chữ chính (dev chốt Q4: tooltip được giữ mã).
 *
 * @param row dòng kết quả
 * @returns mã đã cắt khoảng trắng; dòng Đã sao hoặc không có mã ⇒ ''
 */
export function copyResultDetailCode(row: Pick<CustomerCopyResultRow, 'result' | 'code'>): string {
  return row.result !== CUSTOMER_COPY_RESULT.copied && typeof row.code === 'string' ? row.code.trim() : '';
}

/** Dải đếm khối B: Hợp lệ · Cảnh báo trùng · Đã có ở đích · Không sao được (gộp + ẩn danh). */
export function copyPreviewCounts(rows: ReadonlyArray<Pick<CustomerCopyPreviewRow, 'outcome'>>): { valid: number; duplicate: number; existing: number; blocked: number } {
  const count = (o: number): number => rows.filter((x) => x.outcome === o).length;
  return {
    valid: count(CUSTOMER_COPY_OUTCOME.valid),
    duplicate: count(CUSTOMER_COPY_OUTCOME.duplicateWarning),
    existing: count(CUSTOMER_COPY_OUTCOME.alreadyExists),
    blocked: count(CUSTOMER_COPY_OUTCOME.sourceMerged) + count(CUSTOMER_COPY_OUTCOME.sourceAnonymized),
  };
}

/** «Vẫn tạo» — CHỈ dòng Cảnh báo trùng người dùng chọn (mặc định Bỏ qua — R-03-08-12). */
export function forceCreateIdsOf(rows: ReadonlyArray<Pick<CustomerCopyPreviewRow, 'sourceCustomerId' | 'outcome'>>, choices: ReadonlySet<number>): number[] {
  return uniqueIds(rows.filter((x) => x.outcome === CUSTOMER_COPY_OUTCOME.duplicateWarning && choices.has(x.sourceCustomerId)).map((x) => x.sourceCustomerId));
}

/** Số dòng SẼ GHI: Hợp lệ + Cảnh báo trùng chọn «Vẫn tạo» (0 ⇒ «Áp dụng» khoá, dải «Không có khách nào để sao chép»). */
export function copyWriteCount(rows: ReadonlyArray<Pick<CustomerCopyPreviewRow, 'sourceCustomerId' | 'outcome'>>, choices: ReadonlySet<number>): number {
  return rows.filter((x) => x.outcome === CUSTOMER_COPY_OUTCOME.valid).length + forceCreateIdsOf(rows, choices).length;
}

/**
 * Hàm làm gì: hộp ẩn danh hoá / gộp / sao chép / lô ẩn danh hoá có phải ĐÓNG khi lõi báo đổi ngữ cảnh không (A-145, lessons #25).
 * Chỉ sự kiện `account` mà đơn vị (⇒ khách sạn) hiện tại khác đơn vị lúc mở hộp ⇒ true; làm mới tài khoản / quyền CÙNG khách sạn ⇒ false (hộp giữ nguyên, người dùng không mất lý do đã gõ);
 * hộp đã đóng ⇒ false. Không tác dụng phụ.
 */
export function closesOnHotelChange(kind: string, closed: boolean, openedDepartment: number | null | undefined, currentDepartment: number | null | undefined): boolean {
  return kind === 'account' && !closed && (openedDepartment ?? 0) !== (currentDepartment ?? 0);
}
