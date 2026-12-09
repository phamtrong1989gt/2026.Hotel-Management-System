// parts/folio-pay-box.component.ts — HỘP «THANH TOÁN · ĐẶT CỌC · HOÀN TIỀN» (MatDialog `dialog-lg`, form-dialog create-only) phủ lên Màn Folio: g-dialog-header + mat-dialog-content + g-dialog-footer của lõi.
// Theo màn thật: trần hoàn tiền = lỗi CỦA ô Số tiền (`paymentCapIssue`); hỏi xác nhận trước khi ghi. «Lưu và thêm mới» (R-08-03-20): bỏ số tiền + mã tham chiếu + ghi chú, đọc lại số dư — không bao giờ giữ số điền sẵn cho lần sau.
import { ChangeDetectionStrategy, Component, OnInit, inject } from '@angular/core';
import { AbstractControl, FormBuilder, FormGroup, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialog, MatDialogRef } from '@angular/material/dialog';
import { TranslateService } from '@ngx-translate/core';
import { firstValueFrom } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { ConfirmationDialogComponent, ConfirmationDialogData } from '@ui/dialogs/confirmation/confirmation.component';
import type { ControlOptions } from '@core/models/app.model';
import { AppCommonService } from '@core/services/app.common.service';
import { folioMoney, paymentCapIssue, signedAmount, zeroBalanceAmount } from '../../../main/folio/folio.util';
import { PAY_CASES } from '../folio-write.sample-data';
import type { PayCase, PayState } from '../folio-write.sample-data';
import type { SampleDialogData } from '../folio-sample.nav';
import { FolioPayBodyComponent } from './folio-pay-body.component';
import { FolioSampleBarComponent } from './folio-sample-bar.component';
import type { FolioWriteCtx } from './folio-write.model';

export interface FolioPayBoxData extends SampleDialogData {
  state: PayState;
  /** Nơi ghi + số dư của ĐÚNG bill (Folio + trang) do Màn Folio truyền; vắng ⇒ theo ca. */
  ctx?: FolioWriteCtx;
  balance?: number;
}

@Component({
  selector: 'app-folio-pay-box',
  standalone: true,
  imports: [SharedModule, FolioPayBodyComponent, FolioSampleBarComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './folio-pay-box.component.html',
})
export class FolioPayBoxComponent implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly appCommon = inject(AppCommonService);
  private readonly translate = inject(TranslateService);
  private readonly dialog = inject(MatDialog);
  private readonly dialogRef = inject<MatDialogRef<FolioPayBoxComponent>>(MatDialogRef);
  readonly data = inject<FolioPayBoxData>(MAT_DIALOG_DATA);

  payCase: PayCase = PAY_CASES['owe'];
  form!: FormGroup;
  options: Record<string, ControlOptions> = {};
  moreOpen = false;
  /** Số dư bill đang hiện (đọc lại sau mỗi lần ghi). */
  balance = 0;
  /** Lần ghi vừa xong — hiện sau «Lưu và thêm mới». */
  done: { amount: string; balance: number } | null = null;
  private keptForNext: { methodId: number | null; amount: number } | null = null;
  private asking = false;
  readonly closeFn = (): void => this.dialogRef.close();

  /** Tiêu đề hộp theo loại (đúng khoá thật `folio.post.payment.title.N`). */
  get title(): string { return this.translate.instant(`folio.post.payment.title.${this.payCase.kind}`); }

  /** Số «điền lại» của số dư hiện tại (null = loại này không điền sẵn). */
  get prefill(): number | null { return this.payCase.kind === 1 ? null : zeroBalanceAmount(this.payCase.kind, this.balance); }

  ngOnInit(): void { this.boot(PAY_CASES[this.data.state]); }

  /** Dựng form: số tiền điền sẵn theo số dư bill (Đặt cọc trống), phương thức = dùng gần nhất. */
  private boot(base: PayCase): void {
    this.balance = this.data.balance ?? base.balance;
    const amount = this.data.balance === undefined ? base.amount : base.kind === 1 ? null : zeroBalanceAmount(base.kind, this.balance);
    this.payCase = { ...base, balance: this.balance, amount, ctx: this.data.ctx ?? base.ctx };
    this.moreOpen = false;
    this.done = null;
    this.form = this.fb.group({
      serviceId: [base.methodId, base.methods.length > 1 ? [Validators.required] : []],
      amount: [amount, [(c: AbstractControl) => this.amountRule(c)]],
      paymentRef: [null, [Validators.maxLength(50)]],
      note: [null, [Validators.maxLength(500)]],
    });
    this.options = this.appCommon.getAllControlOptions(this.form, 'folio');
    this.options['serviceId'].label = this.translate.instant('folio.pay.method');   // ô «Dịch vụ» của hộp thanh toán thật là PHƯƠNG THỨC
  }

  /** Ô số tiền: bắt buộc, số nguyên đồng dương, hoàn tiền không vượt số khách đang thừa (cùng luật hộp thật). */
  private amountRule(control: AbstractControl): { [key: string]: unknown } | null {
    const value = control.value;
    if (value === null || value === undefined || value === '') return { required: true };
    const amount = Number(value);
    if (!Number.isInteger(amount) || amount <= 0) return { amount: { messageKey: 'folio.err.amount' } };
    const issue = paymentCapIssue(this.payCase.kind, this.balance, amount);
    return issue === null ? null : { cap: { messageKey: `folio.err.${issue}`, params: { balance: folioMoney(this.balance) } } };
  }

  /** «Tính số dư về 0» / điền lại. */
  refill(): void { this.form.get('amount')!.setValue(this.prefill); this.form.get('amount')!.markAsDirty(); }

  readonly saveApi = () => (this.asking ? null : this.confirmThenSave());

  private async confirmThenSave(): Promise<{ status: boolean; data: object } | null> {
    const methodId = (this.form.get('serviceId')!.value as number | null) ?? null;
    const amount = Number(this.form.get('amount')!.value);
    const data: ConfirmationDialogData = {
      title: this.translate.instant('folio.post.payment.confirmTitle'),
      message: this.translate.instant('folio.post.confirmLine', {
        service: this.title + ' · ' + (this.payCase.methods.find((m) => m.id === Number(methodId))?.name ?? ''),
        total: folioMoney(amount), target: this.payCase.ctx.folioLabel, page: this.payCase.ctx.page,
      }),
      icon: 'help_outline', variant: 'primary', okLabel: this.translate.instant('folio.post.create'), cancelLabel: this.translate.instant('folio.back'), focusOk: true,
    };
    this.asking = true;
    try {
      const ref = this.dialog.open(ConfirmationDialogComponent, { data, disableClose: true, autoFocus: false, panelClass: ['dialog-sm', 'dialog-confirmation'] });
      if (!(await firstValueFrom(ref.afterClosed()))) return null;
    } finally {
      this.asking = false;
    }
    this.keptForNext = { methodId, amount };
    return { status: true, data: {} };
  }

  /** «Lưu và thêm mới»: giữ phương thức; số tiền, mã tham chiếu, ghi chú TRỐNG; số dư đọc lại và báo vừa ghi bao nhiêu. */
  readonly afterResetForNext = (): void => {
    const kept = this.keptForNext;
    if (!kept) return;
    this.balance += signedAmount(this.payCase.kind, kept.amount);
    this.done = { amount: folioMoney(kept.amount), balance: this.balance };
    this.moreOpen = false;
    this.form.patchValue({ serviceId: kept.methodId, amount: null, paymentRef: null, note: null }, { emitEvent: false });
    this.form.get('amount')!.updateValueAndValidity({ emitEvent: false });
    this.form.markAsPristine();
    this.form.markAsUntouched();
  };

  /** «Thử lại» ở hộp lỗi: dựng lại ca `owe`. */
  retry(): void { this.boot(PAY_CASES['owe']); }
}
