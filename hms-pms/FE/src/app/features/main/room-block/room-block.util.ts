// room-block.util.ts — hàm THUẦN của module RoomBlock (Khoá phòng): không Angular / DOM / HTTP ⇒ chạy được bằng `node --test` (scripts/tests/room-block.util.test.mjs).
// Gồm: ngày chỉ-NGÀY (yyyy-MM-dd), kiểm form Khoá / Gia hạn theo luật F-02-06 (R-02-06-2…5 / 18), dựng thân lệnh (luôn ĐỦ trường — lessons #13), đọc kết quả Khoá / Gia hạn (ERR-DUP · ERR-STATE · cảnh báo M5),
// quyền riêng của controller RoomBlock (FAIL-CLOSED), nhãn trạng thái dẫn ra từ `state` + `isOverdue`. Mọi luật nghiệp vụ trích mã R-… ở chú thích; FE chỉ là LỚP ĐẦU — máy chủ kiểm lại tất cả.

import {
  ROOM_BLOCK_REASON_MAX, ROOM_BLOCK_REQUEST_ID_MAX, ROOM_BLOCK_RESULT_CODE, ROOM_BLOCK_STATE, ROOM_BLOCK_STATE_KIND, ROOM_BLOCK_TYPE,
  type CloseRoomBlockPayload, type CreateRoomBlockPayload, type ExtendRoomBlockPayload, type RoomBlockBatchPayload, type RoomBlockDTO, type RoomBlockRoleKeys, type RoomBlockRoomRef, type RoomBlockWarningDTO,
} from './room-block.model';

/** Chuỗi đã cắt khoảng trắng đầu / cuối; giá trị không phải chuỗi ⇒ ''. Tham số: `v` giá trị bất kỳ. Trả về: chuỗi. */
export function trimmedText(v: unknown): string {
  return typeof v === 'string' ? v.trim() : '';
}

/** Số nguyên DƯƠNG từ số hoặc chuỗi số; còn lại (0, âm, thập phân, trống, lạ) ⇒ null — để không bao giờ gửi `0` / NaN thay cho «chưa chọn». Tham số: `v`. Trả về: số hoặc null. */
export function positiveIntOrNull(v: unknown): number | null {
  const n = typeof v === 'number' ? v : (typeof v === 'string' && v.trim() !== '' ? Number(v) : NaN);
  return Number.isInteger(n) && n > 0 ? n : null;
}

/** Số hai chữ số (đệm 0). Tham số: `n`. Trả về: chuỗi. */
function pad2(n: number): string {
  return String(n).padStart(2, '0');
}

/**
 * Giá trị ô ngày → chuỗi `yyyy-MM-dd` (UI-02-06-4: CHỈ NGÀY, máy chủ ghi 00:00): `Date` hợp lệ ⇒ theo ngày ĐỊA PHƯƠNG (không qua UTC ⇒ không lệch ngày); chuỗi bắt đầu `yyyy-MM-dd` (kể cả dạng `…T00:00:00` / `… 00:00:00` của máy chủ) ⇒ lấy đúng phần ngày.
 * Trống / không phải ngày thật (vd `2026-02-30`) ⇒ null. Tham số: `v` giá trị ô. Trả về: chuỗi ngày hoặc null.
 */
export function toDateOnlyString(v: unknown): string | null {
  if (v instanceof Date) return Number.isNaN(v.getTime()) ? null : `${v.getFullYear()}-${pad2(v.getMonth() + 1)}-${pad2(v.getDate())}`;
  if (typeof v !== 'string') return null;
  const m = /^(\d{4})-(\d{2})-(\d{2})/.exec(v.trim());
  if (!m) return null;
  const [y, mo, d] = [Number(m[1]), Number(m[2]), Number(m[3])];
  const date = new Date(y, mo - 1, d);
  return date.getFullYear() === y && date.getMonth() === mo - 1 && date.getDate() === d ? `${m[1]}-${m[2]}-${m[3]}` : null;
}

/** Chuỗi / giá trị ngày → `Date` 00:00 giờ địa phương cho ô ngày của form (không lệch múi giờ); trống / không hợp lệ ⇒ null. Tham số: `v`. Trả về: Date hoặc null. */
export function dateOnlyToDate(v: unknown): Date | null {
  const s = toDateOnlyString(v);
  if (!s) return null;
  const [y, m, d] = s.split('-').map(Number);
  return new Date(y, m - 1, d);
}

/** Cộng `days` ngày (âm = lùi) vào ngày `yyyy-MM-dd` theo lịch địa phương. Tham số: `dateOnly`, `days`. Trả về: ngày mới `yyyy-MM-dd` hoặc null khi đầu vào không phải ngày. */
export function addDays(dateOnly: unknown, days: number): string | null {
  const d = dateOnlyToDate(dateOnly);
  if (!d) return null;
  d.setDate(d.getDate() + days);
  return toDateOnlyString(d);
}

/** Ngày lớn hơn trong hai ngày `yyyy-MM-dd` (so chuỗi — cùng định dạng nên đúng thứ tự); thiếu một phía ⇒ phía còn lại; thiếu cả hai ⇒ null. Tham số: `a`, `b`. Trả về: ngày hoặc null. */
export function maxDate(a: string | null, b: string | null): string | null {
  if (a && b) return a >= b ? a : b;
  return a ?? b;
}

/** Ngày hiển thị `dd/MM/yyyy` từ giá trị ngày bất kỳ (chuỗi máy chủ hoặc Date); không phải ngày ⇒ ''. Dùng cho câu chữ dựng trong mã (hộp xác nhận / cảnh báo); ô lưới dùng `cellDate()`. Tham số: `v`. Trả về: chuỗi. */
export function formatDmy(v: unknown): string {
  const s = toDateOnlyString(v);
  return s ? `${s.slice(8, 10)}/${s.slice(5, 7)}/${s.slice(0, 4)}` : '';
}

/**
 * Ngày hệ thống từ `data` của GetSystemDate (`{ date: 'yyyy-MM-ddT00:00:00' }`) ⇒ `yyyy-MM-dd`; thiếu / lạ ⇒ null (hộp coi như CHƯA có ngày hệ thống ⇒ khoá nút Lưu — fail-closed, R-02-06-4: KHÔNG dùng đồng hồ máy).
 * Tham số: `payload` phần `data` của phong bì. Trả về: ngày hoặc null.
 */
export function systemDateOf(payload: unknown): string | null {
  if (payload === null || typeof payload !== 'object') return null;
  return toDateOnlyString((payload as { date?: unknown }).date);
}

/** Loại khoá hợp lệ (0 hoặc 1, kể cả chuỗi '0' / '1' từ ô chọn) ⇒ số; còn lại ⇒ null (R-02-06-2: ngoài 0, 1 bị từ chối). Tham số: `v`. Trả về: 0 | 1 | null. */
export function blockTypeOf(v: unknown): 0 | 1 | null {
  const n = typeof v === 'number' ? v : (typeof v === 'string' && v.trim() !== '' ? Number(v) : NaN);
  return n === ROOM_BLOCK_TYPE.OutOfOrder || n === ROOM_BLOCK_TYPE.OutOfService ? n : null;
}

/** Ngày cuối khoá dự kiến BẮT BUỘC khi Loại là OutOfOrder (R-02-06-5); OutOfService ⇒ khoá + trống. Tham số: `type` giá trị ô Loại. Trả về: true khi bắt buộc. */
export function plannedEndRequired(type: unknown): boolean {
  return blockTypeOf(type) === ROOM_BLOCK_TYPE.OutOfOrder;
}

/**
 * Sinh MỘT mã ý định thao tác (RequestId, DC-08 / R-02-06-10) của hộp Khoá / Gia hạn (mỗi NỘI DUNG gửi một mã — xem `BlockRequestIds`). Dùng `crypto.randomUUID()` khi trình duyệt có,
 * không thì ghép thời điểm + số ngẫu nhiên (chỉ cần KHÔNG trùng, không cần bí mật). Tham số: `random` nguồn sinh (test truyền bản giả). Trả về: chuỗi 1…64 ký tự.
 */
export function newRequestId(random: () => string = defaultRandomId): string {
  const raw = random().trim();
  return (raw === '' ? defaultRandomId() : raw).slice(0, ROOM_BLOCK_REQUEST_ID_MAX);
}

/** Nguồn sinh mặc định của `newRequestId`: UUID của trình duyệt, dự phòng thời điểm + số ngẫu nhiên. Trả về: chuỗi. */
function defaultRandomId(): string {
  const c = (globalThis as { crypto?: { randomUUID?: () => string } }).crypto;
  if (c && typeof c.randomUUID === 'function') return c.randomUUID();
  return `rb-${Date.now().toString(36)}-${Math.random().toString(36).slice(2, 12)}`;
}

/**
 * Mã ý định của MỘT lần mở hộp Khoá / Gia hạn, theo NỘI DUNG gửi (R-02-06-10, dev 2026-12-31): bấm lại đúng nội dung ⇒ GIỮ mã (lần trước đã ghi thì máy chủ trả kết quả cũ, không ghi hai khoá);
 * nội dung khác ⇒ mã KHÁC, tức một lệnh mới (không nhận nhầm kết quả của nội dung cũ). KHÔNG dùng `RequestIntent` chung: lớp đó giữ nguyên mã đang chờ dù nội dung đổi.
 */
export class BlockRequestIds {
  /** Mã theo nội dung (thân lệnh bỏ `requestId`). */
  private readonly ids = new Map<string, string>();
  /** Số lần gửi CHƯA có phản hồi của từng mã. */
  private readonly unanswered = new Map<string, number>();

  /** Tham số: `random` nguồn sinh mã (test truyền bản giả). */
  constructor(private readonly random?: () => string) {}

  /** Có lần gửi nào chưa rõ kết quả (mất phản hồi) — lần đó có thể ĐÃ được ghi. */
  get hasUnanswered(): boolean {
    return this.unanswered.size > 0;
  }

  /** Đóng mã vào thân lệnh sắp gửi. Tham số: `draft` thân lệnh (mã trong đó bị bỏ qua). Trả về: thân lệnh kèm mã của đúng nội dung này. Tác dụng phụ: nhớ mã, coi là chưa có phản hồi. */
  stamp<T extends { requestId: string }>(draft: T): T {
    const content = JSON.stringify({ ...draft, requestId: '' });
    const requestId = this.ids.get(content) ?? newRequestId(this.random);
    this.ids.set(content, requestId);
    this.unanswered.set(requestId, (this.unanswered.get(requestId) ?? 0) + 1);
    return { ...draft, requestId };
  }

  /**
   * Đã nhận phản hồi của MỘT lần gửi. Tham số: `requestId`; `renew` = máy chủ đã LƯU kết quả theo mã (Thành công / ERR-STATE) ⇒ bỏ mã, bấm lại cùng nội dung là lệnh mới. Mã khác không bị đụng.
   * Bị từ chối mà máy chủ không lưu ⇒ chỉ trừ lần gửi đó: lần trước của cùng mã vẫn chưa rõ (ERR-BUSY / lỗi chung không chứng minh được là nó chưa ghi).
   */
  answered(requestId: string, renew: boolean): void {
    const left = (this.unanswered.get(requestId) ?? 0) - 1;
    if (renew || left <= 0) this.unanswered.delete(requestId);
    else this.unanswered.set(requestId, left);
    if (!renew) return;
    for (const [content, id] of this.ids) if (id === requestId) this.ids.delete(content);
  }
}

// ─── KIỂM FORM (lớp đầu — máy chủ kiểm lại) ──────────────────────────────────────────────────────────────────────────

/** Khoá câu lỗi của hộp Khoá (i18n `room-block.err.<khoá>`): theo ô. */
export type BlockFieldError = 'typeRequired' | 'reasonRequired' | 'reasonTooLong' | 'startRequired' | 'startBeforeSystem' | 'noSystemDate' | 'plannedRequired' | 'plannedBeforeStart' | 'plannedNotAllowed';

/** Giá trị thô của form Khoá (M2) / Khoá hàng loạt (B6). */
export interface BlockFormValues {
  type: unknown;
  reason: unknown;
  startDate: unknown;
  plannedEndDate: unknown;
}

/** Lỗi theo ô của form Khoá; rỗng ⇒ hợp lệ. */
export type BlockFormErrors = Partial<Record<keyof BlockFormValues, BlockFieldError>>;

/**
 * Kiểm form Khoá phòng theo F-02-06: Loại ∈ {0, 1} (R-02-06-2) · Lý do bắt buộc, ≤ 500 sau khi cắt khoảng trắng (R-02-06-3) · Ngày bắt đầu bắt buộc và KHÔNG trước ngày hệ thống (R-02-06-4; chưa biết ngày hệ thống ⇒ lỗi `noSystemDate`, khoá Lưu) ·
 * OutOfOrder: ngày cuối dự kiến BẮT BUỘC và không trước ngày bắt đầu (R-02-06-5) · OutOfService: KHÔNG được có ngày cuối. So sánh theo NGÀY (chuỗi `yyyy-MM-dd`). Tham số: `v` giá trị form; `systemDate` ngày hệ thống hoặc null. Trả về: lỗi theo ô.
 */
export function validateBlockForm(v: BlockFormValues, systemDate: string | null): BlockFormErrors {
  const e: BlockFormErrors = {};
  const type = blockTypeOf(v.type);
  if (type === null) e.type = 'typeRequired';
  const reason = trimmedText(v.reason);
  if (reason === '') e.reason = 'reasonRequired';
  else if (reason.length > ROOM_BLOCK_REASON_MAX) e.reason = 'reasonTooLong';
  const start = toDateOnlyString(v.startDate);
  if (!start) e.startDate = 'startRequired';
  else if (!systemDate) e.startDate = 'noSystemDate';
  else if (start < systemDate) e.startDate = 'startBeforeSystem';
  const planned = toDateOnlyString(v.plannedEndDate);
  if (type === ROOM_BLOCK_TYPE.OutOfOrder) {
    if (!planned) e.plannedEndDate = 'plannedRequired';
    else if (start && planned < start) e.plannedEndDate = 'plannedBeforeStart';
  } else if (type === ROOM_BLOCK_TYPE.OutOfService && planned) {
    e.plannedEndDate = 'plannedNotAllowed';
  }
  return e;
}

/** Khoá câu lỗi của hộp Gia hạn (i18n `room-block.err.<khoá>`). */
export type ExtendFieldError = 'reasonRequired' | 'reasonTooLong' | 'newEndRequired' | 'newEndNotAfterCurrent' | 'newEndBeforeSystem' | 'noSystemDate';

/** Giá trị thô của form Gia hạn (M3). */
export interface ExtendFormValues {
  reason: unknown;
  newPlannedEndDate: unknown;
}

/** Lỗi theo ô của form Gia hạn; rỗng ⇒ hợp lệ. */
export type ExtendFormErrors = Partial<Record<keyof ExtendFormValues, ExtendFieldError>>;

/**
 * Kiểm form Gia hạn (R-02-06-17…18): Lý do kế thừa, bắt buộc ≤ 500 · ngày cuối MỚI bắt buộc, LỚN HƠN ngày cuối hiện tại và KHÔNG trước ngày hệ thống; chưa biết ngày hệ thống ⇒ `noSystemDate` (khoá Lưu).
 * Tham số: `v` giá trị form; `currentPlannedEnd` ngày cuối dự kiến hiện tại của khoá (có thể trống); `systemDate` ngày hệ thống hoặc null. Trả về: lỗi theo ô.
 */
export function validateExtendForm(v: ExtendFormValues, currentPlannedEnd: unknown, systemDate: string | null): ExtendFormErrors {
  const e: ExtendFormErrors = {};
  const reason = trimmedText(v.reason);
  if (reason === '') e.reason = 'reasonRequired';
  else if (reason.length > ROOM_BLOCK_REASON_MAX) e.reason = 'reasonTooLong';
  const next = toDateOnlyString(v.newPlannedEndDate);
  const current = toDateOnlyString(currentPlannedEnd);
  if (!next) e.newPlannedEndDate = 'newEndRequired';
  else if (!systemDate) e.newPlannedEndDate = 'noSystemDate';
  else if (next < systemDate) e.newPlannedEndDate = 'newEndBeforeSystem';
  else if (current && next <= current) e.newPlannedEndDate = 'newEndNotAfterCurrent';
  return e;
}

// ─── VALIDATOR THEO Ô (lỗi của ô = validator trên control; ô ngày LÕI tự hiện câu `messageKey` dưới ô — UL34) ─────────────

/** Lỗi mang câu của một ô (hợp đồng `{ messageKey }` của control lõi): khoá lỗi → `{ messageKey: 'room-block.err.<khoá>' }`. */
export type RoomBlockFieldError = Record<string, { messageKey: string }>;

/** Phần tối thiểu của control mà validator ô đọc: nhóm cha (lấy giá trị thô của CẢ form — luật so ngày cần ô khác). Kiểu tự khai ⇒ util KHÔNG import Angular, vẫn chạy bằng `node --test`. */
export interface RoomBlockRuleControl {
  parent?: { getRawValue(): unknown } | null;
}

/** Validator của một ô ngày: nhận control, trả lỗi mang câu hoặc null. */
export type RoomBlockFieldRule = (control: RoomBlockRuleControl) => RoomBlockFieldError | null;

/**
 * Khoá lỗi của luật ⇒ lỗi mang câu cho ô: khoá «…Required» đặt vào khoá `required` (dùng KÈM và đứng SAU `Validators.required`: dấu * giữ, câu riêng thay `validate.required` — như `requiredWithMessage` của lõi);
 * khoá khác ⇒ khoá `roomBlockRule` (control lõi hiện qua `customError`). Không có khoá ⇒ null. Tham số: `key` khoá lỗi của `validateBlockForm` / `validateExtendForm`. Trả về: lỗi hoặc null.
 */
export function fieldRuleError(key: string | undefined): RoomBlockFieldError | null {
  if (!key) return null;
  const error = { messageKey: `room-block.err.${key}` };
  return key.endsWith('Required') ? { required: error } : { roomBlockRule: error };
}

/**
 * Validator ô «Ngày bắt đầu» / «Ngày cuối khoá dự kiến» của hộp Khoá (M2) và Khoá hàng loạt (B6) — CÙNG luật `validateBlockForm` (R-02-06-4 / 5), đọc giá trị thô của cả form qua `control.parent`.
 * Ô chưa gắn vào nhóm (lúc dựng) ⇒ null (hộp kiểm lại sau khi gắn). Đổi Ngày bắt đầu / Loại / ngày hệ thống ⇒ hộp phải `updateValueAndValidity` ô phụ thuộc.
 * Tham số: `field` ô áp luật; `systemDate` hàm đọc ngày hệ thống HIỆN TẠI (null = chưa biết ⇒ lỗi `noSystemDate`). Trả về: validator.
 */
export function blockFieldRule(field: 'startDate' | 'plannedEndDate', systemDate: () => string | null): RoomBlockFieldRule {
  return (control) => {
    const raw = control.parent?.getRawValue();
    if (!raw || typeof raw !== 'object') return null;
    return fieldRuleError(validateBlockForm(raw as BlockFormValues, systemDate())[field]);
  };
}

/**
 * Validator ô «Ngày cuối khoá dự kiến MỚI» của hộp Gia hạn (M3) — CÙNG luật `validateExtendForm` (R-02-06-18): lớn hơn ngày cuối hiện tại, không trước ngày hệ thống; chưa biết ngày hệ thống ⇒ `noSystemDate`.
 * Tham số: `currentPlannedEnd` hàm đọc ngày cuối dự kiến của khoá cũ; `systemDate` hàm đọc ngày hệ thống hiện tại. Trả về: validator.
 */
export function extendFieldRule(currentPlannedEnd: () => unknown, systemDate: () => string | null): RoomBlockFieldRule {
  return (control) => {
    const raw = control.parent?.getRawValue();
    if (!raw || typeof raw !== 'object') return null;
    return fieldRuleError(validateExtendForm(raw as ExtendFormValues, currentPlannedEnd(), systemDate()).newPlannedEndDate);
  };
}

/** Ngày NHỎ NHẤT chọn được ở ô «Ngày cuối mới» của hộp Gia hạn: ngày lớn hơn trong (ngày hệ thống, ngày liền sau ngày cuối hiện tại). Tham số: `currentPlannedEnd`, `systemDate`. Trả về: `yyyy-MM-dd` hoặc null khi chưa biết gì. */
export function extendMinDate(currentPlannedEnd: unknown, systemDate: string | null): string | null {
  const afterCurrent = addDays(currentPlannedEnd, 1);
  return maxDate(afterCurrent, systemDate);
}

// ─── DỰNG THÂN LỆNH (luôn ĐỦ trường — lessons #13) ───────────────────────────────────────────────────────────────────

/**
 * Thân lệnh KHOÁ PHÒNG (CreateRoomBlockCommand): đủ SÁU trường, ô trống = null tường minh (máy chủ khai `int?` / `ERoomBlockType?` / `DateTime?` + [Required] nên báo đúng tên trường thay vì âm thầm 0).
 * OutOfService ⇒ `plannedEndDate` LUÔN null (R-02-06-5); ngày là chuỗi `yyyy-MM-dd`. Tham số: `raw` giá trị form; `roomId` Id phòng; `requestId` mã ý định (hộp để trống rồi `BlockRequestIds.stamp` điền). Trả về: thân lệnh.
 */
export function buildCreatePayload(raw: BlockFormValues, roomId: unknown, requestId: string): CreateRoomBlockPayload {
  const type = blockTypeOf(raw.type);
  return {
    roomId: positiveIntOrNull(roomId),
    type,
    reason: trimmedText(raw.reason),
    startDate: toDateOnlyString(raw.startDate),
    plannedEndDate: type === ROOM_BLOCK_TYPE.OutOfOrder ? toDateOnlyString(raw.plannedEndDate) : null,
    requestId: trimmedText(requestId).slice(0, ROOM_BLOCK_REQUEST_ID_MAX),
  };
}

/** Thân lệnh GIA HẠN (ExtendRoomBlockCommand): đủ BỐN trường — Id khoá cũ · lý do (kế thừa, sửa được) · ngày cuối mới · RequestId. Tham số: `raw` giá trị form; `id` Id khoá cũ; `requestId` (hộp để trống rồi `BlockRequestIds.stamp` điền). Trả về: thân lệnh. */
export function buildExtendPayload(raw: ExtendFormValues, id: unknown, requestId: string): ExtendRoomBlockPayload {
  return {
    id: positiveIntOrNull(id),
    reason: trimmedText(raw.reason),
    newPlannedEndDate: toDateOnlyString(raw.newPlannedEndDate),
    requestId: trimmedText(requestId).slice(0, ROOM_BLOCK_REQUEST_ID_MAX),
  };
}

/** Thân lệnh ĐÓNG KHOÁ (CloseRoomBlockCommand): chỉ Id (R-02-06-10: lệnh Đóng KHÔNG mang RequestId). Tham số: `id`. Trả về: thân lệnh (id null khi không hợp lệ ⇒ máy chủ từ chối). */
export function buildCloseBody(id: unknown): CloseRoomBlockPayload {
  return { id: positiveIntOrNull(id) };
}

/**
 * Thân lệnh KHOÁ HÀNG LOẠT (RoomBlockBatchCreateRequest): Id PHÒNG đã chọn + MỘT bộ giá trị («nhập MỘT giá trị» — lessons #12). Đủ trường, trống = null; OutOfService ⇒ ngày cuối null.
 * KHÔNG sinh khoá idempotency (máy chủ ghép hash bộ giá trị). Tham số: `ids` Id phòng; `raw` giá trị form. Trả về: thân lệnh.
 */
export function buildBatchBody(ids: number[], raw: BlockFormValues): RoomBlockBatchPayload {
  const type = blockTypeOf(raw.type);
  return {
    selectedIds: ids,
    type,
    reason: trimmedText(raw.reason),
    startDate: toDateOnlyString(raw.startDate),
    plannedEndDate: type === ROOM_BLOCK_TYPE.OutOfOrder ? toDateOnlyString(raw.plannedEndDate) : null,
  };
}

// ─── KẾT QUẢ KHOÁ / GIA HẠN ──────────────────────────────────────────────────────────────────────────────────────────

/** Kết quả đã làm sạch của lệnh Khoá / Gia hạn. */
export interface SaveOutcome {
  /** Phong bì `status: true` (kể cả «kết quả cũ» ERR-DUP). */
  ok: boolean;
  /** Gửi lại cùng RequestId đã Thành công: máy chủ trả kết quả CŨ, KHÔNG ghi lần hai ⇒ coi như thành công, KHÔNG báo lỗi (R-02-06-11, decisions #13). */
  duplicate: boolean;
  /** Câu của máy chủ (lỗi chặn — kể cả thông điệp GATE-08 NGUYÊN VĂN). */
  message: string;
  /** Cần sinh RequestId MỚI: sau Thành công, hoặc khi lỗi mang `Data.ResultCode = "ERR-STATE"` (R-02-06-10, decisions #23). Lỗi khác ⇒ GIỮ RequestId của nội dung đó. */
  renewRequestId: boolean;
  /** Cảnh báo GATE-08 từng đơn cho hộp M5 (chỉ khi thành công). */
  warnings: RoomBlockWarningDTO[];
}

/** Làm sạch danh sách cảnh báo của máy chủ: bỏ phần tử không phải đối tượng; trường thiếu ⇒ '' / null. Tham số: `raw` giá trị `data.warnings`. Trả về: mảng cảnh báo. */
export function warningsOf(raw: unknown): RoomBlockWarningDTO[] {
  if (!Array.isArray(raw)) return [];
  return raw.filter((w): w is Record<string, unknown> => w !== null && typeof w === 'object').map((w) => ({
    reservationCode: typeof w['reservationCode'] === 'string' ? w['reservationCode'] : '',
    fromDate: toDateOnlyString(w['fromDate']),
    toDate: toDateOnlyString(w['toDate']),
    message: typeof w['message'] === 'string' ? w['message'] : '',
    isDeparting: w['isDeparting'] === true,
  }));
}

/**
 * Đọc phong bì của POST CreateRoomBlock / ExtendRoomBlock: `status true` ⇒ thành công (có thể là kết quả CŨ ERR-DUP — KHÔNG phải lỗi) kèm cảnh báo; `status false` ⇒ lỗi chặn, giữ giá trị; lỗi mang `data.resultCode = ERR-STATE` ⇒ sinh RequestId MỚI.
 * Phong bì lạ / vắng ⇒ coi như lỗi không đổi RequestId. Tham số: `res` phản hồi thô. Trả về: kết quả đã làm sạch.
 */
export function readSaveOutcome(res: unknown): SaveOutcome {
  const env = (res !== null && typeof res === 'object' ? res : {}) as { status?: unknown; message?: unknown; data?: unknown };
  const data = (env.data !== null && typeof env.data === 'object' ? env.data : {}) as { resultCode?: unknown; isDuplicate?: unknown; warnings?: unknown };
  const ok = env.status === true;
  const code = typeof data.resultCode === 'string' ? data.resultCode : '';
  return {
    ok,
    duplicate: ok && (data.isDuplicate === true || code === ROOM_BLOCK_RESULT_CODE.Duplicate),
    message: typeof env.message === 'string' ? env.message : '',
    renewRequestId: ok || code === ROOM_BLOCK_RESULT_CODE.ErrState,
    warnings: ok ? warningsOf(data.warnings) : [],
  };
}

/**
 * MỘT dòng của hộp M5. Câu của máy chủ đã nêu mã đặt phòng (hoặc là ghi chú không gắn đơn) ⇒ in nguyên câu, không ghép thêm mã và ngày để khỏi lặp; câu chưa nêu mã ⇒ «• Mã đặt phòng: dd/MM/yyyy – dd/MM/yyyy — câu»
 * (phần thiếu thì bỏ). Tham số: `w` cảnh báo; `noCode` nhãn khi cảnh báo không gắn đơn (đã dịch). Trả về: một dòng chữ.
 */
export function warningLine(w: RoomBlockWarningDTO, noCode: string): string {
  const from = formatDmy(w.fromDate);
  const to = formatDmy(w.toDate);
  const span = from && to ? (from === to ? from : `${from} – ${to}`) : (from || to);
  const code = w.reservationCode.trim();
  const msg = (w.message ?? '').trim();
  if (msg && (code ? msg.includes(code) : !span)) return `• ${msg}`;
  const head = `• ${code || noCode}${span ? `: ${span}` : ''}`;
  return msg ? `${head} — ${msg}` : head;
}

/** Số đơn ĐẶT TRƯỚC trùng thời gian khoá — phần phải xếp lại phòng; không tính khách đang ở sẽ trả phòng và ghi chú không gắn đơn. Tham số: `ws` cảnh báo. Trả về: số đơn. */
export function overlapCount(ws: RoomBlockWarningDTO[]): number {
  return ws.filter((w) => !w.isDeparting && w.reservationCode.trim() !== '').length;
}

/** Các dòng của hộp M5: tối đa `max` dòng đầu, còn lại gộp một dòng «và N đơn khác» (do `more` dựng). Tham số: `ws` cảnh báo; `max`; `noCode`; `more` hàm dựng câu «còn N». Trả về: mảng dòng. */
export function warningLines(ws: RoomBlockWarningDTO[], max: number, noCode: string, more: (n: number) => string): string[] {
  const shown = ws.slice(0, Math.max(0, max)).map((w) => warningLine(w, noCode));
  return ws.length > max ? [...shown, more(ws.length - max)] : shown;
}

// ─── DÒNG KHOÁ ───────────────────────────────────────────────────────────────────────────────────────────────────────

/** Khoá đã ĐÓNG? — `state` = Closed của máy chủ, hoặc đã có ngày đóng thực tế (R-02-06-28). Tham số: `row`. Trả về: true khi đã đóng. */
export function isClosed(row: Pick<RoomBlockDTO, 'state' | 'actualEndDate'> | null | undefined): boolean {
  if (!row) return false;
  return row.state === ROOM_BLOCK_STATE.Closed || (typeof row.actualEndDate === 'string' && row.actualEndDate.trim() !== '');
}

/** Nút «Gia hạn» chỉ hiện ở khoá OutOfOrder CHƯA đóng (R-02-06-17; SRS M1). Tham số: `row`. Trả về: true khi hiện nút. */
export function canExtend(row: Pick<RoomBlockDTO, 'type' | 'state' | 'actualEndDate'> | null | undefined): boolean {
  return !!row && row.type === ROOM_BLOCK_TYPE.OutOfOrder && !isClosed(row);
}

/** Nút «Mở khoá» chỉ hiện ở khoá CHƯA đóng (R-02-06-15; UI-02-06-2). Tham số: `row`. Trả về: true khi hiện nút. */
export function canClose(row: Pick<RoomBlockDTO, 'state' | 'actualEndDate'> | null | undefined): boolean {
  return !!row && !isClosed(row);
}

/** Nhãn hiển thị của cột Trạng thái: đã đóng ⇒ Đã đóng; chưa đóng mà `isOverdue` (máy chủ tính, R-02-06-23) ⇒ Quá hạn dự kiến; còn lại Đang hiệu lực (kể cả khoá CHƯA bắt đầu). Tham số: `row`. Trả về: ROOM_BLOCK_STATE_KIND. */
export function stateKindOf(row: Pick<RoomBlockDTO, 'state' | 'actualEndDate' | 'isOverdue'>): number {
  if (isClosed(row)) return ROOM_BLOCK_STATE_KIND.Closed;
  return row.isOverdue === true ? ROOM_BLOCK_STATE_KIND.Overdue : ROOM_BLOCK_STATE_KIND.Open;
}

/** Gắn `stateKind` vào từng dòng của một lần tải (mảng MỚI, dòng MỚI — không sửa dữ liệu gốc). Tham số: `rows`. Trả về: mảng dòng đã gắn. */
export function withStateKind<T extends Pick<RoomBlockDTO, 'state' | 'actualEndDate' | 'isOverdue'>>(rows: readonly T[]): Array<T & { stateKind: number }> {
  return rows.map((r) => ({ ...r, stateKind: stateKindOf(r) }));
}

/** Ngày ĐÓNG thật của khoá sẽ mở: ngày LỚN HƠN trong (ngày hệ thống, ngày bắt đầu) — khoá chưa bắt đầu thì lấy ngày bắt đầu (R-02-06-15). Chỉ để HIỆN trong hộp M4; máy chủ tự tính. Tham số: `startDate`, `systemDate`. Trả về: `yyyy-MM-dd` hoặc null. */
export function closeDateOf(startDate: unknown, systemDate: string | null): string | null {
  return maxDate(toDateOnlyString(startDate), systemDate);
}

// ─── PHÒNG + QUYỀN ───────────────────────────────────────────────────────────────────────────────────────────────────

/** Dòng phòng của màn Room → tham chiếu phòng truyền sang hộp khoá (Id phải nguyên dương, ngược lại null ⇒ KHÔNG mở hộp). Tham số: `row` dòng phòng. Trả về: tham chiếu hoặc null. */
export function roomRefOf(row: { id?: unknown; code?: unknown; roomTypeName?: unknown; floorName?: unknown; zoneName?: unknown } | null | undefined): RoomBlockRoomRef | null {
  const id = positiveIntOrNull(row?.id);
  if (id === null) return null;
  return {
    id,
    code: trimmedText(row?.code),
    roomTypeName: trimmedText(row?.roomTypeName),
    floorName: trimmedText(row?.floorName),
    zoneName: trimmedText(row?.zoneName),
  };
}

/** Đầu hộp: «<tiêu đề> · Loại phòng · Tầng · Khu vực» — bỏ phần trống. Tham số: `first` chữ đầu đã dịch (vd «Khoá phòng 201»); `room`. Trả về: chuỗi. */
export function headerTitleOf(first: string, room: Pick<RoomBlockRoomRef, 'roomTypeName' | 'floorName' | 'zoneName'> | null | undefined): string {
  const parts = [first, room?.roomTypeName ?? '', room?.floorName ?? '', room?.zoneName ?? ''].map((s) => s.trim()).filter((s) => s !== '');
  return parts.join(' · ');
}

/** Tên sáu hành động quyền của controller RoomBlock mà giao diện dùng. */
export const ROOM_BLOCK_ROLE_ACTIONS = ['Index', 'Create', 'Extend', 'Close', 'BatchCreate', 'Export'] as const;

/**
 * Khoá quyền của controller RoomBlock theo `categoryData.roleControllers`. FAIL-CLOSED: controller chưa khai / thiếu hành động ⇒ khoá giả `__no-role-<Action>__` (không ai giữ) để nút BỊ ẨN
 * thay vì mở cho mọi người (RD-75: `hasRole(undefined)` của lõi trả TRUE). Màn Room dùng hàm này để gác nút «Khoá phòng» (Index) và «Khoá phòng» hàng loạt (BatchCreate) — quyền theo controller RoomBlock, KHÔNG theo quyền Room.
 * Tham số: `roleControllers`. Trả về: sáu khoá quyền.
 */
export function roomBlockRoleKeys(roleControllers: unknown): RoomBlockRoleKeys {
  const keys: RoomBlockRoleKeys = { Index: '__no-role-Index__', Create: '__no-role-Create__', Extend: '__no-role-Extend__', Close: '__no-role-Close__', BatchCreate: '__no-role-BatchCreate__', Export: '__no-role-Export__' };
  if (!Array.isArray(roleControllers)) return keys;
  const ctrl = roleControllers.find((m: unknown) => (m as { id?: unknown } | null)?.id === 'RoomBlock') as { roleActions?: unknown } | undefined;
  if (!ctrl || !Array.isArray(ctrl.roleActions)) return keys;
  for (const a of ctrl.roleActions as Array<{ actionName?: unknown; hashRole?: unknown }>) {
    const name = a?.actionName;
    if (typeof name === 'string' && (ROOM_BLOCK_ROLE_ACTIONS as readonly string[]).includes(name) && typeof a.hashRole === 'string' && a.hashRole !== '') keys[name as keyof RoomBlockRoleKeys] = a.hashRole;
  }
  return keys;
}
