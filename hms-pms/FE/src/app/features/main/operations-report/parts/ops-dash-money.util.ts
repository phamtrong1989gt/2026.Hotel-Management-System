// parts/ops-dash-money.util.ts — HÀM THUẦN của bốn ô tiền trên Dashboard (R-15-10-44): tham số đọc từng báo cáo gốc, rút hàng tổng, và giữ / bỏ số cũ khi đổi Ngày xem. Không Angular.
// Mỗi báo cáo đọc trang 1 cỡ nhỏ nhất (20) vì chỉ lấy hàng TỔNG; bộ lọc còn lại để mặc định của báo cáo ⇒ số trên ô bằng đúng hàng tổng khi mở báo cáo đó.
import { buildQuery as buildGuestQuery, emptyFilter as emptyGuestFilter } from '../../guest-report/guest-report.util';
import { GUEST_REPORT_KIND, GuestReportPaymentPageDTO } from '../../guest-report/guest-report.model';
import {
  OPERATIONS_REPORT_KIND, OperationsReportCityLedgerRowDTO, OperationsReportDepositRowDTO, OperationsReportGuestLedgerRowDTO, OperationsReportInternalControlDTO, OperationsReportPageDTO,
} from '../operations-report.model';
import { buildQuery, emptyFilter } from '../operations-report.util';
import type { DashMoney, MoneyTileId } from './ops-dash-compact.model';

/** Cỡ trang nhỏ nhất máy chủ nhận (R-15-05-39). */
const PAGE_SIZE = 20;

/** Bốn ô theo thứ tự trên trang. */
export const MONEY_TILES: readonly MoneyTileId[] = ['payments', 'guestLedger', 'cityLedger', 'control'];

/** Ô có số THEO Ngày xem (đổi ngày ⇒ số cũ là của ngày khác, phải bỏ); «Khách đang ở còn nợ» là số tại thời điểm xem nên giữ. */
const DAY_BOUND: readonly MoneyTileId[] = ['payments', 'cityLedger', 'control'];

/** Hàm làm gì: tham số GET của «Thực thu trong ngày» (Từ = Đến = Ngày xem). Tham số: `day` yyyy-MM-dd. Trả về: bản đồ tham số. Tác dụng phụ: không. */
export function paymentsQuery(day: string): Record<string, unknown> {
  return buildGuestQuery(GUEST_REPORT_KIND.GuestPayments, { ...emptyGuestFilter(), fromDate: day, toDate: day }, 1, PAGE_SIZE);
}

/** Hàm làm gì: tham số GET của Guest Ledger / Tiền cọc nhận trước (tại thời điểm xem, không lọc). Trả về: bản đồ tham số. Tác dụng phụ: không. */
export function openLedgerQuery(kind: 'guest' | 'deposit'): Record<string, unknown> {
  return buildQuery(kind === 'guest' ? OPERATIONS_REPORT_KIND.GuestLedger : OPERATIONS_REPORT_KIND.Deposit, emptyFilter(), 1, PAGE_SIZE);
}

/** Hàm làm gì: tham số GET của City Ledger tính đến Ngày xem. Tham số: `day` yyyy-MM-dd. Trả về: bản đồ tham số. Tác dụng phụ: không. */
export function cityLedgerQuery(day: string): Record<string, unknown> {
  return buildQuery(OPERATIONS_REPORT_KIND.CityLedger, { ...emptyFilter(), asOfDate: day }, 1, PAGE_SIZE);
}

/** Hàm làm gì: tham số GET của Kiểm soát nội bộ từ ngày 1 của tháng tới Ngày xem. Tham số: `day` yyyy-MM-dd. Trả về: bản đồ tham số. Tác dụng phụ: không. */
export function controlQuery(day: string): Record<string, unknown> {
  return buildQuery(OPERATIONS_REPORT_KIND.InternalControl, { ...emptyFilter(), fromDate: `${day.slice(0, 8)}01`, toDate: day }, 1, PAGE_SIZE);
}

/** Hàm làm gì: thực thu + phần tiền mặt. Không có giao dịch ⇒ máy chủ không gửi hàng tổng ⇒ 0. Tác dụng phụ: không. */
export function paymentsTotal(page: GuestReportPaymentPageDTO): NonNullable<DashMoney['payments']> {
  return { netReceived: page.methodTotal?.netReceived ?? 0, cash: (page.methods ?? []).reduce((sum, m) => (m.isCash ? sum + m.netReceived : sum), 0) };
}

/** Hàm làm gì: dư nợ khách đang ở + cọc nhận trước (`deposits` null = không đọc được cọc ⇒ `deposit` null, KHÔNG thành 0). Tác dụng phụ: không. */
export function guestLedgerTotal(ledger: OperationsReportPageDTO<OperationsReportGuestLedgerRowDTO>, deposits: OperationsReportPageDTO<OperationsReportDepositRowDTO> | null): NonNullable<DashMoney['guestLedger']> {
  return { debit: ledger.total?.debit ?? 0, billCount: ledger.total?.billCount ?? 0, deposit: deposits ? deposits.total?.deposit ?? 0 : null };
}

/** Hàm làm gì: công nợ đối tác + phần quá 90 ngày. Tác dụng phụ: không. */
export function cityLedgerTotal(page: OperationsReportPageDTO<OperationsReportCityLedgerRowDTO>): NonNullable<DashMoney['cityLedger']> {
  return { debt: page.total?.debt ?? 0, ageOver90: page.total?.ageOver90 ?? 0 };
}

/** Hàm làm gì: tổng đền bù và điều chỉnh + tỷ lệ trên doanh thu phòng (null = không có doanh thu phòng). Tác dụng phụ: không. */
export function controlTotal(page: OperationsReportInternalControlDTO): NonNullable<DashMoney['control']> {
  return { deduction: page.total?.deduction ?? 0, percent: page.total?.percent ?? null };
}

/** Hàm làm gì: số còn được giữ trên màn khi sắp đọc lại cho Ngày xem `next` (cùng ngày ⇒ giữ hết, vẽ số cũ tới khi số mới về; khác ngày ⇒ bỏ các ô theo ngày). Tác dụng phụ: không. */
export function keepMoney(money: DashMoney, previous: string | null, next: string | null): DashMoney {
  if (previous === next) return money;
  const out: DashMoney = { ...money };
  for (const id of DAY_BOUND) delete out[id];
  return out;
}
