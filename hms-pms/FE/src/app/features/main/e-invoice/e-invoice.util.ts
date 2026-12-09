// e-invoice.util.ts — hàm THUẦN của module Hoá đơn điện tử (kiểm được bằng node, không Angular): quyền fail-closed, dừng sau await (lessons #25), dấu RequestId (lessons #22, KHÔNG chứa dữ liệu
// cá nhân — chữ tự do / người mua ở dạng BĂM), lý do 5…500, ẩn / hiện nút theo trạng thái + khả năng bộ chuyển đổi (R-09-02-9, 19, 21; R-09-03-3, 4, 13, 17), vướng Chặn / Cảnh báo.

import {
  EINVOICE_STATUS, EInvoiceBillDTO, EInvoiceBillInput, EInvoiceBuyer, EInvoiceContextDTO, EInvoiceIssueDTO, EInvoiceListItemDTO, REASON_MAX, REASON_MIN, RELATION_TYPE,
} from './e-invoice.model';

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

/** Chuẩn hoá khối người mua trước khi gửi (đủ trường — lessons #13); loại giấy tờ chỉ khi có số. */
export function normalizeBuyer(b: Partial<EInvoiceBuyer>): EInvoiceBuyer {
  const idCard = clean(b.idCard);
  const sourceType = Number(b.sourceType ?? 0);
  return {
    sourceType,
    sourceId: sourceType === 0 ? null : (b.sourceId ?? null),
    name: String(b.name ?? '').trim(),
    taxCode: clean(b.taxCode),
    address: clean(b.address),
    idCard,
    idType: idCard ? (b.idType ?? null) : null,
    budgetUnitCode: clean(b.budgetUnitCode),
    email: clean(b.email),
  };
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
