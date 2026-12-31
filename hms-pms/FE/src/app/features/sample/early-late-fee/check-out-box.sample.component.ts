// check-out-box.sample.component.ts — VỎ hộp «Check-out» của bản mẫu: dựng lại hộp thật (`main/reservation/check-out`) và THÊM khối phụ phí về muộn dưới ô giờ. Chỉ FE: không API, không ghi gì.
import { ChangeDetectionStrategy, ChangeDetectorRef, Component, DestroyRef, ElementRef, OnInit, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, FormGroup, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialog, MatDialogRef } from '@angular/material/dialog';
import { TranslateService } from '@ngx-translate/core';
import { firstValueFrom } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { ConfirmationDialogComponent } from '@ui/dialogs/confirmation/confirmation.component';
import { GSnackbarService } from '@ui/feedback/g-snackbar/g-snackbar.service';
import type { SimpleTableColumn } from '@ui/simple-table';
import { AppCommonService } from '@core/services/app.common.service';
import type { ControlOptions } from '@core/models/app.model';
import { notBlank } from '@core/utils/field-validators.util';
import { formatDateTime } from '@core/utils/date.util';
import { bandCell, BandCell, roomBandCell } from '../../main/reservation/reservation.band.util';
import { BAND_FORMAT, ReservationContextBandComponent } from '../../main/reservation/context-band/reservation-context-band.component';
import { billTotal, checkOutEligible, checkOutKind, composeActual, DIALOG_DAY, DIALOG_STAMP, durationText, vsStandard } from '../../main/reservation/reservation.dialog.util';
import { revealInvalidFields } from '../../main/reservation/reservation.write-base';
import { systemDayText } from '../../main/reservation/reservation.detail.util';
import { signedMoneyText } from '../../main/reservation/reservation.list.util';
import { withDisabled } from '../../main/reservation/reservation.ui.util';
import type { ReservationBillDTO, ReservationCheckOutPrecheckDTO } from '../../main/reservation/reservation.edit.model';
import { SurchargeBlockComponent, SurchargeView } from '../../main/reservation/surcharge/surcharge-block.component';
import { CheckOutCase, fakeFee, feeBill, GRACE_MINUTES, namesOf, sampleRoom, checkOutPrecheck, CHECK_OUT_TIME, BOOKING_REFERENCE } from './early-late-fee.sample-data';

export interface CheckOutBoxData { state: CheckOutCase }

@Component({
  selector: 'app-check-out-box-sample',
  templateUrl: './check-out-box.sample.component.html',
  imports: [SharedModule, ReservationContextBandComponent, SurchargeBlockComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class CheckOutBoxSampleComponent implements OnInit {
  readonly data = inject<CheckOutBoxData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<unknown>>(MatDialogRef);
  private readonly dialog = inject(MatDialog);
  private readonly translate = inject(TranslateService);
  private readonly appCommon = inject(AppCommonService);
  private readonly snack = inject(GSnackbarService);
  private readonly fb = inject(FormBuilder);
  private readonly cdr = inject(ChangeDetectorRef);
  private readonly destroyRef = inject(DestroyRef);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);

  private readonly names = namesOf(this.data.state === 'overmax');
  private readonly room = sampleRoom('checkout', this.names);
  readonly precheck: ReservationCheckOutPrecheckDTO = checkOutPrecheck(this.data.state, this.names);
  form!: FormGroup;
  controlOptions: Record<string, ControlOptions> = {};
  bills: ReservationBillDTO[] = [];
  blocks: string[] = [];
  band: BandCell[] = [];
  surcharge: SurchargeView = { kind: 'none' };
  posted = false;
  private timer = 0;

  readonly billColumns: SimpleTableColumn<ReservationBillDTO>[] = [
    { key: 'page', label: 'reservation.checkOut.page', width: '64px', align: 'end' },
    { key: 'folioName', label: 'reservation.checkOut.folio' },
    { key: 'balance', label: 'reservation.checkOut.balance', width: '120px', align: 'end', format: (v) => signedMoneyText(Number(v)) },
  ];
  readonly close = (): void => this.dialogRef.close();

  ngOnInit(): void {
    this.destroyRef.onDestroy(() => window.clearTimeout(this.timer));
    this.form = this.fb.group({
      actualCheckOutTime: [CHECK_OUT_TIME[this.data.state], [Validators.required]],
      earlyReason: ['', [Validators.required, notBlank]],
    });
    this.controlOptions = this.appCommon.getAllControlOptions(this.form, 'reservation.form');
    for (const name of ['actualCheckOutTime', 'earlyReason']) this.controlOptions[name].label = `reservation.checkOut.form.${name}`;
    this.form.get('actualCheckOutTime')!.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.recalculate());

    this.surcharge = this.viewFor(this.minutesLate);
    if (this.data.state === 'loading') this.surcharge = { kind: 'loading', shown: true };
    if (this.data.state === 'error') this.surcharge = { kind: 'error' };
    if (this.data.state === 'posted') this.postFee();
    this.buildBand();
  }

  get titleText(): string { return this.translate.instant('reservation.checkOut.title', { room: this.names.roomCode }); }
  get systemDay(): string | null { return systemDayText(this.precheck.systemDate, (i) => this.translate.instant(`reservation.grid.dow.${i}`)); }
  get action(): { kind: 'normal' | 'early' | 'sameDay'; nights: number } { return checkOutKind(this.precheck, false); }
  get actualStamp(): string | null { return composeActual(this.precheck.defaultCheckOutTime, this.form.get('actualCheckOutTime')?.value); }
  get actualDay(): string { return formatDateTime(this.precheck.defaultCheckOutTime, DIALOG_DAY) || ''; }
  get actualTip(): string {
    if (this.posted) return this.translate.instant('reservation.checkOut.actualLocked');
    return this.translate.instant('reservation.checkOut.actualTip', { standard: this.precheck.checkOutTimeStandard, day: this.actualDay });
  }
  get total(): number { return billTotal(this.bills); }
  get eligible(): boolean { return checkOutEligible(this.bills, this.blocks, this.precheck.roomFeeEnough); }
  get confirmText(): string {
    const a = this.action;
    if (a.kind === 'early') return this.translate.instant('reservation.checkOut.okEarly', { n: a.nights });
    return this.translate.instant('reservation.checkOut.okRoom', { room: this.names.roomCode });
  }

  private get minutesLate(): number {
    const v = vsStandard(this.actualStamp, this.precheck.checkOutTimeStandard, 'out');
    return v?.tone === 'late' ? v.minutes : 0;
  }

  /** Câu so giờ chuẩn dưới ô giờ — không còn mã kỹ thuật; trong ân hạn thì nói rõ không tính phí. */
  get vsText(): string {
    const v = vsStandard(this.actualStamp, this.precheck.checkOutTimeStandard, 'out');
    if (!v) return '';
    const std = this.precheck.checkOutTimeStandard;
    if (v.tone !== 'late') return this.translate.instant('reservation.checkOut.vs.normal', { std });
    const d = durationText(v.minutes, (key, params) => this.translate.instant(key, params));
    const key = v.minutes <= GRACE_MINUTES ? 'vsLateGrace' : this.action.kind === 'early' ? 'vsLateBeforeDeparture' : 'vsLate';
    return this.translate.instant(`reservation.surcharge.${key}`, { d, std, grace: GRACE_MINUTES });
  }

  /** Tô cảnh báo chỉ khi muộn CÓ phát sinh tiền — rời trước ngày trả thì phụ phí về muộn không tính. */
  get late(): boolean { return this.minutesLate > GRACE_MINUTES && this.action.kind !== 'early'; }

  /** Khối phụ phí theo ca đang xem và số phút muộn (rời sớm trước ngày trả: luật hiện có không tính phụ phí). */
  private viewFor(minutes: number): SurchargeView {
    if (this.data.state === 'norole' || this.data.state === 'early') return { kind: 'none' };
    const fee = fakeFee('out', minutes);
    if (!fee) return { kind: 'none' };
    if (this.data.state === 'noprice') return { kind: 'noPrice', message: `Thiếu mốc giờ phụ phí Về muộn cho số giờ tính ${fee.hours}` };
    if (this.data.state === 'noconfig') return { kind: 'none' };   // khách sạn chưa gán dịch vụ ⇒ ẩn khối (dev chốt 2026-12-13)
    return { kind: 'amount', ...fee, grace: GRACE_MINUTES, busy: false };
  }

  /** Đổi giờ ⇒ tính lại: giữ số cũ (mờ) trong lúc chờ để hộp không nháy. */
  private recalculate(): void {
    window.clearTimeout(this.timer);
    if (this.surcharge.kind === 'amount') this.surcharge = { ...this.surcharge, busy: true };
    this.timer = window.setTimeout(() => {
      this.surcharge = this.viewFor(this.minutesLate);
      this.cdr.markForCheck();
    }, 350);
  }

  retryFee(): void {
    this.surcharge = { kind: 'loading', shown: true };
    this.timer = window.setTimeout(() => {
      this.surcharge = { kind: 'amount', ...fakeFee('out', this.minutesLate)!, grace: GRACE_MINUTES, busy: false };
      this.cdr.markForCheck();
    }, 500);
  }

  /** «Ghi vào bill»: khoá giờ (đã có phụ phí), bill hiện số dư, Check-out chờ thu tiền — đúng thứ tự nghiệp vụ hiện có. */
  postFee(): void {
    const amount = fakeFee('out', this.minutesLate)?.amount;
    if (!amount) return;
    this.posted = true;
    this.surcharge = { kind: 'posted', amount };
    this.bills = [feeBill(this.names, amount)];
    this.blocks = [`Trang 1 của Folio P.${this.names.roomCode} còn ${signedMoneyText(amount)}`];
    this.form.get('actualCheckOutTime')!.disable({ emitEvent: false });
    this.controlOptions['actualCheckOutTime'] = withDisabled(this.controlOptions['actualCheckOutTime'], true);
    this.buildBand();
  }

  /** Nút ⟳ của hộp thật: đọc lại — ở bản mẫu chỉ tính lại phụ phí nếu chưa ghi. */
  refresh(): void {
    if (!this.posted) this.recalculate();
  }

  /** Bản mẫu: «Mở Folio» giả lập đã thu đủ tiền rồi quay về. */
  openFolio(): void {
    if (this.bills.length === 0) { this.snack.info({ title: 'Bản mẫu: hộp Folio không vẽ lại ở đây' }); return; }
    this.bills = [];
    this.blocks = [];
    this.buildBand();
    this.snack.success({ title: 'Bản mẫu: giả lập đã thu tiền ở Folio' });
  }

  async confirm(): Promise<void> {
    if (this.blocks.length > 0) return;
    if (this.action.kind === 'early' && this.form.get('earlyReason')!.invalid) { await revealInvalidFields([this.form], this.host.nativeElement, this.cdr); return; }
    // như hộp thật: chỉ hỏi lại khi phụ phí về muộn còn treo (Reservation decisions #198)
    if (this.surcharge.kind !== 'none' && this.surcharge.kind !== 'posted' && !(await this.askAgain())) return;
    this.snack.success({ title: this.translate.instant('reservation.checkOut.done', { room: this.names.roomCode }) });
    this.dialogRef.close(true);
  }

  private async askAgain(): Promise<boolean> {
    const fee = this.surcharge;
    const at = this.actualStamp ? formatDateTime(this.actualStamp, DIALOG_STAMP) || this.actualStamp : '—';
    const parts = [
      this.translate.instant('reservation.checkOut.summaryAt', { at, vs: this.vsText }),
      fee.kind === 'amount' && !fee.busy ? this.translate.instant('reservation.surcharge.notPosted', { amount: signedMoneyText(fee.amount) }) : this.translate.instant('reservation.surcharge.notPostedYet'),
    ];
    const ref = this.dialog.open(ConfirmationDialogComponent, {
      data: {
        title: this.translate.instant('reservation.checkOut.summaryTitle', { room: this.names.roomCode }), message: parts.join(' '),
        icon: 'logout', variant: 'primary', okLabel: this.confirmText, cancelLabel: this.translate.instant('reservation.cancel'), focusOk: true,
      },
      disableClose: true, autoFocus: false, panelClass: ['dialog-sm', 'dialog-confirmation'],
    });
    return !!(await firstValueFrom(ref.afterClosed()));
  }

  private buildBand(): void {
    const t = (key: string, params?: Record<string, unknown>) => this.translate.instant(key, params);
    const p = this.precheck;
    this.band = [
      roomBandCell(this.room, [BOOKING_REFERENCE, t('reservation.rental.day')], t, 1.15),
      bandCell(t('reservation.checkOut.checkedInAt'), BAND_FORMAT.stamp(this.room.actualCheckInTime!)),
      bandCell(t('reservation.checkOut.departure'), BAND_FORMAT.stamp(p.checkOutTime), { sub: t('reservation.checkOut.standard', { at: p.checkOutTimeStandard }) }),
      bandCell(t('reservation.checkOut.remaining'), signedMoneyText(this.total),
        { sub: t('reservation.checkOut.billCount', { n: this.bills.length }), tone: this.bills.length > 0 ? 'error' : 'success', flex: 0.8 }),
    ];
  }
}
