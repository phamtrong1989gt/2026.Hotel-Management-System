// schedule/notification-schedule.component.ts — M5 «Tác vụ theo lịch và nhắc» (screens.yaml NotificationSchedulePage; ops-config-page — F-14-05 R-14-05-1, 5, 20, 21, 23). Route `notification-log/schedule` — quyền Schedule.
// Dải trạng thái (ngày hệ thống + giờ hiện tại, hoặc «Khách sạn chưa có ngày hệ thống») · MỘT thẻ mỗi loại mốc (BE-driven theo Rows của GetSchedule): số quy tắc hoạt động, lần quét gần nhất, số ứng viên, số nhắc,
// lỗi gần nhất, «chưa đóng ngày từ». «Chạy ngay» ⇒ M6 (confirm lõi, ô ghi chú TẮT, API chạy trong hộp — R-14-05-24); kết quả số ứng viên / số nhắc. Chạy ngay KHÔNG mang RequestId: máy chủ không lưu
// CommandRequest cho lệnh này — bấm lại an toàn nhờ DedupKey (R-14-05-14) [AI-PROPOSED]. Không adm.Log (R-14-05-30).
import { ChangeDetectionStrategy, Component, DestroyRef, Injector, OnInit } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import type { ContextChange } from '@core/services/role-context.service';
import { SharedModule } from '@ui/shared.module';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { BaseMainModuleComponent, TableColumnConfig } from '@ui/base/base-main-module.component';
import type { CtInfoOption } from '@ui/forms/ct-info/ct-info.model';
import { cellDateTime } from '@ui/base/base-main-module.component';
import { NOTIFICATION_LOG_ROLE_ACTIONS, NotificationRunNowResultDTO, NotificationScheduleDTO, NotificationScheduleRowDTO } from '../notification-log.model';
import { NotificationLogService } from '../notification-log.service';
import { failClosedRoleKeys, mustStop } from '../notification-log.util';
import { NotificationLogTabRoles, NotificationLogTabsComponent } from '../parts/notification-log-tabs.component';

@Component({
  selector: 'app-notification-schedule',
  templateUrl: './notification-schedule.component.html',
  imports: [SharedModule, GSkeletonComponent, GErrorStateComponent, NotificationLogTabsComponent],
  providers: [NotificationLogService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class NotificationScheduleComponent extends BaseMainModuleComponent<NotificationScheduleRowDTO, NotificationLogService> implements OnInit {
  override moduleName = 'NotificationLog';
  override modulePrefix = 'notification-log';
  override tableColumnSettingKey = 'NotificationSchedule';
  override isStaticData = true;
  override isAutoHeightTable = false;
  override columnConfigs: TableColumnConfig[] = [];

  loadState: 'loading' | 'ready' | 'failed' = 'loading';
  schedule: NotificationScheduleDTO | null = null;
  /** Thẻ của từng loại mốc (nhãn đã dịch — ct-info). */
  cards: { row: NotificationScheduleRowDTO; info: CtInfoOption[] }[] = [];
  /** Kết quả lần Chạy ngay gần nhất trong phiên trang. */
  lastRun: NotificationRunNowResultDTO | null = null;

  private destroyed = false;

  /** Gắn dịch vụ. */
  constructor(injector: Injector) {
    super(injector, NotificationLogService);
    injector.get(DestroyRef).onDestroy(() => { this.destroyed = true; });
  }

  /** FAIL-CLOSED quyền (RD-75). */
  override initGetRoleKey(): void {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    failClosedRoleKeys(this.roleKey, declared, NOTIFICATION_LOG_ROLE_ACTIONS);
  }

  /** Vòng đời lớp nền rồi nạp trạng thái quét. */
  override ngOnInit(): void {
    super.ngOnInit();
    void this.load();
  }

  /** Lớp nền gọi sau thao tác chung — với trang này là «Làm mới». */
  override searchPage(): void { void this.load(); }

  /** Đổi tài khoản / khách sạn ⇒ nạp lại (lessons #25). */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account') { this.lastRun = null; void this.load(); }
  }

  /** Quyền xem của ba tab. */
  get tabRoles(): NotificationLogTabRoles {
    return { log: this.hasRole(this.roleKey['Index']), schedule: this.hasRole(this.roleKey['Schedule']), alerts: this.hasRole(this.roleKey['Alerts']) };
  }

  /** Đầu trang: Làm mới · Chạy ngay (quyền RunNow; khoá khi chưa có ngày hệ thống — R-14-05-5) · Trợ giúp. */
  get pageActions() {
    const t = (k: string) => this.translate.instant(k);
    return [
      { label: '', icon: 'refresh', out: true, tooltip: t('notification-log.reload'), readSafe: true, click: () => void this.load(), disabled: this.loadState === 'loading' },
      { label: t('notification-log.runNow'), icon: 'play_arrow', out: true, primary: true, role: this.roleKey['RunNow'], disabled: !this.schedule?.canRunNow, click: () => this.openRunNow() },
      this.baseHelpAction,
    ];
  }

  /** Tông của dải trạng thái: lỗi khi chưa có ngày hệ thống; cảnh báo khi một loại mốc có lỗi gần nhất; còn lại ổn. */
  get bandTone(): 'ok' | 'warn' | 'error' {
    if (!this.schedule?.businessDate) return 'error';
    return this.schedule.rows.some((r) => !!r.lastError) ? 'warn' : 'ok';
  }

  /** Nạp GetSchedule (quyền Schedule). */
  async load(): Promise<void> {
    const turn = this.roleContext.currentDepartment;
    this.loadState = 'loading';
    this.cdr.markForCheck();
    try {
      const res = await firstValueFrom(this.service.schedule());
      if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment)) return;
      if (!res?.status || !res.data) { this.loadState = 'failed'; return; }
      this.schedule = res.data;
      this.cards = res.data.rows.map((row) => ({ row, info: this.cardInfo(row) }));
      this.loadState = 'ready';
    } catch {
      this.loadState = 'failed';
    } finally {
      if (!this.destroyed) this.cdr.markForCheck();
    }
  }

  /** Tên loại mốc. */
  triggerText(code: string): string { return this.translate.instant(`notification-log.triggers.${code}`); }

  /** M6 — xác nhận chạy ngay (nêu khách sạn + ngày hệ thống); API chạy trong hộp; xong ⇒ báo số ứng viên / số nhắc, nạp lại. */
  openRunNow(): void {
    const s = this.schedule;
    if (!s?.canRunNow || !this.hasRole(this.roleKey['RunNow'])) return;
    const t = (k: string, p?: object) => this.translate.instant(k, p);
    const turn = this.roleContext.currentDepartment;
    this.confirmWithNote({
      title: t('notification-log.runNowDialog.title'),
      message: t('notification-log.runNowDialog.note'),
      facts: [
        { label: t('notification-log.hotel'), value: s.hotelName ?? '—', isTranslate: false },
        { label: t('notification-log.businessDate'), value: s.businessDate, cell: undefined, type: 'date', isTranslate: false },
      ],
      showNote: false,
      confirmLabel: t('notification-log.runNowDialog.ok'),
      confirmColor: 'primary',
    }, () => this.service.runNow(), {
      reload: false,
      onSuccess: (res) => {
        if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment)) return;
        const data = res?.result?.data as NotificationRunNowResultDTO | undefined;
        this.lastRun = data ?? null;
        this.gSnack.success({ title: t('notification-log.runNowDone', { candidates: data?.candidateCount ?? 0, emitted: data?.emittedCount ?? 0 }) });
        void this.load();
      },
    });
  }

  /** Khung thông tin của một loại mốc. */
  private cardInfo(r: NotificationScheduleRowDTO): CtInfoOption[] {
    const v = (value: unknown) => (value == null || value === '' ? '—' : value);
    return [
      { label: 'notification-log.schedule.activeRuleCount', value: r.activeRuleCount },
      { label: 'notification-log.schedule.lastScanAt', value: v(r.lastScanAt), cell: r.lastScanAt ? cellDateTime() : undefined },
      { label: 'notification-log.schedule.lastCandidateCount', value: v(r.lastCandidateCount) },
      { label: 'notification-log.schedule.lastEmittedCount', value: v(r.lastEmittedCount) },
      { label: 'notification-log.schedule.lastError', value: v(r.lastError), valueClass: r.lastError ? 'g-text--warning' : undefined },
      { label: 'notification-log.schedule.daySkipSince', value: v(r.daySkipSince), cell: r.daySkipSince ? cellDateTime() : undefined },
    ];
  }
}
