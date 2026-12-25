// reconciliation/stock-reconciliation.component.ts — M5 «Đối soát dòng kho tự sinh» (screens.yaml StockReconciliationList, type: list, CHỈ ĐỌC; F-12-05). Route phẳng `stock-reconciliation` = RouterLink của adm.RoleController StockReconciliation (script sso-130; A-200 tách từ Stock) — mục menu «Đối soát kho» chỉ có bảng «Dòng kho tự sinh» này (không còn hàng tab); «Kiểm toàn vẹn kho» là mục menu riêng (route `stock-integrity`).
// KHÔNG chip (UI-12-05-2), KHÔNG Xuất / Thêm / Sửa / Xoá / Lịch sử (UI-12-05-7). Tìm ở TIÊU ĐỀ CỘT (L4): Ngày (khoảng; Từ > Đến ⇒ báo và không tải — R-12-05-23) · Sản phẩm · Kho (chọn nhiều, kèm «(đã ngừng)») ·
// Loại (Nhập kho / Xuất kho) — ô lọc do lõi vẽ, danh sách nạp sẵn. Nguồn dòng là pill CHỈ HIỂN THỊ, không lọc (UI-12-05-3). Cột tác vụ «Xem giao dịch» (luôn hiện — UI-12-05-9) + «Xem» (M6); bấm đúp ⇒ M6.

import { Component, Injector, DestroyRef, ChangeDetectionStrategy, OnInit } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Observable, Subscription } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';
import {
  BaseMainModuleComponent, TableColumnConfig,
  col, colStt, colAction, rowBtn, cellText, cellDate, cellPill, findDateRange,
} from '@ui/base/base-main-module.component';
import { StatusOption } from '@ui/status-chips';
import type { ContextChange } from '@core/services/role-context.service';
import { formatMoneyVi } from '@core/utils/money.util';
import {
  STOCK_CANCELLED_PAGE, STOCK_DECIMALS, STOCK_MOVEMENT_TYPE, STOCK_PAGE_SIZE, STOCK_ROLE_ACTIONS, STOCK_SOURCE_KIND, StockReconciliationDTO,
} from '../stock.model';
import { StockReconciliationService } from './stock-reconciliation.service';
import { WarehouseOption, dateRangeInvalid, failClosedRoleKeys, formContextOf, productTitle, warehouseLabel, warehouseOptions } from '../stock.util';
import { openSourceTransaction } from '../parts/stock-transaction';
import { filterOptionsOf } from '../../stock-transfer/stock-transfer.util';
import type { StockTransferFilterOptionDTO } from '../../stock-transfer/stock-transfer.model';
import { StockReconciliationDetailComponent } from '../reconciliation-detail/stock-reconciliation-detail.component';

/** Pill Loại của dòng tự sinh (F-12-05 M1: Nhập kho xanh, Xuất kho cam). Chữ Việt nguyên văn + khoá dịch (PILL-01). */
export const STOCK_AUTO_TYPE_PILL = {
  [STOCK_MOVEMENT_TYPE.Import]: { text: 'Nhập kho', textKey: 'stock.types.0', icon: 'login', color: 'success' as const },
  [STOCK_MOVEMENT_TYPE.Export]: { text: 'Xuất kho', textKey: 'stock.types.1', icon: 'logout', color: 'warn' as const },
};

/** Pill Nguồn dòng (`EStockSourceKind` — R-12-05-22); trống ⇒ «-». */
export const STOCK_SOURCE_KIND_PILL = {
  [STOCK_SOURCE_KIND.Sale]: { text: 'Bán hàng', textKey: 'stock.sourceKinds.0', icon: 'shopping_cart', color: 'info' as const },
  [STOCK_SOURCE_KIND.PartialReturn]: { text: 'Trả hàng một phần', textKey: 'stock.sourceKinds.1', icon: 'undo', color: 'muted' as const },
  [STOCK_SOURCE_KIND.SaleCancelled]: { text: 'Huỷ giao dịch bán', textKey: 'stock.sourceKinds.2', icon: 'cancel', color: 'warn' as const },
  [STOCK_SOURCE_KIND.ReturnCancelled]: { text: 'Huỷ giao dịch trả hàng', textKey: 'stock.sourceKinds.3', icon: 'block', color: 'warn' as const },
};

@Component({
  selector: 'app-stock-reconciliation',
  templateUrl: './stock-reconciliation.component.html',
  imports: [SharedModule, GEmptyStateComponent],
  providers: [StockReconciliationService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class StockReconciliationComponent extends BaseMainModuleComponent<StockReconciliationDTO, StockReconciliationService> implements OnInit {
  override moduleName = 'StockReconciliation';                // = id adm.RoleController (script sso-130) — quyền Index / Detail (decisions #34 đảo #7)
  override tableColumnSettingKey = 'StockReconciliationV3';  // khoá MỚI (V3 — dev 2026-12-24: «Mã giao dịch» ẩn mặc định; V2: cột đã lưu theo bề rộng cũ làm bảng cuộn ngang ở 1366)
  override modulePrefix = 'stock';

  // Cột theo screens.yaml StockReconciliationList.columns. Máy chủ sắp cố định Date giảm dần rồi Id giảm dần (R-12-05-23) ⇒ mọi cột `sortable: false`.
  override columnConfigs: TableColumnConfig[] = [
    colStt(),
    // MỖI BẢN GHI MỘT DÒNG (dev 2026-12-16): ô Sản phẩm = «tên + mã» cạnh nhau (275px, cột ghim) ⇒ ở màn 1366 bảng cuộn ngang nhẹ, cột Sản phẩm đứng yên (decisions #36). Ô Ngày là bản gọn của lõi (decisions #29).
    col('date', { width: '108px', sortable: false, cell: cellDate(), find: findDateRange({ compact: true }) }),
    col('productName', { width: '275px', sticky: true, sortable: false, cell: cellText('strong'), find: { type: 'select', param: 'productId', items: () => this.productFilterOptions } }),
    col('warehouseName', { width: '112px', sortable: false, cell: cellText(), find: { type: 'select', multi: true, param: 'warehouseId', items: () => this.warehouseFilterOptions } }),
    // WIDTH-OK: khai tay cho gọn; hai nhãn «Nhập kho» / «Xuất kho» không bị cắt.
    col('type', { width: '112px', sortable: false, cell: cellPill(STOCK_AUTO_TYPE_PILL), find: { type: 'select', param: 'type', items: () => this.typeOptions } }),
    col('quantity', { width: '80px', align: 'right', sortable: false, cell: cellText() }),
    // WIDTH-OK: giữ bề rộng đang dùng cho nhãn dài «Huỷ giao dịch trả hàng».
    col('sourceKind', { width: '180px', sortable: false, cell: cellPill(STOCK_SOURCE_KIND_PILL) }),
    col('transactionId', { width: '100px', hidden: true, sortable: false, cell: cellText() }),   // ẨN mặc định (dev 2026-12-24 chốt review UX S1c: Id nội bộ không lên chữ chính; nút «Xem giao dịch» là lối mở)
    col('referenceTransactionItemId', { width: '140px', hidden: true, sortable: false, cell: cellText() }),
    col('transactionDate', { width: '150px', hidden: true, sortable: false, cell: cellDate() }),
    col('serviceName', { width: '200px', hidden: true, sortable: false, cell: cellText() }),
    col('itemQuantity', { width: '140px', align: 'right', hidden: true, sortable: false, cell: cellText() }),
    col('page', { width: '100px', hidden: true, sortable: false, cell: cellText() }),
    colAction(),
  ];

  /** Khoảng ngày đang lọc sai (Từ > Đến — chỉ tới được qua tham số, ô khoảng của lõi không cho chọn): chặn gọi (R-12-05-23). */
  rangeInvalid = false;

  /** Danh sách kho cho ô lọc (gồm kho đã ngừng kèm nhãn). */
  warehouseFilterOptions: WarehouseOption[] = [];

  /** Danh mục tĩnh của Loại (chỉ Nhập kho / Xuất kho — dòng tự sinh). */
  typeOptions: StatusOption[] = [];

  /** Danh sách nạp sẵn của ô lọc Sản phẩm (GET GetFilterOptions). */
  productFilterOptions: StockTransferFilterOptionDTO[] = [];

  private warehousesLoaded = false;
  private warehouseSubscription?: Subscription;
  private filterOptionsLoaded = false;
  private filterOptionsSubscription?: Subscription;

  constructor(injector: Injector) {
    super(injector, StockReconciliationService);
  }

  /** Cỡ trang mặc định 50 (R-12-05-23). */
  protected override get defaultPageSize(): number { return STOCK_PAGE_SIZE; }

  /** Dựng danh mục tĩnh đã dịch rồi chạy vòng đời lớp nền. */
  override ngOnInit() {
    this.typeOptions = [STOCK_MOVEMENT_TYPE.Import, STOCK_MOVEMENT_TYPE.Export].map((id) => ({ id, name: this.translate.instant(`stock.types.${id}`) }));
    super.ngOnInit();
  }

  /** FAIL-CLOSED quyền (RD-75). */
  override initGetRoleKey() {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    failClosedRoleKeys(this.roleKey, declared, STOCK_ROLE_ACTIONS);
  }

  /** Đường tải DUY NHẤT của lưới: khoảng ngày sai ⇒ không gọi máy chủ, giữ lưới hiện có. */
  override searchPage(): void {
    this.rangeInvalid = dateRangeInvalid(this.params as unknown as Record<string, unknown>);
    if (this.rangeInvalid) {
      this.cdr.markForCheck();
      return;
    }
    super.searchPage();
  }

  /** Nạp danh sách kho + sản phẩm cho ô lọc nếu chưa có rồi gọi SearchPaged của lớp nền (controller StockReconciliation). */
  override searchPageApi(): Observable<any> {
    this.loadWarehouses();
    this.loadFilterOptions();
    return super.searchPageApi();
  }

  /** Nạp sản phẩm cho ô lọc (GET GetFilterOptions) một lần mỗi vai trò; thiếu quyền Index thì không gọi. */
  private loadFilterOptions(): void {
    if (this.filterOptionsLoaded || (this.filterOptionsSubscription && !this.filterOptionsSubscription.closed) || !this.hasRole(this.roleKey.Index)) return;
    this.filterOptionsSubscription = this.service.filterOptions().pipe(takeUntilDestroyed(this.injector.get(DestroyRef))).subscribe({
      next: (res) => {
        const options = this.responseAdapter.mutation(res).ok ? filterOptionsOf(this.responseAdapter.payload<unknown>(res)) : null;
        if (!options) return;
        this.filterOptionsLoaded = true;
        this.productFilterOptions = options.products;
        this.cdr.markForCheck();
      },
      error: () => undefined,
    });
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

  /** Đổi VAI TRÒ ⇒ khách sạn khác: bỏ lọc theo Id, nạp lại danh sách kho và lưới. */
  protected override onContextChanged(change: ContextChange): void {
    this.warehouseSubscription?.unsubscribe();
    this.warehousesLoaded = false;
    this.warehouseFilterOptions = [];
    this.filterOptionsSubscription?.unsubscribe();
    this.filterOptionsLoaded = false;
    this.productFilterOptions = [];
    if (change.kind === 'account') {
      const params = this.params as unknown as Record<string, unknown>;
      delete params['productId'];
      delete params['warehouseId'];
      this.search();
    } else {
      this.loadWarehouses();
      this.loadFilterOptions();
    }
  }

  /** Chữ «(đã ngừng)» đã dịch. */
  get stoppedSuffix(): string { return this.translate.instant('stock.stoppedSuffix'); }

  /** Gợi ý (title) của ô Sản phẩm: «Tên · Mã» — ô chỉ vẽ MỘT dòng, tên dài bị cắt «…» thì rê chuột xem đủ. */
  productTitle(row: StockReconciliationDTO): string { return productTitle(row.productName, row.productCode); }

  /** Tên kho ở ô lưới. */
  warehouseText(row: StockReconciliationDTO): string { return warehouseLabel(row.warehouseName, row.warehouseActive, this.stoppedSuffix); }

  /** Số lượng kiểu Việt Nam, tối đa 3 chữ số lẻ; trống ⇒ «—». */
  numberText(value: number | null | undefined): string { return typeof value === 'number' ? formatMoneyVi(value, { maxDecimals: STOCK_DECIMALS }) : '—'; }

  /** Trang 100 = «Đã huỷ» (F-12-05 M1). */
  isCancelledPage(page: number | null | undefined): boolean { return page === STOCK_CANCELLED_PAGE; }

  /** Nút trang: nút chung của lõi + trợ giúp (không Thêm / Xuất — UI-12-05-7). */
  get pageActions() {
    return [...this.basePageActions, this.baseHelpAction];
  }

  /** Cột tác vụ: «Xem giao dịch» (luôn hiện — quyền do MOD-08 kiểm, UI-12-05-9) · «Xem» (M6, quyền Detail). */
  get rowActions() {
    return [
      rowBtn('receipt_long', (el: StockReconciliationDTO) => this.openTransaction(el), {
        label: this.translate.instant('stock.viewTransaction'), tooltip: this.translate.instant('stock.viewTransaction'), out: true, readSafe: true,
      }),
      rowBtn('visibility', (el: StockReconciliationDTO) => this.openDetail(el), {
        label: this.translate.instant('stock.view'), tooltip: this.translate.instant('stock.view'), role: this.roleKey.Detail, out: true, readSafe: true,
      }),
    ];
  }

  /** M6 «Chi tiết dòng kho» (`dialog-xl`, chỉ đọc) — chỉ khi có quyền Detail; đóng KHÔNG tải lại lưới. */
  openDetail(row: StockReconciliationDTO | null): void {
    if (!row || !this.hasRole(this.roleKey.Detail)) return;
    super.openEditDialog(StockReconciliationDetailComponent, row, 'dialog-xl', () => undefined);
  }

  /** «Xem giao dịch»: mở hộp giao dịch nguồn của MOD-08; dòng không tìm thấy giao dịch nguồn ⇒ báo. */
  openTransaction(row: StockReconciliationDTO): void {
    if (!openSourceTransaction(this.dialog, row.transactionId)) this.gSnack.warn({ title: this.translate.instant('stock.noTransaction') });
  }
}
