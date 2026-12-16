// parts/operations-dashboard-data.util.ts — DỮ LIỆU của Dashboard trước khi vẽ (thuần, không Angular): chuẩn hoá phản hồi GetDashboard / GetOverview + bản đã lưu («hiện ngay rồi mới cập nhật»).
// TIỀN (R-15-10-29): máy chủ quyết bằng `revenueAllowed`; false ⇒ mọi số tiền bị bỏ ở đây, kể cả khi lỡ có trong dữ liệu. Bản đã lưu còn phải qua quyền Doanh thu mà vai trò đang có,
// và KHÔNG bao giờ ghi số tiền xuống bộ nhớ trình duyệt (`DASHBOARD_MONEY_FIELDS`).

import { toDateOnly } from '../operations-report.util';
import type { OperationsReportDashboardDTO } from '../operations-report.model';
import type { DashPermissions, OperationsReportOverviewDTO } from './operations-dashboard.model';

/** Tên trường số tiền (ở mọi cấp của DTO) — bản ghi xuống sessionStorage thay bằng null; bản đầy đủ chỉ giữ trong bộ nhớ. */
export const DASHBOARD_MONEY_FIELDS: readonly string[] = ['adr', 'monthAdr', 'revpar', 'monthRevpar', 'revenue', 'topServices'];

/** `yyyy-MM-dd` của chuỗi ngày máy chủ (ISO); không đọc được ⇒ giữ nguyên chuỗi. */
const day = (value: string): string => toDateOnly(value) ?? value;

/**
 * Chuẩn hoá phản hồi: ngày về `yyyy-MM-dd` (phép cộng ngày và khoá bản lưu đọc dạng này), dãy vắng ⇒ rỗng; không có quyền tiền ⇒ bỏ mọi số tiền và cờ suy từ tiền.
 * Không sửa đối tượng đầu vào.
 *
 * @param dto phản hồi GetDashboard (hoặc bản đã lưu)
 * @param money cho phép giữ tiền — phản hồi máy chủ để mặc định (chỉ `dto.revenueAllowed` quyết); bản đã lưu truyền quyền Doanh thu vai trò đang có
 */
export function normalizeDashboard(dto: OperationsReportDashboardDTO | null | undefined, money = true): OperationsReportDashboardDTO | null {
  if (!dto) return null;
  const allowed = dto.revenueAllowed === true && money;
  const previous = dto.previous;
  const out: OperationsReportDashboardDTO = {
    ...dto,
    revenueAllowed: allowed,
    date: day(dto.date),
    systemDate: day(dto.systemDate),
    tomorrow: day(dto.tomorrow),
    tomorrowRows: dto.tomorrowRows ?? [],
    previous: previous ? { ...previous, date: day(previous.date) } : previous,
    trend: (dto.trend ?? []).map((t) => ({ ...t, date: day(t.date) })),
    forward: (dto.forward ?? []).map((n) => ({ ...n, date: day(n.date) })),
  };
  if (allowed) return out;
  return {
    ...out,
    adr: null,
    monthAdr: null,
    revpar: null,
    monthRevpar: null,
    revenue: null,
    topServices: null,
    roomRevenueMissing: false,
    roomDayNotConfigured: false,
    monthUntilPrevious: false,
    previous: out.previous ? { ...out.previous, adr: null, revpar: null, revenue: null } : out.previous,
    trend: out.trend.map((t) => ({ ...t, revenue: null })),
  };
}

/**
 * Chuẩn hoá phản hồi GetOverview (R-15-10-33…43): ngày về `yyyy-MM-dd`, không sửa đầu vào. KHÔNG đổi thuộc tính vắng thành null: vắng = vai trò không có quyền nguồn đó.
 *
 * @param dto phản hồi GetOverview (hoặc bản đã lưu)
 * @param can quyền mở màn của vai trò — chỉ truyền cho bản đã lưu (quyền có thể đã bị gỡ trong lúc bản lưu còn hạn): bỏ mục của nguồn không còn mở được
 */
export function normalizeOverview(dto: OperationsReportOverviewDTO | null | undefined, can?: DashPermissions): OperationsReportOverviewDTO | null {
  if (!dto) return null;
  const attention = { ...dto.attention };
  const out: OperationsReportOverviewDTO = { ...dto, date: day(dto.date), systemDate: day(dto.systemDate), attention };
  if (!can) return out;
  if (!can.roomPlan) { delete out.roomMix; delete attention.urgentCleanRooms; }
  if (!can.nightAudit) delete attention.nightAuditLagDays;
  if (!can.shift) { delete attention.openShifts; delete attention.pendingCloseRequests; }
  if (!can.reservation) delete attention.overdueHolds;
  if (!can.complaint) { delete attention.openComplaints; delete attention.highComplaints; }
  return out;
}

/**
 * Khối tiền đang đọc trên bản lại từ sessionStorage (sau F5 không còn số tiền) ⇒ true: khối giữ pha chờ, KHÔNG vẽ cột 0 / «không có số liệu». Có quyền thì máy chủ luôn gửi số ⇒ thiếu = bản đã lưu.
 */
export function moneyAwaited(d: OperationsReportDashboardDTO | null, loading: boolean, block: 'trend' | 'topServices'): boolean {
  if (!d || !loading || !d.revenueAllowed) return false;
  return block === 'topServices' ? d.topServices == null : d.trend.some((t) => t.revenue == null);
}

/**
 * Đổi ô «Ngày xem» / «Đặt lại bộ lọc» có tự nạp lại không (R-15-10-6): khoá Xem vì lý do khác «đang đọc» (bộ lọc sai, chưa có ngữ cảnh) ⇒ không; ngày (trống = ngày hệ thống)
 * trùng ngày của lượt đã chụp ⇒ không. Đang đọc ngày khác ⇒ vẫn nạp (nơi gọi huỷ lượt cũ).
 *
 * @param block khoá i18n lý do khoá Xem (null = Xem được)
 * @param day Ngày xem trên ô lọc
 * @param applied bộ lọc của lượt đọc gần nhất (null = chưa đọc)
 * @param systemDate ngày hệ thống
 */
export function shouldReloadDay(block: string | null, day: string | null, applied: { date: string | null } | null, systemDate: string | null): boolean {
  if (block && block !== 'operations-report.viewBlock.running') return false;
  return !applied || (day ?? systemDate) !== (applied.date ?? systemDate);
}

/** Chủ của bản lưu: tài khoản + khách sạn + vai trò + Ngày xem + ngày hệ thống (đóng ngày xong ⇒ ngày hệ thống đổi ⇒ bản cũ không dùng). */
export function dashboardCacheOwner(account: unknown, hotel: unknown, role: unknown, date: string | null | undefined, systemDate: string | null | undefined): string {
  return [account, hotel, role, toDateOnly(date), toDateOnly(systemDate)].map((x) => String(x ?? '')).join('|');
}
