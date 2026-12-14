// parts/count-lines.component.ts — BẢNG DÒNG ĐẾM của phiếu Nháp (chỉ Input / Output; F-12-04 M3 — dev duyệt 2026-12-14): một dòng một sản phẩm, ô Số đếm + Ghi chú tại chỗ, Enter xuống ô đếm kế tiếp.
// Ba cột tồn (lúc đếm · lúc ghi · lệch mới) CHỈ hiện khi trang có dòng máy chủ đã trả tồn (dòng «Tồn đã đổi») — đếm mù giữ nguyên.
import { ChangeDetectionStrategy, Component, ElementRef, EventEmitter, Input, OnChanges, Output, SimpleChanges, inject } from '@angular/core';
import { ControlOptions } from '@core/models/app.model';
import { formatMoneyVi } from '@core/utils/money.util';
import { SharedModule } from '@ui/shared.module';
import type { SimpleTableColumn } from '@ui/simple-table';
import { STOCK_COUNT_DECIMALS, STOCK_COUNT_LINE_RESULT, STOCK_COUNT_NOTE_MAX, StockCountLineDTO } from '../stock-count.model';
import { stockShown } from '../stock-count.util';

export interface CountNoteChange { line: StockCountLineDTO; value: string }

@Component({
  selector: 'app-stock-count-lines',
  templateUrl: './count-lines.component.html',
  styleUrl: './count-lines.component.scss',
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class StockCountLinesComponent implements OnChanges {
  @Input({ required: true }) lines: readonly StockCountLineDTO[] = [];
  /** Cấu hình ô Số đếm theo Id dòng (dòng không có ⇒ chỉ đọc). */
  @Input({ required: true }) countOptions: Record<number, ControlOptions> = {};
  @Input() notes: ReadonlyMap<number, string> = new Map();
  /** Dòng có sửa chưa lưu. */
  @Input() edited: ReadonlySet<number> = new Set();
  @Input() sttOffset = 0;
  @Input() emptyText = 'simpleTable.empty';

  @Output() noteChange = new EventEmitter<CountNoteChange>();
  @Output() remove = new EventEmitter<StockCountLineDTO>();

  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);

  readonly noteMax = STOCK_COUNT_NOTE_MAX;
  columns: SimpleTableColumn<StockCountLineDTO>[] = [];
  readonly trackBy = (_: number, row: StockCountLineDTO): number => row.id;
  readonly rowTone = (row: StockCountLineDTO): 'warn' | null => (row.result === STOCK_COUNT_LINE_RESULT.StockChanged ? 'warn' : null);

  /** Dựng lại cột khi đổi tập dòng: cột tồn chỉ hiện khi có dòng được xem tồn (đếm mù). */
  ngOnChanges(changes: SimpleChanges): void {
    if (!changes['lines']) return;
    const showStock = this.lines.some((l) => stockShown(l));
    const number = (key: string, label: string, value: (l: StockCountLineDTO) => number | null): SimpleTableColumn<StockCountLineDTO> =>
      ({ key, label, align: 'end', width: '104px', value, format: (v) => this.qty(v as number | null) });
    this.columns = [
      { key: 'stt', type: 'stt', width: '52px' },
      { key: 'product', label: 'stock-count.line.product', width: '220px', fill: true },
      { key: 'unitName', label: 'stock-count.line.unit', width: '64px' },
      ...(showStock ? [
        { ...number('expected', 'stock-count.line.expectedStock', (l) => (stockShown(l) ? l.expectedStock : null)), width: '156px' },
        number('atPosting', 'stock-count.line.stockAtPosting', (l) => (stockShown(l) ? l.stockAtPosting : null)),
      ] : []),
      { key: 'counted', label: 'stock-count.line.counted', align: 'end', width: '136px', headerTooltip: showStock ? undefined : 'stock-count.form.blindNote' },
      ...(showStock ? [number('newDiff', 'stock-count.line.newDifference', (l) => (stockShown(l) && l.countedQuantity !== null && l.stockAtPosting !== null ? l.countedQuantity - l.stockAtPosting : null))] : []),
      { key: 'note', label: 'stock-count.line.note', width: '260px' },
      { key: 'action', label: 'stock-count.line.action', align: 'center', width: '92px' },
    ];
  }

  /** Số lượng kiểu Việt; trống ⇒ «—». */
  qty(v: number | null | undefined): string { return v === null || v === undefined ? '—' : formatMoneyVi(v, { maxDecimals: STOCK_COUNT_DECIMALS }); }

  /** Enter ở ô Số đếm ⇒ con trỏ xuống ô Số đếm kế tiếp của trang. */
  focusNext(event: Event): void {
    event.preventDefault();
    const inputs = this.inputs();
    const next = inputs[inputs.indexOf(event.target as HTMLInputElement) + 1];
    next?.focus();
    next?.select();
  }

  /** Đưa con trỏ tới ô Số đếm của một dòng (bấm Ghi phiếu khi còn thiếu). */
  focusLine(lineId: number): void {
    const input = this.host.nativeElement.querySelector<HTMLInputElement>(`[data-count="${lineId}"] input`);
    input?.scrollIntoView({ block: 'center' });
    input?.focus();
  }

  /** Các ô Số đếm đang hiện, theo thứ tự dòng. */
  private inputs(): HTMLInputElement[] { return Array.from(this.host.nativeElement.querySelectorAll<HTMLInputElement>('[data-count] input')); }
}
