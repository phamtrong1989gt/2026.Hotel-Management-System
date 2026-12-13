// shift.component.ts — trang «Ca làm việc» (route `shift` = RouterLink của adm.RoleController Shift, script sso-094): nội dung trang = «Ca của tôi»; đầu trang = icon + tiêu đề + nút «Tra cứu ca», «Chờ duyệt (n)», «Tham số ca» (decisions #53).
// «Tra cứu ca» / «Chờ duyệt» mở HỘP chứa đúng danh sách (lookup/). Liên kết sâu `?view=list` · `?view=requests` · `?shiftId=` (FixLink của Đóng ngày; route cũ `shift/close-requests` chuyển về đây) mở đúng hộp; đóng hộp thì gỡ tham số khỏi địa chỉ.
// Kế thừa BaseMainModuleComponent CHỈ để có roleKey / nút trang / hộp — KHÔNG lưới (isStaticData).
import { ChangeDetectionStrategy, Component, DestroyRef, Injector, OnDestroy, OnInit, viewChild } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatDialogRef } from '@angular/material/dialog';
import { ActivatedRoute } from '@angular/router';
import { Subscription } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { BaseMainModuleComponent, TableColumnConfig, pageBtn } from '@ui/base/base-main-module.component';
import type { ContextChange } from '@core/services/role-context.service';
import { SHIFT_REQUEST_STATUS, SHIFT_ROLE_ACTIONS, ShiftDTO } from './shift.model';
import { ShiftService } from './shift.service';
import { ShiftView, failClosedRoleKeys, shiftIdOf, shiftViewOf } from './shift.util';
import { ShiftMineComponent } from './mine/shift-mine.component';
import { ShiftLookupDialogComponent } from './lookup/shift-lookup-dialog.component';
import { ShiftSettingFormComponent } from './setting/shift-setting-form.component';

@Component({
  selector: 'app-shift',
  templateUrl: './shift.component.html',
  imports: [SharedModule, ShiftMineComponent],
  providers: [ShiftService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class ShiftComponent extends BaseMainModuleComponent<ShiftDTO, ShiftService> implements OnInit, OnDestroy {
  override moduleName = 'Shift';                    // = id adm.RoleController đăng ký ở SSO (script sso-094)
  override tableColumnSettingKey = this.moduleName;
  override modulePrefix = 'shift';                  // kebab = khoá i18n gốc = tên thư mục
  override columnConfigs: TableColumnConfig[] = [];
  override isChangeUrl = false;
  override isPathToParrams = false;
  override isStaticData = true;

  /** Số yêu cầu đóng ca đang chờ, hiện trên nút «Chờ duyệt». */
  pendingCount = 0;

  private readonly mine = viewChild(ShiftMineComponent);
  private countSubscription?: Subscription;
  /** Hộp «Tra cứu ca» / «Chờ duyệt» đang mở. */
  private lookup?: MatDialogRef<ShiftLookupDialogComponent>;
  private destroyed = false;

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

  /** Theo dõi liên kết sâu `?view=` / `?shiftId=` và đếm yêu cầu đang chờ. */
  override ngOnInit() {
    super.ngOnInit();
    this.injector.get(ActivatedRoute).queryParamMap.pipe(takeUntilDestroyed(this.injector.get(DestroyRef)))
      .subscribe((query) => this.openFromAddress(shiftViewOf(query.get('view'), query.get('shiftId')), shiftIdOf(query.get('shiftId'))));
    this.loadPendingCount();
  }

  /** Rời trang: huỷ lượt đếm và đóng hộp đang mở (không đụng địa chỉ của trang mới). */
  ngOnDestroy(): void {
    this.destroyed = true;
    this.countSubscription?.unsubscribe();
    this.lookup?.close();
  }

  /** Địa chỉ mang liên kết sâu ⇒ mở đúng hộp; địa chỉ không còn tham số ⇒ đóng hộp đang mở. */
  private openFromAddress(view: ShiftView, shiftId: number | null): void {
    if (view === 'mine') this.lookup?.close();
    else this.openLookup(view, shiftId);
  }

  /** Mở hộp «Tra cứu ca» / «Chờ duyệt» (quyền Index — cùng quyền của danh sách); hộp đang mở thì thay. Đóng hộp ⇒ đếm lại số chờ duyệt, gỡ tham số khỏi địa chỉ; có thao tác ghi trong hộp ⇒ «Ca của tôi» đọc lại. */
  openLookup(view: Exclude<ShiftView, 'mine'>, shiftId: number | null = null): void {
    if (!this.hasRole(this.roleKey.Index)) return;
    let changed = false;
    const previous = this.lookup;
    this.lookup = undefined;
    previous?.close();
    const ref = this.dialog.open(ShiftLookupDialogComponent, {
      data: {
        dto: null, modulePrefix: this.modulePrefix, moduleName: this.moduleName, roleKey: this.roleKey, view, shiftId,
        onChanged: () => { changed = true; this.loadPendingCount(); },
      },
      autoFocus: false, panelClass: ['dialog-3xl'],
    });
    this.lookup = ref;
    ref.afterClosed().subscribe(() => {
      if (this.destroyed) return;
      if (changed && !this.mine()?.busy) this.mine()?.load();
      if (this.lookup !== ref) return;
      this.lookup = undefined;
      this.loadPendingCount();
      this.clearAddress();
    });
  }

  /** Gỡ `?view=` / `?shiftId=` khỏi địa chỉ (không thêm mốc lịch sử); đang chuyển trang hoặc địa chỉ không có tham số thì thôi. */
  private clearAddress(): void {
    const route = this.injector.get(ActivatedRoute);
    const query = route.snapshot.queryParamMap;
    if (this.router.currentNavigation() || (!query.has('view') && !query.has('shiftId'))) return;
    void this.router.navigate([], { relativeTo: route, queryParams: {}, replaceUrl: true });
  }

  /** Đếm yêu cầu đang chờ bằng chính API tìm yêu cầu (lấy tổng, một dòng); lỗi thì giữ số cũ. Không có quyền xem ⇒ không gọi. */
  loadPendingCount(): void {
    if (!this.hasRole(this.roleKey.Index)) return;
    this.countSubscription?.unsubscribe();
    this.countSubscription = this.service.searchCloseRequests({ status: SHIFT_REQUEST_STATUS.Pending, pageIndex: 1, pageSize: 1 }).subscribe({
      next: (res) => {
        if (!this.responseAdapter.mutation(res).ok) return;
        this.pendingCount = this.responseAdapter.paged(res).total;
        this.cdr.markForCheck();
      },
      error: () => { /* interceptor đã báo; số trên nút giữ nguyên */ },
    });
  }

  /** Đổi tài khoản: bỏ số của ngữ cảnh cũ rồi đếm lại (hộp tự đóng khi đổi khách sạn; «Ca của tôi» tự nạp lại). */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind !== 'account') return;
    this.pendingCount = 0;
    this.loadPendingCount();
  }

  readonly roleCheck = (role?: string | number): boolean => this.hasRole(role);

  /** Nút đầu trang: «Làm mới» (của «Ca của tôi»), «Tra cứu ca», «Chờ duyệt» (kèm số khi > 0), «Tham số ca». */
  get pageActions() {
    const count = this.pendingCount;
    const open = { role: this.roleKey.Index, out: true };
    return [
      pageBtn('refresh', this.translate.instant('shift.refresh'), () => this.refreshMine(), { ...open, readSafe: true }),
      pageBtn('manage_search', this.translate.instant('shift.lookupButton'), () => this.openLookup('list'), { ...open, readSafe: true }),
      pageBtn('fact_check', this.translate.instant(count > 0 ? 'shift.requestsButtonCount' : 'shift.requestsButton', { count }), () => this.openLookup('requests'), { ...open, readSafe: true }),
      pageBtn('tune', this.translate.instant('shift.settingButton'), () => this.openSetting(), open),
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
    }).afterClosed().subscribe((saved) => { if (saved) this.mine()?.load(); });
  }
}
