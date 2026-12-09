// customer.component.ts — M1 «Danh sách khách» (screens.yaml CustomerList, type: list; F-03-03 R-03-03-4/5/35/40…43/62…64). Màn riêng trong menu (route FE `customer` = RouterLink của adm.RoleController Customer, sso-081).
// Đầu trang: Thêm mới · Xuất Excel · Nhập Excel · Lịch sử. Ô chọn dòng + «Xuất đã chọn». KHÔNG xoá hàng loạt, KHÔNG chip trạng thái (bảng không có Status — R-03-03-64).
// ĐỢT 2 (A-121): đầu trang thêm «Ẩn danh hoá theo lô» (Customer/Anonymize, khoá khi chỉ đọc — M8) và «Sao chép về khách sạn của tôi» (Customer/Copy — CHỈ bật khi dòng đang hiện là khách sạn KHÁC
// và đã chọn ≥ 1 khách, R-03-08-2/3 — M12); menu ⋮ dòng thêm «Ẩn danh hoá» (M7) và «Gộp khách» (M9) — ẩn khi dòng / màn chỉ đọc (R-03-05-26, R-03-07-3).
// Menu ⋮ dòng: Đồng ý nhận thông báo (F-03-04 M1) · Tạo đối tác từ khách này (cần CẢ Partner/Edit và Partner/Index — R-03-03-55) · Lịch sử. Xoá MỘT khách = nút Xoá ở chân hộp Sửa (UI-03-03-9).
// Tìm ở TIÊU ĐỀ CỘT: Khách sạn (chọn một) · Họ tên (chờ 500 ms; khớp tên, email, điện thoại, số giấy tờ — gửi `fullName`) · Quốc tịch (nhiều) · Đồng ý (Email + SMS cùng ô) · cột ẩn: Giới tính, Hạng khách, Nhân viên chăm sóc.
// HẠNG KHÁCH (danh mục theo khách sạn — A-97, R-03-03-16): ô lưới hiện `guestClassName` máy chủ trả; ô lọc nạp qua SearchGuestClasses theo khách sạn đang chọn, đổi khách sạn thì bỏ giá trị lọc cũ.
// DỮ LIỆU CÁ NHÂN: ô tìm có thể mang tên / điện thoại / số giấy tờ ⇒ màn KHÔNG ghi tham số lên URL và KHÔNG đọc tham số từ URL (`isChangeUrl` / `isPathToParrams` = false); không console, không storage.
// CHỈ ĐỌC (R-03-03-5): khoá theo khách sạn của LƯỢT TẢI gần nhất + ô lọc chưa tìm; chưa chắc thì khoá, mỗi trạng thái một tooltip. Bấm đúp vẫn mở hộp ở chế độ chỉ xem (UI-03-03-4).

import { ChangeDetectionStrategy, Component, DestroyRef, Injector, OnDestroy } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { EMPTY, Observable } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';   // SharedModule KHÔNG xuất g-empty-state — import riêng
import {
  BaseMainModuleComponent, TableColumnConfig,
  col, colSelect, colStt, colAction,
  addBtn, exportBtn, importBtn, editRow, rowBtn, pageBtn, exportSelectedBulk,
  cellName, cellText, cellDate, cellCategory, cellCreatedDate, cellUpdatedDate, findText, findNumber, findBool, findSelect, findSelectApi,
} from '@ui/base/base-main-module.component';
import { roleKeyOf } from '@ui/base/object-history';
import type { ContextChange } from '@core/services/role-context.service';
import {
  CUSTOMER_CARE_STAFF_FILTER_API, CUSTOMER_CATEGORY, CUSTOMER_HOTEL_FILTER_API, CUSTOMER_ID_TYPE_ICONS, CUSTOMER_HOTEL_PARAM, CUSTOMER_NAME_SEARCH_DELAY_MS, CUSTOMER_PAGE_SIZE, CustomerDTO, CustomerGuestClassOption,
} from './customer.model';
import { CustomerService } from './customer.service';
import {
  CustomerReadOnlyReason, LoadedHotel, applyGuestClassContext, createDebouncer, createGuestClassLoader, currentHotelIdOf, findParamKeyOf, guestClassOptionsOf, hotelIdFromFilter, hotelNameOf, isForeignHotel,
  isOtherHotelOnScreen, isRowLocked, paramsForExisting, readOnlyReason, textOrNull,
} from './customer.util';
import { CustomerEditComponent } from './edit/customer-edit.component';
import { CustomerConsentComponent } from './consent/customer-consent.component';
import { CustomerPartnerComponent } from './partner/customer-partner.component';
import { canCopyFromHotel, copyAllowed, copySelection } from './customer-ops.util';
import { CustomerAnonymizeComponent } from './anonymize/customer-anonymize.component';
import { CustomerAnonymizeBatchComponent } from './anonymize-batch/customer-anonymize-batch.component';
import { CustomerMergeComponent } from './merge/customer-merge.component';
import { CustomerCopyComponent } from './copy/customer-copy.component';

@Component({
  selector: 'app-customer',
  templateUrl: './customer.component.html',
  imports: [SharedModule, GEmptyStateComponent],
  providers: [CustomerService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class CustomerComponent extends BaseMainModuleComponent<CustomerDTO, CustomerService> implements OnDestroy {
  override moduleName = 'Customer';                    // = id adm.RoleController (sso-081) — quyền + «Lịch sử»
  override tableColumnSettingKey = this.moduleName;    // khoá lưu cấu hình cột (chỉ bố cục, không dữ liệu)
  override modulePrefix = 'customer';                  // kebab = khoá i18n gốc = tên thư mục
  override isChangeUrl = false;                        // ô tìm mang dữ liệu cá nhân ⇒ KHÔNG đưa tham số lên URL
  override isPathToParrams = false;                    // … và không nhận tham số từ URL (tên thuộc tính theo lớp nền)

  // Cột theo screens.yaml CustomerList.columns (UI-03-03-3: tám cột hiện mặc định kể cả STT; Đồng ý Email + SMS chung MỘT cột hai pill).
  override columnConfigs: TableColumnConfig[] = [
    colSelect(),
    colStt(),
    col('hotelName', { width: '170px', sortable: false, cell: cellText(), find: findSelectApi(CUSTOMER_HOTEL_FILTER_API, { param: CUSTOMER_HOTEL_PARAM }) }),
    // Ô hai dòng (tên hiển thị + số giấy tờ) vẽ ở `#cellTpl`; ô lọc là ô tìm nhanh ở `#findTpl`.
    col('fullName', { width: '230px', sticky: true, cell: cellName(), find: findText() }),
    col('identificationType', { sortable: false, cell: cellCategory(CUSTOMER_CATEGORY.identificationType, { pill: true, icons: CUSTOMER_ID_TYPE_ICONS }) }),
    col('phone', { width: '130px', cell: cellText() }),
    col('email', { width: '190px', cell: cellText() }),
    col('nationalityId', { width: '150px', cell: cellCategory(CUSTOMER_CATEGORY.nationality), find: findSelect(CUSTOMER_CATEGORY.nationality, { multi: true }) }),
    col('consentEmail', { label: 'customer.consentColumn', width: '230px', sortable: false, cell: cellText(), find: findBool() }),
    col('consentSms', { width: '130px', hidden: true, sortable: false, cell: cellText(), find: findBool() }),
    col('sex', { width: '110px', hidden: true, cell: cellCategory(CUSTOMER_CATEGORY.sex), find: findSelect(CUSTOMER_CATEGORY.sex) }),
    col('birthday', { width: '120px', hidden: true, cell: cellDate() }),
    // Hạng khách theo khách sạn (A-97): ô lưới hiện `guestClassName` (`#cellTpl`), ô lọc chọn từ `guestClassOptions` (`#findTpl`) — không đọc categoryData.
    col('guestClassId', { width: '150px', hidden: true, cell: cellText(), find: findNumber() }),
    col('careStaffName', { width: '180px', hidden: true, sortable: false, cell: cellText(), find: findSelectApi(CUSTOMER_CARE_STAFF_FILTER_API, { param: 'careStaffId', label: 'displayName' }) }),
    col('createdDate', { width: '150px', hidden: true, cell: cellCreatedDate() }),
    col('updatedDate', { width: '150px', hidden: true, cell: cellUpdatedDate() }),
    colAction(),
  ];

  /** Id khách sạn CỦA VAI TRÒ (phần tử `isCurrent` của SearchHotels); null khi chưa nạp / lỗi. */
  currentHotelId: number | null = null;

  /** Phần `data` của SearchHotels lần gần nhất (tên khách sạn của dải chỉ đọc khi lưới chưa có dòng). */
  private hotelOptions: unknown = null;

  /** Khách sạn ĐÃ HỎI ở lượt gọi lưới đang bay (ghi lúc gửi). */
  private requestedHotelId: number | null = null;

  /** Khách sạn của các DÒNG ĐANG HIỆN (chốt khi lượt tải thành công); undefined = chưa có lượt nào ⇒ chỉ đọc. */
  private loadedHotelId: LoadedHotel = undefined;

  /** Màn đã bị huỷ ⇒ hộp đóng muộn không gọi mạng nữa. */
  private destroyed = false;

  /** Hạng khách của ô lọc cột — danh mục của khách sạn đang chọn ở ô lọc Khách sạn, gồm cả hạng đã Ngừng sử dụng (lọc dữ liệu lịch sử). */
  guestClassOptions: CustomerGuestClassOption[] = [];

  /** Nạp `guestClassOptions` (GET /SearchGuestClasses), chỉ nhận kết quả của lượt mới nhất; lỗi / phản hồi lạ ⇒ danh sách rỗng, lượt tải sau nạp lại. */
  private readonly guestClassLoader = createGuestClassLoader(
    (hotelId, done) => this.service.searchGuestClasses(hotelId).pipe(takeUntilDestroyed(this.injector.get(DestroyRef))).subscribe({
      next: (res) => done(this.responseAdapter.mutation(res).ok ? guestClassOptionsOf(this.responseAdapter.payload<unknown>(res)) : null),
      error: () => done(null),
    }),
    (options) => { this.guestClassOptions = options; this.cdr.markForCheck(); },
  );

  /** Ô tìm nhanh: tìm sau lần gõ cuối 500 ms (R-03-03-43); Enter tìm ngay. */
  private readonly nameSearch = createDebouncer(CUSTOMER_NAME_SEARCH_DELAY_MS, () => this.search());

  /** Ô lọc đóng danh sách / Enter ⇒ tìm — hàm mũi tên để truyền cho `<g-cell-find [search]>` mà không mất `this`. */
  readonly runSearch = (): void => { this.nameSearch.cancel(); this.search(); };

  /** FAIL-CLOSED quyền (RD-75): quyền spec khai mà DB chưa có RoleAction phải nhận khoá giả — nếu không nút hiện cho MỌI người rồi bấm ra 403. */
  override initGetRoleKey() {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    if (declared) for (const a of ['Index', 'Detail', 'Create', 'Edit', 'Delete', 'Export', 'Anonymize', 'Merge', 'Copy']) this.roleKey[a] ??= `__no-role-${a}__`;
  }

  /** Dựng màn danh sách: gắn service vào lớp nền. Không gọi API ở đây — quyền chỉ biết sau `ngOnInit`. */
  constructor(injector: Injector) {
    super(injector, CustomerService);
  }

  /** Sau khi lớp nền nạp quyền: CHỈ khi có quyền Index mới hỏi khách sạn của vai trò. */
  override ngOnInit() {
    super.ngOnInit();
    this.loadHotels();
  }

  /** Rời màn: bỏ đồng hồ chờ của ô tìm và chặn việc tải lại của hộp đóng muộn. */
  ngOnDestroy() {
    this.destroyed = true;
    this.nameSearch.cancel();
  }

  /** Chốt quyền xem của mọi lượt tải lưới: thiếu quyền Index ⇒ lớp nền KHÔNG gọi API. */
  override initCheckParrams(): boolean {
    return this.hasRole(this.roleKey.Index);
  }

  /** Nạp danh sách khách sạn (GET /SearchHotels) để biết khách sạn CỦA VAI TRÒ. Thiếu quyền Index ⇒ không gọi; lỗi / phản hồi lạ ⇒ null (fail-closed). */
  private loadHotels(): void {
    if (!this.hasRole(this.roleKey.Index)) return;
    this.service.searchHotels().pipe(takeUntilDestroyed(this.injector.get(DestroyRef))).subscribe({
      next: (res) => {
        const mutation = this.responseAdapter.mutation(res);
        const payload = mutation.ok ? this.responseAdapter.payload<unknown>(res) : null;
        this.hotelOptions = payload;
        this.currentHotelId = currentHotelIdOf(payload);
        this.cdr.markForCheck();
      },
      error: () => { this.hotelOptions = null; this.currentHotelId = null; this.cdr.markForCheck(); },
    });
  }

  /**
   * Ngữ cảnh đổi ⇒ nạp lại khách sạn của vai trò. Làm mới tài khoản / quyền (`account` — đổi VAI TRÒ thì lõi nạp lại cả trang): dòng đang hiện coi như chưa biết (chỉ đọc), bỏ hạng đang lọc và tải lại lưới.
   * `account` hoặc «Tải lại tất cả» (`catalog` thủ công) ⇒ nạp lại hạng khách (`applyGuestClassContext`).
   */
  protected override onContextChanged(change: ContextChange): void {
    this.currentHotelId = null;
    this.loadHotels();
    const reloadGuestClasses = applyGuestClassContext(change, this.params as unknown as Record<string, unknown>, this.guestClassLoader);
    if (change.kind === 'account') {
      this.loadedHotelId = undefined;
      this.search();   // lượt tải này nạp luôn hạng khách (searchPageApi)
    } else if (reloadGuestClasses) {
      this.loadGuestClasses();
    }
  }

  /** Lượt gọi lưới của lớp nền: nhớ khách sạn đang hỏi (đúng lúc gửi) để chốt khi dữ liệu về; nạp hạng khách của khách sạn đó nếu chưa có. */
  override searchPageApi(): Observable<any> {
    if (!this.hasRole(this.roleKey.Index)) return EMPTY;
    this.loadGuestClasses();
    this.requestedHotelId = this.filterHotelId;
    return super.searchPageApi();
  }

  /** Khách sạn mà ô lọc Hạng khách phải liệt kê: khách sạn KHÁC đang chọn ở ô lọc; null = khách sạn của vai trò. */
  private get guestClassHotel(): number | null {
    return isForeignHotel(this.filterHotelId, this.currentHotelId) ? this.filterHotelId : null;
  }

  /** Nạp hạng khách cho ô lọc khi khách sạn khác lần nạp trước. Thiếu quyền Index ⇒ không gọi. */
  private loadGuestClasses(): void {
    if (!this.hasRole(this.roleKey.Index)) return;
    this.guestClassLoader.load(this.guestClassHotel);
  }

  /** Sau mỗi lượt tải lưới thành công (kể cả sau khi ghi / nhập): chốt khách sạn của dòng đang hiện. */
  override afterLoadData(): void {
    this.loadedHotelId = this.requestedHotelId;
  }

  // ── Ô TÌM Ở TIÊU ĐỀ CỘT ─────────────────────────────────────────────────────

  /** Gõ ô tìm nhanh: ghi `fullName` rồi chờ 500 ms mới tìm. */
  onNameSearchInput(value: unknown): void {
    (this.params as any)['fullName'] = value;
    this.nameSearch.push();
  }

  /** Enter ở ô tìm nhanh: tìm ngay. */
  onNameSearchEnter(): void {
    this.nameSearch.flush();
  }

  /** Ghi giá trị một ô lọc vào `params` theo tên tham số. Tham số: `name` tên tham số; `value` giá trị. Đổi khách sạn ⇒ bỏ hạng đang lọc (hạng của khách sạn cũ) và nạp hạng của khách sạn mới. */
  setFindParam(name: string, value: unknown): void {
    const hotelBefore = this.guestClassHotel;
    (this.params as any)[name] = value;
    if (name === CUSTOMER_HOTEL_PARAM && this.guestClassHotel !== hotelBefore) {
      delete (this.params as any)['guestClassId'];
      this.loadGuestClasses();
    }
  }

  /** Tên tham số lọc của một cột ở hàng lọc (đọc cả `find.param` — Khách sạn ⇒ `hotelId`, Nhân viên chăm sóc ⇒ `careStaffId`). */
  findKey(col: any): string {
    return findParamKeyOf(col);
  }

  /** «Xóa bộ lọc»: bỏ đồng hồ chờ của ô tìm rồi để lớp nền đặt lại tham số. */
  override setDefaultFind() {
    this.nameSearch.cancel();
    super.setDefaultFind();
  }

  // ── CHẾ ĐỘ CHỈ ĐỌC (R-03-03-5) ──────────────────────────────────────────────

  /** Khách sạn đang CHỌN ở ô lọc (`params['hotelId']`, có thể chưa tìm); null = không chọn (= khách sạn của vai trò). */
  get filterHotelId(): number | null {
    return hotelIdFromFilter(this.params[CUSTOMER_HOTEL_PARAM]);
  }

  /** Khách sạn của các dòng đang hiện (lượt tải gần nhất); null = khách sạn của vai trò hoặc chưa tải. */
  get viewedHotelId(): number | null {
    return this.loadedHotelId ?? null;
  }

  /** TRUE khi các dòng đang hiện thuộc khách sạn KHÁC ⇒ hiện dải «Đang xem khách sạn <tên> (chỉ đọc)». */
  get viewingOtherHotel(): boolean {
    return isOtherHotelOnScreen(this.loadedHotelId, this.currentHotelId);
  }

  /** Lý do đang khoá đường ghi ('' = ghi được). */
  get lockReason(): CustomerReadOnlyReason {
    return readOnlyReason(this.loadedHotelId, this.filterHotelId, this.currentHotelId, this.loadError);
  }

  /** TRUE ⇒ khoá Thêm mới · Sửa · Nhập · Xuất · đồng ý · tạo đối tác. */
  get readOnly(): boolean {
    return this.lockReason !== '';
  }

  /** Tooltip của nút bị khoá — đúng câu của trạng thái hiện tại; ghi được ⇒ undefined. */
  get lockHint(): string | undefined {
    const reason = this.lockReason;
    return reason === '' ? undefined : this.translate.instant(`customer.readOnlyHint.${reason}`);
  }

  /** Tên khách sạn đang xem cho dải chỉ đọc: `hotelName` của dòng đầu, rồi SearchHotels, cuối cùng «#Id». */
  get viewedHotelName(): string {
    const id = this.viewedHotelId;
    const fromRows = this.listData?.find((x: CustomerDTO) => x.hotelId === id)?.hotelName;
    return fromRows || hotelNameOf(this.hotelOptions, id) || (id !== null ? `#${id}` : '');
  }

  /** Dòng không được thao tác ghi: cả màn đang khoá, hoặc chính hồ sơ chỉ đọc (R-03-03-35). */
  rowLocked(row: CustomerDTO): boolean {
    return this.readOnly || isRowLocked(row);
  }

  /** Dòng của hồ sơ đã ẩn danh hoá / đã gộp (chữ mờ ở cột Họ tên). */
  isRetired(row: CustomerDTO): boolean {
    return row.isAnonymized === true || (row.mergedIntoId !== null && row.mergedIntoId !== undefined);
  }

  /** Số giấy tờ nguyên văn cho dòng phụ cột Họ tên (R-03-03-20); hồ sơ ẩn danh / đã gộp không còn số. */
  cardOf(row: CustomerDTO): string {
    return this.isRetired(row) ? '' : (textOrNull(row.identificationCard) ?? '');
  }

  /** Cỡ trang MẶC ĐỊNH = 50 (R-03-03-43); BE kẹp tối đa 100. */
  protected override get defaultPageSize(): number { return CUSTOMER_PAGE_SIZE; }

  // historyPageAction + historyRowAction BẮT BUỘC (gate check:history). Chế độ chỉ đọc: Thêm mới · Xuất · Nhập `disabled` kèm tooltip đúng trạng thái.
  get pageActions() {
    const disabled = this.readOnly;
    const why = this.lockHint;
    return [
      { ...addBtn(() => this.openEditDialogLocal(null), this.roleKey.Create), disabled, tooltip: why },
      { ...exportBtn(() => this.exportList(), this.roleKey.Export), disabled, tooltip: why },
      { ...importBtn(() => this.openImport(), this.roleKey.Edit), disabled, tooltip: why },
      pageBtn('group_remove', this.translate.instant('customer.pageAnonymizeBatch'), () => this.openAnonymizeBatch(), { role: this.roleKey.Anonymize, color: 'danger', disabled, tooltip: why }),
      pageBtn('content_copy', this.translate.instant('customer.pageCopy'), () => this.openCopy(), {
        role: this.roleKey.Copy, disabled: !this.canCopy, tooltip: this.canCopy ? undefined : this.translate.instant('customer.copyHint'),
      }),
      this.historyPageAction,
      ...this.basePageActions,
      this.baseHelpAction,
    ];
  }

  // Nút dòng: Sửa (bấm đúp cũng mở) · menu ⋮: Đồng ý nhận thông báo, Tạo đối tác từ khách này, Lịch sử. Dòng / màn bị khoá: ẩn nút ghi (nút dòng của lõi không có trạng thái khoá).
  get rowActions() {
    return [
      { ...editRow((el: CustomerDTO) => this.openEditDialogLocal(el), this.roleKey.Edit), show: (el: CustomerDTO) => !this.rowLocked(el) },
      rowBtn('notifications', (el: CustomerDTO) => this.openConsent(el), {
        label: this.translate.instant('customer.rowConsent'), role: this.roleKey.Index, show: (el: CustomerDTO) => !this.rowLocked(el),
      }),
      rowBtn('handshake', (el: CustomerDTO) => this.openCreatePartner(el), {
        label: this.translate.instant('customer.rowCreatePartner'), role: this.partnerEditRole, show: (el: CustomerDTO) => !this.rowLocked(el) && this.hasRole(this.partnerIndexRole),
      }),
      rowBtn('call_merge', (el: CustomerDTO) => this.openMerge(el), {
        label: this.translate.instant('customer.rowMerge'), role: this.roleKey.Merge, show: (el: CustomerDTO) => !this.rowLocked(el),
      }),
      rowBtn('person_off', (el: CustomerDTO) => this.openAnonymize(el), {
        label: this.translate.instant('customer.rowAnonymize'), role: this.roleKey.Anonymize, color: 'danger', show: (el: CustomerDTO) => !this.rowLocked(el),
      }),
      this.historyRowAction,
    ];
  }

  // Menu «Hành động (N)»: CHỈ «Xuất đã chọn» (R-03-03-64 — không xoá hàng loạt).
  get bulkActions() {
    return [{ ...exportSelectedBulk(() => this.exportChecked(), this.roleKey.Export), disabled: this.readOnly }];
  }

  /** Khoá quyền thêm đối tác (Partner/Edit — R-03-03-55); không tra được ⇒ khoá giả (fail-closed). */
  get partnerEditRole(): string | number {
    return roleKeyOf(this.roleContext, 'Partner', 'Edit') ?? '__no-role-Partner-Edit__';
  }

  /** Khoá quyền xem đối tác (Partner/Index): hộp tạo đối tác đọc nhóm nguồn khách và đối tác trùng của module Đối tác; không tra được ⇒ khoá giả (fail-closed). */
  get partnerIndexRole(): string | number {
    return roleKeyOf(this.roleContext, 'Partner', 'Index') ?? '__no-role-Partner-Index__';
  }

  /** Tên hiển thị của một dòng đã chọn. */
  protected override bulkItemName(item: any): string {
    return item?.listName ?? item?.fullName ?? item?.id;
  }

  // ── HỘP THOẠI ───────────────────────────────────────────────────────────────

  /**
   * Mở hộp khách (M2): `data` null ⇒ Thêm mới (cần ghi được và quyền Create); có dòng ⇒ Sửa, hoặc CHỈ XEM khi màn / hồ sơ chỉ đọc (UI-03-03-4).
   * Đóng xong: «Dùng hồ sơ này» ⇒ lọc danh sách về khách đó (UI-03-03-6); còn lại tải lại lưới.
   */
  openEditDialogLocal(data: CustomerDTO | null) {
    if (!data && (this.readOnly || !this.hasRole(this.roleKey.Create))) return;
    if (data && !this.hasRole(this.roleKey.Index)) return;
    super.openEditDialog(CustomerEditComponent, data, 'dialog-lg', (result) => this.afterEditClosed(result), {
      viewedHotelId: this.viewedHotelId,
      currentHotelId: this.currentHotelId,
      screenLocked: data ? this.rowLocked(data) : false,
    });
  }

  /** Xử lý sau khi hộp khách đóng. Tham số: `result` giá trị đóng hộp. */
  private afterEditClosed(result: unknown): void {
    if (this.destroyed) return;
    const key = textOrNull((result as { useExisting?: unknown } | null | undefined)?.useExisting);
    if (key === null) {
      this.searchPage();
      return;
    }
    this.nameSearch.cancel();
    this.params = paramsForExisting(this.params, key, CUSTOMER_PAGE_SIZE);
    this.search();
  }

  /** Mở hộp «Đồng ý nhận thông báo» (F-03-04 M1, `dialog-md`) của một khách; đóng xong tải lại hai cột đồng ý. */
  openConsent(row: CustomerDTO) {
    if (this.rowLocked(row)) return;
    super.openEditDialog(CustomerConsentComponent, row, 'dialog-md', undefined, { viewedHotelId: this.viewedHotelId });
  }

  /** Mở hộp «Tạo đối tác từ khách này» (M5, `dialog-lg`) của một khách. */
  openCreatePartner(row: CustomerDTO) {
    if (this.rowLocked(row) || !this.hasRole(this.partnerEditRole) || !this.hasRole(this.partnerIndexRole)) return;
    super.openEditDialog(CustomerPartnerComponent, row, 'dialog-lg', undefined, { viewedHotelId: this.viewedHotelId, partnerEditRole: this.partnerEditRole });
  }

  // ── ĐỢT 2 (A-121): ẩn danh hoá · lô · gộp · sao chép ─────────────────────────

  /** Sau khi hộp đợt 2 đóng: có ghi ⇒ tải lại lưới; «Xem ở khách sạn của tôi» ⇒ bỏ ô lọc Khách sạn rồi tìm (UI-03-08-6). */
  private afterOpsClosed(result: unknown): void {
    if (this.destroyed) return;
    const r = (result ?? {}) as { reload?: unknown; viewMine?: unknown };
    if (r.viewMine === true) {
      this.setFindParam(CUSTOMER_HOTEL_PARAM, null);
      this.search();
      return;
    }
    if (r.reload === true) this.searchPage();
  }

  /** Mở hộp «Ẩn danh hoá khách» (M7, dialog-lg) — chỉ dòng ghi được của khách sạn của vai trò, quyền Anonymize. */
  openAnonymize(row: CustomerDTO) {
    if (this.rowLocked(row) || !this.hasRole(this.roleKey.Anonymize)) return;
    super.openEditDialog(CustomerAnonymizeComponent, row, 'dialog-lg', (result) => this.afterOpsClosed(result), { currentHotelId: this.currentHotelId });
  }

  /** Mở hộp «Ẩn danh hoá theo lô» (M8, dialog-2xl) — màn ghi được, quyền Anonymize. */
  openAnonymizeBatch() {
    if (this.readOnly || !this.hasRole(this.roleKey.Anonymize)) return;
    super.openEditDialog(CustomerAnonymizeBatchComponent, null, 'dialog-2xl', (result) => this.afterOpsClosed(result), { currentHotelId: this.currentHotelId });
  }

  /** Mở hộp «Gộp khách» (M9, dialog-xl) — hồ sơ A = dòng; quyền Merge (ô tìm hồ sơ còn lại cần thêm Index — màn đã có). */
  openMerge(row: CustomerDTO) {
    if (this.rowLocked(row) || !this.hasRole(this.roleKey.Merge)) return;
    super.openEditDialog(CustomerMergeComponent, row, 'dialog-xl', (result) => this.afterOpsClosed(result), { currentHotelId: this.currentHotelId });
  }

  /** Khách đã chọn THUỘC khách sạn của lượt tải gần nhất (lessons #14 / #19). */
  private get copyIds(): number[] {
    return copySelection(this.selection.selected, this.loadedHotelId ?? null);
  }

  /** «Sao chép về khách sạn của tôi» bật được: đang xem khách sạn KHÁC (lý do chỉ đọc `otherHotel`) và đã chọn ≥ 1 khách của khách sạn đó (R-03-08-2/3). */
  get canCopy(): boolean {
    return copyAllowed(this.lockReason, this.copyIds.length, canCopyFromHotel(this.hotelOptions, this.loadedHotelId ?? null));
  }

  /** Mở hộp sao chép (M12, dialog-xl, disableClose) với khách đã chọn của khách sạn nguồn. */
  openCopy() {
    const source = this.loadedHotelId ?? null;
    if (!this.canCopy || source === null || !this.hasRole(this.roleKey.Copy)) return;
    const ids = new Set(this.copyIds);
    super.openEditDialog(CustomerCopyComponent, null, 'dialog-xl', (result) => this.afterOpsClosed(result), {
      currentHotelId: this.currentHotelId,
      targetHotelName: hotelNameOf(this.hotelOptions, this.currentHotelId) || (this.currentHotelId !== null ? `#${this.currentHotelId}` : ''),
      sourceHotelId: source,
      sourceHotelName: this.viewedHotelName,
      rows: this.selection.selected.filter((x: CustomerDTO) => ids.has(x.id)),
    });
  }

  /** Xuất Excel theo bộ lọc (R-03-03-62) — chỉ khách sạn đang làm việc. */
  exportList() {
    if (this.readOnly) return;
    this.exportExcel();
  }

  /** Nhập Excel bằng hộp chung của lõi (R-03-03-63). */
  openImport() {
    if (this.readOnly) return;
    this.openImportDialog();
  }

  /** Xuất các dòng đã chọn (R-03-03-64). */
  exportChecked() {
    if (this.readOnly) return;
    this.exportSelected();
  }
}
