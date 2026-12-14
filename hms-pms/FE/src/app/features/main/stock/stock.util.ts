// stock.util.ts — HÀM THUẦN của module Kho #38 (không Angular / DOM ⇒ chạy được trong node test `scripts/tests/stock-util.test.mjs`). Luật theo F-12-01, F-12-02, F-12-03, F-12-05; máy chủ kiểm lại mọi điều ở đây.
// Ngày chỉ-NGÀY DÙNG LẠI của module Khoá phòng (như #40 Chuyển kho); RequestId theo ý định DÙNG LẠI `features/shared/request-intent.util.ts` (lessons #22) — không chép bản mới.

import { formatDmy, toDateOnlyString, dateOnlyToDate } from '../room-block/room-block.util';
import { readCommandOutcome } from '../../shared/request-intent.util';
import type { CommandOutcome } from '../../shared/request-intent.util';
import {
  STOCK_CURRENT_STATE_CHECKS, STOCK_DECIMALS, STOCK_INTEGRITY_CHECKS, STOCK_NOTE_MAX, STOCK_QUANTITY_MAX, STOCK_RESULT,
  ReceiveStockPayload, StockFormContextDTO, StockMovementDTO, StockReceiveStockDTO, StockWarehouseOptionDTO,
} from './stock.model';

export { formatDmy, toDateOnlyString, dateOnlyToDate, readCommandOutcome };
export type { CommandOutcome };

// ───────────────────────────── Số, Id ─────────────────────────────

/** Số nguyên dương hoặc null (ô chọn trống / chữ lạ ⇒ null). */
export function idOrNull(v: unknown): number | null {
  const n = typeof v === 'number' ? v : typeof v === 'string' && v.trim() !== '' ? Number(v) : NaN;
  return Number.isInteger(n) && n > 0 ? n : null;
}

/** Số hữu hạn hoặc null. */
export function numberOrNull(v: unknown): number | null {
  if (typeof v === 'number') return Number.isFinite(v) ? v : null;
  if (typeof v !== 'string' || v.trim() === '') return null;
  const n = Number(v);
  return Number.isFinite(n) ? n : null;
}

/** Số lượng / tồn đổi sang phần nghìn (so sánh và cộng trừ không lệch dấu phẩy động). */
function milli(v: number): number {
  return Math.round(v * 10 ** STOCK_DECIMALS);
}

/** Danh sách Id từ tham số lọc (mảng của ô chọn nhiều, hoặc chuỗi «1,3» đọc từ URL); bỏ giá trị lạ, không trùng. */
export function idList(v: unknown): number[] {
  const parts = Array.isArray(v) ? v : typeof v === 'string' ? v.split(',') : typeof v === 'number' ? [v] : [];
  return [...new Set(parts.map(idOrNull).filter((x): x is number => x !== null))];
}

/** Danh sách mã enum (số nguyên ≥ 0 — Tình trạng, Loại dòng) từ tham số lọc (mảng hoặc chuỗi «0,2»); bỏ giá trị lạ, không trùng, tăng dần. */
export function codeList(v: unknown): number[] {
  const parts = Array.isArray(v) ? v : typeof v === 'string' ? v.split(',') : typeof v === 'number' ? [v] : [];
  const codes = parts.map((x) => (typeof x === 'number' ? x : typeof x === 'string' && x.trim() !== '' ? Number(x) : NaN)).filter((n) => Number.isInteger(n) && n >= 0);
  return [...new Set(codes)].sort((a, b) => a - b);
}

const stableLists = new Map<string, number[]>();

/**
 * Hàm làm gì: cùng nội dung ⇒ cùng MỘT mảng. Giá trị đẩy vào `[ngModel]` mà là mảng mới ở mỗi lượt vẽ thì NgModel ghi lại liên tục ⇒ treo cả trang (cùng lý do với `stableDayDate`).
 * Tham số: `list` mảng mã vừa dựng. Trả về: mảng đã nhớ của đúng dãy đó. Tác dụng phụ: nhớ đệm theo nội dung; người nhận không sửa mảng tại chỗ.
 */
export function stableList(list: number[]): number[] {
  const key = list.join(',');
  let kept = stableLists.get(key);
  if (!kept) stableLists.set(key, (kept = list));
  return kept;
}

/** Cờ bật từ tham số lọc (`true` thật hoặc chuỗi «true» đọc từ URL). */
export function flagOn(v: unknown): boolean {
  return v === true || (typeof v === 'string' && v.trim().toLowerCase() === 'true');
}

// ───────────────────────────── Số lượng (R-12-03-5) ─────────────────────────────

/** Khoá câu lỗi của số lượng (i18n `stock.err.<khoá>`). */
export type QuantityError = 'quantityPositive' | 'quantityTooLarge' | 'quantityScale';

/**
 * Kiểm số lượng nhập theo R-12-03-5, đúng MỘT lỗi theo thứ tự: trống / ≤ 0 → vượt 9.999.999,999 → quá 3 chữ số lẻ (như BE `StockRules.CheckQuantity`). KHÔNG làm tròn.
 * Tham số: `v` giá trị ô. Trả về: khoá lỗi hoặc null.
 */
export function quantityError(v: unknown): QuantityError | null {
  const n = numberOrNull(v);
  if (n === null || n <= 0) return 'quantityPositive';
  if (n > STOCK_QUANTITY_MAX) return 'quantityTooLarge';
  const scaled = n * 10 ** STOCK_DECIMALS;
  return Math.abs(scaled - Math.round(scaled)) > Math.max(1e-6, Math.abs(scaled) * 1e-12) ? 'quantityScale' : null;
}

/** Câu của ô tiền lõi khi TỪ CHỐI chuỗi gõ (`validate.money*`) đổi sang câu của R-12-03-5; khoá khác ⇒ null = giữ câu của lõi (lessons #18). */
export function quantityMessageOfRejection(coreKey: unknown): string | null {
  switch (coreKey) {
    case 'validate.moneyPrecision': return 'stock.err.quantityScale';
    case 'validate.moneyTooLarge': return 'stock.err.quantityTooLarge';
    case 'validate.moneySign': return 'stock.err.quantityPositive';
    default: return null;
  }
}

/** Số trong CÂU thông báo: kiểu Việt Nam «1.234,5» như máy chủ, không theo ngôn ngữ máy; trống ⇒ ''. */
export function sentenceNumber(v: unknown): string {
  const n = numberOrNull(v);
  return n === null ? '' : new Intl.NumberFormat('vi-VN', { maximumFractionDigits: STOCK_DECIMALS }).format(n);
}

/** «Nhập và nhập tiếp» (UI-12-03-2): giá trị form cho lượt kế tiếp — xoá Sản phẩm / Số lượng / Ghi chú, giữ Kho vừa nhập và ngày ghi sổ. */
export function nextEntryValues(sentWarehouseId: number | null, systemDate: string | null) {
  return { productId: null, warehouseId: sentWarehouseId, expectedDate: dateOnlyToDate(systemDate), quantity: null, note: null };
}

/** Tồn sau nhập (R-12-03-10) = tồn hiện tại + số lượng HỢP LỆ; chưa biết tồn hoặc số lượng chưa hợp lệ ⇒ null. */
export function stockAfterReceive(stock: number | null | undefined, quantity: unknown): number | null {
  const q = numberOrNull(quantity);
  if (typeof stock !== 'number' || q === null || quantityError(q) !== null) return null;
  return (milli(stock) + milli(q)) / 10 ** STOCK_DECIMALS;
}

/** Kho vẫn âm sau khi nhập (UI-12-03-7; không chặn — R-12-03-16). Chưa tính được ⇒ false. */
export function stillNegative(stock: number | null | undefined, quantity: unknown): boolean {
  const after = stockAfterReceive(stock, quantity);
  return after !== null && after < 0;
}

/** Chứng từ nguồn của một dòng sổ (R-12-02-26): phiếu chuyển kho · phiếu kiểm kê · giao dịch bán. */
export type StockDocumentKind = 'transfer' | 'count' | 'transaction';
export interface StockDocumentRef { kind: StockDocumentKind; id: number; }

/** Chứng từ của dòng: số phiếu chuyển, không có thì số phiếu kiểm kê, không có thì giao dịch nguồn; dòng nhập tay ⇒ null. */
export function documentOf(row: { transferId?: unknown; stockCountId?: unknown; transactionId?: unknown } | null | undefined): StockDocumentRef | null {
  const found: [StockDocumentKind, number | null][] = [['transfer', idOrNull(row?.transferId)], ['count', idOrNull(row?.stockCountId)], ['transaction', idOrNull(row?.transactionId)]];
  const hit = found.find((x): x is [StockDocumentKind, number] => x[1] !== null);
  return hit ? { kind: hit[0], id: hit[1] } : null;
}

/** Thay đổi tồn có dấu rõ «+10» / «−4» (UI-12-02-7: không tô đỏ); 0 ⇒ «0». `format` định dạng phần trị tuyệt đối. */
export function signedChange(value: number | null | undefined, format: (n: number) => string): string {
  if (typeof value !== 'number' || !Number.isFinite(value)) return '';
  if (value === 0) return format(0);
  return `${value < 0 ? '−' : '+'}${format(Math.abs(value))}`;
}

/** Số có dấu trừ «−» giống cột «Thay đổi tồn», số dương KHÔNG thêm «+»: −2 ⇒ «−2», 5 ⇒ «5»; trống ⇒ chuỗi rỗng. */
export function minusNumber(value: number | null | undefined, format: (n: number) => string): string {
  if (typeof value !== 'number' || !Number.isFinite(value)) return '';
  return value < 0 ? `−${format(Math.abs(value))}` : format(value);
}

// ───────────────────────────── Kho, ngữ cảnh ─────────────────────────────

/** Một mục của ô chọn kho. */
export interface WarehouseOption {
  id: number;
  name: string;
}

/** Tên kho kèm hậu tố «(đã ngừng)» khi đã Ngừng sử dụng (R-12-01-10, R-12-02-11). */
export function warehouseLabel(name: string | null | undefined, active: boolean | null | undefined, stoppedSuffix: string): string {
  const base = (name ?? '').trim();
  return base === '' ? '' : active === false ? `${base} ${stoppedSuffix}` : base;
}

/** Mục ô chọn kho: `activeOnly` = ô Kho của hộp Nhập kho (chỉ kho đang Sử dụng — R-12-03-4); ngược lại gồm cả kho đã ngừng kèm nhãn (ô lọc). */
export function warehouseOptions(warehouses: readonly StockWarehouseOptionDTO[], activeOnly: boolean, stoppedSuffix: string): WarehouseOption[] {
  return warehouses.filter((w) => !activeOnly || w.isActive).map((w) => ({ id: w.id, name: warehouseLabel(w.name, w.isActive, stoppedSuffix) }));
}

/** Kho điền sẵn của hộp Nhập kho: kho của dòng (khi mở từ M1 theo từng kho) nếu còn Sử dụng, không thì Kho chính đang dùng; không có ⇒ null (UI-12-03 ô Kho). */
export function defaultReceiveWarehouseId(warehouses: readonly StockWarehouseOptionDTO[], preferId: unknown): number | null {
  const prefer = idOrNull(preferId);
  if (prefer !== null && warehouses.some((w) => w.id === prefer && w.isActive)) return prefer;
  return warehouses.find((w) => w.isMain && w.isActive)?.id ?? null;
}

/** Đọc `data` của GetFormContext; lạ ⇒ null (coi như nạp lỗi). Ngày hệ thống đổi về `yyyy-MM-dd` hoặc null khi khách sạn chưa có (R-12-01-9, R-12-03-11). */
export function formContextOf(payload: unknown): StockFormContextDTO | null {
  if (payload === null || typeof payload !== 'object') return null;
  const p = payload as { systemDate?: unknown; warehouses?: unknown };
  if (!Array.isArray(p.warehouses)) return null;
  return { systemDate: toDateOnlyString(p.systemDate), warehouses: p.warehouses as StockWarehouseOptionDTO[] };
}

/** Đọc `data` của GetStock; lạ ⇒ null. */
export function receiveStockOf(payload: unknown): StockReceiveStockDTO | null {
  if (payload === null || typeof payload !== 'object') return null;
  const p = payload as { systemDate?: unknown; unitName?: unknown; stock?: unknown; hasAnyMovement?: unknown };
  return {
    systemDate: toDateOnlyString(p.systemDate),
    unitName: typeof p.unitName === 'string' ? p.unitName : '',
    stock: numberOrNull(p.stock),
    hasAnyMovement: p.hasAnyMovement === true,
  };
}

/** Nhãn sản phẩm «Mã · Tên» (như `DisplayName` của BE) — để ô chọn hiện đúng tên khi điền sẵn từ dòng M1. */
export function productLabel(code: string | null | undefined, name: string | null | undefined): string {
  return [code, name].map((x) => (x ?? '').trim()).filter((x) => x !== '').join(' · ');
}

// ───────────────────────────── M1 tồn kho ─────────────────────────────

/** Dòng M1 có lối tắt «Nhập kho» / «Chuyển kho»: sản phẩm theo dõi kho VÀ đang Sử dụng (R-12-01-20). */
export function receiveAllowed(row: { useWarehouse?: boolean | null; productActive?: boolean | null } | null | undefined): boolean {
  return row?.useWarehouse === true && row?.productActive === true;
}

/** Hiện chú thích «Ngưỡng là của sản phẩm» dưới lưới: bộ lọc Kho đang chọn kho HOẶC đang xem theo từng kho (R-12-01-14). */
export function thresholdNoteShown(params: Record<string, unknown>): boolean {
  return idList(params['warehouseId']).length > 0 || flagOn(params['byWarehouse']);
}

/** Cột sắp của M1 mà máy chủ nhận (BE `StockService.SearchInventory`: `ProductCode` · `ProductName` · `Stock`). */
const INVENTORY_SORT_FIELDS: readonly string[] = ['ProductCode', 'ProductName', 'Stock'];

/**
 * Tên cột sắp gửi cho SearchInventory: BE so tên cột PHÂN BIỆT hoa / thường sau `ValidateSortBy` (khoá cột FE `productName` không khớp nhánh `"ProductName"` ⇒ âm thầm sắp theo Mã)
 * ⇒ đổi về đúng chữ của BE; cột lạ ⇒ '' (máy chủ sắp mặc định theo Mã). [AI-PROPOSED — GAP báo ở báo cáo FE.]
 */
export function inventorySortBy(sortBy: unknown): string {
  const key = typeof sortBy === 'string' ? sortBy.trim().toLowerCase() : '';
  return INVENTORY_SORT_FIELDS.find((f) => f.toLowerCase() === key) ?? '';
}

/** Ngày tra lớn hơn ngày hệ thống ⇒ gợi ý «tồn hiện là tồn hiện tại» (F-12-01 M1). Một trong hai trống ⇒ false. */
export function asOfAfterSystemDate(asOfDate: unknown, systemDate: string | null): boolean {
  const asOf = toDateOnlyString(asOfDate);
  return asOf !== null && systemDate !== null && asOf > systemDate;
}

// ───────────────────────────── M2 / M5 khoảng ngày ─────────────────────────────

/** Khoảng ngày của hàng lọc sai: có đủ hai đầu và Từ > Đến (R-12-02-12, R-12-05-23). Giá trị là chuỗi `yyyy-MM-dd` hoặc Date. */
export function dateRangeInvalid(params: Record<string, unknown>): boolean {
  const from = toDateOnlyString(params['dateFrom']);
  const to = toDateOnlyString(params['dateTo']);
  return from !== null && to !== null && from > to;
}

// ───────────────────────────── M7 kiểm toàn vẹn ─────────────────────────────

/** Khoá i18n TÊN đọc được của một kiểm (R-12-05-39: không hiện mã trên màn); mã lạ ⇒ «Kiểm khác». */
export function checkNameKey(checkCode: unknown): string {
  const code = typeof checkCode === 'string' ? checkCode.trim().toUpperCase() : '';
  return `stock.checks.${(STOCK_INTEGRITY_CHECKS as readonly string[]).includes(code) ? code : 'other'}`;
}

/** Ô Ngày kiểm bị khoá khi lọc một kiểm theo trạng thái hiện tại (NA-27, NA-28 — UI-12-05-6). */
export function integrityDateLocked(checkCode: unknown): boolean {
  return typeof checkCode === 'string' && STOCK_CURRENT_STATE_CHECKS.includes(checkCode.trim().toUpperCase());
}

/** Ngày kiểm sau ngày hệ thống (R-12-05-38: không chọn quá ngày hệ thống) ⇒ không gọi máy chủ. */
export function integrityDateInvalid(date: unknown, systemDate: string | null): boolean {
  const d = toDateOnlyString(date);
  return d !== null && systemDate !== null && d > systemDate;
}

/** Đích điều hướng của một lối sửa: các đoạn route (dưới `/manage/<vai trò>/`) + tham số truy vấn. */
export interface StockFixTarget { path: string[]; queryParams: Record<string, string>; }

/** Route FE CÓ THẬT mà lối sửa của bốn kiểm được phép mở — ngoài danh sách (vd `stock-count` của #39 chưa có màn) ⇒ không gắn liên kết. */
export const STOCK_FIX_ROUTES: readonly string[] = ['stock', 'stock/movement', 'stock-transfer', 'stock-count', 'stock-count/approve'];   // #39 thêm hai màn kiểm kê (NA-27)

/**
 * Đổi `FixLink` của máy chủ (`/main/<route>?k=v` — BE `StockIntegrityCollector.LedgerLink` / `InventoryLink`) thành đích TRONG ứng dụng. CHỈ route có thật ({@link STOCK_FIX_ROUTES});
 * đường dẫn ra ngoài / tham số lạ ⇒ null. M1 không lọc theo Id sản phẩm (BE `StockInventorySearchCommand` chỉ có `Key`) ⇒ `stock?productId=` đổi thành `key` = tên sản phẩm của vướng (`productName`), không biết tên thì mở M1 không lọc [AI-PROPOSED].
 */
export function resolveStockFixLink(link: string | null | undefined, productName?: string | null): StockFixTarget | null {
  const m = /^\/main\/([a-z][a-z0-9-]*(?:\/[a-z][a-z0-9-]*)*)(?:\?(.*))?$/.exec((link ?? '').trim());
  if (!m) return null;
  const route = m[1];
  if (!STOCK_FIX_ROUTES.includes(route)) return null;
  const queryParams: Record<string, string> = {};
  for (const part of (m[2] ?? '').split('&').filter((x) => x !== '')) {
    const kv = /^([A-Za-z][A-Za-z0-9]*)=([A-Za-z0-9._-]{1,64})$/.exec(part);
    if (!kv) return null;
    queryParams[kv[1]] = kv[2];
  }
  if (route === 'stock' && 'productId' in queryParams) {
    delete queryParams['productId'];
    const name = (productName ?? '').trim();
    if (name !== '') queryParams['key'] = name;
  }
  return { path: route.split('/'), queryParams };
}

// ───────────────────────────── Nhập kho (K57) ─────────────────────────────

/** Giá trị thô của form hộp «Nhập kho». */
export interface ReceiveFormValues {
  productId: unknown;
  warehouseId: unknown;
  quantity: unknown;
  note: unknown;
}

/** Ghi chú quá 500 ký tự (sau khi cắt khoảng trắng hai đầu, như máy chủ — decisions #15). */
export function noteTooLong(v: unknown): boolean {
  return typeof v === 'string' && v.trim().length > STOCK_NOTE_MAX;
}

/**
 * Điều kiện CHẶN nút «Nhập kho» ngoài lỗi từng ô (lessons #27 — chặn tới khi tải xong): ngữ cảnh chưa nạp xong · chưa có ngày hệ thống (R-12-03-11) · chưa đọc được tồn của ĐÚNG cặp đang chọn.
 */
export function receiveBlocked(contextReady: boolean, systemDate: string | null, stockLoaded: boolean): boolean {
  return !contextReady || !systemDate || !stockLoaded;
}

/** Thân lệnh Nhập kho: LUÔN đủ bảy trường (lessons #13); trống = null tường minh, không âm thầm 0. `date` = ngày hệ thống hộp đã đọc (R-12-03-7). */
export function buildReceivePayload(raw: ReceiveFormValues, expectedDate: string | null, requestId: string): ReceiveStockPayload {
  const note = typeof raw.note === 'string' ? raw.note.trim() : '';
  return {
    productId: idOrNull(raw.productId),
    warehouseId: idOrNull(raw.warehouseId),
    quantity: numberOrNull(raw.quantity),
    date: expectedDate,
    note: note === '' ? null : note,
    expectedDate,
    requestId,
  };
}

/** Tiền tố + phạm vi khoá lưu lần chờ của Nhập kho (`pendingKey` của bản dùng chung: người dùng + khách sạn + việc). */
export const STOCK_INTENT_PREFIX = 'stock';
export const STOCK_INTENT_SCOPE = 'receive';

/**
 * Dấu nội dung NGƯỜI DÙNG chọn: sản phẩm, kho, số lượng, ghi chú (đã chuẩn hoá). KHÔNG gồm ngày hệ thống: giá trị đó đổi chính do lệnh đã ghi / ngày mới,
 * đưa vào dấu thì lần gửi lại sau khi mất phản hồi lấy mã mới và ghi hai lần (lessons #22). Không chứa bí mật.
 */
export function receiveFingerprint(raw: ReceiveFormValues): string {
  const p = buildReceivePayload(raw, null, '');
  return JSON.stringify([p.productId, p.warehouseId, p.quantity, p.note]);
}

/** Dòng sổ máy chủ trả (nội dung THẬT đã ghi) KHỚP thân lệnh vừa gửi: cùng sản phẩm, kho, số lượng, ghi chú VÀ cùng ngày hệ thống. Không kèm dòng ⇒ false. */
export function movementMatches(movement: StockMovementDTO | null | undefined, sent: ReceiveStockPayload): boolean {
  if (!movement || sent.quantity === null) return false;
  return movement.productId === sent.productId && movement.warehouseId === sent.warehouseId && milli(movement.quantity) === milli(sent.quantity)
    && (movement.note ?? '').trim() === (sent.note ?? '') && toDateOnlyString(movement.date) === sent.expectedDate;
}

/** Ghi chú đầu thân hộp sau một lệnh bị từ chối KHÔNG gắn ô: ERR-BUSY / ERR-DAY tông cảnh báo, còn lại tông lỗi; ERR-DAY kèm nút «Dùng ngày mới» (UI-12-03-6). */
export function noteOfOutcome(outcome: Pick<CommandOutcome, 'code' | 'message'>): { tone: 'warn' | 'error'; text: string; useNewDate: boolean } {
  const warn = outcome.code === STOCK_RESULT.ErrDay || outcome.code === STOCK_RESULT.ErrBusy || outcome.code === STOCK_RESULT.ErrState;
  return { tone: warn ? 'warn' : 'error', text: outcome.message, useNewDate: outcome.code === STOCK_RESULT.ErrDay };
}

/** Tên ô form từ tên thuộc tính BE (`Quantity` ⇒ `quantity`) để `g-dialog-footer` đặt lỗi lên đúng ô. */
export function fieldKey(serverField: string): string {
  return serverField === '' ? '' : serverField.charAt(0).toLowerCase() + serverField.slice(1);
}

/** Dừng sau một `await` (lessons #25): hộp đã đóng, khách sạn / vai trò đã đổi, hoặc hộp «bỏ thay đổi» đang mở. */
export function mustStop(destroyed: boolean, turnBefore: unknown, turnNow: unknown, unsavedDialogOpen: boolean): boolean {
  return destroyed || unsavedDialogOpen || turnBefore !== turnNow;
}

/**
 * Có BỎ phản hồi của một lệnh GHI (Nhập kho) sau `await` không. Máy chủ VỪA ghi dòng mới thì không bao giờ bỏ: mã lần chờ đã khép, im lặng thì người dùng bấm lại
 * hoặc nhập lại là ghi lần hai (kể cả hộp đã đóng bằng × lúc đang gửi — footer vẫn báo thành công). Kết quả cũ (ERR-DUP) và lời từ chối theo {@link mustStop};
 * hộp «bỏ thay đổi» đang mở chỉ chặn lời TỪ CHỐI.
 */
export function dropWriteReply(outcome: Pick<CommandOutcome, 'ok' | 'duplicate'>, destroyed: boolean, turnBefore: unknown, turnNow: unknown, unsavedDialogOpen: boolean): boolean {
  if (outcome.ok && !outcome.duplicate) return false;
  return mustStop(destroyed, turnBefore, turnNow, !outcome.ok && unsavedDialogOpen);
}

// ───────────────────────────── Quyền ─────────────────────────────

/** Quyền của controller FAIL-CLOSED (RD-75): hành động khai mà DB chưa có RoleAction nhận khoá giả ⇒ nút ẩn. Chỉ áp khi phần mềm đã đăng ký controller. */
export function failClosedRoleKeys<T extends Record<string, string | number>>(roleKey: T, declared: boolean, actions: readonly string[]): T {
  const keys = roleKey as Record<string, string | number>;
  if (declared) for (const a of actions) keys[a] ??= `__no-role-${a}__`;
  return roleKey;
}
