// report-param-fields.component.ts — khối HIỂN THỊ: vẽ các ô từ danh sách tham số (control lõi theo kiểu). Chỉ input / không gọi API.
import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import { FormGroup } from '@angular/forms';
import { TranslateService } from '@ngx-translate/core';
import { ControlOptions } from '@core/models/app.model';
import { SharedModule } from '@ui/shared.module';
import { PRESET_FLAG, type ReportParamMode } from './report-param-form';
import type { ReportParam } from './report.model';

@Component({
  selector: 'app-report-param-fields',
  standalone: true,
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './report-param-fields.component.html',
  styleUrl: './report-param-fields.component.scss',
})
export class ReportParamFieldsComponent {
  private readonly translate = inject(TranslateService);

  readonly params = input.required<readonly ReportParam[]>();
  readonly form = input.required<FormGroup>();
  readonly mode = input<ReportParamMode>('filter');

  /** Đang là thanh điều kiện ngoài hộp (không phải phần đặt sẵn trong hộp). */
  readonly bar = computed(() => this.mode() === 'filter');
  /** Ô ngoài hộp = 32px (U12); ô trong hộp = cỡ mặc định. */
  readonly size = computed<'sm' | 'md'>(() => (this.bar() ? 'sm' : 'md'));

  readonly items = computed(() => this.params().map((param) => ({
    param,
    options: new ControlOptions({ form: this.form(), key: param.name, label: param.label, required: this.bar() && param.required && param.type !== 'checkbox' }),
  })));

  readonly flagChoices = computed(() => [
    { id: PRESET_FLAG.viewer, name: this.translate.instant('report-view.param.viewerChooses') as string },
    { id: PRESET_FLAG.yes, name: this.translate.instant('report-view.param.yes') as string },
    { id: PRESET_FLAG.no, name: this.translate.instant('report-view.param.no') as string },
  ]);
}
