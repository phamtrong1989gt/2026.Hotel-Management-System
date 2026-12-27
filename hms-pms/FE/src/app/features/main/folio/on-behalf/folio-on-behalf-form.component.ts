// on-behalf/folio-on-behalf-form.component.ts — M11 «Hộp Thanh toán thay khách bỏ đi» (form-dialog create-only, dialog-lg, tông warn; F-08-03 R-08-03-24…32, lệnh `PostPaymentOnBehalf`; hành động NHẠY CẢM).
// Như hộp THANH TOÁN (loại 0) nhưng MỘT ô «Lý do» bắt buộc 1–500 thay ô Ghi chú; Folio / Trang chỉ chọn được bill còn số dư DƯƠNG (Folio chưa đóng sổ); số tiền không vượt số còn nợ của bill.
// Có g-note cảnh báo tiền thật của nhân viên, hộp xác nhận «Vẫn ghi» trước khi gửi, cảnh báo MỀM trùng mã tham chiếu. KHÔNG «LƯU & THÊM MỚI» (hideSaveNew — UL22). UI/UX HOÃN (ui-debt.md UI-08-03-2): control có sẵn, KHÔNG SCSS riêng.
// Lỗi theo bill nằm TRÊN Ô (lõi hiện dưới ô; «Validate = CHỈ lõi», UL34): số tiền vượt số còn nợ ⇒ ô Số tiền (`cap`, câu nêu số dư).
// [dev 2026-12-11, khuôn hộp ghi đợt 1, «1a»] Không còn ô «Folio đích» / «Trang»: ghi vào bill đang xem (chỉ đọc cạnh tiêu đề); bill đó không còn nợ mà bill khác có ⇒ tự chọn bill còn nợ, kèm «Đổi bill»; đơn không bill nào nợ ⇒ khoá hộp.
// Số tiền điền sẵn = số còn nợ của bill (người ghi chưa gõ); mã tham chiếu nằm ở «Tuỳ chọn khác» (phương thức bắt buộc mã thì ra ngoài).
import { ChangeDetectionStrategy, Component, DestroyRef, Inject, Injector, OnInit, ViewChild, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { MatExpansionPanel } from '@angular/material/expansion';
import { SharedModule } from '@ui/shared.module';
import { OpenShiftButtonComponent } from '../../../shared/open-shift-button.component';
import { rangeWithMessage } from '@core/utils/field-validators.util';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { FOLIO_PAYMENT_KIND, FOLIO_TEXT_MAX, FolioServiceOptionDTO } from '../folio.model';
import { FolioService } from '../folio.service';
import { FolioWriteBase, FolioWriteData } from '../folio.write-base';
import { IntentSend } from '../folio.intent';
import { billBalance, cleanText, folioMoney, methodLabel, moneyValueOf, isWholeMoney, numOrNull, postPageOf, readMoney, roomIdOf } from '../folio.util';
import { buildOnBehalfPayload, debtBills, defaultDebtBill, onBehalfIssue } from '../folio.dot2.util';
import { PayForOption, payForDefault, payForOptions } from '../folio.payfor.util';
import { FolioWriteTargetComponent } from '../write-frame/folio-write-target.component';
import { FolioBalanceStripComponent } from '../write-frame/folio-balance-strip.component';
import { FolioAutoBillComponent, FolioBillChoice } from '../write-frame/folio-auto-bill.component';

export interface FolioOnBehalfData extends FolioWriteData {}

@Component({
  selector: 'app-folio-on-behalf-form',
  templateUrl: './folio-on-behalf-form.component.html',
  imports: [SharedModule, OpenShiftButtonComponent, GErrorStateComponent, GSkeletonComponent, FolioWriteTargetComponent, FolioBalanceStripComponent, FolioAutoBillComponent],
  providers: [FolioService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class FolioOnBehalfFormComponent extends FolioWriteBase implements OnInit {
  serviceOptions: { id: number; name: string }[] = [];
  /** Lựa chọn của ô «Trả cho phòng» (rỗng ⇒ ẩn ô). */
  payForChoices: PayForOption[] = [];
  /** «Ghi vào …» cạnh tiêu đề. */
  targetPath: string[] = [];
  /** Đã tự chọn bill còn nợ (chỗ đang xem không nợ). */
  autoPicked = false;
  billChoices: FolioBillChoice[] = [];
  moreOpened = false;
  protected override readonly offScreenFields: readonly string[] = ['folioReservationRoomId', 'page'];
  @ViewChild(MatExpansionPanel) private morePanel?: MatExpansionPanel;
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
      payFor: [null as string | null],
      paymentRef: [null, [(c: AbstractControl) => (this.refRequired && !String(c.value ?? '').trim() ? { required: true } : null), Validators.maxLength(50)]],
      reason: [null, [(c: AbstractControl) => (cleanText(c.value) === null ? { required: true } : null), Validators.maxLength(FOLIO_TEXT_MAX)]],
    });
  }

  /** Gắn nhãn, đăng ký các ô phụ thuộc và nạp ngữ cảnh «payment» loại Thanh toán. */
  ngOnInit(): void {
    this.initFormWithDto();
    this.controlOptions['serviceId'].label = 'folio.pay.method';   // ô «Dịch vụ» của hộp thu chi là PHƯƠNG THỨC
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

  /** Hộp không ghi được: MỘT câu lý do (điều kiện của máy chủ, hoặc đơn không còn bill nợ). */
  get blockedText(): string | null {
    return this.blockedReason ?? (this.noDebt ? this.translate.instant('folio.onBehalf.noDebt') : null);
  }

  /** Folio / trang đang ghi (để đánh dấu trong menu «Đổi bill»). */
  get pickedFolioKey(): number | null { return this.form?.get('folioReservationRoomId')?.value ?? null; }
  /** Số trang đang ghi, đi cặp với Folio đang ghi. */
  get pickedPage(): number | null { return this.form?.get('page')?.value ?? null; }

  /** Khối thu gọn tự mở khi mã tham chiếu trong đó đã có giá trị hoặc đang lỗi. */
  get moreExpanded(): boolean {
    const ref = this.form?.get('paymentRef');
    return this.moreOpened || !!ref?.value || !!ref?.errors;
  }

  /** Móc của `g-dialog-footer`: mở khối thu gọn trước khi nhảy tới ô lỗi nằm trong đó. */
  beforeFocusInvalid(): void {
    if (!this.refRequired && this.form.get('paymentRef')?.errors) this.morePanel?.open();
  }

  /** Nạp ngữ cảnh (kind = payment, loại Thanh toán), dựng danh sách phương thức, đặt nơi ghi. */
  load(): void {
    this.loadContext('payment', FOLIO_PAYMENT_KIND.Payment, (ctx) => {
      this.serviceOptions = ctx.services.map((s) => ({ id: s.id, name: methodLabel(s.name, s.isCash, this.translate.instant('folio.post.payment.cash')) }));
      // Lần đầu, hoặc bill đang chọn vừa hết nợ (máy khác vừa thu) ⇒ chọn lại.
      if (this.form.get('page')!.value === null || this.balanceNow <= 0) this.placeBill();
      else this.syncPayFor();
      this.billChoices = this.debtChoices();
      for (const name of ['page', 'amount', 'paymentRef']) this.form.get(name)!.updateValueAndValidity({ emitEvent: false });
      this.cdr.markForCheck();
    });
  }

  /** Nơi ghi (dev «1a»): bill đang xem nếu còn nợ; không thì bill còn nợ đầu tiên (kèm «Đổi bill»). */
  private placeBill(): void {
    const bills = this.context?.bills ?? [];
    const viewed = { folioKey: this.data.folioKey ?? 0, page: postPageOf(this.data.page) };
    const owes = billBalance(bills, roomIdOf(viewed.folioKey), viewed.page) > 0;
    const debt = owes ? null : defaultDebtBill(bills, viewed.folioKey, viewed.page);
    this.autoPicked = !!debt;
    this.moveTo(debt ? { folioKey: debt.folioReservationRoomId ?? 0, page: debt.page } : viewed);
  }

  /** Đặt nơi ghi; số tiền điền theo số còn nợ của bill đó (người ghi chưa gõ). */
  private moveTo(bill: { folioKey: number; page: number }): void {
    this.form.patchValue({ folioReservationRoomId: bill.folioKey, page: bill.page }, { emitEvent: false });
    this.targetPath = this.pathOf(bill.folioKey, bill.page);
    const amount = this.form.get('amount')!;
    if (amount.pristine) amount.setValue(this.balanceNow > 0 ? this.balanceNow : null, { emitEvent: false });
    this.syncPayFor();
  }

  /** Ô «Trả cho phòng»: lựa chọn theo số thiếu mới nhất; người ghi chưa chọn thì đặt mặc định (R-08-03-41). */
  private syncPayFor(): void {
    const folioKey = numOrNull(this.form.get('folioReservationRoomId')?.value);
    const rooms = this.context?.rooms ?? [];
    this.payForChoices = payForOptions(rooms, FOLIO_PAYMENT_KIND.Payment, folioKey, (key, params) => this.translate.instant(key, params));
    const control = this.form.get('payFor')!;
    if (control.pristine || !this.payForChoices.some((o) => o.id === control.value)) control.setValue(payForDefault(this.payForChoices, rooms, FOLIO_PAYMENT_KIND.Payment, folioKey), { emitEvent: false });
  }

  /** «Đổi bill». */
  pickBill(choice: FolioBillChoice): void {
    this.moveTo(choice);
    for (const name of ['page', 'amount']) this.form.get(name)!.updateValueAndValidity({ emitEvent: false });
    this.cdr.markForCheck();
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

  /** Hỏi «Ghi thanh toán thay?» (việc · phương thức · số tiền · nơi ghi, kèm câu không hoàn tác — hành động nhạy cảm) rồi gửi lệnh; cảnh báo trùng mã ⇒ hỏi «Vẫn ghi» và gửi lại với cờ xác nhận. */
  private async save(): Promise<any> {
    const amount = numOrNull(this.form.getRawValue()['amount']);
    const action = this.translate.instant('folio.write.action.onBehalf');
    const method = this.selected?.name ?? '';
    const warning = this.translate.instant('folio.onBehalf.confirmMessage', { service: method, amount: amount === null ? '' : folioMoney(amount) });
    const ok = await this.confirmPayment(action, this.translate.instant('folio.write.verb.onBehalf'), amount, method, this.targetPath, this.pickedPage, [warning], { icon: 'warning', variant: 'warn' });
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
