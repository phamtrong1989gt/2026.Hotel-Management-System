// review/stock-count-review.component.ts — M4 «Danh sách phiếu để duyệt» (screens.yaml StockCountReviewList, type: list; F-12-06 M1; route `stock-count/approve` = đích lối sửa NA-27 của #38).
// Đầu trang: «Đặt ngưỡng» (quyền StockSetting/Edit — controller ẨN, DEV CHỐT 6) · «Làm mới» · Lịch sử · trợ giúp. g-note «Ngưỡng duyệt hiện tại: [số] đồng (so từng dòng)» / «Chưa dùng ngưỡng duyệt».
// Chip Chờ duyệt (mặc định) · Đã ghi · Từ chối · Tất cả (CountReview). Máy chủ CHỈ trả phiếu đã gửi duyệt, sắp SubmittedDate tăng dần (R-12-06-31). Pill cam «Quá ngày» cạnh Ngày đếm (UI-12-06-10).
// Cột tác vụ «Mở phiếu» ⇒ M5 (fullscreen). `?id=` ⇒ lọc số phiếu + mở M5.
import { ChangeDetectionStrategy, Component, DestroyRef, Injector, OnInit } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Observable, Subscription } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';
import {
  BaseMainModuleComponent, TableColumnConfig, col, colStt, colAction, pageBtn, rowBtn, cellText, cellDate, cellDateTime, cellPill, cellUser, findNumber, findDateRange,
} from '@ui/base/base-main-module.component';
import { StatusOption } from '@ui/status-chips';
import type { ContextChange } from '@core/services/role-context.service';
import { formatMoneyVi } from '@core/utils/money.util';
import {
  STOCK_COUNT_PAGE_SIZE, STOCK_COUNT_REVIEW_ORDER, STOCK_COUNT_ROLE_ACTIONS, STOCK_COUNT_STATUS, STOCK_COUNT_STATUS_PILL, STOCK_SETTING_CONTROLLER, StockCountDTO, StockCountFormContextDTO,
} from '../stock-count.model';
import { StockCountService } from '../stock-count.service';
import { dateOnly, formatDmy, idOrNull, statusKey } from '../stock-count.util';
import { dateRangeInvalid, failClosedRoleKeys } from '../../stock-transfer/stock-transfer.util';
import { StockCountReviewDetailComponent } from '../review-detail/stock-count-review-detail.component';
import { StockCountThresholdComponent } from '../threshold/stock-count-threshold.component';

@Component({
  selector: 'app-stock-count-review',
  templateUrl: './stock-count-review.component.html',
  imports: [SharedModule, GEmptyStateComponent],
  providers: [StockCountService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class StockCountReviewComponent extends BaseMainModuleComponent<StockCountDTO, StockCountService> implements OnInit {
  override moduleName = 'StockCount';
  override tableColumnSettingKey = 'StockCountReview';
  override modulePrefix = 'stock-count';

  override columnConfigs: TableColumnConfig[] = [
    colStt(),
    col('id', { width: '100px', codeLength: 8, cell: cellText('strong'), find: { ...findNumber(), param: 'id' } }),
    col('countDate', { width: '170px', cell: cellDate(), find: { ...findDateRange(), param: 'date' } }),
    col('warehouseId', { field: 'warehouseName', width: '180px', sortable: false, cell: cellText(), find: { ...findNumber(), param: 'warehouseId' } }),
    col('status', { cell: cellPill(STOCK_COUNT_STATUS_PILL), find: { type: 'select', items: () => this.statusOptions, isNumber: true, multi: true, param: 'status' } }),
    col('reason', { width: '260px', sortable: false, cell: cellText(undefined, { wrap: true }) }),
    col('submittedUser', { width: '160px', sortable: false, cell: cellUser('submittedUserObject') }),
    col('submittedDate', { width: '160px', cell: cellDateTime() }),
    col('createdUser', { width: '160px', sortable: false, hidden: true, cell: cellUser('createdUserObject') }),
    col('thresholdAtSubmit', { width: '140px', sortable: false, hidden: true, cell: cellText() }),
    col('resolvedUser', { width: '160px', sortable: false, hidden: true, cell: cellUser('resolvedUserObject') }),
    col('resolvedDate', { width: '160px', hidden: true, cell: cellDateTime() }),
    colAction(),
  ];

  statusOptions: StatusOption[] = [];
  warehouseFilterOptions: { id: number; name: string }[] = [];
  context: StockCountFormContextDTO | null = null;
  rangeInvalid = false;

  private openId: number | null = null;
  private contextSubscription?: Subscription;
  private readonly destroyRef: DestroyRef;

  /** Gắn dịch vụ Kiểm kê, dựng form và bộ giữ RequestId của hộp. */
  constructor(injector: Injector) {
    super(injector, StockCountService);
    this.destroyRef = injector.get(DestroyRef);
    this.filterIgnoreKeys = ['status'];
    this.initStatusChips({ param: 'status', multi: true, order: STOCK_COUNT_REVIEW_ORDER }, () => this.statusOptions,
      (p) => this.service.countReview(this.convertArrayParamsToString(p) as Record<string, unknown>));
  }

  /** Cỡ trang mặc định 50 (R-12-06-31). */
  protected override get defaultPageSize(): number { return STOCK_COUNT_PAGE_SIZE; }

  /** Dựng nhãn / danh mục đã dịch rồi nạp dữ liệu ban đầu. */
  override ngOnInit() {
    this.statusOptions = STOCK_COUNT_REVIEW_ORDER.map((id) => ({ id, name: this.translate.instant(`stock-count.statusName.${statusKey(id)}`) }));
    super.ngOnInit();
  }

  /** FAIL-CLOSED quyền (RD-75): hành động khai mà DB chưa có RoleAction nhận khoá giả ⇒ nút ẩn. */
  override initGetRoleKey() {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    failClosedRoleKeys(this.roleKey, declared, STOCK_COUNT_ROLE_ACTIONS);
  }

  /** Chip mặc định «Chờ duyệt» (UI-12-06-6); `?id=` ⇒ mở M5 sau lượt tải đầu. */
  override initParams() {
    const p = this.params as Record<string, unknown>;
    if (p['status'] === undefined) p['status'] = [STOCK_COUNT_STATUS.PendingApproval];
    this.openId = idOrNull(p['id']);
  }

  /** «Xóa bộ lọc» về chip Chờ duyệt. */
  override setDefaultFind(): void {
    super.setDefaultFind();
    (this.params as Record<string, unknown>)['status'] = [STOCK_COUNT_STATUS.PendingApproval];
  }

  /** Khoảng ngày lọc sai ⇒ không gọi máy chủ, giữ lưới hiện có. */
  override searchPage(): void {
    this.rangeInvalid = dateRangeInvalid(this.params as unknown as Record<string, unknown>);
    if (this.rangeInvalid) { this.cdr.markForCheck(); return; }
    super.searchPage();
  }

  /** M4 đọc GET SearchReview (không phải SearchPaged). */
  override searchPageApi(): Observable<any> {
    this.loadContext();
    return this.service.searchReview(this.convertArrayParamsToString(this.params) as Record<string, unknown>);
  }

  /** Sau lượt tải đầu: mở hộp phiếu do tham số `id` của đường dẫn yêu cầu (một lần). */
  override afterLoadData(): void {
    super.afterLoadData();
    if (this.openId !== null) {
      const id = this.openId;
      this.openId = null;
      this.openDetail({ id } as StockCountDTO);
    }
  }

  /** Nạp ngày hệ thống, kho và CF-21 (GET GetFormContext) một lần mỗi vai trò. */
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

  /** Đổi vai trò ⇒ khách sạn khác: bỏ lọc kho / số phiếu, nạp lại ngữ cảnh và lưới. */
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

  /** Dải ngưỡng hiện tại (R-12-06-31). */
  get thresholdText(): string {
    const t = this.context?.threshold;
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

  /** Ngày đếm nhỏ hơn ngày hệ thống ⇒ pill «Quá ngày». */
  countDateText(row: StockCountDTO): string { return formatDmy(row.countDate); }

  /** Ngưỡng lúc gửi dạng tiền («—» khi trống). */
  thresholdCell(row: StockCountDTO): string { return row.thresholdAtSubmit === null || row.thresholdAtSubmit === undefined ? '—' : formatMoneyVi(row.thresholdAtSubmit); }

  readonly runSearch = (): void => this.search();

  /** Tên tham số lọc của một cột (ưu tiên `find.param`). */
  findKey(col: any): string { return col?.find?.param || this.getParamKey(col); }

  /** Ghi giá trị một ô lọc vào `params` (khoảng ngày do ô khoảng của lõi giữ Từ ≤ Đến; `searchPage` vẫn chặn khoảng sai trước khi gọi máy chủ). */
  setFindValue(col: any, value: unknown): void {
    (this.params as any)[this.findKey(col)] = value;
  }

  /** Nút trang: Đặt ngưỡng (StockSetting/Edit) · Danh sách phiếu · Lịch sử · nút chung · trợ giúp. */
  get pageActions() {
    return [
      ...(this.canSetThreshold ? [pageBtn('tune', this.translate.instant('stock-count.threshold.button'), () => this.openThreshold(), { out: true })] : []),
      pageBtn('list', this.translate.instant('stock-count.review.backToList'), () => this.openList(), { role: this.roleKey.Index, out: true }),
      this.historyPageAction,
      ...this.basePageActions,
      this.baseHelpAction,
    ];
  }

  /** Cột tác vụ «Mở phiếu» (quyền Detail). */
  get rowActions() {
    return [
      rowBtn('open_in_new', (el: StockCountDTO) => this.openDetail(el), { label: this.translate.instant('stock-count.open'), tooltip: this.translate.instant('stock-count.open'), role: this.roleKey.Detail, out: true }),
    ];
  }

  /** M5 màn phiếu để duyệt (fullscreen); đóng ⇒ nạp lại lưới + chip. */
  openDetail(row: Pick<StockCountDTO, 'id'> | null): void {
    if (!row || !this.hasRole(this.roleKey.Detail)) return;
    super.openEditDialog(StockCountReviewDetailComponent, row as StockCountDTO, 'dialog-fullscreen', () => this.search(), { moduleName: this.moduleName });
  }

  /** M6 đặt ngưỡng; lưu xong ⇒ cập nhật dải ngưỡng. */
  openThreshold(): void {
    super.openEditDialog(StockCountThresholdComponent, null, 'dialog-md', (saved: { threshold?: number | null } | null) => {
      if (saved && typeof saved === 'object' && this.context) this.context = { ...this.context, threshold: saved.threshold ?? null };
      this.cdr.markForCheck();
    }, { threshold: this.context?.threshold ?? null });
  }

  /** Về màn danh sách phiếu kiểm kê (M1). */
  openList(): void {
    void this.router.navigate(['/manage', this.roleContext.currentRoleCodePath, 'stock-count']);
  }
}
