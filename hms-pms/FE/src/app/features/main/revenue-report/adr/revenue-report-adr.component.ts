// adr/revenue-report-adr.component.ts — M3 «ADR» (screens.yaml RevenueAdr, analytics-dashboard chỉ đọc; F-15-02). Route `revenue-report/adr` (cùng controller RevenueReport, quyền Index / Export / Print).
// Hàng lọc: Khoảng ngày (mặc định ngày đầu tháng chứa D … D — R-15-02-9) · Cách xem (Theo ngày | Theo tháng). Thiếu cấu hình ROOM_DAY ⇒ g-note cảnh báo, Doanh thu phòng / ADR «—» (R-15-02-28).
// Ba cột thành phần (Tiền phòng theo ngày · Phụ phí đến sớm · Phụ phí về muộn) ẩn mặc định — nút «Hiện cột thành phần» (bảng lõi không có hộp cấu hình cột); có đủ ở Xuất / In.
// Không hộp chi tiết (SRS không có VIEW_DETAIL — xem giao dịch ở báo cáo nhóm dịch vụ).

import { ChangeDetectionStrategy, Component, Injector, OnInit } from '@angular/core';
import { Observable } from 'rxjs';
import type { SimpleTableColumn } from '@ui/simple-table';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { ApiResponseData } from '@core/models/app.model';
import { HoldHeightDirective } from '../../../shared/hold-height.directive';
import { REVENUE_REPORT_KIND, RevenueReportAdrRowDTO, RevenueReportFilter, RevenueReportPageDTO } from '../revenue-report.model';
import { RevenueReportService } from '../revenue-report.service';
import { buildQuery, hasNonLodgingRevenue, provisionalTitleKey } from '../revenue-report.util';
import { RevenueReportPageBase } from '../parts/revenue-report-page.base';
import { adrColumns } from '../parts/revenue-report-columns';
import { RevenueReportTabsComponent } from '../parts/revenue-report-tabs.component';
import { RevenueReportToolbarComponent } from '../parts/revenue-report-toolbar.component';
import { RevenueReportPrintComponent } from '../parts/revenue-report-print.component';

@Component({
  selector: 'app-revenue-report-adr',
  templateUrl: './revenue-report-adr.component.html',
  imports: [SharedModule, GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent, HoldHeightDirective, RevenueReportTabsComponent, RevenueReportToolbarComponent, RevenueReportPrintComponent],
  providers: [RevenueReportService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class RevenueReportAdrComponent extends RevenueReportPageBase<RevenueReportAdrRowDTO> implements OnInit {
  readonly kind = REVENUE_REPORT_KIND.Adr;

  /** Ô Cách xem (0 Theo ngày · 1 Theo tháng). */
  viewModeOptions: { id: number; name: string }[] = [];
  /** Hiện ba cột thành phần của Doanh thu phòng. */
  showParts = false;

  private columnsCache: { parts: boolean; nonLodging: boolean; cols: SimpleTableColumn<RevenueReportAdrRowDTO>[] } | null = null;

  constructor(injector: Injector) {
    super(injector);
  }

  /** Dựng nhãn ô Cách xem (Theo ngày | Theo tháng) rồi khởi tạo lớp nền (quyền, nạp ngữ cảnh — KHÔNG tự chạy báo cáo). */
  override ngOnInit() {
    this.viewModeOptions = [0, 1].map((id) => ({ id, name: this.translate.instant(`revenue-report.periodModes.${id}`) }));
    super.ngOnInit();
  }

  /** GET GetAdr theo bộ lọc đã áp. */
  protected readPage(applied: RevenueReportFilter, pageIndex: number, pageSize: number): Observable<ApiResponseData<RevenueReportPageDTO<RevenueReportAdrRowDTO>>> {
    return this.service.adr(buildQuery(this.kind, applied, pageIndex, pageSize));
  }

  /** Cột hiện (giữ cùng mảng giữa các lượt vẽ). */
  get columns(): SimpleTableColumn<RevenueReportAdrRowDTO>[] {
    const nonLodging = hasNonLodgingRevenue(this.result);
    if (this.columnsCache?.parts !== this.showParts || this.columnsCache.nonLodging !== nonLodging) {
      this.columnsCache = { parts: this.showParts, nonLodging, cols: adrColumns(this.showParts, this.columnText(), nonLodging) };
    }
    return this.columnsCache.cols;
  }

  /** Bật / tắt ba cột thành phần. */
  toggleParts(): void { this.showParts = !this.showParts; }

  /** `title` của nhãn Tạm tính (khoá i18n) hoặc null. */
  provisionalKey(row: RevenueReportAdrRowDTO): string | null { return provisionalTitleKey(row); }

  /** Cảnh báo thiếu cấu hình ROOM_DAY (lần Xem, hoặc ngữ cảnh trước khi Xem). */
  get roomDayMissing(): boolean { return this.result ? this.result.roomDayNotConfigured : this.context ? !this.context.roomDayConfigured : false; }
}
