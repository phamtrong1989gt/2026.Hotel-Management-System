// notification-log.component.ts — M1 «Nhật ký gửi thông báo» (screens.yaml NotificationLogList; F-14-04 R-14-04-51, 52; UI-14-04-1…5, 12). Route `notification-log` (tab mặc định — quyền Index).
// Hàng tab (U21) · hàng chip Trạng thái + số đếm (GET Count, cùng bộ lọc trừ Status) · lưới STT + 8 cột (Lần gửi ẩn mặc định) · lọc ở tiêu đề cột: Thời điểm (khoảng ngày BẮT BUỘC, mặc định 7 ngày; khoá BE
// fromDate / toDate — lessons #23), Loại thông báo, Kênh, Lý do, Địa chỉ nhận / mã đặt phòng (MỘT khoá BE searchText ≥ 3 ký tự — BE khớp địa chỉ CHỨA hoặc mã đặt phòng BẰNG). Lỗi lọc (khoảng > 92 ngày / ngược / thiếu một đầu, ô tìm < 3 ký tự) ⇒ MÁY CHỦ kiểm
// (NotificationLogRules — cùng câu R-14-04-52); KHÔNG vẽ chữ lỗi dưới ô lọc (kinds/list.md «Lỗi của ô lọc», UL34 — `g-cell-find` chưa có khe lỗi).
// KHÔNG Thêm / Sửa / Xoá / Xuất / Nhập / chọn dòng (R-14-04-4, DEV CHỐT 4). Bấm đúp / «Xem» ⇒ M2 (dialog-xl, quyền Detail).
import { ChangeDetectionStrategy, Component, DestroyRef, Injector, OnInit } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import type { ContextChange } from '@core/services/role-context.service';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';
import {
  BaseMainModuleComponent, TableColumnConfig, cellDateTime, cellNumber, cellPill, cellText, col, colAction, colStt, rowBtn,
} from '@ui/base/base-main-module.component';
import type { StatusOption } from '@ui/status-chips/status-chips.state';
import {
  LOG_STATUS_ORDER, NOTIFICATION_CHANNEL, NOTIFICATION_LOG_ROLE_ACTIONS, NOTIFICATION_PAGE_SIZE, NOTIFICATION_PAGE_SIZES, NOTIFICATION_TRIGGERS, NotificationLogDTO,
} from './notification-log.model';
import { NotificationLogService } from './notification-log.service';
import { CHANNEL_PILL, LOG_STATUS_PILL, createDetailCloseTracker, defaultRange, failClosedRoleKeys, mustStop } from './notification-log.util';
import { NotificationLogTabRoles, NotificationLogTabsComponent } from './parts/notification-log-tabs.component';
import { NotificationLogDetailComponent } from './detail/notification-log-detail.component';

@Component({
  selector: 'app-notification-log',
  templateUrl: './notification-log.component.html',
  imports: [SharedModule, GEmptyStateComponent, NotificationLogTabsComponent],
  providers: [NotificationLogService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class NotificationLogComponent extends BaseMainModuleComponent<NotificationLogDTO, NotificationLogService> implements OnInit {
  override moduleName = 'NotificationLog';
  override modulePrefix = 'notification-log';
  override tableColumnSettingKey = 'NotificationLog';
  override pageSizeOptions = NOTIFICATION_PAGE_SIZES;
  /** Máy chủ kiểm bộ lọc (khoảng > 92 ngày, từ khoá < 3 ký tự — `NotificationLogRules`) ⇒ câu từ chối hiện ở vùng rỗng của lưới (lõi, 2026-12-05), không tự vẽ chữ lỗi dưới ô lọc (UL34). */
  protected override showSearchRejection = true;

  /** Chip trạng thái (đã dịch). */
  statusOptions: StatusOption[] = [];
  /** Danh mục ô lọc Loại / Kênh / Lý do (đã dịch). */
  triggerOptions: StatusOption[] = [];
  channelOptions: StatusOption[] = [];
  reasonOptions: StatusOption[] = [];

  private destroyed = false;

  override columnConfigs: TableColumnConfig[] = [
    colStt(),
    col('createdDate', { width: '210px', cell: cellDateTime(), find: { type: 'daterange', param: 'fromDate' } }),
    col('triggerName', { width: '190px', sortable: false, cell: cellText(), find: { type: 'select', items: () => this.triggerOptions, param: 'triggerCode' } }),
    col('channel', { sortable: false, cell: cellPill(CHANNEL_PILL), find: { type: 'select', items: () => this.channelOptions, param: 'channel', isNumber: true } }),
    col('status', { cell: cellPill(LOG_STATUS_PILL) }),
    col('reasonName', { hidden: true, width: '210px', sortable: false, cell: cellText(), find: { type: 'select', items: () => this.reasonOptions, param: 'reasonCode' } }),
    col('recipientAddress', { width: '230px', sortable: false, cell: cellText(), find: { type: 'text', param: 'searchText' } }),
    col('bookingReference', { hidden: true, width: '150px', sortable: false, codeLength: 13, cell: cellText() }),
    col('attemptNo', { sortable: false, hidden: true, cell: cellNumber() }),
    colAction(),
  ];

  /** Gắn dịch vụ, bật hàng chip Trạng thái (chọn một — GET Count cùng bộ lọc, bỏ status). */
  constructor(injector: Injector) {
    super(injector, NotificationLogService);
    injector.get(DestroyRef).onDestroy(() => { this.destroyed = true; });
    this.filterIgnoreKeys = ['status', 'fromDate', 'toDate'];   // khoảng ngày luôn có (bắt buộc) — không tính là «đang lọc»
    this.initStatusChips({ param: 'status', multi: false, order: LOG_STATUS_ORDER }, () => this.statusOptions, (p) => this.service.count(p));
  }

  /** Cỡ trang mặc định 50 (máy chủ từ chối > 100). */
  protected override get defaultPageSize(): number { return NOTIFICATION_PAGE_SIZE; }

  /** FAIL-CLOSED quyền (RD-75) cho bảy hành động của controller NotificationLog. */
  override initGetRoleKey(): void {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    failClosedRoleKeys(this.roleKey, declared, NOTIFICATION_LOG_ROLE_ACTIONS);
  }

  /** Danh mục đã dịch rồi vòng đời lớp nền; nạp mã lý do (GET Catalog). */
  override ngOnInit(): void {
    const t = (k: string) => this.translate.instant(k);
    this.statusOptions = LOG_STATUS_ORDER.map((id) => ({ id, name: t(`notification-log.statuses.${id}`) }));
    this.triggerOptions = NOTIFICATION_TRIGGERS.map((code) => ({ id: code, name: t(`notification-log.triggers.${code}`) }));
    this.channelOptions = Object.values(NOTIFICATION_CHANNEL).map((id) => ({ id, name: t(`notification-log.channels.${id}`) }));
    super.ngOnInit();
    void this.loadReasons();
  }

  /** Mở màn: thiếu khoảng ngày ⇒ 7 ngày gần nhất (R-14-04-51). */
  override initParams(): void {
    super.initParams();
    this.ensureRange();
  }

  /** Đổi tài khoản / khách sạn ⇒ nạp lại lưới + danh mục (lessons #25). */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account') {
      void this.loadReasons();
      this.search();
    }
  }

  /** Đường tải DUY NHẤT của lưới: khoảng ngày trống ⇒ về 7 ngày («Xóa bộ lọc»); khoảng / ô tìm sai do MÁY CHỦ kiểm (R-14-04-52) — không vẽ chữ lỗi dưới ô lọc (UL34). */
  override searchPage(): void {
    this.ensureRange();
    super.searchPage();
  }

  readonly runSearch = (): void => this.search();

  /** Ghi một đầu của ô lọc Thời điểm (khoá BE fromDate / toDate, yyyy-MM-dd). */
  setDate(key: 'fromDate' | 'toDate', value: string | null): void {
    if (value) this.params[key] = value; else delete this.params[key];
  }

  /** Khoá tham số của ô lọc cột (`find.param` — lessons #23). */
  findKey(column: any): string { return column?.find?.param || this.getParamKey(column); }
  /** Ghi giá trị ô lọc cột vào tham số tìm kiếm. */
  setFindValue(column: any, value: unknown): void { this.params[this.findKey(column)] = value; }

  /** Nút đầu trang: Trợ giúp (màn chỉ đọc — KHÔNG Thêm / Xuất; Lịch sử ở hộp M2). */
  get pageActions() { return [...this.basePageActions, this.baseHelpAction]; }

  /** Quyền xem của ba tab. */
  get tabRoles(): NotificationLogTabRoles {
    return { log: this.hasRole(this.roleKey['Index']), schedule: this.hasRole(this.roleKey['Schedule']), alerts: this.hasRole(this.roleKey['Alerts']) };
  }

  /** Hành động dòng: «Xem» (quyền Detail). */
  get rowActions() {
    const view = this.translate.instant('notification-log.view');
    return [rowBtn('visibility', (el: NotificationLogDTO) => this.openDetail(el), { label: view, tooltip: view, role: this.roleKey['Detail'], out: true, readSafe: true })];
  }

  /**
   * M2 — hộp chi tiết (dialog-xl). Đã gửi lại trong hộp ⇒ đóng bằng NÚT, Esc hay bấm ra ngoài đều nạp lại lưới (Esc / bấm ra ngoài trả `undefined`, không mang cờ — hộp báo qua `onChanged`;
   * review 2026-12-24 R8). Nạp lại bằng `searchPage()`: giữ trang, giữ dòng cũ cho tới khi dòng mới về (không nháy). Hộp đóng vì đổi khách sạn (`null`) ⇒ lưới đã tự nạp, không nạp thêm.
   */
  openDetail(row: NotificationLogDTO | null): void {
    if (!row || !this.hasRole(this.roleKey['Detail'])) return;
    const closing = createDetailCloseTracker();
    this.openEditDialogAny(NotificationLogDetailComponent, { id: row.id }, 'dialog-xl', (closeData: unknown) => { if (closing.shouldReload(closeData) && !this.destroyed) this.searchPage(); }, { onChanged: () => closing.markChanged() }, { disableClose: false });
  }

  /** Thiếu cả hai đầu khoảng ngày (mở màn / «Xóa bộ lọc») ⇒ 7 ngày gần nhất (R-14-04-52 — khoảng ngày bắt buộc). */
  private ensureRange(): void {
    if (!this.params['fromDate'] && !this.params['toDate']) Object.assign(this.params, defaultRange());
  }

  /** Nạp danh mục mã lý do cho ô lọc (GET Catalog); lỗi ⇒ ô lọc rỗng; dừng nếu rời màn / đổi khách sạn (lessons #25). */
  private async loadReasons(): Promise<void> {
    const turn = this.roleContext.currentDepartment;
    try {
      const res = await firstValueFrom(this.service.catalog());
      if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment)) return;
      this.reasonOptions = (res?.data?.reasonCodes ?? []).map((x) => ({ id: x.code, name: x.name }));
    } catch {
      this.reasonOptions = [];
    }
    this.cdr.markForCheck();
  }
}
