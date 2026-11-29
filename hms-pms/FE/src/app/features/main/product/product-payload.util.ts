// product-payload.util.ts — hàm THUẦN của màn Sản phẩm (không Angular / DOM ⇒ nạp được vào `node --test`: scripts/tests/product-payload.util.test.mjs).
//   • Dựng thân Create / Edit / EditPricing ĐỦ trường (bài học #13: lệnh Sửa có cờ nullable — FE luôn gửi đủ).
//   • Gộp ô «Dịch vụ liên kết» (SearchServices + `services` của DTO — R-02-11-12 / 21, GAP G1).
//   • Ngưỡng tồn, thay đổi giá (R-02-11-8 / 17 / 18).

import {
  CreateProductPayload, EditProductPayload, EditProductPricingPayload, PRODUCT_INVENTORY_MAX, PRODUCT_INVENTORY_MAX_DECIMALS, PRODUCT_INVENTORY_MIN, PRODUCT_PRICE_MAX, PRODUCT_PRICE_MIN,
  ProductDTO, ProductFormValue, ProductServiceOptionDTO,
} from './product.model';

/** Đổi giá trị ô số về số; trống / không phải số hữu hạn ⇒ `null` (KHÔNG coi trống là 0). */
export function numOrNull(v: unknown): number | null {
  if (v === null || v === undefined || v === '' || typeof v === 'boolean') return null;
  const n = typeof v === 'number' ? v : Number(v);
  return Number.isFinite(n) ? n : null;
}

/** CHỈ `true` / `false` mới là giá trị; còn lại (trống, chuỗi, số) ⇒ `null` — KHÔNG mặc định `false` (R-02-11-9). */
export function boolOrNull(v: unknown): boolean | null {
  return v === true || v === false ? v : null;
}

/** Chuỗi đã cắt khoảng trắng đầu / cuối (R-02-11-2); trống ⇒ ''. */
export function trimmed(v: unknown): string {
  return typeof v === 'string' ? v.trim() : '';
}

/** Danh sách Id dịch vụ hợp lệ của ô nhiều lựa chọn: chỉ số nguyên dương, bỏ trùng, giữ thứ tự; giá trị lạ (chuỗi rỗng của mục «Chọn») bị loại. */
export function serviceIdsOf(v: unknown): number[] {
  if (!Array.isArray(v)) return [];
  const ids = v.map((x) => numOrNull(x)).filter((n): n is number => n !== null && Number.isInteger(n) && n > 0);
  return [...new Set(ids)];
}

/** Thân POST /Create từ giá trị thô của form. Mọi trường đều có mặt (thiếu giá trị ⇒ `null`, máy chủ báo bắt buộc). */
export function buildCreatePayload(raw: ProductFormValue): CreateProductPayload {
  return {
    code: trimmed(raw.code),
    name: trimmed(raw.name),
    unitId: numOrNull(raw.unitId),
    price: numOrNull(raw.price),
    importPrice: numOrNull(raw.importPrice),
    minimumInventory: numOrNull(raw.minimumInventory),
    maximumInventory: numOrNull(raw.maximumInventory),
    useWarehouse: boolOrNull(raw.useWarehouse),
    serviceIds: serviceIdsOf(raw.serviceIds),
    status: boolOrNull(raw.status),
  };
}

/** Thân PUT /Edit: KHÔNG giá, giá nhập, cờ kho (đổi bằng EditPricing — R-02-11-16); `status` gửi đúng giá trị đang chọn. */
export function buildEditPayload(raw: ProductFormValue, id: number): EditProductPayload {
  return {
    id,
    code: trimmed(raw.code),
    name: trimmed(raw.name),
    unitId: numOrNull(raw.unitId),
    minimumInventory: numOrNull(raw.minimumInventory),
    maximumInventory: numOrNull(raw.maximumInventory),
    serviceIds: serviceIdsOf(raw.serviceIds),
    status: boolOrNull(raw.status),
  };
}

/** Thân PUT /EditPricing (ba trường BẮT BUỘC). */
export function buildPricingPayload(raw: ProductFormValue, id: number): EditProductPricingPayload {
  return { id, price: numOrNull(raw.price), importPrice: numOrNull(raw.importPrice), useWarehouse: boolOrNull(raw.useWarehouse) };
}

/** Một thay đổi của hộp Đổi giá (cũ → mới). */
export interface PricingChange {
  field: 'price' | 'importPrice' | 'useWarehouse';
  from: number | boolean | null;
  to: number | boolean | null;
}

/** Các trường THỰC SỰ đổi so với bản ghi đang lưu, theo thứ tự Giá bán · Giá nhập · Theo dõi tồn kho (R-02-11-17). Rỗng ⇒ chưa đổi gì (nút Lưu khoá). */
export function pricingChanges(dto: Pick<ProductDTO, 'price' | 'importPrice' | 'useWarehouse'>, payload: EditProductPricingPayload): PricingChange[] {
  const changes: PricingChange[] = [];
  for (const field of ['price', 'importPrice'] as const) {
    const from = numOrNull(dto[field]);
    if (from !== payload[field]) changes.push({ field, from, to: payload[field] });
  }
  const useFrom = boolOrNull(dto.useWarehouse);
  if (useFrom !== payload.useWarehouse) changes.push({ field: 'useWarehouse', from: useFrom, to: payload.useWarehouse });
  return changes;
}

/** Số kiểu Việt Nam: nghìn bằng «.», thập phân bằng «,», tối đa `maxDecimals` chữ số (bỏ số 0 thừa). Trống / không phải số ⇒ ''. */
export function formatVnNumber(value: unknown, maxDecimals: number = 0): string {
  const n = numOrNull(value);
  if (n === null) return '';
  const [int, frac = ''] = Math.abs(n).toFixed(maxDecimals).split('.');
  const grouped = int.replace(/\B(?=(\d{3})+(?!\d))/g, '.');
  const decimals = frac.replace(/0+$/, '');
  return `${n < 0 ? '-' : ''}${grouped}${decimals ? `,${decimals}` : ''}`;
}

/** Chữ của ô lưới «Tồn tối thiểu / tối đa» (≤ 2 chữ số thập phân); không khai ⇒ ''. */
export function formatInventory(value: unknown): string {
  return formatVnNumber(value, PRODUCT_INVENTORY_MAX_DECIMALS);
}

/** Chữ một giá trị ở dòng «cũ → mới» của hộp xác nhận đổi giá: tiền kèm «đ», cờ kho thành `yes` / `no`, trống ⇒ «—». */
export function formatPricingValue(field: PricingChange['field'], value: number | boolean | null | undefined, yes: string, no: string): string {
  if (field === 'useWarehouse') return value === true ? yes : value === false ? no : '—';
  const text = formatVnNumber(value);
  return text ? `${text} đ` : '—';
}

/** Ô trống thật (chưa nhập) — luật bắt buộc do `Validators.required` lo, các validator dưới bỏ qua. */
function isEmpty(value: unknown): boolean {
  return value === null || value === undefined || value === '';
}

/** Lỗi mang câu (`{ messageKey }`) — `ct-money` tự hiện dưới ô (`@core/utils/field-validators.util`). */
export type FieldErrors = Record<string, unknown> | null;

/**
 * Giá bán / Giá nhập hợp lệ: số nguyên đồng trong [0, trần]; số lẻ, âm, quá trần ⇒ lỗi (R-02-11-7 — từ chối ở giao diện, không làm tròn ngầm).
 * Ô trống ⇒ hợp lệ. Dùng làm validator của ô (`ct-money` để 2 chữ số lẻ để số lẻ hiện ra và bị từ chối).
 */
export function priceValidator(control: { value: unknown }): FieldErrors {
  if (isEmpty(control.value)) return null;
  const n = numOrNull(control.value);
  const ok = n !== null && Number.isInteger(n) && n >= PRODUCT_PRICE_MIN && n <= PRODUCT_PRICE_MAX;
  return ok ? null : { priceRange: { messageKey: 'product.priceRange' } };
}

/** Ngưỡng tồn có tối đa 2 chữ số thập phân (R-02-11-8). */
function hasAtMostTwoDecimals(n: number): boolean {
  return Math.abs(Math.round(n * 100) - n * 100) < 1e-6;
}

/**
 * Validator một ô ngưỡng tồn (R-02-11-8): âm hoặc quá 2 chữ số thập phân ⇒ `product.<field>Range`; quá trần `decimal(10,2)` ⇒ `product.<field>Max`. Ô trống ⇒ hợp lệ (không bắt buộc).
 * Tham số: `field` tên ô (quyết định câu lỗi).
 */
export function inventoryValidator(field: 'minimumInventory' | 'maximumInventory'): (control: { value: unknown }) => FieldErrors {
  return (control) => {
    if (isEmpty(control.value)) return null;
    const n = numOrNull(control.value);
    if (n === null || n < PRODUCT_INVENTORY_MIN || !hasAtMostTwoDecimals(n)) return { inventoryRange: { messageKey: `product.${field}Range` } };
    return n > PRODUCT_INVENTORY_MAX ? { inventoryMax: { messageKey: `product.${field}Max` } } : null;
  };
}

/** Tồn tối đa không nhỏ hơn tồn tối thiểu — chỉ kiểm khi có CẢ HAI (R-02-11-8). */
export function inventoryRangeOk(min: unknown, max: unknown): boolean {
  const lo = numOrNull(min);
  const hi = numOrNull(max);
  return lo === null || hi === null || hi >= lo;
}

/** Validator của ô Tồn tối đa đọc ô Tồn tối thiểu cùng form (R-02-11-8): tối đa nhỏ hơn tối thiểu ⇒ lỗi `maxLessThanMin`. */
export function maxNotBelowMinValidator(control: { value: unknown; parent?: { get(name: string): { value: unknown } | null } | null }): FieldErrors {
  const min = control.parent?.get('minimumInventory')?.value;
  return inventoryRangeOk(min, control.value) ? null : { maxLessThanMin: { messageKey: 'product.maxLessThanMin' } };
}

/** Hộp Sửa đang chuyển Trạng thái bật → tắt (cần đếm tham chiếu và cảnh báo — R-02-11-20). */
export function isDeactivating(previous: boolean | null | undefined, next: boolean | null | undefined): boolean {
  return previous === true && next === false;
}

/**
 * Gộp lựa chọn của ô «Dịch vụ liên kết»: kết quả tìm (SearchServices) + dịch vụ đang liên kết / đang chọn không nằm trong kết quả đó (đã ngừng / ngoài trang kết quả)
 * để người dùng thấy và bỏ chọn (R-02-11-12 / 21). Mục ngoài kết quả đã Ngừng sử dụng được gắn hậu tố `inactiveSuffix` vào tên hiện. Bỏ trùng theo Id, sắp theo Mã. Không đổi đầu vào.
 */
export function mergeServiceOptions(
  lookup: readonly ProductServiceOptionDTO[] | null | undefined,
  linked: readonly ProductServiceOptionDTO[] | null | undefined,
  inactiveSuffix: string,
): ProductServiceOptionDTO[] {
  const byId = new Map<number, ProductServiceOptionDTO>();
  for (const x of lookup ?? []) byId.set(x.id, x);
  for (const x of linked ?? []) {
    if (byId.has(x.id)) continue;
    byId.set(x.id, x.status === false ? { ...x, displayName: `${x.displayName} ${inactiveSuffix}` } : x);
  }
  return [...byId.values()].sort((a, b) => a.code.localeCompare(b.code));
}

/** Phản hồi EditPricing yêu cầu nhắc nhập tồn đầu kỳ? (chỉ `needsOpeningStock === true` — R-02-11-18). */
export function needsOpeningStockNotice(payload: unknown): boolean {
  return typeof payload === 'object' && payload !== null && (payload as { needsOpeningStock?: unknown }).needsOpeningStock === true;
}

/** Máy chủ từ chối vì khoá đơn vị tính (UNIT_LOCKED — phong bì lỗi gắn `field` = `UnitId`)? Dùng để khoá lại ô sau khi đua (recipe §B25 mục 5). */
export function isUnitRejection(mutation: { ok?: boolean; field?: string | null } | null | undefined): boolean {
  return !!mutation && mutation.ok === false && (mutation.field ?? '').toLowerCase() === 'unitid';
}
