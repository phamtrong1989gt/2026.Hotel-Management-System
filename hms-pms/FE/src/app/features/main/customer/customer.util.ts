// customer.util.ts — HÀM THUẦN của module Khách hàng (không Angular / DOM — chạy được bằng `node --test scripts/tests/customer.util.test.mjs`).
//   • CHỈ ĐỌC (R-03-03-5) theo khách sạn của LƯỢT TẢI gần nhất, chưa chắc thì KHOÁ, mỗi trạng thái một lý do: `readOnlyReason` · `isOtherHotelOnScreen` · `isRowLocked` · `recordLock`.
//   • Ô TÌM NHANH chờ 500 ms (R-03-03-43): `createDebouncer`.
//   • Chuẩn hoá + cảnh báo mềm do FE tính (R-03-03-6/11/13/15/19/21/22; decisions #23): `normalizeCard` · `cardWarningKey` · `phoneDigitCount` · `emailRuleBroken`.
//   • PAYLOAD GHI ĐỦ TRƯỜNG (lệnh Sửa thay toàn phần — R-03-03-32/33): `buildWritePayload`; mốc đồng thời gửi NGUYÊN CHUỖI.
//   • CẢNH BÁO TRÙNG hai bước (R-03-03-25/26/31) dùng chung cho khách và đối tác: `saveWithDuplicateGate` · `duplicateChoiceOf`.
//   • Đồng ý nhận thông báo (F-03-04) và «Tạo đối tác từ khách» (R-03-03-55/56).
// Dữ liệu LẠ từ máy chủ được xử lý NGHIÊM: không bao giờ biến «không đọc được» thành «được phép ghi» / «đã xác nhận». Không hàm nào ghi console / storage / URL.

import { isValidEmail, normalizeIdNumber } from '@core/utils/contact-rules.util';
import { CUSTOMER_CONSENT_CHANNEL, CUSTOMER_DUPLICATE_TYPE, CUSTOMER_ID_TYPE, CUSTOMER_MIN_BIRTHDAY, CUSTOMER_PARTNER_CODE_PREFIX, CUSTOMER_PARTNER_MAX_LENGTH } from './customer.model';
import type {
  CustomerConsent, CustomerConsentSheet, CustomerCreatedPartner, CustomerDuplicate, CustomerGuestClassOption, CustomerHotelOption, CustomerPartnerDuplicate, CustomerPartnerGroupOption,
} from './customer.model';

// ── GIÁ TRỊ CƠ BẢN ────────────────────────────────────────────────────────────

/** Đổi giá trị lạ sang số nguyên DƯƠNG, ngược lại null. Tham số: `value` số / chuỗi số. */
export function positiveIntOrNull(value: unknown): number | null {
  const n = typeof value === 'string' && value.trim() !== '' ? Number(value) : value;
  return typeof n === 'number' && Number.isInteger(n) && n > 0 ? n : null;
}

/** Giá trị ENUM (số nguyên ≥ 0 — 0 LÀ giá trị hợp lệ: Nam, Căn cước công dân); trống / lạ ⇒ null. */
export function enumOrNull(value: unknown): number | null {
  const n = typeof value === 'string' && value.trim() !== '' ? Number(value) : value;
  return typeof n === 'number' && Number.isInteger(n) && n >= 0 ? n : null;
}

/** Cắt khoảng trắng hai đầu; trống / không phải chuỗi ⇒ null (khớp `CustomerRules.Clean`). */
export function textOrNull(value: unknown): string | null {
  const text = typeof value === 'string' ? value.trim() : '';
  return text === '' ? null : text;
}

// ── CHỈ ĐỌC (R-03-03-5) ───────────────────────────────────────────────────────

/**
 * Khách sạn của các DÒNG ĐANG HIỆN = khách sạn đã hỏi ở lượt tải THÀNH CÔNG gần nhất (null = khách sạn của vai trò); `undefined` = chưa có lượt nào thành công.
 * Ô lọc «Khách sạn» không tự tìm khi đổi nên giá trị ô lọc có thể KHÁC khách sạn của dòng đang hiện.
 */
export type LoadedHotel = number | null | undefined;

/** Lý do khoá đường ghi / xuất ('' = ghi được). Mỗi lý do có một câu tooltip riêng (`customer.readOnlyHint.<lý do>`). */
export type CustomerReadOnlyReason = '' | 'loading' | 'loadFailed' | 'unknownHotel' | 'otherHotel' | 'pendingFilter';

/** Id khách sạn mà ô lọc đang chọn ĐÚNG MỘT; rỗng / nhiều hơn một / giá trị lạ ⇒ null (= khách sạn của vai trò). Tham số: `value` tham số `hotelId` của lưới. */
export function hotelIdFromFilter(value: unknown): number | null {
  if (Array.isArray(value)) return value.length === 1 ? positiveIntOrNull(value[0]) : null;
  return positiveIntOrNull(value);
}

/** Đang xem một khách sạn KHÁC khách sạn của vai trò (hoặc đã chọn khách sạn nhưng CHƯA biết khách sạn của vai trò — fail-closed). null = khách sạn của vai trò. */
export function isForeignHotel(hotelId: number | null, currentHotelId: number | null): boolean {
  if (hotelId === null) return false;
  return currentHotelId === null || hotelId !== currentHotelId;
}

/**
 * Lý do khoá mọi đường ghi / xuất — FAIL-CLOSED: chỉ '' khi ĐÃ tải xong một lượt VÀ cả khách sạn của dòng đang hiện lẫn khách sạn đang chọn ở ô lọc (chưa tìm) đều là khách sạn của vai trò.
 * Tham số: `loaded` khách sạn của dòng đang hiện; `filterHotelId` ô lọc; `currentHotelId` khách sạn của vai trò; `loadFailed` lượt tải gần nhất lỗi (chỉ đổi câu khi chưa có lượt nào thành công).
 */
export function readOnlyReason(loaded: LoadedHotel, filterHotelId: number | null, currentHotelId: number | null, loadFailed: boolean): CustomerReadOnlyReason {
  if (loaded === undefined) return loadFailed ? 'loadFailed' : 'loading';
  if (isForeignHotel(loaded, currentHotelId)) return currentHotelId === null ? 'unknownHotel' : 'otherHotel';
  if (isForeignHotel(filterHotelId, currentHotelId)) return currentHotelId === null ? 'unknownHotel' : 'pendingFilter';
  return '';
}

/** Các dòng đang hiện CHẮC CHẮN thuộc khách sạn khác ⇒ dải «Đang xem khách sạn <tên> (chỉ đọc)». Chưa tải / chưa biết khách sạn của vai trò ⇒ false (không gắn nhãn sai). */
export function isOtherHotelOnScreen(loaded: LoadedHotel, currentHotelId: number | null): boolean {
  return loaded !== undefined && loaded !== null && currentHotelId !== null && loaded !== currentHotelId;
}

/** Id khách sạn CỦA VAI TRÒ từ `data` của SearchHotels (phần tử `isCurrent === true`); không có / dữ liệu lạ ⇒ null. */
export function currentHotelIdOf(payload: unknown): number | null {
  if (!Array.isArray(payload)) return null;
  for (const item of payload) {
    if (item !== null && typeof item === 'object' && (item as { isCurrent?: unknown }).isCurrent === true) {
      const id = positiveIntOrNull((item as { id?: unknown }).id);
      if (id !== null) return id;
    }
  }
  return null;
}

/** Tên khách sạn Id `id` trong `data` của SearchHotels (nhãn dải chỉ đọc): `name` thiếu ⇒ `displayName`; không thấy ⇒ ''. */
export function hotelNameOf(payload: unknown, id: number | null): string {
  if (id === null || !Array.isArray(payload)) return '';
  for (const item of payload as Partial<CustomerHotelOption>[]) {
    if (item !== null && typeof item === 'object' && item.id === id) {
      return typeof item.name === 'string' && item.name !== '' ? item.name : (typeof item.displayName === 'string' ? item.displayName : '');
    }
  }
  return '';
}

/** Dòng KHÔNG được Sửa / Đồng ý / Tạo đối tác (R-03-03-5/35): đã ẩn danh hoá, đã gộp, hoặc máy chủ không nói rõ là ghi được (`isReadOnly` khác `false`). */
export function isRowLocked(row: { isReadOnly?: unknown; isAnonymized?: unknown; mergedIntoId?: unknown } | null | undefined): boolean {
  if (!row) return true;
  return row.isAnonymized === true || (row.mergedIntoId !== null && row.mergedIntoId !== undefined) || row.isReadOnly !== false;
}

/** Lý do hộp khách mở ở chế độ chỉ xem ('' = sửa được): đã gộp · đã ẩn danh hoá · hồ sơ của khách sạn đang xem · màn danh sách đang khoá. */
export type CustomerRecordLock = '' | 'merged' | 'anonymized' | 'otherHotel' | 'screen';

/** Suy lý do khoá của MỘT hồ sơ trong hộp (UI-03-03-4). Tham số: `dto` bản ghi (null = hộp Thêm); `screenLocked` màn danh sách đang chỉ đọc. */
export function recordLock(dto: { isReadOnly?: unknown; isAnonymized?: unknown; mergedIntoId?: unknown } | null | undefined, screenLocked: boolean): CustomerRecordLock {
  if (dto) {
    if (dto.mergedIntoId !== null && dto.mergedIntoId !== undefined) return 'merged';
    if (dto.isAnonymized === true) return 'anonymized';
    if (dto.isReadOnly === true) return 'otherHotel';
  }
  return screenLocked ? 'screen' : '';
}

// ── Ô LỌC Ở TIÊU ĐỀ CỘT ───────────────────────────────────────────────────────

/**
 * Tên THAM SỐ lọc của một cột ở hàng lọc — CÙNG công thức `g-table-template.findParamKey` của lõi: `find.param` (vd cột `careStaffName` lọc `careStaffId`) → `field` → khoá cột bỏ hậu tố `_find`.
 * Màn tự vẽ hàng lọc (`#findTpl`) PHẢI dùng hàm này, `getParamKey` của lớp nền không đọc `find.param`.
 */
export function findParamKeyOf(col: { key?: string; field?: string; find?: { param?: string } } | null | undefined): string {
  return col?.find?.param || col?.field || (col?.key ?? '').replace('_find', '');
}

// ── Ô TÌM NHANH (R-03-03-43) ──────────────────────────────────────────────────

/** Bộ trì hoãn một việc: `push` đặt lại đồng hồ, `flush` chạy ngay (Enter), `cancel` bỏ. */
export interface Debouncer { push(): void; flush(): void; cancel(): void; }

/**
 * Chạy `run` sau `delayMs` kể từ lần `push` CUỐI. `flush` huỷ đồng hồ rồi chạy ngay; `cancel` huỷ đồng hồ, không chạy.
 * Tham số: `schedule` / `unschedule` thay được để kiểm thử (mặc định `setTimeout` / `clearTimeout`).
 */
export function createDebouncer(
  delayMs: number,
  run: () => void,
  schedule: (fn: () => void, ms: number) => unknown = (fn, ms) => setTimeout(fn, ms),
  unschedule: (handle: unknown) => void = (handle) => clearTimeout(handle as ReturnType<typeof setTimeout>),
): Debouncer {
  let handle: unknown = null;
  const cancel = (): void => {
    if (handle !== null) unschedule(handle);
    handle = null;
  };
  return {
    push: () => { cancel(); handle = schedule(() => { handle = null; run(); }, delayMs); },
    flush: () => { cancel(); run(); },
    cancel,
  };
}

// ── CHUẨN HOÁ, KIỂM VÀ CẢNH BÁO MỀM ───────────────────────────────────────────

/** Họ tên chuẩn hoá: cắt hai đầu, gộp khoảng trắng liên tiếp thành một (R-03-03-6). */
export function normalizeFullName(value: unknown): string {
  return typeof value === 'string' ? value.trim().replace(/\s+/g, ' ') : '';
}

/** Số giấy tờ chuẩn hoá (bỏ khoảng trắng và gạch ngang, chữ hoa — R-03-03-19); trống ⇒ null. */
export function normalizeCard(value: unknown): string | null {
  const text = normalizeIdNumber(value);
  return text === '' ? null : text;
}

/** Lỗi độ dài tính SAU chuẩn hoá (R-03-03-6/9): trả giá trị lỗi mang câu, hoặc null. */
export function lengthError(normalized: string | null, max: number): { customerLength: { messageKey: string; params: { n: number } } } | null {
  return (normalized?.length ?? 0) > max ? { customerLength: { messageKey: 'customer.maxLength', params: { n: max } } } : null;
}

/** Trạng thái ô Loại giấy tờ theo ô Số (R-03-03-22/23): số trống ⇒ khoá và xoá loại; có số ⇒ mở và BẮT BUỘC. */
export function idTypeState(card: unknown): { enabled: boolean; clear: boolean } {
  const filled = normalizeCard(card) !== null;
  return { enabled: filled, clear: !filled };
}

/** Khoá i18n của cảnh báo mềm mẫu số giấy tờ theo loại (R-03-03-21; KHÔNG chặn Lưu), hoặc null. */
export function cardWarningKey(type: unknown, card: unknown): string | null {
  const number = normalizeCard(card);
  const kind = enumOrNull(type);
  if (number === null || kind === null) return null;
  if (kind === CUSTOMER_ID_TYPE.citizenId || kind === CUSTOMER_ID_TYPE.drivingLicense) return /^\d{12}$/.test(number) ? null : 'customer.warn.idTwelve';
  if (kind === CUSTOMER_ID_TYPE.identityCard) return /^(?:\d{9}|\d{12})$/.test(number) ? null : 'customer.warn.idOldCard';
  if (kind === CUSTOMER_ID_TYPE.passport) return /^[A-Z0-9]{6,9}$/.test(number) ? null : 'customer.warn.idPassport';
  return null;
}

/** Số chữ số của điện thoại SAU chuẩn hoá so trùng (R-03-03-12: bỏ trắng . - ( ), `+84` ⇒ `0`, `84` + 11 số ⇒ `0`). */
export function phoneDigitCount(value: unknown): number {
  if (typeof value !== 'string') return 0;
  let text = value.replace(/[\s.\-()]/g, '');
  if (text.startsWith('+84')) text = `0${text.slice(3)}`;
  else if (/^84\d{9}$/.test(text)) text = `0${text.slice(2)}`;
  return text.replace(/\D/g, '').length;
}

/** Số chữ số cần cảnh báo (dưới 8 hoặc trên 15 — R-03-03-11; KHÔNG chặn Lưu); trống / trong khoảng ⇒ null. */
export function phoneWarningCount(value: unknown): number | null {
  if (textOrNull(value) === null) return null;
  const n = phoneDigitCount(value);
  return n < 8 || n > 15 ? n : null;
}

/** Tên của một mục danh mục theo id (0 hợp lệ với enum); không thấy ⇒ ''. */
export function categoryNameOf(list: unknown, id: unknown): string {
  const key = enumOrNull(id);
  if (key === null || !Array.isArray(list)) return '';
  const hit = (list as Array<{ id?: unknown; name?: unknown } | null>).find((x) => x?.id === key);
  return typeof hit?.name === 'string' ? hit.name : '';
}

/** Email đang nhập VI PHẠM luật dạng không (R-03-03-14/15): trống ⇒ không; giữ nguyên email đang lưu ⇒ không; còn lại theo luật email của lõi (decisions #13). */
export function emailRuleBroken(value: unknown, original: unknown, isValid: (email: string) => boolean = isValidEmail): boolean {
  const text = textOrNull(value);
  if (text === null || text === textOrNull(original)) return false;
  return !isValid(text);
}

/** Hiện «Email cũ sai dạng, hãy sửa hoặc xoá» khi máy chủ báo email đang lưu sai dạng VÀ người dùng chưa đổi nó (R-03-03-15). */
export function showsOldEmailWarning(emailInvalid: unknown, original: unknown, value: unknown): boolean {
  return emailInvalid === true && textOrNull(value) !== null && textOrNull(value) === textOrNull(original);
}

/** Ngày dạng `yyyy-MM-dd`: chuỗi lấy đúng phần ngày (không đổi múi giờ), Date lấy ngày địa phương; trống / lạ ⇒ null. */
export function dateOnlyText(value: unknown): string | null {
  if (value instanceof Date) {
    if (Number.isNaN(value.getTime())) return null;
    const pad = (n: number): string => String(n).padStart(2, '0');
    return `${value.getFullYear()}-${pad(value.getMonth() + 1)}-${pad(value.getDate())}`;
  }
  return typeof value === 'string' ? (/^(\d{4}-\d{2}-\d{2})/.exec(value)?.[1] ?? null) : null;
}

/** Giá trị ô ngày: chuỗi máy chủ trả ⇒ `Date` 00:00 giờ địa phương đúng ngày đó (không để trình duyệt đổi múi giờ làm lệch ngày); trống / lạ ⇒ null. */
export function toLocalDate(value: unknown): Date | null {
  const text = dateOnlyText(value);
  if (text === null) return null;
  const [year, month, day] = text.split('-').map(Number);
  return new Date(year, month - 1, day);
}

/** Hôm nay theo đồng hồ UTC+7 dạng `yyyy-MM-dd` (R-03-03-10). Tham số: `nowMs` mốc hiện tại (test truyền mốc cố định). */
export function todayVietnamText(nowMs: number = Date.now()): string {
  return new Date(nowMs + 7 * 3600 * 1000).toISOString().slice(0, 10);
}

/** Ngày sinh sai (R-03-03-10): có nhập mà không đọc được, trước 1900-01-01 hoặc sau hôm nay. Trống ⇒ không sai. */
export function isBirthdayBroken(value: unknown, today: string): boolean {
  if (value === null || value === undefined || value === '') return false;
  const text = dateOnlyText(value);
  return text === null || text < CUSTOMER_MIN_BIRTHDAY || text > today;
}

// ── PAYLOAD GHI ───────────────────────────────────────────────────────────────

/** Thân lệnh Thêm / Sửa khách (CreateCustomerCommand / EditCustomerCommand). */
export interface CustomerWritePayload {
  id?: number;
  hotelId: number | null;
  fullName: string;
  sex: number | null;
  nationalityId: number | null;
  identificationCard: string | null;
  identificationType: number | null;
  phone: string | null;
  email: string | null;
  address: string | null;
  birthday: string | null;
  guestClassId: number | null;
  careStaffId: number | null;
  note: string | null;
  expectedUpdatedDate?: string | null;
  allowNotification?: boolean;
  confirmWarnings: boolean;
}

/**
 * Dựng payload ĐỦ trường từ `form.getRawValue()` (gồm cả ô đang khoá): số giấy tờ trống ⇒ loại cũng trống (R-03-03-23); điện thoại giữ NGUYÊN VĂN (R-03-03-11/19), chỉ khoảng trắng ⇒ null;
 * Sửa gửi `id` + `expectedUpdatedDate` = `context.stamp` NGUYÊN CHUỖI (nơi gọi tính bằng `editStamp(dto)` của `features/shared/catalog-edit-stamp.util` — `updatedDate`, chưa sửa thì `createdDate`; R-03-03-32, A-142);
 * chỉ Thêm gửi `allowNotification` (R-03-03-28). Không đổi đầu vào.
 * `hotelId`: Thêm gửi khách sạn ĐANG THẤY (`viewedHotelId`, rỗng ⇒ `currentHotelId` — khách sạn của vai trò lúc mở màn) để máy chủ từ chối khi vai trò đã đổi khách sạn (R-03-03-3/5); Sửa chỉ gửi `viewedHotelId`.
 */
export function buildWritePayload(
  value: Record<string, unknown>,
  context: { isEdit: boolean; viewedHotelId: number | null; currentHotelId?: number | null; id?: unknown; stamp?: unknown },
): CustomerWritePayload {
  const card = normalizeCard(value['identificationCard']);
  const phone = value['phone'];
  const payload: CustomerWritePayload = {
    hotelId: context.isEdit ? context.viewedHotelId : (context.viewedHotelId ?? context.currentHotelId ?? null),
    fullName: normalizeFullName(value['fullName']),
    sex: enumOrNull(value['sex']),
    nationalityId: positiveIntOrNull(value['nationalityId']),
    identificationCard: card,
    identificationType: card === null ? null : enumOrNull(value['identificationType']),
    phone: typeof phone === 'string' && phone.trim() !== '' ? phone : null,
    email: textOrNull(value['email']),
    address: textOrNull(value['address']),
    birthday: dateOnlyText(value['birthday']),
    guestClassId: positiveIntOrNull(value['guestClassId']),
    careStaffId: positiveIntOrNull(value['careStaffId']),
    note: textOrNull(value['note']),
    confirmWarnings: false,
  };
  if (context.isEdit) {
    const id = positiveIntOrNull(context.id);
    if (id !== null) payload.id = id;
    payload.expectedUpdatedDate = typeof context.stamp === 'string' && context.stamp.trim() !== '' ? context.stamp : null;
  } else {
    payload.allowNotification = value['allowNotification'] === true;
  }
  return payload;
}

/** Thân POST /FindDuplicates (FindCustomerDuplicatesCommand) — dữ liệu cá nhân đi trong THÂN, không lên URL. */
export interface CustomerDuplicateQuery {
  id?: number;
  hotelId: number | null;
  identificationCard: string | null;
  nationalityId: number | null;
  phone: string | null;
}

/** Thân FindDuplicates lấy từ payload ghi; kèm `id` khi Sửa (máy chủ loại trừ chính hồ sơ — R-03-03-31). */
export function buildDuplicateQuery(payload: CustomerWritePayload): CustomerDuplicateQuery {
  const query: CustomerDuplicateQuery = { hotelId: payload.hotelId, identificationCard: payload.identificationCard, nationalityId: payload.nationalityId, phone: payload.phone };
  if (payload.id !== undefined) query.id = payload.id;
  return query;
}

// ── CẢNH BÁO TRÙNG HAI BƯỚC ───────────────────────────────────────────────────

/** Lựa chọn ở hộp cảnh báo trùng: ghi tiếp · dùng bản ghi đã có · quay lại form. */
export type DuplicateChoice<T> = { action: 'confirm' } | { action: 'use-existing'; row: T } | { action: 'back' };

/** Kết cục một lượt Lưu qua cổng cảnh báo trùng. */
export type DuplicateSaveOutcome<R, T> = { kind: 'response'; response: R } | { kind: 'use-existing'; row: T } | { kind: 'back' };

/** Phản hồi ghi có phải CẢNH BÁO TRÙNG không: thất bại VÀ `field` = `ConfirmWarnings` (không phân biệt hoa thường). */
export function isDuplicateWarning(mutation: { ok?: boolean; field?: string | null } | null | undefined): boolean {
  return !!mutation && mutation.ok === false && typeof mutation.field === 'string' && mutation.field.toLowerCase() === 'confirmwarnings';
}

/** Mảng bản ghi trùng hợp lệ (có `id` dương) từ `data` của FindDuplicates; dữ liệu lạ ⇒ [] (hộp không mở, không tự xác nhận). */
export function duplicateRowsOf<T>(payload: unknown): T[] {
  if (!Array.isArray(payload)) return [];
  return (payload as T[]).filter((x) => x !== null && typeof x === 'object' && positiveIntOrNull((x as { id?: unknown }).id) !== null);
}

/** Có khách «Trùng giấy tờ và quốc tịch» ở chế độ Thêm ⇒ ẨN «Vẫn tạo mới» (R-03-03-26). */
export function hasBlockingRow(rows: ReadonlyArray<{ isBlocking?: unknown }>): boolean {
  return rows.some((x) => x.isBlocking === true);
}

/** Đổi kết quả đóng hộp cảnh báo thành lựa chọn: `confirm` chỉ khi KHÔNG bị chặn; `use-existing` phải mang dòng; mọi thứ khác (Esc, ×) ⇒ quay lại. */
export function duplicateChoiceOf<T>(result: unknown, blocked: boolean): DuplicateChoice<T> {
  const choice = (result !== null && typeof result === 'object' ? result : {}) as { action?: unknown; row?: unknown };
  if (choice.action === 'confirm' && !blocked) return { action: 'confirm' };
  if (choice.action === 'use-existing' && choice.row !== null && typeof choice.row === 'object') return { action: 'use-existing', row: choice.row as T };
  return { action: 'back' };
}

/**
 * Lưu hai bước: GỬI chưa xác nhận (máy chủ kiểm lỗi cứng trước) → máy chủ cảnh báo trùng thì lấy danh sách → hỏi → chỉ khi chọn ghi mới GỬI LẠI có xác nhận.
 * Không lấy được danh sách (rỗng) ⇒ trả nguyên phản hồi cảnh báo cho chân hộp báo câu của máy chủ, KHÔNG tự xác nhận.
 */
export async function saveWithDuplicateGate<R, T>(deps: {
  send: (confirmWarnings: boolean) => Promise<R>;
  isWarning: (response: R) => boolean;
  findDuplicates: () => Promise<T[]>;
  ask: (rows: T[]) => Promise<DuplicateChoice<T>>;
}): Promise<DuplicateSaveOutcome<R, T>> {
  const first = await deps.send(false);
  if (!deps.isWarning(first)) return { kind: 'response', response: first };
  const rows = await deps.findDuplicates();
  if (rows.length === 0) return { kind: 'response', response: first };
  const choice = await deps.ask(rows);
  if (choice.action === 'confirm') return { kind: 'response', response: await deps.send(true) };
  if (choice.action === 'use-existing') return { kind: 'use-existing', row: choice.row };
  return { kind: 'back' };
}

/** Ô lọc điền khi bấm «Dùng hồ sơ này» (UI-03-03-6): cột nào, giá trị gì. */
export interface CustomerExistingSearch { name: 'nameKeyword' | 'phoneKeyword' | 'cardKeyword'; value: string; }

/** Số giấy tờ máy chủ đã che (chỉ còn 4 ký tự cuối, A-237 mục 3) — không dùng để tìm lại hay so sánh. */
export function isMaskedCard(card: string | null): boolean {
  return card !== null && card.includes('•');
}

/** Trùng điện thoại ⇒ lọc cột Điện thoại; trùng giấy tờ ⇒ cột Số giấy tờ (số đầy đủ); số đã che hoặc thiếu ⇒ cột Điện thoại rồi Họ tên. */
export function existingSearchOf(row: Pick<CustomerDuplicate, 'matchType' | 'phone' | 'identificationCard' | 'fullName'>): CustomerExistingSearch {
  const phone = textOrNull(row.phone);
  const raw = textOrNull(row.identificationCard);
  const card = isMaskedCard(raw) ? null : raw;
  if (row.matchType === CUSTOMER_DUPLICATE_TYPE.phone && phone) return { name: 'phoneKeyword', value: phone };
  if (card) return { name: 'cardKeyword', value: card };
  if (phone) return { name: 'phoneKeyword', value: phone };
  return { name: 'nameKeyword', value: row.fullName };
}

/** Tham số lưới sau «Dùng hồ sơ này»: bỏ MỌI bộ lọc, về trang 1, giữ cỡ trang / sắp xếp, chỉ còn ô lọc của hồ sơ đó. */
export function paramsForExisting(params: Record<string, unknown>, search: CustomerExistingSearch, defaultPageSize: number): Record<string, unknown> {
  const next: Record<string, unknown> = { pageIndex: 1, pageSize: params['pageSize'] ?? defaultPageSize, [search.name]: search.value };
  for (const name of ['sortby', 'sorttype']) {
    if (params[name] !== undefined) next[name] = params[name];
  }
  return next;
}

/** Tổng bề rộng các cột hiện sẵn (1078) cộng khung quanh bảng (292): màn rộng hơn mức này thì còn phần dư. */
export const CUSTOMER_LIST_FIXED_WIDTH = 1370;

/**
 * Bề rộng một cột «nhận phần dư» (Họ tên và Email chia đôi), tính ra px LÚC MỞ màn. Khai đủ bề rộng cho mọi cột thì lõi chia phần dư cho cả cột nút (giãn quá cỡ), nên phần dư được cộng thẳng
 * vào hai cột chữ; màn hẹp giữ bề rộng gốc và bảng cuộn ngang. Tham số: `base` bề rộng gốc; `windowWidth` bề rộng cửa sổ.
 */
export function wideColumnWidth(base: number, windowWidth: number): string {
  return `${base + Math.max(0, Math.floor((windowWidth - CUSTOMER_LIST_FIXED_WIDTH) / 2))}px`;
}

/** Phản hồi Thêm khách có kênh đồng ý CHƯA ghi được không (R-03-03-29). */
export function hasFailedConsent(payload: unknown): boolean {
  const failed = (payload as { consentFailedChannels?: unknown } | null | undefined)?.consentFailedChannels;
  return Array.isArray(failed) && failed.length > 0;
}

// ── ĐỒNG Ý NHẬN THÔNG BÁO (F-03-04) ──────────────────────────────────────────

/** Đọc `data` của GetConsents; dữ liệu lạ ⇒ null (hộp báo lỗi, không cho lưu); `isReadOnly` khác `false` ⇒ chỉ đọc (fail-closed). */
export function consentSheetOf(payload: unknown): CustomerConsentSheet | null {
  if (payload === null || typeof payload !== 'object') return null;
  const sheet = payload as CustomerConsentSheet;
  if (positiveIntOrNull(sheet.customerId) === null || !Array.isArray(sheet.channels)) return null;
  const known: number[] = [CUSTOMER_CONSENT_CHANNEL.email, CUSTOMER_CONSENT_CHANNEL.sms];
  const channels = sheet.channels
    .filter((x) => x !== null && typeof x === 'object' && known.includes(x.channel))
    .sort((a, b) => a.channel - b.channel);
  return { ...sheet, isReadOnly: sheet.isReadOnly !== false, channels };
}

/** Câu phụ dưới công tắc (UI-03-04-3): chưa có dòng · mặc định chưa đồng ý · cập nhật bởi ai. */
export function consentMetaKey(row: Pick<CustomerConsent, 'changedDate' | 'isDefaultRow' | 'isAllowed' | 'changedUserName'>): string {
  if (!row.changedDate) return 'customer.consent.metaNone';
  if (row.isDefaultRow && !row.isAllowed) return 'customer.consent.metaDefault';
  return textOrNull(row.changedUserName) !== null ? 'customer.consent.metaChanged' : 'customer.consent.metaChangedNoUser';
}

/** Chỉ những kênh người dùng ĐÃ ĐỔI so với lúc nạp (không đè kênh khác bằng giá trị cũ). Giá trị công tắc khác boolean ⇒ bỏ. */
export function changedConsents(rows: ReadonlyArray<Pick<CustomerConsent, 'channel' | 'isAllowed'>>, values: Record<number, unknown>): Array<{ channel: number; isAllowed: boolean }> {
  const changed: Array<{ channel: number; isAllowed: boolean }> = [];
  for (const row of rows) {
    const value = values[row.channel];
    if (typeof value === 'boolean' && value !== row.isAllowed) changed.push({ channel: row.channel, isAllowed: value });
  }
  return changed;
}

// ── TẠO ĐỐI TÁC TỪ KHÁCH (R-03-03-55/56) ─────────────────────────────────────

/** Thân POST /CreatePartner (CreatePartnerFromCustomerCommand). */
export interface CustomerPartnerPayload {
  customerId: number;
  hotelId: number | null;
  partnerGroupId: number | null;
  code: string;
  name: string;
  phone: string | null;
  taxCode: string | null;
  email: string | null;
  address: string | null;
  confirmWarnings: boolean;
}

/** Giá trị điền sẵn: Mã «KH{id}», Tên = họ tên, Điện thoại = điện thoại; Nhóm nguồn khách, MST, Email, Địa chỉ để TRỐNG (R-03-03-55). */
export function partnerPrefill(customer: { id: number; fullName?: string | null; phone?: string | null }): Record<string, unknown> {
  return {
    partnerGroupId: null,
    code: `${CUSTOMER_PARTNER_CODE_PREFIX}${customer.id}`,
    name: (customer.fullName ?? '').slice(0, CUSTOMER_PARTNER_MAX_LENGTH.name),
    phone: textOrNull(customer.phone),
    taxCode: null,
    email: null,
    address: null,
  };
}

/** Dựng thân lệnh tạo đối tác từ giá trị form; ô tuỳ chọn trống ⇒ null; `confirmWarnings` mặc định false. */
export function buildPartnerPayload(value: Record<string, unknown>, customerId: number, hotelId: number | null): CustomerPartnerPayload {
  return {
    customerId,
    hotelId,
    partnerGroupId: positiveIntOrNull(value['partnerGroupId']),
    code: textOrNull(value['code']) ?? '',
    name: textOrNull(value['name']) ?? '',
    phone: textOrNull(value['phone']),
    taxCode: textOrNull(value['taxCode']),
    email: textOrNull(value['email']),
    address: textOrNull(value['address']),
    confirmWarnings: false,
  };
}

/** Thân POST Partner/FindDuplicates: Tên · MST · Điện thoại. */
export function buildPartnerDuplicateQuery(payload: CustomerPartnerPayload): Pick<CustomerPartnerDuplicate, 'name' | 'taxCode' | 'phone'> {
  return { name: payload.name, taxCode: payload.taxCode, phone: payload.phone };
}

/** Nhóm nguồn khách hợp lệ từ `data` của SearchGroups; không phải mảng ⇒ null (= không tải được — KHÔNG kết luận «khách sạn chưa có nhóm»). */
export function groupOptionsOf(payload: unknown): CustomerPartnerGroupOption[] | null {
  if (!Array.isArray(payload)) return null;
  return (payload as CustomerPartnerGroupOption[]).filter((x) => x !== null && typeof x === 'object' && positiveIntOrNull(x.id) !== null);
}

/** Hạng khách hợp lệ từ `data` của SearchGuestClasses (bỏ phần tử lạ); không phải mảng ⇒ null (= không tải được — KHÔNG kết luận «khách sạn chưa có hạng»). */
export function guestClassOptionsOf(payload: unknown): CustomerGuestClassOption[] | null {
  if (!Array.isArray(payload)) return null;
  return (payload as CustomerGuestClassOption[]).filter((x) => x !== null && typeof x === 'object' && positiveIntOrNull(x.id) !== null);
}

/** Đổi ngữ cảnh nào buộc nạp lại hạng khách (không nằm trong categoryData nên lõi không tự thay): `account` (làm mới tài khoản / quyền) hoặc `catalog` do người dùng bấm «Tải lại tất cả» (`manual`). */
export function reloadsGuestClasses(change: { kind: string; manual?: boolean }): boolean {
  return change.kind === 'account' || (change.kind === 'catalog' && change.manual === true);
}

/** Bộ nạp hạng khách theo khách sạn: `load` chỉ gọi mạng khi khách sạn khác lần nạp trước (null = của vai trò); `reset` bỏ danh sách và vô hiệu lượt đang bay. */
export interface GuestClassLoader { load(hotelId: number | null): void; reset(): void; }

/**
 * Dựng bộ nạp CHỈ NHẬN kết quả của lượt mới nhất (số thứ tự lượt): phản hồi muộn bị bỏ kể cả khi cùng khoá khách sạn (vd null trước và sau khi làm mới tài khoản).
 * Tham số: `fetch` gọi API rồi gọi `done` (null = không tải được); `apply` nhận danh sách để hiện (`failed` = lượt mới nhất lỗi ⇒ lượt `load` sau nạp lại).
 */
export function createGuestClassLoader(
  fetch: (hotelId: number | null, done: (options: CustomerGuestClassOption[] | null) => void) => unknown,
  apply: (options: CustomerGuestClassOption[], failed: boolean) => void,
): GuestClassLoader {
  let turn = 0;
  let loaded: number | null | undefined;   // undefined = chưa nạp / nạp lỗi
  return {
    load(hotelId) {
      if (loaded === hotelId) return;
      loaded = hotelId;
      const mine = ++turn;
      apply([], false);
      fetch(hotelId, (options) => {
        if (mine !== turn) return;   // phản hồi muộn
        if (options === null) loaded = undefined;
        apply(options ?? [], options === null);
      });
    },
    reset() {
      turn++;
      loaded = undefined;
      apply([], false);
    },
  };
}

/**
 * Phản ứng của danh sách khách khi ngữ cảnh đổi. `account` ⇒ BỎ hạng đang lọc (`params.guestClassId` — có thể là hạng của khách sạn cũ; sửa tại chỗ). Đổi ngữ cảnh cần nạp lại ⇒ `reset` bộ nạp.
 * Trả true khi bên gọi phải nạp lại hạng khách.
 */
export function applyGuestClassContext(change: { kind: string; manual?: boolean }, params: Record<string, unknown>, loader: Pick<GuestClassLoader, 'reset'>): boolean {
  if (!reloadsGuestClasses(change)) return false;
  if (change.kind === 'account') delete params['guestClassId'];
  loader.reset();
  return true;
}

/** Đối tác vừa tạo từ `data` của CreatePartner (cho câu «Đã tạo đối tác [Name]»); thiếu ⇒ null. */
export function createdPartnerOf(payload: unknown): CustomerCreatedPartner | null {
  const partner = payload as CustomerCreatedPartner | null | undefined;
  return partner && typeof partner.name === 'string' && partner.name !== '' && positiveIntOrNull(partner.id) !== null ? { id: partner.id, name: partner.name } : null;
}
