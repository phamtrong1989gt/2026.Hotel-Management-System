// parts/operations-dashboard.util.ts — LUẬT TRÌNH BÀY của Dashboard (thuần, không Angular): dựng ô chỉ số, hàng «cần chú ý» từ GetDashboard (và từ bộ đếm GetOverview khi đã về), các dòng tình trạng phòng (GetOverview).
// Không đổi nghiệp vụ: công thức Công suất / ADR / RevPAR do máy chủ tính (F-15-10 R-15-10-7…9); ở đây chỉ chọn chữ, mức màu, thứ tự hiển thị và QUY TẮC SO NGÀY TRƯỚC (D2) / ẨN KHỐI TIỀN (D3).
import { OPERATIONS_REPORT_ENTRIES } from '../operations-report-entries';
import type { DashLink, MoneyTileId } from './ops-dash-compact.model';
import type { DashFmt } from './ops-dash-fmt';
import type {
  AttentionGoto, AttentionItem, AttentionKey, AttentionResult, AttentionSummary, DashDetailTarget, DashPermissions, KpiCell, KpiDelta, KpiId, KpiLine, OperationsReportDashboardDTO,
  OperationsReportDashboardForwardNightDTO, OperationsReportDashboardPreviousDTO, OperationsReportDashboardRevenueDTO, OverviewAttentionDTO,
} from './operations-dashboard.model';

const P = 'operations-report.dashboard';

/** Ngăn chặn chia cho 0: tỉ lệ phần trăm hoặc null khi mẫu số ≤ 0. */
export function percentOf(part: number, whole: number): number | null {
  return whole > 0 ? (part * 100) / whole : null;
}

/** Cộng / trừ ngày của chuỗi yyyy-MM-dd (UTC — không lệch múi giờ). */
export function addDays(day: string, n: number): string {
  const [y, m, d] = day.split('-').map(Number);
  return new Date(Date.UTC(y, m - 1, d + n)).toISOString().slice(0, 10);
}

/**
 * Khách sạn có số liệu để nói (đã có phòng bán / doanh thu / phòng được giữ / hồ sơ quá hạn trong dữ liệu của GetDashboard) — khách sạn mới chưa có gì ⇒ false
 * (không mũi tên so ngày trước, dải «Chưa có số liệu» thay cho «Tạm tính»).
 */
export function hasActivity(d: OperationsReportDashboardDTO | null): boolean {
  if (!d) return false;
  return d.sold > 0 || (d.revenue?.day ?? 0) !== 0 || d.overdueTotal > 0
    || (d.trend ?? []).some((t) => (t.occupancyPercent ?? 0) > 0 || (t.revenue ?? 0) !== 0)
    || (d.forward ?? []).some((n) => n.heldRooms > 0);
}

/**
 * Mũi tên so với ngày liền trước: chênh lệch tuyệt đối (điểm %) hoặc tương đối (%). Thiếu một trong hai số ⇒ không mũi tên.
 * Ngày trước bằng 0 hoặc ÂM (so tương đối vô nghĩa) ⇒ `na` («Không so được với ngày …») — KHÔNG im lặng. Số hiện tại âm vẫn so bình thường (ví dụ giảm 105,1%).
 * VÒNG 5: trả MỘT CÂU qua khoá i18n có tham số (không ghép chuỗi trong mã, không dấu «−» / «+» đứng đầu): Tăng / Giảm {value} điểm % | % so với ngày {day} · Bằng ngày {day} (làm tròn một chữ số giống trước;
 * «Bằng» khi chênh lệch làm tròn về 0,0). `day` = ngày liền trước (dd/MM) — luôn ghi ngày vì mũi tên chỉ hiện khi Ngày xem đã chốt (< ngày hệ thống) nên «hôm qua» tính từ HÔM NAY sẽ sai.
 */
function delta(now: number | null | undefined, before: number | null | undefined, mode: 'points' | 'percent', f: DashFmt, day: string): KpiDelta | null {
  if (typeof now !== 'number' || typeof before !== 'number' || !Number.isFinite(now) || !Number.isFinite(before)) return null;
  if (mode === 'percent' && before <= 0) return { dir: 'na', key: `${P}.kpi.deltaNa`, params: { day } };
  const change = mode === 'points' ? now - before : ((now - before) * 100) / before;
  const rounded = Math.round(change * 10) / 10;
  if (rounded === 0) return { dir: 'flat', key: `${P}.kpi.deltaFlat`, params: { day } };
  const dir = rounded > 0 ? 'up' : 'down';
  return { dir, key: `${P}.kpi.delta${dir === 'up' ? 'Up' : 'Down'}${mode === 'points' ? 'Points' : 'Percent'}`, params: { value: f.num(Math.abs(rounded), 1), day } };
}

/** Đầu vào dựng hàng ô chỉ số. */
export interface KpiInput {
  /** GetDashboard của Ngày xem; null khi đang nạp lần đầu hoặc lỗi. */
  dashboard: OperationsReportDashboardDTO | null;
  /** GetDashboard lỗi ⇒ ô Công suất · ADR · RevPAR hiện «—» + «Không tải được». */
  dashboardFailed: boolean;
  /** Chỉ số ngày liền trước (kèm nhãn số liệu của nó); null = chưa có ⇒ không so. */
  previous: OperationsReportDashboardPreviousDTO | null;
  /** Tổng doanh thu; null = chưa có. */
  revenue: OperationsReportDashboardRevenueDTO | null;
  revenueFailed: boolean;
  /** Đang nạp lần đầu: VẼ ĐỦ các ô, giá trị «—» (UI-15-10-10 — dải chỉ số không bao giờ là khung chờ). */
  loading: boolean;
  /** Ngày hệ thống D — để chọn chữ «Hôm qua» hay «Ngày liền trước dd/MM». */
  systemDate: string | null;
  /** Vai trò CÓ quyền Doanh thu (D3). false ⇒ chỉ còn ô Công suất + ô Phòng trống đêm mai (không ô tiền nào). */
  showMoney: boolean;
  /** Khách sạn đã có số liệu (hasActivity); false ⇒ không mũi tên / dòng so ngày trước. */
  hasData: boolean;
  /** Đơn vị tiền đã dịch (đ / VND). */
  moneyUnit: string;
}

/** Ô chỉ số theo thứ tự đọc: Công suất → ADR → RevPAR → Tổng doanh thu (có quyền Doanh thu) HOẶC Công suất → Phòng trống đêm mai (thiếu quyền). */
export function buildKpis(i: KpiInput, f: DashFmt): KpiCell[] {
  const d = i.dashboard;
  const none = (id: KpiCell['id'], labelKey: string, helpKey: string | null, icon: string, failed: boolean): KpiCell => ({
    id, labelKey, helpKey, icon, value: '—', unit: '', progress: null, delta: null, prevRef: null, failed,
    lines: failed ? [{ key: `${P}.blockFailed`, tone: 'error' }] : [],
  });
  const money = (v: number | null | undefined): string => f.num(v);
  const withUnit = (v: number | null | undefined): string => (typeof v === 'number' ? `${f.num(v)} ${i.moneyUnit}` : '—');
  // R-15-10-14: lũy kế của Ngày xem = ngày hệ thống hiện «Tạm tính».
  const provisional = !!d && d.date === d.systemDate;
  const monthLine = (value: string, untilPrevious: boolean, from: string | null = null): KpiLine => {
    const suffix = provisional ? 'Provisional' : '';
    if (!d || !from) return { key: `${P}.${untilPrevious ? 'monthUntilPreviousLine' : 'monthLine'}${suffix}`, params: { value } };
    return { key: `${P}.${untilPrevious ? 'monthRangeLine' : 'monthFromLine'}${suffix}`, params: { value, from: f.dm(from), to: f.dm(addDays(d.date, -1)) } };
  };
  // R-15-10-48: tháng khách sạn bắt đầu hoạt động thì kỳ của ba số tỷ lệ không từ ngày 1 ⇒ nhãn ghi rõ từ ngày nào. Tổng doanh thu là tổng tiền của cả tháng nên giữ «Lũy kế tháng».
  const opened = d?.monthFrom && d.monthFrom > `${d.date.slice(0, 8)}01` ? d.monthFrom : null;

  // D2: mũi tên «so ngày trước» CHỈ khi Ngày xem VÀ ngày liền trước đều «Đã chốt». Ngày xem chưa chốt (Tạm tính / Chưa có số chốt / mở lại) ⇒ không mũi tên, thay bằng dòng
  // «Hôm qua (đã chốt): <số>» nếu ngày liền trước đã chốt; ngày liền trước chưa chốt ⇒ chỉ bỏ mũi tên.
  const prev = i.previous;
  const viewClosed = d?.dataState === 0;
  const prevClosed = prev?.dataState === 0;
  const arrows = i.hasData && viewClosed && prevClosed;
  const refs = i.hasData && !viewClosed && prevClosed && !!prev;
  const yesterday = !!prev && !!i.systemDate && prev.date === addDays(i.systemDate, -1);
  /** Ngày liền trước dạng dd/MM — tham số của câu so sánh («so với ngày 13/12»). */
  const prevDay = prev ? f.dm(prev.date) : '';
  const prevRef = (text: string): KpiLine | null => (refs && prev && text !== '—'
    ? { key: `${P}.kpi.${yesterday ? 'prevRefYesterday' : 'prevRefDay'}`, params: { value: text, day: f.dm(prev.date) } }
    : null);

  // Công suất
  let occupancy = none('occupancy', `${P}.kpi.occupancy`, `${P}.kpi.help.occupancy`, 'hotel', i.dashboardFailed);
  if (d) {
    const pct = d.occupancyPercent ?? null;
    const over = d.sold > d.available && d.available > 0;
    const excluded = d.excludedRooms ?? null;
    occupancy = {
      ...occupancy,
      value: f.num(pct, 1),
      unit: pct == null ? '' : '%',
      progress: pct == null ? null : Math.max(0, Math.min(100, pct)),
      lines: [
        { key: `${P}.soldOf`, params: { sold: f.num(d.sold), available: f.num(d.available) } },
        ...(over ? [{ key: `${P}.kpi.overCapacity`, tone: 'warn' as const, small: true }] : []),
        // Mẫu số không được «tự co» mà không chú thích: ngày đang chạy ghi số phòng khoá / ngừng bán; ngày đã chốt lấy mẫu số theo số chốt (R-15-10-14).
        ...(excluded != null && excluded > 0 ? [{ key: `${P}.kpi.excluded`, params: { n: f.num(excluded) }, small: true }] : []),
        ...(excluded == null && d.dataState === 0 ? [{ key: `${P}.kpi.snapshotBase`, small: true }] : []),
        ...(d.monthOccupancyPercent != null ? [monthLine(`${f.num(d.monthOccupancyPercent, 1)}%`, false, opened)] : []),
      ],
      delta: arrows ? delta(pct, prev?.occupancyPercent, 'points', f, prevDay) : null,
      prevRef: prevRef(typeof prev?.occupancyPercent === 'number' ? `${f.num(prev.occupancyPercent, 1)}%` : '—'),
    };
  }

  if (!i.showMoney) {
    // Thiếu quyền Doanh thu: ô thứ hai là «Phòng trống đêm mai» (thẻ thứ tư của spec R-15-10-17), không có ô tiền nào.
    let tomorrow = none('tomorrow', `${P}.kpi.tomorrow`, `${P}.kpi.help.tomorrow`, 'event_available', i.dashboardFailed);
    if (d) tomorrow = { ...tomorrow, value: f.num(d.tomorrowFree), unit: 'rooms', lines: [{ key: `${P}.kpi.tomorrowNight`, params: { day: f.dmy(d.tomorrow) } }] };
    return i.loading ? [occupancy, tomorrow].map((c) => blank(c)) : [occupancy, tomorrow];
  }

  // ADR và RevPAR (cùng một luật: thiếu tiền phòng của ngày ⇒ «—» + lũy kế tới ngày liền trước — R-15-10-11; chữ «Chưa ghi tiền phòng của ngày» nay nằm ở dải trạng thái + «Cần chú ý»)
  const rate = (id: 'adr' | 'revpar', value: number | null | undefined, month: number | null | undefined, before: number | null | undefined): KpiCell => {
    const base = none(id, `${P}.kpi.${id}`, `${P}.kpi.help.${id}`, id === 'adr' ? 'payments' : 'bed', i.dashboardFailed);
    if (!d) return base;
    return {
      ...base,
      value: money(value),
      unit: typeof value === 'number' ? 'money' : '',
      lines: month != null ? [monthLine(withUnit(month), d.monthUntilPrevious, opened)] : [],
      delta: arrows ? delta(value, before, 'percent', f, prevDay) : null,
      prevRef: prevRef(withUnit(before)),
    };
  };
  const adr = rate('adr', d?.adr, d?.monthAdr, prev?.adr);
  const revpar = rate('revpar', d?.revpar, d?.monthRevpar, prev?.revpar);

  // Tổng doanh thu (Tiền DV — gồm tiền phòng + thuê giờ + dịch vụ; số âm hiện đúng dấu trừ)
  let revenue = none('revenue', `${P}.kpi.revenue`, `${P}.kpi.help.revenue`, 'account_balance_wallet', i.revenueFailed);
  if (i.revenue) {
    revenue = {
      ...revenue,
      value: money(i.revenue.day),
      unit: 'money',
      lines: [monthLine(withUnit(i.revenue.monthToDate), false)],
      delta: arrows ? delta(i.revenue.day, prev?.revenue, 'percent', f, prevDay) : null,
      prevRef: prevRef(withUnit(prev?.revenue)),
    };
  }

  const cells = [occupancy, adr, revpar, revenue];
  return i.loading ? cells.map((c) => blank(c)) : cells;
}

/** Ô đang nạp lần đầu: giữ khung, giá trị «—». */
function blank(c: KpiCell): KpiCell {
  return { ...c, value: '—', unit: '', lines: [], delta: null, prevRef: null, progress: null, failed: false };
}

/** Đầu vào dựng danh sách «Cần chú ý». */
export interface AttentionInput {
  dashboard: OperationsReportDashboardDTO | null;
  dashboardFailed: boolean;
  attention: OverviewAttentionDTO | null;
  can: DashPermissions;
  fmt: DashFmt;
  /** Ngày hệ thống D (để ghi ngày thực tế = D + số ngày chậm). */
  systemDate: string | null;
  /** Vai trò có quyền Doanh thu: false ⇒ bỏ hàng nói về tiền phòng (chưa ghi tiền phòng của ngày). */
  showMoney: boolean;
}

/** Thứ tự nhóm = thứ tự độ gấp (S6d): TRONG NGÀY → tuân thủ → kho → khiếu nại. Trong một nhóm: đỏ → cam → xám. */
const GROUP_ORDER: Record<AttentionKey, number> = {
  tomorrow: 0, unassigned: 1, overdueStay: 2, urgentClean: 3, nightAudit: 4, shift: 5, hold: 6, roomCharge: 7, declaration: 8, stock: 9, complaint: 10,
};
const LEVEL_RANK: Record<AttentionItem['level'], number> = { error: 0, warn: 1, info: 2 };

/**
 * Dựng các hàng «cần chú ý» (chỉ hàng có việc — số 0 không chiếm chỗ) + nhóm không có việc (hiện một dòng «Không có việc ở: …»).
 * MÀU THEO NGHĨA (S6d): ĐỎ = chặn / quá hạn trong ngày (đặt vượt đêm mai · quá hạn trả phòng · đóng ngày chậm ≥ 2 ngày) · CAM = cần xử lý (kể cả tuân thủ và tồn đọng mãn tính như 128 hồ sơ) · XÁM = thông tin
 * (ca đang mở thông thường · khiếu nại chưa xử lý mức thường). «Đi tới» chỉ khi vai trò mở được màn đích. Nguồn thiếu quyền (thuộc tính vắng) ⇒ bỏ hẳn hàng, cũng không vào «Không có việc ở».
 */
export function buildAttention(i: AttentionInput): AttentionResult {
  const f = i.fmt;
  const A = `${P}.attention`;
  const a = i.attention;
  const items: AttentionItem[] = [];
  const clear: AttentionKey[] = [];
  const add = (item: Partial<AttentionItem> & Pick<AttentionItem, 'key' | 'level' | 'icon' | 'textKey'>): void => {
    items.push({ params: {}, detailKey: null, detailParams: {}, goto: null, failed: false, infoOnly: false, ...item });
  };
  // Hàng chưa tải được: chữ «<tên nhóm>: chưa tải được» do khối dựng từ khoá nhóm `attention.group.<key>`.
  const failed = (key: AttentionKey, icon: string): void => add({ key, level: 'info', icon, textKey: `${A}.failed`, failed: true });
  // value: undefined = vai trò không thấy mục này (bỏ hẳn) · null = lỗi · số = giá trị.
  const known = (v: number | null | undefined): v is number => typeof v === 'number';
  const roomPlan = i.can.roomPlan ? 'roomPlan' : null;

  // 1. Đặt vượt đêm mai (A — GetDashboard.tomorrowRows) — ĐỎ, «Đi tới» Sơ đồ phòng (không chỉ cuộn trang)
  if (i.dashboardFailed) failed('tomorrow', 'report_problem');
  else if (i.dashboard) {
    const over = i.dashboard.tomorrowRows.filter((r) => r.overbooked > 0);
    if (over.length) {
      const total = over.reduce((s, r) => s + r.overbooked, 0);
      add({
        key: 'tomorrow', level: 'error', icon: 'report_problem', textKey: `${A}.overbooked`, params: { n: f.num(total) },
        detailKey: `${A}.overbookedDetail`, detailParams: { types: over.map((r) => `${r.roomTypeName} (+${f.num(r.overbooked)})`).join(' · ') }, goto: i.can.roomPlan ? 'overbooked' : null,
      });
    } else clear.push('tomorrow');
  }

  // 2. Đơn đến hôm nay chưa xếp phòng (F-15-06 R-15-06-18 «Chưa xếp») — CAM
  if (a && a.unassignedArrivals !== undefined) {
    if (a.unassignedArrivals === null) failed('unassigned', 'meeting_room');
    else if (a.unassignedArrivals > 0) add({ key: 'unassigned', level: 'warn', icon: 'meeting_room', textKey: `${A}.unassigned`, params: { n: f.num(a.unassignedArrivals) }, detailKey: `${A}.unassignedDetail`, goto: i.can.reservation ? 'arrivalUnassigned' : roomPlan });
    else clear.push('unassigned');
  }

  // 3. Quá hạn trả phòng (khách ở quá ngày trả — phần mà «Sắp trả» của Sơ đồ phòng đang gộp lẫn) — ĐỎ (quá hạn trong ngày)
  if (a && a.overdueStays !== undefined) {
    if (a.overdueStays === null) failed('overdueStay', 'running_with_errors');
    else if (a.overdueStays > 0) add({ key: 'overdueStay', level: 'error', icon: 'running_with_errors', textKey: `${A}.overdueStay`, params: { n: f.num(a.overdueStays) }, detailKey: `${A}.overdueStayDetail`, goto: i.can.roomPlan ? 'overdueStay' : null });
    else clear.push('overdueStay');
  }

  // 4. Phòng cần dọn gấp (có khách đến hôm nay mà phòng chưa sẵn sàng — RoomPlanRules.cs:200) — CAM
  if (a && a.urgentCleanRooms !== undefined) {
    if (a.urgentCleanRooms === null) failed('urgentClean', 'cleaning_services');
    else if (a.urgentCleanRooms > 0) add({ key: 'urgentClean', level: 'warn', icon: 'cleaning_services', textKey: `${A}.urgentClean`, params: { n: f.num(a.urgentCleanRooms) }, detailKey: `${A}.urgentCleanDetail`, goto: roomPlan });
    else clear.push('urgentClean');
  }

  // 5. Đóng ngày: trễ 1 ngày là bình thường (0h → giờ kiểm toán) — KHÔNG cảnh báo; từ 2 ngày mới ĐỎ (F-11-01 R-11-01-15), kèm «còn N ca mở nên chưa đóng được» (Đóng ngày chặn cứng khi còn ca mở)
  if (a && a.nightAuditLagDays !== undefined) {
    if (a.nightAuditLagDays === null) failed('nightAudit', 'event_busy');
    else if (a.nightAuditLagDays >= 2) {
      const open = known(a.openShifts) ? a.openShifts : 0;
      add({
        key: 'nightAudit', level: 'error', icon: 'event_busy', textKey: `${A}.nightAuditLate`, params: { n: f.num(a.nightAuditLagDays) },
        detailKey: open > 0 ? `${A}.nightAuditLateOpen` : `${A}.nightAuditLateDetail`,
        detailParams: { sys: f.dmy(i.systemDate), clock: f.dmy(i.systemDate ? addDays(i.systemDate, a.nightAuditLagDays) : null), open: f.num(open) }, goto: i.can.nightAudit ? 'nightAudit' : null,
      });
    } else clear.push('nightAudit');
  }

  // 6. Ca làm việc: chờ duyệt đóng = CAM (việc phải xử lý, có «Đi tới»); ca đang mở thông thường = CHỈ THÔNG TIN (vòng 5): ca mở trong ngày là bình thường, KHÔNG nút «Đi tới», biểu tượng trung tính,
  //    đứng sau mọi hàng việc. Lý do «còn N ca mở nên chưa đóng được» nằm ở chi tiết của hàng «Đóng ngày chậm» (mục 5), không cần nút ở đây.
  if (a && (a.pendingCloseRequests !== undefined || a.openShifts !== undefined)) {
    if (a.pendingCloseRequests === null || a.openShifts === null) failed('shift', 'work_history');
    else if (known(a.pendingCloseRequests) && a.pendingCloseRequests > 0) {
      add({
        key: 'shift', level: 'warn', icon: 'pending_actions', textKey: `${A}.shiftPending`, params: { n: f.num(a.pendingCloseRequests) },
        detailKey: `${A}.shiftPendingDetail`, detailParams: { open: f.num(a.openShifts) }, goto: i.can.shift ? 'shift' : null,
      });
    } else if (known(a.openShifts) && a.openShifts > 0) {
      add({ key: 'shift', level: 'info', icon: 'work_history', textKey: `${A}.shiftOpen`, params: { n: f.num(a.openShifts) }, goto: null, infoOnly: true });
    } else clear.push('shift');
  }

  // 7. Đơn giữ chỗ quá hạn — CAM
  if (a && a.overdueHolds !== undefined) {
    if (a.overdueHolds === null) failed('hold', 'schedule');
    else if (a.overdueHolds > 0) add({ key: 'hold', level: 'warn', icon: 'schedule', textKey: `${A}.holds`, params: { n: f.num(a.overdueHolds) }, goto: i.can.reservation ? 'hold' : null });
    else clear.push('hold');
  }

  // 8. Chưa ghi tiền phòng của ngày (R-15-10-11; chuyển từ chữ trong ô ADR) — CAM; chỉ vai trò thấy tiền. Thẻ gắn «Hiện tại» ⇒ chỉ coi là đã kiểm khi Ngày xem = ngày hệ thống;
  //    chưa cấu hình ROOM_DAY thì không kiểm được (dải trạng thái nêu lý do) ⇒ không hàng việc, cũng không kể vào «Không có: …».
  if (i.showMoney && i.dashboard && !i.dashboardFailed && i.dashboard.date === i.dashboard.systemDate && !i.dashboard.roomDayNotConfigured) {
    if (i.dashboard.roomRevenueMissing) add({ key: 'roomCharge', level: 'warn', icon: 'receipt_long', textKey: `${A}.roomCharge`, detailKey: `${A}.roomChargeDetail`, goto: i.can.folio ? 'roomCharge' : null });
    else clear.push('roomCharge');
  }

  // 9. Khai báo lưu trú quá hạn (A — GetDashboard; đếm HỒ SƠ khai báo, R-15-10-13) — CAM kể cả hàng trăm hồ sơ (tồn đọng mãn tính, không đỏ)
  if (i.dashboardFailed) failed('declaration', 'assignment_late');
  else if (i.dashboard) {
    const d = i.dashboard;
    if (d.overdueTotal > 0) {
      add({
        key: 'declaration', level: 'warn', icon: 'assignment_late', textKey: `${A}.declarationRecords`, params: { n: f.num(d.overdueTotal) },
        detailKey: `${A}.declarationRecordsDetail`, detailParams: { vn: f.num(d.overdueVietnam), foreign: f.num(d.overdueForeign), none: f.num(d.overdueNoGuest) },
        goto: i.can.declaration ? 'declaration' : null,
      });
    } else clear.push('declaration');
  }

  // 10. Tồn kho (tồn âm / dưới mức tối thiểu) — CAM
  if (a && (a.stockNegative !== undefined || a.stockBelowMinimum !== undefined)) {
    if (a.stockNegative === null || a.stockBelowMinimum === null) failed('stock', 'inventory_2');
    else if (known(a.stockNegative) && a.stockNegative > 0) {
      add({
        key: 'stock', level: 'warn', icon: 'inventory_2', textKey: `${A}.stockNegative`, params: { n: f.num(a.stockNegative) },
        detailKey: known(a.stockBelowMinimum) && a.stockBelowMinimum > 0 ? `${A}.stockBelow` : null, detailParams: { n: f.num(a.stockBelowMinimum) }, goto: i.can.stock ? 'stock' : null,
      });
    } else if (known(a.stockBelowMinimum) && a.stockBelowMinimum > 0) {
      add({ key: 'stock', level: 'warn', icon: 'inventory_2', textKey: `${A}.stockBelow`, params: { n: f.num(a.stockBelowMinimum) }, goto: i.can.stock ? 'stock' : null });
    } else clear.push('stock');
  }

  // 11. Khiếu nại: mức cao chưa xử lý = CAM; còn lại = thông tin
  if (a && (a.highComplaints !== undefined || a.openComplaints !== undefined)) {
    if (a.highComplaints === null || a.openComplaints === null) failed('complaint', 'feedback');
    else if (known(a.highComplaints) && a.highComplaints > 0) {
      add({
        key: 'complaint', level: 'warn', icon: 'feedback', textKey: `${A}.complaintHigh`, params: { n: f.num(a.highComplaints) },
        detailKey: `${A}.complaintHighDetail`, detailParams: { total: f.num(a.openComplaints) }, goto: i.can.complaint ? 'complaintHigh' : null,
      });
    } else if (known(a.openComplaints) && a.openComplaints > 0) {
      add({ key: 'complaint', level: 'info', icon: 'feedback', textKey: `${A}.complaintOpen`, params: { n: f.num(a.openComplaints) }, goto: i.can.complaint ? 'complaint' : null });
    } else clear.push('complaint');
  }

  // Thứ tự: nhóm theo độ gấp; trong nhóm đỏ → cam → xám; hàng chưa tải được xuống cuối các hàng việc; dòng CHỈ THÔNG TIN (vòng 5) đứng SAU CÙNG (trước dòng «Không có việc ở: …» của chân thẻ).
  const rank = (x: AttentionItem): number => (x.infoOnly ? 2000 : x.failed ? 1000 : GROUP_ORDER[x.key] * 10 + LEVEL_RANK[x.level]);
  return { items: [...items].sort((p, q) => rank(p) - rank(q)), clear: [...clear].sort((p, q) => GROUP_ORDER[p] - GROUP_ORDER[q]) };
}

/**
 * Cách khối nói về phần không có việc. `full` = đã kiểm ĐỦ nguồn (cả hai lệnh của lượt đang áp đã về). Chưa đủ (`partial`) ⇒ KHÔNG tích xanh «Không có việc cần xử lý» và khối KHÔNG nói câu sạch nào
 * (R-15-10-42; `clear` của `buildAttention` chỉ chứa nhóm đã kiểm).
 */
export function attentionSummary(result: AttentionResult, full: boolean, hasData: boolean): AttentionSummary {
  return {
    allClear: full && hasData && result.items.every((i) => i.infoOnly),
    noData: full && !hasData && result.items.length === 0,
    partial: !full,
  };
}

/**
 * Ba cột chồng của «Phòng đã đặt 14 đêm tới» (R-15-10-27). Máy chủ đã tính trống / vượt theo TỪNG LOẠI phòng ⇒ «Đã giữ» = giữ − vượt (phần vượt đã ở cột đỏ), «Còn trống» và «Vượt» lấy nguyên;
 * KHÔNG tính lại từ tổng (tổng sẽ bù phòng trống của loại này cho phần vượt của loại khác, lệch bảng đêm mai).
 */
export function forwardStack(nights: readonly OperationsReportDashboardForwardNightDTO[]): { held: number[]; free: number[]; over: number[] } {
  return { held: nights.map((n) => n.heldRooms - n.overbooked), free: nights.map((n) => n.freeRooms), over: nights.map((n) => n.overbooked) };
}

/**
 * Hàm làm gì: cho một biểu đồ vẽ NGOÀI vùng theo dõi của Angular; từ lần vẽ thứ hai thì thay số tại chỗ, không chạy lại hiệu ứng cột mọc từ 0 mỗi lần «Làm mới».
 * Vì sao: ngx-echarts gọi `setOption` ngay trong vùng theo dõi ⇒ mỗi khung hình chuyển động bắt cả ứng dụng kiểm vẽ lại, gồm menu trái (đo thật 2026-12-26, bản dev: mỗi lần «Làm mới» 66 lượt còn 42, mã chạy 190 ms còn 87 ms).
 * Tham số: `chart` biểu đồ vừa dựng, CHƯA vẽ lần nào; `outside` chạy một việc ngoài vùng theo dõi. Trả về: không. Tác dụng phụ: thay `setOption` của riêng biểu đồ đó.
 */
export function drawQuietly(chart: { setOption(...args: unknown[]): void }, outside: (draw: () => void) => void): void {
  const draw = chart.setOption.bind(chart);
  let drawn = false;
  chart.setOption = (option: unknown, ...rest: unknown[]): void => {
    const next = drawn ? { ...(option as object), animation: false } : option;
    drawn = true;
    outside(() => draw(next, ...rest));
  };
}

/** Một dòng lý do cam của dải trạng thái. */
export interface BandReason { key: string; params?: Record<string, string>; }

/** Nội dung dải trạng thái khi đã có phản hồi. */
export interface StatusBandView {
  /** «Chưa có số liệu» thay cho nhãn số liệu. */
  noData: boolean;
  level: 'ok' | 'warn' | null;
  reasons: BandReason[];
}

/**
 * Dải trạng thái của một phản hồi. Khách sạn chưa có số liệu CHỈ thay chữ «Tạm tính» của ngày hệ thống: nhãn «Đã chốt» / «Chưa có số chốt» (R-15-10-14) và mọi lý do có thật
 * (chưa gán ROOM_DAY — R-15-10-10) vẫn hiện.
 */
export function statusBandView(d: OperationsReportDashboardDTO, o: { hasData: boolean; showMoney: boolean; lagDays: number | null }, f: DashFmt): StatusBandView {
  const reasons: BandReason[] = [];
  if (o.showMoney && d.roomRevenueMissing) reasons.push({ key: `${P}.band.roomRevenueMissing` });
  if (o.showMoney && d.roomDayNotConfigured) reasons.push({ key: 'operations-report.roomDayNotConfigured' });
  if (o.lagDays !== null && o.lagDays >= 2) reasons.push({ key: `${P}.band.lateClose`, params: { n: f.num(o.lagDays), sys: f.dmy(d.systemDate), clock: f.dmy(addDays(d.systemDate, o.lagDays)) } });
  return {
    noData: !o.hasData && d.dataState === 1 && d.date === d.systemDate,
    // Ngày hệ thống chưa ghi tiền phòng là chuyện thường của ngày đang chạy ⇒ không tô cam (vẫn nằm trong danh sách lý do).
    level: d.dataState === 2 || reasons.some((r) => !(r.key === `${P}.band.roomRevenueMissing` && d.date === d.systemDate)) ? 'warn' : d.dataState === 0 ? 'ok' : null,
    reasons,
  };
}

/** Đoạn route dưới `/manage/<vai trò>/` của từng nút «Đi tới» (các đích của Gói B giữ sẵn — chưa có hàng nào dẫn tới). */
export const ATTENTION_ROUTES: Readonly<Record<AttentionGoto, readonly string[]>> = {
  roomPlan: ['room-plan'],
  declaration: ['declaration', 'overdue'],
  roomCharge: ['folio'],          // «Tính tiền phòng» nằm ở màn Folio (nút trên đầu màn, quyền riêng ở đó)
  nightAudit: ['night-audit'],
  shift: ['shift'],
  hold: ['reservation'],
  complaint: ['complaint'],
  complaintHigh: ['complaint'],   // «Khiếu nại mức cao» mở danh sách ĐÃ lọc mức Cao (ATTENTION_QUERIES)
  stock: ['operations-report', 'stock'],
  overbooked: ['room-plan'],
  overdueStay: ['room-plan'],
  arrivalUnassigned: ['reservation'],
};

/** Mức «Cao» của khiếu nại trong URL (`severity` của danh sách Khiếu nại = COMPLAINT_SEVERITY.High). */
const COMPLAINT_SEVERITY_HIGH = '2';

/**
 * Tham số URL của nút «Đi tới» (D4b, A-238 / K4-16): đích nào nhận bộ lọc trên địa chỉ trang thì mang đúng bộ lọc của dòng việc. Số của lối tắt khớp `RESERVATION_SHORTCUTS`
 * (3 Đang ở · 4 Tạm giữ quá hạn · 6 Chưa xếp hôm nay); Sơ đồ phòng nhận `view` và `statuses` (1 = Sắp trả, gồm khách quá ngày trả). Đích còn lại mở mặc định.
 */
export const ATTENTION_QUERIES: Readonly<Partial<Record<AttentionGoto, Readonly<Record<string, string>>>>> = {
  complaintHigh: { severity: COMPLAINT_SEVERITY_HIGH },
  hold: { shortcut: '4' },
  arrivalUnassigned: { shortcut: '6' },
  roomCharge: { shortcut: '3' },
  overbooked: { view: 'calendar' },
  overdueStay: { view: 'calendar', statuses: '1' },
};

/**
 * Hàm làm gì: tham số URL mang Ngày xem của Dashboard sang báo cáo đích (số / «Xem danh sách» / «Xem chi tiết» — D4b): `{ date }` khi là ngày đúng dạng `yyyy-MM-dd`, không thì undefined (mở đích theo mặc định).
 * Tham số: `day` — Ngày xem. Trả về: object query hoặc undefined. Tác dụng phụ: không.
 */
export function drillQuery(day: string | null | undefined): { date: string } | undefined {
  const m = day ? /^(\d{4}-\d{2}-\d{2})/.exec(day.trim()) : null;
  return m ? { date: m[1] } : undefined;
}

/**
 * Hàm làm gì: số chữ số lẻ ÍT NHẤT (0–3) để viết đúng một mốc trục tiền theo «triệu» — mốc 500.000 ⇒ 1 («0,5 triệu»), 3.000.000 ⇒ 0. Doanh thu nhỏ thì bước trục dưới 1 triệu: làm tròn về số nguyên sẽ ra hai mốc trùng chữ.
 * Tham số: `v` — giá trị mốc (đồng). Trả về: số chữ số lẻ. Tác dụng phụ: không.
 */
export function millionDecimals(v: number): number {
  const m = Math.abs(v) / 1_000_000;
  for (let d = 0; d < 3; d++) if (Math.abs(m - Number(m.toFixed(d))) < 1e-6) return d;
  return 3;
}

/** Quyền mở màn đích của từng việc «Cần chú ý». */
const ATTENTION_PERMISSIONS: Readonly<Record<AttentionGoto, keyof DashPermissions>> = {
  roomPlan: 'roomPlan', declaration: 'declaration', roomCharge: 'folio', nightAudit: 'nightAudit', shift: 'shift', hold: 'reservation', complaint: 'complaint', complaintHigh: 'complaint', stock: 'stock', overbooked: 'roomPlan', overdueStay: 'roomPlan', arrivalUnassigned: 'reservation',
};

/** Đoạn route của báo cáo doanh thu #46 ứng với từng ô chỉ số. */
const REVENUE_SEGMENTS: Readonly<Record<DashDetailTarget, readonly string[]>> = { occupancy: [], adr: ['adr'], revpar: ['revpar'], revenue: ['service-revenue'] };

/** Mọi liên kết của Dashboard (ô chỉ số · ô tiền · ô vận hành · «Cần chú ý» · Sơ đồ phòng · nút «Báo cáo chi tiết»). */
export interface DashLinks {
  kpi: Partial<Record<KpiId, DashLink>>;
  money: Partial<Record<MoneyTileId, DashLink>>;
  attention: Partial<Record<AttentionGoto, DashLink>>;
  arrival: DashLink;
  /** Cùng báo cáo, mở sẵn thẻ «Khách đi». */
  departure: DashLink;
  reports: { id: string; key: string; icon: string; link: DashLink }[];
}

/**
 * Hàm làm gì: dựng liên kết của mọi ô theo vai trò. Báo cáo đích nhận Ngày xem qua `?date=` (D4b); màn xử lý của «Cần chú ý» có ô lọc riêng nên KHÔNG mang ngày (chỉ «Khiếu nại mức cao» mang mức Cao).
 * Tham số: `role` — đoạn đường dẫn của vai trò; `day` — ngày của số chỉ số đang vẽ; `can` — quyền mở màn đích; `liveDay` — Ngày xem của lượt đang áp (ô tiền, Khách đến / đi vẽ số của ngày này, có thể về TRƯỚC số chỉ số). Trả về: liên kết (đích không mở được thì vắng). Tác dụng phụ: không.
 */
export function buildDashLinks(role: string, day: string | null, can: DashPermissions, liveDay: string | null = day): DashLinks {
  const date = drillQuery(day) ?? null;
  const live = drillQuery(liveDay) ?? null;
  const to = (path: readonly string[], query: DashLink['query'] = null): DashLink => ({ commands: ['/manage', role, ...path], query });
  const kpi: DashLinks['kpi'] = {};
  if (can.revenue) for (const id of Object.keys(REVENUE_SEGMENTS) as DashDetailTarget[]) kpi[id] = to(['revenue-report', ...REVENUE_SEGMENTS[id]], date);
  const attention: DashLinks['attention'] = {};
  for (const id of Object.keys(ATTENTION_ROUTES) as AttentionGoto[]) if (can[ATTENTION_PERMISSIONS[id]]) attention[id] = to(ATTENTION_ROUTES[id], ATTENTION_QUERIES[id] ?? null);
  return {
    kpi, attention,
    money: {
      payments: to(['guest-report', 'payments'], live),
      guestLedger: to(['operations-report', 'ledger'], live && { book: 'guest', ...live }),
      cityLedger: to(['operations-report', 'ledger'], live && { book: 'city', ...live }),
      control: to(['operations-report', 'internal-control'], live),
    },
    arrival: to(['operations-report', 'arrival-departure'], live),
    departure: to(['operations-report', 'arrival-departure'], live && { ...live, tab: '1' }),
    reports: OPERATIONS_REPORT_ENTRIES.slice(1).map((e) => ({ id: e.page, key: e.key, icon: e.icon, link: to(e.path) })),
  };
}
