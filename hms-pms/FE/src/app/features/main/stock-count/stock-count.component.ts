// stock-count.component.ts — M1 «Danh sách phiếu kiểm kê» (screens.yaml StockCountList, type: list; F-12-04 M1; route `stock-count` = RouterLink của sso-113).
// Đầu trang: «Lập phiếu» (quyền Create; khoá + dải «Khách sạn chưa có ngày hệ thống» khi chưa có ngày — R-12-04-9) · «Duyệt phiếu» (mở M4) · Lịch sử · trợ giúp. Hàng chip Trạng thái kèm số (Count), mặc định Tất cả.
// Cột hiện 8 (STT + 7); ẩn: Người lập · Người gửi · Người duyệt · Ngày tạo. Số dòng lệch của phiếu Nháp «—» (đếm mù — DEV CHỐT 1). KHÔNG Excel, KHÔNG chọn dòng / hàng loạt (UI-12-04-9).
// Mở từ màn tồn kho #38 (`?productId=&warehouseId=`) ⇒ mở M2 điền sẵn (R-12-04-8). Lối sửa NA-27 (`?id=`) ⇒ lọc số phiếu + mở M3. THEO KHÁCH SẠN (H1): đổi vai trò ⇒ bỏ lọc kho, nạp lại kho / ngày hệ thống.
import { ChangeDetectionStrategy, Component, DestroyRef, Injector, OnInit } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Observable, Subscription } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';
import {
  BaseMainModuleComponent, TableColumnConfig, col, colStt, colAction, pageBtn, rowBtn, cellText, cellDate, cellPill, cellUser, cellCreatedDate, findNumber, findDateRange,
} from '@ui/base/base-main-module.component';
import { StatusOption } from '@ui/status-chips';
import type { ContextChange } from '@core/services/role-context.service';
import {
  STOCK_COUNT_LIST_ORDER, STOCK_COUNT_PAGE_SIZE, STOCK_COUNT_ROLE_ACTIONS, STOCK_COUNT_STATUS_PILL, StockCountDTO, StockCountFormContextDTO, StockCountPrefill, StockCountSaveResultDTO,
} from './stock-count.model';
import { StockCountService } from './stock-count.service';
import { dateOnly, idOrNull, prefillOf, statusKey } from './stock-count.util';
import { dateRangeInvalid, failClosedRoleKeys } from '../stock-transfer/stock-transfer.util';
import { StockCountCreateComponent } from './create/stock-count-create.component';
import { StockCountFormComponent } from './form/stock-count-form.component';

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
    col('countDate', { width: '150px', cell: cellDate(), find: { ...findDateRange(), param: 'date' } }),
    // Ô lọc Kho chọn NHIỀU (#findTpl, khoá `<cột>_find`); `param` BẮT BUỘC (cột hiện tên kho — lessons #23).
    col('warehouseId', { field: 'warehouseName', width: '180px', sortable: false, cell: cellText(), find: { ...findNumber(), param: 'warehouseId' } }),
    col('status', { cell: cellPill(STOCK_COUNT_STATUS_PILL), find: { type: 'select', items: () => this.statusOptions, isNumber: true, multi: true, param: 'status' } }),
    col('reason', { width: '280px', sortable: false, cell: cellText(undefined, { wrap: true }) }),
    col('lineCount', { width: '100px', sortable: false, cell: cellText() }),
    col('diffLineCount', { width: '120px', sortable: false, cell: cellText() }),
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
      this.openCount({ id } as StockCountDTO);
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

  /** Số dòng lệch: «—» cho phiếu Nháp (đếm mù). */
  diffText(row: StockCountDTO): string { return row.diffLineCount === null || row.diffLineCount === undefined ? '—' : String(row.diffLineCount); }

  readonly runSearch = (): void => this.search();

  /** Tên tham số lọc của một cột (ưu tiên `find.param`). */
  findKey(col: any): string { return col?.find?.param || this.getParamKey(col); }

  /** Ghi giá trị một ô lọc vào `params` (khoảng ngày do ô khoảng của lõi giữ Từ ≤ Đến; `searchPage` vẫn chặn khoảng sai trước khi gọi máy chủ). */
  setFindValue(col: any, value: unknown): void {
    (this.params as any)[this.findKey(col)] = value;
  }

  /** Nút trang: Lập phiếu (Create) · Duyệt phiếu (M4) · Lịch sử · chung · trợ giúp. KHÔNG Xuất / Nhập Excel. */
  get pageActions() {
    return [
      pageBtn('fact_check', this.translate.instant('stock-count.create.button'), () => this.openCreate(null), { role: this.roleKey.Create, primary: true, out: true, disabled: this.noSystemDate } as any),
      pageBtn('verified', this.translate.instant('stock-count.review.button'), () => this.openReview(), { role: this.roleKey.Index, out: true }),
      this.historyPageAction,
      ...this.basePageActions,
      this.baseHelpAction,
    ];
  }

  /** Cột tác vụ «Mở phiếu» (quyền Detail) — bấm đúp cũng mở. */
  get rowActions() {
    return [
      rowBtn('open_in_new', (el: StockCountDTO) => this.openCount(el), { label: this.translate.instant('stock-count.open'), tooltip: this.translate.instant('stock-count.open'), role: this.roleKey.Detail, out: true }),
    ];
  }

  /** M2 lập phiếu; thành công ⇒ mở M3 của phiếu vừa lập. */
  openCreate(prefill: StockCountPrefill | null): void {
    if (this.noSystemDate) return;
    super.openEditDialog(StockCountCreateComponent, null, 'dialog-md', (saved: StockCountSaveResultDTO | null) => {
      this.search();
      if (saved && typeof saved === 'object' && saved.id) this.openCount({ id: saved.id } as StockCountDTO);
    }, { prefill });
  }

  /** M3 phiếu kiểm kê (dialog-3xl); đóng ⇒ nạp lại lưới. */
  openCount(row: Pick<StockCountDTO, 'id'> | null): void {
    if (!row || !this.hasRole(this.roleKey.Detail)) return;
    super.openEditDialog(StockCountFormComponent, row as StockCountDTO, 'dialog-3xl', () => this.search(), { moduleName: this.moduleName }, { disableClose: true } as any);
  }

  /** M4 danh sách phiếu để duyệt. */
  openReview(): void {
    void this.router.navigate(['/manage', this.roleContext.currentRoleCodePath, 'stock-count', 'approve']);
  }
}
