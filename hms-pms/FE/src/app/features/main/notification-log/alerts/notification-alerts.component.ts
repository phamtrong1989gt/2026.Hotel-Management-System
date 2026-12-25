// alerts/notification-alerts.component.ts — M7 «Cảnh báo vận hành» (screens.yaml NotificationAlertList; F-14-06 R-14-06-18…27). Route `notification-log/alerts` — quyền Alerts.
// Hàng tab (tab Cảnh báo kèm «N mới») · nút «Đánh dấu đã xem» (quyền MarkSeen; khoá khi không có cảnh báo mới / đang xử lý — R-14-06-25) · dải g-note «chưa đóng ngày» (R-14-06-27, không tính vào huy hiệu).
// Lưới chỉ đọc: Thời điểm (khoảng ngày BẮT BUỘC, mặc định 7 ngày; khoá BE fromDate / toDate) · Loại cảnh báo (sáu loại; khoá triggerCode) · Tiêu đề (dòng lỗi dựng nội dung ⇒ nhãn «Lỗi dựng nội dung» — R-14-06-15)
// · Cảnh báo cao (lọc «Chỉ cảnh báo cao», khoá onlyHighAlert — R-14-06-20). Bấm đúp / «Xem» ⇒ M8. KHÔNG Thêm / Sửa / Xoá / Xuất (R-14-06-21). Không adm.Log (R-14-06-26).
// Khoảng ngày sai (> 92 ngày / ngược / thiếu một đầu) ⇒ MÁY CHỦ kiểm (NotificationLogRules.ValidateRange — R-14-06-19); KHÔNG vẽ chữ lỗi dưới ô lọc (kinds/list.md «Lỗi của ô lọc», UL34).
import { ChangeDetectionStrategy, Component, DestroyRef, Injector, OnInit } from '@angular/core';
import { Observable, firstValueFrom } from 'rxjs';
import type { ContextChange } from '@core/services/role-context.service';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';
import {
  BaseMainModuleComponent, TableColumnConfig, cellDateTime, cellText, col, colAction, colStt, rowBtn,
} from '@ui/base/base-main-module.component';
import type { StatusOption } from '@ui/status-chips/status-chips.state';
import { ALERT_TRIGGERS, NOTIFICATION_LOG_ROLE_ACTIONS, NOTIFICATION_PAGE_SIZE, NOTIFICATION_PAGE_SIZES, NotificationAlertDTO, NotificationAlertSummaryDTO } from '../notification-log.model';
import { NotificationLogService } from '../notification-log.service';
import { badgeText, defaultRange, failClosedRoleKeys, mustStop } from '../notification-log.util';
import { NotificationLogTabRoles, NotificationLogTabsComponent } from '../parts/notification-log-tabs.component';
import { NotificationAlertDetailComponent } from './notification-alert-detail.component';

@Component({
  selector: 'app-notification-alerts',
  templateUrl: './notification-alerts.component.html',
  imports: [SharedModule, GEmptyStateComponent, NotificationLogTabsComponent],
  providers: [NotificationLogService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class NotificationAlertsComponent extends BaseMainModuleComponent<NotificationAlertDTO, NotificationLogService> implements OnInit {
  override moduleName = 'NotificationLog';
  override modulePrefix = 'notification-log';
  override tableColumnSettingKey = 'NotificationAlert';
  override pageSizeOptions = NOTIFICATION_PAGE_SIZES;
  /** Máy chủ kiểm bộ lọc (khoảng ngày quá dài — `NotificationLogRules`) ⇒ câu từ chối hiện ở vùng rỗng của lưới (lõi, 2026-12-05), không tự vẽ chữ lỗi dưới ô lọc (UL34). */
  protected override showSearchRejection = true;

  triggerOptions: StatusOption[] = [];
  summary: NotificationAlertSummaryDTO | null = null;
  marking = false;

  private destroyed = false;

  override columnConfigs: TableColumnConfig[] = [
    colStt(),
    col('createdDate', { width: '150px', cell: cellDateTime(), find: { type: 'daterange', param: 'fromDate' } }),
    col('triggerName', { width: '230px', sortable: false, cell: cellText(), find: { type: 'select', items: () => this.triggerOptions, param: 'triggerCode' } }),
    col('renderedSubject', { width: '380px', sortable: false, cell: cellText() }),
    col('isHighAlert', { sortable: false, cell: cellText() }),   // nhãn «Cao» vẽ ở #cellTpl qua khoá i18n; lọc bằng MỘT chip bật/tắt «Chỉ cảnh báo cao» (R-14-06-20)
    colAction(),
  ];

  /** Gắn dịch vụ. */
  constructor(injector: Injector) {
    super(injector, NotificationLogService);
    injector.get(DestroyRef).onDestroy(() => { this.destroyed = true; });
    this.filterIgnoreKeys = ['fromDate', 'toDate'];   // khoảng ngày luôn có (bắt buộc)
  }

  /** Cỡ trang mặc định 50. */
  protected override get defaultPageSize(): number { return NOTIFICATION_PAGE_SIZE; }

  /** FAIL-CLOSED quyền (RD-75). */
  override initGetRoleKey(): void {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    failClosedRoleKeys(this.roleKey, declared, NOTIFICATION_LOG_ROLE_ACTIONS);
  }

  /** Danh mục loại cảnh báo (đã dịch) rồi vòng đời lớp nền; nạp huy hiệu. */
  override ngOnInit(): void {
    this.triggerOptions = ALERT_TRIGGERS.map((code) => ({ id: code, name: this.translate.instant(`notification-log.triggers.${code}`) }));
    super.ngOnInit();
    void this.loadSummary();
  }

  /** Mở màn: thiếu khoảng ngày ⇒ 7 ngày gần nhất (R-14-06-18). */
  override initParams(): void {
    super.initParams();
    this.ensureRange();
  }

  /** Đổi tài khoản / khách sạn ⇒ nạp lại (lessons #25). */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account') { this.search(); void this.loadSummary(); }
  }

  /** Đường tải DUY NHẤT: khoảng ngày trống ⇒ về 7 ngày; khoảng sai do MÁY CHỦ kiểm (R-14-06-19) — không vẽ chữ lỗi dưới ô lọc (UL34). */
  override searchPage(): void {
    this.ensureRange();
    super.searchPage();
  }

  /** GET SearchAlerts (quyền Alerts). */
  override searchPageApi(): Observable<any> {
    return this.service.searchAlerts(this.convertArrayParamsToString(this.params));
  }

  readonly runSearch = (): void => this.search();

  /** Chip «Chỉ cảnh báo cao» đang bật (khoá BE onlyHighAlert — R-14-06-20, bộ lọc không lưu). */
  get onlyHigh(): boolean { return this.params['onlyHighAlert'] === true || this.params['onlyHighAlert'] === 'true'; }

  /** Bật / tắt chip «Chỉ cảnh báo cao» rồi tải lại. */
  toggleOnlyHigh(): void {
    if (this.onlyHigh) delete this.params['onlyHighAlert']; else this.params['onlyHighAlert'] = true;
    this.search();
  }

  /** Ghi một đầu của ô lọc Thời điểm. */
  setDate(key: 'fromDate' | 'toDate', value: string | null): void {
    if (value) this.params[key] = value; else delete this.params[key];
  }

  /** Khoá tham số của ô lọc cột (`find.param` — lessons #23). */
  findKey(column: any): string { return column?.find?.param || this.getParamKey(column); }
  /** Ghi giá trị ô lọc cột. */
  setFindValue(column: any, value: unknown): void { this.params[this.findKey(column)] = value; }

  /** Quyền xem của ba tab. */
  get tabRoles(): NotificationLogTabRoles {
    return { log: this.hasRole(this.roleKey['Index']), schedule: this.hasRole(this.roleKey['Schedule']), alerts: this.hasRole(this.roleKey['Alerts']) };
  }

  /** Chữ huy hiệu «N cảnh báo mới» (tối đa «99+»). */
  get badge(): string { return badgeText(this.summary?.newAlertCount); }

  /** Đầu trang: Đánh dấu đã xem (MarkSeen) · nút chung · Trợ giúp. */
  get pageActions() {
    const label = this.translate.instant('notification-log.markSeen');
    return [
      { label, icon: 'done_all', out: true, tooltip: label, role: this.roleKey['MarkSeen'], disabled: this.marking || !this.summary?.newAlertCount, loading: this.marking, click: () => void this.markSeen() },
      ...this.basePageActions,
      this.baseHelpAction,
    ];
  }

  /** Hành động dòng: «Xem» (quyền Alerts). */
  get rowActions() {
    const view = this.translate.instant('notification-log.view');
    return [rowBtn('visibility', (el: NotificationAlertDTO) => this.openDetail(el), { label: view, tooltip: view, role: this.roleKey['Alerts'], out: true, readSafe: true })];
  }

  /** M8 — nội dung cảnh báo (dialog-md). */
  openDetail(row: NotificationAlertDTO | null): void {
    if (!row || !this.hasRole(this.roleKey['Alerts'])) return;
    this.openEditDialogAny(NotificationAlertDetailComponent, { id: row.id }, 'dialog-md', () => undefined, undefined, { disableClose: false });
  }

  /** Đặt mốc đã xem (R-14-06-25) rồi cập nhật huy hiệu. */
  async markSeen(): Promise<void> {
    if (this.marking || !this.hasRole(this.roleKey['MarkSeen'])) return;
    const turn = this.roleContext.currentDepartment;
    this.marking = true;
    try {
      const res = await firstValueFrom(this.service.markSeen());
      if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment)) return;
      if (res?.status && res.data) this.summary = res.data;
      else this.gSnack.error({ title: res?.message || this.translate.instant('notification-log.failed') });
    } catch {
      if (!this.destroyed) this.gSnack.error({ title: this.translate.instant('notification-log.failed') });
    } finally {
      this.marking = false;
      if (!this.destroyed) this.cdr.markForCheck();
    }
  }

  /** Thiếu cả hai đầu khoảng ngày (mở màn / «Xóa bộ lọc») ⇒ 7 ngày gần nhất (R-14-04-52 — khoảng ngày bắt buộc). */
  private ensureRange(): void {
    if (!this.params['fromDate'] && !this.params['toDate']) Object.assign(this.params, defaultRange());
  }

  /** Nạp huy hiệu + dải «chưa đóng ngày» (GET AlertSummary); lỗi ⇒ không huy hiệu; dừng nếu rời màn / đổi khách sạn (lessons #25). */
  private async loadSummary(): Promise<void> {
    const turn = this.roleContext.currentDepartment;
    try {
      const res = await firstValueFrom(this.service.alertSummary());
      if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment)) return;
      this.summary = res?.status ? (res.data ?? null) : null;
    } catch {
      this.summary = null;
    }
    this.cdr.markForCheck();
  }
}
