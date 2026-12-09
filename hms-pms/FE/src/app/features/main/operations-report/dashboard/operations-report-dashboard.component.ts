// dashboard/operations-report-dashboard.component.ts — M9 «Dashboard» (screens.yaml OperationsDashboard, analytics-dashboard chỉ đọc; F-15-10). Route `operations-report/dashboard`.
// TỰ NẠP khi mở màn (R-15-10-6 — ngoại lệ C13) và sau khi đổi khách sạn; nút «Làm mới» thay cho «Xem»; KHÔNG Xuất / In / nhật ký (R-15-10-23). Hàng lọc: Ngày xem (mặc định D, ≤ D).
// Bốn ô chỉ số (Tỷ lệ lấp đầy · ADR · RevPAR kèm Lũy kế tháng; Phòng trống đêm mai) + ô Khai báo quá hạn (tô cảnh báo khi > 0 — R-15-10-13) + bảng phòng trống đêm mai theo loại phòng.
// DEV CHỐT 3: control / ô số có sẵn của lõi (`g-stat-tiles`), KHÔNG thư viện biểu đồ, KHÔNG CSS riêng — HOÃN UI/UX (ui-debt.md). «Xem chi tiết» ⇒ #46 RevenueReport; «Xem danh sách» ⇒ khai báo quá hạn (MOD-07).

import { ChangeDetectionStrategy, Component, Injector, OnInit } from '@angular/core';
import { EMPTY, Observable, Subscription } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { roleKeyOf } from '@ui/base/object-history';
import { ApiResponseData } from '@core/models/app.model';
import { OPERATIONS_REPORT_PAGE, OperationsReportContextDTO, OperationsReportDashboardDTO, OperationsReportFilter } from '../operations-report.model';
import { OperationsReportService } from '../operations-report.service';
import { OperationsReportKey, buildQuery, dataStateView, mustStop } from '../operations-report.util';
import { OperationsReportPageBase } from '../parts/operations-report-page.base';
import { tomorrowColumns } from '../parts/operations-report-columns';
import { OperationsReportTabsComponent } from '../parts/operations-report-tabs.component';
import { OperationsReportToolbarComponent } from '../parts/operations-report-toolbar.component';

@Component({
  selector: 'app-operations-report-dashboard',
  templateUrl: './operations-report-dashboard.component.html',
  imports: [SharedModule, GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent, OperationsReportTabsComponent, OperationsReportToolbarComponent],
  providers: [OperationsReportService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class OperationsReportDashboardComponent extends OperationsReportPageBase<object> implements OnInit {
  readonly page = OPERATIONS_REPORT_PAGE.Dashboard;

  /** Dashboard của lần nạp gần nhất. */
  report: OperationsReportDashboardDTO | null = null;
  reportLoading = false;
  tomorrowCols = tomorrowColumns({ overbooked: '' });
  private reportSub?: Subscription;

  constructor(injector: Injector) {
    super(injector);
  }

  /** Báo cáo của trang (Dashboard — không có `EOperationsReportKind`). */
  get reportKey(): OperationsReportKey { return 'dashboard'; }

  /** Dựng cột bảng ngày mai (chữ «Vượt N phòng» đã dịch) rồi khởi tạo lớp nền. */
  override ngOnInit() {
    this.tomorrowCols = tomorrowColumns({ overbooked: this.translate.instant('operations-report.dashboard.overbooked') });
    super.ngOnInit();
  }

  /** Trang này không có lưới phân trang. */
  protected readPage(_applied: OperationsReportFilter, _pageIndex: number, _pageSize: number): Observable<ApiResponseData<unknown>> { return EMPTY; }

  /** TỰ NẠP sau khi có ngữ cảnh (R-15-10-6) — chỉ khi khách sạn có D (không thì khoá «Làm mới»). */
  protected override afterContext(_ctx: OperationsReportContextDTO): void {
    if (!this.viewBlockKey) this.view();
  }

  /** Đang nạp. */
  protected override get busy(): boolean { return this.reportLoading; }

  /** Lỗi cấp báo cáo. */
  override get failed(): boolean { return !!this.failedMessage; }

  /** «Số liệu lúc». */
  override get dataAt(): string | null { return this.report?.dataAt ?? null; }

  /** Không có lưới ⇒ không gọi phân trang của lõi. */
  override searchPage(): void {
    this.isProcess.listDataTable = false;
  }

  /** Đổi khách sạn: bỏ số cũ (lớp nền nạp lại ngữ cảnh ⇒ tự nạp lại). */
  protected override resetOnContext(): void {
    this.reportSub?.unsubscribe();
    this.report = null;
    this.reportLoading = false;
  }

  /** «Làm mới»: GET GetDashboard của Ngày xem; giữ số cũ kèm vạch tiến trình khi nạp lại; lỗi ⇒ KHÔNG số nào (UI-15-10-6). */
  protected override onView(): void {
    this.reportSub?.unsubscribe();
    const applied = this.applied!;
    const gen = this.generation;
    const turn = this.turn;
    this.reportLoading = true;
    this.reportSub = this.service.dashboard(buildQuery('dashboard', applied, 1, this.defaultPageSize)).subscribe({
      next: (res) => {
        if (mustStop(this.destroyed, turn, this.turn, gen, this.generation)) return;
        const outcome = this.responseAdapter.mutation(res);
        this.report = outcome.ok ? this.responseAdapter.payload<OperationsReportDashboardDTO>(res) ?? null : null;
        this.failedMessage = this.report ? '' : outcome.message || this.translate.instant('operations-report.loadFailed');
        this.reportLoading = false;
        this.cdr.markForCheck();
      },
      error: () => {
        if (mustStop(this.destroyed, turn, this.turn, gen, this.generation)) return;
        this.report = null;
        this.failedMessage = this.translate.instant('operations-report.loadFailed');
        this.reportLoading = false;
        this.cdr.markForCheck();
      },
    });
  }

  /** Khoá i18n + tông của dải trạng thái số liệu. */
  get state() { return dataStateView(this.report?.dataState); }

  /** Nút «Xem chi tiết» sang báo cáo doanh thu #46 hiện không (quyền RevenueReport/Index). */
  get revenueAllowed(): boolean {
    const key = roleKeyOf(this.roleContext, 'RevenueReport', 'Index');
    return !!key && this.hasRole(key);
  }

  /** Nút «Xem danh sách» khai báo quá hạn hiện không (quyền Declaration/Index). */
  get declarationAllowed(): boolean {
    const key = roleKeyOf(this.roleContext, 'Declaration', 'Index');
    return !!key && this.hasRole(key);
  }

  /** «Xem chi tiết»: sang báo cáo Công suất / ADR / RevPAR của #46 (chỉ điều hướng). */
  openRevenue(segment: '' | 'adr' | 'revpar'): void {
    if (!this.revenueAllowed) return;
    void this.router.navigate(['/manage', this.roleContext.currentRoleCodePath, 'revenue-report', ...(segment ? [segment] : [])]);
  }

  /** «Xem danh sách»: sang màn nhắc khai báo quá hạn của MOD-07 (`declaration/overdue`). */
  openOverdue(): void {
    if (!this.declarationAllowed) return;
    void this.router.navigate(['/manage', this.roleContext.currentRoleCodePath, 'declaration', 'overdue']);
  }
}
