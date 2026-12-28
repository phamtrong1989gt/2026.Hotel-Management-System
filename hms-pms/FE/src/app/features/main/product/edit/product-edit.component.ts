// edit/product-edit.component.ts — M2 «Hộp thêm / sửa sản phẩm» (screens.yaml ProductForm, form-dialog dual, dialog-lg, ba nhóm) + các hộp xác nhận (extraScreens ProductDeleteConfirm / ProductDeactivateConfirm).
// Gen bởi fe-developer (extends BaseDialogModuleComponent). UI/UX dev duyệt 2026-12-09 (đợt «dễ nhập», chỉ FE): ô hay nhập đứng đầu theo thứ tự gõ (Mã · Tên · Đơn vị · Giá · Giá nhập · cờ kho), ô ít dùng (Tồn tối thiểu / tối đa · Trạng thái) ở «Tuỳ chọn khác»; «Lưu và thêm mới» nhớ Đơn vị + Dịch vụ liên kết.
//   • GIÁ BÁN · GIÁ NHẬP · THEO DÕI TỒN KHO (R-02-11-7 / 9 / 16): hộp THÊM nhập (bắt buộc; cờ kho KHÔNG chọn sẵn — `ct-field radio` Có / Không bool THẬT, recipe §B25 mục 6; câu nhắc `requiredWithMessage`);
//     hộp SỬA ba ô CHỈ ĐỌC (disabled NGAY khi dựng form, §1f) + ghi chú «dùng nút Đổi giá, giá nhập và cờ kho ở dòng»; lệnh Sửa KHÔNG mang ba trường này. MÃ khoá khi Sửa (R-02-11-29).
//   • ĐƠN VỊ TÍNH theo khách sạn (A-97): danh sách nạp qua SearchUnits (không categoryData), chỉ đơn vị đang Sử dụng + đơn vị đang gắn; đổi vai trò / «Tải lại tất cả» ⇒ nạp lại (hộp Thêm bỏ đơn vị không còn trong danh sách mới); không tải được ⇒ ghi chú dưới ô.
//   • ĐƠN VỊ TÍNH khoá theo SỐ THAM CHIẾU (R-02-11-6, recipe §B25 mục 5): hộp Sửa khoá ngay, đếm CountReferences cùng lúc GetById: > 0 ⇒ giữ khoá + ghi chú «Đã có N bản ghi sử dụng…»; = 0 ⇒ mở;
//     không đếm được ⇒ giữ khoá (fail-closed — máy chủ vẫn kiểm). Máy chủ từ chối vì đơn vị (đua) ⇒ chép lại đơn vị gốc, đếm lại, khoá.
//   • DỊCH VỤ LIÊN KẾT (R-02-11-12 / 21, UI-02-11-2): TÌM PHÍA MÁY CHỦ — ô «Tìm dịch vụ» (không gửi lên máy chủ khi Lưu) gọi SearchServices theo từ khoá (BillType 1, đang Sử dụng, ≤ 50 mỗi lượt); ô chọn nhiều hiện kết quả
//     GỘP mọi mục đang chọn / đang liên kết (`ServiceChoicePicker` — không mất liên kết ngoài trang kết quả; dịch vụ đã ngừng còn hiện để bỏ chọn); cần ≥ 1.
//     Khách sạn chưa có dịch vụ chọn được ⇒ dải hướng dẫn + Lưu khoá (UI-02-11-2); không tải được danh sách ⇒ nút «Thử lại».
//   • NGỪNG SỬ DỤNG khi còn tham chiếu: hộp cảnh báo số theo từng bảng (recipe B24), từ chối ⇒ không ghi (R-02-11-20). XOÁ: `[beforeDelete]` đếm trước, còn tham chiếu ⇒ chặn, không hỏi (R-02-11-19).
//   • Lỗi MÁY CHỦ theo trường (trùng Mã / Tên, miền giá / ngưỡng tồn, dịch vụ không hợp lệ…): BE gắn `field` ⇒ `g-dialog-footer` đặt `{ server }` lên ô; ô tự hiện — KHÔNG `<mat-error>` tay.
// ⚠️ ngOnInit KHÔNG `override` (base dialog không khai ngOnInit — noImplicitOverride).

import { Component, OnInit, Inject, Injector, DestroyRef, inject, ChangeDetectionStrategy } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatDialogRef, MAT_DIALOG_DATA } from '@angular/material/dialog';
import { AbstractControl, ValidationErrors, Validators } from '@angular/forms';
import { debounceTime, distinctUntilChanged, firstValueFrom, map, tap } from 'rxjs';
import { notBlank, requiredWithMessage } from '@core/utils/field-validators.util';
import { formatMoneyVi } from '@core/utils/money.util';
import { SelectableOptionsMemo } from '@core/utils/selectable-options-memo.util';
import { SharedModule } from '@ui/shared.module';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { COUNT_UNAVAILABLE_KEY, readCountResponse } from '@ui/dialogs/count-confirm/count-confirm';
import { createCountConfirm } from '@ui/dialogs/count-confirm/count-confirm.factory';
import { DeleteGateResult } from '@ui/dialogs/dialog-footer/dialog-footer.component';
import type { ContextChange } from '@core/services/role-context.service';
import { UnitOption, createUnitOptionsLoader, reloadsUnitOptions, unitInOptions, unitOptionsOf } from '../../../shared/unit-options.util';
import { isStaleReply, sameHotel, withEditStamp } from '../../../shared/catalog-edit-stamp.util';
import {
  PRODUCT_CODE_MAX_LENGTH, PRODUCT_NAME_MAX_LENGTH, PRODUCT_SERVICE_SEARCH_DEBOUNCE_MS, ProductCommand, ProductDTO, ProductReferenceCountDTO, ProductServiceOptionDTO,
} from '../product.model';
import { deleteBlockedList } from '../product-references.util';
import { ServiceChoicePicker } from '../product-service-choices.util';
import { ProductService } from '../product.service';
import {
  buildCreatePayload, buildEditPayload, inventoryValidator, isDeactivating, isUnitRejection, maxNotBelowMinValidator, numOrNull, priceValidator, serviceIdsOf, trimmed,
} from '../product-payload.util';
import { openNote } from '../../../shared/open-usage.util';

/** Mục tĩnh của ô chọn Có / Không (id bool THẬT — recipe §B25 mục 6). */
interface BoolOption { id: boolean; name: string; }

/** Trạng thái khoá ô Đơn vị theo số tham chiếu. */
type UnitLockState = 'none' | 'loading' | 'locked' | 'unknown';

@Component({
  selector: 'app-product-edit',
  templateUrl: './product-edit.component.html',
  imports: [SharedModule],
  providers: [ProductService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class ProductEditComponent
  extends BaseDialogModuleComponent<ProductDTO, ProductCommand, ProductService>
  implements OnInit {

  override modulePrefix = 'product';

  /** Hộp Sửa gọi GetById ⇒ đổ dto MỘT lần khi chi tiết về, không nháy (form-dialog.md T2; dev 2026-12-24 chốt review UX S6); việc phụ thuộc giá trị ở `afterDtoApplied`. */
  protected override readonly patchDtoOnce = true;

  private readonly destroyRef = inject(DestroyRef);

  /** Bộ «đếm trước rồi xác nhận» dùng chung của lõi (recipe fe-patterns §B24). */
  private readonly refConfirm = createCountConfirm();

  /** Bộ nhớ lọc danh mục Đơn vị tính (bỏ mục Ngừng, GIỮ mục đang gán — R-02-11-5). */
  private readonly unitMemo = new SelectableOptionsMemo<UnitOption>();

  /** Đơn vị tính của khách sạn của vai trò (danh mục theo khách sạn — A-97), nạp qua SearchUnits. */
  private units: UnitOption[] = [];

  /** Không tải được danh sách đơn vị tính ⇒ ghi chú dưới ô (giá trị đang gắn giữ nguyên). */
  unitLoadFailed = false;

  /** Nạp `units`, chỉ nhận kết quả của lượt mới nhất; hộp Thêm bỏ đơn vị đang chọn khi nó không thuộc danh sách vừa nạp (đã đổi khách sạn). */
  private readonly unitLoader = createUnitOptionsLoader(
    (done) => this.service.searchUnits().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (res) => done(this.responseAdapter.mutation(res).ok ? unitOptionsOf(this.responseAdapter.payload<unknown>(res)) : null),
      error: () => done(null),
    }),
    (options, state) => {
      this.units = options;
      this.unitLoadFailed = state === 'failed';
      const control = this.form?.get('unitId');
      if (state === 'ready' && this.isCreate && control?.value != null && !unitInOptions(options, control.value)) control.setValue(null);
      this.cdr.markForCheck();
    },
  );

  /** Danh sách tĩnh của ô «Theo dõi tồn kho» (id là bool THẬT). */
  readonly yesNoOptions: BoolOption[];

  /** Lựa chọn đang hiện của ô «Dịch vụ liên kết» (đã gộp) — cùng một mảng cho tới lần dựng lại. */
  serviceOptions: ProductServiceOptionDTO[] = [];

  /** Tìm dịch vụ phía máy chủ theo từ khoá và gộp với mục đang chọn (R-02-11-12). */
  readonly picker = new ServiceChoicePicker(
    (key, done) => this.service.searchServices(key).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (res) => {
        const payload = this.responseAdapter.payload<unknown>(res);
        done(this.responseAdapter.mutation(res).ok && Array.isArray(payload) ? (payload as ProductServiceOptionDTO[]) : null);
      },
      error: () => done(null),   // lỗi HTTP: interceptor chung đã báo
    }),
    () => this.refreshServiceOptions(),
  );

  /** Trạng thái khoá ô Đơn vị + tổng số bản ghi đang dùng sản phẩm. */
  unitLock: UnitLockState = 'none';
  referenceTotal = 0;

  /** Dựng hộp Thêm / Sửa: gắn service + dialogRef vào base và khai form (ô + validator khớp model.yaml / command BE; Trạng thái bật sẵn, cờ kho bắt buộc chọn KHÔNG điền sẵn). */
  constructor(
    dialogRef: MatDialogRef<ProductEditComponent>,
    @Inject(MAT_DIALOG_DATA)
    public override data: { command: ProductCommand; dto: ProductDTO; roleKey: any; modulePrefix: string; moduleName: string; tableColumnSettingKey: string; historyObjectNames?: string[] },
    injector: Injector,
  ) {
    super(injector, ProductService, dialogRef);   // TOKEN lớp service (base tự injector.get) — KHÔNG truyền instance
    this.yesNoOptions = [
      { id: true, name: this.translate.instant('base.yes') },
      { id: false, name: this.translate.instant('base.no') },
    ];
    const editing = !!data?.dto;   // hộp SỬA: Giá · Giá nhập · cờ kho chỉ đọc; Đơn vị khoá cho tới khi đếm xong (disabled NGAY khi dựng form — `getAllControlOptions` chụp cờ lúc dựng, §1f)
    this.form = this.fb.group({
      id: [0],
      code: [null, [Validators.required, notBlank, Validators.maxLength(PRODUCT_CODE_MAX_LENGTH)]],                       // R-02-11-2
      name: [null, [Validators.required, notBlank, Validators.maxLength(PRODUCT_NAME_MAX_LENGTH)]],                       // R-02-11-2
      unitId: [{ value: null, disabled: editing }, [Validators.required]],                                                // R-02-11-5 / 6
      status: [true],                                                                                                    // R-02-11-15 · mặc định bật (Sử dụng)
      price: [{ value: null, disabled: editing }, [Validators.required, priceValidator]],                                 // R-02-11-7
      importPrice: [{ value: null, disabled: editing }, [Validators.required, priceValidator]],                           // R-02-11-7
      useWarehouse: [{ value: null, disabled: editing }, [Validators.required, requiredWithMessage('product.useWarehouseRequired')]], // R-02-11-9 · KHÔNG điền sẵn (false KHÔNG bị required coi là trống); nhóm radio hiện câu nhắc sau khi chạm / bấm Lưu
      minimumInventory: [null, [inventoryValidator('minimumInventory')]],                                                 // R-02-11-8
      maximumInventory: [null, [inventoryValidator('maximumInventory'), maxNotBelowMinValidator]],                        // R-02-11-8
      serviceIds: [[], [Validators.required, this.serviceAvailableValidator]],                                            // R-02-11-12 · cần ≥ 1
      serviceKey: [''],                                                                                                  // ô «Tìm dịch vụ» — KHÔNG gửi lên máy chủ khi Lưu
    });
    // Gõ ở ô «Tìm dịch vụ» ⇒ tìm phía máy chủ sau một nhịp ngừng gõ.
    this.form.get('serviceKey')?.valueChanges.pipe(map((v) => trimmed(v)), debounceTime(PRODUCT_SERVICE_SEARCH_DEBOUNCE_MS), distinctUntilChanged(), takeUntilDestroyed(this.destroyRef))
      .subscribe((key) => this.picker.search(key));
    // Tồn tối thiểu đổi ⇒ kiểm lại Tồn tối đa và đánh dấu đã chạm để câu «tối đa nhỏ hơn tối thiểu» hiện ngay (R-02-11-8).
    this.form.get('minimumInventory')?.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.revalidateMaximum());
  }

  /**
   * Khởi tạo form của hộp: nhờ base nạp form — có dto ⇒ gọi GetById (nạp lại bản MỚI NHẤT; base cập nhật `data.dto` rồi gọi `afterSetFormFromDto`); rồi tìm trang đầu dịch vụ chọn được và, khi Sửa,
   * đếm tham chiếu để quyết định khoá Đơn vị.
   */
  ngOnInit() {
    if (!this.isCreate) this.unitLock = 'loading';
    if (!this.isCreate) this.form.get('code')?.disable({ emitEvent: false });   // dev 2026-12-09: Mã không đổi được sau khi tạo (R-02-11-29; máy chủ từ chối CODE_IMMUTABLE) — khoá TRƯỚC initFormWithDto (controlOptions chụp `disabled` lúc dựng); vẫn nằm trong getRawValue() nên lệnh Sửa mang đủ Mã
    this.initFormWithDto(
      (form, data) => { },
      (form, rs, data) => { },
      ProductCommand,
    );
    this.unitLoader.load();
    this.picker.search('');
    if (!this.isCreate) this.loadReferenceLock();
  }

  // ── ĐỔI KHÁCH SẠN KHI HỘP ĐANG MỞ (A-140 C7 / A-142, lessons #25 — khuôn floor-edit) ──────────────

  /** Đơn vị của vai trò LÚC MỞ hộp — máy chủ suy khách sạn từ đơn vị (A-83), nên đơn vị đổi = khách sạn đổi. */
  private readonly openedDepartment = this.roleContext.currentDepartment;

  /** Khách sạn đã đổi sau khi mở hộp ⇒ KHÔNG gửi lệnh ghi / xoá nào nữa (bản ghi, đơn vị, dịch vụ đều của khách sạn cũ); người dùng đóng hộp rồi mở lại từ danh sách. */
  hotelChanged = false;

  /** Phong bì lỗi «khách sạn đã đổi» cho footer (toast, giữ hộp, không ghi). */
  private hotelChangedResult(): { status: boolean; message: string } {
    return this.errorResult(this.translate.instant('product.hotelChanged'));
  }

  /** Xoá CHUẨN (gọi Delete của dịch vụ HTTP) nhưng chặn khi khách sạn đã đổi trong lúc hộp xác nhận xoá đang mở — báo câu, nhả nút, không gửi. Tham số: `done` báo footer kết quả. */
  override deleteApi = (done: (res: any) => void): void => {
    if (this.hotelChanged) { this.gSnack.warn({ title: this.hotelChangedResult().message }); done(null); return; }
    this.service.delete(this.recordId).subscribe({ next: done, error: () => done(null) });
  };

  /**
   * Ngữ cảnh đổi khi hộp đang mở: đơn vị khác lúc mở ⇒ bật `hotelChanged` (chặn Lưu / Xoá); `account` hoặc «Tải lại tất cả» ⇒ nạp lại đơn vị tính
   * (không nằm trong categoryData nên lớp nền không tự thay); máy chủ kiểm lại khi lưu.
   */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account' && !sameHotel(this.openedDepartment, this.roleContext.currentDepartment)) this.hotelChanged = true;
    if (!reloadsUnitOptions(change)) return;
    this.unitLoader.reset();
    this.unitLoader.load();
  }

  /**
   * Móc của lớp nền, chạy MỘT lần sau lần đổ dto CUỐI (`patchDtoOnce` — dev 2026-12-24 chốt review UX S6; trước đây `afterSetFormFromDto` chạy HAI lần: dòng lưới rồi GetById): dựng lại lựa chọn dịch vụ theo liên kết ĐÃ LƯU
   * và kiểm lại Tồn tối đa (việc phụ thuộc giá trị — ô bị tắt `emitEvent` khi đổ nên không tự kiểm lại).
   */
  protected override afterDtoApplied(): void {
    this.refreshServiceOptions();
    this.form.get('maximumInventory')?.updateValueAndValidity({ emitEvent: false });
  }

  /**
   * Móc của lõi sau «Lưu và thêm mới» (chỉ Thêm): form về giá trị lúc mở rồi CHỌN LẠI Đơn vị và Dịch vụ liên kết vừa dùng (`keptForNext`) để nhập tiếp sản phẩm cùng nhóm; Mã · Tên · Giá · Giá nhập · cờ kho để trống
   * (cờ kho bắt buộc chọn, KHÔNG điền sẵn — R-02-11-9). Giá trị chọn lại không đánh dấu `dirty` ⇒ đóng hộp ngay không bị hỏi bỏ thay đổi. Rồi dựng lại lựa chọn dịch vụ theo form mới và kiểm lại Tồn tối đa (đúng như lúc nạp bản ghi).
   */
  afterResetForNext(): void {
    const { unitId, serviceIds } = this.keptForNext;
    if (this.isCreate && unitId !== null && unitInOptions(this.units, unitId)) this.setQuietly('unitId', unitId);
    if (this.isCreate && serviceIds.length > 0) this.setQuietly('serviceIds', serviceIds);
    this.refreshServiceOptions();
    this.form.get('maximumInventory')?.updateValueAndValidity({ emitEvent: false });
  }

  /** Đơn vị và Dịch vụ liên kết của lần Lưu vừa rồi, để chọn lại khi «Lưu và thêm mới» (chỉ nhớ lúc Lưu thành công hợp lệ). */
  private keptForNext: { unitId: number | null; serviceIds: number[] } = { unitId: null, serviceIds: [] };

  /** Đặt giá trị một ô khi MÁY điền (không phải người dùng): không phát sự kiện, không đánh dấu `dirty`. */
  private setQuietly(name: string, value: unknown): void {
    this.form.get(name)?.setValue(value, { emitEvent: false });
  }

  /** Hộp đang THÊM MỚI (không có bản ghi). */
  get isCreate(): boolean {
    return !this.data?.dto;
  }

  /** Id sản phẩm đang sửa (từ lệnh hoặc DTO); 0 khi đang Thêm mới. */
  private get recordId(): number {
    return this.data?.command?.id ?? this.data?.dto?.id ?? 0;
  }

  /** Danh sách Đơn vị tính cho ô chọn: chỉ đơn vị đang Sử dụng + đơn vị đang gán cho sản phẩm (R-02-11-5; `SelectableOptionsMemo` trả CÙNG mảng khi đầu vào không đổi). */
  get unitOptions(): UnitOption[] {
    return this.unitMemo.get(this.units, numOrNull(this.form?.get('unitId')?.value) ?? this.data?.dto?.unitId ?? null);
  }

  /** Ghi chú dưới ô Đơn vị: không tải được danh sách đơn vị; khi bị khoá: «Đã có N bản ghi sử dụng nên không đổi được» / không đếm được; '' khi mở. */
  get unitNote(): string {
    if (this.unitLoadFailed) return this.translate.instant('product.note.unitsFailed');
    if (this.unitLock === 'locked') return this.translate.instant('product.note.unitLocked', { n: this.referenceTotal });
    return this.unitLock === 'unknown' ? this.translate.instant('product.note.unitUnknown') : '';
  }

  /**
   * Cách vẽ `unitNote`: câu KHOÁ ngắn («Đã có N bản ghi …») chạy `float` (MỘT dòng nổi trong khoảng hở giữa hai hàng — hộp Sửa không đổi chiều cao sau khi mở); hai câu LỖI dài (không tải được đơn vị · không đếm được tham chiếu)
   * chạy `warn` (xuống dòng tự nhiên, không bị cắt) — chúng chỉ xuất hiện khi có lỗi nên không làm hộp nhảy lúc mở.
   */
  get unitNoteMode(): 'float' | 'warn' {
    return this.unitLoadFailed || this.unitLock === 'unknown' ? 'warn' : 'float';
  }

  /**
   * Hộp SỬA một sản phẩm ĐÃ mất hết dịch vụ liên kết (R-02-11-21) mà người dùng chưa chọn lại ⇒ dòng nhắc vì sao Lưu bị từ chối («Chọn ít nhất một dịch vụ cho sản phẩm»).
   * Hộp THÊM KHÔNG nhắc sẵn (dev 2026-12-09): ô trống hiện lỗi của lõi sau khi chạm / bấm Lưu như mọi ô bắt buộc khác — không tự viết luồng lỗi riêng.
   */
  get servicePending(): boolean {
    return !this.isCreate && this.servicesLostOnOpen
      && this.picker.loaded && !this.noServiceAvailable && serviceIdsOf(this.form?.get('serviceIds')?.value).length === 0;
  }

  /** Bản ghi đang sửa (đọc `data.dto` HIỆN HÀNH: lúc mở, hoặc bản nạp lại gần nhất sau ERR-STATE) KHÔNG còn dòng liên kết nào — cờ `hasNoService` của máy chủ, hoặc danh sách `services` rỗng (cùng định nghĩa ở ProductService.Helpers). */
  private get servicesLostOnOpen(): boolean {
    const dto = this.data?.dto;
    return dto?.hasNoService === true || (Array.isArray(dto?.services) && dto.services.length === 0);
  }

  /** Khách sạn KHÔNG có dịch vụ nào chọn được ⇒ hiện dải hướng dẫn, Lưu khoá (UI-02-11-2). */
  get noServiceAvailable(): boolean {
    return this.picker.catalogEmpty;
  }

  /** Ghi chú dưới ô «Tìm dịch vụ»: không khớp từ khoá / kết quả chạm trần mỗi lượt; '' khi không cần. */
  get serviceSearchNote(): string {
    if (this.picker.noMatch) return this.translate.instant('product.note.servicesNoMatch');
    return this.picker.truncated ? this.translate.instant('product.note.servicesTruncated') : '';
  }

  /** Validator của ô Dịch vụ: khách sạn chưa có dịch vụ chọn được ⇒ khoá Lưu (câu giải thích nằm ở dải hướng dẫn). */
  private serviceAvailableValidator = (_control: AbstractControl): ValidationErrors | null =>
    this.noServiceAvailable ? { noServiceAvailable: true } : null;

  /** Dựng lại lựa chọn (kết quả tìm ∪ liên kết đã lưu ∪ mục đang chọn — dịch vụ đã ngừng còn hiện để bỏ chọn) rồi kiểm lại ô. */
  private refreshServiceOptions(): void {
    this.serviceOptions = this.picker.options(serviceIdsOf(this.form.get('serviceIds')?.value), this.data?.dto?.services, this.translate.instant('product.serviceInactive'));
    this.form.get('serviceIds')?.updateValueAndValidity({ emitEvent: false });
    this.cdr.markForCheck();
  }

  /** Kiểm lại ô Tồn tối đa khi Tồn tối thiểu đổi; đang sai thì đánh dấu đã chạm để câu lỗi hiện. */
  private revalidateMaximum(): void {
    const max = this.form.get('maximumInventory');
    if (!max) return;
    max.updateValueAndValidity({ emitEvent: false });
    if (max.invalid) max.markAsTouched();
  }

  // ── KHOÁ ĐƠN VỊ THEO SỐ THAM CHIẾU (recipe §B25 mục 5) ─────────────────────

  /**
   * Đếm tham chiếu của sản phẩm đang sửa rồi quyết định khoá Đơn vị: > 0 ⇒ `locked`; = 0 ⇒ `none` (mở); không đếm được ⇒ `unknown` (giữ khoá, fail-closed).
   * `restoreOnLock` (máy chủ vừa từ chối vì đơn vị): đếm > 0 ⇒ chép lại đơn vị GỐC trước khi khoá, nếu không lần Lưu sau gửi lại giá trị bị từ chối.
   */
  private loadReferenceLock(restoreOnLock = false): void {
    this.service.countReferences(this.recordId).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (res) => {
        const read = readCountResponse<ProductReferenceCountDTO>(res, this.responseAdapter, this.translate.instant(COUNT_UNAVAILABLE_KEY));
        if (!read.ok) { this.setUnitLock('unknown'); return; }
        this.referenceTotal = read.total;
        if (restoreOnLock && read.total > 0) this.form.get('unitId')?.setValue(this.data?.dto?.unitId ?? null, { emitEvent: false });
        this.setUnitLock(read.total > 0 ? 'locked' : 'none');
      },
      error: () => this.setUnitLock('unknown'),
    });
  }

  /** Đặt trạng thái khoá ô Đơn vị (khác `none` ⇒ disable) và dựng lại `controlOptions` (ảnh chụp `disabled` lúc dựng). Ô khoá vẫn nằm trong `getRawValue()` nên Sửa gửi đủ. */
  private setUnitLock(state: UnitLockState): void {
    this.unitLock = state;
    const control = this.form.get('unitId');
    if (!control) return;
    if (state !== 'none' && control.enabled) control.disable({ emitEvent: false });
    else if (state === 'none' && control.disabled) control.enable({ emitEvent: false });
    this.updateControlOptionsValueByName('unitId');
    this.cdr.markForCheck();
  }

  // ── LƯU (Create / Edit) + cảnh báo Ngừng sử dụng ────────────────────────────

  /** Lưu CHUẨN của hộp (ghi đè saveApi của base): form hợp lệ ⇒ `saveProduct`. Trả Promise phong bì để footer toast + đóng, hoặc `null` khi người dùng Từ chối hộp cảnh báo (không toast, giữ hộp). */
  override saveApi = (isEdit: boolean): any => {
    if (this.hotelChanged) return this.hotelChangedResult();
    if (!this.form?.valid) return this.errorResult(this.translate.instant('validate.format'));
    this.keptForNext = { unitId: numOrNull(this.form.get('unitId')?.value), serviceIds: serviceIdsOf(this.form.get('serviceIds')?.value) };
    return this.saveProduct(isEdit);
  };

  /**
   * Ghi sản phẩm. Thân dựng bằng hàm thuần (đủ mọi trường; Sửa KHÔNG giá / giá nhập / cờ kho). Sửa mà Trạng thái bật → tắt ⇒ đếm CountReferences, còn tham chiếu ⇒ hộp cảnh báo số theo bảng,
   * Từ chối ⇒ không ghi; không đếm được ⇒ KHÔNG ghi (fail-closed). Máy chủ từ chối vì đơn vị (đua) ⇒ đếm lại, khoá và trả câu của máy chủ.
   */
  private async saveProduct(isEdit: boolean): Promise<any> {
    const raw = this.form.getRawValue();
    if (!isEdit) return firstValueFrom(this.service.create(buildCreatePayload(raw) as unknown as ProductCommand));
    const payload = buildEditPayload(raw, this.recordId);
    if (isDeactivating(this.data?.dto?.status, payload.status)) {
      const gate = await this.refConfirm.inDialog({
        countApi: () => this.service.countReferences(this.recordId),
        i18nPrefix: 'product.confirm.deactivate',
        titleParams: { name: this.data?.dto?.name ?? payload.name },
        lineParams: (row) => ({ table: this.referenceTableLabel(row.tableName ?? ''), n: row.count, open: openNote((k, p) => this.translate.instant(k, p), 'product.confirm.openNote', row) }),
      });
      if (gate.outcome === 'failed') return this.errorResult(gate.message);
      if (gate.outcome === 'cancelled') return null;
    }
    if (this.hotelChanged) return this.hotelChangedResult();   // khách sạn đổi trong lúc đếm / hỏi cảnh báo ⇒ không gửi (lessons #25)
    const res = await firstValueFrom(this.service.edit(withEditStamp(payload, this.data?.dto) as unknown as ProductCommand));   // A-142: lệnh Sửa mang mốc khoá lạc quan
    const mutation = this.responseAdapter.mutation(res);
    if (isStaleReply(mutation)) return this.reloadAfterStale(res);
    if (isUnitRejection(mutation)) {
      this.loadReferenceLock(true);   // ô sắp khoá lại nên câu của máy chủ phải đi bằng toast (không gắn `field`)
      return this.errorResult(mutation.message ?? '');
    }
    return res;
  }

  /**
   * ERR-STATE của khoá lạc quan (A-140 C2 / A-142): bản ghi đã bị người khác đổi / đổi giá / bật-tắt hàng loạt / xoá sau lúc mở hộp ⇒ toast câu của máy chủ («… hãy tải lại rồi làm lại»), NẠP LẠI bản ghi mới nhất
   * (GetById — mốc mới vào `data.dto`, form đổ lại) và trả null (footer không toast «đã lưu», không đóng). Tham số: `res` phong bì của Edit. Tác dụng phụ: GET GetById.
   */
  private async reloadAfterStale(res: unknown): Promise<null> {
    this.gSnack.warn({ title: this.responseAdapter.mutation(res).message ?? '' });
    await this.reloadDetailAfterCreate();   // «nạp lại chi tiết đúng như hộp Sửa» của lõi (detailApi + lastCallback)
    this.cdr.markForCheck();
    return null;
  }

  // ── XOÁ ─────────────────────────────────────────────────────────────────────

  /** Móc KIỂM TRƯỚC của `g-dialog-footer` (`[beforeDelete]`): còn tham chiếu ⇒ chặn «Không thể xoá vì đang có 3 giao dịch bán, 12 biến động kho… dùng sản phẩm này» (nêu LOẠI qua `refTable` — dev 2026-12-24), KHÔNG mở hộp xác nhận; không còn ⇒ hộp xác nhận chuẩn rồi `deleteApi` chuẩn (R-02-11-19). */
  checkDelete = async (): Promise<DeleteGateResult> => {
    const id = this.recordId;
    if (!id) return { ok: false };
    if (this.hotelChanged) return { ok: false, message: this.hotelChangedResult().message };
    // Câu chặn nêu LOẠI đang dùng (dev 2026-12-24): lõi `deleteGate` chỉ truyền { n } nên giữ lại phản hồi đếm để dựng câu theo bảng; không dựng được ⇒ giữ câu { n } của lõi.
    let counted: unknown;
    const gate = await this.refConfirm.deleteGate({ countApi: () => this.service.countReferences(id).pipe(tap((res) => { counted = res; })), blockedKey: 'product.deleteBlocked' });
    if (gate.ok) return gate;
    const list = deleteBlockedList(this.responseAdapter.payload(counted), (table) => this.referenceTableLabel(table), (n) => formatMoneyVi(n, { maxDecimals: 0 }));   // số kiểu Việt «1.234» qua bộ định dạng PMS
    return list ? { ok: false, message: this.translate.instant('product.deleteBlockedBy', { list }) } : gate;
  };

  /** Câu hỏi của hộp xác nhận xoá: nêu Mã sản phẩm và hậu quả (xoá cả liên kết dịch vụ, mã / tên dùng lại được). */
  get deleteConfirmMessage(): string {
    return this.translate.instant('product.confirm.delete.message', { code: this.data?.dto?.code ?? this.form.get('code')?.value ?? '' });
  }

  /** Nhãn hiển thị của một bảng tham chiếu: tra khoá `product.refTable.<tableName>`; chưa có khoá thì hiện nguyên tên bảng BE trả. */
  private referenceTableLabel(tableName: string): string {
    const key = `product.refTable.${tableName}`;
    const label = this.translate.instant(key);
    return label && label !== key ? label : tableName;
  }
}
