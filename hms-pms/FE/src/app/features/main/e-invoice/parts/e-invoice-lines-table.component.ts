// parts/e-invoice-lines-table.component.ts — BẢNG DÒNG HOÁ ĐƠN dùng ở cả ba màn: M4 (xem trước, chỉ xem) · M5 (sửa tại chỗ Mô tả / Mã hàng / Đơn vị tính qua DÒNG MỞ RỘNG của dòng) · M10 (chỉ xem + cột «Loại thuế dòng gốc»).
// Presentational: dòng + trạng thái mở do hộp cha giữ (Input / Output). Tiền: căn phải, dấu nghìn, SỐ ÂM ĐỎ (dev 2026-12-10); số lượng không phải tiền. Dòng chiết khấu có nhãn «Chiết khấu»; dòng gộp hiện «Gộp từ n giao dịch» (nhãn chỉ đọc —
// GAP: chưa có API trả danh sách giao dịch nguồn của dòng nên chưa có «Bảng kê» mở ra danh sách). Ghép từ doc-v3: table/simple-table-row-detail (dòng mở rộng + ô nhập của dòng) · table/simple-table-custom (ô tuỳ biến).
import { ChangeDetectionStrategy, Component, inject, input, output } from '@angular/core';
import type { FormGroup } from '@angular/forms';
import { TranslateService } from '@ngx-translate/core';
import type { ControlOptions } from '@core/models/app.model';
import { SharedModule } from '@ui/shared.module';
import type { SimpleTableCellTone, SimpleTableColumn } from '@ui/simple-table';
import type { EInvoiceLineDTO } from '../e-invoice.model';

/** Dòng của bảng: DTO thật + (khi sửa được) form và bộ ô của chính dòng. */
export interface EInvoiceLineRow extends EInvoiceLineDTO {
  form?: FormGroup;
  options?: Record<string, ControlOptions>;
}

@Component({
  selector: 'app-e-invoice-lines-table',
  standalone: true,
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './e-invoice-lines-table.component.html',
  styleUrl: './e-invoice-lines-table.component.scss',
})
export class EInvoiceLinesTableComponent {
  private readonly translate = inject(TranslateService);
  readonly lines = input.required<readonly EInvoiceLineRow[]>();
  /** M5: cột tác vụ «Sửa» + dòng mở rộng có ô nhập. */
  readonly editable = input(false);
  /** M10: cột «Loại thuế dòng gốc» + cảnh báo cam khi khác dòng gốc. */
  readonly showOriginal = input(false);
  /** Dòng đang mở (theo `lineNo`). */
  readonly expanded = input<ReadonlySet<number>>(new Set());
  readonly toggle = output<number>();

  readonly trackLine = (_index: number, row: EInvoiceLineRow): number => row.lineNo;
  readonly isOpen = (row: EInvoiceLineRow): boolean => this.expanded().has(row.lineNo);
  /** Dòng có ô lỗi (đã chạm) ⇒ tô đỏ cả dòng; dòng giảm giá ⇒ tông info. Màu không là kênh duy nhất: nhãn «Chiết khấu» / câu lỗi dưới ô vẫn có chữ. */
  readonly rowTone = (row: EInvoiceLineRow): SimpleTableCellTone | null => (row.form && row.form.invalid && row.form.touched ? 'error' : null);

  /** Cột của bảng dòng — thêm «Thuế gốc» ở hộp điều chỉnh, cột nút sửa khi được sửa tại chỗ. */
  columns(): readonly SimpleTableColumn<EInvoiceLineRow>[] {
    const num = (key: string, width: string, decimals: number | { min: number; max: number }): SimpleTableColumn<EInvoiceLineRow> => ({ key, label: `e-invoice.${key}`, width, type: 'number', decimals });
    const cols: SimpleTableColumn<EInvoiceLineRow>[] = [
      { key: 'lineNo', label: 'e-invoice.lineNo', width: '3.5rem', muted: true, align: 'end' },
      // Mã hàng nằm DƯỚI Mô tả (dòng mờ) để Mô tả đủ rộng ở 1366 px — xem ui-design.md UI-09-01-18.
      { key: 'description', label: 'e-invoice.description' },
      { key: 'unit', label: 'e-invoice.colShort.unit', width: '4.5rem' },
      num('quantity', '5rem', { min: 0, max: 3 }),
      num('unitPrice', '6.5rem', { min: 0, max: 2 }),
      { key: 'amountBeforeTax', label: 'e-invoice.colShort.beforeTax', width: '7rem', type: 'number', decimals: 0 },
      { key: 'taxRateType', label: 'e-invoice.colShort.taxType', width: this.showOriginal() ? '5.5rem' : '6rem' },
    ];
    if (this.showOriginal()) cols.push({ key: 'originalTaxRateType', label: 'e-invoice.colShort.originalTax', width: '6.5rem' });
    cols.push(num('taxAmount', '6.5rem', 0));
    if (this.editable()) cols.push({ key: 'edit', label: 'e-invoice.actions', width: '3rem', align: 'center', hideLabel: true });
    return cols;
  }

  /** Nhãn ngắn của loại thuế suất (đầy đủ ở `title`). */
  taxShort(type: number | null | undefined): string { return type === null || type === undefined ? '—' : this.translate.instant(`e-invoice.taxShort.${type}`); }
  /** Nhãn đầy đủ của loại thuế suất (chú giải khi rê chuột). */
  taxFull(type: number | null | undefined): string { return type === null || type === undefined ? '' : this.translate.instant(`e-invoice.taxRateTypes.${type}`); }

  /** Giá trị đang hiện của ô sửa được: ưu tiên giá trị trong form (đã gõ), không thì DTO. */
  val(row: EInvoiceLineRow, key: 'description' | 'itemCode' | 'unit'): string {
    const v = row.form ? row.form.get(key)?.value : row[key];
    return (v ?? '') as string;
  }

  /** Dòng điều chỉnh có thuế suất khác dòng gốc (R-09-03-… cảnh báo cam). */
  differsFromOriginal(row: EInvoiceLineRow): boolean {
    return row.originalTaxRateType !== null && row.originalTaxRateType !== undefined && row.originalTaxRateType !== row.taxRateType;
  }
}
