// report-copy-fields.component.ts — khối HIỂN THỊ: các ô «Báo cáo mới» của hộp «Sao chép báo cáo» (mã, tên, loại, thứ tự, mô tả).
import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { FormGroup } from '@angular/forms';
import { ControlOptions } from '@core/models/app.model';
import { SharedModule } from '@ui/shared.module';
import type { ReportCategory } from '../../report-view/parts/report.model';

@Component({
  selector: 'app-report-copy-fields',
  standalone: true,
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './report-copy-fields.component.html',
})
export class ReportCopyFieldsComponent {
  readonly form = input.required<FormGroup>();
  readonly options = input.required<Record<string, ControlOptions>>();
  readonly categories = input.required<readonly ReportCategory[]>();
}
