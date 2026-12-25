// parts/revenue-report-tabs.component.ts — THANH CHỌN BÁO CÁO của module Báo cáo doanh thu (screens.yaml: MỘT mục menu «Báo cáo ▸ Doanh thu», bảy trang chọn trên đầu trang).
// Mỗi báo cáo là MỘT route con dưới `revenue-report` (RouterLink của adm.RoleController RevenueReport — script sso-110): Công suất (`revenue-report`) · ADR · RevPAR · Nhóm dịch vụ · Night Audit · Nguồn khách.
// Dựng bằng `g-tabs headerOnly` của lõi (mẫu `features/main/stock/parts/stock-tabs`); bấm tab ⇒ điều hướng dưới vai trò đang dùng (`/manage/<vai trò>/…`).
// Tab «Đối chiếu hoá đơn» (F-15-11) chỉ hiện khi vai trò có quyền RevenueReport/Reconciliation (quyền riêng — khác quyền xem sáu báo cáo).

import { ChangeDetectionStrategy, Component, Input, inject } from '@angular/core';
import { Router } from '@angular/router';
import { TranslateService } from '@ngx-translate/core';
import { CheckRolesDirective } from '@core/services/app.check-role';
import { RoleContextService } from '@core/services/role-context.service';
import { roleKeyOf } from '@ui/base/object-history';
import { GTabsComponent, GTabDef } from '@ui/tabs/g-tabs.component';
import { REVENUE_REPORT_KIND, REVENUE_REPORT_RECONCILIATION, RevenueReportPageKind } from '../revenue-report.model';

/** Một tab: báo cáo, khoá i18n, biểu tượng, các đoạn route dưới `/manage/<vai trò>/`; `action` = tab chỉ hiện khi vai trò có hành động đó. */
interface RevenueReportTab { kind: RevenueReportPageKind; key: string; icon: string; path: string[]; action?: string; }

/** Bảy trang theo thứ tự menu SRS (F-15-01, 02, 03, 04, 08, 11, 13). */
export const REVENUE_REPORT_TABS: readonly RevenueReportTab[] = [
  { kind: REVENUE_REPORT_KIND.Occupancy, key: 'revenue-report.tabs.occupancy', icon: 'hotel', path: ['revenue-report'] },
  { kind: REVENUE_REPORT_KIND.Adr, key: 'revenue-report.tabs.adr', icon: 'sell', path: ['revenue-report', 'adr'] },
  { kind: REVENUE_REPORT_KIND.Revpar, key: 'revenue-report.tabs.revpar', icon: 'trending_up', path: ['revenue-report', 'revpar'] },
  { kind: REVENUE_REPORT_KIND.ServiceRevenue, key: 'revenue-report.tabs.serviceRevenue', icon: 'room_service', path: ['revenue-report', 'service-revenue'] },
  { kind: REVENUE_REPORT_KIND.NightAudit, key: 'revenue-report.tabs.nightAudit', icon: 'nights_stay', path: ['revenue-report', 'night-audit'] },
  { kind: REVENUE_REPORT_RECONCILIATION, key: 'revenue-report.tabs.reconciliation', icon: 'receipt_long', path: ['revenue-report', 'reconciliation'], action: 'Reconciliation' },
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
  @Input({ required: true }) kind: RevenueReportPageKind = REVENUE_REPORT_KIND.Occupancy;

  private readonly router = inject(Router);
  private readonly roleContext = inject(RoleContextService);
  private readonly translate = inject(TranslateService);

  /** Tab của vai trò đang dùng (tab của trang đang mở luôn hiện). */
  private get visible(): RevenueReportTab[] { return REVENUE_REPORT_TABS.filter((t) => !t.action || t.kind === this.kind || this.allowed(t.action)); }

  /** Vai trò có hành động của controller RevenueReport — FAIL-CLOSED: danh mục quyền chưa khai hành động ⇒ không. */
  private allowed(action: string): boolean {
    const key = roleKeyOf(this.roleContext, 'RevenueReport', action);
    return !!key && CheckRolesDirective.allowed(key, this.roleContext.allowActions);
  }

  /** Nhãn tab đã dịch. */
  get tabs(): GTabDef[] { return this.visible.map((t) => ({ id: t.path.join('/'), label: this.translate.instant(t.key), icon: t.icon })); }

  /** Vị trí tab đang sáng. */
  get index(): number { return Math.max(0, this.visible.findIndex((t) => t.kind === this.kind)); }

  /** Bấm tab khác báo cáo đang mở ⇒ sang route của báo cáo đó. */
  go(index: number): void {
    const tab = this.visible[index];
    if (tab && index !== this.index) void this.router.navigate(['/manage', this.roleContext.currentRoleCodePath, ...tab.path]);
  }
}
