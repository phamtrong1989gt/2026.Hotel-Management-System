// parts/rsv-checkout-box.component.ts — HỘP «Check-out phòng» (F-06-07, dialog-lg). Khung = màn thật `main/reservation/check-out`. ĐỔI: bảng ngữ cảnh → dải một hàng (có «Còn phải xử lý») ·
// HAI cột: trái = tiền + vướng, phải = «Rời phòng» (ô nhập + lý do) — ô bắt buộc không bao giờ bị bảng bill đẩy khuất. Hàm quyết (rời sớm / 0 đêm / đủ điều kiện) = hàm THẬT.
import { ChangeDetectionStrategy, Component, ElementRef, OnInit, inject } from '@angular/core';
import { FormGroup, Validators } from '@angular/forms';
import type { ControlOptions } from '@core/models/app.model';
import { notBlank, requiredWithMessage } from '@core/utils/field-validators.util';
import { focusFirstInvalid } from '@ui/dialogs/dialog-save-flow/focus-first-invalid';
import { SharedModule } from '@ui/shared.module';
import type { SimpleTableColumn } from '@ui/simple-table';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { billTotal, checkOutEligible, checkOutKind, composeActual, durationText, timeOfStamp, vsStandard } from '../../../main/reservation/reservation.dialog.util';
import type { ReservationBillDTO } from '../../../main/reservation/reservation.edit.model';
import { checkOutCase } from '../reservation-ops.sample-data';
import type { CheckOutCase } from '../reservation-ops.sample-data';
import { SYSTEM_DATE } from '../reservation.sample-data';
import { RsvOpBase } from './rsv-op.base';
import { RsvOpBandComponent } from './rsv-op-band.component';
import type { BandCell } from './rsv-op-band.component';
import { RsvSampleBarComponent } from './rsv-sample-bar.component';

@Component({
  selector: 'app-rsv-checkout-box',
  standalone: true,
  imports: [SharedModule, GErrorStateComponent, GSkeletonComponent, RsvOpBandComponent, RsvSampleBarComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './rsv-checkout-box.component.html',
})
export class RsvCheckoutBoxComponent extends RsvOpBase implements OnInit {
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  c!: CheckOutCase;
  form!: FormGroup;
  options: Record<string, ControlOptions> = {};
  band: BandCell[] = [];
  readonly billColumns: SimpleTableColumn<ReservationBillDTO>[] = [
    { key: 'page', label: 'reservation.checkOut.page', width: '64px', align: 'end' },
    { key: 'folioName', label: 'reservation.checkOut.folio' },
    { key: 'balance', label: 'reservation.checkOut.balance', width: '120px', align: 'end', value: (r) => this.signed(r.balance) },
  ];

  ngOnInit(): void {
    this.c = checkOutCase(this.data.state, this.data.room);
    const p = this.c.pre;
    this.form = this.fb.group({
      actualCheckOutTime: [timeOfStamp(p.defaultCheckOutTime), [Validators.required, requiredWithMessage('reservation.checkOut.err.actual.required')]],
      sameDayCheckout: [false],
      earlyReason: [''],
    });
    if (p.actualTimeLocked) this.form.get('actualCheckOutTime')!.disable();
    this.options = this.appCommon.getAllControlOptions(this.form, 'reservation.checkOut.form');
    this.syncReason();
    this.form.get('sameDayCheckout')!.valueChanges.subscribe(() => this.syncReason());
    const rental = this.t(`reservation.rental.${p.rentalType === 1 ? 'hour' : 'day'}`);
    this.band = [
      this.roomCell(this.c.room, `${p.bookingReference} · ${rental}`, 1.15),
      { label: this.t('reservation.checkOut.checkedInAt'), value: this.stamp(this.c.room.actualCheckInTime), flex: 1 },
      { label: this.t('reservation.checkOut.departure'), value: this.stamp(p.checkOutTime), sub: this.t('reservation.checkOut.standard', { at: p.checkOutTimeStandard }), flex: 1 },
      { label: this.t('reservation.checkOut.remaining'), value: this.signed(this.total), sub: this.t('reservation.checkOut.billCount', { n: p.bills.length }), tone: this.total ? 'error' : 'success', flex: 0.8 },
    ];
  }

  get code(): string { return this.c.pre.roomCode ?? ''; }
  get title(): string { return this.t('reservation.checkOut.title', { room: this.code }); }
  get total(): number { return billTotal(this.c.pre.bills); }
  get eligible(): boolean { return checkOutEligible(this.c.pre.bills, this.c.pre.blocks, this.c.pre.roomFeeEnough); }
  get sameDay(): boolean { return !!this.form.get('sameDayCheckout')!.value; }
  get kind(): 'normal' | 'early' | 'sameDay' { return checkOutKind(this.c.pre, this.sameDay).kind; }
  get roomFeeText(): string {
    const p = this.c.pre;
    if (p.rentalType === 1) return p.roomHourTotal ? this.t('reservation.checkOut.roomHour', { amount: this.money(p.roomHourTotal) }) : this.t('reservation.checkOut.roomHourNone');
    return p.roomFeeEnough === false
      ? this.t('reservation.checkOut.roomFeeMissing', { n: p.chargedNightCount, m: p.missingNights?.length ?? 0, days: (p.missingNights ?? []).map((d) => this.day(d)).join(', ') })
      : this.t('reservation.checkOut.roomFeeEnough', { n: p.chargedNightCount });
  }
  private get actual(): string | null { return composeActual(SYSTEM_DATE, this.form.get('actualCheckOutTime')!.value); }
  get late(): boolean { return vsStandard(this.actual, this.c.pre.checkOutTimeStandard, 'out')?.tone === 'late'; }
  get vsText(): string {
    const std = this.c.pre.checkOutTimeStandard ?? '';
    const vs = vsStandard(this.actual, std, 'out');
    return vs ? this.t(`reservation.checkOut.vs.${vs.tone}`, { d: durationText(vs.minutes, this.t), std }) : '';
  }
  get actualTip(): string {
    return this.c.pre.actualTimeLocked ? this.t('reservation.checkOut.actualLocked') : this.t('reservation.checkOut.actualTip', { day: this.businessDay, standard: this.c.pre.checkOutTimeStandard });
  }
  get locked(): boolean { return this.c.pre.blocks.length > 0 || (this.kind === 'early' && !this.c.canShorten); }
  get confirmText(): string {
    if (this.kind === 'sameDay') return this.t('reservation.checkOut.okSameDay');
    if (this.kind === 'early') return this.t('reservation.checkOut.okEarly', { n: this.c.pre.earlyCutNights });
    return this.t('reservation.checkOut.okRoom', { room: this.code });
  }

  /** Lý do rút ngày trả bắt buộc khi rời sớm hoặc bật 0 đêm; còn lại ô ẩn và không kiểm. */
  private syncReason(): void {
    const reason = this.form.get('earlyReason')!;
    reason.setValidators(this.kind === 'normal' ? [] : [Validators.required, notBlank, Validators.maxLength(500)]);
    reason.updateValueAndValidity({ emitEvent: false });
  }

  async confirm(): Promise<void> {
    if (this.form.invalid) { this.form.markAllAsTouched(); void focusFirstInvalid(this.host.nativeElement); return; }
    const parts = [this.t('reservation.checkOut.summaryAt', { at: this.stamp(this.actual), vs: this.vsText })];
    if (this.kind === 'early') parts.push(this.t('reservation.checkOut.summaryEarly', { n: this.c.pre.earlyCutNights }));
    if (this.kind === 'sameDay') parts.push(this.t('reservation.checkOut.summarySameDay'));
    const ok = await this.ask({
      title: this.t('reservation.checkOut.summaryTitle', { room: this.code }), message: parts.join(' '), icon: 'logout', variant: 'primary',
      okLabel: this.t('reservation.panel.checkOut'), cancelLabel: this.t('reservation.cancel'), focusOk: true,
    });
    if (ok) this.close();
  }
}
