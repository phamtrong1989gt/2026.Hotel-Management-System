// parts/e-invoice-tax-table.component.ts — BẢNG «Tổng hợp thuế» (chỉ đọc): đúng MỘT dòng cho mỗi loại thuế suất có dòng (R-09-01-17). Tiền căn phải, dấu nghìn, số âm ĐỎ. Dùng ở M4 (trong «Xem trước dòng»), M5 (tab) và M10.
// Presentational (Input). Ghép từ doc-v3: table/simple-table-basic (bảng gọn) + ô tuỳ biến (simple-table-custom).
import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import { TranslateService } from '@ngx-translate/core';
import { SharedModule } from '@ui/shared.module';
import type { SimpleTableColumn } from '@ui/simple-table';
import type { EInvoiceTaxSummaryDTO } from '../../../main/e-invoice/e-invoice.model';

interface TaxRow extends EInvoiceTaxSummaryDTO { taxText: string; }

@Component({
  selector: 'app-e-invoice-tax-table',
  standalone: true,
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './e-invoice-tax-table.component.html',
})
export class EInvoiceTaxTableComponent {
  private readonly translate = inject(TranslateService);
  readonly summaries = input.required<readonly EInvoiceTaxSummaryDTO[]>();
  readonly rows = computed<readonly TaxRow[]>(() => this.summaries().map((s) => ({ ...s, taxText: this.translate.instant(`e-invoice.taxRateTypes.${s.taxRateType}`) })));
  /** Một dòng mỗi loại thuế suất ⇒ khoá dòng là loại thuế suất. */
  readonly trackTax = (_index: number, row: TaxRow): number => row.taxRateType;
  readonly columns: readonly SimpleTableColumn<TaxRow>[] = [
    { key: 'taxText', label: 'e-invoice.taxRateType' },
    { key: 'totalAmountBeforeTax', label: 'e-invoice.amountBeforeTax', width: '11rem', type: 'number', decimals: 0 },
    { key: 'totalTaxAmount', label: 'e-invoice.taxAmount', width: '11rem', type: 'number', decimals: 0 },
  ];
}
