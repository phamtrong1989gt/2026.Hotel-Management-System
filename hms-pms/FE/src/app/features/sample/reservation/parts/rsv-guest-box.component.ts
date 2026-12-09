// parts/rsv-guest-box.component.ts — HỘP khách trong phòng (F-06-09): «Thêm khách cũ» md · «Thêm khách mới» lg (+ bước hồ sơ trùng) · «Sửa giờ» lg · «Gỡ khách» md. Luật ô như màn thật; bản mẫu không ghi gì.
import { ChangeDetectionStrategy, Component, ElementRef, OnInit, inject } from '@angular/core';
import { FormGroup, Validators } from '@angular/forms';
import type { ControlOptions } from '@core/models/app.model';
import { SharedModule } from '@ui/shared.module';
import { focusFirstInvalid } from '@ui/dialogs/dialog-save-flow/focus-first-invalid';
import { BAND_FORMAT, ReservationContextBandComponent } from '../../../main/reservation/context-band/reservation-context-band.component';
import { bandCell, roomBandCell } from '../../../main/reservation/reservation.band.util';
import type { BandCell } from '../../../main/reservation/reservation.band.util';
import { cleaned, emailError, phoneError } from '../../../main/reservation/reservation.form.util';
import { SYSTEM_DATE } from '../reservation.sample-data';
import { GUEST_CLASSES, GUEST_SEARCH, ID_TYPES, NATIONALITIES, SEXES, guestCase } from '../reservation-d3.sample-data';
import type { Choice, GuestCase, GuestHit } from '../reservation-d3.sample-data';
import { RsvOpBase } from './rsv-op.base';
import { RsvSampleBarComponent } from './rsv-sample-bar.component';

type Mode = 'pick' | 'new' | 'time' | 'remove';
/** Kết quả đóng hộp «Khách cũ» khi bấm «Khách mới» — nơi mở hộp mở tiếp «Khách mới» cho cùng phòng (như màn thật). */
export const SAMPLE_OPEN_NEW_GUEST = 'openNewGuest';
const REQUIRED: Record<Mode, string[]> = { pick: ['customerId'], new: ['fullName', 'sex', 'nationalityId'], time: ['inDate', 'inTime', 'outDate', 'outTime'], remove: ['outDate', 'outTime'] };
const toDate = (v: unknown): Date | null => (typeof v === 'string' && v ? new Date(+v.slice(0, 4), +v.slice(5, 7) - 1, +v.slice(8, 10)) : null);

@Component({
  selector: 'app-rsv-guest-box',
  standalone: true,
  imports: [SharedModule, ReservationContextBandComponent, RsvSampleBarComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './rsv-guest-box.component.html',
})
export class RsvGuestBoxComponent extends RsvOpBase implements OnInit {
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  readonly mode = (this.data.view ?? 'guest-new').replace('guest-', '') as Mode;
  c!: GuestCase;
  form!: FormGroup;
  options: Record<string, ControlOptions> = {};
  band: BandCell[] = [];
  step: 'form' | 'duplicate' = 'form';
  outcome: 'Existing' | 'Duplicate' | 'Hit' = 'Duplicate';
  candidates: Choice[] = [];
  readonly sexes = SEXES;
  readonly nationalities = NATIONALITIES;
  readonly idTypes = ID_TYPES;
  readonly guestClasses = GUEST_CLASSES;
  readonly searchRows = GUEST_SEARCH;
  readonly today = toDate(SYSTEM_DATE)!;

  ngOnInit(): void {
    // Ca «Sửa giờ» chỉ bắt buộc Giờ rời khi đã có Ngày rời (như màn thật): khách đang ở để trống cả hai.
    this.c = guestCase(this.mode, this.data.state, this.data.room, this.data.guestId);
    const v = this.c.values;
    const dates = new Set(['birthday', 'inDate', 'outDate']);
    this.form = this.fb.group(Object.fromEntries([...Object.keys(v), 'candidateId'].map((k) => [k, [dates.has(k) ? toDate(v[k]) : (v[k] ?? null)]])));
    const required = this.mode === 'time' ? ['inDate', 'inTime'] : REQUIRED[this.mode];
    for (const name of required) this.form.get(name)!.addValidators(Validators.required);
    this.form.get('candidateId')!.addValidators(Validators.required);
    this.form.get('identificationType')!.addValidators((c) => (cleaned(this.form?.get('identificationCard')?.value) !== null && c.value === null ? { idType: { messageKey: 'reservation.guest.err.idType' } } : null));
    this.form.get('phone')!.addValidators((c) => (phoneError(c.value) ? { phoneFormat: { messageKey: 'reservation.guest.err.phone' } } : null));
    this.form.get('email')!.addValidators((c) => (emailError(c.value) ? { emailFormat: { messageKey: 'reservation.guest.err.email' } } : null));
    if (this.data.state === 'khach-cuoi') this.form.get('outTime')!.addValidators(() => ({ lastGuest: { messageKey: 'reservation.guest.err.lastGuest' } }));
    if (this.data.state === 'loi-gio') this.form.get('outTime')!.addValidators(() => ({ outBeforeIn: { messageKey: 'reservation.guest.err.time.outBeforeIn' } }));
    for (const name of Object.keys(this.form.controls)) this.form.get(name)!.updateValueAndValidity({ emitEvent: false });
    if (this.mode === 'new' && !v['identificationCard']) this.form.get('identificationType')!.disable();
    this.form.get('identificationCard')!.valueChanges.subscribe((card) => {
      const type = this.form.get('identificationType')!;
      if (cleaned(card) === null) { type.setValue(null); type.disable(); } else if (type.disabled) { type.enable(); type.setValue(1); }
    });
    this.options = this.appCommon.getAllControlOptions(this.form, 'reservation.guest.form');
    this.band = this.buildBand();
    this.step = this.c.step;
    this.outcome = this.c.outcome;
    this.candidates = this.c.candidates;
    if (this.step === 'duplicate' && this.candidates.length === 1) this.form.get('candidateId')!.setValue(this.candidates[0].id);
    if (this.c.touched) this.form.markAllAsTouched();
  }

  /** Tiêu đề chỉ có động từ: phòng và tên khách đã ở dải (hộp 480px không đủ chỗ cho cả huy hiệu Ngày HT; tên dài làm vỡ tiêu đề). */
  get title(): string { return this.t(`reservation.guest.titleShort.${this.mode}`); }
  get icon(): string { return this.mode === 'remove' ? 'person_remove' : this.mode === 'time' ? 'schedule' : 'person_add'; }
  get perRow(): number { return this.mode === 'remove' ? 2 : 0; }

  private buildBand(): BandCell[] {
    const r = this.c.room;
    const t = (key: string, p?: Record<string, unknown>): string => this.t(key, p);
    const status = t(`reservation.statusName.${['noShow', 'booked', 'cancel', 'checkin', 'checkout'][r.status] ?? 'unknown'}`);
    const staying = t(r.status === 3 ? 'reservation.ctx.staying' : 'reservation.ctx.guests', { n: this.c.staying });
    if (this.mode === 'pick' || this.mode === 'new') {
      const inValue = r.status === 3 ? t('reservation.ctx.inOnAdd') : this.stamp(r.checkInTime);
      return [roomBandCell(r, [status, staying], t, 1.1), bandCell(t('reservation.ctx.plannedIn'), inValue)];
    }
    return [
      bandCell(t('reservation.dlg.fact.guest'), this.c.guest?.fullName, { sub: this.c.guest?.identificationCard ?? undefined, flex: 1.2 }),
      roomBandCell(r, [status], t),
      bandCell(t('reservation.ctx.actualIn'), r.actualCheckInTime ? BAND_FORMAT.stamp(r.actualCheckInTime) : null),
      bandCell(t('reservation.ctx.plannedOut'), BAND_FORMAT.stamp(r.checkOutTime)),
    ];
  }

  pickHit(hit: GuestHit): void {
    this.candidates = [{ id: hit.id, name: hit.label }];
    this.outcome = 'Hit';
    this.step = 'duplicate';
    this.form.get('candidateId')!.setValue(hit.id);
    this.cdr.markForCheck();
  }

  backToForm(): void { this.step = 'form'; this.form.get('candidateId')!.setValue(null); this.cdr.markForCheck(); }
  switchToNew(): void { this.dialogRef.close(SAMPLE_OPEN_NEW_GUEST); }

  async forceCreate(): Promise<void> {
    if (await this.ask({ title: this.t('reservation.guest.forceTitle'), message: this.t('reservation.guest.forceMessage'), icon: 'person_add', variant: 'warn', okLabel: this.t('reservation.guest.forceCreate'), cancelLabel: this.t('reservation.cancel') })) this.close();
  }

  async useCandidate(): Promise<void> {
    if (this.form.get('candidateId')!.invalid) { await this.reveal(); return; }
    this.close();
  }

  async save(): Promise<void> {
    const fields: Record<Mode, string[]> = { pick: ['customerId'], new: ['fullName', 'sex', 'nationalityId', 'identificationType', 'phone', 'email'], time: ['inDate', 'inTime', 'outDate', 'outTime'], remove: ['outDate', 'outTime'] };
    if (fields[this.mode].some((name) => this.form.get(name)!.invalid)) { await this.reveal(); return; }
    this.close();
  }

  private async reveal(): Promise<void> {
    this.form.markAllAsTouched();
    this.cdr.detectChanges();
    await focusFirstInvalid(this.host.nativeElement);
  }
}
