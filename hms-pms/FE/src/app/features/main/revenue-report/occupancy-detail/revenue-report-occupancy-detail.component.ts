// occupancy-detail/revenue-report-occupancy-detail.component.ts — M2 «Phòng bán ngày X» (screens.yaml RevenueOccupancyDetail, detail-dialog `dialog-xl`, chỉ đọc; F-15-01 M2, R-15-01-28…31).
// Bảng tám cột phân trang MÁY CHỦ (GET GetOccupancyDetail, quyền Detail; 50 dòng, chọn 20 · 50 · 100); cùng Loại phòng của lần Xem; KHÔNG số giấy tờ (R-15-01-30). Footer chỉ «Đóng» (hộp xl có footer).
// Mã đặt phòng chỉ là chữ (UI-15-01-13 — xem đơn ở MOD-06). Đổi khách sạn / tài khoản ⇒ đóng hộp (lessons #25).

import { ChangeDetectionStrategy, Component, DestroyRef, Inject, Injector, OnInit } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { PageEvent } from '@angular/material/paginator';
import { Subscription } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { REVENUE_REPORT_PAGE_SIZE, REVENUE_REPORT_PAGE_SIZES, RevenueReportOccupancyDetailRowDTO } from '../revenue-report.model';
import { RevenueReportService } from '../revenue-report.service';
import { sttOffset } from '../revenue-report.util';
import { occupancyDetailColumns } from '../parts/revenue-report-columns';
import type { ContextChange } from '@core/services/role-context.service';
import { sameHotel } from '../../../shared/catalog-edit-stamp.util';

/** Dữ liệu mở hộp: tham số GET đã dựng (`occupancyDetailQuery`), ngày «dd/MM/yyyy», số Phòng bán của dòng. */
export interface RevenueReportOccupancyDetailData { query: Record<string, unknown>; day: string; sold: number; }

@Component({
  selector: 'app-revenue-report-occupancy-detail',
  templateUrl: './revenue-report-occupancy-detail.component.html',
  imports: [SharedModule, GErrorStateComponent, GSkeletonComponent],
  providers: [RevenueReportService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class RevenueReportOccupancyDetailComponent extends BaseDialogModuleComponent<RevenueReportOccupancyDetailData, never, RevenueReportService> implements OnInit {
  override moduleName = 'RevenueReport';
  override modulePrefix = 'revenue-report';

  readonly columns = occupancyDetailColumns();
  /** Khoá dòng cho `g-simple-table` (review UX 2026-12-24 S4): vẽ lại đúng dòng khi đổi trang / nạp lại. */
  readonly trackRow = (_index: number, row: RevenueReportOccupancyDetailRowDTO): unknown => row.reservationRoomId;
  readonly pageSizeOptions = [...REVENUE_REPORT_PAGE_SIZES];
  rows: RevenueReportOccupancyDetailRowDTO[] = [];
  total = 0;
  pageIndex = 1;
  pageSize = REVENUE_REPORT_PAGE_SIZE;
  state: 'loading' | 'ready' | 'error' = 'loading';
  errorMessage = '';
  private sub?: Subscription;

  /** Gắn service + dialogRef vào lớp nền; form rỗng vì hộp chỉ đọc; huỷ lượt đọc đang bay khi đóng hộp. */
  constructor(
    dialogRef: MatDialogRef<RevenueReportOccupancyDetailComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: { dto: RevenueReportOccupancyDetailData; modulePrefix: string; roleKey: any; moduleName?: string },
    injector: Injector,
  ) {
    super(injector, RevenueReportService, dialogRef);
    this.form = this.fb.group({});
    injector.get(DestroyRef).onDestroy(() => this.sub?.unsubscribe());
  }

  /** Mở hộp ⇒ đọc trang 1 (GET GetOccupancyDetail). */
  ngOnInit() { this.load(); }

  /** Khách sạn lúc mở hộp. */
  private readonly openedHotel = this.roleContext.currentDepartment;

  /** Đổi khách sạn giữa chừng ⇒ đóng hộp (lessons #25). Lõi đồng bộ danh mục hay làm mới tài khoản CÙNG khách sạn thì GIỮ hộp — không làm mất phần đang nhập. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account' && !sameHotel(this.openedHotel, this.roleContext.currentDepartment)) this.close();
  }

  /** Tiêu đề «Phòng bán ngày dd/MM/yyyy». */
  get titleText(): string { return this.translate.instant('revenue-report.occupancy.detailTitle', { day: this.data.dto.day }); }

  /** Số thứ tự bắt đầu của trang. */
  get sttStart(): number { return sttOffset(this.pageIndex, this.pageSize); }

  /** Đọc một trang (lượt mới huỷ lượt cũ). */
  load(): void {
    this.sub?.unsubscribe();
    this.state = 'loading';
    this.sub = this.service.occupancyDetail({ ...this.data.dto.query, pageIndex: this.pageIndex, pageSize: this.pageSize }).subscribe({
      next: (res) => {
        const outcome = this.responseAdapter.mutation(res);
        if (!outcome.ok) {
          this.state = 'error';
          this.errorMessage = outcome.message || this.translate.instant('revenue-report.loadFailed');
        } else {
          const paged = this.responseAdapter.paged<RevenueReportOccupancyDetailRowDTO>(res);
          this.rows = paged.rows;
          this.total = paged.total;
          this.state = 'ready';
        }
        this.cdr.markForCheck();
      },
      error: () => {
        this.state = 'error';
        this.errorMessage = this.translate.instant('revenue-report.loadFailed');
        this.cdr.markForCheck();
      },
    });
  }

  /** Đổi trang / cỡ trang. */
  onPage(e: PageEvent): void {
    this.pageIndex = e.pageSize !== this.pageSize ? 1 : e.pageIndex + 1;
    this.pageSize = e.pageSize;
    this.load();
  }
}
