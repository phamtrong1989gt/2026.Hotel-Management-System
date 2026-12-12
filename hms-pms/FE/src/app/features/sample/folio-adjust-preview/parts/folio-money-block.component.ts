// parts/folio-money-block.component.ts — KHỐI TIỀN GỌN của giao dịch sắp ghi (máy chủ tính): giảm giá nói trước, rồi «Trước thuế + Phí + Thuế» và «Tổng» to. Dùng chung Thêm dịch vụ · Đền bù · Giảm giá
// (thay bảng 9 cột). Chỉ Input.
import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { SharedModule } from '@ui/shared.module';
import { folioMoney } from '../../../main/folio/folio.util';
import type { FolioAmountRow } from './folio-write.model';

@Component({
  selector: 'app-folio-money-block',
  standalone: true,
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './folio-money-block.component.html',
  styleUrl: './folio-money-block.component.scss',
})
export class FolioMoneyBlockComponent {
  readonly amount = input<FolioAmountRow | null>(null);
  /** Tiền trước giảm giá (chỉ để viết «X − giảm Y»). */
  readonly gross = input(0);

  money(value: number): string { return folioMoney(value); }
}
