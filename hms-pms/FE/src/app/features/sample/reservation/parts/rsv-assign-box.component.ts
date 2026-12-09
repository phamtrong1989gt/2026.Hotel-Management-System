// parts/rsv-assign-box.component.ts — HỘP «Xếp phòng» (F-06-03, dialog-md). Khung = màn thật `main/reservation/assign`; đổi hình thức: bảng ngữ cảnh 4 dòng → dải một hàng ở đầu hộp · khối chọn phòng là thẻ.
import { ChangeDetectionStrategy, Component, OnInit } from '@angular/core';
import { FormGroup, Validators } from '@angular/forms';
import type { ControlOptions } from '@core/models/app.model';
import { SharedModule } from '@ui/shared.module';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { assignPickBlocked, roomOptionName } from '../../../main/reservation/reservation.dialog.util';
import { assignCase, BOOKING_REF, ORDERER } from '../reservation-ops.sample-data';
import type { AssignCase } from '../reservation-ops.sample-data';
import { RsvOpBase } from './rsv-op.base';
import { RsvOpBandComponent } from './rsv-op-band.component';
import type { BandCell } from './rsv-op-band.component';
import { RsvSampleBarComponent } from './rsv-sample-bar.component';

@Component({
  selector: 'app-rsv-assign-box',
  standalone: true,
  imports: [SharedModule, GErrorStateComponent, GSkeletonComponent, RsvOpBandComponent, RsvSampleBarComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  template: `
    <g-dialog-header [data]="data" [title]="title" icon="meeting_room" [close]="closeFn">
      @if (systemDay; as d) { <span class="g-badge" title-suffix [matTooltip]="'reservation.sysDateTip' | translate">{{ 'reservation.sysDate' | translate: { day: d } }}</span> }
      <app-rsv-op-band summary-band [cells]="band" />
    </g-dialog-header>
    <mat-dialog-content>
      <form [formGroup]="form" class="body-modal g-w-100 pms-cards-dense" autocomplete="off">
        @if (c.note) {
          <!-- NOFIELD-OK: máy chủ từ chối cả lệnh (phòng vừa bị đơn khác giữ) — không gắn ô -->
          <div class="g-note g-note--error" role="alert"><mat-icon>error</mat-icon><span class="g-note__body">{{ c.note }}</span></div>
        }
        <section class="g-card g-fg pms-card-raised">
          <div class="g-cluster g-cluster--between pms-cluster-nowrap">
            <h3 class="g-h6 g-m-0 g-cluster"><span class="pms-card-dot" aria-hidden="true"><mat-icon>meeting_room</mat-icon></span><span>{{ 'reservation.assign.group' | translate }}</span></h3>
            <span class="g-cluster">
              @if (phase === 'ready') { <span class="g-text--sm" [class.g-text--warn]="c.available < 0 || !c.rooms.length" [class.g-text--muted]="c.available >= 0 && c.rooms.length">{{ countText }}</span> }
              <g-button class="pms-title-action" iconOnly type="text" color="neutral" size="sm" icon="refresh" [ariaLabel]="'reservation.assign.refresh' | translate" [matTooltip]="'reservation.assign.refresh' | translate" (click)="retry()" />
            </span>
          </div>
          @switch (phase) {
            @case ('loading') { <g-skeleton [rows]="1" height="40px" /> }
            @case ('error') { <g-error-state compact title="reservation.assign.loadError" (retry)="retry()" /> }
            @default {
              <ct-field type="select" [options]="options['roomId']" [dataSource]="choices" valueField="id" nameField="name" [isNumber]="true" [labelTooltip]="'reservation.assign.roomTip' | translate" />
            }
          }
        </section>
      </form>
    </mat-dialog-content>
    <mat-dialog-actions align="end">
      <g-button type="text" color="neutral" shape="pill" icon="close" (click)="close()">{{ 'reservation.cancel' | translate }}</g-button>
      <g-button shape="pill" raised icon="check" [disabled]="phase !== 'ready' || blocked" (click)="close()">{{ confirmText }}</g-button>
    </mat-dialog-actions>
    <app-rsv-sample-bar [nav]="data.nav" />
  `,
})
export class RsvAssignBoxComponent extends RsvOpBase implements OnInit {
  c!: AssignCase;
  form!: FormGroup;
  options: Record<string, ControlOptions> = {};
  choices: { id: number; name: string }[] = [];
  band: BandCell[] = [];

  ngOnInit(): void {
    this.c = assignCase(this.data.state, this.data.room);
    this.form = this.fb.group({ roomId: [this.c.pick, Validators.required] });
    if (!this.c.rooms.length) this.form.get('roomId')!.disable();
    this.options = this.appCommon.getAllControlOptions(this.form, 'reservation.assign.form');
    this.choices = this.c.rooms.map((r) => ({ id: r.roomId, name: roomOptionName(r, (s) => this.t(`reservation.housekeeping.${s}`), this.t('reservation.assign.connected')) }));
    const r = this.c.room;
    this.band = [this.roomCell(r, `${BOOKING_REF} · ${r.representativeGuestName ?? ORDERER}`, 1.1), this.stayCell(r)];
  }

  /** Tiêu đề bỏ mã đơn (mã đơn đã ở dải ngữ cảnh) — hộp md 480px không đủ chỗ cho mã đơn + huy hiệu Ngày HT trên một dòng. */
  get title(): string { return this.t(this.c.reassign ? 'reservation.assign.titleReassignShort' : 'reservation.assign.titleShort'); }
  get pick(): number | null { return this.form.get('roomId')!.value; }
  get blocked(): boolean { return assignPickBlocked(this.pick, this.c.reassign ? this.c.room.roomId : null); }
  get countText(): string {
    if (this.c.available < 0) return this.t('reservation.assign.over', { n: -this.c.available });
    if (!this.c.rooms.length) return this.t('reservation.assign.noRooms');
    return `${this.t('reservation.assign.free', { n: this.c.rooms.length })} · ${this.t('reservation.assign.stock', { n: this.c.available })}`;
  }
  get confirmText(): string {
    const room = this.c.rooms.find((r) => r.roomId === this.pick);
    return room && !this.blocked ? this.t('reservation.assign.confirmRoom', { room: room.code }) : this.t('reservation.assign.confirm');
  }
}
