// channel-order-cell.component.ts — ô tuỳ biến của danh sách «Đơn từ Hotel Link»: trạng thái kèm lý do ngắn (câu đủ ở tooltip), Nhận – Trả một cột, tiền kèm mã ngoại tệ, mã đặt phòng bấm được theo quyền.
// Màn thật và bản mẫu dùng chung.
import { ChangeDetectionStrategy, Component, Input, output } from '@angular/core';
import { DatePipe } from '@angular/common';
import { SharedModule } from '@ui/shared.module';
import { ReservationCodeComponent } from '../../../shared/reservation-code.component';
import type { ChannelOrderDTO } from '../channel-order.model';
import { amountText, stayText } from '../channel-order.util';

@Component({
  selector: 'app-channel-order-cell',
  standalone: true,
  imports: [SharedModule, DatePipe, ReservationCodeComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @switch (col.key) {
      @case ('guestName') { <strong class="g-text--truncate coc__block" [attr.title]="row.guestName">{{ row.guestName || '—' }}</strong> }
      @case ('status') {
        <span class="coc__status">
          <g-cell [col]="col" [value]="row.status" [type]="col.cell_type" [element]="row"></g-cell>
          @if (row.reasonShort) { <span class="g-text--truncate" [attr.title]="row.reasonMessage">{{ row.reasonShort }}</span> }
        </span>
      }
      @case ('stayText') { <span>{{ stay }}</span> }
      @case ('roomsText') { <span class="g-text--truncate coc__block" [attr.title]="row.roomsText">{{ row.roomsText }}</span> }
      @case ('totalAmount') { <span class="g-text--error">{{ amount }}</span> }
      @case ('reservationCode') {
        @if (row.reservationCode) { <app-reservation-code [code]="row.reservationCode" [reservationId]="row.reservationId" (changed)="changed.emit()" /> }
      }
      @case ('receivedAt') { <span [attr.title]="row.receivedAt | date: 'dd/MM/yyyy HH:mm'">{{ row.receivedAt | date: 'dd/MM HH:mm' }}</span> }
      @default { <g-cell [col]="col" [value]="value" [type]="col.cell_type" [element]="row"></g-cell> }
    }
  `,
  styleUrl: './channel-order-cell.component.scss',
})
export class ChannelOrderCellComponent {
  @Input({ required: true }) col!: any;
  @Input({ required: true }) row!: ChannelOrderDTO;
  readonly changed = output<void>();

  /** Giá trị mặc định của ô theo cột. */
  get value(): unknown { return (this.row as unknown as Record<string, unknown>)[this.col.field ?? this.col.key]; }
  /** Chữ cột Nhận – Trả. */
  get stay(): string { return stayText(this.row.arrivalDate, this.row.departureDate); }
  /** Chữ cột Tổng tiền, kèm mã ngoại tệ. */
  get amount(): string { return amountText(this.row.totalAmount, this.row.currencyCode); }
}
