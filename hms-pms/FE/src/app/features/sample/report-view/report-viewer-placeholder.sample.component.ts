// report-viewer-placeholder.sample.component.ts — CHỖ GIỮ CHỖ cho trình xem báo cáo web DevExpress. KHÔNG chuyển sang màn thật (màn thật đặt trình xem vào đúng chỗ này).
// Không vẽ lại thanh công cụ của trình xem (lật trang, in, xuất tệp) — trình xem tự có.
import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { SharedModule } from '@ui/shared.module';

@Component({
  selector: 'app-report-viewer-placeholder-sample',
  standalone: true,
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './report-viewer-placeholder.sample.component.html',
  styleUrl: './report-viewer-placeholder.sample.component.scss',
})
export class ReportViewerPlaceholderSampleComponent {
  readonly title = input.required<string>();
  /** Điều kiện đã dùng, mỗi phần tử một dòng «nhãn: giá trị». */
  readonly conditions = input<readonly string[]>([]);

  readonly columns = [0, 1, 2, 3, 4];
  readonly rows = [0, 1, 2, 3, 4, 5, 6, 7, 8];
}
