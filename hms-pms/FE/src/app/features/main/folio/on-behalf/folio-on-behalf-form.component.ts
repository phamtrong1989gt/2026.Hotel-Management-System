// on-behalf/folio-on-behalf-form.component.ts — M11 «Hộp Thanh toán thay khách bỏ đi» (form-dialog create-only, dialog-lg, tông warn; F-08-03 R-08-03-24…32, lệnh `PostPaymentOnBehalf`; hành động NHẠY CẢM).
// Như hộp THANH TOÁN (loại 0) nhưng MỘT ô «Lý do» bắt buộc 1–500 thay ô Ghi chú; Folio / Trang chỉ chọn được bill còn số dư DƯƠNG (Folio chưa đóng sổ); số tiền không vượt số còn nợ của bill.
// Có g-note cảnh báo tiền thật của nhân viên, hộp xác nhận «Vẫn ghi» trước khi gửi, cảnh báo MỀM trùng mã tham chiếu. KHÔNG «LƯU & THÊM MỚI» (hideSaveNew — UL22). UI/UX HOÃN (ui-debt.md UI-08-03-2): control có sẵn, KHÔNG SCSS riêng.
// Lỗi theo bill nằm TRÊN Ô (lõi hiện dưới ô; «Validate = CHỈ lõi», UL34): bill không còn nợ ⇒ ô Trang (`noDebt`), số tiền vượt số còn nợ ⇒ ô Số tiền (`cap`, câu nêu số dư).
import { ChangeDetectionStrategy, Component, DestroyRef, Inject, Injector, OnInit, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { SharedModule } from '@ui/shared.module';
import { rangeWithMessage } from '@core/utils/field-validators.util';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { FOLIO_PAYMENT_KIND, FOLIO_TEXT_MAX, FolioServiceOptionDTO } from '../folio.model';
import { FolioService } from '../folio.service';
import { FolioWriteBase, FolioWriteData } from '../folio.write-base';
import { IntentSend } from '../folio.intent';
import { billBalance, cleanText, folioMoney, folioOptionName, moneyValueOf, isWholeMoney, numOrNull, readMoney, roomIdOf } from '../folio.util';
import { buildOnBehalfPayload, debtBills, defaultDebtBill, onBehalfIssue } from '../folio.dot2.util';

export interface FolioOnBehalfData extends FolioWriteData {}

@Component({
  selector: 'app-folio-on-behalf-form',
  templateUrl: './folio-on-behalf-form.component.html',
  imports: [SharedModule, GErrorStateComponent, GSkeletonComponent],
  providers: [FolioService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class FolioOnBehalfFormComponent extends FolioWriteBase implements OnInit {
  serviceOptions: { id: number; name: string }[] = [];
  folioOptions: { id: number; name: string }[] = [];
  private readonly destroyRef = inject(DestroyRef);

  /** Dựng form (sáu ô) và bộ giữ mã RequestIntent riêng cho (thanh toán thay, đơn). */
  constructor(
    dialogRef: MatDialogRef<FolioOnBehalfFormComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: FolioOnBehalfData,
    injector: Injector,
  ) {
    super(injector, dialogRef, `onbehalf:${data.reservationId}`);
    this.form = this.fb.group({
      serviceId: [null, [(c: AbstractControl) => (c.value === null || c.value === '' ? { required: true } : null)]],
      folioReservationRoomId: [null],
      page: [null, [Validators.required, (c: AbstractControl) => this.pageRule(c)]],
      amount: [null, [(c: AbstractControl) => this.amountRule(c)]],
      paymentRef: [null, [(c: AbstractControl) => (this.refRequired && !String(c.value ?? '').trim() ? { required: true } : null), Validators.maxLength(50)]],
      reason: [null, [(c: AbstractControl) => (cleanText(c.value) === null ? { required: true } : null), Validators.maxLength(FOLIO_TEXT_MAX)]],
    });
  }

  /** Gắn nhãn, đăng ký các ô phụ thuộc và nạp ngữ cảnh «payment» loại Thanh toán. */
  ngOnInit(): void {
    this.initFormWithDto();
    this.form.get('serviceId')!.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.form.get('paymentRef')!.updateValueAndValidity({ emitEvent: false }));
    for (const name of ['folioReservationRoomId', 'page']) {
      this.form.get(name)!.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => {
        this.form.get('amount')!.updateValueAndValidity({ emitEvent: false });
        this.form.get('page')!.updateValueAndValidity({ emitEvent: false });
      });
    }
    this.load();
  }

  /** Tiêu đề hộp. */
  get titleText(): string { return this.translate.instant('folio.onBehalf.title'); }

  /** Dịch vụ đang chọn. */
  get selected(): FolioServiceOptionDTO | null { return this.context?.services.find((s) => s.id === numOrNull(this.form?.get('serviceId')?.value)) ?? null; }

  /** Mã tham chiếu bắt buộc khi dịch vụ có cờ `RequirePaymentRef`. */
  get refRequired(): boolean { return !!this.selected?.requirePaymentRef; }

  /** Đơn không có bill nào còn nợ (Folio chưa đóng sổ) ⇒ không mở được hộp. */
  get noDebt(): boolean { return !!this.context && debtBills(this.context.bills).length === 0; }

  /** Số dư bill đang chọn (Folio + trang) — 0 khi bill chưa có giao dịch. */
  get balanceNow(): number {
    return billBalance(this.context?.bills ?? [], roomIdOf(this.form?.get('folioReservationRoomId')?.value), numOrNull(this.form?.get('page')?.value));
  }

  /** Số dư sau khi ghi (Thanh toán trừ số dư); chưa nhập số tiền hợp lệ ⇒ null. */
  get balanceAfter(): number | null {
    const read = readMoney(this.form.get('amount')?.value, this.form.get('amount')?.errors);
    return read.kind === 'ok' && read.value > 0 ? this.balanceNow - read.value : null;
  }

  /** Nạp ngữ cảnh (kind = payment, loại Thanh toán), dựng danh sách phương thức và Folio còn nợ, điền sẵn bill còn nợ. */
  load(): void {
    this.loadContext('payment', FOLIO_PAYMENT_KIND.Payment, (ctx) => {
      this.serviceOptions = ctx.services.map((s) => ({ id: s.id, name: s.isCash ? `${s.name} (${this.translate.instant('folio.post.payment.cash')})` : s.name }));
      const debtKeys = new Set(debtBills(ctx.bills).map((b) => b.folioReservationRoomId ?? 0));
      this.folioOptions = ctx.rooms.filter((r) => debtKeys.has(r.folioKey)).map((r) => ({ id: r.folioKey, name: folioOptionName(r, this.translate.instant('folio.card.noRoom')) }));
      if (this.form.get('page')!.value === null) {
        const bill = defaultDebtBill(ctx.bills, this.data.folioKey ?? 0, this.data.page);
        if (bill) this.form.patchValue({ page: bill.page, folioReservationRoomId: bill.folioReservationRoomId ?? 0 }, { emitEvent: false });
      }
      for (const name of ['page', 'amount', 'paymentRef']) this.form.get(name)!.updateValueAndValidity({ emitEvent: false });
      this.cdr.markForCheck();
    });
  }

  /** Kiểm ô trang: 1..CF-08 và bill (Folio, trang) PHẢI còn số dư dương (R-08-03-24). */
  private pageRule(control: AbstractControl): { [key: string]: unknown } | null {
    const range = rangeWithMessage(1, this.context?.maxPage ?? 99, 'folio.err.page')(control);
    if (range) return range;
    if (!this.context || numOrNull(control.value) === null) return null;
    const bill = billBalance(this.context.bills, roomIdOf(this.form?.get('folioReservationRoomId')?.value), numOrNull(control.value));
    return onBehalfIssue(bill, null) === 'noDebt' ? { noDebt: { messageKey: 'folio.err.onBehalf.noDebt' } } : null;
  }

  /** Ô số tiền: bắt buộc, số nguyên đồng dương ≤ 13 chữ số, không vượt số còn nợ của bill (câu nêu số dư — lõi hiện dưới ô). */
  private amountRule(control: AbstractControl): { [key: string]: unknown } | null {
    const value = moneyValueOf(control.value);
    if (value === null) return { required: true };
    if (!isWholeMoney(value) || value <= 0) return { amount: { messageKey: 'folio.err.amount' } };
    const balance = this.balanceNow;
    return onBehalfIssue(balance, value) === 'cap' ? { cap: { messageKey: 'folio.err.onBehalf.capBalance', params: { balance: this.money(balance) } } } : null;
  }

  override saveApi = (_isEdit: boolean): any => {
    if (this.asking) return null;   // đang hỏi xác nhận: bỏ lần bấm thừa, không báo lỗi
    if (!this.canSend || this.noDebt || !this.form.valid) return this.errorResult(this.translate.instant('validate.format'));
    return this.save();
  };

  /** Hỏi xác nhận (hành động nhạy cảm) rồi gửi lệnh; cảnh báo trùng mã ⇒ hỏi «Vẫn ghi» và gửi lại với cờ xác nhận. */
  private async save(): Promise<any> {
    const amount = numOrNull(this.form.getRawValue()['amount']);
    const ok = await this.askConfirm({
      title: this.translate.instant('folio.onBehalf.confirmTitle'),
      message: this.translate.instant('folio.onBehalf.confirmMessage', { service: this.selected?.name ?? '', amount: amount === null ? '' : folioMoney(amount) }),
      icon: 'warning', variant: 'warn', okLabel: this.translate.instant('folio.onBehalf.ok'), cancelLabel: this.translate.instant('folio.back'),
    });
    if (!ok || this.destroyed) return null;
    return this.send(false);
  }

  /** Gửi lệnh, kèm cờ xác nhận khi người dùng chọn «Vẫn ghi» sau cảnh báo trùng mã. */
  private send(confirmDuplicateRef: boolean): Promise<any> {
    const draft = buildOnBehalfPayload(this.form.getRawValue(), this.reservationId, confirmDuplicateRef, this.expectedDate, '');
    return this.submit(draft, (requestId) => this.service.postPaymentOnBehalf({ ...draft, requestId }), { kind: 'payment', paymentKind: FOLIO_PAYMENT_KIND.Payment }, (sent) => this.askDuplicateRef(sent));
  }

  /** Cảnh báo MỀM trùng mã tham chiếu: «Vẫn ghi» gửi lại với `confirmDuplicateRef`, «Quay lại» giữ hộp. */
  private async askDuplicateRef(sent: IntentSend): Promise<any> {
    const again = await this.askConfirm({
      title: this.translate.instant('folio.post.payment.dupRefTitle'), message: sent.outcome.message || this.translate.instant('folio.post.payment.dupRefMessage'),
      icon: 'warning', variant: 'warn', okLabel: this.translate.instant('folio.post.payment.dupRefOk'), cancelLabel: this.translate.instant('folio.back'),
    });
    if (!again || this.destroyed) return null;
    return this.send(true);
  }
}
