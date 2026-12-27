// reservation-code.component.ts — ô «Mã đặt phòng» DÙNG CHUNG (A-238, K4-5): có quyền xem đơn (Reservation/Detail) và dòng có Id đơn ⇒ liên kết mở hộp đơn; không thì chữ thường.
import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { SharedModule } from '@ui/shared.module';
import { injectPmsLinkHost } from './pms-link-host';
import { canOpenReservation, openReservation } from './pms-links';

@Component({
  selector: 'app-reservation-code',
  standalone: true,
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.Eager,
  template: `
    @if (openable) {
      <g-button type="text" size="sm" [ariaLabel]="('pmsLink.openOrder' | translate) + ' ' + code()" [matTooltip]="'pmsLink.openOrder' | translate" (click)="open($event)">{{ code() }}</g-button>
    } @else {
      <span>{{ code() || '—' }}</span>
    }
  `,
})
export class ReservationCodeComponent {
  readonly code = input<string | null | undefined>(null);
  readonly reservationId = input<number | null | undefined>(null);
  /** Hộp đơn vừa đóng / đổi ⇒ màn gốc nạp lại phần có thể đã đổi (giữ nội dung cũ). */
  readonly changed = output<void>();
  private readonly host = injectPmsLinkHost();

  /** Mã bấm được khi có mã, có Id đơn và vai trò xem được đơn. */
  get openable(): boolean { return !!this.code() && !!this.reservationId() && canOpenReservation(this.host); }

  /** Mở hộp Chi tiết đơn (không lan sự kiện lên dòng bảng); đơn đổi thì phát `changed`. */
  open(event: Event): void {
    event.stopPropagation();
    openReservation(this.host, this.reservationId()!, () => this.changed.emit());
  }
}
