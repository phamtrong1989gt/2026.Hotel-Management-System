// complaint.util.ts — HÀM THUẦN của module Khiếu nại (#41): tham số lọc gửi BE (chip chọn nhiều, khoảng ngày, chuỗi tìm), điều kiện hiện nút theo trạng thái (F-13-02 M1, F-13-03 M1), dựng thân lệnh LUÔN đủ trường
// (lessons #13), dấu nội dung + kết cục lệnh ghi (lessons #22), dừng sau await (lessons #25), ô tiền bị từ chối không coi là trống (lessons #18), số dư bill / trần đền bù. KHÔNG Angular — test node `complaint-util.test.mjs`.
import { isSameDuplicate, type RequestAttempt } from '../../shared/request-intent.util';
import {
  COMPLAINT_KEYWORD_MAX, COMPLAINT_MAIN_FOLIO, COMPLAINT_OPEN_ROOM_STATUSES, COMPLAINT_REASON_MAX, COMPLAINT_ROOM_STATUS_KEYS, COMPLAINT_SEVERITY_KEYS, COMPLAINT_STATUS, COMPLAINT_STATUS_KEYS,
  COMPLAINT_TEXT_MAX, COMPLAINT_UNRESOLVED, ComplaintBillDTO, ComplaintCompensationContextDTO, ComplaintDetailDTO, ComplaintLinkKind, ComplaintRoomDTO, AssignComplaintPayload, CompensateComplaintPayload,
  ComplaintStatePayload, CreateComplaintPayload, EditComplaintPayload, LinkComplaintTransactionPayload, ReopenComplaintPayload, ResolveComplaintPayload, UnlinkComplaintTransactionPayload,
} from './complaint.model';

/** Mã kết quả của hợp đồng lệnh ghi (CommandRequestGuard / ComplaintRules / FolioRules). */
export const COMPLAINT_CODES = { Ok: 'OK', Dup: 'ERR-DUP', State: 'ERR-STATE', Busy: 'ERR-BUSY', Day: 'ERR-DAY', Duplicate: 'COMPLAINT_DUPLICATE' } as const;

// ───────────────────────────── Nhãn ─────────────────────────────

/** Khoá dịch của trạng thái khiếu nại (giá trị lạ ⇒ `unknown`, không đoán nhóm — CR-11). */
export function statusKey(status: number | null | undefined): string {
  return COMPLAINT_STATUS_KEYS[status ?? -1] ?? 'unknown';
}

/** Khoá dịch của mức độ. */
export function severityKey(severity: number | null | undefined): string {
  return COMPLAINT_SEVERITY_KEYS[severity ?? -1] ?? 'unknown';
}

/** Khoá dịch của trạng thái phòng-đơn / đơn. */
export function roomStatusKey(status: number | null | undefined): string {
  return COMPLAINT_ROOM_STATUS_KEYS[status ?? -1] ?? 'unknown';
}

/** Khiếu nại thuộc nhóm «Chưa xử lý xong» (Open / InProgress). */
export function isUnresolved(status: number | null | undefined): boolean {
  return status !== null && status !== undefined && COMPLAINT_UNRESOLVED.includes(status);
}

// ───────────────────────────── Danh sách ─────────────────────────────

/** Tham số chip mặc định «Chưa xử lý xong» = «0,2» (decisions #17; chip chế độ chọn nhiều ghi chuỗi nối phẩy, id tăng dần). */
export function defaultStatusParam(): string {
  return [...COMPLAINT_UNRESOLVED].sort((a, b) => a - b).join(',');
}

/** Đọc tham số trạng thái (chuỗi «0,2», số, mảng) thành danh sách id hợp lệ, không trùng, tăng dần. */
export function parseStatusList(raw: unknown): number[] {
  const parts = Array.isArray(raw) ? raw : raw === null || raw === undefined || raw === '' ? [] : String(raw).split(',');
  const ids = parts.map((p) => Number(String(p).trim())).filter((n) => Number.isInteger(n) && COMPLAINT_STATUS_KEYS[n] !== undefined);
  return [...new Set(ids)].sort((a, b) => a - b);
}

/**
 * Dựng tham số GỬI BE từ bộ lọc màn (KHÔNG đổi `params` của màn): `status` thành MẢNG (HttpParams lặp khoá `status=0&status=2` — Command BE `List<EComplaintStatus>` không có binder dấu phẩy),
 * chuỗi tìm cắt khoảng trắng, giá trị rỗng bị bỏ. KHÔNG tự chặn (2026-12-06, `_pending` g-cell-find): ô chữ không gõ quá 100 (`findText({ maxLength })`); chuỗi dài / khoảng ngày
 * ngược lọt qua URL GỬI NGUYÊN ⇒ máy chủ từ chối (R-13-04-7, -11 — `ResolveFilterAsync`) và màn hiện câu ở vùng rỗng của lưới (`showSearchRejection`) — không còn lặng lẽ.
 */
export function toSearchQuery(params: Record<string, unknown>): { query: Record<string, unknown> } {
  const query: Record<string, unknown> = {};
  for (const [key, value] of Object.entries(params)) {
    if (value === null || value === undefined || value === '') continue;
    query[key] = value;
  }
  if ('status' in query) {
    const ids = parseStatusList(query['status']);
    if (ids.length) query['status'] = ids; else delete query['status'];
  }
  if (typeof query['keyword'] === 'string') {
    const text = (query['keyword'] as string).trim();
    if (text === '') delete query['keyword']; else query['keyword'] = text;
  }
  return { query };
}

/** Phần ngày `yyyy-MM-dd` của một giá trị (chuỗi ngày / ngày giờ, Date); không đọc được ⇒ null. */
export function toDateOnly(value: unknown): string | null {
  if (value instanceof Date) {
    if (Number.isNaN(value.getTime())) return null;
    const pad = (n: number) => String(n).padStart(2, '0');
    return `${value.getFullYear()}-${pad(value.getMonth() + 1)}-${pad(value.getDate())}`;
  }
  if (typeof value !== 'string') return null;
  const m = /^(\d{4})-(\d{2})-(\d{2})/.exec(value.trim());
  return m ? `${m[1]}-${m[2]}-${m[3]}` : null;
}

/** Đến ngày nhỏ hơn Từ ngày (đủ hai đầu). */
export function dateRangeInverted(from: unknown, to: unknown): boolean {
  const a = toDateOnly(from);
  const b = toDateOnly(to);
  return !!a && !!b && b < a;
}

/** Khoá phân trang / sắp xếp / chip — KHÔNG tính vào «Xóa bộ lọc (n)» (UI-13-04-5). */
const NON_FILTER_KEYS = new Set(['pageIndex', 'pageSize', 'sortby', 'sorttype', 'status']);

/** Số bộ lọc đang bật ngoài chip trạng thái; khoảng ngày Từ–Đến tính MỘT (F-13-04 M1). */
export function activeFilterCount(params: Record<string, unknown>): number {
  const keys = Object.keys(params).filter((k) => !NON_FILTER_KEYS.has(k) && params[k] !== null && params[k] !== undefined && params[k] !== '');
  const dateKeys = keys.filter((k) => k === 'createdDateFrom' || k === 'createdDateTo');
  return keys.length - dateKeys.length + (dateKeys.length ? 1 : 0);
}

/** Ba thẻ đếm bấm được (UI-13-04-2): đặt chip «Chưa xử lý xong» và — tuỳ thẻ — Mức Cao / Người phụ trách là tôi; các bộ lọc khác về mặc định. */
export function tileParams(tile: 'open' | 'high' | 'mine', me: number | null, pageSize: number): Record<string, unknown> {
  const params: Record<string, unknown> = { pageIndex: 1, pageSize, status: defaultStatusParam() };
  if (tile === 'high') params['severity'] = 2;
  if (tile === 'mine' && me !== null && me > 0) params['assignedUserId'] = me;
  return params;
}

// ───────────────────────────── Nút theo trạng thái (F-13-03 M1, F-13-02 M1) ─────────────────────────────

export interface ComplaintDetailActions {
  edit: boolean;
  assign: boolean;
  start: boolean;
  /** Bắt đầu xử lý hiện nhưng khoá (chưa có người phụ trách — R-13-03-8). */
  startBlocked: boolean;
  resolve: boolean;
  reopen: boolean;
}

/** Nút đầu hộp chi tiết theo trạng thái (UI-13-03-2): Sửa / Phân công / Đã xử lý xong khi chưa xong; Bắt đầu xử lý khi Open; Mở lại khi Resolved. */
export function detailActions(d: Pick<ComplaintDetailDTO, 'status' | 'assignedUserId'>): ComplaintDetailActions {
  const open = isUnresolved(d.status);
  const isOpen = d.status === COMPLAINT_STATUS.Open;
  return {
    edit: open, assign: open, start: isOpen, startBlocked: isOpen && !d.assignedUserId, resolve: open, reopen: d.status === COMPLAINT_STATUS.Resolved,
  };
}

export type CompensationBlock = 'notConfigured' | 'ended' | 'stateUnknown' | null;

export interface CompensationButtons {
  post: boolean;
  /** Lý do khoá nút Ghi đền bù (chú thích dưới nút) hoặc null. */
  postBlock: CompensationBlock;
  link: boolean;
  unlink: boolean;
}

/** Nút trong khối Đền bù (F-13-02 M1): chỉ khi chưa xử lý xong; Ghi / Gắn khi chưa có đền bù hiệu lực; Gỡ gắn khi có `TransactionId` (kể cả giao dịch đã huỷ). */
export function compensationButtons(d: Pick<ComplaintDetailDTO, 'status' | 'hasActiveCompensation' | 'transactionId' | 'compensationConfigured' | 'hasOpenRoom' | 'reservationStateUnknown'>): CompensationButtons {
  const open = isUnresolved(d.status);
  const free = open && !d.hasActiveCompensation;
  const postBlock: CompensationBlock = !d.compensationConfigured ? 'notConfigured' : d.reservationStateUnknown ? 'stateUnknown' : !d.hasOpenRoom ? 'ended' : null;
  return { post: free, postBlock: free ? postBlock : null, link: free, unlink: open && d.transactionId !== null && d.transactionId !== undefined };
}

/** Nút trong khối Hoàn tiền (F-13-03 M1): Gắn khi chưa xong và chưa có hoàn tiền hiệu lực; Gỡ gắn khi có `RefundTransactionId` và chưa xong. */
export function refundButtons(d: Pick<ComplaintDetailDTO, 'status' | 'hasActiveRefund' | 'refundTransactionId'>): { link: boolean; unlink: boolean } {
  const open = isUnresolved(d.status);
  return { link: open && !d.hasActiveRefund, unlink: open && d.refundTransactionId !== null && d.refundTransactionId !== undefined };
}

/** Ô Đơn ở hộp Sửa khoá khi khiếu nại đã gắn đền bù hoặc hoàn tiền (R-13-01-18 — «Đã gắn giao dịch, gỡ gắn để đổi đơn»). */
export function reservationLocked(d: Pick<ComplaintDetailDTO, 'transactionId' | 'refundTransactionId'> | null): boolean {
  return !!d && (d.transactionId !== null && d.transactionId !== undefined || d.refundTransactionId !== null && d.refundTransactionId !== undefined);
}

// ───────────────────────────── Ô chữ / ô tiền ─────────────────────────────

/** Cắt khoảng trắng; chuỗi rỗng / không phải chuỗi ⇒ null. */
export function cleanText(value: unknown): string | null {
  if (typeof value !== 'string') return null;
  const text = value.trim();
  return text === '' ? null : text;
}

/** Lỗi ô chữ (sau cắt): trống khi bắt buộc / quá dài. */
export function textIssue(value: unknown, required: boolean, max: number): 'required' | 'tooLong' | null {
  const text = cleanText(value);
  if (text === null) return required ? 'required' : null;
  return text.length > max ? 'tooLong' : null;
}

/** Số nguyên dương hoặc null. */
export function idOrNull(value: unknown): number | null {
  const n = typeof value === 'string' && value.trim() !== '' ? Number(value) : value;
  return typeof n === 'number' && Number.isInteger(n) && n > 0 ? n : null;
}

export type MoneyRead = { kind: 'blank' } | { kind: 'bad' } | { kind: 'ok'; value: number };

/** Đọc ô tiền: ô giữ chuỗi bị từ chối (mô hình null + lỗi `moneyInput`) KHÔNG phải ô trống (lessons #18) — xét hợp lệ TRƯỚC khi đọc giá trị. */
export function readMoney(value: unknown, errors: Record<string, unknown> | null | undefined): MoneyRead {
  if (errors && errors['moneyInput']) return { kind: 'bad' };
  if (value === null || value === undefined || value === '') return { kind: 'blank' };
  return typeof value === 'number' && Number.isFinite(value) ? { kind: 'ok', value } : { kind: 'bad' };
}

// ───────────────────────────── Đền bù (F-13-02 M2) ─────────────────────────────

/** Bill của MỘT Folio (0 = sổ quỹ chung). */
export function billsOf(bills: readonly ComplaintBillDTO[], folio: number | null): ComplaintBillDTO[] {
  const key = folio === COMPLAINT_MAIN_FOLIO ? null : folio;
  return bills.filter((b) => (b.folioReservationRoomId ?? null) === key).sort((a, b) => a.page - b.page);
}

/** Số khách còn nợ của bill (Folio + trang) — chưa có bill ⇒ 0. */
export function billBalance(bills: readonly ComplaintBillDTO[], folio: number | null, page: number | null): number {
  if (page === null) return 0;
  return billsOf(bills, folio).find((b) => b.page === page)?.balance ?? 0;
}

/** Folio chịu ghi: Folio của từng phòng-đơn Giữ chỗ / Đang ở + «Sổ quỹ chung» (id 0) — R-13-02-8. */
export function folioChoices(rooms: readonly ComplaintRoomDTO[]): { id: number; roomCode: string | null; status: number | null }[] {
  const own = rooms.filter((r) => COMPLAINT_OPEN_ROOM_STATUSES.includes(r.status)).map((r) => ({ id: r.reservationRoomId, roomCode: r.roomCode, status: r.status as number | null }));
  return [...own, { id: COMPLAINT_MAIN_FOLIO, roomCode: null, status: null }];
}

export type CompensationIssue = 'required' | 'bad' | 'notPositive' | 'notWhole' | 'notOwing' | 'cap' | null;

/** Lỗi Số tiền đền bù (R-13-02-11…13): > 0, nguyên đồng, bill còn nợ, không vượt số khách còn nợ. Ô bị từ chối ⇒ `bad` (giữ lỗi `moneyInput` — lessons #18). Trần ở đây so SỐ NHẬP (Price) — dịch vụ đền bù IsNET nên bằng |Total|; FE KHÔNG tự tính thuế / phí, máy chủ (GATE-09 của Folio) kiểm lại trần theo tổng sau thuế / phí dưới khoá đơn (R-13-02-12 / 13) — ghi chú dưới ô (capNote). */
export function compensationIssue(read: MoneyRead, balance: number): CompensationIssue {
  if (read.kind === 'bad') return 'bad';
  if (balance <= 0) return 'notOwing';
  if (read.kind === 'blank') return 'required';
  if (read.value <= 0) return 'notPositive';
  if (!Number.isInteger(read.value)) return 'notWhole';
  return read.value > balance ? 'cap' : null;
}

/** «Còn lại sau đền bù» = số còn nợ − số tiền (chưa có số hợp lệ ⇒ null). */
export function balanceAfter(read: MoneyRead, balance: number): number | null {
  return read.kind === 'ok' && read.value > 0 ? balance - read.value : null;
}

/** Số tiền mặc định = giá dịch vụ nếu lớn hơn 0 (UI-13-02-3). */
export function defaultAmount(price: number | null | undefined): number | null {
  return typeof price === 'number' && price > 0 ? price : null;
}

// ───────────────────────────── Thân lệnh (LUÔN đủ trường — lessons #13) ─────────────────────────────

/** Mốc so-sánh-rồi-ghi đang thấy (Status + UpdatedDate / CreatedDate do BE trả ở `expectedUpdatedDate`). */
export function stateOf(d: Pick<ComplaintDetailDTO, 'id' | 'status' | 'expectedUpdatedDate'>, requestId: string): ComplaintStatePayload {
  return { id: d.id, expectedStatus: d.status, expectedUpdatedDate: d.expectedUpdatedDate, requestId };
}

/** K51 Ghi khiếu nại: `confirmDuplicate` chỉ true khi bấm «Vẫn ghi» (M2). */
export function buildCreatePayload(raw: Record<string, unknown>, confirmDuplicate: boolean, requestId: string): CreateComplaintPayload {
  return {
    reservationId: idOrNull(raw['reservationId']), reservationRoomId: idOrNull(raw['reservationRoomId']), complaintCategoryId: idOrNull(raw['complaintCategoryId']),
    severity: severityOrNull(raw['severity']), description: cleanText(raw['description']), confirmDuplicate, requestId,
  };
}

/** Sửa: mốc của bản ĐÃ NẠP (GetById) + đủ năm trường sửa được. */
export function buildEditPayload(d: Pick<ComplaintDetailDTO, 'id' | 'status' | 'expectedUpdatedDate'>, raw: Record<string, unknown>, requestId: string): EditComplaintPayload {
  return {
    ...stateOf(d, requestId), reservationId: idOrNull(raw['reservationId']), reservationRoomId: idOrNull(raw['reservationRoomId']), complaintCategoryId: idOrNull(raw['complaintCategoryId']),
    severity: severityOrNull(raw['severity']), description: cleanText(raw['description']),
  };
}

/** Phân công (trống = bỏ phân công). */
export function buildAssignPayload(d: Pick<ComplaintDetailDTO, 'id' | 'status' | 'expectedUpdatedDate'>, assignedUserId: unknown, requestId: string): AssignComplaintPayload {
  return { ...stateOf(d, requestId), assignedUserId: idOrNull(assignedUserId) };
}

/** K53 Đã xử lý xong. */
export function buildResolvePayload(d: Pick<ComplaintDetailDTO, 'id' | 'status' | 'expectedUpdatedDate'>, note: unknown, requestId: string): ResolveComplaintPayload {
  return { ...stateOf(d, requestId), resolvedNote: cleanText(note) };
}

/** K54 Mở lại. */
export function buildReopenPayload(d: Pick<ComplaintDetailDTO, 'id' | 'status' | 'expectedUpdatedDate'>, reason: unknown, requestId: string): ReopenComplaintPayload {
  return { ...stateOf(d, requestId), reason: cleanText(reason) };
}

/** K55 Ghi đền bù: mốc + `TransactionId` của NGỮ CẢNH lúc mở hộp, ngày hệ thống làm `ExpectedDate`, Folio 0 ⇒ null (sổ quỹ chung). */
export function buildCompensatePayload(ctx: ComplaintCompensationContextDTO, raw: Record<string, unknown>, requestId: string): CompensateComplaintPayload {
  const folio = raw['folioReservationRoomId'];
  return {
    id: ctx.complaintId, expectedStatus: ctx.status, expectedUpdatedDate: ctx.expectedUpdatedDate, requestId, expectedTransactionId: ctx.transactionId ?? null,
    useReservationRoomId: idOrNull(raw['useReservationRoomId']), folioReservationRoomId: idOrNull(folio), page: idOrNull(raw['page']),
    amount: typeof raw['amount'] === 'number' && Number.isFinite(raw['amount']) ? (raw['amount'] as number) : null, reason: cleanText(raw['reason']), expectedDate: ctx.systemDate ?? null,
  };
}

/** Giá trị ĐANG thấy của cột đích (TransactionId hoặc RefundTransactionId). */
export function expectedLinkOf(d: Pick<ComplaintDetailDTO, 'transactionId' | 'refundTransactionId'>, kind: ComplaintLinkKind): number | null {
  return (kind === 'compensation' ? d.transactionId : d.refundTransactionId) ?? null;
}

/** Gắn đền bù / hoàn tiền (lý do tuỳ chọn — hộp hoàn tiền không có ô lý do). */
export function buildLinkPayload(d: Pick<ComplaintDetailDTO, 'id' | 'status' | 'expectedUpdatedDate' | 'transactionId' | 'refundTransactionId'>, kind: ComplaintLinkKind, transactionId: unknown, reason: unknown, requestId: string): LinkComplaintTransactionPayload {
  return { ...stateOf(d, requestId), expectedTransactionId: expectedLinkOf(d, kind), transactionId: idOrNull(transactionId), reason: cleanText(reason) };
}

/** Gỡ gắn đền bù / hoàn tiền (lý do bắt buộc). */
export function buildUnlinkPayload(d: Pick<ComplaintDetailDTO, 'id' | 'status' | 'expectedUpdatedDate' | 'transactionId' | 'refundTransactionId'>, kind: ComplaintLinkKind, reason: unknown, requestId: string): UnlinkComplaintTransactionPayload {
  return { ...stateOf(d, requestId), expectedTransactionId: expectedLinkOf(d, kind), reason: cleanText(reason) };
}

/** Mức độ 0–2 hoặc null. */
function severityOrNull(value: unknown): number | null {
  const n = typeof value === 'string' && value.trim() !== '' ? Number(value) : value;
  return typeof n === 'number' && Number.isInteger(n) && COMPLAINT_SEVERITY_KEYS[n] !== undefined ? n : null;
}

// ───────────────────────────── Lệnh ghi theo ý định (lessons #22, #25) ─────────────────────────────

/** Dấu nội dung của một lệnh (bỏ `requestId`, khoá sắp ổn định) — chỉ lưu BĂM vì mô tả / lý do có thể chứa dữ liệu khách (A-109). */
export function fingerprintOf(payload: object): string {
  const copy = { ...(payload as Record<string, unknown>) };
  delete copy['requestId'];
  return 'fp:' + hash53(JSON.stringify(Object.keys(copy).sort().map((k) => [k, copy[k] ?? null])));
}

/** Băm 53 bit (cyrb53) — chỉ để phân biệt nội dung lệnh trong một lần chờ; KHÔNG dùng cho bảo mật. */
export function hash53(text: string): string {
  let h1 = 0xdeadbeef;
  let h2 = 0x41c6ce57;
  for (let i = 0; i < text.length; i++) {
    const ch = text.charCodeAt(i);
    h1 = Math.imul(h1 ^ ch, 2654435761);
    h2 = Math.imul(h2 ^ ch, 1597334677);
  }
  h1 = Math.imul(h1 ^ (h1 >>> 16), 2246822507) ^ Math.imul(h2 ^ (h2 >>> 13), 3266489909);
  h2 = Math.imul(h2 ^ (h2 >>> 16), 2246822507) ^ Math.imul(h1 ^ (h1 >>> 13), 3266489909);
  return (4294967296 * (2097151 & h2) + (h1 >>> 0)).toString(16).padStart(14, '0');
}

export type ComplaintOutcomeKind = 'ok' | 'dup' | 'state' | 'busy' | 'day' | 'duplicateWarning' | 'field' | 'blocked' | 'other';

/** Phân loại phản hồi lệnh ghi: giữ hộp + giá trị ở mọi lỗi; state / day ⇒ tải lại; duplicateWarning ⇒ hộp cảnh báo trùng M2. */
export function outcomeKind(ok: boolean, code: string, field: string): ComplaintOutcomeKind {
  if (ok) return code === COMPLAINT_CODES.Dup ? 'dup' : 'ok';
  if (code === COMPLAINT_CODES.State) return 'state';
  if (code === COMPLAINT_CODES.Busy) return 'busy';
  if (code === COMPLAINT_CODES.Day) return 'day';
  if (code === COMPLAINT_CODES.Duplicate) return 'duplicateWarning';
  if (field) return 'field';
  return code ? 'blocked' : 'other';
}

/** Kết quả CŨ (ERR-DUP) chỉ là «đúng lần đang làm» khi mã do chính hộp gửi, cùng nội dung và bản ghi trả khớp (lessons #22). */
export function dupAccepted(attempt: RequestAttempt, itemMatches: boolean): boolean {
  return isSameDuplicate(attempt, false, itemMatches);
}

/** Dừng sau mỗi await: hộp / màn đã huỷ, hộp «bỏ thay đổi» của lõi đang mở, hoặc khách sạn đổi giữa chừng (lessons #25). */
export function mustStop(destroyed: boolean, turnBefore: unknown, turnNow: unknown, unsavedDialogOpen: boolean): boolean {
  return destroyed || unsavedDialogOpen || turnBefore !== turnNow;
}

/** Tên ô của form ứng với tên trường BE gắn lỗi (PascalCase ⇒ camelCase). */
export function fieldKey(field: string | null | undefined): string {
  const f = (field ?? '').trim();
  return f ? f.charAt(0).toLowerCase() + f.slice(1) : '';
}

/** Gộp bản đọc lại vào hộp CHỈ khi cùng khách sạn và cùng khiếu nại (lessons #20, #25) — khác ⇒ bỏ (null). */
export function mergeReloaded<T extends { id: number; hotelId: number }>(current: T | null, reloaded: T | null, hotelNow: unknown): T | null {
  if (!reloaded) return null;
  if (current && current.id !== reloaded.id) return null;
  const hotel = Number(hotelNow);
  return Number.isInteger(hotel) && hotel > 0 && reloaded.hotelId !== hotel ? null : reloaded;
}

// ───────────────────────────── Hằng xuất cho test ─────────────────────────────

/** Trần độ dài dùng ở form (để test đối chiếu ComplaintRules). */
export const COMPLAINT_LIMITS = { text: COMPLAINT_TEXT_MAX, reason: COMPLAINT_REASON_MAX, keyword: COMPLAINT_KEYWORD_MAX } as const;
