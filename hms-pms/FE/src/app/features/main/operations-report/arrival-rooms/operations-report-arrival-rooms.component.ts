// arrival-rooms/operations-report-arrival-rooms.component.ts — M5 «Phòng-đơn của [Mã đặt phòng]» (screens.yaml OperationsArrivalRooms, detail-dialog `dialog-xl`, chỉ đọc; F-15-06 M2, R-15-06-23).
// Chỉ khi bật Gom theo đơn: phòng-đơn khớp bộ lọc M4 ĐÃ ÁP của MỘT đơn (GET GetArrivalDepartureRooms, quyền Index), cột như chế độ thường, phân trang máy chủ 50 dòng; mỗi dòng giữ «Mở đơn».

import { ChangeDetectionStrategy, Component, Inject, Injector } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { Observable } from 'rxjs';
import type { SimpleTableColumn } from '@ui/simple-table';
import { SharedModule } from '@ui/shared.module';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { ApiResponseData } from '@core/models/app.model';
import { OperationsReportArrivalRowDTO } from '../operations-report.model';
import { OperationsReportService } from '../operations-report.service';
import { arrivalColumns } from '../parts/operations-report-columns';
import { OperationsReportDetailData, OperationsReportDetailDialogBase } from '../parts/operations-report-detail-dialog.base';

/** Dữ liệu mở hộp: tham số GET (`arrivalRoomsQuery`), mã đặt phòng, người đặt, thẻ của lần Xem, quyền + hàm «Mở đơn» của màn cha. */
export interface OperationsReportArrivalRoomsData extends OperationsReportDetailData {
  bookingReference: string;
  ordererFullName: string;
  tab: number;
  reservationAllowed: boolean;
  openReservation: (row: { reservationId: number }) => void;
}

@Component({
  selector: 'app-operations-report-arrival-rooms',
  templateUrl: './operations-report-arrival-rooms.component.html',
  imports: [SharedModule, GErrorStateComponent, GSkeletonComponent],
  providers: [OperationsReportService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class OperationsReportArrivalRoomsComponent extends OperationsReportDetailDialogBase<OperationsReportArrivalRowDTO> {
  readonly columns: SimpleTableColumn<OperationsReportArrivalRowDTO>[];
  /** Khoá dòng cho `g-simple-table` (review UX 2026-12-24 S4): vẽ lại đúng dòng khi đổi trang / nạp lại. */
  readonly trackRow = (_index: number, row: OperationsReportArrivalRowDTO): unknown => row.reservationRoomId;

  /** Gắn service + dialogRef vào lớp nền; dựng cột chế độ thường theo thẻ (Khách đến / Khách đi) của lần Xem, KHÔNG cột Buồng phòng (hộp không mang cờ ShowHousekeeping). */
  constructor(
    dialogRef: MatDialogRef<OperationsReportArrivalRoomsComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: { dto: OperationsReportArrivalRoomsData; modulePrefix: string; roleKey: any; moduleName?: string },
    injector: Injector,
  ) {
    super(injector, dialogRef);
    this.columns = arrivalColumns(data.dto.tab, false);
  }

  /** GET GetArrivalDepartureRooms. */
  protected read(params: Record<string, unknown>): Observable<ApiResponseData<OperationsReportArrivalRowDTO[]>> { return this.service.arrivalDepartureRooms(params); }

  /** Tiêu đề «Phòng-đơn của [Mã đặt phòng] · [Người đặt]». */
  get titleText(): string { return this.translate.instant('operations-report.arrival.roomsTitle', { code: this.data.dto.bookingReference, name: this.data.dto.ordererFullName }); }

  /** «Mở đơn» của dòng (hàm của màn cha). */
  open(row: OperationsReportArrivalRowDTO): void { if (this.data.dto.reservationAllowed) this.data.dto.openReservation(row); }
}
