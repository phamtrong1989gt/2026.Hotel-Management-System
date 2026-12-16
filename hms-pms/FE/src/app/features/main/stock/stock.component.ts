// stock.component.ts — M1 «Danh sách tồn kho» (screens.yaml StockInventoryList, type: list, CHỈ ĐỌC; F-12-01). Route `stock` = RouterLink của adm.RoleController Stock (script sso-106).
// Đầu trang: tiêu đề «Tồn kho» (mục menu riêng — A-200, không còn hàng tab chung) · «Nhập kho» (chính, mở hộp «Phiếu nhập kho» của màn StockReceipt, quyền StockReceipt/Create — R-12-01-20, A-197) · nút chung của lõi (Làm mới…) + trợ giúp; KHÔNG Thêm / Xuất / Lịch sử / chọn dòng (UI-12-01-9; decisions #3).
// Hàng chip Tình trạng có số đếm qua CountInventory (UI-12-01-2; decisions #17). Tham số VW-13 nằm ở hàng lọc của lưới (UI-12-01-7, dev chốt 2026-12-15): cột Kho LUÔN hiện với ô chọn MỘT «Cộng tất cả kho» · «Tách từng kho» · một kho; cột «Tồn đến ngày» mang ô Ngày tra.
// Chú thích «Ngưỡng là của sản phẩm» dưới lưới khi đang chọn kho hoặc tách từng kho (R-12-01-14). Tìm sản phẩm bằng Key ở tiêu đề cột Sản phẩm (R-12-01-17).
// Menu ⋮ dòng: Xem biến động (M2 lọc sản phẩm) · Nhập kho (hộp «Phiếu nhập kho» điền sẵn sản phẩm + kho của dòng, chỉ UseWarehouse + Status, quyền StockReceipt/Create) · Chuyển kho (mở hộp của #40 tại chỗ, điền sẵn; nút lưu theo StockTransfer/Create). Bấm đúp ⇒ Xem biến động (UI-12-01-8) — cả hai lối kiểm quyền StockMovement/Index của màn ĐÍCH (route `stock-movement`). «Kiểm kê» (#39) chưa có màn ⇒ chưa có mục.
// THEO KHÁCH SẠN (H1): đổi vai trò thì bỏ lọc kho, nạp lại ngày hệ thống + danh sách kho và lưới.

import { Component, Injector, DestroyRef, ChangeDetectionStrategy, OnInit } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Observable, Subscription } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';   // SharedModule KHÔNG xuất g-empty-state — import riêng (thiếu ⇒ ngc NG8001, tsc KHÔNG bắt)
import {
  BaseMainModuleComponent, TableColumnConfig,
  col, colStt, colAction, pageBtn, rowBtn, cellName, cellText, cellPill, findText, findNumber, findDate,
} from '@ui/base/base-main-module.component';
import { StatusOption } from '@ui/status-chips';
import type { ContextChange } from '@core/services/role-context.service';
import { formatMoneyVi } from '@core/utils/money.util';
import { STOCK_DECIMALS, STOCK_LEVEL, STOCK_PAGE_SIZE, STOCK_ROLE_ACTIONS, StockInventoryDTO } from './stock.model';
import { StockService } from './stock.service';
import {
  WarehouseOption, WAREHOUSE_SPLIT, applyWarehouseChoice, asOfAfterSystemDate, codeList, failClosedRoleKeys, flagOn, formContextOf, inventorySortBy, normalizeWarehouseParams, productLabel, productTitle, receiveAllowed,
  thresholdNoteShown, toDateOnlyString, warehouseChoiceOf, warehouseLabel, warehouseOptions, stableList,
} from './stock.util';
import { stockRoleKey } from './parts/stock-role';
import { StockReceiptService } from '../stock-receipt/stock-receipt.service';
import { StockReceiptFormComponent } from '../stock-receipt/form/stock-receipt-form.component';
import { StockReceiptEntry } from '../stock-receipt/form/stock-receipt-entry';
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
  imports: [SharedModule, GEmptyStateComponent],
  providers: [StockService, StockTransferService, StockReceiptService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class StockComponent extends BaseMainModuleComponent<StockInventoryDTO, StockService> implements OnInit {
  override moduleName = 'Stock';                         // = id adm.RoleController đăng ký ở SSO (script sso-106) — quyền Index · Detail (Nhập kho là quyền của controller StockReceipt)
  override tableColumnSettingKey = this.moduleName;      // khoá lưu cấu hình cột của M1
  override modulePrefix = 'stock';                       // kebab = khoá i18n gốc = tên thư mục

  // Cột theo screens.yaml StockInventoryList.columns. Máy chủ chỉ sắp ProductCode · ProductName · Stock (api.yaml SearchInventory) ⇒ cột khác `sortable: false`.
  override columnConfigs: TableColumnConfig[] = [
    colStt(),
    // Ô tìm ở tiêu đề cột Sản phẩm khớp Mã hoặc Tên (UI-12-01-4) — `param` BẮT BUỘC = khoá BE đọc (`Key`) (lessons #23).
    // Ô Sản phẩm vẽ MỘT dòng «tên + mã» (#cellTpl) ⇒ rộng hơn bản hai dòng cũ (190px) để mã khỏi bị cắt.
    // WIDTH-OK: bề rộng theo chuỗi «Tên (minibar)  MÃ_SẢN_PHẨM» dài nhất đang có.
    col('productName', { width: '275px', sticky: true, cell: cellName(), find: { ...findText(), param: 'key' } }),
    // Ô chọn kho và ô Ngày tra là #findTpl: giá trị ô không trùng một tham số (xem applyWarehouseChoice · setAsOfDate).
    col('warehouseName', { width: '168px', sortable: false, cell: cellText(), find: { type: 'select', param: 'warehouseId', placeholder: 'stock.warehouseSum', items: () => this.warehouseChoices } }),
    col('unitName', { width: '100px', sortable: false, cell: cellText() }),
    col('stock', { width: '130px', align: 'right', cell: cellText(), find: { ...findDate(), param: 'asOfDate' } }),
    col('minimumInventory', { width: '76px', align: 'right', sortable: false, cell: cellText() }),
    col('maximumInventory', { width: '76px', align: 'right', sortable: false, cell: cellText() }),
    // Ô lọc Tình trạng = chọn NHIỀU từ danh mục tĩnh (#findTpl); đồng bộ với hàng chip qua cùng khoá `level`.
    // WIDTH-OK: giữ bề rộng đang dùng cho ô lọc chọn nhiều tự vẽ (#findTpl) và nhãn «Đã tắt theo dõi».
    col('level', { width: '135px', sortable: false, cell: cellPill(STOCK_LEVEL_PILL), find: { ...findNumber(), param: 'level' } }),
    colAction(),
  ];

  /** Tham số do cụm đầu lưới giữ (không có ô lọc cột) — tính là đang lọc (7.2). */
  override headerFilterKeys = ['byWarehouse', 'productId'];   // productId: lối sửa kiểm Đóng ngày «?productId=»

  /** Ngày hệ thống (`yyyy-MM-dd`); null = khách sạn chưa có (R-12-01-9) hoặc chưa nạp. */
  systemDate: string | null = null;

  /** Đã nạp ngữ cảnh (ngày hệ thống + kho) cho vai trò hiện tại. */
  contextLoaded = false;

  /** Mục của ô chọn ở cột Kho: «Tách từng kho» rồi các kho (kho đã ngừng kèm nhãn). */
  warehouseChoices: WarehouseOption[] = [];

  /** Danh mục tĩnh của Tình trạng (chip + ô lọc). */
  levelOptions: StatusOption[] = [];

  /** Nút ↻ ở đầu cột tác vụ: cùng đường «Làm mới» với nút «Tải lại» của trang (R-12-01-19). */
  override headerActions = this.buildHeaderActions();

  private contextSubscription?: Subscription;
  private readonly transferEntry: StockTransferEntry;
  private readonly receiptEntry: StockReceiptEntry;

  /** Gắn StockService vào lớp nền rồi bật hàng chip Tình trạng (đếm qua GET CountInventory, chọn nhiều). */
  constructor(injector: Injector) {
    super(injector, StockService);   // TOKEN lớp service (base tự injector.get) — KHÔNG truyền instance
    this.initStatusChips({ param: 'level', multi: true }, () => this.levelOptions, (p) => this.service.countInventory(p));
    this.transferEntry = new StockTransferEntry(injector.get(StockTransferService), this.roleContext);
    this.receiptEntry = new StockReceiptEntry(injector.get(StockReceiptService), this.roleContext);
    injector.get(DestroyRef).onDestroy(() => { this.transferEntry.dispose(); this.receiptEntry.dispose(); });
    this.translate.onLangChange.pipe(takeUntilDestroyed(injector.get(DestroyRef))).subscribe(() => { this.headerActions = this.buildHeaderActions(); });
  }

  /** Dựng lại nút ↻ (tooltip theo ngôn ngữ đang chọn; dựng lại khi đổi ngôn ngữ). */
  private buildHeaderActions() {
    return { action: [{ icon: 'refresh', tooltip: this.translate.instant('stock.reload'), click: () => this.refresh() }] };
  }

  /** Cỡ trang mặc định 50 (R-12-01-16). */
  protected override get defaultPageSize(): number { return STOCK_PAGE_SIZE; }

  /** Dựng danh mục Tình trạng đã dịch, rồi chạy vòng đời lớp nền; bảo đảm hai cột mang ô lọc đang hiện. */
  override ngOnInit() {
    this.levelOptions = Object.values(STOCK_LEVEL).map((id) => ({ id, name: this.translate.instant(`stock.levels.${id}`) }));
    super.ngOnInit();
    this.showFilterColumns();
  }

  /** Địa chỉ trang cũ có thể mang tổ hợp kho mà ô chọn một không vẽ được. */
  override initParams(): void {
    super.initParams();
    normalizeWarehouseParams(this.params as unknown as Record<string, unknown>);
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
        this.warehouseChoices = [{ id: WAREHOUSE_SPLIT, name: this.translate.instant('stock.warehouseSplit') }, ...warehouseOptions(context.warehouses, false, this.stoppedSuffix)];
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
    this.receiptEntry.dispose();
    this.contextSubscription?.unsubscribe();
    this.contextLoaded = false;
    this.systemDate = null;
    this.warehouseChoices = [];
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

  /** Mục đang chọn ở ô lọc cột Kho. */
  get warehouseChoice(): number | null { return warehouseChoiceOf(this.params as unknown as Record<string, unknown>); }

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

  /** Ghi mục chọn ở ô lọc cột Kho; ô chọn tự gọi tìm khi đóng danh sách ({@link runSearch}). */
  setWarehouseChoice(value: unknown): void {
    applyWarehouseChoice(this.params as unknown as Record<string, unknown>, value);
  }

  /** Cột Kho và Tồn mang ô lọc nên phải hiện (cấu hình cột lưu từ trước có thể đang ẩn cột Kho). */
  private showFilterColumns(): void {
    const hidden = this.columnConfigs.filter((c) => (c.key === 'warehouseName' || c.key === 'stock') && !c.visible);
    if (!hidden.length) return;
    hidden.forEach((c) => (c.visible = true));
    this.updateTableColumns();
  }

  /** Kho mà một dòng đang nói tới (hiện ở ô Kho, điền sẵn cho Nhập / Chuyển / Kiểm kê): kho của dòng khi tách từng kho, không thì kho đang chọn ở cột; cộng mọi kho ⇒ null. */
  rowWarehouseId(row: StockInventoryDTO): number | null {
    if (row.warehouseId) return row.warehouseId;
    const choice = this.warehouseChoice;
    return choice !== null && choice > 0 ? choice : null;
  }

  /** Gợi ý (title) của ô Sản phẩm: «Tên · Mã» — ô chỉ vẽ MỘT dòng, tên dài bị cắt «…» thì rê chuột xem đủ. */
  productTitle(row: StockInventoryDTO): string {
    return productTitle(row.productName, row.productCode);
  }

  /** Chữ ô Kho: tên kho (kho đã ngừng kèm «(đã ngừng)»), dòng cộng mọi kho ghi «Tất cả kho». */
  warehouseText(row: StockInventoryDTO): string {
    if (row.warehouseId) return warehouseLabel(row.warehouseName, row.warehouseActive, this.stoppedSuffix);
    const id = this.rowWarehouseId(row);
    return id === null ? this.translate.instant('stock.allWarehouses') : this.warehouseChoices.find((w) => w.id === id)?.name ?? '';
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

  /** Nút trang: «Nhập kho» (chính, quyền StockReceipt/Create) + nút chung của lõi («Tải lại» đi qua {@link refresh}, cấu hình cột) + trợ giúp. KHÔNG Thêm / Xuất / Lịch sử (UI-12-01-9). */
  get pageActions() {
    return [
      pageBtn('add_box', this.translate.instant('stock-receipt.receive'), () => this.openNewReceive(), { role: this.receiptEntry.roleKey['Create'], primary: true, out: true }),
      ...this.basePageActions.map((a) => (a.icon === 'refresh' ? { ...a, click: () => this.refresh() } : a)),
      this.baseHelpAction,
    ];
  }

  /** «Nhập kho» ở đầu trang: hộp «Phiếu nhập kho» (`dialog-xl`) không điền sẵn sản phẩm (R-12-01-20); đóng thì lớp nền tải lại lưới. */
  openNewReceive(): void {
    this.receiptEntry.openForm({}, (extra) => super.openEditDialog(StockReceiptFormComponent, null, 'dialog-xl', undefined, extra));
  }

  /** Menu ⋮ dòng (R-12-01-20): Xem biến động (luôn) · Nhập kho / Chuyển kho (chỉ sản phẩm theo dõi kho và đang dùng). */
  get rowActions() {
    return [
      rowBtn('timeline', (el: StockInventoryDTO) => this.openMovement(el), { label: this.translate.instant('stock.viewMovement'), role: this.movementRole, out: false, readSafe: true }),
      rowBtn('add_box', (el: StockInventoryDTO) => this.openReceive(el), { label: this.translate.instant('stock-receipt.receive'), role: this.receiptEntry.roleKey['Create'], out: false, show: (el: StockInventoryDTO) => receiveAllowed(el) }),
      rowBtn('swap_horiz', (el: StockInventoryDTO) => this.openTransfer(el), { label: this.translate.instant('stock.transfer'), out: false, show: (el: StockInventoryDTO) => receiveAllowed(el) }),
      rowBtn('fact_check', (el: StockInventoryDTO) => this.openCount(el), { label: this.translate.instant('stock.count'), role: this.countCreateRole, out: false, show: (el: StockInventoryDTO) => !!el.useWarehouse }),   // #39: lối «Kiểm kê» (R-12-01-20, R-12-04-8) — quyền StockCount/Create
    ];
  }

  /** Quyền StockMovement/Index của vai trò (màn ĐÍCH «Sổ biến động» là controller khác màn này): chưa có RoleAction ⇒ khoá giả ⇒ nút ẩn, bấm đúp không đi (fail-closed, RD-75). */
  get movementRole(): string { return stockRoleKey(this.roleContext, 'StockMovement', 'Index'); }

  /** M2 sổ biến động (route phẳng `stock-movement`) đã lọc theo sản phẩm của dòng (UI-12-01-8 — cũng là hành động bấm đúp; không đủ quyền màn đích thì không đi). */
  openMovement(row: StockInventoryDTO | null): void {
    if (!row || !this.hasRole(this.movementRole)) return;
    void this.router.navigate(['/manage', this.roleContext.currentRoleCodePath, 'stock-movement'], { queryParams: { productId: row.productId } });
  }

  /** «Nhập kho» từ một dòng: hộp «Phiếu nhập kho» (`dialog-xl`) có sản phẩm của dòng sẵn trong bảng (số lượng để trống) và kho của dòng khi đang xem theo từng kho; nhập xong lớp nền tải lại lưới. */
  openReceive(row: StockInventoryDTO): void {
    if (!receiveAllowed(row)) return;
    this.receiptEntry.openForm({ productId: row.productId, warehouseId: this.rowWarehouseId(row) }, (extra) => super.openEditDialog(StockReceiptFormComponent, null, 'dialog-xl', undefined, extra));
  }

  /** Quyền StockCount/Create của vai trò (controller khác màn này): RoleAction chưa có ⇒ khoá giả ⇒ nút ẩn (fail-closed, RD-75). */
  get countCreateRole(): string {
    const controller = (this.categoryData?.roleControllers ?? []).find((m: any) => m.id === 'StockCount') as { roleActions?: { actionName?: string; hashRole?: string }[] } | undefined;
    return controller?.roleActions?.find((a) => a.actionName === 'Create')?.hashRole ?? '__no-role-StockCount-Create__';
  }

  /** «Kiểm kê» (#39, R-12-04-8): mở màn phiếu kiểm kê với sản phẩm của dòng + kho của dòng (khi xem theo từng kho) ⇒ màn đó mở hộp Lập phiếu điền sẵn. Quyền do màn #39 kiểm. */
  openCount(row: StockInventoryDTO): void {
    const queryParams: Record<string, number> = { productId: row.productId };
    const warehouseId = this.rowWarehouseId(row);
    if (warehouseId) queryParams['warehouseId'] = warehouseId;
    void this.router.navigate(['/manage', this.roleContext.currentRoleCodePath, 'stock-count'], { queryParams });
  }

  /** Hộp «Chuyển kho» của #40 mở TẠI CHỖ (R-12-07-31): sản phẩm của dòng + kho của dòng (tách từng kho hoặc đang chọn một kho) làm kho nguồn; chuyển xong lớp nền tải lại lưới. Nút lưu theo StockTransfer/Create. */
  openTransfer(row: StockInventoryDTO): void {
    if (!receiveAllowed(row)) return;
    const prefill = { productId: row.productId, productLabel: productLabel(row.productCode, row.productName), warehouseId: this.rowWarehouseId(row) };
    this.transferEntry.openForm(prefill, (extra) => super.openEditDialog(StockTransferFormComponent, null, 'dialog-lg', undefined, extra));
  }
}
