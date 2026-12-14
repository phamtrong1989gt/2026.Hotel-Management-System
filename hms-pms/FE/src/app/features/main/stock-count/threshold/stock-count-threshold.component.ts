// threshold/stock-count-threshold.component.ts — M6 «Hộp đặt ngưỡng» (screens.yaml StockCountThresholdForm, form-dialog, dialog-md; F-12-06 M5; quyền StockSetting/Edit — DEV CHỐT 6).
// Công tắc «Dùng ngưỡng duyệt» + ô «Ngưỡng duyệt (đồng)» (số nguyên ≥ 0, ≤ 13 chữ số; khoá và trống khi tắt) + ghi chú dưới ô (R-12-06-27). Lưu xong với ngưỡng khác trống ⇒ toast thông tin nhắc người thứ hai (R-12-06-29).
// UseThreshold LUÔN gửi (lessons #13). RequestId sinh khi mở hộp, giữ khi bấm lại / mất phản hồi (R-12-06-22).
import { ChangeDetectionStrategy, Component, Inject, Injector, OnInit } from '@angular/core';
import { AbstractControl, ValidationErrors } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { SharedModule } from '@ui/shared.module';
import type { RequestIntent } from '../../../shared/request-intent.util';
import { StockCountSettingResultDTO } from '../stock-count.model';
import { StockCountService } from '../stock-count.service';
import { StockCountWriteBase } from '../stock-count.write-base';
import { numberOrNull, thresholdIssue } from '../stock-count.util';

export interface StockCountThresholdData { threshold: number | null; modulePrefix: string; roleKey: any; moduleName?: string }

@Component({
  selector: 'app-stock-count-threshold',
  templateUrl: './stock-count-threshold.component.html',
  imports: [SharedModule],
  providers: [StockCountService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class StockCountThresholdComponent extends StockCountWriteBase implements OnInit {
  private readonly intent: RequestIntent;

  /** Gắn dịch vụ Kiểm kê, dựng form và bộ giữ RequestId của hộp. */
  constructor(
    dialogRef: MatDialogRef<StockCountThresholdComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: StockCountThresholdData,
    injector: Injector,
  ) {
    super(injector, dialogRef);
    this.intent = this.newIntent('threshold');
    this.form = this.fb.group({
      useThreshold: [data.threshold !== null && data.threshold !== undefined],
      threshold: [data.threshold ?? null, [(c: AbstractControl) => this.thresholdRule(c)]],
    });
  }

  /** Dựng nhãn / danh mục đã dịch rồi nạp dữ liệu ban đầu. */
  ngOnInit(): void {
    this.initFormWithDto();
    const use = this.controlOptions?.['useThreshold'];
    if (use) use.label = 'stock-count.threshold.use';
    const value = this.controlOptions?.['threshold'];
    if (value) value.label = 'stock-count.threshold.value';
    this.syncEnabled();
    this.form.get('useThreshold')?.valueChanges.subscribe(() => this.syncEnabled());
  }

  /** Tắt công tắc ⇒ ô ngưỡng khoá và trống. */
  private syncEnabled(): void {
    const control = this.form.get('threshold');
    if (!control) return;
    if (this.form.get('useThreshold')?.value) control.enable({ emitEvent: false });
    else { control.setValue(null, { emitEvent: false }); control.disable({ emitEvent: false }); }
    control.updateValueAndValidity({ emitEvent: false });
  }

  /** Nút «Lưu» khoá THEO TRẠNG THÁI (đang gửi lệnh), không theo lỗi ô: ngưỡng sai thì vẫn bấm được ⇒ `save()` hiện lỗi + nhảy tới ô. */
  get blocked(): boolean { return this.busy; }

  /** Đủ điều kiện gửi: không đang gửi và form hợp lệ. */
  get canSave(): boolean { return !this.blocked && this.form.valid; }

  /** Số nguyên ≥ 0, ≤ 13 chữ số (R-12-06-27) — câu khớp máy chủ; ô tắt không kiểm. */
  private thresholdRule(control: AbstractControl): ValidationErrors | null {
    if (control.disabled || !control.parent?.get('useThreshold')?.value) return null;
    const issue = thresholdIssue(control.value);
    return issue ? { [issue]: { messageKey: `stock-count.err.threshold.${issue}` } } : null;
  }

  /** Gửi lệnh ghi của hộp theo ý định RequestId; thành công thì báo và đóng hộp. */
  async save(): Promise<void> {
    if (this.blocked) return;
    if (!this.form.valid) { await this.revealErrors(); return; }
    const use =!!this.form.get('useThreshold')?.value;
    const draft = { useThreshold: use, threshold: use ? numberOrNull(this.form.get('threshold')?.value) : null };
    const result = await this.submit<StockCountSettingResultDTO>(this.intent, draft, (requestId) => this.service.setThreshold({ ...draft, requestId }), (saved) => (saved?.threshold ?? null) === draft.threshold);
    if (!result.done) return;
    this.gSnack.success({ title: this.translate.instant('stock-count.threshold.saved') });
    if (result.saved?.reminder) this.gSnack.info({ title: result.saved.reminder, duration: 10000 } as any);
    this.close(result.saved ?? true);
  }
}
