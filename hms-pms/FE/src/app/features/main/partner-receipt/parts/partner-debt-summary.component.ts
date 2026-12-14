// parts/partner-debt-summary.component.ts — MỘT DÒNG đầu hộp công nợ (M2): số còn nợ + các nhóm tuổi nợ KHÁC 0 + dư chưa phân bổ (chỉ khi > 0). Thuần hiển thị.
import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { SharedModule } from '@ui/shared.module';
import { formatMoneyVi } from '@core/utils/money.util';
import type { PartnerDebtSummaryDTO } from '../partner-receipt.model';

@Component({
  selector: 'app-partner-debt-summary',
  standalone: true,
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './partner-debt-summary.component.html',
})
export class PartnerDebtSummaryComponent {
  readonly summary = input.required<PartnerDebtSummaryDTO>();

  /** Nhóm tuổi nợ khác 0; 61–90 tô cảnh báo, trên 90 tô lỗi (chữ nhãn vẫn nói rõ, màu không là kênh duy nhất). */
  readonly buckets = computed(() => {
    const s = this.summary();
    return [
      { key: 'age0To30', value: s.age0To30, tone: '' },
      { key: 'age31To60', value: s.age31To60, tone: '' },
      { key: 'age61To90', value: s.age61To90, tone: 'g-text--warn' },
      { key: 'ageOver90', value: s.ageOver90, tone: 'g-text--error' },
    ].filter((x) => x.value > 0);
  });

  /** Số tiền VND nguyên. */
  money(value: number | null | undefined): string { return formatMoneyVi(value ?? 0, { maxDecimals: 0 }); }
}
