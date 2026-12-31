// folio.util.ts — HÀM THUẦN của module Folio (#31 đợt 1; hàm đợt 2 ở folio.dot2.util.ts): số tiền / lý do khớp câu máy chủ, thân lệnh LUÔN đủ trường (lessons #13), dấu nội dung của lệnh (lessons #22),
// kết cục lệnh ghi, dừng sau await (lessons #25), điều kiện nút theo Folio / dòng chọn (R-08-01-18), số dư trước / sau khi ghi, gộp bản đọc lại tham số (lessons #20).
// KHÔNG Angular, KHÔNG gọi API. KHÔNG tính thuế phí ở FE: công thức là MỘT hàm duy nhất ở máy chủ (FolioMath.Compute — DEV CHỐT 5); FE chỉ hiện kết quả máy chủ trả.
import {
  CancelTransactionPayload, ClearPageInfoPayload, FOLIO_CANCELLED_PAGE, FOLIO_CODES, FOLIO_LIST_PLAIN_MAX, FOLIO_MAX_SELECTED, FOLIO_MONEY_MAX, FOLIO_PAYMENT_KIND,
  FOLIO_PERCENT_REASON_MAX, FOLIO_REFRESH, FOLIO_TEXT_MAX, FolioBillDTO, FolioCardDTO, FolioPageInfoDTO, FolioPageTabDTO, FolioPaymentKind, FolioProductLinePayload,
  FolioOverviewDTO, FolioServiceOptionDTO, FolioServiceType, FolioSettingDTO, FolioTransactionDTO, PostCompensationPayload, PostDiscountPayload, PostPaymentPayload, PostServicePayload, SavePageInfoPayload, SaveSettingPayload, FolioOrderSummaryDTO,
} from './folio.model';
import { formatMoneyVi } from '@core/utils/money.util';
import { fingerprintOf as commandFingerprint, classifyOutcome, type OutcomeRules } from '../../shared/write-command.util';
export { hash53, mustStop } from '../../shared/write-command.util';

// ───────────────────────────── Chữ và số ─────────────────────────────

/** «Tiền dịch vụ» của đơn trên dải đầu Folio: MỌI khoản tính cho khách (tiền phòng, phí huỷ, đền bù, dịch vụ còn lại đã trừ giảm giá) — dev 2026-12-11: không tách tiền phòng. */
export function orderCharges(o: Pick<FolioOverviewDTO, 'totalRoom' | 'totalCancelFee' | 'totalCompensation' | 'totalService'>): number {
  return o.totalRoom + o.totalCancelFee + o.totalCompensation + o.totalService;
}

/** Tiền VND MỘT kiểu «2.000.000» ở MỌI chỗ của module (vòng 4 R4-4 — thay `money()` chép tay và `Intl.NumberFormat`): helper tiền của lõi, số nguyên; trống ⇒ `empty` («—»). */
export function folioMoney(value: number | null | undefined, empty = '—'): string {
  return typeof value === 'number' && Number.isFinite(value) ? formatMoneyVi(value, { maxDecimals: 0 }) : empty;
}

/** Tiêu đề màn Folio «Folio · mã đơn · tên đặt phòng»: phần nào trống (đơn không đặt tên, đang nạp) thì bỏ luôn dấu ngăn của phần đó. */
export function folioMainTitle(o: Pick<FolioOverviewDTO, 'bookingReference' | 'bookingName'> | null | undefined, translate: (key: string) => string): string {
  return [translate('folio.title'), o?.bookingReference, o?.bookingName].map(cleanText).filter((x) => x !== null).join(' · ');
}

/** Số giữ số lẻ (số lượng, tỷ lệ, tiền của câu so sánh — tối đa 3 lẻ, dấu phẩy thập phân) — cùng helper tiền của lõi; trống ⇒ `empty`. */
export function folioNumber(value: number | null | undefined, empty = '—'): string {
  return typeof value === 'number' && Number.isFinite(value) ? formatMoneyVi(value, { maxDecimals: 3 }) : empty;
}

/** Tỷ lệ «10%» / «8,5%» (tối đa 3 số lẻ) — cùng kiểu cột tỷ lệ của bảng tóm tắt tiền; trống ⇒ `empty`. */
export function folioRate(value: number | null | undefined, empty = '—'): string {
  return typeof value === 'number' && Number.isFinite(value) ? `${formatMoneyVi(value, { maxDecimals: 3 })}%` : empty;
}

/** Giao dịch DỊCH VỤ (doanh thu, `Nature` 0 — tiền phòng, dịch vụ, giảm giá…), KHÔNG phải thanh toán / đặt cọc / thu chi khác (`Nature` 1). */
export function isServiceTx(row: Pick<FolioTransactionDTO, 'nature'>): boolean {
  return row.nature === 0;
}

/**
 * Hàng chân bảng giao dịch «Tiền DV (n dòng)» (dev 2026-12-25): CHỈ cộng các dòng DỊCH VỤ đang hiện. Cộng lẫn dòng thanh toán thì ô «Tổng» thành SỐ DƯ
 * (0 khi bill đã cân) và bị đọc nhầm là «khách dùng 0 đồng»; số dư của bill xem ở nhãn tab Trang.
 */
export function txServiceFooter(rows: readonly Pick<FolioTransactionDTO, 'nature' | 'totalDiscount' | 'total'>[]): { count: number; discount: number; total: number } {
  let count = 0;
  let discount = 0;
  let total = 0;
  for (const row of rows) {
    if (!isServiceTx(row)) continue;
    count += 1;
    discount += row.totalDiscount;
    total += row.total;
  }
  return { count, discount, total };
}

/**
 * Giá trị ô «Phí» / «Thuế» của bảng giao dịch (dev 2026-12-25: danh sách chỉ ghi PHẦN TRĂM cho đỡ rối, số tiền phí / thuế xem ở hộp chi tiết):
 * tỷ lệ của dòng dịch vụ; dòng thanh toán (hoặc tỷ lệ không đọc được) ⇒ null (ô trống).
 */
export function txRate(row: Pick<FolioTransactionDTO, 'nature'>, rate: number | null | undefined): number | null {
  return isServiceTx(row) && typeof rate === 'number' && Number.isFinite(rate) ? rate : null;
}

/** Chữ của ô «Phí» / «Thuế»: «8%» · «8,5%» · «0%» (0 là số liệu thật — dịch vụ không có phí); dòng thanh toán ⇒ null để bảng hiện dấu trống «—». */
export function txRateText(row: Pick<FolioTransactionDTO, 'nature'>, rate: number | null | undefined): string | null {
  const value = txRate(row, rate);
  return value === null ? null : folioRate(value);
}

/** Cột «Phòng» của một giao dịch: số phòng; có phòng phát sinh nhưng chưa gán số ⇒ `noRoom`; cấp cả đơn ⇒ null (màn hiện «—»). */
export function txRoomText(row: { roomCode?: string | null; useReservationRoomId?: number | null }, noRoom: string): string | null {
  return row.roomCode ?? (row.useReservationRoomId ? noRoom : null);
}

/** Nhãn phòng-đơn trong ô chọn: «{mã Folio} · {số phòng}»; chưa gán phòng ⇒ `noRoom` (khoá i18n `folio.card.noRoom` — vòng 4 R4-8, thay chữ cứng; `noRoomShort` chỉ cho ô bảng dưới tiêu đề «Phòng»). */
export function folioRoomName(r: { code: string; roomCode?: string | null }, noRoom: string): string {
  return `${r.code} · ${r.roomCode ?? noRoom}`;
}

/**
 * Nhãn Folio ĐÍCH ở ô chọn và câu xác nhận «Từ … → …» (dev 2026-12-24, S1b): tên đọc được như thẻ Folio — «P.105 · Folio 12», chưa gán phòng «Chưa gán phòng · Folio 12»,
 * sổ quỹ chung (khoá 0) «Sổ quỹ chung» (KHÔNG còn chữ «MAIN»). Dùng `folioSegments` để cùng một cách đặt tên với thẻ / tab của màn Folio.
 */
export function folioTargetName(r: Pick<FolioCardDTO, 'folioKey' | 'code' | 'roomCode'>, translate: (key: string, params?: object) => string): string {
  return folioSegments(r, r.folioKey, translate).join(' · ');
}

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

/**
 * Giá trị của ô tiền cho một LUẬT KIỂM (validator): chỉ đọc giá trị. Chuỗi bị từ chối ⇒ mô hình null và chính `ct-money` gắn `moneyInput` lên control, câu của nó hiện trước câu «bắt buộc» (lessons #18).
 * Luật kiểm KHÔNG đọc `control.errors`: trong validator đó là lỗi của lượt TRƯỚC, trả lại thì ô đỏ mãi dù người dùng đã sửa đúng (2026-12-09).
 */
export function moneyValueOf(value: unknown): number | null {
  return typeof value === 'number' && Number.isFinite(value) ? value : null;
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

/**
 * Dấu nội dung một lệnh (bỏ requestId VÀ expectedDate — ngày hệ thống đổi lúc bấm lại không làm mã chờ đổi; khoá sắp ổn định).
 * Dấu được GHI vào sessionStorage cùng lần chờ ⇒ lệnh mang dữ liệu khách (thông tin khách của bill) chỉ lưu BĂM (A-109).
 */
export function fingerprintOf(payload: object): string {
  return commandFingerprint(payload, ['expectedDate']);
}

export type OutcomeKind = 'ok' | 'dup' | 'state' | 'busy' | 'day' | 'dupRef' | 'field' | 'blocked' | 'other';

const OUTCOME_RULES: OutcomeRules<OutcomeKind> = {
  byCode: { [FOLIO_CODES.State]: 'state', [FOLIO_CODES.Busy]: 'busy', [FOLIO_CODES.Day]: 'day', [FOLIO_CODES.DuplicateRef]: 'dupRef' },
  field: 'field', coded: 'blocked', uncoded: 'other',
};

/** Phân loại phản hồi lệnh ghi: state / day ⇒ tải lại; dupRef ⇒ hỏi «Vẫn ghi»; field ⇒ lỗi dưới ô; còn lại giữ hộp + giá trị. */
export function outcomeKind(ok: boolean, code: string, field: string): OutcomeKind {
  return classifyOutcome(OUTCOME_RULES, ok, code === FOLIO_CODES.Dup, code, field);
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

/** Tông số dư (R-08-01-12) — hàm dùng chung của mọi màn (A-237). */
export { balanceTone } from '../../shared/balance-tone.util';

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

/** Trang chọn sẵn khi mở / đổi Folio: trang đầu tiên CÒN NỢ (dev 2026-12-31), không trang nào nợ ⇒ trang có giao dịch đầu tiên, không có ⇒ trang 1. */
export function defaultPage(pages: readonly FolioPageTabDTO[]): number {
  const live = [...pages].sort((a, b) => a.page - b.page).filter((p) => p.count > 0 && p.page !== FOLIO_CANCELLED_PAGE);
  return (live.find((p) => p.balance > 0) ?? live[0])?.page ?? 1;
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

/**
 * Nút MỞ MENU «Ghi khác ▾» / «Thu chi khác ▾» (R-08-01-18 a, A-259): khoá khi mọi mục bên trong đều khoá. Folio đang xem đã đóng sổ mà đơn còn Folio mở thì việc CẤP ĐƠN trong menu
 * («Ghi theo số phòng», «Thanh toán các bill») vẫn làm được ⇒ menu mở, từng mục theo Folio tự khoá kèm lý do. `orderWork` = có quyền một việc cấp đơn như vậy VÀ đơn còn Folio chưa đóng.
 */
export function menuAction(card: Pick<FolioCardDTO, 'isClosed'> | null | undefined, orderWork: boolean): ActionState {
  return card?.isClosed && orderWork ? ENABLED : writeAction(card, true);
}

/** Nút GHI vào bill đang xem (vòng 4 R4-1, ui-design v2.3 #6): bill Đã huỷ (trang 100) chỉ để xem ⇒ khoá kèm lý do; trang khác giữ NGUYÊN trạng thái của `writeAction`. */
export function billWriteAction(base: ActionState, page: number | null | undefined): ActionState {
  return base.enabled && page === FOLIO_CANCELLED_PAGE ? locked('folio.lock.cancelledPage') : base;
}

/** Mục menu cần chọn dòng (Huỷ giao dịch · Điều chỉnh một phần): Folio mở sổ + chọn 1–200 dòng cùng bill (bảng chỉ có MỘT bill nên đủ). */
export function selectionAction(card: Pick<FolioCardDTO, 'isClosed'> | null | undefined, count: number, hasRole: boolean): ActionState {
  const base = writeAction(card, hasRole);
  if (!base.enabled) return base;
  if (count === 0) return locked('folio.lock.noSelection');
  return count > FOLIO_MAX_SELECTED ? locked('folio.lock.tooMany') : ENABLED;
}

/**
 * «Huỷ giao dịch» trên tập dòng đã chọn: như `selectionAction`, trừ Folio đã đóng sổ vẫn MỞ khi mọi dòng đã chọn được máy chủ đánh dấu huỷ được lúc đóng sổ —
 * phí huỷ của phòng-đơn Cancel / NoShow trong ngày, huỷ để hoàn tác (R-08-01-18 b, R-08-04-8). Còn dòng đã chọn không nằm trong `rows` thì không mở.
 */
export function cancelAction(card: Pick<FolioCardDTO, 'isClosed'> | null | undefined, rows: readonly Pick<FolioTransactionDTO, 'canCancelWhenClosed'>[], count: number, hasRole: boolean): ActionState {
  const excepted = !!card?.isClosed && count > 0 && rows.length === count && rows.every((r) => !!r.canCancelWhenClosed);
  return selectionAction(excepted ? { isClosed: false } : card, count, hasRole);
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

/** Trần hoàn tiền của bill do MÁY CHỦ trả (`refundableMax`, A-232 · R-08-03-13): min(số khách đang thừa, tiền thật đã thu ròng). Bill chưa có giao dịch ⇒ 0. KHÔNG tính từ số dư. */
export function billRefundableMax(bills: readonly FolioBillDTO[], folioRoomId: number | null, page: number | null): number {
  return billOf(bills, folioRoomId, page)?.refundableMax ?? 0;
}

/** Số có dấu ghi vào sổ: Hoàn tiền (+), Thanh toán · Đặt cọc · Công nợ (−) — máy chủ gán dấu (R-08-03-5). */
export function signedAmount(kind: FolioPaymentKind, amount: number): number {
  return kind === FOLIO_PAYMENT_KIND.Refund ? amount : -amount;
}

/**
 * Lỗi trần theo bill (R-08-03-13, 16), hai câu KHÁC nhau như máy chủ: Hoàn tiền vượt số khách đang thừa của bill ⇒ `refundOverSurplus` («Hoàn tiền vượt số khách đang thừa [X]»); không vượt số thừa nhưng vượt TRẦN HOÀN do máy chủ trả
 * (`refundableMax` = min(số khách đang thừa, tiền thật đã thu ròng — A-232, UI-08-03-3)) ⇒ `refundCap` («…vượt số tiền thật đã thu của bill: chỉ hoàn được tối đa [M]»); công nợ không vượt số khách còn nợ ⇒ `receivableCap`;
 * thanh toán · đặt cọc không trần. `refundableMax` BẮT BUỘC — giao diện không tự tính trần từ số dư.
 */
export function paymentCapIssue(kind: FolioPaymentKind, balance: number, amount: number, refundableMax: number): 'refundOverSurplus' | 'refundCap' | 'receivableCap' | null {
  if (kind === FOLIO_PAYMENT_KIND.Refund) {
    if (amount > Math.max(-balance, 0)) return 'refundOverSurplus';
    return amount > refundableMax ? 'refundCap' : null;
  }
  if (kind === FOLIO_PAYMENT_KIND.Receivable && balance + signedAmount(kind, amount) < 0) return 'receivableCap';
  return null;
}

/** Nút «Tính số dư về 0»: Thanh toán · Công nợ điền số khách còn nợ; Hoàn tiền điền TRẦN HOÀN của máy chủ (`refundableMax` BẮT BUỘC, A-232) khi > 0, ngược lại null (nút tắt); không có số hợp lệ ⇒ null. */
export function zeroBalanceAmount(kind: FolioPaymentKind, balance: number, refundableMax: number): number | null {
  if (kind === FOLIO_PAYMENT_KIND.Refund) return refundableMax > 0 ? refundableMax : null;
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
export function mergeItemsByProduct(items: readonly { productId: number; productName: string; quantity: number; price: number; remainingQuantity?: number | null }[]): { productId: number; name: string; original: number; price: number; remaining: number }[] {
  const merged = new Map<number, { productId: number; name: string; original: number; price: number; remaining: number | null }>();
  for (const i of items) {
    const known = merged.get(i.productId);
    if (known) known.original = Math.round((known.original + i.quantity) * 1000) / 1000;
    else merged.set(i.productId, { productId: i.productId, name: i.productName, original: i.quantity, price: i.price, remaining: typeof i.remainingQuantity === 'number' ? i.remainingQuantity : null });
  }
  // Số lượng CÒN LẠI theo sản phẩm do máy chủ tính (đã trừ các lần điều chỉnh trước — A-111 · 6a); thiếu ⇒ số gốc (máy chủ vẫn kiểm).
  return [...merged.values()].map((m) => ({ productId: m.productId, name: m.name, original: m.original, price: m.price, remaining: m.remaining ?? m.original }));
}

/**
 * Mã chặn của máy chủ có câu giải thích CỐ ĐỊNH riêng ở FE (khoá i18n folio.code.MÃ) hay không; không có ⇒ null (dùng thông điệp máy chủ).
 * `DEBT_NEGATIVE_AFTER_CANCEL` (R-08-04-46 / R-08-11-54) CỐ Ý không có khoá: câu của máy chủ mang SỐ TIỀN công nợ âm của TỪNG dòng («… âm 30.000, đảo phiếu thu …»),
 * câu cố định ở FE làm mất số này (review độc lập 2026-12-24, R3a) ⇒ luôn dùng câu máy chủ qua `humanizeTxRefs`.
 */
export function blockedMessageKey(code: string): string | null {
  if (code === FOLIO_CODES.AdjustmentPair) return 'folio.code.ADJUSTMENT_PAIR';
  // Kiểm công nợ đối tác khi huỷ Receivable (R-08-11-39): máy chủ nối «Giao dịch {Id}: …» cho từng dòng; FE nói bằng TÊN dòng (dev 2026-12-24, S1c).
  return code === FOLIO_CODES.ReceivableAllocated ? 'folio.code.RECEIVABLE_ALLOCATED' : null;
}

/** Cắt thông điệp vướng của máy chủ thành từng câu (máy chủ nối nhiều câu bằng «; »); câu trống bị bỏ. */
export function blockedSentences(message: string): string[] {
  return message.split(';').map((s) => s.trim()).filter((s) => s !== '');
}

/**
 * Mọi câu vướng của thông điệp là CÙNG MỘT loại? So từng câu sau khi bỏ «Giao dịch {id}: » đầu câu và che mọi số (Id, số tiền): các dòng cùng mã chỉ khác Id / số tiền.
 * Máy chủ chỉ báo MỘT mã (mã của khối đầu) cho cả lệnh, nên FE chỉ biết các khối khác mã nhau qua chữ của câu. Không có câu nào ⇒ `false`.
 */
export function sameBlockedKind(message: string): boolean {
  const kinds = blockedSentences(message).map((s) => s.replace(/^Giao dịch \d+:\s*/, '').replace(/\d[\d.,]*/g, '#'));
  return kinds.length > 0 && kinds.every((k) => k === kinds[0]);
}

/**
 * Câu báo khi máy chủ TỪ CHỐI cả lệnh huỷ / chuyển vì có dòng vướng (GATE-07), không Id trên chữ chính (dev 2026-12-24, S1c):
 * - mọi khối CÙNG loại và loại đó có câu riêng ở FE (`blockedMessageKey`) ⇒ câu riêng kèm TÊN các dòng vướng;
 * - khối LẪN loại (mã đầu chỉ là mã của MỘT khối) hoặc loại không có câu riêng (vd công nợ âm — câu máy chủ có số tiền) ⇒ MỖI dòng giữ câu máy chủ của chính nó, «Giao dịch {id}» đổi thành tên dòng.
 * Trả chuỗi trống khi máy chủ không gửi chữ nào (nơi gọi dùng câu chung).
 * @param labelOf tên đọc được của dòng theo Id (null ⇒ không biết dòng đó). @param translate bộ dịch khoá i18n.
 */
export function blockedNote(
  code: string, message: string, blockedIds: readonly number[], labelOf: (id: number) => string | null, translate: (key: string, params?: object) => string,
): string {
  const key = blockedMessageKey(code);
  const rows = blockedRowsText(blockedIds, labelOf);
  // Câu riêng của mã Receivable cần tên dòng ({{rows}}); không có tên nào ⇒ giữ câu máy chủ còn hơn «Không huỷ được : …».
  const needsRows = code === FOLIO_CODES.ReceivableAllocated;
  if (key && sameBlockedKind(message) && (!needsRows || rows !== '')) return translate(key, { rows });
  return humanizeTxRefs(message, labelOf);
}

/**
 * Tên đọc được của MỘT giao dịch ở câu báo và ô nguồn: «Minibar · 12/12/2026 · 50.000» — dịch vụ · ngày hệ thống · thành tiền (thay «48210 · Minibar (50.000)», dev 2026-12-24, S1b).
 * Id giao dịch KHÔNG lên chữ chính của màn.
 */
export function txLabel(row: Pick<FolioTransactionDTO, 'serviceName' | 'dateSystem' | 'total'> | null | undefined): string {
  return row ? `${row.serviceName} · ${folioDate(row.dateSystem)} · ${folioMoney(row.total)}` : '';
}

/**
 * Thông điệp máy chủ có «Giao dịch 48210:» ⇒ thay số Id bằng tên đọc được của dòng (`labelOf` trả null khi không biết dòng đó ⇒ giữ nguyên chữ máy chủ).
 * Chỉ động vào cụm «Giao dịch {số}» đứng đầu câu hoặc sau «; » (máy chủ nối nhiều dòng bằng «; »).
 */
export function humanizeTxRefs(message: string, labelOf: (id: number) => string | null): string {
  return message.replace(/(^|; )Giao dịch (\d+)(:?)/g, (whole, lead: string, id: string, colon: string) => {
    const label = labelOf(Number(id));
    return label ? `${lead}${label}${colon}` : whole;
  });
}

/** Danh sách tên các dòng vướng (`blockedIds`) để đưa vào câu giải thích theo mã; dòng không biết tên bị bỏ. */
export function blockedRowsText(ids: readonly number[], labelOf: (id: number) => string | null): string {
  return ids.map((id) => labelOf(id)).filter((x): x is string => !!x).join('; ');
}

/** Số hiện ở hộp xác nhận GHI TIỀN: đúng SỐ NGƯỜI GÕ (dương) — dấu âm / dương chỉ nằm ở sổ giao dịch (dev 2026-12-24, D1a). Nhận số có dấu vẫn trả số dương. */
export function typedAmountText(amount: number | null | undefined): string {
  return typeof amount === 'number' && Number.isFinite(amount) ? folioMoney(Math.abs(amount)) : '—';
}

/**
 * Số hiện ở hộp xác nhận GIẢM GIÁ (D1a, dev 2026-12-24 Q1): kiểu Số tiền ⇒ SỐ NGƯỜI GÕ, luôn dương («50.000»); kiểu Phần trăm ⇒ phần trăm người gõ («10%») kèm số tiền máy chủ đã tính
 * nếu có («10% (50.000)»). Dấu âm của sổ (giảm giá ghi âm) KHÔNG hiện ở câu hỏi. Chưa gõ ⇒ «—».
 * @param previewTotal «Tổng» máy chủ tính ở khối tiền (giảm giá ghi âm); null khi chưa có / đang tính lại.
 */
export function discountTypedText(isPercent: boolean, amount: number | null | undefined, percent: number | null | undefined, previewTotal: number | null | undefined): string {
  if (!isPercent) return typedAmountText(amount);
  if (typeof percent !== 'number' || !Number.isFinite(percent)) return '—';
  const rate = folioRate(Math.abs(percent));
  return typeof previewTotal === 'number' && Number.isFinite(previewTotal) ? `${rate} (${typedAmountText(previewTotal)})` : rate;
}

/** Khoá i18n của ĐỘNG TỪ theo loại giao dịch thanh toán ở hộp xác nhận: Thu · Đặt cọc · Hoàn · Ghi công nợ (D1a). */
export function paymentVerbKey(kind: FolioPaymentKind): string {
  return `folio.write.verb.payment.${kind}`;
}

/** Tên phương thức ở ô chọn: phương thức tiền mặt gắn hậu tố «(Tiền mặt)» CHỈ khi tên chưa chứa chữ đó (tránh «Tiền mặt (Tiền mặt)», dev 2026-12-24, S11). So không phân biệt hoa thường. */
export function methodLabel(name: string, isCash: boolean, cashWord: string): string {
  return isCash && !name.toLocaleLowerCase('vi').includes(cashWord.toLocaleLowerCase('vi')) ? `${name} (${cashWord})` : name;
}

/** Khoá i18n của «Loại liên kết» của giao dịch (`EReferentType`, enums.md): 0 Cancel · 1 CreateCancel · 2 Edit · 3 Replace · 4 Split; trống / lạ ⇒ null (dòng ẩn). */
export function referentTypeKey(type: number | null | undefined): string | null {
  return typeof type === 'number' && type >= 0 && type <= 4 && Number.isInteger(type) ? `folio.detail.referent.${type}` : null;
}

/**
 * Nhãn nút mở giao dịch LIÊN KẾT theo loại liên kết của giao dịch đang xem (D «Mở dòng đảo / Mở giao dịch gốc»): đã huỷ (0) ⇒ dòng đảo; dòng đảo (1) / dòng điều chỉnh (2) ⇒ giao dịch gốc;
 * gốc có dòng điều chỉnh (trống) ⇒ dòng điều chỉnh; còn lại ⇒ giao dịch liên quan. Trả khoá `folio.detail.open.*`.
 */
export function relatedOpenKey(referentType: number | null | undefined): string {
  switch (referentType) {
    case 0: return 'folio.detail.open.reversal';
    case 1:
    case 2: return 'folio.detail.open.original';
    case null:
    case undefined: return 'folio.detail.open.adjustment';
    default: return 'folio.detail.open.related';
  }
}

/** Lỗi bảng sản phẩm: ít nhất một dòng > 0; số lượng tối đa 3 chữ số lẻ và không vượt trần CF-43. */
export function productsIssue(lines: readonly { quantity: number | null }[], maxQuantity: number): 'none' | 'scale' | 'max' | null {
  const qty = lines.map((l) => l.quantity ?? 0);
  if (qty.every((q) => q <= 0)) return 'none';
  if (qty.some((q) => scaleOf(q) > 3)) return 'scale';
  return qty.some((q) => q > maxQuantity) ? 'max' : null;
}

/** Lỗi của MỘT ô số lượng món (trống / 0 = không chọn): âm hoặc quá 3 chữ số lẻ, vượt trần CF-43 của khách sạn — cùng luật máy chủ, câu hiện dưới đúng ô. */
export function productQuantityError(value: unknown, maxQuantity: number): { quantity: { messageKey: string; params?: { max: string } } } | null {
  if (typeof value !== 'number' || !Number.isFinite(value)) return null;
  if (value < 0 || scaleOf(value) > 3) return { quantity: { messageKey: 'folio.err.products.scale' } };
  return value > maxQuantity ? { quantity: { messageKey: 'folio.post.products.max', params: { max: folioNumber(maxQuantity) } } } : null;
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

/** Giá trị của ô «Trả cho phòng» (R-08-03-41): mã phòng-đơn (chữ), `DUE_ROOMS` hoặc `NONE`. */
export const PAY_FOR = { Room: 'ROOM', DueRooms: 'DUE_ROOMS', None: 'NONE' } as const;

/** Giá trị ô ⇒ hai trường của thân lệnh; ô trống (đơn không có phòng) ⇒ để máy chủ giữ cách cũ. */
export function payForPayload(value: unknown): { payFor: string | null; payForRoomId: number | null } {
  if (value === PAY_FOR.DueRooms || value === PAY_FOR.None) return { payFor: value, payForRoomId: null };
  const id = typeof value === 'string' && /^\d+$/.test(value) ? Number(value) : 0;
  return id > 0 ? { payFor: PAY_FOR.Room, payForRoomId: id } : { payFor: null, payForRoomId: null };
}

/** Dựng thân lệnh Thanh toán / Đặt cọc / Hoàn tiền / Công nợ: LUÔN đủ trường, số tiền luôn dương (máy chủ gán dấu). */
export function buildPaymentPayload(raw: Record<string, unknown>, reservationId: number, kind: FolioPaymentKind, confirmDuplicateRef: boolean, expectedDate: string | null, requestId: string): PostPaymentPayload {
  return {
    reservationId, kind, serviceId: numOrNull(raw['serviceId']), folioReservationRoomId: roomIdOf(raw['folioReservationRoomId']), page: numOrNull(raw['page']),
    amount: numOrNull(raw['amount']), paymentRef: cleanText(raw['paymentRef']), note: cleanText(raw['note']), confirmDuplicateRef, expectedDate, requestId, ...payForPayload(raw['payFor']),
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

/** Chip lọc nhanh của màn chọn đơn = lối tắt của Đặt phòng (`shortcut`), theo thứ tự vẽ: 3 «Đang ở» · 2 «Đi hôm nay» · 5 «Còn nợ» (dev 2026-12-08 / 09). */
export const PICKER_SHORTCUT_PARAM = 'shortcut';
export const PICKER_SHORTCUT_IDS: readonly number[] = [3, 2, 5];

/**
 * `Reservation/Count` trả đủ NĂM lối tắt; hàng chip của lõi vẽ chip tạm (nhãn = mã số) cho mọi mã ngoài danh mục ⇒ chỉ giữ dòng tổng (`status` null) và các lối tắt của màn.
 * Giữ nguyên vỏ phản hồi; phản hồi không có danh sách thì trả y nguyên.
 */
export function pickerCounts<T>(res: T): T {
  const rows = (res as { data?: unknown } | null | undefined)?.data;
  if (!Array.isArray(rows)) return res;
  return { ...res, data: rows.filter((row: { status?: number | null }) => row.status === null || row.status === undefined || PICKER_SHORTCUT_IDS.includes(row.status)) };
}

/** Các ô TÌM CHỮ của màn chọn đơn (tên tham số của `Reservation/SearchPaged`) kèm số ký tự tối thiểu máy chủ nhận. */
export const PICKER_TEXT_PARAMS: Readonly<Record<string, number>> = { roomCode: 2, bookingName: 2, [PICKER_KEYWORD_PARAM]: 2, ordererPhone: 1, bookingReference: 1 };

/**
 * Tham số gửi đi của màn chọn đơn: ô chữ chưa đủ ký tự thì không gửi (chữ vẫn nằm trong ô); đang tìm chữ thì tìm trong TẤT CẢ đơn — bỏ `shortcut` (chip giữ nguyên trên màn).
 * Ô chọn và khoảng ngày vẫn kết hợp với chip. `skipped` = đã bỏ một lựa chọn chip đang bật.
 */
export function pickerQuery(params: Record<string, unknown>): { query: Record<string, unknown>; skipped: boolean } {
  const query = { ...params };
  let searching = false;
  for (const [key, min] of Object.entries(PICKER_TEXT_PARAMS)) {
    if (String(query[key] ?? '').trim().length >= min) searching = true;
    else delete query[key];
  }
  if (!searching || !query[PICKER_SHORTCUT_PARAM]) return { query, skipped: false };
  delete query[PICKER_SHORTCUT_PARAM];
  return { query, skipped: true };
}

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

// ───────────────────────────── Trình bày M1 v2 (ui-design.md «v2.3», 2026-12-06) ─────────────────────────────

/** Ngày «dd/MM/yyyy» từ chuỗi ngày của máy chủ / Date (ngày hệ thống, ngày giao dịch — H5); trống / không đọc được ⇒ «—». */
export function folioDate(value: string | Date | null | undefined): string {
  // Chuỗi có phần ngày «yyyy-MM-dd…» ⇒ đọc thẳng phần ngày (ngày hệ thống là NGÀY, không đổi theo múi giờ của trình duyệt — `new Date('2026-11-30')` là nửa đêm UTC).
  const ymd = typeof value === 'string' ? /^(\d{4})-(\d{2})-(\d{2})/.exec(value) : null;
  if (ymd) return `${ymd[3]}/${ymd[2]}/${ymd[1]}`;
  const d = value instanceof Date ? value : typeof value === 'string' && value ? new Date(value) : null;
  if (!d || Number.isNaN(d.getTime())) return '—';
  const p = (n: number) => String(n).padStart(2, '0');
  return `${p(d.getDate())}/${p(d.getMonth() + 1)}/${d.getFullYear()}`;
}

/** Thời điểm «dd/MM/yyyy HH:mm:ss» (thời điểm ghi — giờ thật; H5); trống / không đọc được ⇒ «—». */
export function folioDateTime(value: string | Date | null | undefined): string {
  const d = value instanceof Date ? value : typeof value === 'string' && value ? new Date(value) : null;
  if (!d || Number.isNaN(d.getTime())) return '—';
  const p = (n: number) => String(n).padStart(2, '0');
  return `${folioDate(d)} ${p(d.getHours())}:${p(d.getMinutes())}:${p(d.getSeconds())}`;
}

/** Nghĩa CHỮ của số dư (màu không phải kênh duy nhất — P8): > 0 khách còn nợ · < 0 khách thừa · = 0 đã cân (cùng dấu với `balanceTone`). */
export function balanceState(balance: number): 'due' | 'credit' | 'even' {
  return balance > 0 ? 'due' : balance < 0 ? 'credit' : 'even';
}

/** Chip dư nợ CHỌN MỘT của danh sách Folio (v2.3 #3). */
export type FolioBalanceChip = 'all' | 'due' | 'credit' | 'even';

/** Ba ô form `showZero / showNegative / showPositive` (giữ tên = tham số BE) theo chip: «Tất cả» = cả ba true, chip khác = chỉ ô đó true. */
export function balanceChipFlags(chip: FolioBalanceChip): { showZero: boolean; showNegative: boolean; showPositive: boolean } {
  return { showZero: chip === 'all' || chip === 'even', showNegative: chip === 'all' || chip === 'credit', showPositive: chip === 'all' || chip === 'due' };
}

/** Chip đang sáng theo ba ô form; tổ hợp không ứng với chip nào (chỉ có khi nạp dữ liệu cũ) ⇒ «Tất cả». */
export function balanceChipOf(flags: { showZero: unknown; showNegative: unknown; showPositive: unknown }): FolioBalanceChip {
  const z = flags.showZero !== false;
  const n = flags.showNegative !== false;
  const p = flags.showPositive !== false;
  if (p && !n && !z) return 'due';
  if (n && !p && !z) return 'credit';
  if (z && !p && !n) return 'even';
  return 'all';
}

/** Tông pill trạng thái phòng-đơn trên thẻ Folio (0 không đến · 1 đã đặt · 2 huỷ · 3 đang ở · 4 đã trả); không rõ ⇒ trung tính (chuỗi rỗng). */
export function roomStatusTone(status: number | null | undefined): string {
  switch (status) {
    case 1: return 'g-status--info';
    case 3: return 'g-status--success';
    case 0: return 'g-status--warn';
    case 2: return 'g-status--error';
    default: return '';
  }
}

/**
 * Ô tìm · ô trạng thái · chip dư nợ của cột Folio có cần hiện không (A-259): đơn có nhiều Folio hơn số nhìn thấy ngay một lượt; hoặc đang lọc dở — ẩn lúc đó thì người dùng không còn chỗ bỏ lọc.
 * `total` = số Folio của cả đơn (bộ đếm của chip, không phụ thuộc bộ lọc).
 */
export function listToolsNeeded(total: number, raw: { search?: unknown; roomStatus?: unknown; showZero?: unknown; showNegative?: unknown; showPositive?: unknown }, allValue: number): boolean {
  const statusSet = raw.roomStatus !== null && raw.roomStatus !== undefined && raw.roomStatus !== '' && raw.roomStatus !== allValue;
  const chip = balanceChipOf({ showZero: raw.showZero, showNegative: raw.showNegative, showPositive: raw.showPositive });
  return total > FOLIO_LIST_PLAIN_MAX || cleanText(raw.search) !== null || statusSet || chip !== 'all';
}

/** Bảng giao dịch đang lọc (ít nhất một trong bốn ô khác «Tất cả» / trống) — quyết định «Xoá lọc» và câu rỗng (v2.3 #7, #8). */
export function txFilterActive(raw: { useReservationRoomId?: unknown; serviceId?: unknown; dateFrom?: unknown; dateTo?: unknown }, allValue: number): boolean {
  const set = (v: unknown) => v !== null && v !== undefined && v !== '' && v !== allValue;
  return set(raw.useReservationRoomId) || set(raw.serviceId) || set(raw.dateFrom) || set(raw.dateTo);
}

// ───────────────────────────── Đích ghi · điền sẵn của hộp ghi (bản mẫu chốt, dev 2026-12-08) ─────────────────────────────

export interface WriteTarget { folioKey: number; page: number; autoMoved: boolean }

/** Đích của hộp Thêm dịch vụ (R-08-02-9; hộp thu chi qua `paymentTargetOf`): Folio + trang ĐANG XEM; `AutoMoveToMain` bật ⇒ sổ quỹ chung (khoá 0), giữ trang; đang xem trang HỦY hoặc trang vượt CF-08 ⇒ trang 1. */
export function writeTargetOf(viewedKey: number | null | undefined, page: number | null | undefined, autoMoveToMain: boolean | null | undefined, maxPage?: number | null): WriteTarget {
  const viewed = viewedKey ?? 0;
  const bill = postPageOf(page);
  return { folioKey: autoMoveToMain ? 0 : viewed, page: maxPage && bill > maxPage ? 1 : bill, autoMoved: !!autoMoveToMain && viewed !== 0 };
}

/**
 * Đích của hộp thu chi (dev 2026-12-08): Thanh toán · Hoàn tiền · Công nợ ghi vào CHÍNH bill đang xem khi bill đó còn số dư, kể cả đang bật `AutoMoveToMain`;
 * bill đã cân, và Đặt cọc, đi theo `writeTargetOf`. Hộp chốt kết quả một lần lúc mở. `shownBalance` = số dư màn Folio đang hiện lúc bấm: máy khác vừa thu xong thì hộp vẫn ở bill người dùng thấy còn nợ, không lặng lẽ sang sổ quỹ chung.
 */
export function paymentTargetOf(kind: FolioPaymentKind, viewedKey: number | null | undefined, page: number | null | undefined, autoMoveToMain: boolean | null | undefined, bills: readonly FolioBillDTO[], maxPage?: number | null, shownBalance?: number | null): WriteTarget {
  const viewed = writeTargetOf(viewedKey, page, false, maxPage);
  const stays = kind !== FOLIO_PAYMENT_KIND.Deposit && (!!shownBalance || billBalance(bills, roomIdOf(viewed.folioKey), viewed.page) !== 0);
  return stays ? viewed : writeTargetOf(viewedKey, page, autoMoveToMain, maxPage);
}

/** Phòng-đơn còn mở (đã đặt / đang ở) — cùng `FolioRules.IsOpenGroup` của máy chủ. */
export function isOpenRoom(room: Pick<FolioCardDTO, 'folioKey' | 'roomStatus'>): boolean {
  return room.folioKey !== 0 && (room.roomStatus === 1 || room.roomStatus === 3);
}

/**
 * Phòng phát sinh điền sẵn (R-08-02-9: không đổi theo Folio đích): dịch vụ không đòi phòng ⇒ 0 «Cấp cả đơn»; đang xem Folio phòng ⇒ đúng phòng đó nếu còn mở;
 * đang ở sổ quỹ chung ⇒ phòng mở DUY NHẤT; còn lại null (người ghi phải chọn).
 */
export function defaultUseRoom(viewedKey: number | null | undefined, rooms: readonly Pick<FolioCardDTO, 'folioKey' | 'roomStatus'>[], service: Pick<FolioServiceOptionDTO, 'requireRoom'> | null | undefined): number | null {
  if (service && !service.requireRoom) return 0;
  const open = rooms.filter(isOpenRoom);
  if (viewedKey) return open.some((r) => r.folioKey === viewedKey) ? viewedKey : null;
  return open.length === 1 ? open[0].folioKey : null;
}

/** Một món của lưới sản phẩm (dịch vụ BillType 1): số lượng mặc định 0, giá mặc định giá sản phẩm. */
export interface ProductRowVm { productId: number; name: string; defaultPrice: number; quantity: number | null; price: number | null; stock?: number | null; unitName?: string | null }

/** Lưới món của một dịch vụ (số lượng 0). */
export function productRowsOf(service: Pick<FolioServiceOptionDTO, 'products'> | null | undefined): ProductRowVm[] {
  return (service?.products ?? []).map((p) => ({ productId: p.productId, name: p.name, defaultPrice: p.price, quantity: 0, price: p.price, stock: p.stock ?? null, unitName: p.unitName ?? null }));
}

/** Phần người ghi đã nhập cho MỘT dịch vụ ở hộp Thêm dịch vụ: đổi qua dịch vụ khác rồi quay lại không mất, và KHÔNG mang sang dịch vụ khác. */
export interface FolioPostDraft { price: number | null; quantity: number | null; discountRate: number | null; discountPrice: number | null; note: string | null; rows: ProductRowVm[] }

/** Phần nhập lúc mới chọn dịch vụ: giá niêm yết, số lượng 1, không giảm giá / ghi chú, món về 0. */
export function freshPostDraft(service: Pick<FolioServiceOptionDTO, 'price' | 'products'> | null | undefined): FolioPostDraft {
  return { price: service?.price ?? null, quantity: 1, discountRate: null, discountPrice: null, note: null, rows: productRowsOf(service) };
}

/** Người ghi đã nhập gì cho dịch vụ này chưa (khác phần điền sẵn) — chỉ chọn dịch vụ thì chưa tính. */
export function isPostDraftTouched(service: Pick<FolioServiceOptionDTO, 'price' | 'billType'> | null | undefined, draft: FolioPostDraft): boolean {
  if (!service) return false;
  if (draft.discountRate || draft.discountPrice || cleanText(draft.note)) return true;
  if (isProductService(service)) return draft.rows.some((r) => (r.quantity ?? 0) > 0);
  return draft.price !== service.price || draft.quantity !== 1;
}

/**
 * Ô «Phòng» một dòng của danh sách đơn: đơn không quá `max` phòng thì hiện đủ mã, nhiều hơn thì bớt một mã để nhường chỗ cho «… +n»; mã khớp ô tìm phòng đứng TRƯỚC để thấy ngay vì sao đơn hiện ra.
 * `unassigned` = số phòng-đơn chưa gán số (máy chủ đếm — KHÔNG lấy số phòng trừ số mã, hai phòng-đơn có thể cùng một phòng). Chưa có mã nào ⇒ null.
 */
export function briefRooms(codes: readonly string[] | null | undefined, unassigned: number | null | undefined, searched = '', max = 3): { text: string; more: number; unassigned: number; full: string } | null {
  if (!codes?.length) return null;
  const k = searched.trim().toLowerCase();
  const hit = (code: string) => Number(k !== '' && code.toLowerCase().includes(k));
  const sorted = [...codes].sort((a, b) => hit(b) - hit(a));
  const total = codes.length + (unassigned ?? 0);
  const keep = total > max ? Math.min(codes.length, max - 1) : codes.length;
  return { text: sorted.slice(0, keep).join(', '), more: total - keep, unassigned: total - codes.length, full: sorted.join(', ') };
}

/**
 * Chữ của ô «Phòng» khi đơn chưa có mã phòng nào: một phòng (hoặc chưa biết số) ⇒ «Chưa gán phòng»; nhiều phòng ⇒ «{count} phòng chưa gán» để thu ngân còn thấy đơn có mấy phòng.
 * Trả KHOÁ i18n (tham số `{ count }` là `unassigned`).
 */
export function noRoomLabelKey(unassigned: number | null | undefined): 'folio.orderList.unassignedMore' | 'folio.card.noRoom' {
  return (unassigned ?? 0) > 1 ? 'folio.orderList.unassignedMore' : 'folio.card.noRoom';
}

/** Ghép mã phòng / Folio còn nợ vào các dòng vừa tải; phản hồi không có danh sách hoặc không có phần ghép ⇒ trả y nguyên. */
export function withOrderSummaries<T>(res: T, summaries: readonly FolioOrderSummaryDTO[] | null | undefined): T {
  const rows = (res as { data?: unknown } | null | undefined)?.data;
  if (!Array.isArray(rows) || !summaries?.length) return res;
  const byId = new Map(summaries.map((s) => [s.reservationId, s]));
  return {
    ...res,
    data: rows.map((row: { id: number }) => {
      const s = byId.get(row.id);
      return s ? { ...row, roomCodes: s.roomCodes, unassignedRooms: s.unassignedRooms, hiddenOwingCount: s.hiddenOwingCount, hiddenOwingAmount: s.hiddenOwingAmount } : row;
    }),
  };
}

/** Nút − / + của một món: cộng trừ trong khoảng 0…trần CF-43, giữ tối đa 3 chữ số lẻ. */
export function stepQuantity(current: number | null, delta: number, max: number): number {
  return Math.round(Math.min(Math.max((current ?? 0) + delta, 0), max) * 1000) / 1000;
}

/** Số tiền điền sẵn của hộp thu chi: Thanh toán = số còn nợ, Hoàn tiền = trần hoàn của máy chủ (`refundableMax`, A-232); Đặt cọc và Công nợ để trống. */
export function defaultPaymentAmount(kind: FolioPaymentKind, balance: number, refundableMax: number): number | null {
  return kind === FOLIO_PAYMENT_KIND.Payment || kind === FOLIO_PAYMENT_KIND.Refund ? zeroBalanceAmount(kind, balance, refundableMax) : null;
}

/** Phương thức chọn sẵn: dùng gần nhất trong phiên (còn trong danh sách), không có thì phương thức DUY NHẤT; còn lại để trống. */
export function defaultMethodId(services: readonly { id: number }[], remembered: number | null | undefined): number | null {
  if (remembered && services.some((s) => s.id === remembered)) return remembered;
  return services.length === 1 ? services[0].id : null;
}

// ───────────────────────────── M1: tab Folio, hàng tab Trang (bản mẫu chốt, dev 2026-12-08) ─────────────────────────────

/** Thẻ của Folio đang chọn: thẻ trong danh sách; không khớp bộ lọc / trang danh sách ⇒ thẻ đã biết với số dư cộng từ mọi Trang (cùng cách máy chủ tính số dư thẻ — kể cả trang 100). */
export function cardOfSelected(folios: readonly FolioCardDTO[], selectedKey: number | null, fallbacks: readonly (FolioCardDTO | null | undefined)[], pages: readonly FolioPageTabDTO[]): FolioCardDTO | null {
  if (selectedKey === null) return null;
  const listed = folios.find((c) => c.folioKey === selectedKey);
  if (listed) return listed;
  const known = fallbacks.find((c) => c?.folioKey === selectedKey);
  return known ? { ...known, balance: pages.reduce((sum, p) => sum + p.balance, 0) } : null;
}

/** Cột tab Folio: Folio đang xem không có trong danh sách (lọc / phân trang) thì ghim đầu — bộ lọc không bao giờ đổi Folio đang chọn. */
export function railCards(folios: readonly FolioCardDTO[], selected: FolioCardDTO | null): { cards: FolioCardDTO[]; pinnedKey: number | null } {
  const listed = !selected || folios.some((c) => c.folioKey === selected.folioKey);
  return listed ? { cards: [...folios], pinnedKey: null } : { cards: [selected, ...folios], pinnedKey: selected.folioKey };
}

/** Hàng tab Trang (luôn hiện): «+ Trang mới» tách riêng, chỉ thành tab khi đang xem nó. */
export function billRowOf(tabs: readonly TabVm[], page: number | null): { tabs: TabVm[]; newTab: TabVm | null } {
  const fresh = tabs.find((t) => t.kind === 'new') ?? null;
  const shown = tabs.filter((t) => t.kind !== 'new' || t.page === page);
  return { tabs: shown, newTab: fresh && fresh.page !== page ? fresh : null };
}

/** «Hoàn tiền» khoá kèm lý do khi bill đích không thừa tiền. Tự chuyển ghi + Folio phòng đã cân ⇒ đích là sổ quỹ chung (`paymentTargetOf`) ⇒ không khoá ở đây, hộp và máy chủ kiểm trần. */
export function refundAction(base: ActionState, balance: number, autoMoveToMain: boolean, viewedKey: number | null): ActionState {
  const elsewhere = autoMoveToMain && !!viewedKey && balance === 0;
  return base.enabled && !elsewhere && balance >= 0 ? locked('folio.pay.noCredit') : base;
}

/** Số dư viết bằng chữ, không dấu âm: «Còn nợ 500.000» · «Thừa 200.000» · «Đã cân». */
export function balanceWords(balance: number, translate: (key: string) => string): string {
  const word = translate(`folio.list.chip.${balanceState(balance)}`);
  return balance === 0 ? word : `${word} ${folioMoney(Math.abs(balance))}`;
}

/** Số dư trong ô bảng đã có tiêu đề «Còn nợ»: còn nợ / đã cân ⇒ số trơn, khách thừa ⇒ «Thừa 200.000» (không dấu âm). */
export function owedCell(balance: number | null | undefined, translate: (key: string) => string): string {
  return typeof balance === 'number' && balance < 0 ? `${translate('folio.list.chip.credit')} ${folioMoney(-balance)}` : folioMoney(balance);
}

/** Đường dẫn của một Folio: sổ quỹ chung = một đoạn; Folio phòng = «P.103» › «Folio 10». */
export function folioSegments(card: Pick<FolioCardDTO, 'code' | 'roomCode'> | null | undefined, folioKey: number | null, translate: (key: string, params?: object) => string): string[] {
  if (folioKey === 0) return [translate('folio.card.main')];
  if (!card) return [];
  return [card.roomCode ? translate('folio.card.room', { room: card.roomCode }) : translate('folio.card.noRoom'), translate('folio.main.folio', { code: card.code })];
}

/** Phím mũi tên / Home / End trong một hàng tab (`x`) hoặc cột tab (`y`) ⇒ vị trí tab kế; phím khác ⇒ null. */
export function tabKeyTarget(key: string, at: number, length: number, axis: 'x' | 'y'): number | null {
  if (length === 0) return null;
  const [prev, next] = axis === 'x' ? ['ArrowLeft', 'ArrowRight'] : ['ArrowUp', 'ArrowDown'];
  if (key === next) return (at + 1) % length;
  if (key === prev) return (at - 1 + length) % length;
  if (key === 'Home') return 0;
  return key === 'End' ? length - 1 : null;
}

// ───────────────────────────── Thanh ghi theo LOẠI dịch vụ · hộp Thêm dịch vụ một / hai / ba cột (v2.8, dev 2026-12-10, dòng 41 – 44) ─────────────────────────────

/** Số nút loại dịch vụ tối đa hiện THẲNG ở thanh ghi. Nhiều loại hơn ⇒ (số này − 1) nút + «Khác (n) ▾»: một menu chỉ có một mục là thừa nên chỉ gom khi dư từ HAI loại trở lên. */
export const FOLIO_TYPE_BUTTONS_MAX = 5;

/** Các LOẠI dịch vụ ghi được, theo thứ tự xuất hiện đầu tiên trong danh sách dịch vụ. Không có dịch vụ nào ⇒ không có loại nào ⇒ thanh ghi không có nút. */
export function serviceTypesOf(services: readonly Pick<FolioServiceOptionDTO, 'serviceTypeId' | 'serviceTypeName'>[]): FolioServiceType[] {
  const map = new Map<number, FolioServiceType>();
  for (const s of services) {
    const type = map.get(s.serviceTypeId) ?? { id: s.serviceTypeId, name: s.serviceTypeName, count: 0 };
    map.set(s.serviceTypeId, { ...type, count: type.count + 1 });
  }
  return [...map.values()];
}

/**
 * Tách TIỀN PHÒNG khỏi dãy nút loại (dev 2026-12-11: «tiền phòng hệ thống nên để lên trên … tiền phòng kia ko cần nữa»): loại tiền phòng = loại chứa dịch vụ gán ROOM_DAY / ROOM_HOUR
 * (ngữ cảnh trả chúng ở `elsewhereServices`). `types` = các loại còn lại (mỗi loại một nút) · `manual` = dịch vụ ghi tay của loại tiền phòng (vd «Phụ thu thêm người») — nằm trong «Ghi khác ▾».
 */
export function splitRoomType<T extends Pick<FolioServiceOptionDTO, 'serviceTypeId'>>(
  services: readonly T[], elsewhere: readonly { serviceTypeId: number; bindingCode?: string | null }[], types: readonly FolioServiceType[],
): { types: FolioServiceType[]; manual: T[] } {
  const room = new Set(elsewhere.filter((e) => e.bindingCode === 'ROOM_DAY' || e.bindingCode === 'ROOM_HOUR').map((e) => e.serviceTypeId));
  return { types: types.filter((t) => !room.has(t.id)), manual: services.filter((s) => room.has(s.serviceTypeId)) };
}

/** Nút loại hiện thẳng và phần gom vào «Khác (n) ▾»: ≤ `max` loại ⇒ tất cả là nút; nhiều hơn ⇒ (`max` − 1) nút đầu, còn lại vào menu. */
export function splitTypeButtons(types: readonly FolioServiceType[], max = FOLIO_TYPE_BUTTONS_MAX): { buttons: FolioServiceType[]; more: FolioServiceType[] } {
  return types.length <= max ? { buttons: [...types], more: [] } : { buttons: types.slice(0, max - 1), more: types.slice(max - 1) };
}

/** Kiểu hộp Thêm dịch vụ: `double` = mở từ nút loại (dịch vụ của loại → nhập; loại MỘT dịch vụ vẫn có cột danh sách, dịch vụ đó chọn sẵn) · `triple` = không khoá loại (loại → dịch vụ → nhập). */
export type PostBoxMode = 'double' | 'triple';

/** Loại đã bấm ở thanh ghi, nếu còn dịch vụ ghi được; không có mã loại / loại không còn dịch vụ nào ⇒ null (hộp không khoá loại). */
export function lockedTypeOf(types: readonly FolioServiceType[], typeId: number | null | undefined): FolioServiceType | null {
  const type = typeId === null || typeId === undefined ? undefined : types.find((t) => t.id === typeId);
  return type && type.count >= 1 ? type : null;
}

/** Kiểu hộp theo loại đã bấm: không có loại / loại không còn dịch vụ ghi được ⇒ ba cột (vẫn chọn được); có ⇒ hai cột. */
export function postBoxModeOf(types: readonly FolioServiceType[], typeId: number | null | undefined): PostBoxMode {
  return lockedTypeOf(types, typeId) ? 'double' : 'triple';
}

/** Cỡ hộp theo kiểu: hai cột `dialog-xl` 960 px · ba cột `dialog-2xl` 1200 px (lõi chỉ có sm 360 · md 480 · lg 720 · xl 960 · 2xl 1200). */
export function postBoxPanelOf(mode: PostBoxMode): 'dialog-xl' | 'dialog-2xl' {
  return mode === 'double' ? 'dialog-xl' : 'dialog-2xl';
}

/** Dịch vụ duy nhất của loại (hộp TỰ CHỌN SẴN nó); loại không có hoặc có nhiều dịch vụ ⇒ null. */
export function singleServiceOfType<T extends Pick<FolioServiceOptionDTO, 'serviceTypeId'>>(services: readonly T[], typeId: number | null | undefined): T | null {
  if (typeId === null || typeId === undefined) return null;
  const list = services.filter((s) => s.serviceTypeId === typeId);
  return list.length === 1 ? list[0] : null;
}
