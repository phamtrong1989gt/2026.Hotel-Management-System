// stay/guest-report-stay.component.ts — M3 «Số đêm lưu trú trung bình và số khách» (screens.yaml StayLength, analytics-dashboard chỉ đọc; F-15-16). Route `guest-report/stay-length`.
// Hàng lọc: Khoảng ngày (ngày TRẢ phòng) · Loại phòng chọn nhiều. Bảng theo loại phòng + hàng Tổng (tổng ÷ tổng — R-15-16-16); dòng «Phòng-đơn thuê giờ không tính: N» là chú thích máy chủ.

import { ChangeDetectionStrategy, Component, Injector } from '@angular/core';
import { Observable } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { ApiResponseData } from '@core/models/app.model';
import { HoldHeightDirective } from '../../../shared/hold-height.directive';
import { GUEST_REPORT_KIND, GuestReportContextDTO, GuestReportFilter, GuestReportStayPageDTO, GuestReportStayRowDTO } from '../guest-report.model';
import { GuestReportService } from '../guest-report.service';
import { buildQuery, toChoices } from '../guest-report.util';
import { GuestReportPageBase } from '../parts/guest-report-page.base';
import { stayColumns } from '../parts/guest-report-columns';
import { GuestReportTabsComponent } from '../parts/guest-report-tabs.component';
import { GuestReportToolbarComponent } from '../parts/guest-report-toolbar.component';
import { GuestReportPrintComponent } from '../parts/guest-report-print.component';

@Component({
  selector: 'app-guest-report-stay',
  templateUrl: './guest-report-stay.component.html',
  imports: [SharedModule, GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent, HoldHeightDirective, GuestReportTabsComponent, GuestReportToolbarComponent, GuestReportPrintComponent],
  providers: [GuestReportService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class GuestReportStayComponent extends GuestReportPageBase<GuestReportStayRowDTO> {
  readonly kind = GUEST_REPORT_KIND.StayLength;
  readonly columns = stayColumns();

  /** Ô Loại phòng (kể cả Ngừng sử dụng). */
  roomTypeOptions: { id: number; name: string }[] = [];

  constructor(injector: Injector) {
    super(injector);
  }

  /** GET GetStayLength. */
  protected readPage(applied: GuestReportFilter, pageIndex: number, pageSize: number): Observable<ApiResponseData<unknown>> {
    return this.service.stayLength(buildQuery(this.kind, applied, pageIndex, pageSize));
  }

  /** Nạp ô Loại phòng theo khách sạn. */
  protected override afterContext(ctx: GuestReportContextDTO): void {
    this.roomTypeOptions = toChoices(ctx.roomTypes, this.translate.instant('guest-report.stopped'));
  }

  /** Kết quả của lần đọc. */
  get report(): GuestReportStayPageDTO | null { return this.result as unknown as GuestReportStayPageDTO | null; }

  /** «Chọn tất cả» loại phòng. */
  selectAllRoomTypes(): void { this.setIds('roomTypeIds', this.roomTypeOptions.map((o) => o.id)); }
}
