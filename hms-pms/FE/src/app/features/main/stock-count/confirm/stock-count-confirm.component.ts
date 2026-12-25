// confirm/stock-count-confirm.component.ts — hộp «Xác nhận tồn mới và ghi lại» (R-12-04-34; dev chốt review UX 2026-12-24 D5b, đóng nợ UI-39-3): các dòng Tồn đã đổi hiện thành
// BẢNG NHỎ `g-simple-table dense` (Sản phẩm · Tồn lúc đếm · Tồn lúc ghi · Số đếm · Lệch mới; số căn phải, `trackBy` theo Id dòng) thay cho mỗi dòng một câu dài bốn số trong hộp xác nhận của lõi.
// Hậu quả (g-note) đứng đầu → đối tượng (bảng) → «Huỷ» + «Xác nhận và ghi lại» (focus nút chính như hộp cũ: `focusOk`). Chỉ HIỆN: đóng bằng `true` khi xác nhận, `false` khi huỷ; việc ghi do màn gọi làm.
import { ChangeDetectionStrategy, Component, Inject } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { formatMoneyVi } from '@core/utils/money.util';
import { SharedModule } from '@ui/shared.module';
import type { SimpleTableColumn } from '@ui/simple-table';
import { STOCK_COUNT_DECIMALS } from '../stock-count.model';
import { StockCountConfirmRow } from '../stock-count.util';

export interface StockCountConfirmData {
  rows: readonly StockCountConfirmRow[];
}

@Component({
  selector: 'app-stock-count-confirm',
  templateUrl: './stock-count-confirm.component.html',
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class StockCountConfirmComponent {
  readonly rows: readonly StockCountConfirmRow[];
  readonly trackBy = (_: number, row: StockCountConfirmRow): number => row.id;

  /** Số kiểu Việt Nam, tối đa 3 lẻ; chưa có ⇒ «—». */
  private readonly qty = (v: unknown): string => (typeof v === 'number' ? formatMoneyVi(v, { maxDecimals: STOCK_COUNT_DECIMALS }) : '—');

  readonly columns: SimpleTableColumn<StockCountConfirmRow>[] = [
    { key: 'productName', label: 'stock-count.confirm.col.product', width: '240px', ellipsis: true },
    { key: 'expected', label: 'stock-count.confirm.col.expected', align: 'end', width: '120px', format: this.qty },
    { key: 'atPosting', label: 'stock-count.confirm.col.atPosting', align: 'end', width: '120px', format: this.qty },
    { key: 'counted', label: 'stock-count.confirm.col.counted', align: 'end', width: '100px', format: this.qty },
    { key: 'diff', label: 'stock-count.confirm.col.diff', align: 'end', width: '100px', format: this.qty },
  ];

  /** Hộp «Xác nhận tồn mới và ghi lại»: nhận các dòng tồn đã đổi từ nơi mở (`data.rows`) để vẽ bảng. Tham số: `dialogRef` đóng hộp với true / false; `data` dữ liệu hộp. */
  constructor(private readonly dialogRef: MatDialogRef<StockCountConfirmComponent, boolean>, @Inject(MAT_DIALOG_DATA) public readonly data: StockCountConfirmData) {
    this.rows = data.rows;
  }

  /** «Xác nhận và ghi lại». */
  confirm(): void { this.dialogRef.close(true); }

  /** «Huỷ» / nút đóng ở đầu hộp. */
  cancel(): void { this.dialogRef.close(false); }
}
