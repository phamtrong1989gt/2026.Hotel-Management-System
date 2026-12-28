// product.component.ts — M1 «Danh sách sản phẩm» (screens.yaml ProductList, type: list) — gen bởi fe-developer từ biến thể list-chips (cột trạng thái BOOL ⇒ hàng chip bản BOOL) + biến thể [B] có bulk.
// MÀN RIÊNG route FE `product` (= RouterLink của adm.RoleController Product, script sso-078) trong menu «Cấu hình khách sạn» (DEV CHỐT 3 — KHÔNG tab): MỘT lưới sản phẩm của khách sạn đang làm việc (H1 — khách sạn suy từ VAI TRÒ).
// Tìm / lọc ở TIÊU ĐỀ CỘT (Mã · Tên · Đơn vị chọn nhiều · Trạng thái) — KHÔNG ô tìm nhanh riêng. Nút trang: Thêm mới · Xuất Excel · Nhập Excel · «Danh mục kho» (mở màn `warehouse`, quyền Warehouse/Index) · Lịch sử.
// Nút dòng: Sửa (bấm đúp cũng mở) · «Đổi giá, giá nhập và cờ kho» (quyền riêng EditPricing, R-02-11-28) · Lịch sử. KHÔNG nút xoá ở dòng (batch_gate: bulkActions có delete; xoá một bản ghi = nút Xoá ở footer hộp Sửa).
// Menu "Hành động (N)": Xuất đã chọn · Đặt Sử dụng · Đặt Ngừng sử dụng (đếm tham chiếu trước, recipe B24) · Xoá hàng loạt (đặt CUỐI) — R-02-11-27.
// LỖI MÃ KHÁCH SẠN (A-83, fe-patterns §B26): vai trò thuộc đơn vị CHƯA gắn khách sạn ⇒ 400 HOTEL_NOT_ASSIGNED (interceptor chung toast câu của máy chủ + lưới hiện trạng thái lỗi «Thử lại»); 403 HOTEL_ACCESS_DENIED do `errorInterceptor` xử lý.

import { Component, Injector, DestroyRef, ChangeDetectionStrategy } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { EMPTY, Observable, takeWhile } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';   // SharedModule KHÔNG xuất g-empty-state — import riêng (thiếu ⇒ ngc NG8001, tsc KHÔNG bắt)
import {
  BaseMainModuleComponent, TableColumnConfig,
  col, colSelect, colStt, colAction, pageBtn,
  addBtn, exportBtn, importBtn, editRow, rowBtn, bulkBtn, deleteBulk, exportSelectedBulk,
  cellName, cellText, cellBool, cellBoolPillPreset, cellCreatedDate, cellUpdatedDate, findText, findNumber, findBool,
} from '@ui/base/base-main-module.component';
import type { ContextChange } from '@core/services/role-context.service';
import type { BatchConfirmData } from '@ui/dialogs/batch-confirm/batch-confirm.component';
import { roleKeyOf } from '@ui/base/object-history';
import { createGuardedBulkConfirm } from '@ui/dialogs/count-confirm/count-confirm.factory';
import { StatusOption } from '@ui/status-chips';
import { UnitOption, applyUnitListContext, createUnitOptionsLoader, unitOptionsOf } from '../../shared/unit-options.util';
import { PRODUCT_PAGE_SIZE, PRODUCT_UNIT_FILTER_PARAM, ProductDTO } from './product.model';
import { ProductService } from './product.service';
import { formatInventory } from './product-payload.util';
import { ProductEditComponent } from './edit/product-edit.component';
import { ProductPricingComponent } from './pricing/product-pricing.component';
import { openNote } from '../../shared/open-usage.util';

@Component({
  selector: 'app-product',
  templateUrl: './product.component.html',
  imports: [SharedModule, GEmptyStateComponent],   // `g-status-chips` ĐÃ nằm trong SharedModule
  providers: [ProductService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class ProductComponent extends BaseMainModuleComponent<ProductDTO, ProductService> {
  override moduleName = 'Product';                       // = id adm.RoleController đăng ký ở SSO (script sso-078) — quyền + «Lịch sử»
  override tableColumnSettingKey = this.moduleName;  // khoá lưu cấu hình cột
  override modulePrefix = 'product';                 // kebab = khoá i18n gốc = tên thư mục

  // Cột theo screens.yaml ProductList.columns (UI-02-11-1). HIỆN MẶC ĐỊNH (7 cột dữ liệu): Mã · Tên · Dịch vụ liên kết · Đơn vị · Giá bán · Theo dõi tồn kho · Trạng thái (+ ô chọn dòng · STT · thao tác).
  // ẨN MẶC ĐỊNH (bật ở «cấu hình cột»): Giá nhập · Tồn tối thiểu · Tồn tối đa · Ngày tạo · Ngày sửa. Khoá SẮP chỉ ở cột BE cho sắp (model.yaml search.sortableFields): Dịch vụ liên kết, Đơn vị `sortable: false`.
  override columnConfigs: TableColumnConfig[] = [
    colSelect(),
    colStt(),
    // Cột Mã (kinds/list.md L8): Mã nhập tay chỉ có giới hạn kỹ thuật ≤ 50, dev CHƯA chốt độ dài thực tế ⇒ KHÔNG khai CODE-LEN thấp: dùng mặc định «chưa biết độ dài» 190px (cùng Zone / Service).
    col('code', { width: '190px', sticky: true, cell: cellName(), find: findText() }),
    col('name', { width: '240px', cell: cellText('strong'), find: findText() }),
    col('status', { cell: cellBoolPillPreset('inUse', 'success', 'muted'), find: findBool() }),   // pill «Sử dụng / Ngừng sử dụng» (dev 2026-12-24)
    // Tên các dịch vụ liên kết (BE trả chuỗi nối); sản phẩm không còn liên kết ⇒ pill cảnh báo «Chưa gắn dịch vụ» do #cellTpl vẽ từ `hasNoService` (R-02-11-21). Chữ dài cắt «…», đủ chữ ở title.
    col('serviceNames', { hidden: true, width: '220px', sortable: false, cell: cellText() }),
    // Đơn vị tính theo khách sạn (A-97): ô lưới hiện `unitName` máy chủ trả (`field`), ô lọc chọn NHIỀU từ `unitFilterOptions` (`#findTpl`, khoá `unitId_find`) — không đọc categoryData; BE nhận tham số `unitIds` ⇒ khai `param`.
    col('unitId', { field: 'unitName', width: '120px', sortable: false, cell: cellText(), find: { ...findNumber(), param: PRODUCT_UNIT_FILTER_PARAM } }),
    col('price', { width: '130px', cell: { type: 'price' } }),
    col('useWarehouse', { hidden: true, cell: cellBool() }),   // cột cờ: KHÔNG khai width — lõi tự tính theo nhãn + tiêu đề (UL27, kinds/list.md L10; A-145)
    col('importPrice', { width: '130px', hidden: true, cell: { type: 'price' } }),
    // Ngưỡng tồn: #cellTpl định dạng kiểu Việt Nam (≤ 2 chữ số thập phân), khoá cột GIỮ khoá BE để sắp đúng.
    col('minimumInventory', { width: '120px', hidden: true, cell: cellText() }),
    col('maximumInventory', { width: '120px', hidden: true, cell: cellText() }),
    col('createdDate', { width: '150px', hidden: true, cell: cellCreatedDate() }),
    col('updatedDate', { width: '150px', hidden: true, cell: cellUpdatedDate() }),
    colAction(),
  ];

  /**
   * FAIL-CLOSED quyền (RD-75): `hasRole(undefined)` của lõi trả TRUE, nên quyền spec khai mà DB chưa có RoleAction phải nhận khoá giả — nếu không nút hiện cho MỌI người rồi bấm ra 403.
   * Quyền của màn (api.yaml permission:): Index (SearchPaged · Count · GetById · CountReferences · CountReferencesBatch · SearchServices) · Edit (Create · Edit · BatchActivate · BatchDeactivate · ImportTemplate · Import)
   * · Delete (Delete · BatchDelete) · Export · EditPricing (EditPricing — quyền riêng R-02-11-28).
   */
  override initGetRoleKey() {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    if (declared) for (const a of ['Index', 'Edit', 'Delete', 'Export', 'EditPricing']) this.roleKey[a] ??= `__no-role-${a}__`;
  }

  /**
   * Dựng màn danh sách: gắn service vào lớp nền rồi bật hàng chip trạng thái bằng MỘT dòng `initStatusChips` (SAU `super(...)`). Cột `status` là bool (`find: findBool()`) ⇒ bản BOOL:
   * `boolParam: true` (tham số lọc «true» / «false», danh mục chip tĩnh id 1 / 0), chọn đơn. Lớp nền tự nối cả vòng đời chip.
   */
  constructor(injector: Injector) {
    super(injector, ProductService);
    this.initStatusChips({ param: 'status', boolParam: true, multi: false }, () => this.flagOptions(), (p) => this.service.count(p));
  }

  /** Danh mục chip TĨNH của cột bool: id SỐ 1 = Sử dụng, 0 = Ngừng sử dụng (khớp dây `Count`). */
  private flagOptions(): StatusOption[] {
    return [{ id: 1, name: this.translate.instant('product.statusActive') }, { id: 0, name: this.translate.instant('product.statusInactive') }];
  }

  /** Cỡ trang MẶC ĐỊNH của màn = 50 (R-02-11-24): ghi đè accessor của lớp nền; BE kẹp tối đa 100. */
  protected override get defaultPageSize(): number { return PRODUCT_PAGE_SIZE; }

  // ── ĐƠN VỊ TÍNH THEO KHÁCH SẠN (A-97) ───────────────────────────────────────

  /** Đơn vị tính của khách sạn của vai trò cho ô lọc cột Đơn vị — gồm cả đơn vị đã Ngừng sử dụng (lọc dữ liệu lịch sử). */
  unitFilterOptions: UnitOption[] = [];

  /** Nạp `unitFilterOptions` (GET /SearchUnits), chỉ nhận kết quả của lượt mới nhất. */
  private readonly unitLoader = createUnitOptionsLoader(
    (done) => this.service.searchUnits().pipe(takeUntilDestroyed(this.injector.get(DestroyRef))).subscribe({
      next: (res) => done(this.responseAdapter.mutation(res).ok ? unitOptionsOf(this.responseAdapter.payload<unknown>(res)) : null),
      error: () => done(null),
    }),
    (options) => { this.unitFilterOptions = options; this.cdr.markForCheck(); },
  );

  /** Ô lọc đóng danh sách / Enter ⇒ tìm — hàm mũi tên để truyền cho `<g-cell-find [search]>` mà không mất `this`. */
  readonly runSearch = (): void => this.search();

  /** Nạp đơn vị tính cho ô lọc nếu chưa có. Thiếu quyền Index ⇒ không gọi. */
  private loadUnits(): void {
    if (this.hasRole(this.roleKey.Index)) this.unitLoader.load();
  }

  /** Lượt gọi lưới của lớp nền: nạp luôn đơn vị tính nếu chưa có (lần mở màn, sau khi đổi vai trò, hoặc lượt nạp trước lỗi). */
  override searchPageApi(): Observable<any> {
    this.loadUnits();
    return super.searchPageApi();
  }

  /** Đơn vị của vai trò đang dùng ứng với dữ liệu đang hiện — máy chủ suy khách sạn từ đơn vị này (A-83), nên đơn vị đổi = khách sạn đổi. */
  private loadedDepartment = this.roleContext.currentDepartment;

  /** Số thứ tự lượt khách sạn: tăng mỗi lần đổi khách sạn; việc bắt đầu ở lượt cũ (đếm tham chiếu, hộp xác nhận, «thử lại» của lô) không được ghi tiếp (A-140 C7 / A-142, lessons #25 — khuôn floor.component). */
  private hotelTurn = 0;

  /**
   * Đổi VAI TRÒ (`account`) ⇒ khách sạn đang mở có thể đổi (A-83, A-97): bỏ đơn vị đang lọc, nạp lại và tải lại lưới. «Tải lại tất cả» ⇒ chỉ nạp lại đơn vị.
   * Đơn vị khác lượt trước ⇒ khách sạn khác (A-142): tăng lượt, bỏ NGAY dòng + lựa chọn + tổng số của khách sạn cũ (lô còn treo của lượt cũ không gửi — `sameTurn`).
   */
  protected override onContextChanged(change: ContextChange): void {
    const reload = applyUnitListContext(change, this.params as unknown as Record<string, unknown>, PRODUCT_UNIT_FILTER_PARAM, this.unitLoader);
    if (change.kind === 'account') {
      const department = this.roleContext.currentDepartment;
      if (department !== this.loadedDepartment) {
        this.loadedDepartment = department;
        this.hotelTurn++;
        this.listData = [];
        this.selection.clear();
        if (this.paginator) this.paginator.length = 0;
      }
      this.search();   // lượt tải này nạp luôn đơn vị tính (searchPageApi)
    } else if (reload) this.loadUnits();
  }

  /**
   * Lời gọi ghi của một thao tác hàng loạt bắt đầu ở lượt `turn`: còn đúng lượt ⇒ gọi như thường; đã đổi khách sạn ⇒ BÁO `product.hotelChanged` rồi không gọi gì (nguồn rỗng) —
   * «Thử lại» của bảng kết quả lô / đồng ý hộp xác nhận lô không được đóng hộp im lặng (khuôn floor.component, review Room 2026-12-02 mục 3). Tham số: `turn` lượt lúc bắt đầu; `call` tạo lời gọi ghi.
   */
  private sameTurn<R>(turn: number, call: () => Observable<R>): Observable<R> {
    if (turn === this.hotelTurn) return call();
    this.gSnack.warn({ title: this.translate.instant('product.hotelChanged') });
    return EMPTY;
  }

  /** Mọi hộp xác nhận hàng loạt của lớp nền (ở màn này: Xoá hàng loạt): đồng ý hoặc «thử lại» sau khi đã đổi khách sạn thì KHÔNG gửi Id của khách sạn cũ. Tham số như lớp nền. */
  protected override confirmBulk(label: string, dialogData: BatchConfirmData, apiCall: (ids: any[], note?: string) => Observable<any>): void {
    const turn = this.hotelTurn;
    super.confirmBulk(label, dialogData, (ids, note) => this.sameTurn(turn, () => apiCall(ids, note)));
  }

  /** Tên tham số lọc của một cột ở hàng lọc (đọc cả `find.param` — Đơn vị ⇒ `unitIds`). */
  findKey(col: any): string {
    return col?.find?.param || this.getParamKey(col);
  }

  /** Ghi giá trị một ô lọc vào `params` (cùng việc `g-table-template.onFindChange` làm cho ô lọc mặc định). */
  setFindValue(col: any, value: unknown): void {
    (this.params as any)[this.findKey(col)] = value;
  }

  /** Chữ của ô «Tồn tối thiểu / tối đa» (định dạng Việt Nam); không khai ⇒ ''. Tham số: `value` số của dòng. */
  inventoryText(value: unknown): string {
    return formatInventory(value);
  }

  // historyPageAction + historyRowAction BẮT BUỘC (gate check:history); baseHelpAction tự ẩn khi i18n chưa có {prefix}.helpBody.
  get pageActions() {
    return [
      addBtn(() => this.openEditDialogLocal(null), this.roleKey.Edit),
      exportBtn(() => this.exportExcel(), this.roleKey.Export),
      importBtn(() => this.openImportDialog(), this.roleKey.Edit),
      // «Danh mục kho» (R-02-11-11 tạo Kho chính dự phòng; quản lý kho ở F-02-16): nút chỉ hiện khi có quyền Index của controller Warehouse (fail-closed).
      pageBtn('warehouse', this.translate.instant('product.btnWarehouse'), () => this.openWarehouses(), {
        role: roleKeyOf(this.roleContext, 'Warehouse', 'Index') ?? '__no-role-Index__',
      }),
      this.historyPageAction,
      ...this.basePageActions,
      this.baseHelpAction,
    ];
  }

  /** Nút dòng, hiện thẳng: Sửa (bấm đúp dòng cũng mở) · «Đổi giá, giá nhập và theo dõi tồn kho» (quyền riêng EditPricing — R-02-11-28) · Lịch sử. KHÔNG nút xoá ở dòng (batch_gate: bulkActions có delete). */
  get rowActions() {
    return [
      editRow((el: ProductDTO) => this.openEditDialogLocal(el), this.roleKey.Edit),
      rowBtn('payments', (el: ProductDTO) => this.openPricingDialogLocal(el), {
        tooltip: this.translate.instant('product.rowEditPricing'), role: this.roleKey.EditPricing, out: true,
      }),
      { ...this.historyRowAction, out: true },   // menu «⋮» chỉ còn «Lịch sử» ⇒ nút thẳng (dev 2026-12-24)
    ];
  }

  // Menu "Hành động (N)" (screens.yaml bulkActions: [export, custom, delete]): quyền theo hành động đơn (Xuất = Export · Đặt Sử dụng / Ngừng sử dụng = Edit · Xoá = Delete); mục phá huỷ đặt CUỐI.
  get bulkActions() {
    return [
      exportSelectedBulk(() => this.exportSelected(), this.roleKey.Export),
      bulkBtn('toggle_on', this.translate.instant('product.bulkActivate'), () => this.bulkActivate(), { role: this.roleKey.Edit }),
      bulkBtn('toggle_off', this.translate.instant('product.bulkDeactivate'), () => this.bulkDeactivate(), { role: this.roleKey.Edit }),
      { ...deleteBulk(() => this.bulkDelete(), this.roleKey.Delete), label: this.translate.instant('product.bulkDelete') },
    ];
  }

  /** Tên hiển thị của một dòng trong hộp xác nhận xoá hàng loạt và bảng kết quả từng dòng: «Mã – Tên». */
  protected override bulkItemName(item: any): string {
    return item?.code && item?.name ? `${item.code} – ${item.name}` : (item?.name ?? item?.code ?? item?.id);
  }

  /** Mở hộp Thêm / Sửa sản phẩm (M2, `dialog-lg`): `data` null ⇒ Thêm mới; có dòng ⇒ Sửa (hộp tự nạp lại bản ghi mới nhất bằng GetById). Đóng xong lớp nền tải lại lưới và đếm lại chip. */
  openEditDialogLocal(data: ProductDTO | null) {
    super.openEditDialog(ProductEditComponent, data, 'dialog-lg');
  }

  /** Mở hộp «Đổi giá, giá nhập và cờ kho» (M3, `dialog-md`) của một sản phẩm. Đóng xong lớp nền tải lại lưới (giá mới hiện ngay). */
  openPricingDialogLocal(data: ProductDTO) {
    super.openEditDialog(ProductPricingComponent, data, 'dialog-md');
  }

  /** «Danh mục kho»: mở màn route `warehouse` theo vai trò đang dùng (F-02-16 là màn riêng, không phải hộp con). Không gọi API. */
  openWarehouses(): void {
    void this.router.navigate(['/manage', this.roleContext.currentRoleCodePath, 'warehouse']);
  }

  // ── HÀNG LOẠT ───────────────────────────────────────────────────────────────

  /** Đặt Sử dụng hàng loạt: gọi thẳng BatchActivate qua `runBulk` (toàn OK ⇒ toast; dòng bị chặn SERVICE_REQUIRED / SERVICE_INVALID ⇒ BulkResultDialog). Không có dòng chọn ⇒ không làm gì. */
  bulkActivate() {
    const ids = this.selectedIds();
    if (!ids.length) return;
    const turn = this.hotelTurn;
    this.runBulk(this.translate.instant('product.bulkActivate'), ids, (rows) => this.sameTurn(turn, () => this.service.batchActivate(rows)));
  }

  /**
   * «Đếm trước rồi xác nhận» hàng loạt ĐÃ GÓI SẴN cờ bận (lõi `createGuardedBulkConfirm`, recipe fe-patterns §B24): chặn bấm lần hai khi CountReferencesBatch / hộp xác nhận / BatchDeactivate chưa xong.
   * Dựng ở khởi tạo trường (trong ngữ cảnh inject).
   */
  private readonly deactivate = createGuardedBulkConfirm();

  /**
   * Đặt Ngừng sử dụng hàng loạt (R-02-11-20 / 27): đếm CountReferencesBatch; có dòng còn tham chiếu ⇒ MỘT hộp xác nhận chung nêu tổng + số từng dòng (khoá `product.confirm.deactivateBulk.*`);
   * helper chỉ tính dòng có số > 0 ⇒ KHÔNG có dòng nào còn tham chiếu thì không hộp, gọi thẳng BatchDeactivate. Từ chối ⇒ không ghi; không đếm được ⇒ không ghi (fail-closed).
   */
  async bulkDeactivate() {
    const ids = this.selectedIds();
    if (!ids.length) return;
    const label = this.translate.instant('product.bulkDeactivate');
    const turn = this.hotelTurn;
    await this.deactivate.run({
      ids,
      countApi: (rows) => this.service.countReferencesBatch(rows).pipe(takeWhile(() => turn === this.hotelTurn)),
      i18nPrefix: 'product.confirm.deactivateBulk',
      lineParams: (row) => ({ code: row.code, name: row.name, n: row.count, open: openNote((k, p) => this.translate.instant(k, p), 'product.confirm.openNote', row) }),
      proceed: (track) => {
        if (turn !== this.hotelTurn) return;   // đã đổi khách sạn trong lúc hộp xác nhận mở ⇒ không ghi, không đụng lưới mới
        this.runBulk(label, ids, (rows) => this.sameTurn(turn, () => track(this.service.batchDeactivate(rows))));
      },
    });
  }

  /** Id các dòng đang được chọn trong trang hiện tại (lớp nền tự bỏ chọn khi tải lại). */
  private selectedIds(): number[] {
    return this.selection.selected.map((x: ProductDTO) => x.id);
  }
}
