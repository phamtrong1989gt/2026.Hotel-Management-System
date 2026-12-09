// edit/shift-definition-edit.component.ts — S2 «Hộp thêm / sửa ca» (screens.yaml ShiftDefinitionForm: form-dialog dual, dialog-md; F-10-09 M10-F09-ADD / EDIT) + hộp xác nhận M3 (ShiftDefinitionUsedConfirm, extraScreens STUB).
// Bốn ô: Tên* (≤ 100) · Giờ bắt đầu* · Giờ kết thúc* (ô giờ lõi `ct-field type="time"`, chuỗi HH:mm — fe-patterns B27 mục 1) · Thứ tự* (0..9999; Thêm: điền sẵn GetNextOrder). KHÔNG công tắc Trạng thái (đổi bằng nút ở dòng), KHÔNG Xoá, KHÔNG «Lưu và thêm mới».
// CHỐNG GỬI TRÙNG (R-10-09-15): MỘT `RequestId` cho MỖI lần mở hộp, GIỮ khi bấm lại sau lỗi mạng / lỗi bị từ chối; sinh MỚI sau Thành công hoặc ERR-STATE. Gửi lại cùng RequestId đã Thành công ⇒ máy chủ trả Status true + IsDuplicate ⇒ coi là thành công CHỈ KHI nội dung form khớp ca trả về; khác ⇒ báo «kiểm lại» + nạp lại (lessons #22). «Lưu» giữ hộp ⇒ gốc `data.dto` = ca máy chủ trả (mốc MỚI).
// KHOÁ LẠC QUAN (R-10-09-16): `expectedUpdatedDate` = `updatedDate` NGUYÊN CHUỖI của bản ghi lúc mở (GetById nạp lại bản MỚI NHẤT khi Sửa). ERR-STATE ⇒ hiện câu của máy chủ, NẠP LẠI bản ghi (bỏ giá trị đang gõ — «tải lại rồi làm lại»), RequestId mới.
// XÁC NHẬN ConfirmUsed (R-10-09-13 / UI-10-09-4): Sửa ĐỔI Tên / Giờ của ca đã được chọn ở ≥ 1 ca làm việc ⇒ hộp M3 «Ca này đã được chọn ở [n] ca làm việc…» (Lưu / Hủy) rồi gửi `confirmUsed = true`; Hủy ⇒ không ghi, giữ hộp. Máy chủ đòi xác nhận
// (UsedCount đổi giữa lúc mở và lúc lưu ⇒ USED_CONFIRM_REQUIRED, KHÔNG lưu) ⇒ hỏi lại với số MỚI rồi gửi lại CÙNG RequestId. Chỉ đổi Thứ tự thì KHÔNG hỏi. Lỗi theo ô của máy chủ (NAME_DUPLICATE · TIME_*) ⇒ trả phong bì lỗi cho footer đặt khoá `server` dưới đúng ô.
// ĐỔI KHÁCH SẠN khi hộp mở (A-140 C7 / A-145): đơn vị khác lúc mở ⇒ `hotelChanged` — mọi lệnh Thêm / Sửa (kiểm lại SAU MỖI await: hộp M3, lần hỏi lại) trả câu `shift-definition.hotelChanged`, KHÔNG gửi; không điền Thứ tự / nạp lại ca của khách sạn cũ.
// ⚠️ ngOnInit KHÔNG `override` (base dialog không khai ngOnInit — noImplicitOverride).

import { Component, OnInit, Inject, Injector, ChangeDetectionStrategy, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatDialogRef, MAT_DIALOG_DATA } from '@angular/material/dialog';
import { AbstractControl, FormGroup, ValidationErrors, ValidatorFn, Validators } from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import { notBlank, rangeWithMessage } from '@core/utils/field-validators.util';
import { SharedModule } from '@ui/shared.module';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { ConfirmationDialogComponent, type ConfirmationDialogData } from '@ui/dialogs/confirmation/confirmation.component';
import {
  SHIFT_DEFINITION_NAME_MAX, SHIFT_DEFINITION_ORDER_MAX, SHIFT_DEFINITION_ORDER_MIN,
  ShiftDefinitionCommand, ShiftDefinitionDTO, ShiftDefinitionNextOrderDTO, ShiftDefinitionRoleKeys,
} from '../shift-definition.model';
import { ShiftDefinitionService } from '../shift-definition.service';
import {
  applySaveResult, buildCreatePayload, buildEditPayload, duplicateNotice, isIntegerOrBlank, isUnchanged, needsConfirmUsed, newRequestId, normalizeTime, overnightKind, readSaveOutcome,
  usedCountOf, type ShiftFormValues,
} from '../shift-definition.util';
import { sameHotel } from '../../../shared/catalog-edit-stamp.util';
import type { ContextChange } from '@core/services/role-context.service';

/** Dữ liệu hộp do `openEditDialog` của lớp nền truyền vào. */
interface ShiftDefinitionEditData {
  command: ShiftDefinitionCommand | null;
  dto: ShiftDefinitionDTO | null;
  roleKey: ShiftDefinitionRoleKeys;
  modulePrefix: string;
  moduleName: string;
  tableColumnSettingKey: string;
  historyObjectNames?: string[];
}

/** Ô giờ: chuỗi «HH:mm» hợp lệ (00:00..23:59); ô trống để `Validators.required` báo. Sai ⇒ câu «Giờ phải từ 00:00 đến 23:59.» hiện dưới ô (lõi tự hiện lỗi mang `messageKey`). */
const timeFormat: ValidatorFn = (c: AbstractControl): ValidationErrors | null => {
  const v = c.value;
  if (v === null || v === undefined || (typeof v === 'string' && v.trim() === '')) return null;
  return normalizeTime(v) === null ? { timeFormat: { messageKey: 'shift-definition.err.timeInvalid' } } : null;
};

/** Thứ tự là số NGUYÊN (R-10-09-9; hàm thuần `isIntegerOrBlank`): 1.5 / chữ ⇒ cùng câu «Thứ tự phải là số nguyên từ 0 đến 9999.»; ô trống để `Validators.required` báo. */
const integerOrder: ValidatorFn = (c: AbstractControl): ValidationErrors | null =>
  isIntegerOrBlank(c.value) ? null : { orderInteger: { messageKey: 'shift-definition.err.orderInvalid', params: { min: SHIFT_DEFINITION_ORDER_MIN, max: SHIFT_DEFINITION_ORDER_MAX } } };

/** Giờ kết thúc KHÁC giờ bắt đầu (R-10-09-7): lỗi ở ô Giờ kết thúc. */
const endAfterStart: ValidatorFn = (c: AbstractControl): ValidationErrors | null => {
  const end = normalizeTime(c.value);
  const start = normalizeTime(c.parent?.get('startTime')?.value);
  return end !== null && start !== null && end === start ? { timeEqual: { messageKey: 'shift-definition.err.timeEqual' } } : null;
};

@Component({
  selector: 'app-shift-definition-edit',
  templateUrl: './shift-definition-edit.component.html',
  imports: [SharedModule],
  providers: [ShiftDefinitionService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class ShiftDefinitionEditComponent
  extends BaseDialogModuleComponent<ShiftDefinitionDTO, ShiftDefinitionCommand, ShiftDefinitionService>
  implements OnInit {

  override modulePrefix = 'shift-definition';

  private readonly destroyRef = inject(DestroyRef);

  /** Câu lỗi CHẶN của máy chủ không gắn ô (ERR-STATE · USED_CONFIRM_REQUIRED còn lại …) — `g-note` tông lỗi ĐẦU thân; '' khi không có. Giá trị đã nhập được GIỮ nguyên (trừ ERR-STATE: nạp lại bản ghi). */
  blockError = '';

  /** Mã ý định thao tác của lần mở hộp này (R-10-09-15): sinh MỘT lần, giữ khi bấm lại, đổi sau Thành công / ERR-STATE. */
  private requestId = newRequestId();

  // ── ĐỔI KHÁCH SẠN KHI HỘP ĐANG MỞ (A-140 C7 / A-145, lessons #25 — khuôn zone-edit / booking-status-edit) ──────────────

  /** Đơn vị của vai trò LÚC MỞ hộp — máy chủ suy khách sạn từ đơn vị (A-83), nên đơn vị đổi = khách sạn đổi. */
  private readonly openedDepartment = this.roleContext.currentDepartment;

  /** Khách sạn đã đổi sau khi mở hộp ⇒ KHÔNG gửi Thêm / Sửa nào nữa (ca + Thứ tự điền sẵn thuộc khách sạn cũ); người dùng đóng hộp rồi mở lại từ danh sách. */
  hotelChanged = false;

  /** Ngữ cảnh đổi khi hộp đang mở (lõi gọi): CHỈ khi khách sạn THẬT SỰ đổi (`account` + đơn vị khác lúc mở) mới bật `hotelChanged`; làm mới tài khoản cùng đơn vị ⇒ bỏ qua. Tham số: `change` sự kiện ngữ cảnh. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account' && !sameHotel(this.openedDepartment, this.roleContext.currentDepartment)) this.hotelChanged = true;
  }

  /** Phong bì lỗi «khách sạn đã đổi» cho footer (toast, giữ hộp, không ghi). */
  private hotelChangedResult(): { status: boolean; message: string } {
    return this.errorResult(this.translate.instant('shift-definition.hotelChanged'));
  }

  /** Dựng hộp: gắn dialogRef + dữ liệu của lớp nền và khai form (Tên · Giờ bắt đầu · Giờ kết thúc · Thứ tự) kèm luật cấp form «chưa đổi gì ⇒ khoá Lưu». */
  constructor(
    dialogRef: MatDialogRef<ShiftDefinitionEditComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: ShiftDefinitionEditData,
    injector: Injector,
  ) {
    super(injector, ShiftDefinitionService, dialogRef);   // TOKEN lớp service (base tự injector.get) — KHÔNG truyền instance
    this.form = this.fb.group({
      id: [0],
      name: [null, [Validators.required, notBlank, Validators.maxLength(SHIFT_DEFINITION_NAME_MAX)]],      // R-10-09-4
      startTime: [null, [Validators.required, timeFormat]],                                                   // R-10-09-6
      endTime: [null, [Validators.required, timeFormat, endAfterStart]],                                       // R-10-09-6 / 7
      order: [null, [Validators.required, integerOrder, rangeWithMessage(SHIFT_DEFINITION_ORDER_MIN, SHIFT_DEFINITION_ORDER_MAX, 'shift-definition.err.orderInvalid')]],   // R-10-09-9 — số NGUYÊN 0..9999 (1.5 ⇒ lỗi, không để máy chủ cắt)
    }, { validators: [(group: AbstractControl) => this.unchangedError(group)] });   // FORM-REQ-NA: «chưa đổi gì» chỉ khoá nút Lưu khi Sửa; các ô bắt buộc tự có Validators.required trên FormControl
  }

  /** Khởi tạo hộp: nạp bản ghi MỚI NHẤT khi Sửa (GetById của lớp nền), nối đổi giờ bắt đầu ⇒ kiểm lại giờ kết thúc, điền sẵn Thứ tự khi Thêm. */
  ngOnInit() {
    this.initFormWithDto((form, data) => { }, (form, rs, data) => this.form.updateValueAndValidity(), ShiftDefinitionCommand);
    this.form.get('startTime')?.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.form.get('endTime')?.updateValueAndValidity({ emitEvent: false }));
    if (!this.isEdit) this.loadNextOrder();
  }

  /** Đang Sửa một ca đã có (có `dto`)? */
  get isEdit(): boolean {
    return !!this.data?.dto?.id;
  }

  /** Luật cấp FORM: Sửa mà chưa đổi gì ⇒ khoá nút Lưu (F-10-09 luồng Sửa bước 2). */
  private unchangedError(group: AbstractControl): ValidationErrors | null {
    return this.isEdit && isUnchanged(this.data?.dto, (group as FormGroup).getRawValue() as ShiftFormValues) ? { unchanged: true } : null;
  }

  /** Tiêu đề hộp: «Thêm ca» / «Sửa ca [Tên]». */
  get titleText(): string {
    return this.isEdit ? this.translate.instant('shift-definition.modalEdit', { name: this.data?.dto?.name ?? '' }) : this.translate.instant('shift-definition.modalCreate');
  }

  /** Số ca làm việc đã chọn ca này (từ GetById lúc mở) — cho g-note thông tin (UI-10-09-9). */
  get usedCount(): number {
    return usedCountOf(this.data?.dto?.usedCount);
  }

  /** Dòng chỉ đọc dưới hai ô giờ: «Ca qua nửa đêm: từ [bắt đầu] tới [kết thúc] sáng hôm sau» / «Ca trong ngày» / '' khi chưa đủ giờ hợp lệ. */
  get overnightText(): string {
    const start = this.form.get('startTime')?.value;
    const end = this.form.get('endTime')?.value;
    const kind = overnightKind(start, end);
    if (kind === 'overnight') return this.translate.instant('shift-definition.note.overnight', { start: normalizeTime(start), end: normalizeTime(end) });
    return kind === 'sameDay' ? this.translate.instant('shift-definition.note.sameDay') : '';
  }

  /** Thêm: điền sẵn Thứ tự = lớn nhất + 1 (GET GetNextOrder) — CHỈ khi ô còn trống (không đè số người dùng đã gõ). Lỗi ⇒ để trống, người dùng tự nhập. */
  private loadNextOrder(): void {
    this.service.getNextOrder().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (res) => {
        const payload = !this.hotelChanged && this.responseAdapter.mutation(res).ok ? this.responseAdapter.payload<ShiftDefinitionNextOrderDTO>(res) : null;   // khách sạn đổi trong lúc chờ ⇒ không điền Thứ tự của khách sạn khác
        const ctrl = this.form.get('order');
        if (payload && typeof payload.order === 'number' && ctrl && (ctrl.value === null || ctrl.value === '')) ctrl.setValue(payload.order);
        this.cdr.markForCheck();
      },
      error: () => this.cdr.markForCheck(),
    });
  }

  /**
   * Móc của lõi sau «Lưu và thêm mới» (chỉ Thêm): form về giá trị lúc mở (Thứ tự TRỐNG — do GetNextOrder điền SAU khi hộp mở, không nằm trong ảnh chụp lúc mở) ⇒ bỏ câu chặn cũ và điền lại Thứ tự MỚI.
   * RequestId đã được `finish` đổi mới sau lượt thành công (R-10-09-15). Tác dụng phụ: GET /GetNextOrder.
   */
  afterResetForNext(): void {
    this.blockError = '';
    if (!this.isEdit) this.loadNextOrder();
  }

  /**
   * Lưu CHUẨN của hộp (ghi đè saveApi của base) cho `g-dialog-footer`: form không hợp lệ ⇒ phong bì lỗi (footer toast, KHÔNG gửi); còn lại Thêm / Sửa với RequestId của lần mở hộp.
   * Trả về: phong bì thành công (footer toast + đóng + danh sách nạp lại), phong bì lỗi THEO Ô (footer đặt khoá `server` dưới ô) hoặc `null` khi lỗi hiện ở `g-note` / người dùng Hủy xác nhận.
   */
  override saveApi = (isEdit: boolean): any => {
    if (this.hotelChanged) return this.hotelChangedResult();
    if (!this.form?.valid) return this.errorResult(this.translate.instant('validate.format'));
    return isEdit ? this.submitEdit(false) : this.submitCreate();
  };

  /** Gửi Thêm (CreateShiftDefinition) với RequestId của lần mở hộp rồi đọc kết quả bằng `finish`. Trả về như `saveApi`. Khách sạn đã đổi ⇒ không gửi. */
  private async submitCreate(): Promise<any> {
    if (this.hotelChanged) return this.hotelChangedResult();
    this.blockError = '';
    const raw = this.form.getRawValue() as ShiftFormValues;
    const res = await firstValueFrom(this.service.createShiftDefinition(buildCreatePayload(raw, this.requestId)));
    return this.finish(res, raw);
  }

  /** Gửi Sửa; `confirmed` = người dùng đã bấm Lưu ở hộp xác nhận (hoặc ca chưa được chọn). Trả về như `saveApi`. Kiểm `hotelChanged` lại SAU MỖI `await` (hộp xác nhận M3 có thể mở lâu — lessons #25). */
  private async submitEdit(confirmed: boolean): Promise<any> {
    if (this.hotelChanged) return this.hotelChangedResult();
    this.blockError = '';
    const raw = this.form.getRawValue() as ShiftFormValues;
    let confirmUsed = confirmed;
    if (!confirmUsed && needsConfirmUsed(this.data.dto, raw)) {
      if (!(await this.askConfirmUsed(this.usedCount))) return null;   // Hủy ⇒ không ghi, giữ hộp Sửa
      if (this.hotelChanged) return this.hotelChangedResult();         // khách sạn đổi trong lúc hỏi M3 ⇒ không gửi
      confirmUsed = true;
    }
    const res = await firstValueFrom(this.service.editShiftDefinition(buildEditPayload(raw, this.data.dto, this.requestId, confirmUsed)));
    const outcome = readSaveOutcome(res);
    if (outcome.needsConfirm) {
      // UsedCount đổi giữa lúc mở và lúc lưu ⇒ máy chủ KHÔNG ghi, KHÔNG lưu RequestId: hỏi lại với số MỚI rồi gửi lại CÙNG RequestId (R-10-09-13).
      if (this.hotelChanged) return this.hotelChangedResult();
      if (this.data.dto) this.data.dto = { ...this.data.dto, usedCount: outcome.usedCount };
      if (!(await this.askConfirmUsed(outcome.usedCount))) return null;
      return this.submitEdit(true);   // đầu hàm kiểm lại `hotelChanged` (đổi trong lúc hỏi lần hai ⇒ không gửi)
    }
    return this.finish(res, raw);
  }

  /**
   * Đọc kết quả chung (hàm thuần `applySaveResult`): sinh RequestId MỚI sau Thành công / ERR-STATE; Thành công khi Sửa ⇒ GÁN `data.dto` = ca máy chủ trả (mốc `updatedDate` MỚI — phản hồi Edit
   * `{ item, resultCode }` không có `id` ở gốc nên footer lõi KHÔNG tự thay; giữ bản cũ ⇒ «Lưu» lần hai gửi mốc cũ ⇒ ERR-STATE, mất thay đổi) rồi kiểm lại luật «chưa đổi gì ⇒ khoá Lưu»;
   * ERR-DUP mà nội dung form KHÁC ca máy chủ trả ⇒ KHÔNG coi là đã lưu: g-note «yêu cầu trước đã được xử lý — hãy kiểm lại» + nạp lại (lessons #22); ERR-STATE ⇒ g-note + NẠP LẠI bản ghi;
   * lỗi theo ô ⇒ trả phong bì cho footer; lỗi khác ⇒ g-note. Tham số: `res` phong bì; `raw` giá trị form ĐÃ gửi.
   */
  private finish(res: unknown, raw: ShiftFormValues): any {
    const step = applySaveResult(this.data?.dto, raw, res);
    const outcome = step.outcome;
    if (outcome.renewRequestId) this.requestId = newRequestId();
    if (step.duplicateMismatch) {
      const notice = duplicateNotice(outcome.item, this.isEdit);   // Thêm: nêu RÕ ca lần gửi trước đã tạo ⇒ không vô tình tạo ca thứ hai (review A-140)
      this.blockError = this.translate.instant(notice.key, notice.params);
      if (this.isEdit) this.reloadRecord();
      this.cdr.markForCheck();
      return null;
    }
    if (outcome.ok) {
      if (this.isEdit && step.dto) {
        this.data.dto = step.dto;   // gốc MỚI cho lần «Lưu» kế (mốc + luật «chưa đổi gì»)
        this.form.updateValueAndValidity();
        this.cdr.markForCheck();
      }
      return res;
    }
    if (outcome.errState) {
      this.blockError = outcome.message || this.translate.instant('shift-definition.stateChanged');
      if (this.isEdit) this.reloadRecord();   // «tải lại rồi làm lại»: bản ghi mới nhất + mốc mới
      this.cdr.markForCheck();
      return null;
    }
    if (outcome.field !== '' && this.form.get(outcome.field.charAt(0).toLowerCase() + outcome.field.slice(1))) return res;   // NAME_DUPLICATE · TIME_* · ORDER_INVALID ⇒ lỗi dưới đúng ô (footer đặt khoá `server`)
    this.blockError = outcome.message || this.translate.instant('shift-definition.saveFailed');
    this.cdr.markForCheck();
    return null;
  }

  /** Nạp lại ca MỚI NHẤT (GetById của lớp nền — cập nhật `data.dto` + form) rồi kiểm lại luật cấp form. Tác dụng phụ: GET GetById. */
  private reloadRecord(): void {
    if (this.hotelChanged) return;   // ca thuộc khách sạn cũ: GetById sẽ bị chặn 403 ⇒ không nạp (A-145)
    this.initFormWithDto((form, data) => { }, (form, rs, data) => this.form.updateValueAndValidity(), ShiftDefinitionCommand);
  }

  /** Hộp M3 «Lưu thay đổi của ca [Tên]?» — Lưu (chính, không nguy hiểm) / Hủy. Trả về: true khi bấm Lưu. */
  private async askConfirmUsed(n: number): Promise<boolean> {
    const name = (this.form.get('name')?.value ?? this.data?.dto?.name ?? '') as string;
    const data: ConfirmationDialogData = {
      title: this.translate.instant('shift-definition.confirmUsed.title', { name: name.trim() }),
      message: this.translate.instant('shift-definition.confirmUsed.message', { n }),
      variant: 'warn',
      icon: 'info',
      okLabel: this.translate.instant('shift-definition.confirmUsed.ok'),
      okColor: 'primary',
      cancelLabel: this.translate.instant('shift-definition.confirmUsed.cancel'),
    };
    return (await firstValueFrom(this.dialog.open(ConfirmationDialogComponent, { data, disableClose: true, autoFocus: false, panelClass: ['dialog-md', 'dialog-confirmation'] }).afterClosed(), { defaultValue: false })) === true;
  }
}
