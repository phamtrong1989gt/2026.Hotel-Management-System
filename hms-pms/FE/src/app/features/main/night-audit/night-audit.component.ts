// night-audit.component.ts — trang của route `night-audit` (= RouterLink adm.RoleController NightAudit, script sso-080; mục menu «Ngày hệ thống», nhóm «Đóng ngày»).
// F-11-01 M1 — bố cục hai cột (dev chốt 2026-12-12 «bố cục B»): trái là ngày hệ thống cỡ lớn + nút «Đóng ngày»; phải là danh sách lối vào theo quyền (Nhật ký · Mở lại ngày · Sửa ngày hệ thống · Rà soát dữ liệu).
// Ngày đọc ngay ở trang (không còn hộp tự bật che nút). «Đóng ngày» và bốn chức năng phụ đều mở bằng HỘP ngay trên trang này (dev 2026-12-12 / 13: không tách trang)
// — một controller NightAudit, sso-102 không thêm mục menu.
// Kế thừa BaseMainModuleComponent để có g-header / roleKey / service — KHÔNG lưới (isStaticData).

import { ChangeDetectionStrategy, Component, DestroyRef, Injector, OnDestroy, OnInit, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Subscription } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent } from '@ui/states';   // SharedModule KHÔNG xuất các khối trạng thái — import riêng
import { BaseMainModuleComponent, TableColumnConfig, pageBtn } from '@ui/base/base-main-module.component';
import { roleKeyOf } from '@ui/base/object-history';
import { snapshotOwner } from '../../shared/screen-snapshot.util';
import { systemDayParts } from '../../shared/system-date/system-date.util';
import { NightAuditCurrentDateDTO, NightAuditPopupData } from './night-audit.model';
import { NightAuditCloseComponent } from './close/night-audit-close.component';
import { NightAuditLogComponent } from './log/night-audit-log.component';
import { NightAuditReopenComponent } from './reopen/night-audit-reopen.component';
import { NightAuditScanComponent } from './scan/night-audit-scan.component';
import { NightAuditSetDateComponent } from './set-date/night-audit-set-date.component';
import { NightAuditService } from './night-audit.service';
import { NightAuditDateSnapshot } from './night-audit.snapshot';
import {
  NightAuditText, NightAuditViewState, failClosedRoleKeys, nightAuditHotelLabel, nightAuditLagText, nightAuditLagWarning, nightAuditViewState,
} from './night-audit.util';

/** Hộp mở được từ trang này: «Đóng ngày» và bốn chức năng phụ. */
type NightAuditScreen = 'close' | 'reopen' | 'log' | 'set-date' | 'scan';

/** Một dòng lối vào ở cột phải. */
interface NightAuditLink {
  screen: Exclude<NightAuditScreen, 'close'>;
  /** Tên hành động trong `roleKey` quyết định dòng có hiện không. */
  role: 'Index' | 'ReopenDay' | 'SetDate' | 'ScanIndex';
  icon: string;
  title: string;
  hint: string;
}

/** Hộp của từng chức năng, cỡ hộp và có khoá Esc / bấm nền không (hộp đang nhập hoặc đang chạy — lỡ tay đóng là mất). */
const POPUPS = {
  close: { component: NightAuditCloseComponent, size: 'dialog-2xl', locked: false },
  log: { component: NightAuditLogComponent, size: 'dialog-2xl', locked: false },
  reopen: { component: NightAuditReopenComponent, size: 'dialog-xl', locked: false },
  'set-date': { component: NightAuditSetDateComponent, size: 'dialog-xl', locked: true },
  scan: { component: NightAuditScanComponent, size: 'dialog-2xl', locked: true },
} as const;

/** Thứ tự = hay dùng trước. */
const LINKS: readonly NightAuditLink[] = [
  { screen: 'log', role: 'Index', icon: 'history', title: 'night-audit.log.title', hint: 'night-audit.home.logHint' },
  { screen: 'reopen', role: 'ReopenDay', icon: 'event_repeat', title: 'night-audit.reopen.title', hint: 'night-audit.home.reopenHint' },
  { screen: 'set-date', role: 'SetDate', icon: 'edit_calendar', title: 'night-audit.setDate.title', hint: 'night-audit.home.setDateHint' },
  { screen: 'scan', role: 'ScanIndex', icon: 'fact_check', title: 'night-audit.scan.title', hint: 'night-audit.home.scanHint' },
];

@Component({
  selector: 'app-night-audit',
  templateUrl: './night-audit.component.html',
  styleUrls: ['./night-audit.component.scss'],
  imports: [SharedModule, GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent],
  providers: [NightAuditService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class NightAuditComponent extends BaseMainModuleComponent<NightAuditCurrentDateDTO, NightAuditService> implements OnInit, OnDestroy {
  override moduleName = 'NightAudit';
  override modulePrefix = 'night-audit';
  override tableColumnSettingKey = 'NightAudit';
  override isChangeUrl = false;
  override isPathToParrams = false;
  override isStaticData = true;
  override columnConfigs: TableColumnConfig[] = [];

  private readonly pageDestroyRef = inject(DestroyRef);

  /** Thân thẻ ngày đang hiện. */
  loadState: 'loading' | NightAuditViewState = 'loading';
  /** Ngày vừa đọc được (null khi đang nạp lần đầu / lỗi / khách sạn chưa có ngày). */
  current: NightAuditCurrentDateDTO | null = null;
  /** Câu của máy chủ khi đọc không thành công (rỗng ⇒ hiện câu gợi ý chung). */
  errorMessage = '';
  /** Đang đọc — nút «Tải lại» quay. */
  isReloading = false;

  private loadSubscription?: Subscription;
  private readonly savedDate: NightAuditDateSnapshot;

  /** Dựng trang: gắn service vào lớp nền (quyền, hộp thoại). */
  constructor(injector: Injector) {
    super(injector, NightAuditService);
    this.savedDate = injector.get(NightAuditDateSnapshot);
  }

  /**
   * FAIL-CLOSED quyền (RD-75): controller đã khai mà thiếu RoleAction ⇒ khoá giả cho Index · Detail · CloseDay · ReopenDay (nút hiện cho MỌI người rồi bấm ra 403 nếu không khoá).
   */
  override initGetRoleKey() {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    failClosedRoleKeys(this.roleKey, declared);
  }

  /** Khởi tạo của lớp nền (quyền, cấu hình) rồi — CHỈ khi có quyền Index — vẽ ngày vừa xem (nếu còn) và đọc lại ngày hệ thống. */
  override ngOnInit() {
    super.ngOnInit();
    if (!this.canViewDate) return;
    this.restore();
    this.reload();
  }

  /** Vẽ NGAY ngày đã đọc lần trước của đúng người + khách sạn + vai trò (≤ 15 phút); không còn bản nào ⇒ giữ khung xương. */
  private restore() {
    const saved = this.savedDate.read(this.owner);
    if (!saved) return;
    this.current = saved;
    this.loadState = 'ready';
  }

  /** Chủ của bản chụp: tài khoản + khách sạn + vai trò. */
  private get owner(): string {
    return snapshotOwner(this.roleContext);
  }

  /** Huỷ lượt đọc còn đang bay khi rời trang. */
  ngOnDestroy() {
    this.loadSubscription?.unsubscribe();
  }

  /** Đầu trang: chỉ «Tải lại» (lối vào các màn nằm trong thân trang). */
  get pageActions() {
    return [
      pageBtn('refresh', this.translate.instant('night-audit.reload'), () => this.reload(), { role: this.roleKey.Index, out: true, readSafe: true, loading: this.isReloading }),
    ];
  }

  /** Ngày vừa đóng ở lần mở trang này (kèm khách sạn lúc đóng). */
  private justClosed: { day: string; hotel: unknown } | null = null;

  /** Ngày vừa đóng `yyyy-MM-dd` để mở báo cáo Night Audit: đúng khách sạn đó và có quyền RevenueReport/Index; không thì null (không vẽ nút). */
  get closedReportDay(): string | null {
    const closed = this.justClosed;
    if (!closed || closed.hotel !== this.roleContext.currentDepartment) return null;
    const key = roleKeyOf(this.roleContext, 'RevenueReport', 'Index');
    return key && this.hasRole(key) ? closed.day : null;
  }

  /** «dd/MM/yyyy» của ngày vừa đóng. */
  get closedReportDayText(): string { return systemDayParts(this.closedReportDay)?.day ?? ''; }

  /** Mở báo cáo Night Audit của ngày vừa đóng (báo cáo tự «Xem» theo `?date=`). */
  openClosedReport(): void {
    const date = this.closedReportDay;
    if (date) void this.router.navigate(['/manage', this.roleContext.currentRoleCodePath, 'revenue-report', 'night-audit'], { queryParams: { date } });
  }

  /** Quyền Index: được đọc ngày hệ thống. */
  get canViewDate(): boolean { return this.hasRole(this.roleKey.Index); }

  /** Nút «Đóng ngày»: theo quyền CloseDay; khách sạn chưa có ngày hệ thống thì không có ngày để đóng. */
  get canCloseDay(): boolean { return this.hasRole(this.roleKey.CloseDay) && this.loadState !== 'empty'; }

  /** Các dòng lối vào mà vai trò đang dùng có quyền. */
  get links(): NightAuditLink[] { return LINKS.filter((link) => this.hasRole(this.roleKey[link.role])); }

  /** «Mã · Tên» khách sạn của ngày đang hiện. */
  get hotelLabel(): string { return nightAuditHotelLabel(this.current?.hotelCode, this.current?.hotelName); }

  /** Thứ + `dd/MM/yyyy` của ngày hệ thống; chưa có ⇒ null. */
  get businessDay() { return systemDayParts(this.current?.businessDate); }

  /** Ngày máy chủ `dd/MM/yyyy`; chưa có ⇒ rỗng. */
  get clockDay(): string { return systemDayParts(this.current?.clockDate)?.day ?? ''; }

  /** Câu độ lệch giữa ngày hệ thống và ngày máy chủ. */
  get lagText(): NightAuditText | null { return nightAuditLagText(this.current?.lagDays); }

  /** Câu cảnh báo khi lệch ngày; không lệch ⇒ null. */
  get lagWarning(): NightAuditText | null { return nightAuditLagWarning(this.current?.lagDays); }

  /** Chữ nút: kèm ngày khi đã đọc được; đang nạp thì là phần chữ đứng trước ngày (template giữ sẵn chỗ của ngày). */
  get closeLabel(): string {
    const day = this.businessDay?.day;
    if (!day && this.loadState !== 'loading') return this.translate.instant('night-audit.closeDay.title');
    return this.translate.instant('night-audit.closeDay.closeDate', { date: day ?? '' }).trim();
  }

  /**
   * Đọc lại ngày hệ thống (huỷ lượt cũ nếu còn). Đã có ngày thì giữ nguyên trên màn tới khi có kết quả mới (không nháy).
   * Thành công ⇒ 'ready' hoặc 'empty'; máy chủ từ chối ⇒ 'error' kèm câu của máy chủ; lỗi HTTP ⇒ 'error' (interceptor chung đã báo).
   */
  reload() {
    this.loadSubscription?.unsubscribe();
    if (!this.current) this.loadState = 'loading';
    this.isReloading = true;
    const owner = this.owner;
    this.loadSubscription = this.service.currentDate().subscribe({
      next: (res) => {
        const result = this.responseAdapter.mutation(res);
        const dto = this.responseAdapter.payload<NightAuditCurrentDateDTO>(res) ?? null;
        this.loadState = nightAuditViewState(result.ok, dto);
        this.current = this.loadState === 'ready' ? dto : null;
        this.savedDate.save(owner, this.current);
        this.errorMessage = this.loadState === 'error' ? result.message ?? '' : '';
        this.isReloading = false;
        this.cdr.markForCheck();
      },
      error: () => {
        this.loadState = 'error';
        this.current = null;
        this.savedDate.save(owner, null);
        this.isReloading = false;
        this.cdr.markForCheck();
      },
    });
  }

  /** Mở hộp của chức năng ngay trên trang; đóng hộp thì đọc lại ngày (hộp này hoặc người khác có thể đã đổi). */
  go(screen: NightAuditScreen) {
    const popup = POPUPS[screen];
    const data: NightAuditPopupData = { dto: null, modulePrefix: this.modulePrefix, moduleName: this.moduleName, roleKey: this.roleKey, day: this.current };
    this.dialog.open<unknown, NightAuditPopupData>(popup.component, { data, autoFocus: false, disableClose: popup.locked, panelClass: screen === 'close' ? [popup.size, 'pms-dialog-tall'] : [popup.size] })
      .afterClosed().pipe(takeUntilDestroyed(this.pageDestroyRef)).subscribe((result) => {
        if (screen === 'close' && typeof result === 'string') this.justClosed = { day: result.slice(0, 10), hotel: this.roleContext.currentDepartment };
        if (this.canViewDate) this.reload();
      });
  }
}
