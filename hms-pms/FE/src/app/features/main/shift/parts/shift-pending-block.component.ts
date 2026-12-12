// parts/shift-pending-block.component.ts — khối «Đóng ca» khi ca ĐANG CHỜ DUYỆT (F-10-02 M4, F-10-03): nội dung yêu cầu của chính mình + «Rút yêu cầu đóng ca» (lý do bắt buộc, K28).
// ĐẾM MÙ: KHÔNG hiện số kỳ vọng / chênh lệch (đúng api.yaml GetCurrent + A-108). Thuần Input / Output.
import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { DatePipe } from '@angular/common';
import { SharedModule } from '@ui/shared.module';
import { formatMoneyVi } from '@core/utils/money.util';
import type { ShiftCurrentDTO } from '../shift.model';
import { systemAt } from '../shift.util';

@Component({
  selector: 'app-shift-pending-block',
  standalone: true,
  imports: [SharedModule, DatePipe],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './shift-pending-block.component.html',
})
export class ShiftPendingBlockComponent {
  readonly current = input.required<ShiftCurrentDTO>();
  /** Quyền Shift/WithdrawClose. */
  readonly canWithdraw = input(true);
  readonly withdraw = output<void>();

  /** «Ngày hệ thống + giờ trong ngày» của một mốc (ngày hệ thống trống ⇒ giờ thật). */
  readonly at = systemAt;

  /** Định dạng số tiền VND nguyên; trống ⇒ dấu gạch. */
  money(value: number | null | undefined): string { return value === null || value === undefined ? '—' : formatMoneyVi(value, { maxDecimals: 0 }); }
}
