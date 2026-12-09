// parts/rsv-move-box.component.ts — HỘP «Đổi phòng» (F-06-06, dialog-lg). Khung = màn thật `main/reservation/move`; đổi: bảng ngữ cảnh → dải một hàng · «Phòng mới» là thẻ.
// «Khoá phòng cũ» của SRS KHÔNG vẽ (màn thật chưa có — decisions #92, GAP).
import { ChangeDetectionStrategy, Component, ElementRef, OnInit, inject } from '@angular/core';
import { FormGroup, Validators } from '@angular/forms';
import type { ControlOptions } from '@core/models/app.model';
import { notBlank } from '@core/utils/field-validators.util';
import { focusFirstInvalid } from '@ui/dialogs/dialog-save-flow/focus-first-invalid';
import { SharedModule } from '@ui/shared.module';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { movePriceApplies, roomOptionName } from '../../../main/reservation/reservation.dialog.util';
import type { ReservationEmptyRoomDTO } from '../../../main/reservation/reservation.model';
import { BOOKING_REF, ORDERER, moveCase } from '../reservation-ops.sample-data';
import type { MoveCase } from '../reservation-ops.sample-data';
import { RsvOpBase } from './rsv-op.base';
import { RsvOpBandComponent } from './rsv-op-band.component';
import type { BandCell } from './rsv-op-band.component';
import { RsvSampleBarComponent } from './rsv-sample-bar.component';

@Component({
  selector: 'app-rsv-move-box',
  standalone: true,
  imports: [SharedModule, GErrorStateComponent, GSkeletonComponent, RsvOpBandComponent, RsvSampleBarComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  template: `
    <g-dialog-header [data]="data" [title]="title" icon="swap_horiz" [close]="closeFn">
      @if (systemDay; as d) { <span class="g-badge" title-suffix [matTooltip]="'reservation.sysDateTip' | translate">{{ 'reservation.sysDate' | translate: { day: d } }}</span> }
      <app-rsv-op-band summary-band [cells]="band" />
    </g-dialog-header>
    <mat-dialog-content>
      <form [formGroup]="form" class="body-modal g-w-100 pms-cards-dense" autocomplete="off">
        @if (c.note) {
          <!-- NOFIELD-OK: máy chủ từ chối cả lệnh — không gắn ô -->
          <div class="g-note g-note--error" role="alert"><mat-icon>error</mat-icon><span class="g-note__body">{{ c.note }}</span></div>
        }
        <section class="g-card g-fg pms-card-raised">
          <div class="g-cluster g-cluster--between pms-cluster-nowrap">
            <h3 class="g-h6 g-m-0 g-cluster"><span class="pms-card-dot" aria-hidden="true"><mat-icon>meeting_room</mat-icon></span><span>{{ 'reservation.move.newGroup' | translate }}</span></h3>
            <span class="g-cluster">
              @if (phase === 'ready' && !c.rooms.length) { <span class="g-text--sm g-text--warn">{{ 'reservation.move.noRooms' | translate }}</span> }
              <g-button class="pms-title-action" iconOnly type="text" color="neutral" size="sm" icon="refresh" [ariaLabel]="'reservation.dlg.refresh' | translate" [matTooltip]="'reservation.dlg.refresh' | translate" (click)="retry()" />
            </span>
          </div>
          @switch (phase) {
            @case ('loading') { <g-skeleton [rows]="3" height="40px" /> }
            @case ('error') { <g-error-state compact title="reservation.move.loadError" (retry)="retry()" /> }
            @default {
              <div class="g-form-row g-form-row--2">
                <ct-field type="select" [options]="options['roomId']" [dataSource]="choices" valueField="id" nameField="name" [isNumber]="true" [labelTooltip]="'reservation.move.roomTip' | translate" />
                @if (priceApplies) {
                  <ct-field type="select" [options]="options['priceMode']" [dataSource]="priceModes" valueField="id" nameField="name" [isNumber]="true" [labelTooltip]="'reservation.move.priceTip' | translate: { type: selected?.roomTypeName ?? '' }" />
                }
              </div>
              @if (notClean) {
                <div class="g-note g-note--warn" role="status"><mat-icon>cleaning_services</mat-icon><span class="g-note__body">{{ 'reservation.move.notClean' | translate: { room: selected?.code, state: ('reservation.housekeeping.' + selected?.housekeepingStatus | translate) } }}</span></div>
              }
              <div class="g-form-row g-form-row--1">
                <ct-field type="textarea" [options]="options['reason']" [rows]="2" [labelTooltip]="'reservation.dlg.reasonTip' | translate" />
              </div>
            }
          }
        </section>
      </form>
    </mat-dialog-content>
    <mat-dialog-actions align="end">
      <g-button type="text" color="neutral" shape="pill" icon="close" (click)="close()">{{ 'reservation.cancel' | translate }}</g-button>
      <g-button shape="pill" raised icon="swap_horiz" [disabled]="phase !== 'ready' || !c.rooms.length" (click)="confirm()">{{ confirmText }}</g-button>
    </mat-dialog-actions>
    <app-rsv-sample-bar [nav]="data.nav" />
  `,
})
export class RsvMoveBoxComponent extends RsvOpBase implements OnInit {
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  c!: MoveCase;
  form!: FormGroup;
  options: Record<string, ControlOptions> = {};
  choices: { id: number; name: string }[] = [];
  band: BandCell[] = [];
  priceModes: { id: number; name: string }[] = [];

  ngOnInit(): void {
    this.c = moveCase(this.data.state, this.data.room);
    this.form = this.fb.group({
      roomId: [this.c.pick, [Validators.required]],
      priceMode: [0],
      reason: [this.c.note ? 'Điều hoà phòng đang ở bị hỏng' : '', [Validators.required, notBlank, Validators.maxLength(500)]],
    });
    if (!this.c.rooms.length) this.form.disable();
    this.options = this.appCommon.getAllControlOptions(this.form, 'reservation.move.form');
    this.priceModes = [{ id: 0, name: this.t('reservation.sensitive.keepPrice') }, { id: 1, name: this.t('reservation.sensitive.recalcPrice') }];
    // Hộp đổi phòng có thể sang loại khác ⇒ lựa chọn kèm tên loại ở cuối (mã vẫn đứng đầu để gõ tìm).
    this.choices = this.c.rooms.map((r) => ({ id: r.roomId, name: `${roomOptionName(r, (s) => this.t(`reservation.housekeeping.${s}`), this.t('reservation.assign.connected'))} · ${r.roomTypeName}` }));
    const room = this.c.room;
    this.band = [this.roomCell(room, BOOKING_REF, 1.1), this.stayCell(room, 1.25), { label: this.t('reservation.dlg.fact.guest'), value: room.representativeGuestName ?? ORDERER, flex: 1 }];
  }

  get title(): string { return this.t('reservation.move.title', { room: this.c.room.roomCode ?? '' }); }
  get selected(): ReservationEmptyRoomDTO | null { return this.c.rooms.find((r) => r.roomId === this.form.get('roomId')!.value) ?? null; }
  get priceApplies(): boolean { return movePriceApplies(this.c.room.rentalType === 0, this.c.room.roomTypeId, this.selected); }
  get notClean(): boolean { const s = this.selected?.housekeepingStatus; return s !== undefined && s !== 2 && s !== 3; }
  get confirmText(): string { return this.selected ? this.t('reservation.move.okRoom', { room: this.selected.code }) : this.t('reservation.move.ok'); }

  async confirm(): Promise<void> {
    if (this.form.invalid) { this.form.markAllAsTouched(); void focusFirstInvalid(this.host.nativeElement); return; }
    const to = this.selected!;
    const recalc = this.priceApplies && this.form.get('priceMode')!.value === 1;
    const ok = await this.ask({
      title: this.t('reservation.move.confirmTitle', { from: this.c.room.roomCode ?? '', to: to.code }),
      message: this.t('reservation.move.confirmMessage') + (recalc ? ` ${this.t('reservation.move.confirmRecalc', { type: to.roomTypeName ?? '' })}` : ''),
      icon: 'swap_horiz', variant: 'primary', okLabel: this.t('reservation.move.ok'), cancelLabel: this.t('reservation.cancel'), focusOk: true,
    });
    if (ok) this.close();
  }
}
