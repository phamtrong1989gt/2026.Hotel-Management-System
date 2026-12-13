// e-invoice-log.util.ts — hàm THUẦN của tra cứu hoá đơn (F-09-06): đóng hộp khi khách sạn THẬT SỰ đổi (A-145), tham số «Hoá đơn cần xem lại» (R-09-06-10), nhãn payload (R-09-06-24), quyền fail-closed (RD-75).

import { NIGHT_CHECK, SUMMARY_ONLY_ACTIONS, EInvoiceNightCheckValue } from './e-invoice-log.model';

/** Khoá tham số URL / BE của bộ lọc «Hoá đơn cần xem lại». */
export const NIGHT_PARAM_KEYS = ['nightCheckFilter', 'nightCheckDate', 'signedFrom', 'signedTo'] as const;

/** FAIL-CLOSED quyền (RD-75): controller đã khai trong danh mục mà thiếu khoá hành động ⇒ đặt khoá không ai có. */
export function failClosedRoleKeys<T extends Record<string, string | number>>(roleKey: T, declared: boolean, actions: readonly string[]): T {
  const keys = roleKey as Record<string, string | number>;
  if (declared) for (const a of actions) keys[a] ??= `__no-role-${a}__`;
  return roleKey;
}

/** Dừng sau một `await` (lessons #25): màn / hộp đã đóng hoặc khách sạn đã đổi. */
export function mustStop(destroyed: boolean, departmentBefore: number | null | undefined, departmentNow: number | null | undefined): boolean {
  return destroyed || (departmentBefore ?? 0) !== (departmentNow ?? 0);
}

/** Đổi ngữ cảnh khi hộp đang mở: CHỈ phản ứng khi khách sạn THẬT SỰ đổi (A-145 / A-146) — làm mới tài khoản cùng khách sạn không đóng hộp. */
export function hotelReallyChanged(kind: string, closed: boolean, openedDepartment: number | null | undefined, currentDepartment: number | null | undefined): boolean {
  return kind === 'account' && !closed && (openedDepartment ?? 0) !== (currentDepartment ?? 0);
}

/** Bộ lọc «Hoá đơn cần xem lại» đang bật (giá trị khác Không lọc). */
export function nightCheckActive(params: Record<string, unknown>): boolean {
  const v = Number(params['nightCheckFilter'] ?? NIGHT_CHECK.None);
  return Number.isFinite(v) && v !== NIGHT_CHECK.None;
}

/**
 * Ghi giá trị hộp M7 vào `params` (R-09-06-10): Không lọc ⇒ xoá cả bốn khoá; Ngày D chỉ cho Lệch nguồn / Nháp của đơn hoàn tất; hai mốc ký chỉ cho Lệch nguồn.
 * Trả về: params mới (không sửa đối tượng vào).
 */
export function applyNightCheck(params: Record<string, unknown>, value: EInvoiceNightCheckValue): Record<string, unknown> {
  const next: Record<string, unknown> = { ...params };
  for (const k of NIGHT_PARAM_KEYS) delete next[k];
  const filter = Number(value.nightCheckFilter ?? NIGHT_CHECK.None);
  if (filter === NIGHT_CHECK.None) return next;
  next['nightCheckFilter'] = filter;
  if ((filter === NIGHT_CHECK.SourceMismatch || filter === NIGHT_CHECK.DraftOfCompletedOrder) && value.nightCheckDate) next['nightCheckDate'] = value.nightCheckDate;
  if (filter === NIGHT_CHECK.SourceMismatch) {
    if (value.signedFrom) next['signedFrom'] = value.signedFrom;
    if (value.signedTo) next['signedTo'] = value.signedTo;
  }
  return next;
}

/** Mốc đầu sau mốc cuối (lỗi «Mốc đầu không được sau mốc cuối» — R-09-06-10). */
export function signedRangeInvalid(from: string | null | undefined, to: string | null | undefined): boolean {
  if (!from || !to) return false;
  const a = new Date(from).getTime();
  const b = new Date(to).getTime();
  return Number.isFinite(a) && Number.isFinite(b) && a > b;
}

/** Hành động xem file (7, 8): hộp nội dung chỉ có MỘT khối «Tóm tắt» (R-09-06-24). */
export function isSummaryOnly(action: number | null | undefined): boolean {
  return action != null && SUMMARY_ONLY_ACTIONS.includes(Number(action));
}

/** Nút «Xem nội dung»: dòng có payload VÀ người dùng có quyền ViewPayload (R-09-06-23; không có quyền ⇒ không có nút, không hiện nút khoá). */
export function canViewPayload(row: { hasPayload?: boolean } | null | undefined, hasPermission: boolean): boolean {
  return !!row?.hasPayload && hasPermission;
}

/** Mã tra cứu của tab Bill đã lập hoá đơn: cần ít nhất một (R-09-06-28); mã giao dịch phải là số nguyên dương. */
export function lockLookup(bookingReference: string | null | undefined, transactionId: string | number | null | undefined): { bookingReference: string | null; transactionId: number | null } | null {
  const ref = (bookingReference ?? '').trim();
  const raw = String(transactionId ?? '').trim();
  const tx = /^\d{1,9}$/.test(raw) ? Number(raw) : null;
  if (!ref && tx == null) return null;
  return { bookingReference: ref || null, transactionId: tx };
}

/** Một khoảng ký (hai mốc của bộ lọc «Hoá đơn cần xem lại» loại 1). */
export interface SignedRange { signedFrom: string | null; signedTo: string | null; }

/** Phần ngày (năm, tháng, ngày) của một giá trị ngày: chuỗi «yyyy-MM-dd…» lấy 10 ký tự đầu; Date lấy theo giờ máy; lạ ⇒ null. */
function dayParts(day: unknown): [number, number, number] | null {
  if (day instanceof Date) return Number.isNaN(day.getTime()) ? null : [day.getFullYear(), day.getMonth() + 1, day.getDate()];
  const m = /^(\d{4})-(\d{2})-(\d{2})/.exec(String(day ?? ''));
  return m ? [Number(m[1]), Number(m[2]), Number(m[3])] : null;
}

/** «yyyy-MM-ddT00:00:00» của một ngày (giờ địa phương, cùng dạng máy chủ trả). */
function midnight(y: number, m: number, d: number): string {
  const dt = new Date(y, m - 1, d);
  const p = (n: number) => String(n).padStart(2, '0');
  return `${dt.getFullYear()}-${p(dt.getMonth() + 1)}-${p(dt.getDate())}T00:00:00`;
}

/** Hai mốc mặc định của ngày D (R-09-06-10): 00:00 của D (mốc đầu, không tính) và 00:00 ngày sau D (mốc cuối, tính); ngày không đọc được ⇒ hai mốc trống. */
export function dayBounds(day: unknown): SignedRange {
  const p = dayParts(day);
  if (!p) return { signedFrom: null, signedTo: null };
  return { signedFrom: midnight(p[0], p[1], p[2]), signedTo: midnight(p[0], p[1], p[2] + 1) };
}

/** Cùng một thời điểm (so mili giây; trống chỉ bằng trống). */
function sameInstant(a: unknown, b: unknown): boolean {
  if (a == null || a === '' || b == null || b === '') return (a == null || a === '') && (b == null || b === '');
  const x = new Date(a as string).getTime();
  const y = new Date(b as string).getTime();
  return Number.isFinite(x) && x === y;
}

/**
 * Đổi Ngày D ở hộp M7 (R-09-06-10): hai mốc ký ĐI THEO ngày mới khi chúng vẫn là mốc mặc định của ngày cũ (hoặc đang trống); người dùng đã tự sửa mốc ⇒ GIỮ nguyên.
 * Tham số: mốc hiện tại, ngày cũ, ngày mới. Trả về: mốc sau khi đổi. Tác dụng phụ: không.
 */
export function followDay(current: SignedRange, previousDay: unknown, nextDay: unknown): SignedRange {
  const before = dayBounds(previousDay);
  const untouched = (sameInstant(current.signedFrom, before.signedFrom) && sameInstant(current.signedTo, before.signedTo))
    || ((current.signedFrom == null || current.signedFrom === '') && (current.signedTo == null || current.signedTo === ''));
  return untouched ? dayBounds(nextDay) : { signedFrom: current.signedFrom, signedTo: current.signedTo };
}

/** Các tab được hiện (fail-closed — UI-09-06-1): thiếu quyền LogIndex / Locks thì ẩn tab Nhật ký / Bill; tab Hoá đơn theo Index. */
export function visibleTabPages(can: { index: boolean; logs: boolean; locks: boolean }): ('invoices' | 'logs' | 'locks')[] {
  const pages: ('invoices' | 'logs' | 'locks')[] = [];
  if (can.index) pages.push('invoices');
  if (can.logs) pages.push('logs');
  if (can.locks) pages.push('locks');
  return pages;
}
