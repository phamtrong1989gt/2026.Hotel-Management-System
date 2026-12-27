// parts/ops-dash-compact.model.ts — KIỂU dùng chung của Dashboard một trang (ui-design.md M9 vòng 7: bỏ dải tab, biểu đồ và phòng trống sắp tới nằm ngay trên trang — dev 2026-12-26).
// Ô nào DẪN SANG MÀN KHÁC là liên kết thật (`routerLink` — Tab tới được, Enter mở, mở được tab mới); ô mở hộp chi tiết là nút (R-15-10-47).
import type { DashDetailTarget } from './operations-dashboard.model';

/** Đích của một ô / hàng dẫn sang màn khác: các đoạn route + tham số URL. */
export interface DashLink {
  commands: readonly string[];
  query?: Readonly<Record<string, string>> | null;
}

/** Một ô số đã dựng chữ (đầu vào của `ops-dash-tile`). */
export interface StatTileView<TId extends string> {
  id: TId;
  icon: string;
  label: string;
  value: string;
  aside: string;
  sub: string;
  hint: string;
  tone: '' | 'warn' | 'error';
  link: DashLink | null;
  /** true ⇒ ô là nút «thử lại». */
  failed: boolean;
}

/** Bốn ô tiền. */
export type MoneyTileId = 'payments' | 'guestLedger' | 'cityLedger' | 'control';

/** Bốn ô vận hành. */
export type TodayTileId = 'arrivals' | 'departures' | 'nightAudit' | 'shift';

/** Ô / dòng bấm vào mở HỘP CHI TIẾT ngay trên Dashboard (R-15-10-47): báo cáo gốc không có trong menu. Ô, dòng khác vẫn dẫn sang màn của nó. */
export type DashDetailId = DashDetailTarget | MoneyTileId | 'arrivals' | 'departures' | 'stock';

/** Trạng thái đọc của MỘT ô tiền. Ô không có trong bản đồ trạng thái = vai trò không mở được báo cáo gốc ⇒ không vẽ ô. */
export type MoneyTileState = 'loading' | 'ready' | 'failed';
export type MoneyTileStates = Partial<Record<MoneyTileId, MoneyTileState>>;

/** Số TỔNG của các báo cáo tiền — mỗi mục lấy ĐÚNG hàng tổng máy chủ đã trả ở báo cáo gốc (không tính số mới ở FE). Mục vắng = chưa có số. */
export interface DashMoney {
  /** `GuestReport/GetGuestPayments` của Ngày xem: `methodTotal.netReceived` và phần tiền mặt (Σ `methods[isCash].netReceived`). */
  payments?: { netReceived: number; cash: number };
  /** `OperationsReport/GetGuestLedger` (`total.debit`, `total.billCount`) + `GetDeposits` (`total.deposit`; null = không đọc được cọc) — tại thời điểm xem. */
  guestLedger?: { debit: number; billCount: number; deposit: number | null };
  /** `OperationsReport/GetCityLedger`: `total.debt`, `total.ageOver90` — tính đến Ngày xem. */
  cityLedger?: { debt: number; ageOver90: number };
  /** `OperationsReport/GetInternalControl` từ ngày 1 tới Ngày xem: `total.deduction`, `total.percent` (trên doanh thu phòng cùng kỳ). */
  control?: { deduction: number; percent: number | null };
}
