// einvoice-tax-rate-map.util.ts — HÀM THUẦN của màn «Ánh xạ mức thuế» và hộp ánh xạ (F-09-05; không Angular / DOM; test node `scripts/tests/einvoice-tax-rate-map-util.test.mjs`).

import type {
  CreateEInvoiceTaxRateMapPayload, EInvoiceTaxRateMapDTO, EditEInvoiceTaxRateMapPayload,
} from './einvoice-tax-rate-map.model';
import { editStamp } from '../../shared/catalog-edit-stamp.util';

/** Số của ô: trống / chữ lạ ⇒ null (KHÔNG thành 0). */
export function numberOrNull(v: unknown): number | null {
  if (v === null || v === undefined || (typeof v === 'string' && v.trim() === '')) return null;
  const n = Number(v);
  return Number.isFinite(n) ? n : null;
}

/** Loại gán được cho từng mức — cùng bảng cặp với máy chủ (`EInvoiceTaxRateRules.Pairs`, R-09-05-6). */
const ALLOWED_TYPES: Readonly<Record<number, readonly number[]>> = { 0: [0, 4, 5], 5: [1], 8: [2], 10: [3] };

/** Các loại gán được cho mức đang nhập; ô trống hoặc mức không ánh xạ được ⇒ rỗng. */
export function allowedTaxRateTypes(rate: unknown): number[] {
  const n = numberOrNull(rate);
  return n === null ? [] : [...(ALLOWED_TYPES[n] ?? [])];
}

/** Mức đã nhập mà không có loại nào gán được. Ô trống KHÔNG tính ở đây (do `required`). */
export function isTaxRateUnmappable(v: unknown): boolean {
  if (v === null || v === undefined || v === '') return false;
  return allowedTaxRateTypes(v).length === 0;
}

/** Loại chọn sau khi đổi mức: chỉ một loại ⇒ chọn luôn; nhiều loại ⇒ giữ loại đang chọn nếu còn hợp; không thì để trống. */
export function pickTaxRateType(allowed: readonly number[], current: unknown): number | null {
  if (allowed.length === 1) return allowed[0];
  const value = numberOrNull(current);
  return value !== null && allowed.includes(value) ? value : null;
}

/** «8%», «3,5%» — dấu phẩy thập phân, bỏ số 0 thừa (R-09-05-23); không phải số ⇒ ''. */
export function formatRate(v: unknown): string {
  const n = numberOrNull(v);
  return n === null ? '' : `${String(Number(n.toFixed(3))).replace('.', ',')}%`;
}

/** Cảnh báo «mức 0% chỉ gán được MỘT loại» (R-09-05-11): chỉ khi ô đúng bằng 0, ô trống không tính. */
export function isZeroRate(v: unknown): boolean {
  return numberOrNull(v) === 0;
}

/** Thân lệnh thêm. */
export function buildCreatePayload(raw: { taxRate?: unknown; taxRateType?: unknown }, requestId: string): CreateEInvoiceTaxRateMapPayload {
  return { taxRate: numberOrNull(raw.taxRate), taxRateType: numberOrNull(raw.taxRateType), requestId };
}

/** Thân lệnh sửa: mức thuế chép NGUYÊN từ dòng đang mở (chỉ đổi loại — R-09-05-13) + mốc khoá lạc quan của dòng đó (`editStamp` — A-145; đọc ở LÚC GỬI từ `data.dto` hiện tại của hộp). */
export function buildEditPayload(row: EInvoiceTaxRateMapDTO, raw: { taxRateType?: unknown }, requestId: string): EditEInvoiceTaxRateMapPayload {
  return { id: row.id, taxRate: row.taxRate, taxRateType: numberOrNull(raw.taxRateType), expectedUpdatedDate: editStamp(row), requestId };
}

/** Dấu nội dung của lệnh thêm / sửa (không có bí mật). */
export function saveFingerprint(payload: CreateEInvoiceTaxRateMapPayload | EditEInvoiceTaxRateMapPayload): string {
  return 'id' in payload ? `e|${payload.id}|${payload.taxRateType}` : `c|${payload.taxRate}|${payload.taxRateType}`;
}

/** Dấu nội dung của lệnh xoá. */
export const deleteFingerprint = (id: number): string => `d|${id}`;

/** Dấu nội dung của lệnh «Thêm ba mức phổ biến» (lệnh không có nội dung). */
export const SEED_FINGERPRINT = 's';

/** Khung «chưa ánh xạ» mở hay thu: không còn mức nào ⇒ thu; còn thì mở trừ khi người dùng đã thu. */
export function isUnmappedOpen(count: number, collapsedByUser: boolean): boolean {
  return count > 0 && !collapsedByUser;
}
