// payment/folio-payment-form.component.ts — M10 «Hộp thanh toán» (form-dialog create-only, dialog-lg; F-08-03 K15). MỘT hộp, bốn loại theo nút bấm (Thanh toán · Đặt cọc · Hoàn tiền · Công nợ đối tác — `data.kind`).
// UI/UX HOÃN (ui-debt.md UI-08-03-1): control có sẵn, KHÔNG SCSS riêng. Nút «Tính số dư về 0»; dải số dư «hiện tại · sau khi ghi»; trần hoàn tiền / công nợ theo BILL; cảnh báo MỀM trùng mã tham chiếu
// (`WARN_DUP_PAYMENTREF` ⇒ hộp «Vẫn ghi / Quay lại», gửi lại với `confirmDuplicateRef`). Tiền mặt cần ca MỞ của chính người ghi — máy chủ kiểm, lỗi `CA_CHUA_MO` hiện ở đầu thân.
// Thanh toán thay khách bỏ đi / các bill còn dư: ĐỢT SAU, không hiện.
import { ChangeDetectionStrategy, Component, DestroyRef, Inject, Injector, OnInit, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { SharedModule } from '@ui/shared.module';
import { rangeWithMessage } from '@core/utils/field-validators.util';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { FOLIO_PAYMENT_KIND, FOLIO_TEXT_MAX, FolioPaymentKind, FolioServiceOptionDTO } from '../folio.model';
import { FolioService } from '../folio.service';
import { FolioWriteBase, FolioWriteData } from '../folio.write-base';
import { IntentSend } from '../folio.intent';
import { billBalance, buildPaymentPayload, isWholeMoney, numOrNull, paymentCapIssue, readMoney, roomIdOf, signedAmount, zeroBalanceAmount } from '../folio.util';

export interface FolioPaymentData extends FolioWriteData {
  kind: FolioPaymentKind;
}

@Component({
  selector: 'app-folio-payment-form',
  templateUrl: './folio-payment-form.component.html',
  imports: [SharedModule, GErrorStateComponent, GSkeletonComponent],
  providers: [FolioService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class FolioPaymentFormComponent extends FolioWriteBase implements OnInit {
  serviceOptions: { id: number; name: string }[] = [];
  folioOptions: { id: number; name: string }[] = [];
  private readonly destroyRef = inject(DestroyRef);

  /** Dựng form (sáu ô) và bộ giữ mã RequestIntent riêng cho (loại giao dịch, đơn). */
  constructor(
    dialogRef: MatDialogRef<FolioPaymentFormComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: FolioPaymentData,
    injector: Injector,
  ) {
    super(injector, dialogRef, `pay:${data.kind}:${data.reservationId}`);
    this.form = this.fb.group({
      serviceId: [null, [(c: AbstractControl) => (c.value === null || c.value === '' ? { required: true } : null)]],
      folioReservationRoomId: [null],
      page: [null, [Validators.required, (c: AbstractControl) => rangeWithMessage(1, this.context?.maxPage ?? 99, 'folio.err.page')(c)]],
      amount: [null, [(c: AbstractControl) => this.amountRule(c)]],
      paymentRef: [null, [(c: AbstractControl) => (this.refRequired && !String(c.value ?? '').trim() ? { required: true } : null), Validators.maxLength(50)]],
      note: [null, [Validators.maxLength(FOLIO_TEXT_MAX)]],
    });
  }

  /** Gắn nhãn, đăng ký các ô phụ thuộc và nạp ngữ cảnh «payment» theo loại. */
  ngOnInit(): void {
    this.initFormWithDto();
    this.form.get('serviceId')!.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.form.get('paymentRef')!.updateValueAndValidity({ emitEvent: false }));
    for (const name of ['folioReservationRoomId', 'page']) {
      this.form.get(name)!.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.form.get('amount')!.updateValueAndValidity({ emitEvent: false }));
    }
    this.load();
  }

  /** Loại giao dịch của hộp. */
  get kind(): FolioPaymentKind { return this.data.kind; }

  /** Tiêu đề hộp theo loại (R-08-03-1). */
  get titleText(): string { return this.translate.instant(`folio.post.payment.title.${this.kind}`); }

  /** Dịch vụ đang chọn. */
  get selected(): FolioServiceOptionDTO | null { return this.context?.services.find((s) => s.id === numOrNull(this.form?.get('serviceId')?.value)) ?? null; }

  /** Mã tham chiếu bắt buộc khi dịch vụ có cờ `RequirePaymentRef`. */
  get refRequired(): boolean { return !!this.selected?.requirePaymentRef; }

  /** Công nợ đối tác khi đơn chỉ có đối tác mặc định: chặn nút (R-08-03-15). */
  get partnerBlocked(): boolean { return this.kind === FOLIO_PAYMENT_KIND.Receivable && !!this.context && !this.context.hasNonDefaultPartner; }

  /** Số dư bill đang chọn (Folio đích + trang) — 0 khi bill chưa có giao dịch. */
  get balanceNow(): number {
    return billBalance(this.context?.bills ?? [], roomIdOf(this.form?.get('folioReservationRoomId')?.value), numOrNull(this.form?.get('page')?.value));
  }

  /** Số dư sau khi ghi (Hoàn tiền cộng, còn lại trừ); chưa nhập số tiền hợp lệ ⇒ null. */
  get balanceAfter(): number | null {
    const read = readMoney(this.form.get('amount')?.value, this.form.get('amount')?.errors);
    return read.kind === 'ok' && read.value > 0 ? this.balanceNow + signedAmount(this.kind, read.value) : null;
  }

  /** Lỗi trần theo bill (hiện dưới dải số dư và khoá nút). */
  get capIssue(): string | null {
    const read = readMoney(this.form.get('amount')?.value, this.form.get('amount')?.errors);
    if (read.kind !== 'ok' || read.value <= 0) return null;
    const issue = paymentCapIssue(this.kind, this.balanceNow, read.value);
    return issue === null ? null : `folio.err.${issue}`;
  }

  /** Nạp ngữ cảnh (kind = payment + loại), dựng danh sách phương thức / Folio, điền sẵn Folio và trang. */
  load(): void {
    this.loadContext('payment', this.kind, (ctx) => {
      this.serviceOptions = ctx.services.map((s) => ({ id: s.id, name: s.isCash ? `${s.name} (${this.translate.instant('folio.post.payment.cash')})` : s.name }));
      this.folioOptions = ctx.rooms.map((r) => ({ id: r.folioKey, name: r.folioKey === 0 ? 'MAIN' : `${r.code} · ${r.roomCode ?? 'KXĐ'}` }));
      if (this.form.get('page')!.value === null) {
        this.form.patchValue({ page: this.data.page && this.data.page !== 100 ? this.data.page : 1, folioReservationRoomId: this.data.folioKey ?? 0 }, { emitEvent: false });
      }
      for (const name of ['page', 'amount', 'paymentRef']) this.form.get(name)!.updateValueAndValidity({ emitEvent: false });
      this.cdr.markForCheck();
    });
  }

  /** Nút «Tính số dư về 0»: điền số tiền đưa bill về 0; không có số hợp lệ cho loại này ⇒ không điền. */
  zeroBalance(): void {
    const amount = zeroBalanceAmount(this.kind, this.balanceNow);
    if (amount === null) return;
    this.form.get('amount')!.setValue(amount);
    this.form.get('amount')!.markAsDirty();
    this.cdr.markForCheck();
  }

  /** Nút «Tính số dư về 0» khả dụng khi bill có số dư đúng chiều của loại giao dịch. */
  get zeroAvailable(): boolean { return zeroBalanceAmount(this.kind, this.balanceNow) !== null; }

  /** Ô số tiền: bắt buộc, số nguyên đồng dương ≤ 13 chữ số; ô giữ chuỗi bị từ chối giữ nguyên lỗi `moneyInput` (lessons #18). */
  private amountRule(control: AbstractControl): { [key: string]: unknown } | null {
    const read = readMoney(control.value, control.errors);
    if (read.kind === 'bad') return control.errors;
    if (read.kind === 'blank') return { required: true };
    if (!isWholeMoney(read.value) || read.value <= 0) return { amount: { messageKey: 'folio.err.amount' } };
    return paymentCapIssue(this.kind, this.balanceNow, read.value) === null ? null : { cap: { messageKey: this.kind === FOLIO_PAYMENT_KIND.Refund ? 'folio.err.refundCap' : 'folio.err.receivableCap' } };
  }

  override saveApi = (_isEdit: boolean): any => {
    if (this.asking) return null;   // đang hỏi xác nhận: bỏ lần bấm thừa, không báo lỗi
    if (!this.canSend || this.partnerBlocked || !this.form.valid) return this.errorResult(this.translate.instant('validate.format'));
    return this.save();
  };

  /** Hỏi «Bạn có muốn tạo không?» rồi gửi lệnh; cảnh báo trùng mã ⇒ hỏi «Vẫn ghi» và gửi lại với cờ xác nhận. */
  private async save(): Promise<any> {
    const raw = this.form.getRawValue();
    const amount = numOrNull(raw['amount']);
    const ok = await this.askConfirm({
      title: this.translate.instant('folio.post.payment.confirmTitle'),
      message: this.translate.instant('folio.post.payment.confirmMessage', {
        kind: this.titleText, service: this.selected?.name ?? '', amount: amount === null ? '' : new Intl.NumberFormat('vi-VN').format(signedAmount(this.kind, amount)),
      }),
      icon: 'help_outline', variant: 'primary', okLabel: this.translate.instant('folio.post.create'), cancelLabel: this.translate.instant('folio.back'),
    });
    if (!ok || this.destroyed) return null;
    return this.send(false);
  }

  /** Gửi lệnh thanh toán, kèm cờ xác nhận khi người dùng chọn «Vẫn ghi» sau cảnh báo trùng mã. */
  private send(confirmDuplicateRef: boolean): Promise<any> {
    const draft = buildPaymentPayload(this.form.getRawValue(), this.reservationId, this.kind, confirmDuplicateRef, this.expectedDate, '');
    return this.submit(draft, (requestId) => this.service.postPayment({ ...draft, requestId }), { kind: 'payment', paymentKind: this.kind }, (sent) => this.askDuplicateRef(sent));
  }

  /** Cảnh báo MỀM trùng mã tham chiếu (R-08-03-19, M5): «Vẫn ghi» gửi lại với `confirmDuplicateRef`, «Quay lại» giữ hộp. */
  private async askDuplicateRef(sent: IntentSend): Promise<any> {
    const again = await this.askConfirm({
      title: this.translate.instant('folio.post.payment.dupRefTitle'), message: sent.outcome.message || this.translate.instant('folio.post.payment.dupRefMessage'),
      icon: 'warning', variant: 'warn', okLabel: this.translate.instant('folio.post.payment.dupRefOk'), cancelLabel: this.translate.instant('folio.back'),
    });
    if (!again || this.destroyed) return null;
    return this.send(true);
  }

  /** «Lưu & thêm mới» đưa form về giá trị lúc mở (giữ Folio và trang, bỏ số tiền và mã tham chiếu). */
  afterResetForNext = (): void => {
    this.lastResult = null;
    this.form.patchValue({ page: this.data.page && this.data.page !== 100 ? this.data.page : 1, folioReservationRoomId: this.data.folioKey ?? 0 }, { emitEvent: false });
    this.cdr.markForCheck();
  };
}
