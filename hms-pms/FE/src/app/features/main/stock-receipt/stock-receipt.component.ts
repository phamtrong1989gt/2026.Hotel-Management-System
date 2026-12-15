// stock-receipt.component.ts — M1 «Danh sách phiếu nhập kho» (screens.yaml StockReceiptList, type: list; F-12-03 M1; dev duyệt bản mẫu 2026-12-15; A-197 màn đứng riêng, tab «Phiếu nhập» ngay sau «Tồn kho» của module Kho).
// Hàng tab chung của module Kho đứng đầu màn; hàng chip Trạng thái (Tất cả · Đã nhập · Đã huỷ, số đếm bằng Count). KHÔNG chọn dòng / hàng loạt, không Excel, không Lịch sử, không Sửa / Xoá, KHÔNG cột / ô lọc Khách sạn.
// Tìm ở TIÊU ĐỀ CỘT: Số phiếu · Ngày nhập (khoảng gọn) · Kho (chọn nhiều, gồm kho đã ngừng) · Nhà cung cấp (chữ) · Sản phẩm (chọn một: phiếu CÓ sản phẩm này) · Người nhập (chọn một: người lập hoặc huỷ) · Trạng thái;
// ba danh sách chọn NẠP SẴN qua GetFilterOptions. Từ > Đến ⇒ KHÔNG gọi máy chủ. Cột «Số dòng» ẩn mặc định; «Người nhập» chỉ hiện sẵn khi cửa sổ rộng (≥ 1700px) để 1366px không phải cuộn ngang.
// Hành động: «Xem» (Detail) và «Huỷ phiếu» (Cancel, chỉ phiếu Đã nhập — mở hộp xem rồi hỏi lý do); nút trang «Nhập kho» (Create). THEO KHÁCH SẠN (H1): đổi vai trò thì bỏ lọc theo Id và nạp lại danh sách của ô lọc.

import { Component, Injector, DestroyRef, ChangeDetectionStrategy } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Observable, Subscription } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';   // SharedModule KHÔNG xuất g-empty-state — import riêng (thiếu ⇒ ngc NG8001, tsc KHÔNG bắt)
import {
  BaseMainModuleComponent, TableColumnConfig,
  col, colStt, colAction, pageBtn, rowBtn,
  cellText, cellDate, cellName, cellPill, cellUser, findNumber, findText, findDateRange,
} from '@ui/base/base-main-module.component';
import type { ContextChange } from '@core/services/role-context.service';
import { STOCK_RECEIPT_PAGE_SIZE, STOCK_RECEIPT_ROLE_ACTIONS, STOCK_RECEIPT_STATUS, StockReceiptDTO } from './stock-receipt.model';
import { StockReceiptService } from './stock-receipt.service';
import { FilterOptions, dateRangeInvalid, failClosedRoleKeys, filterOptionsOf, productSummary, warehouseLabel } from './stock-receipt.util';
import { StockReceiptFormComponent } from './form/stock-receipt-form.component';
import { StockReceiptEntry } from './form/stock-receipt-entry';
import { StockReceiptDetailComponent } from './detail/stock-receipt-detail.component';
import { StockTabsComponent } from '../stock/parts/stock-tabs.component';

/** Pill Trạng thái phiếu: Đã nhập xanh lá · Đã huỷ đỏ. Chữ Việt nguyên văn + khoá i18n. */
export const STOCK_RECEIPT_PILL = {
  [STOCK_RECEIPT_STATUS.Posted]: { text: 'Đã nhập', textKey: 'stock-receipt.statuses.1', icon: 'task_alt', color: 'success' as const },
  [STOCK_RECEIPT_STATUS.Cancelled]: { text: 'Đã huỷ', textKey: 'stock-receipt.statuses.2', icon: 'block', color: 'error' as const },
};

/** Thứ tự chip Trạng thái. */
const STATUS_ORDER = [STOCK_RECEIPT_STATUS.Posted, STOCK_RECEIPT_STATUS.Cancelled];

@Component({
  selector: 'app-stock-receipt',
  templateUrl: './stock-receipt.component.html',
  imports: [SharedModule, GEmptyStateComponent, StockTabsComponent],
  providers: [StockReceiptService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class StockReceiptComponent extends BaseMainModuleComponent<StockReceiptDTO, StockReceiptService> {
  override moduleName = 'StockReceipt';                  // = id adm.RoleController đăng ký ở SSO — quyền Index · Detail · Create · Cancel
  override tableColumnSettingKey = this.moduleName;      // khoá lưu cấu hình cột
  override modulePrefix = 'stock-receipt';               // kebab = khoá i18n gốc = tên thư mục
  override pageSizeOptions = [20, 50, 100];

  // Cột theo screens.yaml StockReceiptList.columns. Khoá SẮP chỉ ở cột máy chủ cho sắp (Id · Date). `param` BẮT BUỘC ở mọi ô lọc (lessons #23).
  override columnConfigs: TableColumnConfig[] = [
    colStt(),
    col('id', { width: '96px', cell: cellText(), find: { ...findNumber(), param: 'id' } }),
    col('date', { width: '124px', cell: cellDate(), find: findDateRange({ compact: true }) }),
    // Cột Kho / Sản phẩm vẽ riêng ở #cellTpl (kho kèm «(đã ngừng)»; sản phẩm «A, B +N»).
    col('warehouseId', { field: 'warehouseName', width: '136px', sortable: false, cell: cellText(), find: { type: 'select', multi: true, param: 'warehouseId', items: () => this.warehouseFilterOptions } }),
    col('supplierName', { width: '170px', sortable: false, cell: cellName(), find: { ...findText({ maxLength: 200 }), param: 'supplierName' } }),
    col('productId', { field: 'productNames', width: '210px', sortable: false, cell: cellText(), find: { type: 'select', param: 'productId', items: () => this.productFilterOptions } }),
    col('lineCount', { width: '90px', hidden: true, sortable: false, align: 'right', cell: cellText() }),
    col('createdUser', { width: '140px', hidden: typeof window !== 'undefined' && window.innerWidth < 1700, sortable: false, cell: cellUser('createdUserObject'), find: { type: 'select', param: 'createdUser', items: () => this.userFilterOptions } }),
    // Cột Trạng thái KHÔNG đặt `width` (lõi tự vừa nhãn dài nhất — lint UL27).
    col('status', { sortable: false, cell: cellPill(STOCK_RECEIPT_PILL), find: { type: 'select', items: () => this.statusOptions, isNumber: true, param: 'status' } }),
    colAction(),
  ];

  /** Hai nhãn Trạng thái đã dịch (ô lọc cột + hàng chip). */
  statusOptions: { id: number; name: string }[] = [];

  /** Ba danh sách của ô lọc nạp sẵn. */
  warehouseFilterOptions: FilterOptions['warehouses'] = [];
  productFilterOptions: FilterOptions['products'] = [];
  userFilterOptions: FilterOptions['users'] = [];

  /** Khoảng ngày đang lọc sai (Từ > Đến — chỉ tới được qua tham số, ô khoảng của lõi không cho chọn): chặn gọi. */
  rangeInvalid = false;

  private filterOptionsLoaded = false;
  private filterOptionsSubscription?: Subscription;
  private destroyed = false;
  private readonly receiptEntry: StockReceiptEntry;

  /** Gắn service vào lớp nền, bật hàng chip Trạng thái, dựng lối mở hộp dùng chung và huỷ lượt đang chờ khi rời màn. */
  constructor(injector: Injector) {
    super(injector, StockReceiptService);   // TOKEN lớp service (base tự injector.get) — KHÔNG truyền instance
    this.initStatusChips({ param: 'status', order: STATUS_ORDER }, () => this.statusOptions, (p) => this.service.count(p));
    this.receiptEntry = new StockReceiptEntry(this.service, this.roleContext);
    injector.get(DestroyRef).onDestroy(() => { this.destroyed = true; this.receiptEntry.dispose(); });
  }

  /** Dựng nhãn Trạng thái rồi mở lưới. */
  override ngOnInit() {
    this.statusOptions = STATUS_ORDER.map((id) => ({ id, name: this.translate.instant(`stock-receipt.statuses.${id}`) }));
    super.ngOnInit();
  }

  /** Cỡ trang mặc định 50 (tối đa 100). */
  protected override get defaultPageSize(): number { return STOCK_RECEIPT_PAGE_SIZE; }

  /** FAIL-CLOSED quyền (RD-75): hành động spec khai mà DB chưa có RoleAction nhận khoá giả ⇒ nút ẩn. */
  override initGetRoleKey() {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    failClosedRoleKeys(this.roleKey, declared, STOCK_RECEIPT_ROLE_ACTIONS);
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

  /** Nạp luôn danh sách của ô lọc nếu chưa có (lần mở màn, sau đổi vai trò, sau khi lập phiếu, hoặc lượt nạp trước lỗi). */
  override searchPageApi(): Observable<any> {
    this.loadFilterOptions();
    return super.searchPageApi();
  }

  /** Nạp kho, sản phẩm và người lập / huỷ phiếu cho ba ô lọc (GET GetFilterOptions); thiếu quyền Index thì không gọi. */
  private loadFilterOptions(): void {
    if (this.filterOptionsLoaded || (this.filterOptionsSubscription && !this.filterOptionsSubscription.closed) || !this.hasRole(this.roleKey.Index)) return;
    this.filterOptionsSubscription = this.service.filterOptions().pipe(takeUntilDestroyed(this.injector.get(DestroyRef))).subscribe({
      next: (res) => {
        const options = this.responseAdapter.mutation(res).ok ? filterOptionsOf(this.responseAdapter.payload<unknown>(res), this.stoppedSuffix) : null;
        if (!options) return;
        this.filterOptionsLoaded = true;
        this.warehouseFilterOptions = options.warehouses;
        this.productFilterOptions = options.products;
        this.userFilterOptions = options.users;
        this.cdr.markForCheck();
      },
      error: () => undefined,   // interceptor đã báo; lượt tải lưới sau nạp lại
    });
  }

  /** Đổi VAI TRÒ ⇒ khách sạn khác: bỏ lọc theo Id / kho / sản phẩm / người, nạp lại danh sách của ô lọc và lưới. «Tải lại tất cả» ⇒ chỉ nạp lại danh sách của ô lọc. */
  protected override onContextChanged(change: ContextChange): void {
    this.receiptEntry.dispose();
    this.filterOptionsSubscription?.unsubscribe();
    this.filterOptionsLoaded = false;
    this.warehouseFilterOptions = [];
    this.productFilterOptions = [];
    this.userFilterOptions = [];
    if (change.kind === 'account') {
      const params = this.params as unknown as Record<string, unknown>;
      delete params['id'];
      delete params['warehouseId'];
      delete params['productId'];
      delete params['createdUser'];
      this.search();
    } else {
      this.loadFilterOptions();
    }
  }

  /** Chữ «(đã ngừng)» đã dịch. */
  get stoppedSuffix(): string { return this.translate.instant('stock-receipt.stoppedSuffix'); }

  /** Tên kho ở ô lưới (kho đã ngừng kèm «(đã ngừng)»). */
  warehouseText(el: StockReceiptDTO): string {
    return warehouseLabel(el.warehouseName, el.warehouseActive, this.stoppedSuffix);
  }

  /** «A, B +N» của cột Sản phẩm. */
  productsText(el: StockReceiptDTO): string {
    return productSummary(el.productNames, el.lineCount);
  }

  /** Nút trang: «Nhập kho» (quyền Create) + nút chung của lõi + trợ giúp. */
  get pageActions() {
    return [
      pageBtn('add_box', this.translate.instant('stock-receipt.receive'), () => this.openForm(), { role: this.roleKey.Create, primary: true, out: true }),
      ...this.basePageActions,
      this.baseHelpAction,
    ];
  }

  /** Cột tác vụ: «Xem» (Detail) và «Huỷ phiếu» (Cancel; chỉ phiếu Đã nhập — mở hộp xem rồi hỏi lý do, cần cả quyền Detail để đọc các dòng). */
  get rowActions() {
    return [
      rowBtn('visibility', (el: StockReceiptDTO) => this.openDetail(el), {
        label: this.translate.instant('stock-receipt.view'), tooltip: this.translate.instant('stock-receipt.view'), role: this.roleKey.Detail, out: true,
      }),
      rowBtn('block', (el: StockReceiptDTO) => this.openDetail(el, true), {
        label: this.translate.instant('stock-receipt.cancel'), tooltip: this.translate.instant('stock-receipt.cancel'), role: this.roleKey.Cancel, out: true,
        show: (el: StockReceiptDTO) => el.status === STOCK_RECEIPT_STATUS.Posted && this.hasRole(this.roleKey.Detail),
      }),
    ];
  }

  /** M2 «Hộp Phiếu nhập kho» (`dialog-xl`); đóng xong lớp nền tải lại lưới (và danh sách ô lọc — có thể thêm người lập). */
  openForm(): void {
    this.receiptEntry.openForm({}, (extra) => {
      this.filterOptionsLoaded = false;
      super.openEditDialog(StockReceiptFormComponent, null, 'dialog-xl', undefined, extra);
    });
  }

  /** M3 «Hộp xem phiếu» (`dialog-lg`) — chỉ khi có quyền Detail; `askCancel` mở thẳng hộp xác nhận «Huỷ phiếu». Đóng báo `true` (phiếu đã đổi) ⇒ tải lại lưới. */
  openDetail(row: StockReceiptDTO | null, askCancel = false): void {
    if (!row || !this.hasRole(this.roleKey.Detail)) return;
    this.receiptEntry.openDetail(row.id, (extra) => super.openEditDialog(StockReceiptDetailComponent, row, 'dialog-lg', (changed) => {
      if (changed && !this.destroyed) this.searchPage();
    }, extra), askCancel);
  }
}
