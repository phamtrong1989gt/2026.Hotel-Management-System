// dashboard-detail/operations-report-dashboard-detail.component.ts — M11 hộp chi tiết của một ô số trên Dashboard (screens.yaml OperationsDashboardDetail, detail-dialog, CHỈ XEM; F-15-10 M2, R-15-10-47).
// MỘT khuôn cho mọi ô: tên ô · ngày → số lớn + dòng cách tính → bảng của báo cáo gốc → «Đóng» («Mở báo cáo đầy đủ» chỉ ở Đền bù và điều chỉnh). Cột, kỳ đọc, hàng tổng của từng ô: `parts/ops-dash-detail.util.ts`.
// Đọc đúng lệnh GET đang có của báo cáo gốc (quyền Index của báo cáo đó — ô không có quyền thì Dashboard không cho bấm); không ghi, không xuất, không in.

import { ChangeDetectionStrategy, Component, Inject, Injector } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { RouterLink } from '@angular/router';
import { Observable, map } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { ApiResponseData } from '@core/models/app.model';
import { GuestReportService } from '../../guest-report/guest-report.service';
import { RevenueReportService } from '../../revenue-report/revenue-report.service';
import { OPERATIONS_REPORT_PAGE_SIZE } from '../operations-report.model';
import { OperationsReportService } from '../operations-report.service';
import { toListEnvelope } from '../operations-report.util';
import type { DashDetailId } from '../parts/ops-dash-compact.model';
import { DASH_DETAILS, DashDetailFigure, DashDetailPage, DashDetailRequest, detailColumns, detailCount, detailFigure, detailRows, detailTotal } from '../parts/ops-dash-detail.util';
import { injectDashFmt } from '../parts/ops-dash-fmt';
import { OperationsReportDetailData, OperationsReportDetailDialogBase } from '../parts/operations-report-detail-dialog.base';

/** Dữ liệu mở hộp do `buildDetail` dựng: ô đã bấm, kỳ của số trên ô, tham số GET, liên kết báo cáo đầy đủ, có hiện cột tiền không. */
export interface OperationsReportDashboardDetailData extends OperationsReportDetailData, DashDetailRequest { query: Record<string, unknown>; }

type Row = Record<string, unknown>;

@Component({
  selector: 'app-operations-report-dashboard-detail',
  templateUrl: './operations-report-dashboard-detail.component.html',
  imports: [SharedModule, RouterLink, GErrorStateComponent, GSkeletonComponent],
  providers: [OperationsReportService, RevenueReportService, GuestReportService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class OperationsReportDashboardDetailComponent extends OperationsReportDetailDialogBase<Row> {
  readonly id: DashDetailId;
  readonly view: (typeof DASH_DETAILS)[DashDetailId];
  readonly columns: ReturnType<typeof detailColumns>;
  /** Phản hồi đang giữ của báo cáo gốc (số lớn, hàng tổng và bảng cùng lấy từ đây). */
  private page: DashDetailPage | null = null;
  private readonly fmt = injectDashFmt();
  private readonly revenue: RevenueReportService;
  private readonly guests: GuestReportService;

  /** Chọn khuôn hiển thị và cột theo ô đã bấm; lấy thêm service của hai module báo cáo gốc. Việc đọc số do lớp nền gọi khi hộp mở. */
  constructor(
    dialogRef: MatDialogRef<OperationsReportDashboardDetailComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: { dto: OperationsReportDashboardDetailData; modulePrefix: string; roleKey: any; moduleName?: string },
    injector: Injector,
  ) {
    super(injector, dialogRef);
    this.id = data.dto.id;
    this.view = DASH_DETAILS[this.id];
    this.columns = detailColumns(this.id, data.dto.showMoney);
    this.revenue = injector.get(RevenueReportService);
    this.guests = injector.get(GuestReportService);
  }

  /** Đọc báo cáo gốc rồi đổi sang phong bì danh sách của lớp nền (dòng · tổng số dòng); máy chủ từ chối ⇒ trả nguyên phản hồi để lớp nền hiện câu lỗi. */
  protected read(params: Record<string, unknown>): Observable<ApiResponseData<Row[]>> {
    return this.source(params).pipe(map((res) => {
      const page = this.responseAdapter.mutation(res).ok ? this.responseAdapter.payload<DashDetailPage>(res) : null;
      if (!page) return { ...res, status: false } as unknown as ApiResponseData<Row[]>;
      this.page = page;
      return toListEnvelope({ rows: detailRows(this.id, page), totalRows: detailCount(this.id, page), pageIndex: page.pageIndex }, this.pageIndex) as unknown as ApiResponseData<Row[]>;
    }));
  }

  /** Lệnh GET của báo cáo gốc ứng với ô. */
  private source(params: Record<string, unknown>): Observable<ApiResponseData<unknown>> {
    switch (this.id) {
      case 'occupancy': return this.revenue.occupancy(params);
      case 'adr': return this.revenue.adr(params);
      case 'revpar': return this.revenue.revpar(params);
      case 'revenue': return this.revenue.serviceRevenue(params);
      case 'payments': return this.guests.guestPayments(params);
      case 'guestLedger': return this.service.guestLedger(params);
      case 'cityLedger': return this.service.cityLedger(params);
      case 'control': return this.service.internalControl(params);
      case 'arrivals':
      case 'departures': return this.service.arrivalDeparture(params);
      case 'stock': return this.service.stock(params);
    }
  }

  /** «Tên ô · ngày của số»; số tại thời điểm xem thì ghi «Hiện tại». */
  get titleText(): string {
    const when = this.view.current ? this.translate.instant('operations-report.dashboard.basis.current') : this.fmt().dmy(this.data.dto.period.day);
    return `${this.translate.instant(this.view.titleKey)} · ${when}`;
  }

  /** Số lớn đầu hộp + dòng cách tính; null = chưa có phản hồi. */
  get figure(): DashDetailFigure | null { return this.page ? detailFigure(this.id, this.page, this.data.dto.period, this.fmt()) : null; }

  /** Hàng Tổng của bảng (trên TOÀN kết quả, không phải của trang). */
  get footer(): object | null { return this.page ? detailTotal(this.id, this.page) : null; }

  /** Thanh phân trang chỉ khi kết quả không vừa một trang mặc định (bảng theo ngày tối đa 31 dòng nên không bao giờ có). */
  get showPaginator(): boolean { return this.total > OPERATIONS_REPORT_PAGE_SIZE; }
}
