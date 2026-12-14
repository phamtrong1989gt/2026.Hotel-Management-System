// stock.component.ts — M1 «Danh sách tồn kho» (screens.yaml StockInventoryList, type: list, CHỈ ĐỌC; F-12-01). Route `stock` = RouterLink của adm.RoleController Stock (script sso-106).
// Đầu trang: hàng tab chung của module Kho (UI-12-01-1) · «Nhập kho» (chính, quyền Receive — R-12-01-20) · nút chung của lõi (Làm mới…) + trợ giúp; KHÔNG Thêm / Xuất / Lịch sử / chọn dòng (UI-12-01-9; decisions #3).
// Hàng chip Tình trạng có số đếm qua CountInventory (UI-12-01-2; decisions #17). Cụm tham số VW-13 ở hàng công cụ (UI-12-01-7, không là ô lọc cột): Ngày tra · Kho (chọn nhiều, kèm «(đã ngừng)») · Xem theo từng kho.
// Cột Kho chỉ hiện khi bật «Xem theo từng kho»; chú thích «Ngưỡng là của sản phẩm» dưới lưới khi đang chọn kho hoặc bật công tắc (R-12-01-14). Tìm sản phẩm bằng Key ở tiêu đề cột Sản phẩm (R-12-01-17).
// Menu ⋮ dòng: Xem biến động (M2 lọc sản phẩm) · Nhập kho (M4, chỉ UseWarehouse + Status, quyền Receive) · Chuyển kho (mở hộp của #40 tại chỗ, điền sẵn; nút lưu theo StockTransfer/Create). Bấm đúp ⇒ Xem biến động (UI-12-01-8). «Kiểm kê» (#39) chưa có màn ⇒ chưa có mục.
// THEO KHÁCH SẠN (H1): đổi vai trò thì bỏ lọc kho, nạp lại ngày hệ thống + danh sách kho và lưới.

import { Component, Injector, DestroyRef, ChangeDetectionStrategy, OnInit } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Observable, Subscription } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';   // SharedModule KHÔNG xuất g-empty-state — import riêng (thiếu ⇒ ngc NG8001, tsc KHÔNG bắt)
import {
  BaseMainModuleComponent, TableColumnConfig,
  col, colStt, colAction, pageBtn, rowBtn, cellName, cellText, cellPill, findText, findNumber,
} from '@ui/base/base-main-module.component';
import { StatusOption } from '@ui/status-chips';
import type { ContextChange } from '@core/services/role-context.service';
import { formatMoneyVi } from '@core/utils/money.util';
import { STOCK_DECIMALS, STOCK_LEVEL, STOCK_PAGE_SIZE, STOCK_ROLE_ACTIONS, StockInventoryDTO } from './stock.model';
import { StockService } from './stock.service';
import {
  WarehouseOption, asOfAfterSystemDate, codeList, failClosedRoleKeys, flagOn, formContextOf, idList, inventorySortBy, productLabel, receiveAllowed,
  thresholdNoteShown, toDateOnlyString, warehouseLabel, warehouseOptions, stableList,
} from './stock.util';
import { StockTabsComponent } from './parts/stock-tabs.component';
import { StockReceiveFormComponent } from './receive/stock-receive-form.component';
import { StockTransferService } from '../stock-transfer/stock-transfer.service';
import { StockTransferFormComponent } from '../stock-transfer/form/stock-transfer-form.component';
import { StockTransferEntry } from '../stock-transfer/form/stock-transfer-entry';
import { stableDayDate } from '../../shared/stable-day-date.util';

/** Pill Tình trạng (UI-12-01-6): Tồn âm đỏ · Dưới tối thiểu cam · Vượt tối đa xanh dương · Bình thường xám · Đã tắt theo dõi xám có biểu tượng. Chữ Việt nguyên văn + khoá dịch (luật PILL-01). */
export const STOCK_LEVEL_PILL = {
  [STOCK_LEVEL.Disabled]: { text: 'Đã tắt theo dõi', textKey: 'stock.levels.0', icon: 'visibility_off', color: 'muted' as const },
  [STOCK_LEVEL.Negative]: { text: 'Tồn âm', textKey: 'stock.levels.1', icon: 'remove_circle', color: 'error' as const },
  [STOCK_LEVEL.BelowMinimum]: { text: 'Dưới tối thiểu', textKey: 'stock.levels.2', icon: 'south', color: 'warn' as const },
  [STOCK_LEVEL.AboveMaximum]: { text: 'Vượt tối đa', textKey: 'stock.levels.3', icon: 'north', color: 'info' as const },
  [STOCK_LEVEL.Normal]: { text: 'Bình thường', textKey: 'stock.levels.4', icon: 'check', color: 'muted' as const },
};

@Component({
  selector: 'app-stock',
  templateUrl: './stock.component.html',
  imports: [SharedModule, GEmptyStateComponent, StockTabsComponent],
  providers: [StockService, StockTransferService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class StockComponent extends BaseMainModuleComponent<StockInventoryDTO, StockService> implements OnInit {
  override moduleName = 'Stock';                         // = id adm.RoleController đăng ký ở SSO (script sso-106) — quyền Index · Detail · Receive
  override tableColumnSettingKey = this.moduleName;      // khoá lưu cấu hình cột của M1
  override modulePrefix = 'stock';                       // kebab = khoá i18n gốc = tên thư mục

  // Cột theo screens.yaml StockInventoryList.columns. Máy chủ chỉ sắp ProductCode · ProductName · Stock (api.yaml SearchInventory) ⇒ cột khác `sortable: false`.
  override columnConfigs: TableColumnConfig[] = [
    colStt(),
    // Ô tìm ở tiêu đề cột Sản phẩm khớp Mã hoặc Tên (UI-12-01-4) — `param` BẮT BUỘC = khoá BE đọc (`Key`) (lessons #23).
    col('productName', { width: '260px', sticky: true, cell: cellName(), find: { ...findText(), param: 'key' } }),
    col('warehouseName', { width: '180px', sortable: false, cell: cellText() }),
    col('unitName', { width: '110px', sortable: false, cell: cellText() }),
    col('stock', { width: '130px', align: 'right', cell: cellText() }),
    col('minimumInventory', { width: '120px', align: 'right', sortable: false, cell: cellText() }),
    col('maximumInventory', { width: '120px', align: 'right', sortable: false, cell: cellText() }),
    // Ô lọc Tình trạng = chọn NHIỀU từ danh mục tĩnh (#findTpl); đồng bộ với hàng chip qua cùng khoá `level`.
    // WIDTH-OK: giữ bề rộng đang dùng cho ô lọc chọn nhiều tự vẽ (#findTpl) và nhãn «Đã tắt theo dõi».
    col('level', { width: '170px', sortable: false, cell: cellPill(STOCK_LEVEL_PILL), find: { ...findNumber(), param: 'level' } }),
    colAction(),
  ];

  /** Tham số do cụm đầu lưới giữ (không có ô lọc cột) — tính là đang lọc (7.2). */
  override headerFilterKeys = ['asOfDate', 'warehouseId', 'byWarehouse', 'productId'];   // productId: lối sửa kiểm Đóng ngày «?productId=»

  /** Ngày hệ thống (`yyyy-MM-dd`); null = khách sạn chưa có (R-12-01-9) hoặc chưa nạp. */
  systemDate: string | null = null;

  /** Đã nạp ngữ cảnh (ngày hệ thống + kho) cho vai trò hiện tại. */
  contextLoaded = false;

  /** Danh sách kho cho ô lọc Kho (gồm kho đã ngừng kèm nhãn). */
  warehouseFilterOptions: WarehouseOption[] = [];

  /** Danh mục tĩnh của Tình trạng (chip + ô lọc). */
  levelOptions: StatusOption[] = [];

  /** Nút ↻ ở đầu cột tác vụ: cùng đường «Làm mới» với nút «Tải lại» của trang (R-12-01-19). */
  override headerActions = { action: [{ icon: 'refresh', tooltip: 'Tải lại', click: () => this.refresh() }] };

  private contextSubscription?: Subscription;
  private readonly transferEntry: StockTransferEntry;

  /** Gắn StockService vào lớp nền rồi bật hàng chip Tình trạng (đếm qua GET CountInventory, chọn nhiều). */
  constructor(injector: Injector) {
    super(injector, StockService);   // TOKEN lớp service (base tự injector.get) — KHÔNG truyền instance
    this.initStatusChips({ param: 'level', multi: true }, () => this.levelOptions, (p) => this.service.countInventory(p));
    this.transferEntry = new StockTransferEntry(injector.get(StockTransferService), this.roleContext);
    injector.get(DestroyRef).onDestroy(() => this.transferEntry.dispose());
  }

  /** Cỡ trang mặc định 50 (R-12-01-16). */
  protected override get defaultPageSize(): number { return STOCK_PAGE_SIZE; }

  /** Dựng danh mục Tình trạng đã dịch, rồi chạy vòng đời lớp nền; cột Kho hiện theo công tắc đọc từ URL. */
  override ngOnInit() {
    this.levelOptions = Object.values(STOCK_LEVEL).map((id) => ({ id, name: this.translate.instant(`stock.levels.${id}`) }));
    super.ngOnInit();
    this.applyWarehouseColumn();
  }

  /** FAIL-CLOSED quyền (RD-75): hành động spec khai mà DB chưa có RoleAction nhận khoá giả ⇒ nút ẩn. */
  override initGetRoleKey() {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    failClosedRoleKeys(this.roleKey, declared, STOCK_ROLE_ACTIONS);
  }

  /** Lưới đọc SearchInventory (không phải SearchPaged); nạp ngữ cảnh nếu chưa có; tên cột sắp đổi về đúng chữ của BE. */
  override searchPageApi(): Observable<any> {
    this.loadContext();
    const params = this.convertArrayParamsToString(this.params) as Record<string, unknown>;
    params['sortby'] = inventorySortBy(params['sortby']);
    return this.service.searchInventory(params);
  }

  /** Nạp ngày hệ thống + danh sách kho (GET GetFormContext) một lần mỗi vai trò; thiếu quyền Index thì không gọi. */
  private loadContext(): void {
    if (this.contextLoaded || (this.contextSubscription && !this.contextSubscription.closed) || !this.hasRole(this.roleKey.Index)) return;
    this.contextSubscription = this.service.formContext().pipe(takeUntilDestroyed(this.injector.get(DestroyRef))).subscribe({
      next: (res) => {
        const context = this.responseAdapter.mutation(res).ok ? formContextOf(this.responseAdapter.payload<unknown>(res)) : null;
        if (!context) return;
        this.contextLoaded = true;
        this.systemDate = context.systemDate;
        this.warehouseFilterOptions = warehouseOptions(context.warehouses, false, this.stoppedSuffix);
        this.cdr.markForCheck();
      },
      error: () => undefined,   // interceptor đã báo; lượt tải lưới sau nạp lại
    });
  }

  /** «Làm mới» (R-12-01-19): đọc lại NGÀY HỆ THỐNG và danh sách kho rồi tính lại lưới; ngày tra người dùng tự chọn (`asOfDate` trên tham số) được giữ. */
  refresh(): void {
    this.contextSubscription?.unsubscribe();
    this.contextLoaded = false;
    this.search();
  }

  /** Đổi VAI TRÒ ⇒ khách sạn khác: bỏ lọc kho / ngày tra, nạp lại ngữ cảnh và lưới. «Tải lại tất cả» ⇒ chỉ nạp lại ngữ cảnh. */
  protected override onContextChanged(change: ContextChange): void {
    this.transferEntry.dispose();
    this.contextSubscription?.unsubscribe();
    this.contextLoaded = false;
    this.systemDate = null;
    this.warehouseFilterOptions = [];
    if (change.kind === 'account') {
      const params = this.params as unknown as Record<string, unknown>;
      delete params['warehouseId'];
      delete params['asOfDate'];
      delete params['productId'];
      this.search();
    } else {
      this.loadContext();
    }
  }

  /** Chữ «(đã ngừng)» đã dịch. */
  get stoppedSuffix(): string { return this.translate.instant('stock.stoppedSuffix'); }

  /** Đang xem theo từng kho. */
  get byWarehouse(): boolean { return flagOn((this.params as any)['byWarehouse']); }

  /** Giá trị ô Ngày tra: ngày đã chọn, không thì ngày hệ thống (điền sẵn — F-12-01 M1). */
  get asOfDateValue(): Date | null { return stableDayDate((this.params as any)['asOfDate'] ?? this.systemDate); }

  /** Kho đang lọc (mảng Id cho ô chọn nhiều). */
  get warehouseValue(): number[] { return stableList(idList((this.params as any)['warehouseId'])); }

  /** Tình trạng đang lọc (mảng Id cho ô chọn nhiều — đồng bộ với chip). */
  get levelValue(): number[] { return stableList(codeList((this.params as any)['level'])); }

  /** Chú thích «Ngưỡng là của sản phẩm» (R-12-01-14). */
  get showThresholdNote(): boolean { return thresholdNoteShown(this.params as unknown as Record<string, unknown>); }

  /** Gợi ý khi Ngày tra lớn hơn ngày hệ thống. */
  get showFutureHint(): boolean { return asOfAfterSystemDate((this.params as any)['asOfDate'], this.systemDate); }

  /** Đổi Ngày tra: bằng ngày hệ thống ⇒ bỏ tham số (mặc định của máy chủ); trống ⇒ bỏ. Tải lại. */
  setAsOfDate(value: unknown): void {
    const day = toDateOnlyString(value);
    const params = this.params as unknown as Record<string, unknown>;
    if (day === null || day === this.systemDate) delete params['asOfDate'];
    else params['asOfDate'] = day;
    this.search();
  }

  /** Đổi bộ lọc Kho (chọn nhiều) rồi tải lại. */
  setWarehouses(value: unknown): void {
    const ids = idList(value);
    const params = this.params as unknown as Record<string, unknown>;
    if (ids.length) params['warehouseId'] = ids;
    else delete params['warehouseId'];
    this.search();
  }

  /** Bật / tắt «Xem theo từng kho»: hiện / ẩn cột Kho rồi tải lại. */
  setByWarehouse(value: unknown): void {
    const params = this.params as unknown as Record<string, unknown>;
    if (value === true) params['byWarehouse'] = true;
    else delete params['byWarehouse'];
    this.applyWarehouseColumn();
    this.search();
  }

  /** Cột Kho chỉ hiện khi xem theo từng kho (F-12-01 M1). */
  private applyWarehouseColumn(): void {
    const column = this.columnConfigs.find((c) => c.key === 'warehouseName');
    if (!column || column.visible === this.byWarehouse) return;
    column.visible = this.byWarehouse;
    this.updateTableColumns();
  }

  /** Tên kho ở ô lưới (kho đã ngừng kèm «(đã ngừng)»). */
  warehouseText(row: StockInventoryDTO): string {
    return warehouseLabel(row.warehouseName, row.warehouseActive, this.stoppedSuffix);
  }

  /** Tồn tại ngày tra: tối đa 3 chữ số thập phân, không đệm số 0 (96 ⇒ «96», 1,5 ⇒ «1,5»), số âm có dấu trừ (UI-12-01-5). */
  stockText(value: number): string {
    return formatMoneyVi(value, { maxDecimals: STOCK_DECIMALS });
  }

  /** Ngưỡng của sản phẩm (trống ⇒ «—»). */
  thresholdText(value: number | null | undefined): string {
    return typeof value === 'number' ? formatMoneyVi(value, { maxDecimals: STOCK_DECIMALS }) : '—';
  }

  /** Ô lọc đóng danh sách / Enter ⇒ tìm — hàm mũi tên để truyền cho `<g-cell-find [search]>` mà không mất `this`. */
  readonly runSearch = (): void => this.search();

  /** Tên tham số lọc của một cột ở hàng lọc. */
  findKey(col: any): string {
    return col?.find?.param || this.getParamKey(col);
  }

  /** Ghi giá trị một ô lọc vào `params`. */
  setFindValue(col: any, value: unknown): void {
    (this.params as any)[this.findKey(col)] = value;
  }

  /** Nút trang: «Nhập kho» (chính, quyền Receive) + nút chung của lõi («Tải lại» đi qua {@link refresh}, cấu hình cột) + trợ giúp. KHÔNG Thêm / Xuất / Lịch sử (UI-12-01-9). */
  get pageActions() {
    return [
      pageBtn('add_box', this.translate.instant('stock.receive'), () => this.openNewReceive(), { role: this.roleKey.Receive, primary: true, out: true }),
      ...this.basePageActions.map((a) => (a.icon === 'refresh' ? { ...a, click: () => this.refresh() } : a)),
      this.baseHelpAction,
    ];
  }

  /** «Nhập kho» ở đầu trang: hộp không điền sẵn sản phẩm (R-12-01-20); đóng thì lớp nền tải lại lưới. */
  openNewReceive(): void {
    super.openEditDialog(StockReceiveFormComponent, null, 'dialog-md');
  }

  /** Menu ⋮ dòng (R-12-01-20): Xem biến động (luôn) · Nhập kho / Chuyển kho (chỉ sản phẩm theo dõi kho và đang dùng). */
  get rowActions() {
    return [
      rowBtn('timeline', (el: StockInventoryDTO) => this.openMovement(el), { label: this.translate.instant('stock.viewMovement'), role: this.roleKey.Index, out: false, readSafe: true }),
      rowBtn('add_box', (el: StockInventoryDTO) => this.openReceive(el), { label: this.translate.instant('stock.receive'), role: this.roleKey.Receive, out: false, show: (el: StockInventoryDTO) => receiveAllowed(el) }),
      rowBtn('swap_horiz', (el: StockInventoryDTO) => this.openTransfer(el), { label: this.translate.instant('stock.transfer'), out: false, show: (el: StockInventoryDTO) => receiveAllowed(el) }),
      rowBtn('fact_check', (el: StockInventoryDTO) => this.openCount(el), { label: this.translate.instant('stock.count'), role: this.countCreateRole, out: false, show: (el: StockInventoryDTO) => !!el.useWarehouse }),   // #39: lối «Kiểm kê» (R-12-01-20, R-12-04-8) — quyền StockCount/Create
    ];
  }

  /** M2 sổ biến động đã lọc theo sản phẩm của dòng (UI-12-01-8 — cũng là hành động bấm đúp). */
  openMovement(row: StockInventoryDTO | null): void {
    if (!row) return;
    void this.router.navigate(['/manage', this.roleContext.currentRoleCodePath, 'stock', 'movement'], { queryParams: { productId: row.productId } });
  }

  /** M4 «Nhập kho» điền sẵn sản phẩm của dòng (đổi được — UI-12-03-5) và kho của dòng khi đang xem theo từng kho; nhập xong lớp nền tải lại lưới. */
  openReceive(row: StockInventoryDTO): void {
    if (!receiveAllowed(row)) return;
    super.openEditDialog(StockReceiveFormComponent, null, 'dialog-md', undefined, {
      productId: row.productId,
      productLabel: productLabel(row.productCode, row.productName),
      warehouseId: this.byWarehouse ? row.warehouseId ?? null : null,
    });
  }

  /** Quyền StockCount/Create của vai trò (controller khác màn này): RoleAction chưa có ⇒ khoá giả ⇒ nút ẩn (fail-closed, RD-75). */
  get countCreateRole(): string {
    const controller = (this.categoryData?.roleControllers ?? []).find((m: any) => m.id === 'StockCount') as { roleActions?: { actionName?: string; hashRole?: string }[] } | undefined;
    return controller?.roleActions?.find((a) => a.actionName === 'Create')?.hashRole ?? '__no-role-StockCount-Create__';
  }

  /** «Kiểm kê» (#39, R-12-04-8): mở màn phiếu kiểm kê với sản phẩm của dòng + kho của dòng (khi xem theo từng kho) ⇒ màn đó mở hộp Lập phiếu điền sẵn. Quyền do màn #39 kiểm. */
  openCount(row: StockInventoryDTO): void {
    const queryParams: Record<string, number> = { productId: row.productId };
    if (this.byWarehouse && row.warehouseId) queryParams['warehouseId'] = row.warehouseId;
    void this.router.navigate(['/manage', this.roleContext.currentRoleCodePath, 'stock-count'], { queryParams });
  }

  /** Hộp «Chuyển kho» của #40 mở TẠI CHỖ (R-12-07-31): sản phẩm của dòng + kho của dòng làm kho nguồn khi xem theo từng kho; chuyển xong lớp nền tải lại lưới. Nút lưu theo StockTransfer/Create. */
  openTransfer(row: StockInventoryDTO): void {
    if (!receiveAllowed(row)) return;
    const prefill = { productId: row.productId, productLabel: productLabel(row.productCode, row.productName), warehouseId: this.byWarehouse ? row.warehouseId ?? null : null };
    this.transferEntry.openForm(prefill, (extra) => super.openEditDialog(StockTransferFormComponent, null, 'dialog-lg', undefined, extra));
  }
}
