// surcharge-block.component.ts — KHỐI «Phụ phí đến sớm / về muộn» (chỉ hiển thị: Input / Output, không gọi API). Dùng chung hộp Check-out và hộp hỏi thu sau Check-in (R-06-05-31, R-06-07-48).
import { ChangeDetectionStrategy, Component, EventEmitter, Input, Output } from '@angular/core';
import { SharedModule } from '@ui/shared.module';
import { GSkeletonComponent } from '@ui/states';
import { signedMoneyText } from '../reservation.list.util';

export type SurchargeView =
  | { kind: 'none' }
  /** `shown` = khung xương đã được hiện theo cổng chống nháy của hộp mẹ. */
  | { kind: 'loading'; shown: boolean }
  | { kind: 'amount'; amount: number; hours: number; grace: number; overMax: boolean; busy: boolean }
  /** `amount` null = đã ghi từ trước (ở Folio): không biết số tiền và trang đã ghi. */
  | { kind: 'posted'; amount: number | null }
  | { kind: 'noPrice'; message: string }
  | { kind: 'error' };

@Component({
  selector: 'app-surcharge-block',
  templateUrl: './surcharge-block.component.html',
  imports: [SharedModule, GSkeletonComponent],
  host: { class: 'g-stack' },
  changeDetection: ChangeDetectionStrategy.OnPush,
  standalone: true,
})
export class SurchargeBlockComponent {
  /** `in` = đến sớm, `out` = về muộn — chỉ đổi tên khoản phí. */
  @Input() direction: 'in' | 'out' = 'out';
  @Input() view: SurchargeView = { kind: 'none' };
  /** Hộp hỏi thu sau Check-in đặt nút ở chân hộp ⇒ khối không vẽ nút. */
  @Input() showAction = true;
  @Output() post = new EventEmitter<void>();
  @Output() retry = new EventEmitter<void>();

  /** Khoá tên khoản phí theo chiều đến sớm / về muộn. */
  get titleKey(): string { return this.direction === 'in' ? 'reservation.surcharge.titleIn' : 'reservation.surcharge.titleOut'; }

  /** Định dạng số tiền như cột số dư của hộp. */
  money(value: number): string { return signedMoneyText(value); }
}
