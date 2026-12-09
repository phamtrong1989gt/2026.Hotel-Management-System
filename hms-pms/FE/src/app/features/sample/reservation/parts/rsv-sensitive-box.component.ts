// parts/rsv-sensitive-box.component.ts — HỘP «Đổi đối tác» / «Đổi loại phòng» (F-06-04 M3 / M4, dialog-md). Đổi hình thức: bảng đối tượng 3 dòng → dải ô ở đầu hộp ⇒ ô «Lý do*» (bắt buộc) nằm trong khung 1366×768.
// Thứ tự thân giữ như màn thật: hậu quả → ô đích → «Ảnh hưởng khi lưu» → Lý do. Bản mẫu không ghi gì.
import { ChangeDetectionStrategy, Component, ElementRef, OnInit, inject } from '@angular/core';
import { FormGroup, Validators } from '@angular/forms';
import type { ControlOptions } from '@core/models/app.model';
import { SharedModule } from '@ui/shared.module';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { focusFirstInvalid } from '@ui/dialogs/dialog-save-flow/focus-first-invalid';
import { BAND_FORMAT, ReservationContextBandComponent } from '../../../main/reservation/context-band/reservation-context-band.component';
import { bandCell, roomBandCell, stayBandCell } from '../../../main/reservation/reservation.band.util';
import type { BandCell } from '../../../main/reservation/reservation.band.util';
import { RESERVATION_REASON_MAX } from '../../../main/reservation/reservation.edit.model';
import { opRoom, BOOKING_REF } from '../reservation-ops.sample-data';
import { detailCase } from '../reservation.sample-data';
import { ADD_TYPES, SENSITIVE_GROUPS, SENSITIVE_PARTNERS } from '../reservation-d3.sample-data';
import { RsvOpBase } from './rsv-op.base';
import { RsvSampleBarComponent } from './rsv-sample-bar.component';

interface Line { icon: string; text: string; tone?: 'warn' | 'error' }
type Mode = 'partner' | 'roomType';

@Component({
  selector: 'app-rsv-sensitive-box',
  standalone: true,
  imports: [SharedModule, GErrorStateComponent, GSkeletonComponent, ReservationContextBandComponent, RsvSampleBarComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  template: `
    <g-dialog-header [data]="data" [title]="'reservation.sensitive.titleShort.' + mode | translate" icon="swap_horiz" [close]="closeFn">
      @if (systemDay; as d) { <span class="g-badge" title-suffix [matTooltip]="'reservation.dlg.sysDateTip' | translate">{{ 'reservation.sysDate' | translate: { day: d } }}</span> }
      <app-reservation-context-band summary-band [cells]="band" />
    </g-dialog-header>
    <mat-dialog-content>
      <form [formGroup]="form" class="body-modal g-w-100" autocomplete="off">
        @switch (phase) {
          @case ('loading') { <g-skeleton [rows]="5" height="40px" lastWidth="100%" /> }
          @case ('error') { <g-error-state compact title="reservation.sensitive.loadError" (retry)="retry()" /> }
          @default {
            <div class="g-stack g-stack--sm pms-cards-dense--side">
            @if (block) {
              <div class="g-note g-note--error" role="alert"><mat-icon>block</mat-icon><span class="g-note__body g-text--sm">{{ block }}</span></div>
            } @else {
              <div class="g-note g-note--warn" role="status"><mat-icon>warning</mat-icon><span class="g-note__body g-text--sm">{{ consequence | translate }}</span></div>
            }
              <section class="g-card g-fg pms-card-raised">
                @if (mode === 'partner') {
                  <div class="g-form-row g-form-row--1 g-pt-2">
                    <ct-field data-field="partnerGroupId" type="select" [options]="options['partnerGroupId']" [dataSource]="groups" valueField="id" nameField="name" [isNumber]="true"
                              [labelTooltip]="(data.state === 'khoa-nhom' ? 'reservation.sensitive.hint.groupLocked' : 'reservation.sensitive.hint.groupFilter') | translate" />
                    <ct-field data-field="target" type="select" [options]="options['target']" [dataSource]="partners" valueField="id" nameField="name" [isNumber]="true" />
                  </div>
                } @else {
                  <div class="g-form-row g-form-row--1">
                    <ct-field data-field="target" type="select" [options]="options['target']" [dataSource]="types" valueField="id" nameField="name" [isNumber]="true" [labelTooltip]="'reservation.sensitive.hint.roomType' | translate" />
                    <ct-field data-field="priceMode" type="radio" [options]="options['priceMode']" [dataSource]="priceModes" valueField="id" nameField="name" />
                  </div>
                }
                @if (!block) {
                  <div class="g-stack g-stack--xs" aria-live="polite">
                    <div class="g-cluster">
                      <h3 class="g-h6 g-m-0 g-cluster"><span class="pms-card-dot" aria-hidden="true"><mat-icon>bolt</mat-icon></span><span>{{ 'reservation.impact.title' | translate }}</span></h3>
                      @if (estimated) { <mat-icon class="g-icon-baseline g-text--muted" tabindex="0" [matTooltip]="'reservation.sensitive.impact.estimate' | translate" [attr.aria-label]="'reservation.sensitive.impact.estimate' | translate">info</mat-icon> }
                    </div>
                    <div class="g-meta-list g-meta-list--wrap g-text--sm">
                      @for (line of impact; track $index) {
                        <div class="g-meta-list__row" [class.g-meta-list__row--warn]="line.tone === 'warn'" [class.g-meta-list__row--error]="line.tone === 'error'"><mat-icon aria-hidden="true">{{ line.icon }}</mat-icon><span>{{ line.text }}</span></div>
                      }
                    </div>
                  </div>
                }
                <div class="g-form-row g-form-row--1">
                  <ct-field data-field="reason" type="textarea" [options]="options['reason']" [rows]="2" [labelTooltip]="'reservation.reasonBlock.tip' | translate" />
                </div>
              </section>
            </div>
          }
        }
      </form>
    </mat-dialog-content>
    <mat-dialog-actions align="end">
      <g-button type="text" color="neutral" shape="pill" icon="close" (click)="close()">{{ 'reservation.cancel' | translate }}</g-button>
      <g-button icon="check" [disabled]="phase !== 'ready' || !!block" (click)="save()">{{ 'reservation.sensitive.ok.' + mode | translate }}</g-button>
    </mat-dialog-actions>
    <app-rsv-sample-bar [nav]="data.nav" />
  `,
})
export class RsvSensitiveBoxComponent extends RsvOpBase implements OnInit {
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  readonly mode: Mode = this.data.view === 'change-room-type' ? 'roomType' : 'partner';
  readonly head = detailCase('default').head;
  readonly groups = SENSITIVE_GROUPS;
  form!: FormGroup;
  options: Record<string, ControlOptions> = {};
  band: BandCell[] = [];
  priceModes: { id: number; name: string }[] = [];
  types: { id: number; name: string }[] = [];
  private currentType = '';
  private roomCode: string | null = null;
  private roomPrice = 0;
  private roomNights = 0;

  ngOnInit(): void {
    const state = this.data.state;
    const room = this.data.room?.room ?? opRoom(11);
    this.currentType = room.roomTypeName ?? '';
    this.roomCode = room.roomCode ?? null;
    this.roomPrice = room.price;
    this.roomNights = room.nights;
    const picked = state === 'da-chon' || state === 'bat-buoc';
    const groupId = this.mode === 'partner' ? (picked ? 3 : this.head.partnerGroupId) : null;
    const target = this.mode === 'partner' ? (picked ? 4 : state === 'cung-nhom' ? 3 : null) : (state === 'giu-gia' ? 3 : state === 'tinh-lai' || state === 'bat-buoc' ? 2 : state === 'thieu-gia' ? 5 : null);
    this.form = this.fb.group({
      partnerGroupId: [{ value: groupId, disabled: state === 'khoa-nhom' || state === 'chan' }], target: [{ value: target, disabled: state === 'chan' }, Validators.required],
      priceMode: [state === 'tinh-lai' || state === 'thieu-gia' ? 1 : 0], reason: ['', [Validators.required, Validators.maxLength(RESERVATION_REASON_MAX)]],
    });
    this.form.get('partnerGroupId')!.valueChanges.subscribe(() => this.form.get('target')!.setValue(null));
    this.options = this.appCommon.getAllControlOptions(this.form, 'reservation.sensitive.form');
    const labels: Record<string, string> = { partnerGroupId: 'groupFilter', target: `target.${this.mode}`, priceMode: 'priceMode', reason: 'reason' };
    for (const [name, key] of Object.entries(labels)) this.options[name].label = `reservation.sensitive.${key}`;
    this.priceModes = [{ id: 0, name: this.t('reservation.sensitive.keepPrice') }, { id: 1, name: this.t('reservation.sensitive.recalcPrice') }];
    this.types = ADD_TYPES.filter((x) => x.name !== this.currentType).map((x) => ({ id: x.id, name: x.name }));
    const t = (key: string, p?: Record<string, unknown>): string => this.t(key, p);
    this.band = this.mode === 'partner'
      ? [
        bandCell(this.t('reservation.sensitive.currentPartner'), this.head.partnerName, { sub: this.head.partnerGroupName ?? undefined }),
        bandCell(this.t('reservation.ctx.stay'), `${this.day(this.head.arrival)} → ${this.day(this.head.departure)}`, { sub: BOOKING_REF, flex: 1.3 }),
      ]
      : [roomBandCell(room, [BOOKING_REF], t, 1), stayBandCell(room, BAND_FORMAT, t, 1.2)];
    if (state === 'bat-buoc') this.form.markAllAsTouched();
  }

  get block(): string | null {
    if (this.data.state !== 'chan') return null;
    return this.mode === 'partner' ? 'Đơn đã Check-out nên không đổi được đối tác.' : 'Đêm hôm nay của phòng đã ghi tiền phòng theo loại cũ; huỷ giao dịch ở Folio rồi đổi loại.';
  }

  get consequence(): string {
    if (this.mode === 'partner') return 'reservation.sensitive.consequence.partner';
    return this.form.get('priceMode')!.value === 1 ? 'reservation.sensitive.consequence.roomTypeRecalc' : 'reservation.sensitive.consequence.roomTypeKeep';
  }

  get partners(): { id: number; name: string }[] { return SENSITIVE_PARTNERS[this.form.get('partnerGroupId')!.value as number] ?? []; }

  /** Có số do máy chủ ước tính ⇒ ⓘ cạnh tiêu đề «Ảnh hưởng khi lưu». */
  get estimated(): boolean { return this.impact.some((line) => line.icon === 'calculate'); }

  get impact(): Line[] {
    const target = this.form.get('target')!.value as number | null;
    if (!target) return [{ icon: 'info', text: this.t(`reservation.sensitive.impact.pick.${this.mode}`) }];
    const recalc = (from: number, to: number, rooms: number): Line => ({ icon: 'calculate', text: this.t('reservation.sensitive.impact.recalc', { n: 8, rooms, from: this.money(from), to: this.money(to) }) });
    const kept: Line = { icon: 'lock', text: this.t('reservation.sensitive.impact.kept.Posted', { n: 2, list: 'P.101 01/12, P.302 01/12' }) };
    if (this.mode === 'partner') {
      const group = this.form.get('partnerGroupId')!.value as number;
      if (group === this.head.partnerGroupId) return [{ icon: 'check_circle', text: this.t('reservation.sensitive.impact.groupSame', { name: this.head.partnerGroupName }) }, { icon: 'sell', text: this.t('reservation.sensitive.impact.noRecalc') }];
      return [{ icon: 'swap_horiz', text: this.t('reservation.sensitive.impact.groupChange', { from: this.head.partnerGroupName, to: SENSITIVE_GROUPS.find((g) => g.id === group)?.name }), tone: 'warn' }, recalc(8700000, 8100000, 4), kept];
    }
    const type = ADD_TYPES.find((x) => x.id === target)!;
    const lines: Line[] = [];
    if (this.roomCode) lines.push({ icon: 'meeting_room', text: this.t('reservation.sensitive.impact.unassign', { room: this.roomCode, type: this.currentType }), tone: 'warn' });
    if (this.form.get('priceMode')!.value !== 1) lines.push({ icon: 'sell', text: this.t('reservation.sensitive.impact.keepTotal', { total: this.money(this.roomPrice * this.roomNights) }) });
    else if (type.night === null) lines.push({ icon: 'error', text: this.t('reservation.sensitive.impact.missing', { n: 2, days: '02/12, 03/12' }), tone: 'error' });
    else lines.push({ icon: 'calculate', text: this.t('reservation.sensitive.impact.recalc', { n: this.roomNights - 1, rooms: 1, from: this.money((this.roomNights - 1) * this.roomPrice), to: this.money((this.roomNights - 1) * type.night) }) });
    return lines;
  }

  async save(): Promise<void> {
    if (this.form.get('target')!.invalid || this.form.get('reason')!.invalid) {
      this.form.markAllAsTouched();
      this.cdr.detectChanges();
      await focusFirstInvalid(this.host.nativeElement);
      return;
    }
    this.close();
  }
}
