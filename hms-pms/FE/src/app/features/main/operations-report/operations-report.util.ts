// operations-report.util.ts — HÀM THUẦN của module Báo cáo vận hành #47 (không Angular / DOM — test ở `FE/scripts/tests/operations-report-util.test.mjs`).
// Gồm: ngày `yyyy-MM-dd` ↔ Date, bộ lọc mặc định theo báo cáo (R-15-05-3, R-15-06-6, R-15-07-6, R-15-09-6, R-15-10-6, R-15-12-6 — ngày do GetContext tính), lỗi bộ lọc theo ĐÚNG thứ tự của máy chủ
// (`OperationsReportRules.ValidateRange` / `NormalizeKeyword`), tham số GET (tên khớp `OperationsReport*Query`, danh sách nối dấu phẩy — A-131 mục 1) và thân lệnh Xuất / In ĐỦ 15 trường (lessons #13),
// khoá Xem / Xuất / In (UI-15-05-3…5), chữ chỉ số (mẫu 0 ⇒ null ⇒ «—», KHÔNG «0%» — R-15-07-12, R-15-10-10), câu vượt trần (dải g-note — UI-15-05-4, 5), điều kiện mở M2 / M3 / M5 / M8,
// dừng sau `await` khi đổi khách sạn (lessons #25), quyền FAIL-CLOSED (RD-75).

import {
  ARRIVAL_DEFAULT_STATUSES, ARRIVAL_STATUSES, DEPARTURE_STATUSES, OPERATIONS_DATA_STATE, OPERATIONS_REPORT_KEYWORD_MAX, OPERATIONS_REPORT_KEYWORD_MIN, OPERATIONS_REPORT_KIND,
  OPERATIONS_REPORT_MAX_DAYS, OPERATIONS_REPORT_MAX_WAREHOUSES, STOCK_LEVEL,
  OperationsReportArrivalGroupRowDTO, OperationsReportCityLedgerRowDTO, OperationsReportContextDTO, OperationsReportDepositRowDTO, OperationsReportFilter, OperationsReportKind,
  OperationsReportOptionDTO, OperationsReportOutputCommand, OperationsReportStockRowDTO, OperationsReportUserDTO,
} from './operations-report.model';

/** Báo cáo FE: một `EOperationsReportKind` của BE hoặc Dashboard (không có Xuất / In — R-15-10-23). */
export type OperationsReportKey = OperationsReportKind | 'dashboard';

/** Lỗi bộ lọc (mã chung C15 — cùng thứ tự kiểm của máy chủ). */
export type OperationsReportFilterError =
  'DATE_REQUIRED' | 'DATE_ORDER' | 'DATE_AFTER_SYSTEM' | 'RANGE_TOO_LONG' | 'KEYWORD_TOO_SHORT' | 'KEYWORD_TOO_LONG' | 'TOO_MANY_WAREHOUSES';

/** Lý do khoá nút Xem. */
export type OperationsReportViewBlock = 'noRole' | 'loadingContext' | 'noContext' | 'noSystemDate' | 'filter' | 'running';

/** Lý do khoá Xuất / In (khoá i18n `operations-report.block.<lý do>`). */
export type OperationsReportOutputBlock = 'notViewed' | 'failed' | 'running' | 'changed';

/** Tông pill / dải của lõi. */
export type OperationsReportTone = 'success' | 'warn' | 'error' | 'info' | 'muted';

const DAY_RE = /^(\d{4})-(\d{2})-(\d{2})/;
const MS_PER_DAY = 86_400_000;

/**
 * Hàm làm gì: năm / tháng / ngày có phải MỘT NGÀY LỊCH THẬT không — loại 30/02, 31/04, 29/02 của năm không nhuận, tháng 0 / 13, ngày 0 (review 2026-12-24 R12-G a:
 * `new Date(2026, 1, 30)` lặng lẽ thành 02/03 nên đoạn chỉ so dạng `\d{4}-\d{2}-\d{2}` cho lọt ngày không có thật).
 * Tham số: `y` năm đủ 4 số · `m` tháng 1–12 · `d` ngày. Trả về: true nếu đúng ngày lịch. Tác dụng phụ: không.
 */
export function isCalendarDay(y: number, m: number, d: number): boolean {
  if (!Number.isInteger(y) || !Number.isInteger(m) || !Number.isInteger(d) || y < 1 || m < 1 || m > 12 || d < 1) return false;
  const t = new Date(0);
  t.setUTCFullYear(y, m - 1, d);   // không dùng Date.UTC: năm 0–99 bị đổi thành 1900–1999
  return t.getUTCFullYear() === y && t.getUTCMonth() === m - 1 && t.getUTCDate() === d;
}

/**
 * Hàm làm gì: đưa giá trị ô ngày (Date của `ct-date`, chuỗi ISO của máy chủ / URL) về `yyyy-MM-dd` theo NGÀY ĐỊA PHƯƠNG. Chuỗi đúng dạng nhưng KHÔNG phải ngày lịch thật (`2026-02-30`) ⇒ null.
 * Tham số: `value` — Date | chuỗi | khác. Trả về: chuỗi ngày hoặc null (trống / không đọc được / ngày không có thật). Tác dụng phụ: không.
 */
export function toDateOnly(value: unknown): string | null {
  if (value instanceof Date) {
    if (Number.isNaN(value.getTime())) return null;
    const p = (n: number) => String(n).padStart(2, '0');
    return `${value.getFullYear()}-${p(value.getMonth() + 1)}-${p(value.getDate())}`;
  }
  if (typeof value === 'string') {
    const m = DAY_RE.exec(value.trim());
    return m && isCalendarDay(+m[1], +m[2], +m[3]) ? `${m[1]}-${m[2]}-${m[3]}` : null;
  }
  return null;
}

/** Hàm làm gì: `yyyy-MM-dd` ⇒ Date 00:00 địa phương (cho `ct-date` / `ct-date-range`). Trả về null khi trống / sai / ngày không có thật (không cuộn sang ngày khác). */
export function dateOnlyToDate(day: string | null | undefined): Date | null {
  const m = day ? DAY_RE.exec(day) : null;
  return m && isCalendarDay(+m[1], +m[2], +m[3]) ? new Date(+m[1], +m[2] - 1, +m[3]) : null;
}

/** Hàm làm gì: `yyyy-MM-dd` (hoặc ISO) ⇒ «dd/MM/yyyy»; trống ⇒ ''. */
export function formatDmy(day: string | null | undefined): string {
  const d = toDateOnly(day);
  return d ? `${d.slice(8, 10)}/${d.slice(5, 7)}/${d.slice(0, 4)}` : '';
}

/** Hàm làm gì: số ngày lịch của khoảng [from, to] tính CẢ hai đầu (01/12 – 03/12 = 3). Ngày sai ⇒ 0. */
export function rangeDays(from: string | null, to: string | null): number {
  const a = from ? DAY_RE.exec(from) : null;
  const b = to ? DAY_RE.exec(to) : null;
  if (!a || !b) return 0;
  return Math.round((Date.UTC(+b[1], +b[2] - 1, +b[3]) - Date.UTC(+a[1], +a[2] - 1, +a[3])) / MS_PER_DAY) + 1;
}

/** Hàm làm gì: bộ lọc rỗng (danh sách trống = mọi giá trị; Loại số dư 0 «Tất cả khác 0»; thẻ 0 «Khách đến»; Xem theo 0 «Theo người»). */
export function emptyFilter(): OperationsReportFilter {
  return {
    keyword: '', balanceKind: 0, asOfDate: null, partnerId: null, date: null, tab: 0, statuses: [], roomTypeIds: [], groupByReservation: false,
    fromDate: null, toDate: null, warehouseIds: [], onlyWarning: false, viewMode: 0,
  };
}

/** Hàm làm gì: ô Trạng thái MẶC ĐỊNH của một thẻ Khách đến và đi (R-15-06-10, 12: Khách đến = Đã đặt, Đã nhận, Đã trả, Không đến; Khách đi = Chờ trả phòng, Đã trả phòng). */
export function defaultStatuses(tab: number): number[] {
  return tab === 1 ? [...DEPARTURE_STATUSES] : [...ARRIVAL_DEFAULT_STATUSES];
}

/**
 * Hàm làm gì: đổi thẻ Khách đến ↔ Khách đi (review UX 2026-12-24 S10a): ô Trạng thái về mặc định của thẻ mới; ĐÃ Xem rồi ⇒ `rerun` = true để màn đọc lại ngay như Sổ công nợ
 * (đổi thẻ mà bảng vẫn là thẻ cũ làm người dùng đọc nhầm); CHƯA Xem ⇒ chỉ đổi ô, KHÔNG chạy (UI-15-06-3). Chọn lại đúng thẻ đang mở ⇒ không đổi, không chạy.
 * Tham số: bộ lọc đang chỉnh, thẻ mới (0 đến · 1 đi), đã Xem chưa. Trả về: bộ lọc mới + có đọc lại không. Tác dụng phụ: không.
 */
export function switchArrivalTab(filter: OperationsReportFilter, tab: number, viewed: boolean): { filter: OperationsReportFilter; rerun: boolean } {
  if (tab === filter.tab) return { filter, rerun: false };
  return { filter: { ...filter, tab, statuses: defaultStatuses(tab) }, rerun: viewed };
}

/** Hàm làm gì: miền ô Trạng thái của một thẻ (BE `_arrivalStatuses` / `_departureStatuses` — giá trị ngoài miền ⇒ PARAM_INVALID ở máy chủ). */
export function statusDomain(tab: number): number[] {
  return tab === 1 ? [...DEPARTURE_STATUSES] : [...ARRIVAL_STATUSES];
}

/**
 * Hàm làm gì: bộ lọc MẶC ĐỊNH của một báo cáo theo ngữ cảnh khách sạn (mở màn, «Đặt lại bộ lọc», đổi khách sạn — UI-15-05-2). Ngày mặc định do máy chủ tính ở GetContext:
 * City Ledger Đến ngày = D (R-15-05-28) · Khách đến / đi Ngày = D (R-15-06-6) · Báo cáo nhanh = FlashDate (R-15-07-6) · Tồn kho đầu tháng … D (R-15-09-6) · Dashboard D (R-15-10-6) ·
 * Kiểm soát nội bộ InternalControlFrom … D (R-15-12-6). Tham số: `key` — báo cáo; `ctx` — ngữ cảnh (null ⇒ ngày trống). Trả về: bộ lọc mới. Tác dụng phụ: không.
 */
export function defaultFilter(key: OperationsReportKey, ctx: OperationsReportContextDTO | null): OperationsReportFilter {
  const f = emptyFilter();
  const d = toDateOnly(ctx?.systemDate);
  switch (key) {
    case OPERATIONS_REPORT_KIND.CityLedger: f.asOfDate = d; break;
    case OPERATIONS_REPORT_KIND.ArrivalDeparture: f.date = d; f.statuses = defaultStatuses(0); break;
    case OPERATIONS_REPORT_KIND.DailyFlash: f.date = toDateOnly(ctx?.flashDate) ?? d; break;
    case OPERATIONS_REPORT_KIND.Stock: f.fromDate = toDateOnly(ctx?.monthStart) ?? d; f.toDate = d; break;
    case OPERATIONS_REPORT_KIND.InternalControl: f.fromDate = toDateOnly(ctx?.internalControlFrom) ?? d; f.toDate = d; break;
    case 'dashboard': f.date = d; break;
    default: break;
  }
  return f;
}

/** Tham số URL do Dashboard truyền sang khi bấm số / «Xem danh sách» / «Đi tới» (review UX 2026-12-24 D4b): `?date=yyyy-MM-dd` = Ngày xem. */
export interface OperationsDrill { date: string }

/** Hàm làm gì: đọc `date` từ URL (phải là NGÀY LỊCH THẬT `yyyy-MM-dd` — `2026-02-30` bị bỏ, không lọt thành ngày khác; sai / trống ⇒ bỏ). Tham số: `get` — lấy một tham số query theo tên. Trả về: drill hoặc null. Tác dụng phụ: không. */
export function readDrill(get: (key: string) => string | null): OperationsDrill | null {
  const date = toDateOnly(get('date'));
  return date ? { date } : null;
}

/**
 * Hàm làm gì: áp tham số của Dashboard vào bộ lọc của báo cáo mở ra. Khách đến và đi: ngày xem; City Ledger: tính đến ngày xem; Guest Ledger: số tại thời điểm xem (chỉ cần Xem ngay);
 * Kiểm soát nội bộ: từ ngày 1 của tháng tới ngày xem (đúng kỳ của ô trên Dashboard). Trang khác hoặc không có tham số ⇒ null (không tự Xem).
 * Tham số: `key` — báo cáo; `filter` — bộ lọc đang có; `drill` — tham số đã đọc. Trả về: bộ lọc mới hoặc null. Tác dụng phụ: không.
 */
export function applyDrill(key: OperationsReportKey, filter: OperationsReportFilter, drill: OperationsDrill | null): OperationsReportFilter | null {
  if (!drill) return null;
  switch (key) {
    case OPERATIONS_REPORT_KIND.ArrivalDeparture: return { ...filter, date: drill.date };
    case OPERATIONS_REPORT_KIND.GuestLedger: return { ...filter };
    case OPERATIONS_REPORT_KIND.CityLedger: return { ...filter, asOfDate: drill.date };
    case OPERATIONS_REPORT_KIND.InternalControl: return { ...filter, fromDate: `${drill.date.slice(0, 8)}01`, toDate: drill.date };
    default: return null;
  }
}

/** Hàm làm gì: lỗi ô Tìm kiếm (`OperationsReportRules.NormalizeKeyword`: cắt khoảng trắng; trống ⇒ không lọc; < 2 ⇒ KEYWORD_TOO_SHORT; > 100 ⇒ quá dài). */
export function keywordError(keyword: string | null | undefined): 'KEYWORD_TOO_SHORT' | 'KEYWORD_TOO_LONG' | null {
  const k = (keyword ?? '').trim();
  if (!k) return null;
  if (k.length < OPERATIONS_REPORT_KEYWORD_MIN) return 'KEYWORD_TOO_SHORT';
  return k.length > OPERATIONS_REPORT_KEYWORD_MAX ? 'KEYWORD_TOO_LONG' : null;
}

/** Hàm làm gì: lỗi khoảng ngày theo ĐÚNG thứ tự `OperationsReportRules.ValidateRange` (trống → thứ tự → quá D → quá 366 ngày). */
export function rangeError(from: string | null, to: string | null, systemDate: string | null): OperationsReportFilterError | null {
  if (!from || !to) return 'DATE_REQUIRED';
  if (from > to) return 'DATE_ORDER';
  if (systemDate && to > systemDate) return 'DATE_AFTER_SYSTEM';
  return rangeDays(from, to) > OPERATIONS_REPORT_MAX_DAYS ? 'RANGE_TOO_LONG' : null;
}

/**
 * Hàm làm gì: lỗi bộ lọc đang chỉnh của một báo cáo (chặn Xem — lỗi hiện dưới hàng lọc). Guest Ledger / Tiền cọc / Khách đến và đi: ô Tìm kiếm; City Ledger: không chặn (Đến ngày sau D chỉ chú thích —
 * R-15-05-31); Báo cáo nhanh / Dashboard: Ngày ≤ D; Tồn kho: khoảng ngày → Tìm kiếm → Kho ≤ 100; Kiểm soát nội bộ: khoảng ngày. Trả về: mã lỗi hoặc null. Tác dụng phụ: không.
 */
export function filterError(key: OperationsReportKey, f: OperationsReportFilter, systemDate: string | null): OperationsReportFilterError | null {
  switch (key) {
    case OPERATIONS_REPORT_KIND.GuestLedger:
    case OPERATIONS_REPORT_KIND.Deposit:
    case OPERATIONS_REPORT_KIND.ArrivalDeparture:
      return keywordError(f.keyword);
    case OPERATIONS_REPORT_KIND.DailyFlash:
    case 'dashboard':
      return f.date && systemDate && f.date > systemDate ? 'DATE_AFTER_SYSTEM' : null;
    case OPERATIONS_REPORT_KIND.Stock:
      return rangeError(f.fromDate, f.toDate, systemDate) ?? keywordError(f.keyword) ?? (f.warehouseIds.length > OPERATIONS_REPORT_MAX_WAREHOUSES ? 'TOO_MANY_WAREHOUSES' : null);
    case OPERATIONS_REPORT_KIND.InternalControl:
      return rangeError(f.fromDate, f.toDate, systemDate);
    default:
      return null;
  }
}

/** Hàm làm gì: Đến ngày của City Ledger sau D ⇒ hiện chú thích «được tính là ngày hệ thống» (R-15-05-31, UI-15-05-15 — không chặn). */
export function asOfAfterSystem(key: OperationsReportKey, f: OperationsReportFilter, systemDate: string | null): boolean {
  return key === OPERATIONS_REPORT_KIND.CityLedger && !!f.asOfDate && !!systemDate && f.asOfDate > systemDate;
}

/**
 * Hàm làm gì: lý do khoá nút Xem (UI-15-05-3: không quyền Index, chưa nạp ngữ cảnh, khách sạn chưa có ngày hệ thống, bộ lọc lỗi, đang chạy).
 * Trả về: lý do đầu tiên gặp hoặc null (Xem được). Tác dụng phụ: không.
 */
export function viewBlock(state: {
  hasIndex: boolean; contextState: 'loading' | 'ready' | 'failed'; ctx: OperationsReportContextDTO | null; filterError: OperationsReportFilterError | null; running: boolean;
}): OperationsReportViewBlock | null {
  if (!state.hasIndex) return 'noRole';
  if (state.contextState === 'loading') return 'loadingContext';
  if (state.contextState === 'failed' || !state.ctx) return 'noContext';
  if (!state.ctx.systemDate) return 'noSystemDate';
  if (state.filterError) return 'filter';
  if (state.running) return 'running';
  return null;
}

/** Hàm làm gì: lý do khoá Xuất / In (UI-15-05-4, 5): chưa chạy, lần chạy gần nhất lỗi, đang xử lý, ô lọc đã đổi mà chưa Xem lại (S8). Bảng rỗng KHÔNG khoá. */
export function outputBlock(viewed: boolean, failed: boolean, running: boolean, filterChanged = false): OperationsReportOutputBlock | null {
  if (!viewed) return 'notViewed';
  if (failed) return 'failed';
  if (running) return 'running';
  if (filterChanged) return 'changed';
  return null;
}

/**
 * Hàm làm gì: bộ lọc đang chỉnh có KHÁC bộ lọc của lần Xem gần nhất không (review UX 2026-12-24 S8) — khác ⇒ khoá Xuất / In và nhắc «bấm Xem để cập nhật», vì tệp xuất / bản in LUÔN theo bộ lọc đã Xem (lessons #14)
 * nên nếu để mở thì người dùng tưởng tệp theo ô đang thấy. So theo GIÁ TRỊ: chuỗi cắt khoảng trắng đầu / cuối, trống = null = undefined = false, mảng không phân biệt thứ tự.
 * Tham số: `applied` bộ lọc đã Xem (null ⇒ chưa Xem ⇒ không «đổi»), `current` bộ lọc đang chỉnh. Trả về: true nếu có ô khác. Tác dụng phụ: không.
 */
export function filtersDiffer(applied: object | null | undefined, current: object): boolean {
  if (!applied) return false;
  const norm = (v: unknown): string => {
    if (v == null || v === false) return '';
    if (Array.isArray(v)) return v.map(String).sort().join(',');
    return typeof v === 'string' ? v.trim() : String(v);
  };
  const a = applied as Record<string, unknown>;
  const c = current as Record<string, unknown>;
  for (const key of new Set([...Object.keys(a), ...Object.keys(c)])) {
    if (norm(a[key]) !== norm(c[key])) return true;
  }
  return false;
}


/** Hàm làm gì: báo cáo có nút Xuất Excel không (Dashboard KHÔNG — R-15-10-23). */
export function hasExport(key: OperationsReportKey): boolean { return key !== 'dashboard'; }

/** Hàm làm gì: báo cáo có nút In không (Dashboard và Kiểm soát nội bộ KHÔNG — R-15-10-23, R-15-12-34; máy chủ trả PARAM_INVALID). */
export function hasPrint(key: OperationsReportKey): boolean { return key !== 'dashboard' && key !== OPERATIONS_REPORT_KIND.InternalControl; }

/** Ghi một giá trị vào tham số GET (null / chuỗi trống ⇒ không gửi). */
function put(q: Record<string, unknown>, key: string, value: unknown): void {
  if (value === null || value === undefined) return;
  if (typeof value === 'string' && value.trim() === '') return;
  q[key] = typeof value === 'string' ? value.trim() : value;
}

/** Ghi một danh sách số vào tham số GET dạng «1,2» (binder dấu phẩy của BE — A-131 mục 1); rỗng ⇒ không gửi. */
function putIds(q: Record<string, unknown>, key: string, ids: readonly number[]): void {
  if (ids.length > 0) q[key] = ids.join(',');
}

/**
 * Hàm làm gì: tham số GET của endpoint đọc chính một báo cáo (tên khớp thuộc tính `OperationsReport*Query` của BE) + phân trang.
 * Báo cáo nhanh / Dashboard: chỉ `date`. Kiểm soát nội bộ: hai bộ phân trang (bảng chính + Điều chỉnh kiểm kê). Trả về: bản đồ tham số. Tác dụng phụ: không.
 */
export function buildQuery(key: OperationsReportKey, f: OperationsReportFilter, pageIndex: number, pageSize: number, stockPageIndex = 1, stockPageSize = pageSize): Record<string, unknown> {
  const q: Record<string, unknown> = {};
  switch (key) {
    case OPERATIONS_REPORT_KIND.GuestLedger:
      put(q, 'keyword', f.keyword);
      q['balanceKind'] = f.balanceKind;
      break;
    case OPERATIONS_REPORT_KIND.Deposit:
      put(q, 'keyword', f.keyword);
      break;
    case OPERATIONS_REPORT_KIND.CityLedger:
      put(q, 'asOfDate', f.asOfDate);
      put(q, 'partnerId', f.partnerId);
      break;
    case OPERATIONS_REPORT_KIND.ArrivalDeparture:
      put(q, 'date', f.date);
      q['tab'] = f.tab;
      putIds(q, 'statuses', f.statuses);
      putIds(q, 'roomTypeIds', f.roomTypeIds);
      put(q, 'keyword', f.keyword);
      q['groupByReservation'] = f.groupByReservation;
      break;
    case OPERATIONS_REPORT_KIND.DailyFlash:
    case 'dashboard':
      put(q, 'date', f.date);
      return q;
    case OPERATIONS_REPORT_KIND.Stock:
      put(q, 'fromDate', f.fromDate);
      put(q, 'toDate', f.toDate);
      putIds(q, 'warehouseIds', f.warehouseIds);
      put(q, 'keyword', f.keyword);
      q['onlyWarning'] = f.onlyWarning;
      break;
    case OPERATIONS_REPORT_KIND.InternalControl:
      put(q, 'fromDate', f.fromDate);
      put(q, 'toDate', f.toDate);
      q['viewMode'] = f.viewMode;
      q['stockPageIndex'] = stockPageIndex;
      q['stockPageSize'] = stockPageSize;
      break;
    default:
      break;
  }
  q['pageIndex'] = pageIndex;
  q['pageSize'] = pageSize;
  return q;
}

/**
 * Hàm làm gì: thân lệnh Xuất / In (`OperationsReportOutputCommand`) từ bộ lọc ĐÃ ÁP ở lần Xem gần nhất — LUÔN đủ 15 trường (lessons #13); trường báo cáo không dùng về giá trị trung tính.
 * Danh sách gửi dạng mảng (thân JSON — `CommaSeparatedListJsonConverter` nhận mảng lẫn «1,2»). Tham số: `kind` — báo cáo; `f` — bộ lọc đã chụp. Trả về: thân lệnh mới. Tác dụng phụ: không.
 */
export function buildOutputCommand(kind: OperationsReportKind, f: OperationsReportFilter): OperationsReportOutputCommand {
  const K = OPERATIONS_REPORT_KIND;
  const kw = (f.keyword ?? '').trim();
  const usesKeyword = kind === K.GuestLedger || kind === K.Deposit || kind === K.ArrivalDeparture || kind === K.Stock;
  const arrival = kind === K.ArrivalDeparture;
  const ranged = kind === K.Stock || kind === K.InternalControl;
  return {
    report: kind,
    keyword: usesKeyword && kw ? kw : null,
    balanceKind: kind === K.GuestLedger ? f.balanceKind : 0,
    asOfDate: kind === K.CityLedger ? f.asOfDate : null,
    partnerId: kind === K.CityLedger ? f.partnerId : null,
    date: arrival || kind === K.DailyFlash ? f.date : null,
    tab: arrival ? f.tab : 0,
    statuses: arrival ? [...f.statuses] : [],
    roomTypeIds: arrival ? [...f.roomTypeIds] : [],
    groupByReservation: arrival ? f.groupByReservation : false,
    fromDate: ranged ? f.fromDate : null,
    toDate: ranged ? f.toDate : null,
    warehouseIds: kind === K.Stock ? [...f.warehouseIds] : [],
    onlyWarning: kind === K.Stock ? f.onlyWarning : false,
    viewMode: kind === K.InternalControl ? f.viewMode : 0,
  };
}

/** Hàm làm gì: số Tiền cọc của dòng có mở được M2 không (dòng đơn thật, Tiền cọc > 0 — UI-15-05-13; hàng Tổng không mở). */
export function canOpenDeposit(row: OperationsReportDepositRowDTO | null | undefined): boolean {
  return !!row && row.reservationId > 0 && row.deposit > 0;
}

/** Hàm làm gì: tham số GET của M2 (GetDepositDetail) — null khi dòng không mở được. */
export function depositDetailQuery(row: OperationsReportDepositRowDTO): Record<string, unknown> | null {
  return canOpenDeposit(row) ? { reservationId: row.reservationId } : null;
}

/** Hàm làm gì: số Công nợ phải thu của dòng có mở được M3 không (dòng đối tác thật — UI-15-05-13). */
export function canOpenCityLedger(row: OperationsReportCityLedgerRowDTO | null | undefined): boolean {
  return !!row && row.partnerId > 0;
}

/** Hàm làm gì: tham số GET của M3 (GetCityLedgerDetail) — CÙNG Đến ngày của lần Xem (lessons #14); null khi dòng không mở được. */
export function cityLedgerDetailQuery(applied: OperationsReportFilter, row: OperationsReportCityLedgerRowDTO, pageIndex: number, pageSize: number): Record<string, unknown> | null {
  if (!canOpenCityLedger(row)) return null;
  const q: Record<string, unknown> = { partnerId: row.partnerId };
  put(q, 'asOfDate', applied.asOfDate);
  q['pageIndex'] = pageIndex;
  q['pageSize'] = pageSize;
  return q;
}

/** Hàm làm gì: dòng đơn (Gom theo đơn) có mở được M5 không. */
export function canOpenArrivalRooms(row: OperationsReportArrivalGroupRowDTO | null | undefined): boolean {
  return !!row && row.reservationId > 0;
}

/** Hàm làm gì: tham số GET của M5 (GetArrivalDepartureRooms) = bộ lọc M4 ĐÃ ÁP + `reservationId` + phân trang (R-15-06-23). */
export function arrivalRoomsQuery(applied: OperationsReportFilter, row: OperationsReportArrivalGroupRowDTO, pageIndex: number, pageSize: number): Record<string, unknown> | null {
  if (!canOpenArrivalRooms(row)) return null;
  return { ...buildQuery(OPERATIONS_REPORT_KIND.ArrivalDeparture, applied, pageIndex, pageSize), reservationId: row.reservationId };
}

/** Hàm làm gì: số Tồn cuối kỳ của dòng có mở được M8 không (dòng sản phẩm thật — UI-15-09-12). */
export function canOpenStockMovements(row: OperationsReportStockRowDTO | null | undefined): boolean {
  return !!row && row.productId > 0;
}

/**
 * Hàm làm gì: tham số GET của M8 (GetStockMovements): sản phẩm + kỳ + kho của LẦN XEM; dòng có kho (ô Kho có chọn) ⇒ chỉ kho của dòng (R-15-09-21). Null khi dòng không mở được.
 */
export function stockMovementsQuery(applied: OperationsReportFilter, row: OperationsReportStockRowDTO, pageIndex: number, pageSize: number): Record<string, unknown> | null {
  if (!canOpenStockMovements(row)) return null;
  const q: Record<string, unknown> = { productId: row.productId };
  put(q, 'fromDate', applied.fromDate);
  put(q, 'toDate', applied.toDate);
  putIds(q, 'warehouseIds', row.warehouseId != null && row.warehouseId > 0 ? [row.warehouseId] : applied.warehouseIds);
  q['pageIndex'] = pageIndex;
  q['pageSize'] = pageSize;
  return q;
}

/**
 * Hàm làm gì: chữ của MỘT chỉ số / số tiền ngoài bảng: null / không hữu hạn ⇒ «—» (mẫu số 0 — KHÔNG «0%»); còn lại qua `format` (định dạng của lõi).
 * Tham số: `value`; `format` — hàm định dạng số hữu hạn. Trả về: chữ. Tác dụng phụ: không.
 */
export function metricText(value: number | null | undefined, format: (n: number) => string): string {
  return typeof value === 'number' && Number.isFinite(value) ? format(value) : '—';
}

/** Hàm làm gì: câu của máy chủ có phải câu VƯỢT TRẦN Xuất / In (`OperationsReportRules.MsgLimit`: «Kết quả vượt N dòng, hãy thu hẹp bộ lọc») ⇒ dải g-note thay cho toast. */
export function isLimitMessage(message: unknown): boolean {
  return typeof message === 'string' && /^Kết quả vượt [\d.,\s]+ dòng/.test(message.trim());
}

/** Hàm làm gì: khoá i18n + tông của trạng thái số liệu (R-15-07-7, R-15-10-14): Đã chốt (xanh) · Tạm tính / Chưa có số chốt (vàng). */
export function dataStateView(state: number | null | undefined): { key: string; tone: OperationsReportTone } {
  if (state === OPERATIONS_DATA_STATE.Closed) return { key: 'operations-report.dataState.0', tone: 'success' };
  if (state === OPERATIONS_DATA_STATE.NoSnapshot) return { key: 'operations-report.dataState.2', tone: 'warn' };
  return { key: 'operations-report.dataState.1', tone: 'warn' };
}

/** Hàm làm gì: tông pill Cảnh báo tồn (UI-15-09-9: Tồn âm đỏ · Dưới tối thiểu cam · Vượt tối đa xanh dương · Đã tắt theo dõi xám · Bình thường không pill ⇒ null). */
export function stockLevelTone(level: number | null | undefined): OperationsReportTone | null {
  switch (level) {
    case STOCK_LEVEL.Negative: return 'error';
    case STOCK_LEVEL.BelowMinimum: return 'warn';
    case STOCK_LEVEL.AboveMaximum: return 'info';
    case STOCK_LEVEL.Disabled: return 'muted';
    default: return null;
  }
}

/** Hàm làm gì: tên hiển thị của người dùng lõi (displayName → fullName → userName → mã); không có ⇒ ''. */
export function userText(user: OperationsReportUserDTO | null | undefined, id?: number | null): string {
  return user?.displayName || user?.fullName || user?.userName || (id ? String(id) : '');
}

/** Hàm làm gì: khoá Folio mở sẵn của dòng Guest Ledger cho màn Folio (`FolioMainData.folioKey`: mã phòng-đơn, 0 = Sổ quỹ chung). */
export function folioKeyOf(row: { folioReservationRoomId?: number | null }): number {
  return row.folioReservationRoomId ?? 0;
}

/**
 * Hàm làm gì: đổi trang báo cáo (`OperationsReportPageDTO` / trang Khách đến và đi) sang phong bì danh sách của lõi (`data` / `totalRecord` / `page`) để `BaseMainModuleComponent.searchPage`
 * ghi lưới + paginator. Lần chạy lỗi ⇒ danh sách rỗng (KHÔNG hiện số một phần — R-15-05-42). `rows` cho phép chọn mảng khác (Gom theo đơn ⇒ `groups`).
 */
export function toListEnvelope<T>(page: { rows?: T[]; totalRows?: number; pageIndex?: number } | null, pageIndex: number, rows?: T[]): { status: boolean; data: T[]; totalRecord: number; page: number } {
  return { status: true, data: rows ?? page?.rows ?? [], totalRecord: page?.totalRows ?? 0, page: page?.pageIndex || pageIndex };
}

/** Hàm làm gì: số thứ tự bắt đầu của trang (trang 2 × 50 ⇒ 50) cho cột STT của bảng. */
export function sttOffset(pageIndex: number | undefined, pageSize: number | undefined): number {
  const i = Math.max(1, Math.trunc(Number(pageIndex) || 1));
  const s = Math.max(0, Math.trunc(Number(pageSize) || 0));
  return (i - 1) * s;
}

/**
 * Hàm làm gì: lượt bất đồng bộ có phải DỪNG không (lessons #25): màn đã huỷ, khách sạn (bộ phận) đổi, hoặc đã có lượt Xem / đổi ngữ cảnh mới hơn.
 * Tham số: `destroyed`; `turnBefore` / `turnNow` — bộ phận lúc gửi / bây giờ; `genBefore` / `genNow` — số lượt lúc gửi / bây giờ. Trả về: true = bỏ kết quả. Tác dụng phụ: không.
 */
export function mustStop(destroyed: boolean, turnBefore: unknown, turnNow: unknown, genBefore: number, genNow: number): boolean {
  return destroyed || turnBefore !== turnNow || genBefore !== genNow;
}

/** Hàm làm gì: FAIL-CLOSED quyền (RD-75) — vai trò khai controller mà thiếu hành động ⇒ gán khoá không ai có. Trả về: chính `roleKey`. */
export function failClosedRoleKeys<T extends Record<string, string | number>>(roleKey: T, declared: boolean, actions: readonly string[]): T {
  const keys = roleKey as Record<string, string | number>;
  if (declared) for (const a of actions) keys[a] ??= `__no-role-${a}__`;
  return roleKey;
}

/** Hàm làm gì: nhãn một mục ô lọc «Mã · Tên» kèm hậu tố Ngừng sử dụng (UI-15-05-2). */
export function optionLabel(o: Pick<OperationsReportOptionDTO, 'code' | 'name' | 'status'>, stoppedSuffix: string): string {
  const base = o.code && o.code !== o.name ? `${o.code} · ${o.name}` : o.name;
  return o.status === false && stoppedSuffix ? `${base} (${stoppedSuffix})` : base;
}

/** Hàm làm gì: danh sách ô chọn `{ id, name }` từ mục ô lọc (giữ thứ tự máy chủ). */
export function toChoices(options: readonly OperationsReportOptionDTO[] | null | undefined, stoppedSuffix: string): { id: number; name: string }[] {
  return (options ?? []).map((o) => ({ id: o.id, name: optionLabel(o, stoppedSuffix) }));
}

/** Hàm làm gì: đọc danh sách số của ô chọn nhiều (bỏ phần tử không phải số hữu hạn). */
export function toIds(value: unknown): number[] {
  return Array.isArray(value) ? value.map(Number).filter((n) => Number.isFinite(n)) : [];
}
