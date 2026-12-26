// parts/folio-pay-box.component.ts — HỘP «THANH TOÁN · ĐẶT CỌC · HOÀN TIỀN · CÔNG NỢ» trong khuôn hộp ghi (`dialog-lg`, đợt 1). Theo màn thật `main/folio/payment`: trần hoàn tiền / công nợ = lỗi CỦA ô Số tiền,
// công nợ với đơn chỉ có đối tác mặc định ⇒ chặn (một câu + «Đóng»), «Lưu và thêm mới» bỏ số tiền + mã + ghi chú (R-08-03-20). Phương thức chọn sẵn Tiền mặt là ĐỀ XUẤT CHỜ DEV.
import { ChangeDetectionStrategy, Component, OnInit } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, Validators } from '@angular/forms';
import { SharedModule } from '@ui/shared.module';
import { balanceState, folioMoney, paymentCapIssue, signedAmount, zeroBalanceAmount } from '../../../main/folio/folio.util';
import { PAY_CASES } from '../folio-write.sample-data';
import type { PayCase, PayState } from '../folio-write.sample-data';
import type { SampleDialogData } from '../folio-sample.nav';
import { FolioPayBodyComponent } from './folio-pay-body.component';
import { FolioSampleBarComponent } from './folio-sample-bar.component';
import { FolioWriteBoxBase } from './folio-write-box.base';
import { FolioWriteShellComponent } from './folio-write-shell.component';
import type { FolioWriteCtx } from './folio-write.model';

export interface FolioPayBoxData extends SampleDialogData {
  state: PayState;
  /** Loại hộp bấm ở Màn Folio (vắng ⇒ theo ca). */
  kind?: PayCase['kind'];
  /** Nơi ghi + số dư của ĐÚNG bill (Folio + trang) do Màn Folio truyền; vắng ⇒ theo ca. */
  ctx?: FolioWriteCtx;
  balance?: number;
}

const ICONS = ['payments', 'savings', 'undo', 'handshake'] as const;

@Component({
  selector: 'app-folio-pay-box',
  standalone: true,
  imports: [SharedModule, FolioWriteShellComponent, FolioPayBodyComponent, FolioSampleBarComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './folio-pay-box.component.html',
})
export class FolioPayBoxComponent extends FolioWriteBoxBase<FolioPayBoxData> implements OnInit {
  payCase: PayCase = PAY_CASES['owe'];
  moreOpen = false;
  /** Số dư bill đang hiện (đọc lại sau mỗi lần ghi). */
  balance = 0;
  /** Câu «Đã ghi …» sau «Lưu và thêm mới». */
  done: string | null = null;
  blocked: string | null = null;
  private keptForNext: { methodId: number | null; amount: number } | null = null;

  get title(): string { return this.translate.instant(`folio.post.payment.title.${this.payCase.kind}`); }
  get icon(): string { return ICONS[this.payCase.kind]; }
  /** Số «điền lại» của số dư hiện tại (Đặt cọc: không điền). */
  get prefill(): number | null { return this.payCase.kind === 1 ? null : zeroBalanceAmount(this.payCase.kind, this.balance, this.fakeRefundableMax); }
  /** DỮ LIỆU GIẢ của bản mẫu: trần hoàn = số khách đang thừa của bill mẫu (hộp thật nhận `refundableMax` từ máy chủ, A-232). */
  private get fakeRefundableMax(): number { return Math.max(-this.balance, 0); }
  private get typedAmount(): number { return Number(this.form.get('amount')!.value) || 0; }
  get after(): number | null { return this.form.get('amount')!.valid ? this.balance + signedAmount(this.payCase.kind, this.typedAmount) : null; }
  /** Nút «Tính số dư về 0»: chỉ khi có số điền được và người ghi đang để số khác. */
  get showRefill(): boolean { return !this.blocked && this.payCase.phase === 'ready' && this.prefill !== null && this.typedAmount !== this.prefill; }

  ngOnInit(): void { this.boot(PAY_CASES[this.data.state]); }

  private boot(base: PayCase): void {
    const kind = this.data.kind ?? base.kind;
    this.balance = this.data.balance ?? base.balance;
    const amount = kind === 0 || kind === 2 ? zeroBalanceAmount(kind, this.balance, this.fakeRefundableMax) : null;
    this.payCase = { ...base, balance: this.balance, amount, ctx: this.data.ctx ?? base.ctx };
    this.blocked = base.partnerDefault ? this.translate.instant('folio.post.payment.partnerDefault') : null;
    this.moreOpen = false;
    this.done = null;
    this.form = this.fb.group({
      serviceId: [base.methodId, base.methods.length > 1 ? [Validators.required] : []],
      amount: [amount, [(c: AbstractControl) => this.amountRule(c)]],
      paymentRef: [null, [Validators.maxLength(50)]],
      note: [null, [Validators.maxLength(500)]],
    });
    this.options = this.appCommon.getAllControlOptions(this.form, 'folio');
    // Gõ tiếp sau «Lưu và thêm mới» ⇒ dải số dư thôi báo «Đã ghi …».
    this.form.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => { this.done = null; });
    this.options['serviceId'].label = this.translate.instant('folio.pay.method'); // ô «Dịch vụ» của hộp thanh toán thật là PHƯƠNG THỨC
    if (base.typed) { this.typeIn(base.typed); this.moreOpen = !!base.typed['paymentRef']; }
  }

  /** Ô số tiền: bắt buộc, nguyên đồng dương, không vượt trần hoàn tiền / công nợ của bill. */
  private amountRule(control: AbstractControl): { [key: string]: unknown } | null {
    const value = control.value;
    if (value === null || value === undefined || value === '') return { required: true };
    const amount = Number(value);
    if (!Number.isInteger(amount) || amount <= 0) return { amount: { messageKey: 'folio.err.amount' } };
    const issue = paymentCapIssue(this.payCase.kind, this.balance, amount, this.fakeRefundableMax);
    return issue === null ? null : { cap: { messageKey: `folio.err.${issue}`, params: { balance: folioMoney(this.balance), surplus: folioMoney(Math.max(-this.balance, 0)), max: folioMoney(this.fakeRefundableMax) } } };
  }

  refill(): void { this.form.get('amount')!.setValue(this.prefill); this.form.get('amount')!.markAsDirty(); }

  beforeFocusInvalid(): void { if (this.form.get('paymentRef')?.invalid || this.form.get('note')?.invalid) this.moreOpen = true; }

  readonly saveApi = () => (this.asking ? null : this.submit());

  private async submit(): Promise<{ status: boolean; message: string; data: object } | null> {
    const methodId = (this.form.get('serviceId')!.value as number | null) ?? null;
    const amount = this.typedAmount;
    const kind = this.payCase.kind;
    const action = this.translate.instant(`folio.write.action.payment.${kind}`);
    const method = this.payCase.methods.find((m) => m.id === Number(methodId))?.name ?? '';
    if (!(await this.confirmWrite(action, `${action} · ${method}`, signedAmount(kind, amount), this.payCase.ctx))) return null;
    this.keptForNext = { methodId, amount };
    return { status: true, message: this.translate.instant('folio.posted', { balance: this.money(this.balance + signedAmount(kind, amount)) }), data: {} };
  }

  /** «Lưu và thêm mới»: giữ phương thức; số tiền, mã tham chiếu, ghi chú TRỐNG; số dư đọc lại và báo vừa ghi bao nhiêu. */
  readonly afterResetForNext = (): void => {
    const kept = this.keptForNext;
    if (!kept) return;
    this.balance += signedAmount(this.payCase.kind, kept.amount);
    const word = this.translate.instant(`folio.list.chip.${balanceState(this.balance)}`);
    this.done = this.translate.instant('folio.pay.done', { kind: this.title, amount: folioMoney(kept.amount), balance: this.balance === 0 ? word : `${word} ${folioMoney(Math.abs(this.balance))}` });
    this.moreOpen = false;
    this.form.patchValue({ serviceId: kept.methodId, amount: null, paymentRef: null, note: null }, { emitEvent: false });
    this.form.get('amount')!.updateValueAndValidity({ emitEvent: false });
    this.form.markAsPristine();
    this.form.markAsUntouched();
  };

  retry(): void { this.boot(PAY_CASES['owe']); }
}
