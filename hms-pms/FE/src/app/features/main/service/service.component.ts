// service.component.ts — S1 «Danh sách dịch vụ» (screens.yaml ServiceList, type: list) — gen bởi fe-developer từ biến thể list-chips (cột trạng thái BOOL ⇒ hàng chip bản BOOL, OUTPUT RULE 18) + biến thể [B] có bulk.
// MÀN RIÊNG trong menu «Cấu hình khách sạn» (route FE `service` = RouterLink của adm.RoleController Service, script sso-072; dev chốt 2026-11-22 — KHÔNG khung phải trong tab, KHÔNG SPLIT-OK): MỘT lưới dịch vụ của khách sạn đang mở
// (H1 — khách sạn suy từ VAI TRÒ, không do màn gửi). Cùng khuôn Zone (#8): Xuất Excel + Nhập Excel + ô chọn dòng (colSelect, đầu tiên) + menu hàng loạt (bulkActions: [export, custom, delete]).
// KHÁC Zone: (1) cột «Loại dịch vụ» có ô lọc CHỌN MỘT qua API (khung chưa có lọc chọn nhiều theo API cho khoá ngoại theo khách sạn — GAP G3 của Floor, đã báo `_pending`); (2) MỘT bộ cột chung, thuộc tính riêng của từng bản chất là cột ẨN MẶC ĐỊNH
// (screens.yaml chưa có khoá `hidden` — cấu hình cột ở FE, GAP G4); (3) hàng loạt thêm «Đổi thuế suất» / «Đổi phí dịch vụ» (nhập MỘT giá trị 0–100 — GAP G1); (4) nút dòng «Đổi giá, thuế, phí» (chỉ Revenue, quyền ChangePricing);
// (5) nhãn cạnh Tên (Giao dịch Discount · Chưa hiệu lực · Hết hiệu lực · Chưa gắn sản phẩm) dựng từ cờ của DTO.
// Menu "Hành động (N)": Xuất đã chọn · Đặt Sử dụng · Đặt Ngừng sử dụng (hộp đếm tham chiếu, recipe B24) · Đổi thuế suất · Đổi phí dịch vụ · Xoá hàng loạt (đặt CUỐI). KHÔNG nút xoá ở dòng (batch_gate: bulkActions có delete ⇒ rowActions KHÔNG delete;
// xoá MỘT bản ghi = nút Xóa ở footer hộp Sửa). Tìm ở TIÊU ĐỀ CỘT Loại / Mã / Tên / Đơn vị / Trạng thái, không ô tìm nhanh riêng (UI-02-10-8, luật L4).
// LỖI MÃ KHÁCH SẠN (A-83, fe-patterns §B26): vai trò thuộc đơn vị CHƯA gắn khách sạn ⇒ SearchPaged 400 `HOTEL_NOT_ASSIGNED` (interceptor chung toast câu của máy chủ + lưới hiện trạng thái lỗi «Thử lại», màn bổ sung dòng mô tả `service.loadError.hint`);
// 403 `HOTEL_ACCESS_DENIED` do `errorInterceptor` xử lý — màn KHÔNG có nhánh 403 riêng và KHÔNG gắn `RAW_ERROR` cho request lưới.

import { Component, Injector, DestroyRef, ChangeDetectionStrategy } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { EMPTY, Observable, firstValueFrom, takeWhile } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';   // SharedModule KHÔNG xuất g-empty-state — import riêng (thiếu ⇒ ngc NG8001, tsc KHÔNG bắt)
import {
  BaseMainModuleComponent, TableColumnConfig,
  col, colSelect, colStt, colAction,
  addBtn, exportBtn, importBtn, editRow, rowBtn, bulkBtn, deleteBulk, exportSelectedBulk,
  cellBoolPillPreset, cellName, cellText, cellBool, cellDate, cellCreatedDate, cellUpdatedDate, findText, findNumber, findSelectApi, findBool,
} from '@ui/base/base-main-module.component';
import type { ContextChange } from '@core/services/role-context.service';
import type { BatchConfirmData } from '@ui/dialogs/batch-confirm/batch-confirm.component';
import { activeCountOf, countConfirmDialogConfig, createBusyGuard } from '@ui/dialogs/count-confirm/count-confirm';
import { createGuardedBulkConfirm, trackBusy } from '@ui/dialogs/count-confirm/count-confirm.factory';
import { ConfirmationDialogComponent } from '@ui/dialogs/confirmation/confirmation.component';
import { StatusOption } from '@ui/status-chips';
import { UnitOption, UnitOptionsState, applyUnitListContext, createUnitOptionsLoader, reloadsUnitOptions, unitOptionsOf } from '../../shared/unit-options.util';
import { SERVICE_PAGE_SIZE, SERVICE_SORT_KEY, SERVICE_TYPE_FILTER_API, SERVICE_UNIT_FILTER_PARAM, ServiceDTO } from './service.model';
import { ServiceService } from './service.service';
import { SERVICE_TYPE_LOOKUP_CAP, dropServiceTypeFilter, formatPercent, formatVnNumber, isRevenue, lookupMayBeTruncated, parseRateValue, rateBulkSummary, withRowLabels } from './service-payload.util';
import { ServiceEditComponent } from './edit/service-edit.component';
import { ServicePricingComponent } from './pricing/service-pricing.component';
import { ServiceRateBulkComponent } from './rate-bulk/service-rate-bulk.component';

@Component({
  selector: 'app-service',
  templateUrl: './service.component.html',
  imports: [SharedModule, GEmptyStateComponent],   // `g-status-chips` ĐÃ nằm trong SharedModule
  providers: [ServiceService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class ServiceComponent extends BaseMainModuleComponent<ServiceDTO, ServiceService> {
  override moduleName = 'Service';                       // = id adm.RoleController đăng ký ở SSO (script sso-072) — quyền + «Lịch sử»
  override tableColumnSettingKey = this.moduleName;  // khoá lưu cấu hình cột
  override modulePrefix = 'service';                 // kebab = khoá i18n gốc = tên thư mục

  // Cột theo screens.yaml ServiceList.columns (thứ tự + độ rộng). HIỆN MẶC ĐỊNH (8 cột dữ liệu): Mã · Tên · Loại dịch vụ · Đơn vị · Giá · Thuế (%) · Phí dịch vụ (%) · Trạng thái (+ ô chọn dòng · STT · thao tác).
  // ẨN MẶC ĐỊNH (`hidden: true`, bật ở «cấu hình cột»): Giá đã gồm thuế phí · Cách ghi bill · Cho sửa giá · Giao dịch Discount · Vào tiền mặt · Kho xuất · Hiệu lực từ / đến · Ngày tạo · Ngày sửa.
  // Khoá SẮP chỉ cho cột mà BE cho sắp (model.yaml search.sortableFields: Code · Name · Price · TaxRate · ServiceCharge · BillType · Status · CreatedDate · UpdatedDate): các cột còn lại `sortable: false` để bấm tiêu đề không rơi im về thứ tự mặc định.
  override columnConfigs: TableColumnConfig[] = [
    colSelect(),
    colStt(),
    // Cột Mã (kinds/list.md L8 / UL19): Mã NHẬP TAY chỉ có giới hạn kỹ thuật ≤ 50, dev CHƯA chốt độ dài thực tế N ⇒ KHÔNG khai CODE-LEN thấp để qua máy canh: dùng mặc định «chưa biết độ dài» = 190px (cùng Zone / Floor);
    // dev chốt N ⇒ khai `codeLength: N` (bảng tự tính N × 9 + 20) và bỏ `width`.
    col('code', { width: '190px', sticky: true, cell: cellName(), find: findText() }),
    // Tên (nhấn — emphasis [code, name]) + nhãn cạnh Tên: «Giao dịch Discount» = icon (cờ `isDiscountTrans`, tooltip chữ đã dịch); «Chưa hiệu lực» · «Hết hiệu lực» · «Chưa gắn sản phẩm» = nhãn cảnh báo (trường `warnLabel` do `afterLoadData` gắn).
    // Khung chỉ cho MỘT icon + MỘT nhãn chữ mỗi ô nên Discount là icon, ba cảnh báo gộp một nhãn (GAP — nhãn pill riêng từng cái).
    col('name', {
      width: '260px',
      cell: cellText('strong', {
        suffixIcon: { field: 'isDiscountTrans', icon: 'percent', color: 'info', text: this.translate.instant('service.pill.discount') },
        suffixText: { field: 'warnLabel', color: 'warn' },
      }),
      find: findText(),
    }),
    col('status', { cell: cellBoolPillPreset('inUse', 'success', 'muted'), find: findBool() }),   // pill «Sử dụng / Ngừng sử dụng» của lõi (dev 2026-12-24 chốt review UX D13 — thay cột icon ✓ / ✗ của DEVIATION cũ); độ rộng do lõi tính (UL27)
    // Loại dịch vụ: ô lọc CHỌN MỘT NẠP SẴN khi mở màn (dev 2026-12-24 chốt review UX S7 — không còn select-api mở ra rỗng, mẫu «Đơn vị tính»): `serviceTypeFilterOptions` = mọi loại của khách sạn (kể cả đã ngừng), nhãn chỉ tên, gửi `serviceTypeId`.
    // Danh sách đầy cỡ trần 50 của máy chủ (có thể bị cắt) ⇒ `applyServiceTypeFilter` đổi về select-api (gõ để tìm) để không giấu loại nào.
    col('serviceTypeName', { width: '156px', sortable: false, cell: cellText(), find: { type: 'select', items: () => this.serviceTypeFilterOptions, param: 'serviceTypeId' } }),
    // Đơn vị tính theo khách sạn (A-97): ô lưới hiện `unitName` máy chủ trả (`field`), ô lọc chọn NHIỀU từ `unitFilterOptions` (`#findTpl`, khoá `unitId_find`) — không đọc categoryData; BE nhận tham số `UnitIds` ⇒ khai `param`.
    col('unitId', { field: 'unitName', hidden: true, width: '120px', sortable: false, cell: cellText(), find: { ...findNumber(), param: SERVICE_UNIT_FILTER_PARAM } }),
    col('price', { width: '130px', cell: { type: 'price' } }),
    // Thuế / Phí hiện số theo ĐỊNH DẠNG VIỆT NAM «10,5» (fe-review §3): ô chữ không có bộ định dạng nên đọc trường phẳng `taxRateText` / `serviceChargeText` do `afterLoadData` gắn; khoá cột KHÁC khoá BE ⇒
    // `handleSortData` đổi về `taxRate` / `serviceCharge` khi sắp (SERVICE_SORT_KEY).
    col('taxRateText', { hidden: true, width: '100px', cell: cellText() }),
    col('serviceChargeText', { hidden: true, width: '120px', cell: cellText() }),
    // Bốn cột cờ dưới: KHÔNG khai width — lõi tự tính theo nhãn + tiêu đề (UL27, kinds/list.md L10; A-145).
    col('isNET', { hidden: true, sortable: false, cell: cellBool() }),
    // Cách ghi bill: spec khai `cellCategory('billTypes')` nhưng BE KHÔNG có `[CategoryEnum]` cho EBillType ⇒ không có categoryData.billTypes ⇒ chữ phẳng `billTypeText` do `afterLoadData` dựng từ i18n (không sắp được theo cột này).
    col('billTypeText', { width: '160px', hidden: true, sortable: false, cell: cellText() }),
    col('isAllowEditPrice', { hidden: true, sortable: false, cell: cellBool() }),
    col('isDiscountTrans', { hidden: true, sortable: false, cell: cellBool() }),
    col('isCash', { hidden: true, sortable: false, cell: cellBool() }),
    col('warehouseName', { width: '160px', hidden: true, sortable: false, cell: cellText() }),
    col('validFrom', { width: '130px', hidden: true, sortable: false, cell: cellDate() }),
    col('validTo', { width: '130px', hidden: true, sortable: false, cell: cellDate() }),
    col('createdDate', { width: '150px', hidden: true, cell: cellCreatedDate() }),
    col('updatedDate', { width: '150px', hidden: true, cell: cellUpdatedDate() }),
    colAction(),
  ];

  /**
   * FAIL-CLOSED quyền (RD-75): `hasRole(undefined)` của lõi trả TRUE, nên quyền spec khai mà DB chưa có RoleAction phải nhận khoá giả — nếu không nút hiện cho MỌI người rồi bấm ra 403.
   * Quyền của màn (api.yaml permission:): Index (SearchPaged · Count · GetById · CountReferences · CountReferencesBatch · Search* · GetCreateDefaults) · Edit (Create · Edit · ImportTemplate · Import · BatchActivate · BatchDeactivate)
   * · Delete (Delete · BatchDelete) · Export · ChangePricing (ChangePricing · BatchSetTaxRate · BatchSetServiceCharge).
   */
  override initGetRoleKey() {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    if (declared) for (const a of ['Index', 'Edit', 'Delete', 'Export', 'ChangePricing']) this.roleKey[a] ??= `__no-role-${a}__`;
  }

  /**
   * Dựng màn danh sách: gắn service vào lớp nền rồi bật hàng chip trạng thái bằng MỘT dòng `initStatusChips` (SAU `super(...)`). Cột `status` là bool (`find: findBool()`) ⇒ bản BOOL:
   * `boolParam: true` (tham số lọc «true» / «false», danh mục chip tĩnh id 1 / 0), chọn đơn. Lớp nền tự nối cả vòng đời chip (đếm lại sau mỗi lần tải lưới trừ đổi trang / sắp xếp; dấu chờ khi đổi lọc).
   */
  constructor(injector: Injector) {
    super(injector, ServiceService);
    this.initStatusChips({ param: 'status', boolParam: true, multi: false }, () => this.flagOptions(), (p) => this.service.count(p));
  }

  /** Dựng danh mục chip TĨNH của cột bool: id SỐ 1 = Sử dụng, 0 = Không sử dụng (khớp dây `Count`), nhãn từ khoá chung `statusChips.flagOn` / `flagOff` của platform. Trả về hai mục theo thứ tự «Sử dụng» rồi «Không sử dụng». */
  private flagOptions(): StatusOption[] {
    return [{ id: 1, name: this.translate.instant('base.pill.inUse') }, { id: 0, name: this.translate.instant('base.pill.notInUse') }];
  }

  /**
   * Cỡ trang MẶC ĐỊNH của màn = 50 (R-02-10-40; spec `model.yaml` root.listStandard.pageSize.default): ghi đè accessor của lớp nền (`BaseMainModuleComponent.defaultPageSize`, platform ui/base 1.12.0) —
   * dùng cho `params` lúc dựng, «Xóa bộ lọc» và paginator. BE kẹp tối đa 100.
   */
  protected override get defaultPageSize(): number { return SERVICE_PAGE_SIZE; }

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

  /** Loại dịch vụ của khách sạn (mọi loại, kể cả đã ngừng) cho ô lọc cột Loại dịch vụ — nạp khi mở màn qua GET /SearchServiceTypes; nhãn chỉ tên. Mảng được THAY MỚI mỗi lần nạp (ô lọc đọc lại qua `items`). */
  serviceTypeFilterOptions: UnitOption[] = [];

  /** Bộ nạp loại dịch vụ CHỈ nhận kết quả của lượt mới nhất (dùng lại bộ nạp {id, name} của dự án; `reset` khi đổi khách sạn / «Tải lại tất cả»). */
  private readonly serviceTypeLoader = createUnitOptionsLoader(
    (done) => this.service.searchServiceTypeFilter().pipe(takeUntilDestroyed(this.injector.get(DestroyRef))).subscribe({
      next: (res) => done(this.responseAdapter.mutation(res).ok ? unitOptionsOf(this.responseAdapter.payload<unknown>(res)) : null),
      error: () => done(null),
    }),
    (options, state) => this.applyServiceTypeFilter(options, state),
  );

  /**
   * Nhận danh sách loại dịch vụ mới cho ô lọc, kèm trạng thái của lượt nạp (review R12-H, 2026-12-24). LỖI (`failed`) ⇒ ô lọc về select-api (gõ để tìm) — nếu không ô chọn sẵn sẽ MỞ RA RỖNG; lượt tải lưới kế tiếp nạp lại và ô trở về chọn sẵn khi nạp được.
   * ĐANG NẠP (`loading`, gồm lúc `reset` khi đổi khách sạn / «Tải lại tất cả») ⇒ giữ kiểu ô lọc hiện có (không nháy). XONG (`ready`): ĐẦY cỡ trần của máy chủ (`SERVICE_TYPE_LOOKUP_CAP`) ⇒ có thể bị cắt ⇒ select-api; chưa đầy ⇒ chọn sẵn danh sách.
   * Chỉ cập nhật cột khi kiểu ô lọc ĐỔI. Tác dụng phụ: đổi `find` của cột `serviceTypeName`, `updateTableColumns()`, đánh dấu vẽ lại.
   */
  private applyServiceTypeFilter(options: UnitOption[], state: UnitOptionsState): void {
    this.serviceTypeFilterOptions = options;
    const column = this.columnConfigs.find((c) => c.key === 'serviceTypeName');
    const useApi = state === 'loading' ? column?.find?.type === 'select-api' : state === 'failed' || lookupMayBeTruncated(options.length, SERVICE_TYPE_LOOKUP_CAP);
    if (column && (column.find?.type === 'select-api') !== useApi) {
      column.find = useApi ? findSelectApi(SERVICE_TYPE_FILTER_API, { param: 'serviceTypeId' }) : { type: 'select', items: () => this.serviceTypeFilterOptions, param: 'serviceTypeId' };
      this.updateTableColumns();
    }
    this.cdr.markForCheck();
  }

  /** Nạp loại dịch vụ cho ô lọc nếu chưa có. Thiếu quyền Index ⇒ không gọi. */
  private loadServiceTypes(): void {
    if (this.hasRole(this.roleKey.Index)) this.serviceTypeLoader.load();
  }

  /** Ô lọc đóng danh sách / Enter ⇒ tìm — hàm mũi tên để truyền cho `<g-cell-find [search]>` mà không mất `this`. */
  readonly runSearch = (): void => this.search();

  /** Nạp đơn vị tính cho ô lọc nếu chưa có. Thiếu quyền Index ⇒ không gọi. */
  private loadUnits(): void {
    if (this.hasRole(this.roleKey.Index)) this.unitLoader.load();
  }

  /** Lượt gọi lưới của lớp nền: nạp luôn đơn vị tính nếu chưa có (lần mở màn, sau khi đổi vai trò, hoặc lượt nạp trước lỗi). */
  override searchPageApi(): Observable<any> {
    this.loadServiceTypes();
    this.loadUnits();
    return super.searchPageApi();
  }

  /** Đơn vị của vai trò đang dùng ứng với dữ liệu đang hiện — máy chủ suy khách sạn từ đơn vị này (A-83), nên đơn vị đổi = khách sạn đổi. */
  private loadedDepartment = this.roleContext.currentDepartment;

  /** Số thứ tự lượt khách sạn: tăng mỗi lần đổi khách sạn; việc bắt đầu ở lượt cũ (đếm tham chiếu, hộp nhập / xác nhận, «thử lại» của lô) không được ghi tiếp (A-140 C7 / A-142, lessons #25 — khuôn floor.component). */
  private hotelTurn = 0;

  /**
   * Đổi VAI TRÒ (`account`) ⇒ khách sạn đang mở có thể đổi (A-83, A-97): bỏ loại dịch vụ và đơn vị đang lọc, nạp lại đơn vị và tải lại lưới. «Tải lại tất cả» ⇒ chỉ nạp lại đơn vị.
   * Đơn vị khác lượt trước ⇒ khách sạn khác (A-142): tăng lượt, bỏ NGAY dòng + lựa chọn + tổng số của khách sạn cũ (lô còn treo của lượt cũ không gửi — `sameTurn`).
   */
  protected override onContextChanged(change: ContextChange): void {
    dropServiceTypeFilter(change, this.params as unknown as Record<string, unknown>);
    const reload = applyUnitListContext(change, this.params as unknown as Record<string, unknown>, SERVICE_UNIT_FILTER_PARAM, this.unitLoader);
    if (reloadsUnitOptions(change)) { this.serviceTypeLoader.reset(); this.loadServiceTypes(); }   // loại dịch vụ của khách sạn cũ không còn là lựa chọn của ô lọc; nạp lại ngay (lượt tải lưới cũng gọi — bộ nạp chặn lượt trùng)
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
   * Lời gọi ghi của một thao tác hàng loạt bắt đầu ở lượt `turn`: còn đúng lượt ⇒ gọi như thường; đã đổi khách sạn ⇒ BÁO `service.hotelChanged` rồi không gọi gì (nguồn rỗng) —
   * «Thử lại» của bảng kết quả lô / đồng ý hộp xác nhận lô không được đóng hộp im lặng (khuôn floor.component, review Room 2026-12-02 mục 3). Tham số: `turn` lượt lúc bắt đầu; `call` tạo lời gọi ghi.
   */
  private sameTurn<R>(turn: number, call: () => Observable<R>): Observable<R> {
    if (turn === this.hotelTurn) return call();
    this.gSnack.warn({ title: this.translate.instant('service.hotelChanged') });
    return EMPTY;
  }

  /** Mọi hộp xác nhận hàng loạt của lớp nền (ở màn này: Xoá hàng loạt): đồng ý hoặc «thử lại» sau khi đã đổi khách sạn thì KHÔNG gửi Id của khách sạn cũ. Tham số như lớp nền. */
  protected override confirmBulk(label: string, dialogData: BatchConfirmData, apiCall: (ids: any[], note?: string) => Observable<any>): void {
    const turn = this.hotelTurn;
    super.confirmBulk(label, dialogData, (ids, note) => this.sameTurn(turn, () => apiCall(ids, note)));
  }

  /** Tên tham số lọc của một cột ở hàng lọc (đọc cả `find.param` — Loại dịch vụ ⇒ `serviceTypeId`, Đơn vị ⇒ `unitIds`). */
  findKey(col: any): string {
    return col?.find?.param || this.getParamKey(col);
  }

  /** Ghi giá trị một ô lọc vào `params` (cùng việc `g-table-template.onFindChange` làm cho ô lọc mặc định). */
  setFindValue(col: any, value: unknown): void {
    (this.params as any)[this.findKey(col)] = value;
  }

  /**
   * Sau MỖI lần tải lưới thành công: gắn cho từng dòng nhãn cảnh báo cạnh Tên (`warnLabel` — Chưa hiệu lực · Hết hiệu lực · Chưa gắn sản phẩm) và chữ Cách ghi bill (`billTypeText`) bằng i18n (`withRowLabels`).
   * Sửa TẠI CHỖ các dòng vừa tải (không gọi mạng). Chữ gắn lúc tải: đổi ngôn ngữ giữa chừng thì tải lại lưới mới đổi.
   */
  override afterLoadData(): void {
    super.afterLoadData();
    withRowLabels(
      this.listData,
      {
        notYetValid: this.translate.instant('service.pill.notYetValid'),
        expired: this.translate.instant('service.pill.expired'),
        noProduct: this.translate.instant('service.pill.noProduct'),
      },
      [this.translate.instant('service.billTypeOption.0'), this.translate.instant('service.billTypeOption.1')],
    );
  }

  /**
   * Bấm sắp một cột: đổi khoá cột phẳng `taxRateText` / `serviceChargeText` về khoá BE cho sắp (`taxRate` / `serviceCharge` — model.yaml search.sortableFields) rồi để lớp nền đặt `sortby` và tải lại; cột khác đi nguyên.
   * Tham số: `e` sự kiện sắp xếp của bảng (`active` = khoá cột, `direction`). Tác dụng phụ: đổi `params`, tải lại lưới (qua lớp nền).
   */
  override handleSortData(e: any) {
    super.handleSortData({ ...e, active: SERVICE_SORT_KEY[e?.active as string] ?? e?.active });
  }

  // historyPageAction + historyRowAction BẮT BUỘC (gate check:history HIS-01/02); baseHelpAction tự ẩn khi i18n chưa có {prefix}.helpBody.
  // Nút trang theo screens.yaml: Thêm dịch vụ (form-dialog) · Xuất Excel (POST /Export, quyền Export, gửi bộ lọc đang áp — base R47) · Nhập Excel (hộp GImportDialog của lõi, quyền Edit) · Lịch sử (lõi).
  get pageActions() {
    return [
      addBtn(() => this.openEditDialogLocal(null), this.roleKey.Edit),
      exportBtn(() => this.exportExcel(), this.roleKey.Export),
      importBtn(() => this.openImportDialog(), this.roleKey.Edit),
      this.historyPageAction,
      ...this.basePageActions,
      this.baseHelpAction,
    ];
  }

  // Nút dòng: Sửa (bấm đúp dòng cũng mở) + «Đổi giá, thuế, phí» (CHỈ dịch vụ Revenue, quyền ChangePricing riêng) + Lịch sử. KHÔNG deleteRow (batch_gate: bulkActions có delete ⇒ bỏ rowActions.delete;
  // xoá một bản ghi ở footer hộp Sửa sau bước đếm tham chiếu).
  get rowActions() {
    return [
      editRow((el: ServiceDTO) => this.openEditDialogLocal(el), this.roleKey.Edit),
      rowBtn('payments', (el: ServiceDTO) => this.openPricingDialogLocal(el), {
        tooltip: this.translate.instant('service.rowChangePricing'), role: this.roleKey.ChangePricing, out: true, show: (el: ServiceDTO) => isRevenue(el?.nature),
      }),
      { ...this.historyRowAction, out: true },
    ];
  }

  // Menu "Hành động (N)" (screens.yaml bulkActions: [export, custom, delete]): quyền theo hành động đơn (Xuất = Export · Đặt Sử dụng / Ngừng sử dụng = Edit · Đổi thuế suất / phí = ChangePricing · Xoá = Delete); mục phá huỷ đặt CUỐI.
  // Nhãn đọc từ i18n của module (lõi chỉ gắn nhãn cố định «Xóa» / «Xuất đã chọn»).
  get bulkActions() {
    return [
      exportSelectedBulk(() => this.exportSelected(), this.roleKey.Export),
      bulkBtn('toggle_on', this.translate.instant('service.bulkActivate'), () => this.bulkActivate(), { role: this.roleKey.Edit }),
      bulkBtn('toggle_off', this.translate.instant('service.bulkDeactivate'), () => this.bulkDeactivate(), { role: this.roleKey.Edit }),
      bulkBtn('percent', this.translate.instant('service.bulkSetTaxRate'), () => this.bulkSetRate('taxRate'), { role: this.roleKey.ChangePricing }),
      bulkBtn('room_service', this.translate.instant('service.bulkSetServiceCharge'), () => this.bulkSetRate('serviceCharge'), { role: this.roleKey.ChangePricing }),
      { ...deleteBulk(() => this.bulkDelete(), this.roleKey.Delete), label: this.translate.instant('service.bulkDelete') },
    ];
  }

  /** Tên hiển thị của một dòng trong hộp xác nhận xoá hàng loạt và bảng kết quả từng dòng (BulkResultDialog): «Mã – Tên». Tham số: `item` dòng đã chọn. */
  protected override bulkItemName(item: any): string {
    return item?.code && item?.name ? `${item.code} – ${item.name}` : (item?.name ?? item?.code ?? item?.id);
  }

  /** Mở hộp Thêm / Sửa dịch vụ (S2, `dialog-lg` cho CẢ HAI bản chất, ẩn nhóm không áp dụng): `data` null ⇒ Thêm mới; có dòng ⇒ Sửa (hộp tự nạp lại bản ghi mới nhất bằng GetById). Đóng xong lớp nền tải lại lưới và đếm lại chip. */
  openEditDialogLocal(data: ServiceDTO | null) {
    super.openEditDialog(ServiceEditComponent, data, 'dialog-lg');
  }

  /** Mở hộp «Đổi giá, thuế, phí» (S3, `dialog-md`) của một dịch vụ Revenue. Đóng xong lớp nền tải lại lưới (giá mới hiện ngay). Tham số: `data` dòng đã chọn. */
  openPricingDialogLocal(data: ServiceDTO) {
    super.openEditDialog(ServicePricingComponent, data, 'dialog-md');
  }

  // ── HÀNG LOẠT ───────────────────────────────────────────────────────────────

  /**
   * Đặt Sử dụng hàng loạt: KHÔNG cần xác nhận ⇒ gọi thẳng BatchActivate cho các dòng đã chọn qua `runBulk` của lớp nền (toàn OK ⇒ toast; có lỗi từng dòng — gồm PARENT_INACTIVE_REENABLE / WAREHOUSE_INACTIVE_REENABLE —
   * ⇒ BulkResultDialog + «thử lại»; xong bỏ chọn + tải lại lưới + đếm lại chip). Tác dụng phụ: POST /BatchActivate (quyền Edit). Không có dòng chọn ⇒ không làm gì.
   */
  bulkActivate() {
    const ids = this.selectedIds();
    if (!ids.length) return;
    const turn = this.hotelTurn;
    this.runBulk(this.translate.instant('service.bulkActivate'), ids, (rows) => this.sameTurn(turn, () => this.service.batchActivate(rows)));
  }

  /**
   * «Đếm trước rồi xác nhận» hàng loạt ĐÃ GÓI SẴN cờ bận (lõi `createGuardedBulkConfirm`, recipe fe-patterns §B24): chặn bấm lần hai khi CountReferencesBatch / hộp xác nhận / BatchDeactivate chưa xong.
   * Dựng ở khởi tạo trường (trong ngữ cảnh inject) để lấy MatDialog · RESPONSE_ADAPTER · GSnackbarService · TranslateService.
   */
  private readonly deactivate = createGuardedBulkConfirm();

  /** Cờ bận của «Đổi thuế suất / phí hàng loạt»: giữ từ lúc mở hộp nhập tới khi lệnh ghi xong (chặn mở hộp lần hai khi bấm đôi). */
  private readonly rateBusy = createBusyGuard();

  /**
   * Đặt Ngừng sử dụng hàng loạt (recipe B24; R-02-10-35): `deactivate.run` gọi CountReferencesBatch cho các dòng đã chọn; có dòng còn tham chiếu (giao dịch · phiếu thu đối tác · gán cấu hình) ⇒ MỘT hộp xác nhận chung nêu TỔNG số bản ghi
   * + số của TỪNG dòng (khoá i18n `service.confirm.deactivateBulk.*`); dòng đang gán cấu hình (`activeCount` > 0) được ghi «sẽ bị chặn» ngay ở dòng đó (`blockedBy: activeCountOf`, khoá `blockedNote`) — KHÔNG bị lọc, máy chủ vẫn chặn BOUND_TO_CONFIG ở bảng kết quả.
   * Xác nhận ⇒ BatchDeactivate cho MỌI dòng đã chọn, Từ chối ⇒ không ghi gì; tổng = 0 ⇒ KHÔNG hộp, gọi thẳng BatchDeactivate. Không đếm được (lỗi mạng / BE báo lỗi / phản hồi lạ) ⇒ không ghi (fail-closed; phong bì lỗi được toast).
   * Tác dụng phụ: POST /CountReferencesBatch (Index) rồi POST /BatchDeactivate (Edit).
   */
  async bulkDeactivate() {
    const ids = this.selectedIds();
    if (!ids.length) return;
    const label = this.translate.instant('service.bulkDeactivate');
    const turn = this.hotelTurn;
    await this.deactivate.run({
      ids,
      countApi: (rows) => this.service.countReferencesBatch(rows).pipe(takeWhile(() => turn === this.hotelTurn)),
      i18nPrefix: 'service.confirm.deactivateBulk',
      blockedBy: activeCountOf,
      proceed: (track) => {
        if (turn !== this.hotelTurn) return;   // đã đổi khách sạn trong lúc hộp xác nhận mở ⇒ không ghi, không đụng lưới mới
        this.runBulk(label, ids, (rows) => this.sameTurn(turn, () => track(this.service.batchDeactivate(rows))));   // Từ chối / không đếm được ⇒ không ghi gì
      },
    });
  }

  /**
   * «Đổi thuế suất» / «Đổi phí dịch vụ» hàng loạt (quyền ChangePricing; R-02-10-10/11; GAP G1 — khung chưa có hàng loạt «nhập MỘT giá trị»): bước 1 hộp NHẬP MỘT giá trị 0–100 (≤ 2 chữ số thập phân; Đóng ⇒ dừng, không ghi);
   * bước 2 hộp XÁC NHẬN nêu số dòng đổi thật, giá trị cũ → mới, số dòng Thanh toán sẽ bị bỏ qua (máy chủ ghi lý do PAYMENT_SERVICE ở bảng kết quả — dòng Payment VẪN được gửi lên để lý do hiện đủ) và số dòng đã đúng giá trị;
   * Từ chối ⇒ dừng, không ghi. Xác nhận ⇒ BatchSetTaxRate / BatchSetServiceCharge qua `runBulk` (toast / bảng kết quả + «thử lại»). Cờ bận giữ tới khi lệnh ghi xong. Tham số: `field` cột sẽ đổi.
   * Tác dụng phụ: mở hộp; POST /BatchSetTaxRate hoặc /BatchSetServiceCharge.
   */
  async bulkSetRate(field: 'taxRate' | 'serviceCharge') {
    const rows = [...this.selection.selected] as ServiceDTO[];
    if (!rows.length) return;
    const turn = this.hotelTurn;   // A-142: hộp nhập + hộp xác nhận là HAI lần chờ — đổi khách sạn ở giữa ⇒ báo rồi dừng, không ghi Id của khách sạn cũ
    await this.rateBusy.run(async () => {
      const ids = rows.map((x) => x.id);
      const fieldKey = field === 'taxRate' ? 'taxRate' : 'serviceCharge';
      const label = this.translate.instant(field === 'taxRate' ? 'service.bulkSetTaxRate' : 'service.bulkSetServiceCharge');
      const input = await firstValueFrom(this.dialog.open(ServiceRateBulkComponent, {
        data: { field, count: rows.length }, disableClose: true, autoFocus: false, panelClass: 'dialog-md',
      }).afterClosed());
      const value = parseRateValue(input?.value);
      if (value === null) return;   // Đóng / giá trị không hợp lệ ⇒ dừng, không ghi
      if (turn !== this.hotelTurn) { this.gSnack.warn({ title: this.translate.instant('service.hotelChanged') }); return; }
      const summary = rateBulkSummary(rows, field, value);
      const fieldText = this.translate.instant(`service.confirm.rateBulk.field.${fieldKey}`);
      const lines = [
        summary.applicable > 0
          ? this.translate.instant('service.confirm.rateBulk.summary', { field: fieldText, n: summary.applicable, value: formatVnNumber(value) })
          : this.translate.instant('service.confirm.rateBulk.nothing', { field: fieldText }),
      ];
      if (summary.oldValues.length) lines.push(this.translate.instant('service.confirm.rateBulk.oldNew', { old: summary.oldValues.map((v) => formatPercent(v)).join(', '), value: formatVnNumber(value) }));
      if (summary.skippedPayment > 0) lines.push(this.translate.instant('service.confirm.rateBulk.skipPayment', { n: summary.skippedPayment, field: fieldText }));
      if (summary.unchanged > 0) lines.push(this.translate.instant('service.confirm.rateBulk.unchanged', { n: summary.unchanged, value: formatVnNumber(value) }));
      lines.push(this.translate.instant('service.confirm.rateBulk.footer'));
      const ok = await firstValueFrom(this.dialog.open(ConfirmationDialogComponent, {
        ...countConfirmDialogConfig(),
        data: {
          title: this.translate.instant(`service.confirm.rateBulk.title.${fieldKey}`),
          message: lines.join('\n'),
          variant: 'warn',
          okLabel: this.translate.instant('service.confirm.rateBulk.ok'),
          cancelLabel: this.translate.instant('service.confirm.rateBulk.cancel'),
        },
      }).afterClosed());
      if (ok !== true) return;   // Từ chối ⇒ KHÔNG ghi gì
      this.runBulk(label, ids, (r) => this.sameTurn(turn, () => trackBusy(this.rateBusy, field === 'taxRate' ? this.service.batchSetTaxRate(r, value) : this.service.batchSetServiceCharge(r, value))));   // lượt cũ ⇒ báo + không ghi (cả «thử lại»)
    });
  }

  /** Id các dòng đang được chọn trong trang hiện tại (chọn dòng chỉ trong trang; lớp nền tự bỏ chọn khi tải lại). Trả về: mảng Id (rỗng khi chưa chọn). */
  private selectedIds(): number[] {
    return this.selection.selected.map((x: ServiceDTO) => x.id);
  }
}
