// scan/night-audit-scan.util.ts — hàm THUẦN của F-11-06 «Rà soát dữ liệu» (đợt 3, A-135): kiểm khoảng ngày giống máy chủ (R-11-06-6, 29 — trần 31 ngày), lệnh chạy, lựa chọn bộ lọc,
// nhóm dòng kết quả theo module rồi ngày (R-11-06-17), pill trạng thái (thêm UNSUPPORTED — không giả đạt), khoá nút (R-11-06-32), tham số xuất (đúng phần đang hiển thị — R-11-06-30).
// Không Angular — test node `scripts/tests/night-audit-dot3.util.test.mjs`.

import type { NightAuditScanCheckOptionDTO, NightAuditScanCommand, NightAuditScanDayDTO, NightAuditScanInfoDTO, NightAuditScanQuery, NightAuditScanResultDTO, NightAuditScanRowDTO } from '../night-audit.model';
import { NightAuditText, NightAuditTone, checkStatusTone, dayText } from '../night-audit.util';
import { isoDay } from '../set-date/night-audit-set-date.util';

/** Trần cứng số ngày của khoảng (A-135; máy chủ cũng chặn ở 31 dù CF-32 lớn hơn). */
export const NIGHT_AUDIT_SCAN_MAX_DAYS = 31;

/** Trạng thái dòng «không hỗ trợ rà soát». */
export const NIGHT_AUDIT_SCAN_UNSUPPORTED = 'UNSUPPORTED';

/** Trạng thái dòng kiểm «Hiện tại» chưa chạy vì lượt bị gián đoạn (A-138 (3)). */
export const NIGHT_AUDIT_SCAN_NOT_SCANNED = 'NOT_SCANNED';

/** Mã từ chối: lượt hết hạn / của người khác (R-11-06-24). */
export const NIGHT_AUDIT_SCAN_EXPIRED = 'SCAN_RUN_EXPIRED';

/** Mã từ chối của một phản hồi Rà soát: `data.resultCode` (kết quả / trang) hoặc `field` (mọi endpoint, kể cả tệp xuất) — null khi không có. */
export function scanRejectCode(res: unknown): string | null {
  const r = res as { data?: { resultCode?: string | null } | null; field?: string | null } | null | undefined;
  return r?.data?.resultCode || r?.field || null;
}

/** Bộ lọc đang chọn ở hàng lọc của màn Rà soát. */
export interface NightAuditScanFilter {
  from: string | null;
  to: string | null;
  module: string | null;
  checkCode: string | null;
}

/** Số ngày của khoảng, tính cả hai đầu (`yyyy-MM-dd`, không qua múi giờ). */
export function scanDayCount(from: string, to: string): number {
  const f = Date.UTC(+from.slice(0, 4), +from.slice(5, 7) - 1, +from.slice(8, 10));
  const t = Date.UTC(+to.slice(0, 4), +to.slice(5, 7) - 1, +to.slice(8, 10));
  return Math.round((t - f) / 86_400_000) + 1;
}

/**
 * Lỗi khoảng ngày theo đúng thứ tự máy chủ (R-11-06-29): thiếu ⇒ Từ &gt; Đến ⇒ Đến &gt; ngày hệ thống ⇒ quá trần. Trả khoá dịch + tham số, hoặc null khi hợp lệ.
 * @param maxDays trần của khách sạn (min(CF-32, 31) do máy chủ trả)
 */
export function scanRangeError(from: string | null, to: string | null, systemDate: string | null, maxDays: number): NightAuditText | null {
  const f = isoDay(from);
  const t = isoDay(to);
  const d = isoDay(systemDate);
  if (!f || !t) return { key: 'night-audit.scan.errDate' };
  if (f > t) return { key: 'night-audit.scan.errFromAfterTo' };
  if (d && t > d) return { key: 'night-audit.scan.errToAfterSystem', params: { date: dayText(systemDate) } };
  const max = Math.min(maxDays || NIGHT_AUDIT_SCAN_MAX_DAYS, NIGHT_AUDIT_SCAN_MAX_DAYS);
  if (scanDayCount(f, t) > max) return { key: 'night-audit.scan.errTooLong', params: { n: max } };
  return null;
}

/**
 * Lỗi khoảng ngày chia theo TỪNG Ô (dev 2026-12-24 S5b: luật của một ô là kiểm của ô đó, hiện ngay dưới ô): thiếu ngày ⇒ ô thiếu; Đến &gt; ngày hệ thống ⇒ ô Đến; Từ &gt; Đến và quá trần
 * là luật «một trong hai» ⇒ hiện ở CẢ HAI ô. Cùng câu và cùng thứ tự với {@link scanRangeError}; khoảng hợp lệ ⇒ cả hai null.
 */
export function scanRangeFieldErrors(from: string | null, to: string | null, systemDate: string | null, maxDays: number): { from: NightAuditText | null; to: NightAuditText | null } {
  const error = scanRangeError(from, to, systemDate, maxDays);
  if (!error) return { from: null, to: null };
  const f = isoDay(from);
  const t = isoDay(to);
  if (!f || !t) return { from: f ? null : error, to: t ? null : error };
  if (error.key === 'night-audit.scan.errToAfterSystem') return { from: null, to: error };
  return { from: error, to: error };
}

/** Lệnh Chạy rà soát từ bộ lọc (bộ lọc trống ⇒ null = không lọc). */
export function buildScanCommand(f: NightAuditScanFilter): NightAuditScanCommand {
  return { fromDate: isoDay(f.from), toDate: isoDay(f.to), module: f.module || null, checkCode: f.checkCode || null };
}

/** Lựa chọn Mã kiểm theo module đang chọn (danh mục máy chủ trả; chỉ mã có cột Rà soát khác «Không»). */
export function scanCheckChoices(info: NightAuditScanInfoDTO | null | undefined, module: string | null): NightAuditScanCheckOptionDTO[] {
  return (info?.checks ?? []).filter((c) => !module || c.module === module);
}

/** Một nhóm module của bảng kết quả: các dòng sắp theo ngày (dòng không gắn ngày — «Hiện tại» / không hỗ trợ — xuống cuối) rồi mã kiểm. */
export interface NightAuditScanGroup {
  module: string;
  rows: NightAuditScanRowDTO[];
  issueCount: number;
}

/** Nhóm dòng kết quả theo module rồi ngày (R-11-06-17); module có vướng xếp trước, rồi theo mã module. */
export function groupScanRows(rows: readonly NightAuditScanRowDTO[] | null | undefined): NightAuditScanGroup[] {
  const map = new Map<string, NightAuditScanRowDTO[]>();
  for (const r of rows ?? []) {
    const list = map.get(r.module) ?? [];
    list.push(r);
    map.set(r.module, list);
  }
  const key = (r: NightAuditScanRowDTO) => r.date ? isoDay(r.date)! : '9999-12-31';
  return [...map.entries()]
    .map(([module, list]) => ({
      module,
      rows: [...list].sort((a, b) => key(a).localeCompare(key(b)) || a.checkCode.localeCompare(b.checkCode)),
      issueCount: list.reduce((s, r) => s + (r.issueCount || 0), 0),
    }))
    .sort((a, b) => (b.issueCount > 0 ? 1 : 0) - (a.issueCount > 0 ? 1 : 0) || a.module.localeCompare(b.module));
}

/** Pill trạng thái của dòng kết quả: UNSUPPORTED ⇒ «Chưa hỗ trợ rà soát» (tông thông tin, KHÔNG phải Đạt); còn lại như bảng Kết quả kiểm của cổng. */
export function scanStatusTone(status: string | null | undefined): NightAuditTone {
  if (status === NIGHT_AUDIT_SCAN_UNSUPPORTED) return { tone: 'info', icon: 'help_outline', key: 'night-audit.scan.unsupported' };
  if (status === NIGHT_AUDIT_SCAN_NOT_SCANNED) return { tone: 'warn', icon: 'schedule', key: 'night-audit.scan.notScanned' };
  return checkStatusTone(status);
}

/** Các ngày «Chưa rà soát xong» (nút Chạy lại riêng ngày — R-11-06-26). */
export function unfinishedDays(result: NightAuditScanResultDTO | null | undefined): NightAuditScanDayDTO[] {
  return (result?.days ?? []).filter((d) => !d.done);
}

/** Nút Xuất file khoá khi chưa có kết quả hoặc đang chạy (R-11-06-32). */
export function scanExportLocked(result: NightAuditScanResultDTO | null | undefined, running: boolean): boolean {
  return running || !result?.scanRunId;
}

/** Tham số đọc / xuất từ bản tạm: ĐÚNG bộ lọc của bảng Vướng đang hiển thị (R-11-06-30) — bỏ giá trị trống. */
export function scanIssueQuery(result: NightAuditScanResultDTO, view: { module?: string | null; checkCode?: string | null; date?: string | null; level?: string | null }, pageIndex?: number, pageSize?: number): NightAuditScanQuery {
  const q: NightAuditScanQuery = { scanRunId: result.scanRunId };
  if (view.module) q.module = view.module;
  if (view.checkCode) q.checkCode = view.checkCode;
  if (view.date) q.date = isoDay(view.date);
  if (view.level) q.level = view.level;
  if (pageIndex != null) q.pageIndex = pageIndex;
  if (pageSize != null) q.pageSize = pageSize;
  return q;
}
