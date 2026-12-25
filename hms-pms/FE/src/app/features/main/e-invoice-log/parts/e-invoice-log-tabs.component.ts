// parts/e-invoice-log-tabs.component.ts — HÀNG TAB của «Tra cứu hoá đơn điện tử» (U21; screens.yaml: M1 / M3 / M5 là tab của trang — UI-09-06-1).
// Mỗi tab MỘT route dưới `e-invoice-log` (một controller EInvoiceLog — sso-119). Dựng bằng `g-tabs headerOnly` của lõi (cùng khuôn e-invoice-tabs).

import { ChangeDetectionStrategy, Component, Input, inject } from '@angular/core';
import { Router } from '@angular/router';
import { TranslateService } from '@ngx-translate/core';
import { RoleContextService } from '@core/services/role-context.service';
import { GTabsComponent, GTabDef } from '@ui/tabs/g-tabs.component';
import { visibleTabPages } from '../e-invoice-log.util';

/** Tab đang mở. */
export type EInvoiceLogPage = 'invoices' | 'logs' | 'locks';

/** Các tab: khoá i18n, biểu tượng, đoạn route dưới `/manage/<vai trò>/`. */
export const EINVOICE_LOG_TABS: readonly { page: EInvoiceLogPage; key: string; icon: string; path: string[] }[] = [
  { page: 'invoices', key: 'e-invoice-log.tabs.invoices', icon: 'receipt_long', path: ['e-invoice-log'] },
  { page: 'logs', key: 'e-invoice-log.tabs.logs', icon: 'history_edu', path: ['e-invoice-log', 'logs'] },
  { page: 'locks', key: 'e-invoice-log.tabs.locks', icon: 'lock', path: ['e-invoice-log', 'locks'] },
];

@Component({
  selector: 'app-e-invoice-log-tabs',
  standalone: true,
  imports: [GTabsComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  host: { class: 'g-stack g-stack--xs g-mb-2' },   // dải tab không dính hàng lọc / bảng bên dưới (2026-12-11)
  template: `<g-tabs variant="pill" headerOnly [tabs]="tabs" [selectedIndex]="index" (selectedIndexChange)="go($event)" />`,
})
export class EInvoiceLogTabsComponent {
  /** Tab đang mở. */
  @Input({ required: true }) page: EInvoiceLogPage = 'invoices';

  /** Quyền xem từng tab (fail-closed — trang truyền từ roleKey; thiếu quyền LogIndex / Locks ⇒ ẩn tab). */
  @Input() can: { index: boolean; logs: boolean; locks: boolean } = { index: false, logs: false, locks: false };

  private readonly router = inject(Router);
  private readonly roleContext = inject(RoleContextService);
  private readonly translate = inject(TranslateService);

  /** Nhãn tab đã dịch. */
  get tabs(): GTabDef[] { return this.shown.map((t) => ({ id: t.path.join('/'), label: this.translate.instant(t.key), icon: t.icon })); }

  /** Tab được hiện (tab đang mở luôn hiện để hàng tab không rỗng). */
  get shown() {
    const pages = visibleTabPages(this.can);
    return EINVOICE_LOG_TABS.filter((t) => t.page === this.page || pages.includes(t.page));
  }

  /** Vị trí tab đang sáng. */
  get index(): number { return Math.max(0, this.shown.findIndex((t) => t.page === this.page)); }

  /** Bấm tab khác tab đang mở ⇒ sang tab đó. */
  go(index: number): void {
    const tab = this.shown[index];
    if (tab && index !== this.index) void this.router.navigate(['/manage', this.roleContext.currentRoleCodePath, ...tab.path]);
  }
}
