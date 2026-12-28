// parts/ops-dash-detail.util.ts — HÀM THUẦN của hộp chi tiết trên Dashboard (R-15-10-47): mỗi ô số chỉ có trên Dashboard ứng với MỘT báo cáo gốc — kỳ đọc, cột của bảng, dòng, hàng tổng và số lớn đầu hộp.
// Không tính số mới: mọi số là số máy chủ trả ở báo cáo gốc; cột lấy từ khai báo cột của chính báo cáo đó (cùng nhãn, cùng cách định dạng). Không Angular.
import { SimpleTableColumn } from '@ui/simple-table';
import { GuestReportPaymentPageDTO } from '../../guest-report/guest-report.model';
import { methodColumns } from '../../guest-report/parts/guest-report-columns';
import { REVENUE_REPORT_KIND, RevenueReportKind, RevenueReportPageDTO } from '../../revenue-report/revenue-report.model';
import { adrColumns, occupancyColumns, revparColumns, serviceRevenueColumns } from '../../revenue-report/parts/revenue-report-columns';
import { buildQuery as buildRevenueQuery, emptyFilter as emptyRevenueFilter } from '../../revenue-report/revenue-report.util';
import { OPERATIONS_REPORT_KIND, OPERATIONS_REPORT_PAGE_SIZE, STOCK_LEVEL, OperationsReportArrivalPageDTO, OperationsReportPageDTO } from '../operations-report.model';
import { buildQuery, defaultStatuses, emptyFilter, toDateOnly } from '../operations-report.util';
import type { DashDetailId, DashLink } from './ops-dash-compact.model';
import type { DashFmt } from './ops-dash-fmt';
import { cityLedgerQuery, controlQuery, openLedgerQuery, paymentsQuery } from './ops-dash-money.util';
import { arrivalColumns, cityLedgerColumns, guestLedgerColumns, internalControlColumns, stockColumns } from './operations-report-columns';
import { DashLinks, addDays } from './operations-dashboard.util';

type Row = Record<string, unknown>;

/** Phần của trang báo cáo mà hộp dùng (mọi báo cáo gốc đều có). */
export interface DashDetailPage { rows?: Row[]; total?: Row | null; totalRows?: number; pageIndex?: number; }

/** Số lớn đầu hộp: chữ đã định dạng + khoá i18n của đơn vị và của dòng cách tính. */
export interface DashDetailFigure { value: string; unitKey: string; noteKey: string; params: Record<string, string>; }

/** Kỳ của hộp: ngày của số trên ô, ngày hệ thống, ngày đầu của kỳ lũy kế (R-15-10-48; vắng = ngày 1 của tháng), và cờ của Dashboard cho ngày đó: chưa ghi tiền phòng (R-15-10-11) · khách sạn chưa cấu hình dịch vụ tiền phòng. */
export interface DashDetailPeriod { day: string; systemDate: string; monthFrom?: string | null; uncharged: boolean; notConfigured: boolean; }

/** Trạng thái Dashboard lúc bấm ô: ngày của số ô chỉ số đang vẽ, Ngày xem đang áp (các ô còn lại), ngày hệ thống, ngày đầu của kỳ lũy kế, hai cờ tiền phòng, vai trò có được xem tiền không. */
export interface DashDetailState { drawnDay: string | null; liveDay: string | null; systemDate: string | null; monthFrom?: string | null; uncharged: boolean; notConfigured: boolean; showMoney: boolean; }

/** Dữ liệu mở hộp: ô, kỳ, tham số đọc báo cáo gốc, liên kết báo cáo đầy đủ, có hiện cột tiền không. */
export interface DashDetailRequest { id: DashDetailId; period: DashDetailPeriod; query: Row; link: DashLink; showMoney: boolean; }

const D = 'operations-report.dashboard';
const MONEY = `${D}.unit.money`;
const ROOMS = `${D}.unit.rooms`;

/** Tiêu đề, biểu tượng, cỡ hộp của từng ô; `current` = số tại thời điểm xem, không theo Ngày xem. */
export const DASH_DETAILS: Readonly<Record<DashDetailId, { titleKey: string; icon: string; size: 'dialog-lg' | 'dialog-xl'; current?: boolean }>> = {
  occupancy: { titleKey: `${D}.kpi.occupancy`, icon: 'hotel', size: 'dialog-lg' },
  adr: { titleKey: `${D}.kpi.adr`, icon: 'payments', size: 'dialog-lg' },
  revpar: { titleKey: `${D}.kpi.revpar`, icon: 'bed', size: 'dialog-lg' },
  revenue: { titleKey: `${D}.kpi.revenue`, icon: 'account_balance_wallet', size: 'dialog-lg' },
  payments: { titleKey: `${D}.compact.payments`, icon: 'payments', size: 'dialog-xl' },
  guestLedger: { titleKey: `${D}.compact.guestLedger`, icon: 'receipt_long', size: 'dialog-xl', current: true },
  cityLedger: { titleKey: `${D}.compact.cityLedger`, icon: 'account_balance_wallet', size: 'dialog-xl' },
  control: { titleKey: `${D}.compact.control`, icon: 'policy', size: 'dialog-xl' },
  arrivals: { titleKey: `${D}.movement.arrivals`, icon: 'login', size: 'dialog-xl' },
  departures: { titleKey: `${D}.movement.departures`, icon: 'logout', size: 'dialog-xl' },
  stock: { titleKey: `${D}.detail.stock`, icon: 'inventory_2', size: 'dialog-xl', current: true },
};

/** Hàm làm gì: lấy các cột `keys` theo đúng thứ tự `keys`. Cột không có trong báo cáo gốc ⇒ lỗi (báo cáo đổi tên cột thì test đỏ, không im lặng mất cột). Tác dụng phụ: không. */
export function pickColumns<R>(columns: readonly SimpleTableColumn<R>[], keys: readonly string[]): SimpleTableColumn<R>[] {
  return keys.map((key) => {
    const column = columns.find((c) => c.key === key);
    if (!column) throw new Error(`Không có cột ${key}`);
    return column;
  });
}

/** Chữ của các cột mà hộp KHÔNG dùng (nhãn Tạm tính, Có / Không). */
const NO_TEXT = { provisional: '', yes: '', no: '', noShift: '', shift: '', matched: '', mismatched: '' };

/** Hàm làm gì: cột của bảng trong hộp. Tham số: `id` — ô đã bấm; `showMoney` — vai trò được xem tiền trên Dashboard (R-15-10-29; không thì «Khách đi» bỏ cột Số dư Folio). Trả về: mảng cột mới. Tác dụng phụ: không. */
export function detailColumns(id: DashDetailId, showMoney = true): SimpleTableColumn<any>[] {
  const byDay = (columns: SimpleTableColumn<any>[]): SimpleTableColumn<any>[] => columns.map((c) => (c.key === 'label' ? { ...c, label: 'revenue-report.col.day' } : c));
  switch (id) {
    case 'occupancy': return [...pickColumns<any>(occupancyColumns(1, NO_TEXT), ['label']), ...pickColumns<any>(occupancyColumns(0, NO_TEXT), ['available', 'sold', 'unsold', 'occupancyPercent'])];
    case 'adr': return byDay(pickColumns<any>(adrColumns(false, NO_TEXT), ['label', 'roomRevenue', 'soldNights', 'adr']));
    case 'revpar': return byDay(pickColumns<any>(revparColumns(false, NO_TEXT), ['label', 'roomRevenue', 'availableNights', 'revpar']));
    case 'revenue': return pickColumns<any>(serviceRevenueColumns(0, false), ['label', 'netAmount', 'serviceCharge', 'tax', 'total']);
    case 'payments': return pickColumns<any>(methodColumns(NO_TEXT), ['serviceName', 'payment', 'deposit', 'refund', 'netReceived']);
    case 'guestLedger': return pickColumns<any>(guestLedgerColumns(), ['stt', 'bookingReference', 'folioName', 'page', 'guests', 'checkOutTime', 'debit']);
    case 'cityLedger': return pickColumns<any>(cityLedgerColumns(), ['stt', 'partnerName', 'debt', 'age0To30', 'age31To60', 'age61To90', 'ageOver90', 'unallocated']);
    case 'control': return pickColumns<any>(internalControlColumns(0), ['label', 'compensationCount', 'compensationTotal', 'adjustmentCount', 'adjustmentTotal', 'deduction']);
    case 'arrivals': return pickColumns<any>(arrivalColumns(0, false, false), ['stt', 'roomCode', 'roomTypeName', 'guests', 'ordererFullName', 'bookingReference', 'checkInTime', 'statusLabel']);
    case 'departures': return pickColumns<any>(arrivalColumns(1, false, false), ['stt', 'roomCode', 'roomTypeName', 'guests', 'bookingReference', 'checkOutTime', 'statusLabel', ...(showMoney ? ['folioBalance'] : [])]);
    case 'stock': return pickColumns<any>(stockColumns(false), ['stt', 'productName', 'unitName', 'closing', 'minimumInventory', 'maximumInventory', 'levelLabel']);
  }
}

/** Hàm làm gì: tham số GET của một báo cáo doanh thu trong khoảng ngày. Tác dụng phụ: không. */
function revenueQuery(kind: RevenueReportKind, fromDate: string, toDate: string, viewMode = 0): Row {
  return buildRevenueQuery(kind, { ...emptyRevenueFilter(), fromDate, toDate, viewMode }, 1, OPERATIONS_REPORT_PAGE_SIZE);
}

/**
 * Hàm làm gì: ngày đầu của bảng ADR / RevPAR = ngày đầu của kỳ lũy kế trên ô (R-15-10-48): ngày 1 của tháng, hoặc ngày khách sạn bắt đầu hoạt động khi muộn hơn; Ngày xem trước ngày đó ⇒ chính Ngày xem (không đảo Từ / Đến).
 * Tham số: `p` — kỳ. Trả về: `yyyy-MM-dd`. Tác dụng phụ: không.
 */
function tableFrom(p: DashDetailPeriod): string {
  const first = `${p.day.slice(0, 8)}01`;
  const from = p.monthFrom && p.monthFrom > first ? p.monthFrom : first;
  return from > p.day ? p.day : from;
}

/**
 * Hàm làm gì: tham số GET của báo cáo gốc cho đúng kỳ của ô (hộp tự thay trang / cỡ trang). ADR, RevPAR: từ ngày đầu của kỳ lũy kế tới Ngày xem; Ngày xem chưa ghi tiền phòng thì tới ngày liền trước,
 * để hàng tổng bằng số lũy kế trên ô (R-15-10-11) — riêng ngày đầu của kỳ không có ngày liền trước trong kỳ nên vẫn đọc ngày đó.
 * Tham số: `id` — ô; `p` — kỳ. Trả về: bản đồ tham số. Tác dụng phụ: không.
 */
export function detailQuery(id: DashDetailId, p: DashDetailPeriod): Row {
  const month = tableFrom(p);
  const until = p.uncharged && p.day > month ? addDays(p.day, -1) : p.day;
  const arrival = (tab: number): Row => buildQuery(OPERATIONS_REPORT_KIND.ArrivalDeparture, { ...emptyFilter(), date: p.day, tab, statuses: defaultStatuses(tab) }, 1, OPERATIONS_REPORT_PAGE_SIZE);
  switch (id) {
    case 'occupancy': return revenueQuery(REVENUE_REPORT_KIND.Occupancy, p.day, p.day, 1);
    case 'adr': return revenueQuery(REVENUE_REPORT_KIND.Adr, month, until);
    case 'revpar': return revenueQuery(REVENUE_REPORT_KIND.Revpar, month, until);
    case 'revenue': return revenueQuery(REVENUE_REPORT_KIND.ServiceRevenue, p.day, p.day);
    case 'payments': return paymentsQuery(p.day);
    case 'guestLedger': return { ...openLedgerQuery('guest'), balanceKind: 1 };   // chỉ bill có dư nợ: tổng dư nợ không đổi, bill dư có không lẫn vào danh sách «còn nợ»
    case 'cityLedger': return cityLedgerQuery(p.day);
    case 'control': return controlQuery(p.day);
    case 'arrivals': return arrival(0);
    case 'departures': return arrival(1);
    case 'stock': return buildQuery(OPERATIONS_REPORT_KIND.Stock, { ...emptyFilter(), fromDate: p.systemDate, toDate: p.systemDate, onlyWarning: true }, 1, OPERATIONS_REPORT_PAGE_SIZE);
  }
}

/**
 * Hàm làm gì: dựng dữ liệu mở hộp cho ô vừa bấm. Kỳ = ngày của số ĐANG VẼ trên ô: ô chỉ số theo số đã vẽ, các ô còn lại theo Ngày xem đang áp. «Mở báo cáo đầy đủ» của ADR / RevPAR mang đúng khoảng ngày của bảng.
 * Tham số: `id` — ô; `links` — liên kết theo quyền; `s` — trạng thái Dashboard. Trả về: dữ liệu mở hộp, hoặc null (không mở được báo cáo gốc / chưa có ngày). Tác dụng phụ: không.
 */
export function buildDetail(id: DashDetailId, links: DashLinks, s: DashDetailState): DashDetailRequest | null {
  const kpi = id === 'occupancy' || id === 'adr' || id === 'revpar' || id === 'revenue';
  const link = kpi ? links.kpi[id] : id === 'arrivals' ? links.arrival : id === 'departures' ? links.departure : id === 'stock' ? links.attention.stock : links.money[id];
  const day = kpi ? s.drawnDay : s.liveDay;
  if (!link || !day) return null;
  const period: DashDetailPeriod = { day, systemDate: s.systemDate ?? day, monthFrom: s.monthFrom, uncharged: s.uncharged, notConfigured: s.notConfigured };
  const query = detailQuery(id, period);
  const range = id === 'adr' || id === 'revpar' ? { from: String(query['fromDate']).slice(0, 10), date: String(query['toDate']).slice(0, 10) } : null;
  return { id, period, query, link: range ? { ...link, query: range } : link, showMoney: s.showMoney };
}

/** Hàm làm gì: ngày đang bán phòng mà CHƯA ghi tiền phòng ⇒ ADR / RevPAR là «—», không phải 0 (R-15-10-11). Tác dụng phụ: không. */
function blankUncharged(row: Row): Row {
  return row['provisional'] === true && !row['roomRevenue'] && Number(row['soldNights'] ?? 0) > 0 ? { ...row, adr: null, revpar: null } : row;
}

/** Hàm làm gì: dòng của bảng. ADR, RevPAR: ngày mới nhất lên đầu (≤ 31 dòng nên luôn đủ trong một trang). Thực thu: bảng theo hình thức. Tác dụng phụ: không. */
export function detailRows(id: DashDetailId, page: DashDetailPage): Row[] {
  if (id === 'payments') return ((page as unknown as GuestReportPaymentPageDTO).methods ?? []) as unknown as Row[];
  const rows = page.rows ?? [];
  return id === 'adr' || id === 'revpar' ? rows.map(blankUncharged).reverse() : rows;
}

/** Hàm làm gì: hàng Tổng của bảng; null = bảng không có hàng Tổng hoặc không có dòng nào. Tác dụng phụ: không. */
export function detailTotal(id: DashDetailId, page: DashDetailPage): Row | null {
  if (!detailRows(id, page).length) return null;
  if (id === 'payments') return ((page as unknown as GuestReportPaymentPageDTO).methodTotal ?? null) as unknown as Row | null;
  return page.total ? blankUncharged(page.total) : null;
}

/** Hàm làm gì: tổng số dòng để phân trang (Thực thu đếm theo hình thức, không theo giao dịch). Tác dụng phụ: không. */
export function detailCount(id: DashDetailId, page: DashDetailPage): number {
  return id === 'payments' ? detailRows(id, page).length : page.totalRows ?? 0;
}

/**
 * Hàm làm gì: số lớn đầu hộp + dòng cách tính, lấy từ chính phản hồi của bảng (số lớn và bảng không bao giờ lệch nhau). Tiền chưa có giao dịch ⇒ 0; ADR / RevPAR của ngày chưa ghi tiền phòng ⇒ «—».
 * Tham số: `id` — ô; `page` — phản hồi; `p` — kỳ; `f` — bộ định dạng. Trả về: số lớn. Tác dụng phụ: không.
 */
export function detailFigure(id: DashDetailId, page: DashDetailPage, p: DashDetailPeriod, f: DashFmt): DashDetailFigure {
  const note = (key: string): string => `${D}.detail.${key}`;
  const total: Row = page.total ?? {};
  const num = (row: Row, key: string, decimals = 0): string => f.num(row[key] as number | null | undefined, decimals);
  const sum = (key: string): string => f.num(Number(total[key] ?? 0));
  switch (id) {
    case 'occupancy': {
      const value = num(total, 'occupancyPercent', 1);
      return { value, unitKey: value === '—' ? '' : note('percent'), noteKey: note('occupancy'), params: { sold: num(total, 'sold'), available: num(total, 'available') } };
    }
    case 'adr':
    case 'revpar': {
      const rooms = id === 'adr' ? 'soldNights' : 'availableNights';
      const row = blankUncharged((page as unknown as RevenueReportPageDTO<Row>).rows?.find((r) => toDateOnly(r['period']) === p.day) ?? {});
      // Không có số thì nói lý do: chưa ghi tiền phòng · khách sạn chưa cấu hình tiền phòng · mẫu số bằng 0 (không bán phòng nào / không có phòng khả dụng).
      const reason = p.notConfigured ? 'noRoomRevenue' : p.uncharged ? 'uncharged' : row['roomRevenue'] == null ? 'noRoomRevenue' : row[id] == null ? `${id}None` : '';
      if (reason) return { value: '—', unitKey: '', noteKey: note(reason), params: { day: f.dmy(p.day) } };
      return { value: num(row, id), unitKey: MONEY, noteKey: note(id), params: { revenue: num(row, 'roomRevenue'), rooms: num(row, rooms), from: f.dm(tableFrom(p)) } };
    }
    case 'revenue': return { value: sum('total'), unitKey: MONEY, noteKey: note('revenue'), params: {} };
    case 'payments': return { value: f.num((page as unknown as GuestReportPaymentPageDTO).methodTotal?.netReceived ?? 0), unitKey: MONEY, noteKey: `${D}.compact.paymentsHint`, params: {} };
    case 'guestLedger': return { value: sum('debit'), unitKey: MONEY, noteKey: note('guestLedger'), params: { n: f.num((page as OperationsReportPageDTO<unknown>).totalRows ?? 0) } };
    case 'cityLedger': return { value: sum('debt'), unitKey: MONEY, noteKey: `${D}.compact.cityLedgerHint`, params: {} };
    case 'control': return { value: sum('deduction'), unitKey: MONEY, noteKey: `${D}.compact.controlHint`, params: {} };
    case 'arrivals':
    case 'departures': {
      const s = (page as unknown as OperationsReportArrivalPageDTO).summary;
      return { value: `${f.num(s?.done ?? 0)} / ${f.num(s?.expected ?? 0)}`, unitKey: ROOMS, noteKey: note(id), params: { pending: f.num(s?.pending ?? 0), noShow: f.num(s?.noShow ?? 0) } };
    }
    case 'stock': {
      // Dòng «Cần chú ý» chỉ đếm tồn âm / dưới tối thiểu, bảng còn có vượt tối đa ⇒ nói rõ từng nhóm để hai số không trông như lệch nhau (đếm được khi mọi dòng nằm trong một trang).
      const all = page.totalRows ?? 0;
      const count = (level: number): string => f.num((page.rows ?? []).filter((r) => r['level'] === level).length);
      const split = (page.rows ?? []).length >= all;
      return { value: f.num(all), unitKey: `${D}.detail.products`, noteKey: note(split ? 'stockLevels' : 'stockNote'), params: split ? { negative: count(STOCK_LEVEL.Negative), below: count(STOCK_LEVEL.BelowMinimum), above: count(STOCK_LEVEL.AboveMaximum) } : {} };
    }
  }
}
