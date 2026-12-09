// stock-transfer.component.ts — M1 «Danh sách phiếu chuyển kho» (screens.yaml StockTransferList, type: list; F-12-07 R-12-07-25…27; A-100 màn đứng riêng).
// CHỈ ĐỌC: không chọn dòng / hàng loạt, không Excel, không Lịch sử, không Sửa / Xoá, không chip trạng thái (DEV CHỐT 1, UI-12-07-8 / 9). Cột tác vụ chỉ «Xem» (bấm đúp cũng mở M3).
// Tìm ở TIÊU ĐỀ CỘT: Ngày (khoảng, cho phép một đầu) · Sản phẩm (chọn một, tìm qua API) · Kho nguồn · Kho đích (chọn nhiều, gồm kho đã ngừng). Từ > Đến ⇒ lỗi dưới ô ngày và KHÔNG gọi máy chủ.
// THEO KHÁCH SẠN (H1): đổi vai trò thì bỏ lọc theo Id và nạp lại danh sách kho.

import { Component, Injector, DestroyRef, ChangeDetectionStrategy } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Observable, Subscription } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';   // SharedModule KHÔNG xuất g-empty-state — import riêng (thiếu ⇒ ngc NG8001, tsc KHÔNG bắt)
import {
  BaseMainModuleComponent, TableColumnConfig,
  col, colStt, colAction, pageBtn, rowBtn,
  cellText, cellDate, cellUser, cellCreatedDate, findNumber, findDateRange, findSelectApi,
} from '@ui/base/base-main-module.component';
import type { ContextChange } from '@core/services/role-context.service';
import { formatMoneyVi } from '@core/utils/money.util';
import {
  STOCK_TRANSFER_DECIMALS, STOCK_TRANSFER_PAGE_SIZE, STOCK_TRANSFER_PRODUCT_FILTER_API, STOCK_TRANSFER_ROLE_ACTIONS, StockTransferDTO,
} from './stock-transfer.model';
import { StockTransferService } from './stock-transfer.service';
import { WarehouseOption, dateRangeInvalid, failClosedRoleKeys, formContextOf, warehouseLabel, warehouseOptions } from './stock-transfer.util';
import { StockTransferFormComponent } from './form/stock-transfer-form.component';
import { StockTransferDetailComponent } from './detail/stock-transfer-detail.component';

@Component({
  selector: 'app-stock-transfer',
  templateUrl: './stock-transfer.component.html',
  imports: [SharedModule, GEmptyStateComponent],
  providers: [StockTransferService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class StockTransferComponent extends BaseMainModuleComponent<StockTransferDTO, StockTransferService> {
  override moduleName = 'StockTransfer';                 // = id adm.RoleController đăng ký ở SSO (script sso-088) — quyền Index · Detail · Create
  override tableColumnSettingKey = this.moduleName;      // khoá lưu cấu hình cột
  override modulePrefix = 'stock-transfer';              // kebab = khoá i18n gốc = tên thư mục

  // Cột theo screens.yaml StockTransferList.columns. Khoá SẮP chỉ ở cột máy chủ cho sắp (Id · Date · Quantity · CreatedDate — model.yaml sortableFields).
  override columnConfigs: TableColumnConfig[] = [
    colStt(),
    col('id', { width: '110px', cell: cellText() }),
    col('date', { width: '170px', cell: cellDate(), find: findDateRange() }),
    col('productId', { field: 'productName', width: '240px', sortable: false, cell: cellText('strong'), find: findSelectApi(STOCK_TRANSFER_PRODUCT_FILTER_API, { param: 'productId' }) }),
    // Ô lọc hai kho là chọn NHIỀU từ danh sách kho của khách sạn (#findTpl, khoá `<cột>_find`); ô lưới vẽ riêng để thêm «(đã ngừng)».
    // `param` BẮT BUỘC: cột khai `field` = tên hiển thị nên không có `param` thì lõi gửi `fromWarehouseName` (getParamKey = field || key) — máy chủ bỏ qua, lọc vô tác dụng.
    col('fromWarehouseId', { field: 'fromWarehouseName', width: '190px', sortable: false, cell: cellText(), find: { ...findNumber(), param: 'fromWarehouseId' } }),
    col('toWarehouseId', { field: 'toWarehouseName', width: '190px', sortable: false, cell: cellText(), find: { ...findNumber(), param: 'toWarehouseId' } }),
    col('quantity', { width: '130px', cell: cellText() }),
    col('createdUser', { width: '160px', sortable: false, cell: cellUser('createdUserObject') }),
    col('note', { width: '260px', hidden: true, sortable: false, cell: cellText(undefined, { wrap: true }) }),
    col('createdDate', { width: '170px', hidden: true, cell: cellCreatedDate() }),
    colAction(),
  ];

  /** Khoảng ngày đang lọc sai (Từ > Đến — chỉ tới được qua tham số, ô khoảng của lõi không cho chọn): chặn gọi (R-12-07-25). */
  rangeInvalid = false;

  /** Danh sách kho của khách sạn cho hai ô lọc (gồm cả kho đã ngừng). */
  warehouseFilterOptions: WarehouseOption[] = [];

  private warehousesLoaded = false;
  private warehouseSubscription?: Subscription;

  constructor(injector: Injector) {
    super(injector, StockTransferService);   // TOKEN lớp service (base tự injector.get) — KHÔNG truyền instance
  }

  /** Cỡ trang mặc định 50 (R-12-07-26). */
  protected override get defaultPageSize(): number { return STOCK_TRANSFER_PAGE_SIZE; }

  /** FAIL-CLOSED quyền (RD-75): hành động spec khai mà DB chưa có RoleAction nhận khoá giả ⇒ nút ẩn. */
  override initGetRoleKey() {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    failClosedRoleKeys(this.roleKey, declared, STOCK_TRANSFER_ROLE_ACTIONS);
  }

  /** Đường tải DUY NHẤT của lưới: khoảng ngày sai ⇒ không gọi máy chủ (R-12-07-25), giữ lưới hiện có. */
  override searchPage(): void {
    this.rangeInvalid = dateRangeInvalid(this.params as unknown as Record<string, unknown>);
    if (this.rangeInvalid) {
      this.cdr.markForCheck();
      return;
    }
    super.searchPage();
  }

  /** Nạp luôn danh sách kho cho ô lọc nếu chưa có (lần mở màn, sau đổi vai trò, hoặc lượt nạp trước lỗi). */
  override searchPageApi(): Observable<any> {
    this.loadWarehouses();
    return super.searchPageApi();
  }

  /** Nạp danh sách kho cho hai ô lọc (GET GetFormContext) một lần mỗi vai trò; thiếu quyền Index thì không gọi. */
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
      error: () => undefined,   // interceptor đã báo; lượt tải lưới sau nạp lại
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
      delete params['fromWarehouseId'];
      delete params['toWarehouseId'];
      this.search();
    } else {
      this.loadWarehouses();
    }
  }

  /** Chữ «(đã ngừng)» đã dịch. */
  get stoppedSuffix(): string { return this.translate.instant('stock-transfer.stoppedSuffix'); }

  /** Tên kho ở ô lưới (kho đã ngừng kèm «(đã ngừng)» — R-12-07-27). */
  warehouseText(name: string, active: boolean): string {
    return warehouseLabel(name, active, this.stoppedSuffix);
  }

  /** Số lượng kiểu Việt Nam, tối đa 3 chữ số thập phân. */
  quantityText(value: number): string {
    return formatMoneyVi(value, { maxDecimals: STOCK_TRANSFER_DECIMALS });
  }

  /** Ô lọc đóng danh sách / Enter ⇒ tìm — hàm mũi tên để truyền cho `<g-cell-find [search]>` mà không mất `this`. */
  readonly runSearch = (): void => this.search();

  /** Tên tham số lọc của một cột ở hàng lọc. */
  findKey(col: any): string {
    return col?.find?.param || this.getParamKey(col);
  }

  /** Ghi giá trị một ô lọc vào `params` (khoảng ngày do ô khoảng của lõi giữ Từ ≤ Đến; `searchPage` vẫn chặn khoảng sai trước khi gọi máy chủ). */
  setFindValue(col: any, value: unknown): void {
    (this.params as any)[this.findKey(col)] = value;
  }

  /** Nút trang: «Chuyển kho» (quyền Create) + nút chung của lõi + trợ giúp. */
  get pageActions() {
    return [
      pageBtn('swap_horiz', this.translate.instant('stock-transfer.transfer'), () => this.openTransfer(), { role: this.roleKey.Create, primary: true, out: true }),
      ...this.basePageActions,
      this.baseHelpAction,
    ];
  }

  /** Cột tác vụ chỉ «Xem» (R-12-07-27: không sửa, huỷ, xoá). */
  get rowActions() {
    return [
      rowBtn('visibility', (el: StockTransferDTO) => this.openDetail(el), {
        label: this.translate.instant('stock-transfer.view'), tooltip: this.translate.instant('stock-transfer.view'), role: this.roleKey.Detail, out: true,
      }),
    ];
  }

  /** M2 «Hộp Chuyển kho» (`dialog-lg`); đóng xong lớp nền tải lại lưới. */
  openTransfer(): void {
    super.openEditDialog(StockTransferFormComponent, null, 'dialog-lg');
  }

  /** M3 «Hộp xem phiếu» (`dialog-lg`, chỉ đọc) — chỉ khi có quyền Detail; đóng KHÔNG tải lại lưới. */
  openDetail(row: StockTransferDTO | null): void {
    if (!row || !this.hasRole(this.roleKey.Detail)) return;
    super.openEditDialog(StockTransferDetailComponent, row, 'dialog-lg', () => undefined);
  }
}
