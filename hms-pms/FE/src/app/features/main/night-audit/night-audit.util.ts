// night-audit.util.ts — hàm THUẦN của MOD-11 (không Angular / DOM; test ở FE/scripts/tests/night-audit.util.test.mjs, night-audit-dot2.util.test.mjs).
// Đợt 1: hộp «Ngày hệ thống» — F-11-01 mục «Giao diện» M1 (UI-11-01-2) và R-11-01-15, 17.
// Đợt 2 (A-114): màn Đóng ngày F-11-02 M1–M3, Mở lại ngày F-11-03 M1–M3, Nhật ký F-11-04 M1–M2 — dải trạng thái, lý do khoá nút, ô lý do theo mã kiểm, lệnh gửi, kết cục lệnh, lối sửa, hạn mở lại, chip Loại.

import type { Router } from '@angular/router';

import type {
  CloseDayCommand, NightAuditActionCountDTO, NightAuditClosePreviewDTO, NightAuditCurrentDateDTO, NightAuditIssueDTO, NightAuditReopenPreviewDTO, NightAuditSummaryLineDTO, ReopenDayCommand,
} from './night-audit.model';
import type { CommandOutcome } from '../../shared/request-intent.util';
import { fingerprintText, stableJson, classifyOutcome, type OutcomeRules } from '../../shared/write-command.util';

/** Ngưỡng trễ (ngày) bắt đầu hiện ghi chú cảnh báo — trễ 0 hoặc 1 ngày là bình thường (UI-11-01-2). */
export const NIGHT_AUDIT_LAG_WARN_DAYS = 2;

/** Trạng thái thân hộp: dữ liệu · chưa có ngày hệ thống · lỗi nạp. */
export type NightAuditViewState = 'ready' | 'empty' | 'error';

/** Một câu cần dịch kèm tham số nội suy. */
export interface NightAuditText { key: string; params?: Record<string, string | number>; }

/**
 * Chọn thân hộp từ kết quả đọc. Tham số: `ok` phong bì thành công; `dto` dữ liệu. Trả về: 'error' khi lỗi / không có dữ liệu · 'empty' khi khách sạn chưa có ngày hệ thống (thành công, KHÔNG phải lỗi — R-11-01-17) · 'ready'.
 */
export function nightAuditViewState(ok: boolean, dto: NightAuditCurrentDateDTO | null | undefined): NightAuditViewState {
  if (!ok || !dto) return 'error';
  return dto.hasBusinessDate ? 'ready' : 'empty';
}

/** Hàng «Khách sạn»: «[Mã] · [Tên]»; phần trống thì bỏ cả dấu ngăn. */
export function nightAuditHotelLabel(code: string | null | undefined, name: string | null | undefined): string {
  return [code, name].map((part) => (part ?? '').trim()).filter((part) => part.length > 0).join(' · ');
}

/** Ô «Chênh lệch»: 0 = bằng ngày đồng hồ · dương = trễ n ngày · âm = vượt ngày đồng hồ n ngày (n luôn dương); không có giá trị ⇒ null. */
export function nightAuditLagText(lagDays: number | null | undefined): NightAuditText | null {
  if (lagDays == null) return null;
  if (lagDays === 0) return { key: 'night-audit.lagEqual' };
  return lagDays > 0
    ? { key: 'night-audit.lagBehind', params: { n: lagDays } }
    : { key: 'night-audit.lagAhead', params: { n: -lagDays } };
}

/** Ghi chú cảnh báo dưới bảng: trễ từ {@link NIGHT_AUDIT_LAG_WARN_DAYS} ngày, hoặc vượt ngày đồng hồ (mọi mức âm); còn lại null. */
export function nightAuditLagWarning(lagDays: number | null | undefined): NightAuditText | null {
  if (lagDays == null) return null;
  if (lagDays >= NIGHT_AUDIT_LAG_WARN_DAYS) return { key: 'night-audit.warnBehind', params: { n: lagDays } };
  return lagDays < 0 ? { key: 'night-audit.warnAhead', params: { n: -lagDays } } : null;
}

// ─────────────────────────────── ĐỢT 2 ───────────────────────────────

/** Bản lưu tạm kết quả xem trước giữ 60 phút kể từ lần đọc cuối (R-11-02-7, decisions #14). */
export const NIGHT_AUDIT_PREVIEW_TTL_MS = 60 * 60 * 1000;
/** Cỡ trang mặc định của bảng Vướng / danh sách nhật ký (R-11-02-8, R-11-04-8). */
export const NIGHT_AUDIT_PAGE_SIZE = 50;
/** Cỡ trang tối đa (máy chủ kẹp 100). */
export const NIGHT_AUDIT_PAGE_MAX = 100;
/** Độ dài tối đa của Ghi chú / Lý do sau khi bỏ khoảng trắng (BE `NightAuditRules.NoteMaxLength`). */
export const NIGHT_AUDIT_TEXT_MAX = 500;
/** Độ dài tối thiểu của lý do theo mã kiểm (BE `NightAuditRules.CheckReasonMinLength`, R-11-02-28). */
export const NIGHT_AUDIT_REASON_MIN = 10;
/** Thứ tự mức nặng → nhẹ (UI-11-02: Chặn, Cảnh báo cao, Cảnh báo cần lý do, Cảnh báo). */
export const NIGHT_AUDIT_LEVELS = ['BLOCK', 'HIGH', 'REASON', 'WARN'] as const;
/** Route FE có thật mà lối sửa (`FixLink`) được phép mở — ngoài danh sách ⇒ không gắn liên kết (màn chưa có). */
export const NIGHT_AUDIT_FIX_ROUTES: readonly string[] = [
  'folio', 'reservation', 'shift', 'shift/close-requests', 'partner-receipt', 'hotel-service-binding', 'room-plan', 'declaration', 'declaration/overdue',
  'stock', 'stock-movement', 'stock-count', 'stock-count/approve',
];

/** Văn bản đã bỏ khoảng trắng hai đầu; rỗng / không phải chuỗi ⇒ null (BE `NightAuditRules.Clean`). */
export function cleanText(text: unknown): string | null {
  if (typeof text !== 'string') return null;
  const t = text.trim();
  return t === '' ? null : t;
}

/** Số ký tự sau khi bỏ khoảng trắng hai đầu (bộ đếm «n/500»). */
export function cleanLength(text: unknown): number {
  return cleanText(text)?.length ?? 0;
}

/** Lý do của một mã kiểm hợp lệ: 10–500 ký tự sau khi bỏ khoảng trắng (R-11-02-28; BE `IsValidCheckReason`). */
export function isValidReason(text: unknown): boolean {
  const n = cleanLength(text);
  return n >= NIGHT_AUDIT_REASON_MIN && n <= NIGHT_AUDIT_TEXT_MAX;
}

/** Ghi chú tuỳ chọn hợp lệ: trống hoặc ≤ 500 ký tự sau khi bỏ khoảng trắng (NOTE_TOO_LONG). */
export function isValidNote(text: unknown): boolean {
  return cleanLength(text) <= NIGHT_AUDIT_TEXT_MAX;
}

/** Lý do mở lại ngày hợp lệ: 1–500 ký tự sau khi bỏ khoảng trắng (R-11-03-9, 10; REASON_REQUIRED · NOTE_TOO_LONG). */
export function isValidReopenReason(text: unknown): boolean {
  const n = cleanLength(text);
  return n >= 1 && n <= NIGHT_AUDIT_TEXT_MAX;
}

/** Ngày thuần `yyyy-MM-dd…` → `dd/MM/yyyy` (cắt chuỗi, KHÔNG qua múi giờ); không đọc được ⇒ chuỗi rỗng. */
export function dayText(iso: string | null | undefined): string {
  const m = /^(\d{4})-(\d{2})-(\d{2})/.exec(iso ?? '');
  return m ? `${m[3]}/${m[2]}/${m[1]}` : '';
}

/** Giờ `yyyy-MM-ddTHH:mm…` → `dd/MM/yyyy HH:mm`; thiếu giờ ⇒ chỉ ngày. */
export function timeText(iso: string | null | undefined): string {
  const m = /^(\d{4})-(\d{2})-(\d{2})[T ](\d{2}):(\d{2})/.exec(iso ?? '');
  return m ? `${m[3]}/${m[2]}/${m[1]} ${m[4]}:${m[5]}` : dayText(iso);
}

/** Một nhãn trạng thái: tông (lớp `g-status--*`), icon, khoá dịch. */
export interface NightAuditTone { tone: 'success' | 'warn' | 'error' | 'info'; icon: string; key: string; }

/** Pill của MỨC vướng (UI-11-02: Chặn đỏ · Cảnh báo cao đỏ nhạt · Cần lý do cam · Cảnh báo vàng); mức lạ ⇒ info. */
export function levelTone(level: string | null | undefined): NightAuditTone {
  switch (level) {
    case 'BLOCK': return { tone: 'error', icon: 'block', key: 'night-audit.level.BLOCK' };
    case 'HIGH': return { tone: 'error', icon: 'priority_high', key: 'night-audit.level.HIGH' };
    case 'REASON': return { tone: 'warn', icon: 'edit_note', key: 'night-audit.level.REASON' };
    case 'WARN': return { tone: 'warn', icon: 'warning', key: 'night-audit.level.WARN' };
    default: return { tone: 'info', icon: 'help', key: 'night-audit.level.OTHER' };
  }
}

/** Pill của TRẠNG THÁI một dòng Kết quả kiểm: Đạt xanh; Lỗi / Quá hạn như Chặn (UI-11-02 thẻ Kết quả kiểm); còn lại theo mức. */
export function checkStatusTone(status: string | null | undefined): NightAuditTone {
  if (status === 'PASS') return { tone: 'success', icon: 'check_circle', key: 'night-audit.status.PASS' };
  if (status === 'ERROR') return { tone: 'error', icon: 'error', key: 'night-audit.status.ERROR' };
  if (status === 'TIMEOUT') return { tone: 'error', icon: 'timer_off', key: 'night-audit.status.TIMEOUT' };
  return levelTone(status);
}

/** Dải trạng thái (g-status-band) của màn Đóng ngày: đỏ còn Chặn · vàng chỉ còn cảnh báo · xanh sạch; khách sạn chưa có ngày hệ thống ⇒ null (thay bằng g-note). */
export interface NightAuditBand { tone: 'ok' | 'warn' | 'error'; icon: string; text: NightAuditText; }

/** Dải trạng thái màn Đóng ngày (F-11-02 M1; R-11-02-15). */
export function closeBand(p: NightAuditClosePreviewDTO | null | undefined): NightAuditBand | null {
  if (!p || !p.hasBusinessDate) return null;
  const day = dayText(p.businessDate);
  if (p.blockCount > 0 || !p.canClose) return { tone: 'error', icon: 'block', text: { key: 'night-audit.closeDay.bandBlocked', params: { date: day, n: p.blockCount } } };
  const warnings = p.highWarningCount + p.reasonWarningCount + p.warningCount;
  if (warnings > 0) return { tone: 'warn', icon: 'warning', text: { key: 'night-audit.closeDay.bandWarn', params: { n: warnings } } };
  return { tone: 'ok', icon: 'check_circle', text: { key: 'night-audit.closeDay.bandReady', params: { date: day } } };
}

/**
 * Lý do nút «Đóng ngày» bị khoá (khoá dịch cho chú thích) — null = mở (F-11-02 M1: khoá khi đang chạy kiểm / đang xử lý, chưa có dữ liệu, khách sạn chưa có ngày hệ thống, còn vướng Chặn).
 */
export function closeLockReason(p: NightAuditClosePreviewDTO | null | undefined, busy: boolean): string | null {
  if (busy) return 'night-audit.closeDay.lockBusy';
  if (!p) return 'night-audit.closeDay.lockNoData';
  if (!p.hasBusinessDate) return 'night-audit.noDate';
  if (p.blockCount > 0 || !p.canClose) return 'night-audit.closeDay.lockBlocked';
  return null;
}

/**
 * Việc của hộp «Đóng ngày» sau khi hộp xác nhận xong (dev 2026-12-24, D2): ngày ĐÃ đóng ⇒ 'leave' (đóng cả hộp «Đóng ngày», về trang «Ngày hệ thống» — trang tự đọc lại ngày, KHÔNG tự chạy xem trước ngày kế);
 * chưa đóng (ERR-DAY, người khác đã đóng, hộp bị chặn / lỗi tải) ⇒ 'preview' (xem trước lại như trước).
 */
export function afterCloseConfirm(closed: boolean): 'leave' | 'preview' {
  return closed ? 'leave' : 'preview';
}

/** Lý do nút «Mở lại ngày» bị khoá (R-11-03-32) — null = mở. Dòng mới nhất không phải Close / hết hạn / CF-30 = 0 / còn vướng đều do máy chủ gộp vào `canReopen` + `message`. */
export function reopenLockReason(p: NightAuditReopenPreviewDTO | null | undefined, busy: boolean): string | null {
  if (busy) return 'night-audit.closeDay.lockBusy';
  if (!p) return 'night-audit.closeDay.lockNoData';
  if (!p.hasBusinessDate) return 'night-audit.noDate';
  if (!p.canReopen || p.expectedLogId == null || !p.reopenDate) return 'night-audit.reopen.lockBlocked';
  return null;
}

/** Ô «Hạn mở lại» (F-11-03 M1): chữ + tông pill + chữ phụ; trạng thái `NONE` (dòng mới nhất không phải Close) ⇒ trống. */
export interface NightAuditDeadlineView { text: NightAuditText | null; tone: 'success' | 'error' | 'info' | null; hint: string | null; }

/** Dựng ô «Hạn mở lại» theo `DeadlineState` (decisions #15: CF-30 = 0 ⇒ «Không cho mở lại» + cách bật). */
export function deadlineView(state: string | null | undefined, deadline: string | null | undefined): NightAuditDeadlineView {
  switch (state) {
    case 'OPEN': return { text: { key: 'night-audit.reopen.deadlineOpen', params: { time: timeText(deadline) } }, tone: 'success', hint: null };
    case 'EXPIRED': return { text: { key: 'night-audit.reopen.deadlineExpired', params: { time: timeText(deadline) } }, tone: 'error', hint: null };
    case 'UNLIMITED': return { text: { key: 'night-audit.reopen.deadlineUnlimited' }, tone: 'info', hint: null };
    case 'NOT_ALLOWED': return { text: { key: 'night-audit.reopen.deadlineNotAllowed' }, tone: 'error', hint: 'night-audit.reopen.deadlineHowTo' };
    default: return { text: null, tone: null, hint: null };
  }
}

/** Màn Mở lại ngày ẩn thẻ Vướng khi dòng mới nhất không phải Close, quá hạn hoặc CF-30 = 0 (F-11-03 M1 «Trạng thái»). */
export function reopenHidesIssues(p: NightAuditReopenPreviewDTO | null | undefined): boolean {
  if (!p) return true;
  return !p.latestIsClose || p.deadlineState === 'NOT_ALLOWED' || p.deadlineState === 'EXPIRED' || p.deadlineState === 'NONE';
}

/** Một ô Lý do của hộp xác nhận: MỘT ô cho MỖI mã kiểm cần lý do (kể cả mã có hai dòng kết quả); `issueCode` = mã vướng đầu tiên mức REASON của mã đó (nhãn «Lý do cho [NA-nn] · [mã vướng]»). */
export interface NightAuditReasonSlot { checkCode: string; issueCode: string; control: string; }

/** Tên control an toàn của ô lý do theo mã kiểm (`NA-37` → `reason_NA_37`). */
export function reasonControlName(checkCode: string): string {
  return 'reason_' + checkCode.replace(/[^A-Za-z0-9]/g, '_');
}

/** Dựng các ô Lý do từ `ReasonCheckCodes` (bỏ trùng, giữ thứ tự máy chủ) + mã vướng mức REASON đầu tiên của mỗi mã trong `issues`. */
export function reasonSlots(codes: readonly string[] | null | undefined, issues: readonly NightAuditIssueDTO[] | null | undefined): NightAuditReasonSlot[] {
  const seen = new Set<string>();
  const out: NightAuditReasonSlot[] = [];
  for (const raw of codes ?? []) {
    const code = cleanText(raw);
    if (!code || seen.has(code)) continue;
    seen.add(code);
    const issue = (issues ?? []).find((i) => i.checkCode === code && i.level === 'REASON');
    out.push({ checkCode: code, issueCode: issue?.issueCode ?? '', control: reasonControlName(code) });
  }
  return out;
}

/**
 * Lượt xem trước của màn «Đóng ngày» dùng để vẽ NGAY hộp xác nhận trong lúc hộp chạy lại kiểm: chỉ khi đóng được và có ĐỦ mọi dòng vướng.
 * Màn đang lọc hoặc vướng dài hơn một trang ⇒ thiếu dòng ⇒ null (hộp chờ lượt của chính nó).
 */
export function confirmSeed(p: NightAuditClosePreviewDTO | null | undefined): NightAuditClosePreviewDTO | null {
  return p && closeLockReason(p, false) === null && (p.issues?.length ?? 0) >= p.totalIssueCount ? p : null;
}

/** Bảng «Cảnh báo sẽ được ghi lại» của hộp xác nhận: vướng mức Cảnh báo cao, Cần lý do, Cảnh báo (KHÔNG Chặn), nặng trước rồi module, mã kiểm. */
export function warningRows(issues: readonly NightAuditIssueDTO[] | null | undefined): NightAuditIssueDTO[] {
  const rank = (l: string) => { const i = (NIGHT_AUDIT_LEVELS as readonly string[]).indexOf(l); return i < 0 ? 99 : i; };
  return (issues ?? []).filter((i) => i.level !== 'BLOCK')
    .slice()
    .sort((a, b) => rank(a.level) - rank(b.level) || a.module.localeCompare(b.module) || a.checkCode.localeCompare(b.checkCode));
}

/** Lệnh Đóng ngày (CHƯA có `requestId`): `ExpectedDate` = D, một lý do (đã bỏ khoảng trắng) cho MỖI ô, Ghi chú đã bỏ khoảng trắng hoặc null (R-11-02-28…31). */
export function buildCloseCommand(expectedDate: string | null | undefined, slots: readonly NightAuditReasonSlot[], reasons: Record<string, unknown>, note: unknown): Omit<CloseDayCommand, 'requestId'> {
  return {
    expectedDate: expectedDate ?? null,
    note: cleanText(note),
    checkReasons: slots.map((s) => ({ checkCode: s.checkCode, reason: cleanText(reasons[s.control]) ?? '' })),
  };
}

/** Lệnh Mở lại ngày (CHƯA có `requestId`): `ExpectedDate` = ngày hệ thống, `ExpectedLogId` = dòng mới nhất lúc xem, `Note` = lý do đã bỏ khoảng trắng (R-11-03-21…23). */
export function buildReopenCommand(p: NightAuditReopenPreviewDTO | null | undefined, reason: unknown): Omit<ReopenDayCommand, 'requestId'> {
  return { expectedDate: p?.businessDate ?? null, expectedLogId: p?.expectedLogId ?? null, note: cleanText(reason) };
}

/** Dấu nội dung của một lệnh (khoá theo thứ tự cố định) để `RequestIntent` nhận ra lần gửi lại CÙNG nội dung. Không chứa bí mật. */
export function fingerprintOf(payload: unknown): string {
  return fingerprintText(stableJson(payload));
}

/** Kết cục một lần gửi lệnh Đóng / Mở lại ngày, dùng để chọn hành vi của hộp (M3). */
export type NightAuditOutcomeKind = 'ok' | 'dup' | 'day' | 'state' | 'busy' | 'blocked' | 'failed' | 'rejected';

const OUTCOME_RULES: OutcomeRules<NightAuditOutcomeKind> = {
  byCode: { 'ERR-DAY': 'day', 'ERR-STATE': 'state', 'ERR-BUSY': 'busy', GATE_BLOCKED: 'blocked', WRITE_FAILED: 'failed' },
  coded: 'rejected', uncoded: 'rejected',
};

/**
 * Chọn hành vi theo kết cục (F-11-02 M3, F-11-03 M3): OK · ERR-DUP · ERR-DAY · ERR-STATE · ERR-BUSY · GATE_BLOCKED · WRITE_FAILED; mọi từ chối khác (ERR-INPUT, NOTE_TOO_LONG, CHECK_REASON_INVALID, REASON_REQUIRED,
 * EXPECTED_LOG_INVALID, REQUEST_ID_INVALID, NO_SYSTEM_DATE, lỗi không mã) ⇒ 'rejected' (giữ hộp, hiện câu máy chủ).
 */
export function outcomeKind(o: Pick<CommandOutcome, 'ok' | 'code' | 'duplicate'>): NightAuditOutcomeKind {
  return classifyOutcome(OUTCOME_RULES, o.ok, o.duplicate, o.code);
}

/** Lượt xem trước đã quá 60 phút kể từ lần đọc cuối (bản lưu tạm có thể đã mất) ⇒ chạy lượt mới thay vì đọc trang Vướng. Chưa đọc lần nào ⇒ true. */
export function previewExpired(lastReadAt: number | null | undefined, now: number): boolean {
  return lastReadAt == null || now - lastReadAt >= NIGHT_AUDIT_PREVIEW_TTL_MS;
}

/** Đích điều hướng của một lối sửa: các đoạn route (dưới `/manage/<vai trò>/`) + tham số truy vấn. */
export interface NightAuditFixTarget { path: string[]; queryParams: Record<string, string>; }

/**
 * Đổi `FixLink` của máy chủ (`/main/<route>?k=v`) thành đích điều hướng TRONG ứng dụng. CHỈ route có thật ({@link NIGHT_AUDIT_FIX_ROUTES}); NA-08 ca chờ duyệt (`shift?closeRequestShiftId=`) ⇒ màn «Yêu cầu đóng ca» lọc `shiftId`
 * (R-10-03-20); route chưa có màn (vd `folio/room-charge`), đường dẫn tuyệt đối ra ngoài, tham số lạ ⇒ null (không gắn liên kết).
 */
export function resolveFixLink(link: string | null | undefined): NightAuditFixTarget | null {
  const m = /^\/main\/([a-z][a-z0-9-]*(?:\/[a-z][a-z0-9-]*)*)(?:\?(.*))?$/.exec((link ?? '').trim());
  if (!m) return null;
  let route = m[1];
  const queryParams: Record<string, string> = {};
  for (const part of (m[2] ?? '').split('&').filter((x) => x !== '')) {
    const kv = /^([A-Za-z][A-Za-z0-9]*)=([A-Za-z0-9._-]{1,64})$/.exec(part);
    if (!kv) return null;
    queryParams[kv[1]] = kv[2];
  }
  if (route === 'shift' && queryParams['closeRequestShiftId']) {
    route = 'shift/close-requests';
    queryParams['shiftId'] = queryParams['closeRequestShiftId'];
    delete queryParams['closeRequestShiftId'];
  }
  if (!NIGHT_AUDIT_FIX_ROUTES.includes(route)) return null;
  return { path: route.split('/'), queryParams };
}

/**
 * Hiện «Cần hỗ trợ kỹ thuật» (R-11-02-16, R-11-02-27): vướng có đối tượng (groupKey) hoặc máy chủ đánh dấu needsSupport, mà KHÔNG có lối sửa mở được trong ứng dụng
 * (không có fixLink, hoặc trỏ màn chưa có — {@link resolveFixLink} trả null). Có lối sửa ⇒ false.
 */
export function needsSupport(i: { fixLink?: string | null; needsSupport?: boolean | null; groupKey?: string | null }): boolean {
  return !resolveFixLink(i.fixLink) && (!!i.needsSupport || !!i.groupKey);
}

/** Câu «Hiện [n] trong [N] vướng của [NA-nn]» khi tổng của kiểm lớn hơn số dòng chi tiết đã trả (R-11-02-8); đủ ⇒ null. */
export function moreText(i: NightAuditIssueDTO): NightAuditText | null {
  return i.checkTotal > i.checkDetailCount ? { key: 'night-audit.issue.more', params: { n: i.checkDetailCount, total: i.checkTotal, code: i.checkCode } } : null;
}

/**
 * Tên đọc được của một mã trên màn — module (`MOD-nn`) hoặc kiểm (`NA-nn`, mã kiểm của Mở lại / Sửa ngày) — theo khoá i18n; chưa có khoá thì trả lại chính mã
 * (dev 2026-12-13: «MOD-10» không nói được là gì).
 */
export function codeName(translate: (key: string) => string, kind: 'module' | 'checkName', code: string | null | undefined): string {
  if (!code) return '';
  const key = `night-audit.${kind}.${code}`;
  const text = translate(key);
  return text === key ? code : text;
}

/** Tên của một dòng vướng: tên riêng của mã vướng nếu có, không thì tên kiểm sinh ra nó; thiếu cả hai thì mã vướng. */
export function issueName(translate: (key: string) => string, i: { issueCode: string; checkCode: string }): string {
  const own = codeName(translate, 'checkName', i.issueCode);
  if (own !== i.issueCode) return own;
  const check = codeName(translate, 'checkName', i.checkCode);
  return check !== i.checkCode ? check : i.issueCode;
}

/** Danh sách Module cho ô lọc của bảng Vướng: lấy từ bảng Kết quả kiểm, bỏ trùng, giữ thứ tự. Không kèm «Tất cả» — ô chọn lọc của lõi tự có mục đó. */
export function moduleOptions(checks: readonly { module: string }[] | null | undefined, label: (module: string) => string = (m) => m): { id: string; name: string }[] {
  const seen = new Set<string>();
  return (checks ?? []).map((c) => c.module).filter((m) => m && !seen.has(m) && (seen.add(m), true)).map((m) => ({ id: m, name: label(m) }));
}

/** Nhãn + icon của Loại dòng nhật ký (F-11-04 M1: «Đóng ngày» · «Mở lại ngày» · «Sửa ngày hệ thống»). */
export function logActionView(action: number | null | undefined): { key: string; icon: string } {
  switch (action) {
    case 0: return { key: 'night-audit.log.actionClose', icon: 'event_available' };
    case 1: return { key: 'night-audit.log.actionReopen', icon: 'event_repeat' };
    case 2: return { key: 'night-audit.log.actionSetDate', icon: 'edit_calendar' };
    default: return { key: 'night-audit.log.actionOther', icon: 'help' };
  }
}

/** Từ ngày lớn hơn Đến ngày (RANGE_INVALID — chặn gọi, R-11-04-9). So phần `yyyy-MM-dd`; thiếu một đầu ⇒ hợp lệ. */
export function logRangeInvalid(from: unknown, to: unknown): boolean {
  const f = typeof from === 'string' ? from.slice(0, 10) : '';
  const t = typeof to === 'string' ? to.slice(0, 10) : '';
  return f !== '' && t !== '' && f > t;
}

/** Đổi số đếm của CountByAction sang dòng đếm chip của lõi (`status` null = «Tất cả», 0 / 1 / 2 = Loại). */
export function actionCountRows(dto: NightAuditActionCountDTO | null | undefined): { status: number | null; count: number }[] | null {
  if (!dto) return null;
  return [
    { status: null, count: dto.all ?? 0 },
    { status: 0, count: dto.close ?? 0 },
    { status: 1, count: dto.reopen ?? 0 },
    { status: 2, count: dto.setDate ?? 0 },
  ];
}

/** Ô số cảnh báo của lưới nhật ký: dòng không có dữ liệu kiểm (Close cũ, Reopen, SetDate) ⇒ «—» (UI-11-04-9). */
export function logCountText(row: { hasCheckData: boolean }, n: number | null | undefined): string {
  return row.hasCheckData && n != null ? String(n) : '—';
}

/** Cột «Số vướng theo người» của tóm tắt kiểm: «Tên: n, …»; người không tên ⇒ khoá gốc; rỗng ⇒ «—». */
export function summaryUsersText(line: NightAuditSummaryLineDTO, otherLabel: string): string {
  const parts = (line.byUser ?? []).map((u) => `${u.key === 'khac' ? otherLabel : (u.userName || u.key)}: ${u.count}`);
  return parts.length ? parts.join(', ') : '—';
}

/** Hành động SSO của controller NightAudit (sso-080 + sso-102 + sso-115; decisions #17, #19, #30). */
export const NIGHT_AUDIT_ROLE_ACTIONS = ['Index', 'Detail', 'CloseDay', 'ReopenDay', 'SetDate', 'ScanIndex', 'ScanRun', 'ScanExport'] as const;

/**
 * FAIL-CLOSED quyền (RD-75): `hasRole(undefined)` của lõi trả TRUE, nên hành động spec khai mà DB chưa có RoleAction phải nhận khoá giả — nếu không nút hiện cho MỌI người rồi bấm ra 403.
 * Chỉ áp khi controller đã khai trong `roleControllers` (`declared`). Tác dụng phụ: ghi vào `roleKey`.
 */
export function failClosedRoleKeys(roleKey: Record<string, unknown>, declared: boolean, actions: readonly string[] = NIGHT_AUDIT_ROLE_ACTIONS): void {
  if (!declared) return;
  for (const a of actions) roleKey[a] ??= `__no-role-${a}__`;
}

/** Mã của vai trò / khách sạn đã đổi giữa lúc gửi và lúc nhận, hoặc nơi hiện đã đóng ⇒ bỏ kết quả (lessons #25). */
export function staleTurn(destroyed: boolean, turn: unknown, current: unknown): boolean {
  return destroyed || turn !== current;
}

/**
 * Mở một màn trong ứng dụng ở TAB MỚI, dưới vai trò đang dùng: hộp đang xem, bộ lọc và vị trí cuộn giữ nguyên, không phải bấm quay lại.
 * Liên kết `rel="opener"` chứ không mở cửa sổ kèm `noopener`: đăng nhập không «Ghi nhớ» thì phiên nằm ở sessionStorage, tab mở kèm noopener không được chép phiên
 * ⇒ bị đẩy về trang đăng nhập. Đích luôn là route CÙNG ứng dụng do router dựng — KHÔNG dùng hàm này cho địa chỉ ngoài (dev chốt 2026-12-13).
 */
export function openInNewTab(router: Router, rolePath: string, path: string[], queryParams: Record<string, unknown> = {}): void {
  const link = document.createElement('a');
  link.href = router.serializeUrl(router.createUrlTree(['/manage', rolePath, ...path], { queryParams }));
  link.target = '_blank';
  link.rel = 'opener';
  document.body.appendChild(link);
  link.click();
  link.remove();
}
