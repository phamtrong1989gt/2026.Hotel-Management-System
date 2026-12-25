// report-edit-fields.component.ts — khối HIỂN THỊ: các ô của hộp «Sửa báo cáo» (tên, loại, thứ tự, trạng thái, mô tả). Không có ô đổi mã / bộ dữ liệu.
import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { FormGroup } from '@angular/forms';
import { ControlOptions } from '@core/models/app.model';
import { SharedModule } from '@ui/shared.module';
import type { ReportCategory } from '../../report-view/parts/report.model';

@Component({
  selector: 'app-report-edit-fields',
  standalone: true,
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './report-edit-fields.component.html',
})
export class ReportEditFieldsComponent {
  readonly form = input.required<FormGroup>();
  readonly options = input.required<Record<string, ControlOptions>>();
  readonly categories = input.required<readonly ReportCategory[]>();
}
