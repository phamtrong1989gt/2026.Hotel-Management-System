// set-date/night-audit-set-date.util.ts — hàm THUẦN của F-11-05 «Sửa ngày hệ thống» (đợt 3, A-135): ngày ISO không qua múi giờ, lý do khoá nút (R-11-05-30), lệnh gửi theo lượt xem trước (R-11-05-19),
// câu hỏi xác nhận (bước SET_DATE 1). Không Angular — test node `scripts/tests/night-audit-dot3.util.test.mjs`.

import type { NightAuditSetDatePreviewDTO, SetDateCommand } from '../night-audit.model';
import { cleanText, dayText } from '../night-audit.util';

/**
 * Ngày `yyyy-MM-dd` của ô chọn ngày (Date của trình duyệt hoặc chuỗi ISO) — lấy NGÀY theo lịch người dùng thấy, KHÔNG đổi múi giờ (tránh lùi một ngày khi chuyển UTC).
 * Trả `null` khi trống / không hợp lệ.
 */
export function isoDay(value: unknown): string | null {
  if (value instanceof Date) {
    if (Number.isNaN(value.getTime())) return null;
    const pad = (n: number) => String(n).padStart(2, '0');
    return `${value.getFullYear()}-${pad(value.getMonth() + 1)}-${pad(value.getDate())}`;
  }
  if (typeof value === 'string') {
    const m = /^(\d{4})-(\d{2})-(\d{2})/.exec(value.trim());
    return m ? `${m[1]}-${m[2]}-${m[3]}` : null;
  }
  return null;
}

/**
 * Ô chọn ngày (`ct-date` nhận Date) từ `yyyy-MM-dd`: dựng Date theo NGÀY LỊCH địa phương (00:00, không qua UTC) — nơi DUY NHẤT của module được dựng Date (test dot1 canh).
 * Trả `null` khi trống / sai dạng.
 */
export function dayAsDate(day: string | null | undefined): Date | null {
  const iso = isoDay(day);
  return iso ? new Date(+iso.slice(0, 4), +iso.slice(5, 7) - 1, +iso.slice(8, 10)) : null;
}

/**
 * Lý do khoá nút «Sửa ngày hệ thống» (khoá dịch) — null = mở (R-11-05-30): đang xử lý · chưa có ngày hệ thống · chưa chọn N · N vi phạm điều kiện · lượt xem trước chưa khớp N đang chọn · còn vướng Chặn.
 * @param p lượt xem trước đang xem
 * @param picked N đang chọn (`yyyy-MM-dd`)
 * @param busy đang tải / đang gửi
 */
export function setDateLockReason(p: NightAuditSetDatePreviewDTO | null | undefined, picked: string | null, busy: boolean): string | null {
  if (busy) return 'night-audit.setDate.lockBusy';
  if (!p || !p.hasBusinessDate) return 'night-audit.setDate.lockNoDate';
  if (!picked) return 'night-audit.setDate.lockPick';
  if (isoDay(p.newDate) !== picked) return 'night-audit.setDate.lockStale';
  if (p.dateErrorCode) return 'night-audit.setDate.lockDate';
  if (!p.canSetDate) return 'night-audit.setDate.lockBlocked';
  return null;
}

/** Lệnh gửi (chưa có `requestId`): N, D và `ExpectedLogId` CỦA lượt xem trước đang xem (R-11-05-19), lý do đã cắt. */
export function buildSetDateCommand(p: NightAuditSetDatePreviewDTO | null | undefined, reason: unknown): Omit<SetDateCommand, 'requestId'> {
  return { newDate: isoDay(p?.newDate), expectedDate: isoDay(p?.businessDate), expectedLogId: p?.expectedLogId ?? null, note: cleanText(reason) };
}

/** Tham số câu hỏi xác nhận «Sửa ngày hệ thống từ [D] sang [N]? …» (bước SET_DATE 1). */
export function setDateConfirmParams(p: NightAuditSetDatePreviewDTO | null | undefined): { from: string; to: string } {
  return { from: dayText(p?.businessDate), to: dayText(p?.newDate) };
}

/** Khoảng chọn được hiển thị: (L, C + 1] — «sau [L]» chỉ khi đã có dòng Close (R-11-05-7). */
export function setDateRangeText(p: NightAuditSetDatePreviewDTO | null | undefined): { key: string; params: Record<string, string> } {
  const max = dayText(p?.maxDate);
  return p?.lastClosedDate
    ? { key: 'night-audit.setDate.rangeAfter', params: { last: dayText(p.lastClosedDate), max } }
    : { key: 'night-audit.setDate.rangeMax', params: { max } };
}
