// edit/service-type-edit.component.ts — M2 «Hộp thêm / sửa loại dịch vụ» (screens.yaml ServiceTypeForm, form-dialog dual, dialog-lg, 6 ô · 2 nhóm «Bản chất» / «Thông tin») + hộp xác nhận bespoke M3 / M4
// (extraScreens ServiceTypeDeleteConfirm / ServiceTypeDeactivateConfirm, STUB). Gen bởi fe-developer (extends BaseDialogModuleComponent). M6 (hàng loạt) nằm ở màn danh sách.
// Theo ux/kinds/form-dialog + control / style có sẵn của lõi, KHÔNG CSS riêng. Dev 2026-12-09 «ưu tiên dễ nhập»: Bản chất / Gắn phòng là nút chọn tròn, lý do khoá nêu MỘT lần; Mã chỉ nhập khi Thêm (Sửa khoá).
//
// HÀNH VI PHỤ THUỘC — khung giao diện KHÔNG có khoá cho chúng (spec G1 / G2 / G3, PRD §12) nên FE tự làm, quy tắc thuần nằm ở service-type-payload.util.ts (có test):
//   • G1 Bản chất ⇒ Loại thanh toán + Gắn phòng (R-02-09-9/10): chọn Thanh toán ⇒ ô Loại thanh toán HIỆN (`@if (isPayment)`) giá trị Thanh toán (0) + ô Gắn phòng điền sẵn Không CHỈ khi đang trống hoặc đang là giá trị do máy điền (người dùng / bản ghi đã chọn Có · Không thì GIỮ); chọn Doanh thu ⇒ Loại thanh toán ẨN và xoá giá trị,
//     Gắn phòng không điền sẵn (CHỈ xoá giá trị do máy điền về «chưa chọn»; giá trị người dùng chọn giữ nguyên) — hàm thuần `applyNatureChange`, cờ `requireRoomAutoFilled`. Chỉ phản ứng khi NGƯỜI DÙNG đổi ô (`dirty`): patchValue lúc nạp bản ghi không đánh dấu dirty nên KHÔNG ghi đè dữ liệu đã lưu.
//     Loại thanh toán bắt buộc CÓ ĐIỀU KIỆN (khi Thanh toán) ⇒ add/removeValidators + `updateControlOptionsValueByName` (FORM-REQ-03) để dấu * khớp luật.
//   • G2 Khoá ba ô Bản chất · Gắn phòng · Loại thanh toán khi loại đã có dịch vụ (R-02-09-12/13, UI-02-09-4): khi SỬA gọi CountReferences/{id} CÙNG LÚC GetById; trong lúc chờ ba ô khoá sẵn (disable TRƯỚC khi dựng controlOptions —
//     fe-codegen-guide §1f), đếm > 0 ⇒ giữ khoá + ghi chú «Đã có N dịch vụ thuộc loại này nên không đổi được…», đếm = 0 ⇒ mở khoá, KHÔNG đếm được ⇒ giữ khoá + câu báo (fail-closed; máy chủ vẫn kiểm KEY_ATTRIBUTE_LOCKED).
//   • G3 Gắn phòng là bool BẮT BUỘC chọn, không điền sẵn: nút chọn tròn + danh sách tĩnh `requireRoomOptions` (Có = true · Không = false), `Validators.required` (false KHÔNG bị coi là trống).
//   • M3 XOÁ: nút «Xóa» CHUẨN của `g-dialog-footer` + móc `[beforeDelete]="checkDelete"` (helper lõi B24 `deleteGate`): CountReferences > 0 ⇒ toast «Không thể xóa vì đã có N bản ghi khác sử dụng», KHÔNG hộp xác nhận; = 0 ⇒ hộp xác nhận chuẩn.
//   • M4 NGỪNG SỬ DỤNG (R-02-09-16/17): `saveApi` khi Sửa mà Trạng thái bật → tắt ⇒ CountReferences: còn dịch vụ ĐANG Sử dụng (activeCount > 0) ⇒ CHẶN, nêu số DƯỚI công tắc, KHÔNG hiện M4; chỉ còn dịch vụ đã ngừng ⇒ hộp cảnh báo (variant warn,
//     «Xác nhận» / «Từ chối»), Từ chối ⇒ không ghi, giữ hộp; không còn ⇒ ghi thẳng. Một lượt đếm dùng cho cả hai nhánh nên ghép hàm thuần của lõi (`readCountResponse` + `buildCountConfirmData`) thay vì `refConfirm.inDialog`.
//   • Lỗi MÁY CHỦ theo trường (PaymentKind «Loại thanh toán không hợp lệ», KEY_ATTRIBUTE_LOCKED, HAS_ACTIVE_CHILD …): `g-dialog-footer` đặt `{ server }` lên ô cùng tên; control LÕI (ô chọn / công tắc — ui/forms 1.20.0;
//     ô chữ Mã / Tên — lỗi trùng R-02-09-7) tự hiện dưới đúng ô — KHÔNG chiếu tay (UL34), KHÔNG `<mat-error>` tay.
// ⚠️ ngOnInit KHÔNG `override` (base dialog không khai ngOnInit — noImplicitOverride).

import { Component, OnInit, Inject, Injector, ChangeDetectionStrategy, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatDialogRef, MAT_DIALOG_DATA } from '@angular/material/dialog';
import { Validators } from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import { notBlank } from '@core/utils/field-validators.util';
import { SharedModule } from '@ui/shared.module';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { ConfirmationDialogComponent } from '@ui/dialogs/confirmation/confirmation.component';
import type { DeleteGateResult } from '@ui/dialogs/dialog-footer/dialog-footer.component';
import { createCountConfirm } from '@ui/dialogs/count-confirm/count-confirm.factory';
import { buildCountConfirmData, COUNT_UNAVAILABLE_KEY, countConfirmDialogConfig, readCountResponse } from '@ui/dialogs/count-confirm/count-confirm';
import {
  RequireRoomOption, ServiceTypeCommand, ServiceTypeDTO, ServiceTypeReferenceCountDTO,
} from '../service-type.model';
import {
  applyNatureChange, buildCreatePayload, buildEditPayload, isPaymentNature, numOrNull, pickLockableValues, requireRoomOrNull, sumActiveCount,
} from '../service-type-payload.util';
import { ServiceTypeService } from '../service-type.service';
import { isStaleReply, sameHotel, withEditStamp } from '../../../shared/catalog-edit-stamp.util';
import type { ContextChange } from '@core/services/role-context.service';

/** Trạng thái khoá ba ô thuộc tính khoá: `none` = mở (Thêm, hoặc Sửa loại CHƯA có dịch vụ) · `loading` = đang đếm (khoá tạm) · `locked` = đã có dịch vụ ⇒ khoá · `unknown` = không đếm được ⇒ giữ khoá (fail-closed). */
type LockState = 'none' | 'loading' | 'locked' | 'unknown';

/** Ba ô thuộc tính khoá (R-02-09-12): chỉ đổi được khi loại CHƯA có dịch vụ nào (kể cả đã ngừng). */
const LOCKABLE_FIELDS = ['nature', 'requireRoom', 'paymentKind'] as const;

@Component({
  selector: 'app-service-type-edit',
  templateUrl: './service-type-edit.component.html',
  imports: [SharedModule],
  providers: [ServiceTypeService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class ServiceTypeEditComponent
  extends BaseDialogModuleComponent<ServiceTypeDTO, ServiceTypeCommand, ServiceTypeService>
  implements OnInit {

  override modulePrefix = 'service-type';

  private readonly destroyRef = inject(DestroyRef);
  /** Bộ «đếm trước rồi xác nhận» của lõi (B24): dùng cho cổng chặn xoá M3 (`deleteGate`). */
  private readonly refConfirm = createCountConfirm();

  /** Danh sách tĩnh của ô Gắn phòng (`serviceTypeRequireRooms`, spec G3): `id` là bool THẬT; nhãn từ khoá chung `base.yes` / `base.no`. */
  readonly requireRoomOptions: RequireRoomOption[];

  /** Trạng thái khoá ba ô (xem `LockState`). */
  lockState: LockState = 'none';
  /** Tổng số dịch vụ tham chiếu loại đang sửa (từ CountReferences lúc mở hộp) — số «N» của ghi chú khoá. */
  referenceTotal = 0;
  /** Câu chặn Ngừng sử dụng (còn dịch vụ ĐANG Sử dụng) hiện dưới công tắc Trạng thái; tự xoá khi công tắc đổi. */
  statusBlockedMsg = '';
  /** true khi giá trị đang hiện ở ô Gắn phòng do MÁY điền sẵn (chọn Thanh toán lúc ô trống ⇒ Không), không phải người dùng / bản ghi đã lưu chọn — quyết định (a) có đặt về «chưa chọn» khi đổi sang Doanh thu hay không (PRD 9.10) và (b) có điền Không khi đổi sang Thanh toán hay giữ giá trị người dùng chọn. Về false ngay khi người dùng đổi ô Gắn phòng. */
  private requireRoomAutoFilled = false;
  /** Cờ chống vòng: true trong lúc MÁY đặt giá trị cho Gắn phòng / Loại thanh toán (không coi là người dùng chọn). */
  private applyingDependents = false;

  /** Dựng hộp Thêm / Sửa: gắn service + dialogRef vào base và khai form (ô + validator khớp model.yaml / command BE; giá trị đầu null, Trạng thái bật sẵn — R-02-09-15), nối ba luồng theo dõi giá trị (Bản chất · Gắn phòng · Trạng thái). */
  constructor(
    dialogRef: MatDialogRef<ServiceTypeEditComponent>,
    @Inject(MAT_DIALOG_DATA)
    public override data: { command: ServiceTypeCommand; dto: ServiceTypeDTO; roleKey: any; modulePrefix: string; moduleName: string; tableColumnSettingKey: string; historyObjectNames?: string[] },
    injector: Injector,
  ) {
    super(injector, ServiceTypeService, dialogRef);   // TOKEN lớp service (base tự injector.get) — KHÔNG truyền instance
    this.requireRoomOptions = [
      { id: true, name: this.translate.instant('base.yes') },
      { id: false, name: this.translate.instant('base.no') },
    ];
    this.form = this.fb.group({
      id: [0],
      nature: [null, [Validators.required]],                                                       // R-02-09-8 · BẮT BUỘC, không mặc định
      requireRoom: [null, [Validators.required]],                                                  // R-02-09-9 · bool BẮT BUỘC chọn (false KHÔNG bị `required` coi là trống), không điền sẵn
      paymentKind: [null],                                                                         // R-02-09-10 · bắt buộc CÓ ĐIỀU KIỆN (khi Thanh toán) — xem syncPaymentKindRule
      code: [null, [Validators.required, notBlank, Validators.maxLength(50)]],                     // R-02-09-2 · Code ≤ 50, KHÔNG luật tập ký tự
      name: [null, [Validators.required, notBlank, Validators.maxLength(200)]],                    // R-02-09-3 · Name ≤ 200
      status: [true],                                                                              // R-02-09-15 · mặc định bật (Sử dụng)
    });
    this.form.get('nature')?.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((v) => this.onNatureChanged(v));
    this.form.get('requireRoom')?.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => { if (!this.applyingDependents) this.requireRoomAutoFilled = false; });
    this.form.get('status')?.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => { this.statusBlockedMsg = ''; });
  }

  /**
   * Khởi tạo form của hộp: khi SỬA khoá ô Mã (dev 2026-12-09: mã không đổi sau khi tạo) và ba ô thuộc tính khoá NGAY (trước khi dựng `controlOptions` — ảnh chụp `disabled` lúc dựng, §1f), nhờ base nạp form (có dto ⇒ GetById nạp lại bản MỚI NHẤT; không có dto ⇒ để trống = Thêm mới)
   * rồi gọi CountReferences cùng lúc để quyết định khoá hay mở (G2). Tác dụng phụ: GET /GetById và GET /CountReferences/{id} (chỉ khi Sửa).
   */
  ngOnInit() {
    if (this.isEdit) {
      this.lockState = 'loading';
      this.form.get('code')?.disable({ emitEvent: false });   // không nằm trong LOCKABLE_FIELDS: khoá luôn, không phụ thuộc số tham chiếu
      for (const name of LOCKABLE_FIELDS) this.form.get(name)?.disable({ emitEvent: false });
    }
    this.initFormWithDto(
      (form, data) => { },
      (form, rs, data) => { },
      ServiceTypeCommand,
    );
    if (this.isEdit) this.loadReferenceLock();
  }

  /** Hook của lớp nền (gọi SAU mỗi lần đổ dữ liệu vào form: lúc mở bằng dòng lưới rồi lúc GetById về): đặt luật «Loại thanh toán bắt buộc khi Bản chất = Thanh toán» theo Bản chất vừa nạp. */
  afterSetFormFromDto(): void {
    this.syncPaymentKindRule();
  }

  /**
   * Móc của lõi sau «Lưu và thêm mới» (chỉ Thêm): form về giá trị lúc mở (Bản chất trống) nhưng hai trạng thái NGOÀI form còn của lượt trước: cờ «Gắn phòng do máy điền» và luật bắt buộc của Loại thanh toán
   * (reset không đi qua đường đổi Bản chất vì ô chưa dirty) ⇒ đặt lại cờ và luật theo form mới. Tác dụng phụ: sửa validator của ô Loại thanh toán.
   */
  afterResetForNext(): void {
    this.requireRoomAutoFilled = false;
    this.syncPaymentKindRule();
    this.cdr.markForCheck();
  }

  /** Id loại dịch vụ đang sửa (từ lệnh hoặc DTO); 0 / undefined khi đang Thêm mới. */
  private get recordId(): number {
    return this.data?.command?.id ?? this.data?.dto?.id ?? 0;
  }

  /** Hộp đang SỬA một bản ghi đã có (khác Thêm mới). */
  get isEdit(): boolean {
    return this.recordId > 0;
  }

  /** Bản chất đang chọn = Thanh toán? Quyết định ô Loại thanh toán có HIỆN không (`@if` ở mẫu) — G1. */
  get isPayment(): boolean {
    return isPaymentNature(this.form?.get('nature')?.value);
  }

  // ── G1: Ô PHỤ THUỘC THEO BẢN CHẤT ───────────────────────────────────────────────────────────────────────────

  /**
   * Người dùng đổi ô Bản chất: áp luật phụ thuộc (`applyNatureChange`) lên Gắn phòng + Loại thanh toán rồi đặt lại luật bắt buộc của Loại thanh toán. Bỏ qua khi ô chưa `dirty` (nạp dữ liệu bằng patchValue — không phải người dùng đổi)
   * hoặc khi chính máy đang đặt giá trị. Tham số: `value` Bản chất mới (0 · 1 · null). Tác dụng phụ: ghi Gắn phòng / Loại thanh toán của form, cập nhật `controlOptions.paymentKind`.
   */
  private onNatureChanged(value: unknown): void {
    if (this.applyingDependents || !this.form.get('nature')?.dirty) return;
    const next = applyNatureChange(value, {
      requireRoom: requireRoomOrNull(this.form.get('requireRoom')?.value),
      paymentKind: numOrNull(this.form.get('paymentKind')?.value),
      requireRoomAutoFilled: this.requireRoomAutoFilled,
    });
    this.applyingDependents = true;
    try {
      this.form.get('requireRoom')?.setValue(next.requireRoom);
      this.form.get('paymentKind')?.setValue(next.paymentKind);
    } finally {
      this.applyingDependents = false;
    }
    this.requireRoomAutoFilled = next.requireRoomAutoFilled;
    this.syncPaymentKindRule();
    this.cdr.markForCheck();
  }

  /**
   * Bắt buộc CÓ ĐIỀU KIỆN của ô Loại thanh toán (R-02-09-10): bắt buộc khi Bản chất = Thanh toán, không bắt buộc (và bị ẩn) khi Doanh thu. Chỉ đổi validator khi trạng thái thật sự đổi; đổi xong dựng lại
   * `controlOptions.paymentKind` để dấu * của ô khớp luật (FORM-REQ-03).
   */
  private syncPaymentKindRule(): void {
    const control = this.form?.get('paymentKind');
    if (!control) return;
    const required = this.isPayment;
    if (required === control.hasValidator(Validators.required)) return;
    if (required) control.addValidators(Validators.required);
    else control.removeValidators(Validators.required);
    control.updateValueAndValidity();
    this.updateControlOptionsValueByName('paymentKind');
  }

  // ── G2: KHOÁ BA Ô THEO SỐ THAM CHIẾU ────────────────────────────────────────────────────────────────────────

  /**
   * Đếm dịch vụ tham chiếu loại đang sửa (CountReferences, cùng lúc GetById) rồi quyết định khoá: > 0 ⇒ `locked` (kèm số cho ghi chú); = 0 ⇒ `none` (mở khoá); không đếm được (phong bì lỗi, dữ liệu lạ, lỗi mạng / HTTP) ⇒ `unknown`
   * (giữ khoá, fail-closed — máy chủ vẫn kiểm KEY_ATTRIBUTE_LOCKED). Huỷ đăng ký khi hộp đóng (`takeUntilDestroyed`) nên phản hồi về muộn không đụng form đã huỷ.
   * Cũng được gọi lại (`restoreOnLock = true`) khi Lưu bị máy chủ từ chối KEY_ATTRIBUTE_LOCKED (đua: có dịch vụ mới giữa lúc mở hộp và lúc Lưu): đếm > 0 ⇒ CHÉP LẠI ba giá trị gốc từ `data.dto` trước khi khoá
   * (`restoreLockableValues`) để ô khoá không giữ giá trị người dùng vừa đổi và bị từ chối. Tham số: `restoreOnLock`. Tác dụng phụ: GET /CountReferences/{id}; đổi trạng thái khoá (và có thể cả giá trị) của ba ô.
   */
  private loadReferenceLock(restoreOnLock = false): void {
    this.service.countReferences(this.recordId).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (res) => {
        const read = readCountResponse<ServiceTypeReferenceCountDTO>(res, this.responseAdapter, this.translate.instant(COUNT_UNAVAILABLE_KEY));
        if (!read.ok) { this.setLock('unknown'); return; }
        this.referenceTotal = read.total;
        if (restoreOnLock && read.total > 0) this.restoreLockableValues();
        this.setLock(read.total > 0 ? 'locked' : 'none');
      },
      error: () => this.setLock('unknown'),   // lỗi HTTP: interceptor chung đã báo; ba ô GIỮ khoá
    });
  }

  /**
   * Chép lại ba giá trị gốc (Bản chất · Gắn phòng · Loại thanh toán) từ `data.dto` vào form — chỉ dùng ngay trước khi khoá lại sau KEY_ATTRIBUTE_LOCKED, vì ô khoá vẫn nằm trong `getRawValue()` (Sửa gửi đủ giá trị) và `disable()`
   * xoá luôn lỗi máy chủ vừa đặt ⇒ không chép lại thì lần Lưu sau lại gửi giá trị bị từ chối. Bọc trong `applyingDependents` + `emitEvent: false` (không kích luật phụ thuộc theo Bản chất), rồi đồng bộ cờ máy điền + luật bắt buộc
   * của Loại thanh toán. Không có `data.dto` ⇒ không làm gì.
   */
  private restoreLockableValues(): void {
    const original = pickLockableValues(this.data?.dto);
    if (!original) return;
    this.applyingDependents = true;
    try {
      for (const name of LOCKABLE_FIELDS) this.form.get(name)?.setValue(original[name], { emitEvent: false });
    } finally {
      this.applyingDependents = false;
    }
    this.requireRoomAutoFilled = false;   // giá trị gốc là giá trị ĐÃ LƯU, không phải máy điền
    this.syncPaymentKindRule();
  }

  /**
   * Đặt trạng thái khoá của ba ô: khác `none` ⇒ vô hiệu (`disable`), `none` ⇒ mở (`enable`); mỗi ô dựng lại `controlOptions` NGAY sau khi đổi (ảnh chụp `disabled` lúc dựng — §1f, nếu không `ct-field` mở khoá lại ô khi `initOptions` chạy lại).
   * Ô vô hiệu vẫn nằm trong `getRawValue()` nên Sửa luôn gửi đủ giá trị. Tham số: `state` trạng thái mới.
   */
  private setLock(state: LockState): void {
    this.lockState = state;
    const locked = state !== 'none';
    for (const name of LOCKABLE_FIELDS) {
      const control = this.form.get(name);
      if (!control) continue;
      if (locked && control.enabled) control.disable({ emitEvent: false });
      else if (!locked && control.disabled) control.enable({ emitEvent: false });
      this.updateControlOptionsValueByName(name);
    }
    this.cdr.markForCheck();
  }


  // ── ĐỔI KHÁCH SẠN KHI HỘP ĐANG MỞ (review N2, lessons #25 — khuôn booking-status-edit) ──────────────

  /** Đơn vị của vai trò LÚC MỞ hộp — máy chủ suy khách sạn từ đơn vị (A-83), nên đơn vị đổi = khách sạn đổi. */
  private readonly openedDepartment = this.roleContext.currentDepartment;

  /** Khách sạn đã đổi sau khi mở hộp ⇒ KHÔNG gửi lệnh ghi / xoá nào nữa (bản ghi và mọi số đếm thuộc khách sạn cũ); người dùng đóng hộp rồi mở lại từ danh sách. */
  hotelChanged = false;

  /** Ngữ cảnh đổi khi hộp đang mở (lõi gọi): làm mới tài khoản cùng đơn vị ⇒ bỏ qua; đơn vị khác lúc mở ⇒ bật `hotelChanged`. Tham số: `change` sự kiện ngữ cảnh. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account' && !sameHotel(this.openedDepartment, this.roleContext.currentDepartment)) this.hotelChanged = true;
  }

  /** Phong bì lỗi «khách sạn đã đổi» cho footer (toast, giữ hộp, không ghi). */
  private hotelChangedResult(): { status: boolean; message: string } {
    return this.errorResult(this.translate.instant('service-type.hotelChanged'));
  }

  /** Xoá CHUẨN (`service.delete`) nhưng chặn khi khách sạn đã đổi trong lúc hộp xác nhận xoá đang mở — báo câu, nhả nút, không gửi. Tham số: `done` báo footer kết quả. */
  override deleteApi = (done: (res: any) => void): void => {
    if (this.hotelChanged) { this.gSnack.warn({ title: this.hotelChangedResult().message }); done(null); return; }
    this.service.delete(this.recordId).subscribe({ next: done, error: () => done(null) });
  };

  // ── CHÚ GIẢI NHÓM «BẢN CHẤT» (một dòng cố định) — lỗi máy chủ theo trường do control LÕI tự hiện (UL34), không chiếu ở đây ──────────

  /** Dòng chú giải DUY NHẤT dưới nhóm «Bản chất», LUÔN chiếm một dòng để hộp không đổi chiều cao khi đếm xong (form-dialog T4): đang đếm ⇒ rỗng (`&nbsp;` ở mẫu giữ chỗ); đã khoá / không đếm được ⇒ lý do khoá; còn lại ⇒ giải thích ô Gắn phòng. */
  get natureNote(): string {
    if (this.lockState === 'loading') return '';
    return this.lockNote || this.translate.instant('service-type.note.requireRoom');
  }

  /** Lý do khoá ba ô thuộc tính khoá:«Đã có N dịch vụ thuộc loại này nên không đổi được; muốn đổi hãy tạo loại và dịch vụ mới» (đã có dịch vụ) hoặc câu «chưa kiểm tra được» (không đếm được); '' khi ba ô đang mở / đang đếm. */
  get lockNote(): string {
    if (this.lockState === 'locked') return this.translate.instant('service-type.note.locked', { n: this.referenceTotal });
    if (this.lockState === 'unknown') return this.translate.instant('service-type.note.lockUnknown');
    return '';
  }

  // ── LƯU (Create / Edit) + M4 ────────────────────────────────────────────────────────────────────────────────

  /**
   * Lưu CHUẨN của hộp (ghi đè saveApi của base): form hợp lệ ⇒ `saveServiceType`. Tham số `isEdit` do `g-dialog-footer` cấp (true khi hộp đang Sửa bản ghi đã có). Trả về Promise phong bì để footer toast + đóng
   * (lỗi theo trường ⇒ footer đặt lỗi dưới đúng ô, không toast, giữ hộp), hoặc `null` khi bị chặn / người dùng Từ chối M4 — footer không toast, không đóng.
   */
  override saveApi = (isEdit: boolean): any => {
    if (this.hotelChanged) return this.hotelChangedResult();
    if (!this.form?.valid) return this.errorResult(this.translate.instant('validate.format'));
    return this.saveServiceType(isEdit);
  };

  /**
   * Ghi loại dịch vụ. Thêm mới ⇒ Create (thân dựng bằng `buildCreatePayload`: Loại thanh toán null khi Doanh thu, Gắn phòng không mặc định). Sửa ⇒ nếu Trạng thái bật → tắt (so với `data.dto.status` vừa nạp bằng GetById) thì qua cổng
   * `checkDeactivate` trước; được qua ⇒ Edit. Trả NGUYÊN phong bì cho footer. Tác dụng phụ: gọi CountReferences (khi ngừng sử dụng), Create / Edit; có thể mở hộp M4. Tham số: `isEdit`.
   */
  private async saveServiceType(isEdit: boolean): Promise<any> {
    const raw = this.form.getRawValue();
    if (this.hotelChanged) return this.hotelChangedResult();
    if (!isEdit) return firstValueFrom(this.service.create(buildCreatePayload(raw)));

    if (this.data?.dto?.status === true && raw.status === false) {
      const gate = await this.checkDeactivate();
      if (gate !== 'proceed') return gate === 'cancelled' ? null : gate;   // chặn / Từ chối ⇒ không ghi, giữ hộp (footer không toast khi null); không đếm được ⇒ phong bì lỗi để footer toast
    }
    if (this.hotelChanged) return this.hotelChangedResult();   // khách sạn đổi trong lúc đếm / hỏi M4 ⇒ không gửi (lessons #25)
    const result = await firstValueFrom(this.service.edit(withEditStamp(buildEditPayload(raw, this.recordId), this.data?.dto)));
    if (isStaleReply(this.responseAdapter.mutation(result))) return this.reloadAfterStale(result);
    this.relockWhenAttributeLocked(result);
    return result;
  }

  /**
   * ERR-STATE của khoá lạc quan (A-140 C2): bản ghi đã bị người khác đổi / bật-tắt hàng loạt / xoá sau lúc mở hộp ⇒ toast câu của máy chủ («… hãy tải lại rồi làm lại»), NẠP LẠI bản ghi mới nhất (GetById — mốc mới vào `data.dto`, form đổ lại)
   * và trả null (footer không toast «đã lưu», không đóng, không đặt lỗi dưới ô). Bản ghi đã bị xoá ⇒ GetById báo «Dữ liệu không tồn tại». Tham số: `res` phong bì của Edit. Tác dụng phụ: GET GetById.
   */
  private async reloadAfterStale(res: unknown): Promise<null> {
    this.gSnack.warn({ title: this.responseAdapter.mutation(res).message ?? '' });
    await this.reloadDetailAfterCreate();   // «nạp lại chi tiết đúng như hộp Sửa» của lõi (detailApi + lastCallback)
    this.loadReferenceLock(true);           // ba ô khoá theo số dịch vụ MỚI (có thể đã phát sinh dịch vụ sau lúc mở hộp)
    this.cdr.markForCheck();
    return null;
  }

  /**
   * Máy chủ từ chối Sửa vì một trong ba thuộc tính khoá (KEY_ATTRIBUTE_LOCKED — `Field` = Nature / RequireRoom / PaymentKind, đua: có dịch vụ mới tham chiếu loại SAU lúc mở hộp khi ba ô còn mở): đếm lại để KHOÁ ba ô
   * và hiện ghi chú «Đã có N dịch vụ…», đồng thời chép lại giá trị gốc của ba ô (`loadReferenceLock(true)`); footer vẫn đặt lỗi máy chủ dưới ô cho tới khi khoá. Phản hồi thành công / lỗi khác ⇒ không làm gì.
   * Tham số: `result` phong bì của Edit. Tác dụng phụ: có thể gọi lại CountReferences.
   */
  private relockWhenAttributeLocked(result: unknown): void {
    const m = this.responseAdapter.mutation(result);
    const field = (m.field ?? '').trim();
    const name = field.charAt(0).toLowerCase() + field.slice(1);   // BE gắn tên thuộc tính PascalCase ⇒ tên ô camelCase
    if (!m.ok && (LOCKABLE_FIELDS as readonly string[]).includes(name)) this.loadReferenceLock(true);
  }

  /**
   * Cổng Ngừng sử dụng (R-02-09-16/17): đếm tham chiếu MỘT lần. Còn dịch vụ ĐANG Sử dụng (`activeCount` > 0) ⇒ CHẶN: đặt công tắc về Bật + nêu số dưới công tắc, KHÔNG hiện M4, KHÔNG ghi (trả 'cancelled').
   * Chỉ còn dịch vụ đã ngừng (tổng > 0) ⇒ hộp M4 «Bản ghi đang được N bản ghi khác sử dụng» + số theo từng bảng (ConfirmationDialog lõi, variant warn, dialog-md, «Xác nhận» / «Từ chối»); Từ chối ⇒ 'cancelled'. Không còn ⇒ 'proceed' không hộp.
   * Không đếm được (phong bì lỗi / dữ liệu lạ) ⇒ phong bì lỗi (fail-closed, KHÔNG ghi). Lỗi mạng / HTTP ⇒ ném nguyên lỗi cho footer.
   */
  private async checkDeactivate(): Promise<'proceed' | 'cancelled' | { status: boolean; message: string }> {
    const res = await firstValueFrom(this.service.countReferences(this.recordId));
    const read = readCountResponse<ServiceTypeReferenceCountDTO>(res, this.responseAdapter, this.translate.instant(COUNT_UNAVAILABLE_KEY));
    if (!read.ok) return this.errorResult(read.message);

    const active = sumActiveCount(read.rows);
    if (active > 0) {
      this.form.get('status')?.setValue(true);   // trước khi đặt câu: đổi giá trị xoá `statusBlockedMsg` (subscribe ở hàm dựng)
      this.statusBlockedMsg = this.translate.instant('service-type.deactivateBlocked', { n: active });
      this.cdr.markForCheck();
      return 'cancelled';
    }
    if (read.total === 0) return 'proceed';

    const data = buildCountConfirmData(read.rows, read.total, 'service-type.confirm.deactivate', this.translate,
      (row) => ({ table: this.referenceTableLabel(row.tableName ?? ''), n: row.count }));
    const ref = this.dialog.open(ConfirmationDialogComponent, { data, ...countConfirmDialogConfig() });
    return (await firstValueFrom(ref.afterClosed(), { defaultValue: false })) === true ? 'proceed' : 'cancelled';
  }

  // ── XOÁ (M3) ────────────────────────────────────────────────────────────────────────────────────────────────

  /**
   * Móc KIỂM TRƯỚC của `g-dialog-footer` (`[beforeDelete]`): đếm tham chiếu TRƯỚC khi hỏi xác nhận xoá (M3, R-02-09-19; helper lõi `deleteGate`). Còn dịch vụ (kể cả đã ngừng) ⇒ `{ ok: false, message }` — footer toast
   * «Không thể xóa vì đã có N bản ghi khác sử dụng», KHÔNG mở hộp xác nhận, KHÔNG xoá; không còn ⇒ `{ ok: true }` ⇒ hộp xác nhận chuẩn rồi `deleteApi` chuẩn. Không đếm được ⇒ chặn (fail-closed). Tác dụng phụ: gọi CountReferences (Index).
   */
  checkDelete = async (): Promise<DeleteGateResult> => {
    const id = this.recordId;
    if (!id) return { ok: false };
    if (this.hotelChanged) return { ok: false, message: this.hotelChangedResult().message };
    return this.refConfirm.deleteGate({ countApi: () => this.service.countReferences(id), blockedKey: 'service-type.deleteBlocked' });
  };

  /** Câu hỏi của hộp xác nhận xoá chuẩn của footer (M3): nêu tên loại dịch vụ đang sửa. */
  get deleteConfirmMessage(): string {
    return this.translate.instant('service-type.confirm.delete.message', { name: this.data?.dto?.name ?? this.form.get('name')?.value ?? '' });
  }

  /** Nhãn hiển thị của một bảng tham chiếu: tra khoá `service-type.refTable.<tableName>` (vd Service → «Dịch vụ»); chưa có khoá thì hiện nguyên tên bảng BE trả. Tham số: `tableName`. */
  private referenceTableLabel(tableName: string): string {
    const key = `service-type.refTable.${tableName}`;
    const label = this.translate.instant(key);
    return label && label !== key ? label : tableName;
  }
}
