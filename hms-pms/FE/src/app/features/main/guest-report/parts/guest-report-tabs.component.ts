// parts/guest-report-tabs.component.ts — THANH CHỌN BÁO CÁO của module Báo cáo khách (screens.yaml: MỘT mục menu «Báo cáo ▸ Khách», sáu báo cáo chọn trên đầu trang — DEV CHỐT 8).
// Mỗi báo cáo là MỘT route con dưới `guest-report` (RouterLink của adm.RoleController GuestReport — script sso-114): Khách theo quốc tịch (`guest-report`) · Huỷ và NoShow · Số đêm ·
// Dịch vụ sử dụng · Thanh toán của khách · Theo đơn. Dựng bằng `g-tabs headerOnly` của lõi (cùng cách #46 / #47); bấm tab ⇒ điều hướng dưới vai trò đang dùng (`/manage/<vai trò>/…`).

import { ChangeDetectionStrategy, Component, Input, inject } from '@angular/core';
import { Router } from '@angular/router';
import { TranslateService } from '@ngx-translate/core';
import { RoleContextService } from '@core/services/role-context.service';
import { GTabsComponent, GTabDef } from '@ui/tabs/g-tabs.component';
import { GUEST_REPORT_KIND, GuestReportKind } from '../guest-report.model';

/** Một tab: báo cáo, khoá i18n, biểu tượng, các đoạn route dưới `/manage/<vai trò>/`. */
interface GuestReportTab { kind: GuestReportKind; key: string; icon: string; path: string[]; }

/** Sáu báo cáo theo thứ tự screens.yaml (F-15-14 … F-15-19). */
export const GUEST_REPORT_TABS: readonly GuestReportTab[] = [
  { kind: GUEST_REPORT_KIND.GuestsByNationality, key: 'guest-report.tabs.guests', icon: 'public', path: ['guest-report'] },
  { kind: GUEST_REPORT_KIND.CancelNoShow, key: 'guest-report.tabs.cancel', icon: 'event_busy', path: ['guest-report', 'cancel-no-show'] },
  { kind: GUEST_REPORT_KIND.StayLength, key: 'guest-report.tabs.stay', icon: 'bedtime', path: ['guest-report', 'stay-length'] },
  { kind: GUEST_REPORT_KIND.ServiceUsage, key: 'guest-report.tabs.usage', icon: 'room_service', path: ['guest-report', 'service-usage'] },
  { kind: GUEST_REPORT_KIND.GuestPayments, key: 'guest-report.tabs.payments', icon: 'payments', path: ['guest-report', 'payments'] },
  { kind: GUEST_REPORT_KIND.Orders, key: 'guest-report.tabs.orders', icon: 'receipt_long', path: ['guest-report', 'orders'] },
];

@Component({
  selector: 'app-guest-report-tabs',
  standalone: true,
  imports: [GTabsComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  template: `<g-tabs variant="pill" headerOnly [tabs]="tabs" [selectedIndex]="index" (selectedIndexChange)="go($event)" />`,
})
export class GuestReportTabsComponent {
  /** Báo cáo đang mở. */
  @Input({ required: true }) kind: GuestReportKind = GUEST_REPORT_KIND.GuestsByNationality;

  private readonly router = inject(Router);
  private readonly roleContext = inject(RoleContextService);
  private readonly translate = inject(TranslateService);

  /** Nhãn tab đã dịch. */
  get tabs(): GTabDef[] { return GUEST_REPORT_TABS.map((t) => ({ id: t.path.join('/'), label: this.translate.instant(t.key), icon: t.icon })); }

  /** Vị trí tab đang sáng. */
  get index(): number { return Math.max(0, GUEST_REPORT_TABS.findIndex((t) => t.kind === this.kind)); }

  /** Bấm tab khác báo cáo đang mở ⇒ sang route của báo cáo đó. */
  go(index: number): void {
    const tab = GUEST_REPORT_TABS[index];
    if (tab && index !== this.index) void this.router.navigate(['/manage', this.roleContext.currentRoleCodePath, ...tab.path]);
  }
}
