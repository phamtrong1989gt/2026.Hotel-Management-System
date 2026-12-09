// parts/revenue-report-tabs.component.ts — THANH CHỌN BÁO CÁO của module Báo cáo doanh thu (screens.yaml: MỘT mục menu «Báo cáo ▸ Doanh thu», sáu báo cáo chọn trên đầu trang).
// Mỗi báo cáo là MỘT route con dưới `revenue-report` (RouterLink của adm.RoleController RevenueReport — script sso-110): Công suất (`revenue-report`) · ADR · RevPAR · Nhóm dịch vụ · Night Audit · Nguồn khách.
// Dựng bằng `g-tabs headerOnly` của lõi (mẫu `features/main/stock/parts/stock-tabs`); bấm tab ⇒ điều hướng dưới vai trò đang dùng (`/manage/<vai trò>/…`). M8 (F-15-11) KHÔNG dựng (A-124 mục 1).

import { ChangeDetectionStrategy, Component, Input, inject } from '@angular/core';
import { Router } from '@angular/router';
import { TranslateService } from '@ngx-translate/core';
import { RoleContextService } from '@core/services/role-context.service';
import { GTabsComponent, GTabDef } from '@ui/tabs/g-tabs.component';
import { REVENUE_REPORT_KIND, RevenueReportKind } from '../revenue-report.model';

/** Một tab: báo cáo, khoá i18n, biểu tượng, các đoạn route dưới `/manage/<vai trò>/`. */
interface RevenueReportTab { kind: RevenueReportKind; key: string; icon: string; path: string[]; }

/** Sáu báo cáo theo thứ tự menu SRS (F-15-01, 02, 03, 04, 08, 13). */
export const REVENUE_REPORT_TABS: readonly RevenueReportTab[] = [
  { kind: REVENUE_REPORT_KIND.Occupancy, key: 'revenue-report.tabs.occupancy', icon: 'hotel', path: ['revenue-report'] },
  { kind: REVENUE_REPORT_KIND.Adr, key: 'revenue-report.tabs.adr', icon: 'sell', path: ['revenue-report', 'adr'] },
  { kind: REVENUE_REPORT_KIND.Revpar, key: 'revenue-report.tabs.revpar', icon: 'trending_up', path: ['revenue-report', 'revpar'] },
  { kind: REVENUE_REPORT_KIND.ServiceRevenue, key: 'revenue-report.tabs.serviceRevenue', icon: 'room_service', path: ['revenue-report', 'service-revenue'] },
  { kind: REVENUE_REPORT_KIND.NightAudit, key: 'revenue-report.tabs.nightAudit', icon: 'nights_stay', path: ['revenue-report', 'night-audit'] },
  { kind: REVENUE_REPORT_KIND.RevenueBySource, key: 'revenue-report.tabs.revenueBySource', icon: 'groups', path: ['revenue-report', 'source'] },
];

@Component({
  selector: 'app-revenue-report-tabs',
  standalone: true,
  imports: [GTabsComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  template: `<g-tabs variant="pill" headerOnly [tabs]="tabs" [selectedIndex]="index" (selectedIndexChange)="go($event)" />`,
})
export class RevenueReportTabsComponent {
  /** Báo cáo đang mở. */
  @Input({ required: true }) kind: RevenueReportKind = REVENUE_REPORT_KIND.Occupancy;

  private readonly router = inject(Router);
  private readonly roleContext = inject(RoleContextService);
  private readonly translate = inject(TranslateService);

  /** Nhãn tab đã dịch. */
  get tabs(): GTabDef[] { return REVENUE_REPORT_TABS.map((t) => ({ id: t.path.join('/'), label: this.translate.instant(t.key), icon: t.icon })); }

  /** Vị trí tab đang sáng. */
  get index(): number { return Math.max(0, REVENUE_REPORT_TABS.findIndex((t) => t.kind === this.kind)); }

  /** Bấm tab khác báo cáo đang mở ⇒ sang route của báo cáo đó. */
  go(index: number): void {
    const tab = REVENUE_REPORT_TABS[index];
    if (tab && index !== this.index) void this.router.navigate(['/manage', this.roleContext.currentRoleCodePath, ...tab.path]);
  }
}
