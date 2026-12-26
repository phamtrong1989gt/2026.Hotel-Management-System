// operations-report-entries.ts — SÁU báo cáo của module Báo cáo vận hành (menu có MỘT mục «Dashboard» — sso-140, A-228). Mỗi báo cáo là MỘT route dưới `operations-report` (RouterLink của adm.RoleController OperationsReport — script sso-112).
// Dashboard là màn gốc; năm báo cáo còn lại mở từ ô liên quan trên Dashboard hoặc nút «Báo cáo chi tiết», và quay về bằng `app-operations-report-back` (dev 2026-12-26: bỏ dải tab — decisions #39, thay #22).
import { OPERATIONS_REPORT_PAGE, OperationsReportPage } from './operations-report.model';

/** Một báo cáo: trang, khoá i18n, biểu tượng, các đoạn route dưới `/manage/<vai trò>/`. */
export interface OperationsReportEntry { page: OperationsReportPage; key: string; icon: string; path: readonly string[]; }

/** Dashboard ĐẦU (route gốc `operations-report`, D4a), rồi Sổ công nợ · Khách đến và đi · Báo cáo nhanh · Tồn kho · Kiểm soát nội bộ (F-15-10, 05, 06, 07, 09, 12). */
export const OPERATIONS_REPORT_ENTRIES: readonly OperationsReportEntry[] = [
  { page: OPERATIONS_REPORT_PAGE.Dashboard, key: 'operations-report.tabs.dashboard', icon: 'dashboard', path: ['operations-report'] },
  { page: OPERATIONS_REPORT_PAGE.Ledger, key: 'operations-report.tabs.ledger', icon: 'account_balance_wallet', path: ['operations-report', 'ledger'] },
  { page: OPERATIONS_REPORT_PAGE.Arrival, key: 'operations-report.tabs.arrival', icon: 'luggage', path: ['operations-report', 'arrival-departure'] },
  { page: OPERATIONS_REPORT_PAGE.Flash, key: 'operations-report.tabs.flash', icon: 'flash_on', path: ['operations-report', 'daily-flash'] },
  { page: OPERATIONS_REPORT_PAGE.Stock, key: 'operations-report.tabs.stock', icon: 'inventory_2', path: ['operations-report', 'stock'] },
  { page: OPERATIONS_REPORT_PAGE.Control, key: 'operations-report.tabs.control', icon: 'policy', path: ['operations-report', 'internal-control'] },
];
