// revpar/revenue-report-revpar.component.ts — M4 «RevPAR» (screens.yaml RevenueRevpar, analytics-dashboard chỉ đọc; F-15-03). Route `revenue-report/revpar` (cùng controller RevenueReport).
// Cùng bộ lọc M3 (Khoảng ngày · Cách xem Theo ngày | Theo tháng). RevPAR = Doanh thu phòng ÷ Phòng-đêm khả dụng, tính TRỰC TIẾP ở máy chủ (R-15-03-23, 26) — FE chỉ hiện; mẫu 0 ⇒ «—».
// Cột tham chiếu Công suất (%) · ADR; Phòng-đêm bán ẩn mặc định (nút «Hiện Phòng-đêm bán»), có ở Xuất / In. Giảm giá toàn đơn KHÔNG trừ (R-15-03-28).

import { ChangeDetectionStrategy, Component, Injector, OnInit } from '@angular/core';
import { Observable } from 'rxjs';
import type { SimpleTableColumn } from '@ui/simple-table';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { ApiResponseData } from '@core/models/app.model';
import { HoldHeightDirective } from '../../../shared/hold-height.directive';
import { REVENUE_REPORT_KIND, RevenueReportFilter, RevenueReportPageDTO, RevenueReportRevparRowDTO } from '../revenue-report.model';
import { RevenueReportService } from '../revenue-report.service';
import { buildQuery, hasNonLodgingRevenue, provisionalTitleKey } from '../revenue-report.util';
import { RevenueReportPageBase } from '../parts/revenue-report-page.base';
import { revparColumns } from '../parts/revenue-report-columns';
import { RevenueReportTabsComponent } from '../parts/revenue-report-tabs.component';
import { RevenueReportToolbarComponent } from '../parts/revenue-report-toolbar.component';
import { RevenueReportPrintComponent } from '../parts/revenue-report-print.component';

@Component({
  selector: 'app-revenue-report-revpar',
  templateUrl: './revenue-report-revpar.component.html',
  imports: [SharedModule, GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent, HoldHeightDirective, RevenueReportTabsComponent, RevenueReportToolbarComponent, RevenueReportPrintComponent],
  providers: [RevenueReportService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class RevenueReportRevparComponent extends RevenueReportPageBase<RevenueReportRevparRowDTO> implements OnInit {
  readonly kind = REVENUE_REPORT_KIND.Revpar;

  /** Ô Cách xem (0 Theo ngày · 1 Theo tháng). */
  viewModeOptions: { id: number; name: string }[] = [];
  /** Hiện cột Phòng-đêm bán (tham chiếu). */
  showSold = false;

  private columnsCache: { sold: boolean; nonLodging: boolean; cols: SimpleTableColumn<RevenueReportRevparRowDTO>[] } | null = null;

  constructor(injector: Injector) {
    super(injector);
  }

  /** Dựng nhãn ô Cách xem (Theo ngày | Theo tháng) rồi khởi tạo lớp nền (quyền, nạp ngữ cảnh — KHÔNG tự chạy báo cáo). */
  override ngOnInit() {
    this.viewModeOptions = [0, 1].map((id) => ({ id, name: this.translate.instant(`revenue-report.periodModes.${id}`) }));
    super.ngOnInit();
  }

  /** GET GetRevpar theo bộ lọc đã áp. */
  protected readPage(applied: RevenueReportFilter, pageIndex: number, pageSize: number): Observable<ApiResponseData<RevenueReportPageDTO<RevenueReportRevparRowDTO>>> {
    return this.service.revpar(buildQuery(this.kind, applied, pageIndex, pageSize));
  }

  /** Cột hiện (giữ cùng mảng giữa các lượt vẽ). */
  get columns(): SimpleTableColumn<RevenueReportRevparRowDTO>[] {
    const nonLodging = hasNonLodgingRevenue(this.result);
    if (this.columnsCache?.sold !== this.showSold || this.columnsCache.nonLodging !== nonLodging) {
      this.columnsCache = { sold: this.showSold, nonLodging, cols: revparColumns(this.showSold, this.columnText(), nonLodging) };
    }
    return this.columnsCache.cols;
  }

  /** Bật / tắt cột Phòng-đêm bán. */
  toggleSold(): void { this.showSold = !this.showSold; }

  /** `title` của nhãn Tạm tính (khoá i18n) hoặc null. */
  provisionalKey(row: RevenueReportRevparRowDTO): string | null { return provisionalTitleKey(row); }

  /** Cảnh báo thiếu cấu hình ROOM_DAY. */
  get roomDayMissing(): boolean { return this.result ? this.result.roomDayNotConfigured : this.context ? !this.context.roomDayConfigured : false; }
}
