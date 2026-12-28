// daily-flash/operations-report-daily-flash.component.ts — M6 «Báo cáo nhanh cuối ngày» (screens.yaml OperationsDailyFlash, analytics-dashboard không biểu đồ, chỉ đọc; F-15-07). Route `operations-report/daily-flash`.
// Hàng lọc: Ngày kinh doanh (mặc định ngày liền trước D nếu đã đóng, không thì D — R-15-07-6; không lớn hơn D). «Xem» ⇒ GET GetDailyFlash (không phân trang) ⇒ khối số dùng chung với bản in
// (`app-operations-report-flash-blocks`). Xuất / In có (một trang tính / một trang dọc). Lỗi ⇒ KHÔNG hiện số nào (UI-15-07-6).

import { ChangeDetectionStrategy, Component, Injector, OnInit } from '@angular/core';
import { EMPTY, Observable, Subscription } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { ApiResponseData } from '@core/models/app.model';
import { HoldHeightDirective } from '../../../shared/hold-height.directive';
import { OPERATIONS_REPORT_KIND, OperationsReportDailyFlashDTO, OperationsReportFilter, OperationsReportKind } from '../operations-report.model';
import { OperationsReportService } from '../operations-report.service';
import { buildQuery, mustStop } from '../operations-report.util';
import { OperationsReportPageBase } from '../parts/operations-report-page.base';
import { OperationsReportBackComponent } from '../parts/operations-report-back.component';
import { OperationsReportToolbarComponent } from '../parts/operations-report-toolbar.component';
import { OperationsReportPrintComponent } from '../parts/operations-report-print.component';
import { OperationsReportFlashBlocksComponent } from '../parts/operations-report-flash-blocks.component';

@Component({
  selector: 'app-operations-report-daily-flash',
  templateUrl: './operations-report-daily-flash.component.html',
  imports: [
    SharedModule, GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent, HoldHeightDirective, OperationsReportBackComponent, OperationsReportToolbarComponent, OperationsReportPrintComponent,
    OperationsReportFlashBlocksComponent,
  ],
  providers: [OperationsReportService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class OperationsReportDailyFlashComponent extends OperationsReportPageBase<object> implements OnInit {
  /** Báo cáo của lần Xem gần nhất. */
  report: OperationsReportDailyFlashDTO | null = null;
  reportLoading = false;
  private reportSub?: Subscription;

  constructor(injector: Injector) {
    super(injector);
  }

  /** Báo cáo của trang (EOperationsReportKind.DailyFlash). */
  get reportKey(): OperationsReportKind { return OPERATIONS_REPORT_KIND.DailyFlash; }

  /** Trang này không có lưới phân trang. */
  protected readPage(_applied: OperationsReportFilter, _pageIndex: number, _pageSize: number): Observable<ApiResponseData<unknown>> { return EMPTY; }

  /** Đang đọc báo cáo. */
  protected override get busy(): boolean { return this.reportLoading; }

  /** Lỗi cấp báo cáo. */
  override get failed(): boolean { return !!this.failedMessage; }

  /** «Số liệu lúc» của báo cáo. */
  override get dataAt(): string | null { return this.report?.header?.dataAt ?? null; }

  /** Không có lưới ⇒ không gọi phân trang của lõi. */
  override searchPage(): void {
    this.isProcess.listDataTable = false;
  }

  /** Đổi khách sạn: bỏ báo cáo cũ. */
  protected override resetOnContext(): void {
    this.reportSub?.unsubscribe();
    this.report = null;
    this.reportLoading = false;
  }

  /** «Xem»: GET GetDailyFlash của Ngày kinh doanh đã áp; lượt cũ bị bỏ (lessons #25). */
  protected override onView(): void {
    this.reportSub?.unsubscribe();
    const applied = this.applied!;
    const gen = this.generation;
    const turn = this.turn;
    this.report = null;
    this.reportLoading = true;
    this.reportSub = this.service.dailyFlash(buildQuery(this.reportKey, applied, 1, this.defaultPageSize)).subscribe({
      next: (res) => {
        if (mustStop(this.destroyed, turn, this.turn, gen, this.generation)) return;
        const outcome = this.responseAdapter.mutation(res);
        this.report = outcome.ok ? this.responseAdapter.payload<OperationsReportDailyFlashDTO>(res) ?? null : null;
        this.failedMessage = this.report ? '' : outcome.message || this.translate.instant('operations-report.loadFailed');
        this.reportLoading = false;
        this.cdr.markForCheck();
      },
      error: () => {
        if (mustStop(this.destroyed, turn, this.turn, gen, this.generation)) return;
        this.failedMessage = this.translate.instant('operations-report.loadFailed');
        this.reportLoading = false;
        this.cdr.markForCheck();
      },
    });
  }
}
