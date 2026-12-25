// shift.component.ts — trang «Ca làm việc» (route `shift` = RouterLink của adm.RoleController Shift, script sso-094): nội dung trang = «Ca của tôi»; đầu trang = icon + tiêu đề + nút «Tra cứu ca», «Chờ duyệt (n)», «Tham số ca» (decisions #53).
// «Tra cứu ca» / «Chờ duyệt» mở HỘP chứa đúng danh sách (lookup/); «Chi chờ xác nhận (n)» (chỉ hiện khi có khoản chờ; `?view=payouts`) mở hộp duyệt chi của module Nộp quỹ / chi (A-181). Liên kết sâu `?view=list` · `?view=requests` · `?shiftId=` (FixLink của Đóng ngày; route cũ `shift/close-requests` chuyển về đây) mở đúng hộp; đóng hộp thì gỡ tham số khỏi địa chỉ.
// Kế thừa BaseMainModuleComponent CHỈ để có roleKey / nút trang / hộp — KHÔNG lưới (isStaticData).
import { ChangeDetectionStrategy, Component, DestroyRef, Injector, OnDestroy, OnInit, viewChild } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatDialogRef } from '@angular/material/dialog';
import { ActivatedRoute } from '@angular/router';
import { Subscription } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { BaseMainModuleComponent, TableColumnConfig, pageBtn } from '@ui/base/base-main-module.component';
import type { ContextChange } from '@core/services/role-context.service';
import { ShiftCashMovementService } from '../shift-cash-movement/shift-cash-movement.service';
import { cashRoleKeys } from '../shift-cash-movement/shift-cash-movement.util';
import type { ShiftCashMovementContextDTO } from '../shift-cash-movement/shift-cash-movement.model';
import { ShiftCashMovementPendingDialogComponent } from '../shift-cash-movement/pending/shift-cash-movement-pending-dialog.component';
import { SHIFT_REQUEST_STATUS, SHIFT_ROLE_ACTIONS, ShiftDTO } from './shift.model';
import { ShiftService } from './shift.service';
import { ShiftView, failClosedRoleKeys, shiftIdOf, shiftLinkTarget } from './shift.util';
import { ShiftMineComponent } from './mine/shift-mine.component';
import { ShiftLookupDialogComponent } from './lookup/shift-lookup-dialog.component';
import { ShiftSettingFormComponent } from './setting/shift-setting-form.component';

@Component({
  selector: 'app-shift',
  templateUrl: './shift.component.html',
  imports: [SharedModule, ShiftMineComponent],
  providers: [ShiftService, ShiftCashMovementService],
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
  /** Số khoản chi đang chờ người thứ hai xác nhận; > 0 thì hiện nút «Chi chờ xác nhận». */
  payoutCount = 0;
  /** Khoá quyền của module Nộp quỹ / chi (fail-closed). */
  cashRole: Record<string, string | number> = {};

  private readonly mine = viewChild(ShiftMineComponent);
  private readonly cashService: ShiftCashMovementService;
  private countSubscription?: Subscription;
  private payoutSubscription?: Subscription;
  /** Hộp «Chi chờ xác nhận» đang mở. */
  private payouts?: MatDialogRef<ShiftCashMovementPendingDialogComponent>;
  /** Hộp «Tra cứu ca» / «Chờ duyệt» đang mở. */
  private lookup?: MatDialogRef<ShiftLookupDialogComponent>;
  private destroyed = false;
  /** Id ca của chính người dùng; `undefined` = «Ca của tôi» chưa nạp xong lần nào. */
  private ownShiftId: number | null | undefined = undefined;
  /** Liên kết `?shiftId=` đang chờ biết ca của mình. */
  private waitingLink: { view: string | null; shiftId: string | null } | null = null;

  /** Gắn service vào lớp nền (quyền, hộp thoại). */
  constructor(injector: Injector) {
    super(injector, ShiftService);
    this.cashService = injector.get(ShiftCashMovementService);
  }

  /** Nạp khoá quyền rồi áp FAIL-CLOSED cho hành động chưa đăng ký ở SSO (nút ẩn). */
  override initGetRoleKey() {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    failClosedRoleKeys(this.roleKey, declared, SHIFT_ROLE_ACTIONS);
    this.cashRole = cashRoleKeys(this.categoryData?.roleControllers ?? []);
  }

  /** Theo dõi liên kết sâu `?view=` / `?shiftId=`, đếm yêu cầu đóng ca và khoản chi đang chờ. */
  override ngOnInit() {
    super.ngOnInit();
    this.injector.get(ActivatedRoute).queryParamMap.pipe(takeUntilDestroyed(this.injector.get(DestroyRef)))
      .subscribe((query) => this.openFromAddress(query.get('view'), query.get('shiftId')));
    this.loadCounts();
  }

  /** Rời trang: huỷ lượt đếm và đóng hộp đang mở (không đụng địa chỉ của trang mới). */
  ngOnDestroy(): void {
    this.destroyed = true;
    this.countSubscription?.unsubscribe();
    this.payoutSubscription?.unsubscribe();
    this.lookup?.close();
    this.payouts?.close();
  }

  /**
   * Địa chỉ mang liên kết sâu ⇒ mở đúng hộp; địa chỉ không còn tham số ⇒ đóng hộp đang mở.
   * Liên kết chỉ mang `?shiftId=` mà đúng là ca của chính người dùng ⇒ KHÔNG mở «Tra cứu ca», ở lại «Ca của tôi» (D7); chưa biết ca của mình thì chờ «Ca của tôi» nạp xong.
   */
  private openFromAddress(viewParam: string | null, shiftParam: string | null): void {
    this.waitingLink = null;
    const target = shiftLinkTarget(viewParam, shiftParam, this.ownShiftId);
    const shiftId = shiftIdOf(shiftParam);
    if (target === 'wait') {
      this.waitingLink = { view: viewParam, shiftId: shiftParam };
      return;
    }
    if (target !== 'payouts') this.payouts?.close();
    if (target === 'mine' || target === 'payouts') this.lookup?.close();
    if (target === 'payouts') this.openPayouts();
    else if (target !== 'mine') this.openLookup(target, shiftId);
    else if (shiftId !== null) this.clearAddress();
  }

  /** «Ca của tôi» báo id ca của chính người dùng (null = không có ca): nhớ lại, rồi quyết liên kết đang chờ. */
  onCurrentChecked(ownShiftId: number | null): void {
    this.ownShiftId = ownShiftId;
    const waiting = this.waitingLink;
    if (!waiting) return;
    this.openFromAddress(waiting.view, waiting.shiftId);
  }

  /** Mở hộp «Tra cứu ca» / «Chờ duyệt» (quyền Index — cùng quyền của danh sách); hộp đang mở thì thay. Đóng hộp ⇒ đếm lại số chờ duyệt, gỡ tham số khỏi địa chỉ; có thao tác ghi trong hộp ⇒ «Ca của tôi» đọc lại. */
  openLookup(view: Exclude<ShiftView, 'mine' | 'payouts'>, shiftId: number | null = null): void {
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

  /** Mở hộp «Chi chờ xác nhận» (quyền Index của Nộp quỹ / chi). Đóng hộp ⇒ đếm lại, gỡ tham số khỏi địa chỉ; có quyết định trong hộp ⇒ «Ca của tôi» đọc lại. */
  openPayouts(): void {
    if (!this.hasRole(this.cashRole['Index']) || this.payouts) return;
    let changed = false;
    const ref = this.dialog.open(ShiftCashMovementPendingDialogComponent, {
      data: {
        dto: null, modulePrefix: 'shift-cash-movement', moduleName: 'ShiftCashMovement', roleKey: this.cashRole,
        onChanged: () => { changed = true; this.loadPayoutCount(); },
      },
      autoFocus: false, panelClass: ['dialog-2xl'],
    });
    this.payouts = ref;
    ref.afterClosed().subscribe(() => {
      this.payouts = undefined;
      if (this.destroyed) return;
      if (changed && !this.mine()?.busy) this.mine()?.load();
      this.loadPayoutCount();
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

  /** Đếm khoản chi chờ xác nhận của khách sạn (GetContext); lỗi thì giữ số cũ. Không có quyền xem ⇒ không gọi. */
  loadPayoutCount(): void {
    if (!this.hasRole(this.cashRole['Index'])) return;
    this.payoutSubscription?.unsubscribe();
    this.payoutSubscription = this.cashService.context().subscribe({
      next: (res) => {
        const context = this.responseAdapter.mutation(res).ok ? this.responseAdapter.payload<ShiftCashMovementContextDTO>(res) : null;
        if (!context) return;
        this.payoutCount = context.pendingCount;
        this.cdr.markForCheck();
      },
      error: () => { /* interceptor đã báo; số trên nút giữ nguyên */ },
    });
  }

  /** Đếm lại cả hai số trên đầu trang. */
  loadCounts(): void {
    this.loadPendingCount();
    this.loadPayoutCount();
  }

  /** Đổi tài khoản: bỏ số của ngữ cảnh cũ rồi đếm lại (hộp tự đóng khi đổi khách sạn; «Ca của tôi» tự nạp lại). */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind !== 'account') return;
    this.pendingCount = 0;
    this.payoutCount = 0;
    this.loadCounts();
  }

  readonly roleCheck = (role?: string | number): boolean => this.hasRole(role);

  /** Nút đầu trang: «Làm mới» (của «Ca của tôi»), «Tra cứu ca», «Chờ duyệt» (kèm số khi > 0), «Chi chờ xác nhận» (chỉ khi có khoản chờ), «Tham số ca». */
  get pageActions() {
    const count = this.pendingCount;
    const open = { role: this.roleKey.Index, out: true };
    return [
      pageBtn('refresh', this.translate.instant('shift.refresh'), () => this.refreshMine(), { ...open, readSafe: true }),
      pageBtn('manage_search', this.translate.instant('shift.lookupButton'), () => this.openLookup('list'), { ...open, readSafe: true }),
      pageBtn('fact_check', this.translate.instant(count > 0 ? 'shift.requestsButtonCount' : 'shift.requestsButton', { count }), () => this.openLookup('requests'), { ...open, readSafe: true }),
      ...(this.payoutCount > 0 ? [pageBtn('pending_actions', this.translate.instant('shift.payoutsButton', { count: this.payoutCount }), () => this.openPayouts(), { role: this.cashRole['Index'], out: true, readSafe: true })] : []),
      pageBtn('tune', this.translate.instant('shift.settingButton'), () => this.openSetting(), open),
      this.baseHelpAction,
    ];
  }

  /** Nạp lại «Ca của tôi» và hai số trên đầu trang. */
  refreshMine(): void {
    this.mine()?.refresh();
    this.loadCounts();
  }

  /** Mở hộp tham số kiểm soát ca; lưu xong thì «Ca của tôi» nạp lại (két chung, số giờ, số lần đếm lại có thể đã đổi). */
  openSetting(): void {
    this.dialog.open(ShiftSettingFormComponent, {
      data: { dto: null, modulePrefix: this.modulePrefix, moduleName: this.moduleName, roleKey: this.roleKey }, autoFocus: false, disableClose: true, panelClass: ['dialog-lg'],
    }).afterClosed().subscribe((saved) => { if (saved) this.mine()?.load(); });
  }
}
