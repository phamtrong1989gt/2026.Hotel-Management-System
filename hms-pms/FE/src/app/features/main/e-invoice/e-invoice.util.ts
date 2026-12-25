// e-invoice.util.ts — hàm THUẦN của module Hoá đơn điện tử (kiểm được bằng node, không Angular): quyền fail-closed, dừng sau await (lessons #25), dấu RequestId (lessons #22, KHÔNG chứa dữ liệu
// cá nhân — chữ tự do / người mua ở dạng BĂM), lý do 5…500, ẩn / hiện nút theo trạng thái + khả năng bộ chuyển đổi (R-09-02-9, 19, 21; R-09-03-3, 4, 13, 17), vướng Chặn / Cảnh báo.

import { formatMoneyVi } from '@core/utils/money.util';
import {
  BUYER_ID_TYPE, BUYER_KIND, BUYER_SOURCE, EINVOICE_STATUS, EInvoiceBillDTO, EInvoiceBillInput, EInvoiceBuyer, EInvoiceContextDTO, EInvoiceIssueDTO, EInvoiceLineDTO, EInvoiceLineInput, EInvoiceListItemDTO,
  REASON_MAX, REASON_MIN, RELATION_TYPE, EInvoiceTaxSummaryDTO } from './e-invoice.model';

/** FAIL-CLOSED quyền (RD-75): màn đã khai controller mà thiếu khoá hành động ⇒ gán khoá không ai có. */
export function failClosedRoleKeys<T extends Record<string, string | number>>(roleKey: T, declared: boolean, actions: readonly string[]): T {
  const keys = roleKey as Record<string, string | number>;
  if (declared) for (const a of actions) keys[a] ??= `__no-role-${a}__`;
  return roleKey;
}

/** Dừng sau một `await` (lessons #25): hộp / màn đã đóng hoặc khách sạn / vai trò đã đổi. */
export function mustStop(destroyed: boolean, turnBefore: unknown, turnNow: unknown): boolean {
  return destroyed || turnBefore !== turnNow;
}

/** Băm djb2 (hex) — chỉ để so «cùng nội dung», không đảo ngược; chuỗi rỗng ⇒ ''. */
export function textDigest(text: string | null | undefined): string {
  const s = text ?? '';
  if (s === '') return '';
  let h = 5381;
  for (let i = 0; i < s.length; i++) h = ((h << 5) + h + s.charCodeAt(i)) >>> 0;
  return h.toString(16);
}

/** Dấu nội dung của một lệnh (không RequestId; người mua + chữ tự do ở dạng băm — dữ liệu cá nhân không vào kho trình duyệt). */
export function commandFingerprint(kind: string, content: Record<string, unknown>): string {
  const safe: Record<string, unknown> = {};
  for (const [k, v] of Object.entries(content)) {
    if (k === 'requestId') continue;
    if (k === 'buyer' && v && typeof v === 'object') safe[k] = textDigest(JSON.stringify(v));
    else if (typeof v === 'string') safe[k] = textDigest(v);
    else safe[k] = v;
  }
  return `${kind}:${JSON.stringify(safe)}`;
}

/** Lý do 5…500 sau cắt (R-09-02-26, R-09-03-3): 'required' · 'length' · null. */
export function reasonError(text: unknown): 'required' | 'length' | null {
  const t = String(text ?? '').trim();
  if (t.length === 0) return 'required';
  return t.length < REASON_MIN || t.length > REASON_MAX ? 'length' : null;
}

/** Vướng Chặn (level 0). */
export function blocking(issues: readonly EInvoiceIssueDTO[] | null | undefined): EInvoiceIssueDTO[] {
  return (issues ?? []).filter((x) => x.level === 0);
}

/** Cảnh báo (level 1). */
export function warnings(issues: readonly EInvoiceIssueDTO[] | null | undefined): EInvoiceIssueDTO[] {
  return (issues ?? []).filter((x) => x.level !== 0);
}

/** Khoá bill để so trùng (đơn · Folio · trang). */
export function billKey(b: { reservationId: number; folioReservationRoomId?: number | null; page: number }): string {
  return `${b.reservationId}:${b.folioReservationRoomId ?? ''}:${b.page}`;
}

/** trackBy của bảng chỉ đọc theo SỐ DÒNG (không theo số thứ tự — bảng đổi dòng thì không vẽ nhầm). */
export const trackByLineNo = (_index: number, r: { lineNo: number }): number => r.lineNo;
/** trackBy theo Id dòng. */
export const trackById = (_index: number, r: { id: number }): number => r.id;
/** trackBy theo khoá bill (đặt phòng · folio · trang). */
export const trackByBill = (_index: number, b: { reservationId: number; folioReservationRoomId?: number | null; page: number }): string => billKey(b);
/** trackBy bảng tổng hợp thuế theo loại thuế suất (một dòng mỗi loại). */
export const trackByTax = (_index: number, r: { taxRateType: unknown }): string => String(r.taxRateType);
/** trackBy theo một khoá chữ của dòng (vd mã khoá của nhà cung cấp). */
export const trackByKey = <K extends string>(key: K) => (_index: number, r: Record<K, unknown>): string => String(r[key]);

/** Bill DTO ⇒ bill gửi lên. */
export function toBillInput(b: EInvoiceBillDTO): EInvoiceBillInput {
  return { reservationId: b.reservationId, folioReservationRoomId: b.folioReservationRoomId ?? null, page: b.page };
}

/** Bỏ trùng danh sách bill, giữ thứ tự. */
export function distinctBills<T extends { reservationId: number; folioReservationRoomId?: number | null; page: number }>(bills: readonly T[]): T[] {
  const seen = new Set<string>();
  return bills.filter((b) => (seen.has(billKey(b)) ? false : (seen.add(billKey(b)), true)));
}

/** Chuỗi trống ⇒ null (gửi người mua đã cắt). */
export function clean(value: unknown): string | null {
  const t = String(value ?? '').trim();
  return t === '' ? null : t;
}

/**
 * Chuẩn hoá khối người mua trước khi gửi — đúng như máy chủ (EInvoiceBuyerRules.Normalize, decisions #38): bỏ trường mà kiểu người mua không dùng; người tiêu dùng không gửi gì ngoài kiểu;
 * loại giấy tờ chỉ khi có số (khách nước ngoài luôn là Hộ chiếu để máy chủ đòi hộ chiếu + quốc tịch).
 */
export function normalizeBuyer(b: Partial<EInvoiceBuyer>): EInvoiceBuyer {
  const kind = b.kind ?? null;
  const consumer = kind === BUYER_KIND.Consumer;
  const person = kind === BUYER_KIND.Individual;
  const unit = kind === BUYER_KIND.Organization;
  const sourceType = consumer ? BUYER_SOURCE.Manual : Number(b.sourceType ?? 0);
  const foreigner = person && Number(b.idType) === BUYER_ID_TYPE.Passport;
  const idCard = consumer || unit ? null : clean(b.idCard);
  return {
    sourceType,
    sourceId: sourceType === BUYER_SOURCE.Manual ? null : (b.sourceId ?? null),
    name: consumer ? '' : String(b.name ?? '').trim(),
    taxCode: consumer || person ? null : clean(b.taxCode),
    address: consumer ? null : clean(b.address),
    idCard,
    idType: foreigner ? BUYER_ID_TYPE.Passport : idCard ? (b.idType ?? BUYER_ID_TYPE.CitizenId) : null,
    budgetUnitCode: consumer || person ? null : clean(b.budgetUnitCode),
    email: consumer ? null : clean(b.email),
    kind,
    nationalityId: foreigner ? (b.nationalityId ?? null) : null,
  };
}

/** Câu lỗi của một ô người mua (validator trên ô) — null = hợp lệ. */
export interface BuyerFieldError { messageKey: string; }

const need = (value: unknown, messageKey: string): BuyerFieldError | null => (String(value ?? '').trim() === '' ? { messageKey } : null);

/** Đơn vị phải có mã số thuế HOẶC mã đơn vị quan hệ ngân sách — lỗi hiện ở CẢ HAI ô (decisions #38). */
export function organizationIdentityError(taxCode: unknown, budgetUnitCode: unknown): BuyerFieldError | null {
  return String(budgetUnitCode ?? '').trim() === '' ? need(taxCode, 'e-invoice.err.taxOrBudget') : null;
}

/**
 * Vướng của màn chi tiết khi dòng đã điều chỉnh tay (decisions #39): tổng hoá đơn (gồm thuế) phải BẰNG tổng tiền giao dịch nguồn. Khớp ⇒ null; lệch ⇒ ba số đã viết kiểu Việt cho câu báo.
 * Chưa biết tổng nguồn (null) ⇒ không kết luận (máy chủ vẫn chặn).
 */
export function totalMismatch(total: number, source: number | null | undefined): { total: string; source: string; diff: string } | null {
  if (source === null || source === undefined) return null;
  const diff = total - source;
  return diff ? { total: moneyText(total), source: moneyText(source), diff: (diff > 0 ? '+' : '') + moneyText(diff) } : null;
}

/** Tổng trước thuế / thuế / gồm thuế của một danh sách dòng. */
export function lineTotals(lines: readonly Pick<EInvoiceLineDTO, 'amountBeforeTax' | 'taxAmount'>[] | null | undefined): { before: number; tax: number; total: number } {
  const before = (lines ?? []).reduce((sum, l) => sum + l.amountBeforeTax, 0);
  const tax = (lines ?? []).reduce((sum, l) => sum + l.taxAmount, 0);
  return { before, tax, total: before + tax };
}

/** Tổng hợp thuế theo loại thuế suất từ danh sách dòng (bảng chỉ xem — đúng một dòng cho mỗi loại có dòng). */
export function summarizeTax(lines: readonly Pick<EInvoiceLineDTO, 'taxRateType' | 'amountBeforeTax' | 'taxAmount'>[]): EInvoiceTaxSummaryDTO[] {
  const byType = new Map<number, EInvoiceTaxSummaryDTO>();
  for (const line of lines) {
    const row = byType.get(line.taxRateType) ?? { taxRateType: line.taxRateType, totalAmountBeforeTax: 0, totalTaxAmount: 0 };
    row.totalAmountBeforeTax += line.amountBeforeTax;
    row.totalTaxAmount += line.taxAmount;
    byType.set(line.taxRateType, row);
  }
  return [...byType.values()].sort((a, b) => a.taxRateType - b.taxRateType);
}

/** Hai danh sách dòng có cùng nội dung sửa được không (sửa rồi trả về như cũ thì coi như chưa điều chỉnh). */
export function sameLines(a: readonly EInvoiceLineDTO[], b: readonly EInvoiceLineDTO[]): boolean {
  const key = (lines: readonly EInvoiceLineDTO[]): string =>
    JSON.stringify(lines.map((l) => [l.description, l.itemCode ?? '', l.unit, l.quantity, l.unitPrice, l.amountBeforeTax, l.taxRateType, l.taxAmount]));
  return key(a) === key(b);
}

/** Dòng đã điều chỉnh ⇒ dòng gửi lên (ĐỦ mọi dòng, kèm giao dịch nguồn; dòng mới có `lineNo` null). */
export function adjustedLineInputs(lines: readonly EInvoiceLineDTO[]): EInvoiceLineInput[] {
  return lines.map((l) => ({
    lineNo: l.originalLineNo !== undefined ? l.originalLineNo : l.lineNo,
    description: String(l.description ?? '').trim(),
    itemCode: clean(l.itemCode),
    unit: String(l.unit ?? '').trim(),
    quantity: l.quantity,
    unitPrice: l.unitPrice,
    amountBeforeTax: l.amountBeforeTax,
    taxRateType: l.taxRateType,
    taxAmount: l.taxAmount,
    sourceTransactionIds: l.sourceTransactionIds ?? [],
  }));
}

/** Trần khoảng ngày hoàn tất khi không tìm theo mã đặt phòng (EInvoiceRules — máy chủ từ chối quá 31 ngày). */
export const BILL_RANGE_MAX_DAYS = 31;

/** Khoảng ngày của hộp chọn bill quá rộng / thiếu (không áp khi tìm theo mã đặt phòng). */
export function billRangeTooLarge(from: unknown, to: unknown, bookingReference: unknown): boolean {
  if (String(bookingReference ?? '').trim()) return false;
  const a = toDateOnly(from);
  const b = toDateOnly(to);
  if (!a || !b) return true;
  return (Date.parse(b) - Date.parse(a)) / 86_400_000 + 1 > BILL_RANGE_MAX_DAYS;
}

/** Mã số thuế có đủ 10 hoặc 13 chữ số (chỉ cảnh báo — R-09-01-25). Trống ⇒ true. */
export function taxCodeFormatOk(taxCode: unknown): boolean {
  const s = String(taxCode ?? '').replace(/[\s-]/g, '');
  return s === '' || (/^\d+$/.test(s) && (s.length === 10 || s.length === 13));
}

/** Nút của một hoá đơn ở M6 (R-09-02-9, 10, 19, 21): bộ chuyển đổi một bước ⇒ «Ký và phát hành» thay «Ký»; Đã ký chưa thử ⇒ Phát hành; đã thử ⇒ Thử lại (khoá khi đủ số lần) + Đối soát (khi có tra cứu). */
export function signActions(row: Pick<EInvoiceListItemDTO, 'status' | 'issueAttemptCount'>, ctx: EInvoiceContextDTO | null): {
  sign: boolean; signIssue: boolean; issue: boolean; retry: boolean; retryLocked: boolean; reconcile: boolean; cancelSigned: boolean;
} {
  const draft = row.status === EINVOICE_STATUS.Draft;
  const signed = row.status === EINVOICE_STATUS.Signed;
  const oneStep = !!ctx?.hasAdapter && !!ctx?.isOneStep;
  const tried = (row.issueAttemptCount ?? 0) > 0;
  return {
    sign: draft && !oneStep,
    signIssue: draft && oneStep,
    issue: signed && !tried,
    retry: signed && tried,
    retryLocked: signed && tried && !!ctx && row.issueAttemptCount >= ctx.maxIssueAttempts,
    reconcile: signed && tried && !!ctx?.supportsQuery,
    cancelSigned: signed,
  };
}

/**
 * Khoá câu báo sau «Đối soát» theo KẾT CỤC (dev 2026-12-24, D8a): máy chủ trả OK cả khi nhà cung cấp CHƯA có hoá đơn, nên câu «Đã đối soát» chung dễ hiểu nhầm là xong.
 * Trạng thái dòng sau khi đối soát: Đã phát hành ⇒ «Đã đối soát: hoá đơn đã phát hành»; vẫn Đã ký ⇒ «Nhà cung cấp chưa có hoá đơn này — bấm Thử lại phát hành»; không biết ⇒ câu chung.
 * Vẫn Đã ký mà ĐÃ HẾT LƯỢT thử lại (`exhausted` — khi {@link retryExhaustedNote} khác null; nút Thử lại đã ẩn) ⇒ câu dẫn tới lối còn lại là «Huỷ hoá đơn đã ký» (dev 2026-12-24, R6).
 * Tham số: trạng thái dòng sau đối soát; hết lượt thử chưa (mặc định chưa). Hàm thuần.
 */
export function reconcileDoneKey(status: number | null | undefined, exhausted = false): string {
  if (status === EINVOICE_STATUS.Issued) return 'e-invoice.reconciledIssued';
  if (status === EINVOICE_STATUS.Signed) return exhausted ? 'e-invoice.reconciledNotFoundExhausted' : 'e-invoice.reconciledNotFound';
  return 'e-invoice.reconciled';
}

/**
 * Câu «hết lượt thử» của một hoá đơn Đã ký (dev 2026-12-24, D8b): đã thử n/N lần thì ẩn Thử lại — nói rõ vì sao và lối ra (Đối soát khi nhà cung cấp có tra cứu, hoặc Huỷ).
 * Trả null khi KHÔNG hết lượt (không hiện gì). Hàm thuần: nhận kết quả của {@link signActions} và ngữ cảnh.
 */
export function retryExhaustedNote(row: Pick<EInvoiceListItemDTO, 'status' | 'issueAttemptCount'>, ctx: EInvoiceContextDTO | null): { key: string; params: { n: number; max: number } } | null {
  if (!signActions(row, ctx).retryLocked || !ctx) return null;
  return { key: ctx.supportsQuery ? 'e-invoice.retryExhausted' : 'e-invoice.retryExhaustedNoQuery', params: { n: row.issueAttemptCount, max: ctx.maxIssueAttempts } };
}

/** Một dòng kết quả «Ký (N)»: ký xong hay lỗi kèm lý do (câu của máy chủ / câu mất phản hồi). */
export interface SignBatchEntry { id: number; displayNumber: string; ok: boolean; message?: string | null; }

/**
 * Gộp kết quả «Ký (N)» thành kết quả lô cho hộp kết quả lô của lõi (`reportBulk`): chỉ liệt kê dòng LỖI, mỗi dòng mang SỐ HOÁ ĐƠN + lý do (dev 2026-12-24, S10a). Hàm thuần.
 * `failedIds` = Id các dòng lỗi — màn GIỮ chọn các dòng này sau khi nạp lại để ký lại sau khi sửa.
 */
export function buildSignBatchResult(entries: readonly SignBatchEntry[]): {
  total: number; succeeded: number; failed: number; results: { id: number; name: string; success: false; error: { message: string } }[]; failedIds: number[];
} {
  const bad = entries.filter((e) => !e.ok);
  return {
    total: entries.length,
    succeeded: entries.length - bad.length,
    failed: bad.length,
    results: bad.map((e) => ({ id: e.id, name: e.displayNumber, success: false as const, error: { message: (e.message ?? '').trim() } })),
    failedIds: bad.map((e) => e.id),
  };
}

/** Nút của một hoá đơn ở M8 (R-09-03-3, 4, 17): điều chỉnh (Issued / Adjusted) · thay thế + huỷ (Issued). Khả năng bộ chuyển đổi chỉ khoá Điều chỉnh / Thay thế (Huỷ có lối ghi nhận tay — R-09-03-5). */
export function issuedActions(row: Pick<EInvoiceListItemDTO, 'status'>, ctx: EInvoiceContextDTO | null): { adjust: boolean; replace: boolean; cancel: boolean } {
  const issued = row.status === EINVOICE_STATUS.Issued;
  return {
    adjust: (issued || row.status === EINVOICE_STATUS.Adjusted) && !!ctx?.supportsAdjust,
    replace: issued && !!ctx?.supportsReplace,
    cancel: issued,
  };
}

/** Nháp điều chỉnh (mở M10 thay vì M5). */
export function isAdjustmentDraft(row: { relationType?: number | null; status: number }): boolean {
  return row.status === EINVOICE_STATUS.Draft && row.relationType === RELATION_TYPE.Adjustment;
}

/** 'yyyy-MM-dd' theo giờ địa phương từ Date / chuỗi; không đọc được ⇒ null. */
export function toDateOnly(value: unknown): string | null {
  const pad = (n: number) => String(n).padStart(2, '0');
  if (value instanceof Date) return Number.isNaN(value.getTime()) ? null : `${value.getFullYear()}-${pad(value.getMonth() + 1)}-${pad(value.getDate())}`;
  if (typeof value !== 'string' || value.length < 10) return null;
  return /^\d{4}-\d{2}-\d{2}/.test(value) ? value.slice(0, 10) : null;
}

/** 'dd/MM/yyyy' từ chuỗi ISO (yyyy-MM-dd…); không đọc được ⇒ '—'. */
export function dmy(value: string | null | undefined): string {
  if (!value || !/^\d{4}-\d{2}-\d{2}/.test(value)) return '—';
  return `${value.slice(8, 10)}/${value.slice(5, 7)}/${value.slice(0, 4)}`;
}

/** 'dd/MM/yyyy HH:mm' từ chuỗi ISO có giờ (yyyy-MM-ddTHH:mm…); không có giờ ⇒ chỉ ngày; không đọc được ⇒ '—'. */
export function dmyHm(value: string | null | undefined): string {
  const day = dmy(value);
  return day === '—' || !value || !/^\d{4}-\d{2}-\d{2}[T ]\d{2}:\d{2}/.test(value) ? day : `${day} ${value.slice(11, 16)}`;
}

/** Số tiền có dấu phân cách nghìn (vi-VN) cho ô chữ (ô thông tin chỉ đọc); trống ⇒ '0'. Dùng bộ định dạng của lõi. */
export function moneyText(value: number | null | undefined): string {
  return formatMoneyVi(Number(value ?? 0));
}

/** Số dòng âm (tiền trước thuế âm hoặc cả dòng âm — R-09-01-14). */
export function negativeLineCount(lines: readonly Pick<EInvoiceLineDTO, 'amountBeforeTax' | 'taxAmount'>[] | null | undefined): number {
  return (lines ?? []).filter((l) => l.amountBeforeTax < 0 || l.amountBeforeTax + l.taxAmount < 0).length;
}

/** Hoá đơn điều chỉnh khác đã phát hành của cùng gốc có tính vào «tổng sau điều chỉnh» không (đúng điều kiện máy chủ: Điều chỉnh + Issued / Adjusted, không phải nháp này). */
export function countsAsIssuedAdjustment(rel: { id: number; relationType?: number | null; status: number }, draftId: number): boolean {
  return rel.id !== draftId && rel.relationType === RELATION_TYPE.Adjustment && (rel.status === EINVOICE_STATUS.Issued || rel.status === EINVOICE_STATUS.Adjusted);
}

/** Tổng sau điều chỉnh = tổng gốc + các điều chỉnh đã phát hành + nháp này (R-09-03-8); chưa biết đủ số ⇒ null. */
export function totalAfterAdjust(original: number | null | undefined, issued: number | null | undefined, draft: number): number | null {
  return original == null || issued == null ? null : original + issued + draft;
}
