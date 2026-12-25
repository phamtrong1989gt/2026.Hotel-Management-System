// discount/folio-discount-form.component.ts — M9 «Hộp Giảm giá toàn đơn» (form-dialog create-only, dialog-lg, tông warn; F-08-02 R-08-02-42…48). Kiểu giảm: công tắc Số tiền · Phần trăm (Phần trăm CHỈ cho dịch vụ `IsNET`); kiểu kia khoá và
// KHÔNG gửi; lý do 1–500 (kiểu Phần trăm ≤ 450). Cảnh báo MỀM khi số giảm vượt số khách còn nợ (không khoá — cơ sở % do máy chủ tính dưới khoá). KHÔNG «LƯU & THÊM MỚI» (hideSaveNew).
// [dev 2026-12-11, khuôn hộp ghi đợt 1] Tên «Giảm giá»; không còn ô «Folio đích» / «Trang» (ghi vào bill đang xem, chỉ đọc cạnh tiêu đề — «1a»); kiểu giảm chọn «Theo % · Số tiền» như khối Chiết khấu; một dịch vụ giảm giá thì chọn sẵn.
import { ChangeDetectionStrategy, Component, DestroyRef, Inject, Injector, OnInit, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { SharedModule } from '@ui/shared.module';
import { rangeWithMessage } from '@core/utils/field-validators.util';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { FolioAmountQuery, FolioServiceOptionDTO } from '../folio.model';
import { amountQueryFromDiscount } from '../folio.amount.util';
import { FolioAmountSummaryComponent } from '../amount-summary/folio-amount-summary.component';
import { FolioService } from '../folio.service';
import { FolioWriteBase, FolioWriteData } from '../folio.write-base';
import { billBalance, buildDiscountPayload, cleanText, discountExceedsDebt, discountReasonMax, discountTypedText, folioRoomName, moneyValueOf, isPositiveWithin, isWholeMoney, numOrNull, percentAllowed, postPageOf, readMoney, roomIdOf } from '../folio.util';
import { FolioWriteTargetComponent } from '../write-frame/folio-write-target.component';
import { FolioBalanceStripComponent } from '../write-frame/folio-balance-strip.component';

export interface FolioDiscountData extends FolioWriteData {}

@Component({
  selector: 'app-folio-discount-form',
  templateUrl: './folio-discount-form.component.html',
  imports: [SharedModule, GErrorStateComponent, GSkeletonComponent, FolioAmountSummaryComponent, FolioWriteTargetComponent, FolioBalanceStripComponent],
  providers: [FolioService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class FolioDiscountFormComponent extends FolioWriteBase implements OnInit {
  serviceOptions: { id: number; name: string }[] = [];
  useRoomOptions: { id: number; name: string }[] = [];
  /** Hai kiểu giảm của nút chọn (mã = giá trị ô `isPercent`). */
  kinds: { id: boolean; name: string }[] = [];
  /** «Ghi vào …» cạnh tiêu đề. */
  targetPath: string[] = [];
  /** «Tổng» máy chủ vừa tính (âm) — số dư sau khi ghi và câu xác nhận. */
  readonly previewTotal = signal<number | null>(null);
  protected override readonly offScreenFields: readonly string[] = ['folioReservationRoomId', 'page'];
  private readonly destroyRef = inject(DestroyRef);

  /** Dựng form (tám ô) và bộ giữ mã RequestIntent của lệnh Giảm giá toàn đơn. */
  constructor(
    dialogRef: MatDialogRef<FolioDiscountFormComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: FolioDiscountData,
    injector: Injector,
  ) {
    super(injector, dialogRef, `discount:${data.reservationId}`);
    this.form = this.fb.group({
      serviceId: [null, [(c: AbstractControl) => (c.value === null || c.value === '' ? { required: true } : null)]],
      useReservationRoomId: [null, [(c: AbstractControl) => (this.selected?.requireRoom && roomIdOf(c.value) === null ? { required: true } : null)]],
      folioReservationRoomId: [null],
      page: [null, [Validators.required, (c: AbstractControl) => rangeWithMessage(1, this.context?.maxPage ?? 99, 'folio.err.page')(c)]],
      isPercent: [false, [(c: AbstractControl) => (typeof c.value === 'boolean' ? null : { required: true })]],
      amount: [null, [(c: AbstractControl) => this.amountRule(c)]],
      percent: [null, [(c: AbstractControl) => this.percentRule(c)]],
      reason: [null, [(c: AbstractControl) => this.reasonRule(c)]],
    });
  }

  /** Gắn nhãn, đăng ký các ô phụ thuộc (kiểu giảm, dịch vụ) và nạp ngữ cảnh «discount». */
  ngOnInit(): void {
    this.initFormWithDto();
    this.controlOptions['isPercent'].label = '';
    this.kinds = [{ id: true, name: this.translate.instant('folio.write.discountField.byPercent') }, { id: false, name: this.translate.instant('folio.write.discountField.byAmount') }];
    this.form.get('serviceId')!.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.onServiceChanged());
    this.form.get('isPercent')!.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.syncKind());
    this.syncKind();
    this.load();
  }

  /** Dựng tiêu đề hộp từ khoá dịch của chức năng. */
  get titleText(): string { return this.translate.instant('folio.post.discount.title'); }

  /** Khối tóm tắt tiền (dev 2026-12-03): Số tiền ⇒ khoản giảm SL −1; Phần trăm ⇒ máy chủ đọc cơ sở của bill — tham số từ ĐÚNG thân lệnh ghi. */
  get amountQuery(): FolioAmountQuery | null { return amountQueryFromDiscount(buildDiscountPayload(this.form.getRawValue(), this.reservationId, this.expectedDate, '')); }

  /** Dịch vụ giảm giá đang chọn. */
  get selected(): FolioServiceOptionDTO | null { return this.context?.services.find((s) => s.id === numOrNull(this.form?.get('serviceId')?.value)) ?? null; }

  /** Đang ở kiểu Phần trăm. */
  get isPercent(): boolean { return this.form?.get('isPercent')?.value === true; }

  /** Kiểu Phần trăm bị khoá (kèm lời giải thích) khi dịch vụ không phải `IsNET`. */
  get percentLocked(): boolean { return !!this.selected && !percentAllowed(this.selected); }

  /** Độ dài tối đa của lý do theo kiểu giảm (≤ 450 ở kiểu Phần trăm). */
  get reasonMax(): number { return discountReasonMax(this.isPercent); }

  /** Số dư bill chịu ghi (Folio + trang). */
  get balanceNow(): number {
    return billBalance(this.context?.bills ?? [], roomIdOf(this.form?.get('folioReservationRoomId')?.value), numOrNull(this.form?.get('page')?.value));
  }

  /** Cảnh báo mềm: số giảm (kiểu Số tiền) vượt số khách còn nợ — KHÔNG khoá nút (R-08-02-45). */
  get softWarn(): boolean {
    const read = readMoney(this.form.get('amount')?.value, this.form.get('amount')?.errors);
    return !this.isPercent && read.kind === 'ok' && discountExceedsDebt(read.value, this.balanceNow);
  }

  /** Nạp ngữ cảnh (kind = discount), dựng danh sách dịch vụ giảm giá / phòng-đơn / Folio, điền sẵn Folio và trang. */
  load(): void {
    this.loadContext('discount', null, (ctx) => {
      this.serviceOptions = ctx.services.map((s) => ({ id: s.id, name: `${s.serviceTypeName} › ${s.name}` }));
      const service = this.form.get('serviceId')!;
      this.useRoomOptions = ctx.rooms.filter((r) => r.folioKey !== 0).map((r) => ({ id: r.folioKey, name: folioRoomName(r, this.translate.instant('folio.card.noRoom')) }));
      if (this.form.get('page')!.value === null) {
        const page = postPageOf(this.data.page);
        this.form.patchValue({ page, folioReservationRoomId: this.data.folioKey ?? 0, useReservationRoomId: this.data.folioKey || null }, { emitEvent: false });
        this.targetPath = this.pathOf(this.data.folioKey ?? 0, page);
      }
      if (service.value === null && ctx.services.length === 1) service.setValue(ctx.services[0].id);
      this.revalidate();
      this.cdr.markForCheck();
    });
  }

  /** Chọn dịch vụ: dịch vụ không `IsNET` ⇒ ép về kiểu Số tiền và khoá nút chọn kiểu; kiểm lại ô phòng (RequireRoom) và dấu *. */
  private onServiceChanged(): void {
    const kind = this.form.get('isPercent')!;
    if (this.percentLocked && this.isPercent) kind.setValue(false);
    if (this.percentLocked) kind.disable({ emitEvent: false }); else kind.enable({ emitEvent: false });
    if (this.controlOptions?.['isPercent']) this.controlOptions['isPercent'].disabled = this.percentLocked;
    this.revalidate();
    this.updateControlOptionsValueByName('useReservationRoomId');
    this.cdr.markForCheck();
  }

  /** Đổi kiểu giảm: kiểu kia khoá và XOÁ giá trị (R-08-02-43). */
  private syncKind(): void {
    const percent = this.form.get('percent')!;
    const amount = this.form.get('amount')!;
    if (this.isPercent) { amount.setValue(null, { emitEvent: false }); amount.disable({ emitEvent: false }); percent.enable({ emitEvent: false }); }
    else { percent.setValue(null, { emitEvent: false }); percent.disable({ emitEvent: false }); amount.enable({ emitEvent: false }); }
    this.revalidate();
    this.cdr.markForCheck();
  }

  /** Kiểm lại các ô phụ thuộc kiểu giảm và dịch vụ đang chọn. */
  private revalidate(): void {
    for (const name of ['useReservationRoomId', 'page', 'amount', 'percent', 'reason']) this.form.get(name)!.updateValueAndValidity({ emitEvent: false });
  }

  /** Kiểm ô số tiền (số nguyên đồng dương). */
  private amountRule(control: AbstractControl): { [key: string]: unknown } | null {
    if (control.disabled || this.isPercent) return null;
    const value = moneyValueOf(control.value);
    if (value === null) return { required: true };
    return isWholeMoney(value) && value > 0 ? null : { amount: { messageKey: 'folio.err.amount' } };
  }

  /** Kiểm ô phần trăm (lớn hơn 0, không quá 100, tối đa 3 chữ số lẻ). */
  private percentRule(control: AbstractControl): { [key: string]: unknown } | null {
    if (control.disabled || !this.isPercent) return null;
    const value = moneyValueOf(control.value);
    if (value === null) return { required: true };
    return isPositiveWithin(value, 3, 100) ? null : { percent: { messageKey: 'folio.err.percent' } };
  }

  /** Kiểm ô lý do: bắt buộc, độ dài tối đa theo kiểu giảm. */
  private reasonRule(control: AbstractControl): { [key: string]: unknown } | null {
    const text = cleanText(control.value);
    if (text === null) return { required: true };
    return text.length > this.reasonMax ? { maxlength: { requiredLength: this.reasonMax, actualLength: text.length } } : null;
  }

  /** Số dư sau khi ghi (giảm giá ghi ÂM): theo «Tổng» máy chủ tính; kiểu Số tiền chưa có thì theo số đang gõ. */
  get balanceAfter(): number | null {
    const read = readMoney(this.form.get('amount')?.value, this.form.get('amount')?.errors);
    const typed = !this.isPercent && read.kind === 'ok' && read.value > 0 ? -read.value : null;
    const total = this.previewTotal() ?? typed;
    return total === null ? null : this.balanceNow + total;
  }

  /** Số máy chủ vừa trả ở khối tiền (đang tính lại ⇒ chưa dùng). */
  onTotal(state: { total: number | null; pending: boolean }): void { this.previewTotal.set(state.pending ? null : state.total); }

  override saveApi = (_isEdit: boolean): any => {
    if (this.asking) return null;   // đang hỏi xác nhận: bỏ lần bấm thừa, không báo lỗi
    if (!this.canSend || !this.form.valid) return this.errorResult(this.translate.instant('validate.format'));
    return this.save();
  };

  /** Hỏi «Ghi giảm giá?» (việc · dịch vụ · số tiền · nơi ghi, tông cảnh báo) rồi gửi lệnh theo ý định. */
  private async save(): Promise<any> {
    const action = this.translate.instant('folio.write.action.discount');
    // Câu hỏi nói SỐ NGƯỜI GÕ (dương) + động từ «Giảm giá» như hộp ghi tiền (D1a, dev 2026-12-24 Q1); dấu âm của sổ chỉ nằm ở sổ giao dịch.
    const amountText = discountTypedText(this.isPercent, numOrNull(this.form.get('amount')!.value), numOrNull(this.form.get('percent')!.value), this.previewTotal());
    const ok = await this.confirmPayment(action, this.translate.instant('folio.write.verb.discount'), amountText, this.selected?.name ?? '', this.targetPath, this.form.get('page')!.value, [], { variant: 'warn' });
    if (!ok || this.destroyed) return null;
    const draft = buildDiscountPayload(this.form.getRawValue(), this.reservationId, this.expectedDate, '');
    return this.submit(draft, (requestId) => this.service.postDiscount({ ...draft, requestId }), { kind: 'discount', paymentKind: null });
  }
}
