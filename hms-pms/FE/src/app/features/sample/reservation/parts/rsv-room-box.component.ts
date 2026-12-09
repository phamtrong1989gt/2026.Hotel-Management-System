// parts/rsv-room-box.component.ts — HỘP «Thêm phòng vào đơn» / «Sửa phòng» (F-06-04, dialog-lg). Trường + luật như màn thật `main/reservation/room`; giá / tồn / ảnh hưởng tính giả từ dữ liệu mẫu. Không ghi gì.
import { ChangeDetectionStrategy, Component, ElementRef, OnInit, inject } from '@angular/core';
import { FormGroup, Validators } from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import type { ControlOptions } from '@core/models/app.model';
import { SharedModule } from '@ui/shared.module';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { focusFirstInvalid } from '@ui/dialogs/dialog-save-flow/focus-first-invalid';
import { BAND_FORMAT, ReservationContextBandComponent } from '../../../main/reservation/context-band/reservation-context-band.component';
import { bandCell, roomBandCell } from '../../../main/reservation/reservation.band.util';
import type { BandCell } from '../../../main/reservation/reservation.band.util';
import { shortDays, stayNightDiff, stayNights } from '../../../main/reservation/reservation.satellite.util';
import { BOOKING_REF } from '../reservation-ops.sample-data';
import { detailCase } from '../reservation.sample-data';
import { ADD_TYPES, roomCase } from '../reservation-d3.sample-data';
import type { RoomCase, RoomTypeStock } from '../reservation-d3.sample-data';
import { RsvOpBase } from './rsv-op.base';
import { RsvSampleBarComponent } from './rsv-sample-bar.component';
import { RsvShortenBoxComponent } from './rsv-shorten-box.component';

interface Line { icon: string; text: string; tone?: 'warn' | 'error' }
const toDate = (v: string): Date => new Date(+v.slice(0, 4), +v.slice(5, 7) - 1, +v.slice(8, 10));
const iso = (d: unknown): string | null => (d instanceof Date ? `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}` : null);

@Component({
  selector: 'app-rsv-room-box',
  standalone: true,
  imports: [SharedModule, GErrorStateComponent, GSkeletonComponent, ReservationContextBandComponent, RsvSampleBarComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './rsv-room-box.component.html',
})
export class RsvRoomBoxComponent extends RsvOpBase implements OnInit {
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  readonly mode: 'add' | 'edit' = this.data.view === 'edit-room' ? 'edit' : 'add';
  readonly head = detailCase('default').head;
  readonly types = ADD_TYPES;
  readonly steppers = ['adults', 'childrens', 'babies'];
  c!: RoomCase;
  form!: FormGroup;
  options: Record<string, ControlOptions> = {};
  band: BandCell[] = [];

  ngOnInit(): void {
    this.c = roomCase(this.mode, this.data.state, this.data.room);
    const c = this.c;
    this.form = this.fb.group({
      stayFrom: [toDate(c.stayFrom), Validators.required], timeIn: [c.timeIn, Validators.required], stayTo: [toDate(c.stayTo), Validators.required], timeOut: [c.timeOut, Validators.required], stayHours: [c.stayHours, Validators.required],
      roomTypeId: [c.typeId, this.mode === 'add' ? Validators.required : []], adults: [c.adults], childrens: [c.childrens], babies: [c.babies], isBreakfast: [c.breakfast], note: [c.note],
    });
    this.form.get('stayTo')!.addValidators((v) => {
      const from = iso(this.form?.get('stayFrom')?.value);
      const to = iso(v.value);
      return !c.hour && from && to && to <= from ? { stayOrder: { messageKey: 'reservation.roomForm.err.stayOrder' } } : null;
    });
    // Phòng đang ở: ngày + giờ nhận khoá (R-06-04-3).
    if (this.mode === 'edit' && c.room?.status === 3) { this.form.get('stayFrom')!.disable(); this.form.get('timeIn')!.disable(); }
    this.options = this.appCommon.getAllControlOptions(this.form, 'reservation.roomForm.form');
    this.band = this.buildBand();
    if (c.touched) this.form.markAllAsTouched();
    if (this.data.state === 'popup-rut') setTimeout(() => void this.askShorten(), 300);
  }

  get title(): string {
    return this.mode === 'add' ? this.t('reservation.roomForm.title.add', { ref: BOOKING_REF }) : this.t('reservation.roomForm.title.edit', { room: this.c.room?.roomCode ?? this.t('reservation.dlg.unassigned'), ref: BOOKING_REF });
  }

  private buildBand(): BandCell[] {
    const rental = bandCell(this.t('reservation.rentalType'), this.t(this.c.hour ? 'reservation.rental.hour' : 'reservation.rental.day'));
    const group = bandCell(this.t('reservation.sensitive.groupFilter'), this.head.partnerGroupName, { flex: 1.4 });
    if (this.mode === 'add') return [rental, group, bandCell(this.t('reservation.ctx.breakfastLabel'), this.t(this.head.isBreakfast ? 'reservation.ctx.yes' : 'reservation.ctx.no'))];
    const r = this.c.room!;
    const status = this.t(`reservation.statusName.${['noShow', 'booked', 'cancel', 'checkin', 'checkout'][r.status] ?? 'unknown'}`);
    const cells = [roomBandCell(r, [status], (key, p) => this.t(key, p), 1.2), rental];
    if (r.actualCheckInTime) cells.push(bandCell(this.t('reservation.ctx.actualIn'), BAND_FORMAT.stamp(r.actualCheckInTime), { flex: 1.2 }));
    return [...cells, group];
  }

  private get nights(): number {
    return stayNights(0, iso(this.form.get('stayFrom')!.value), iso(this.form.get('stayTo')!.value)).length;
  }

  get lengthText(): string {
    if (this.mode === 'add' && this.c.hour) {
      const [h, m] = String(this.form.get('timeIn')!.value ?? '00:00').split(':').map(Number);
      const out = (h + Number(this.form.get('stayHours')!.value ?? 0)) % 24;
      return `→ ${String(out).padStart(2, '0')}:${String(m).padStart(2, '0')}`;
    }
    return this.t('reservation.dlg.nights', { n: this.nights });
  }

  get stock(): RoomTypeStock | null { return this.types.find((x) => x.id === this.form.get('roomTypeId')!.value) ?? null; }
  get capacity(): number { return this.mode === 'add' ? (this.stock?.capacity ?? 0) : (this.c.room?.roomTypeName === 'Deluxe' ? 3 : 2); }
  get overCapacity(): boolean {
    const v = this.form.getRawValue();
    return this.capacity > 0 && Number(v.adults ?? 0) + Number(v.childrens ?? 0) > this.capacity;
  }

  get price(): { text: string; tone: 'plain' | 'warn' | 'muted' } {
    const type = this.stock;
    const n = this.nights;
    if (!type || (!this.c.hour && n < 1) || this.c.hour) return { text: this.t('reservation.roomForm.price.none'), tone: 'muted' };
    if (this.c.manual) return { text: this.t('reservation.roomForm.price.manual', { price: this.money(this.c.manual), n, total: this.money(this.c.manual * n) }), tone: 'plain' };
    if (type.night === null) return { text: this.t('reservation.roomForm.price.missing', { days: shortDays(stayNights(0, iso(this.form.get('stayFrom')!.value), iso(this.form.get('stayTo')!.value))) }), tone: 'warn' };
    return { text: this.t('reservation.roomForm.price.ok', { group: this.head.partnerGroupName, n, total: this.money(type.night * n) }), tone: 'plain' };
  }

  private get diff(): { added: string[]; removed: string[] } {
    const r = this.c.room!;
    return stayNightDiff(0, r.checkInTime, r.checkOutTime, iso(this.form.get('stayFrom')!.value), iso(this.form.get('stayTo')!.value));
  }

  get impact(): Line[] {
    const r = this.c.room!;
    const { added, removed } = this.diff;
    if (!added.length && !removed.length) return [{ icon: 'info', text: this.t('reservation.roomForm.impact.none') }];
    const lines: Line[] = [];
    if (added.length) {
      const price = this.t('reservation.roomForm.impact.tablePrice', { group: this.head.partnerGroupName, total: this.money(added.length * r.price) });
      lines.push({ icon: 'add_circle', text: this.t('reservation.roomForm.impact.added', { n: added.length, days: shortDays(added), price }) });
      lines.push({ icon: 'payments', text: this.t('reservation.roomForm.impact.total', { total: this.money((r.nights + added.length) * r.price) }) });
    }
    if (removed.length) lines.push({ icon: 'remove_circle', text: this.t('reservation.roomForm.impact.removed', { n: removed.length, days: shortDays(removed) }), tone: 'warn' });
    if (this.data.state === 'da-ghi-tien') lines.push({ icon: 'block', text: this.t('reservation.roomForm.impact.posted', { days: shortDays(removed.slice(0, 1)) }), tone: 'error' });
    if (r.roomCode && added.length) lines.push({ icon: 'meeting_room', text: this.t('reservation.roomForm.impact.conflictCheck', { room: r.roomCode }) });
    return lines;
  }

  async save(more: boolean): Promise<void> {
    const names = this.mode === 'add' ? ['stayFrom', 'timeIn', ...(this.c.hour ? ['stayHours'] : ['stayTo', 'timeOut']), 'roomTypeId'] : ['stayTo', 'timeOut'];
    if (names.some((n) => this.form.get(n)!.invalid)) { this.form.markAllAsTouched(); this.cdr.detectChanges(); await focusFirstInvalid(this.host.nativeElement); return; }
    if (this.mode === 'edit' && this.diff.removed.length) { await this.askShorten(); return; }
    if (!more) this.close();
  }

  private async askShorten(): Promise<void> {
    const r = this.c.room!;
    const removed = this.diff.removed;
    if (!removed.length) return;
    const shorten = { room: r.roomCode ?? '—', ref: BOOKING_REF, from: this.day(r.checkOutTime), to: this.day(iso(this.form.get('stayTo')!.value)), removed: shortDays(removed, 3), n: removed.length };
    const ref = this.dialog.open(RsvShortenBoxComponent, { data: { nav: this.data.nav, state: 'default', shorten }, autoFocus: false, panelClass: ['dialog-md'], disableClose: true });
    if (await firstValueFrom(ref.afterClosed())) this.close();
  }
}
