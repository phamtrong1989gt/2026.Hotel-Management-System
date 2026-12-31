// channel-order-notice.component.ts — tình trạng nhận đơn: dải báo (đang tắt · chưa cấu hình · Chạy thử · lần kéo gần nhất lỗi) và dòng «Nhận gần nhất» trên thanh công cụ. Màn thật và bản mẫu dùng chung.
import { ChangeDetectionStrategy, Component, Input } from '@angular/core';
import { DatePipe } from '@angular/common';
import { SharedModule } from '@ui/shared.module';
import type { ChannelOrderStatusDTO } from '../channel-order.model';
import { noticeOf } from '../channel-order.util';

@Component({
  selector: 'app-channel-order-notice',
  standalone: true,
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @if (notice; as key) {
      <div class="g-note g-note--warn" role="note">
        <mat-icon aria-hidden="true">{{ key === 'test' ? 'science' : 'warning' }}</mat-icon>
        <div class="g-note__body"><span>{{ 'channel-order.notice.' + key | translate }} {{ key === 'pullFailed' ? status?.lastPullMessage : '' }}</span></div>
      </div>
    }
  `,
})
export class ChannelOrderNoticeComponent {
  @Input() status: ChannelOrderStatusDTO | null = null;
  /** Loại dải báo cần hiện. */
  get notice() { return noticeOf(this.status); }
}

@Component({
  selector: 'app-channel-order-last-pull',
  standalone: true,
  imports: [SharedModule, DatePipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <span class="g-text--sm g-text--muted" role="status">
      <mat-icon class="g-icon-baseline" aria-hidden="true">{{ pulling || status?.pulling ? 'sync' : 'schedule' }}</mat-icon>
      @if (pulling || status?.pulling) { {{ 'channel-order.pulling' | translate }} }
      @else if (status?.lastPullAt) { {{ 'channel-order.lastPull' | translate: { at: status?.lastPullAt | date: 'dd/MM HH:mm' } }} }
      @else if (status) { {{ 'channel-order.neverPulled' | translate }} }
    </span>
  `,
})
export class ChannelOrderLastPullComponent {
  @Input() status: ChannelOrderStatusDTO | null = null;
  @Input() pulling = false;
}
