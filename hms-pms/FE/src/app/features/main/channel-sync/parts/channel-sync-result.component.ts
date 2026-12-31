// parts/channel-sync-result.component.ts — KẾT QUẢ một lượt đẩy: dòng tổng (bỏ mục bằng 0), nút đóng và các ô bị từ chối / chưa gửi gom theo câu, bấm ngày thì tới ô (F-16-05).
// KHỐI HIỂN THỊ THUẦN: bản mẫu và màn thật dùng chung.
import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { SharedModule } from '@ui/shared.module';
import { dayMonth, summaryParts } from '../channel-sync.util';
import type { FailureLine, PushSummary } from '../channel-sync.util';

@Component({
  selector: 'app-channel-sync-result',
  standalone: true,
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="g-note" [class.g-note--warn]="summary().partial" [class.g-note--info]="!summary().partial" role="status">
      <mat-icon aria-hidden="true">{{ summary().partial ? 'warning' : 'science' }}</mat-icon>
      <div class="g-note__body g-flex-1">
        <div class="csr__summary">
          @for (part of parts(); track part.key) {<span>{{ 'channel-sync.' + part.key | translate: part }}</span>@if (!$last) {<span>&ngsp;·&ngsp;</span>}}
        </div>
        @for (line of lines(); track $index) {
          <div>
            <span class="g-text--strong">{{ line.roomTypeName }} ·</span>&ngsp;@for (date of line.dates; track date) {<button type="button" class="csr__date" (click)="pick.emit({ roomTypeId: line.roomTypeId, date })">{{ day(date) }}</button>@if (!$last) {<span>,&ngsp;</span>}}<span>: {{ line.message || ('channel-sync.cellState.' + line.state | translate) }}</span>
          </div>
        }
        @if (more()) { <div>{{ 'channel-sync.moreCells' | translate: { n: more() } }}</div> }
      </div>
      <g-button type="text" color="neutral" size="sm" icon="close" [iconOnly]="true" buttonType="button" [ariaLabel]="'channel-sync.close' | translate" (click)="dismiss.emit()" />
    </div>
  `,
  styleUrl: './channel-sync-result.component.scss',
})
export class ChannelSyncResultComponent {
  readonly summary = input.required<PushSummary>();
  readonly lines = input<readonly FailureLine[]>([]);
  readonly more = input(0);
  readonly pick = output<{ roomTypeId: number; date: string }>();
  readonly dismiss = output<void>();
  readonly parts = computed(() => summaryParts(this.summary()));
  readonly day = dayMonth;
}
