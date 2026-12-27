// revenue-report.util.ts — HÀM THUẦN của module Báo cáo doanh thu #46 (không Angular / DOM — test ở `FE/scripts/tests/revenue-report-util.test.mjs`).
// Gồm: ngày `yyyy-MM-dd` ↔ Date, bộ lọc mặc định theo báo cáo (R-15-01-9, R-15-02-9, R-15-08-6), lỗi bộ lọc theo ĐÚNG thứ tự của máy chủ (`RevenueReportRules.ValidateRange`),
// tham số đọc / thân lệnh Xuất – In (đủ trường — lessons #13), khoá nút Xem / Xuất / In (UI-15-01-3…5), chữ chỉ số (mẫu 0 ⇒ null ⇒ «—», KHÔNG «0%» — R-15-01-23),
// nhận câu vượt trần (EXPORT_LIMIT / PRINT_LIMIT ⇒ dải g-note, không toast — UI-15-01-4, 5), điều kiện mở hộp chi tiết M2 / M6, dừng sau `await` khi đổi khách sạn (lessons #25), quyền FAIL-CLOSED.

import {
  REVENUE_REPORT_KIND, REVENUE_REPORT_MAX_DAYS, REVENUE_REPORT_UNGROUPED_ID,
  RevenueReportClosedDayDTO, RevenueReportContextDTO, RevenueReportFilter, RevenueReportKind, RevenueReportOccupancyRowDTO, RevenueReportOptionDTO,
  RevenueReportOutputCommand, RevenueReportPageDTO, RevenueReportPageKind, RevenueReportReconciliationDTO, RevenueReportReconciliationPage,
  RevenueReportReconciliationRowDTO, RevenueReportServiceRowDTO,
} from './revenue-report.model';
export { mustStop } from '../../shared/write-command.util';

/** Lỗi bộ lọc (mã chung C15 — cùng thứ tự kiểm của máy chủ). */
export type RevenueReportFilterError = 'DATE_REQUIRED' | 'DATE_ORDER' | 'DATE_AFTER_SYSTEM' | 'RANGE_TOO_LONG';

/** Lý do khoá nút Xem. */
export type RevenueReportViewBlock = 'noRole' | 'loadingContext' | 'noContext' | 'noSystemDate' | 'noClosedDay' | 'filter' | 'running';

/** Lý do khoá Xuất / In (khoá i18n `revenue-report.block.<lý do>`). */
export type RevenueReportOutputBlock = 'notViewed' | 'failed' | 'running' | 'changed';

/** Dòng chú thích dưới bảng: khoá i18n + tham số. */
export interface RevenueReportNote { key: string; params?: Record<string, unknown>; }

const DAY_RE = /^(\d{4})-(\d{2})-(\d{2})/;
const MS_PER_DAY = 86_400_000;

/**
 * Hàm làm gì: đưa giá trị ô ngày (Date của `ct-date`, chuỗi ISO của máy chủ) về `yyyy-MM-dd` theo NGÀY ĐỊA PHƯƠNG.
 * Tham số: `value` — Date | chuỗi | khác. Trả về: chuỗi ngày hoặc null (trống / không đọc được). Tác dụng phụ: không.
 */
export function toDateOnly(value: unknown): string | null {
  if (value instanceof Date) {
    if (Number.isNaN(value.getTime())) return null;
    const p = (n: number) => String(n).padStart(2, '0');
    return `${value.getFullYear()}-${p(value.getMonth() + 1)}-${p(value.getDate())}`;
  }
  if (typeof value === 'string') {
    const m = DAY_RE.exec(value.trim());
    return m ? `${m[1]}-${m[2]}-${m[3]}` : null;
  }
  return null;
}

/** Hàm làm gì: `yyyy-MM-dd` ⇒ Date 00:00 địa phương (cho `ct-date` / `ct-date-range`). Trả về null khi trống / sai. */
export function dateOnlyToDate(day: string | null | undefined): Date | null {
  const m = day ? DAY_RE.exec(day) : null;
  return m ? new Date(+m[1], +m[2] - 1, +m[3]) : null;
}

/** Hàm làm gì: `yyyy-MM-dd` (hoặc ISO) ⇒ «dd/MM/yyyy»; trống ⇒ ''. */
export function formatDmy(day: string | null | undefined): string {
  const d = toDateOnly(day);
  return d ? `${d.slice(8, 10)}/${d.slice(5, 7)}/${d.slice(0, 4)}` : '';
}

/** Hàm làm gì: số ngày lịch của khoảng [from, to] tính CẢ hai đầu (12/11 – 14/11 = 3). Ngày sai ⇒ 0. */
export function rangeDays(from: string | null, to: string | null): number {
  const a = from ? DAY_RE.exec(from) : null;
  const b = to ? DAY_RE.exec(to) : null;
  if (!a || !b) return 0;
  return Math.round((Date.UTC(+b[1], +b[2] - 1, +b[3]) - Date.UTC(+a[1], +a[2] - 1, +a[3])) / MS_PER_DAY) + 1;
}

/** Hàm làm gì: bộ lọc rỗng (mọi danh sách trống = mọi giá trị; Cách xem 0; Giảm giá toàn đơn «Tất cả»). */
export function emptyFilter(): RevenueReportFilter {
  return { fromDate: null, toDate: null, viewMode: 0, roomTypeIds: [], serviceTypeIds: [], discountFilter: 0, groupByDate: false, partnerGroupIds: [], partnerIds: [], date: null };
}

/**
 * Hàm làm gì: bộ lọc MẶC ĐỊNH của một báo cáo theo ngữ cảnh khách sạn (dùng khi mở màn, «Đặt lại bộ lọc», đổi khách sạn — UI-15-01-2).
 * Công suất: D − 6 … D (R-15-01-9) · ADR / RevPAR / nhóm dịch vụ / nguồn khách: ngày đầu tháng chứa D … D (R-15-02-9) · Night Audit: ngày Close mới nhất (R-15-08-6).
 * Tham số: `kind` — báo cáo; `ctx` — ngữ cảnh (null ⇒ ngày trống). Trả về: bộ lọc mới. Tác dụng phụ: không.
 */
export function defaultFilter(kind: RevenueReportPageKind, ctx: RevenueReportContextDTO | null): RevenueReportFilter {
  const f = emptyFilter();
  const d = toDateOnly(ctx?.systemDate);
  if (kind === REVENUE_REPORT_KIND.NightAudit) {
    f.date = toDateOnly(ctx?.latestClosedDay);
    return f;
  }
  f.toDate = d;
  f.fromDate = kind === REVENUE_REPORT_KIND.Occupancy ? toDateOnly(ctx?.occupancyFrom) ?? d : toDateOnly(ctx?.monthStart) ?? d;
  return f;
}

/** Tham số URL do Dashboard vận hành truyền sang khi bấm «Xem chi tiết» (review UX 2026-12-24 D4b): `?date=yyyy-MM-dd` = Ngày xem của Dashboard; `?from=` = ngày đầu của bảng trong hộp chi tiết ADR / RevPAR (R-15-10-47). */
export interface RevenueDrill { date: string; from?: string }

/** Hàm làm gì: đọc `date` và `from` từ URL (đúng dạng ngày, `from` không sau `date`; không thì bỏ). Tham số: `get` — lấy một tham số query theo tên. Trả về: drill hoặc null. Tác dụng phụ: không. */
export function readDrill(get: (key: string) => string | null): RevenueDrill | null {
  const date = toDateOnly(get('date'));
  if (!date) return null;
  const from = toDateOnly(get('from'));
  return from && from <= date ? { date, from } : { date };
}

/**
 * Hàm làm gì: áp ngày của Dashboard vào bộ lọc: Công suất / ADR / RevPAR / Doanh thu theo nhóm dịch vụ nhận `Từ ngày = Đến ngày = date`, có `from` thì Từ ngày = from (ngày sau D thì bỏ — máy chủ từ chối). Trang khác ⇒ null (không tự Xem).
 * Tham số: `kind` — báo cáo; `filter` — bộ lọc đang có; `drill` — tham số đã đọc; `systemDate` — D. Trả về: bộ lọc mới hoặc null. Tác dụng phụ: không.
 */
export function applyDrill(kind: RevenueReportPageKind, filter: RevenueReportFilter, drill: RevenueDrill | null, systemDate: string | null): RevenueReportFilter | null {
  const K = REVENUE_REPORT_KIND;
  if (!drill || (kind !== K.Occupancy && kind !== K.Adr && kind !== K.Revpar && kind !== K.ServiceRevenue && kind !== K.NightAudit)) return null;
  if (systemDate && drill.date > systemDate) return null;
  if (kind === K.NightAudit) return { ...filter, date: drill.date };   // A-238: lối tắt từ «Đóng ngày» — báo cáo của đúng ngày vừa đóng
  return { ...filter, fromDate: drill.from ?? drill.date, toDate: drill.date };
}

/**
 * Hàm làm gì: lỗi bộ lọc theo ĐÚNG thứ tự kiểm của máy chủ (`RevenueReportRules.ValidateRange`: trống → thứ tự → quá D → quá 366 ngày); Night Audit chỉ cần Ngày kinh doanh.
 * Tham số: `kind`, `f` — bộ lọc; `systemDate` — D (`yyyy-MM-dd`, null = chưa có); `maxDays` — trần ngày (vắng ⇒ 366).
 * Trả về: mã lỗi hoặc null. Tác dụng phụ: không.
 */
export function filterError(kind: RevenueReportPageKind, f: RevenueReportFilter, systemDate: string | null, maxDays: number = REVENUE_REPORT_MAX_DAYS): RevenueReportFilterError | null {
  if (kind === REVENUE_REPORT_KIND.NightAudit) return f.date ? null : 'DATE_REQUIRED';
  if (!f.fromDate || !f.toDate) return 'DATE_REQUIRED';
  if (f.fromDate > f.toDate) return 'DATE_ORDER';
  if (systemDate && f.toDate > systemDate) return 'DATE_AFTER_SYSTEM';
  if (rangeDays(f.fromDate, f.toDate) > (maxDays > 0 ? maxDays : REVENUE_REPORT_MAX_DAYS)) return 'RANGE_TOO_LONG';
  return null;
}

/**
 * Hàm làm gì: lý do khoá nút Xem (UI-15-01-3: khoá khi chưa có khách sạn / ngày hệ thống, Night Audit chưa đóng ngày nào, bộ lọc lỗi, đang chạy; không quyền Index).
 * Trả về: lý do đầu tiên gặp hoặc null (Xem được). Tác dụng phụ: không.
 */
export function viewBlock(kind: RevenueReportPageKind, state: {
  hasIndex: boolean; contextState: 'loading' | 'ready' | 'failed'; ctx: RevenueReportContextDTO | null; closedDayCount: number; filterError: RevenueReportFilterError | null; running: boolean;
}): RevenueReportViewBlock | null {
  if (!state.hasIndex) return 'noRole';
  if (state.contextState === 'loading') return 'loadingContext';
  if (state.contextState === 'failed' || !state.ctx) return 'noContext';
  if (!state.ctx.systemDate) return 'noSystemDate';
  if (kind === REVENUE_REPORT_KIND.NightAudit && state.closedDayCount === 0) return 'noClosedDay';
  if (state.filterError) return 'filter';
  if (state.running) return 'running';
  return null;
}

/**
 * Hàm làm gì: lý do khoá Xuất / In (UI-15-01-4, 5): chưa chạy, lần chạy gần nhất lỗi, đang xử lý. Bảng rỗng KHÔNG khoá (rỗng không phải lỗi — tệp vẫn có hàng Tổng).
 * Trả về: lý do hoặc null. Tác dụng phụ: không.
 */
export function outputBlock(viewed: boolean, failed: boolean, running: boolean, filterChanged = false): RevenueReportOutputBlock | null {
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


/** Hàm làm gì: tách mục «Chưa xếp nhóm» (mã giả) khỏi danh sách nhóm nguồn khách ⇒ `PartnerGroupIds` + `IncludeUngrouped` của BE (R-15-13-13). */
export function splitPartnerGroups(ids: readonly number[]): { partnerGroupIds: number[]; includeUngrouped: boolean } {
  return { partnerGroupIds: ids.filter((id) => id !== REVENUE_REPORT_UNGROUPED_ID), includeUngrouped: ids.includes(REVENUE_REPORT_UNGROUPED_ID) };
}

/**
 * Hàm làm gì: thân lệnh Xuất / In (`RevenueReportOutputCommand`) từ bộ lọc ĐÃ ÁP ở lần Xem gần nhất — LUÔN đủ 12 trường (lessons #13), trường báo cáo không dùng về giá trị trung tính.
 * Tham số: `kind` — báo cáo; `f` — bộ lọc đã chụp. Trả về: thân lệnh mới. Tác dụng phụ: không.
 */
export function buildOutputCommand(kind: RevenueReportKind, f: RevenueReportFilter): RevenueReportOutputCommand {
  const groups = splitPartnerGroups(f.partnerGroupIds);
  const night = kind === REVENUE_REPORT_KIND.NightAudit;
  return {
    report: kind,
    fromDate: night ? null : f.fromDate,
    toDate: night ? null : f.toDate,
    viewMode: f.viewMode,
    roomTypeIds: kind === REVENUE_REPORT_KIND.Occupancy ? [...f.roomTypeIds] : [],
    serviceTypeIds: kind === REVENUE_REPORT_KIND.ServiceRevenue ? [...f.serviceTypeIds] : [],
    discountFilter: kind === REVENUE_REPORT_KIND.ServiceRevenue ? f.discountFilter : 0,
    groupByDate: kind === REVENUE_REPORT_KIND.ServiceRevenue ? f.groupByDate : false,
    partnerGroupIds: kind === REVENUE_REPORT_KIND.RevenueBySource ? groups.partnerGroupIds : [],
    includeUngrouped: kind === REVENUE_REPORT_KIND.RevenueBySource ? groups.includeUngrouped : false,
    partnerIds: kind === REVENUE_REPORT_KIND.RevenueBySource ? [...f.partnerIds] : [],
    date: night ? f.date : null,
  };
}

/** Ghi một danh sách số vào tham số GET (nối dấu phẩy — binder của lõi); rỗng ⇒ không gửi (= mọi giá trị). */
function putIds(q: Record<string, unknown>, key: string, ids: readonly number[]): void {
  if (ids.length > 0) q[key] = ids.join(',');
}

/**
 * Hàm làm gì: tham số GET của endpoint đọc chính một báo cáo (tên khớp thuộc tính `RevenueReport*Query` của BE): khoảng ngày + Cách xem + ô lọc riêng + phân trang.
 * Night Audit: chỉ `date` (GetNightAudit không phân trang). Tham số: `kind`, `f` — bộ lọc đã áp; `pageIndex`, `pageSize`. Trả về: bản đồ tham số. Tác dụng phụ: không.
 */
export function buildQuery(kind: RevenueReportKind, f: RevenueReportFilter, pageIndex: number, pageSize: number): Record<string, unknown> {
  if (kind === REVENUE_REPORT_KIND.NightAudit) return { date: f.date };
  const q: Record<string, unknown> = { fromDate: f.fromDate, toDate: f.toDate, viewMode: f.viewMode, pageIndex, pageSize };
  if (kind === REVENUE_REPORT_KIND.Occupancy) putIds(q, 'roomTypeIds', f.roomTypeIds);
  if (kind === REVENUE_REPORT_KIND.ServiceRevenue) {
    putIds(q, 'serviceTypeIds', f.serviceTypeIds);
    q['discountFilter'] = f.discountFilter;
    q['groupByDate'] = f.groupByDate;
  }
  if (kind === REVENUE_REPORT_KIND.RevenueBySource) {
    const groups = splitPartnerGroups(f.partnerGroupIds);
    putIds(q, 'partnerGroupIds', groups.partnerGroupIds);
    q['includeUngrouped'] = groups.includeUngrouped;
    putIds(q, 'partnerIds', f.partnerIds);
  }
  return q;
}

/** Hàm làm gì: tham số GET của bảng giao dịch M7 (GetNightAuditTransactions — cùng ReadMark của lần Xem, R-15-08-26). */
export function nightAuditTransactionQuery(date: string | null, readMark: number | null | undefined, pageIndex: number, pageSize: number): Record<string, unknown> {
  const q: Record<string, unknown> = { date, pageIndex, pageSize };
  if (readMark != null) q['readMark'] = readMark;
  return q;
}

/** Hàm làm gì: số Phòng bán của dòng có mở được M2 không (chỉ cách Theo ngày, dòng có ngày, Phòng bán > 0 — UI-15-01-11). */
export function canOpenOccupancyDetail(viewMode: number, row: RevenueReportOccupancyRowDTO | null | undefined): boolean {
  return viewMode === 0 && !!row && !!toDateOnly(row.date) && row.sold > 0;
}

/** Hàm làm gì: tham số GET của M2 (GetOccupancyDetail) cho một dòng ngày — cùng Loại phòng của lần Xem; null khi dòng không mở được. */
export function occupancyDetailQuery(applied: RevenueReportFilter, row: RevenueReportOccupancyRowDTO, pageIndex: number, pageSize: number): Record<string, unknown> | null {
  if (!canOpenOccupancyDetail(applied.viewMode, row)) return null;
  const q: Record<string, unknown> = { date: toDateOnly(row.date), pageIndex, pageSize };
  putIds(q, 'roomTypeIds', applied.roomTypeIds);
  return q;
}

/** Hàm làm gì: số Tổng cộng của dòng có mở được M6 không — khoá khi Giảm giá toàn đơn khác «Tất cả», khi dòng KHÔNG có giao dịch và Tổng cộng 0 (R-15-04-29), hoặc dòng không mang mã loại / mã dịch vụ. */
export function canOpenServiceDetail(applied: RevenueReportFilter | null, row: RevenueReportServiceRowDTO | null | undefined): boolean {
  if (!applied || !row || applied.discountFilter !== 0) return false;
  if ((row.transactionCount ?? 0) === 0 && (row.total ?? 0) === 0) return false;
  return row.level > 0 ? row.serviceId != null : row.serviceTypeId != null;
}

/**
 * Hàm làm gì: tham số GET của M6 (GetServiceRevenueDetail) cho một dòng: dòng dịch vụ (level 1) ⇒ `serviceId`, dòng loại ⇒ `serviceTypeId`; chia theo ngày ⇒ thêm `date` của dòng.
 * Trả về: tham số hoặc null (không mở được). Tác dụng phụ: không.
 */
export function serviceDetailQuery(applied: RevenueReportFilter, row: RevenueReportServiceRowDTO, pageIndex: number, pageSize: number, readMark?: number | null): Record<string, unknown> | null {
  if (!canOpenServiceDetail(applied, row)) return null;
  const q: Record<string, unknown> = { fromDate: applied.fromDate, toDate: applied.toDate, pageIndex, pageSize };
  if (readMark != null && readMark > 0) q['readMark'] = readMark;   // cùng mốc đọc của lần Xem M5 ⇒ tổng chi tiết = số của dòng (R-15-04-30)
  if (row.level > 0) q['serviceId'] = row.serviceId;
  else q['serviceTypeId'] = row.serviceTypeId;
  const day = toDateOnly(row.date);
  if (applied.groupByDate && day) q['date'] = day;
  return q;
}

/**
 * Hàm làm gì: tên người ghi của một nhóm lệch ở dải cảnh báo (R-15-04-21, 32): tên lõi; `createdUser` 0 ⇒ `systemLabel` («Hệ thống»); chưa có tên ⇒ mã.
 * Tham số: `m` — nhóm lệch; `systemLabel` — chữ «Hệ thống» đã dịch. Trả về: chữ. Tác dụng phụ: không.
 */
export function mismatchUser(m: { createdUser: number; createdUserObject?: { displayName?: string; fullName?: string; userName?: string } | null }, systemLabel: string): string {
  const o = m.createdUserObject;
  const name = o?.displayName || o?.fullName || o?.userName;
  if (name) return name;
  return m.createdUser === 0 ? systemLabel : String(m.createdUser);
}

/**
 * Hàm làm gì: chữ của MỘT chỉ số / số tiền ngoài bảng (ô số Night Audit, phụ đề): null / không hữu hạn ⇒ «—» (mẫu số 0 — R-15-01-23, KHÔNG «0%»); còn lại qua `format` (định dạng của lõi).
 * Tham số: `value`; `format` — hàm định dạng số hữu hạn. Trả về: chữ. Tác dụng phụ: không.
 */
export function metricText(value: number | null | undefined, format: (n: number) => string): string {
  return typeof value === 'number' && Number.isFinite(value) ? format(value) : '—';
}

/** Hàm làm gì: câu của máy chủ có phải câu VƯỢT TRẦN Xuất / In (`RevenueReportRules.MsgLimit`: «Kết quả vượt N dòng, hãy thu hẹp bộ lọc») ⇒ dải g-note thay cho toast. */
export function isLimitMessage(message: unknown): boolean {
  return typeof message === 'string' && /^Kết quả vượt [\d.,\s]+ dòng/.test(message.trim());
}

/** Hàm làm gì: khoá i18n của `title` nhãn Tạm tính của một dòng — ngày đã mở lại chưa đóng lại hoặc ngày D (UI-15-01-10); dòng không Tạm tính ⇒ null. */
export function provisionalTitleKey(row: { provisional?: boolean; reopened?: boolean } | null | undefined): string | null {
  if (!row?.provisional) return null;
  return row.reopened ? 'revenue-report.note.reopened' : 'revenue-report.note.systemDay';
}

/**
 * Hàm làm gì: dòng chú thích dưới bảng của một lần Xem (UI-15-01-10, 12; R-15-01-13): khoảng có D ⇒ «số liệu của ngày D là Tạm tính»; có ngày đã mở lại ⇒ câu Tạm tính;
 * Công suất theo loại phòng ⇒ câu đổi loại phòng. Tham số: `kind`, `viewMode`, `page`. Trả về: danh sách chú thích (có thể rỗng). Tác dụng phụ: không.
 */
export function pageNotes(kind: RevenueReportPageKind, viewMode: number, page: Pick<RevenueReportPageDTO<unknown>, 'hasSystemDay' | 'hasReopenedDay' | 'header'> | null): RevenueReportNote[] {
  if (!page) return [];
  const notes: RevenueReportNote[] = [];
  if (page.hasSystemDay) notes.push({ key: 'revenue-report.note.includesSystemDay', params: { day: formatDmy(page.header?.systemDate) } });
  if (page.hasReopenedDay) notes.push({ key: 'revenue-report.note.reopened' });
  if (kind === REVENUE_REPORT_KIND.Occupancy && viewMode === 1) notes.push({ key: 'revenue-report.note.roomTypeMoved' });
  return notes;
}

/**
 * Hàm làm gì: đổi trang báo cáo (`RevenueReportPageDTO`) sang phong bì danh sách của lõi (`data` / `totalRecord` / `page`) để `BaseMainModuleComponent.searchPage` ghi lưới + paginator.
 * Lần chạy lỗi ⇒ danh sách rỗng (KHÔNG hiện số một phần — R-15-01-35). Tác dụng phụ: không.
 */
export function toListEnvelope<T>(page: RevenueReportPageDTO<T> | null, pageIndex: number): { status: boolean; data: T[]; totalRecord: number; page: number } {
  return { status: true, data: page?.rows ?? [], totalRecord: page?.totalRows ?? 0, page: page?.pageIndex || pageIndex };
}

/**
 * Hàm làm gì: đổi kết quả đối chiếu (F-15-11) thành một trang của bảng bill để lớp nền phân trang như các báo cáo khác; kết quả gốc đi kèm ở `source` (bảng nhóm thuế suất).
 * Tác dụng phụ: không.
 */
export function toReconciliationPage(dto: RevenueReportReconciliationDTO): RevenueReportReconciliationPage {
  return {
    header: dto.header, rows: dto.bills, total: null, totalRows: dto.billCount, pageIndex: dto.pageIndex, pageSize: dto.pageSize,
    hasSystemDay: false, hasReopenedDay: false, roomDayNotConfigured: false, mismatchCount: 0, mismatches: [], source: dto,
  };
}

/** Hàm làm gì: các nhóm thuế suất có Tổng cộng khác Trước thuế + Thuế (dải cảnh báo, tối đa 20 — R-15-11-16). Tác dụng phụ: không. */
export function mismatchedGroups(dto: RevenueReportReconciliationDTO | null): RevenueReportReconciliationRowDTO[] {
  return (dto?.rows ?? []).filter((r) => r.mismatch !== 0).slice(0, 20);
}

/** Hàm làm gì: kỳ không có giao dịch doanh thu lẫn tiền hoá đơn nào ⇒ hiện câu «Không có dữ liệu» cạnh bảng số 0. Tác dụng phụ: không. */
export function isEmptyReconciliation(dto: RevenueReportReconciliationDTO | null): boolean {
  return !!dto && dto.rows.every((r) => !r.ledgerBeforeTax && !r.ledgerTax && !r.ledgerTotal && !r.invoiceTotal);
}

/** Hàm làm gì: số thứ tự bắt đầu của trang (trang 2 × 50 ⇒ 50) cho cột STT của bảng. */
export function sttOffset(pageIndex: number | undefined, pageSize: number | undefined): number {
  const i = Math.max(1, Math.trunc(Number(pageIndex) || 1));
  const s = Math.max(0, Math.trunc(Number(pageSize) || 0));
  return (i - 1) * s;
}

/** Hàm làm gì: FAIL-CLOSED quyền (RD-75) — vai trò khai controller mà thiếu hành động ⇒ gán khoá không ai có. Trả về: chính `roleKey`. */
export function failClosedRoleKeys<T extends Record<string, string | number>>(roleKey: T, declared: boolean, actions: readonly string[]): T {
  const keys = roleKey as Record<string, string | number>;
  if (declared) for (const a of actions) keys[a] ??= `__no-role-${a}__`;
  return roleKey;
}

/** Hàm làm gì: nhãn một mục ô lọc «Mã · Tên» kèm hậu tố Ngừng sử dụng (UI-15-01-2). */
export function optionLabel(o: Pick<RevenueReportOptionDTO, 'code' | 'name' | 'status'>, stoppedSuffix: string): string {
  const base = o.code && o.code !== o.name ? `${o.code} · ${o.name}` : o.name;
  return o.status === false && stoppedSuffix ? `${base} (${stoppedSuffix})` : base;
}

/** Hàm làm gì: danh sách ô chọn `{ id, name }` từ mục ô lọc (giữ thứ tự máy chủ). */
export function toChoices(options: readonly RevenueReportOptionDTO[] | null | undefined, stoppedSuffix: string): { id: number; name: string }[] {
  return (options ?? []).map((o) => ({ id: o.id, name: optionLabel(o, stoppedSuffix) }));
}

/** Hàm làm gì: ô Nhóm nguồn khách = các nhóm + mục «Chưa xếp nhóm» CUỐI (R-15-13-13, 17). */
export function partnerGroupChoices(groups: readonly RevenueReportOptionDTO[] | null | undefined, stoppedSuffix: string, ungroupedLabel: string): { id: number; name: string }[] {
  return [...toChoices(groups, stoppedSuffix), { id: REVENUE_REPORT_UNGROUPED_ID, name: ungroupedLabel }];
}

/** Hàm làm gì: ô Ngày kinh doanh của M7 = các ngày đã đóng, mới nhất trước (máy chủ đã sắp), nhãn «dd/MM/yyyy» kèm «đã mở lại» (R-15-08-6). */
export function closedDayChoices(days: readonly RevenueReportClosedDayDTO[] | null | undefined, reopenedLabel: string): { id: string; name: string }[] {
  const out: { id: string; name: string }[] = [];
  for (const d of days ?? []) {
    const id = toDateOnly(d.date);
    if (id) out.push({ id, name: d.reopened && reopenedLabel ? `${formatDmy(id)} (${reopenedLabel})` : formatDmy(id) });
  }
  return out;
}

/** Cột «Doanh thu không lưu trú» chỉ hiện khi kết quả có tiền của loại phòng Không lưu trú (A-238); bằng 0 ở mọi dòng và dòng Tổng ⇒ ẩn. */
export function hasNonLodgingRevenue(page: { rows?: readonly unknown[] | null; total?: unknown } | null | undefined): boolean {
  return [...(page?.rows ?? []), page?.total].some((row) => !!(row as { nonLodgingRevenue?: number | null } | null | undefined)?.nonLodgingRevenue);
}
