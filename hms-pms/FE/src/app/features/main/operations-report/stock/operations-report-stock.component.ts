// stock/operations-report-stock.component.ts — M7 «Báo cáo tồn kho» (screens.yaml OperationsStock, analytics-dashboard chỉ đọc; F-15-09). Route `operations-report/stock`.
// Hàng lọc: Khoảng ngày (`ct-date-range`, mặc định đầu tháng chứa D … D, không quá D — R-15-09-6) · Kho (chọn nhiều ≤ 100, kể cả Ngừng sử dụng — R-15-09-9) · Tìm kiếm (2–100) ·
// Chỉ hiện sản phẩm có cảnh báo. Bảng phân trang máy chủ, KHÔNG hàng Tổng (R-15-09-19); Cảnh báo chữ tông màu (UI-15-09-9); số Tồn cuối kỳ (quyền Detail) bấm được ⇒ M8.

import { ChangeDetectionStrategy, Component, Injector, OnInit } from '@angular/core';
import { Observable } from 'rxjs';
import type { SimpleTableColumn } from '@ui/simple-table';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { ApiResponseData } from '@core/models/app.model';
import { HoldHeightDirective } from '../../../shared/hold-height.directive';
import {
  OPERATIONS_REPORT_KIND, OperationsReportContextDTO, OperationsReportFilter, OperationsReportKind, OperationsReportStockRowDTO,
} from '../operations-report.model';
import { OperationsReportService } from '../operations-report.service';
import { buildQuery, canOpenStockMovements, stockMovementsQuery, toChoices } from '../operations-report.util';
import { OperationsReportPageBase } from '../parts/operations-report-page.base';
import { stockColumns } from '../parts/operations-report-columns';
import { OperationsReportBackComponent } from '../parts/operations-report-back.component';
import { OperationsReportToolbarComponent } from '../parts/operations-report-toolbar.component';
import { OperationsReportPrintComponent } from '../parts/operations-report-print.component';
import { OperationsReportStockMovementsComponent } from '../stock-movements/operations-report-stock-movements.component';

@Component({
  selector: 'app-operations-report-stock',
  templateUrl: './operations-report-stock.component.html',
  imports: [SharedModule, GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent, HoldHeightDirective, OperationsReportBackComponent, OperationsReportToolbarComponent, OperationsReportPrintComponent],
  providers: [OperationsReportService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class OperationsReportStockComponent extends OperationsReportPageBase<OperationsReportStockRowDTO> implements OnInit {
  /** Ô Kho (kể cả Ngừng sử dụng). */
  warehouseOptions: { id: number; name: string }[] = [];
  private columnsCache: { byWarehouse: boolean; cols: SimpleTableColumn<OperationsReportStockRowDTO>[] } | null = null;

  constructor(injector: Injector) {
    super(injector);
  }

  /** Báo cáo của trang (EOperationsReportKind.Stock). */
  get reportKey(): OperationsReportKind { return OPERATIONS_REPORT_KIND.Stock; }

  /** GET GetStock theo bộ lọc đã áp. */
  protected readPage(applied: OperationsReportFilter, pageIndex: number, pageSize: number): Observable<ApiResponseData<unknown>> {
    return this.service.stock(buildQuery(this.reportKey, applied, pageIndex, pageSize));
  }

  /** Nạp ô Kho từ ngữ cảnh. */
  protected override afterContext(ctx: OperationsReportContextDTO): void {
    this.warehouseOptions = toChoices(ctx.warehouses, this.translate.instant('operations-report.stopped'));
  }

  /** Ô Kho của LẦN XEM có chọn ⇒ thêm cột Kho (mỗi (kho, sản phẩm) một dòng — R-15-09-14). */
  get byWarehouse(): boolean { return (this.applied?.warehouseIds.length ?? 0) > 0; }

  /** Cột theo lần Xem (giữ cùng mảng giữa các lượt vẽ). */
  get columns(): SimpleTableColumn<OperationsReportStockRowDTO>[] {
    const byWarehouse = this.byWarehouse;
    if (this.columnsCache?.byWarehouse !== byWarehouse) this.columnsCache = { byWarehouse, cols: stockColumns(byWarehouse) };
    return this.columnsCache.cols;
  }

  /** «Chọn tất cả» kho. */
  selectAllWarehouses(): void { this.setField('warehouseIds', this.warehouseOptions.map((o) => o.id)); }

  /** «Bỏ tất cả» kho (trống = mọi kho cộng gộp). */
  clearWarehouses(): void { this.setField('warehouseIds', []); }

  /** Số Tồn cuối kỳ bấm được (dòng sản phẩm, quyền Detail). */
  canOpen(row: OperationsReportStockRowDTO): boolean { return this.hasRole(this.roleKey['Detail']) && canOpenStockMovements(row); }

  /** M8 «Biến động kho của [Sản phẩm]» (dialog-xl) — cùng kỳ + kho của lần Xem. */
  openMovements(row: OperationsReportStockRowDTO): void {
    if (!this.applied || !this.canOpen(row)) return;
    const query = stockMovementsQuery(this.applied, row, 1, this.defaultPageSize);
    if (!query) return;
    this.openEditDialogAny(OperationsReportStockMovementsComponent, {
      query, productName: row.productName, productCode: row.productCode, unitName: row.unitName, from: this.dmy(this.applied.fromDate), to: this.dmy(this.applied.toDate),
      warehouse: row.warehouseName ?? '', opening: row.opening, closing: row.closing,
    }, 'dialog-xl', () => undefined, undefined, { disableClose: false });   // hộp chỉ xem: Esc / bấm ra ngoài đóng được (review UX 2026-12-24 S9b)
  }
}
