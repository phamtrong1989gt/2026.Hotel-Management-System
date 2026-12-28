// customer.component.ts — M1 «Danh sách khách» (screens.yaml CustomerList, type: list; F-03-03 R-03-03-4/5/35/40…43/62…64). Màn riêng trong menu (route FE `customer` = RouterLink của adm.RoleController Customer, sso-081).
// Đầu trang: Thêm mới · Xuất Excel; Nhập Excel · Ẩn danh hoá theo lô · Lịch sử nằm trong menu ⋮; «Sao chép về khách sạn của tôi» chỉ hiện khi dùng được; menu ⋮ có «Sao chép khách từ khách sạn khác» (quyền Copy). Ô chọn dòng + «Xuất đã chọn». KHÔNG xoá hàng loạt, KHÔNG chip trạng thái (bảng không có Status — R-03-03-64).
// ĐỢT 2 (A-121): «Ẩn danh hoá theo lô» (Customer/Anonymize, khoá khi chỉ đọc — M8) và «Sao chép về khách sạn của tôi» (Customer/Copy — CHỈ hiện khi dòng đang hiện là khách sạn KHÁC
// và đã chọn ≥ 1 khách, R-03-08-2/3 — M12); menu ⋮ dòng thêm «Ẩn danh hoá» (M7) và «Gộp khách» (M9) — ẩn khi dòng / màn chỉ đọc (R-03-05-26, R-03-07-3).
// Menu ⋮ dòng: Đồng ý nhận thông báo (F-03-04 M1) · Tạo đối tác từ khách này (cần CẢ Partner/Edit và Partner/Index — R-03-03-55) · Lịch sử. Xoá MỘT khách = nút Xoá ở chân hộp Sửa (UI-03-03-9).
// Tìm ở TIÊU ĐỀ CỘT — MỖI CỘT MỘT Ô, không gộp (dev 2026-12-10): Họ tên · Số giấy tờ · Điện thoại · Email (bốn ô chữ, chờ 500 ms) · Đồng ý email · Đồng ý SMS · Quốc tịch (nhiều) · Hạng khách · cột ẩn: Giới tính, Nhân viên chăm sóc.
// HẠNG KHÁCH (danh mục theo khách sạn — A-97, R-03-03-16): ô lưới hiện `guestClassName` máy chủ trả; ô lọc nạp qua SearchGuestClasses theo khách sạn đang xem, đổi khách sạn thì bỏ giá trị lọc cũ.
// DỮ LIỆU CÁ NHÂN: ô tìm có thể mang tên / điện thoại / số giấy tờ ⇒ màn KHÔNG ghi tham số lên URL và KHÔNG đọc tham số từ URL (`isChangeUrl` / `isPathToParrams` = false); không console, không storage.
// MỘT VAI TRÒ = MỘT KHÁCH SẠN (dev 2026-12-11): không cột / ô lọc Khách sạn. Khách sạn khác chỉ xem qua menu ⋮ «Sao chép khách từ khách sạn khác» (tham số `hotelId`); dải nhãn có nút quay về.
// CHỈ ĐỌC (R-03-03-5): khoá theo khách sạn của LƯỢT TẢI gần nhất + khách sạn vừa chọn chưa tải xong; chưa chắc thì khoá, mỗi trạng thái một tooltip. Bấm đúp vẫn mở hộp ở chế độ chỉ xem (UI-03-03-4).

import { ChangeDetectionStrategy, Component, DestroyRef, Injector, OnDestroy } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { BehaviorSubject, EMPTY, Observable } from 'rxjs';
import { filter, finalize, switchMap, take } from 'rxjs/operators';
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
  CUSTOMER_CARE_STAFF_FILTER_API, CUSTOMER_CATEGORY, CUSTOMER_ID_TYPE_ICONS, CUSTOMER_HOTEL_PARAM, CUSTOMER_PAGE_SIZE, CUSTOMER_TEXT_FILTERS, CUSTOMER_TEXT_SEARCH_DELAY_MS,
  CustomerDTO, CustomerGuestClassOption, CustomerHotelOption,
} from './customer.model';
import { CustomerService } from './customer.service';
import {
  CustomerExistingSearch, CustomerReadOnlyReason, LoadedHotel, applyGuestClassContext, categoryNameOf, createDebouncer, createGuestClassLoader, currentHotelIdOf, findParamKeyOf, guestClassOptionsOf, hotelIdFromFilter, hotelNameOf, isForeignHotel,
  isOtherHotelOnScreen, isRowLocked, paramsForExisting, positiveIntOrNull, readOnlyReason, textOrNull, wideColumnWidth,
} from './customer.util';
import { CustomerEditComponent } from './edit/customer-edit.component';
import { CustomerConsentComponent } from './consent/customer-consent.component';
import { CustomerPartnerComponent } from './partner/customer-partner.component';
import { canCopyFromHotel, copyAllowed, copySelection, copySourcesOf } from './customer-ops.util';
import { CustomerAnonymizeComponent } from './anonymize/customer-anonymize.component';
import { CustomerAnonymizeBatchComponent } from './anonymize-batch/customer-anonymize-batch.component';
import { CustomerMergeComponent } from './merge/customer-merge.component';
import { CustomerCopyComponent } from './copy/customer-copy.component';
import { CustomerCopySourceComponent } from './copy-source/customer-copy-source.component';

@Component({
  selector: 'app-customer',
  templateUrl: './customer.component.html',
  // Icon loại giấy tờ trong ô lưới nhỏ bằng chữ cạnh nó (dev 2026-12-11: 18px to hơn số giấy tờ).
  styleUrl: './customer.component.scss',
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
  protected override showSearchRejection = true;       // bộ lọc bị từ chối (kèm ô Số giấy tờ, khách sạn nguồn quá 1000 khách) ⇒ câu ở vùng rỗng của lưới
  /** Trường của «Bộ lọc nâng cao» không có cột trên lưới. */
  override advancedFieldLabels = { address: 'customer.address', note: 'customer.note' };

  // Cột theo screens.yaml CustomerList.columns: STT · Họ tên · Số giấy tờ · Điện thoại · Email · Đồng ý email · Đồng ý SMS · Quốc tịch · Hạng khách (không cột Khách sạn — dev 2026-12-11).
  // Màn rộng: phần dư chia cho Họ tên và Email (`wideColumnWidth`) để cột nút không bị giãn. Đổi bề rộng một cột ⇒ sửa `CUSTOMER_LIST_FIXED_WIDTH`. Họ tên và Email xuống dòng, không «…».
  override columnConfigs: TableColumnConfig[] = [
    colSelect(),
    colStt(),
    col('fullName', { width: wideColumnWidth(185, window.innerWidth), sticky: true, cell: cellName(), find: { ...findText(), param: 'nameKeyword' } }),
    col('identificationCard', { width: '145px', sortable: false, cell: cellText(), find: { ...findText(), param: 'cardKeyword' } }),   // loại giấy tờ = icon + chú giải trong ô (`#cellTpl`)
    col('phone', { width: '142px', cell: cellText(), find: { ...findText(), param: 'phoneKeyword' } }),
    col('email', { width: wideColumnWidth(200, window.innerWidth), cell: cellText(undefined, { wrap: true }), find: { ...findText(), param: 'emailKeyword' } }),
    col('consentEmail', { hidden: true, width: '125px', sortable: false, cell: cellText(), find: findBool() }),
    col('consentSms', { hidden: true, width: '125px', sortable: false, cell: cellText(), find: findBool() }),
    col('nationalityId', { width: '118px', cell: cellCategory(CUSTOMER_CATEGORY.nationality), find: findSelect(CUSTOMER_CATEGORY.nationality, { multi: true }) }),
    // Hạng khách theo khách sạn (A-97): ô lưới hiện `guestClassName` (`#cellTpl`), ô lọc chọn từ `guestClassOptions` (`#findTpl`) — không đọc categoryData.
    col('guestClassId', { width: '112px', cell: cellText(), find: findNumber() }),
    col('identificationType', { width: '150px', hidden: true, sortable: false, cell: cellCategory(CUSTOMER_CATEGORY.identificationType, { pill: true, icons: CUSTOMER_ID_TYPE_ICONS }) }),
    col('sex', { width: '110px', hidden: true, cell: cellCategory(CUSTOMER_CATEGORY.sex), find: findSelect(CUSTOMER_CATEGORY.sex) }),
    col('birthday', { width: '120px', hidden: true, cell: cellDate() }),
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

  /** Số lượt SearchGuestClasses đang bay — hàng chip chỉ đếm khi tên hạng đã về (chip dựng từ `guestClassOptions`). */
  private readonly guestClassPending = new BehaviorSubject(0);

  /** Khách sạn mà hàng chip đang dựng theo; undefined = chưa nạp lần nào. */
  private chipsHotel: number | null | undefined;

  /** Nạp `guestClassOptions` (GET /SearchGuestClasses), chỉ nhận kết quả của lượt mới nhất; lỗi / phản hồi lạ ⇒ danh sách rỗng, lượt tải sau nạp lại. */
  private readonly guestClassLoader = createGuestClassLoader(
    (hotelId, done) => {
      this.guestClassPending.next(this.guestClassPending.value + 1);
      return this.service.searchGuestClasses(hotelId).pipe(
        takeUntilDestroyed(this.injector.get(DestroyRef)),
        finalize(() => this.guestClassPending.next(this.guestClassPending.value - 1)),
      ).subscribe({
        next: (res) => done(this.responseAdapter.mutation(res).ok ? guestClassOptionsOf(this.responseAdapter.payload<unknown>(res)) : null),
        error: () => done(null),
      });
    },
    (options) => { this.guestClassOptions = options; this.cdr.markForCheck(); },
  );

  /** Bốn ô lọc chữ: tìm sau lần gõ cuối 500 ms (R-03-03-43); Enter tìm ngay. */
  private readonly textSearch = createDebouncer(CUSTOMER_TEXT_SEARCH_DELAY_MS, () => this.search());

  /** Ô lọc đóng danh sách / Enter ⇒ tìm — hàm mũi tên để truyền cho `<g-cell-find [search]>` mà không mất `this`. */
  readonly runSearch = (): void => { this.textSearch.cancel(); this.search(); };

  /** FAIL-CLOSED quyền (RD-75): quyền spec khai mà DB chưa có RoleAction phải nhận khoá giả — nếu không nút hiện cho MỌI người rồi bấm ra 403. */
  override initGetRoleKey() {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    if (declared) for (const a of ['Index', 'Detail', 'Create', 'Edit', 'Delete', 'Export', 'Anonymize', 'Merge', 'Copy']) this.roleKey[a] ??= `__no-role-${a}__`;
  }

  /** Dựng màn danh sách: gắn service vào lớp nền. Không gọi API ở đây — quyền chỉ biết sau `ngOnInit`. */
  constructor(injector: Injector) {
    super(injector, CustomerService);
    this.initGuestClassChips();
  }

  /** Hàng chip «Tất cả» + từng hạng khách đang dùng. Gọi lại khi danh mục hạng đổi (lõi không tự dựng lại hàng chip đã có chip). */
  private initGuestClassChips(): void {
    this.initStatusChips(
      { param: 'guestClassId' },
      () => this.guestClassOptions.filter((x) => x.status),
      (params) => this.guestClassPending.pipe(filter((pending) => pending === 0), take(1), switchMap(() => this.service.count(params))),
    );
  }

  /**
   * Lõi chỉ dựng «Bộ lọc nâng cao» cho danh sách ghi tham số lên địa chỉ trang. Hai cờ đó tắt vì tham số mang dữ liệu cá nhân ⇒ chỉ bật trong khoảng lớp nền
   * dựng tra cứu (sau khi đã không đọc URL, trước mọi lượt tải) rồi tắt lại ở `ngOnInit`.
   */
  override initSettings() {
    super.initSettings();
    this.columnConfigs = this.columnConfigs.filter((c) => c.key !== 'hotelName');   // lõi giữ cột đã lưu mà mã không còn khai
    this.isChangeUrl = this.isPathToParrams = true;
  }

  /** Sau khi lớp nền nạp quyền: CHỈ khi có quyền Index mới hỏi khách sạn của vai trò. */
  override ngOnInit() {
    super.ngOnInit();
    this.isChangeUrl = this.isPathToParrams = false;
    this.loadHotels();
  }

  /** Rời màn: bỏ đồng hồ chờ của ô tìm và chặn việc tải lại của hộp đóng muộn. */
  ngOnDestroy() {
    this.destroyed = true;
    this.textSearch.cancel();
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
    if (reloadGuestClasses) this.initGuestClassChips();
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
    const hotel = this.guestClassHotel;
    if (this.chipsHotel !== undefined && this.chipsHotel !== hotel) this.initGuestClassChips();   // hạng của khách sạn cũ
    this.chipsHotel = hotel;
    this.guestClassLoader.load(hotel);
  }

  /** Sau mỗi lượt tải lưới thành công (kể cả sau khi ghi / nhập): chốt khách sạn của dòng đang hiện. */
  override afterLoadData(): void {
    this.loadedHotelId = this.requestedHotelId;
  }

  /** Hạng đang lọc cho ô chọn ở tiêu đề cột — chip ghi chuỗi, ô chọn so theo số. */
  get guestClassFilter(): number | null {
    return positiveIntOrNull(this.params['guestClassId']);
  }

  // ── Ô TÌM Ở TIÊU ĐỀ CỘT ─────────────────────────────────────────────────────

  /** Cột này lọc bằng ô chữ tự vẽ không (Họ tên · Số giấy tờ · Điện thoại · Email). */
  isTextFilter(name: string): boolean {
    return CUSTOMER_TEXT_FILTERS.includes(name);
  }

  /** Gõ một ô lọc chữ: ghi đúng tham số của cột rồi chờ 500 ms mới tìm. */
  onTextSearchInput(name: string, value: unknown): void {
    (this.params as any)[name] = value;
    this.textSearch.push();
  }

  /** Enter ở ô lọc chữ: tìm ngay. */
  onTextSearchEnter(): void {
    this.textSearch.flush();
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

  /** Tên tham số lọc của một cột ở hàng lọc (đọc cả `find.param` — Nhân viên chăm sóc ⇒ `careStaffId`). */
  findKey(col: any): string {
    return findParamKeyOf(col);
  }

  /** «Xóa bộ lọc»: bỏ đồng hồ chờ của ô tìm rồi để lớp nền đặt lại tham số. */
  override setDefaultFind() {
    this.textSearch.cancel();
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

  /** Số giấy tờ (máy chủ đã che, A-237) của cột Số giấy tờ (R-03-03-20); hồ sơ ẩn danh / đã gộp không còn số. */
  cardOf(row: CustomerDTO): string {
    return this.isRetired(row) ? '' : (textOrNull(row.identificationCard) ?? '');
  }

  /** Tên loại giấy tờ (chú giải của icon trong ô Số giấy tờ); chưa khai ⇒ ''. */
  idTypeName(row: CustomerDTO): string {
    return categoryNameOf(this.categoryData?.[CUSTOMER_CATEGORY.identificationType], row.identificationType);
  }

  /** Icon loại giấy tờ trong ô Số giấy tờ. */
  idTypeIcon(row: CustomerDTO): string {
    return CUSTOMER_ID_TYPE_ICONS[String(row.identificationType)] ?? 'badge';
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
      // Chỉ hiện khi dùng được (đang xem khách sạn khác + đã chọn khách) — lúc đó là nút riêng để thấy ngay.
      pageBtn('content_copy', this.translate.instant('customer.pageCopy'), () => this.openCopy(), { role: this.roleKey.Copy, show: this.canCopy }),
      // Việc ít dùng ⇒ menu ⋮ (`out: false`).
      pageBtn('domain', this.translate.instant('customer.pageCopyFromOther'), () => this.openCopySource(), { out: false, role: this.roleKey.Copy, show: this.copySources.length > 0 }),
      { ...importBtn(() => this.openImport(), this.roleKey.Edit), out: false, disabled, tooltip: why },
      pageBtn('group_remove', this.translate.instant('customer.pageAnonymizeBatch'), () => this.openAnonymizeBatch(), { out: false, role: this.roleKey.Anonymize, color: 'danger', disabled, tooltip: why }),
      this.historyPageAction,
      ...this.basePageActions,
      this.baseHelpAction,
    ];
  }

  // Nút dòng: Sửa (bấm đúp cũng mở) · menu ⋮: Đồng ý nhận thông báo, Tạo đối tác từ khách này, Lịch sử. Dòng / màn bị khoá: ẩn nút ghi (nút dòng của lõi không có trạng thái khoá).
  get rowActions() {
    return [
      { ...editRow((el: CustomerDTO) => this.openEditDialogLocal(el), this.roleKey.Edit), show: (el: CustomerDTO) => !this.rowLocked(el) && this.canOpenProfile },
      rowBtn('notifications', (el: CustomerDTO) => this.openConsent(el), {
        label: this.translate.instant('customer.rowConsent'), role: this.roleKey.Index, show: (el: CustomerDTO) => !this.rowLocked(el),
      }),
      rowBtn('handshake', (el: CustomerDTO) => this.openCreatePartner(el), {
        label: this.translate.instant('customer.rowCreatePartner'), role: this.partnerEditRole, show: (el: CustomerDTO) => !this.rowLocked(el) && this.canOpenProfile && this.hasRole(this.partnerIndexRole),
      }),
      rowBtn('call_merge', (el: CustomerDTO) => this.openMerge(el), {
        label: this.translate.instant('customer.rowMerge'), role: this.roleKey.Merge, show: (el: CustomerDTO) => !this.rowLocked(el) && this.canOpenProfile,
      }),
      rowBtn('person_off', (el: CustomerDTO) => this.openAnonymize(el), {
        label: this.translate.instant('customer.rowAnonymize'), role: this.roleKey.Anonymize, color: 'danger', show: (el: CustomerDTO) => !this.rowLocked(el) && this.canOpenProfile,
      }),
      this.historyRowAction,
    ];
  }

  // Menu «Hành động (N)»: CHỈ «Xuất đã chọn» (R-03-03-64 — không xoá hàng loạt).
  get bulkActions() {
    return [{ ...exportSelectedBulk(() => this.exportChecked(), this.roleKey.Export), disabled: this.readOnly }];
  }

  /** Được mở hồ sơ đầy đủ (GetById — số giấy tờ không che; A-237 mục 3): Sửa · xem · Gộp · Ẩn danh · Tạo đối tác đều đọc hồ sơ nên đòi quyền Customer/Detail. */
  get canOpenProfile(): boolean { return this.hasRole(this.roleKey.Detail); }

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
    if (data && !this.canOpenProfile) {
      this.gSnack.warn({ title: this.translate.instant('customer.noProfileAccess') });
      return;
    }
    super.openEditDialog(CustomerEditComponent, data, 'dialog-lg', (result) => this.afterEditClosed(result), {
      viewedHotelId: this.viewedHotelId,
      currentHotelId: this.currentHotelId,
      screenLocked: data ? this.rowLocked(data) : false,
    });
  }

  /** Xử lý sau khi hộp khách đóng. Tham số: `result` giá trị đóng hộp. */
  private afterEditClosed(result: unknown): void {
    if (this.destroyed) return;
    const existing = (result as { useExisting?: CustomerExistingSearch } | null | undefined)?.useExisting;
    if (!existing || textOrNull(existing.value) === null) {
      this.searchPage();
      return;
    }
    this.textSearch.cancel();
    this.params = paramsForExisting(this.params, existing, CUSTOMER_PAGE_SIZE);
    this.search();
  }

  /** Mở hộp «Đồng ý nhận thông báo» (F-03-04 M1, `dialog-md`) của một khách; đóng xong tải lại hai cột đồng ý. */
  openConsent(row: CustomerDTO) {
    if (this.rowLocked(row)) return;
    super.openEditDialog(CustomerConsentComponent, row, 'dialog-md', undefined, { viewedHotelId: this.viewedHotelId });
  }

  /** Mở hộp «Tạo đối tác từ khách này» (M5, `dialog-lg`) của một khách. */
  openCreatePartner(row: CustomerDTO) {
    if (this.rowLocked(row) || !this.canOpenProfile || !this.hasRole(this.partnerEditRole) || !this.hasRole(this.partnerIndexRole)) return;
    super.openEditDialog(CustomerPartnerComponent, row, 'dialog-lg', undefined, { viewedHotelId: this.viewedHotelId, partnerEditRole: this.partnerEditRole });
  }

  // ── ĐỢT 2 (A-121): ẩn danh hoá · lô · gộp · sao chép ─────────────────────────

  /** Sau khi hộp đợt 2 đóng: có ghi ⇒ tải lại lưới; «Xem ở khách sạn của tôi» ⇒ quay về khách sạn của vai trò (UI-03-08-6). */
  private afterOpsClosed(result: unknown): void {
    if (this.destroyed) return;
    const r = (result ?? {}) as { reload?: unknown; viewMine?: unknown };
    if (r.viewMine === true) {
      this.viewHotel(null);
      return;
    }
    if (r.reload === true) this.searchPage();
  }

  /** Mở hộp «Ẩn danh hoá khách» (M7, dialog-lg) — chỉ dòng ghi được của khách sạn của vai trò, quyền Anonymize. */
  openAnonymize(row: CustomerDTO) {
    if (this.rowLocked(row) || !this.canOpenProfile || !this.hasRole(this.roleKey.Anonymize)) return;
    super.openEditDialog(CustomerAnonymizeComponent, row, 'dialog-lg', (result) => this.afterOpsClosed(result), { currentHotelId: this.currentHotelId });
  }

  /** Mở hộp «Ẩn danh hoá theo lô» (M8, dialog-lg) — màn ghi được, quyền Anonymize. */
  openAnonymizeBatch() {
    if (this.readOnly || !this.hasRole(this.roleKey.Anonymize)) return;
    super.openEditDialog(CustomerAnonymizeBatchComponent, null, 'dialog-lg', (result) => this.afterOpsClosed(result), { currentHotelId: this.currentHotelId });
  }

  /** Mở hộp «Gộp khách» (M9, dialog-xl) — hồ sơ A = dòng; quyền Merge (ô tìm hồ sơ còn lại cần thêm Index — màn đã có). */
  openMerge(row: CustomerDTO) {
    if (this.rowLocked(row) || !this.canOpenProfile || !this.hasRole(this.roleKey.Merge)) return;
    super.openEditDialog(CustomerMergeComponent, row, 'dialog-xl', (result) => this.afterOpsClosed(result), { currentHotelId: this.currentHotelId });
  }

  /** Khách sạn được phép làm NGUỒN sao chép (máy chủ gắn `canCopyFrom`), không gồm khách sạn của vai trò. */
  get copySources(): CustomerHotelOption[] {
    return copySourcesOf(this.hotelOptions);
  }

  /** Menu ⋮ «Sao chép khách từ khách sạn khác»: chọn khách sạn nguồn (`dialog-sm`) rồi xem khách của khách sạn đó (chỉ đọc) để tích chọn và sao chép. */
  openCopySource() {
    const hotels = this.copySources;
    if (!this.hasRole(this.roleKey.Copy) || hotels.length === 0) return;
    super.openEditDialog(CustomerCopySourceComponent, null, 'dialog-sm', (result) => {
      const hotelId = positiveIntOrNull((result as { hotelId?: unknown } | null | undefined)?.hotelId);
      if (hotelId !== null && !this.destroyed) this.viewHotel(hotelId);
    }, { hotels });
  }

  /** Nạp lại danh sách theo khách sạn `hotelId` (null = khách sạn của vai trò). */
  viewHotel(hotelId: number | null): void {
    this.textSearch.cancel();
    this.setFindParam(CUSTOMER_HOTEL_PARAM, hotelId);
    this.search();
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
