// report-sample-bar.component.ts — CHỈ CỦA BẢN MẪU (không chuyển sang màn thật): nhãn «Bản mẫu» + trình đơn đổi ca, đặt trong đầu màn. Dùng chung cho hai màn báo cáo.
import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { SharedModule } from '@ui/shared.module';

@Component({
  selector: 'app-report-sample-bar',
  standalone: true,
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './report-sample-bar.component.html',
})
export class ReportSampleBarComponent {
  readonly cases = input.required<readonly string[]>();
  readonly current = input.required<string>();
  /** Tiền tố khoá i18n của tên ca, vd `report-view.sample.case`. */
  readonly prefix = input.required<string>();

  readonly pick = output<string>();
}
