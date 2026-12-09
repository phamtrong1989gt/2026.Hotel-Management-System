// payment/folio-payment-form.component.ts — M10 «Hộp thanh toán» (form-dialog create-only, dialog-lg; F-08-03 K15). MỘT hộp, bốn loại theo nút bấm (Thanh toán · Đặt cọc · Hoàn tiền · Công nợ đối tác — `data.kind`).
// UI/UX HOÃN (ui-debt.md UI-08-03-1): control có sẵn, KHÔNG SCSS riêng. Nút «Tính số dư về 0»; dải số dư «hiện tại · sau khi ghi»; trần hoàn tiền / công nợ theo BILL; cảnh báo MỀM trùng mã tham chiếu
// (`WARN_DUP_PAYMENTREF` ⇒ hộp «Vẫn ghi / Quay lại», gửi lại với `confirmDuplicateRef`). Tiền mặt cần ca MỞ của chính người ghi — máy chủ kiểm, lỗi `CA_CHUA_MO` hiện ở đầu thân.
// Thanh toán thay khách bỏ đi / các bill còn dư: ĐỢT SAU, không hiện.
// Vượt trần = lỗi CỦA ô Số tiền (`cap` mang câu + số dư — lõi hiện dưới ô; «Validate = CHỈ lõi», UL34), không vẽ chữ đỏ ở dải số dư.
// [dev 2026-12-08, bản mẫu đã chốt] Đích = Folio + trang đang xem (dải chỉ đọc — R-08-02-9); số tiền điền sẵn theo loại (R-08-03-6); phương thức dùng gần nhất; mã tham chiếu + ghi chú thu gọn.
import { ChangeDetectionStrategy, Component, DestroyRef, Inject, Injector, OnInit, ViewChild, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { MatExpansionPanel } from '@angular/material/expansion';
import { SharedModule } from '@ui/shared.module';
import { rangeWithMessage } from '@core/utils/field-validators.util';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { FOLIO_PAYMENT_KIND, FOLIO_TEXT_MAX, FolioPaymentKind, FolioServiceOptionDTO } from '../folio.model';
import { FolioService } from '../folio.service';
import { FolioWriteBase, FolioWriteData } from '../folio.write-base';
import { IntentSend } from '../folio.intent';
import {
  WriteTarget, balanceWords, billBalance, buildPaymentPayload, defaultMethodId, defaultPaymentAmount, folioMoney, folioSegments, moneyValueOf, isWholeMoney, numOrNull, paymentCapIssue, readMoney, roomIdOf,
  paymentTargetOf, signedAmount, zeroBalanceAmount,
} from '../folio.util';
import { lastMethodId, rememberMethod } from '../folio.session';
import { FolioContextStripComponent } from '../context-strip/folio-context-strip.component';

export interface FolioPaymentData extends FolioWriteData {
  kind: FolioPaymentKind;
  /** Số dư bill đang xem trên màn Folio lúc bấm (`paymentTargetOf`). */
  shownBalance?: number;
}

@Component({
  selector: 'app-folio-payment-form',
  templateUrl: './folio-payment-form.component.html',
  imports: [SharedModule, GErrorStateComponent, GSkeletonComponent, FolioContextStripComponent],
  providers: [FolioService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class FolioPaymentFormComponent extends FolioWriteBase implements OnInit {
  serviceOptions: { id: number; name: string }[] = [];
  /** Dải «Ghi vào …»: đường dẫn đích và cờ tự chuyển ghi. */
  targetPath: string[] = [];
  autoMoved = false;
  moreOpened = false;
  /** Lần vừa ghi bằng «Lưu & thêm mới»: số tiền + số dư bill sau khi ghi. */
  done: { amount: number | null; balance: number } | null = null;
  protected override readonly offScreenFields: readonly string[] = ['folioReservationRoomId', 'page'];
  protected override readonly retryWhenStale: boolean = true;
  /** Điền sẵn đúng MỘT lần lúc mở — «Thử lại» sau «Lưu & thêm mới» không được điền lại số tiền (R-08-03-20). */
  private prefilled = false;
  /** Phương thức + số tiền của lệnh vừa ghi THÀNH CÔNG (khung chân hộp đưa form về lúc mở trước afterResetForNext). */
  private posted: { serviceId: number; amount: number | null } | null = null;
  @ViewChild(MatExpansionPanel) private morePanel?: MatExpansionPanel;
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


  /** Đích chốt ở lượt nạp ĐẦU: bill về 0 sau «Lưu & thêm mới» thì lần ghi kế không được nhảy sang sổ quỹ chung. */
  private fixedTarget: WriteTarget | null = null;

  /** Đích ghi của hộp (`paymentTargetOf`). */
  private get target(): WriteTarget { return (this.fixedTarget ??= paymentTargetOf(this.kind, this.data.folioKey, this.data.page, this.data.autoMoveToMain, this.context?.bills ?? [], this.context?.maxPage, this.data.shownBalance)); }

  /** Phạm vi nhớ tạm của phiên: tài khoản + khách sạn. */
  private get memoryScope(): string { return `${this.roleContext.accountInfo?.id}:${this.roleContext.currentDepartment}`; }

  /** Chỉ có MỘT phương thức và đã chọn ⇒ hiện chữ thay ô chọn. */
  get oneMethod(): { id: number; name: string } | null {
    const control = this.form?.get('serviceId');
    const only = this.serviceOptions.length === 1 ? this.serviceOptions[0] : null;
    return only && !control?.errors && control?.value === only.id ? only : null;
  }

  /** Khối thu gọn tự mở khi một ô trong khối đã có giá trị hoặc đang lỗi. */
  get moreExpanded(): boolean {
    const note = this.form?.get('note');
    const ref = this.form?.get('paymentRef');
    return this.moreOpened || !!note?.value || !!note?.errors || (!this.refRequired && (!!ref?.value || !!ref?.errors));
  }

  /** Số dư viết bằng chữ («Còn nợ …», «Thừa …», «Đã cân»); chưa có số ⇒ «—». */
  words(balance: number | null): string {
    return balance === null ? '—' : balanceWords(balance, (key) => this.translate.instant(key));
  }

  /** Móc của `g-dialog-footer`: mở khối thu gọn trước khi nhảy tới ô lỗi nằm trong đó. */
  beforeFocusInvalid(): void {
    if (this.form.get('note')?.errors || (!this.refRequired && this.form.get('paymentRef')?.errors)) this.morePanel?.open();
  }

  /** Nạp ngữ cảnh (kind = payment + loại), dựng danh sách phương thức, đặt đích ghi và giá trị điền sẵn. */
  load(): void {
    this.loadContext('payment', this.kind, (ctx) => {
      this.serviceOptions = ctx.services.map((s) => ({ id: s.id, name: s.isCash ? `${s.name} (${this.translate.instant('folio.post.payment.cash')})` : s.name }));
      const target = this.target;
      this.form.patchValue({ page: target.page, folioReservationRoomId: target.folioKey }, { emitEvent: false });
      this.autoMoved = target.autoMoved;
      const card = ctx.rooms.find((r) => r.folioKey === target.folioKey);
      this.targetPath = [...folioSegments(card, target.folioKey, (key, params) => this.translate.instant(key, params)), this.translate.instant('folio.ctx.page', { n: target.page })];
      if (!this.prefilled) this.prefill();
      this.prefilled = true;
      for (const name of ['page', 'amount', 'paymentRef']) this.form.get(name)!.updateValueAndValidity({ emitEvent: false });
      this.cdr.markForCheck();
    });
  }

  /** Điền sẵn khi mở: phương thức dùng gần nhất (hoặc duy nhất); số tiền = còn nợ (Thanh toán) / đang thừa (Hoàn tiền), Đặt cọc và Công nợ để trống. */
  private prefill(): void {
    const method = this.form.get('serviceId')!;
    if (method.value === null) method.setValue(defaultMethodId(this.context?.services ?? [], lastMethodId(this.memoryScope, this.kind)), { emitEvent: false });
    const amount = this.form.get('amount')!;
    if (amount.pristine && amount.value === null) amount.setValue(defaultPaymentAmount(this.kind, this.balanceNow), { emitEvent: false });
  }

  /** Số dư mới sau một lệnh: kiểm lại ô số tiền; lệnh bị từ chối thì ô CHƯA ai sửa được tính lại. Sau lệnh ĐÃ ghi không điền (R-08-03-20). */
  protected override onContextReloaded(rejected: boolean): void {
    const amount = this.form.get('amount')!;
    if (rejected && amount.pristine) amount.setValue(defaultPaymentAmount(this.kind, this.balanceNow), { emitEvent: false });
    amount.updateValueAndValidity({ emitEvent: false });
  }

  /** Nút «Tính số dư về 0»: điền số tiền đưa bill về 0; không có số hợp lệ cho loại này hoặc số dư mới chưa về ⇒ không điền. */
  zeroBalance(): void {
    if (this.reloading) return;
    const amount = zeroBalanceAmount(this.kind, this.balanceNow);
    if (amount === null) return;
    this.form.get('amount')!.setValue(amount);
    this.form.get('amount')!.markAsDirty();
    this.cdr.markForCheck();
  }

  /** Nút «Tính số dư về 0» khả dụng khi bill có số dư đúng chiều của loại giao dịch. */
  get zeroAvailable(): boolean { return !this.reloading && zeroBalanceAmount(this.kind, this.balanceNow) !== null; }

  /** Ô số tiền: bắt buộc, số nguyên đồng dương ≤ 13 chữ số, không vượt trần hoàn tiền / công nợ của bill (câu nêu số dư — lõi hiện dưới ô). */
  private amountRule(control: AbstractControl): { [key: string]: unknown } | null {
    const value = moneyValueOf(control.value);
    if (value === null) return { required: true };
    if (!isWholeMoney(value) || value <= 0) return { amount: { messageKey: 'folio.err.amount' } };
    const balance = this.balanceNow;
    const issue = paymentCapIssue(this.kind, balance, value);
    return issue === null ? null : { cap: { messageKey: `folio.err.${issue}`, params: { balance: this.money(balance) } } };
  }

  override saveApi = (_isEdit: boolean): any => {
    if (this.asking) return null;   // đang hỏi xác nhận: bỏ lần bấm thừa, không báo lỗi
    if (this.reloading) return null;   // chờ số dư mới sau lệnh vừa gửi
    if (!this.canSend || this.partnerBlocked || !this.form.valid) return this.errorResult(this.translate.instant('validate.format'));
    return this.save();
  };

  /** Hỏi «Bạn có muốn tạo không?» rồi gửi lệnh; cảnh báo trùng mã ⇒ hỏi «Vẫn ghi» và gửi lại với cờ xác nhận. */
  private async save(): Promise<any> {
    const raw = this.form.getRawValue();
    const amount = numOrNull(raw['amount']);
    const question = this.translate.instant('folio.post.payment.confirmMessage', {
      kind: this.titleText, service: this.selected?.name ?? '', amount: amount === null ? '' : folioMoney(signedAmount(this.kind, amount)),
    });
    const where = this.translate.instant('folio.post.targetLine', { target: this.targetPath.slice(0, -1).join(' › '), page: this.target.page });
    const ok = await this.askConfirm({
      title: this.translate.instant('folio.post.payment.confirmTitle'),
      message: `${question} · ${where}`,
      icon: 'help_outline', variant: 'primary', okLabel: this.translate.instant('folio.post.create'), cancelLabel: this.translate.instant('folio.back'), focusOk: true,   // UI-08-03-10
    });
    if (!ok || this.destroyed) return null;
    return this.send(false);
  }

  /** Gửi lệnh thanh toán, kèm cờ xác nhận khi người dùng chọn «Vẫn ghi» sau cảnh báo trùng mã. */
  private async send(confirmDuplicateRef: boolean): Promise<any> {
    const draft = buildPaymentPayload(this.form.getRawValue(), this.reservationId, this.kind, confirmDuplicateRef, this.expectedDate, '');
    const result = await this.submit(draft, (requestId) => this.service.postPayment({ ...draft, requestId }), { kind: 'payment', paymentKind: this.kind }, (sent) => this.askDuplicateRef(sent));
    if (this.lastResult && draft.serviceId !== null) {
      this.posted = { serviceId: draft.serviceId, amount: draft.amount };
      rememberMethod(this.memoryScope, this.kind, draft.serviceId);
    }
    return result;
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

  /**
   * «Lưu & thêm mới» (R-08-03-20): giữ phương thức và đích; số tiền, mã tham chiếu, ghi chú PHẢI TRỐNG — đặt null tường minh, không dựa vào giá trị lúc mở
   * và không điền sẵn lại (tránh thu / hoàn hai lần).
   */
  afterResetForNext = (): void => {
    const posted = this.posted;
    this.posted = null;
    this.done = posted && this.lastResult ? { amount: posted.amount, balance: this.lastResult.billBalance } : null;
    this.lastResult = null;
    this.moreOpened = false;
    const target = this.target;
    this.form.patchValue({ page: target.page, folioReservationRoomId: target.folioKey, serviceId: posted?.serviceId ?? null, amount: null, paymentRef: null, note: null }, { emitEvent: false });
    for (const name of ['serviceId', 'amount', 'paymentRef']) this.form.get(name)!.updateValueAndValidity({ emitEvent: false });
    this.cdr.markForCheck();
  };
}
