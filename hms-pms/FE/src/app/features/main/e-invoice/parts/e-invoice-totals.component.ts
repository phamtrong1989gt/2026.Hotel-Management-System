// parts/e-invoice-totals.component.ts — DẢI TỔNG TIỀN dùng ở ba màn: Trước thuế · Tiền thuế · Tổng tiền (+ «Bằng chữ» dưới dải khi có). Dựng bằng ô dải tóm tắt của lõi (`.g-band-items` > `.g-band-item`) — không tự dựng lớp ô.
// Số âm hiện ĐỎ + chữ giải thích (màu không là kênh duy nhất — R-09-01-14 dòng âm / R-09-03 tổng sau điều chỉnh âm). Presentational (Input). Ghép từ doc-v3: dialog-parts/dialog-parts-summary-band · money pipe.
import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { SharedModule } from '@ui/shared.module';

@Component({
  selector: 'app-e-invoice-totals',
  standalone: true,
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './e-invoice-totals.component.html',
  styleUrl: './e-invoice-totals.component.scss',
})
export class EInvoiceTotalsComponent {
  readonly beforeTax = input(0);
  readonly tax = input(0);
  readonly total = input(0);
  /** Số tiền bằng chữ (R-09-01-18); rỗng ⇒ không hiện dòng. */
  readonly words = input('');
  /** Nhãn của ô tổng (mặc định «Tổng tiền»). */
  readonly totalLabel = input('e-invoice.totalAmount');
}
