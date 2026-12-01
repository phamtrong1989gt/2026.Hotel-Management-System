// compensation/folio-compensation-form.component.ts — M8 «Hộp Ghi đền bù» (form-dialog create-only, dialog-lg, tông warn; F-08-02 R-08-02-36…41). Chỉ khi CF-29 Tắt (máy chủ báo `canOpen`); phòng liên quan bắt buộc (mọi phòng-đơn
// của đơn, kể cả đã Checkout); số tiền ≤ số khách còn nợ của bill (dải «Số dư hiện tại · sau khi ghi»); lý do 1–500. KHÔNG «LƯU & THÊM MỚI» (UL22 hideSaveNew). Hành động nhạy cảm — máy chủ vẫn kiểm lại (COMPENSATION_CAP).
import { ChangeDetectionStrategy, Component, DestroyRef, Inject, Injector, OnInit, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { SharedModule } from '@ui/shared.module';
import { rangeWithMessage } from '@core/utils/field-validators.util';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { FOLIO_TEXT_MAX } from '../folio.model';
import { FolioService } from '../folio.service';
import { FolioWriteBase, FolioWriteData } from '../folio.write-base';
import { billBalance, buildCompensationPayload, cleanText, compensationCap, isWholeMoney, numOrNull, readMoney, roomIdOf } from '../folio.util';

export interface FolioCompensationData extends FolioWriteData {}

@Component({
  selector: 'app-folio-compensation-form',
  templateUrl: './folio-compensation-form.component.html',
  imports: [SharedModule, GErrorStateComponent, GSkeletonComponent],
  providers: [FolioService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class FolioCompensationFormComponent extends FolioWriteBase implements OnInit {
  useRoomOptions: { id: number; name: string }[] = [];
  folioOptions: { id: number; name: string }[] = [];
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

  /** Số dư bill chịu ghi (Folio + trang). */
  get balanceNow(): number {
    return billBalance(this.context?.bills ?? [], roomIdOf(this.form?.get('folioReservationRoomId')?.value), numOrNull(this.form?.get('page')?.value));
  }

  /** Số dư sau khi ghi (đền bù ghi ÂM) — null khi chưa nhập số tiền hợp lệ. */
  get balanceAfter(): number | null {
    const read = readMoney(this.form.get('amount')?.value, this.form.get('amount')?.errors);
    return read.kind === 'ok' && read.value > 0 ? this.balanceNow - read.value : null;
  }

  /** Số tiền vượt số khách còn nợ ⇒ dòng đỏ + khoá nút. */
  get overCap(): boolean {
    const read = readMoney(this.form.get('amount')?.value, this.form.get('amount')?.errors);
    return read.kind === 'ok' && read.value > compensationCap(this.balanceNow);
  }

  /** Nạp ngữ cảnh (kind = compensation), dựng danh sách phòng-đơn / Folio, điền sẵn Folio và trang. */
  load(): void {
    this.loadContext('compensation', null, (ctx) => {
      this.useRoomOptions = ctx.rooms.filter((r) => r.folioKey !== 0).map((r) => ({ id: r.folioKey, name: `${r.code} · ${r.roomCode ?? 'KXĐ'}` }));
      this.folioOptions = ctx.rooms.map((r) => ({ id: r.folioKey, name: r.folioKey === 0 ? 'MAIN' : `${r.code} · ${r.roomCode ?? 'KXĐ'}` }));
      if (this.form.get('page')!.value === null) {
        this.form.patchValue({ page: this.data.page && this.data.page !== 100 ? this.data.page : 1, folioReservationRoomId: this.data.folioKey ?? 0, useReservationRoomId: this.data.folioKey || null }, { emitEvent: false });
      }
      for (const name of ['page', 'amount']) this.form.get(name)!.updateValueAndValidity({ emitEvent: false });
      this.cdr.markForCheck();
    });
  }

  /** Số tiền đền bù: số nguyên đồng dương, tối đa bằng số khách còn nợ của bill; chuỗi bị từ chối giữ nguyên lỗi `moneyInput` (lessons #18). */
  private amountRule(control: AbstractControl): { [key: string]: unknown } | null {
    const read = readMoney(control.value, control.errors);
    if (read.kind === 'bad') return control.errors;
    if (read.kind === 'blank') return { required: true };
    if (!isWholeMoney(read.value) || read.value <= 0) return { amount: { messageKey: 'folio.err.amount' } };
    return read.value > compensationCap(this.balanceNow) ? { cap: { messageKey: 'folio.err.compensationCap' } } : null;
  }

  override saveApi = (_isEdit: boolean): any => {
    if (this.asking) return null;   // đang hỏi xác nhận: bỏ lần bấm thừa, không báo lỗi
    if (!this.canSend || !this.form.valid) return this.errorResult(this.translate.instant('validate.format'));
    return this.save();
  };

  /** Hỏi «Bạn có muốn ghi đền bù không?» rồi gửi lệnh theo ý định. */
  private async save(): Promise<any> {
    const ok = await this.askConfirm({
      title: this.translate.instant('folio.post.compensation.confirmTitle'), message: this.translate.instant('folio.post.compensation.confirmMessage'),
      icon: 'help_outline', variant: 'warn', okLabel: this.translate.instant('folio.post.compensation.ok'), cancelLabel: this.translate.instant('folio.back'),
    });
    if (!ok || this.destroyed) return null;
    const draft = buildCompensationPayload(this.form.getRawValue(), this.reservationId, this.expectedDate, '');
    return this.submit(draft, (requestId) => this.service.postCompensation({ ...draft, requestId }), { kind: 'compensation', paymentKind: null });
  }
}
