// parts/stock-receipt-lines.component.ts — BẢNG DÒNG của phiếu nhập kho (chỉ Input / Output; dev duyệt bản mẫu 2026-12-15): lập phiếu = ô «SL nhập» tại chỗ + «Tồn hiện tại» + «Sau nhập» + bỏ dòng; xem phiếu = chỉ đọc.
// Bảng nhập PHẢI truyền `trackBy` theo sản phẩm (g-simple-table mặc định theo số thứ tự ⇒ bỏ dòng / phân trang là ghi nhầm ô). Bảng có khung gọn `dense`, không vạch thừa ở chân.
// Ô «SL nhập» của mỗi dòng là một control nằm TRONG form của hộp (`options[productId].form`) nên «Nhập kho» mà còn ô sai thì lõi báo lỗi và nhảy tới ô đó.

import { ChangeDetectionStrategy, Component, EventEmitter, Input, OnChanges, Output, SimpleChanges } from '@angular/core';
import { ControlOptions } from '@core/models/app.model';
import { formatMoneyVi } from '@core/utils/money.util';
import { SharedModule } from '@ui/shared.module';
import type { SimpleTableColumn } from '@ui/simple-table';
import { STOCK_RECEIPT_DECIMALS } from '../stock-receipt.model';
import { ReceiptLineRow, stockAfter } from '../stock-receipt.util';

@Component({
  selector: 'app-stock-receipt-lines',
  standalone: true,
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.Eager,
  template: `
    <g-simple-table [columns]="columns" [rows]="lines" [trackBy]="trackBy" [rowTone]="rowTone" [emptyText]="emptyText" caption="stock-receipt.lines" dense fixed>
      <ng-template gSimpleCell="product" let-row>
        <div class="g-text--strong g-text--truncate" [attr.title]="row.productName + ' (' + row.productCode + ')'">{{ row.productName }} ({{ row.productCode }})</div>
      </ng-template>
      <ng-template gSimpleCell="quantity" let-row>
        @if (options?.[row.productId]; as option) {
          <div [attr.data-line]="row.productId" (keydown.enter)="$event.preventDefault(); done.emit()">
            <ct-money class="input-sm mb-0" [options]="option" [maxDecimals]="3" [allowNegative]="true" [currency]="''" />
          </div>
        } @else {
          {{ qty(row.quantity) }}
        }
      </ng-template>
      <ng-template gSimpleCell="after" let-row>
        <span [class.g-text--warn]="after(row) !== null && after(row)! < 0">{{ qty(after(row)) }}</span>
      </ng-template>
      <ng-template gSimpleCell="action" let-row>
        <g-button type="text" size="sm" color="neutral" shape="circle" iconOnly icon="delete_outline" [ariaLabel]="('stock-receipt.removeLine' | translate) + ' — ' + row.productName"
          [matTooltip]="'stock-receipt.removeLine' | translate" (click)="remove.emit(row)" />
      </ng-template>
    </g-simple-table>
  `,
})
export class StockReceiptLinesComponent implements OnChanges {
  @Input({ required: true }) lines: readonly ReceiptLineRow[] = [];
  /** Cấu hình ô «SL nhập» theo mã sản phẩm; vắng ⇒ chỉ đọc (hộp xem phiếu). */
  @Input() options: Record<number, ControlOptions> | null = null;
  /** Dòng vừa được cộng thêm số lượng (tô nền để mắt thấy). */
  @Input() highlight: number | null = null;
  @Input() emptyText = 'simpleTable.empty';

  @Output() remove = new EventEmitter<ReceiptLineRow>();
  /** Enter ở ô số lượng ⇒ nơi dùng đưa con trỏ về ô tìm sản phẩm. */
  @Output() done = new EventEmitter<void>();

  columns: SimpleTableColumn<ReceiptLineRow>[] = [];
  readonly trackBy = (_: number, row: ReceiptLineRow): number => row.productId;
  readonly rowTone = (row: ReceiptLineRow): 'warn' | null => (row.productId === this.highlight ? 'warn' : null);

  /** Dựng lại cột khi chuyển giữa bảng nhập (có `options`) và bảng chỉ đọc; đổi dòng thì giữ cột đã dựng. */
  ngOnChanges(changes: SimpleChanges): void {
    if (!changes['options'] && this.columns.length) return;
    const editable = !!this.options;
    this.columns = [
      { key: 'stt', type: 'stt', width: '52px' },
      { key: 'product', label: 'stock-receipt.product', width: '240px', fill: true },
      { key: 'unitName', label: 'stock-receipt.unit', width: '72px' },
      ...(editable ? [{ key: 'stock', label: 'stock-receipt.stockNow', align: 'end' as const, width: '96px', value: (l: ReceiptLineRow) => l.stock, format: (v: unknown) => this.qty(v as number) }] : []),
      { key: 'quantity', label: 'stock-receipt.quantity', align: 'end', width: editable ? '136px' : '112px' },
      ...(editable ? [{ key: 'after', label: 'stock-receipt.stockAfter', align: 'end' as const, width: '96px' }, { key: 'action', label: 'stock-receipt.action', align: 'center' as const, width: '92px' }] : []),
    ];
  }

  /** Số lượng / tồn kiểu Việt Nam, tối đa 3 chữ số lẻ; chưa có ⇒ «—». */
  qty(v: number | null | undefined): string { return v === null || v === undefined ? '—' : formatMoneyVi(v, { maxDecimals: STOCK_RECEIPT_DECIMALS }); }

  /** Tồn sau nhập của một dòng theo số đang gõ ở ô «SL nhập» (chưa hợp lệ ⇒ null). */
  after(row: ReceiptLineRow): number | null {
    const option = this.options?.[row.productId];
    const entered = option?.form?.get(option.key!)?.value ?? row.quantity;
    return stockAfter(row.stock, entered);
  }
}
