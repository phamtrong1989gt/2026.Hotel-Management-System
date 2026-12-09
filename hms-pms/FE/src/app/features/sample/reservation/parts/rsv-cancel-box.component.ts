// parts/rsv-cancel-box.component.ts — HỘP «Huỷ phòng / Khách không đến» một phòng-đơn (F-06-08, dialog-lg). Khung = màn thật `main/reservation/cancel`. ĐỔI để ô Phí huỷ + Lý do + nút đỏ nằm
// trong khung 1366×768: bảng ngữ cảnh 5 dòng → dải một hàng (Đã cọc, Số dư nằm trên dải) · danh sách «3 bước» dọc → một hàng ngang · khối tiền và khối phí là hai thẻ.
import { ChangeDetectionStrategy, Component, ElementRef, OnInit, inject } from '@angular/core';
import { FormGroup, Validators } from '@angular/forms';
import type { ControlOptions } from '@core/models/app.model';
import { notBlank } from '@core/utils/field-validators.util';
import { focusFirstInvalid } from '@ui/dialogs/dialog-save-flow/focus-first-invalid';
import { SharedModule } from '@ui/shared.module';
import type { SimpleTableColumn } from '@ui/simple-table';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { billTotal, cancelSteps, depositTotal, noShowBlocked } from '../../../main/reservation/reservation.dialog.util';
import type { CancelStep } from '../../../main/reservation/reservation.dialog.util';
import type { ReservationBillDTO } from '../../../main/reservation/reservation.edit.model';
import { cancelCase } from '../reservation-ops.sample-data';
import type { CancelCase } from '../reservation-ops.sample-data';
import { RsvOpBase } from './rsv-op.base';
import { RsvOpBandComponent } from './rsv-op-band.component';
import type { BandCell } from './rsv-op-band.component';
import { RsvSampleBarComponent } from './rsv-sample-bar.component';

@Component({
  selector: 'app-rsv-cancel-box',
  standalone: true,
  imports: [SharedModule, GErrorStateComponent, GSkeletonComponent, RsvOpBandComponent, RsvSampleBarComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './rsv-cancel-box.component.html',
})
export class RsvCancelBoxComponent extends RsvOpBase implements OnInit {
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  c!: CancelCase;
  form!: FormGroup;
  options: Record<string, ControlOptions> = {};
  band: BandCell[] = [];
  bills: ReservationBillDTO[] = [];
  feePosted: { amount: number; tx: string } | null = null;
  targets: { id: number; name: string }[] = [];
  readonly billColumns: SimpleTableColumn<ReservationBillDTO>[] = [
    { key: 'page', label: 'reservation.checkOut.page', width: '72px', align: 'end' },
    { key: 'folioName', label: 'reservation.checkOut.folio' },
    { key: 'balance', label: 'reservation.checkOut.balance', width: '150px', align: 'end', value: (r) => this.signed(r.balance) },
  ];

  ngOnInit(): void {
    this.c = cancelCase(this.data.state, this.data.room);
    const p = this.c.pre;
    this.bills = p.bills.map((b) => ({ ...b }));
    this.feePosted = this.c.feePosted;
    this.form = this.fb.group({
      feeAmount: [this.feeVisible && !this.feePosted && p.suggestedFee > 0 ? p.suggestedFee : null],
      folioReservationRoomId: [p.defaultFolioReservationRoomId ?? 0],
      page: [p.defaultPage],
      reason: ['', p.reasonRequired ? [Validators.required, notBlank, Validators.maxLength(500)] : [Validators.maxLength(500)]],
    });
    this.options = this.appCommon.getAllControlOptions(this.form, 'reservation.cancelRoom.form');
    this.targets = [{ id: this.c.room.id, name: this.roomCell(this.c.room, '').value.split(' · ')[0] }, { id: 0, name: this.t('reservation.cancelRoom.sharedFolio') }];
    this.buildBand();
  }

  private buildBand(): void {
    const total = billTotal(this.bills);
    this.band = [
      this.roomCell(this.c.room, this.c.pre.bookingReference, 1.15),
      this.stayCell(this.c.room, 1.25),
      { label: this.t('reservation.cancelRoom.deposit'), value: this.money(depositTotal(this.bills)), flex: 0.75 },
      { label: this.t('reservation.room.folio'), value: this.signed(total), tone: total ? 'error' : 'success', flex: 0.75 },
    ];
  }

  get code(): string { return this.c.pre.roomCode ?? this.t('reservation.dlg.unassigned'); }
  get title(): string { return this.t(`reservation.cancelRoom.title.${this.c.mode}`, { room: this.code }); }
  get blocked(): boolean { return noShowBlocked(this.c.mode, this.c.pre); }
  get feeVisible(): boolean { return this.c.pre.hasCancelFeeBinding && !this.c.pre.isHold; }
  get billsBlocking(): boolean { return this.bills.some((b) => b.balance !== 0); }
  get steps(): CancelStep[] { return cancelSteps(this.feeVisible, !!this.feePosted, this.billsBlocking); }
  get feePostable(): boolean { const v = Number(this.form.get('feeAmount')!.value); return Number.isInteger(v) && v >= 1 && Number(this.form.get('page')!.value) >= 1; }
  stepIcon(s: CancelStep): string { return s.state === 'done' ? 'check_circle' : s.state === 'current' ? 'pending' : s.state === 'skip' ? 'remove_circle_outline' : 'radio_button_unchecked'; }
  stepText(key: CancelStep['key']): string {
    if (key === 'fee' && this.feePosted) return this.t('reservation.cancelRoom.step.feeDone', { amount: this.money(this.feePosted.amount), tx: this.feePosted.tx });
    if (key === 'collect' && this.billsBlocking) return this.t('reservation.cancelRoom.step.collectLeft', { amount: this.signed(billTotal(this.bills)) });
    return this.t(`reservation.cancelRoom.step.${key}`);
  }
  get confirmText(): string { return this.t(`reservation.cancelRoom.confirm.${this.c.mode}`, { room: this.code }); }

  /** Ghi phí NGAY (giả lập): số dư bill tăng theo phí, phòng vẫn chưa huỷ. */
  postFee(): void {
    const amount = Number(this.form.get('feeAmount')!.value);
    this.feePosted = { amount, tx: 'GD-2013' };
    this.bills = this.bills.length ? this.bills.map((b, i) => (i === 0 ? { ...b, balance: b.balance + amount } : b)) : [{ folioName: this.targets[0].name, page: 1, balance: amount, hasDeposit: false }];
    this.form.get('feeAmount')!.setValue(null);
    this.buildBand();
    this.cdr.markForCheck();
  }

  /** Đã ghi phí mà chưa huỷ ⇒ nhắc trước khi đóng (như màn thật). */
  async dismiss(): Promise<void> {
    if (!this.feePosted) { this.close(); return; }
    const leave = await this.ask({
      title: this.t('reservation.cancelRoom.remindTitle'), message: this.t('reservation.cancelRoom.remindMessage', { amount: this.money(this.feePosted.amount), room: this.code }),
      icon: 'warning', variant: 'warn', okLabel: this.t('reservation.close'), cancelLabel: this.t('reservation.cancelRoom.stay'),
    });
    if (leave) this.close();
  }

  confirm(): void {
    if (this.form.get('reason')!.invalid) { this.form.markAllAsTouched(); void focusFirstInvalid(this.host.nativeElement); return; }
    this.close();
  }
}
