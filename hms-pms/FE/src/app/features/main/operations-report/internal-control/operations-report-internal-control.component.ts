// internal-control/operations-report-internal-control.component.ts — M10 «Báo cáo kiểm soát nội bộ» (screens.yaml OperationsInternalControl, analytics-dashboard chỉ đọc; F-15-12). Route `operations-report/internal-control`.
// Hàng lọc: Khoảng ngày (mặc định ba tháng gần nhất — R-15-12-6) · Xem theo (Theo người | Theo tháng | Theo người và tháng — `ct-choice-group`). CHỈ Xuất (KHÔNG In — R-15-12-34).
// Hai bảng phân trang RIÊNG (R-15-12-30) trong MỘT lần đọc GetInternalControl: bảng «Đền bù và điều chỉnh» qua phân trang của lõi; bảng «Điều chỉnh kiểm kê» qua paginator riêng
// (`stockPageIndex` / `stockPageSize` — đổi trang bảng này đọc lại cùng trang bảng chính). Một truy vấn lỗi ⇒ cả báo cáo báo lỗi (R-15-12-32).

import { ChangeDetectionStrategy, Component, Injector, OnInit } from '@angular/core';
import { PageEvent } from '@angular/material/paginator';
import { Observable } from 'rxjs';
import type { SimpleTableColumn } from '@ui/simple-table';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { ApiResponseData } from '@core/models/app.model';
import { HoldHeightDirective } from '../../../shared/hold-height.directive';
import {
  OPERATIONS_REPORT_KIND, OPERATIONS_REPORT_PAGE_SIZE, OperationsReportFilter, OperationsReportInternalControlDTO, OperationsReportInternalControlRowDTO,
  OperationsReportKind,
} from '../operations-report.model';
import { OperationsReportService } from '../operations-report.service';
import { buildQuery, sttOffset } from '../operations-report.util';
import { OperationsReportPageBase } from '../parts/operations-report-page.base';
import { internalControlColumns, internalStockColumns } from '../parts/operations-report-columns';
import { OperationsReportBackComponent } from '../parts/operations-report-back.component';
import { OperationsReportToolbarComponent } from '../parts/operations-report-toolbar.component';

@Component({
  selector: 'app-operations-report-internal-control',
  templateUrl: './operations-report-internal-control.component.html',
  imports: [SharedModule, GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent, HoldHeightDirective, OperationsReportBackComponent, OperationsReportToolbarComponent],
  providers: [OperationsReportService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class OperationsReportInternalControlComponent extends OperationsReportPageBase<OperationsReportInternalControlRowDTO> implements OnInit {
  /** Ô Xem theo (0 Theo người · 1 Theo tháng · 2 Theo người và tháng). */
  viewModeOptions: { id: number; name: string }[] = [];
  /** Trang của bảng Điều chỉnh kiểm kê. */
  stockPageIndex = 1;
  stockPageSize = OPERATIONS_REPORT_PAGE_SIZE;
  readonly stockColumns = internalStockColumns();
  private columnsCache: { viewMode: number; cols: SimpleTableColumn<OperationsReportInternalControlRowDTO>[] } | null = null;

  constructor(injector: Injector) {
    super(injector);
  }

  /** Báo cáo của trang (EOperationsReportKind.InternalControl). */
  get reportKey(): OperationsReportKind { return OPERATIONS_REPORT_KIND.InternalControl; }

  /** Dựng nhãn ô Xem theo rồi khởi tạo lớp nền. */
  override ngOnInit() {
    this.viewModeOptions = [0, 1, 2].map((id) => ({ id, name: this.translate.instant(`operations-report.control.viewModes.${id}`) }));
    super.ngOnInit();
  }

  /** GET GetInternalControl: trang bảng chính + trang bảng kiểm kê hiện tại. */
  protected readPage(applied: OperationsReportFilter, pageIndex: number, pageSize: number): Observable<ApiResponseData<unknown>> {
    return this.service.internalControl(buildQuery(this.reportKey, applied, pageIndex, pageSize, this.stockPageIndex, this.stockPageSize));
  }

  /** «Xem» ⇒ bảng kiểm kê về trang 1. */
  protected override onView(): void {
    this.stockPageIndex = 1;
    super.onView();
  }

  /** Kết quả của lần đọc. */
  get control(): OperationsReportInternalControlDTO | null { return this.result as unknown as OperationsReportInternalControlDTO | null; }

  /** Cột bảng chính theo Xem theo của LẦN XEM. */
  get columns(): SimpleTableColumn<OperationsReportInternalControlRowDTO>[] {
    const viewMode = this.applied?.viewMode ?? 0;
    if (this.columnsCache?.viewMode !== viewMode) this.columnsCache = { viewMode, cols: internalControlColumns(viewMode) };
    return this.columnsCache.cols;
  }

  /** Số thứ tự bắt đầu của bảng kiểm kê. */
  get stockStt(): number { return sttOffset(this.stockPageIndex, this.stockPageSize); }

  /** Đổi trang / cỡ trang bảng kiểm kê ⇒ đọc lại (giữ trang bảng chính). */
  onStockPage(e: PageEvent): void {
    this.stockPageIndex = e.pageSize !== this.stockPageSize ? 1 : e.pageIndex + 1;
    this.stockPageSize = e.pageSize;
    this.searchPage();
  }
}
