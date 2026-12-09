// parts/declaration-tabs.component.ts — HÀNG TAB CHUNG của module Khai báo lưu trú (UI-07-01-1, UI-07-06-1, UI-07-07-11): Danh sách khách (M1) · Xuất file (M4) · Xác nhận và lỗi (M7) ·
// Nhắc quá hạn (M12) · Dữ liệu cá nhân (M13…M15) · Khách lưu trú giao công an (M16). Mỗi tab là MỘT route dưới `declaration` (một controller, quyền Index / Detail / … — sso-108).
// Tab «Xuất file» có hàng tab con «Hồ sơ đủ điều kiện xuất» / «Lô đã xuất» (UI-07-02-1: hai lưới một màn ⇒ hai route, GAP khung — ui-debt.md); tab «Dữ liệu cá nhân» có ba tab con.
// Dựng bằng `g-tabs headerOnly` của lõi (cùng khuôn `stock/parts/stock-tabs.component.ts`); bấm tab ⇒ điều hướng dưới vai trò đang dùng (`/manage/<vai trò>/…`).

import { ChangeDetectionStrategy, Component, Input, inject } from '@angular/core';
import { Router } from '@angular/router';
import { TranslateService } from '@ngx-translate/core';
import { RoleContextService } from '@core/services/role-context.service';
import { GTabsComponent, GTabDef } from '@ui/tabs/g-tabs.component';

/** Màn đang mở của module. */
export type DeclarationPage = 'list' | 'export' | 'exportBatches' | 'process' | 'overdue' | 'personalCleared' | 'personalPending' | 'personalExpired' | 'guestList';

/** Một tab: khoá i18n, biểu tượng, các đoạn route dưới `/manage/<vai trò>/`. */
interface DeclarationTab { key: string; icon: string; path: string[]; }

/** Hàng tab chính. */
export const DECLARATION_MAIN_TABS: readonly DeclarationTab[] = [
  { key: 'declaration.tabs.list', icon: 'badge', path: ['declaration'] },
  { key: 'declaration.tabs.export', icon: 'file_download', path: ['declaration', 'export'] },
  { key: 'declaration.tabs.process', icon: 'fact_check', path: ['declaration', 'process'] },
  { key: 'declaration.tabs.overdue', icon: 'alarm', path: ['declaration', 'overdue'] },
  { key: 'declaration.tabs.personal', icon: 'privacy_tip', path: ['declaration', 'personal-data'] },
  { key: 'declaration.tabs.guestList', icon: 'list_alt', path: ['declaration', 'guest-list'] },
];

/** Tab con của «Xuất file» (UI-07-02-1). */
export const DECLARATION_EXPORT_TABS: readonly DeclarationTab[] = [
  { key: 'declaration.tabs.exportRecords', icon: 'checklist', path: ['declaration', 'export'] },
  { key: 'declaration.tabs.exportBatches', icon: 'inventory_2', path: ['declaration', 'export', 'batches'] },
];

/** Tab con của «Dữ liệu cá nhân» (UI-07-06-1). */
export const DECLARATION_PERSONAL_TABS: readonly DeclarationTab[] = [
  { key: 'declaration.tabs.personalCleared', icon: 'cleaning_services', path: ['declaration', 'personal-data'] },
  { key: 'declaration.tabs.personalPending', icon: 'pending_actions', path: ['declaration', 'personal-data', 'pending'] },
  { key: 'declaration.tabs.personalExpired', icon: 'event_busy', path: ['declaration', 'personal-data', 'expired'] },
];

/** Vị trí tab chính của một màn. */
export function declarationMainIndex(page: DeclarationPage): number {
  switch (page) {
    case 'list': return 0;
    case 'export': case 'exportBatches': return 1;
    case 'process': return 2;
    case 'overdue': return 3;
    case 'guestList': return 5;
    default: return 4;
  }
}

/** Hàng tab con của màn (rỗng nếu tab chính không có tab con) và vị trí đang sáng. */
export function declarationSubTabs(page: DeclarationPage): { tabs: readonly DeclarationTab[]; index: number } {
  if (page === 'export' || page === 'exportBatches') return { tabs: DECLARATION_EXPORT_TABS, index: page === 'exportBatches' ? 1 : 0 };
  if (page === 'personalCleared' || page === 'personalPending' || page === 'personalExpired') {
    return { tabs: DECLARATION_PERSONAL_TABS, index: page === 'personalCleared' ? 0 : page === 'personalPending' ? 1 : 2 };
  }
  return { tabs: [], index: 0 };
}

@Component({
  selector: 'app-declaration-tabs',
  standalone: true,
  imports: [GTabsComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  template: `
    <g-tabs variant="pill" headerOnly [tabs]="mainTabs" [selectedIndex]="mainIndex" (selectedIndexChange)="goMain($event)" />
    @if (subTabs.length) {
      <g-tabs variant="underline" headerOnly [tabs]="subTabs" [selectedIndex]="subIndex" (selectedIndexChange)="goSub($event)" />
    }
  `,
})
export class DeclarationTabsComponent {
  /** Màn đang mở. */
  @Input({ required: true }) page: DeclarationPage = 'list';

  private readonly router = inject(Router);
  private readonly roleContext = inject(RoleContextService);
  private readonly translate = inject(TranslateService);

  /** Nhãn tab chính đã dịch. */
  get mainTabs(): GTabDef[] { return DECLARATION_MAIN_TABS.map((t) => ({ id: t.path.join('/'), label: this.translate.instant(t.key), icon: t.icon })); }

  /** Nhãn tab con đã dịch (rỗng khi tab chính không có tab con). */
  get subTabs(): GTabDef[] { return declarationSubTabs(this.page).tabs.map((t) => ({ id: t.path.join('/'), label: this.translate.instant(t.key), icon: t.icon })); }

  /** Vị trí tab chính đang sáng. */
  get mainIndex(): number { return declarationMainIndex(this.page); }

  /** Vị trí tab con đang sáng. */
  get subIndex(): number { return declarationSubTabs(this.page).index; }

  /** Bấm tab chính khác màn đang mở ⇒ sang màn đó. */
  goMain(index: number): void {
    if (index !== this.mainIndex) this.go(DECLARATION_MAIN_TABS[index]?.path);
  }

  /** Bấm tab con khác màn đang mở ⇒ sang màn đó. */
  goSub(index: number): void {
    const sub = declarationSubTabs(this.page);
    if (index !== sub.index) this.go(sub.tabs[index]?.path);
  }

  /** Điều hướng dưới vai trò đang dùng. */
  private go(path: string[] | undefined): void {
    if (path) void this.router.navigate(['/manage', this.roleContext.currentRoleCodePath, ...path]);
  }
}
