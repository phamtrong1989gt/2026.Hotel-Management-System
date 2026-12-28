// source/revenue-report-source.component.ts — M9 «Doanh thu và số đêm theo nguồn khách» (screens.yaml RevenueBySource, analytics-dashboard chỉ đọc; F-15-13). Route `revenue-report/source`.
// Hàng lọc: Khoảng ngày · Xem theo (nhóm nguồn khách | đối tác) · Nhóm nguồn khách (chọn nhiều + «Chưa xếp nhóm» cuối — map sang IncludeUngrouped, R-15-13-13) · Đối tác (chọn nhiều, nhãn Ngừng sử dụng).
// Bảng KHÔNG cột STT, thứ tự cố định (R-15-13-17); Theo đối tác ⇒ dòng nhóm chữ đậm mang số của CẢ nhóm + dòng đối tác thụt (R-15-13-18). Tỷ trọng mẫu 0 ⇒ «—».
// Ô Đối tác: nạp danh sách đối tác của khách sạn (GET GetPartners, ≤ 10 trang × 100) rồi tìm trên máy khách — `ct-select-for-api` gửi `key` mà BE đọc `Keyword` (GAP, backlog).

import { ChangeDetectionStrategy, Component, Injector, OnInit } from '@angular/core';
import { Observable, firstValueFrom } from 'rxjs';
import type { SimpleTableColumn } from '@ui/simple-table';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { ApiResponseData } from '@core/models/app.model';
import { HoldHeightDirective } from '../../../shared/hold-height.directive';
import {
  REVENUE_REPORT_KIND, REVENUE_REPORT_OPTION_PAGE, REVENUE_REPORT_PARTNER_MAX_PAGES,
  RevenueReportContextDTO, RevenueReportFilter, RevenueReportOptionDTO, RevenueReportPageDTO, RevenueReportSourceRowDTO,
} from '../revenue-report.model';
import { RevenueReportService } from '../revenue-report.service';
import { buildQuery, mustStop, partnerGroupChoices, toChoices } from '../revenue-report.util';
import { RevenueReportPageBase } from '../parts/revenue-report-page.base';
import { sourceColumns } from '../parts/revenue-report-columns';
import { RevenueReportTabsComponent } from '../parts/revenue-report-tabs.component';
import { RevenueReportToolbarComponent } from '../parts/revenue-report-toolbar.component';
import { RevenueReportPrintComponent } from '../parts/revenue-report-print.component';

@Component({
  selector: 'app-revenue-report-source',
  templateUrl: './revenue-report-source.component.html',
  imports: [SharedModule, GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent, HoldHeightDirective, RevenueReportTabsComponent, RevenueReportToolbarComponent, RevenueReportPrintComponent],
  providers: [RevenueReportService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class RevenueReportSourceComponent extends RevenueReportPageBase<RevenueReportSourceRowDTO> implements OnInit {
  readonly kind = REVENUE_REPORT_KIND.RevenueBySource;

  /** Ô Xem theo (0 nhóm nguồn khách · 1 đối tác). */
  viewModeOptions: { id: number; name: string }[] = [];
  /** Ô Nhóm nguồn khách (+ «Chưa xếp nhóm» cuối). */
  groupOptions: { id: number; name: string }[] = [];
  /** Ô Đối tác. */
  partnerOptions: { id: number; name: string }[] = [];
  /** Danh sách đối tác chưa nạp đủ (quá trần trang). */
  partnersTruncated = false;
  partnersFailed = false;

  private columnsCache: { viewMode: number; cols: SimpleTableColumn<RevenueReportSourceRowDTO>[] } | null = null;

  constructor(injector: Injector) {
    super(injector);
  }

  /** Dựng nhãn ô Xem theo (nhóm nguồn khách | đối tác) rồi khởi tạo lớp nền (quyền, nạp ngữ cảnh — KHÔNG tự chạy báo cáo). */
  override ngOnInit() {
    this.viewModeOptions = [0, 1].map((id) => ({ id, name: this.translate.instant(`revenue-report.source.viewModes.${id}`) }));
    super.ngOnInit();
  }

  /** GET GetRevenueBySource theo bộ lọc đã áp. */
  protected readPage(applied: RevenueReportFilter, pageIndex: number, pageSize: number): Observable<ApiResponseData<RevenueReportPageDTO<RevenueReportSourceRowDTO>>> {
    return this.service.revenueBySource(buildQuery(this.kind, applied, pageIndex, pageSize));
  }

  /** Nạp ô Nhóm nguồn khách (ngữ cảnh) và ô Đối tác (GetPartners). */
  protected override afterContext(ctx: RevenueReportContextDTO): void {
    const stopped = this.translate.instant('revenue-report.stopped');
    this.groupOptions = partnerGroupChoices(ctx.partnerGroups, stopped, this.translate.instant('revenue-report.source.ungrouped'));
    void this.loadPartners(stopped);
  }

  /** Đổi khách sạn: bỏ danh sách đối tác cũ. */
  protected override resetOnContext(): void {
    this.partnerOptions = [];
    this.partnersTruncated = false;
    this.partnersFailed = false;
  }

  /** Nạp đối tác theo trang (≤ REVENUE_REPORT_PARTNER_MAX_PAGES); dừng khi đổi khách sạn (lessons #25). */
  private async loadPartners(stopped: string): Promise<void> {
    const gen = this.generation;
    const turn = this.turn;
    const all: RevenueReportOptionDTO[] = [];
    this.partnersFailed = false;
    this.partnersTruncated = false;
    try {
      for (let page = 1; page <= REVENUE_REPORT_PARTNER_MAX_PAGES; page++) {
        const res = await firstValueFrom(this.service.partners({ pageIndex: page, pageSize: REVENUE_REPORT_OPTION_PAGE }));
        if (mustStop(this.destroyed, turn, this.turn, gen, this.generation)) return;
        if (!this.responseAdapter.mutation(res).ok) throw new Error('partners');
        const part = this.responseAdapter.payload<RevenueReportOptionDTO[]>(res) ?? [];
        all.push(...part);
        if (part.length < REVENUE_REPORT_OPTION_PAGE) break;
        if (page === REVENUE_REPORT_PARTNER_MAX_PAGES) this.partnersTruncated = true;
      }
    } catch {
      if (mustStop(this.destroyed, turn, this.turn, gen, this.generation)) return;
      this.partnersFailed = true;
    }
    this.partnerOptions = toChoices(all, stopped);
    this.cdr.markForCheck();
  }

  /** Cột theo Xem theo của LẦN XEM. */
  get columns(): SimpleTableColumn<RevenueReportSourceRowDTO>[] {
    const viewMode = this.applied?.viewMode ?? 0;
    if (this.columnsCache?.viewMode !== viewMode) this.columnsCache = { viewMode, cols: sourceColumns(viewMode) };
    return this.columnsCache.cols;
  }

  /** Đang lọc nhóm / đối tác (rỗng ⇒ nút «Xoá lọc nhóm và đối tác»). */
  get hasGroupFilter(): boolean { return (this.applied?.partnerGroupIds.length ?? 0) > 0 || (this.applied?.partnerIds.length ?? 0) > 0; }

  /** «Xoá lọc nhóm và đối tác» rồi Xem lại (F-15-13 «Trạng thái»). */
  clearGroupFilter(): void {
    this.filter = { ...this.filter, partnerGroupIds: [], partnerIds: [] };
    this.view();
  }
}
