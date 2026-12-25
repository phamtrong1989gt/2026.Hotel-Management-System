// report-content.component.ts — khối HIỂN THỊ: vùng nội dung báo cáo và các trạng thái. Trạng thái `loaded` chiếu nội dung của cha vào (màn thật: trình xem DevExpress).
import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { SharedModule } from '@ui/shared.module';
import { UI_STATES } from '@ui/states';

export type ReportContentState = 'ready' | 'loading' | 'loaded' | 'empty' | 'too-many' | 'fail';

@Component({
  selector: 'app-report-content',
  standalone: true,
  imports: [SharedModule, MatProgressBarModule, ...UI_STATES],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './report-content.component.html',
  styleUrl: './report-content.component.scss',
  host: { '[attr.aria-busy]': "state() === 'loading'" },
})
export class ReportContentComponent {
  readonly state = input.required<ReportContentState>();
  /** Giờ lấy số liệu của lần «Xem» gần nhất. */
  readonly runAt = input('');
  /** Điều kiện đã đổi sau lần «Xem» gần nhất. */
  readonly stale = input(false);

  readonly retry = output<void>();
}
