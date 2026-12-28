// guests/guest-report-guests.component.ts — M1 «Khách theo quốc tịch và hạng khách» (screens.yaml GuestsByNationality, analytics-dashboard chỉ đọc; F-15-14). Route `guest-report` (RouterLink sso-114).
// Hàng lọc: Khoảng ngày (mặc định đầu tháng … D) · Xem theo (Theo quốc tịch | Theo hạng khách — `ct-choice-group`). Khối tổng hợp 5 ô (R-15-14-21) + bảng có hàng Tổng. KHÔNG ô tìm khách,
// KHÔNG hộp chi tiết, KHÔNG họ tên (R-15-14-8, 30).

import { ChangeDetectionStrategy, Component, Injector, OnInit } from '@angular/core';
import { Observable } from 'rxjs';
import type { SimpleTableColumn } from '@ui/simple-table';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { ApiResponseData } from '@core/models/app.model';
import { HoldHeightDirective } from '../../../shared/hold-height.directive';
import { GUEST_REPORT_KIND, GuestReportFilter, GuestReportGuestPageDTO, GuestReportGuestRowDTO } from '../guest-report.model';
import { GuestReportService } from '../guest-report.service';
import { buildQuery } from '../guest-report.util';
import { GuestReportPageBase } from '../parts/guest-report-page.base';
import { guestColumns } from '../parts/guest-report-columns';
import { GuestReportTabsComponent } from '../parts/guest-report-tabs.component';
import { GuestReportToolbarComponent } from '../parts/guest-report-toolbar.component';
import { GuestReportPrintComponent } from '../parts/guest-report-print.component';

@Component({
  selector: 'app-guest-report-guests',
  templateUrl: './guest-report-guests.component.html',
  imports: [SharedModule, GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent, HoldHeightDirective, GuestReportTabsComponent, GuestReportToolbarComponent, GuestReportPrintComponent],
  providers: [GuestReportService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class GuestReportGuestsComponent extends GuestReportPageBase<GuestReportGuestRowDTO> implements OnInit {
  readonly kind = GUEST_REPORT_KIND.GuestsByNationality;

  /** Ô Xem theo (0 Theo quốc tịch · 1 Theo hạng khách). */
  viewModeOptions: { id: number; name: string }[] = [];
  private columnsCache: { viewMode: number; cols: SimpleTableColumn<GuestReportGuestRowDTO>[] } | null = null;

  constructor(injector: Injector) {
    super(injector);
  }

  /** Dựng nhãn ô Xem theo rồi khởi tạo lớp nền. */
  override ngOnInit() {
    this.viewModeOptions = [0, 1].map((id) => ({ id, name: this.translate.instant(`guest-report.guests.viewModes.${id}`) }));
    super.ngOnInit();
  }

  /** GET GetGuestsByNationality. */
  protected readPage(applied: GuestReportFilter, pageIndex: number, pageSize: number): Observable<ApiResponseData<unknown>> {
    return this.service.guests(buildQuery(this.kind, applied, pageIndex, pageSize));
  }

  /** Kết quả của lần đọc. */
  get report(): GuestReportGuestPageDTO | null { return this.result as unknown as GuestReportGuestPageDTO | null; }

  /** Cột theo Xem theo của LẦN XEM. */
  get columns(): SimpleTableColumn<GuestReportGuestRowDTO>[] {
    const viewMode = this.applied?.viewMode ?? 0;
    if (this.columnsCache?.viewMode !== viewMode) {
      this.columnsCache = { viewMode, cols: guestColumns(viewMode, { yes: this.translate.instant('guest-report.yes'), no: this.translate.instant('guest-report.no') }) };
    }
    return this.columnsCache.cols;
  }

  /** Năm ô của khối tổng hợp (R-15-14-21). */
  get summaryTiles(): { key: string; value: number | null }[] {
    const s = this.report?.summary;
    return [
      { key: 'guest-report.guests.domestic', value: s?.domestic ?? null }, { key: 'guest-report.guests.foreign', value: s?.foreign ?? null }, { key: 'guest-report.guests.anonymized', value: s?.anonymized ?? null },
      { key: 'guest-report.guests.totalGuests', value: s?.totalGuests ?? null }, { key: 'guest-report.guests.staysWithoutGuest', value: s?.staysWithoutGuest ?? null },
    ];
  }
}
