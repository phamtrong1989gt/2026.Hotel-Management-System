// parts/rsv-edit-box.component.ts — HỘP «Sửa đơn» (F-06-04, dialog-xl). Trường + luật như màn thật `main/reservation/edit`; bố cục đọc như hộp Tạo đơn đã duyệt. Bản mẫu không ghi gì.
import { ChangeDetectionStrategy, Component, ElementRef, OnInit, inject } from '@angular/core';
import { FormControl, FormGroup, Validators } from '@angular/forms';
import type { ControlOptions } from '@core/models/app.model';
import { SharedModule } from '@ui/shared.module';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { GColorSwatchesComponent } from '@ui/pickers/g-color-swatches/g-color-swatches.component';
import { focusFirstInvalid } from '@ui/dialogs/dialog-save-flow/focus-first-invalid';
import { ReservationContextBandComponent } from '../../../main/reservation/context-band/reservation-context-band.component';
import { bandCell } from '../../../main/reservation/reservation.band.util';
import type { BandCell } from '../../../main/reservation/reservation.band.util';
import { emailError, phoneError } from '../../../main/reservation/reservation.form.util';
import { BOOKING_SOURCES, PAYMENT_TYPES } from '../reservation.sample-data';
import { editCase } from '../reservation-d3.sample-data';
import type { EditCase } from '../reservation-d3.sample-data';
import { RsvOpBase } from './rsv-op.base';
import { RsvSampleBarComponent } from './rsv-sample-bar.component';

@Component({
  selector: 'app-rsv-edit-box',
  standalone: true,
  imports: [SharedModule, GErrorStateComponent, GSkeletonComponent, GColorSwatchesComponent, ReservationContextBandComponent, RsvSampleBarComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './rsv-edit-box.component.html',
})
export class RsvEditBoxComponent extends RsvOpBase implements OnInit {
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  c!: EditCase;
  form!: FormGroup;
  options: Record<string, ControlOptions> = {};
  band: BandCell[] = [];
  linked: string | null = null;
  groups: { id: number; name: string }[] = [];
  partners: { id: number; name: string }[] = [];
  readonly sources = BOOKING_SOURCES;
  readonly payments = PAYMENT_TYPES;

  ngOnInit(): void {
    this.c = editCase(this.data.state);
    const h = this.c.head;
    this.linked = this.c.linked;
    this.groups = [{ id: h.partnerGroupId, name: h.partnerGroupName ?? '—' }];
    this.partners = [{ id: h.partnerId, name: h.partnerName ?? '—' }];
    this.form = this.fb.group({
      partnerGroupId: [{ value: h.partnerGroupId, disabled: true }], partnerId: [{ value: h.partnerId, disabled: true }], bookingStatusId: [this.c.bookingStatusId], onlineCode: [h.onlineCode ?? ''],
      isBreakfast: [h.isBreakfast], autoMoveToMain: [h.autoMoveToMain], isVisitors: [h.isVisitors], bookingName: [h.bookingName ?? ''], colorVisitors: [this.c.colorVisitors],
      holdUntil: [h.holdUntil ? new Date(h.holdUntil) : null], note: [h.note ?? ''],
      ordererFullName: [h.ordererFullName ?? '', Validators.required], ordererPhone: [h.ordererPhone ?? ''], ordererEmail: [h.ordererEmail ?? ''], paymentId: [this.c.paymentId, Validators.required],
    });
    this.form.get('ordererPhone')!.addValidators((c) => {
      if (phoneError(c.value)) return { phone: { messageKey: 'reservation.edit.err.phone' } };
      return !String(c.value ?? '').trim() && !String(this.form?.get('ordererEmail')?.value ?? '').trim() ? { contact: { messageKey: 'reservation.edit.err.contact' } } : null;
    });
    this.form.get('ordererEmail')!.addValidators((c) => (emailError(c.value) ? { email: { messageKey: 'reservation.edit.err.email' } } : null));
    this.form.get('ordererEmail')!.valueChanges.subscribe(() => this.form.get('ordererPhone')!.updateValueAndValidity());
    this.form.get('ordererPhone')!.updateValueAndValidity({ emitEvent: false });
    if (h.readOnly) this.form.disable({ emitEvent: false });
    this.options = this.appCommon.getAllControlOptions(this.form, 'reservation.edit.form');
    // Hai ô khoá lấy đúng nhãn của hộp Tạo đơn.
    this.options['partnerGroupId'].label = 'reservation.form.partnerGroupId';
    this.options['partnerId'].label = 'reservation.create.partner';
    this.band = this.buildBand();
    if (this.c.touched) this.form.markAllAsTouched();
  }

  get title(): string { return this.t('reservation.edit.title', { ref: this.c.head.bookingReference }); }
  get colorControl(): FormControl { return this.form.get('colorVisitors') as FormControl; }
  get emailWarning(): string | null {
    const v = this.form.getRawValue();
    return String(v.ordererPhone ?? '').trim() && !String(v.ordererEmail ?? '').trim() && !this.c.head.readOnly ? 'reservation.edit.warn.phoneOnly' : null;
  }

  /** Nhóm đối tác / Đối tác không còn ở dải (đã đứng trong khối «Đối tác và nguồn đặt» như Tạo đơn). */
  private buildBand(): BandCell[] {
    const h = this.c.head;
    const status = this.t(`reservation.statusName.${['noShow', 'booked', 'cancel', 'checkin', 'checkout'][h.status] ?? 'unknown'}`);
    const cells = [
      bandCell(this.t('reservation.status'), status, { sub: h.readOnly ? this.t('reservation.ctx.readOnly') : undefined }),
      bandCell(this.t('reservation.rentalType'), this.t(h.rentalType === 1 ? 'reservation.rental.hour' : 'reservation.rental.day')),
      bandCell(this.t('reservation.ctx.stay'), `${this.day(h.arrival)} → ${this.day(h.departure)}`, { flex: 1.4 }),
    ];
    if (h.isHoldOverdue) cells.push(bandCell(this.t('reservation.edit.form.holdUntil'), this.t('reservation.ctx.holdOverdue'), { tone: 'warn' }));
    return cells;
  }

  useHit(label: string): void { this.linked = label.split(' · ')[0]; this.cdr.markForCheck(); }
  unlink(): void { this.linked = null; this.cdr.markForCheck(); }

  async confirmHold(): Promise<void> {
    await this.ask({ title: this.t('reservation.edit.holdTitle', { ref: this.c.head.bookingReference }), message: this.t('reservation.edit.holdMessage'), icon: 'event_available', okLabel: this.t('reservation.edit.holdConfirm'), cancelLabel: this.t('reservation.cancel') });
  }

  async save(andClose: boolean): Promise<void> {
    if (this.form.invalid) { this.form.markAllAsTouched(); this.cdr.detectChanges(); await focusFirstInvalid(this.host.nativeElement); return; }
    const old = this.c.head.onlineCode ?? '';
    if (old && String(this.form.get('onlineCode')!.value ?? '').trim() !== old) {
      const ok = await this.ask({ title: this.t('reservation.edit.onlineTitle'), message: this.t('reservation.edit.onlineMessage', { code: old }), icon: 'warning', variant: 'warn', okLabel: this.t('reservation.edit.continue'), cancelLabel: this.t('reservation.cancel') });
      if (!ok) return;
    }
    if (andClose) this.close();
  }
}
