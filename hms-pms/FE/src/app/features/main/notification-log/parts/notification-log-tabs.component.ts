// parts/notification-log-tabs.component.ts — HÀNG TAB CHUNG (U21) của module NotificationLog (#45): «Nhật ký gửi thông báo» (M1, mặc định) · «Tác vụ theo lịch» (M5) · «Cảnh báo vận hành» (M7, huy hiệu «N mới»).
// SSO chỉ có MỘT mục menu (RouterLink `notification-log` — sso-120, GAP G2) ⇒ mỗi tab là một route con dưới `notification-log`. Tab hiện theo quyền Index / Schedule / Alerts (màn đang mở luôn hiện).
// Dựng bằng `g-tabs headerOnly` của lõi (cùng khuôn e-invoice-tabs); bấm tab ⇒ điều hướng dưới vai trò đang dùng. Huy hiệu đọc AlertSummary (quyền Alerts); lỗi ⇒ không huy hiệu.
import { ChangeDetectionStrategy, ChangeDetectorRef, Component, DestroyRef, Input, OnInit, inject } from '@angular/core';
import { Router } from '@angular/router';
import { TranslateService } from '@ngx-translate/core';
import { firstValueFrom } from 'rxjs';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RoleContextService } from '@core/services/role-context.service';
import { GTabsComponent, GTabDef } from '@ui/tabs/g-tabs.component';
import { NotificationLogService } from '../notification-log.service';
import { badgeText, mustStop } from '../notification-log.util';

/** Màn đang mở. */
export type NotificationLogPage = 'log' | 'schedule' | 'alerts';

/** Quyền xem của ba tab. */
export interface NotificationLogTabRoles {
  log: boolean;
  schedule: boolean;
  alerts: boolean;
}

/** Các tab: khoá i18n, biểu tượng, đoạn route dưới `/manage/<vai trò>/`. */
export const NOTIFICATION_LOG_TABS: readonly { page: NotificationLogPage; key: string; icon: string; path: string[] }[] = [
  { page: 'log', key: 'notification-log.tabs.log', icon: 'outgoing_mail', path: ['notification-log'] },
  { page: 'schedule', key: 'notification-log.tabs.schedule', icon: 'schedule_send', path: ['notification-log', 'schedule'] },
  { page: 'alerts', key: 'notification-log.tabs.alerts', icon: 'notifications_active', path: ['notification-log', 'alerts'] },
];

@Component({
  selector: 'app-notification-log-tabs',
  standalone: true,
  imports: [GTabsComponent],
  providers: [NotificationLogService],
  changeDetection: ChangeDetectionStrategy.Eager,
  template: `<g-tabs variant="pill" headerOnly [tabs]="tabs" [selectedIndex]="index" (selectedIndexChange)="go($event)" />`,
})
export class NotificationLogTabsComponent implements OnInit {
  /** Màn đang mở. */
  @Input({ required: true }) page: NotificationLogPage = 'log';
  /** Quyền xem của từng tab (màn chủ tính bằng hasRole). */
  @Input() roles: NotificationLogTabRoles = { log: true, schedule: true, alerts: true };
  /** Số cảnh báo mới do màn M7 tự cập nhật (null ⇒ tab tự đọc AlertSummary). */
  @Input() set alertCount(value: number | null | undefined) { if (value != null) this.newAlerts = value; }

  private readonly router = inject(Router);
  private readonly roleContext = inject(RoleContextService);
  private readonly translate = inject(TranslateService);
  private readonly service = inject(NotificationLogService);
  private readonly cdr = inject(ChangeDetectorRef);
  private destroyed = false;
  private newAlerts = 0;

  /** Đánh dấu đã huỷ khi rời màn; nghe đổi khách sạn để đọc lại huy hiệu. */
  constructor() {
    const destroyRef = inject(DestroyRef);
    destroyRef.onDestroy(() => { this.destroyed = true; });
    // Khách sạn / tài khoản THẬT SỰ đổi (lõi phát `account`) ⇒ đọc lại huy hiệu của khách sạn mới (lessons #25); đổi danh mục (`catalog`) thì không.
    this.roleContext.changed$.pipe(takeUntilDestroyed(destroyRef)).subscribe((change) => {
      if (change.kind === 'account' && this.roles.alerts && this.page !== 'alerts') void this.loadBadge();
    });
  }

  /** Đọc huy hiệu khi có quyền Alerts và màn chủ không tự truyền số. */
  ngOnInit(): void {
    if (this.roles.alerts && this.page !== 'alerts') void this.loadBadge();
  }

  /** Tab được hiện (theo quyền; màn đang mở luôn hiện). */
  private get visible() { return NOTIFICATION_LOG_TABS.filter((t) => t.page === this.page || this.roles[t.page]); }

  /** Nhãn tab đã dịch (tab Cảnh báo kèm «N mới»). */
  get tabs(): GTabDef[] {
    return this.visible.map((t) => {
      const label = this.translate.instant(t.key);
      const badge = t.page === 'alerts' ? badgeText(this.newAlerts) : '';
      const text = badge ? `${label} (${this.translate.instant('notification-log.alerts.newBadge', { n: badge })})` : label;
      return { id: t.path.join('/'), label: text, ariaLabel: text, icon: t.icon };
    });
  }

  /** Vị trí tab đang sáng. */
  get index(): number { return Math.max(0, this.visible.findIndex((t) => t.page === this.page)); }

  /** Bấm tab khác màn đang mở ⇒ sang màn đó. */
  go(index: number): void {
    const tab = this.visible[index];
    if (tab && tab.page !== this.page) void this.router.navigate(['/manage', this.roleContext.currentRoleCodePath, ...tab.path]);
  }

  /** Đọc số cảnh báo mới (GET AlertSummary — quyền Alerts) cho tab Cảnh báo; lỗi ⇒ không huy hiệu. */
  private async loadBadge(): Promise<void> {
    const turn = this.roleContext.currentDepartment;
    try {
      const res = await firstValueFrom(this.service.alertSummary());
      if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment)) return;
      this.newAlerts = res?.status ? (res.data?.newAlertCount ?? 0) : 0;
    } catch {
      this.newAlerts = 0;
    }
    this.cdr.markForCheck();
  }
}
