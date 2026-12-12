// parts/folio-onbehalf-box.component.ts — HỘP «THANH TOÁN THAY KHÁCH BỎ ĐI» (đợt 1; theo màn thật `main/folio/on-behalf`: cảnh báo tiền thật của nhân viên, phương thức, số tiền ≤ số còn nợ của bill, mã tham chiếu,
// lý do bắt buộc, không «Lưu và thêm mới»). Khác màn thật (dev «1a»): bỏ «Folio đích» + «Trang»; chỗ đang đứng không nợ ⇒ tự chọn bill còn nợ, kèm «Đổi bill».
// Số tiền điền sẵn = số còn nợ (như hộp Thanh toán, R-08-03-6) là ĐỀ XUẤT CHỜ DEV.
import { ChangeDetectionStrategy, Component, OnInit } from '@angular/core';
import { AbstractControl, Validators } from '@angular/forms';
import { SharedModule } from '@ui/shared.module';
import { onBehalfIssue } from '../../../main/folio/folio.dot2.util';
import { ONBEHALF_CASES, debtTarget } from '../folio-box.sample-data';
import type { OnBehalfState } from '../folio-box.sample-data';
import { METHODS } from '../folio-write.sample-data';
import type { SampleDialogData } from '../folio-sample.nav';
import { FolioSampleBarComponent } from './folio-sample-bar.component';
import { FolioWriteBoxBase } from './folio-write-box.base';
import { FolioWriteShellComponent } from './folio-write-shell.component';
import type { FolioDebtBill, FolioWriteCtx } from './folio-write.model';

export interface FolioOnBehalfBoxData extends SampleDialogData {
  state: OnBehalfState;
  ctx?: FolioWriteCtx;
  balance?: number;
  bills?: FolioDebtBill[];
}

@Component({
  selector: 'app-folio-onbehalf-box',
  standalone: true,
  imports: [SharedModule, FolioWriteShellComponent, FolioSampleBarComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './folio-onbehalf-box.component.html',
})
export class FolioOnBehalfBoxComponent extends FolioWriteBoxBase<FolioOnBehalfBoxData> implements OnInit {
  ctx!: FolioWriteCtx;
  balance = 0;
  autoBills: FolioDebtBill[] | null = null;
  blocked: string | null = null;
  moreOpen = false;
  readonly methods = METHODS;

  ngOnInit(): void {
    const c = ONBEHALF_CASES[this.data.state];
    const target = debtTarget({ ctx: this.data.ctx ?? c.ctx, balance: this.data.balance ?? c.balance, bills: this.data.bills ?? c.bills });
    this.ctx = target.ctx;
    this.balance = target.balance;
    this.autoBills = target.autoBills;
    this.blocked = target.noDebt ? this.translate.instant('folio.onBehalf.noDebt') : null;
    this.form = this.fb.group({
      serviceId: [null, [Validators.required]],
      amount: [target.noDebt ? null : target.balance, [(x: AbstractControl) => this.amountRule(x)]],
      reason: [null, [Validators.required, Validators.maxLength(500)]],
      paymentRef: [null, [Validators.maxLength(50)]],
    });
    this.options = this.appCommon.getAllControlOptions(this.form, 'folio');
    this.options['serviceId'].label = this.translate.instant('folio.pay.method');
    if (c.typed) this.typeIn(c.typed);
  }

  private amountRule(control: AbstractControl): { [key: string]: unknown } | null {
    const v = control.value;
    if (v === null || v === undefined || v === '') return { required: true };
    const n = Number(v);
    if (!Number.isInteger(n) || n <= 0) return { amount: { messageKey: 'folio.err.amount' } };
    return onBehalfIssue(this.balance, n) === 'cap' ? { cap: { messageKey: 'folio.err.onBehalf.capBalance', params: { balance: this.money(this.balance) } } } : null;
  }

  get after(): number | null {
    const control = this.form.get('amount')!;
    return control.valid ? this.balance - Number(control.value) : null;
  }

  pickBill(bill: FolioDebtBill): void {
    this.ctx = bill.ctx;
    this.balance = bill.balance;
    const amount = this.form.get('amount')!;
    if (amount.pristine) amount.setValue(bill.balance);
    amount.updateValueAndValidity();
  }

  /** Mở khối «Tuỳ chọn khác» khi ô trong đó đang lỗi (móc của chân hộp chỉ chạy trên hộp). */
  beforeFocusInvalid(): void { if (this.form.get('paymentRef')?.invalid) this.moreOpen = true; }

  readonly saveApi = () => (this.asking ? null : this.submit());

  private async submit(): Promise<{ status: boolean; message: string; data: object } | null> {
    const action = this.translate.instant('folio.write.action.onBehalf');
    const method = this.methods.find((m) => m.id === this.form.get('serviceId')!.value)?.name ?? '';
    const total = -Number(this.form.get('amount')!.value);
    const after = this.after ?? this.balance;
    if (!(await this.confirmWrite(action, `${action} · ${method}`, total, this.ctx))) return null;
    return { status: true, message: this.translate.instant('folio.posted', { balance: this.money(after) }), data: {} };
  }
}
