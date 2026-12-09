// parts/rsv-shorten-box.component.ts — popup «Rút ngày trả?» (dialog-md) mở lúc Lưu hộp Sửa phòng khi đang rút ngày. Đổi hình thức: bảng 3 dòng → dải ô ở đầu hộp (như các hộp đợt 2); chữ hậu quả + Lý do giữ nguyên.
import { ChangeDetectionStrategy, Component, OnInit } from '@angular/core';
import { FormGroup, Validators } from '@angular/forms';
import type { ControlOptions } from '@core/models/app.model';
import { SharedModule } from '@ui/shared.module';
import { ReservationContextBandComponent } from '../../../main/reservation/context-band/reservation-context-band.component';
import { bandCell } from '../../../main/reservation/reservation.band.util';
import type { BandCell } from '../../../main/reservation/reservation.band.util';
import { RESERVATION_REASON_MAX } from '../../../main/reservation/reservation.edit.model';
import { RsvOpBase } from './rsv-op.base';

export interface ShortenSample { room: string; ref: string; from: string; to: string; removed: string; n: number }

@Component({
  selector: 'app-rsv-shorten-box',
  standalone: true,
  imports: [SharedModule, ReservationContextBandComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  template: `
    <g-dialog-header [data]="data" [title]="'reservation.shorten.titleShort' | translate" icon="event_busy" [close]="closeFn">
      @if (systemDay; as d) { <span class="g-badge" title-suffix [matTooltip]="'reservation.dlg.sysDateTip' | translate">{{ 'reservation.sysDate' | translate: { day: d } }}</span> }
      <app-reservation-context-band summary-band [cells]="band" />
    </g-dialog-header>
    <mat-dialog-content>
      <form [formGroup]="form" class="body-modal g-w-100" autocomplete="off">
        <div class="g-note g-note--warn" role="status"><mat-icon>warning</mat-icon><span class="g-note__body">{{ 'reservation.shorten.consequence' | translate: info }}</span></div>
        <div class="g-form-row g-form-row--1">
          <ct-field data-field="reason" type="textarea" [options]="options['reason']" [rows]="3" [labelTooltip]="'reservation.reasonBlock.tip' | translate" />
        </div>
      </form>
    </mat-dialog-content>
    <mat-dialog-actions align="end">
      <g-button type="text" color="neutral" shape="pill" icon="close" (click)="close()">{{ 'reservation.cancel' | translate }}</g-button>
      <g-button color="danger" icon="event_busy" (click)="accept()">{{ 'reservation.shorten.ok' | translate }}</g-button>
    </mat-dialog-actions>
  `,
})
export class RsvShortenBoxComponent extends RsvOpBase implements OnInit {
  form!: FormGroup;
  options: Record<string, ControlOptions> = {};
  band: BandCell[] = [];
  info!: ShortenSample & Record<string, unknown>;

  ngOnInit(): void {
    this.info = this.data.shorten as ShortenSample & Record<string, unknown>;
    this.form = this.fb.group({ reason: ['', [Validators.required, Validators.maxLength(RESERVATION_REASON_MAX)]] });
    this.options = this.appCommon.getAllControlOptions(this.form, 'reservation.shorten.form');
    this.options['reason'].label = 'reservation.reasonBlock.label';
    // Hộp 480px: hai ô (không phải ba) để hai ngày đủ năm không bị cắt; phòng xuống dòng phụ.
    this.band = [
      bandCell(this.t('reservation.shorten.checkOut'), `${this.info.from} → ${this.info.to}`, { sub: this.t('reservation.label.room', { code: this.info.room }), flex: 1.4 }),
      bandCell(this.t('reservation.shorten.removed'), this.info.removed),
    ];
  }

  accept(): void {
    if (this.form.invalid) { this.form.markAllAsTouched(); return; }
    this.dialogRef.close(true);
  }
}
