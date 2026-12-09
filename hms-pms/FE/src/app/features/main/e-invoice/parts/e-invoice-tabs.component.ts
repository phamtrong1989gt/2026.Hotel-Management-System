// parts/e-invoice-tabs.component.ts — HÀNG TAB CHUNG của module Hoá đơn điện tử (screens.yaml: M1 / M2 / M6 / M8 là tab của trang; M3 «Lập hoá đơn» là trang chọn bill).
// Mỗi tab là MỘT route dưới `e-invoice` (một controller EInvoice — sso-118). Dựng bằng `g-tabs headerOnly` của lõi (cùng khuôn declaration-tabs); bấm tab ⇒ điều hướng dưới vai trò đang dùng.

import { ChangeDetectionStrategy, Component, Input, inject } from '@angular/core';
import { Router } from '@angular/router';
import { TranslateService } from '@ngx-translate/core';
import { RoleContextService } from '@core/services/role-context.service';
import { GTabsComponent, GTabDef } from '@ui/tabs/g-tabs.component';

/** Màn đang mở. */
export type EInvoicePage = 'drafts' | 'uninvoiced' | 'create' | 'sign' | 'issued';

/** Các tab: khoá i18n, biểu tượng, đoạn route dưới `/manage/<vai trò>/`. */
export const EINVOICE_TABS: readonly { page: EInvoicePage; key: string; icon: string; path: string[] }[] = [
  { page: 'drafts', key: 'e-invoice.tabs.drafts', icon: 'edit_note', path: ['e-invoice'] },
  { page: 'uninvoiced', key: 'e-invoice.tabs.uninvoiced', icon: 'receipt', path: ['e-invoice', 'uninvoiced'] },
  { page: 'create', key: 'e-invoice.tabs.create', icon: 'post_add', path: ['e-invoice', 'bills'] },
  { page: 'sign', key: 'e-invoice.tabs.sign', icon: 'draw', path: ['e-invoice', 'sign'] },
  { page: 'issued', key: 'e-invoice.tabs.issued', icon: 'task', path: ['e-invoice', 'issued'] },
];

@Component({
  selector: 'app-e-invoice-tabs',
  standalone: true,
  imports: [GTabsComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  template: `<g-tabs variant="pill" headerOnly [tabs]="tabs" [selectedIndex]="index" (selectedIndexChange)="go($event)" />`,
})
export class EInvoiceTabsComponent {
  /** Màn đang mở. */
  @Input({ required: true }) page: EInvoicePage = 'drafts';

  private readonly router = inject(Router);
  private readonly roleContext = inject(RoleContextService);
  private readonly translate = inject(TranslateService);

  /** Nhãn tab đã dịch. */
  get tabs(): GTabDef[] { return EINVOICE_TABS.map((t) => ({ id: t.path.join('/'), label: this.translate.instant(t.key), icon: t.icon })); }

  /** Vị trí tab đang sáng. */
  get index(): number { return Math.max(0, EINVOICE_TABS.findIndex((t) => t.page === this.page)); }

  /** Bấm tab khác màn đang mở ⇒ sang màn đó. */
  go(index: number): void {
    const tab = EINVOICE_TABS[index];
    if (tab && index !== this.index) void this.router.navigate(['/manage', this.roleContext.currentRoleCodePath, ...tab.path]);
  }
}
