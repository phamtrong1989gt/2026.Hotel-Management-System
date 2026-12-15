// stock-receipt.util.ts — HÀM THUẦN của module Phiếu nhập kho (không Angular / DOM ⇒ chạy được trong node test). Luật theo F-12-03; máy chủ kiểm lại mọi điều ở đây.
// Dùng lại của module Chuyển kho: ngày chỉ-NGÀY, số trong câu báo kiểu Việt Nam, khoảng ngày sai, khoá quyền fail-closed. Mã RequestId theo ý định = `RequestIntent` dùng chung (features/shared).

import { dateOnlyToDate, dateRangeInvalid, failClosedRoleKeys, formatDmy, formatDmyHm, idOrNull, numberOrNull, sentenceNumber, toDateOnlyString, warehouseLabel } from '../stock-transfer/stock-transfer.util';
import { userFilterOptions } from '../shift/shift.util';
import {
  STOCK_RECEIPT_DECIMALS, STOCK_RECEIPT_QUANTITY_MAX, STOCK_RECEIPT_RESULT, STOCK_RECEIPT_ROLE_ACTIONS, STOCK_RECEIPT_STATUS, STOCK_RECEIPT_SUGGEST_MAX,
  CreateStockReceiptPayload, StockReceiptCountRow, StockReceiptDTO, StockReceiptFilterOptionDTO, StockReceiptFilterOptionsDTO, StockReceiptFormContextDTO, StockReceiptLineDTO,
  StockReceiptProductDTO, StockReceiptWarehouseDTO,
} from './stock-receipt.model';

export { dateOnlyToDate, dateRangeInvalid, failClosedRoleKeys, formatDmy, formatDmyHm, idOrNull, numberOrNull, sentenceNumber, toDateOnlyString, warehouseLabel };

/** Số lượng / tồn đổi sang phần nghìn (so sánh và cộng trừ không lệch dấu phẩy động). */
function milli(v: number): number {
  return Math.round(v * 10 ** STOCK_RECEIPT_DECIMALS);
}

/** Tổng hai số lượng, không lệch dấu phẩy động (cộng thêm vào dòng sẵn có). */
export function sumQuantity(a: unknown, b: unknown): number {
  return (milli(numberOrNull(a) ?? 0) + milli(numberOrNull(b) ?? 0)) / 10 ** STOCK_RECEIPT_DECIMALS;
}

/** Khoá câu lỗi của số lượng (i18n `stock-receipt.err.<khoá>`). */
export type QuantityError = 'quantityPositive' | 'quantityTooLarge' | 'quantityScale';

/** Kiểm số lượng nhập, đúng MỘT lỗi theo thứ tự: trống / ≤ 0 → vượt 9.999.999,999 → quá 3 chữ số lẻ. KHÔNG làm tròn. Trả về: khoá lỗi hoặc null. */
export function quantityError(v: unknown): QuantityError | null {
  const n = numberOrNull(v);
  if (n === null || n <= 0) return 'quantityPositive';
  if (n > STOCK_RECEIPT_QUANTITY_MAX) return 'quantityTooLarge';
  const scaled = n * 10 ** STOCK_RECEIPT_DECIMALS;
  return Math.abs(scaled - Math.round(scaled)) > Math.max(1e-6, Math.abs(scaled) * 1e-12) ? 'quantityScale' : null;
}

/** Bộ kiểm của ô «SL nhập» ở mỗi dòng: lỗi mang `messageKey` để ô hiện đúng câu (lỗi hiện khi chạm ô / khi bấm nút chính). */
export function lineQuantityRule(control: { value: unknown }): { quantity: { messageKey: string } } | null {
  const key = quantityError(control.value);
  return key ? { quantity: { messageKey: `stock-receipt.err.${key}` } } : null;
}

/** Câu của ô tiền lõi khi TỪ CHỐI chuỗi gõ (`validate.money*`) đổi sang câu của số lượng nhập; khoá khác (sai cú pháp) ⇒ null = giữ câu của lõi. */
export function quantityMessageOfRejection(coreKey: unknown): string | null {
  switch (coreKey) {
    case 'validate.moneyPrecision': return 'stock-receipt.err.quantityScale';
    case 'validate.moneyTooLarge': return 'stock-receipt.err.quantityTooLarge';
    case 'validate.moneySign': return 'stock-receipt.err.quantityPositive';
    default: return null;
  }
}

/**
 * Hai ô «tìm sản phẩm» và «số lượng» của hàng thêm dòng: cả hai trống = không làm gì; có một ô thì ô còn lại bắt buộc. Ô tìm của lõi (`ct-autocomplete`) không vẽ lỗi nên khi thiếu sản phẩm
 * câu «chọn sản phẩm» cũng đặt ở ô số lượng (ô vẫn là lỗi để lõi nhảy tới). Trả về: khoá câu lỗi của ô `field` hoặc null.
 */
export function pickPairError(field: 'pickId' | 'pickQuantity', pickId: unknown, pickQuantity: unknown): string | null {
  const id = idOrNull(pickId);
  const empty = pickQuantity === null || pickQuantity === undefined || pickQuantity === '';
  if (id === null && empty) return null;
  if (field === 'pickId') return id === null ? 'stock-receipt.err.pickRequired' : null;
  if (id === null) return 'stock-receipt.err.pickRequired';
  const key = quantityError(pickQuantity);
  return key ? `stock-receipt.err.${key}` : null;
}

/** Một dòng của bảng dòng phiếu: tồn hiện tại là tồn ở KHO đang chọn (tại ngày hệ thống). */
export interface ReceiptLineRow {
  productId: number;
  productCode: string;
  productName: string;
  unitName: string;
  /** Tồn hiện tại ở kho đang chọn. */
  stock: number;
  quantity: number | null;
}

/** Sản phẩm của ô tìm: nhãn «Tên (Mã)» đã ghép sẵn. */
export interface ProductSuggestion {
  id: number;
  code: string;
  name: string;
  unitName: string;
  displayName: string;
  stocks: Record<number, number>;
}

/** «Tên (Mã)» của một sản phẩm. */
export function productDisplayName(name: string | null | undefined, code: string | null | undefined): string {
  const n = (name ?? '').trim();
  const c = (code ?? '').trim();
  return c === '' ? n : n === '' ? c : `${n} (${c})`;
}

/** Sản phẩm của ngữ cảnh → mục của ô tìm (tồn từng kho đưa về bảng tra; thiếu kho = 0). */
export function productSuggestions(products: readonly StockReceiptProductDTO[]): ProductSuggestion[] {
  return products.map((p) => ({
    id: p.id,
    code: p.code,
    name: p.name,
    unitName: p.unitName ?? '',
    displayName: productDisplayName(p.name, p.code),
    stocks: Object.fromEntries((p.stocks ?? []).map((s) => [s.warehouseId, numberOrNull(s.quantity) ?? 0])),
  }));
}

/** Tồn của sản phẩm ở một kho (thiếu = 0; chưa chọn kho = 0). */
export function stockAt(product: Pick<ProductSuggestion, 'stocks'>, warehouseId: unknown): number {
  const id = idOrNull(warehouseId);
  return id === null ? 0 : product.stocks[id] ?? 0;
}

/**
 * Gợi ý khi gõ ở ô tìm: lọc CỤC BỘ theo chữ đã gõ (không phân biệt hoa thường, trên «Tên (Mã)» — cùng cách lọc của ô tìm lõi), xếp mã khớp đúng / mã bắt đầu bằng chữ gõ / tên bắt đầu bằng chữ gõ lên trước,
 * cắt tối đa `max`. Chưa gõ gì ⇒ rỗng (con trỏ vào ô không bung cả danh sách che bảng).
 */
export function suggestProducts(products: readonly ProductSuggestion[], text: string, max: number = STOCK_RECEIPT_SUGGEST_MAX): ProductSuggestion[] {
  const typed = (text ?? '').toString();
  if (typed.trim() === '') return [];
  const key = typed.toLowerCase();
  const rank = (p: ProductSuggestion): number => {
    const code = p.code.toLowerCase();
    if (code === key.trim()) return 0;
    if (code.startsWith(key.trim())) return 1;
    return p.name.toLowerCase().startsWith(key.trim()) ? 2 : 3;
  };
  return products
    .map((p, index) => ({ p, index }))
    .filter(({ p }) => p.displayName.toLowerCase().includes(key))
    .sort((a, b) => rank(a.p) - rank(b.p) || a.index - b.index)
    .slice(0, Math.max(0, max))
    .map(({ p }) => p);
}

/** Một dòng cần ghi: sản phẩm + số lượng. */
export interface ReceiptLineInput {
  productId: number;
  quantity: number;
}

/** Gộp các dòng TRÙNG sản phẩm (cộng số lượng vào dòng đầu, giữ thứ tự xuất hiện). Mỗi sản phẩm chỉ một dòng. */
export function mergeLines(lines: readonly ReceiptLineInput[]): ReceiptLineInput[] {
  const merged: ReceiptLineInput[] = [];
  for (const line of lines) {
    const found = merged.find((l) => l.productId === line.productId);
    if (found) found.quantity = sumQuantity(found.quantity, line.quantity);
    else merged.push({ productId: line.productId, quantity: line.quantity });
  }
  return merged;
}

/** Tồn SAU nhập = tồn hiện tại + số lượng đang gõ; số lượng chưa hợp lệ ⇒ null (bảng hiện «—»). */
export function stockAfter(stock: number | null | undefined, quantity: unknown): number | null {
  const q = numberOrNull(quantity);
  if (typeof stock !== 'number' || q === null || quantityError(q) !== null) return null;
  return (milli(stock) + milli(q)) / 10 ** STOCK_RECEIPT_DECIMALS;
}

/** Giá trị thô của form hộp «Phiếu nhập kho». */
export interface ReceiptFormValues {
  warehouseId: unknown;
  supplierName: unknown;
  note: unknown;
}

/** Chữ đã cắt khoảng trắng; trống ⇒ null (để máy chủ lưu NULL). */
function textOrNull(v: unknown): string | null {
  const text = typeof v === 'string' ? v.trim() : '';
  return text === '' ? null : text;
}

/**
 * Dựng thân lệnh lập phiếu. Dòng trùng sản phẩm được gộp (phòng khi hộp đưa vào hai dòng cùng sản phẩm); thứ tự dòng giữ như người dùng gõ. KHÔNG có HotelId / ngày phiếu —
 * `expectedDate` là ngày hệ thống hộp đã đọc (máy chủ báo ERR-DAY khi đã sang ngày).
 */
export function buildReceiptPayload(raw: ReceiptFormValues, lines: readonly { productId: number; quantity: unknown }[], expectedDate: string | null, requestId: string): CreateStockReceiptPayload {
  return {
    requestId,
    expectedDate,
    warehouseId: idOrNull(raw.warehouseId),
    supplierName: textOrNull(raw.supplierName),
    note: textOrNull(raw.note),
    lines: mergeLines(lines.map((l) => ({ productId: l.productId, quantity: numberOrNull(l.quantity) ?? 0 }))),
  };
}

/**
 * Dấu nội dung NGƯỜI DÙNG chọn: kho, nhà cung cấp, ghi chú, các dòng (xếp theo sản phẩm). KHÔNG gồm `expectedDate` (đổi theo ngày, đưa vào dấu thì lần gửi lại sau khi mất phản hồi
 * lấy mã mới và ghi hai lần).
 */
export function receiptFingerprint(payload: Pick<CreateStockReceiptPayload, 'warehouseId' | 'supplierName' | 'note' | 'lines'>): string {
  const lines = [...payload.lines].sort((a, b) => a.productId - b.productId).map((l) => [l.productId, l.quantity]);
  return JSON.stringify([payload.warehouseId, payload.supplierName, payload.note, lines]);
}

/** Kho điền sẵn: kho nơi gọi đưa vào (còn trong danh sách) đè Kho chính; không có ⇒ Kho chính; không có Kho chính mà chỉ một kho ⇒ kho đó; còn lại null. */
export function initialWarehouseId(warehouses: readonly StockReceiptWarehouseDTO[], preferredId: unknown): number | null {
  const preferred = idOrNull(preferredId);
  if (preferred !== null && warehouses.some((w) => w.id === preferred)) return preferred;
  return warehouses.find((w) => w.isMain)?.id ?? (warehouses.length === 1 ? warehouses[0].id : null);
}

/** Một mục của ô chọn kho. */
export interface WarehouseOption {
  id: number;
  name: string;
}

/** Mục ô chọn kho của hộp lập phiếu (máy chủ chỉ trả kho đang Sử dụng). */
export function receiptWarehouseOptions(warehouses: readonly StockReceiptWarehouseDTO[]): WarehouseOption[] {
  return warehouses.map((w) => ({ id: w.id, name: w.name }));
}

/** Đọc `data` của GetFormContext; lạ ⇒ null (hộp coi như nạp lỗi). Ngày hệ thống trả `yyyy-MM-dd` hoặc null khi khách sạn chưa có. */
export function formContextOf(payload: unknown): StockReceiptFormContextDTO | null {
  if (payload === null || typeof payload !== 'object') return null;
  const p = payload as { systemDate?: unknown; warehouses?: unknown; products?: unknown };
  if (!Array.isArray(p.warehouses) || !Array.isArray(p.products)) return null;
  return { systemDate: toDateOnlyString(p.systemDate), warehouses: p.warehouses as StockReceiptWarehouseDTO[], products: p.products as StockReceiptProductDTO[] };
}

/** Hàng đếm cho hàng chip từ `data` của Count: «Tất cả» (status null) + Đã nhập + Đã huỷ; lạ ⇒ danh sách rỗng (chip về dấu chờ). */
export function countRowsOf(payload: unknown): StockReceiptCountRow[] {
  if (payload === null || typeof payload !== 'object') return [];
  const p = payload as { all?: unknown; posted?: unknown; cancelled?: unknown };
  const all = numberOrNull(p.all);
  const posted = numberOrNull(p.posted);
  const cancelled = numberOrNull(p.cancelled);
  if (all === null || posted === null || cancelled === null) return [];
  return [
    { status: null, count: all },
    { status: STOCK_RECEIPT_STATUS.Posted, count: posted },
    { status: STOCK_RECEIPT_STATUS.Cancelled, count: cancelled },
  ];
}

/** Ba danh sách của ô lọc đã xếp theo tên: kho (kèm «(đã ngừng)»), sản phẩm («Tên (Mã)») và người lập / huỷ (trùng tên thì kèm «#Id»). */
export interface FilterOptions {
  warehouses: { id: number; name: string }[];
  products: { id: number; name: string }[];
  users: { id: number; name: string }[];
}

/** Đọc `data` của GetFilterOptions; lạ ⇒ null. */
export function filterOptionsOf(payload: unknown, stoppedSuffix: string): FilterOptions | null {
  if (payload === null || typeof payload !== 'object') return null;
  const p = payload as { warehouses?: unknown; products?: unknown; users?: unknown };
  if (!Array.isArray(p.warehouses) || !Array.isArray(p.products) || !Array.isArray(p.users)) return null;
  const byName = (a: { name: string }, b: { name: string }): number => a.name.localeCompare(b.name, 'vi');
  return {
    warehouses: (p.warehouses as StockReceiptFilterOptionDTO[]).map((w) => ({ id: w.id, name: warehouseLabel(w.name, w.active, stoppedSuffix) })).sort(byName),
    products: (p.products as StockReceiptFilterOptionDTO[]).map((x) => ({ id: x.id, name: productDisplayName(x.name, x.code) })).sort(byName),
    users: userFilterOptions((p.users as StockReceiptFilterOptionDTO[]).map((u) => ({ id: u.id, displayName: u.name }))).sort(byName),
  };
}

/** «A, B +N»: tên tối đa hai sản phẩm đầu + số sản phẩm còn lại (`lineCount` − số tên đã hiện). Không có tên ⇒ rỗng. */
export function productSummary(names: readonly string[] | null | undefined, lineCount: number | null | undefined): string {
  const shown = (names ?? []).filter((n) => typeof n === 'string' && n.trim() !== '').slice(0, 2);
  if (shown.length === 0) return '';
  const rest = Math.max(0, (numberOrNull(lineCount) ?? shown.length) - shown.length);
  return rest > 0 ? `${shown.join(', ')} +${rest}` : shown.join(', ');
}

/** Một sản phẩm sẽ âm kho nếu huỷ phiếu: tồn hiện tại − số lượng nhập < 0. */
export interface NegativeLine {
  productId: number;
  productName: string;
  unitName: string;
  /** Tồn sau huỷ (âm). */
  stockAfter: number;
}

/** Sản phẩm của phiếu sẽ âm kho khi huỷ (tồn hiện tại − số lượng < 0), theo thứ tự dòng. Số liệu so ở phần nghìn. */
export function negativeOnCancel(lines: readonly StockReceiptLineDTO[] | null | undefined): NegativeLine[] {
  return (lines ?? []).flatMap((l) => {
    const after = (milli(numberOrNull(l.currentStock) ?? 0) - milli(numberOrNull(l.quantity) ?? 0)) / 10 ** STOCK_RECEIPT_DECIMALS;
    return after < 0 ? [{ productId: l.productId, productName: l.productName, unitName: l.unitName ?? '', stockAfter: after }] : [];
  });
}

/** Câu «Sẽ âm kho: …» liệt kê từng sản phẩm kèm tồn sau huỷ (`format` = bộ định dạng số của nơi gọi). */
export function negativeText(negatives: readonly NegativeLine[], format: (n: number) => string): string {
  return negatives.map((n) => `${n.productName} (${format(n.stockAfter)}${n.unitName ? ` ${n.unitName}` : ''})`).join(', ');
}

/** Ngày của dòng bảng ở dạng `dd/MM/yyyy` (rỗng khi không phải ngày). */
export function dateText(v: unknown): string {
  return formatDmy(v);
}

/** Phiếu đang ở trạng thái đã nhập (còn huỷ được). */
export function isPosted(receipt: Pick<StockReceiptDTO, 'status'> | null | undefined): boolean {
  return receipt?.status === STOCK_RECEIPT_STATUS.Posted;
}

// ─── RequestId theo ý định, sống qua tải lại trang: `RequestIntent` của features/shared ───

/** Tiền tố khoá lưu lần chờ; khoá đầy đủ theo NGƯỜI DÙNG + khách sạn + việc (`create` hoặc `cancel:<số phiếu>`). */
export const STOCK_RECEIPT_PENDING_PREFIX = 'stock-receipt';

/** Câu cho lần gửi nhận lại kết quả CŨ: `same` = phiếu đã ghi đúng nội dung đang gửi · `changed` = phiếu đã ghi KHÁC nội dung đang gửi (nội dung này chưa ghi) · `unknown` = phản hồi không kèm phiếu. */
export type DuplicateKind = 'same' | 'changed' | 'unknown';

/** So phiếu máy chủ trả (nội dung THẬT đã ghi: kho, nhà cung cấp, ghi chú, số dòng) với thân lệnh vừa gửi. */
export function duplicateKind(receipt: StockReceiptDTO | null | undefined, sent: CreateStockReceiptPayload): DuplicateKind {
  if (!receipt) return 'unknown';
  const same = receipt.warehouseId === sent.warehouseId && receipt.lineCount === sent.lines.length
    && (receipt.supplierName ?? '').trim() === (sent.supplierName ?? '') && (receipt.note ?? '').trim() === (sent.note ?? '');
  return same ? 'same' : 'changed';
}

/** Cách báo một kết quả CŨ: `same` = chắc là chính lần đang làm (hộp này đã gửi mã đó trước VÀ phiếu mang ngày hệ thống hiện tại VÀ trùng nội dung) ⇒ báo rồi đóng; `check` = trùng nội dung nhưng mã lấy từ kho hoặc phiếu của ngày khác. */
export type DuplicateView = DuplicateKind | 'check';

/** Chọn cách báo một ERR-DUP từ phiếu trả về, thân lệnh vừa gửi và cờ «hộp này đã gửi mã đó trước đó». */
export function duplicateView(receipt: StockReceiptDTO | null | undefined, sent: CreateStockReceiptPayload, ownRepeat: boolean): DuplicateView {
  const kind = duplicateKind(receipt, sent);
  if (kind !== 'same') return kind;
  const day = toDateOnlyString(receipt?.date);
  return ownRepeat && day !== null && day === sent.expectedDate ? 'same' : 'check';
}

/** Ghi chú đầu thân hộp sau một lệnh bị từ chối KHÔNG gắn ô: ERR-STATE tông cảnh báo; còn lại tông lỗi (ERR-DAY / ERR-BUSY / ERR-INPUT / lỗi dòng / lỗi ghi). */
export function noteOfOutcome(outcome: { code: string; message: string }): { tone: 'warn' | 'error'; text: string } {
  return { tone: outcome.code === STOCK_RECEIPT_RESULT.ErrState ? 'warn' : 'error', text: outcome.message };
}

/** Quyền StockReceipt của vai trò khi mở hộp từ màn của controller KHÁC (Tồn kho, Sổ biến động): hành động chưa có RoleAction ⇒ khoá giả ⇒ nút ẩn (fail-closed, RD-75). */
export function receiptRoleKey(lookup: (action: string) => string | undefined): Record<string, string> {
  const keys: Record<string, string> = {};
  for (const action of STOCK_RECEIPT_ROLE_ACTIONS) keys[action] = lookup(action) ?? `__no-role-StockReceipt-${action}__`;
  return keys;
}
