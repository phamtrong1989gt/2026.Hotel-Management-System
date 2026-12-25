// partner-receipt.util.ts — HÀM THUẦN của module Thu công nợ đối tác (MOD-08 · F-08-11, #32; không Angular / DOM; test node `scripts/tests/partner-receipt-util.test.mjs`).
// Nội dung: kiểm số tiền / phân bổ (câu KHỚP máy chủ — PartnerReceiptRules), đề xuất phân bổ CŨ NHẤT TRƯỚC (R-08-11-23, cùng PartnerDebtMath.SuggestOldestFirst), tóm tắt tổng / dư,
// điều kiện nút (R-08-11-41, 36), thân lệnh ĐỦ trường (lessons #13), «dấu» nội dung cho RequestIntent (lessons #22), kết cục lệnh ghi, dừng sau await (lessons #25).

import { AllocationInput, CreatePayload, PR_CODES, PR_KIND, PR_MAX_ALLOCATIONS, PR_MONEY_MAX, PR_TEXT_MAX, PartnerDebtSummaryDTO, PartnerReceiptItemDTO, PartnerReceivableLineDTO, ReversePayload } from './partner-receipt.model';

// ── Ô nhập ──

/** Chuỗi rỗng sau khi cắt hai đầu ⇒ null. */
export function cleanText(value: unknown): string | null {
  if (typeof value !== 'string') return null;
  const text = value.trim();
  return text === '' ? null : text;
}

/** Số nguyên hữu hạn. */
function isWhole(value: unknown): value is number {
  return typeof value === 'number' && Number.isFinite(value) && Math.trunc(value) === value;
}

/** Số tiền phiếu: nguyên đồng 1..9,999,999,999,999 (đúng `PartnerReceiptRules.IsValidAmount`). */
export function isValidAmount(value: unknown): boolean {
  return isWhole(value) && value >= 1 && value <= PR_MONEY_MAX;
}

/** Số phân bổ một dòng hợp lệ: trống / 0 (bỏ dòng) hoặc nguyên đồng 1..phần còn nợ (R-08-11-25). */
export function allocationValid(value: unknown, outstanding: number): boolean {
  if (value === null || value === undefined || value === '') return true;
  return isWhole(value) && value >= 0 && value <= outstanding;
}

/** Độ dài tính trên chữ ĐÃ CẮT hai đầu (máy chủ cắt rồi mới đếm — R-08-11-20 / 22 / 35): lỗi `maxlength` cho validator của form, hoặc null. */
export function trimmedMaxLength(value: unknown, max: number = PR_TEXT_MAX): { maxlength: { requiredLength: number; actualLength: number } } | null {
  const text = cleanText(value);
  return text !== null && text.length > max ? { maxlength: { requiredLength: max, actualLength: text.length } } : null;
}

// ── Phân bổ (R-08-11-23…28) ──

/**
 * Đề xuất phân bổ `amount` vào các dòng còn nợ từ cũ nhất (DateSystem rồi TransactionId tăng), mỗi dòng tối đa phần còn nợ, tối đa 200 dòng — cùng thuật toán với máy chủ.
 * @returns «transactionId → số phân bổ» (chỉ dòng > 0).
 */
export function autoAllocate(lines: readonly PartnerReceivableLineDTO[], amount: unknown, max: number = PR_MAX_ALLOCATIONS): Record<number, number> {
  const result: Record<number, number> = {};
  let left = isWhole(amount) && amount > 0 ? amount : 0;
  const ordered = [...lines].filter((x) => x.outstanding > 0).sort((a, b) => (a.dateSystem < b.dateSystem ? -1 : a.dateSystem > b.dateSystem ? 1 : a.transactionId - b.transactionId));
  let count = 0;
  for (const line of ordered) {
    if (left <= 0 || count >= max) break;
    const take = Math.min(left, line.outstanding);
    result[line.transactionId] = take;
    left -= take;
    count += 1;
  }
  return result;
}

export interface AllocationSummary {
  /** Tổng phân bổ (A). */
  total: number;
  /** Dư chưa phân bổ của phiếu (C = B − A, không âm). */
  left: number;
  /** A vượt B (chữ đỏ, khoá nút — R-08-11-24). */
  over: boolean;
  /** Số dòng khác 0. */
  count: number;
  /** Quá 200 dòng (R-08-11-27). */
  tooMany: boolean;
  /** Có dòng sai (âm / lẻ / vượt phần còn nợ — R-08-11-25). */
  invalid: boolean;
}

/** Tóm tắt dòng «Tổng phân bổ [A] / Số tiền phiếu [B] · Dư chưa phân bổ của phiếu [C]». Dòng trùng không có (mỗi giao dịch một ô). */
export function allocationSummary(values: Readonly<Record<number, unknown>>, lines: readonly PartnerReceivableLineDTO[], amount: unknown): AllocationSummary {
  const outstanding = new Map(lines.map((x) => [x.transactionId, x.outstanding]));
  let total = 0;
  let count = 0;
  let invalid = false;
  for (const [key, value] of Object.entries(values)) {
    if (!allocationValid(value, outstanding.get(Number(key)) ?? 0)) { invalid = true; continue; }
    if (isWhole(value) && value > 0) { total += value; count += 1; }
  }
  const b = isWhole(amount) ? amount : 0;
  return { total, left: Math.max(b - total, 0), over: total > b, count, tooMany: count > PR_MAX_ALLOCATIONS, invalid };
}

/** Dòng phân bổ của lệnh: chỉ dòng > 0, sắp theo giao dịch (máy chủ bỏ dòng 0 — R-08-11-26). */
export function allocationLines(values: Readonly<Record<number, unknown>>): AllocationInput[] {
  return Object.entries(values)
    .filter(([, v]) => isWhole(v) && (v as number) > 0)
    .map(([k, v]) => ({ transactionId: Number(k), amount: v as number }))
    .sort((a, b) => a.transactionId - b.transactionId);
}

// ── Điều kiện nút (R-08-11-36, 41) ──

/** Nút «Thu công nợ»: không phải Khách lẻ, công nợ > 0, đã có ngày hệ thống. */
export function canReceive(summary: Pick<PartnerDebtSummaryDTO, 'isDefault' | 'debt' | 'systemDate'> | null): boolean {
  return !!summary && !summary.isDefault && summary.debt > 0 && !!summary.systemDate;
}

/** Nút «Đảo phiếu» trên dòng: chỉ phiếu thu (Kind 0) chưa bị đảo. */
export function canReverse(row: Pick<PartnerReceiptItemDTO, 'kind' | 'isReversed'> | null): boolean {
  return !!row && row.kind === PR_KIND.Receipt && !row.isReversed;
}

export interface CreateBlock {
  amountInvalid: boolean;
  overDebt: boolean;
  refMissing: boolean;
  allocationOver: boolean;
  allocationInvalid: boolean;
  tooMany: boolean;
}

/** Lý do khoá «Xác nhận thực hiện» (R-08-11-41) — máy chủ kiểm lại mọi điều. */
export function createBlock(input: { amount: unknown; debt: number; requireRef: boolean; paymentRef: unknown; summary: AllocationSummary }): CreateBlock {
  const valid = isValidAmount(input.amount);
  return {
    amountInvalid: !valid,
    overDebt: valid && (input.amount as number) > input.debt,
    refMissing: input.requireRef && cleanText(input.paymentRef) === null,
    allocationOver: input.summary.over,
    allocationInvalid: input.summary.invalid,
    tooMany: input.summary.tooMany,
  };
}

/** Lỗi NHÓM của form hộp lập phiếu (gắn vào form footer ⇒ nút «Xác nhận thực hiện» khoá): tổng phân bổ vượt số tiền, quá 200 dòng, có dòng sai (R-08-11-24…27). */
export function allocationGroupError(summary: AllocationSummary): { allocation: { over: boolean; tooMany: boolean; invalid: boolean } } | null {
  return summary.over || summary.tooMany || summary.invalid ? { allocation: { over: summary.over, tooMany: summary.tooMany, invalid: summary.invalid } } : null;
}

/** Có lý do khoá nào không. */
export function isBlocked(block: CreateBlock): boolean {
  return Object.values(block).some(Boolean);
}

// ── Nhãn ──

/** Khoá i18n trạng thái phiếu (PT.DaGhi / PT.DaDao); phiếu đảo ⇒ null (trống — UI-08-11-6). */
export function statusKey(row: Pick<PartnerReceiptItemDTO, 'kind' | 'isReversed'>): string | null {
  if (row.kind !== PR_KIND.Receipt) return null;
  return row.isReversed ? 'reversed' : 'recorded';
}

/**
 * Tham số để gọi TÊN một phiếu thu bằng chữ đọc được: «Phiếu thu ngày 12/12/2026 (500.000)» (ngày + số tiền) thay cho «Phiếu 15» (dev 2026-12-24, S1f). Id phiếu KHÔNG lên chữ chính;
 * Id chỉ giữ làm SỐ CHỨNG TỪ ở báo cáo giao dịch (decisions D16). `money` là bộ định dạng tiền có sẵn của nơi gọi (hàm này thuần, không kéo lõi vào).
 */
export function receiptNameParams(dateSystem: string | null | undefined, amount: number | null | undefined, money: (value: number) => string): { date: string; amount: string } {
  return { date: formatDate(dateSystem), amount: typeof amount === 'number' && Number.isFinite(amount) ? money(amount) : '—' };
}

/**
 * TÊN đọc được của MỘT dòng ở bảng phiếu thu — nhãn đọc màn hình của nút mở rộng, dòng chân của phần mở rộng, tiêu đề nhật ký (dev 2026-12-24, S1f; review độc lập R12-C):
 * phiếu thu ⇒ «Phiếu thu ngày 12/12/2026 (500.000)»; dòng ĐẢO ⇒ «Đảo phiếu thu ngày 12/12/2026 (500.000)» (ngày của phiếu GỐC) — KHÔNG trùng tên với phiếu gốc;
 * không thấy phiếu gốc (nằm ở trang khác của bảng) ⇒ «Đảo một phiếu thu (500.000)» (số tiền phiếu đảo = phiếu gốc vì đảo toàn phần).
 * @param row dòng cần gọi tên. @param original phiếu gốc của dòng đảo nếu thấy trong trang đang hiện (bỏ qua với phiếu thu).
 * @param translate bộ dịch khoá i18n. @param money bộ định dạng tiền có sẵn của nơi gọi.
 */
export function receiptName(
  row: Pick<PartnerReceiptItemDTO, 'kind' | 'dateSystem' | 'amount'>, original: Pick<PartnerReceiptItemDTO, 'dateSystem' | 'amount'> | null | undefined,
  translate: (key: string, params?: object) => string, money: (value: number) => string,
): string {
  if (row.kind !== PR_KIND.Reversal) return translate('partner-receipt.detail.title', receiptNameParams(row.dateSystem, row.amount, money));
  return original
    ? translate('partner-receipt.detail.reversalOf', receiptNameParams(original.dateSystem, original.amount, money))
    : translate('partner-receipt.detail.reversalOfUnknown', { amount: receiptNameParams(null, row.amount, money).amount });
}

/** Phiếu GỐC của một dòng đảo trong danh sách đang hiện (theo `reversesReceiptId`); phiếu thu thường hoặc không thấy ⇒ undefined. */
export function originalOfReversal<T extends Pick<PartnerReceiptItemDTO, 'id' | 'kind' | 'reversesReceiptId'>>(row: Pick<PartnerReceiptItemDTO, 'kind' | 'reversesReceiptId'>, rows: readonly T[]): T | undefined {
  return row.kind === PR_KIND.Reversal && row.reversesReceiptId !== null ? rows.find((r) => r.id === row.reversesReceiptId) : undefined;
}

/** Ngày `yyyy-MM-dd…` ⇒ `dd/MM/yyyy`; trống ⇒ «—». */
export function formatDate(value: string | null | undefined): string {
  if (!value) return '—';
  const m = /^(\d{4})-(\d{2})-(\d{2})/.exec(value);
  return m ? `${m[3]}/${m[2]}/${m[1]}` : '—';
}

/** Ngày giờ `yyyy-MM-ddTHH:mm…` ⇒ `dd/MM/yyyy HH:mm`. */
export function formatDateTime(value: string | null | undefined): string {
  if (!value) return '—';
  const m = /^(\d{4})-(\d{2})-(\d{2})[T ](\d{2}):(\d{2})/.exec(value);
  return m ? `${m[3]}/${m[2]}/${m[1]} ${m[4]}:${m[5]}` : formatDate(value);
}

// ── Thân lệnh (LUÔN đủ trường — lessons #13) ──

/** Thân K20: số tiền đã kiểm, mã / ghi chú cắt, dòng phân bổ > 0, `expectedDate` = ngày hệ thống lúc mở hộp. */
export function buildCreatePayload(partnerId: number, raw: Record<string, unknown>, values: Readonly<Record<number, unknown>>, expectedDate: string | null, confirmDuplicateRef: boolean, requestId: string): CreatePayload {
  const amount = typeof raw['amount'] === 'number' && Number.isFinite(raw['amount']) ? (raw['amount'] as number) : null;
  const serviceId = typeof raw['serviceId'] === 'number' && Number.isFinite(raw['serviceId']) ? (raw['serviceId'] as number) : null;
  return {
    partnerId,
    serviceId,
    amount,
    paymentRef: cleanText(raw['paymentRef']),
    note: cleanText(raw['note']),
    allocations: allocationLines(values),
    confirmDuplicateRef,
    expectedDate,
    requestId,
  };
}

/** Thân K21. */
export function buildReversePayload(receiptId: number | null, reason: unknown, expectedDate: string | null, requestId: string): ReversePayload {
  return { receiptId, reason: cleanText(reason), expectedDate, requestId };
}

/** «Dấu» nội dung (bỏ requestId và cờ xác nhận trùng mã — cùng ý định) — đổi nội dung ở hộp đang mở ⇒ dấu khác (lessons #22). */
export function fingerprintOf(payload: object): string {
  const copy = { ...(payload as Record<string, unknown>) };
  delete copy['requestId'];
  delete copy['confirmDuplicateRef'];
  return JSON.stringify(Object.keys(copy).sort().map((k) => [k, copy[k] ?? null]));
}

// ── Kết cục lệnh ghi ──

export type OutcomeKind = 'ok' | 'dup' | 'state' | 'busy' | 'day' | 'dupRef' | 'field' | 'blocked' | 'other';

/** Phân loại phản hồi: giữ hộp + giá trị ở mọi lỗi; `state` ⇒ nạp lại ngữ cảnh, mã mới; `day` ⇒ làm mới ngày; `dupRef` ⇒ hỏi rồi gửi lại cùng mã. */
export function outcomeKind(ok: boolean, code: string, field: string): OutcomeKind {
  if (ok) return code === PR_CODES.Dup ? 'dup' : 'ok';
  if (code === PR_CODES.State) return 'state';
  if (code === PR_CODES.Busy) return 'busy';
  if (code === PR_CODES.Day) return 'day';
  if (code === PR_CODES.DupRef) return 'dupRef';
  if (field) return 'field';
  if (code) return 'blocked';
  return 'other';
}

/** Tên ô của form tương ứng tên trường máy chủ (`Amount` ⇒ `amount`). */
export function formFieldOf(serverField: string): string {
  return serverField ? serverField.charAt(0).toLowerCase() + serverField.slice(1) : '';
}

/** Dừng sau `await` (lessons #25): hộp đã đóng, đổi khách sạn / tài khoản giữa chừng, hoặc hộp «bỏ thay đổi» đang mở. */
export function mustStop(destroyed: boolean, turnBefore: unknown, turnNow: unknown, unsavedDialogOpen: boolean): boolean {
  return destroyed || unsavedDialogOpen || turnBefore !== turnNow;
}

/** Bản đọc về CHỈ được gộp khi còn cùng khách sạn của lượt gọi (lessons #25). */
export function sameHotelTurn(turnBefore: unknown, turnNow: unknown): boolean {
  return turnBefore === turnNow;
}

/** Quyền của controller FAIL-CLOSED: hành động khai mà DB chưa có RoleAction nhận khoá giả ⇒ nút ẩn. */
export function failClosedRoleKeys<T extends Record<string, string | number>>(roleKey: T, declared: boolean, actions: readonly string[]): T {
  const keys = roleKey as Record<string, string | number>;
  if (declared) for (const a of actions) keys[a] ??= `__no-role-${a}__`;
  return roleKey;
}

