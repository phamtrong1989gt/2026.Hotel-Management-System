// parts/rsv-checkin-box.component.ts — HỘP «Check-in phòng» (F-06-05, dialog-md). Khung = màn thật `main/reservation/check-in`. ĐỔI để ô «Giờ nhận» + bảng khách + nút chính nằm trong khung 1366×768:
// bảng ngữ cảnh 5 dòng → dải một hàng · hộp xanh «hậu quả» → một câu ngắn dưới bảng khách · «Giờ nhận phòng» và «Khách» là hai thẻ · khách VIP = một hộp gọn ở đầu (BR-M06-019).
import { ChangeDetectionStrategy, Component, OnInit } from '@angular/core';
import { FormGroup, Validators } from '@angular/forms';
import type { ControlOptions } from '@core/models/app.model';
import { requiredWithMessage } from '@core/utils/field-validators.util';
import { focusFirstInvalid } from '@ui/dialogs/dialog-save-flow/focus-first-invalid';
import { SharedModule } from '@ui/shared.module';
import type { SimpleTableColumn } from '@ui/simple-table';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { composeActual, durationText, timeOfStamp, vsStandard } from '../../../main/reservation/reservation.dialog.util';
import type { ReservationGuestDTO } from '../../../main/reservation/reservation.model';
import { BOOKING_REF, ORDERER, checkInCase } from '../reservation-ops.sample-data';
import type { CheckInCase } from '../reservation-ops.sample-data';
import { SYSTEM_DATE } from '../reservation.sample-data';
import { RsvOpBase } from './rsv-op.base';
import { RsvOpBandComponent } from './rsv-op-band.component';
import type { BandCell } from './rsv-op-band.component';
import { RsvSampleBarComponent } from './rsv-sample-bar.component';

@Component({
  selector: 'app-rsv-checkin-box',
  standalone: true,
  imports: [SharedModule, GErrorStateComponent, GSkeletonComponent, RsvOpBandComponent, RsvSampleBarComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './rsv-checkin-box.component.html',
})
export class RsvCheckinBoxComponent extends RsvOpBase implements OnInit {
  c!: CheckInCase;
  form!: FormGroup;
  options: Record<string, ControlOptions> = {};
  band: BandCell[] = [];
  consent = new Set<number>();
  readonly guestColumns: SimpleTableColumn<ReservationGuestDTO>[] = [
    { key: 'fullName', label: 'reservation.fullName', ellipsis: true },
    { key: 'documentState', label: 'reservation.checkIn.colDocument', width: '124px' },
    { key: 'consent', label: 'reservation.checkIn.colConsent', width: '128px' },
  ];

  ngOnInit(): void {
    this.c = checkInCase(this.data.state, this.data.room);
    this.form = this.fb.group({ actualCheckInTime: [timeOfStamp(this.c.pre.defaultActualCheckInTime), [Validators.required, requiredWithMessage('reservation.checkIn.err.actual.required')]] });
    this.options = this.appCommon.getAllControlOptions(this.form, 'reservation.checkIn.form');
    const r = this.c.room;
    this.band = [this.roomCell(r, `${BOOKING_REF} · ${ORDERER}`, 1.1), this.stayCell(r)];
  }

  get roomCode(): string { return this.c.room.roomCode ?? ''; }
  get title(): string { return this.t(this.c.pre.canCheckIn ? 'reservation.checkIn.title' : 'reservation.checkIn.titleBlocked', { room: this.roomCode }); }
  get vipText(): string { return this.c.pre.vipGuests.map((v) => `${v.fullName} (${v.guestClassName})`).join(', '); }
  private get actual(): string | null { return composeActual(SYSTEM_DATE, this.form.get('actualCheckInTime')!.value); }
  get early(): boolean { return vsStandard(this.actual, this.c.pre.checkInTimeStandard, 'in')?.tone === 'early'; }
  get vsText(): string {
    const std = this.c.pre.checkInTimeStandard ?? '';
    const vs = vsStandard(this.actual, std, 'in');
    return vs ? this.t(`reservation.checkIn.vs.${vs.tone}`, { d: durationText(vs.minutes, this.t), std }) : '';
  }
  get confirmText(): string {
    return this.c.pre.warnings.length ? this.t('reservation.checkIn.confirmAnyway') : this.t('reservation.checkIn.confirmRoom', { room: this.roomCode });
  }
  toggle(id: number, on: boolean): void { if (on) this.consent.add(id); else this.consent.delete(id); }

  async confirm(host: HTMLElement): Promise<void> {
    if (this.form.invalid) { this.form.markAllAsTouched(); focusFirstInvalid(host); return; }
    const ok = await this.ask({
      title: this.t('reservation.checkIn.summaryTitle', { room: this.roomCode }), message: this.t('reservation.checkIn.summary', { at: this.stamp(this.actual), vs: this.vsText }),
      icon: 'login', variant: 'primary', okLabel: this.t('reservation.checkIn.summaryOk'), cancelLabel: this.t('reservation.cancel'), focusOk: true,
    });
    if (ok) this.close();
  }
}
