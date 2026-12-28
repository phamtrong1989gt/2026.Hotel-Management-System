// shift-definition.util.ts — HÀM THUẦN của module Danh mục ca (không Angular / DOM; có test node `scripts/tests/shift-definition.util.test.mjs`): giờ HH:mm + «qua nửa đêm», kiểm form, quyết định hộp xác nhận ConfirmUsed,
// dựng payload ĐỦ trường, RequestId theo ý định, đọc phong bì kết quả. Giờ nghiệp vụ là CHUỖI «HH:mm» (UTC+7 do máy chủ quy ước) — KHÔNG `new Date()` để lấy giờ nghiệp vụ.

import {
  SHIFT_DEFINITION_NAME_MAX, SHIFT_DEFINITION_ORDER_MAX, SHIFT_DEFINITION_ORDER_MIN, SHIFT_DEFINITION_REQUEST_ID_MAX, SHIFT_DEFINITION_RESULT_CODE,
  type CreateShiftDefinitionPayload, type EditShiftDefinitionPayload, type SetShiftDefinitionActivePayload, type ShiftDefinitionDTO,
} from './shift-definition.model';

/** Chuỗi đã cắt khoảng trắng đầu / cuối; giá trị không phải chuỗi ⇒ ''. */
export function trimmedText(v: unknown): string {
  return typeof v === 'string' ? v.trim() : '';
}

/** Số nguyên (kể cả từ chuỗi số) hoặc null — dùng cho Thứ tự; '' / null / không phải số / số lẻ ⇒ null. */
export function integerOrNull(v: unknown): number | null {
  const n = typeof v === 'number' ? v : (typeof v === 'string' && v.trim() !== '' ? Number(v) : NaN);
  return Number.isInteger(n) ? n : null;
}

/** Id dương hoặc null. */
export function positiveIntOrNull(v: unknown): number | null {
  const n = integerOrNull(v);
  return n !== null && n > 0 ? n : null;
}

// ─── Giờ «HH:mm» ─────────────────────────────────────────────────────────────

/**
 * Đọc giờ «H:mm» / «HH:mm» (giờ 0..23, phút đúng hai chữ số 0..59, KHÔNG giây) thành «HH:mm» chuẩn; sai ⇒ null (R-10-09-6). Trả về: chuỗi chuẩn hoặc null.
 * Chỉ nhận chuỗi — giá trị khác ⇒ null (không đoán).
 */
export function normalizeTime(v: unknown): string | null {
  if (typeof v !== 'string') return null;
  const m = /^(\d{1,2}):(\d{2})$/.exec(v.trim());
  if (!m) return null;
  const hour = Number(m[1]);
  const minute = Number(m[2]);
  if (hour > 23 || minute > 59) return null;
  return `${String(hour).padStart(2, '0')}:${m[2]}`;
}

/** Số phút từ 00:00 của giờ hợp lệ; sai ⇒ null. */
export function minutesOf(v: unknown): number | null {
  const t = normalizeTime(v);
  return t === null ? null : Number(t.slice(0, 2)) * 60 + Number(t.slice(3, 5));
}

/** Ca qua nửa đêm ⇔ giờ kết thúc NHỎ HƠN giờ bắt đầu (R-10-09-7); hai giờ bằng nhau / sai định dạng ⇒ false. Cùng định nghĩa với máy chủ (`ShiftDefinitionRules.IsOvernight`). */
export function isOvernight(start: unknown, end: unknown): boolean {
  const s = minutesOf(start);
  const e = minutesOf(end);
  return s !== null && e !== null && e < s;
}

/** Dòng chỉ đọc của hộp (UI-10-09-9): 'overnight' khi qua nửa đêm, 'sameDay' khi cùng ngày, '' khi chưa đủ hai giờ hợp lệ hoặc hai giờ bằng nhau. */
export function overnightKind(start: unknown, end: unknown): 'overnight' | 'sameDay' | '' {
  const s = minutesOf(start);
  const e = minutesOf(end);
  if (s === null || e === null || s === e) return '';
  return e < s ? 'overnight' : 'sameDay';
}

// ─── Kiểm form ───────────────────────────────────────────────────────────────

export type ShiftFieldError = 'nameLength' | 'timeInvalid' | 'timeEqual' | 'orderInvalid';

export interface ShiftFormValues {
  name: unknown;
  startTime: unknown;
  endTime: unknown;
  order: unknown;
}

export type ShiftFormErrors = Partial<Record<keyof ShiftFormValues, ShiftFieldError>>;

/**
 * Kiểm form Thêm / Sửa theo R-10-09-4 / 6 / 7 / 9 (lớp đầu — máy chủ kiểm lại): Tên 1..100 sau cắt; hai giờ «HH:mm» hợp lệ; giờ kết thúc khác giờ bắt đầu (lỗi ở ô Giờ kết thúc); Thứ tự nguyên 0..9999 (bắt buộc ở form).
 * Trả về: lỗi theo ô (rỗng khi hợp lệ).
 */
export function validateShiftForm(v: ShiftFormValues): ShiftFormErrors {
  const e: ShiftFormErrors = {};
  const name = trimmedText(v.name);
  if (name.length < 1 || name.length > SHIFT_DEFINITION_NAME_MAX) e.name = 'nameLength';
  const start = normalizeTime(v.startTime);
  const end = normalizeTime(v.endTime);
  if (start === null) e.startTime = 'timeInvalid';
  if (end === null) e.endTime = 'timeInvalid';
  else if (start !== null && start === end) e.endTime = 'timeEqual';
  const order = integerOrNull(v.order);
  if (order === null || order < SHIFT_DEFINITION_ORDER_MIN || order > SHIFT_DEFINITION_ORDER_MAX) e.order = 'orderInvalid';
  return e;
}

/** Hai bộ giá trị form có GIỐNG ca hiện có không (so tên đã cắt, giờ chuẩn hoá, Thứ tự số) — khoá nút Lưu khi chưa đổi gì (F-10-09 luồng Sửa bước 2). */
export function isUnchanged(before: Pick<ShiftDefinitionDTO, 'name' | 'startTime' | 'endTime' | 'order'> | null | undefined, v: ShiftFormValues): boolean {
  if (!before) return false;
  return trimmedText(v.name) === before.name
    && normalizeTime(v.startTime) === normalizeTime(before.startTime)
    && normalizeTime(v.endTime) === normalizeTime(before.endTime)
    && integerOrNull(v.order) === before.order;
}

/** Lần sửa có đổi NHÃN (Tên / Giờ bắt đầu / Giờ kết thúc) không — chỉ đổi Thứ tự thì KHÔNG (R-10-09-13). Tên so từng ký tự (đổi hoa / thường cũng là đổi nhãn) — như máy chủ. */
export function labelChanged(before: Pick<ShiftDefinitionDTO, 'name' | 'startTime' | 'endTime'> | null | undefined, v: ShiftFormValues): boolean {
  if (!before) return false;
  return trimmedText(v.name) !== before.name
    || normalizeTime(v.startTime) !== normalizeTime(before.startTime)
    || normalizeTime(v.endTime) !== normalizeTime(before.endTime);
}

/** Có phải hiện hộp xác nhận «Ca này đã được chọn ở [n] ca làm việc…» không: nhãn đổi VÀ ca đã được chọn ít nhất một lần (`usedCount` > 0) — R-10-09-13 / UI-10-09-4. */
export function needsConfirmUsed(before: Pick<ShiftDefinitionDTO, 'name' | 'startTime' | 'endTime' | 'usedCount'> | null | undefined, v: ShiftFormValues): boolean {
  return !!before && usedCountOf(before.usedCount) > 0 && labelChanged(before, v);
}

/** `usedCount` an toàn: số nguyên không âm, ngược lại 0. */
export function usedCountOf(v: unknown): number {
  const n = integerOrNull(v);
  return n !== null && n > 0 ? n : 0;
}

// ─── RequestId ───────────────────────────────────────────────────────────────

/** Bộ sinh mã mặc định của RequestId: `crypto.randomUUID` khi có, không thì mã dựa trên thời điểm + số ngẫu nhiên (chỉ để PHÂN BIỆT ý định, không phải giờ nghiệp vụ). */
function defaultRandomId(): string {
  const c = (globalThis as { crypto?: { randomUUID?: () => string } }).crypto;
  if (c && typeof c.randomUUID === 'function') return c.randomUUID();
  return `sd-${Date.now().toString(36)}-${Math.random().toString(36).slice(2, 12)}`;
}

/** Mã ý định thao tác (≤ 64 ký tự, không rỗng) — `random` để test cố định; rỗng ⇒ dùng bộ sinh mặc định. */
export function newRequestId(random: () => string = defaultRandomId): string {
  const raw = random().trim();
  return (raw === '' ? defaultRandomId() : raw).slice(0, SHIFT_DEFINITION_REQUEST_ID_MAX);
}

/**
 * RequestId THEO Ý ĐỊNH của nút trên dòng (Ngừng dùng / Dùng lại): cùng khoá ⇒ GIỮ mã đã sinh (bấm lại sau lỗi mạng không ghi trùng); `forget` xoá sau Thành công / ERR-STATE để lần bấm sau là ý định MỚI.
 * `store` là bản đồ của màn (khoá = `${id}:${hướng}`).
 */
export function intentRequestId(store: Map<string, string>, key: string, random?: () => string): string {
  const known = store.get(key);
  if (known) return known;
  const fresh = newRequestId(random);
  store.set(key, fresh);
  return fresh;
}

// ─── Payload (ĐỦ trường — lessons #13) ───────────────────────────────────────

/** Chuỗi mốc `updatedDate` NGUYÊN VĂN từ máy chủ (không đổi qua Date); không phải chuỗi / rỗng ⇒ null. */
export function rawStamp(v: unknown): string | null {
  return typeof v === 'string' && v.trim() !== '' ? v : null;
}

/** Payload Thêm: tên cắt, giờ chuẩn «HH:mm», Thứ tự số (null khi bỏ trống ⇒ máy chủ đặt lớn nhất + 1), `requestId` của lần mở hộp. */
export function buildCreatePayload(raw: ShiftFormValues, requestId: string): CreateShiftDefinitionPayload {
  return {
    name: trimmedText(raw.name),
    startTime: normalizeTime(raw.startTime) ?? '',
    endTime: normalizeTime(raw.endTime) ?? '',
    order: integerOrNull(raw.order),
    requestId: trimmedText(requestId).slice(0, SHIFT_DEFINITION_REQUEST_ID_MAX),
  };
}

/**
 * Payload Sửa ĐỦ trường: id · name · startTime · endTime · order · expectedUpdatedDate (NGUYÊN chuỗi `updatedDate` của bản ghi lúc mở) · confirmUsed (tường minh true / false) · requestId.
 * `confirmUsed` chỉ true khi người dùng đã bấm Lưu ở hộp xác nhận (R-10-09-13).
 */
export function buildEditPayload(raw: ShiftFormValues, dto: Pick<ShiftDefinitionDTO, 'id' | 'updatedDate'> | null | undefined, requestId: string, confirmUsed: boolean): EditShiftDefinitionPayload {
  return {
    id: positiveIntOrNull(dto?.id),
    name: trimmedText(raw.name),
    startTime: normalizeTime(raw.startTime) ?? '',
    endTime: normalizeTime(raw.endTime) ?? '',
    order: integerOrNull(raw.order),
    expectedUpdatedDate: rawStamp(dto?.updatedDate),
    confirmUsed: confirmUsed === true,
    requestId: trimmedText(requestId).slice(0, SHIFT_DEFINITION_REQUEST_ID_MAX),
  };
}

/** Payload Ngừng dùng / Dùng lại: id + mốc `updatedDate` của DÒNG lúc người dùng thấy + requestId của ý định (R-10-09-15 / 16). */
export function buildActivePayload(row: Pick<ShiftDefinitionDTO, 'id' | 'updatedDate'> | null | undefined, requestId: string, confirmUsed = false): SetShiftDefinitionActivePayload {
  return {
    id: positiveIntOrNull(row?.id),
    expectedUpdatedDate: rawStamp(row?.updatedDate),
    requestId: trimmedText(requestId).slice(0, SHIFT_DEFINITION_REQUEST_ID_MAX),
    confirmUsed,
  };
}

// ─── Phong bì kết quả ────────────────────────────────────────────────────────

export interface SaveOutcome {
  /** `status true` — kể cả kết quả CŨ (ERR-DUP): KHÔNG phải lỗi, KHÔNG báo lỗi. */
  ok: boolean;
  /** Đây là kết quả CŨ của cùng RequestId. */
  duplicate: boolean;
  /** Câu của máy chủ (thông điệp SRS nguyên văn). */
  message: string;
  /** Tên ô lỗi của máy chủ (`field`) — để đặt lỗi dưới đúng ô; '' khi không có. */
  field: string;
  /** Lỗi là ERR-STATE (xung đột). */
  errState: boolean;
  /** Máy chủ đòi xác nhận (USED_CONFIRM_REQUIRED) — KHÔNG phải lỗi cuối; giao diện hỏi rồi gửi lại CÙNG RequestId với confirmUsed. */
  needsConfirm: boolean;
  /** `usedCount` mới nhất khi `needsConfirm` (cho hộp xác nhận); 0 nếu không có. */
  usedCount: number;
  /** Số ca làm việc CHƯA ĐÓNG đang chọn ca này khi lệnh Ngừng dùng đòi xác nhận (R-10-09-24); 0 nếu không có. */
  openShiftCount: number;
  /** Phải sinh RequestId MỚI: sau Thành công hoặc ERR-STATE. Lỗi khác GIỮ mã (gửi lại sau khi sửa vẫn chạy, không ghi trùng). */
  renewRequestId: boolean;
  /** Ca sau khi ghi (`data.item`, có `id` nguyên dương) khi thành công — mang `updatedDate` MỚI; null khi lỗi / phong bì lạ. */
  item: ShiftDefinitionDTO | null;
}

/**
 * Đọc phong bì của POST CreateShiftDefinition / PUT Edit / POST Deactivate · ReactivateShiftDefinition: `status true` ⇒ thành công (kể cả ERR-DUP); `status false` ⇒ lỗi — `data.resultCode` phân loại
 * (ERR-STATE · USED_CONFIRM_REQUIRED). Phong bì lạ / vắng ⇒ coi như lỗi không đổi RequestId.
 */
export function readSaveOutcome(res: unknown): SaveOutcome {
  const env = (res !== null && typeof res === 'object' ? res : {}) as { status?: unknown; message?: unknown; field?: unknown; data?: unknown };
  const data = (env.data !== null && typeof env.data === 'object' ? env.data : {}) as { resultCode?: unknown; isDuplicate?: unknown; item?: unknown; openShiftCount?: unknown };
  const item = (data.item !== null && typeof data.item === 'object' ? data.item : {}) as { usedCount?: unknown };
  const ok = env.status === true;
  const code = typeof data.resultCode === 'string' ? data.resultCode : '';
  const errState = !ok && code === SHIFT_DEFINITION_RESULT_CODE.ErrState;
  return {
    ok,
    duplicate: ok && (data.isDuplicate === true || code === SHIFT_DEFINITION_RESULT_CODE.Duplicate),
    message: typeof env.message === 'string' ? env.message : '',
    field: typeof env.field === 'string' ? env.field : '',
    errState,
    needsConfirm: !ok && code === SHIFT_DEFINITION_RESULT_CODE.UsedConfirmRequired,
    usedCount: usedCountOf(item.usedCount),
    openShiftCount: usedCountOf(data.openShiftCount),
    renewRequestId: ok || errState,
    item: ok && positiveIntOrNull((item as { id?: unknown }).id) !== null ? (item as ShiftDefinitionDTO) : null,
  };
}

/** Kết luận của hộp Thêm / Sửa sau MỘT lần gửi (hàm thuần — hộp chỉ làm theo; test node «Lưu hai lần liên tiếp»). */
export interface SaveStep {
  /** Phong bì đã đọc. */
  outcome: SaveOutcome;
  /**
   * Bản ghi hộp phải giữ làm GỐC cho lần gửi kế (mốc `expectedUpdatedDate` + luật «chưa đổi gì ⇒ khoá Lưu»): thành công và có `item` ⇒ `item` (mốc MỚI — phản hồi Sửa KHÔNG có `id` ở gốc `data`
   * nên footer lõi không tự thay `data.dto`; giữ bản cũ ⇒ «Lưu» lần hai gửi mốc cũ ⇒ ERR-STATE, mất thay đổi); ngược lại giữ nguyên `current`.
   */
  dto: ShiftDefinitionDTO | null;
  /**
   * Kết quả CŨ của cùng RequestId (ERR-DUP) nhưng nội dung form KHÁC bản ghi máy chủ trả (người dùng sửa thêm sau lần gửi mất phản hồi) ⇒ KHÔNG coi là «đã lưu»:
   * báo «yêu cầu trước đã được xử lý — hãy kiểm lại» và nạp lại bản ghi (lessons #22).
   */
  duplicateMismatch: boolean;
}

/**
 * Đọc kết quả một lần gửi Thêm / Sửa của hộp. Tham số: `current` bản ghi gốc hiện tại của hộp (null khi Thêm); `raw` giá trị form ĐÃ gửi; `res` phong bì máy chủ.
 * Trả về: `SaveStep` (bản ghi gốc mới + cờ ERR-DUP lệch nội dung). Không đổi đầu vào.
 */
export function applySaveResult(current: ShiftDefinitionDTO | null | undefined, raw: ShiftFormValues, res: unknown): SaveStep {
  const outcome = readSaveOutcome(res);
  const duplicateMismatch = outcome.duplicate && (outcome.item === null || !isUnchanged(outcome.item, raw));
  return {
    outcome,
    dto: outcome.ok && !duplicateMismatch && outcome.item !== null ? outcome.item : (current ?? null),
    duplicateMismatch,
  };
}

/**
 * Khoá ý định của nút Ngừng dùng / Dùng lại trên MỘT dòng: gắn Id + mốc `updatedDate` NGUYÊN CHUỖI của dòng + hướng. Dòng đã đổi (mốc khác, vd sau khi tải lại) ⇒ khoá khác ⇒ RequestId MỚI —
 * không gửi lại mã cũ (đã gắn với mốc cũ ⇒ máy chủ trả kết quả CŨ thay vì xét lại); cùng dòng cùng mốc (bấm lại sau lỗi mạng) ⇒ GIỮ mã (R-10-09-15; lessons #22).
 */
export function toggleIntentKey(row: Pick<ShiftDefinitionDTO, 'id' | 'updatedDate'>, activate: boolean): string {
  return `${row.id}:${rawStamp(row.updatedDate) ?? '-'}:${activate ? 'on' : 'off'}`;
}

/** Bỏ mọi ý định Ngừng dùng / Dùng lại KHÔNG còn khớp dòng nào đang hiện (mốc đã đổi sau khi tải lại) — gọi sau mỗi lượt tải danh sách. Tác dụng phụ: xoá khoá khỏi `store`. */
export function pruneToggleIntents(store: Map<string, string>, rows: readonly Pick<ShiftDefinitionDTO, 'id' | 'updatedDate'>[] | null | undefined): void {
  const live = new Set<string>();
  for (const row of rows ?? []) { live.add(toggleIntentKey(row, true)); live.add(toggleIntentKey(row, false)); }
  for (const key of [...store.keys()]) if (!live.has(key)) store.delete(key);
}

/** Validator thuần của ô Thứ tự: trống ⇒ để `required` báo; có giá trị mà KHÔNG phải số nguyên (1.5, «abc») ⇒ lỗi. Trả về: true khi hợp lệ / trống. */
export function isIntegerOrBlank(v: unknown): boolean {
  if (v === null || v === undefined || (typeof v === 'string' && v.trim() === '')) return true;
  return integerOrNull(v) !== null;
}

/** Nút «Ngừng dùng» chỉ ở dòng ĐANG DÙNG; «Dùng lại» chỉ ở dòng NGỪNG DÙNG (UI-10-09-3). */
export function canDeactivate(row: Pick<ShiftDefinitionDTO, 'isActive'> | null | undefined): boolean {
  return row?.isActive === true;
}

/** Nút «Dùng lại» chỉ ở dòng NGỪNG DÙNG (`isActive === false`); dữ liệu lạ ⇒ false. */
export function canReactivate(row: Pick<ShiftDefinitionDTO, 'isActive'> | null | undefined): boolean {
  return row?.isActive === false;
}

/**
 * Nút «Nhập Excel» có hiện không: Nhập = THÊM ca nên máy chủ đòi CẢ quyền `Edit` (thuộc tính `[AuthorizePermission]` của Import / ImportTemplate — bảng R67) LẪN quyền `Create`
 * (kiểm THÊM trong thân action — A-140). Thiếu một trong hai ⇒ ẩn (không hiện nút rồi bấm ra 403). Tham số: `has` hàm hỏi quyền của màn (`hasRole`); `keys` khoá quyền SSO. Trả về: true khi đủ hai quyền.
 */
export function canImport(has: (key: any) => boolean, keys: { Create?: unknown; Edit?: unknown } | null | undefined): boolean {
  return !!keys && has(keys.Create) === true && has(keys.Edit) === true;
}

/**
 * Câu báo khi ERR-DUP lệch nội dung (`SaveStep.duplicateMismatch`). Hộp THÊM: lần gửi trước (mất phản hồi) ĐÃ TẠO ca ⇒ nêu RÕ ca đã tạo (tên + giờ) để người dùng không bấm Lưu lần nữa
 * mà vô tình tạo ca thứ hai (review A-140); hộp SỬA hoặc không có ca kèm theo ⇒ câu chung «kiểm lại». Trả về: khoá i18n + tham số nội suy.
 */
export function duplicateNotice(item: Pick<ShiftDefinitionDTO, 'name' | 'startTime' | 'endTime'> | null | undefined, isEdit: boolean): { key: string; params: Record<string, string> } {
  if (isEdit || !item || trimmedText(item.name) === '') return { key: 'shift-definition.duplicateCheck', params: {} };
  return { key: 'shift-definition.duplicateCreated', params: { name: trimmedText(item.name), start: normalizeTime(item.startTime) ?? '', end: normalizeTime(item.endTime) ?? '' } };
}

/**
 * Bọc lời gọi Nhập Excel của hộp Nhập mở ở lượt khách sạn `openedTurn` (A-145, khuôn `hotelTurn` / `sameTurn` của Zone): còn đúng lượt ⇒ gọi `call` như thường; khách sạn đã đổi trong lúc hộp mở ⇒
 * KHÔNG gọi máy chủ (kể cả bước kiểm thử `dryRun` — kết quả sẽ so với ca của khách sạn MỚI), trả `refused()` (phong bì «khách sạn đã đổi» cho hộp hiện). Tham số: `openedTurn` lượt lúc mở hộp;
 * `currentTurn` đọc lượt hiện tại ĐÚNG LÚC gọi; `call` lời gọi thật; `refused` dựng phản hồi từ chối. Trả về: hàm cùng chữ ký `call`. Không tác dụng phụ ngoài `call` / `refused`.
 */
export function guardImportCall<R>(openedTurn: number, currentTurn: () => number, call: (file: File, dryRun: boolean) => R, refused: () => R): (file: File, dryRun: boolean) => R {
  return (file: File, dryRun: boolean) => (currentTurn() === openedTurn ? call(file, dryRun) : refused());
}
