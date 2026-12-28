// reconciliation/revenue-report-reconciliation.component.ts — M8 «Đối chiếu doanh thu và hoá đơn» (screens.yaml RevenueReconciliation, analytics-dashboard chỉ đọc; F-15-11). Route `revenue-report/reconciliation`.
// Card 1: bảng 5 nhóm thuế suất + Tổng, ba nhóm cột Sổ cái · Hoá đơn · Chênh lệch (bảng HTML tay — tiêu đề nhóm gộp cột, UI-15-11-9). Card 2: bill của đơn hoàn tất chưa nằm trong hoá đơn (phân trang máy chủ).
// Dùng lớp nền chung của sáu báo cáo: một lần đọc trả cả hai bảng, đổi thành «trang bill» (toReconciliationPage) nên phân trang, bỏ lượt cũ khi đổi khách sạn và xử lý lỗi giống nhau.
// Quyền riêng: Xem = RevenueReport/Reconciliation, Xuất = RevenueReport/ReconciliationExport (vai trò vẫn cần Index để nạp ngữ cảnh khách sạn). KHÔNG có «In» (R-15-11-30).

import { HttpResponse } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, Injector } from '@angular/core';
import { Observable, map } from 'rxjs';
import { CheckRolesDirective } from '@core/services/app.check-role';
import { ApiResponseData } from '@core/models/app.model';
import type { SimpleTableColumn } from '@ui/simple-table';
import { roleKeyOf } from '@ui/base/object-history';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { HoldHeightDirective } from '../../../shared/hold-height.directive';
import {
  REVENUE_REPORT_RECONCILIATION, RevenueReportFilter, RevenueReportPageDTO, RevenueReportReconciliationDTO, RevenueReportReconciliationPage,
  RevenueReportReconciliationRowDTO, RevenueReportUnbilledRowDTO,
} from '../revenue-report.model';
import { RevenueReportService } from '../revenue-report.service';
import { isEmptyReconciliation, mismatchedGroups, toReconciliationPage } from '../revenue-report.util';
import { RevenueReportPageBase } from '../parts/revenue-report-page.base';
import { unbilledBillColumns } from '../parts/revenue-report-columns';
import { RevenueReportTabsComponent } from '../parts/revenue-report-tabs.component';
import { RevenueReportToolbarComponent } from '../parts/revenue-report-toolbar.component';

/** Một ô số của bảng đối chiếu: trường của dòng · mở đầu nhóm cột (vạch ngăn) · ô Chênh lệch (tô nổi khi khác 0). */
interface ReconciliationCell { key: Exclude<keyof RevenueReportReconciliationRowDTO, 'label' | 'mismatch'>; start: boolean; diff: boolean; }

@Component({
  selector: 'app-revenue-report-reconciliation',
  templateUrl: './revenue-report-reconciliation.component.html',
  styleUrl: './revenue-report-reconciliation.component.scss',
  imports: [SharedModule, GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent, HoldHeightDirective, RevenueReportTabsComponent, RevenueReportToolbarComponent],
  providers: [RevenueReportService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class RevenueReportReconciliationComponent extends RevenueReportPageBase<RevenueReportUnbilledRowDTO> {
  readonly kind = REVENUE_REPORT_RECONCILIATION;
  override readonly exportAction: string = 'ReconciliationExport';
  override readonly printable: boolean = false;

  /** Ba nhóm cột của bảng đối chiếu. */
  readonly groups = ['ledger', 'invoice', 'diff'];
  /** Ba cột của mỗi nhóm. */
  readonly measures = ['beforeTax', 'tax', 'total'];
  /** Chín ô số của một dòng, đúng thứ tự tiêu đề. */
  readonly cells: ReconciliationCell[] = [
    { key: 'ledgerBeforeTax', start: true, diff: false }, { key: 'ledgerTax', start: false, diff: false }, { key: 'ledgerTotal', start: false, diff: false },
    { key: 'invoiceBeforeTax', start: true, diff: false }, { key: 'invoiceTax', start: false, diff: false }, { key: 'invoiceTotal', start: false, diff: false },
    { key: 'diffBeforeTax', start: true, diff: true }, { key: 'diffTax', start: false, diff: true }, { key: 'diffTotal', start: false, diff: true },
  ];
  /** Cột bảng bill. */
  readonly billColumns: SimpleTableColumn<RevenueReportUnbilledRowDTO>[] = unbilledBillColumns();

  private footerCache: { source: RevenueReportReconciliationDTO; footer: { revenueTotal: number } } | null = null;

  constructor(injector: Injector) {
    super(injector);
  }

  /** Kết quả của lần Xem (hai bảng); null khi chưa Xem, đang đọc lần đầu hoặc lỗi. */
  get report(): RevenueReportReconciliationDTO | null { return (this.result as RevenueReportReconciliationPage | null)?.source ?? null; }

  /** Thiếu quyền Reconciliation ⇒ khoá Xem; còn lại theo lớp nền. */
  override get viewBlockKey(): string | null {
    return this.hasRole(this.roleKey['Reconciliation']) ? super.viewBlockKey : 'revenue-report.viewBlock.noRole';
  }

  /** GET GetReconciliation theo bộ lọc đã áp, đổi thành trang của bảng bill. */
  protected readPage(applied: RevenueReportFilter, pageIndex: number, pageSize: number): Observable<ApiResponseData<RevenueReportPageDTO<RevenueReportUnbilledRowDTO>>> {
    return this.service.reconciliation({ fromDate: applied.fromDate, toDate: applied.toDate, pageIndex, pageSize }).pipe(
      map((res) => ({ ...res, data: res?.data ? toReconciliationPage(res.data) : null }) as unknown as ApiResponseData<RevenueReportPageDTO<RevenueReportUnbilledRowDTO>>),
    );
  }

  /** POST ExportReconciliation theo bộ lọc đã áp. */
  protected override requestExportFile(applied: RevenueReportFilter): Observable<HttpResponse<Blob>> {
    return this.service.exportReconciliation({ fromDate: applied.fromDate, toDate: applied.toDate });
  }

  /** Nhóm thuế suất lệch dữ liệu gốc (dải cảnh báo). */
  get mismatched(): RevenueReportReconciliationRowDTO[] { return mismatchedGroups(this.report); }

  /** Kỳ không có số liệu nào. */
  get emptyPeriod(): boolean { return isEmptyReconciliation(this.report); }

  /** Hàng Tổng của bảng bill: tổng doanh thu của TOÀN BỘ danh sách (cùng một đối tượng cho cùng một kết quả). */
  get billFooter(): { revenueTotal: number } | null {
    const report = this.report;
    if (!report) return null;
    if (this.footerCache?.source !== report) this.footerCache = { source: report, footer: { revenueTotal: report.billRevenueTotal } };
    return this.footerCache.footer;
  }

  /** Tiền của một ô: trống (khách sạn chưa có hoá đơn) ⇒ «-» (R-15-11-18). */
  amount(value: number | null | undefined): string { return value === null || value === undefined ? '-' : this.num(value); }

  /** Vai trò mở được màn hoá đơn (module khác — khoá đọc từ danh mục quyền; chưa seed ⇒ ẩn). */
  get invoiceAllowed(): boolean {
    const key = roleKeyOf(this.roleContext, 'EInvoice', 'Index');
    return !!key && CheckRolesDirective.allowed(key, this.roleContext.allowActions);
  }

  /** «Mở màn lập hoá đơn»: chỉ điều hướng, không ghi (R-15-11-23). */
  openInvoiceScreen(): void {
    if (this.invoiceAllowed) void this.router.navigate(['/manage', this.roleContext.currentRoleCodePath, 'e-invoice']);
  }
}
