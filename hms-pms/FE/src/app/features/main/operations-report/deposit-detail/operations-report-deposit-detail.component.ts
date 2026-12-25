// deposit-detail/operations-report-deposit-detail.component.ts — M2 «Tiền cọc của [Mã đặt phòng]» (screens.yaml OperationsDepositDetail, detail-dialog `dialog-md`, chỉ đọc; F-15-05 M2, R-15-05-26).
// Bảng bốn cột (STT · Folio · Trang · Tiền cọc) của MỘT đơn Booked (GET GetDepositDetail, quyền Detail; không phân trang) + hàng Tổng = số của dòng đơn. Footer chỉ «Đóng».

import { ChangeDetectionStrategy, Component, Inject, Injector } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { Observable } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { ApiResponseData } from '@core/models/app.model';
import { OperationsReportDepositBillDTO } from '../operations-report.model';
import { OperationsReportService } from '../operations-report.service';
import { depositBillColumns } from '../parts/operations-report-columns';
import { OperationsReportDetailData, OperationsReportDetailDialogBase } from '../parts/operations-report-detail-dialog.base';

/** Dữ liệu mở hộp: tham số GET (`depositDetailQuery`), mã đặt phòng, Tiền cọc của dòng đơn. */
export interface OperationsReportDepositDetailData extends OperationsReportDetailData { bookingReference: string; deposit: number; }

@Component({
  selector: 'app-operations-report-deposit-detail',
  templateUrl: './operations-report-deposit-detail.component.html',
  imports: [SharedModule, GErrorStateComponent, GSkeletonComponent],
  providers: [OperationsReportService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class OperationsReportDepositDetailComponent extends OperationsReportDetailDialogBase<OperationsReportDepositBillDTO> {
  readonly columns = depositBillColumns();
  /** Khoá dòng cho `g-simple-table` (review UX 2026-12-24 S4): vẽ lại đúng dòng khi đổi trang / nạp lại. */
  readonly trackRow = (_index: number, row: OperationsReportDepositBillDTO): unknown => `${row.folioReservationRoomId ?? 0}:${row.page}`;
  protected override readonly paged = false;

  constructor(
    dialogRef: MatDialogRef<OperationsReportDepositDetailComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: { dto: OperationsReportDepositDetailData; modulePrefix: string; roleKey: any; moduleName?: string },
    injector: Injector,
  ) {
    super(injector, dialogRef);
  }

  /** GET GetDepositDetail. */
  protected read(params: Record<string, unknown>): Observable<ApiResponseData<OperationsReportDepositBillDTO[]>> { return this.service.depositDetail(params); }

  /** Tiêu đề «Tiền cọc của [Mã đặt phòng]». */
  get titleText(): string { return this.translate.instant('operations-report.ledger.depositTitle', { code: this.data.dto.bookingReference }); }

  /** Hàng Tổng = Tiền cọc của dòng đơn (R-15-05-26). */
  get footer(): object { return { deposit: this.data.dto.deposit }; }
}
