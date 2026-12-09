// parts/rsv-undo-box.component.ts — HỘP «Hoàn tác» (Check-in F-06-10 · Check-out F-06-14 · Huỷ / NoShow F-06-15), dialog-md. Khung = màn thật `main/reservation/undo`; đổi: bảng ngữ cảnh → dải hai hàng × hai ô
// (Phòng · Trạng thái trước → sau / mốc + hạn · Ngày HT) · nút chính TÔ ĐỎ (yêu cầu «Hoàn tác = danger» của đợt này — màn thật đang xanh, câu hỏi Đ2-1 ở ui-design.md).
import { ChangeDetectionStrategy, Component, ElementRef, OnInit, inject } from '@angular/core';
import { FormGroup, Validators } from '@angular/forms';
import type { ControlOptions } from '@core/models/app.model';
import { notBlank } from '@core/utils/field-validators.util';
import { focusFirstInvalid } from '@ui/dialogs/dialog-save-flow/focus-first-invalid';
import { SharedModule } from '@ui/shared.module';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { BOOKING_REF, undoCase } from '../reservation-ops.sample-data';
import type { UndoCase } from '../reservation-ops.sample-data';
import { RsvOpBase } from './rsv-op.base';
import { RsvOpBandComponent } from './rsv-op-band.component';
import type { BandCell } from './rsv-op-band.component';
import { RsvSampleBarComponent } from './rsv-sample-bar.component';

@Component({
  selector: 'app-rsv-undo-box',
  standalone: true,
  imports: [SharedModule, GErrorStateComponent, GSkeletonComponent, RsvOpBandComponent, RsvSampleBarComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  template: `
    <g-dialog-header [data]="data" [title]="title" icon="undo" [close]="closeFn">
      <app-rsv-op-band summary-band [cells]="band" [perRow]="2" />
    </g-dialog-header>
    <mat-dialog-content>
      <form [formGroup]="form" class="body-modal g-w-100" autocomplete="off">
        @switch (phase) {
          @case ('loading') { <g-skeleton [rows]="4" height="36px" /> }
          @case ('error') { <g-error-state compact title="reservation.undo.loadError" (retry)="retry()" /> }
          @default {
            @if (c.pre.blockCode) {
              <!-- NOFIELD-OK: vướng của cả phòng-đơn (còn giao dịch / phí) — xử lý ở Folio -->
              <div class="g-note g-note--error" role="alert">
                <mat-icon>block</mat-icon>
                <div class="g-note__body">
                  <span>{{ c.pre.blockMessage }}</span>
                  <div class="g-cluster g-mt-2"><g-button type="outlined" size="sm" icon="open_in_new">{{ 'reservation.checkOut.openFolio' | translate }}</g-button></div>
                </div>
              </div>
            } @else {
              <div class="g-note g-note--warn" role="status"><mat-icon>warning</mat-icon><span class="g-note__body">{{ 'reservation.undo.consequence.' + c.pre.kind | translate: { minutes: c.pre.undoWithinMinutes } }}</span></div>
              @if (c.pre.warnings.length) {
                <div class="g-note g-note--warn" role="status">
                  <mat-icon>info</mat-icon>
                  <div class="g-note__body">
                    <span class="g-note__title">{{ 'reservation.dlg.attention' | translate: { n: c.pre.warnings.length } }}</span>
                    <ul class="g-meta-list g-meta-list--wrap g-m-0">
                      @for (w of c.pre.warnings; track w) { <li class="g-meta-list__row g-meta-list__row--warn"><mat-icon aria-hidden="true">chevron_right</mat-icon><span class="g-meta-list__value">{{ w }}</span></li> }
                    </ul>
                  </div>
                </div>
              }
              <div class="g-form-row g-form-row--1">
                <ct-field type="textarea" [options]="options['reason']" [rows]="2" [labelTooltip]="'reservation.dlg.reasonTip' | translate" />
              </div>
            }
          }
        }
      </form>
    </mat-dialog-content>
    <mat-dialog-actions align="end">
      <g-button type="text" color="neutral" shape="pill" icon="close" (click)="close()">{{ 'reservation.undo.dismiss' | translate }}</g-button>
      @if (!c.pre.blockCode) {
        <g-button shape="pill" raised color="danger" icon="undo" [disabled]="phase !== 'ready'" (click)="confirm()">{{ okText }}</g-button>
      } @else {
        <g-button shape="pill" raised icon="refresh" (click)="retry()">{{ 'reservation.reload' | translate }}</g-button>
      }
    </mat-dialog-actions>
    <app-rsv-sample-bar [nav]="data.nav" />
  `,
})
export class RsvUndoBoxComponent extends RsvOpBase implements OnInit {
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  c!: UndoCase;
  form!: FormGroup;
  options: Record<string, ControlOptions> = {};
  band: BandCell[] = [];

  ngOnInit(): void {
    this.c = undoCase(this.data.state, this.data.room);
    this.form = this.fb.group({ reason: ['', [Validators.required, notBlank, Validators.maxLength(500)]] });
    this.options = this.appCommon.getAllControlOptions(this.form, 'reservation.undo.form');
    this.options['reason'].label = 'reservation.undo.reason';
    const p = this.c.pre;
    // Hộp md hẹp: 4 ô xếp 2 hàng (không cắt chữ «Khách không đến → Đã đặt»); Ngày HT là một ô thay cho huy hiệu ở tiêu đề (tiêu đề dài không đủ chỗ cho huy hiệu).
    const state: BandCell = { label: this.t('reservation.undo.stateLabel'), value: this.t(this.c.noShow ? 'reservation.undo.transitionNoShow' : `reservation.undo.transition.${p.kind}`) };
    const third: BandCell = p.kind === 'UndoCheckIn'
      ? { label: this.t('reservation.checkOut.checkedInAt'), value: this.stamp(p.actualCheckInTime), sub: this.t('reservation.undo.until', { at: '13:35', n: 18 }) }
      : p.kind === 'UndoCheckOut'
        ? { label: this.t('reservation.undo.actualOut'), value: this.stamp(p.actualCheckOutTime) }
        : this.stayCell(this.c.room);
    const sys: BandCell = { label: this.t('reservation.dlg.fact.systemDate'), value: this.systemDay ?? '—' };
    this.band = [this.roomCell(this.c.room, BOOKING_REF), state, third, sys];
  }

  get code(): string { return this.c.pre.roomCode ?? this.t('reservation.dlg.unassigned'); }
  get title(): string { return this.t(this.c.noShow ? 'reservation.undo.titleNoShow' : `reservation.undo.title.${this.c.pre.kind}`, { room: this.code }); }
  get okText(): string { return this.t(this.c.noShow ? 'reservation.undo.okNoShow' : `reservation.undo.ok.${this.c.pre.kind}`); }

  confirm(): void {
    if (this.form.invalid) { this.form.markAllAsTouched(); void focusFirstInvalid(this.host.nativeElement); return; }
    this.close();
  }
}
