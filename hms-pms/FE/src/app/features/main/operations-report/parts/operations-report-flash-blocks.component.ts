// parts/operations-report-flash-blocks.component.ts — KHỐI SỐ của Báo cáo nhanh cuối ngày (F-15-07, UI-15-07-1…11) dùng CHUNG cho màn và bản in: dải trạng thái số liệu · Công suất ·
// ADR và RevPAR · Doanh thu (Tổng + ba phần «Trong đó» + ba số phụ) · Khách đến và đi · Top 5 dịch vụ. Ô số `g-stat-tiles` của lõi luôn vẽ đủ ô; null ⇒ «—» (mẫu 0 — R-15-07-12).
// KHÔNG CSS riêng, KHÔNG biểu đồ (DEV CHỐT 3 — UI/UX HOÃN, ui-debt.md).

import { ChangeDetectionStrategy, Component, Input, inject } from '@angular/core';
import { TranslateService } from '@ngx-translate/core';
import { SharedModule } from '@ui/shared.module';
import { formatNumberText, resolveNumberLocale } from '@core/utils/number-format.util';
import { OperationsReportDailyFlashDTO } from '../operations-report.model';
import { dataStateView, metricText } from '../operations-report.util';
import { topServiceColumns } from './operations-report-columns';

@Component({
  selector: 'app-operations-report-flash-blocks',
  standalone: true,
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './operations-report-flash-blocks.component.html',
})
export class OperationsReportFlashBlocksComponent {
  /** Báo cáo của một ngày kinh doanh. */
  @Input({ required: true }) data!: OperationsReportDailyFlashDTO;

  readonly topColumns = topServiceColumns();
  private readonly translate = inject(TranslateService);

  /** Chữ một số: null ⇒ «—»; `decimals` chữ số lẻ. */
  num(value: number | null | undefined, decimals = 0): string {
    const locale = resolveNumberLocale(this.translate.getCurrentLang());
    return metricText(value, (n) => formatNumberText(n, locale, { min: decimals, max: decimals }));
  }

  /** Số tiền kèm đơn vị «đ» (như Dashboard — review UX 2026-12-24 S2); null ⇒ «—» không kèm đơn vị. */
  money(value: number | null | undefined): string {
    return value == null ? this.num(value) : `${this.num(value)} ${this.translate.instant('operations-report.dashboard.unit.money')}`;
  }

  /** Khoá i18n + tông của dải trạng thái số liệu. */
  get state() { return dataStateView(this.data.dataState); }
}
