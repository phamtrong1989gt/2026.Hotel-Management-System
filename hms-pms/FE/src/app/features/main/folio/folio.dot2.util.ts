// folio.dot2.util.ts — HÀM THUẦN của module Folio ĐỢT 2 (#31, A-111): chuyển trang / Folio (M15, M16) · Phiếu thanh toán (M20) · Điều kiện trả phòng (M24) · Thanh toán thay khách bỏ đi (M11)
// · Thanh toán các bill còn số dư (M12) · Huỷ và ghi lại (M14) · dọn nợ đợt 1 (số lượng còn lại · khoá mục xoá thông tin khách · đánh dấu đỏ dòng vướng GATE-07).
// KHÔNG Angular, KHÔNG gọi API. Vẫn KHÔNG tính thuế phí ở FE: công thức là MỘT hàm ở máy chủ (FolioMath.Compute — DEV CHỐT 5). Dùng lại hàm của `folio.util.ts`, không viết lại.
import {
  FOLIO_CANCELLED_PAGE, FOLIO_CHECKOUT_STATUSES, FOLIO_MAX_BILLS, FOLIO_MAX_SELECTED, FOLIO_REFERENT_ADJUST, FolioBillDTO, FolioCardDTO, FolioCheckoutConditionDTO, FolioContextKind,
  FolioMoveMode, FolioReceiptBodyDTO, FolioReceiptInfoDTO, FolioReceiptParams, FolioServiceOptionDTO, FolioTransactionDTO, FolioTransactionDetailDTO, MoveTransactionPayload,
  PostPaymentAllBillsPayload, PostPaymentOnBehalfPayload, ReceiptPrintPayload, ReplaceTransactionPayload,
} from './folio.model';
import { ActionState, billBalance, cleanText, isProductService, numOrNull, productLines, roomIdOf, selectionAction, writeAction } from './folio.util';

const ENABLED: ActionState = { enabled: true, reasonKey: null };
const locked = (reasonKey: string): ActionState => ({ enabled: false, reasonKey });

// ───────────────────────────── Dọn nợ đợt 1 (A-111 · 6) ─────────────────────────────

/** Mục «Xoá thông tin khách của đơn»: khoá thêm khi đơn KHÔNG có bill nào có thông tin khách (G5, `billsWithInfoCount` = 0) — máy chủ vẫn chặn lệnh thừa. */
export function clearInfoAction(card: Pick<FolioCardDTO, 'isClosed'> | null | undefined, hasRole: boolean, billsWithInfoCount: number | null | undefined): ActionState {
  const base = writeAction(card, hasRole);
  if (!base.enabled) return base;
  return (billsWithInfoCount ?? 0) > 0 ? ENABLED : locked('folio.lock.noInfo');
}

/** Dòng giao dịch vướng GATE-07 (mã giao dịch máy chủ trả ở `blockedIds`) ⇒ tô đỏ ở bảng của hộp huỷ / chuyển (G4). */
export function isBlockedRow(blockedIds: readonly number[] | null | undefined, id: number): boolean {
  return !!blockedIds && blockedIds.includes(id);
}

/** Số lượng tối đa điều chỉnh cho MỘT giao dịch BillType 0: số lượng CÒN LẠI máy chủ trả; thiếu ⇒ số lượng của dòng (máy chủ vẫn kiểm). */
export function adjustMaxQuantity(remaining: number | null | undefined, rowQuantity: number): number {
  return typeof remaining === 'number' && Number.isFinite(remaining) ? Math.max(remaining, 0) : rowQuantity;
}

/** Có dòng sản phẩm nào trả quá số lượng CÒN LẠI của CHÍNH sản phẩm đó không (kiểu Sản phẩm). */
export function productsOverRemaining(rows: readonly { quantity: number | null; remaining: number }[]): boolean {
  return rows.some((r) => (r.quantity ?? 0) > r.remaining);
}

// ───────────────────────────── Chuyển trang / chuyển Folio (M15, M16) ─────────────────────────────

/** Dòng điều chỉnh một phần HIỆU LỰC của một giao dịch gốc (R-08-05-13): ReferentType = 2, chưa huỷ, không ở trang HỦY, chưa là điều chỉnh sau đóng ngày (PostMode trống / 0). */
export function isEffectiveAdjustment(row: Pick<FolioTransactionDTO, 'referentType' | 'referentId' | 'page' | 'isCancelled' | 'postMode'>): boolean {
  return row.referentType === FOLIO_REFERENT_ADJUST && row.referentId !== null && row.referentId !== undefined && row.page !== FOLIO_CANCELLED_PAGE && !row.isCancelled && (row.postMode ?? 0) === 0;
}

export interface MovePlan {
  /** Dòng THỰC SỰ chuyển: dòng đã chọn + dòng điều chỉnh hiệu lực của gốc đã chọn (đang hiện ở bảng). */
  rows: FolioTransactionDTO[];
  ids: number[];
  /** Số dòng điều chỉnh chọn kèm (nhãn «kèm [k] dòng điều chỉnh»). */
  attached: number;
  /** Dòng điều chỉnh được chọn mà gốc KHÔNG được chọn ⇒ chặn (ADJUSTMENT_PAIR). */
  orphanIds: number[];
  total: number;
  /** Mọi dòng cùng bill (Folio + trang) — máy chủ từ chối lệnh khác bill nguồn. */
  sameBill: boolean;
  tooMany: boolean;
  folioKey: number | null;
  page: number | null;
}

/** Lập kế hoạch chuyển từ các dòng ĐANG HIỆN đã chọn: tự kèm dòng điều chỉnh của gốc, báo dòng điều chỉnh lẻ, cộng tổng có dấu, kiểm cùng bill và trần 200 (lessons #19). */
export function movePlan(chosen: readonly FolioTransactionDTO[], shown: readonly FolioTransactionDTO[]): MovePlan {
  const chosenIds = new Set(chosen.map((r) => r.id));
  const orphanIds = chosen.filter((r) => r.referentType === FOLIO_REFERENT_ADJUST && r.referentId !== null && r.referentId !== undefined && !chosenIds.has(r.referentId)).map((r) => r.id);
  const extra = shown.filter((r) => !chosenIds.has(r.id) && isEffectiveAdjustment(r) && chosenIds.has(r.referentId as number));
  const rows = [...chosen, ...extra].sort((a, b) => a.id - b.id);
  const first = rows[0];
  const billOfRow = (r: FolioTransactionDTO) => `${r.folioReservationRoomId ?? 0}|${r.page}`;
  return {
    rows, ids: rows.map((r) => r.id), attached: extra.length, orphanIds,
    total: rows.reduce((sum, r) => sum + r.total, 0),
    sameBill: rows.every((r) => !first || billOfRow(r) === billOfRow(first)),
    tooMany: rows.length > FOLIO_MAX_SELECTED,
    folioKey: first ? (first.folioReservationRoomId ?? 0) : null,
    page: first ? first.page : null,
  };
}

/** Mục menu «Chuyển trang / Chuyển FOLIO»: như mục cần dòng (Folio mở sổ + có chọn), khoá khi cộng cả dòng chọn kèm vượt 200, khác bill nguồn hoặc còn dòng điều chỉnh lẻ. */
export function moveAction(card: Pick<FolioCardDTO, 'isClosed'> | null | undefined, plan: Pick<MovePlan, 'tooMany' | 'ids' | 'sameBill' | 'orphanIds'>, hasRole: boolean): ActionState {
  const base = selectionAction(card, plan.ids.length, hasRole);
  if (!base.enabled) return base;
  if (plan.tooMany) return locked('folio.lock.tooMany');
  if (!plan.sameBill) return locked('folio.lock.sameBill');
  return plan.orphanIds.length > 0 ? locked('folio.lock.orphan') : ENABLED;
}

/** Folio đích chọn được: mọi Folio của đơn (kể cả MAIN = 0) TRỪ Folio nguồn và Folio đã đóng sổ (R-08-05-8; mục khoá không hiện — nợ UI-08-05-1). */
export function moveFolioChoices(rooms: readonly FolioCardDTO[], sourceKey: number | null): FolioCardDTO[] {
  return rooms.filter((r) => r.folioKey !== (sourceKey ?? 0) && !r.isClosed);
}

/** Trang đích hợp lệ: 1..CF-08, KHÔNG phải 100; chuyển TRANG thì không được trùng trang nguồn (R-08-05-3). */
export function movePageIssue(mode: FolioMoveMode, page: number | null, sourcePage: number | null, maxPage: number): 'required' | 'range' | 'same' | null {
  if (page === null) return 'required';
  if (!Number.isInteger(page) || page < 1 || page > maxPage || page === FOLIO_CANCELLED_PAGE) return 'range';
  return mode === 'page' && page === sourcePage ? 'same' : null;
}

/** Thân lệnh Chuyển: LUÔN đủ trường; chuyển TRANG không gửi Folio đích; kèm Folio / trang nguồn lúc mở để máy chủ phát hiện đổi trạng thái (ERR-STATE). */
export function buildMovePayload(mode: FolioMoveMode, plan: Pick<MovePlan, 'ids' | 'folioKey' | 'page'>, raw: Record<string, unknown>, reservationId: number, expectedDate: string | null, requestId: string): MoveTransactionPayload {
  return {
    reservationId, transactionIds: [...plan.ids], mode, targetPage: numOrNull(raw['targetPage']), targetFolioKey: mode === 'folio' ? numOrNull(raw['targetFolioKey']) : null,
    expectedFolioKey: plan.folioKey, expectedPage: plan.page, note: cleanText(raw['note']), expectedDate, requestId,
  };
}

// ───────────────────────────── Phiếu thanh toán (M20) ─────────────────────────────

/** «Tất cả trang» của ô Trang (id số, không dùng null). */
export const RECEIPT_ALL_PAGES = -1;

/** Trang gửi đi: «Tất cả trang» ⇒ null. */
export function receiptPageParam(page: unknown): number | null {
  return typeof page === 'number' && Number.isFinite(page) && page > 0 ? page : null;
}

/** Tham số xem trước: chưa chọn Folio ⇒ chỉ lấy danh sách Folio. */
export function buildReceiptParams(reservationId: number, folioKey: unknown, page: unknown): FolioReceiptParams {
  const folio = typeof folioKey === 'number' && Number.isFinite(folioKey) && folioKey >= 0 ? folioKey : null;
  return { reservationId, folioKey: folio, page: folio === null ? null : receiptPageParam(page) };
}

/** Nút «In phiếu»: cần quyền in, đã chọn Folio, có giao dịch hiệu lực và không đang ghi nhận / nạp (R-08-07-14). */
export function receiptPrintAction(body: Pick<FolioReceiptBodyDTO, 'isEmpty'> | null | undefined, folioChosen: boolean, busy: boolean, hasRole: boolean): ActionState {
  if (!hasRole) return locked('folio.lock.noRole');
  if (!folioChosen) return locked('folio.receipt.chooseFolio');
  if (!body || body.isEmpty) return locked('folio.receipt.empty');
  return busy ? locked('folio.receipt.busy') : ENABLED;
}

/** Thân lệnh ghi nhận lần in: «Tất cả trang» ⇒ page null. */
export function buildReceiptPrintPayload(reservationId: number, folioKey: number, page: unknown): ReceiptPrintPayload {
  return { reservationId, folioKey, page: receiptPageParam(page) };
}

/** Lần in được ghi nhận ⇒ MỚI mở hộp in của trình duyệt; không ghi nhận được thì KHÔNG mở (R-08-07-14). */
export function mayOpenPrint(ok: boolean, logged: boolean | null | undefined): boolean {
  return ok && logged === true;
}

/** Các dòng «Thông tin khách» có chữ của một trang phiếu (khối chỉ hiện khi có ít nhất một dòng). */
export function receiptInfoLines(info: FolioReceiptInfoDTO | null | undefined): { key: string; value: string }[] {
  if (!info) return [];
  const keys = ['receiverName', 'receiverAddress', 'receiverTaxCode', 'receiverPhone', 'receiverEmail', 'note'] as const;
  return keys.map((key) => ({ key, value: cleanText(info[key]) ?? '' })).filter((x) => x.value !== '');
}

// ───────────────────────────── Điều kiện trả phòng (M24) ─────────────────────────────

/** Khối chỉ hiện với Folio phòng-đơn Booked / Checkin (không phải MAIN) khi người dùng có quyền xem (R-08-09-67). */
export function conditionVisible(card: Pick<FolioCardDTO, 'folioKey' | 'roomStatus'> | null | undefined, hasRole: boolean): boolean {
  return hasRole && !!card && card.folioKey !== 0 && card.roomStatus !== null && card.roomStatus !== undefined && FOLIO_CHECKOUT_STATUSES.includes(card.roomStatus);
}

/**
 * Khối điều kiện là điều kiện HUỶ phòng (không phải trả phòng): máy chủ đã trả `gate` ⇒ theo cổng (GATE-04 = huỷ / NoShow); chưa có (nút ở M1 có trước khi khối nạp)
 * ⇒ suy từ trạng thái phòng-đơn: Đã đặt (1) ⇒ huỷ, còn lại (Đang ở) ⇒ trả phòng. MỘT chỗ quyết định cho nhãn nút, tiêu đề khối và câu ghi chú (H9, vòng 2 m3).
 */
export function conditionIsCancel(roomStatus: number | null | undefined, gate?: string | null): boolean {
  return gate ? gate === 'GATE-04' : roomStatus === 1;
}

/**
 * Nhãn nút mở khối điều kiện ở M1 (H9, 2026-12-06) — CÙNG chữ với tiêu đề khối (`folio-checkout-condition` gọi chính hàm này): huỷ ⇒ «Điều kiện huỷ phòng»,
 * trả phòng ⇒ «Điều kiện trả phòng».
 */
export function conditionTitleKey(roomStatus: number | null | undefined, gate?: string | null): string {
  return conditionIsCancel(roomStatus, gate) ? 'folio.condition.titleCancel' : 'folio.condition.title';
}

/** Câu ghi chú «chỉ để tham khảo» của khối điều kiện theo loại: huỷ ⇒ «Huỷ phòng vẫn kiểm lại…», trả phòng ⇒ «Check-out vẫn kiểm lại…» (vòng 2 m3). */
export function conditionReferenceKey(roomStatus: number | null | undefined, gate?: string | null): string {
  return conditionIsCancel(roomStatus, gate) ? 'folio.condition.referenceCancel' : 'folio.condition.reference';
}

/** Câu «không có vướng» của khối điều kiện theo loại: huỷ ⇒ «… có thể huỷ phòng ngay bây giờ», trả phòng ⇒ «… có thể Check-out ngay bây giờ» (vòng 3 r3-3). */
export function conditionNoIssueKey(roomStatus: number | null | undefined, gate?: string | null): string {
  return conditionIsCancel(roomStatus, gate) ? 'folio.condition.noIssueCancel' : 'folio.condition.noIssue';
}

/** Pill tổng: có vướng Chặn ⇒ block; chỉ Cảnh báo ⇒ warn; không vướng ⇒ ok. */
export function conditionPill(dto: Pick<FolioCheckoutConditionDTO, 'hasBlock' | 'issues'>): 'ok' | 'block' | 'warn' {
  if (dto.hasBlock) return 'block';
  return dto.issues.length > 0 ? 'warn' : 'ok';
}

/** Mức của một vướng (máy chủ trả «Block» / «Warn»); lạ ⇒ chặn (an toàn). */
export function issueLevel(level: string | null | undefined): 'block' | 'warn' {
  return (level ?? '').toLowerCase() === 'warn' ? 'warn' : 'block';
}

/** Gợi ý của bill: dư dương ⇒ còn nợ; dư âm ⇒ đang thừa; 0 ⇒ không gợi ý. */
export function billHint(balance: number): 'owed' | 'surplus' | null {
  return balance > 0 ? 'owed' : balance < 0 ? 'surplus' : null;
}

// ───────────────────────────── Thanh toán thay khách bỏ đi (M11) ─────────────────────────────

/** Bill chọn được ở M11: số dư DƯƠNG, Folio chưa đóng sổ, không ở trang HỦY (R-08-03-24). */
export function debtBills(bills: readonly FolioBillDTO[]): FolioBillDTO[] {
  return bills.filter((b) => b.balance > 0 && !b.isFolioClosed && b.page !== FOLIO_CANCELLED_PAGE);
}

/** Bill điền sẵn: bill đang xem nếu còn nợ, không thì bill còn nợ đầu tiên; không có ⇒ null. */
export function defaultDebtBill(bills: readonly FolioBillDTO[], folioKey: number | null, page: number | null): FolioBillDTO | null {
  const debts = debtBills(bills);
  return debts.find((b) => (b.folioReservationRoomId ?? 0) === (folioKey ?? 0) && b.page === page) ?? debts[0] ?? null;
}

/** Lỗi số tiền M11: bill không có số còn nợ, hoặc số tiền vượt số còn nợ của bill (BILL_NO_DEBT / ONBEHALF_CAP; máy chủ vẫn kiểm). */
export function onBehalfIssue(balance: number, amount: number | null): 'noDebt' | 'cap' | null {
  if (balance <= 0) return 'noDebt';
  return amount !== null && amount > balance ? 'cap' : null;
}

/** Thân lệnh M11: LUÔN đủ trường; số tiền dương; lý do thay ô ghi chú. */
export function buildOnBehalfPayload(raw: Record<string, unknown>, reservationId: number, confirmDuplicateRef: boolean, expectedDate: string | null, requestId: string): PostPaymentOnBehalfPayload {
  return {
    reservationId, serviceId: numOrNull(raw['serviceId']), folioReservationRoomId: roomIdOf(raw['folioReservationRoomId']), page: numOrNull(raw['page']), amount: numOrNull(raw['amount']),
    paymentRef: cleanText(raw['paymentRef']), reason: cleanText(raw['reason']), confirmDuplicateRef, expectedDate, requestId,
  };
}

// ───────────────────────────── Thanh toán các bill còn số dư (M12) ─────────────────────────────

/** Cỡ trang đọc `SearchBills` của M12 (máy chủ cho tối đa 100): đọc tối đa hai trang để đủ 200 bill. */
export const PAY_ALL_PAGE_SIZE = 100;

export interface PayAllRow { folioReservationRoomId: number | null; folioName: string; page: number; balance: number; kind: 'payment' | 'refund'; amount: number }

export interface PayAllPlan {
  /** Tối đa 200 bill đầu (một bill một dòng, không lặp). */
  rows: PayAllRow[];
  /** Số bill thoả lọc nhưng CHƯA hiện (vượt 200) — «Còn [M] bill chưa hiện». */
  hidden: number;
  collect: number;
  refund: number;
  hasPayment: boolean;
  hasRefund: boolean;
}

/** Bill của hộp M12: số dư khác 0, Folio chưa đóng sổ, không ở trang HỦY, KHÔNG lặp (Folio + trang); dư dương ⇒ Payment, dư âm ⇒ Refund; cắt ở 200 (R-08-03-28). `totalMatching` = tổng máy chủ báo (nếu có). */
export function payAllPlan(bills: readonly FolioBillDTO[], totalMatching?: number | null): PayAllPlan {
  const seen = new Set<string>();
  const rows: PayAllRow[] = [];
  for (const b of bills) {
    if (b.balance === 0 || b.isFolioClosed || b.page === FOLIO_CANCELLED_PAGE) continue;
    const key = `${b.folioReservationRoomId ?? 0}|${b.page}`;
    if (seen.has(key)) continue;
    seen.add(key);
    rows.push({ folioReservationRoomId: b.folioReservationRoomId ?? null, folioName: b.folioName, page: b.page, balance: b.balance, kind: b.balance > 0 ? 'payment' : 'refund', amount: Math.abs(b.balance) });
  }
  const shown = rows.slice(0, FOLIO_MAX_BILLS);
  const total = Math.max(typeof totalMatching === 'number' ? totalMatching : 0, rows.length);
  return {
    rows: shown, hidden: Math.max(total - shown.length, 0),
    collect: shown.filter((r) => r.kind === 'payment').reduce((s, r) => s + r.amount, 0),
    refund: shown.filter((r) => r.kind === 'refund').reduce((s, r) => s + r.amount, 0),
    hasPayment: shown.some((r) => r.kind === 'payment'), hasRefund: shown.some((r) => r.kind === 'refund'),
  };
}

/** Thân lệnh M12: LUÔN đủ trường; dịch vụ của loại bill KHÔNG có mặt không gửi; mỗi bill trong lệnh mang số dư kỳ vọng lúc mở (máy chủ so lại — ERR-STATE khi đã đổi). */
export function buildPayAllPayload(raw: Record<string, unknown>, reservationId: number, plan: Pick<PayAllPlan, 'rows' | 'hasPayment' | 'hasRefund'>, confirmDuplicateRef: boolean, expectedDate: string | null, requestId: string): PostPaymentAllBillsPayload {
  return {
    reservationId, paymentServiceId: plan.hasPayment ? numOrNull(raw['paymentServiceId']) : null, refundServiceId: plan.hasRefund ? numOrNull(raw['refundServiceId']) : null,
    paymentRef: cleanText(raw['paymentRef']), confirmDuplicateRef,
    expectedBillBalances: plan.rows.map((r) => ({ folioReservationRoomId: r.folioReservationRoomId, page: r.page, balance: r.balance })), expectedDate, requestId,
  };
}

/** Liên kết «Thanh toán chung các bill còn số dư» ở hộp THANH TOÁN: chỉ hiện khi đơn có từ hai bill còn số dư (UI-08-03-6). */
export function payAllLinkVisible(bills: readonly FolioBillDTO[]): boolean {
  return payAllPlan(bills).rows.length >= 2;
}

// ───────────────────────────── Huỷ và ghi lại (M14) ─────────────────────────────

/** Giá trị MỞ HỘP của M14 = giá trị CŨ của giao dịch (R-08-04-32); phòng / Folio trống ⇒ 0 (MAIN / «Cấp cả đơn»). */
export interface ReplaceDraft {
  serviceId: number; useReservationRoomId: number; folioReservationRoomId: number; page: number; quantity: number | null; price: number | null; discountRate: number | null;
  discountPrice: number | null; amount: number | null; paymentRef: string | null; note: string | null;
}

/** Giá trị cũ của giao dịch (số tiền thanh toán lấy giá trị tuyệt đối — máy chủ gán dấu theo loại). */
export function replaceBase(tx: Pick<FolioTransactionDetailDTO, 'serviceId' | 'useReservationRoomId' | 'folioReservationRoomId' | 'page' | 'quantity' | 'price' | 'total' | 'nature' | 'paymentRef' | 'note' | 'billType' | 'discountRate' | 'discountPrice'>): ReplaceDraft {
  const revenue = tx.nature === 0;
  return {
    serviceId: tx.serviceId, useReservationRoomId: tx.useReservationRoomId ?? 0, folioReservationRoomId: tx.folioReservationRoomId ?? 0, page: tx.page,
    quantity: revenue && tx.billType === 0 ? tx.quantity : null, price: revenue && tx.billType === 0 ? tx.price : null, discountRate: revenue ? tx.discountRate || null : null, discountPrice: revenue ? tx.discountPrice || null : null,
    amount: revenue ? null : Math.abs(tx.total), paymentRef: revenue ? null : cleanText(tx.paymentRef), note: cleanText(tx.note),
  };
}

/** Ô nào ĐÃ ĐỔI so với giá trị cũ (so số với số, chữ đã cắt khoảng trắng; null ≡ trống). */
export function replaceChangedFields(base: ReplaceDraft, now: ReplaceDraft): (keyof ReplaceDraft)[] {
  const same = (a: unknown, b: unknown) => (typeof a === 'string' || typeof b === 'string' ? (cleanText(a) ?? null) === (cleanText(b) ?? null) : (a ?? null) === (b ?? null));
  return (Object.keys(base) as (keyof ReplaceDraft)[]).filter((k) => !same(base[k], now[k]));
}

/** Dòng sản phẩm đã đổi so với bản cũ (so theo ProductId, số lượng + giá; sản phẩm mới / bỏ cũng tính). */
export function productLinesChanged(before: readonly { productId: number; quantity: number | null; price: number | null }[], after: readonly { productId: number; quantity: number | null; price: number | null }[]): boolean {
  const left = productLines(before);
  const right = productLines(after);
  if (left.length !== right.length) return true;
  return right.some((r) => { const l = left.find((x) => x.productId === r.productId); return !l || l.quantity !== r.quantity || (l.price ?? null) !== (r.price ?? null); });
}

/** Mục menu «Huỷ và ghi lại»: Folio mở sổ + ĐÚNG MỘT dòng + quyền. */
export function replaceAction(card: Pick<FolioCardDTO, 'isClosed'> | null | undefined, count: number, hasRole: boolean): ActionState {
  const base = writeAction(card, hasRole);
  if (!base.enabled) return base;
  return count === 1 ? ENABLED : locked('folio.lock.oneRow');
}

/** Loại ngữ cảnh nạp dịch vụ cho M14: doanh thu ⇒ «service»; thanh toán / đặt cọc / hoàn tiền ⇒ «payment» theo loại (không đổi loại — R-08-04-32). */
export function replaceContextOf(tx: Pick<FolioTransactionDTO, 'nature' | 'paymentKind'>): { kind: FolioContextKind; paymentKind: number | null } {
  return tx.nature === 0 ? { kind: 'service', paymentKind: null } : { kind: 'payment', paymentKind: tx.paymentKind ?? 0 };
}

/** Thân lệnh M14: LUÔN đủ trường, mang GIÁ TRỊ CUỐI (A-111 · 33); giá chỉ gửi khi dịch vụ cho sửa giá; dịch vụ theo sản phẩm gửi bảng sản phẩm thay số lượng / giá; mã tham chiếu và số tiền chỉ của giao dịch thanh toán. */
export function buildReplacePayload(
  raw: Record<string, unknown>, tx: Pick<FolioTransactionDetailDTO, 'id' | 'nature' | 'page' | 'folioReservationRoomId' | 'referentId' | 'referentType'>, reservationId: number,
  service: Pick<FolioServiceOptionDTO, 'billType' | 'isAllowEditPrice'> | null, lines: readonly { productId: number; quantity: number | null; price: number | null }[], expectedDate: string | null, requestId: string,
): ReplaceTransactionPayload {
  const revenue = tx.nature === 0;
  const product = revenue && isProductService(service);
  return {
    reservationId, transactionId: tx.id, reason: cleanText(raw['reason']), serviceId: numOrNull(raw['serviceId']), useReservationRoomId: revenue ? roomIdOf(raw['useReservationRoomId']) : null,
    folioReservationRoomId: roomIdOf(raw['folioReservationRoomId']), page: numOrNull(raw['page']),
    quantity: revenue && !product ? numOrNull(raw['quantity']) : null, price: revenue && !product && service?.isAllowEditPrice ? numOrNull(raw['price']) : null,
    discountRate: revenue ? numOrNull(raw['discountRate']) ?? 0 : null, discountPrice: revenue ? numOrNull(raw['discountPrice']) ?? 0 : null, amount: revenue ? null : numOrNull(raw['amount']),
    products: product ? productLines(lines) : null, note: cleanText(raw['note']), paymentRef: revenue ? null : cleanText(raw['paymentRef']),
    expectedUpdated: { page: tx.page, folioReservationRoomId: tx.folioReservationRoomId ?? null, referentId: tx.referentId ?? null, referentType: tx.referentType ?? null },
    expectedDate, requestId,
  };
}

/** Số dư bill sau khi sửa giao dịch THANH TOÁN: bỏ giao dịch cũ khỏi bill cũ, cộng giao dịch mới (có dấu) vào bill đích; trả số dư cũ → mới của từng bill bị đổi. */
export function replaceBalanceChanges(
  bills: readonly FolioBillDTO[], oldBill: { folioRoomId: number | null; page: number }, oldSigned: number, newBill: { folioRoomId: number | null; page: number }, newSigned: number,
): { folioRoomId: number | null; page: number; before: number; after: number }[] {
  const was = billBalance(bills, oldBill.folioRoomId, oldBill.page);
  if (oldBill.folioRoomId === newBill.folioRoomId && oldBill.page === newBill.page) {
    const after = was - oldSigned + newSigned;
    return after === was ? [] : [{ ...oldBill, before: was, after }];
  }
  const target = billBalance(bills, newBill.folioRoomId, newBill.page);
  return [{ ...oldBill, before: was, after: was - oldSigned }, { ...newBill, before: target, after: target + newSigned }];
}
