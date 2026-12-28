// service-revenue/revenue-report-service-revenue.component.ts — M5 «Doanh thu theo nhóm dịch vụ» (screens.yaml RevenueServiceRevenue, analytics-dashboard chỉ đọc; F-15-04). Route `revenue-report/service-revenue`.
// Hàng lọc: Khoảng ngày · Loại dịch vụ (chọn nhiều, chỉ Nature Revenue, nhãn Ngừng sử dụng — R-15-04-12) · Xem theo (loại dịch vụ | dịch vụ) · Giảm giá toàn đơn (Tất cả | Chỉ khoản giảm | Trừ khoản giảm) ·
// Chia theo ngày. Dải cảnh báo «Có n nhóm lệch» (≤ 20 nhóm nêu — R-15-04-21, KHÔNG chặn). Theo dịch vụ ⇒ dòng nhóm chữ đậm + dòng con thụt (phân trang theo nhóm ở máy chủ).
// Số Tổng cộng bấm được ⇒ M6 (quyền Detail; KHOÁ khi Giảm giá toàn đơn khác «Tất cả» — R-15-04-29); nhãn «Lệch n đồng» cạnh số khi lệch.

import { ChangeDetectionStrategy, Component, Injector, OnInit } from '@angular/core';
import { Observable } from 'rxjs';
import type { SimpleTableColumn } from '@ui/simple-table';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { ApiResponseData } from '@core/models/app.model';
import { HoldHeightDirective } from '../../../shared/hold-height.directive';
import { REVENUE_REPORT_KIND, RevenueReportContextDTO, RevenueReportFilter, RevenueReportMismatchDTO, RevenueReportPageDTO, RevenueReportServiceRowDTO } from '../revenue-report.model';
import { RevenueReportService } from '../revenue-report.service';
import { buildQuery, canOpenServiceDetail, mismatchUser, serviceDetailQuery, toChoices } from '../revenue-report.util';
import { RevenueReportPageBase } from '../parts/revenue-report-page.base';
import { serviceRevenueColumns } from '../parts/revenue-report-columns';
import { RevenueReportTabsComponent } from '../parts/revenue-report-tabs.component';
import { RevenueReportToolbarComponent } from '../parts/revenue-report-toolbar.component';
import { RevenueReportPrintComponent } from '../parts/revenue-report-print.component';
import { RevenueReportServiceRevenueDetailComponent } from '../service-revenue-detail/revenue-report-service-revenue-detail.component';

@Component({
  selector: 'app-revenue-report-service-revenue',
  templateUrl: './revenue-report-service-revenue.component.html',
  imports: [SharedModule, GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent, HoldHeightDirective, RevenueReportTabsComponent, RevenueReportToolbarComponent, RevenueReportPrintComponent],
  providers: [RevenueReportService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class RevenueReportServiceRevenueComponent extends RevenueReportPageBase<RevenueReportServiceRowDTO> implements OnInit {
  readonly kind = REVENUE_REPORT_KIND.ServiceRevenue;

  /** Ô Xem theo (0 loại dịch vụ · 1 dịch vụ). */
  viewModeOptions: { id: number; name: string }[] = [];
  /** Ô Giảm giá toàn đơn (0 Tất cả · 1 Chỉ khoản giảm · 2 Trừ khoản giảm). */
  discountOptions: { id: number; name: string }[] = [];
  /** Ô Loại dịch vụ (Nature Revenue, kể cả Ngừng sử dụng). */
  serviceTypeOptions: { id: number; name: string }[] = [];

  private columnsCache: { key: string; cols: SimpleTableColumn<RevenueReportServiceRowDTO>[] } | null = null;

  constructor(injector: Injector) {
    super(injector);
  }

  /** Dựng nhãn ô Xem theo và Giảm giá toàn đơn rồi khởi tạo lớp nền (quyền, nạp ngữ cảnh — KHÔNG tự chạy báo cáo). */
  override ngOnInit() {
    this.viewModeOptions = [0, 1].map((id) => ({ id, name: this.translate.instant(`revenue-report.service.viewModes.${id}`) }));
    this.discountOptions = [0, 1, 2].map((id) => ({ id, name: this.translate.instant(`revenue-report.service.discountFilters.${id}`) }));
    super.ngOnInit();
  }

  /** GET GetServiceRevenue theo bộ lọc đã áp. */
  protected readPage(applied: RevenueReportFilter, pageIndex: number, pageSize: number): Observable<ApiResponseData<RevenueReportPageDTO<RevenueReportServiceRowDTO>>> {
    return this.service.serviceRevenue(buildQuery(this.kind, applied, pageIndex, pageSize));
  }

  /** Nạp ô Loại dịch vụ từ ngữ cảnh. */
  protected override afterContext(ctx: RevenueReportContextDTO): void {
    this.serviceTypeOptions = toChoices(ctx.serviceTypes, this.translate.instant('revenue-report.stopped'));
  }

  /** Cột theo Xem theo / Chia theo ngày của LẦN XEM. */
  get columns(): SimpleTableColumn<RevenueReportServiceRowDTO>[] {
    const viewMode = this.applied?.viewMode ?? 0;
    const byDate = this.applied?.groupByDate ?? false;
    const key = `${viewMode}|${byDate}`;
    if (this.columnsCache?.key !== key) this.columnsCache = { key, cols: serviceRevenueColumns(viewMode, byDate) };
    return this.columnsCache.cols;
  }

  /** Tên người ghi của nhóm lệch (tên lõi / «Hệ thống» khi 0). */
  mismatchUser(m: RevenueReportMismatchDTO): string {
    return mismatchUser(m, this.translate.instant('revenue-report.systemUser'));
  }

  /** Số Tổng cộng của dòng có bấm được không (quyền Detail + R-15-04-29). */
  canOpen(row: RevenueReportServiceRowDTO): boolean {
    return this.hasRole(this.roleKey['Detail']) && canOpenServiceDetail(this.applied, row);
  }

  /** M6 «Giao dịch của …» (dialog-fullscreen, chỉ đọc, không footer). */
  openDetail(row: RevenueReportServiceRowDTO): void {
    if (!this.applied || !this.canOpen(row)) return;
    const query = serviceDetailQuery(this.applied, row, 1, this.defaultPageSize, this.result?.header?.readMark);
    if (!query) return;
    this.openEditDialogAny(RevenueReportServiceRevenueDetailComponent, { query, row, day: this.applied.groupByDate ? this.dmy(row.date) : '' }, 'dialog-fullscreen', () => undefined, undefined, { disableClose: false });
  }
}
