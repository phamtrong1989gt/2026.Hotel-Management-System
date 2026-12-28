// night-audit/revenue-report-night-audit.component.ts — M7 «Báo cáo Night Audit» (screens.yaml RevenueNightAudit, analytics-dashboard dạng lưới thẻ, chỉ đọc; F-15-08). Route `revenue-report/night-audit`.
// Ô Ngày kinh doanh = các ngày đã đóng (GET GetClosedDays, mới nhất trước, có ô tìm, mặc định ngày Close mới nhất — R-15-08-6); chưa đóng ngày nào ⇒ g-note «Khách sạn chưa đóng ngày nào», khoá Xem.
// «Xem» ⇒ GET GetNightAudit (tám khối — `app-revenue-report-night-audit-blocks`) rồi bảng «Giao dịch trong ngày» (GET GetNightAuditTransactions, quyền Detail, CÙNG ReadMark của lần Xem — R-15-08-26;
// lỗi lật trang ⇒ lỗi + «Thử lại» TRONG thẻ bảng). Ghi chú giao dịch CHỈ ở màn (decisions #14). In: tám khối, KHÔNG bảng giao dịch (R-15-08-31). Thanh «Đi tới» + liên kết Nhật ký đóng ngày HOÃN (ui-debt.md).

import { ChangeDetectionStrategy, Component, Injector, OnInit } from '@angular/core';
import { EMPTY, Observable, Subscription, filter as rxFilter, map } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { ApiResponseData } from '@core/models/app.model';
import { HoldHeightDirective } from '../../../shared/hold-height.directive';
import {
  REVENUE_REPORT_KIND, REVENUE_REPORT_OPTION_PAGE, RevenueReportClosedDayDTO, RevenueReportContextDTO, RevenueReportFilter, RevenueReportNightAuditDTO, RevenueReportPageDTO,
  RevenueReportTransactionRowDTO,
} from '../revenue-report.model';
import { RevenueReportService } from '../revenue-report.service';
import { buildQuery, closedDayChoices, mustStop, nightAuditTransactionQuery } from '../revenue-report.util';
import { RevenueReportPageBase } from '../parts/revenue-report-page.base';
import { nightAuditTransactionColumns } from '../parts/revenue-report-columns';
import { RevenueReportTabsComponent } from '../parts/revenue-report-tabs.component';
import { RevenueReportToolbarComponent } from '../parts/revenue-report-toolbar.component';
import { RevenueReportPrintComponent } from '../parts/revenue-report-print.component';
import { RevenueReportNightAuditBlocksComponent } from '../parts/revenue-report-night-audit-blocks.component';

@Component({
  selector: 'app-revenue-report-night-audit',
  templateUrl: './revenue-report-night-audit.component.html',
  imports: [
    SharedModule, GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent, HoldHeightDirective, RevenueReportTabsComponent, RevenueReportToolbarComponent, RevenueReportPrintComponent,
    RevenueReportNightAuditBlocksComponent,
  ],
  providers: [RevenueReportService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class RevenueReportNightAuditComponent extends RevenueReportPageBase<RevenueReportTransactionRowDTO> implements OnInit {
  readonly kind = REVENUE_REPORT_KIND.NightAudit;

  readonly transactionColumns = nightAuditTransactionColumns();
  /** Ô Ngày kinh doanh (`yyyy-MM-dd` → «dd/MM/yyyy»). */
  closedDayOptions: { id: string; name: string }[] = [];
  closedDayState: 'loading' | 'ready' | 'failed' = 'loading';
  /** Báo cáo của lần Xem gần nhất. */
  report: RevenueReportNightAuditDTO | null = null;
  reportLoading = false;
  /** Câu lỗi của bảng giao dịch (lật trang lỗi — chỉ thẻ bảng). */
  transactionMessage = '';

  private reportSub?: Subscription;
  private closedSub?: Subscription;

  constructor(injector: Injector) {
    super(injector);
  }

  /** Báo cáo này không có lưới trang chính (bảng phân trang là giao dịch — `searchPageApi`). */
  protected readPage(_applied: RevenueReportFilter, _pageIndex: number, _pageSize: number): Observable<ApiResponseData<RevenueReportPageDTO<RevenueReportTransactionRowDTO>>> {
    return EMPTY;
  }

  /** Nạp ô Ngày kinh doanh sau ngữ cảnh. */
  protected override afterContext(_ctx: RevenueReportContextDTO): void { this.loadClosedDays(); }

  /** Số ngày đã đóng (0 ⇒ khoá Xem — NO_CLOSED_DAY). Đang nạp / lỗi nạp ⇒ không kết luận (ô Ngày trống tự khoá Xem bằng DATE_REQUIRED). */
  protected override get closedDayCount(): number { return this.closedDayState === 'ready' ? this.closedDayOptions.length : 1; }

  /** Khách sạn chưa đóng ngày nào (đã nạp xong, danh sách rỗng). */
  get noClosedDay(): boolean { return this.closedDayState === 'ready' && this.closedDayOptions.length === 0; }

  /** Đang đọc báo cáo (bảng giao dịch đang lật trang KHÔNG khoá Xuất / In). */
  protected override get busy(): boolean { return this.reportLoading; }

  /** Lỗi cấp báo cáo (bảng giao dịch lỗi riêng trong thẻ). */
  override get failed(): boolean { return !!this.failedMessage; }

  /** «Số liệu lúc» của báo cáo. */
  override get dataAt(): string | null { return this.report?.header?.dataAt ?? null; }

  /** Bảng giao dịch chưa có dòng nào của lần Xem: đang đọc báo cáo, hoặc đang đọc trang đầu của bảng (lật trang thì dòng cũ còn đó). */
  get transactionsWaiting(): boolean { return this.reportLoading || (this.isProcess.listDataTable && this.listData.length === 0); }

  /** Đổi khách sạn: bỏ báo cáo + ô ngày cũ. */
  protected override resetOnContext(): void {
    this.reportSub?.unsubscribe();
    this.report = null;
    this.reportLoading = false;
    this.transactionMessage = '';
    this.closedDayOptions = [];
    this.closedDayState = 'loading';
  }

  /** GET GetClosedDays (trang đầu ≤ 100 ngày, mới nhất trước). */
  private loadClosedDays(): void {
    this.closedSub?.unsubscribe();
    const gen = this.generation;
    const turn = this.turn;
    this.closedDayState = 'loading';
    this.closedSub = this.service.closedDays({ pageIndex: 1, pageSize: REVENUE_REPORT_OPTION_PAGE }).subscribe({
      next: (res) => {
        if (mustStop(this.destroyed, turn, this.turn, gen, this.generation)) return;
        const outcome = this.responseAdapter.mutation(res);
        const days = outcome.ok ? this.responseAdapter.payload<RevenueReportClosedDayDTO[]>(res) ?? [] : [];
        this.closedDayOptions = closedDayChoices(days, this.translate.instant('revenue-report.na.reopenedShort'));
        this.closedDayState = outcome.ok ? 'ready' : 'failed';
        if (!this.filter.date || !this.closedDayOptions.some((o) => o.id === this.filter.date)) this.setField('date', this.closedDayOptions[0]?.id ?? null);
        this.cdr.markForCheck();
      },
      error: () => {
        if (mustStop(this.destroyed, turn, this.turn, gen, this.generation)) return;
        this.closedDayState = 'failed';
        this.cdr.markForCheck();
      },
    });
  }

  /** «Đặt lại bộ lọc»: về ngày đóng gần nhất (giữ khách sạn). */
  override resetFilter(): void {
    super.resetFilter();
    if (!this.filter.date) this.setField('date', this.closedDayOptions[0]?.id ?? null);
  }

  /** «Xem»: đọc báo cáo của ngày; xong thì đọc trang 1 bảng giao dịch (cùng ReadMark). */
  protected override onView(): void {
    this.reportSub?.unsubscribe();
    const applied = this.applied!;
    const gen = this.generation;
    const turn = this.turn;
    this.report = null;
    this.reportLoading = true;
    this.transactionMessage = '';
    this.loadError = false;   // lỗi lật trang của lần Xem trước không hiện trong lúc chờ lần này
    this.listData = [];
    this.reportSub = this.service.nightAudit(buildQuery(this.kind, applied, 1, this.defaultPageSize)).subscribe({
      next: (res) => {
        if (mustStop(this.destroyed, turn, this.turn, gen, this.generation)) return;
        const outcome = this.responseAdapter.mutation(res);
        this.report = outcome.ok ? this.responseAdapter.payload<RevenueReportNightAuditDTO>(res) ?? null : null;
        this.failedMessage = this.report ? '' : outcome.message || this.translate.instant('revenue-report.loadFailed');
        this.reportLoading = false;
        if (this.report && this.hasRole(this.roleKey['Detail'])) this.search();
        this.cdr.markForCheck();
      },
      error: () => {
        if (mustStop(this.destroyed, turn, this.turn, gen, this.generation)) return;
        this.failedMessage = this.translate.instant('revenue-report.loadFailed');
        this.reportLoading = false;
        this.cdr.markForCheck();
      },
    });
  }

  /** Bảng giao dịch: chỉ khi đã có báo cáo của lần Xem. */
  override searchPage(): void {
    if (!this.report) {
      this.isProcess.listDataTable = false;
      return;
    }
    super.searchPage();
  }

  /** GET GetNightAuditTransactions (cùng ReadMark); lỗi ⇒ câu lỗi trong thẻ bảng, danh sách rỗng. */
  override searchPageApi(): Observable<any> {
    const gen = this.generation;
    const turn = this.turn;
    const pageIndex = Number(this.params.pageIndex ?? 1);
    const pageSize = Number(this.params.pageSize ?? this.defaultPageSize);
    return this.service.nightAuditTransactions(nightAuditTransactionQuery(this.applied?.date ?? null, this.report?.header?.readMark, pageIndex, pageSize)).pipe(
      rxFilter(() => !mustStop(this.destroyed, turn, this.turn, gen, this.generation)),
      map((res) => {
        const outcome = this.responseAdapter.mutation(res);
        this.transactionMessage = outcome.ok ? '' : outcome.message || this.translate.instant('revenue-report.loadFailed');
        return outcome.ok ? res : { status: true, data: [], totalRecord: 0, page: pageIndex };
      }),
    );
  }

  /** «Thử lại» của thẻ bảng giao dịch. */
  retryTransactions(): void {
    this.transactionMessage = '';
    this.retryLoad();
  }
}
