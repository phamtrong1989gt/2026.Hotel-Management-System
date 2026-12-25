// night-check/e-invoice-log-night-check.component.ts — M7 «Hộp lọc hoá đơn cần xem lại» (screens.yaml EInvoiceLogNightCheckFilter; hộp tự dựng dialog-md, ba nút Đặt lại · Huỷ · Áp dụng theo khuôn filter-popup — UI-09-06-6).
// Ô: Loại kiểm (Không lọc · Lệch nguồn · Ký chưa phát hành quá 24 giờ · Nháp của đơn hoàn tất trong ngày) · Ngày D (chỉ Lệch nguồn / Nháp — mặc định ngày hệ thống) · Mốc ký đầu / cuối (chỉ Lệch nguồn,
// cùng MỘT hàng; lỗi «Ký từ lúc không được sau Ký đến lúc» đặt TRÊN CẢ HAI ô — validate chuẩn form, dev 2026-12-24) — R-09-06-10. «Áp dụng» KHÔNG khoá theo form: bấm khi sai ⇒ lõi đỏ ô + nhảy tới ô lỗi đầu.
// Không gọi máy chủ: trả giá trị cho M1 ghi vào bộ lọc. Đổi khách sạn THẬT SỰ khi hộp mở ⇒ đóng (A-145).

import { ChangeDetectionStrategy, Component, DestroyRef, ElementRef, Inject, Injector, OnInit } from '@angular/core';
import { AbstractControl, ValidationErrors } from '@angular/forms';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import type { ContextChange } from '@core/services/role-context.service';
import { SharedModule } from '@ui/shared.module';
import { focusFirstInvalid } from '@ui/dialogs/dialog-save-flow/focus-first-invalid';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { EInvoiceLogContextDTO, EInvoiceNightCheckValue, NIGHT_CHECK } from '../e-invoice-log.model';
import { EInvoiceLogService } from '../e-invoice-log.service';
import { dayBounds, followDay, hotelReallyChanged, signedRangeError } from '../e-invoice-log.util';

/** Validator của MỘT ô mốc ký: đọc ô kia và Loại kiểm qua `parent`; cùng lỗi trên cả hai ô (lõi tự đỏ ô + mang câu). */
const signedRangeValidator = (control: AbstractControl): ValidationErrors | null => {
  const parent = control.parent;
  if (!parent) return null;
  return signedRangeError(parent.get('nightCheckFilter')?.value, parent.get('signedFrom')?.value, parent.get('signedTo')?.value);
};

/** Dữ liệu mở hộp. */
export interface EInvoiceLogNightCheckData { value: EInvoiceNightCheckValue; context: EInvoiceLogContextDTO | null; }

@Component({
  selector: 'app-e-invoice-log-night-check',
  templateUrl: './e-invoice-log-night-check.component.html',
  imports: [SharedModule],
  providers: [EInvoiceLogService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class EInvoiceLogNightCheckComponent extends BaseDialogModuleComponent<EInvoiceLogNightCheckData, never, EInvoiceLogService> implements OnInit {
  override moduleName = 'EInvoiceLog';
  override modulePrefix = 'e-invoice-log';

  readonly NIGHT = NIGHT_CHECK;
  private closed = false;
  private readonly destroyRef: DestroyRef;
  /** Ngày D trước lần đổi gần nhất — mốc ký chỉ đi theo ngày mới khi còn là mốc mặc định của ngày này (R-09-06-10). */
  private previousDay: unknown = null;
  private readonly openedDepartment: number;
  private readonly hostElement: ElementRef<HTMLElement>;

  /** Gắn dịch vụ (lớp nền đòi) và hộp; dựng form từ giá trị đang lọc. */
  constructor(dialogRef: MatDialogRef<EInvoiceLogNightCheckComponent>, @Inject(MAT_DIALOG_DATA) public override data: { dto: EInvoiceLogNightCheckData; roleKey: any }, injector: Injector) {
    super(injector, EInvoiceLogService, dialogRef);
    this.destroyRef = injector.get(DestroyRef);
    this.destroyRef.onDestroy(() => { this.closed = true; });
    this.openedDepartment = this.roleContext.currentDepartment;
    this.hostElement = injector.get(ElementRef);
    const v = data.dto.value;
    this.form = this.fb.group({
      nightCheckFilter: [v.nightCheckFilter ?? NIGHT_CHECK.None],
      nightCheckDate: [v.nightCheckDate],
      signedFrom: [v.signedFrom, [signedRangeValidator]],
      signedTo: [v.signedTo, [signedRangeValidator]],
    });
  }

  /** Khởi tạo: dựng controlOptions; đổi Ngày D ⇒ hai mốc ký đi theo ngày mới trừ khi người dùng đã tự sửa (R-09-06-10). */
  ngOnInit(): void {
    this.initFormWithDto();
    this.previousDay = this.form.get('nightCheckDate')?.value;
    // Cặp ô: ô này đổi ⇒ kiểm lại ô kia; đổi Loại kiểm ⇒ kiểm lại cả hai (validate chuẩn form, mục 2).
    this.form.get('signedFrom')?.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.form.get('signedTo')?.updateValueAndValidity({ emitEvent: false }));
    this.form.get('signedTo')?.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.form.get('signedFrom')?.updateValueAndValidity({ emitEvent: false }));
    this.form.get('nightCheckFilter')?.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.revalidateRange());
    this.revalidateRange();
    this.form.get('nightCheckDate')?.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((day) => {
      const next = followDay({ signedFrom: this.form.get('signedFrom')?.value ?? null, signedTo: this.form.get('signedTo')?.value ?? null }, this.previousDay, day);
      this.previousDay = day;
      this.form.patchValue(next, { emitEvent: false });
      this.revalidateRange();
    });
  }

  /** Kiểm lại cả hai ô mốc (sau khi dựng form, đổi Loại kiểm, hoặc ghi giá trị không phát sự kiện). */
  private revalidateRange(): void {
    this.form.get('signedFrom')?.updateValueAndValidity({ emitEvent: false });
    this.form.get('signedTo')?.updateValueAndValidity({ emitEvent: false });
  }

  /** Mục ô chọn Loại kiểm (đã dịch). */
  get filterItems(): { id: number; name: string }[] {
    return Object.values(NIGHT_CHECK).map((id) => ({ id, name: this.translate.instant(`e-invoice-log.nightCheckFilters.${id}`) }));
  }

  /** Loại kiểm đang chọn. */
  get filter(): number { return Number(this.form.get('nightCheckFilter')?.value ?? NIGHT_CHECK.None); }
  /** Hiện ô Ngày D (Lệch nguồn / Nháp của đơn hoàn tất). */
  get showDate(): boolean { return this.filter === NIGHT_CHECK.SourceMismatch || this.filter === NIGHT_CHECK.DraftOfCompletedOrder; }
  /** Hiện hai mốc ký (Lệch nguồn). */
  get showSigned(): boolean { return this.filter === NIGHT_CHECK.SourceMismatch; }

  /** «Đặt lại»: về Không lọc + mặc định của ngữ cảnh (ngày hệ thống). */
  reset(): void {
    const day = this.data.dto.context?.nightCheckDate ?? null;
    this.form.patchValue({ nightCheckFilter: NIGHT_CHECK.None, nightCheckDate: day }, { emitEvent: false });
    this.form.patchValue(dayBounds(day), { emitEvent: false });
    this.previousDay = day;   // đổi Ngày D tiếp theo vẫn kéo hai mốc mặc định
    this.revalidateRange();
  }

  /** «Áp dụng»: còn ô sai ⇒ lõi hiện MỌI lỗi dưới ô + đưa con trỏ tới ô lỗi đầu (không khoá nút theo form); hợp lệ ⇒ trả giá trị cho M1. */
  async apply(): Promise<void> {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      this.cdr.detectChanges();
      await focusFirstInvalid(this.hostElement.nativeElement);
      return;
    }
    const v = this.form.getRawValue();
    this.close({ nightCheckFilter: Number(v.nightCheckFilter ?? NIGHT_CHECK.None), nightCheckDate: v.nightCheckDate ?? null, signedFrom: v.signedFrom ?? null, signedTo: v.signedTo ?? null } as EInvoiceNightCheckValue);
  }

  /** «Huỷ» / ×: đóng không đổi gì. */
  cancel(): void { this.close(null); }

  /** Khách sạn THẬT SỰ đổi khi hộp đang mở ⇒ đóng (A-145 / A-146). */
  protected override onContextChanged(change: ContextChange): void {
    super.onContextChanged(change);
    if (!hotelReallyChanged(change.kind, this.closed, this.openedDepartment, this.roleContext.currentDepartment)) return;
    this.closed = true;
    this.close(null);
  }
}
