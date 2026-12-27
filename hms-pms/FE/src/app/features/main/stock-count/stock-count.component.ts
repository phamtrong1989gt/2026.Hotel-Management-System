// stock-count.component.ts — M1 «Danh sách phiếu kiểm kê» (screens.yaml StockCountList, type: list; F-12-04 M1; route `stock-count` = RouterLink của sso-113). MỘT danh sách cho cả đếm và duyệt (dev duyệt 2026-12-14, L1).
// Đầu trang: «Lập phiếu» (quyền Create; khoá + dải «Khách sạn chưa có ngày hệ thống» khi chưa có ngày — R-12-04-9) · «Đặt ngưỡng» (StockSetting/Edit — controller ẨN, DEV CHỐT 6) · Lịch sử · trợ giúp. Dải ngưỡng CF-21. Hàng chip Trạng thái kèm số (Count), mặc định Tất cả.
// Cột hiện 8 (STT + 7); ẩn: Người lập · Người gửi · Người duyệt · Ngày tạo. Số dòng lệch của phiếu Nháp «—» (đếm mù — DEV CHỐT 1). KHÔNG Excel, KHÔNG chọn dòng / hàng loạt (UI-12-04-9).
// Cột «Hành động» theo trạng thái: Đếm (Nháp) · Duyệt (Chờ duyệt, có quyền Duyệt / Từ chối) · Xem. Nháp ⇒ màn đếm M3; trạng thái khác ⇒ màn xem M5.
// Mở từ màn tồn kho #38 (`?productId=&warehouseId=`) ⇒ mở M2 điền sẵn (R-12-04-8). `?id=` (lối sửa NA-27, và `stock-count/approve?id=` chuyển hướng tới) ⇒ lọc số phiếu + mở đúng hộp theo trạng thái thật.
// THEO KHÁCH SẠN (H1): đổi vai trò ⇒ bỏ lọc kho, nạp lại kho / ngày hệ thống.
import { ChangeDetectionStrategy, Component, DestroyRef, Injector, OnInit } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Observable, Subscription } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';
import {
  BaseMainModuleComponent, TableColumnConfig, col, colStt, colAction, pageBtn, cellText, cellDate, cellPill, cellUser, cellCreatedDate, findNumber, findDateRange,
} from '@ui/base/base-main-module.component';
import { formatMoneyVi } from '@core/utils/money.util';
import { StatusOption } from '@ui/status-chips';
import type { ContextChange } from '@core/services/role-context.service';
import {
  STOCK_COUNT_LIST_ORDER, STOCK_COUNT_PAGE_SIZE, STOCK_COUNT_ROLE_ACTIONS, STOCK_COUNT_STATUS, STOCK_COUNT_STATUS_PILL, STOCK_SETTING_CONTROLLER, StockCountDTO, StockCountDetailDTO, StockCountFormContextDTO, StockCountPrefill,
  StockCountSaveResultDTO,
} from './stock-count.model';
import { StockCountService } from './stock-count.service';
import { StockCountListAction, dateOnly, formatDmy, idOrNull, listActionKind, prefillOf, statusKey } from './stock-count.util';
import { dateRangeInvalid, failClosedRoleKeys } from '../stock-transfer/stock-transfer.util';
import { StockCountCreateComponent } from './create/stock-count-create.component';
import { StockCountFormComponent } from './form/stock-count-form.component';
import { StockCountReviewDetailComponent } from './review-detail/stock-count-review-detail.component';
import { StockCountThresholdComponent } from './threshold/stock-count-threshold.component';

@Component({
  selector: 'app-stock-count',
  templateUrl: './stock-count.component.html',
  imports: [SharedModule, GEmptyStateComponent],
  providers: [StockCountService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class StockCountComponent extends BaseMainModuleComponent<StockCountDTO, StockCountService> implements OnInit {
  override moduleName = 'StockCount';                 // = id adm.RoleController (script sso-113)
  override tableColumnSettingKey = 'StockCount';
  override modulePrefix = 'stock-count';

  override columnConfigs: TableColumnConfig[] = [
    colStt(),
    col('id', { width: '100px', codeLength: 8, cell: cellText('strong'), find: { ...findNumber(), param: 'id' } }),
    col('countDate', { width: '170px', cell: cellDate(), find: { ...findDateRange({ compact: true }), param: 'date' } }),
    // Ô lọc Kho chọn NHIỀU, danh sách nạp sẵn từ GetFormContext; `param` BẮT BUỘC (cột hiện tên kho — lessons #23).
    col('warehouseId', { field: 'warehouseName', width: '140px', sortable: false, cell: cellText(), find: { type: 'select', items: () => this.warehouseFilterOptions, isNumber: true, multi: true, param: 'warehouseId' } }),
    // WIDTH-OK: độ rộng lõi tự tính (~127px) cắt «Chờ duyệt» ở ô lọc (decisions #25)
    col('status', { width: '160px', cell: cellPill(STOCK_COUNT_STATUS_PILL), find: { type: 'select', items: () => this.statusOptions, isNumber: true, multi: true, param: 'status' } }),
    col('reason', { width: '150px', sortable: false, cell: cellText(undefined, { wrap: true }) }),
    col('lineCount', { width: '90px', align: 'right', sortable: false, cell: cellText() }),
    col('diffLineCount', { width: '110px', align: 'right', sortable: false, cell: cellText() }),
    col('createdUser', { width: '160px', sortable: false, hidden: true, cell: cellUser('createdUserObject') }),
    col('submittedUser', { width: '160px', sortable: false, hidden: true, cell: cellUser('submittedUserObject') }),
    col('resolvedUser', { width: '160px', sortable: false, hidden: true, cell: cellUser('resolvedUserObject') }),
    col('createdDate', { width: '170px', hidden: true, cell: cellCreatedDate() }),
    colAction(),
  ];

  /** Danh mục chip / ô lọc Trạng thái (dịch sẵn). */
  statusOptions: StatusOption[] = [];
  /** Kho của ô lọc (gồm kho đã ngừng). */
  warehouseFilterOptions: { id: number; name: string }[] = [];
  /** Ngữ cảnh (ngày hệ thống, CF-21, người xem). */
  context: StockCountFormContextDTO | null = null;
  /** Khoảng ngày lọc sai ⇒ không gọi máy chủ. */
  rangeInvalid = false;

  private prefill: StockCountPrefill | null = null;
  private openId: number | null = null;
  private contextSubscription?: Subscription;
  private readonly destroyRef: DestroyRef;

  /** Gắn dịch vụ Kiểm kê, dựng form và bộ giữ RequestId của hộp. */
  constructor(injector: Injector) {
    super(injector, StockCountService);
    this.destroyRef = injector.get(DestroyRef);
    this.filterIgnoreKeys = ['status'];
    this.initStatusChips({ param: 'status', multi: true, order: STOCK_COUNT_LIST_ORDER }, () => this.statusOptions, (p) => this.service.count(p));
  }

  /** Cỡ trang mặc định 50 (R-12-04-44). */
  protected override get defaultPageSize(): number { return STOCK_COUNT_PAGE_SIZE; }

  /** Dựng nhãn / danh mục đã dịch rồi nạp dữ liệu ban đầu. */
  override ngOnInit() {
    this.statusOptions = STOCK_COUNT_LIST_ORDER.map((id) => ({ id, name: this.translate.instant(`stock-count.statusName.${statusKey(id)}`) }));
    super.ngOnInit();
  }

  /** FAIL-CLOSED quyền (RD-75). */
  override initGetRoleKey() {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    failClosedRoleKeys(this.roleKey, declared, STOCK_COUNT_ROLE_ACTIONS);
  }

  /** Sau khi đọc URL: tách tham số mở từ #38 (`productId` / `warehouseId` — không phải bộ lọc) và Id phiếu cần mở (`id`, giữ làm bộ lọc số phiếu). */
  override initParams() {
    const p = this.params as Record<string, unknown>;
    this.prefill = prefillOf(p);
    delete p['productId'];
    if (this.prefill) delete p['warehouseId'];
    this.openId = idOrNull(p['id']);
  }

  /** Khoảng ngày sai ⇒ không gọi máy chủ. */
  override searchPage(): void {
    this.rangeInvalid = dateRangeInvalid(this.params as unknown as Record<string, unknown>);
    if (this.rangeInvalid) { this.cdr.markForCheck(); return; }
    super.searchPage();
  }

  /** Nạp ngữ cảnh rồi đọc trang danh sách. */
  override searchPageApi(): Observable<any> {
    this.loadContext();
    return super.searchPageApi();
  }

  /** Sau lượt tải đầu: mở hộp do URL yêu cầu (một lần). */
  override afterLoadData(): void {
    super.afterLoadData();
    if (this.openId !== null) {
      const id = this.openId;
      this.openId = null;
      this.openById(id);
    } else if (this.prefill) {
      const prefill = this.prefill;
      this.prefill = null;
      if (this.hasRole(this.roleKey.Create)) this.openCreate(prefill);
    }
  }

  /** Nạp ngày hệ thống + kho (một lần mỗi vai trò). */
  private loadContext(): void {
    if (this.context || (this.contextSubscription && !this.contextSubscription.closed) || !this.hasRole(this.roleKey.Index)) return;
    this.contextSubscription = this.service.formContext().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (res) => {
        const ctx = this.responseAdapter.mutation(res).ok ? this.responseAdapter.payload<StockCountFormContextDTO>(res) : null;
        if (!ctx || !Array.isArray(ctx.warehouses)) return;
        this.context = { ...ctx, systemDate: dateOnly(ctx.systemDate) };
        const suffix = this.translate.instant('stock-count.stoppedSuffix');
        this.warehouseFilterOptions = ctx.warehouses.map((w) => ({ id: w.id, name: w.isActive ? w.name : `${w.name} ${suffix}` }));
        this.cdr.markForCheck();
      },
      error: () => undefined,
    });
  }

  /** Đổi vai trò ⇒ khách sạn khác: bỏ lọc kho / số phiếu, nạp lại ngữ cảnh + lưới. */
  protected override onContextChanged(change: ContextChange): void {
    this.contextSubscription?.unsubscribe();
    this.context = null;
    this.warehouseFilterOptions = [];
    if (change.kind === 'account') {
      const p = this.params as Record<string, unknown>;
      delete p['warehouseId'];
      delete p['id'];
      this.search();
    } else {
      this.loadContext();
    }
  }

  /** Khách sạn chưa có ngày hệ thống (dải thông tin, khoá Lập phiếu). */
  get noSystemDate(): boolean { return !!this.context && !this.context.systemDate; }

  /** Đang lọc theo chip trạng thái (chip không tính vào `hasActiveFilter`) ⇒ trang rỗng không được nói «chưa có phiếu». */
  get statusEmptyKey(): string | null {
    const raw = (this.params as Record<string, unknown> | undefined)?.['status'];
    const ids = (Array.isArray(raw) ? raw : raw === undefined || raw === null || raw === '' ? [] : String(raw).split(',')).map(Number);
    if (ids.length === 0) return null;
    return ids.length === 1 && ids[0] === STOCK_COUNT_STATUS.PendingApproval ? 'stock-count.review.empty' : 'stock-count.emptyFiltered';
  }

  /** Số dòng lệch: «—» cho phiếu Nháp (đếm mù). */
  diffText(row: StockCountDTO): string { return row.diffLineCount === null || row.diffLineCount === undefined ? '—' : String(row.diffLineCount); }

  /** Ngày đếm dd/MM/yyyy (kèm pill «Quá ngày» ở ô khi phiếu Chờ duyệt đã qua ngày). */
  countDateText(row: StockCountDTO): string { return formatDmy(row.countDate); }

  /** Dải ngưỡng duyệt hiện tại (F-12-06). */
  get thresholdText(): string {
    if (!this.context) return this.translate.instant('stock-count.review.thresholdPending');
    const t = this.context.threshold;
    return t === null || t === undefined
      ? this.translate.instant('stock-count.review.noThreshold')
      : this.translate.instant('stock-count.review.threshold', { value: formatMoneyVi(t) });
  }

  /** Quyền đặt ngưỡng: `StockSetting/Edit` (controller ẨN — DEV CHỐT 6); RoleAction chưa có ⇒ ẩn (fail-closed). */
  get canSetThreshold(): boolean {
    const actions = (this.categoryData?.roleControllers ?? []).find((m: any) => m.id === STOCK_SETTING_CONTROLLER)?.roleActions ?? [];
    const edit = actions.find((a: any) => a.actionName === 'Edit');
    return !!edit?.hashRole && this.hasRole(edit.hashRole);
  }

  /** Nút trang: Lập phiếu (Create) · Đặt ngưỡng (StockSetting/Edit) · Lịch sử · chung · trợ giúp. KHÔNG Xuất / Nhập Excel. */
  get pageActions() {
    return [
      pageBtn('fact_check', this.translate.instant('stock-count.create.button'), () => this.openCreate(null), { role: this.roleKey.Create, primary: true, out: true, disabled: this.noSystemDate } as any),
      ...(this.canSetThreshold ? [pageBtn('tune', this.translate.instant('stock-count.threshold.button'), () => this.openThreshold(), { out: true })] : []),
      this.historyPageAction,
      ...this.basePageActions,
      this.baseHelpAction,
    ];
  }

  /** Chữ nút dòng: Đếm / Duyệt / Xem theo trạng thái và quyền (L2). */
  actionKind(row: StockCountDTO): StockCountListAction {
    return listActionKind(row.status, {
      count: this.hasRole(this.roleKey.Edit) || this.hasRole(this.roleKey.Post), resolve: this.hasRole(this.roleKey.Approve) || this.hasRole(this.roleKey.Reject),
    });
  }

  /** M2 lập phiếu; thành công ⇒ mở M3 của phiếu vừa lập. */
  openCreate(prefill: StockCountPrefill | null): void {
    if (this.noSystemDate) return;
    super.openEditDialog(StockCountCreateComponent, null, 'dialog-md', (saved: StockCountSaveResultDTO | null) => {
      this.search();
      if (saved && typeof saved === 'object' && saved.id) this.openCount({ id: saved.id } as StockCountDTO);
    }, { prefill });
  }

  /** Một cửa mở phiếu (quyền Detail): Nháp ⇒ màn đếm; trạng thái khác ⇒ màn xem. */
  openRow(row: StockCountDTO | null): void {
    if (!row || !this.hasRole(this.roleKey.Detail)) return;
    if (row.status === STOCK_COUNT_STATUS.Draft) this.openCount(row);
    else this.openView(row);
  }

  /** Mở từ `?id=`: đọc đầu phiếu lấy trạng thái thật rồi mở đúng hộp; đọc lỗi ⇒ màn đếm (hộp tự báo «không còn»). */
  private openById(id: number): void {
    if (!this.hasRole(this.roleKey.Detail)) return;
    this.service.detail(id).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (res) => {
        const dto = this.responseAdapter.mutation(res).ok ? this.responseAdapter.payload<StockCountDetailDTO>(res) : null;
        if (dto) this.openRow(dto);
        else this.openCount({ id } as StockCountDTO);
      },
      error: () => this.openCount({ id } as StockCountDTO),
    });
  }

  /** M3 phiếu kiểm kê đang đếm (dialog-3xl); đóng ⇒ nạp lại lưới. Kết quả `view` = phiếu đã rời Nháp ⇒ mở màn xem (L8). */
  openCount(row: Pick<StockCountDTO, 'id'>): void {
    if (!this.hasRole(this.roleKey.Detail)) return;
    super.openEditDialog(StockCountFormComponent, row as StockCountDTO, 'dialog-3xl', (result: unknown) => {
      this.search();
      if (result === 'view') this.openView(row);
    }, { moduleName: this.moduleName });
  }

  /** M5 màn xem / duyệt (fullscreen); đóng ⇒ nạp lại lưới + chip. */
  openView(row: Pick<StockCountDTO, 'id'>): void {
    if (!this.hasRole(this.roleKey.Detail)) return;
    super.openEditDialog(StockCountReviewDetailComponent, row as StockCountDTO, 'dialog-fullscreen', () => this.search(), { moduleName: this.moduleName });
  }

  /** M6 đặt ngưỡng; lưu xong ⇒ cập nhật dải ngưỡng. */
  openThreshold(): void {
    super.openEditDialog(StockCountThresholdComponent, null, 'dialog-md', (saved: { threshold?: number | null } | null) => {
      if (saved && typeof saved === 'object' && this.context) this.context = { ...this.context, threshold: saved.threshold ?? null };
      this.cdr.markForCheck();
    }, { threshold: this.context?.threshold ?? null });
  }
}
