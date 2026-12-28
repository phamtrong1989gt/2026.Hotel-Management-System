// cancel/guest-report-cancel.component.ts — M2 «Tỷ lệ huỷ và NoShow» (screens.yaml CancelNoShow, analytics-dashboard chỉ đọc; F-15-15). Route `guest-report/cancel-no-show`.
// Hàng lọc: Khoảng ngày · Xem theo (Theo loại phòng | Theo nhóm nguồn khách) · Tính theo (Ngày nhận | Ngày đặt — R-15-15-8, 14) · Loại phòng chọn nhiều (kể cả Ngừng sử dụng kèm nhãn).
// Ghi chú «Tính theo: …» và cảnh báo «chưa cấu hình dịch vụ phí huỷ» là chú thích của máy chủ dưới bảng (R-15-15-14, 20).

import { ChangeDetectionStrategy, Component, Injector, OnInit } from '@angular/core';
import { Observable } from 'rxjs';
import type { SimpleTableColumn } from '@ui/simple-table';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { ApiResponseData } from '@core/models/app.model';
import { HoldHeightDirective } from '../../../shared/hold-height.directive';
import { GUEST_REPORT_KIND, GuestReportCancelPageDTO, GuestReportCancelRowDTO, GuestReportContextDTO, GuestReportFilter } from '../guest-report.model';
import { GuestReportService } from '../guest-report.service';
import { buildQuery, toChoices } from '../guest-report.util';
import { GuestReportPageBase } from '../parts/guest-report-page.base';
import { cancelColumns } from '../parts/guest-report-columns';
import { GuestReportTabsComponent } from '../parts/guest-report-tabs.component';
import { GuestReportToolbarComponent } from '../parts/guest-report-toolbar.component';
import { GuestReportPrintComponent } from '../parts/guest-report-print.component';

@Component({
  selector: 'app-guest-report-cancel',
  templateUrl: './guest-report-cancel.component.html',
  imports: [SharedModule, GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent, HoldHeightDirective, GuestReportTabsComponent, GuestReportToolbarComponent, GuestReportPrintComponent],
  providers: [GuestReportService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class GuestReportCancelComponent extends GuestReportPageBase<GuestReportCancelRowDTO> implements OnInit {
  readonly kind = GUEST_REPORT_KIND.CancelNoShow;

  /** Ô Xem theo (0 Theo loại phòng · 1 Theo nhóm nguồn khách). */
  viewModeOptions: { id: number; name: string }[] = [];
  /** Ô Tính theo (0 Ngày nhận · 1 Ngày đặt). */
  basisOptions: { id: number; name: string }[] = [];
  /** Ô Loại phòng (kể cả Ngừng sử dụng). */
  roomTypeOptions: { id: number; name: string }[] = [];
  private columnsCache: { viewMode: number; cols: SimpleTableColumn<GuestReportCancelRowDTO>[] } | null = null;

  constructor(injector: Injector) {
    super(injector);
  }

  /** Dựng nhãn hai ô chọn rồi khởi tạo lớp nền. */
  override ngOnInit() {
    this.viewModeOptions = [0, 1].map((id) => ({ id, name: this.translate.instant(`guest-report.cancel.viewModes.${id}`) }));
    this.basisOptions = [0, 1].map((id) => ({ id, name: this.translate.instant(`guest-report.cancel.basisModes.${id}`) }));
    super.ngOnInit();
  }

  /** GET GetCancelNoShow. */
  protected readPage(applied: GuestReportFilter, pageIndex: number, pageSize: number): Observable<ApiResponseData<unknown>> {
    return this.service.cancelNoShow(buildQuery(this.kind, applied, pageIndex, pageSize));
  }

  /** Nạp ô Loại phòng theo khách sạn (đổi khách sạn ⇒ ô về trống — R-15-15-2). */
  protected override afterContext(ctx: GuestReportContextDTO): void {
    this.roomTypeOptions = toChoices(ctx.roomTypes, this.translate.instant('guest-report.stopped'));
  }

  /** Kết quả của lần đọc. */
  get report(): GuestReportCancelPageDTO | null { return this.result as unknown as GuestReportCancelPageDTO | null; }

  /** Cột theo Xem theo của LẦN XEM. */
  get columns(): SimpleTableColumn<GuestReportCancelRowDTO>[] {
    const viewMode = this.applied?.viewMode ?? 0;
    if (this.columnsCache?.viewMode !== viewMode) this.columnsCache = { viewMode, cols: cancelColumns(viewMode) };
    return this.columnsCache.cols;
  }

  /** «Chọn tất cả» loại phòng. */
  selectAllRoomTypes(): void { this.setIds('roomTypeIds', this.roomTypeOptions.map((o) => o.id)); }
}
