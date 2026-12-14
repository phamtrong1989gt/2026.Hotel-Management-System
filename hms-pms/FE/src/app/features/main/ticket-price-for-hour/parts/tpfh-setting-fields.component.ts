// parts/tpfh-setting-fields.component.ts — hai ô của hộp «Cách tính giờ» (thay chữ «Cách chọn mốc»): chọn mốc cao hơn / thấp hơn kèm ví dụ, và số giờ vượt mốc cuối thì tính giá ngày.
// KHỐI HIỂN THỊ: form + dữ liệu do hộp truyền.
import { ChangeDetectionStrategy, Component, OnInit, inject, input } from '@angular/core';
import type { FormGroup } from '@angular/forms';
import { TranslateService } from '@ngx-translate/core';
import { ControlOptions } from '@core/models/app.model';
import { SharedModule } from '@ui/shared.module';
import { HOUR_MODE_LARGEST, HOUR_MODE_SMALLEST } from '../ticket-price-for-hour.model';

@Component({
  selector: 'app-tpfh-setting-fields',
  standalone: true,
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './tpfh-setting-fields.component.html',
})
export class TpfhSettingFieldsComponent implements OnInit {
  private readonly translate = inject(TranslateService);

  /** Form có hai control `hourTierMode`, `hourToDayAfterHours`. */
  readonly form = input.required<FormGroup>();

  modeOptions!: ControlOptions;
  toDayOptions!: ControlOptions;
  modes: { id: number; name: string }[] = [];

  /** Gắn hai ô vào form của hộp và dựng hai lựa chọn «mốc cao hơn / thấp hơn». */
  ngOnInit(): void {
    this.modeOptions = new ControlOptions({ form: this.form(), key: 'hourTierMode', label: 'ticket-price-for-hour.board.setting.mode' });
    this.toDayOptions = new ControlOptions({ form: this.form(), key: 'hourToDayAfterHours', label: 'ticket-price-for-hour.board.setting.toDay' });
    this.modes = [
      { id: HOUR_MODE_SMALLEST, name: this.translate.instant('ticket-price-for-hour.board.setting.higher') },
      { id: HOUR_MODE_LARGEST, name: this.translate.instant('ticket-price-for-hour.board.setting.lower') },
    ];
  }

  /** Câu ví dụ theo lựa chọn đang đánh dấu: hai mốc 1 giờ và 3 giờ, khách ở 2 giờ. */
  get exampleKey(): string {
    return this.form().get('hourTierMode')?.value === HOUR_MODE_LARGEST ? 'ticket-price-for-hour.board.setting.exampleLower' : 'ticket-price-for-hour.board.setting.exampleHigher';
  }
}
