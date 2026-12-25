// parts/revenue-report-night-audit-blocks.component.ts — TÁM KHỐI của báo cáo Night Audit (F-15-08 M1, thẻ 1…8; UI-15-08-8): đầu báo cáo · (a) tóm tắt công suất · (b) doanh thu theo loại dịch vụ ·
// (c) thanh toán + Thu công nợ đối tác · (d) theo ca · (e)(f) công nợ và tiền cọc · (g) kết quả kiểm khi đóng ngày · (h) niêm phong. Dùng CHUNG cho màn (M7) và bản in (thứ tự thẻ = thứ tự bản In).
// Mỗi khối là `section.g-card.g-card--titled` của lõi; ô số `g-stat-tile` LUÔN đủ ô (UL18), ô không tính được ⇒ «—» (R-15-08-11). KHÔNG nút chạy lại kiểm. KHÔNG CSS riêng (UI/UX HOÃN).

import { ChangeDetectionStrategy, Component, Input, inject } from '@angular/core';
import { TranslateService } from '@ngx-translate/core';
import { SharedModule } from '@ui/shared.module';
import { formatNumberText, resolveNumberLocale } from '@core/utils/number-format.util';
import type { CtInfoOption } from '@ui/forms/ct-info/ct-info.model';
import { RevenueReportNightAuditDTO } from '../revenue-report.model';
import { metricText } from '../revenue-report.util';
import {
  RevenueReportColumnText, nightAuditCheckColumns, nightAuditPaymentColumns, nightAuditSealColumns, nightAuditServiceColumns, nightAuditShiftColumns,
} from './revenue-report-columns';

@Component({
  selector: 'app-revenue-report-night-audit-blocks',
  standalone: true,
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './revenue-report-night-audit-blocks.component.html',
})
export class RevenueReportNightAuditBlocksComponent {
  /** Báo cáo của ngày đã chọn. */
  @Input({ required: true }) data!: RevenueReportNightAuditDTO;

  private readonly translate = inject(TranslateService);

  /** Chữ của cột chữ (đã dịch). */
  private get text(): RevenueReportColumnText {
    const t = (k: string) => this.translate.instant(`revenue-report.${k}`);
    return { provisional: t('provisional'), yes: t('yes'), no: t('no'), noShift: t('noShift'), shift: t('shiftOf'), matched: t('matched'), mismatched: t('mismatched') };
  }

  readonly serviceColumns = nightAuditServiceColumns();
  readonly checkColumns = nightAuditCheckColumns();
  /** Cột khối (c) Thanh toán. */
  get paymentColumns() { return nightAuditPaymentColumns(this.text); }
  /** Cột khối (d) theo ca. */
  get shiftColumns() { return nightAuditShiftColumns(this.text); }
  /** Cột khối (h) niêm phong. */
  get sealColumns() { return nightAuditSealColumns(this.text); }

  /** Chữ một số: null ⇒ «—». */
  num(value: number | null | undefined, decimals = 0): string {
    const locale = resolveNumberLocale(this.translate.getCurrentLang());
    return metricText(value, (n) => formatNumberText(n, locale, { min: decimals, max: decimals }));
  }

  /** Số tiền kèm đơn vị «đ» (review UX 2026-12-24 S2); null ⇒ «—» không kèm đơn vị. */
  money(value: number | null | undefined): string {
    return value == null ? this.num(value) : `${this.num(value)} ${this.translate.instant('revenue-report.unit.money')}`;
  }

  /** Thẻ 1 «Đầu báo cáo» (ct-info hai cột). */
  get headInfo(): CtInfoOption[] {
    const d = this.data;
    const row = (key: string, value: unknown, extra: Partial<CtInfoOption> = {}): CtInfoOption =>
      ({ label: this.translate.instant(`revenue-report.na.${key}`), isTranslate: false, value: value === '' || value === undefined ? null : value, ...extra });
    return [
      row('date', d.date, { type: 'date' }),
      row('closedBy', d.userObject?.displayName || d.userObject?.userName || (d.userId ? String(d.userId) : null)),
      row('closedAt', d.closedAt, { type: 'datetime' }),
      row('note', d.note ?? null),
      row('reopenCount', d.reopenCount),
      row('dayState', this.translate.instant(d.reopened ? 'revenue-report.na.reopened' : 'revenue-report.na.closed')),
    ];
  }

  /** Khối (g): câu khi không có bảng kiểm — ngày đóng trước khi có bộ kiểm / mọi kiểm đạt. */
  get checkEmptyKey(): string | null {
    if (this.data.checkCount == null) return 'revenue-report.na.noCheckSuite';
    return this.data.checks.length === 0 ? 'revenue-report.na.allChecksPassed' : null;
  }
}
