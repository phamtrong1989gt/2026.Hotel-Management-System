// shift.util.ts — HÀM THUẦN của module Ca làm việc (MOD-10 · F-10-01…06; không Angular / DOM; test node `scripts/tests/shift-util.test.mjs`).
// Nội dung: kiểm số tiền / lý do (câu KHỚP máy chủ — ShiftRules), trạng thái nút của «Ca của tôi», thân lệnh ĐỦ trường (lessons #13), «dấu» nội dung cho RequestIntent (lessons #22),
// gộp bản đọc lại tham số (lessons #20), dừng sau await (lessons #25), bộ lọc ngày mặc định, số tiền phải có trong két chỉ đến từ phiếu đóng ca / kết quả Xem của quản lý.

import { toDateOnlyString } from '../room-block/room-block.util';
import {
  ClosePayload, DecidePayload, EditOpeningPayload, ForceClosePayload, OpenShiftPayload, SHIFT_CODES, SHIFT_DEFAULT_DAYS_BACK, SHIFT_LINE_KIND, SHIFT_LINE_PAGE_SIZES, SHIFT_MONEY_MAX, SHIFT_STATUS, SHIFT_TEXT_MAX,
  SaveSettingPayload, ShiftCashLinesPageDTO, ShiftCashLinesQuery, ShiftCloseSheetDTO, ShiftCurrentDTO, ShiftDayCutDTO, ShiftLineFind, ShiftLineKind, ShiftSettingDTO, ViewDifferencePayload, WithdrawPayload,
} from './shift.model';
import { fingerprintOf as commandFingerprint, classifyOutcome, type OutcomeRules } from '../../shared/write-command.util';
export { mustStop } from '../../shared/write-command.util';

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
  canClose: boolean;
  canWithdraw: boolean;
  pendingNote: boolean;
}

/** Nút theo trạng thái ca: chưa có ca ⇒ chỉ Mở ca (và bị chặn khi `blocked`); Open ⇒ sửa / đóng; PendingClose ⇒ chỉ Rút; khoản chi chờ ⇒ khoá Đóng. */
export function mineActions(current: ShiftCurrentDTO | null, blocked: boolean): MineActions {
  const none: MineActions = { canOpen: false, canEditOpening: false, canClose: false, canWithdraw: false, pendingNote: false };
  if (!current) return none;
  if (!current.hasShift) return { ...none, canOpen: !blocked };
  if (current.status === SHIFT_STATUS.Open) {
    return { ...none, canEditOpening: true, canClose: current.pendingPayoutCount === 0 };
  }
  if (current.status === SHIFT_STATUS.PendingClose) return { ...none, canWithdraw: true, pendingNote: true };
  return none;
}

/** Chênh lệch của số đếm so với tiền mặt phải có trong két: `counted − expected`. */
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

/** Thân lệnh Đóng ca: số đếm, ExpectedCashSeen của phiếu đang xem, lý do và ghi chú đã cắt khoảng trắng. */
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
  return commandFingerprint(payload);
}

// ── Kết cục lệnh ghi (api.yaml: mã từ chối KHÔNG lưu theo RequestId, ERR-STATE lưu) ──

export type OutcomeKind = 'ok' | 'dup' | 'state' | 'busy' | 'field' | 'blocked' | 'other';

const OUTCOME_RULES: OutcomeRules<OutcomeKind> = {
  byCode: { [SHIFT_CODES.State]: 'state', [SHIFT_CODES.Busy]: 'busy' },
  field: 'field', coded: 'blocked', uncoded: 'other',
};

/** Phân loại phản hồi cho giao diện: giữ hộp + giữ giá trị ở mọi trường hợp lỗi; `state` ⇒ tải lại. */
export function outcomeKind(ok: boolean, code: string, field: string): OutcomeKind {
  return classifyOutcome(OUTCOME_RULES, ok, code === SHIFT_CODES.Dup, code, field);
}

/** Mã chặn Mở ca ⇒ khoá nút Mở ca ở màn (R-10-01-6 / 11). */
export function openBlocked(code: string | null | undefined): boolean {
  return code === SHIFT_CODES.AlreadyOpen || code === SHIFT_CODES.SharedDrawerBusy;
}

// ── Dừng sau await (lessons #25) ──

// ── Tham số kiểm soát ca (F-10-06) ──

export interface SettingForm {
  useThreshold: boolean;
  differenceThreshold: number | null;
  useLimit: boolean;
  payoutApprovalLimit: number | null;
  useRecount: boolean;
  maxRecountCount: number | null;
  sharedCashDrawer: boolean;
  maxShiftHours: number | null;
}

/** Công tắc «Dùng …» KHÔNG lưu cột: mặc định bật khi cột tương ứng không trống (R-10-06-10). */
export function settingFormOf(dto: ShiftSettingDTO): SettingForm {
  return {
    useThreshold: dto.differenceThreshold !== null && dto.differenceThreshold !== undefined, differenceThreshold: dto.differenceThreshold,
    useLimit: dto.payoutApprovalLimit !== null && dto.payoutApprovalLimit !== undefined, payoutApprovalLimit: dto.payoutApprovalLimit,
    useRecount: dto.maxRecountCount !== null && dto.maxRecountCount !== undefined, maxRecountCount: dto.maxRecountCount,
    sharedCashDrawer: dto.sharedCashDrawer, maxShiftHours: dto.maxShiftHours,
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
    sharedCashDrawer: form.sharedCashDrawer,
    maxShiftHours: form.maxShiftHours,
    expectedUpdatedDate,
    requestId,
  };
}

/** Năm giá trị y nguyên so với bản đã đọc ⇒ nút Lưu khoá (R-10-06-22). */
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

/**
 * «Giờ đóng» là mốc khác «Giờ mở»: bắt đầu lọc theo Giờ đóng mà khoảng Giờ mở còn là mặc định thì bỏ khoảng đó (không thì ca mở trước khoảng mặc định bị mất);
 * thôi lọc Giờ đóng mà Giờ mở đang trống thì đặt lại mặc định. Khoảng người dùng tự chọn được giữ. Chỉ làm đúng lúc bộ lọc Giờ đóng bật / tắt. Sửa `params` tại chỗ.
 * @returns đang lọc theo Giờ đóng hay không — truyền lại ở lượt sau.
 */
export function syncOpenedWindow(params: Record<string, unknown>, applied: Record<string, string> | null, wasClosedFiltered: boolean): boolean {
  const closed = !!(params['closedAtFrom'] || params['closedAtTo']);
  if (closed === wasClosedFiltered || !applied) return closed;
  const entries = Object.entries(applied);
  if (closed) {
    if (entries.every(([key, value]) => toDateOnlyString(params[key]) === value)) for (const [key] of entries) delete params[key];
  } else if (entries.every(([key]) => !params[key])) Object.assign(params, applied);
  return closed;
}

/** Nội dung mở được bằng địa chỉ của trang Ca làm việc: trang chính hoặc một trong ba hộp. */
export type ShiftView = 'mine' | 'list' | 'requests' | 'payouts';

/** Tab theo `?view=`; vắng / lạ ⇒ «Ca của tôi», trừ khi mở sâu bằng `?shiftId=` (Đóng ngày — FixLink `/main/shift?shiftId=`) thì vào «Tất cả ca». */
export function shiftViewOf(view: unknown, shiftId: unknown): ShiftView {
  if (view === 'mine' || view === 'list' || view === 'requests' || view === 'payouts') return view;
  return shiftId ? 'list' : 'mine';
}

/** Đích của một địa chỉ trang Ca làm việc; 'wait' = chưa biết ca của chính người dùng nên chưa quyết được. */
export type ShiftLinkTarget = ShiftView | 'wait';

/**
 * Đích của liên kết sâu. Như {@link shiftViewOf}, riêng liên kết CHỈ mang `?shiftId=` (không `view`) mà đúng là ca đang mở của chính người dùng
 * ⇒ 'mine': người đó đã ở «Ca của tôi» (có nút «Đóng ca»), không mở hộp «Tra cứu ca» (dev 2026-12-24, D7).
 * @param ownShiftId id ca hiện tại của người dùng; `null` = không có ca; `undefined` = «Ca của tôi» chưa nạp xong ⇒ 'wait'.
 */
export function shiftLinkTarget(view: unknown, shiftId: unknown, ownShiftId: number | null | undefined): ShiftLinkTarget {
  const target = shiftViewOf(view, shiftId);
  if (target !== 'list' || shiftViewOf(view, null) !== 'mine') return target;
  if (ownShiftId === undefined) return 'wait';
  return ownShiftId !== null && shiftIdOf(shiftId) === ownShiftId ? 'mine' : 'list';
}

/** Đường dẫn cũ «…/shift/close-requests» → tab «Chờ duyệt» của trang Ca làm việc, giữ `shiftId` (mở từ vướng Đóng ngày). */
export function shiftRequestsUrl(url: string): string {
  const [path, query = ''] = url.split('?');
  const shiftId = new URLSearchParams(query).get('shiftId');
  return `${path.replace(/\/close-requests\/?$/, '')}?view=requests${shiftId ? `&shiftId=${encodeURIComponent(shiftId)}` : ''}`;
}

/** Đường dẫn cũ «…/shift-cash-movement[/pending]» (trang riêng đã bỏ, 2026-12-13) → trang Ca làm việc; `…/pending` mở luôn hộp «Chi chờ xác nhận». */
export function shiftCashUrl(url: string): string {
  const [path] = url.split('?');
  const base = path.replace(/shift-cash-movement(\/pending)?\/?$/, 'shift');
  return /\/pending\/?$/.test(path) ? `${base}?view=payouts` : base;
}

/** Ca này đóng phải chờ người thứ hai duyệt: |chênh lệch| lớn hơn ngưỡng (ngưỡng trống ⇒ không) — cùng công thức với `ShiftRules.NeedsApproval` của máy chủ. */
export function needsApproval(difference: number, threshold: number | null | undefined): boolean {
  return typeof threshold === 'number' && Math.abs(difference) > threshold;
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

// ── Ngày hệ thống + giờ trong ngày (decisions #43) ──

/**
 * Mốc hiển thị của sổ ca: NGÀY của `businessDate` (ngày hệ thống lúc ghi) ghép với GIỜ của mốc thật `real` — cùng nếp check-in thực tế (ngày hệ thống + giờ hiện tại).
 * Thiếu ngày hệ thống (ca / khoản có từ trước khi có cột, hoặc khách sạn chưa có ngày hệ thống) ⇒ trả nguyên mốc thật. Thiếu mốc thật ⇒ null. Giờ thật vẫn lưu ở máy chủ làm nhật ký.
 */
export function systemAt(businessDate: string | null | undefined, real: string | null | undefined): string | null {
  if (!real) return null;
  if (!businessDate) return real;
  const time = real.length > 10 ? real.slice(10) : 'T00:00:00';
  return `${businessDate.slice(0, 10)}${time}`;
}

/**
 * Ngày hệ thống của mốc mở ca khi KHÁC ngày thật (dev 2026-12-31): dòng «Mở từ …» ở Ca của tôi ghi giờ THẬT, vì «đã mở n giờ» đứng cạnh tính theo giờ thật; ngày hệ thống ghi riêng phía sau.
 * Trùng ngày, thiếu một trong hai ⇒ null (không ghi gì thêm). Danh sách và biên bản ca vẫn theo {@link systemAt} (decisions #43).
 */
export function otherSystemDay(businessDate: string | null | undefined, real: string | null | undefined): string | null {
  const day = businessDate?.slice(0, 10);
  return day && real && day !== real.slice(0, 10) ? day : null;
}

/** «dd/MM/yyyy HH:mm» của mốc dạng ISO («2026-12-24T09:05:00»); thiếu / sai dạng ⇒ ''. Chỉ cắt chuỗi, không đổi múi giờ. */
export function dayTimeText(iso: string | null | undefined): string {
  const match = typeof iso === 'string' ? /^(\d{4})-(\d{2})-(\d{2})(?:[T ](\d{2}):(\d{2}))?/.exec(iso) : null;
  if (!match) return '';
  return `${match[3]}/${match[2]}/${match[1]}${match[4] ? ` ${match[4]}:${match[5]}` : ''}`;
}

/**
 * «Ai · lúc nào» của một ca để gọi tên ca trên tiêu đề (thay mã ca — mã nội bộ không hiện trên màn, dev 2026-12-24 S1d): tên người mở + giờ mở theo NGÀY HỆ THỐNG (decisions #43).
 * Thiếu một trong hai ⇒ `ok = false` (nơi gọi dùng tiêu đề không tên).
 */
export function shiftWhoWhen(shift: { userObject?: { displayName?: string | null } | null; businessDate?: string | null; openedAt?: string | null } | null | undefined): { user: string; at: string; ok: boolean } {
  const user = (shift?.userObject?.displayName ?? '').trim();
  const at = dayTimeText(systemAt(shift?.businessDate, shift?.openedAt));
  return { user, at, ok: user !== '' && at !== '' };
}

/** Khoá theo dõi dòng của bảng báo cáo ca (phân trang / nạp lại không ghi nhầm dòng): mã dòng nếu có, không thì số thứ tự. */
export function trackReportRow(index: number, row: unknown): unknown {
  const r = (row ?? {}) as Record<string, unknown>;
  return r['id'] ?? r['transactionId'] ?? r['serviceId'] ?? r['date'] ?? index;
}

/** Ngày hệ thống dạng «dd/MM/yyyy» (thanh trên cùng) → Date 00:00 theo giờ máy, làm «hôm nay» của khoảng lọc mặc định (decisions #44); thiếu / sai dạng ⇒ null. */
export function systemDayToDate(day: string | null | undefined): Date | null {
  const match = typeof day === 'string' ? /^(\d{2})\/(\d{2})\/(\d{4})$/.exec(day) : null;
  if (!match) return null;
  const date = new Date(+match[3], +match[2] - 1, +match[1]);
  return date.getFullYear() === +match[3] && date.getMonth() === +match[2] - 1 && date.getDate() === +match[1] ? date : null;
}

// ── «Chi tiết tiền mặt trong ca» (decisions #50 / #52): lời gọi, ô lọc, số ở phiếu — lọc · sắp · phân trang đều ở MÁY CHỦ ──

/** Khoản của nhóm giao dịch (thu / hoàn) mang mã đơn và mã tham chiếu; nộp két / chi thì không. */
export function isTransactionLineKind(kind: ShiftLineKind): boolean {
  return kind === SHIFT_LINE_KIND.Receipt || kind === SHIFT_LINE_KIND.Refund;
}

/** Có ít nhất một ô lọc đang có giá trị. */
export function hasLineFind(find: ShiftLineFind): boolean {
  return Object.values(find).some((value) => value !== undefined && value !== null && String(value).trim() !== '');
}

/** Lời gọi mặc định của một thẻ: mới nhất trước, trang 1, không lọc. */
export function defaultLineQuery(kind: ShiftLineKind, pageSize: number = SHIFT_LINE_PAGE_SIZES[0]): ShiftCashLinesQuery {
  return { kind, find: {}, sort: 'time', dir: 'desc', pageIndex: 1, pageSize };
}

/** Tham số `GET Shift/GetCashLines`: ô lọc trống thì bỏ hẳn (không gửi chuỗi rỗng), chữ đã cắt khoảng trắng; khoản nộp két / chi không có mã tham chiếu. */
export function lineQueryParams(query: ShiftCashLinesQuery): Record<string, unknown> {
  const { find } = query;
  const amount = parseAmountFind(find.amount);
  const params: Record<string, unknown> = { kind: query.kind, sortBy: query.sort, sortType: query.dir, pageIndex: query.pageIndex, pageSize: query.pageSize };
  const who = cleanText(find.who);
  const content = cleanText(find.content);
  const reference = isTransactionLineKind(query.kind) ? cleanText(find.ref) : null;
  if (who !== null) params['who'] = who;
  if (content !== null) params['content'] = content;
  if (reference !== null) params['ref'] = reference;
  if (amount !== null) params['amount'] = amount;
  return params;
}

/**
 * Đọc số tiền gõ ở ô lọc «Số tiền»: `300000` · `300.000` · `300,000` · `300 000` (nhóm ba chữ số, MỘT loại dấu ngăn), cho phép chữ «đ» / «₫» ở cuối và khoảng trắng hai đầu.
 * Chuỗi khác (`300.00`, `1.500,000`, số âm, chữ, quá 13 chữ số) ⇒ null. KHÔNG dùng ô số của trình duyệt: ở đó «300.000» thành 300.
 */
export function parseAmountFind(text: unknown): number | null {
  const typed = cleanText(text);
  if (typed === null) return null;
  const body = typed.replace(/[đĐ₫]$/, '').trim();
  if (!/^(\d+|\d{1,3}([.,\s])\d{3}(\2\d{3})*)$/.test(body)) return null;
  const value = Number(body.replace(/[.,\s]/g, ''));
  return isWholeMoney(value) ? value : null;
}

/** Ô «Số tiền» có chữ nhưng không đọc được thành số tiền. */
export function unreadableAmountFind(find: ShiftLineFind): boolean {
  return cleanText(find.amount) !== null && parseAmountFind(find.amount) === null;
}

/** Ô «Số tiền» gõ chuỗi không đọc được ⇒ KHÔNG dòng nào khớp (không âm thầm bỏ ô lọc rồi hiện cả danh sách); số dòng / tổng của cả khoản giữ nguyên. */
export function applyUnreadableAmount(find: ShiftLineFind, page: ShiftCashLinesPageDTO): ShiftCashLinesPageDTO {
  return unreadableAmountFind(find) ? { ...page, items: [], total: 0, amount: 0 } : page;
}

/** Số dòng hoặc tổng của khoản đã đổi so với lượt đọc trước ⇒ tick «đã đối chiếu» cũ không còn đáng tin (có thể đang cộng dòng đã biến mất). Chưa có lượt trước ⇒ chưa đổi. */
export function ticksStale(before: { allCount: number; allAmount: number } | undefined, page: { allCount: number; allAmount: number }): boolean {
  return before !== undefined && (before.allCount !== page.allCount || before.allAmount !== page.allAmount);
}

/** Mã ca hợp lệ để gửi máy chủ: số nguyên dương trong tầm `int`; giá trị khác ⇒ null (coi như không lọc). */
export function shiftIdOf(value: unknown): number | null {
  const text = typeof value === 'number' ? String(value) : cleanText(value);
  if (text === null || !/^\d+$/.test(text)) return null;
  const id = Number(text);
  return id >= 1 && id <= 2147483647 ? id : null;
}

/** Số dòng + tổng tiền của MỘT khoản theo phiếu đóng ca (chữ của thẻ); chưa có phiếu ⇒ null. */
export function lineFigures(sheet: ShiftCloseSheetDTO | null, kind: ShiftLineKind): { count: number; amount: number } | null {
  if (!sheet) return null;
  switch (kind) {
    case SHIFT_LINE_KIND.Receipt: return { count: sheet.cashInCount, amount: sheet.totalCashIn };
    case SHIFT_LINE_KIND.Refund: return { count: sheet.cashOutCount, amount: sheet.totalCashOut };
    case SHIFT_LINE_KIND.Drop: return { count: sheet.dropCount, amount: sheet.totalDrop };
    default: return { count: sheet.payoutCount, amount: sheet.totalPayout };
  }
}

/** Trang vừa đọc có còn khớp phiếu không (có giao dịch / khoản mới ghi trong lúc hộp mở ⇒ cần đọc lại phiếu để «= số ở phiếu đóng ca» còn đúng). Chưa có phiếu ⇒ không lệch. */
export function linesDifferFromSheet(sheet: ShiftCloseSheetDTO | null, kind: ShiftLineKind, page: { allCount: number; allAmount: number }): boolean {
  const figures = lineFigures(sheet, kind);
  return figures !== null && (figures.count !== page.allCount || figures.amount !== page.allAmount);
}

/** Bề ngang hộp danh sách của Ca làm việc (`dialog-3xl` rộng tối đa 1440px) và phần trừ đi (đệm hộp, viền bảng, thanh cuộn) — trừ DƯ một chút để không sinh cuộn ngang. */
const LOOKUP_DIALOG_MAX_PX = 1440;
const LOOKUP_DIALOG_FRAME_PX = 80;

/**
 * Bề rộng cột chữ «nhận phần dư» của bảng trong hộp danh sách: phần còn lại sau các cột khác, không hẹp hơn `base` — để cột thao tác không bị giãn, và bật thêm cột ẩn thì bảng cuộn ngang chứ cột này không bị bóp mất.
 * Tham số: `base` bề rộng tối thiểu; `others` tổng bề rộng các cột hiện sẵn còn lại; `windowWidth` bề rộng cửa sổ lúc mở hộp. Trả về: chuỗi độ rộng CSS.
 */
export function lookupFlexWidth(base: number, others: number, windowWidth: number): string {
  return `${Math.max(base, Math.min(windowWidth, LOOKUP_DIALOG_MAX_PX) - LOOKUP_DIALOG_FRAME_PX - others)}px`;
}

/** Lựa chọn của ô lọc «Người dùng» / «Chủ ca»: tên hiển thị; hai người TRÙNG tên mới kèm mã để phân biệt. */
export function userFilterOptions(users: readonly { id: number; displayName: string }[] | null | undefined): { id: number; name: string }[] {
  const list = users ?? [];
  const seen = new Map<string, number>();
  for (const u of list) seen.set(u.displayName, (seen.get(u.displayName) ?? 0) + 1);
  return list.map((u) => ({ id: u.id, name: (seen.get(u.displayName) ?? 0) > 1 ? `${u.displayName} (#${u.id})` : u.displayName }));
}
