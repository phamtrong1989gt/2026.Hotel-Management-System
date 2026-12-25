// notification-log.util.ts — HÀM THUẦN của module NotificationLog (#45): khoảng ngày bắt buộc (R-14-04-52), ô tìm ≥ 3 ký tự, kiểm địa chỉ / lý do của M4 (R-14-04-16, 17, 37, 42 — cùng định nghĩa với
// NotificationLogRules ở BE), quyền fail-closed (RD-75), dừng sau `await` (lessons #25), dấu nội dung của lệnh (lessons #22), huy hiệu «99+» (R-14-06-24), pill trạng thái / kênh.
import { ADDRESS_MAX, DEFAULT_RANGE_DAYS, MAX_RANGE_DAYS, NOTIFICATION_CHANNEL, NOTIFICATION_LOG_STATUS, REASON_MAX } from './notification-log.model';

/** Ngày yyyy-MM-dd theo giờ máy (UTC+7 ở khách sạn). */
export function isoDay(d: Date): string {
  const p = (n: number) => String(n).padStart(2, '0');
  return `${d.getFullYear()}-${p(d.getMonth() + 1)}-${p(d.getDate())}`;
}

/** Độ lệch giờ Việt Nam (UTC+7, R-14-04-3) — lõi FE chưa có hàm ngày theo giờ khách sạn. */
const VN_OFFSET_MS = 7 * 60 * 60 * 1000;

/**
 * Khoảng ngày mặc định: 7 ngày gần nhất tính cả hôm nay THEO GIỜ VIỆT NAM UTC+7 (R-14-04-51, R-14-06-18) — không theo múi giờ máy người dùng (vòng sửa 2).
 * Tham số: thời điểm hiện tại (mặc định bây giờ). Trả về: fromDate / toDate dạng yyyy-MM-dd.
 */
export function defaultRange(now: Date = new Date()): { fromDate: string; toDate: string } {
  const vn = new Date(now.getTime() + VN_OFFSET_MS);
  const day = (offset: number) => {
    const d = new Date(Date.UTC(vn.getUTCFullYear(), vn.getUTCMonth(), vn.getUTCDate() - offset));
    const p = (n: number) => String(n).padStart(2, '0');
    return `${d.getUTCFullYear()}-${p(d.getUTCMonth() + 1)}-${p(d.getUTCDate())}`;
  };
  return { fromDate: day(DEFAULT_RANGE_DAYS - 1), toDate: day(0) };
}

/** Đọc yyyy-MM-dd; sai dạng ⇒ null. */
function parseDay(value: unknown): Date | null {
  if (typeof value !== 'string' || !/^\d{4}-\d{2}-\d{2}/.test(value)) return null;
  const [y, m, d] = value.slice(0, 10).split('-').map(Number);
  const date = new Date(y, m - 1, d);
  return date.getFullYear() === y && date.getMonth() === m - 1 && date.getDate() === d ? date : null;
}

/** Lỗi khoảng ngày (R-14-04-52, R-14-06-19): `invalid` trống / sai dạng · `reversed` Đến &lt; Từ · `tooLong` &gt; 92 ngày (tính cả hai đầu) · null hợp lệ. */
export function rangeError(from: unknown, to: unknown): 'invalid' | 'reversed' | 'tooLong' | null {
  const f = parseDay(from);
  const t = parseDay(to);
  if (!f || !t) return 'invalid';
  if (t < f) return 'reversed';
  const days = Math.round((t.getTime() - f.getTime()) / 86_400_000) + 1;
  return days > MAX_RANGE_DAYS ? 'tooLong' : null;
}

/** Ô tìm ngắn hơn 3 ký tự (R-14-04-52). Trống ⇒ không lỗi. */
export function searchTooShort(text: unknown): boolean {
  const s = typeof text === 'string' ? text.trim() : '';
  return s.length > 0 && s.length < 3;
}

/** Email theo R-14-04-16 (một `@`, không khoảng trắng, phần sau có dấu chấm không ở đầu / cuối, ≤ 200). Trả địa chỉ đã cắt hoặc null. */
export function normalizeEmail(value: unknown): string | null {
  const s = typeof value === 'string' ? value.trim() : '';
  if (!s || s.length > ADDRESS_MAX || /\s/.test(s)) return null;
  const at = s.indexOf('@');
  if (at <= 0 || at !== s.lastIndexOf('@') || at === s.length - 1) return null;
  const domain = s.slice(at + 1);
  return domain.indexOf('.') > 0 && !domain.endsWith('.') ? s : null;
}

/** Số SMS theo R-14-04-17 (bỏ khoảng trắng / . / - / ngoặc; + bỏ; 00 bỏ; 0 → 84; 9–15 chữ số). Trả số quốc tế hoặc null. */
export function normalizeSms(value: unknown): string | null {
  let s = (typeof value === 'string' ? value : '').replace(/[\s.\-()]/g, '');
  if (!s) return null;
  if (s.startsWith('+')) s = s.slice(1);
  else if (s.startsWith('00')) s = s.slice(2);
  else if (s.startsWith('0')) s = '84' + s.slice(1);
  return /^\d{9,15}$/.test(s) ? s : null;
}

/** Địa chỉ theo kênh của dòng nguồn (Email / SMS); kênh khác ⇒ null. */
export function normalizeAddress(channel: number | null | undefined, value: unknown): string | null {
  if (channel === NOTIFICATION_CHANNEL.Email) return normalizeEmail(value);
  if (channel === NOTIFICATION_CHANNEL.Sms) return normalizeSms(value);
  return null;
}

/** Lỗi lý do M4 (R-14-04-37, 42): `required` · `length` (&gt; 500) · `personal` (có `@` hoặc ≥ 9 chữ số liên tiếp) · null. */
export function reasonError(value: unknown): 'required' | 'length' | 'personal' | null {
  const s = typeof value === 'string' ? value.trim() : '';
  if (!s) return 'required';
  if (s.length > REASON_MAX) return 'length';
  return s.includes('@') || /\d{9,}/.test(s.replace(/[\s.\-()+]/g, '')) ? 'personal' : null;   // bỏ dấu cách / chấm / gạch / ngoặc / + trước khi đếm — khớp NotificationLogRules.ReasonHasPersonalData (R-14-04-42)
}

/** FAIL-CLOSED quyền (RD-75): controller có khai ở danh mục quyền mà hành động thiếu ⇒ khoá bằng giá trị không ai có. */
export function failClosedRoleKeys<T extends Record<string, string | number>>(roleKey: T, declared: boolean, actions: readonly string[]): T {
  const keys = roleKey as Record<string, string | number>;
  if (declared) for (const a of actions) keys[a] ??= `__no-role-${a}__`;
  return roleKey;
}

/** Dừng sau một `await` (lessons #25): hộp / màn đã đóng hoặc khách sạn / vai trò đã đổi. */
export function mustStop(destroyed: boolean, turnBefore: unknown, turnNow: unknown): boolean {
  return destroyed || turnBefore !== turnNow;
}

/** Bộ nhớ «hộp chi tiết đã gửi lại chưa» của MỘT lần mở hộp (review 2026-12-24 R8). */
export interface DetailCloseTracker {
  /** Hộp báo «đã gửi lại thành công» (gọi từ hộp, kể cả hộp con mở chồng). */
  markChanged(): void;
  /** Hộp vừa đóng với `closeData` — có phải nạp lại lưới không. */
  shouldReload(closeData: unknown): boolean;
}

/**
 * Hàm làm gì: tạo bộ nhớ cho MỘT lần mở hộp chi tiết. Đóng bằng nút trả `true` (đã gửi lại) còn Esc / bấm ra ngoài trả `undefined` dù đã gửi lại ⇒ lưới chỉ dựa vào giá trị đóng thì không nạp lại;
 * nên hộp tự báo `markChanged()` ngay khi gửi lại xong, và `shouldReload` xét cả hai nguồn. `null` = hộp tự đóng vì ĐỔI KHÁCH SẠN ⇒ lưới đã tự nạp theo khách sạn mới, không nạp lần nữa.
 * Tham số: không. Trả về: `markChanged` · `shouldReload(closeData)` — true khi (đóng = true hoặc đã báo gửi lại) và không phải đóng vì đổi khách sạn. Tác dụng phụ: chỉ đổi cờ trong bộ nhớ.
 */
export function createDetailCloseTracker(): DetailCloseTracker {
  let changed = false;
  return {
    markChanged: () => { changed = true; },
    shouldReload: (closeData) => closeData !== null && (closeData === true || changed),
  };
}

/** Băm djb2 (hex) — chỉ để so «cùng nội dung», không đảo ngược. */
export function textDigest(text: string | null | undefined): string {
  const s = text ?? '';
  if (s === '') return '';
  let h = 5381;
  for (let i = 0; i < s.length; i++) h = ((h << 5) + h + s.charCodeAt(i)) >>> 0;
  return h.toString(16);
}

/** Dấu nội dung của lệnh (lessons #22): bỏ requestId; chuỗi (địa chỉ, lý do — dữ liệu cá nhân) chỉ giữ băm. */
export function commandFingerprint(kind: string, content: Record<string, unknown>): string {
  const safe: Record<string, unknown> = {};
  for (const [k, v] of Object.entries(content)) {
    if (k === 'requestId') continue;
    safe[k] = typeof v === 'string' ? textDigest(v) : v;
  }
  return `${kind}:${JSON.stringify(safe)}`;
}

/** Chữ huy hiệu: 0 ⇒ rỗng, &gt; 99 ⇒ «99+» (R-14-06-24). */
export function badgeText(count: number | null | undefined): string {
  const n = Number(count ?? 0);
  if (!Number.isFinite(n) || n <= 0) return '';
  return n > 99 ? '99+' : String(Math.trunc(n));
}

/**
 * Hàm làm gì: «dd/MM/yyyy HH:mm» (giờ máy) của một thời điểm ISO; trống / sai ⇒ ''. Dùng cho nhãn dòng liên kết ở hộp chi tiết (review UX 2026-12-24 S1a — không hiện «#mã dòng»).
 */
export function formatLogTime(value: string | null | undefined): string {
  if (!value) return '';
  const d = new Date(value);
  if (Number.isNaN(d.getTime())) return '';
  const p = (n: number) => String(n).padStart(2, '0');
  return `${p(d.getDate())}/${p(d.getMonth() + 1)}/${d.getFullYear()} ${p(d.getHours())}:${p(d.getMinutes())}`;
}

/**
 * Hàm làm gì: nhãn nút «Dòng nguồn / Dòng nối tiếp» = «Thời điểm · Kênh» (S1a: thay «#123»). Thiếu một phần thì chỉ ghi phần còn lại; thiếu cả hai ⇒ ''.
 * Tham số: thời điểm ISO của dòng liên kết; tên kênh đã dịch. Trả về: chữ nhãn. Tác dụng phụ: không.
 */
export function linkedLogLabel(createdDate: string | null | undefined, channelName: string | null | undefined): string {
  return [formatLogTime(createdDate), (channelName ?? '').trim()].filter(Boolean).join(' · ');
}

/** Pill Trạng thái — cột màu mạnh DUY NHẤT (UI-14-04-4). */
export const LOG_STATUS_PILL = {
  [NOTIFICATION_LOG_STATUS.Sent]: { text: 'Đã gửi', textKey: 'notification-log.statuses.1', icon: 'check_circle', color: 'success' as const },
  [NOTIFICATION_LOG_STATUS.Failed]: { text: 'Lỗi', textKey: 'notification-log.statuses.2', icon: 'error', color: 'error' as const },
  [NOTIFICATION_LOG_STATUS.Skipped]: { text: 'Bỏ qua', textKey: 'notification-log.statuses.3', icon: 'skip_next', color: 'muted' as const },
  [NOTIFICATION_LOG_STATUS.Bounced]: { text: 'Thư trả lại', textKey: 'notification-log.statuses.4', icon: 'undo', color: 'warn' as const },
};

/** Pill Kênh — xám (UI-14-04-4). */
export const CHANNEL_PILL = {
  [NOTIFICATION_CHANNEL.Email]: { text: 'Email', textKey: 'notification-log.channels.0', icon: 'mail', color: 'muted' as const },
  [NOTIFICATION_CHANNEL.Sms]: { text: 'SMS', textKey: 'notification-log.channels.1', icon: 'sms', color: 'muted' as const },
  [NOTIFICATION_CHANNEL.Internal]: { text: 'Nội bộ', textKey: 'notification-log.channels.2', icon: 'campaign', color: 'muted' as const },
};
