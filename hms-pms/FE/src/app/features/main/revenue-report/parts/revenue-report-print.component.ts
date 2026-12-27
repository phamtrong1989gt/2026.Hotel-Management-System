// parts/revenue-report-print.component.ts — KHỐI IN của mọi báo cáo (UI-15-01-5, F-15-xx «Bản in»): đầu in (logo, CompanyReportTitle1 / 2, tên + địa chỉ khách sạn), tên báo cáo, bộ lọc (chữ máy chủ dựng),
// «Số liệu lúc», người thực hiện; bảng ĐỦ cột (kể cả cột ẩn mặc định trên màn) với MỌI dòng của bộ lọc đã Xem + hàng Tổng + chú thích; Night Audit: tám khối, KHÔNG bảng giao dịch (R-15-08-31).
// Dữ liệu = POST Print (máy chủ đã ghi nhật ký TRƯỚC — R-15-01-38). Màn gọi `window.print()` sau khi vẽ (in cả khung trang — nợ đã biết UI-08-07-1; bố cục A4 / lặp tiêu đề mỗi trang HOÃN, ui-debt.md).

import { ChangeDetectionStrategy, Component, EventEmitter, Input, Output, inject } from '@angular/core';
import { TranslateService } from '@ngx-translate/core';
import { SharedModule } from '@ui/shared.module';
import { REVENUE_REPORT_KIND, RevenueReportKind, RevenueReportPageDTO, RevenueReportPrintDTO } from '../revenue-report.model';
import { hasNonLodgingRevenue, pageNotes } from '../revenue-report.util';
import { RevenueReportColumnText, adrColumns, occupancyColumns, revparColumns, serviceRevenueColumns, sourceColumns } from './revenue-report-columns';
import { RevenueReportNightAuditBlocksComponent } from './revenue-report-night-audit-blocks.component';

@Component({
  selector: 'app-revenue-report-print',
  standalone: true,
  imports: [SharedModule, RevenueReportNightAuditBlocksComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './revenue-report-print.component.html',
})
export class RevenueReportPrintComponent {
  /** Bản in của máy chủ. */
  @Input({ required: true }) data!: RevenueReportPrintDTO;
  /** Báo cáo. */
  @Input({ required: true }) kind!: RevenueReportKind;
  /** Cách xem của lần Xem (chọn bộ cột). */
  @Input() viewMode = 0;
  /** Chia theo ngày (M5). */
  @Input() groupByDate = false;
  /** Bấm «Đóng bản in». */
  @Output() closed = new EventEmitter<void>();

  readonly K = REVENUE_REPORT_KIND;
  private readonly translate = inject(TranslateService);

  /** Chữ cột chữ (đã dịch). */
  private get text(): RevenueReportColumnText {
    const t = (k: string) => this.translate.instant(`revenue-report.${k}`);
    return { provisional: t('provisional'), yes: t('yes'), no: t('no'), noShift: t('noShift'), shift: t('shiftOf'), matched: t('matched'), mismatched: t('mismatched') };
  }

  /** Trang dữ liệu của báo cáo đang in (null với Night Audit). */
  get page(): RevenueReportPageDTO<any> | null {
    const d = this.data;
    switch (this.kind) {
      case REVENUE_REPORT_KIND.Occupancy: return d.occupancy ?? null;
      case REVENUE_REPORT_KIND.Adr: return d.adr ?? null;
      case REVENUE_REPORT_KIND.Revpar: return d.revpar ?? null;
      case REVENUE_REPORT_KIND.ServiceRevenue: return d.serviceRevenue ?? null;
      case REVENUE_REPORT_KIND.RevenueBySource: return d.revenueBySource ?? null;
      default: return null;
    }
  }

  /** Cột ĐỦ của bản in (cột ẩn mặc định trên màn cũng in — F-15-02 / 03 «Bản in»). */
  get columns(): any[] {
    switch (this.kind) {
      case REVENUE_REPORT_KIND.Occupancy: return occupancyColumns(this.viewMode, this.text);
      case REVENUE_REPORT_KIND.Adr: return adrColumns(true, this.text, hasNonLodgingRevenue(this.page));
      case REVENUE_REPORT_KIND.Revpar: return revparColumns(true, this.text, hasNonLodgingRevenue(this.page));
      case REVENUE_REPORT_KIND.ServiceRevenue: return serviceRevenueColumns(this.viewMode, this.groupByDate);
      case REVENUE_REPORT_KIND.RevenueBySource: return sourceColumns(this.viewMode);
      default: return [];
    }
  }

  /** Chú thích dưới bảng. */
  get notes() { return pageNotes(this.kind, this.viewMode, this.page); }

  /** Tên người thực hiện. */
  get printedBy(): string {
    const h = this.data.header;
    return h.userObject?.displayName || h.userObject?.fullName || h.userObject?.userName || (h.userId ? String(h.userId) : '');
  }
}
