// parts/operations-report-tabs.component.ts — THANH CHỌN BÁO CÁO của module Báo cáo vận hành (screens.yaml: MỘT mục menu «Dashboard» ngay sau «Bàn làm việc» — sso-140, A-228; sáu báo cáo chọn trên đầu trang).
// Mỗi báo cáo là MỘT route dưới `operations-report` (RouterLink của adm.RoleController OperationsReport — script sso-112): Dashboard (`operations-report`, tab ĐẦU — D4a 2026-12-24) · Sổ công nợ (`operations-report/ledger`) ·
// Khách đến và đi · Báo cáo nhanh cuối ngày · Tồn kho · Kiểm soát nội bộ. Dựng bằng `g-tabs headerOnly` kiểu GẠCH CHÂN mặc định của lõi (dev chốt cho cả 6 báo cáo, decisions #22); bấm tab ⇒ điều hướng dưới vai trò đang dùng (`/manage/<vai trò>/…`).

import { ChangeDetectionStrategy, Component, Input, inject } from '@angular/core';
import { Router } from '@angular/router';
import { TranslateService } from '@ngx-translate/core';
import { RoleContextService } from '@core/services/role-context.service';
import { GTabsComponent, GTabDef } from '@ui/tabs/g-tabs.component';
import { OPERATIONS_REPORT_PAGE, OperationsReportPage } from '../operations-report.model';

/** Một tab: trang, khoá i18n, biểu tượng, các đoạn route dưới `/manage/<vai trò>/`. */
interface OperationsReportTab { page: OperationsReportPage; key: string; icon: string; path: string[]; }

/** Sáu báo cáo: Dashboard ĐẦU (route gốc `operations-report`, review UX 2026-12-24 D4a), rồi Sổ công nợ (`operations-report/ledger`) · Khách đến và đi · Báo cáo nhanh · Tồn kho · Kiểm soát nội bộ (F-15-10, 05, 06, 07, 09, 12). */
export const OPERATIONS_REPORT_TABS: readonly OperationsReportTab[] = [
  { page: OPERATIONS_REPORT_PAGE.Dashboard, key: 'operations-report.tabs.dashboard', icon: 'dashboard', path: ['operations-report'] },
  { page: OPERATIONS_REPORT_PAGE.Ledger, key: 'operations-report.tabs.ledger', icon: 'account_balance_wallet', path: ['operations-report', 'ledger'] },
  { page: OPERATIONS_REPORT_PAGE.Arrival, key: 'operations-report.tabs.arrival', icon: 'luggage', path: ['operations-report', 'arrival-departure'] },
  { page: OPERATIONS_REPORT_PAGE.Flash, key: 'operations-report.tabs.flash', icon: 'flash_on', path: ['operations-report', 'daily-flash'] },
  { page: OPERATIONS_REPORT_PAGE.Stock, key: 'operations-report.tabs.stock', icon: 'inventory_2', path: ['operations-report', 'stock'] },
  { page: OPERATIONS_REPORT_PAGE.Control, key: 'operations-report.tabs.control', icon: 'policy', path: ['operations-report', 'internal-control'] },
];

@Component({
  selector: 'app-operations-report-tabs',
  standalone: true,
  imports: [GTabsComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  // Khoảng cách dưới dải tab do NƠI DÙNG xếp bằng MỘT nhịp --g-space-3 (hàng lọc chung đã chừa sẵn phía trên; Sổ công nợ / Khách đến và đi thêm g-mb-3 trước ô «Sổ»; Dashboard xếp bằng g-stack--md).
  host: { class: 'g-stack g-stack--xs' },
  template: `<g-tabs headerOnly [tabs]="tabs" [selectedIndex]="index" (selectedIndexChange)="go($event)" />`,
})
export class OperationsReportTabsComponent {
  /** Trang đang mở. */
  @Input({ required: true }) page: OperationsReportPage = OPERATIONS_REPORT_PAGE.Ledger;

  private readonly router = inject(Router);
  private readonly roleContext = inject(RoleContextService);
  private readonly translate = inject(TranslateService);

  /** Nhãn tab đã dịch. */
  get tabs(): GTabDef[] { return OPERATIONS_REPORT_TABS.map((t) => ({ id: t.path.join('/'), label: this.translate.instant(t.key), icon: t.icon })); }

  /** Vị trí tab đang sáng. */
  get index(): number { return Math.max(0, OPERATIONS_REPORT_TABS.findIndex((t) => t.page === this.page)); }

  /** Bấm tab khác báo cáo đang mở ⇒ sang route của báo cáo đó. */
  go(index: number): void {
    const tab = OPERATIONS_REPORT_TABS[index];
    if (tab && index !== this.index) void this.router.navigate(['/manage', this.roleContext.currentRoleCodePath, ...tab.path]);
  }
}
