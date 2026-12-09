// shift.util.ts — HÀM THUẦN của module Ca làm việc (MOD-10 · F-10-01…06; không Angular / DOM; test node `scripts/tests/shift-util.test.mjs`).
// Nội dung: kiểm số tiền / lý do (câu KHỚP máy chủ — ShiftRules), trạng thái nút của «Ca của tôi», thân lệnh ĐỦ trường (lessons #13), «dấu» nội dung cho RequestIntent (lessons #22),
// gộp bản đọc lại tham số (lessons #20), dừng sau await (lessons #25), bộ lọc ngày mặc định, đếm mù (không bao giờ đọc số kỳ vọng ngoài kết quả Xem chênh lệch).

import { toDateOnlyString } from '../room-block/room-block.util';
import {
  ClosePayload, DecidePayload, EditOpeningPayload, ForceClosePayload, OpenShiftPayload, SHIFT_CODES, SHIFT_DEFAULT_DAYS_BACK, SHIFT_MONEY_MAX, SHIFT_STATUS, SHIFT_TEXT_MAX,
  SaveSettingPayload, ShiftCurrentDTO, ShiftDayCutDTO, ShiftSettingDTO, ViewDifferencePayload, WithdrawPayload,
} from './shift.model';

// ── Số tiền và lý do (R-10-01-8, R-10-01-22, R-10-02-6, R-10-04-6, R-10-06-4/5) ──

/** Chuỗi rỗng sau khi cắt hai đầu ⇒ null. */
export function cleanText(value: unknown): string | null {
  if (typeof value !== 'string') return null;
  const text = value.trim();
  return text === '' ? null : text;
}

/** Số tiền đồng nguyên từ 0, tối đa 13 chữ số (đúng `ShiftRules.IsWholeMoney`). */
export function isWholeMoney(value: unknown): boolean {
  return typeof value === 'number' && Number.isFinite(value) && value >= 0 && value <= SHIFT_MONEY_MAX && Math.trunc(value) === value;
}

/** Số nguyên trong [min, max]. */
export function isIntInRange(value: unknown, min: number, max: number): boolean {
  return typeof value === 'number' && Number.isInteger(value) && value >= min && value <= max;
}

/** Lỗi của ô lý do / ghi chú: 'required' (thiếu) · 'tooLong' (> 500) · null. */
export function reasonIssue(value: unknown, required: boolean): 'required' | 'tooLong' | null {
  const text = cleanText(value);
  if (text === null) return required ? 'required' : null;
  return text.length > SHIFT_TEXT_MAX ? 'tooLong' : null;
}

/** Hộp Mở ca: tiền đầu ca KHÁC số bàn giao ⇒ bắt lý do (R-10-01-12); chưa có số bàn giao ⇒ không cần. */
export function openingReasonRequired(opening: unknown, suggested: number | null | undefined): boolean {
  return typeof suggested === 'number' && typeof opening === 'number' && opening !== suggested;
}

/** Sửa tiền đầu ca: số mới phải khác số hiện tại (R-10-01-26). */
export function newEqualsOld(newCash: unknown, current: number): boolean {
  return typeof newCash === 'number' && newCash === current;
}

// ── Trạng thái nút của «Ca của tôi» (R-10-01-29, R-10-02-5) ──

export interface MineActions {
  canOpen: boolean;
  canEditOpening: boolean;
  canViewDifference: boolean;
  canClose: boolean;
  canWithdraw: boolean;
  pendingNote: boolean;
}

/** Nút theo trạng thái ca: chưa có ca ⇒ chỉ Mở ca (và bị chặn khi `blocked`); Open ⇒ sửa / xem / đóng; PendingClose ⇒ chỉ Rút; khoản chi chờ ⇒ khoá Xem / Đóng. */
export function mineActions(current: ShiftCurrentDTO | null, blocked: boolean): MineActions {
  const none: MineActions = { canOpen: false, canEditOpening: false, canViewDifference: false, canClose: false, canWithdraw: false, pendingNote: false };
  if (!current) return none;
  if (!current.hasShift) return { ...none, canOpen: !blocked };
  if (current.status === SHIFT_STATUS.Open) {
    const noPending = current.pendingPayoutCount === 0;
    return { ...none, canEditOpening: true, canViewDifference: noPending, canClose: noPending && current.hasViewedDifference };
  }
  if (current.status === SHIFT_STATUS.PendingClose) return { ...none, canWithdraw: true, pendingNote: true };
  return none;
}

/** Chênh lệch thấy được SAU khi Xem: `counted − expected`. */
export function differenceOf(counted: number, expected: number): number {
  return counted - expected;
}

/** Thời gian đã mở dạng «Hh Mm». */
export function openDurationText(minutes: number): string {
  const total = Math.max(0, Math.floor(minutes));
  return `${Math.floor(total / 60)}h ${String(total % 60).padStart(2, '0')}m`;
}

// ── Thân lệnh: LUÔN đủ trường (lessons #13) ──

/** Thân lệnh Mở ca đủ trường (trống ⇒ null) kèm RequestId. */
export function buildOpenPayload(raw: Record<string, unknown>, requestId: string): OpenShiftPayload {
  return {
    openingCash: typeof raw['openingCash'] === 'number' ? raw['openingCash'] : null,
    openingReason: cleanText(raw['openingReason']),
    openNote: cleanText(raw['openNote']),
    shiftDefinitionId: typeof raw['shiftDefinitionId'] === 'number' ? raw['shiftDefinitionId'] : null,
    requestId,
  };
}

/** Thân lệnh Sửa tiền đầu ca đủ trường kèm RequestId. */
export function buildEditOpeningPayload(raw: Record<string, unknown>, requestId: string): EditOpeningPayload {
  return {
    newOpeningCash: typeof raw['newOpeningCash'] === 'number' ? raw['newOpeningCash'] : null,
    editReason: cleanText(raw['editReason']),
    requestId,
  };
}

/** Thân lệnh Xem chênh lệch (chủ ca bỏ trống shiftId; quản lý gửi shiftId) kèm mã lệnh Đóng bị từ chối nếu có. */
export function buildViewPayload(shiftId: number | null, countedCash: number | null, rejectedCloseRequestId: string | null, requestId: string): ViewDifferencePayload {
  return { shiftId, countedCash, rejectedCloseRequestId, requestId };
}

/** Thân lệnh Đóng ca: số đếm, ExpectedCashSeen của lần Xem cuối, lý do và ghi chú đã cắt khoảng trắng. */
export function buildClosePayload(raw: Record<string, unknown>, expectedCashSeen: number | null, requestId: string): ClosePayload {
  return {
    countedCash: typeof raw['countedCash'] === 'number' ? raw['countedCash'] : null,
    expectedCashSeen,
    differenceReason: cleanText(raw['differenceReason']),
    closeNote: cleanText(raw['closeNote']),
    requestId,
  };
}

/** Thân lệnh Rút yêu cầu: lý do đã cắt khoảng trắng + RequestId. */
export function buildWithdrawPayload(note: unknown, requestId: string): WithdrawPayload {
  return { withdrawReason: cleanText(note), requestId };
}

/** Thân lệnh Duyệt / Từ chối: mã yêu cầu + ghi chú bắt buộc đã cắt. */
export function buildDecidePayload(closeRequestId: number | null, note: unknown, requestId: string): DecidePayload {
  return { closeRequestId, decisionNote: cleanText(note), requestId };
}

/** Thân lệnh Đóng cưỡng bức: ca, số đếm, ExpectedCashSeen và lý do đã cắt. */
export function buildForcePayload(shiftId: number | null, countedCash: number | null, expectedCashSeen: number | null, reason: unknown, requestId: string): ForceClosePayload {
  return { shiftId, countedCash, expectedCashSeen, forceReason: cleanText(reason), requestId };
}

/** «Dấu» nội dung của một lần gửi: mọi trường trừ `requestId` (KHÔNG chứa bí mật — lệnh ca không có). Cùng nội dung ⇒ cùng dấu ⇒ dùng lại mã đang chờ (lessons #22). */
export function fingerprintOf(payload: object): string {
  const copy = { ...(payload as Record<string, unknown>) };
  delete copy['requestId'];
  return JSON.stringify(Object.keys(copy).sort().map((k) => [k, copy[k] ?? null]));
}

// ── Kết cục lệnh ghi (api.yaml: mã từ chối KHÔNG lưu theo RequestId, ERR-STATE lưu) ──

export type OutcomeKind = 'ok' | 'dup' | 'state' | 'busy' | 'field' | 'blocked' | 'other';

/** Phân loại phản hồi cho giao diện: giữ hộp + giữ giá trị ở mọi trường hợp lỗi; `state` ⇒ tải lại. */
export function outcomeKind(ok: boolean, code: string, field: string): OutcomeKind {
  if (ok) return code === SHIFT_CODES.Dup ? 'dup' : 'ok';
  if (code === SHIFT_CODES.State) return 'state';
  if (code === SHIFT_CODES.Busy) return 'busy';
  if (field) return 'field';
  if (code) return 'blocked';
  return 'other';
}

/** Mã chặn Mở ca ⇒ khoá nút Mở ca ở màn (R-10-01-6 / 11). */
export function openBlocked(code: string | null | undefined): boolean {
  return code === SHIFT_CODES.AlreadyOpen || code === SHIFT_CODES.SharedDrawerBusy;
}

/** Lệnh Xem sau ERR-STATE do `ExpectedCash` đổi mang `RejectedCloseRequestId` = mã lệnh Đóng bị từ chối, CHỈ khi số đếm giữ nguyên (R-10-02-14). */
export function rejectedIdFor(lastRejected: { requestId: string; countedCash: number } | null, countedCash: number | null): string | null {
  return lastRejected && countedCash !== null && lastRejected.countedCash === countedCash ? lastRejected.requestId : null;
}

// ── Dừng sau await (lessons #25) ──

/** Trang đã huỷ, khách sạn đã đổi giữa lượt, hoặc hộp «bỏ thay đổi» của lõi đang mở ⇒ KHÔNG gửi / KHÔNG gộp. */
export function mustStop(destroyed: boolean, turnBefore: unknown, turnNow: unknown, unsavedDialogOpen: boolean): boolean {
  return destroyed || unsavedDialogOpen || turnBefore !== turnNow;
}

// ── Tham số kiểm soát ca (F-10-06) ──

export interface SettingForm {
  useThreshold: boolean;
  differenceThreshold: number | null;
  useLimit: boolean;
  payoutApprovalLimit: number | null;
  useRecount: boolean;
  maxRecountCount: number | null;
  allowOtherShiftCarryOver: boolean;
  sharedCashDrawer: boolean;
  maxShiftHours: number | null;
}

/** Công tắc «Dùng …» KHÔNG lưu cột: mặc định bật khi cột tương ứng không trống (R-10-06-10). */
export function settingFormOf(dto: ShiftSettingDTO): SettingForm {
  return {
    useThreshold: dto.differenceThreshold !== null, differenceThreshold: dto.differenceThreshold,
    useLimit: dto.payoutApprovalLimit !== null, payoutApprovalLimit: dto.payoutApprovalLimit,
    useRecount: dto.maxRecountCount !== null, maxRecountCount: dto.maxRecountCount,
    allowOtherShiftCarryOver: dto.allowOtherShiftCarryOver, sharedCashDrawer: dto.sharedCashDrawer, maxShiftHours: dto.maxShiftHours,
  };
}

/** Lỗi theo ô của tham số (câu KHỚP máy chủ — R-10-06-4/5/6/9); bỏ qua ô có công tắc tắt. */
export function settingIssues(form: SettingForm): Record<string, string> {
  const issues: Record<string, string> = {};
  if (form.useThreshold && !isWholeMoney(form.differenceThreshold)) issues['differenceThreshold'] = 'threshold';
  if (form.useLimit && !isWholeMoney(form.payoutApprovalLimit)) issues['payoutApprovalLimit'] = 'limit';
  if (form.useRecount && !isIntInRange(form.maxRecountCount, 0, 99)) issues['maxRecountCount'] = 'recount';
  if (form.maxShiftHours !== null && !isIntInRange(form.maxShiftHours, 1, 168)) issues['maxShiftHours'] = 'hours';
  return issues;
}

/** Thân lệnh Lưu: công tắc tắt ⇒ giá trị trống; `expectedUpdatedDate` = NGUYÊN CHUỖI máy chủ trả (lần đọc gần nhất đã gộp). */
export function buildSettingPayload(form: SettingForm, expectedUpdatedDate: string | null, requestId: string): SaveSettingPayload {
  return {
    differenceThreshold: form.useThreshold ? form.differenceThreshold : null,
    payoutApprovalLimit: form.useLimit ? form.payoutApprovalLimit : null,
    maxRecountCount: form.useRecount ? form.maxRecountCount : null,
    allowOtherShiftCarryOver: form.allowOtherShiftCarryOver,
    sharedCashDrawer: form.sharedCashDrawer,
    maxShiftHours: form.maxShiftHours,
    expectedUpdatedDate,
    requestId,
  };
}

/** Sáu giá trị y nguyên so với bản đã đọc ⇒ nút Lưu khoá (R-10-06-22). */
export function settingUnchanged(form: SettingForm, base: ShiftSettingDTO): boolean {
  const a = buildSettingPayload(form, null, '');
  const b = buildSettingPayload(settingFormOf(base), null, '');
  return fingerprintOf(a) === fingerprintOf(b);
}

/** Gộp bản đọc lại: ô NGƯỜI DÙNG CHƯA CHẠM lấy giá trị mới của máy chủ, ô đã chạm giữ nguyên (lessons #20). `touched` = tên ô đã sửa. */
export function mergeSetting(current: SettingForm, fresh: ShiftSettingDTO, touched: ReadonlySet<string>): SettingForm {
  const server = settingFormOf(fresh);
  const out: SettingForm = { ...server };
  const groups: Record<string, (keyof SettingForm)[]> = {
    differenceThreshold: ['useThreshold', 'differenceThreshold'],
    payoutApprovalLimit: ['useLimit', 'payoutApprovalLimit'],
    maxRecountCount: ['useRecount', 'maxRecountCount'],
    allowOtherShiftCarryOver: ['allowOtherShiftCarryOver'],
    sharedCashDrawer: ['sharedCashDrawer'],
    maxShiftHours: ['maxShiftHours'],
  };
  for (const [name, keys] of Object.entries(groups)) {
    if (!touched.has(name)) continue;
    for (const key of keys) (out as unknown as Record<string, unknown>)[key] = current[key];
  }
  return out;
}

/** Cảnh báo mềm «khách sạn ít người» (R-10-06-18): đặt ngưỡng HOẶC hạn mức mà chỉ có ≤ 1 người dùng. */
export function fewUsersWarning(payload: Pick<SaveSettingPayload, 'differenceThreshold' | 'payoutApprovalLimit'>, knownUserCount: number): boolean {
  return (payload.differenceThreshold !== null || payload.payoutApprovalLimit !== null) && knownUserCount < 2;
}

// ── Danh sách ca ──

/** Ngày lọc mặc định: 6 ngày trước → hôm nay (R-10-05-3), dạng yyyy-MM-dd theo giờ máy. */
export function defaultDateRange(today: Date, daysBack = SHIFT_DEFAULT_DAYS_BACK): { from: string; to: string } {
  const from = new Date(today.getFullYear(), today.getMonth(), today.getDate() - daysBack);
  return { from: toDateOnlyString(from) ?? '', to: toDateOnlyString(today) ?? '' };
}

/** Khoảng ngày sai: `to < from` (R-10-05-5). */
export function dateRangeInvalid(params: Record<string, unknown>): boolean {
  const from = toDateOnlyString(params['openedAtFrom']);
  const to = toDateOnlyString(params['openedAtTo']);
  return from !== null && to !== null && to < from;
}

export type StatusFilter = 'all' | 'unclosed' | 'open' | 'pending' | 'closed';

/** Ô lọc trạng thái ⇒ tham số BE: `unclosed` (bỏ lọc ngày ở máy chủ) hoặc `status`. */
export function statusParams(filter: StatusFilter): { status: number | null; unclosed: boolean | null } {
  switch (filter) {
    case 'unclosed': return { status: null, unclosed: true };
    case 'open': return { status: SHIFT_STATUS.Open, unclosed: null };
    case 'pending': return { status: SHIFT_STATUS.PendingClose, unclosed: null };
    case 'closed': return { status: SHIFT_STATUS.Closed, unclosed: null };
    default: return { status: null, unclosed: null };
  }
}

/** Đọc ngược tham số hiện có thành giá trị ô lọc trạng thái. */
export function statusFilterOf(params: Record<string, unknown>): StatusFilter {
  if (params['unclosed'] === true || params['unclosed'] === 'true') return 'unclosed';
  const status = params['status'];
  if (status === undefined || status === null || status === '') return 'all';
  const n = Number(status);
  return n === SHIFT_STATUS.Open ? 'open' : n === SHIFT_STATUS.PendingClose ? 'pending' : n === SHIFT_STATUS.Closed ? 'closed' : 'all';
}

/** Khoá i18n của trạng thái ca. */
export function statusKey(status: number): string {
  return status === SHIFT_STATUS.Open ? 'open' : status === SHIFT_STATUS.PendingClose ? 'pending' : status === SHIFT_STATUS.Closed ? 'closed' : 'unknown';
}

/** Khoá i18n của trạng thái yêu cầu đóng ca. */
export function requestStatusKey(status: number): string {
  return ['pending', 'approved', 'rejected', 'withdrawn'][status] ?? 'unknown';
}

/** Hành động dòng của danh sách ca: Xem báo cáo (Detail) luôn có; Đóng cưỡng bức CHỈ ca Open của người KHÁC (R-10-04-3 / 4 / 5). */
export function canForceClose(row: { status: number; userId: number }, currentUserId: number | null | undefined): boolean {
  return row.status === SHIFT_STATUS.Open && currentUserId !== null && currentUserId !== undefined && row.userId !== currentUserId;
}

/** Duyệt / Từ chối: chỉ yêu cầu Pending và KHÔNG của chính mình (R-10-03-4). */
export function canDecide(row: { status: number; isMine: boolean }): boolean {
  return row.status === 0 && !row.isMine;
}

/** Quyền của controller FAIL-CLOSED (RD-75): hành động khai mà DB chưa có RoleAction nhận khoá giả ⇒ nút ẩn. */
export function failClosedRoleKeys<T extends Record<string, string | number>>(roleKey: T, declared: boolean, actions: readonly string[]): T {
  const keys = roleKey as Record<string, string | number>;
  if (declared) for (const a of actions) keys[a] ??= `__no-role-${a}__`;
  return roleKey;
}

/** Khối 5c bị cắt trần (R88): số lần sửa thật lớn hơn số dòng đang hiện ⇒ hiện dòng «Chỉ hiện {shown} lần sửa gần nhất (tổng {total} lần)». Trả null khi không cắt. */
export function editsTruncation(total: number | null | undefined, shown: number): { shown: number; total: number } | null {
  return typeof total === 'number' && total > shown ? { shown, total } : null;
}

/**
 * Dòng bảng «Mốc đóng ngày trong ca» của báo cáo bàn giao (R-10-05-21; mốc do bên nhận EV-10 / EV-11 ghi — F-10-07, A-126): ngày kinh doanh hoặc người thực hiện TRỐNG
 * (phong bì thiếu — R-10-07-6) ⇒ chữ `unknown` («Không rõ»), không để ô trắng. `fmtDate` / `fmtDateTime` do component truyền (định dạng hiển thị).
 */
export function dayCutRow(
  cut: ShiftDayCutDTO, unknown: string, fmtDate: (value: string) => string, fmtDateTime: (value: string) => string,
): ShiftDayCutDTO & { dateText: string; cutText: string; byText: string } {
  const dateText = cut.businessDate ? fmtDate(cut.businessDate) : '';
  return { ...cut, dateText: dateText || unknown, cutText: fmtDateTime(cut.cutAt), byText: cleanText(cut.cutByName) ?? unknown };
}
