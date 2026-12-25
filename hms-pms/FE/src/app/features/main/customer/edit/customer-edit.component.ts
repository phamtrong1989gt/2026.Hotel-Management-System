// edit/customer-edit.component.ts — M2 «Hộp khách thêm / sửa / chỉ đọc» (screens.yaml CustomerForm, form-dialog dual, dialog-lg; F-03-03 R-03-03-6…39) + M4 xác nhận xoá (hộp chuẩn của chân hộp) + mở M3 cảnh báo trùng.
// 13 ô, hai nhóm luôn hiện: Thông tin cá nhân · Tuỳ chọn khác ( ô tick đồng ý nhận thông báo chỉ khi Thêm, mặc định không tick — R-03-03-28).
// Hộp Thêm điền sẵn Giới tính «Khác» và Quốc tịch Việt Nam (dev 2026-12-10). Ghi chú dưới ô dùng chế độ `float` để form không nhảy khi gõ.
// Hạng khách (danh mục theo khách sạn — A-97): nạp qua SearchGuestClasses theo khách sạn của HỒ SƠ; ô chọn chỉ có hạng đang Sử dụng + hạng đang gắn (R-03-03-16); nạp lại khi `account` / «Tải lại tất cả».
//   • Loại giấy tờ khoá khi số trống, xoá hết số ⇒ tự xoá loại; có số ⇒ bắt buộc (R-03-03-22/23). Số chuẩn hoá khi rời ô (R-03-03-19).
//   • CẢNH BÁO MỀM do FE tính, không khoá Lưu: mẫu số giấy tờ (R-03-03-21), số chữ số điện thoại (R-03-03-11), email cũ sai dạng (R-03-03-15). KHÔNG gợi ý đầu số dưới ô (R-03-03-13 — dev bỏ 2026-12-10).
//   • LƯU hai bước (R-03-03-25/26/31): gửi chưa xác nhận → `field = ConfirmWarnings` → FindDuplicates → M3 → «Vẫn tạo mới» / «Vẫn lưu» gửi lại; «Dùng hồ sơ này» đóng cả hộp và lọc danh sách (UI-03-03-6).
//   • Thêm mà kênh đồng ý chưa ghi được ⇒ hộp thông báo chỉ nút Đóng nêu câu của máy chủ (R-03-03-29, UI-03-03-7).
//   • XOÁ: móc `[beforeDelete]` đếm CountReferences > 0 ⇒ toast chặn, giữ hộp; = 0 ⇒ hộp xác nhận chuẩn (R-03-03-36/39).
//   • CHỈ XEM (UI-03-03-4): khách sạn khác / ẩn danh / đã gộp / màn đang khoá / nạp lỗi ⇒ khoá mọi ô, chỉ nút Đóng.
// Mốc đồng thời: `expectedUpdatedDate` = `editStamp(data.dto)` (`updatedDate`, chưa sửa lần nào thì `createdDate`) NGUYÊN CHUỖI, đọc LÚC GỬI (R-03-03-32; A-142 — `features/shared/catalog-edit-stamp.util`);
// ERR-STATE (`isStaleReply`) ⇒ báo + nạp lại bản mới nhất, giữ hộp. Đổi khách sạn khi hộp đang mở (lessons #25) ⇒ `hotelChanged`: không Lưu / Xoá / mở Đồng ý nữa. KHÔNG ghi dữ liệu cá nhân vào console / storage / URL.
// Trùng «giấy tờ + quốc tịch» CHẶN cả khi Sửa (A-142): M3 ẩn «Vẫn lưu» khi có dòng chặn.
// ⚠️ ngOnInit KHÔNG `override` (base dialog không khai ngOnInit — noImplicitOverride).

import { ChangeDetectionStrategy, Component, DestroyRef, Inject, Injector, OnInit, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { AbstractControl, ValidationErrors, Validators } from '@angular/forms';
import { Observable, firstValueFrom, tap } from 'rxjs';
import { notBlank } from '@core/utils/field-validators.util';
import { SelectableOptionsMemo } from '@core/utils/selectable-options-memo.util';
import { ApiResponseData } from '@core/models/app.model';
import type { ContextChange } from '@core/services/role-context.service';
import { SharedModule } from '@ui/shared.module';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { ConfirmationDialogComponent } from '@ui/dialogs/confirmation/confirmation.component';
import { createCountConfirm } from '@ui/dialogs/count-confirm/count-confirm.factory';
import { DeleteGateResult } from '@ui/dialogs/dialog-footer/dialog-footer.component';
import { CUSTOMER_CATEGORY, CUSTOMER_DEFAULT_SEX, CUSTOMER_MAX_LENGTH, CustomerCommand, CustomerDTO, CustomerDuplicate, CustomerGuestClassOption } from '../customer.model';
import { CustomerService } from '../customer.service';
import {
  CustomerRecordLock, DuplicateChoice, buildDuplicateQuery, buildWritePayload, cardWarningKey, categoryNameOf, createGuestClassLoader, duplicateChoiceOf, duplicateRowsOf, emailRuleBroken, existingSearchOf, guestClassOptionsOf, hasBlockingRow,
  hasFailedConsent, idTypeState, isBirthdayBroken, isDuplicateWarning, lengthError, normalizeCard, normalizeFullName, phoneWarningCount, positiveIntOrNull, recordLock,
  reloadsGuestClasses, saveWithDuplicateGate, showsOldEmailWarning, textOrNull, todayVietnamText, toLocalDate,
} from '../customer.util';
import { CustomerDuplicateComponent } from '../duplicate/customer-duplicate.component';
import { CustomerConsentComponent } from '../consent/customer-consent.component';
import { editStamp, isStaleReply, sameHotel } from '../../../shared/catalog-edit-stamp.util';
import { defaultNationalityId } from '../../reservation/reservation.satellite.util';

/** Dữ liệu mở hộp khách do màn danh sách truyền. */
export interface CustomerEditDialogData {
  command: CustomerCommand;
  dto: CustomerDTO;
  roleKey: any;
  modulePrefix: string;
  moduleName: string;
  tableColumnSettingKey: string;
  historyObjectNames?: string[];
  /** Khách sạn của dòng đang hiện trên lưới (null = khách sạn của vai trò). */
  viewedHotelId?: number | null;
  /** Khách sạn của vai trò lúc mở hộp (chỉ dùng cho `hotelId` của lệnh Thêm khi lưới đang hiện khách sạn của vai trò). */
  currentHotelId?: number | null;
  /** Màn danh sách / dòng đang khoá ghi lúc mở. */
  screenLocked?: boolean;
}

/** Trạng thái nạp hồ sơ mới nhất: hộp Thêm · đang nạp · xong · lỗi (lỗi ⇒ khoá ghi). */
type CustomerDetailState = 'new' | 'loading' | 'ready' | 'failed';

@Component({
  selector: 'app-customer-edit',
  templateUrl: './customer-edit.component.html',
  imports: [SharedModule],
  providers: [CustomerService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class CustomerEditComponent
  extends BaseDialogModuleComponent<CustomerDTO, CustomerCommand, CustomerService>
  implements OnInit {

  override modulePrefix = 'customer';

  /** Hộp Sửa gọi GetById ⇒ đổ dto MỘT lần, im lặng, thân hộp giữ chỗ tới lúc đó (form-dialog.md T2 — không nháy). */
  protected override readonly patchDtoOnce = true;

  /** Khoá danh mục dùng ở mẫu. */
  readonly category = CUSTOMER_CATEGORY;

  /** URL ô chọn Nhân viên chăm sóc. */
  careStaffApiUrl = '';

  /** Đang sửa (hoặc xem) hồ sơ đã có — chốt lúc mở hộp. */
  isEditing = false;

  /** Trạng thái nạp hồ sơ mới nhất. */
  detailState: CustomerDetailState = 'new';

  /** Đơn vị của vai trò LÚC MỞ hộp — máy chủ suy khách sạn từ đơn vị (A-83), nên đơn vị đổi = khách sạn đổi (lessons #25). */
  private readonly openedDepartment = this.roleContext.currentDepartment;

  /** Khách sạn đã đổi sau khi mở hộp ⇒ KHÔNG gửi lệnh ghi / xoá nào nữa (hồ sơ thuộc khách sạn cũ); người dùng đóng hộp rồi mở lại từ danh sách. */
  hotelChanged = false;

  /** Phong bì lỗi «khách sạn đã đổi» cho chân hộp (toast, giữ hộp, không ghi). */
  private hotelChangedResult(): { status: boolean; message: string } {
    return this.errorResult(this.translate.instant('customer.hotelChanged'));
  }

  private readonly destroyRef = inject(DestroyRef);
  /** «Đếm trước rồi xác nhận» của lõi (recipe fe-patterns §B24). */
  private readonly refConfirm = createCountConfirm();
  private readonly nationalityMemo = new SelectableOptionsMemo<{ id: number; status?: boolean; name?: string }>();
  private readonly guestClassMemo = new SelectableOptionsMemo<CustomerGuestClassOption>();

  /** Hạng khách của khách sạn của HỒ SƠ (danh mục theo khách sạn — A-97), nạp qua SearchGuestClasses. */
  private guestClasses: CustomerGuestClassOption[] = [];

  /** Không tải được danh sách hạng khách ⇒ ghi chú dưới ô (giá trị đang gắn giữ nguyên). */
  guestClassLoadFailed = false;

  /** Nạp `guestClasses`, chỉ nhận kết quả của lượt mới nhất. */
  private readonly guestClassLoader = createGuestClassLoader(
    (hotelId, done) => this.service.searchGuestClasses(hotelId).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (res) => done(this.responseAdapter.mutation(res).ok ? guestClassOptionsOf(this.responseAdapter.payload<unknown>(res)) : null),
      error: () => done(null),
    }),
    (options, failed) => { this.guestClasses = options; this.guestClassLoadFailed = failed; this.cdr.markForCheck(); },
  );

  /** Dựng hộp: gắn service + dialogRef và khai form (ô + validator khớp `CustomerInputCommand`). */
  constructor(
    dialogRef: MatDialogRef<CustomerEditComponent>,
    @Inject(MAT_DIALOG_DATA)
    public override data: CustomerEditDialogData,
    injector: Injector,
  ) {
    super(injector, CustomerService, dialogRef);   // TOKEN lớp service (base tự injector.get)
    this.form = this.fb.group({
      id: [0],
      fullName: [null, [Validators.required, notBlank, (c: AbstractControl) => lengthError(normalizeFullName(c.value), CUSTOMER_MAX_LENGTH.fullName)]],   // R-03-03-6
      sex: [null, [Validators.required]],                                                                                   // R-03-03-7
      nationalityId: [null, [Validators.required]],                                                                         // R-03-03-8
      birthday: [null, [(c: AbstractControl) => this.birthdayRule(c)]],                                                     // R-03-03-10
      identificationType: [null],                                                                                           // R-03-03-22 (bắt buộc khi có số)
      identificationCard: [null, [(c: AbstractControl) => lengthError(normalizeCard(c.value), CUSTOMER_MAX_LENGTH.identificationCard)]],   // R-03-03-9/19
      phone: [null, [Validators.maxLength(CUSTOMER_MAX_LENGTH.phone)]],                                                     // R-03-03-11: chỉ chặn độ dài
      email: [null, [Validators.maxLength(CUSTOMER_MAX_LENGTH.email), (c: AbstractControl) => this.emailShape(c)]],         // R-03-03-14/15
      address: [null, [Validators.maxLength(CUSTOMER_MAX_LENGTH.address)]],
      guestClassId: [null],
      careStaffId: [null],
      note: [null, [Validators.maxLength(CUSTOMER_MAX_LENGTH.note)]],
      allowNotification: [false],                                                                                           // R-03-03-28: mặc định không tick
    });
  }

  /** Nối ô số giấy tờ → ô loại, nạp bản MỚI NHẤT (GetById — base) rồi áp khoá chỉ xem. */
  ngOnInit() {
    this.careStaffApiUrl = this.service.careStaffSearchUrl;
    this.isEditing = positiveIntOrNull(this.data.dto?.id) !== null;
    this.detailState = this.isEditing ? 'loading' : 'new';
    this.form.get('identificationCard')!.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.syncIdType());
    this.loadGuestClasses();
    this.loadDetail();
    this.applyCreateDefaults();
  }

  /** Hộp THÊM: điền sẵn Giới tính «Khác» và Quốc tịch Việt Nam — chỉ vào ô còn trống, không làm form «đã sửa». */
  private applyCreateDefaults(): void {
    if (this.isEditing) return;
    const sex = this.form.get('sex');
    if (sex && (sex.value === null || sex.value === undefined)) sex.setValue(CUSTOMER_DEFAULT_SEX);
    const nationality = this.form.get('nationalityId');
    const vietnam = defaultNationalityId(this.categoryData?.[CUSTOMER_CATEGORY.nationality]);
    if (nationality && !nationality.value && vietnam !== null) nationality.setValue(vietnam);
  }

  /** Móc của chân hộp sau «Lưu và thêm mới»: điền lại giá trị sẵn. */
  afterResetForNext(): void {
    this.applyCreateDefaults();
    this.cdr.markForCheck();
  }

  /** Nạp hạng khách của khách sạn của HỒ SƠ (hộp Thêm: khách sạn của vai trò; hồ sơ của khách sạn khác: đọc chéo chỉ đọc — R-03-03-16). */
  private loadGuestClasses(): void {
    this.guestClassLoader.load(this.isEditing ? positiveIntOrNull(this.data.dto?.hotelId) : null);
  }

  /** Ngữ cảnh đổi khi hộp đang mở: `account` hoặc «Tải lại tất cả» ⇒ nạp lại hạng khách (không nằm trong categoryData nên lớp nền không tự thay); giá trị đang chọn giữ nguyên, máy chủ kiểm lại khi lưu. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account' && !sameHotel(this.openedDepartment, this.roleContext.currentDepartment)) this.hotelChanged = true;
    if (!reloadsGuestClasses(change)) return;
    this.guestClassLoader.reset();
    this.loadGuestClasses();
  }

  /**
   * Nạp (hoặc nạp lại) hồ sơ: `patchDtoOnce` ⇒ lớp nền CHỜ chi tiết (`detailApi`) rồi đổ MỘT lần, không nháy (form-dialog.md T2, T5; dev 2026-12-24 chốt review UX S6); hộp Thêm chỉ dựng ô.
   * Việc phụ thuộc giá trị (khoá ô theo hồ sơ + dựng lại `controlOptions`) ở `afterDtoApplied()`. Lần gọi sau cùng của hàm này lo hộp Thêm (không có dto ⇒ lớp nền không gọi `afterDtoApplied`).
   */
  private loadDetail(): void {
    this.initFormWithDto(
      () => { },
      undefined,
      CustomerCommand,
    );
    if (!this.data.dto) this.applyViewLock();
  }

  /** Đổ dto cuối xong (chi tiết về / lỗi / bị từ chối): khoá hoặc mở ô theo hồ sơ MỘT lần, rồi dựng lại `controlOptions` (móc của lớp nền — thay cho lastCallback). */
  protected override afterDtoApplied(): void {
    this.applyViewLock();
  }

  /** Nút «Thử lại» khi nạp hồ sơ lỗi. */
  retryLoad(): void {
    this.detailState = 'loading';
    this.guestClassLoader.reset();
    this.loadGuestClasses();
    this.loadDetail();
  }

  /**
   * GetById kèm khách sạn của BẢN GHI (đọc chéo chỉ đọc cần `hotelId` — R-03-03-4); theo dõi kết quả để khoá ghi khi không nạp được.
   */
  override detailApi(): Observable<any> {
    const hotelId = positiveIntOrNull(this.data.dto?.hotelId);
    return this.service.getById(this.data.dto.id, hotelId === null ? undefined : { hotelId }).pipe(tap({
      next: (rs: ApiResponseData<CustomerDTO>) => { this.detailState = this.responseAdapter.mutation(rs).ok ? 'ready' : 'failed'; },
      error: () => { this.detailState = 'failed'; this.applyViewLock(); },
    }));
  }

  /** Móc của lớp nền sau mỗi lần đổ DTO vào form: ô Ngày sinh nhận `Date` đúng ngày máy chủ trả. */
  afterSetFormFromDto(): void {
    const control = this.form.get('birthday');
    if (typeof control?.value === 'string') control.setValue(toLocalDate(control.value), { emitEvent: false });   // MỘT lần đổ, không phát valueChanges (T5)
  }

  // ── CHỈ XEM (UI-03-03-4) ────────────────────────────────────────────────────

  /** Lý do khoá của hồ sơ ('' = sửa được). Hộp Thêm không khoá (màn đã chặn mở khi chỉ đọc). */
  get lockKey(): CustomerRecordLock {
    return this.isEditing ? recordLock(this.data.dto, this.data.screenLocked === true) : '';
  }

  /** TRUE ⇒ mọi ô khoá, ẩn Lưu và Xoá: hồ sơ bị khoá, hoặc chưa nạp được bản mới nhất. */
  get isViewOnly(): boolean {
    return this.isEditing && (this.lockKey !== '' || this.detailState !== 'ready');
  }

  /**
   * Chân hộp CHỈ-XEM (ẩn Xoá / Lưu / Lưu & đóng): hồ sơ bị khoá hoặc nạp lỗi — KHÔNG tính lúc đang nạp: lúc đó chân hộp vẫn VẼ đủ nút ở trạng thái khoá (lõi phủ «Loading» + khoá Lưu theo
   * `isProcess.initData`), để nạp xong không ẩn rồi nhảy nút (form-dialog.md T4; dev 2026-12-24 chốt review UX S6). Mọi chỗ chặn GHI vẫn dùng `isViewOnly` (đang nạp ⇒ chưa ghi được).
   */
  get isFooterReadonly(): boolean {
    return this.isEditing && (this.lockKey !== '' || this.detailState === 'failed');
  }

  /** Khoá / mở mọi ô theo lý do hiện tại rồi áp luật ô Loại giấy tờ và dựng lại `controlOptions` (ct-field đọc trạng thái khoá từ ảnh chụp đó). */
  private applyViewLock(): void {
    if (this.isEditing && (this.lockKey !== '' || this.detailState === 'failed')) this.form.disable({ emitEvent: false });
    else this.form.enable({ emitEvent: false });
    this.syncIdType();
    this.controlOptions = this.appCommon.getAllControlOptions(this.form, this.modulePrefix);
    this.cdr.markForCheck();
  }

  // ── GIẤY TỜ ─────────────────────────────────────────────────────────────────

  /** Ô Loại theo ô Số (R-03-03-22/23): số trống ⇒ xoá loại và khoá; có số ⇒ mở và bắt buộc. Hồ sơ bị khoá: giữ nguyên giá trị đang hiện (hồ sơ ẩn danh còn loại mà không còn số). */
  private syncIdType(): void {
    const control = this.form.get('identificationType');
    const card = this.form.get('identificationCard');
    if (!control || !card || card.disabled || this.lockKey !== '') return;
    const state = idTypeState(card.value);
    if (state.clear && control.value !== null) control.setValue(null, { emitEvent: false });
    // Trạng thái đã đúng (đang gõ tiếp số) ⇒ không dựng lại ô.
    if (state.enabled === control.enabled && state.enabled === control.hasValidator(Validators.required)) return;
    if (state.enabled) control.addValidators(Validators.required);
    else control.removeValidators(Validators.required);
    if (state.enabled) control.enable({ emitEvent: false });
    else control.disable({ emitEvent: false });
    control.updateValueAndValidity({ emitEvent: false });
    this.updateControlOptionsValueByName('identificationType');   // dấu * và trạng thái khoá đọc từ ảnh chụp controlOptions
  }

  /** Rời ô Số giấy tờ ⇒ hiện số đã chuẩn hoá (R-03-03-19, UI M2). */
  onCardBlur(): void {
    const control = this.form.get('identificationCard');
    if (!control || control.disabled) return;
    const normalized = normalizeCard(control.value);
    if (normalized !== control.value) control.setValue(normalized);
  }

  /** Câu «Hãy chọn loại giấy tờ» dưới ô Loại khi có số mà chưa chọn loại ('' = không hiện). */
  get idTypeNote(): string {
    const control = this.form.get('identificationType');
    return control?.enabled && (control.value === null || control.value === '') ? this.translate.instant('customer.idTypeRequired') : '';
  }

  /** Cảnh báo mềm dưới ô Số theo loại đã chọn (R-03-03-21); hộp chỉ xem không cảnh báo. */
  get cardNote(): string {
    if (this.isViewOnly) return '';
    const raw = this.form.getRawValue();
    const key = cardWarningKey(raw.identificationType, raw.identificationCard);
    return key === null ? '' : this.translate.instant(key, { type: categoryNameOf(this.categoryData?.[CUSTOMER_CATEGORY.identificationType], raw.identificationType) });
  }

  // ── LIÊN HỆ ─────────────────────────────────────────────────────────────────

  /** Cảnh báo mềm số chữ số điện thoại (R-03-03-11); '' = không cảnh báo. */
  get phoneWarning(): string {
    if (this.isViewOnly) return '';
    const n = phoneWarningCount(this.form.get('phone')?.value);
    return n === null ? '' : this.translate.instant('customer.warn.phoneDigits', { n });
  }

  /** Validator email: luật của lõi, miễn khi giữ nguyên email đang lưu (R-03-03-14/15). */
  private emailShape(control: AbstractControl): ValidationErrors | null {
    return emailRuleBroken(control.value, this.data?.dto?.email) ? { customerEmail: { messageKey: 'customer.emailInvalid' } } : null;
  }

  /** «Email cũ sai dạng, hãy sửa hoặc xoá» khi chưa đổi email đang lưu sai dạng. */
  get emailNote(): string {
    const dto = this.data?.dto;
    return !this.isViewOnly && showsOldEmailWarning(dto?.emailInvalid, dto?.email, this.form.get('email')?.value) ? 'customer.warn.oldEmail' : '';
  }

  /** Validator ngày sinh: không trước 1900-01-01, không sau hôm nay theo giờ UTC+7 (R-03-03-10). */
  private birthdayRule(control: AbstractControl): ValidationErrors | null {
    return isBirthdayBroken(control.value, todayVietnamText()) ? { customerBirthday: { messageKey: 'customer.birthdayInvalid' } } : null;
  }

  // ── DANH MỤC ────────────────────────────────────────────────────────────────

  /** Quốc tịch của ô chọn: đang Sử dụng + quốc tịch đang gắn (R-03-03-8). */
  get nationalityOptions() {
    return this.nationalityMemo.get(this.categoryData?.[CUSTOMER_CATEGORY.nationality], positiveIntOrNull(this.data?.dto?.nationalityId));
  }

  /**
   * Hạng khách của ô chọn: đang Sử dụng + hạng đang gắn (R-03-03-16). Danh sách chưa về (hoặc nạp lỗi) mà hồ sơ đã có hạng ⇒ ô giữ chỗ BẰNG ĐÚNG hạng đang gắn (id + tên của dòng) — ô luôn có mặt,
   * cùng cỡ, hiện tên ngay, không trống rồi nhảy chữ khi danh sách về (form-dialog.md T4; dev 2026-12-24 chốt review UX S6).
   */
  get guestClassOptions(): CustomerGuestClassOption[] {
    const dto = this.data?.dto;
    const current = positiveIntOrNull(dto?.guestClassId);
    if (this.guestClasses.length === 0 && current !== null && textOrNull(dto?.guestClassName) !== null) return this.guestClassHolder(current, String(dto?.guestClassName));
    return this.guestClassMemo.get(this.guestClasses, current);
  }

  /** Mảng giữ chỗ MỘT mục (cùng tham chiếu khi hạng + tên không đổi — `[dataSource]` đọc mỗi vòng kiểm tra). */
  private guestClassHolder(id: number, name: string): CustomerGuestClassOption[] {
    const kept = this.guestClassHolderMemo;
    if (kept && kept[0].id === id && kept[0].name === name) return kept;
    this.guestClassHolderMemo = [{ id, code: '', name, isHighlighted: false, status: true }];
    return this.guestClassHolderMemo;
  }
  private guestClassHolderMemo: CustomerGuestClassOption[] | null = null;

  /** Tên nhân viên chăm sóc đang gắn (ô chọn qua API chưa có danh sách ban đầu); đã đổi người ⇒ null. */
  get selectedCareStaffName(): string | null {
    const dto = this.data?.dto;
    return dto && dto.careStaffId === this.form.get('careStaffId')?.value ? textOrNull(dto.careStaffName) : null;
  }

  /** Số ký tự đã nhập của ô Ghi chú (bộ đếm). */
  get noteLength(): number {
    const value = this.form.get('note')?.value;
    return typeof value === 'string' ? value.length : 0;
  }

  readonly noteMax = CUSTOMER_MAX_LENGTH.note;

  // ── ĐẦU HỘP: Lịch sử + Đồng ý nhận thông báo ────────────────────────────────

  /**
   * Nút đầu hộp: thêm «Đồng ý nhận thông báo» (mở chồng, không đóng hộp sửa — F-03-04) trước «Lịch sử». Hồ sơ khoá / nạp lỗi (`isFooterReadonly`) ⇒ ẩn; ĐANG NẠP ⇒ nút vẫn hiện nhưng KHOÁ
   * (giữ chỗ — nạp xong nút mở khoá, không nhảy chỗ của «Lịch sử»; R12-B, dev 2026-12-24); `openConsent` cũng chặn khi chưa nạp xong.
   */
  override get dialogHeaderActions() {
    const base = super.dialogHeaderActions;
    if (!this.isEditing || this.isFooterReadonly) return base;
    return [
      { icon: 'notifications', label: this.translate.instant('customer.rowConsent'), role: this.data.roleKey?.Index, disabled: this.isViewOnly, click: () => this.openConsent() },
      ...base,
    ];
  }

  /** Mở hộp «Đồng ý nhận thông báo» chồng lên hộp khách (`dialog-md`). */
  openConsent(): void {
    if (this.isViewOnly) return;
    if (this.hotelChanged) { this.gSnack.warn({ title: this.hotelChangedResult().message }); return; }
    this.openEditDialog(CustomerConsentComponent, this.data.dto, 'dialog-md', () => { }, { viewedHotelId: this.data.viewedHotelId ?? null });
  }

  // ── LƯU (CreateCustomer / Edit) + M3 ────────────────────────────────────────

  /**
   * Lưu CHUẨN của hộp: form hợp lệ và được ghi ⇒ `saveCustomer`. Trả về Promise phong bì để chân hộp toast + đóng (lỗi mang `field` được đặt lên đúng ô),
   * hoặc `null` khi không ghi ở M3 — chân hộp không toast.
   */
  override saveApi = (isEdit: boolean): any => {
    if (this.hotelChanged) return this.hotelChangedResult();
    if (!this.form?.valid || this.isViewOnly) return this.errorResult(this.translate.instant('validate.format'));
    return this.saveCustomer(isEdit);
  };

  /**
   * Ghi qua cổng cảnh báo trùng. «Dùng hồ sơ này» ⇒ đóng hộp, không ghi, trả ô lọc cần điền cho danh sách. Mốc khoá lạc quan đọc từ `data.dto` LÚC GỬI (`editStamp`); khách sạn đổi trong lúc hộp M3 mở ⇒ không gửi;
   * Sửa bị ERR-STATE ⇒ báo + nạp lại bản mới nhất, trả null (giữ hộp). Tác dụng phụ: CreateCustomer / Edit, FindDuplicates, GetById khi ERR-STATE.
   */
  private async saveCustomer(isEdit: boolean): Promise<unknown> {
    const payload = buildWritePayload(this.form.getRawValue(), {
      isEdit, viewedHotelId: this.data.viewedHotelId ?? null, currentHotelId: this.data.currentHotelId ?? null, id: this.data.dto?.id, stamp: editStamp(this.data.dto),
    });
    const outcome = await saveWithDuplicateGate<any, CustomerDuplicate>({
      send: async (confirmWarnings) => {
        if (this.hotelChanged) return this.hotelChangedResult();   // khách sạn đổi trong lúc hỏi M3 ⇒ không gửi (lessons #25)
        const command = { ...payload, confirmWarnings };
        return firstValueFrom(isEdit ? this.service.edit(command) : this.service.create(command));
      },
      isWarning: (res) => isDuplicateWarning(this.responseAdapter.mutation(res)),
      findDuplicates: async () => {
        const res = await firstValueFrom(this.service.findDuplicates(buildDuplicateQuery(payload)));
        return this.responseAdapter.mutation(res).ok ? duplicateRowsOf<CustomerDuplicate>(this.responseAdapter.payload<unknown>(res)) : [];
      },
      ask: (rows) => this.askDuplicate(rows, isEdit),
    });
    if (outcome.kind === 'use-existing') this.close({ useExisting: existingSearchOf(outcome.row) });
    if (outcome.kind !== 'response') return null;
    if (isEdit && isStaleReply(this.responseAdapter.mutation(outcome.response))) return this.reloadAfterStale(outcome.response);
    return isEdit ? outcome.response : this.reportConsentFailure(outcome.response);
  }

  /**
   * ERR-STATE của khoá lạc quan (A-142, khuôn floor-edit): người khác đã sửa / ẩn danh / gộp hồ sơ sau lúc mở hộp ⇒ toast câu của máy chủ, NẠP LẠI bản mới nhất (GetById — mốc mới vào `data.dto`, form đổ lại)
   * và trả null (chân hộp không toast «đã lưu», không đóng). Tác dụng phụ: GET GetById.
   */
  private async reloadAfterStale(res: unknown): Promise<null> {
    this.gSnack.warn({ title: this.responseAdapter.mutation(res).message ?? '' });
    this.detailState = 'loading';
    await this.reloadDetailAfterCreate();
    this.applyViewLock();
    return null;
  }

  /** Thêm thành công nhưng có kênh đồng ý chưa ghi ⇒ hộp thông báo (chỉ nút Đóng) nêu câu của máy chủ; toast của chân hộp chỉ báo đã lưu (R-03-03-29). */
  private reportConsentFailure(response: any): unknown {
    const mutation = this.responseAdapter.mutation(response);
    if (!mutation.ok || !hasFailedConsent(this.responseAdapter.payload<unknown>(response))) return response;
    this.dialog.open(ConfirmationDialogComponent, {
      data: {
        title: this.translate.instant('customer.consentFailed.title'),
        message: mutation.message,
        variant: 'warn',
        hideCancel: true,
        okLabel: this.translate.instant('customer.close'),
      },
      panelClass: 'dialog-sm',
    });
    return { ...response, message: this.translate.instant('customer.saved') };
  }

  /** Mở M3 (`dialog-lg`, Esc / nền không đóng) và chờ lựa chọn; có dòng chặn thì không bao giờ nhận «Vẫn tạo mới». */
  private async askDuplicate(rows: CustomerDuplicate[], isEdit: boolean): Promise<DuplicateChoice<CustomerDuplicate>> {
    const ref = this.dialog.open(CustomerDuplicateComponent, { data: { rows, isEdit }, panelClass: 'dialog-lg', disableClose: true, autoFocus: false });
    return duplicateChoiceOf<CustomerDuplicate>(await firstValueFrom(ref.afterClosed()), hasBlockingRow(rows));   // dòng chặn: cả Thêm lẫn Sửa (A-142)
  }

  // ── XOÁ (M4) ────────────────────────────────────────────────────────────────

  /** Móc KIỂM TRƯỚC của chân hộp (`[beforeDelete]`): còn tham chiếu ⇒ chặn kèm «Không thể xoá vì đã có N bản ghi khác sử dụng»; không đếm được ⇒ chặn (R-03-03-36). */
  checkDelete = async (): Promise<DeleteGateResult> => {
    const id = positiveIntOrNull(this.data.dto?.id);
    if (id === null || this.isViewOnly) return { ok: false };
    if (this.hotelChanged) return { ok: false, message: this.hotelChangedResult().message };
    return this.refConfirm.deleteGate({ countApi: () => this.service.countReferences(id), blockedKey: 'customer.deleteBlocked' });
  };

  /** Xoá CHUẨN (`service.delete`) nhưng chặn khi khách sạn đã đổi trong lúc hộp xác nhận xoá đang mở — báo câu, nhả nút, không gửi (lessons #25). Tham số: `done` báo chân hộp kết quả. */
  override deleteApi = (done: (res: any) => void): void => {
    const id = positiveIntOrNull(this.data.dto?.id);
    if (this.hotelChanged || id === null) {
      if (this.hotelChanged) this.gSnack.warn({ title: this.hotelChangedResult().message });
      done(null);
      return;
    }
    this.service.delete(id).subscribe({ next: done, error: () => done(null) });
  };

  /** Câu hỏi của hộp xác nhận xoá chuẩn: «Xoá khách [Họ tên]?» + hậu quả. */
  get deleteConfirmMessage(): string {
    return this.translate.instant('customer.confirm.delete', { name: this.data?.dto?.fullName ?? '' });
  }
}
