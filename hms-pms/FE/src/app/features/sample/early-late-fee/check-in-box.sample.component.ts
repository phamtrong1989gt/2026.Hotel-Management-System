// check-in-box.sample.component.ts — VỎ hộp «Check-in» của bản mẫu: dựng lại hộp thật (`main/reservation/check-in`); đổi câu so giờ (bỏ mã kỹ thuật, nói rõ ân hạn) và báo trước sẽ hỏi thu phụ phí.
// Đóng hộp trả `CheckInResult` để trang mở hộp hỏi thu (phụ phí đến sớm chỉ ghi được khi phòng ĐÃ Check-in). Chỉ FE: không API, không ghi gì.
import { ChangeDetectionStrategy, ChangeDetectorRef, Component, DestroyRef, ElementRef, OnInit, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, FormGroup, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialog, MatDialogRef } from '@angular/material/dialog';
import { TranslateService } from '@ngx-translate/core';
import { firstValueFrom } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { ConfirmationDialogComponent } from '@ui/dialogs/confirmation/confirmation.component';
import type { SimpleTableColumn } from '@ui/simple-table';
import { AppCommonService } from '@core/services/app.common.service';
import type { ControlOptions } from '@core/models/app.model';
import { formatDateTime } from '@core/utils/date.util';
import { BandCell, roomBandCell, stayBandCell } from '../../main/reservation/reservation.band.util';
import { BAND_FORMAT, ReservationContextBandComponent } from '../../main/reservation/context-band/reservation-context-band.component';
import { composeActual, DIALOG_DAY, DIALOG_STAMP, durationText, vsStandard } from '../../main/reservation/reservation.dialog.util';
import { revealInvalidFields } from '../../main/reservation/reservation.write-base';
import { systemDayText } from '../../main/reservation/reservation.detail.util';
import type { ReservationCheckInPrecheckDTO, ReservationGuestDTO } from '../../main/reservation/reservation.model';
import { BOOKING_REFERENCE, CHECK_IN_TIME, CheckInCase, checkInPrecheck, FakeFee, fakeFee, GRACE_MINUTES, namesOf, sampleRoom } from './early-late-fee.sample-data';

export interface CheckInBoxData { state: CheckInCase }
/** `minutes` = số phút đến sớm; `fee` = null khi không phải thu (đúng giờ, trong ân hạn) hoặc chưa tính được. */
export interface CheckInResult { minutes: number; fee: FakeFee | null }

@Component({
  selector: 'app-check-in-box-sample',
  templateUrl: './check-in-box.sample.component.html',
  imports: [SharedModule, ReservationContextBandComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class CheckInBoxSampleComponent implements OnInit {
  readonly data = inject<CheckInBoxData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<unknown>>(MatDialogRef);
  private readonly dialog = inject(MatDialog);
  private readonly translate = inject(TranslateService);
  private readonly appCommon = inject(AppCommonService);
  private readonly fb = inject(FormBuilder);
  private readonly cdr = inject(ChangeDetectorRef);
  private readonly destroyRef = inject(DestroyRef);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);

  private readonly names = namesOf(false);
  private readonly room = sampleRoom('checkin', this.names);
  readonly precheck: ReservationCheckInPrecheckDTO = checkInPrecheck(this.data.state, this.names);
  form!: FormGroup;
  controlOptions: Record<string, ControlOptions> = {};
  band: BandCell[] = [];
  readonly consent = new Set<number>();
  readonly guestColumns: SimpleTableColumn<ReservationGuestDTO>[] = [
    { key: 'fullName', label: 'reservation.fullName', ellipsis: true },
    { key: 'documentState', label: 'reservation.checkIn.colDocument', width: '124px' },
    { key: 'consent', label: 'reservation.checkIn.colConsent', width: '128px' },
  ];
  readonly close = (): void => this.dialogRef.close();

  ngOnInit(): void {
    this.form = this.fb.group({ actualCheckInTime: [CHECK_IN_TIME[this.data.state], [Validators.required]] });
    this.controlOptions = this.appCommon.getAllControlOptions(this.form, 'reservation.form');
    this.controlOptions['actualCheckInTime'].label = 'reservation.checkIn.form.actualCheckInTime';
    this.form.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.cdr.markForCheck());
    const t = (key: string, params?: Record<string, unknown>) => this.translate.instant(key, params);
    this.band = [roomBandCell(this.room, [BOOKING_REFERENCE, this.names.orderer], t, 1.1), stayBandCell(this.room, BAND_FORMAT, t)];
  }

  get titleText(): string { return this.translate.instant('reservation.checkIn.title', { room: this.names.roomCode }); }
  get confirmText(): string { return this.translate.instant('reservation.checkIn.confirmRoom', { room: this.names.roomCode }); }
  get systemDay(): string | null { return systemDayText(this.precheck.systemDate, (i) => this.translate.instant(`reservation.grid.dow.${i}`)); }
  get actualStamp(): string | null { return composeActual(this.precheck.defaultActualCheckInTime, this.form.get('actualCheckInTime')?.value); }
  get actualDay(): string { return formatDateTime(this.precheck.defaultActualCheckInTime!, DIALOG_DAY) || ''; }

  private get minutesEarly(): number {
    const v = vsStandard(this.actualStamp, this.precheck.checkInTimeStandard, 'in');
    return v?.tone === 'early' ? v.minutes : 0;
  }

  get early(): boolean { return this.minutesEarly > GRACE_MINUTES; }

  get vsText(): string {
    const v = vsStandard(this.actualStamp, this.precheck.checkInTimeStandard, 'in');
    if (!v) return '';
    const std = this.precheck.checkInTimeStandard;
    if (v.tone !== 'early') return this.translate.instant('reservation.checkIn.vs.normal', { std });
    const d = durationText(v.minutes, (key, params) => this.translate.instant(key, params));
    return this.translate.instant(v.minutes > GRACE_MINUTES ? 'reservation.surcharge.vsEarly' : 'reservation.surcharge.vsEarlyGrace', { d, std, grace: GRACE_MINUTES });
  }

  /** Báo trước «sẽ hỏi thu sau khi Check-in» — chỉ khi thật sự có khoản để hỏi. */
  get willAsk(): boolean { return this.early && (this.data.state === 'early' || this.data.state === 'posterror'); }

  toggleConsent(customerId: number, on: boolean): void {
    if (on) this.consent.add(customerId); else this.consent.delete(customerId);
  }

  async confirm(): Promise<void> {
    const actual = this.actualStamp;
    if (this.form.invalid || !actual) { await revealInvalidFields([this.form], this.host.nativeElement, this.cdr); return; }
    const at = formatDateTime(actual, DIALOG_STAMP) || actual;
    const ref = this.dialog.open(ConfirmationDialogComponent, {
      data: {
        title: this.translate.instant('reservation.checkIn.summaryTitle', { room: this.names.roomCode }), message: this.translate.instant('reservation.checkIn.summary', { at, vs: this.vsText }),
        icon: 'login', variant: 'primary', okLabel: this.translate.instant('reservation.checkIn.summaryOk'), cancelLabel: this.translate.instant('reservation.cancel'), focusOk: true,
      },
      disableClose: true, autoFocus: false, panelClass: ['dialog-sm', 'dialog-confirmation'],
    });
    if (!(await firstValueFrom(ref.afterClosed()))) return;
    this.dialogRef.close({ minutes: this.minutesEarly, fee: fakeFee('in', this.minutesEarly) } satisfies CheckInResult);
  }
}
