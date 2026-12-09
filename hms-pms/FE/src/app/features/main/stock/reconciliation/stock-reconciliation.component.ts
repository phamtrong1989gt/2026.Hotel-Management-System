// reconciliation/stock-reconciliation.component.ts — M5 «Đối soát dòng kho tự sinh» (screens.yaml StockReconciliationList, type: list, CHỈ ĐỌC; F-12-05). Route `stock/reconciliation` — trang «Đối soát kho», tab con «Dòng kho tự sinh» (UI-12-05-1).
// KHÔNG chip (UI-12-05-2), KHÔNG Xuất / Thêm / Sửa / Xoá / Lịch sử (UI-12-05-7). Tìm ở TIÊU ĐỀ CỘT (L4): Ngày (khoảng; Từ > Đến ⇒ báo và không tải — R-12-05-23) · Sản phẩm (chọn qua API) · Kho (chọn nhiều, kèm «(đã ngừng)») ·
// Loại (Nhập kho / Xuất kho). Nguồn dòng là pill CHỈ HIỂN THỊ, không lọc (UI-12-05-3). Cột tác vụ «Xem giao dịch» (luôn hiện — UI-12-05-9) + «Xem» (M6); bấm đúp ⇒ M6.

import { Component, Injector, DestroyRef, ChangeDetectionStrategy, OnInit } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Observable, Subscription } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';
import {
  BaseMainModuleComponent, TableColumnConfig,
  col, colStt, colAction, rowBtn, cellText, cellDate, cellPill, findNumber, findDateRange, findSelectApi,
} from '@ui/base/base-main-module.component';
import { StatusOption } from '@ui/status-chips';
import type { ContextChange } from '@core/services/role-context.service';
import { formatMoneyVi } from '@core/utils/money.util';
import {
  STOCK_CANCELLED_PAGE, STOCK_DECIMALS, STOCK_MOVEMENT_TYPE, STOCK_PAGE_SIZE, STOCK_PRODUCT_FILTER_API, STOCK_ROLE_ACTIONS, STOCK_SOURCE_KIND, StockReconciliationDTO,
} from '../stock.model';
import { StockService } from '../stock.service';
import { WarehouseOption, codeList, dateRangeInvalid, failClosedRoleKeys, formContextOf, idList, warehouseLabel, warehouseOptions, stableList } from '../stock.util';
import { StockTabsComponent } from '../parts/stock-tabs.component';
import { openSourceTransaction } from '../parts/stock-transaction';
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
  imports: [SharedModule, GEmptyStateComponent, StockTabsComponent],
  providers: [StockService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class StockReconciliationComponent extends BaseMainModuleComponent<StockReconciliationDTO, StockService> implements OnInit {
  override moduleName = 'Stock';                           // = id adm.RoleController (script sso-106) — quyền Index / Detail (decisions #7)
  override tableColumnSettingKey = 'StockReconciliation';  // khoá lưu cấu hình cột riêng của M5
  override modulePrefix = 'stock';

  // Cột theo screens.yaml StockReconciliationList.columns. Máy chủ sắp cố định Date giảm dần rồi Id giảm dần (R-12-05-23) ⇒ mọi cột `sortable: false`.
  override columnConfigs: TableColumnConfig[] = [
    colStt(),
    col('date', { width: '150px', sortable: false, cell: cellDate(), find: findDateRange() }),
    col('productName', { width: '240px', sortable: false, cell: cellText('strong'), find: findSelectApi(STOCK_PRODUCT_FILTER_API, { param: 'productId' }) }),
    col('warehouseName', { width: '180px', sortable: false, cell: cellText(), find: { ...findNumber(), param: 'warehouseId' } }),
    col('type', { width: '130px', sortable: false, cell: cellPill(STOCK_AUTO_TYPE_PILL), find: { ...findNumber(), param: 'type' } }),
    col('quantity', { width: '110px', sortable: false, cell: cellText() }),
    col('sourceKind', { width: '190px', sortable: false, cell: cellPill(STOCK_SOURCE_KIND_PILL) }),
    col('transactionId', { width: '130px', sortable: false, cell: cellText() }),
    col('referenceTransactionItemId', { width: '140px', hidden: true, sortable: false, cell: cellText() }),
    col('transactionDate', { width: '150px', hidden: true, sortable: false, cell: cellDate() }),
    col('serviceName', { width: '200px', hidden: true, sortable: false, cell: cellText() }),
    col('itemQuantity', { width: '140px', hidden: true, sortable: false, cell: cellText() }),
    col('page', { width: '100px', hidden: true, sortable: false, cell: cellText() }),
    colAction(),
  ];

  /** Khoảng ngày đang lọc sai (Từ > Đến — chỉ tới được qua tham số, ô khoảng của lõi không cho chọn): chặn gọi (R-12-05-23). */
  rangeInvalid = false;

  /** Danh sách kho cho ô lọc (gồm kho đã ngừng kèm nhãn). */
  warehouseFilterOptions: WarehouseOption[] = [];

  /** Danh mục tĩnh của Loại (chỉ Nhập kho / Xuất kho — dòng tự sinh). */
  typeOptions: StatusOption[] = [];

  private warehousesLoaded = false;
  private warehouseSubscription?: Subscription;

  constructor(injector: Injector) {
    super(injector, StockService);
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

  /** Lưới đọc SearchReconciliation; nạp danh sách kho cho ô lọc nếu chưa có. */
  override searchPageApi(): Observable<any> {
    this.loadWarehouses();
    return this.service.searchReconciliation(this.convertArrayParamsToString(this.params));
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

  /** Tên kho ở ô lưới. */
  warehouseText(row: StockReconciliationDTO): string { return warehouseLabel(row.warehouseName, row.warehouseActive, this.stoppedSuffix); }

  /** Số lượng kiểu Việt Nam, tối đa 3 chữ số lẻ; trống ⇒ «—». */
  numberText(value: number | null | undefined): string { return typeof value === 'number' ? formatMoneyVi(value, { maxDecimals: STOCK_DECIMALS }) : '—'; }

  /** Trang 100 = «Đã huỷ» (F-12-05 M1). */
  isCancelledPage(page: number | null | undefined): boolean { return page === STOCK_CANCELLED_PAGE; }

  /** Giá trị ô lọc. */
  warehouseValue(): number[] { return stableList(idList((this.params as any)['warehouseId'])); }
  /** Loại đang lọc (0 Nhập kho · 1 Xuất kho) hoặc null = tất cả. */
  typeValue(): number | null { const v = codeList((this.params as any)['type']); return v.length ? v[0] : null; }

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
