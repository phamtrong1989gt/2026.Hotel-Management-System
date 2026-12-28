// occupancy/revenue-report-occupancy.component.ts — M1 «Công suất phòng» (screens.yaml RevenueOccupancy, analytics-dashboard chỉ đọc; F-15-01). Route `revenue-report` (= RouterLink controller RevenueReport, sso-110).
// Hàng lọc: Khoảng ngày (`ct-date-range`, mặc định D − 6 … D, không quá D — R-15-01-9, 10) · Loại phòng (chọn nhiều + «Chọn tất cả» · «Bỏ tất cả», nhãn Ngừng sử dụng — R-15-01-12) ·
// Cách xem (Theo ngày | Theo loại phòng — UI-15-01-8). Bảng phân trang máy chủ + hàng Tổng TOÀN kết quả; số Phòng bán (Theo ngày, > 0, quyền Detail) bấm được ⇒ M2 (UI-15-01-11).
// Khách sạn = khách sạn của vai trò đang chọn (A-83, decisions #4 — không ô Khách sạn riêng; tên khách sạn ở phụ đề thẻ).

import { ChangeDetectionStrategy, Component, Injector, OnInit } from '@angular/core';
import { Observable } from 'rxjs';
import type { SimpleTableColumn } from '@ui/simple-table';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { ApiResponseData } from '@core/models/app.model';
import { HoldHeightDirective } from '../../../shared/hold-height.directive';
import {
  REVENUE_REPORT_KIND, RevenueReportContextDTO, RevenueReportFilter, RevenueReportOccupancyRowDTO, RevenueReportPageDTO,
} from '../revenue-report.model';
import { RevenueReportService } from '../revenue-report.service';
import { buildQuery, canOpenOccupancyDetail, occupancyDetailQuery, provisionalTitleKey, toChoices } from '../revenue-report.util';
import { RevenueReportPageBase } from '../parts/revenue-report-page.base';
import { occupancyColumns } from '../parts/revenue-report-columns';
import { RevenueReportTabsComponent } from '../parts/revenue-report-tabs.component';
import { RevenueReportToolbarComponent } from '../parts/revenue-report-toolbar.component';
import { RevenueReportPrintComponent } from '../parts/revenue-report-print.component';
import { RevenueReportOccupancyDetailComponent } from '../occupancy-detail/revenue-report-occupancy-detail.component';

@Component({
  selector: 'app-revenue-report-occupancy',
  templateUrl: './revenue-report-occupancy.component.html',
  imports: [SharedModule, GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent, HoldHeightDirective, RevenueReportTabsComponent, RevenueReportToolbarComponent, RevenueReportPrintComponent],
  providers: [RevenueReportService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class RevenueReportOccupancyComponent extends RevenueReportPageBase<RevenueReportOccupancyRowDTO> implements OnInit {
  readonly kind = REVENUE_REPORT_KIND.Occupancy;

  /** Ô Cách xem (0 Theo ngày · 1 Theo loại phòng). */
  viewModeOptions: { id: number; name: string }[] = [];
  /** Ô Loại phòng (kể cả Ngừng sử dụng, sắp Order, Code — máy chủ đã sắp). */
  roomTypeOptions: { id: number; name: string }[] = [];

  private columnsCache: { viewMode: number; cols: SimpleTableColumn<RevenueReportOccupancyRowDTO>[] } | null = null;

  constructor(injector: Injector) {
    super(injector);
  }

  /** Dựng nhãn ô Cách xem (Theo ngày | Theo loại phòng) rồi khởi tạo lớp nền (quyền, nạp ngữ cảnh — KHÔNG tự chạy báo cáo). */
  override ngOnInit() {
    this.viewModeOptions = [0, 1].map((id) => ({ id, name: this.translate.instant(`revenue-report.occupancy.viewModes.${id}`) }));
    super.ngOnInit();
  }

  /** GET GetOccupancy theo bộ lọc đã áp. */
  protected readPage(applied: RevenueReportFilter, pageIndex: number, pageSize: number): Observable<ApiResponseData<RevenueReportPageDTO<RevenueReportOccupancyRowDTO>>> {
    return this.service.occupancy(buildQuery(this.kind, applied, pageIndex, pageSize));
  }

  /** Nạp ô Loại phòng từ ngữ cảnh. */
  protected override afterContext(ctx: RevenueReportContextDTO): void {
    this.roomTypeOptions = toChoices(ctx.roomTypes, this.translate.instant('revenue-report.stopped'));
  }

  /** Cột theo Cách xem của LẦN XEM (giữ cùng mảng giữa các lượt vẽ). */
  get columns(): SimpleTableColumn<RevenueReportOccupancyRowDTO>[] {
    const viewMode = this.applied?.viewMode ?? 0;
    if (this.columnsCache?.viewMode !== viewMode) this.columnsCache = { viewMode, cols: occupancyColumns(viewMode, this.columnText()) };
    return this.columnsCache.cols;
  }

  /** «Chọn tất cả» loại phòng. */
  selectAllRoomTypes(): void { this.setField('roomTypeIds', this.roomTypeOptions.map((o) => o.id)); }

  /** «Bỏ tất cả» loại phòng (trống = mọi loại). */
  clearRoomTypes(): void { this.setField('roomTypeIds', []); }

  /** Số Phòng bán của dòng có bấm được không (Theo ngày, > 0, có quyền Detail). */
  canOpen(row: RevenueReportOccupancyRowDTO): boolean {
    return this.hasRole(this.roleKey['Detail']) && canOpenOccupancyDetail(this.applied?.viewMode ?? 0, row);
  }

  /** `title` của nhãn Tạm tính (khoá i18n) hoặc null. */
  provisionalKey(row: RevenueReportOccupancyRowDTO): string | null { return provisionalTitleKey(row); }

  /** M2 «Phòng bán ngày X» (dialog-xl, chỉ đọc). */
  openDetail(row: RevenueReportOccupancyRowDTO): void {
    if (!this.applied || !this.canOpen(row)) return;
    const query = occupancyDetailQuery(this.applied, row, 1, this.defaultPageSize);
    if (!query) return;
    this.openEditDialogAny(RevenueReportOccupancyDetailComponent, { query, day: this.dmy(row.date), sold: row.sold }, 'dialog-xl', () => undefined, undefined, { disableClose: false });
  }
}
