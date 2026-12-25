// rate-bulk/service-rate-bulk.component.ts — hộp NHẬP MỘT giá trị của «Đổi thuế suất hàng loạt» / «Đổi phí dịch vụ hàng loạt» (screens.yaml extraScreens ServiceRateBulkConfirm, bước nhập; prep-prompt mục 4; GAP G1 — khung CHƯA có hàng loạt
// «nhập một giá trị» ⇒ phương án gần nhất TRONG khung: hộp nhỏ này + hộp xác nhận lõi + `runBulk`). Gen bởi fe-developer (extends BaseDialogModuleComponent chỉ để dùng `controlOptions` / `hasRole`; KHÔNG gọi API).
//   • Một ô số: Thuế suất (%) hoặc Phí dịch vụ (%) — 0–100, ≤ 2 chữ số thập phân (`ct-money maxDecimals=2`, hậu tố «%»), bắt buộc, KHÔNG điền sẵn. Nút «Tiếp tục» KHÔNG xám theo lỗi nhập (dev 2026-12-24, review UX S5b — chuẩn lõi): bấm khi ô chưa hợp lệ ⇒ hiện lỗi dưới ô + nhảy tới ô (`focusFirstInvalid`); hợp lệ ⇒ ĐÓNG hộp và trả `{ value }` cho màn danh sách,
//     màn mở hộp XÁC NHẬN riêng (nêu số dòng + giá trị cũ → mới + dòng Payment sẽ bị bỏ qua) rồi mới gọi BatchSetTaxRate / BatchSetServiceCharge. «Đóng» ⇒ trả rỗng, KHÔNG ghi gì.
//   • Máy chủ vẫn kiểm lại miền (TAX_RATE_INVALID / SERVICE_CHARGE_RANGE) và từ chối cả lô khi sai — giao diện chỉ là lớp đầu.
// ⚠️ ngOnInit KHÔNG `override` (base dialog không khai ngOnInit — noImplicitOverride).

import { Component, OnInit, Inject, Injector, ChangeDetectionStrategy, ElementRef, inject } from '@angular/core';
import { MatDialogRef, MAT_DIALOG_DATA } from '@angular/material/dialog';
import { Validators } from '@angular/forms';
import { rangeWithMessage } from '@core/utils/field-validators.util';
import { SharedModule } from '@ui/shared.module';
import { focusFirstInvalid } from '@ui/dialogs/dialog-save-flow/focus-first-invalid';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { SERVICE_RATE_MAX, SERVICE_RATE_MIN, ServiceCommand, ServiceDTO } from '../service.model';
import { ServiceService } from '../service.service';
import { parseRateValue } from '../service-payload.util';

@Component({
  selector: 'app-service-rate-bulk',
  templateUrl: './service-rate-bulk.component.html',
  imports: [SharedModule],
  providers: [ServiceService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class ServiceRateBulkComponent
  extends BaseDialogModuleComponent<ServiceDTO, ServiceCommand, ServiceService>
  implements OnInit {

  override modulePrefix = 'service';

  /** Khung hộp (gốc vùng tìm ô lỗi đầu cho `focusFirstInvalid`). */
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);

  /** Dựng hộp: gắn service + dialogRef vào base và khai MỘT ô số `rateValue` (bắt buộc, 0–100, không điền sẵn). `data.field` = cột sẽ đổi (`taxRate` | `serviceCharge`), `data.count` = số dòng đã chọn. */
  constructor(
    dialogRef: MatDialogRef<ServiceRateBulkComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: { field: 'taxRate' | 'serviceCharge'; count: number },
    injector: Injector,
  ) {
    super(injector, ServiceService, dialogRef);   // TOKEN lớp service (base tự injector.get) — KHÔNG truyền instance
    const rangeKey = data.field === 'taxRate' ? 'service.taxRateRange' : 'service.serviceChargeRange';
    this.form = this.fb.group({
      rateValue: [null, [Validators.required, rangeWithMessage(SERVICE_RATE_MIN, SERVICE_RATE_MAX, rangeKey)]],   // R-02-10-10/11 · 0–100, ≤ 2 chữ số thập phân (ô tiền maxDecimals 2)
    });
  }

  /** Khởi tạo form của hộp: không có bản ghi nên base chỉ dựng `controlOptions` (nhãn / dấu * của ô). */
  ngOnInit() {
    this.initFormWithDto();
  }

  /** Khoá i18n của nhãn ô và tiêu đề theo cột đang đổi: «Thuế suất» hoặc «Phí dịch vụ». */
  get fieldKey(): string {
    return this.data.field === 'taxRate' ? 'service.taxRate' : 'service.serviceCharge';
  }

  /** Tiêu đề hộp đã dịch: «Đổi thuế suất hàng loạt» / «Đổi phí dịch vụ hàng loạt». */
  get titleText(): string {
    return this.translate.instant(this.data.field === 'taxRate' ? 'service.bulkSetTaxRate' : 'service.bulkSetServiceCharge');
  }

  /** Dòng hướng dẫn dưới tiêu đề: «Giá trị mới áp cho N dịch vụ đã chọn …» (nêu dịch vụ Thanh toán sẽ bị bỏ qua). */
  get hintText(): string {
    return this.translate.instant('service.rateBulk.hint', { n: this.data.count });
  }

  /** Hiện mọi lỗi dưới ô (`markAllAsTouched`), vẽ lại rồi đưa con trỏ tới ô lỗi ĐẦU bằng `focusFirstInvalid` của lõi. */
  private async revealErrors(): Promise<void> {
    this.form.markAllAsTouched();
    this.cdr.detectChanges();
    await focusFirstInvalid(this.host.nativeElement, { form: this.form, beforeFocus: () => this.cdr.detectChanges() });
  }

  /** Bấm «Tiếp tục»: đóng hộp và trả `{ value }` cho màn danh sách; giá trị chưa hợp lệ ⇒ hiện lỗi dưới ô + nhảy tới ô (nút không bị khoá). Tác dụng phụ: đóng hộp. */
  confirm(): void {
    const value = parseRateValue(this.form.get('rateValue')?.value);
    if (value === null || this.form.invalid) { void this.revealErrors(); return; }
    this.close({ value });
  }
}
