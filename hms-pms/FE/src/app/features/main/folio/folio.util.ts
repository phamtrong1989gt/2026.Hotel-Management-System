// folio.util.ts — HÀM THUẦN của module Folio (#31 đợt 1): số tiền / lý do khớp câu máy chủ, thân lệnh LUÔN đủ trường (lessons #13), dấu nội dung của lệnh (lessons #22),
// kết cục lệnh ghi, dừng sau await (lessons #25), điều kiện nút theo Folio / dòng chọn (R-08-01-18), số dư trước / sau khi ghi, gộp bản đọc lại tham số (lessons #20).
// KHÔNG Angular, KHÔNG gọi API. KHÔNG tính thuế phí ở FE: công thức là MỘT hàm duy nhất ở máy chủ (FolioMath.Compute — DEV CHỐT 5); FE chỉ hiện kết quả máy chủ trả.
import {
  AdjustPartialPayload, CancelTransactionPayload, ClearPageInfoPayload, FOLIO_ADJUST_MODES, FOLIO_CANCELLED_PAGE, FOLIO_CODES, FOLIO_MAX_SELECTED, FOLIO_MONEY_MAX, FOLIO_PAYMENT_KIND,
  FOLIO_PERCENT_REASON_MAX, FOLIO_REFRESH, FOLIO_TEXT_MAX, FolioAdjustMode, FolioBillDTO, FolioCardDTO, FolioPageInfoDTO, FolioPageTabDTO, FolioPaymentKind, FolioProductLinePayload,
  FolioServiceOptionDTO, FolioSettingDTO, FolioTransactionDTO, PostCompensationPayload, PostDiscountPayload, PostPaymentPayload, PostServicePayload, SavePageInfoPayload, SaveSettingPayload,
} from './folio.model';

// ───────────────────────────── Chữ và số ─────────────────────────────

/** Cắt khoảng trắng; trống ⇒ null (cùng `FolioRules.Clean` của máy chủ). */
export function cleanText(value: unknown): string | null {
  if (typeof value !== 'string') return null;
  const text = value.trim();
  return text === '' ? null : text;
}

/** Số chữ số thập phân của một số (không dùng chuỗi mũ `1e-7`: giá trị nhập tối đa 4 lẻ). */
export function scaleOf(value: number): number {
  if (!Number.isFinite(value)) return Number.POSITIVE_INFINITY;
  const text = String(value);
  if (text.includes('e')) return Number.POSITIVE_INFINITY;
  const dot = text.indexOf('.');
  return dot < 0 ? 0 : text.length - dot - 1;
}

/** Số nguyên đồng ≥ 0, tối đa 13 chữ số (DC-11; `FolioRules.IsWhole`). */
export function isWholeMoney(value: unknown): value is number {
  return typeof value === 'number' && Number.isInteger(value) && value >= 0 && value <= FOLIO_MONEY_MAX;
}

/** Số dương, tối đa `decimals` chữ số thập phân, không quá `max`. */
export function isPositiveWithin(value: unknown, decimals: number, max: number): value is number {
  return typeof value === 'number' && Number.isFinite(value) && value > 0 && value <= max && scaleOf(value) <= decimals;
}

export type MoneyRead = { kind: 'blank' } | { kind: 'bad' } | { kind: 'ok'; value: number };

/**
 * Đọc ô tiền: ô giữ chuỗi bị từ chối (mô hình null + lỗi `moneyInput`) KHÔNG phải ô trống (lessons #18) — xét hợp lệ TRƯỚC khi đọc giá trị.
 * `errors` = `control.errors`.
 */
export function readMoney(value: unknown, errors: Record<string, unknown> | null | undefined): MoneyRead {
  if (errors && errors['moneyInput']) return { kind: 'bad' };
  if (value === null || value === undefined || value === '') return { kind: 'blank' };
  return typeof value === 'number' && Number.isFinite(value) ? { kind: 'ok', value } : { kind: 'bad' };
}

/** Lỗi lý do: trống khi bắt buộc / quá dài (câu khớp máy chủ). */
export function reasonIssue(value: unknown, required: boolean, max = FOLIO_TEXT_MAX): 'required' | 'tooLong' | null {
  const text = cleanText(value);
  if (text === null) return required ? 'required' : null;
  return text.length > max ? 'tooLong' : null;
}

/** Độ dài tối đa của lý do giảm giá: kiểu Phần trăm ≤ 450 (máy chủ nối chuỗi phần trăm vào lý do — R-08-02-44). */
export function discountReasonMax(isPercent: boolean): number {
  return isPercent ? FOLIO_PERCENT_REASON_MAX : FOLIO_TEXT_MAX;
}

// ───────────────────────────── Dấu nội dung · kết cục lệnh ghi · dừng sau await ─────────────────────────────

/** Băm 53 bit (cyrb53) — đủ phân biệt nội dung lệnh trong một lần chờ; KHÔNG dùng cho bảo mật. */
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

/**
 * Dấu nội dung một lệnh (bỏ requestId VÀ expectedDate — ngày hệ thống đổi lúc bấm lại không làm mã chờ đổi; khoá sắp ổn định).
 * Dấu được GHI vào sessionStorage cùng lần chờ ⇒ lệnh mang dữ liệu khách (thông tin khách của bill) chỉ lưu BĂM (A-109).
 */
export function fingerprintOf(payload: object): string {
  const copy = { ...(payload as Record<string, unknown>) };
  delete copy['requestId'];
  delete copy['expectedDate'];
  return 'fp:' + hash53(JSON.stringify(Object.keys(copy).sort().map((k) => [k, copy[k] ?? null])));
}

export type OutcomeKind = 'ok' | 'dup' | 'state' | 'busy' | 'day' | 'dupRef' | 'field' | 'blocked' | 'other';

/** Phân loại phản hồi lệnh ghi: state / day ⇒ tải lại; dupRef ⇒ hỏi «Vẫn ghi»; field ⇒ lỗi dưới ô; còn lại giữ hộp + giá trị. */
export function outcomeKind(ok: boolean, code: string, field: string): OutcomeKind {
  if (ok) return code === FOLIO_CODES.Dup ? 'dup' : 'ok';
  if (code === FOLIO_CODES.State) return 'state';
  if (code === FOLIO_CODES.Busy) return 'busy';
  if (code === FOLIO_CODES.Day) return 'day';
  if (code === FOLIO_CODES.DuplicateRef) return 'dupRef';
  if (field) return 'field';
  return code ? 'blocked' : 'other';
}

/** Dừng sau mỗi await: màn đã huỷ, hộp «bỏ thay đổi» của lõi đang mở, hoặc khách sạn đổi giữa chừng (lessons #25). */
export function mustStop(destroyed: boolean, turnBefore: unknown, turnNow: unknown, unsavedDialogOpen: boolean): boolean {
  return destroyed || unsavedDialogOpen || turnBefore !== turnNow;
}

/** Tên thuộc tính BE (`Quantity`) ⇒ khoá ô form (`quantity`). */
export function fieldKey(serverField: string): string {
  return serverField === '' ? '' : serverField.charAt(0).toLowerCase() + serverField.slice(1);
}

// ───────────────────────────── Màn Folio (M1) ─────────────────────────────

/** Chu kỳ tự làm mới theo cỡ đơn (R-08-01-15): ≥ 20 phòng-đơn ⇒ 60 / 30 giây, còn lại 20 / 5 giây. */
export function refreshPlan(roomCount: number): { listMs: number; totalsMs: number } {
  const big = roomCount >= FOLIO_REFRESH.bigRooms;
  return { listMs: (big ? FOLIO_REFRESH.bigList : FOLIO_REFRESH.list) * 1000, totalsMs: (big ? FOLIO_REFRESH.bigTotals : FOLIO_REFRESH.totals) * 1000 };
}

/** Lần đọc theo chu kỳ ô tổng hợp có phải áp luôn thẻ Folio + bảng giao dịch không (đã đủ chu kỳ danh sách kể từ lần áp trước). */
export function listDue(nowMs: number, lastListMs: number, listMs: number): boolean {
  return nowMs - lastListMs >= listMs;
}

/** Tông số dư: > 0 đỏ (khách còn nợ), < 0 cam (khách thừa), = 0 xanh (R-08-01-12). */
export function balanceTone(balance: number): 'error' | 'warn' | 'success' {
  return balance > 0 ? 'error' : balance < 0 ? 'warn' : 'success';
}

/** Dải ngày hệ thống trễ chỉ hiện khi trễ từ 2 ngày (R-08-01-16). */
export function delayVisible(days: number | null | undefined): boolean {
  return (days ?? 0) >= 2;
}

export interface TabVm { page: number; kind: 'page' | 'new' | 'cancelled'; balance: number; count: number; hasInfo: boolean }

/**
 * Thẻ Trang hiển thị: trang ĐÃ có giao dịch hoặc đã có thông tin khách, MỘT thẻ «CHƯA TẠO» (trang trống nhỏ nhất, mở được hộp Thông tin khách — R-08-01-8) và thẻ HỦY (trang 100).
 * Máy chủ trả mọi trang 1..CF-08 (trang trống `count` 0) — FE không vẽ hàng chục thẻ rỗng.
 */
export function buildTabs(pages: readonly FolioPageTabDTO[]): TabVm[] {
  const sorted = [...pages].sort((a, b) => a.page - b.page);
  const tabs: TabVm[] = sorted.filter((p) => p.page !== FOLIO_CANCELLED_PAGE && (p.count > 0 || p.hasInfo)).map((p) => ({ ...p, kind: 'page' as const }));
  const fresh = sorted.find((p) => p.page !== FOLIO_CANCELLED_PAGE && p.count === 0 && !p.hasInfo);
  if (fresh) tabs.push({ ...fresh, kind: 'new' });
  const cancelled = sorted.find((p) => p.page === FOLIO_CANCELLED_PAGE);
  if (cancelled) tabs.push({ ...cancelled, kind: 'cancelled' });
  return tabs;
}

/** Trang chọn sẵn khi đổi Folio: trang có giao dịch đầu tiên, không có ⇒ trang 1. */
export function defaultPage(pages: readonly FolioPageTabDTO[]): number {
  const first = [...pages].sort((a, b) => a.page - b.page).find((p) => p.count > 0 && p.page !== FOLIO_CANCELLED_PAGE);
  return first?.page ?? 1;
}

/** Trang đích điền sẵn của hộp ghi: trang đang xem; trang HỦY (100) ⇒ trang 1 (không ghi được vào trang 100). */
export function postPageOf(page: number | null | undefined): number {
  return page && page !== FOLIO_CANCELLED_PAGE ? page : 1;
}

/** Khoá Folio của thẻ ⇒ giá trị `FolioReservationRoomId` của lệnh (thẻ MAIN = 0 ⇒ null). */
export function folioRoomIdOf(folioKey: number | null | undefined): number | null {
  return folioKey === null || folioKey === undefined || folioKey === 0 ? null : folioKey;
}

/** Dòng chọn được: máy chủ cho phép (`canSelect`) và không ở trang HỦY. */
export function rowSelectable(row: Pick<FolioTransactionDTO, 'canSelect' | 'page'>): boolean {
  return row.canSelect && row.page !== FOLIO_CANCELLED_PAGE;
}

/** Bật / tắt chọn một dòng: tối đa 200 (R-08-01-17); vượt ⇒ `overLimit` và giữ nguyên tập. */
export function toggleSelected(ids: readonly number[], row: Pick<FolioTransactionDTO, 'id' | 'canSelect' | 'page'>, on: boolean): { ids: number[]; overLimit: boolean } {
  if (!rowSelectable(row)) return { ids: [...ids], overLimit: false };
  const rest = ids.filter((x) => x !== row.id);
  if (!on) return { ids: rest, overLimit: false };
  if (rest.length >= FOLIO_MAX_SELECTED) return { ids: [...ids], overLimit: true };
  return { ids: [...rest, row.id], overLimit: false };
}

/** Chọn / bỏ chọn cả trang đang hiện (chỉ dòng chọn được; cắt ở 200). */
export function toggleAllSelected(rows: readonly FolioTransactionDTO[], on: boolean): { ids: number[]; overLimit: boolean } {
  if (!on) return { ids: [], overLimit: false };
  const all = rows.filter(rowSelectable).map((r) => r.id);
  return { ids: all.slice(0, FOLIO_MAX_SELECTED), overLimit: all.length > FOLIO_MAX_SELECTED };
}

/** Sau lần tải lại / làm mới tự động: giữ dòng đã chọn còn hiện và còn chọn được (không xoá lựa chọn khi làm mới — R-08-01-15). */
export function keepSelection(ids: readonly number[], rows: readonly FolioTransactionDTO[]): number[] {
  const alive = new Set(rows.filter(rowSelectable).map((r) => r.id));
  return ids.filter((id) => alive.has(id));
}

/** Dòng đang hiện ứng với các Id đã chọn (lessons #19: ghi / huỷ theo hàng ĐANG HIỆN, không theo Id nhớ từ bộ lọc). */
export function selectedRows(ids: readonly number[], rows: readonly FolioTransactionDTO[]): FolioTransactionDTO[] {
  const set = new Set(ids);
  return rows.filter((r) => set.has(r.id) && rowSelectable(r));
}

export interface ActionState { enabled: boolean; reasonKey: string | null }

const ENABLED: ActionState = { enabled: true, reasonKey: null };
const locked = (reasonKey: string): ActionState => ({ enabled: false, reasonKey });

/** Nút GHI (Thêm dịch vụ · đền bù · giảm giá · thanh toán…): khoá khi chưa chọn Folio, hoặc Folio đã đóng sổ (R-08-01-18). */
export function writeAction(card: Pick<FolioCardDTO, 'isClosed'> | null | undefined, hasRole: boolean): ActionState {
  if (!hasRole) return locked('folio.lock.noRole');
  if (!card) return locked('folio.lock.noFolio');
  return card.isClosed ? locked('folio.lock.closed') : ENABLED;
}

/** Mục menu cần chọn dòng (Huỷ giao dịch · Điều chỉnh một phần): Folio mở sổ + chọn 1–200 dòng cùng bill (bảng chỉ có MỘT bill nên đủ). */
export function selectionAction(card: Pick<FolioCardDTO, 'isClosed'> | null | undefined, count: number, hasRole: boolean): ActionState {
  const base = writeAction(card, hasRole);
  if (!base.enabled) return base;
  if (count === 0) return locked('folio.lock.noSelection');
  return count > FOLIO_MAX_SELECTED ? locked('folio.lock.tooMany') : ENABLED;
}

/** Điều chỉnh một phần chỉ cho giao dịch DOANH THU (Nature 0), chưa bị huỷ (R-08-02-26). */
export function adjustableRows(rows: readonly FolioTransactionDTO[]): boolean {
  return rows.length > 0 && rows.every((r) => r.nature === 0 && !r.isCancelled && r.page !== FOLIO_CANCELLED_PAGE);
}

/** Các kiểu điều chỉnh dùng được theo dòng đã chọn (D5): Số lượng · Sản phẩm = đúng MỘT dòng (BillType 0 / 1); Phần trăm · Số tiền = mọi dòng BillType 0. */
export function adjustModesFor(rows: readonly FolioTransactionDTO[]): FolioAdjustMode[] {
  if (!adjustableRows(rows)) return [];
  const modes: FolioAdjustMode[] = [];
  if (rows.length === 1 && rows[0].billType === 0) modes.push('quantity');
  if (rows.length === 1 && rows[0].billType === 1) modes.push('products');
  if (rows.every((r) => r.billType === 0)) modes.push('percent', 'amount');
  return FOLIO_ADJUST_MODES.filter((m) => modes.includes(m));
}

/** Tổng giá trị huỷ (R-08-04-9) = tổng `total` các dòng đã chọn. */
export function cancelTotal(rows: readonly FolioTransactionDTO[]): number {
  return rows.reduce((sum, r) => sum + r.total, 0);
}

/** Ô «Có trả hoặc nhận tiền mặt thật» CHỈ có ở dòng TIỀN MẶT thuộc ca đã chốt / chờ chốt (máy chủ báo `sourceShiftClosed` — R-08-04-18). */
export function needsRealCashFlag(row: Pick<FolioTransactionDTO, 'isCash' | 'sourceShiftClosed'>): boolean {
  return row.isCash && row.sourceShiftClosed === true;
}

// ───────────────────────────── Số dư trước / sau khi ghi ─────────────────────────────

/** Bill của (Folio, trang) trong ngữ cảnh ghi; chưa có giao dịch ⇒ số dư 0. */
export function billOf(bills: readonly FolioBillDTO[], folioRoomId: number | null, page: number | null): FolioBillDTO | null {
  return bills.find((b) => (b.folioReservationRoomId ?? null) === folioRoomId && b.page === page) ?? null;
}

/** Số dư bill hiện tại (0 khi bill chưa có giao dịch). */
export function billBalance(bills: readonly FolioBillDTO[], folioRoomId: number | null, page: number | null): number {
  return billOf(bills, folioRoomId, page)?.balance ?? 0;
}

/** Số có dấu ghi vào sổ: Hoàn tiền (+), Thanh toán · Đặt cọc · Công nợ (−) — máy chủ gán dấu (R-08-03-5). */
export function signedAmount(kind: FolioPaymentKind, amount: number): number {
  return kind === FOLIO_PAYMENT_KIND.Refund ? amount : -amount;
}

/** Lỗi trần theo bill (R-08-03-13, 16): hoàn tiền không vượt số khách đang thừa; công nợ không vượt số khách còn nợ. */
export function paymentCapIssue(kind: FolioPaymentKind, balance: number, amount: number): 'refundCap' | 'receivableCap' | null {
  const after = balance + signedAmount(kind, amount);
  if (kind === FOLIO_PAYMENT_KIND.Refund && after > 0) return 'refundCap';
  if (kind === FOLIO_PAYMENT_KIND.Receivable && after < 0) return 'receivableCap';
  return null;
}

/** Nút «Tính số dư về 0»: số tiền đưa bill về 0; không có số hợp lệ cho loại này ⇒ null. */
export function zeroBalanceAmount(kind: FolioPaymentKind, balance: number): number | null {
  if (kind === FOLIO_PAYMENT_KIND.Refund) return balance < 0 ? -balance : null;
  return balance > 0 ? balance : null;
}

/** Đền bù tối đa bằng số khách còn nợ của bill (R-08-02-39); bill không dư dương ⇒ trần 0. */
export function compensationCap(balance: number): number {
  return Math.max(balance, 0);
}

/** Cảnh báo MỀM của giảm giá: số giảm vượt số khách còn nợ (không khoá — R-08-02-45). */
export function discountExceedsDebt(amount: number | null, balance: number): boolean {
  return amount !== null && amount > 0 && balance > 0 && amount > balance;
}

/** Kiểu Phần trăm chỉ cho dịch vụ giảm giá `IsNET` (R-08-02-43). */
export function percentAllowed(service: Pick<FolioServiceOptionDTO, 'isNET'> | null | undefined): boolean {
  return !!service && service.isNET;
}

// ───────────────────────────── Thêm dịch vụ (M5) ─────────────────────────────

/** Dịch vụ bán theo sản phẩm (BillType 1): ẩn số lượng, hiện bảng sản phẩm. */
export function isProductService(service: Pick<FolioServiceOptionDTO, 'billType'> | null | undefined): boolean {
  return !!service && service.billType === 1;
}

/** Giá khác niêm yết ⇒ bắt buộc «Lý do sửa giá». */
export function priceReasonRequired(service: Pick<FolioServiceOptionDTO, 'price'> | null | undefined, price: number | null): boolean {
  return !!service && price !== null && price !== service.price;
}

/** Chiết khấu % và tiền loại trừ nhau: một ô khác 0 thì ô kia khoá. */
export function discountLock(rate: number | null, price: number | null): { rateLocked: boolean; priceLocked: boolean } {
  return { rateLocked: !!price && price !== 0, priceLocked: !!rate && rate !== 0 };
}

/** Dòng sản phẩm gửi đi: chỉ dòng số lượng > 0, GỘP dòng trùng ProductId (cộng số lượng, giữ giá dòng đầu) — máy chủ cộng dồn theo ProductId nên không gửi trùng (giá để máy chủ lấy giá sản phẩm khi null). */
export function productLines(lines: readonly { productId: number; quantity: number | null; price: number | null }[]): FolioProductLinePayload[] {
  const merged = new Map<number, FolioProductLinePayload>();
  for (const l of lines) {
    if ((l.quantity ?? 0) <= 0) continue;
    const known = merged.get(l.productId);
    if (known) known.quantity = Math.round((known.quantity + (l.quantity as number)) * 1000) / 1000;
    else merged.set(l.productId, { productId: l.productId, quantity: l.quantity as number, price: l.price });
  }
  return [...merged.values()];
}

/** Dòng sản phẩm của giao dịch gốc gộp theo ProductId (một sản phẩm có thể có nhiều dòng TransactionItem): số lượng gốc cộng dồn, giá dòng đầu. */
export function mergeItemsByProduct(items: readonly { productId: number; productName: string; quantity: number; price: number }[]): { productId: number; name: string; original: number; price: number }[] {
  const merged = new Map<number, { productId: number; name: string; original: number; price: number }>();
  for (const i of items) {
    const known = merged.get(i.productId);
    if (known) known.original = Math.round((known.original + i.quantity) * 1000) / 1000;
    else merged.set(i.productId, { productId: i.productId, name: i.productName, original: i.quantity, price: i.price });
  }
  return [...merged.values()];
}

/** Mã chặn của máy chủ có câu giải thích riêng ở FE (khoá i18n folio.code.MÃ) hay không; không có ⇒ null (dùng thông điệp máy chủ). */
export function blockedMessageKey(code: string): string | null {
  return code === FOLIO_CODES.AmountZero ? 'folio.code.AMOUNT_ZERO' : null;
}

/** Lỗi bảng sản phẩm: ít nhất một dòng > 0; số lượng tối đa 3 chữ số lẻ và không vượt trần CF-43. */
export function productsIssue(lines: readonly { quantity: number | null }[], maxQuantity: number): 'none' | 'scale' | 'max' | null {
  const qty = lines.map((l) => l.quantity ?? 0);
  if (qty.every((q) => q <= 0)) return 'none';
  if (qty.some((q) => scaleOf(q) > 3)) return 'scale';
  return qty.some((q) => q > maxQuantity) ? 'max' : null;
}

/** Dựng thân lệnh Thêm dịch vụ: LUÔN đủ trường; dịch vụ theo sản phẩm gửi bảng sản phẩm thay cho số lượng và giá. */
export function buildPostServicePayload(raw: Record<string, unknown>, reservationId: number, service: FolioServiceOptionDTO | null, lines: readonly { productId: number; quantity: number | null; price: number | null }[], expectedDate: string | null, requestId: string): PostServicePayload {
  const product = isProductService(service);
  return {
    reservationId,
    serviceId: numOrNull(raw['serviceId']),
    useReservationRoomId: roomIdOf(raw['useReservationRoomId']),
    folioReservationRoomId: roomIdOf(raw['folioReservationRoomId']),
    page: numOrNull(raw['page']),
    quantity: product ? null : numOrNull(raw['quantity']),
    price: product ? null : numOrNull(raw['price']),
    priceReason: priceReasonRequired(service, numOrNull(raw['price'])) ? cleanText(raw['priceReason']) : null,
    discountRate: numOrNull(raw['discountRate']),
    discountPrice: numOrNull(raw['discountPrice']),
    note: cleanText(raw['note']),
    products: product ? productLines(lines) : null,
    expectedDate,
    requestId,
  };
}

// ───────────────────────────── Thân lệnh các hộp còn lại ─────────────────────────────

/** Đọc giá trị ô số; không phải số hữu hạn thì null. */
export function numOrNull(value: unknown): number | null {
  return typeof value === 'number' && Number.isFinite(value) ? value : null;
}

/** Dựng thân lệnh Thanh toán / Đặt cọc / Hoàn tiền / Công nợ: LUÔN đủ trường, số tiền luôn dương (máy chủ gán dấu). */
export function buildPaymentPayload(raw: Record<string, unknown>, reservationId: number, kind: FolioPaymentKind, confirmDuplicateRef: boolean, expectedDate: string | null, requestId: string): PostPaymentPayload {
  return {
    reservationId, kind, serviceId: numOrNull(raw['serviceId']), folioReservationRoomId: roomIdOf(raw['folioReservationRoomId']), page: numOrNull(raw['page']),
    amount: numOrNull(raw['amount']), paymentRef: cleanText(raw['paymentRef']), note: cleanText(raw['note']), confirmDuplicateRef, expectedDate, requestId,
  };
}

/** Dựng thân lệnh Ghi đền bù: LUÔN đủ trường. */
export function buildCompensationPayload(raw: Record<string, unknown>, reservationId: number, expectedDate: string | null, requestId: string): PostCompensationPayload {
  return {
    reservationId, useReservationRoomId: roomIdOf(raw['useReservationRoomId']), folioReservationRoomId: roomIdOf(raw['folioReservationRoomId']), page: numOrNull(raw['page']),
    amount: numOrNull(raw['amount']), reason: cleanText(raw['reason']), expectedDate, requestId,
  };
}

/** Giảm giá: kiểu kia KHÔNG gửi (số tiền khi chọn Phần trăm và ngược lại — R-08-02-43). */
export function buildDiscountPayload(raw: Record<string, unknown>, reservationId: number, expectedDate: string | null, requestId: string): PostDiscountPayload {
  const isPercent = typeof raw['isPercent'] === 'boolean' ? (raw['isPercent'] as boolean) : null;
  return {
    reservationId, serviceId: numOrNull(raw['serviceId']), useReservationRoomId: roomIdOf(raw['useReservationRoomId']), folioReservationRoomId: roomIdOf(raw['folioReservationRoomId']),
    page: numOrNull(raw['page']), isPercent, amount: isPercent === true ? null : numOrNull(raw['amount']), percent: isPercent === true ? numOrNull(raw['percent']) : null,
    reason: cleanText(raw['reason']), expectedDate, requestId,
  };
}

/** Điều chỉnh: chỉ gửi giá trị của KIỂU đang chọn (các ô kia null — không gửi cờ theo kiểu cũ, lessons #20). */
export function buildAdjustPayload(raw: Record<string, unknown>, reservationId: number, ids: readonly number[], lines: readonly { productId: number; quantity: number | null; price: number | null }[], expectedDate: string | null, requestId: string): AdjustPartialPayload {
  const mode = typeof raw['mode'] === 'string' && (FOLIO_ADJUST_MODES as readonly string[]).includes(raw['mode'] as string) ? (raw['mode'] as FolioAdjustMode) : null;
  return {
    reservationId, transactionIds: [...ids], mode,
    quantity: mode === 'quantity' ? numOrNull(raw['quantity']) : null,
    percent: mode === 'percent' ? numOrNull(raw['percent']) : null,
    amount: mode === 'amount' ? numOrNull(raw['amount']) : null,
    products: mode === 'products' ? productLines(lines) : null,
    reason: cleanText(raw['reason']), expectedDate, requestId,
  };
}

/** Huỷ: cờ tiền mặt thật chỉ cho dòng tiền mặt đã gắn ca, mặc định Có (gửi tường minh cả hai giá trị). */
export function buildCancelPayload(reservationId: number, rows: readonly FolioTransactionDTO[], choices: Readonly<Record<number, boolean>>, reason: unknown, expectedDate: string | null, requestId: string): CancelTransactionPayload {
  return {
    reservationId, transactionIds: rows.map((r) => r.id), reason: cleanText(reason),
    realCash: rows.filter(needsRealCashFlag).map((r) => ({ transactionId: r.id, hasRealCash: choices[r.id] !== false })),
    expectedDate, requestId,
  };
}

/** Dựng thân lệnh Xoá thông tin khách của đơn (không mang RequestId — decisions #17). */
export function buildClearPayload(reservationId: number, reason: unknown): ClearPageInfoPayload {
  return { reservationId, reason: cleanText(reason) };
}

// ───────────────────────────── Thông tin khách của bill (M3) ─────────────────────────────

export const PAGE_INFO_MAX = { receiverName: 200, receiverAddress: 500, receiverTaxCode: 20, receiverPhone: 20, receiverEmail: 100, note: 500 } as const;

/** Mã số thuế không đủ 10 hoặc 13 chữ số ⇒ cảnh báo MỀM, vẫn lưu (R-08-01-22). Trống ⇒ không cảnh báo. */
export function taxCodeWarning(code: unknown): boolean {
  const text = cleanText(code);
  if (text === null) return false;
  const digits = text.replace(/\D/g, '');
  return !(digits.length === 10 || digits.length === 13);
}

/** Ô vượt độ dài (tên ô → true). */
export function pageInfoTooLong(raw: Record<string, unknown>): string[] {
  return (Object.keys(PAGE_INFO_MAX) as (keyof typeof PAGE_INFO_MAX)[]).filter((k) => (cleanText(raw[k])?.length ?? 0) > PAGE_INFO_MAX[k]);
}

/** Cả sáu ô trống ⇒ lưu = xoá dòng đã có / không tạo dòng (R-08-01-23). */
export function pageInfoAllBlank(raw: Record<string, unknown>): boolean {
  return (Object.keys(PAGE_INFO_MAX) as (keyof typeof PAGE_INFO_MAX)[]).every((k) => cleanText(raw[k]) === null);
}

/** Thân lệnh Lưu: `expectedUpdatedDate` = NGUYÊN CHUỖI `version` máy chủ trả lúc mở (trống khi bill chưa có dòng). */
export function buildPageInfoPayload(raw: Record<string, unknown>, reservationId: number, folioRoomId: number | null, page: number, version: string | null, requestId: string): SavePageInfoPayload {
  return {
    reservationId, folioReservationRoomId: folioRoomId, page,
    receiverName: cleanText(raw['receiverName']), receiverAddress: cleanText(raw['receiverAddress']), receiverTaxCode: cleanText(raw['receiverTaxCode']),
    receiverPhone: cleanText(raw['receiverPhone']), receiverEmail: cleanText(raw['receiverEmail']), note: cleanText(raw['note']), expectedUpdatedDate: version, requestId,
  };
}

/** Hộp Thông tin khách chỉ xem khi Folio đóng sổ (R-08-01-24) hoặc thiếu quyền Lưu. */
export function pageInfoReadOnly(dto: Pick<FolioPageInfoDTO, 'isReadOnly'> | null, hasRole: boolean): boolean {
  return !hasRole || dto === null || dto.isReadOnly;
}

// ───────────────────────────── Cấu hình Folio (M25) ─────────────────────────────

export interface SettingForm { maxPage: number | null; maxQuantity: number | null; allowManualHourPrice: boolean }

/** Đưa bản đọc cấu hình về dạng giá trị của form. */
export function settingFormOf(dto: Pick<FolioSettingDTO, 'maxPage' | 'maxQuantity' | 'allowManualHourPrice'>): SettingForm {
  return { maxPage: dto.maxPage, maxQuantity: dto.maxQuantity, allowManualHourPrice: dto.allowManualHourPrice };
}

/** Lỗi theo ô (câu khớp máy chủ — R-08-10-4…8): số trang nguyên 1–99; số lượng 1–9.999,999 tối đa 3 lẻ. */
export function settingIssues(form: SettingForm): Record<string, 'maxPage' | 'maxQuantity'> {
  const issues: Record<string, 'maxPage' | 'maxQuantity'> = {};
  if (typeof form.maxPage !== 'number' || !Number.isInteger(form.maxPage) || form.maxPage < 1 || form.maxPage > 99) issues['maxPage'] = 'maxPage';
  if (!isPositiveWithin(form.maxQuantity, 3, 9999.999) || (form.maxQuantity as number) < 1) issues['maxQuantity'] = 'maxQuantity';
  return issues;
}

/** Thân lệnh Lưu cấu hình: LUÔN đủ ba giá trị (lessons #13); `expectedUpdatedDate` = NGUYÊN CHUỖI `version`. */
export function buildSettingPayload(form: SettingForm, version: string | null, requestId: string): SaveSettingPayload {
  return { maxPage: form.maxPage, maxQuantity: form.maxQuantity, allowManualHourPrice: form.allowManualHourPrice, expectedUpdatedDate: version, requestId };
}

/** Ba giá trị y nguyên so với bản đã đọc ⇒ Lưu khoá (R-08-10-18). */
export function settingUnchanged(form: SettingForm, base: SettingForm): boolean {
  return form.maxPage === base.maxPage && form.maxQuantity === base.maxQuantity && form.allowManualHourPrice === base.allowManualHourPrice;
}

/** Gộp bản đọc lại: ô NGƯỜI DÙNG CHƯA CHẠM lấy giá trị mới của máy chủ, ô đã chạm giữ nguyên (lessons #20). */
export function mergeSetting(current: SettingForm, fresh: Pick<FolioSettingDTO, 'maxPage' | 'maxQuantity' | 'allowManualHourPrice'>, touched: ReadonlySet<string>): SettingForm {
  const server = settingFormOf(fresh);
  return {
    maxPage: touched.has('maxPage') ? current.maxPage : server.maxPage,
    maxQuantity: touched.has('maxQuantity') ? current.maxQuantity : server.maxQuantity,
    allowManualHourPrice: touched.has('allowManualHourPrice') ? current.allowManualHourPrice : server.allowManualHourPrice,
  };
}

// ───────────────────────────── Danh sách chọn đơn (route `folio`) ─────────────────────────────

/** Từ khoá tìm đơn: cắt khoảng trắng, từ 2 ký tự (cùng luật ô tìm của Đặt phòng — R-06-01-5); ngắn hơn ⇒ không gửi. */
export function checkKeyword(raw: string | null | undefined): { keyword: string | null; error: 'tooLong' | null } {
  const text = cleanText(raw);
  if (text === null) return { keyword: null, error: null };
  if (text.length > 100) return { keyword: null, error: 'tooLong' };
  return { keyword: text.length >= 2 ? text : null, error: null };
}

/** Khoá tham số tìm đơn phía Đặt phòng (ReservationSearchPagedCommand.Keyword). */
export const PICKER_KEYWORD_PARAM = 'keyword';

/** Giá trị ô chọn phòng-đơn / Folio ⇒ mã gửi đi: 0 (MAIN / «Cấp cả đơn») hoặc trống ⇒ null. */
export function roomIdOf(value: unknown): number | null {
  return typeof value === 'number' && Number.isFinite(value) && value > 0 ? value : null;
}

/** Giá trị ô ngày (Date hoặc chuỗi «yyyy-MM-dd…») ⇒ «yyyy-MM-dd» để lọc theo ngày hệ thống; không đọc được ⇒ null. */
export function toDateParam(value: unknown): string | null {
  if (value instanceof Date && !Number.isNaN(value.getTime())) {
    const p = (n: number) => String(n).padStart(2, '0');
    return `${value.getFullYear()}-${p(value.getMonth() + 1)}-${p(value.getDate())}`;
  }
  return typeof value === 'string' && /^\d{4}-\d{2}-\d{2}/.test(value) ? value.slice(0, 10) : null;
}

/** Khoảng ngày lọc hợp lệ: đủ hoặc trống cả hai; không đảo (R-08-01-10). */
export function rangeIssue(from: string | null, to: string | null): 'incomplete' | 'reversed' | null {
  if ((from === null) !== (to === null)) return 'incomplete';
  return from !== null && to !== null && to < from ? 'reversed' : null;
}
