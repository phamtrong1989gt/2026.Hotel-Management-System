// parts/count-view-lines.component.ts — BẢNG DÒNG CHỈ ĐỌC của phiếu đã gửi (chỉ Input): cột đổi theo trạng thái — Chờ duyệt so với tồn HIỆN TẠI, Đã ghi so với tồn LÚC GHI, Từ chối so với tồn lúc đếm.
// Cột Kết quả: phiếu Đã ghi luôn có; trạng thái khác chỉ khi đã có dòng được xử lý hoặc có câu kết quả (Ghi / Duyệt dở dang — F-12-04, F-12-06 bước 6).
import { ChangeDetectionStrategy, Component, Input, OnChanges } from '@angular/core';
import { formatMoneyVi } from '@core/utils/money.util';
import { SharedModule } from '@ui/shared.module';
import type { SimpleTableColumn } from '@ui/simple-table';
import { STOCK_COUNT_DECIMALS, STOCK_COUNT_LINE_RESULT, STOCK_COUNT_LINE_RESULT_KEYS, STOCK_COUNT_STATUS, StockCountLineDTO } from '../stock-count.model';

@Component({
  selector: 'app-stock-count-view-lines',
  templateUrl: './count-view-lines.component.html',
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class StockCountViewLinesComponent implements OnChanges {
  @Input({ required: true }) lines: readonly StockCountLineDTO[] = [];
  @Input({ required: true }) status = 1;
  @Input() sttOffset = 0;
  /** Phiếu đã có dòng được xử lý (kể cả dòng ở trang khác). */
  @Input() processed = false;

  columns: SimpleTableColumn<StockCountLineDTO>[] = [];
  readonly trackBy = (_: number, row: StockCountLineDTO): number => row.id;
  readonly rowTone = (row: StockCountLineDTO): 'warn' | null => (row.stockDiffers ? 'warn' : null);

  /** Dựng cột theo trạng thái phiếu (Chờ duyệt · Đã ghi · Từ chối). */
  ngOnChanges(): void {
    const qty = (key: string, label: string, value: (l: StockCountLineDTO) => number | null, width = '88px'): SimpleTableColumn<StockCountLineDTO> =>
      ({ key, label, align: 'end', width, value, format: (v) => this.qty(v as number | null) });
    const counted = qty('counted', 'stock-count.line.counted', (l) => l.countedQuantity, '72px');
    const pending = this.status === STOCK_COUNT_STATUS.PendingApproval;
    const value: SimpleTableColumn<StockCountLineDTO> = { key: 'value', label: pending ? 'stock-count.line.currentDifferenceValue' : 'stock-count.line.differenceValue', align: 'end', width: '112px' };
    const posted = this.status === STOCK_COUNT_STATUS.Posted;
    const rejected = this.status === STOCK_COUNT_STATUS.Rejected;
    const hasMessage = this.lines.some((l) => !!l.resultMessage);
    const showResult = posted || this.processed || hasMessage || this.lines.some((l) => l.result !== STOCK_COUNT_LINE_RESULT.NotPosted);
    const result: SimpleTableColumn<StockCountLineDTO> = { key: 'result', label: 'stock-count.line.result', width: hasMessage ? '220px' : '112px' };
    this.columns = [
      { key: 'stt', type: 'stt', width: '48px' },
      { key: 'product', label: 'stock-count.line.product', width: '296px' },
      ...(posted ? [
        qty('atPosting', 'stock-count.line.stockAtPosting', (l) => l.stockAtPosting), counted, qty('diff', 'stock-count.line.postedDifference', (l) => l.difference, '92px'),
        value,
      ] : rejected ? [
        qty('expected', 'stock-count.line.expectedStock', (l) => l.expectedStock, '96px'), counted, qty('diff', 'stock-count.line.expectedDifference', (l) => l.expectedDifference, '96px'), value,
      ] : [
        qty('expected', 'stock-count.line.expectedStock', (l) => l.expectedStock, '96px'), { key: 'current', label: 'stock-count.line.currentStock', align: 'end' as const, width: '96px' }, counted,
        qty('diff', 'stock-count.line.currentDifference', (l) => l.currentDifference, '96px'), value,
      ]),
      ...(showResult ? [result] : []),
      // Ghi chú lấp phần rộng còn lại: người duyệt đọc câu này để hiểu vì sao lệch. Cột số chỉ rộng vừa tiêu đề để nhường chỗ.
      { key: 'note', label: 'stock-count.line.note', width: '140px', fill: true, ellipsis: true },
    ];
  }

  /** Số lượng kiểu Việt; trống ⇒ «—». */
  qty(v: number | null | undefined): string { return v === null || v === undefined ? '—' : formatMoneyVi(v, { maxDecimals: STOCK_COUNT_DECIMALS }); }

  /** Giá trị lệch của dòng: phiếu Chờ duyệt theo tồn hiện tại; Đã ghi theo lệch đã ghi, Từ chối theo tồn lúc bắt đầu đếm (máy chủ tính sẵn). */
  money(line: StockCountLineDTO): string {
    const v = this.status === STOCK_COUNT_STATUS.PendingApproval ? line.currentDifferenceValue : line.differenceValue;
    return v === null || v === undefined ? '—' : formatMoneyVi(v);
  }

  /** Khoá chữ của kết quả dòng. */
  resultKey(result: number): string { return `stock-count.resultName.${STOCK_COUNT_LINE_RESULT_KEYS[result] ?? 'notPosted'}`; }
}
