// shift-cash-movement.util.ts — HÀM THUẦN của module Nộp két và chi tiền mặt (MOD-10 · F-10-08, #27; không Angular / DOM; test node `scripts/tests/shift-cash-movement-util.test.mjs`).
// Nội dung: kiểm số tiền / lý do / người nhận (câu KHỚP máy chủ — ShiftCashMovementRules), trạng thái nút theo ca (R-10-08-2), thân lệnh ĐỦ trường (lessons #13), «dấu» nội dung cho RequestIntent (lessons #22),
// kết cục lệnh ghi, dừng sau await (lessons #25), khoảng ngày lọc, nhãn trạng thái. ĐẾM MÙ: không hàm nào cộng tiền (R-10-08-9).

import {
  AddPayload, DecidePayload, SCM_APPROVAL, SCM_CODES, SCM_MONEY_MAX, SCM_RECIPIENT_MAX, SCM_SHIFT_STATUS, SCM_TEXT_MAX, SCM_TYPE, ShiftCashMovementContextDTO, ShiftCashMovementDTO, VoidPayload,
} from './shift-cash-movement.model';

// ── Ô nhập (R-10-08-4…6, 12, 16) ──

/** Chuỗi rỗng sau khi cắt hai đầu ⇒ null. */
export function cleanText(value: unknown): string | null {
  if (typeof value !== 'string') return null;
  const text = value.trim();
  return text === '' ? null : text;
}

/** Số tiền đồng nguyên TỪ 1, tối đa 13 chữ số (đúng `ShiftCashMovementRules.IsValidAmount`). */
export function isValidAmount(value: unknown): boolean {
  return typeof value === 'number' && Number.isFinite(value) && value >= 1 && value <= SCM_MONEY_MAX && Math.trunc(value) === value;
}

/** Lỗi «quá dài» đếm theo giá trị ĐÃ CẮT khoảng trắng hai đầu (cùng cách máy chủ đếm — dev chốt Q2 vòng sửa #27): trả khoá lỗi chuẩn `maxlength` cho ct-field, hoặc null. */
export function trimmedMaxLength(value: unknown, max: number): { maxlength: { requiredLength: number; actualLength: number } } | null {
  const text = cleanText(value);
  return text !== null && text.length > max ? { maxlength: { requiredLength: max, actualLength: text.length } } : null;
}

/** Lý do / ghi chú bắt buộc 1–500 sau khi cắt: trả lỗi hoặc null. */
export function noteIssue(value: unknown): 'required' | 'tooLong' | null {
  const text = cleanText(value);
  if (text === null) return 'required';
  return text.length > SCM_TEXT_MAX ? 'tooLong' : null;
}

/** Người nhận: chỉ Nộp két, ≤ 200 sau khi cắt; khoản Chi KHÔNG gửi (máy chủ từ chối). */
export function recipientIssue(type: number, value: unknown): 'notAllowed' | 'tooLong' | null {
  const text = cleanText(value);
  if (text === null) return null;
  if (type !== SCM_TYPE.NopKet) return 'notAllowed';
  return text.length > SCM_RECIPIENT_MAX ? 'tooLong' : null;
}

// ── Nút theo ca (R-10-08-2, UI M1) ──

export interface AddState {
  /** Hai nút Nộp két / Chi tiền mặt bấm được. */
  enabled: boolean;
  /** Khoá i18n của tooltip khi khoá (null khi bấm được). */
  reasonKey: string | null;
}

/** Hai nút ghi khoản: chỉ khi có ca Open; chưa có ca ⇒ «Bạn chưa mở ca»; ca PendingClose ⇒ «Ca đang chờ duyệt đóng…»; chưa nạp ngữ cảnh ⇒ khoá. */
export function addState(context: ShiftCashMovementContextDTO | null): AddState {
  if (!context) return { enabled: false, reasonKey: 'shift-cash-movement.loading' };
  if (!context.hasShift) return { enabled: false, reasonKey: 'shift-cash-movement.err.noShift' };
  if (context.shiftStatus === SCM_SHIFT_STATUS.PendingClose) return { enabled: false, reasonKey: 'shift-cash-movement.err.pendingClose' };
  return context.shiftStatus === SCM_SHIFT_STATUS.Open ? { enabled: true, reasonKey: null } : { enabled: false, reasonKey: 'shift-cash-movement.err.noShift' };
}

/** Nút Huỷ khoản trên dòng (R-10-08-12 / 14): khoản chưa huỷ, không Bị từ chối, của ca Open (bảng 1 chỉ có ca của chính người dùng). */
export function canVoid(row: Pick<ShiftCashMovementDTO, 'isVoided' | 'approvalStatus' | 'shiftStatus'>): boolean {
  return !row.isVoided && row.approvalStatus !== SCM_APPROVAL.Rejected && row.shiftStatus === SCM_SHIFT_STATUS.Open;
}

/** Nút Xác nhận / Từ chối trên dòng (R-10-08-15 / 16): khoản Chi Chờ xác nhận chưa huỷ và KHÔNG do chính người xem chi. */
export function canDecide(row: Pick<ShiftCashMovementDTO, 'isMine' | 'isVoided' | 'approvalStatus' | 'type'>): boolean {
  return !row.isMine && !row.isVoided && row.type === SCM_TYPE.ChiTienMat && row.approvalStatus === SCM_APPROVAL.Pending;
}

// ── Nhãn ──

/** Khoá i18n của loại khoản. */
export function typeKey(type: number): string {
  return type === SCM_TYPE.NopKet ? 'drop' : type === SCM_TYPE.ChiTienMat ? 'payout' : 'unknown';
}

/** Khoá i18n của trạng thái xác nhận (null ⇒ «—»). */
export function approvalKey(status: number | null | undefined): string | null {
  if (status === null || status === undefined) return null;
  return ['pending', 'confirmed', 'rejected'][status] ?? 'unknown';
}

// ── Thân lệnh (LUÔN đủ trường — lessons #13) ──

/** Thân Ghi khoản: loại theo nút đã bấm (cố định), số tiền đã kiểm, lý do cắt, người nhận CHỈ Nộp két (khoản Chi luôn null). */
export function buildAddPayload(type: number, raw: Record<string, unknown>, requestId: string): AddPayload {
  const amount = typeof raw['amount'] === 'number' && Number.isFinite(raw['amount']) ? (raw['amount'] as number) : null;
  return {
    type,
    amount,
    reason: cleanText(raw['reason']),
    recipient: type === SCM_TYPE.NopKet ? cleanText(raw['recipient']) : null,
    requestId,
  };
}

/** Thân Huỷ khoản. */
export function buildVoidPayload(movementId: number | null, reason: unknown, requestId: string): VoidPayload {
  return { movementId, voidReason: cleanText(reason), requestId };
}

/** Thân Xác nhận / Từ chối. */
export function buildDecidePayload(movementId: number | null, note: unknown, requestId: string): DecidePayload {
  return { movementId, decisionNote: cleanText(note), requestId };
}

/** «Dấu» nội dung của một lệnh (bỏ requestId; khoá sắp xếp) — đổi nội dung ở hộp đang mở ⇒ dấu khác (lessons #22). */
export function fingerprintOf(payload: object): string {
  const copy = { ...(payload as Record<string, unknown>) };
  delete copy['requestId'];
  return JSON.stringify(Object.keys(copy).sort().map((k) => [k, copy[k] ?? null]));
}

// ── Kết cục lệnh ghi ──

export type OutcomeKind = 'ok' | 'dup' | 'state' | 'busy' | 'field' | 'blocked' | 'other';

/** Phân loại phản hồi cho giao diện: giữ hộp + giữ giá trị ở mọi trường hợp lỗi; `state` ⇒ màn nạp lại. */
export function outcomeKind(ok: boolean, code: string, field: string): OutcomeKind {
  if (ok) return code === SCM_CODES.Dup ? 'dup' : 'ok';
  if (code === SCM_CODES.State) return 'state';
  if (code === SCM_CODES.Busy) return 'busy';
  if (field) return 'field';
  if (code) return 'blocked';
  return 'other';
}

/** Tên ô của form tương ứng tên trường máy chủ trả (`Amount` ⇒ `amount`). */
export function formFieldOf(serverField: string): string {
  return serverField ? serverField.charAt(0).toLowerCase() + serverField.slice(1) : '';
}

/** Dừng sau `await` (lessons #25): hộp đã đóng, đổi khách sạn / tài khoản giữa chừng, hoặc hộp «bỏ thay đổi» đang mở. */
export function mustStop(destroyed: boolean, turnBefore: unknown, turnNow: unknown, unsavedDialogOpen: boolean): boolean {
  return destroyed || unsavedDialogOpen || turnBefore !== turnNow;
}

/** Bản đọc lại ngữ cảnh CHỈ được gộp khi còn cùng khách sạn của lượt gửi (lessons #25). */
export function sameHotelTurn(turnBefore: unknown, turnNow: unknown): boolean {
  return turnBefore === turnNow;
}

/** Quyền của controller FAIL-CLOSED: hành động khai mà DB chưa có RoleAction nhận khoá giả ⇒ nút ẩn. */
export function failClosedRoleKeys<T extends Record<string, string | number>>(roleKey: T, declared: boolean, actions: readonly string[]): T {
  const keys = roleKey as Record<string, string | number>;
  if (declared) for (const a of actions) keys[a] ??= `__no-role-${a}__`;
  return roleKey;
}

// ── Bộ lọc ngày (Giờ ghi) ──

/** Chuẩn hoá giá trị ô ngày (chuỗi `yyyy-MM-dd…` hoặc Date) về `yyyy-MM-dd`; không đọc được ⇒ null. */
export function dateOnly(value: unknown): string | null {
  if (value instanceof Date && !Number.isNaN(value.getTime())) {
    const p = (n: number) => String(n).padStart(2, '0');
    return `${value.getFullYear()}-${p(value.getMonth() + 1)}-${p(value.getDate())}`;
  }
  if (typeof value === 'string' && /^\d{4}-\d{2}-\d{2}/.test(value)) return value.slice(0, 10);
  return null;
}

/** Giờ máy chủ (UTC+7, chuỗi ISO không múi giờ) ⇒ `dd/MM/yyyy HH:mm` (đọc thẳng chữ số, không đổi múi giờ); trống / sai ⇒ «—». */
export function formatDateTime(value: unknown): string {
  if (typeof value !== 'string') return '—';
  const m = /^(\d{4})-(\d{2})-(\d{2})[T ](\d{2}):(\d{2})/.exec(value);
  return m ? `${m[3]}/${m[2]}/${m[1]} ${m[4]}:${m[5]}` : '—';
}

/** Khoảng ngày sai: Đến < Từ (khoá BE `createdDateFrom` / `createdDateTo` — lessons #23). */
export function dateRangeInvalid(params: Record<string, unknown>): boolean {
  const from = dateOnly(params['createdDateFrom']);
  const to = dateOnly(params['createdDateTo']);
  return from !== null && to !== null && to < from;
}
