// stock-movements/operations-report-stock-movements.component.ts — M8 «Biến động kho của [Sản phẩm]» (screens.yaml OperationsStockMovements, detail-dialog `dialog-xl`, chỉ đọc; F-15-09 M2, R-15-09-21…23).
// Dải thông tin gọn (`ct-info`): Đơn vị · Kỳ · Kho · Tồn đầu kỳ · Tồn cuối kỳ; bảng phân trang máy chủ (GET GetStockMovements, quyền Detail; sắp Date rồi Id); cột Ghi chú CHỈ ở màn (decisions #14).

import { ChangeDetectionStrategy, Component, Inject, Injector } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import type { SimpleTableColumn } from '@ui/simple-table';
import { Observable } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import type { CtInfoOption } from '@ui/forms/ct-info/ct-info.model';
import { ApiResponseData } from '@core/models/app.model';
import { formatNumberText, resolveNumberLocale } from '@core/utils/number-format.util';
import { OperationsReportStockMovementRowDTO } from '../operations-report.model';
import { OperationsReportService } from '../operations-report.service';
import { stockMovementColumns } from '../parts/operations-report-columns';
import { OperationsReportDetailData, OperationsReportDetailDialogBase } from '../parts/operations-report-detail-dialog.base';

/** Dữ liệu mở hộp: tham số GET (`stockMovementsQuery`) + chữ của dải thông tin. */
export interface OperationsReportStockMovementsData extends OperationsReportDetailData {
  productName: string;
  productCode: string;
  unitName: string;
  from: string;
  to: string;
  warehouse: string;
  opening: number;
  closing: number;
}

@Component({
  selector: 'app-operations-report-stock-movements',
  templateUrl: './operations-report-stock-movements.component.html',
  imports: [SharedModule, GErrorStateComponent, GSkeletonComponent],
  providers: [OperationsReportService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class OperationsReportStockMovementsComponent extends OperationsReportDetailDialogBase<OperationsReportStockMovementRowDTO> {
  readonly columns: SimpleTableColumn<OperationsReportStockMovementRowDTO>[];
  /** Khoá dòng cho `g-simple-table` (review UX 2026-12-24 S4): vẽ lại đúng dòng khi đổi trang / nạp lại. */
  readonly trackRow = (_index: number, row: OperationsReportStockMovementRowDTO): unknown => row.id;

  /** Dựng cột bảng biến động kho; cột «Giao dịch liên kết» hiện chữ «Có» đã dịch (không hiện mã #id). */
  constructor(
    dialogRef: MatDialogRef<OperationsReportStockMovementsComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: { dto: OperationsReportStockMovementsData; modulePrefix: string; roleKey: any; moduleName?: string },
    injector: Injector,
  ) {
    super(injector, dialogRef);
    this.columns = stockMovementColumns(this.translate.instant('operations-report.stock.linkedYes'));
  }

  /** GET GetStockMovements. */
  protected read(params: Record<string, unknown>): Observable<ApiResponseData<OperationsReportStockMovementRowDTO[]>> { return this.service.stockMovements(params); }

  /** Tiêu đề «Biến động kho của [Tên] ([Mã])». */
  get titleText(): string { return this.translate.instant('operations-report.stock.movementsTitle', { name: this.data.dto.productName, code: this.data.dto.productCode }); }

  /** Dải thông tin gọn của hộp. */
  get info(): CtInfoOption[] {
    const d = this.data.dto;
    const locale = resolveNumberLocale(this.translate.getCurrentLang());
    const q = (n: number) => formatNumberText(n, locale, { min: 0, max: 3 });
    const t = (k: string) => this.translate.instant(`operations-report.${k}`);
    return [
      { label: t('col.unitName'), value: d.unitName || null, isTranslate: false },
      { label: t('range'), value: `${d.from} – ${d.to}`, isTranslate: false },
      { label: t('col.warehouseName'), value: d.warehouse || t('stock.allWarehouses'), isTranslate: false },
      { label: t('col.opening'), value: q(d.opening), isTranslate: false },
      { label: t('col.closing'), value: q(d.closing), isTranslate: false },
    ];
  }
}
