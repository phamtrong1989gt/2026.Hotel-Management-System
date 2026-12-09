// movement/stock-movement.component.ts — M2 «Danh sách sổ biến động» (screens.yaml StockMovementList, type: list, CHỈ ĐỌC; F-12-02). Route `stock/movement` — cùng controller Stock (quyền Index / Detail / Receive).
// Đầu trang: hàng tab chung (tab «Sổ biến động»); nút «Nhập kho» (chính, quyền Receive — M4), «Chuyển kho» (viền, #40 — UI-12-02-5), nút chung của lõi, trợ giúp. KHÔNG Xuất / Lịch sử / chọn dòng (UI-12-02-9).
// Hàng chip Loại có số đếm qua Count (UI-12-02-3). Tìm ở TIÊU ĐỀ CỘT (R-12-02-11, 14): Ngày (khoảng) · Sản phẩm (chọn một, tìm qua API — mọi sản phẩm kể cả đã tắt theo dõi) · Kho (chọn nhiều, kèm «(đã ngừng)») ·
// Loại (đồng bộ chip) · Nguồn (Thủ công / Tự sinh). Từ > Đến ⇒ lỗi dưới ô ngày và KHÔNG gọi máy chủ (R-12-02-12). Thay đổi tồn có dấu rõ, không tô đỏ (UI-12-02-7).
// Cột tác vụ: «Xem» (M3) + menu ⋮ «Xem tồn» (M1 lọc sản phẩm) · «Xem giao dịch» (dòng Tự sinh — hộp giao dịch của MOD-08). Bấm đúp ⇒ M3. «Phiếu kiểm kê» (#39) chưa có màn ⇒ chưa có nút (GAP).

import { Component, Injector, DestroyRef, ChangeDetectionStrategy, OnInit } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Observable, Subscription } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';
import {
  BaseMainModuleComponent, TableColumnConfig,
  col, colStt, colAction, pageBtn, rowBtn, cellText, cellDate, cellUser, cellCreatedDate, cellPill, findNumber, findDateRange, findSelectApi,
} from '@ui/base/base-main-module.component';
import { StatusOption } from '@ui/status-chips';
import type { ContextChange } from '@core/services/role-context.service';
import { formatMoneyVi } from '@core/utils/money.util';
import { STOCK_DECIMALS, STOCK_MOVEMENT_TYPE, STOCK_PAGE_SIZE, STOCK_PRODUCT_FILTER_API, STOCK_ROLE_ACTIONS, STOCK_SOURCE, StockMovementDTO } from '../stock.model';
import { StockService } from '../stock.service';
import { WarehouseOption, codeList, dateRangeInvalid, failClosedRoleKeys, formContextOf, idList, signedChange, warehouseLabel, warehouseOptions, stableList } from '../stock.util';
import { StockTabsComponent } from '../parts/stock-tabs.component';
import { openSourceTransaction } from '../parts/stock-transaction';
import { StockReceiveFormComponent } from '../receive/stock-receive-form.component';
import { StockMovementDetailComponent } from '../movement-detail/stock-movement-detail.component';

/** Pill Loại của sổ (pill xám có biểu tượng — F-12-02 M1). Chữ Việt nguyên văn + khoá dịch (luật PILL-01). */
export const STOCK_TYPE_PILL = {
  [STOCK_MOVEMENT_TYPE.Import]: { text: 'Nhập kho', textKey: 'stock.types.0', icon: 'login', color: 'muted' as const },
  [STOCK_MOVEMENT_TYPE.Export]: { text: 'Xuất kho', textKey: 'stock.types.1', icon: 'logout', color: 'muted' as const },
  [STOCK_MOVEMENT_TYPE.Adjustment]: { text: 'Điều chỉnh', textKey: 'stock.types.2', icon: 'tune', color: 'muted' as const },
};

/** Pill Nguồn (Thủ công / Tự sinh) theo `IsAuto` (R-12-02-7). */
export const STOCK_SOURCE_PILL = {
  false: { text: 'Thủ công', textKey: 'stock.sources.0', icon: 'edit_note', color: 'muted' as const },
  true: { text: 'Tự sinh', textKey: 'stock.sources.1', icon: 'autorenew', color: 'muted' as const },
};

@Component({
  selector: 'app-stock-movement',
  templateUrl: './stock-movement.component.html',
  imports: [SharedModule, GEmptyStateComponent, StockTabsComponent],
  providers: [StockService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class StockMovementComponent extends BaseMainModuleComponent<StockMovementDTO, StockService> implements OnInit {
  override moduleName = 'Stock';                         // = id adm.RoleController (script sso-106)
  override tableColumnSettingKey = 'StockMovement';      // khoá lưu cấu hình cột riêng của M2
  override modulePrefix = 'stock';

  // Cột theo screens.yaml StockMovementList.columns. Máy chủ sắp Id · Date · Type · Quantity · CreatedDate (api.yaml SearchPaged) ⇒ cột khác `sortable: false`.
  override columnConfigs: TableColumnConfig[] = [
    colStt(),
    col('date', { width: '150px', cell: cellDate(), find: findDateRange() }),
    // `param` BẮT BUỘC (lessons #23): cột khai bằng tên hiển thị, không có `param` thì lõi gửi `productName` / `warehouseName` — máy chủ bỏ qua, lọc vô tác dụng.
    col('productName', { width: '240px', sortable: false, cell: cellText('strong'), find: findSelectApi(STOCK_PRODUCT_FILTER_API, { param: 'productId' }) }),
    col('warehouseName', { width: '180px', sortable: false, cell: cellText(), find: { ...findNumber(), param: 'warehouseId' } }),
    col('type', { width: '140px', cell: cellPill(STOCK_TYPE_PILL), find: { ...findNumber(), param: 'type' } }),
    col('quantity', { width: '120px', cell: cellText() }),
    col('stockChange', { width: '130px', sortable: false, cell: cellText() }),
    col('isAuto', { width: '120px', sortable: false, cell: cellPill(STOCK_SOURCE_PILL), find: { ...findNumber(), param: 'source' } }),
    col('transferId', { width: '130px', hidden: true, sortable: false, cell: cellText() }),
    col('note', { width: '240px', hidden: true, sortable: false, cell: cellText(undefined, { wrap: true }) }),
    col('createdUser', { width: '160px', hidden: true, sortable: false, cell: cellUser('createdUserObject') }),
    col('createdDate', { width: '170px', hidden: true, cell: cellCreatedDate() }),
    colAction(),
  ];

  /** Khoảng ngày đang lọc sai (Từ > Đến — chỉ tới được qua tham số, ô khoảng của lõi không cho chọn): chặn gọi (R-12-02-12). */
  rangeInvalid = false;

  /** Danh sách kho cho ô lọc (gồm kho đã ngừng kèm nhãn). */
  warehouseFilterOptions: WarehouseOption[] = [];

  /** Danh mục tĩnh của Loại (chip + ô lọc) và Nguồn (ô lọc). */
  typeOptions: StatusOption[] = [];
  sourceOptions: StatusOption[] = [];

  private warehousesLoaded = false;
  private warehouseSubscription?: Subscription;

  /** Gắn StockService vào lớp nền rồi bật hàng chip Loại (đếm qua GET Count, chọn nhiều). */
  constructor(injector: Injector) {
    super(injector, StockService);
    this.initStatusChips({ param: 'type', multi: true }, () => this.typeOptions, (p) => this.service.count(p));
  }

  /** Cỡ trang mặc định 50 (R-12-02-13). */
  protected override get defaultPageSize(): number { return STOCK_PAGE_SIZE; }

  /** Dựng danh mục tĩnh đã dịch rồi chạy vòng đời lớp nền. */
  override ngOnInit() {
    this.typeOptions = Object.values(STOCK_MOVEMENT_TYPE).map((id) => ({ id, name: this.translate.instant(`stock.types.${id}`) }));
    this.sourceOptions = Object.values(STOCK_SOURCE).map((id) => ({ id, name: this.translate.instant(`stock.sources.${id}`) }));
    super.ngOnInit();
  }

  /** FAIL-CLOSED quyền (RD-75). */
  override initGetRoleKey() {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    failClosedRoleKeys(this.roleKey, declared, STOCK_ROLE_ACTIONS);
  }

  /** Đường tải DUY NHẤT của lưới: khoảng ngày sai ⇒ không gọi máy chủ (R-12-02-12), giữ lưới hiện có. */
  override searchPage(): void {
    this.rangeInvalid = dateRangeInvalid(this.params as unknown as Record<string, unknown>);
    if (this.rangeInvalid) {
      this.cdr.markForCheck();
      return;
    }
    super.searchPage();
  }

  /** Nạp luôn danh sách kho cho ô lọc nếu chưa có rồi gọi SearchPaged của lớp nền. */
  override searchPageApi(): Observable<any> {
    this.loadWarehouses();
    return super.searchPageApi();
  }

  /** Nạp danh sách kho (GET GetFormContext) một lần mỗi vai trò; thiếu quyền Index thì không gọi. */
  private loadWarehouses(): void {
    if (this.warehousesLoaded || (this.warehouseSubscription && !this.warehouseSubscription.closed) || !this.hasRole(this.roleKey.Index)) return;
    this.warehouseSubscription = this.service.formContext().pipe(takeUntilDestroyed(this.injector.get(DestroyRef))).subscribe({
      next: (res) => {
        const context = this.responseAdapter.mutation(res).ok ? formContextOf(this.responseAdapter.payload<unknown>(res)) : null;
        if (!context) return;
        this.warehousesLoaded = true;
        this.warehouseFilterOptions = warehouseOptions(context.warehouses, false, this.stoppedSuffix);
        this.cdr.markForCheck();
      },
      error: () => undefined,
    });
  }

  /** Đổi VAI TRÒ ⇒ khách sạn khác: bỏ lọc theo Id, nạp lại danh sách kho và lưới. «Tải lại tất cả» ⇒ chỉ nạp lại danh sách kho. */
  protected override onContextChanged(change: ContextChange): void {
    this.warehouseSubscription?.unsubscribe();
    this.warehousesLoaded = false;
    this.warehouseFilterOptions = [];
    if (change.kind === 'account') {
      const params = this.params as unknown as Record<string, unknown>;
      delete params['productId'];
      delete params['warehouseId'];
      this.search();
    } else {
      this.loadWarehouses();
    }
  }

  /** Chữ «(đã ngừng)» đã dịch. */
  get stoppedSuffix(): string { return this.translate.instant('stock.stoppedSuffix'); }

  /** Tên kho ở ô lưới (kho đã ngừng kèm «(đã ngừng)»). */
  warehouseText(row: StockMovementDTO): string { return warehouseLabel(row.warehouseName, row.warehouseActive, this.stoppedSuffix); }

  /** Số lượng đúng giá trị lưu, kiểu Việt Nam, tối đa 3 chữ số lẻ. */
  quantityText(value: number): string { return formatMoneyVi(value, { maxDecimals: STOCK_DECIMALS }); }

  /** Thay đổi tồn có dấu rõ «+10» / «−4» (UI-12-02-7). */
  changeText(value: number): string { return signedChange(value, (n) => formatMoneyVi(n, { maxDecimals: STOCK_DECIMALS })); }

  /** Giá trị ô lọc chọn nhiều (mảng cho `ct-select-for-storage`). */
  warehouseValue(): number[] { return stableList(idList((this.params as any)['warehouseId'])); }
  /** Loại đang lọc (mảng mã, có mã 0 Nhập kho) cho ô chọn nhiều — đồng bộ với hàng chip. */
  typeValue(): number[] { return stableList(codeList((this.params as any)['type'])); }
  /** Nguồn đang lọc (0 Thủ công · 1 Tự sinh) hoặc null = tất cả. */
  sourceValue(): number | null { const v = codeList((this.params as any)['source']); return v.length ? v[0] : null; }

  /** Ô lọc đóng danh sách / Enter ⇒ tìm. */
  readonly runSearch = (): void => this.search();

  /** Tên tham số lọc của một cột ở hàng lọc. */
  findKey(col: any): string {
    return col?.find?.param || this.getParamKey(col);
  }

  /** Ghi giá trị một ô lọc vào `params` (khoảng ngày do ô khoảng của lõi giữ Từ ≤ Đến; `searchPage` vẫn chặn khoảng sai trước khi gọi máy chủ). */
  setFindValue(col: any, value: unknown): void {
    (this.params as any)[this.findKey(col)] = value;
  }

  /** Nút trang: «Nhập kho» (quyền Receive) · «Chuyển kho» (#40) · nút chung của lõi · trợ giúp (R-12-02-18, 19). */
  get pageActions() {
    return [
      pageBtn('add_box', this.translate.instant('stock.receive'), () => this.openReceive(), { role: this.roleKey.Receive, primary: true, out: true }),
      pageBtn('swap_horiz', this.translate.instant('stock.transfer'), () => this.openTransfer(), { out: true, readSafe: true }),
      ...this.basePageActions,
      this.baseHelpAction,
    ];
  }

  /** Cột tác vụ: «Xem» (M3, quyền Detail) + ⋮ «Xem tồn» · «Xem giao dịch» (chỉ dòng Tự sinh — R-12-02-18). */
  get rowActions() {
    return [
      rowBtn('visibility', (el: StockMovementDTO) => this.openDetail(el), {
        label: this.translate.instant('stock.view'), tooltip: this.translate.instant('stock.view'), role: this.roleKey.Detail, out: true, readSafe: true,
      }),
      rowBtn('inventory', (el: StockMovementDTO) => this.openInventory(el), { label: this.translate.instant('stock.viewStock'), role: this.roleKey.Index, out: false, readSafe: true }),
      rowBtn('receipt_long', (el: StockMovementDTO) => this.openTransaction(el), {
        label: this.translate.instant('stock.viewTransaction'), role: this.roleKey.Detail, out: false, readSafe: true, show: (el: StockMovementDTO) => el.isAuto === true,
      }),
    ];
  }

  /** M4 «Nhập kho» (không điền sẵn sản phẩm); nhập xong lớp nền tải lại lưới. */
  openReceive(): void {
    super.openEditDialog(StockReceiveFormComponent, null, 'dialog-md');
  }

  /** «Chuyển kho» mở màn Chuyển kho của #40 (quyền do màn đó kiểm). */
  openTransfer(): void {
    void this.router.navigate(['/manage', this.roleContext.currentRoleCodePath, 'stock-transfer']);
  }

  /** M3 «Hộp xem một dòng» (`dialog-lg`, chỉ đọc) — chỉ khi có quyền Detail; đóng KHÔNG tải lại lưới. */
  openDetail(row: StockMovementDTO | null): void {
    if (!row || !this.hasRole(this.roleKey.Detail)) return;
    super.openEditDialog(StockMovementDetailComponent, row, 'dialog-lg', () => undefined);
  }

  /** «Xem tồn»: M1 lọc theo mã sản phẩm của dòng (tìm Mã / Tên — R-12-01-17). */
  openInventory(row: StockMovementDTO): void {
    void this.router.navigate(['/manage', this.roleContext.currentRoleCodePath, 'stock'], { queryParams: { key: row.productCode } });
  }

  /** «Xem giao dịch»: đọc mã giao dịch nguồn của dòng (GET GetById — DTO lưới không mang) rồi mở hộp giao dịch của MOD-08. */
  openTransaction(row: StockMovementDTO): void {
    this.service.movementDetail(row.id).pipe(takeUntilDestroyed(this.injector.get(DestroyRef))).subscribe({
      next: (res) => {
        const mutation = this.responseAdapter.mutation(res);
        const detail = mutation.ok ? this.responseAdapter.payload<{ transactionId?: number | null }>(res) : null;
        if (!mutation.ok) { this.gSnack.warn({ title: mutation.message ?? '' }); return; }
        if (!openSourceTransaction(this.dialog, detail?.transactionId)) this.gSnack.warn({ title: this.translate.instant('stock.noTransaction') });
      },
      error: () => undefined,
    });
  }
}
