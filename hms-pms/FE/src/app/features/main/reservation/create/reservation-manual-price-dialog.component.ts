// create/reservation-manual-price-dialog.component.ts — hộp nhỏ «Giá tay — ‹loại phòng›» (dialog-md) mở từ nút ✎ ở ô giá của bảng chọn phòng (dev 2026-12-03, dòng 23 — thay khối giá tay
// dưới bảng, khó để ý). Hiện giá bảng giá đang áp; ô Giá nhập tay (gồm thuế phí)* + Lý do*; kiểm NGAY trong hộp (`manualPriceError` — cùng luật lệnh tạo đơn R-06-02-12/13).
// Nút: Huỷ (không đổi gì) · Bỏ giá tay (chỉ khi dòng đang có giá tay) · Áp dụng (chính). KHÔNG gọi API — kết quả trả về hộp Tạo đơn (`ManualPriceResult`); Lưu đơn vẫn kiểm lại.
import { ChangeDetectionStrategy, Component, Inject, Injector, OnInit } from '@angular/core';
import { AbstractControl, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { SharedModule } from '@ui/shared.module';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { ReservationDTO } from '../reservation.model';
import { ReservationService } from '../reservation.service';
import { ManualPriceResult, createFieldError, manualPriceError } from '../reservation.create.util';

/** Dữ liệu mở hộp giá tay của MỘT dòng loại phòng. */
export interface ReservationManualPriceData {
  modulePrefix: string;
  roomTypeName: string;
  /** Giá bảng giá đang áp (chữ đã định dạng, vd «900.000» / «từ 1.100.000») hoặc null = chưa có giá. */
  priceText: string | null;
  /** Dòng đang có giá tay (hiện nút «Bỏ giá tay»). */
  hasManual: boolean;
  manualPrice: unknown;
  manualPriceReason: unknown;
}

@Component({
  selector: 'app-reservation-manual-price-dialog',
  templateUrl: './reservation-manual-price-dialog.component.html',
  imports: [SharedModule],
  providers: [ReservationService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class ReservationManualPriceDialogComponent extends BaseDialogModuleComponent<ReservationDTO, unknown, ReservationService> implements OnInit {
  override moduleName = 'Reservation';
  override modulePrefix = 'reservation';
  /** Dựng form hai ô (giá — bắt buộc, lý do — bắt buộc ≤ 500) với giá trị giá tay hiện có của dòng. */
  constructor(
    dialogRef: MatDialogRef<ReservationManualPriceDialogComponent, ManualPriceResult>,
    @Inject(MAT_DIALOG_DATA) public override data: ReservationManualPriceData,
    injector: Injector,
  ) {
    super(injector, ReservationService, dialogRef);
    this.form = this.fb.group({
      // Vòng 9 (dev 2026-12-04 «LUÔN ƯU TIÊN validate CHUẨN FORM»): luật giá tay R-06-02-12/13 = VALIDATOR của ô — lỗi đỏ trên ô, không hộp.
      manualPrice: [data.manualPrice ?? null, [Validators.required, (ctl: AbstractControl) => (manualPriceError(ctl.value, 'x') === 'manualPrice' ? createFieldError('manualPrice') : null)]],
      manualPriceReason: [data.manualPriceReason ?? '', [Validators.required, Validators.maxLength(500), (ctl: AbstractControl) => (manualPriceError(0, ctl.value) === 'manualReason' ? createFieldError('manualReason', 'required') : null)]],
    });
  }

  /** Dựng nhãn hai ô theo khoá i18n của giá tay. */
  ngOnInit(): void {
    this.initFormWithDto();
    if (this.controlOptions?.manualPrice) this.controlOptions.manualPrice.label = 'reservation.form.line.manualPrice';
    if (this.controlOptions?.manualPriceReason) this.controlOptions.manualPriceReason.label = 'reservation.form.line.manualPriceReason';
  }

  /** Áp dụng: còn lỗi ⇒ đánh dấu MỌI ô đã chạm (lỗi đỏ trên ô), không đóng; hợp lệ ⇒ đóng hộp với giá + lý do. */
  applyPrice(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    const v = this.form.getRawValue();
    this.dialogRef?.close({ action: 'apply', price: Number(v.manualPrice), reason: String(v.manualPriceReason ?? '') } satisfies ManualPriceResult);
  }

  /** Bỏ giá tay của dòng (dòng quay về giá bảng giá). */
  remove(): void { this.dialogRef?.close({ action: 'remove' } satisfies ManualPriceResult); }

  /** Huỷ: không đổi gì. */
  cancel(): void { this.dialogRef?.close(null); }
}
