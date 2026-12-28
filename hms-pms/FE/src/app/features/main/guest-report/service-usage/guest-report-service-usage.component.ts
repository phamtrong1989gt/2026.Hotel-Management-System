// service-usage/guest-report-service-usage.component.ts — M4 «Danh sách dịch vụ sử dụng» (screens.yaml ServiceUsage, analytics-dashboard chỉ đọc; F-15-17). Route `guest-report/service-usage`.
// Hàng lọc: Khoảng ngày · Loại dịch vụ / Dịch vụ (Nature Revenue, chọn nhiều; ô Dịch vụ theo ô Loại — R-15-17-8) · Mã đơn hoặc số phòng (≤ 50) · Người ghi (nhập MÃ người dùng, cách nhau dấu phẩy —
// OQ-M15-046 chờ lõi, ui-debt.md) · hộp «Gồm giao dịch đã huỷ và dòng đảo dấu». Lần Xem đầu: hàng Tổng + dải lệch (R-15-17-20, 24, 30); LẬT TRANG gửi lại ReadMark và GIỮ hàng Tổng của lần đầu.
// Dòng con sản phẩm hiện dưới tên dịch vụ (không gọi thêm máy chủ — R-15-17-26). Ghi chú hiện ở màn, KHÔNG vào Xuất / In (OQ-M15-043).

import { ChangeDetectionStrategy, Component, Injector } from '@angular/core';
import { Observable } from 'rxjs';
import type { SimpleTableColumn } from '@ui/simple-table';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { ApiResponseData } from '@core/models/app.model';
import { HoldHeightDirective } from '../../../shared/hold-height.directive';
import { GUEST_REPORT_KIND, GuestReportContextDTO, GuestReportFilter, GuestReportServiceUsagePageDTO, GuestReportServiceUsageRowDTO } from '../guest-report.model';
import { GuestReportService } from '../guest-report.service';
import { buildQuery, keepIds, toChoices, toIds } from '../guest-report.util';
import { GuestReportPageBase, GuestReportResult } from '../parts/guest-report-page.base';
import { usageColumns } from '../parts/guest-report-columns';
import { GuestReportTabsComponent } from '../parts/guest-report-tabs.component';
import { GuestReportToolbarComponent } from '../parts/guest-report-toolbar.component';
import { GuestReportPrintComponent } from '../parts/guest-report-print.component';

@Component({
  selector: 'app-guest-report-service-usage',
  templateUrl: './guest-report-service-usage.component.html',
  imports: [SharedModule, GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent, HoldHeightDirective, GuestReportTabsComponent, GuestReportToolbarComponent, GuestReportPrintComponent],
  providers: [GuestReportService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class GuestReportServiceUsageComponent extends GuestReportPageBase<GuestReportServiceUsageRowDTO> {
  readonly kind = GUEST_REPORT_KIND.ServiceUsage;

  /** Ô Loại dịch vụ (Nature Revenue). */
  serviceTypeOptions: { id: number; name: string }[] = [];
  /** Ô Dịch vụ (chỉ dịch vụ thuộc các loại đã chọn). */
  serviceOptions: { id: number; name: string }[] = [];
  /** Chữ ô Người ghi đang gõ (mã cách nhau dấu phẩy). */
  usersText = '';
  /** Mốc đọc của lần Xem (lật trang gửi lại — R-15-17-30). */
  private readMark: number | null = null;
  private columnsCache: SimpleTableColumn<GuestReportServiceUsageRowDTO>[] | null = null;

  constructor(injector: Injector) {
    super(injector);
  }

  /** GET GetServiceUsage — lần đầu KHÔNG mốc (tính hàng Tổng), lật trang gửi mốc của lần đầu. */
  protected readPage(applied: GuestReportFilter, pageIndex: number, pageSize: number): Observable<ApiResponseData<unknown>> {
    return this.service.serviceUsage(buildQuery(this.kind, applied, pageIndex, pageSize, this.readMark));
  }

  /** Lần đầu: ghi mốc + hàng Tổng + dải lệch; lật trang: GIỮ hàng Tổng / dải lệch của lần đầu, chỉ thay dòng. */
  protected override mergeResult(page: GuestReportResult | null): GuestReportResult | null {
    if (!page) return null;
    const next = page as unknown as GuestReportServiceUsagePageDTO;
    const prev = this.result as unknown as GuestReportServiceUsagePageDTO | null;
    if (this.readMark === null) {
      this.readMark = next.header?.readMark ?? null;
      return page;
    }
    return { ...next, total: prev?.total ?? null, mismatchCount: prev?.mismatchCount ?? 0, mismatchAmount: prev?.mismatchAmount ?? 0, mismatches: prev?.mismatches ?? [], header: prev?.header ?? next.header } as unknown as GuestReportResult;
  }

  /** «Xem» ⇒ mốc mới (R-15-17-30). */
  protected override onView(): void {
    this.readMark = null;
    super.onView();
  }

  /** Đổi khách sạn ⇒ bỏ mốc. */
  protected override resetOnContext(): void { this.readMark = null; this.usersText = ''; }

  /** Nạp ô Loại dịch vụ / Dịch vụ theo khách sạn. */
  protected override afterContext(ctx: GuestReportContextDTO): void {
    this.serviceTypeOptions = toChoices(ctx.serviceTypes, this.translate.instant('guest-report.stopped'));
    this.refreshServices();
  }

  /** Đổi ô Loại dịch vụ ⇒ ô Dịch vụ chỉ còn dịch vụ của các loại đã chọn, bỏ dịch vụ không còn thuộc (R-15-17-8). */
  setServiceTypes(value: unknown): void {
    this.setIds('serviceTypeIds', value);
    this.refreshServices();
    this.setField('serviceIds', keepIds(this.filter.serviceIds, this.serviceOptions));
  }

  /** Ô Người ghi: chữ «7, 12» ⇒ danh sách mã (≤ 100 — lỗi bộ lọc khi vượt). */
  setUsers(value: unknown): void {
    this.usersText = typeof value === 'string' ? value : '';
    this.setField('createdUserIds', toIds(this.usersText));
  }

  /** «Đặt lại bộ lọc» ⇒ xoá cả chữ ô Người ghi. */
  override resetFilter(): void {
    super.resetFilter();
    this.usersText = '';
    this.refreshServices();
  }

  /** Dựng lại ô Dịch vụ: chỉ dịch vụ Nature Revenue thuộc các loại đang chọn (mọi loại khi ô Loại trống — R-15-17-8). */
  private refreshServices(): void {
    this.serviceOptions = toChoices(this.context?.revenueServices, this.translate.instant('guest-report.stopped'), this.filter.serviceTypeIds);
  }

  /** Kết quả (dòng của trang + hàng Tổng / dải lệch của lần Xem). */
  get report(): GuestReportServiceUsagePageDTO | null { return this.result as unknown as GuestReportServiceUsagePageDTO | null; }

  /** Cột (Ghi chú CHỈ ở màn). */
  get columns(): SimpleTableColumn<GuestReportServiceUsageRowDTO>[] {
    this.columnsCache ??= usageColumns({ yes: this.translate.instant('guest-report.yes'), no: this.translate.instant('guest-report.no') });
    return this.columnsCache;
  }
}
