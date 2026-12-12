// parts/shift-open-block.component.ts — khối «Mở ca» khi chưa có ca (F-10-01 M2): số bàn giao · tiền đầu ca · lý do (chỉ khi khác số bàn giao) · ca (chỉ khi có danh mục) · ghi chú (bấm mới hiện) · «Mở ca».
// Bị chặn (đã có ca chưa đóng / két chung): ghi chú vàng + nút khoá + lối sang «Tất cả ca» để đóng ca đó. Thuần Input / Output.
import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormGroup } from '@angular/forms';
import { SharedModule } from '@ui/shared.module';
import type { ControlOptions } from '@core/models/app.model';
import { formatMoneyVi } from '@core/utils/money.util';
import type { ShiftOpenContextDTO } from '../shift.model';
import { openingReasonRequired } from '../shift.util';

@Component({
  selector: 'app-shift-open-block',
  standalone: true,
  imports: [SharedModule, DatePipe],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './shift-open-block.component.html',
})
export class ShiftOpenBlockComponent {
  readonly form = input.required<FormGroup>();
  readonly options = input.required<Record<string, ControlOptions>>();
  readonly context = input.required<ShiftOpenContextDTO>();
  readonly blocked = input(false);
  readonly noteOpen = input(false);
  /** Quyền Shift/Open. */
  readonly canOpen = input(true);

  readonly open = output<void>();
  readonly useSuggested = output<void>();
  readonly viewUnclosed = output<void>();
  readonly addNote = output<void>();

  /** Ô lý do hiện khi tiền nhập khác số bàn giao (R-10-01-12). */
  get reasonShown(): boolean {
    return openingReasonRequired(this.form().get('openingCash')?.value, this.context().suggestedOpeningCash);
  }

  /** Định dạng số tiền VND nguyên; trống ⇒ dấu gạch. */
  money(value: number | null | undefined): string { return value === null || value === undefined ? '—' : formatMoneyVi(value, { maxDecimals: 0 }); }
}
