// discount/folio-discount-form.component.ts — M9 «Hộp Giảm giá toàn đơn» (form-dialog create-only, dialog-lg, tông warn; F-08-02 R-08-02-42…48). Kiểu giảm: công tắc Số tiền · Phần trăm (Phần trăm CHỈ cho dịch vụ `IsNET`); kiểu kia khoá và
// KHÔNG gửi; lý do 1–500 (kiểu Phần trăm ≤ 450). Cảnh báo MỀM khi số giảm vượt số khách còn nợ (không khoá — cơ sở % do máy chủ tính dưới khoá). KHÔNG «LƯU & THÊM MỚI» (hideSaveNew).
import { ChangeDetectionStrategy, Component, DestroyRef, Inject, Injector, OnInit, inject } from '@angular/core';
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
import { billBalance, buildDiscountPayload, cleanText, discountExceedsDebt, discountReasonMax, folioOptionName, folioRoomName, moneyValueOf, isPositiveWithin, isWholeMoney, numOrNull, percentAllowed, postPageOf, readMoney, roomIdOf } from '../folio.util';

export interface FolioDiscountData extends FolioWriteData {}

@Component({
  selector: 'app-folio-discount-form',
  templateUrl: './folio-discount-form.component.html',
  imports: [SharedModule, GErrorStateComponent, GSkeletonComponent, FolioAmountSummaryComponent],
  providers: [FolioService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class FolioDiscountFormComponent extends FolioWriteBase implements OnInit {
  serviceOptions: { id: number; name: string }[] = [];
  useRoomOptions: { id: number; name: string }[] = [];
  folioOptions: { id: number; name: string }[] = [];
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
      this.useRoomOptions = ctx.rooms.filter((r) => r.folioKey !== 0).map((r) => ({ id: r.folioKey, name: folioRoomName(r, this.translate.instant('folio.card.noRoom')) }));
      this.folioOptions = ctx.rooms.map((r) => ({ id: r.folioKey, name: folioOptionName(r, this.translate.instant('folio.card.noRoom')) }));
      if (this.form.get('page')!.value === null) {
        this.form.patchValue({ page: postPageOf(this.data.page), folioReservationRoomId: this.data.folioKey ?? 0 }, { emitEvent: false });
      }
      this.revalidate();
      this.cdr.markForCheck();
    });
  }

  /** Chọn dịch vụ: dịch vụ không `IsNET` ⇒ ép về kiểu Số tiền; kiểm lại ô phòng (RequireRoom). */
  private onServiceChanged(): void {
    if (this.percentLocked && this.isPercent) this.form.get('isPercent')!.setValue(false);
    this.revalidate();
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

  override saveApi = (_isEdit: boolean): any => {
    if (this.asking) return null;   // đang hỏi xác nhận: bỏ lần bấm thừa, không báo lỗi
    if (!this.canSend || !this.form.valid) return this.errorResult(this.translate.instant('validate.format'));
    return this.save();
  };

  /** Hỏi «Bạn có muốn ghi giảm giá không?» rồi gửi lệnh theo ý định. */
  private async save(): Promise<any> {
    const ok = await this.askConfirm({
      title: this.translate.instant('folio.post.discount.confirmTitle'), message: this.translate.instant('folio.post.discount.confirmMessage'),
      icon: 'help_outline', variant: 'warn', okLabel: this.translate.instant('folio.post.discount.ok'), cancelLabel: this.translate.instant('folio.back'),
    });
    if (!ok || this.destroyed) return null;
    const draft = buildDiscountPayload(this.form.getRawValue(), this.reservationId, this.expectedDate, '');
    return this.submit(draft, (requestId) => this.service.postDiscount({ ...draft, requestId }), { kind: 'discount', paymentKind: null });
  }
}
