// partner.util.ts — HÀM THUẦN của màn Đối tác (không Angular / DOM — chạy được bằng `node --test scripts/tests/partner.util.test.mjs`).
//   • CHẾ ĐỘ CHỈ ĐỌC khi ô lọc Khách sạn chọn khách sạn KHÁC khách sạn của vai trò (R-03-02-2): `hotelIdFromFilter` · `isReadOnlyView` · `currentHotelIdOf` · `hotelNameOf`.
//   • DẢI CẢNH BÁO thiếu đối tác mặc định (R-03-02-27): `defaultStatusOf` · `isDefaultWarningVisible`; nhãn «Mặc định» cạnh Tên: `withDefaultTag`.
//   • CẢNH BÁO MỀM dưới ô (R-03-02-13) và EMAIL CŨ SAI DẠNG (R-03-02-12): `willBeDefaultPartner` · `softWarningKeys` · `emailRuleBroken` · `showsOldEmailWarning`.
//   • PAYLOAD GHI ĐỦ TRƯỜNG: `buildWritePayload` — lệnh Sửa có cờ bool `status` bắt buộc phía BE.
//   • CẢNH BÁO TRÙNG MỀM hai bước (R-03-02-8…10): `saveWithDuplicateGate` · `isDuplicateWarning` · `duplicateRowsOf` · `duplicateChoiceOf` · `buildDuplicateQuery`.
//   • Hộp đếm-trước của «Xoá hàng loạt» (recipe fe-patterns §B24): `bulkLineParams`.
// Dữ liệu LẠ từ máy chủ được xử lý NGHIÊM: không bao giờ biến «không đọc được» thành «được phép ghi» / «đã xác nhận».

import { PARTNER_DEFAULT_CODE } from './partner.model';
import type { PartnerDuplicate, PartnerGroupOption, PartnerHotelOption } from './partner.model';

/**
 * Payload ghi (Thêm / Sửa) — ĐỦ trường của CreatePartnerCommand / EditPartnerCommand: `id` chỉ có khi Sửa; `hotelId` = khách sạn màn đang xem (đối chiếu ở máy chủ), null = không gửi.
 * `expectedUpdatedDate` CHỈ khi Sửa — mốc khoá lạc quan (A-140 C2, A-141) do hộp gắn LÚC GỬI bằng `withEditStamp` (`features/shared/catalog-edit-stamp.util.ts`), `buildWritePayload` KHÔNG đặt.
 */
export interface PartnerWritePayload {
  id?: number;
  hotelId: number | null;
  partnerGroupId: number | null;
  code: string;
  name: string;
  taxCode: string | null;
  phone: string | null;
  email: string | null;
  address: string | null;
  status: boolean;
  confirmWarnings: boolean;
  expectedUpdatedDate?: string | null;
}

/** Thân của POST /FindDuplicates (BE FindPartnerDuplicatesCommand). */
export interface PartnerDuplicateQuery {
  id?: number;
  name: string | null;
  taxCode: string | null;
  phone: string | null;
}

/** Trạng thái đối tác mặc định đã tải: `requestedHotelId` = khách sạn đã HỎI (null = khách sạn của vai trò); `hasDefault` theo máy chủ. */
export interface DefaultStatusState {
  requestedHotelId: number | null;
  hasDefault: boolean;
}

/** Lựa chọn ở hộp cảnh báo trùng M4: ghi tiếp · dùng đối tác đã có (chỉ khi Thêm) · quay lại form. */
export type DuplicateChoice = 'confirm' | 'use-existing' | 'back';

/** Kết cục của một lượt Lưu qua cổng cảnh báo trùng. */
export type DuplicateSaveOutcome<R> = { kind: 'response'; response: R } | { kind: 'use-existing' } | { kind: 'back' };

/** Hàm làm gì: đổi giá trị lạ sang số nguyên DƯƠNG, ngược lại null. Tham số: `value` số / chuỗi số. Trả về: số nguyên > 0 hoặc null. */
export function positiveIntOrNull(value: unknown): number | null {
  const n = typeof value === 'string' && value.trim() !== '' ? Number(value) : value;
  return typeof n === 'number' && Number.isInteger(n) && n > 0 ? n : null;
}

/** Hàm làm gì: cắt khoảng trắng hai đầu; trống / không phải chuỗi ⇒ null (khớp `PartnerRules.Clean`). */
export function textOrNull(value: unknown): string | null {
  const text = typeof value === 'string' ? value.trim() : '';
  return text === '' ? null : text;
}

/**
 * Id khách sạn mà bộ lọc của lưới đang lọc ĐÚNG MỘT: số / chuỗi số nguyên dương ⇒ Id đó; mảng đúng một phần tử ⇒ phần tử đó; rỗng / nhiều hơn một / giá trị lạ ⇒ null (= khách sạn của vai trò).
 * Tham số: `value` giá trị tham số `hotelId` trong `params` của lưới. Trả về: Id hoặc null.
 */
export function hotelIdFromFilter(value: unknown): number | null {
  if (Array.isArray(value)) return value.length === 1 ? positiveIntOrNull(value[0]) : null;
  return positiveIntOrNull(value);
}

/**
 * Màn có phải CHỈ ĐỌC không (R-03-02-2): đang xem một khách sạn KHÁC khách sạn của vai trò. Không chọn (null) ⇒ ghi được; chọn đúng khách sạn của vai trò ⇒ ghi được; khác ⇒ KHOÁ.
 * FAIL-CLOSED: đã chọn khách sạn nhưng chưa biết khách sạn của vai trò ⇒ KHOÁ. Trả về: true = chỉ đọc.
 */
export function isReadOnlyView(viewedHotelId: number | null, currentHotelId: number | null): boolean {
  if (viewedHotelId === null) return false;
  if (currentHotelId === null) return true;
  return viewedHotelId !== currentHotelId;
}

/**
 * Khách sạn của các DÒNG ĐANG HIỆN trên lưới = khách sạn đã hỏi ở lượt tải THÀNH CÔNG gần nhất (null = khách sạn của vai trò); `undefined` = chưa có lượt nào (chưa biết).
 * Ô lọc «Khách sạn» không tự tìm khi đổi nên giá trị ô lọc có thể KHÁC khách sạn của dòng đang hiện.
 */
export type LoadedHotel = number | null | undefined;

/** Các dòng đang hiện có thuộc khách sạn KHÁC khách sạn của vai trò không (dải «Đang xem khách sạn <tên> (chỉ đọc)»). Chưa tải lượt nào ⇒ false (chưa có dòng để gắn nhãn). */
export function isOtherHotelOnScreen(loaded: LoadedHotel, currentHotelId: number | null): boolean {
  return loaded !== undefined && isReadOnlyView(loaded, currentHotelId);
}

/** Lý do màn đang khoá ghi / xuất — mỗi lý do có một câu nhắc riêng (`readOnlyHintKey`). */
export type ReadOnlyReason = 'checkingRole' | 'notLoaded' | 'pendingSearch' | 'otherHotel' | 'unknownRoleHotel';

/**
 * Lý do khoá mọi đường ghi / xuất (R-03-02-2, R-03-02-33), null = ghi được. FAIL-CLOSED: chỉ mở khi không đang hỏi lại khách sạn của vai trò, ĐÃ tải xong một lượt, ô lọc không lệch lượt tải đó
 * (không chọn = khách sạn của vai trò) và khách sạn đó là của vai trò. Tham số: `checkingRole` đang hỏi lại; `loaded` khách sạn của dòng đang hiện; `filterHotelId` ô lọc; `currentHotelId` khách sạn của vai trò.
 */
export function readOnlyReasonOf(checkingRole: boolean, loaded: LoadedHotel, filterHotelId: number | null, currentHotelId: number | null): ReadOnlyReason | null {
  if (checkingRole) return 'checkingRole';
  if (loaded === undefined) return 'notLoaded';
  if ((loaded ?? currentHotelId) !== (filterHotelId ?? currentHotelId)) return 'pendingSearch';
  if (!isReadOnlyView(loaded, currentHotelId)) return null;
  return currentHotelId === null ? 'unknownRoleHotel' : 'otherHotel';
}

/** Khoá i18n câu nhắc (tooltip nút bị khoá) theo lý do; null (ghi được) ⇒ ''. Chỉ `otherHotel` nói «đang xem khách sạn khác». */
export function readOnlyHintKey(reason: ReadOnlyReason | null): string {
  const keys: Record<ReadOnlyReason, string> = {
    checkingRole: 'partner.readOnlyHint.checkingRole',
    notLoaded: 'partner.readOnlyHint.notLoaded',
    pendingSearch: 'partner.readOnlyHint.pendingSearch',
    otherHotel: 'partner.readOnlyHint.otherHotel',
    unknownRoleHotel: 'partner.readOnlyHint.unknownRoleHotel',
  };
  return reason === null ? '' : keys[reason];
}

/** Sau khi hỏi lại khách sạn của vai trò: có phải tải lại lưới không — khách sạn ĐỔI, hoặc trước đó chưa biết (không chắc dòng đang hiện thuộc khách sạn nào). */
export function needsGridReload(previousHotelId: number | null, nextHotelId: number | null): boolean {
  return previousHotelId === null || previousHotelId !== nextHotelId;
}

/** Id khách sạn CỦA VAI TRÒ từ `data` của SearchHotels: phần tử `isCurrent === true` có `id` nguyên dương; không có / dữ liệu lạ ⇒ null. */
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

/** Tên khách sạn có Id `id` trong `data` của SearchHotels (nhãn dải chỉ đọc): `name` thiếu ⇒ `displayName`; không thấy ⇒ ''. */
export function hotelNameOf(payload: unknown, id: number | null): string {
  if (id === null || !Array.isArray(payload)) return '';
  for (const item of payload as Partial<PartnerHotelOption>[]) {
    if (item !== null && typeof item === 'object' && item.id === id) {
      return typeof item.name === 'string' && item.name !== '' ? item.name : (typeof item.displayName === 'string' ? item.displayName : '');
    }
  }
  return '';
}

/**
 * Đọc `data` của GetDefaultStatus thành trạng thái gắn với khách sạn ĐÃ HỎI. `hasDefault` không phải boolean ⇒ null (không biết ⇒ không cảnh báo — dải chỉ là lời nhắc).
 * Tham số: `payload` phần `data`; `requestedHotelId` khách sạn đã hỏi. Trả về: trạng thái hoặc null.
 */
export function defaultStatusOf(payload: unknown, requestedHotelId: number | null): DefaultStatusState | null {
  if (payload === null || typeof payload !== 'object') return null;
  const hasDefault = (payload as { hasDefault?: unknown }).hasDefault;
  return typeof hasDefault === 'boolean' ? { requestedHotelId, hasDefault } : null;
}

/** Dải cảnh báo R-03-02-27 hiện khi máy chủ trả «chưa có» CHO ĐÚNG khách sạn đang xem (đổi ô lọc ⇒ ẩn ngay tới khi có câu trả lời mới). Hiện cả ở chế độ chỉ đọc. */
export function isDefaultWarningVisible(status: DefaultStatusState | null, viewedHotelId: number | null): boolean {
  return status !== null && status.requestedHotelId === viewedHotelId && status.hasDefault === false;
}

/** Gắn chữ nhãn «Mặc định» (trường FE `defaultTag`) cho dòng `isDefault`, xoá ở dòng khác. Sửa TẠI CHỖ các dòng lưới. Tham số: `rows` dòng lưới; `label` chữ đã dịch. */
export function withDefaultTag(rows: unknown, label: string): void {
  if (!Array.isArray(rows)) return;
  for (const row of rows as Array<{ isDefault?: unknown; defaultTag?: string } | null>) {
    if (row !== null && typeof row === 'object') row.defaultTag = row.isDefault === true ? label : '';
  }
}

/** Mã có phải mã đối tác mặc định không (mọi kiểu hoa thường / khoảng trắng hai đầu — khớp `PartnerRules.IsDefaultCode`). */
export function isDefaultCode(code: unknown): boolean {
  return typeof code === 'string' && code.trim().toUpperCase() === PARTNER_DEFAULT_CODE;
}

/**
 * Đối tác trong hộp có phải (sẽ là) đối tác mặc định không — để bỏ cảnh báo thiếu MST / Địa chỉ (R-03-02-13). Sửa ⇒ theo cờ `isDefault` của bản ghi (đổi Mã không đổi cờ);
 * Thêm ⇒ khách sạn CHẮC CHẮN chưa có đối tác mặc định (`hotelHasDefault === false`) VÀ Mã là KHACH_LE (R-03-02-22).
 */
export function willBeDefaultPartner(input: { isEdit: boolean; recordIsDefault: unknown; code: unknown; hotelHasDefault: boolean | null }): boolean {
  if (input.isEdit) return input.recordIsDefault === true;
  return input.hotelHasDefault === false && isDefaultCode(input.code);
}

/** Mã số thuế gồm đúng 10 hoặc đúng 13 chữ số khi bỏ khoảng trắng và dấu gạch nối (R-03-02-13; khớp `HotelRules.IsPlausibleTaxCode`). */
export function isPlausibleTaxCode(value: string): boolean {
  return /^(?:\d{10}|\d{13})$/.test(value.replace(/[\s-]/g, ''));
}

/**
 * KHOÁ i18n của cảnh báo mềm dưới ô Mã số thuế và Địa chỉ ('' = không cảnh báo) — KHÔNG chặn Lưu (R-03-02-13). Đối tác mặc định ⇒ không cảnh báo.
 * Tham số: giá trị đang nhập + `isDefault`. Trả về: `{ taxCode, address }`.
 */
export function softWarningKeys(input: { taxCode: unknown; address: unknown; isDefault: boolean }): { taxCode: string; address: string } {
  if (input.isDefault) return { taxCode: '', address: '' };
  const taxCode = textOrNull(input.taxCode);
  return {
    taxCode: taxCode === null ? 'partner.warn.manualInvoice' : (isPlausibleTaxCode(taxCode) ? '' : 'partner.warn.taxCodeShape'),
    address: textOrNull(input.address) === null ? 'partner.warn.manualInvoice' : '',
  };
}

/**
 * Email đang nhập có VI PHẠM luật dạng không (R-03-02-12): trống ⇒ không; giữ nguyên email đang lưu (so sau khi cắt khoảng trắng) ⇒ không (dữ liệu cũ lưu được);
 * ngược lại theo `isValid` (luật email của lõi). Tham số: `value` đang nhập; `original` email đang lưu; `isValid` hàm kiểm. Trả về: true = chặn Lưu.
 */
export function emailRuleBroken(value: unknown, original: unknown, isValid: (email: string) => boolean): boolean {
  const text = textOrNull(value);
  if (text === null || text === textOrNull(original)) return false;
  return !isValid(text);
}

/** Hiện «Email cũ sai dạng, hãy sửa hoặc xoá» khi máy chủ báo email đang lưu sai dạng VÀ người dùng chưa đổi nó (R-03-02-12). */
export function showsOldEmailWarning(emailInvalid: unknown, original: unknown, value: unknown): boolean {
  return emailInvalid === true && textOrNull(value) !== null && textOrNull(value) === textOrNull(original);
}

/**
 * Mảng nhóm nguồn khách hợp lệ từ `data` của SearchGroups (bỏ phần tử lạ); `data` không phải mảng ⇒ null (= không tải được — KHÔNG kết luận «khách sạn chưa có nhóm»).
 */
export function groupOptionsOf(payload: unknown): PartnerGroupOption[] | null {
  if (!Array.isArray(payload)) return null;
  return (payload as PartnerGroupOption[]).filter((x) => x !== null && typeof x === 'object' && positiveIntOrNull(x.id) !== null);
}

/**
 * Dựng payload ghi ĐỦ trường từ giá trị form: Mã / Tên đã cắt khoảng trắng, ô tuỳ chọn trống ⇒ null, `status` LUÔN boolean (chỉ `true` thật mới bật), `id` CHỈ khi Sửa,
 * `confirmWarnings` mặc định false. Không đổi đầu vào. Tham số: `value` = `form.getRawValue()` (gồm cả ô đang khoá); `viewedHotelId`; `isEdit`.
 */
export function buildWritePayload(value: Record<string, unknown>, viewedHotelId: number | null, isEdit: boolean): PartnerWritePayload {
  const payload: PartnerWritePayload = {
    hotelId: viewedHotelId,
    partnerGroupId: positiveIntOrNull(value['partnerGroupId']),
    code: textOrNull(value['code']) ?? '',
    name: textOrNull(value['name']) ?? '',
    taxCode: textOrNull(value['taxCode']),
    phone: textOrNull(value['phone']),
    email: textOrNull(value['email']),
    address: textOrNull(value['address']),
    status: value['status'] === true,
    confirmWarnings: false,
  };
  const id = positiveIntOrNull(value['id']);
  if (isEdit && id !== null) payload.id = id;
  return payload;
}

/** Thân FindDuplicates lấy từ payload ghi: Tên · MST · Điện thoại, kèm `id` khi Sửa (R-03-02-8/10). */
export function buildDuplicateQuery(payload: PartnerWritePayload): PartnerDuplicateQuery {
  const query: PartnerDuplicateQuery = { name: textOrNull(payload.name), taxCode: payload.taxCode, phone: payload.phone };
  if (payload.id !== undefined) query.id = payload.id;
  return query;
}

/** Phản hồi ghi có phải CẢNH BÁO TRÙNG MỀM không: thất bại VÀ khoá `field` = `ConfirmWarnings` (không phân biệt hoa thường). */
export function isDuplicateWarning(mutation: { ok?: boolean; field?: string | null } | null | undefined): boolean {
  return !!mutation && mutation.ok === false && typeof mutation.field === 'string' && mutation.field.toLowerCase() === 'confirmwarnings';
}

/** Mảng đối tác trùng hợp lệ từ `data` của FindDuplicates; dữ liệu lạ ⇒ [] (hộp không mở, không tự xác nhận). */
export function duplicateRowsOf(payload: unknown): PartnerDuplicate[] {
  if (!Array.isArray(payload)) return [];
  return (payload as PartnerDuplicate[]).filter((x) => x !== null && typeof x === 'object' && positiveIntOrNull(x.id) !== null);
}

/** Đổi kết quả đóng hộp M4 thành lựa chọn: chỉ `'confirm'` mới ghi; `'use-existing'` chỉ có nghĩa khi Thêm; mọi thứ khác ⇒ quay lại (fail-closed). */
export function duplicateChoiceOf(result: unknown, isEdit: boolean): DuplicateChoice {
  if (result === 'confirm') return 'confirm';
  if (result === 'use-existing' && !isEdit) return 'use-existing';
  return 'back';
}

/**
 * Luồng Lưu hai bước (F-03-02 luồng Thêm bước 3–4, Sửa bước 3): GỬI chưa xác nhận (máy chủ kiểm lỗi cứng trước) → nếu máy chủ cảnh báo trùng mềm thì lấy danh sách → hỏi người dùng →
 * chỉ khi chọn ghi mới GỬI LẠI với xác nhận. Không lấy được danh sách (rỗng) ⇒ trả nguyên phản hồi cảnh báo cho chân hộp báo câu của máy chủ, KHÔNG tự xác nhận.
 * Tham số: `deps.send(confirm)` ghi; `deps.isWarning` nhận ra cảnh báo; `deps.findDuplicates` danh sách; `deps.ask` hộp M4. Trả về: phản hồi cuối, hoặc lựa chọn không ghi.
 */
export async function saveWithDuplicateGate<R>(deps: {
  send: (confirmWarnings: boolean) => Promise<R>;
  isWarning: (response: R) => boolean;
  findDuplicates: () => Promise<PartnerDuplicate[]>;
  ask: (rows: PartnerDuplicate[]) => Promise<DuplicateChoice>;
}): Promise<DuplicateSaveOutcome<R>> {
  const first = await deps.send(false);
  if (!deps.isWarning(first)) return { kind: 'response', response: first };
  const rows = await deps.findDuplicates();
  if (rows.length === 0) return { kind: 'response', response: first };
  const choice = await deps.ask(rows);
  if (choice === 'confirm') return { kind: 'response', response: await deps.send(true) };
  return { kind: choice };
}

/** Tham số nội suy của MỘT dòng hộp đếm-trước «Xoá hàng loạt» (khoá `partner.confirm.deleteBulk.line`): `{ code, name, n }`. Dòng lạ ⇒ chuỗi rỗng / 0 (không ném). */
export function bulkLineParams(row: unknown): Record<string, unknown> {
  const r = (row !== null && typeof row === 'object' ? row : {}) as { code?: unknown; name?: unknown; count?: unknown };
  return { code: typeof r.code === 'string' ? r.code : '', name: typeof r.name === 'string' ? r.name : '', n: typeof r.count === 'number' && Number.isFinite(r.count) ? r.count : 0 };
}
