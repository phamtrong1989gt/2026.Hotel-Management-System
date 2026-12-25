// service-revenue-detail/revenue-report-service-revenue-detail.component.ts — M6 «Giao dịch của [Loại dịch vụ | Dịch vụ]» (screens.yaml RevenueServiceRevenueDetail, detail-dialog `dialog-fullscreen`,
// chỉ đọc, KHÔNG footer — UL10; F-15-04 M2, R-15-04-29…33). Bảng 15 cột phân trang MÁY CHỦ (GET GetServiceRevenueDetail, quyền Detail; sắp Id; cả hai dòng của cặp huỷ — decisions #7);
// hàng Tổng = đúng số của dòng đã bấm (R-15-04-30). Đổi khách sạn / tài khoản ⇒ đóng hộp (lessons #25).

import { ChangeDetectionStrategy, Component, DestroyRef, Inject, Injector, OnInit } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { PageEvent } from '@angular/material/paginator';
import { Subscription } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { formatNumberText, resolveNumberLocale } from '@core/utils/number-format.util';
import { REVENUE_REPORT_PAGE_SIZE, REVENUE_REPORT_PAGE_SIZES, RevenueReportServiceRowDTO, RevenueReportTransactionRowDTO } from '../revenue-report.model';
import { RevenueReportService } from '../revenue-report.service';
import { metricText, sttOffset } from '../revenue-report.util';
import { serviceDetailColumns } from '../parts/revenue-report-columns';
import type { ContextChange } from '@core/services/role-context.service';
import { sameHotel } from '../../../shared/catalog-edit-stamp.util';

/** Dữ liệu mở hộp: tham số GET đã dựng (`serviceDetailQuery`), dòng đã bấm, ngày «dd/MM/yyyy» khi chia theo ngày. */
export interface RevenueReportServiceDetailData { query: Record<string, unknown>; row: RevenueReportServiceRowDTO; day: string; }

@Component({
  selector: 'app-revenue-report-service-revenue-detail',
  templateUrl: './revenue-report-service-revenue-detail.component.html',
  imports: [SharedModule, GErrorStateComponent, GSkeletonComponent],
  providers: [RevenueReportService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class RevenueReportServiceRevenueDetailComponent extends BaseDialogModuleComponent<RevenueReportServiceDetailData, never, RevenueReportService> implements OnInit {
  override moduleName = 'RevenueReport';
  override modulePrefix = 'revenue-report';

  readonly columns = serviceDetailColumns();
  /** Khoá dòng cho `g-simple-table` (review UX 2026-12-24 S4): vẽ lại đúng dòng khi đổi trang / nạp lại. */
  readonly trackRow = (_index: number, row: RevenueReportTransactionRowDTO): unknown => row.id;
  readonly pageSizeOptions = [...REVENUE_REPORT_PAGE_SIZES];
  rows: RevenueReportTransactionRowDTO[] = [];
  total = 0;
  pageIndex = 1;
  pageSize = REVENUE_REPORT_PAGE_SIZE;
  state: 'loading' | 'ready' | 'error' = 'loading';
  errorMessage = '';
  /** Hàng Tổng = số của dòng đã bấm (cùng khoá cột). */
  readonly footer: Record<string, unknown>;
  private sub?: Subscription;

  /** Gắn service + dialogRef vào lớp nền; form rỗng vì hộp chỉ đọc; hàng Tổng lấy số của dòng đã bấm; huỷ lượt đọc khi đóng hộp. */
  constructor(
    dialogRef: MatDialogRef<RevenueReportServiceRevenueDetailComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: { dto: RevenueReportServiceDetailData; modulePrefix: string; roleKey: any; moduleName?: string },
    injector: Injector,
  ) {
    super(injector, RevenueReportService, dialogRef);
    this.form = this.fb.group({});
    const r = this.data.dto.row;
    this.footer = { quantity: r.quantity ?? null, netAmount: r.netAmount, serviceCharge: r.serviceCharge, tax: r.tax, total: r.total };
    injector.get(DestroyRef).onDestroy(() => this.sub?.unsubscribe());
  }

  /** Mở hộp ⇒ đọc trang 1 (GET GetServiceRevenueDetail). */
  ngOnInit() { this.load(); }

  /** Khách sạn lúc mở hộp. */
  private readonly openedHotel = this.roleContext.currentDepartment;

  /** Đổi khách sạn giữa chừng ⇒ đóng hộp (lessons #25). Lõi đồng bộ danh mục hay làm mới tài khoản CÙNG khách sạn thì GIỮ hộp — không làm mất phần đang nhập. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account' && !sameHotel(this.openedHotel, this.roleContext.currentDepartment)) this.close();
  }

  /** Tiêu đề «Giao dịch của …». */
  get titleText(): string { return this.translate.instant('revenue-report.service.detailTitle', { name: this.data.dto.row.label }); }

  /** Phụ đề «[Ngày] · N giao dịch · Tổng cộng X». */
  get subtitle(): string {
    const locale = resolveNumberLocale(this.translate.getCurrentLang());
    const amount = metricText(this.data.dto.row.total, (n) => formatNumberText(n, locale, { min: 0, max: 0 }));
    const text = this.translate.instant('revenue-report.service.detailSubtitle', { n: this.total, amount });
    return this.data.dto.day ? `${this.data.dto.day} · ${text}` : text;
  }

  /** Số thứ tự bắt đầu của trang. */
  get sttStart(): number { return sttOffset(this.pageIndex, this.pageSize); }

  /** Đọc một trang (lượt mới huỷ lượt cũ). */
  load(): void {
    this.sub?.unsubscribe();
    this.state = 'loading';
    this.sub = this.service.serviceRevenueDetail({ ...this.data.dto.query, pageIndex: this.pageIndex, pageSize: this.pageSize }).subscribe({
      next: (res) => {
        const outcome = this.responseAdapter.mutation(res);
        if (!outcome.ok) {
          this.state = 'error';
          this.errorMessage = outcome.message || this.translate.instant('revenue-report.loadFailed');
        } else {
          const paged = this.responseAdapter.paged<RevenueReportTransactionRowDTO>(res);
          this.rows = paged.rows;
          this.total = paged.total;
          this.state = 'ready';
        }
        this.cdr.markForCheck();
      },
      error: () => {
        this.state = 'error';
        this.errorMessage = this.translate.instant('revenue-report.loadFailed');
        this.cdr.markForCheck();
      },
    });
  }

  /** Đổi trang / cỡ trang. */
  onPage(e: PageEvent): void {
    this.pageIndex = e.pageSize !== this.pageSize ? 1 : e.pageIndex + 1;
    this.pageSize = e.pageSize;
    this.load();
  }
}
