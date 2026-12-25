// movement/stock-movement.component.ts — M2 «Danh sách sổ biến động» (screens.yaml StockMovementList, type: list, CHỈ ĐỌC; F-12-02). Route phẳng `stock-movement` = RouterLink của adm.RoleController StockMovement (script sso-130; A-200 tách từ Stock) — quyền Index / Detail của controller này.
// Đầu trang: tiêu đề «Sổ biến động» (mục menu riêng, không còn hàng tab chung); nút «Nhập kho» (chính, mở hộp «Phiếu nhập kho» của #28 tại chỗ, quyền StockReceipt/Create — A-197), «Chuyển kho» (viền, mở hộp của #40 tại chỗ — UI-12-02-5), ⋮ «Phiếu kiểm kê» (R-12-02-18), nút chung của lõi, trợ giúp. KHÔNG Xuất / Lịch sử / chọn dòng (UI-12-02-9).
// Hàng chip theo bốn nhóm Nghiệp vụ, đếm qua Count (R-12-02-27). Cột (R-12-02-28): Ngày · Sản phẩm (ghim) · Kho · Nghiệp vụ · Chứng từ · Thay đổi tồn · Người ghi (hai dòng: tên + dd/MM/yyyy HH:mm) — vừa màn 1366 không cuộn ngang; «Ghi lúc» và Ghi chú ẩn mặc định. Tìm ở TIÊU ĐỀ CỘT: Ngày (khoảng) · Sản phẩm · Kho (chọn nhiều, kèm «(đã ngừng)») · Nghiệp vụ (đồng bộ chip) · Người ghi — danh sách NẠP SẴN (GetFilterOptions).
// Từ > Đến ⇒ KHÔNG gọi máy chủ (R-12-02-12). Thay đổi tồn có dấu rõ, không tô đỏ (UI-12-02-7). Chứng từ bấm mở được khi có quyền màn đích (R-12-02-26).
// Cột tác vụ: «Xem» (M3) + menu ⋮ «Xem tồn» (M1 lọc sản phẩm) · «Xem giao dịch» (dòng Tự sinh — hộp giao dịch của MOD-08) · «Xem phiếu chuyển kho» (dòng có số phiếu, quyền StockTransfer/Detail) · «Xem phiếu nhập» (dòng có số phiếu nhập, quyền StockReceipt/Detail). «Xem tồn» kiểm quyền Stock/Index của màn ĐÍCH (route `stock`). Bấm đúp ⇒ M3.

import { Component, Injector, DestroyRef, ChangeDetectionStrategy, OnInit } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Observable, Subscription } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';
import {
  BaseMainModuleComponent, TableColumnConfig,
  col, colStt, colAction, pageBtn, rowBtn, cellText, cellDate, cellUser, cellDateTime, cellPill, findDateRange,
} from '@ui/base/base-main-module.component';
import { StatusOption } from '@ui/status-chips';
import type { ContextChange } from '@core/services/role-context.service';
import { formatMoneyVi } from '@core/utils/money.util';
import { STOCK_DECIMALS, STOCK_OPERATION, STOCK_OPERATION_GROUP, STOCK_PAGE_SIZE, STOCK_ROLE_ACTIONS, StockMovementDTO } from '../stock.model';
import { StockMovementService } from './stock-movement.service';
import { StockDocumentRef, WarehouseOption, dateRangeInvalid, documentOf, failClosedRoleKeys, formContextOf, productTitle, signedChange, warehouseLabel, warehouseOptions } from '../stock.util';
import { stockRoleKey } from '../parts/stock-role';
import { openSourceTransaction } from '../parts/stock-transaction';
import { documentRoleKey } from '../parts/stock-document';
import { filterOptionsOf } from '../../stock-transfer/stock-transfer.util';
import type { StockTransferFilterOptionDTO } from '../../stock-transfer/stock-transfer.model';
import { StockMovementDetailComponent } from '../movement-detail/stock-movement-detail.component';
import { StockTransferService } from '../../stock-transfer/stock-transfer.service';
import { StockTransferFormComponent } from '../../stock-transfer/form/stock-transfer-form.component';
import { StockTransferDetailComponent } from '../../stock-transfer/detail/stock-transfer-detail.component';
import { StockTransferEntry } from '../../stock-transfer/form/stock-transfer-entry';
import { StockReceiptService } from '../../stock-receipt/stock-receipt.service';
import { StockReceiptFormComponent } from '../../stock-receipt/form/stock-receipt-form.component';
import { StockReceiptDetailComponent } from '../../stock-receipt/detail/stock-receipt-detail.component';
import { StockReceiptEntry } from '../../stock-receipt/form/stock-receipt-entry';

/** Pill Nghiệp vụ của sổ (pill xám có biểu tượng — R-12-02-25). Chữ Việt nguyên văn + khoá dịch (luật PILL-01). */
export const STOCK_OPERATION_PILL = {
  [STOCK_OPERATION.Receive]: { text: 'Nhập hàng', textKey: 'stock.operations.0', icon: 'login', color: 'muted' as const },
  [STOCK_OPERATION.Sale]: { text: 'Bán hàng', textKey: 'stock.operations.1', icon: 'point_of_sale', color: 'muted' as const },
  [STOCK_OPERATION.Return]: { text: 'Trả hàng', textKey: 'stock.operations.2', icon: 'undo', color: 'muted' as const },
  [STOCK_OPERATION.SaleCancelled]: { text: 'Huỷ bán', textKey: 'stock.operations.3', icon: 'remove_shopping_cart', color: 'muted' as const },
  [STOCK_OPERATION.ReturnCancelled]: { text: 'Huỷ trả hàng', textKey: 'stock.operations.4', icon: 'redo', color: 'muted' as const },
  [STOCK_OPERATION.TransferOut]: { text: 'Chuyển đi', textKey: 'stock.operations.5', icon: 'north_east', color: 'muted' as const },
  [STOCK_OPERATION.TransferIn]: { text: 'Chuyển đến', textKey: 'stock.operations.6', icon: 'south_west', color: 'muted' as const },
  [STOCK_OPERATION.Count]: { text: 'Kiểm kê', textKey: 'stock.operations.7', icon: 'fact_check', color: 'muted' as const },
  [STOCK_OPERATION.ReceiptCancelled]: { text: 'Huỷ nhập', textKey: 'stock.operations.8', icon: 'block', color: 'muted' as const },
};

@Component({
  selector: 'app-stock-movement',
  templateUrl: './stock-movement.component.html',
  imports: [SharedModule, GEmptyStateComponent],
  providers: [StockMovementService, StockTransferService, StockReceiptService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class StockMovementComponent extends BaseMainModuleComponent<StockMovementDTO, StockMovementService> implements OnInit {
  override moduleName = 'StockMovement';                 // = id adm.RoleController (script sso-130) — quyền Index · Detail
  override tableColumnSettingKey = 'StockMovementV3';    // khoá mới: cấu hình cột đã lưu của bản cũ giữ độ rộng / cột hiện cũ (đổi 2026-12-14)
  override modulePrefix = 'stock';

  // Cột theo screens.yaml StockMovementList.columns. Máy chủ sắp Id · Date · Type · Quantity · CreatedDate (api.yaml SearchPaged) ⇒ cột khác `sortable: false`.
  // MỖI BẢN GHI MỘT DÒNG (dev 2026-12-16): ô Sản phẩm = «tên + mã» cạnh nhau (290px, cột ghim), ô Người ghi = «tên + giờ ghi» cạnh nhau (240px) ⇒ ở màn 1366 bảng cuộn ngang, cột Sản phẩm đứng yên (decisions #36; thay hai dòng của #28).
  override columnConfigs: TableColumnConfig[] = [
    colStt(),
    // Cột hẹp ⇒ ô lọc ngày bản GỌN của lõi (một nút tóm tắt), cùng tham số dateFrom / dateTo.
    col('date', { width: '108px', cell: cellDate(), find: findDateRange({ compact: true }) }),
    // `param` BẮT BUỘC (lessons #23): cột khai bằng tên hiển thị, không có `param` thì lõi gửi `productName` / `warehouseName` — máy chủ bỏ qua, lọc vô tác dụng.
    col('productName', { width: '290px', sticky: true, sortable: false, cell: cellText('strong'), find: { type: 'select', param: 'productId', items: () => this.productFilterOptions } }),
    col('warehouseName', { width: '108px', sortable: false, cell: cellText(), find: { type: 'select', multi: true, param: 'warehouseId', items: () => this.warehouseFilterOptions } }),
    // WIDTH-OK: khai tay cho gọn (lõi tự tính ~148px); nhãn dài nhất «Huỷ trả hàng» ~110px, ô trạng thái không cắt chữ.
    col('operation', { width: '132px', sortable: false, cell: cellPill(STOCK_OPERATION_PILL), find: { type: 'select', multi: true, param: 'operationGroup', items: () => this.groupOptions } }),
    col('document', { width: '154px', sortable: false, cell: cellText() }),
    col('stockChange', { width: '106px', align: 'right', sortable: false, cell: cellText() }),
    // «Ghi lúc» ẩn mặc định (giờ ghi nằm cạnh tên ở ô «Người ghi»); bật ở «Cấu hình cột», vẫn sắp được.
    col('createdDate', { width: '150px', hidden: true, cell: cellDateTime() }),
    col('createdUser', { width: '240px', sortable: false, cell: cellUser('createdUserObject'), find: { type: 'select', param: 'createdUser', items: () => this.creatorFilterOptions } }),
    col('note', { width: '240px', hidden: true, sortable: false, cell: cellText(undefined, { wrap: true }) }),
    colAction(),
  ];

  /** Khoảng ngày đang lọc sai (Từ > Đến — chỉ tới được qua tham số, ô khoảng của lõi không cho chọn): chặn gọi (R-12-02-12). */
  rangeInvalid = false;

  /** Danh sách kho cho ô lọc (gồm kho đã ngừng kèm nhãn). */
  warehouseFilterOptions: WarehouseOption[] = [];

  /** Danh mục tĩnh của bốn nhóm Nghiệp vụ (chip + ô lọc). */
  groupOptions: StatusOption[] = [];

  /** Danh sách nạp sẵn của ô lọc Sản phẩm và Người ghi (GET GetFilterOptions). */
  productFilterOptions: StockTransferFilterOptionDTO[] = [];
  creatorFilterOptions: StockTransferFilterOptionDTO[] = [];

  private warehousesLoaded = false;
  private warehouseSubscription?: Subscription;
  private filterOptionsLoaded = false;
  private filterOptionsSubscription?: Subscription;
  private readonly transferEntry: StockTransferEntry;
  private readonly receiptEntry: StockReceiptEntry;
  /** Màn đã rời (hộp bị đóng theo) ⇒ không tải lại gì. */
  private viewGone = false;

  /** Gắn StockMovementService vào lớp nền rồi bật hàng chip Nghiệp vụ (đếm qua GET Count, chọn nhiều). */
  constructor(injector: Injector) {
    super(injector, StockMovementService);
    this.initStatusChips({ param: 'operationGroup', multi: true }, () => this.groupOptions, (p) => this.service.count(p));
    this.transferEntry = new StockTransferEntry(injector.get(StockTransferService), this.roleContext);
    this.receiptEntry = new StockReceiptEntry(injector.get(StockReceiptService), this.roleContext);
    injector.get(DestroyRef).onDestroy(() => { this.viewGone = true; this.transferEntry.dispose(); this.receiptEntry.dispose(); });
  }

  /** Cỡ trang mặc định 50 (R-12-02-13). */
  protected override get defaultPageSize(): number { return STOCK_PAGE_SIZE; }

  /** Dựng danh mục tĩnh đã dịch rồi chạy vòng đời lớp nền. */
  override ngOnInit() {
    this.groupOptions = Object.values(STOCK_OPERATION_GROUP).map((id) => ({ id, name: this.translate.instant(`stock.operationGroups.${id}`) }));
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

  /** Nạp luôn danh sách của các ô lọc nếu chưa có rồi gọi SearchPaged của lớp nền. */
  override searchPageApi(): Observable<any> {
    this.loadWarehouses();
    this.loadFilterOptions();
    return super.searchPageApi();
  }

  /** Nạp sản phẩm và người ghi cho ô lọc (GET GetFilterOptions) một lần mỗi vai trò; thiếu quyền Index thì không gọi. */
  private loadFilterOptions(): void {
    if (this.filterOptionsLoaded || (this.filterOptionsSubscription && !this.filterOptionsSubscription.closed) || !this.hasRole(this.roleKey.Index)) return;
    this.filterOptionsSubscription = this.service.filterOptions().pipe(takeUntilDestroyed(this.injector.get(DestroyRef))).subscribe({
      next: (res) => {
        const options = this.responseAdapter.mutation(res).ok ? filterOptionsOf(this.responseAdapter.payload<unknown>(res)) : null;
        if (!options) return;
        this.filterOptionsLoaded = true;
        this.productFilterOptions = options.products;
        this.creatorFilterOptions = options.creators.map((c) => (c.id === 0 ? { id: 0, name: this.translate.instant('stock.systemUser') } : c));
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

  /** Đổi VAI TRÒ ⇒ khách sạn khác: bỏ lọc theo Id, nạp lại danh sách của ô lọc và lưới. «Tải lại tất cả» ⇒ chỉ nạp lại danh sách của ô lọc. */
  protected override onContextChanged(change: ContextChange): void {
    this.transferEntry.dispose();
    this.receiptEntry.dispose();
    this.warehouseSubscription?.unsubscribe();
    this.warehousesLoaded = false;
    this.warehouseFilterOptions = [];
    this.filterOptionsSubscription?.unsubscribe();
    this.filterOptionsLoaded = false;
    this.productFilterOptions = [];
    this.creatorFilterOptions = [];
    if (change.kind === 'account') {
      const params = this.params as unknown as Record<string, unknown>;
      delete params['productId'];
      delete params['warehouseId'];
      delete params['createdUser'];
      this.search();
    } else {
      this.loadWarehouses();
      this.loadFilterOptions();
    }
  }

  /** Quyền StockReceipt của vai trò hiện tại (nút / ô trống «Nhập kho» theo Create). */
  get receiptRole(): Record<string, string> { return this.receiptEntry.roleKey; }

  /** Chữ «(đã ngừng)» đã dịch. */
  get stoppedSuffix(): string { return this.translate.instant('stock.stoppedSuffix'); }

  /** Gợi ý (title) của ô Sản phẩm: «Tên · Mã» — ô chỉ vẽ MỘT dòng, tên dài bị cắt «…» thì rê chuột xem đủ. */
  productTitle(row: StockMovementDTO): string { return productTitle(row.productName, row.productCode); }

  /** Tên kho ở ô lưới (kho đã ngừng kèm «(đã ngừng)»). */
  warehouseText(row: StockMovementDTO): string { return warehouseLabel(row.warehouseName, row.warehouseActive, this.stoppedSuffix); }

  /** Thay đổi tồn có dấu rõ «+10» / «−4» (UI-12-02-7), tối đa 3 chữ số lẻ. */
  changeText(value: number): string { return signedChange(value, (n) => formatMoneyVi(n, { maxDecimals: STOCK_DECIMALS })); }

  /** Chứng từ của dòng (phiếu chuyển · phiếu nhập · phiếu kiểm kê · giao dịch); dòng nhập tay ⇒ null. */
  documentRef(row: StockMovementDTO): StockDocumentRef | null { return documentOf(row); }

  /** «Phiếu chuyển #n» / «Phiếu nhập #n» / «Phiếu kiểm kê #n» / «Giao dịch #n» đã dịch. */
  documentText(ref: StockDocumentRef): string { return this.translate.instant(`stock.documents.${ref.kind}`, { id: ref.id }); }

  /** Có quyền mở chứng từ ở màn đích (controller khác màn Kho). */
  canOpenDocument(ref: StockDocumentRef): boolean {
    return this.hasRole(documentRoleKey(this.roleContext, ref.kind, this.transferEntry.roleKey['Detail']));
  }

  /** Bấm ô Chứng từ: phiếu chuyển và phiếu nhập mở tại chỗ · phiếu kiểm kê mở màn `stock-count?id=` · giao dịch mở hộp của MOD-08. */
  openDocument(row: StockMovementDTO, ref: StockDocumentRef, event?: Event): void {
    event?.stopPropagation();
    if (ref.kind === 'transfer') this.openTransferSlip(row);
    else if (ref.kind === 'receipt') this.openReceiptSlip(row);
    else if (ref.kind === 'count') void this.router.navigate(['/manage', this.roleContext.currentRoleCodePath, 'stock-count'], { queryParams: { id: ref.id } });
    else this.openTransaction(row);
  }

  /** Nút trang: «Nhập kho» (quyền StockReceipt/Create) · «Chuyển kho» (#40) · ⋮ «Phiếu kiểm kê» · nút chung của lõi · trợ giúp (R-12-02-18, 19). */
  get pageActions() {
    return [
      pageBtn('add_box', this.translate.instant('stock-receipt.receive'), () => this.openReceive(), { role: this.receiptEntry.roleKey['Create'], primary: true, out: true }),
      pageBtn('swap_horiz', this.translate.instant('stock.transfer'), () => this.openTransfer(), { out: true }),
      pageBtn('fact_check', this.translate.instant('stock.countSlips'), () => this.openCounts(), { readSafe: true }),
      ...this.basePageActions,
      this.baseHelpAction,
    ];
  }

  /** ⋮ «Phiếu kiểm kê» (R-12-02-18): mở màn phiếu kiểm kê; quyền do màn đó kiểm. */
  openCounts(): void {
    void this.router.navigate(['/manage', this.roleContext.currentRoleCodePath, 'stock-count']);
  }

  /** Cột tác vụ: «Xem» (M3, quyền Detail) + ⋮ «Xem tồn» · «Xem giao dịch» (chỉ dòng Tự sinh — R-12-02-18). */
  get rowActions() {
    return [
      rowBtn('visibility', (el: StockMovementDTO) => this.openDetail(el), {
        label: this.translate.instant('stock.view'), tooltip: this.translate.instant('stock.view'), role: this.roleKey.Detail, out: true, readSafe: true,
      }),
      rowBtn('inventory', (el: StockMovementDTO) => this.openInventory(el), { label: this.translate.instant('stock.viewStock'), role: this.stockRole, out: false, readSafe: true }),
      rowBtn('receipt_long', (el: StockMovementDTO) => this.openTransaction(el), {
        label: this.translate.instant('stock.viewTransaction'), role: this.roleKey.Detail, out: false, readSafe: true, show: (el: StockMovementDTO) => el.isAuto === true,
      }),
      rowBtn('swap_horiz', (el: StockMovementDTO) => this.openTransferSlip(el), {
        label: this.translate.instant('stock.viewTransfer'), role: this.transferEntry.roleKey['Detail'], out: false, readSafe: true, show: (el: StockMovementDTO) => !!el.transferId,
      }),
      rowBtn('post_add', (el: StockMovementDTO) => this.openReceiptSlip(el), {
        label: this.translate.instant('stock.viewReceipt'), role: this.receiptEntry.roleKey['Detail'], out: false, readSafe: true, show: (el: StockMovementDTO) => !!el.stockReceiptId,
      }),
    ];
  }

  /** Đóng hộp «Nhập kho» / «Chuyển kho» ⇒ có thể đã thêm người ghi / sản phẩm mới: đọc lại danh sách của ô lọc cùng lưới (giữ danh sách cũ tới khi về). */
  private readonly reloadAfterWriteDialog = (): void => {
    if (this.viewGone) return;
    this.filterOptionsSubscription?.unsubscribe();
    this.filterOptionsLoaded = false;
    this.searchPage();
  };

  /** Hộp «Phiếu nhập kho» của #28 mở TẠI CHỖ (không điền sẵn sản phẩm); đóng hộp thì tải lại lưới và danh sách ô lọc. Nút theo StockReceipt/Create. */
  openReceive(): void {
    this.receiptEntry.openForm({}, (extra) => super.openEditDialog(StockReceiptFormComponent, null, 'dialog-xl', this.reloadAfterWriteDialog, extra));
  }

  /** «Xem phiếu nhập» của dòng sổ (quyền StockReceipt/Detail); hộp xem cho huỷ phiếu — đóng có thay đổi (đã huỷ) thì tải lại sổ vì có thêm dòng «Huỷ nhập». */
  openReceiptSlip(row: StockMovementDTO): void {
    const id = row.stockReceiptId;
    if (!id) return;
    const slip = { id, date: row.date };   // đầu hộp hiện ngay; phần còn lại hộp đọc theo số phiếu
    this.receiptEntry.openDetail(id, (extra) => super.openEditDialog(StockReceiptDetailComponent, slip as any, 'dialog-lg', (changed: unknown) => { if (changed) this.reloadAfterWriteDialog(); }, extra));
  }

  /** Hộp «Chuyển kho» của #40 mở TẠI CHỖ (R-12-07-31); đóng hộp thì tải lại sổ và danh sách ô lọc. Nút lưu theo StockTransfer/Create. */
  openTransfer(): void {
    this.transferEntry.openForm({}, (extra) => super.openEditDialog(StockTransferFormComponent, null, 'dialog-lg', this.reloadAfterWriteDialog, extra));
  }

  /** «Xem phiếu chuyển kho» của dòng sổ (quyền StockTransfer/Detail); đóng KHÔNG tải lại lưới. */
  openTransferSlip(row: StockMovementDTO): void {
    const id = row.transferId;
    if (!id) return;
    const slip = { id, date: row.date };   // đầu hộp hiện ngay; phần còn lại hộp đọc theo số phiếu
    this.transferEntry.openDetail(id, (extra) => super.openEditDialog(StockTransferDetailComponent, slip as any, 'dialog-lg', () => undefined, extra));
  }

  /** M3 «Hộp xem một dòng» (`dialog-lg`, chỉ đọc) — chỉ khi có quyền Detail; đóng tải lại lưới CHỈ khi phiếu nhập của dòng vừa bị huỷ trong hộp. */
  openDetail(row: StockMovementDTO | null): void {
    if (!row || !this.hasRole(this.roleKey.Detail)) return;
    super.openEditDialog(StockMovementDetailComponent, row, 'dialog-lg', (changed: unknown) => { if (changed === true) this.reloadAfterWriteDialog(); });
  }

  /** Quyền Stock/Index của vai trò (màn ĐÍCH «Tồn kho» là controller khác màn này): chưa có RoleAction ⇒ khoá giả ⇒ nút ẩn (fail-closed, RD-75). */
  get stockRole(): string { return stockRoleKey(this.roleContext, 'Stock', 'Index'); }

  /** «Xem tồn»: M1 lọc theo mã sản phẩm của dòng (tìm Mã / Tên — R-12-01-17); không đủ quyền màn đích thì không đi. */
  openInventory(row: StockMovementDTO): void {
    if (!this.hasRole(this.stockRole)) return;
    void this.router.navigate(['/manage', this.roleContext.currentRoleCodePath, 'stock'], { queryParams: { key: row.productCode } });
  }

  /** «Xem giao dịch»: hộp giao dịch nguồn của MOD-08 (mã giao dịch có sẵn ở dòng); không tìm thấy thì báo. */
  openTransaction(row: StockMovementDTO): void {
    if (!openSourceTransaction(this.dialog, row.transactionId)) this.gSnack.warn({ title: this.translate.instant('stock.noTransaction') });
  }
}
