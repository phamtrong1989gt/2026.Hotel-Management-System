// parts/stock-tabs.component.ts — HÀNG TAB CHUNG của module Kho (UI-12-01-1): «Tồn kho» (M1, route `stock`) · «Phiếu nhập» (màn đứng riêng, route `stock-receipt`, ngay sau «Tồn kho») · «Sổ biến động» (M2, `stock/movement`) · «Chuyển kho» (màn của #40, route `stock-transfer`) · «Đối soát kho» (M5 | M7);
// trang «Đối soát kho» có thêm hàng tab con «Dòng kho tự sinh» (M5, `stock/reconciliation`) · «Kiểm toàn vẹn kho» (M7, `stock/integrity`) — UI-12-05-1. Mỗi tab là MỘT route (màn danh sách riêng).
// Dựng bằng `g-tabs headerOnly` của lõi (chỉ phần đầu tab); bấm tab ⇒ điều hướng dưới vai trò đang dùng (`/manage/<vai trò>/…`). Tab của #39 (Phiếu kiểm kê) chưa có màn ⇒ chưa đưa vào (GAP, ui-debt.md).

import { ChangeDetectionStrategy, Component, Input, inject } from '@angular/core';
import { Router } from '@angular/router';
import { TranslateService } from '@ngx-translate/core';
import { RoleContextService } from '@core/services/role-context.service';
import { GTabsComponent, GTabDef } from '@ui/tabs/g-tabs.component';

/** Màn đang mở của module Kho. */
export type StockPage = 'inventory' | 'receipt' | 'movement' | 'transfer' | 'reconciliation' | 'integrity';

/** Một tab: khoá i18n, biểu tượng, các đoạn route dưới `/manage/<vai trò>/`. */
interface StockTab { key: string; icon: string; path: string[]; }

/** Hàng tab chính (UI-12-01-1). */
export const STOCK_MAIN_TABS: readonly StockTab[] = [
  { key: 'stock.tabs.inventory', icon: 'inventory', path: ['stock'] },
  { key: 'stock.tabs.receipt', icon: 'post_add', path: ['stock-receipt'] },
  { key: 'stock.tabs.movement', icon: 'receipt_long', path: ['stock', 'movement'] },
  { key: 'stock.tabs.transfer', icon: 'swap_horiz', path: ['stock-transfer'] },
  { key: 'stock.tabs.reconciliation', icon: 'fact_check', path: ['stock', 'reconciliation'] },
];

/** Hàng tab con của trang «Đối soát kho» (UI-12-05-1). */
export const STOCK_RECONCILIATION_TABS: readonly StockTab[] = [
  { key: 'stock.tabs.autoLines', icon: 'sync_alt', path: ['stock', 'reconciliation'] },
  { key: 'stock.tabs.integrity', icon: 'rule', path: ['stock', 'integrity'] },
];

/** Vị trí tab chính của một màn (M5 / M7 cùng tab «Đối soát kho»). */
export function mainTabIndex(page: StockPage): number {
  return page === 'inventory' ? 0 : page === 'receipt' ? 1 : page === 'movement' ? 2 : page === 'transfer' ? 3 : 4;
}

@Component({
  selector: 'app-stock-tabs',
  standalone: true,
  imports: [GTabsComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  host: { class: 'g-stack g-stack--xs g-mb-2' },   // dải tab không dính hàng lọc / bảng bên dưới (2026-12-11)
  template: `
    <g-tabs variant="pill" headerOnly [tabs]="mainTabs" [selectedIndex]="mainIndex" (selectedIndexChange)="goMain($event)" />
    @if (page === 'reconciliation' || page === 'integrity') {
      <g-tabs variant="underline" headerOnly [tabs]="subTabs" [selectedIndex]="page === 'integrity' ? 1 : 0" (selectedIndexChange)="goSub($event)" />
    }
  `,
})
export class StockTabsComponent {
  /** Màn đang mở. */
  @Input({ required: true }) page: StockPage = 'inventory';

  private readonly router = inject(Router);
  private readonly roleContext = inject(RoleContextService);
  private readonly translate = inject(TranslateService);

  /** Nhãn tab chính đã dịch. */
  get mainTabs(): GTabDef[] { return STOCK_MAIN_TABS.map((t) => ({ id: t.path.join('/'), label: this.translate.instant(t.key), icon: t.icon })); }

  /** Nhãn tab con đã dịch. */
  get subTabs(): GTabDef[] { return STOCK_RECONCILIATION_TABS.map((t) => ({ id: t.path.join('/'), label: this.translate.instant(t.key), icon: t.icon })); }

  /** Vị trí tab chính đang sáng. */
  get mainIndex(): number { return mainTabIndex(this.page); }

  /** Bấm tab chính khác màn đang mở ⇒ sang màn đó. */
  goMain(index: number): void {
    if (index !== this.mainIndex) this.go(STOCK_MAIN_TABS[index]?.path);
  }

  /** Bấm tab con khác màn đang mở ⇒ sang màn đó. */
  goSub(index: number): void {
    const current = this.page === 'integrity' ? 1 : 0;
    if (index !== current) this.go(STOCK_RECONCILIATION_TABS[index]?.path);
  }

  /** Điều hướng dưới vai trò đang dùng. */
  private go(path: string[] | undefined): void {
    if (path) void this.router.navigate(['/manage', this.roleContext.currentRoleCodePath, ...path]);
  }
}
