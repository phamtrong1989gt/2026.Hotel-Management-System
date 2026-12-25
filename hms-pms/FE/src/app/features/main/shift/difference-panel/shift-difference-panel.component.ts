// difference-panel/shift-difference-panel.component.ts — khối CHỈ ĐỌC hiện kết quả «Xem chênh lệch» (sáu số + bảng theo phương thức + sửa sổ; R-10-02-8 / 20): dùng chung M4 (chủ ca) và M13 (quản lý).
// Đếm mù: khối này CHỈ được dựng khi có kết quả của lệnh Xem; ẩn lại khi «Đếm lại» (nơi dùng đặt `result = null`).
import { ChangeDetectionStrategy, Component, Input } from '@angular/core';
import { TranslateService } from '@ngx-translate/core';
import { SharedModule } from '@ui/shared.module';
import type { CtInfoOption } from '@ui/forms/ct-info/ct-info.model';
import type { SimpleTableColumn } from '@ui/simple-table';
import { formatMoneyVi } from '@core/utils/money.util';
import { ShiftDifferenceResultDTO } from '../shift.model';
import { trackReportRow } from '../shift.util';

@Component({
  selector: 'app-shift-difference-panel',
  templateUrl: './shift-difference-panel.component.html',
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class ShiftDifferencePanelComponent {
  @Input() result: ShiftDifferenceResultDTO | null = null;

  readonly methodColumns: SimpleTableColumn[] = [
    { key: 'serviceName', label: 'shift.method.name', type: 'text' },
    { key: 'cashText', label: 'shift.method.cash', type: 'text' },
    { key: 'receiptCount', label: 'shift.method.receiptCount', type: 'number', decimals: { min: 0, max: 0 } },
    { key: 'receiptTotal', label: 'shift.method.receiptTotal', type: 'number', decimals: { min: 0, max: 0 } },
    { key: 'paymentCount', label: 'shift.method.paymentCount', type: 'number', decimals: { min: 0, max: 0 } },
    { key: 'paymentTotal', label: 'shift.method.paymentTotal', type: 'number', decimals: { min: 0, max: 0 } },
    { key: 'net', label: 'shift.method.net', type: 'number', decimals: { min: 0, max: 0 } },
  ];

  readonly settleColumns: SimpleTableColumn[] = [
    { key: 'serviceName', label: 'shift.method.name', type: 'text' },
    { key: 'total', label: 'shift.settle.total', type: 'number', decimals: { min: 0, max: 0 } },
  ];

  /** Khoá theo dõi dòng của hai bảng (S4: bảng trong hộp có `[trackBy]`). */
  readonly trackRow = trackReportRow;

  constructor(private readonly translate: TranslateService) {}

  /** Các hàng ct-info của sáu số kỳ vọng và số đếm. */
  get numbers(): CtInfoOption[] {
    const r = this.result;
    if (!r) return [];
    const money = (n: number) => formatMoneyVi(n, { maxDecimals: 0 });
    const row = (key: string, value: number, extra: Partial<CtInfoOption> = {}): CtInfoOption =>
      ({ label: this.translate.instant(`shift.diff.${key}`), isTranslate: false, value: money(value), ...extra });
    return [
      row('openingCash', r.openingCash),
      row('totalCashIn', r.totalCashIn),
      row('totalCashOut', r.totalCashOut),
      row('totalDrop', r.totalDrop),
      row('totalPayout', r.totalPayout),
      row('expectedCash', r.expectedCash, { valueClass: 'g-text--strong' }),
      row('countedCash', r.countedCash),
      row('difference', r.difference, { valueClass: r.difference === 0 ? 'g-text--strong' : 'g-text--strong g-text--danger' }),
    ];
  }

  /** Các dòng bảng «theo phương thức thanh toán» kèm nhãn Có / Không của cột Tiền mặt. */
  get methods(): (ShiftDifferenceResultDTO['methods'][number] & { cashText: string })[] {
    return (this.result?.methods ?? []).map((m) => ({ ...m, cashText: this.translate.instant(m.isCash ? 'shift.yes' : 'shift.no') }));
  }
}
