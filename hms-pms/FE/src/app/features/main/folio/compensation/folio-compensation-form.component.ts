// compensation/folio-compensation-form.component.ts — M8 «Hộp Ghi đền bù» (form-dialog create-only, dialog-lg, tông warn; F-08-02 R-08-02-36…41). Chỉ khi CF-29 Tắt (máy chủ báo `canOpen`); phòng liên quan bắt buộc (mọi phòng-đơn
// của đơn, kể cả đã Checkout); số tiền ≤ số khách còn nợ của bill; lý do 1–500. KHÔNG «LƯU & THÊM MỚI» (UL22 hideSaveNew). Hành động nhạy cảm — máy chủ vẫn kiểm lại (COMPENSATION_CAP).
// Vượt trần = lỗi CỦA ô Số tiền (`cap` mang câu + số dư — lõi hiện dưới ô; «Validate = CHỈ lõi», UL34), không vẽ chữ đỏ ở dải số dư.
// [dev 2026-12-11, khuôn hộp ghi đợt 1, «1a»] Không còn ô «Folio đích» / «Trang»: ghi vào bill đang xem (chỉ đọc cạnh tiêu đề); bill đó không còn nợ mà bill khác có ⇒ tự chọn bill còn nợ, kèm «Đổi bill»; đơn không bill nào nợ ⇒ khoá hộp.
import { ChangeDetectionStrategy, Component, DestroyRef, Inject, Injector, OnInit, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { SharedModule } from '@ui/shared.module';
import { rangeWithMessage } from '@core/utils/field-validators.util';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { FOLIO_TEXT_MAX, FolioAmountQuery } from '../folio.model';
import { amountQueryFromCompensation } from '../folio.amount.util';
import { FolioAmountSummaryComponent } from '../amount-summary/folio-amount-summary.component';
import { FolioService } from '../folio.service';
import { FolioWriteBase, FolioWriteData } from '../folio.write-base';
import { billBalance, buildCompensationPayload, cleanText, compensationCap, folioRoomName, moneyValueOf, isWholeMoney, numOrNull, postPageOf, readMoney, roomIdOf } from '../folio.util';
import { defaultDebtBill } from '../folio.dot2.util';
import { FolioWriteTargetComponent } from '../write-frame/folio-write-target.component';
import { FolioBalanceStripComponent } from '../write-frame/folio-balance-strip.component';
import { FolioAutoBillComponent, FolioBillChoice } from '../write-frame/folio-auto-bill.component';

export interface FolioCompensationData extends FolioWriteData {}

@Component({
  selector: 'app-folio-compensation-form',
  templateUrl: './folio-compensation-form.component.html',
  imports: [SharedModule, GErrorStateComponent, GSkeletonComponent, FolioAmountSummaryComponent, FolioWriteTargetComponent, FolioBalanceStripComponent, FolioAutoBillComponent],
  providers: [FolioService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class FolioCompensationFormComponent extends FolioWriteBase implements OnInit {
  useRoomOptions: { id: number; name: string }[] = [];
  /** «Ghi vào …» cạnh tiêu đề. */
  targetPath: string[] = [];
  /** Đã tự chọn bill còn nợ (chỗ đang xem không nợ). */
  autoPicked = false;
  billChoices: FolioBillChoice[] = [];
  /** Đơn không còn bill nào có số khách nợ. */
  private noDebt = false;
  /** «Tổng» máy chủ vừa tính (âm) — số dư sau khi ghi và câu xác nhận. */
  readonly previewTotal = signal<number | null>(null);
  protected override readonly offScreenFields: readonly string[] = ['folioReservationRoomId', 'page'];
  private readonly destroyRef = inject(DestroyRef);

  /** Dựng form (năm ô) và bộ giữ mã RequestIntent của lệnh Ghi đền bù. */
  constructor(
    dialogRef: MatDialogRef<FolioCompensationFormComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: FolioCompensationData,
    injector: Injector,
  ) {
    super(injector, dialogRef, `compensation:${data.reservationId}`);
    this.form = this.fb.group({
      useReservationRoomId: [null, [(c: AbstractControl) => (roomIdOf(c.value) === null ? { required: true } : null)]],
      folioReservationRoomId: [null],
      page: [null, [Validators.required, (c: AbstractControl) => rangeWithMessage(1, this.context?.maxPage ?? 99, 'folio.err.page')(c)]],
      amount: [null, [(c: AbstractControl) => this.amountRule(c)]],
      reason: [null, [(c: AbstractControl) => (cleanText(c.value) === null ? { required: true } : null), Validators.maxLength(FOLIO_TEXT_MAX)]],
    });
  }

  /** Gắn nhãn, đăng ký các ô phụ thuộc và nạp ngữ cảnh «compensation». */
  ngOnInit(): void {
    this.initFormWithDto();
    for (const name of ['folioReservationRoomId', 'page']) {
      this.form.get(name)!.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.form.get('amount')!.updateValueAndValidity({ emitEvent: false }));
    }
    const options = this.controlOptions?.['amount'];
    if (options) options.label = 'folio.post.compensation.amount';
    this.load();
  }

  /** Dựng tiêu đề hộp từ khoá dịch của chức năng. */
  get titleText(): string { return this.translate.instant('folio.post.compensation.title'); }

  /** Khối tóm tắt tiền (dev 2026-12-03): dịch vụ đền bù do máy chủ chọn (mã gán COMPENSATION), số tiền lấy từ ĐÚNG thân lệnh ghi. */
  get amountQuery(): FolioAmountQuery | null { return amountQueryFromCompensation(buildCompensationPayload(this.form.getRawValue(), this.reservationId, this.expectedDate, '')); }

  /** Hộp không ghi được: MỘT câu lý do (điều kiện của máy chủ, hoặc đơn không còn bill nợ). */
  get blockedText(): string | null {
    return this.blockedReason ?? (this.noDebt ? this.translate.instant('folio.write.noDebt.compensation') : null);
  }

  /** Folio / trang đang ghi (để đánh dấu trong menu «Đổi bill»). */
  get pickedFolioKey(): number | null { return this.form?.get('folioReservationRoomId')?.value ?? null; }
  /** Số trang đang ghi, đi cặp với Folio đang ghi. */
  get pickedPage(): number | null { return this.form?.get('page')?.value ?? null; }

  /** Số dư bill chịu ghi (Folio + trang). */
  get balanceNow(): number {
    return billBalance(this.context?.bills ?? [], roomIdOf(this.form?.get('folioReservationRoomId')?.value), numOrNull(this.form?.get('page')?.value));
  }

  /** Số dư sau khi ghi (đền bù ghi ÂM): theo «Tổng» máy chủ tính, chưa có thì theo số tiền đang gõ — null khi chưa nhập số tiền hợp lệ. */
  get balanceAfter(): number | null {
    const read = readMoney(this.form.get('amount')?.value, this.form.get('amount')?.errors);
    if (read.kind !== 'ok' || read.value <= 0) return null;
    return this.balanceNow + (this.previewTotal() ?? -read.value);
  }

  /** Số máy chủ vừa trả ở khối tiền (đang tính lại ⇒ chưa dùng). */
  onTotal(state: { total: number | null; pending: boolean }): void { this.previewTotal.set(state.pending ? null : state.total); }

  /** Nạp ngữ cảnh (kind = compensation), dựng danh sách phòng-đơn, đặt nơi ghi. */
  load(): void {
    this.loadContext('compensation', null, (ctx) => {
      this.useRoomOptions = ctx.rooms.filter((r) => r.folioKey !== 0).map((r) => ({ id: r.folioKey, name: folioRoomName(r, this.translate.instant('folio.card.noRoom')) }));
      // Lần đầu, hoặc bill đang chọn vừa hết nợ (máy khác vừa thu) ⇒ chọn lại.
      if (this.form.get('page')!.value === null || this.balanceNow <= 0) this.placeBill();
      this.billChoices = this.debtChoices();
      for (const name of ['page', 'amount']) this.form.get(name)!.updateValueAndValidity({ emitEvent: false });
      this.cdr.markForCheck();
    });
  }

  /** Nơi ghi (dev «1a»): bill đang xem nếu còn nợ; không thì bill còn nợ đầu tiên (kèm «Đổi bill»); đơn không còn bill nợ ⇒ khoá hộp. */
  private placeBill(): void {
    const bills = this.context?.bills ?? [];
    const viewed = { folioKey: this.data.folioKey ?? 0, page: postPageOf(this.data.page) };
    const owes = billBalance(bills, roomIdOf(viewed.folioKey), viewed.page) > 0;
    const debt = owes ? null : defaultDebtBill(bills, viewed.folioKey, viewed.page);
    this.autoPicked = !!debt;
    this.noDebt = !owes && !debt;
    this.moveTo(debt ? { folioKey: debt.folioReservationRoomId ?? 0, page: debt.page } : viewed);
  }

  /** Đặt nơi ghi; phòng liên quan theo Folio phòng đó (người ghi chưa tự chọn). */
  private moveTo(bill: { folioKey: number; page: number }): void {
    this.form.patchValue({ folioReservationRoomId: bill.folioKey, page: bill.page }, { emitEvent: false });
    const room = this.form.get('useReservationRoomId')!;
    if (room.pristine) room.setValue(bill.folioKey || this.data.folioKey || null, { emitEvent: false });
    this.targetPath = this.pathOf(bill.folioKey, bill.page);
  }

  /** «Đổi bill». */
  pickBill(choice: FolioBillChoice): void {
    this.moveTo(choice);
    this.form.get('amount')!.updateValueAndValidity({ emitEvent: false });
    this.cdr.markForCheck();
  }

  /** Số tiền đền bù: số nguyên đồng dương, tối đa bằng số khách còn nợ của bill (câu nêu số dư — lõi hiện dưới ô). */
  private amountRule(control: AbstractControl): { [key: string]: unknown } | null {
    const value = moneyValueOf(control.value);
    if (value === null) return { required: true };
    if (!isWholeMoney(value) || value <= 0) return { amount: { messageKey: 'folio.err.amount' } };
    const balance = this.balanceNow;
    return value > compensationCap(balance) ? { cap: { messageKey: balance > 0 ? 'folio.err.compensationCap' : 'folio.err.noDebt', params: { balance: this.money(balance) } } } : null;
  }

  override saveApi = (_isEdit: boolean): any => {
    if (this.asking) return null;   // đang hỏi xác nhận: bỏ lần bấm thừa, không báo lỗi
    if (!this.canSend || this.noDebt || !this.form.valid) return this.errorResult(this.translate.instant('validate.format'));
    return this.save();
  };

  /** Hỏi «Ghi đền bù?» (việc · phòng · số tiền · nơi ghi, tông cảnh báo) rồi gửi lệnh theo ý định. */
  private async save(): Promise<any> {
    const action = this.translate.instant('folio.write.action.compensation');
    const room = this.useRoomOptions.find((r) => r.id === this.form.get('useReservationRoomId')!.value)?.name ?? '';
    // Câu hỏi nói SỐ NGƯỜI GÕ (dương) + động từ «Đền bù» như hộp ghi tiền (D1a, dev 2026-12-24 Q1); dấu âm của sổ chỉ nằm ở sổ giao dịch.
    const ok = await this.confirmPayment(action, this.translate.instant('folio.write.verb.compensation'), numOrNull(this.form.get('amount')!.value), room, this.targetPath, this.pickedPage, [], { variant: 'warn' });
    if (!ok || this.destroyed) return null;
    const draft = buildCompensationPayload(this.form.getRawValue(), this.reservationId, this.expectedDate, '');
    return this.submit(draft, (requestId) => this.service.postCompensation({ ...draft, requestId }), { kind: 'compensation', paymentKind: null });
  }
}
