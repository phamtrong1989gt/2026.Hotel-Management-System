// shift.component.ts — trang «Ca làm việc» (route `shift` = RouterLink của adm.RoleController Shift, script sso-094): MỘT trang ba tab theo bản mẫu đã duyệt (`_contracts/modules/Shift/ui-design.md`).
// Hàng tab thay tiêu đề (U21): «Ca của tôi» (mặc định) · «Tất cả ca» (M12 / M14) · «Chờ duyệt (n)» (M8). Tab theo `?view=`; `?shiftId=` (FixLink của Đóng ngày) mở «Tất cả ca» lọc đúng ca đó. Route cũ `shift/close-requests` chuyển hướng sang tab.
// «Ca của tôi» sống suốt khi chuyển tab (chỉ ẩn) để số đã xem và ô đang gõ không mất; hai lưới dựng lại khi vào tab (mỗi lưới tự đọc tham số trên địa chỉ).
// Kế thừa BaseMainModuleComponent CHỈ để có roleKey / nút trang / hộp Tham số ca — KHÔNG lưới (isStaticData).
import { ChangeDetectionStrategy, Component, DestroyRef, Injector, OnInit, viewChild } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute } from '@angular/router';
import { Subscription } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GTabDef, GTabsComponent } from '@ui/tabs/g-tabs.component';
import { BaseMainModuleComponent, TableColumnConfig, pageBtn } from '@ui/base/base-main-module.component';
import type { ContextChange } from '@core/services/role-context.service';
import { SHIFT_REQUEST_STATUS, SHIFT_ROLE_ACTIONS, ShiftDTO } from './shift.model';
import { ShiftService } from './shift.service';
import { ShiftView, failClosedRoleKeys, shiftViewOf } from './shift.util';
import { ShiftMineComponent } from './mine/shift-mine.component';
import { ShiftListComponent } from './list/shift-list.component';
import { ShiftCloseRequestComponent } from './close-request/shift-close-request.component';
import { ShiftSettingFormComponent } from './setting/shift-setting-form.component';

@Component({
  selector: 'app-shift',
  templateUrl: './shift.component.html',
  styleUrl: './shift.component.scss',
  imports: [SharedModule, GTabsComponent, ShiftMineComponent, ShiftListComponent, ShiftCloseRequestComponent],
  providers: [ShiftService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class ShiftComponent extends BaseMainModuleComponent<ShiftDTO, ShiftService> implements OnInit {
  override moduleName = 'Shift';                    // = id adm.RoleController đăng ký ở SSO (script sso-094)
  override tableColumnSettingKey = this.moduleName;
  override modulePrefix = 'shift';                  // kebab = khoá i18n gốc = tên thư mục
  override columnConfigs: TableColumnConfig[] = [];
  override isChangeUrl = false;
  override isPathToParrams = false;
  override isStaticData = true;

  view: ShiftView = 'mine';
  /** Đã vào «Ca của tôi» ít nhất một lần ⇒ giữ thành phần đó (ẩn khi sang tab khác). */
  mineOpened = false;
  /** Số yêu cầu đóng ca đang chờ, hiện trên tab «Chờ duyệt». */
  pendingCount = 0;
  tabs: GTabDef[] = [];

  private readonly mine = viewChild(ShiftMineComponent);
  private countSubscription?: Subscription;

  /** Gắn service vào lớp nền (quyền, hộp thoại). */
  constructor(injector: Injector) {
    super(injector, ShiftService);
  }

  /** Nạp khoá quyền rồi áp FAIL-CLOSED cho hành động chưa đăng ký ở SSO (nút ẩn). */
  override initGetRoleKey() {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    failClosedRoleKeys(this.roleKey, declared, SHIFT_ROLE_ACTIONS);
  }

  /** Dựng hàng tab, theo dõi `?view=` / `?shiftId=` và đếm yêu cầu đang chờ. */
  override ngOnInit() {
    super.ngOnInit();
    this.buildTabs();
    this.injector.get(ActivatedRoute).queryParamMap.pipe(takeUntilDestroyed(this.injector.get(DestroyRef)))
      .subscribe((query) => this.show(shiftViewOf(query.get('view'), query.get('shiftId'))));
    this.loadPendingCount();
  }

  /** Các tab theo quyền: không có quyền xem yêu cầu đóng ca ⇒ không có tab «Chờ duyệt». */
  private get views(): ShiftView[] {
    return this.hasRole(this.roleKey.Index) ? ['mine', 'list', 'requests'] : ['mine'];
  }

  /** Dựng lại hàng tab (nhãn, biểu tượng, số chờ duyệt). */
  private buildTabs(): void {
    const all: Record<ShiftView, GTabDef> = {
      mine: { id: 'mine', label: this.translate.instant('shift.mine'), icon: 'person' },
      list: { id: 'list', label: this.translate.instant('shift.tabAll'), icon: 'view_list' },
      requests: { id: 'requests', label: this.translate.instant('shift.tabRequests'), icon: 'fact_check', badge: this.pendingCount },
    };
    this.tabs = this.views.map((view) => all[view]);
  }

  /** Vị trí của tab đang xem trong hàng tab. */
  get tabIndex(): number { return Math.max(0, this.views.indexOf(this.view)); }

  /** Bấm tab: đổi `?view=` (bỏ tham số của tab cũ). */
  selectTab(index: number): void {
    const view = this.views[index];
    if (view) this.selectView(view);
  }

  /** Chuyển sang một tab bằng địa chỉ (trang theo dõi `?view=` rồi mới đổi nội dung). */
  selectView(view: ShiftView): void {
    if (view === this.view) return;
    void this.router.navigate([], { relativeTo: this.injector.get(ActivatedRoute), queryParams: { view } });
  }

  /** Hiện tab: «Ca của tôi» quay lại thì nạp lại (giữ nội dung đang có); số trên «Chờ duyệt» đếm lại mỗi lần đổi tab. */
  private show(view: ShiftView): void {
    const next = this.views.includes(view) ? view : 'mine';
    const changed = next !== this.view;
    this.view = next;
    if (next === 'mine') {
      if (!this.mineOpened) this.mineOpened = true;
      else if (changed && !this.mine()?.busy) this.mine()?.load();
    }
    if (changed) this.loadPendingCount();
    this.cdr.markForCheck();
  }

  /** Đếm yêu cầu đang chờ bằng chính API tìm yêu cầu (lấy tổng, một dòng); lỗi thì giữ số cũ. Không có quyền xem ⇒ không gọi. */
  loadPendingCount(): void {
    if (!this.hasRole(this.roleKey.Index)) return;
    this.countSubscription?.unsubscribe();
    this.countSubscription = this.service.searchCloseRequests({ status: SHIFT_REQUEST_STATUS.Pending, pageIndex: 1, pageSize: 1 }).subscribe({
      next: (res) => {
        if (!this.responseAdapter.mutation(res).ok) return;
        this.pendingCount = this.responseAdapter.paged(res).total;
        this.buildTabs();
        this.cdr.markForCheck();
      },
      error: () => { /* interceptor đã báo; số trên tab giữ nguyên */ },
    });
  }

  /** Đổi tài khoản: bỏ số của ngữ cảnh cũ rồi đếm lại (từng tab tự nạp lại). */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind !== 'account') return;
    this.pendingCount = 0;
    this.buildTabs();
    this.loadPendingCount();
  }

  readonly roleCheck = (role?: string | number): boolean => this.hasRole(role);

  /** Nút cùng hàng với tab: «Làm mới» chỉ ở «Ca của tôi» (hai lưới đã có nút nạp ở đầu cột), «Tham số ca». */
  get pageActions() {
    const refresh = pageBtn('refresh', this.translate.instant('shift.refresh'), () => this.refreshMine(), { role: this.roleKey.Index, out: true, readSafe: true });
    return [
      ...(this.view === 'mine' ? [refresh] : []),
      pageBtn('tune', this.translate.instant('shift.settingButton'), () => this.openSetting(), { role: this.roleKey.Index, out: true }),
      this.baseHelpAction,
    ];
  }

  /** Nạp lại «Ca của tôi» và số chờ duyệt. */
  refreshMine(): void {
    this.mine()?.refresh();
    this.loadPendingCount();
  }

  /** Mở hộp tham số kiểm soát ca; lưu xong thì «Ca của tôi» nạp lại (két chung, số giờ, số lần đếm lại có thể đã đổi). */
  openSetting(): void {
    this.dialog.open(ShiftSettingFormComponent, {
      data: { dto: null, modulePrefix: this.modulePrefix, moduleName: this.moduleName, roleKey: this.roleKey }, autoFocus: false, disableClose: true, panelClass: ['dialog-lg'],
    }).afterClosed().subscribe((saved) => { if (saved && this.view === 'mine') this.mine()?.load(); });
  }
}
