// parts/hkr-view.util.ts — HÀM THUẦN của hộp kết quả lô buồng phòng: thứ tự dòng («chưa đổi» lên đầu), số đếm, CÂU KẾT LUẬN (còn phòng nào chưa đổi, bấm gì) và chữ «Sao chép danh sách lỗi».
// Dữ liệu vào là `HkRowResult`. Không Angular, không mạng.
import type { HkRowResult } from './room-plan-hk.util';

/** Đang gửi lại («Thử lại») / đang chạy tiếp («Tiếp tục»); '' = đứng yên. */
export type HkrBusy = '' | 'retry' | 'resume';

/** Nhóm của một dòng, theo thứ tự người dùng cần đọc. `inactive` = bỏ qua vì KHÔNG đổi được (ngừng sử dụng / phòng không còn). */
export type HkrGroup = 'error' | 'pending' | 'changed' | 'inactive' | 'same' | 'done';

const ORDER: Readonly<Record<HkrGroup, number>> = { error: 0, pending: 1, changed: 2, inactive: 3, same: 4, done: 5 };

/** Số dòng mỗi trang của bảng (UI-05-03-8). */
export const HKR_PAGE = 100;

/** Số đếm của một bảng kết quả. */
export interface HkrCounts {
  total: number;
  done: number;
  skipped: number;
  error: number;
  pending: number;
  /** Phòng đã đổi sau lần gửi mà bảng này ghi lại. */
  changed: number;
  inactive: number;
  /** Phòng không còn (máy chủ bỏ qua kèm NOT_FOUND). */
  missing: number;
  /** Dòng lỗi vì người khác vừa đổi (ERR-STATE) — «Thử lại» sẽ đè lên giá trị của họ. */
  conflicts: number;
  /** Phòng CHƯA ở trạng thái đích: lỗi + chưa xử lý + đã đổi sau đó + ngừng sử dụng + không còn. */
  notChanged: number;
}

/** Một câu: khoá i18n + tham số. */
export interface HkrText { key: string; params?: Record<string, unknown>; }

/** Câu kết luận ở đầu hộp. */
export interface HkrVerdict { tone: 'success' | 'info' | 'warn' | 'error'; icon: string; title: HkrText; hints: HkrText[]; }

/**
 * Hàm làm gì: nhóm của một dòng.
 * @param r kết quả một phòng. @returns nhóm. Tác dụng phụ: không.
 */
export function hkrGroup(r: HkRowResult): HkrGroup {
  if (r.outcome === 'error') return 'error';
  if (r.outcome === 'pending') return 'pending';
  if (r.outcome === 'changed') return 'changed';
  if (r.outcome === 'skipped') return r.skipReason === 'noChange' ? 'same' : 'inactive';
  return 'done';
}

/**
 * Hàm làm gì: xếp «chưa đổi» lên đầu (lỗi → chưa xử lý → đã đổi sau đó → ngừng sử dụng → đã đúng sẵn → đã xử lý); trong một nhóm giữ thứ tự máy chủ (Lô, STT).
 * @param rows kết quả. @returns mảng MỚI. Tác dụng phụ: không.
 */
export function hkrSort(rows: readonly HkRowResult[]): HkRowResult[] {
  return [...rows].sort((a, b) => ORDER[hkrGroup(a)] - ORDER[hkrGroup(b)]);
}

/**
 * Hàm làm gì: số đếm của bảng.
 * @param rows kết quả. @returns số đếm. Tác dụng phụ: không.
 */
export function hkrCounts(rows: readonly HkRowResult[]): HkrCounts {
  const c: HkrCounts = { total: rows.length, done: 0, skipped: 0, error: 0, pending: 0, changed: 0, inactive: 0, missing: 0, conflicts: 0, notChanged: 0 };
  for (const r of rows) {
    if (r.outcome === 'done') c.done++;
    else if (r.outcome === 'skipped') { c.skipped++; if (r.skipReason === 'outOfSet') c.inactive++; else if (r.skipReason === 'notFound') c.missing++; }
    else if (r.outcome === 'pending') c.pending++;
    else if (r.outcome === 'changed') c.changed++;
    else { c.error++; if (r.errorCode === 'ERR-STATE') c.conflicts++; }
  }
  c.notChanged = c.error + c.pending + c.changed + c.inactive + c.missing;
  return c;
}

/**
 * Hàm làm gì: câu kết luận — còn bao nhiêu phòng chưa đổi và bấm gì.
 * @param c số đếm; @param busy đang gửi lại / chạy tiếp; @param status tên trạng thái đích đã dịch.
 * @returns tông, icon, tiêu đề, các dòng hướng dẫn (có phòng đã đổi sau đó thì thêm câu «kết quả của lần gửi trước»). Tác dụng phụ: không.
 */
export function hkrVerdict(c: HkrCounts, busy: HkrBusy, status: string): HkrVerdict {
  const k = (name: string, params?: Record<string, unknown>): HkrText => ({ key: `room-plan.hk.result.${name}`, params });
  if (busy) {
    const n = busy === 'retry' ? c.error : c.pending;
    return { tone: 'info', icon: 'sync', title: k(busy === 'retry' ? 'head.retrying' : 'head.resuming', { n }), hints: [k('hint.keepRunning')] };
  }
  const since = c.changed > 0 ? [k('hint.changedSince', { n: c.changed })] : [];
  if (c.pending > 0) {
    const hints = [k('hint.resume', { n: c.pending })];
    if (c.error > 0) hints.push(k('hint.errorLater', { n: c.error }));
    return { tone: 'warn', icon: 'event_busy', title: k('head.dayStopped', { n: c.notChanged }), hints: [...hints, ...since] };
  }
  if (c.error > 0) {
    const hint = c.conflicts > 0 ? k('hint.overwrite', { n: c.error, status }) : k('hint.retry', { n: c.error });
    return { tone: 'error', icon: 'error', title: k('head.notChanged', { n: c.notChanged, status }), hints: [hint, ...since] };
  }
  const left = c.changed + c.inactive + c.missing;
  if (left > 0) {
    const hints = [...since, ...(c.inactive > 0 ? [k('hint.inactive')] : []), ...(c.missing > 0 ? [k('hint.missing')] : [])];
    return { tone: 'warn', icon: c.changed > 0 ? 'history' : 'info', title: k('head.notChanged', { n: left, status }), hints };
  }
  const same = c.skipped;
  if (c.done > 0) return { tone: 'success', icon: 'check_circle', title: k('head.done', { n: c.done, status }), hints: same > 0 ? [k('hint.same', { n: same })] : [] };
  return { tone: 'success', icon: 'check_circle', title: k('head.nothing', { status }), hints: [] };
}

/**
 * Hàm làm gì: mã các phòng CHƯA ở trạng thái đích, theo thứ tự cần đọc — để báo khi hộp đã đóng.
 * @param rows kết quả. @returns mã phòng. Tác dụng phụ: không.
 */
export function hkrLeft(rows: readonly HkRowResult[]): string[] {
  return hkrSort(rows).filter((r) => { const g = hkrGroup(r); return g !== 'done' && g !== 'same'; }).map((r) => r.code);
}

/**
 * Hàm làm gì: chữ «Sao chép danh sách lỗi» — mỗi phòng lỗi / chưa xử lý một dòng.
 * @param rows kết quả; @param lineOf dựng một dòng đã dịch. @returns văn bản nhiều dòng. Tác dụng phụ: không.
 */
export function hkrCopyText(rows: readonly HkRowResult[], lineOf: (r: HkRowResult) => string): string {
  return rows.filter((r) => r.outcome === 'error' || r.outcome === 'pending').map(lineOf).join('\n');
}
