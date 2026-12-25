// city-ledger-detail/operations-report-city-ledger-detail.component.ts — M3 «Công nợ của [Đối tác]» (screens.yaml OperationsCityLedgerDetail, detail-dialog `dialog-lg`, chỉ đọc; F-15-05 M3, R-15-05-37).
// Đơn của đối tác có phần còn nợ ≠ 0 tại Đến ngày của LẦN XEM (GET GetCityLedgerDetail, quyền Detail), sắp Phần còn nợ giảm dần, phân trang máy chủ 50 dòng. Footer chỉ «Đóng».

import { ChangeDetectionStrategy, Component, Inject, Injector } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { Observable } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { ApiResponseData } from '@core/models/app.model';
import { OperationsReportCityLedgerDetailRowDTO } from '../operations-report.model';
import { OperationsReportService } from '../operations-report.service';
import { cityLedgerDetailColumns } from '../parts/operations-report-columns';
import { OperationsReportDetailData, OperationsReportDetailDialogBase } from '../parts/operations-report-detail-dialog.base';

/** Dữ liệu mở hộp: tham số GET (`cityLedgerDetailQuery`), tên đối tác, Đến ngày «dd/MM/yyyy». */
export interface OperationsReportCityLedgerDetailData extends OperationsReportDetailData { partnerName: string; asOf: string; }

@Component({
  selector: 'app-operations-report-city-ledger-detail',
  templateUrl: './operations-report-city-ledger-detail.component.html',
  imports: [SharedModule, GErrorStateComponent, GSkeletonComponent],
  providers: [OperationsReportService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class OperationsReportCityLedgerDetailComponent extends OperationsReportDetailDialogBase<OperationsReportCityLedgerDetailRowDTO> {
  readonly columns = cityLedgerDetailColumns();
  /** Khoá dòng cho `g-simple-table` (review UX 2026-12-24 S4): vẽ lại đúng dòng khi đổi trang / nạp lại. */
  readonly trackRow = (_index: number, row: OperationsReportCityLedgerDetailRowDTO): unknown => row.reservationId;

  constructor(
    dialogRef: MatDialogRef<OperationsReportCityLedgerDetailComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: { dto: OperationsReportCityLedgerDetailData; modulePrefix: string; roleKey: any; moduleName?: string },
    injector: Injector,
  ) {
    super(injector, dialogRef);
  }

  /** GET GetCityLedgerDetail. */
  protected read(params: Record<string, unknown>): Observable<ApiResponseData<OperationsReportCityLedgerDetailRowDTO[]>> { return this.service.cityLedgerDetail(params); }

  /** Tiêu đề «Công nợ của [Đối tác]». */
  get titleText(): string { return this.translate.instant('operations-report.ledger.cityTitle', { name: this.data.dto.partnerName }); }
}
