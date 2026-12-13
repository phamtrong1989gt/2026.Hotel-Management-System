// edit/hotel-service-binding-edit.component.ts — G2 «Hộp Gán / Đổi dịch vụ» (screens.yaml HotelServiceBindingForm, form-dialog dual, dialog-md, DÙNG CHUNG cho Gán và Đổi — api SaveBinding). Gen bởi fe-developer (extends BaseDialogModuleComponent).
// CHỌN DỊCH VỤ BẰNG BẢNG (dev 2026-12-13, decisions #14): mọi dịch vụ đủ điều kiện cho mã này (SearchEligibleServices, R-02-12-10) hiện sẵn kèm Giá · Thuế · Phí · Giá đã gồm thuế phí (R-02-12-13, UI-02-12-2),
// dịch vụ đang gán đứng đầu; dưới bảng: «khoản đã ghi giữ dịch vụ cũ» (khi Đổi) + «sửa giá, thuế, phí ở màn Dịch vụ».
//   • TÌM (dev 2026-12-14, decisions #15): hàng lọc dưới tiêu đề — ô gõ tên (không cần dấu, `matchVi`) + ô chọn Loại; lọc NGAY TRÊN danh sách đã nạp (máy chủ trả đủ, tối đa CHOICE_LIMIT). Dịch vụ đang chọn bị lọc khuất ⇒ dòng «Đang chọn: …».
//   • KHÔNG ô Khách sạn (dev 2026-12-13, decisions #13): khách sạn = đơn vị của vai trò, máy chủ tự suy; đổi đơn vị khi hộp mở ⇒ khoá hộp (A-145, bên dưới).
//   • DỊCH VỤ: ô `serviceId` của form KHÔNG gắn control nào — nút radio trong bảng / bấm dòng ghi qua `onServicePicked`; lỗi «bắt buộc» + lỗi MÁY CHỦ (REQUIRED · SERVICE_NOT_ELIGIBLE · SERVICE_BILL_ITEMS · SERVICE_DISCOUNT ·
//     SERVICE_ISNET_REQUIRED · SERVICE_ALREADY_BOUND — gắn khoá `serviceId`) hiện dưới bảng qua `serviceError` + viền lỗi của bảng, GIỮ hộp. Lượt nạp đầu lấy từ kết quả nạp trước của màn danh sách (`takeReady`).
//     Rỗng khi Gán ⇒ g-note kèm điều kiện; khi Đổi mà không có dịch vụ nào khác ⇒ g-note «chưa có dịch vụ khác».
//   • KHÔNG `GetById` (dòng không có `id`): `detailApi()` trả rỗng — dòng của lưới đã đủ dữ liệu. Không nút Xóa (Bỏ gán là nút dòng + hộp xác nhận ở màn danh sách).
// ⚠️ ngOnInit KHÔNG `override` (base dialog không khai ngOnInit — noImplicitOverride).

import { Component, DestroyRef, ElementRef, OnInit, Inject, Injector, ChangeDetectionStrategy, viewChild } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatDialogRef, MAT_DIALOG_DATA } from '@angular/material/dialog';
import { Validators } from '@angular/forms';
import { EMPTY, Observable, catchError, firstValueFrom, map, of } from 'rxjs';
import { serverErrorText } from '@core/utils/server-field-error.util';
import { SharedModule } from '@ui/shared.module';
import { findSelect, findText } from '@ui/base/base-main-module.component';
import { matchVi } from '@core/utils/text.util';
import type { SimpleTableColumn, SimpleTableRowTone } from '@ui/simple-table';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { EligibleServiceOptionDTO, HotelServiceBindingCommand, HotelServiceBindingDTO } from '../hotel-service-binding.model';
import { HotelServiceBindingService } from '../hotel-service-binding.service';
import type { ContextChange } from '@core/services/role-context.service';
import { sameHotel } from '../../../shared/catalog-edit-stamp.util';
import { takeReady } from '../../../shared/stable-load.util';
import { CHOICE_LIMIT, PriceMode, ServiceChoiceRow, buildSavePayload, choiceRowsOf, filterChoiceRows, priceModeOf, noEligibleKey, dialogShouldLock, eligibleOptionsOf, expectedServiceIdOf, isStaleBindingReply, numOrNull, typeItemsOf } from '../hotel-service-binding.util';

/** Tiêu đề cột giá theo {@link PriceMode}. */
const PRICE_LABEL: Record<PriceMode, string> = {
  net: 'hotel-service-binding.choice.priceNet',
  gross: 'hotel-service-binding.choice.priceGross',
  mixed: 'hotel-service-binding.price',
};

@Component({
  selector: 'app-hotel-service-binding-edit',
  templateUrl: './hotel-service-binding-edit.component.html',
  styleUrl: './hotel-service-binding-edit.component.scss',
  imports: [SharedModule],
  providers: [HotelServiceBindingService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class HotelServiceBindingEditComponent
  extends BaseDialogModuleComponent<HotelServiceBindingDTO, HotelServiceBindingCommand, HotelServiceBindingService>
  implements OnInit {

  override modulePrefix = 'hotel-service-binding';

  /** Mã cấu hình đang Gán / Đổi (từ dòng của lưới). */
  readonly bindingCode: string;

  /** Khoá câu «Chưa có dịch vụ phù hợp» theo mã của dòng (DEPOSIT có luật dịch vụ riêng — R-02-12-20). */
  get noEligibleKey(): string { return noEligibleKey(this.bindingCode); }

  /** Dòng ĐANG HIỆN của bảng chọn (đã qua hàng lọc; dịch vụ đang gán đứng đầu). Gán mảng MỚI mỗi lần đổi — bảng là OnPush. */
  choices: ServiceChoiceRow[] = [];

  /** Mọi dòng, chưa lọc. */
  private allRows: ServiceChoiceRow[] = [];

  /** Giá trị hàng lọc (`name`, `typeName`). */
  private find: Record<string, unknown> = {};

  /** Mục của ô lọc «Loại» — giữ CÙNG một mảng tới khi danh sách đổi (ô lọc yêu cầu). */
  private typeItems: { id: string; name: string }[] = [];

  /** Chiều cao bảng trước lần lọc đầu: giữ làm tối thiểu để hộp không co lại, ô đang gõ không nhảy. */
  tableMinHeight: number | null = null;

  /** Khung bọc bảng chọn (để đo chiều cao). */
  private readonly tableBox = viewChild<ElementRef<HTMLElement>>('tableBox');

  /** Cột của bảng chọn (cột «Dịch vụ» và «Loại» có ô lọc). */
  columns: SimpleTableColumn<ServiceChoiceRow>[] = [];

  /** Tô nền dòng đang chọn — hàm MỚI mỗi lần lựa chọn đổi để bảng vẽ lại. */
  toneOf: SimpleTableRowTone<ServiceChoiceRow> = () => null;

  /** Đã có kết quả lượt nạp đầu (được hay lỗi). */
  eligibleLoaded = false;

  /** Lượt nạp đầu lỗi ⇒ hiện nút «Thử lại», KHÔNG báo «chưa có dịch vụ phù hợp». */
  loadFailed = false;

  /** «Giá đã gồm thuế phí» nói ở tiêu đề cột hay từng dòng (chốt theo lượt nạp đầu). */
  priceMode: PriceMode = 'mixed';

  /** Số dịch vụ của lượt nạp đầu. */
  private initialCount = 0;

  /** Lượt nạp đầu có dịch vụ KHÁC dịch vụ đang gán không. */
  private hasOther = false;

  /** Danh sách dịch vụ đủ điều kiện đã nạp. */
  private eligible: EligibleServiceOptionDTO[] = [];

  /** Kết thúc các lượt nạp khi hộp đóng. */
  private readonly destroyRef: DestroyRef;

  /** Khoá dòng của bảng. */
  readonly trackById = (_: number, row: ServiceChoiceRow): number => row.id;

  /** Dựng hộp: gắn service + dialogRef vào base và khai form (Dịch vụ bắt buộc, KHÔNG điền sẵn khi Gán). */
  constructor(
    dialogRef: MatDialogRef<HotelServiceBindingEditComponent>,
    @Inject(MAT_DIALOG_DATA)
    public override data: { command: HotelServiceBindingCommand; dto: HotelServiceBindingDTO; roleKey: any; modulePrefix: string; moduleName: string; tableColumnSettingKey: string; historyObjectNames?: string[]; ready?: Observable<any> | null },
    injector: Injector,
  ) {
    super(injector, HotelServiceBindingService, dialogRef);   // TOKEN lớp service (base tự injector.get) — KHÔNG truyền instance
    this.bindingCode = data?.dto?.bindingCode ?? '';
    this.destroyRef = injector.get(DestroyRef);
    this.form = this.fb.group({
      serviceId: [null, [Validators.required]],                     // R-02-12-2…8 · dịch vụ đủ điều kiện (cùng khách sạn, Revenue + RequireRoom, Status true…) do máy chủ kiểm lại
    });
  }

  /**
   * Khởi tạo form của hộp: nhờ base dựng `controlOptions` (dòng của lưới đủ dữ liệu nên `detailApi` trả rỗng — KHÔNG gọi GetById), chọn sẵn dịch vụ ĐANG GÁN khi Đổi, dựng bảng chọn rồi nhận danh sách dịch vụ đủ điều kiện.
   */
  ngOnInit() {
    this.initFormWithDto(
      (form, data) => { },
      (form, rs, data) => { },
      HotelServiceBindingCommand,
    );
    this.form.get('serviceId')?.setValue(numOrNull(this.data?.dto?.serviceId) ?? null);   // Đổi: chọn sẵn dịch vụ đang gán; Gán: null (KHÔNG điền sẵn)
    this.columns = this.buildColumns();
    this.render();
    this.loadChoices();
  }

  /** Nạp danh sách đầu (lần đầu lấy kết quả nạp trước của màn danh sách; «Thử lại» gọi mới). Lỗi mạng / HTTP đã được interceptor chung báo ⇒ hộp giữ dòng đang gán + nút «Thử lại». */
  loadChoices(): void {
    this.eligibleLoaded = false;
    this.loadFailed = false;
    this.readEligible(takeReady(this.data, () => this.service.searchEligibleServices(this.bindingCode)))
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((list) => {
        const currentId = expectedServiceIdOf(this.data?.dto);
        this.eligibleLoaded = true;
        this.loadFailed = list === null;
        this.eligible = list ?? [];
        this.initialCount = this.eligible.length;
        this.hasOther = this.eligible.some((o) => o.id !== currentId);
        const rows = choiceRowsOf(this.eligible, this.data?.dto);
        this.typeItems = typeItemsOf(rows);
        this.priceMode = priceModeOf(rows, this.eligible.length >= CHOICE_LIMIT);
        this.columns = this.buildColumns();
        this.render();
      });
  }

  /** Đọc phong bì SearchEligibleServices: danh sách dịch vụ, hoặc null khi lỗi. */
  private readEligible(source: Observable<any>): Observable<EligibleServiceOptionDTO[] | null> {
    return source.pipe(
      map((res) => (this.responseAdapter.mutation(res).ok ? eligibleOptionsOf(this.responseAdapter.payload<unknown>(res)) : null)),
      catchError(() => of(null)),
    );
  }

  /** Cột của bảng chọn (dựng lại khi cách nói giá đổi). */
  private buildColumns(): SimpleTableColumn<ServiceChoiceRow>[] {
    return [
      { key: 'pick', label: 'hotel-service-binding.choice.pick', hideLabel: true, width: '3rem' },
      { key: 'name', label: 'hotel-service-binding.serviceId', find: findText() },
      { key: 'typeName', label: 'hotel-service-binding.choice.type', width: '9rem', find: { ...findSelect('', { isNumber: false }), items: () => this.typeItems } },
      { key: 'priceText', label: PRICE_LABEL[this.priceMode], align: 'end', width: '9.5rem' },
      { key: 'taxText', label: 'hotel-service-binding.choice.tax', align: 'end', width: '3.5rem' },
      { key: 'chargeText', label: 'hotel-service-binding.choice.charge', align: 'end', width: '3.5rem' },
    ];
  }

  /** Dựng lại dòng và màu nền theo danh sách + lựa chọn hiện tại (mảng / hàm MỚI để bảng OnPush vẽ lại). */
  private render(): void {
    const selected = this.selectedId;
    this.allRows = choiceRowsOf(this.eligible, this.data?.dto);
    this.choices = filterChoiceRows(this.allRows, this.find, matchVi);
    this.toneOf = (row) => (row.id === selected ? 'primary' : null);
    this.cdr.markForCheck();
  }

  /** Hàng lọc đổi (gõ tên / chọn loại): lọc ngay trên danh sách đã nạp, không gọi máy chủ. Tham số: `value` giá trị các ô lọc của bảng. */
  onFind(value: Record<string, unknown>): void {
    this.tableMinHeight ??= this.tableBox()?.nativeElement.offsetHeight ?? null;
    this.find = value;
    this.render();
  }

  /** Không có bản ghi theo `id` để nạp lại (bảng khoá `(HotelId, BindingCode)`): trả rỗng để `initFormWithDto` không gọi `getById` (sẽ ra 404). Trả về: Observable rỗng. */
  override detailApi(): Observable<any> {
    return EMPTY;
  }

  /** Hộp đang ĐỔI dịch vụ đã gán (khác GÁN dòng chưa gán): quyết định tiêu đề và nhãn nút Lưu. */
  get isChange(): boolean {
    return !!this.data?.dto?.isAssigned;
  }

  /** Tiêu đề hộp đã dịch: «Gán dịch vụ — [ý nghĩa]» hoặc «Đổi dịch vụ — [ý nghĩa]» (không nêu mã kỹ thuật). */
  get titleText(): string {
    const meaning = this.translate.instant(`hotel-service-binding.code.${this.bindingCode}.meaning`);
    return this.translate.instant(this.isChange ? 'hotel-service-binding.dialog.titleChange' : 'hotel-service-binding.dialog.titleAssign', { meaning });
  }

  /** Id dịch vụ đang chọn (null khi chưa chọn). */
  get selectedId(): number | null {
    return numOrNull(this.form.get('serviceId')?.value);
  }

  /** Vẽ bảng khi có dịch vụ để chọn (lọc không ra dòng nào vẫn giữ bảng và hàng lọc). */
  get showTable(): boolean {
    return this.allRows.length > 0;
  }

  /** Tên dịch vụ đang chọn khi hàng lọc làm khuất nó; '' khi đang thấy hoặc chưa chọn — người dùng không lưu nhầm thứ không nhìn thấy. */
  get hiddenSelectedName(): string {
    const id = this.selectedId;
    if (id === null || this.choices.some((r) => r.id === id)) return '';
    return this.allRows.find((r) => r.id === id)?.name ?? '';
  }

  /** Gán mà không có dịch vụ nào đủ điều kiện ⇒ g-note kèm điều kiện (R-02-12-10). */
  get showNoEligible(): boolean {
    return this.eligibleLoaded && !this.loadFailed && !this.isChange && this.initialCount === 0;
  }

  /** Đổi mà không có dịch vụ nào khác dịch vụ đang gán ⇒ nói thẳng, để người dùng khỏi đi tìm. */
  get showOnlyCurrent(): boolean {
    return this.eligibleLoaded && !this.loadFailed && this.isChange && !this.hasOther;
  }

  /**
   * Câu lỗi hiện dưới bảng chọn: lỗi MÁY CHỦ đã đặt lên ô `serviceId` (khoá `server`: SERVICE_NOT_ELIGIBLE · SERVICE_ALREADY_BOUND…) hoặc «bắt buộc» sau khi chọn / bấm Lưu;
   * '' khi hợp lệ. Lỗi máy chủ tự mất khi người dùng chọn lại dịch vụ (`onServicePicked` đặt lại giá trị).
   */
  get serviceError(): string {
    const ctrl = this.form.get('serviceId');
    const server = serverErrorText(ctrl);
    if (server) return server;
    return ctrl?.touched && ctrl.errors?.['required'] ? this.translate.instant('validate.required') : '';
  }

  /** Người dùng chọn một dịch vụ (nút radio hoặc bấm dòng): ghi Id vào ô `serviceId` + đánh dấu đã sửa / đã chạm; lỗi máy chủ cũ tự mất. Hộp đã khoá ⇒ bỏ qua. Tham số: `value` Id dịch vụ. */
  onServicePicked(value: unknown): void {
    const ctrl = this.form.get('serviceId');
    if (!ctrl || this.hotelChanged) return;
    const id = numOrNull(value);
    if (id === null || id <= 0) return;
    ctrl.setValue(id);
    ctrl.markAsDirty();
    ctrl.markAsTouched();
    this.render();
  }

  /**
   * Móc của luồng lưu của `g-dialog-footer` (`[jumpToInvalid]`): bấm Lưu khi form còn ô lỗi ⇒ lõi `markAllAsTouched()`, gọi móc này, CHỜ MỘT KHUNG HÌNH rồi mới tìm ô `.ng-invalid` đầu tiên. Bảng chọn không gắn control nên không có ô
   * để nhảy tới — móc ép vẽ lại NGAY để câu «bắt buộc» và viền lỗi của bảng hiện ra. Tác dụng phụ: `detectChanges()` của hộp.
   */
  beforeFocusInvalid(): void {
    this.cdr.detectChanges();
  }

  /**
   * Lưu CHUẨN của hộp (ghi đè saveApi của base): form hợp lệ ⇒ POST /SaveBinding (Gán và Đổi dùng MỘT lệnh). Thân dựng bằng `buildSavePayload` (`bindingCode` của dòng, `serviceId` đã chọn). Trả về Promise phong bì
   * để footer toast + đóng (lỗi mang `field` ⇒ footer đặt lỗi lên đúng ô, không toast, giữ hộp). Tác dụng phụ: gọi SaveBinding (quyền Edit); chọn lại chính dịch vụ đang gán ⇒ máy chủ không đổi gì, không nhật ký.
   */
  // ── ĐỔI KHÁCH SẠN KHI HỘP ĐANG MỞ (khuôn floor-edit — lessons #25) ──────────────

  /** Đơn vị của vai trò LÚC MỞ hộp — máy chủ suy khách sạn từ đơn vị (A-83), nên đơn vị đổi = khách sạn đổi. */
  private readonly openedDepartment = this.roleContext.currentDepartment;

  /**
   * Khách sạn đã đổi sau khi mở hộp ⇒ hộp KHOÁ (A-145): nút chọn `[disabled]`, bấm dòng không tác dụng, nút «Thử lại» ẩn (không gọi SearchEligibleServices với khách sạn cũ — tránh 403 ⇒ /error + sự kiện bảo mật giả),
   * footer `[readonly]` (chỉ còn Đóng), g-note `hotel-service-binding.hotelChanged`; KHÔNG gửi SaveBinding. Người dùng đóng hộp rồi mở lại từ danh sách.
   */
  hotelChanged = false;

  /**
   * Ngữ cảnh đổi khi hộp đang mở (lõi gọi): CHỈ khi khách sạn THẬT SỰ đổi (`dialogShouldLock` — sự kiện `account`, đơn vị khác lúc mở) ⇒ khoá hộp MỘT lần + báo; làm mới tài khoản cùng đơn vị / sự kiện khác ⇒ bỏ qua.
   * Tham số: `change` sự kiện ngữ cảnh. Tác dụng phụ: bật `hotelChanged`, toast cảnh báo, vẽ lại hộp.
   */
  protected override onContextChanged(change: ContextChange): void {
    if (!dialogShouldLock(change.kind, this.hotelChanged, this.openedDepartment, this.roleContext.currentDepartment)) return;
    this.hotelChanged = true;
    this.gSnack.warn({ title: this.translate.instant('hotel-service-binding.hotelChanged') });
    this.cdr.markForCheck();
  }

  /**
   * Lưu (Gán / Đổi): form hợp lệ ⇒ SaveBinding kèm `expectedServiceId` = dịch vụ ĐANG THẤY ở dòng lúc mở hộp (null = «Chưa gán» — A-142, decisions #5). Khách sạn đã đổi ⇒ chặn, KHÔNG gửi.
   * Máy chủ báo ERR-STATE (người khác vừa Gán / Đổi / Bỏ gán) ⇒ toast câu của máy chủ, ĐÓNG hộp (màn nạp lại bảng sáu dòng), trả null (không đặt lỗi dưới ô). Tác dụng phụ: POST SaveBinding.
   */
  override saveApi = (isEdit: boolean): any => {
    if (this.hotelChanged || !sameHotel(this.openedDepartment, this.roleContext.currentDepartment)) return this.errorResult(this.translate.instant('hotel-service-binding.hotelChanged'));   // lessons #25
    if (!this.form?.valid) return this.errorResult(this.translate.instant('validate.format'));
    const raw = this.form.getRawValue();
    return firstValueFrom(this.service.saveBinding(buildSavePayload(this.bindingCode, raw.serviceId, expectedServiceIdOf(this.data?.dto))))
      .then((res) => {
        const m = this.responseAdapter.mutation(res);
        if (!isStaleBindingReply(m)) return res;
        this.gSnack.warn({ title: m.message ?? '' });
        this.close();
        return null;
      });
  };
}
