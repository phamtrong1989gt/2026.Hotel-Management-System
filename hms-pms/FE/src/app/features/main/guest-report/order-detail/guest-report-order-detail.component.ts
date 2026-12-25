// order-detail/guest-report-order-detail.component.ts — M7 «Chi tiết giao dịch của đơn» (screens.yaml OrderDetail, detail-dialog `dialog-fullscreen`, chỉ đọc; F-15-19 VIEW_DETAIL — quyền Detail).
// MỌI giao dịch của đơn (không lọc trang — R-15-19-26) qua GET GetOrderDetail, PHÂN TRANG Ở MÁY CHỦ (20 · 50 · 100, mặc định 50 — R-15-19-36), cùng mốc đọc của lần Xem; dải tổng theo nhóm trên TOÀN bộ
// giao dịch của đơn (R-15-19-27). Số tiền giữ DẤU LƯU (R-15-19-25). Lỗi ⇒ g-error-state + «Thử lại» trong hộp; đổi khách sạn ⇒ đóng hộp (lessons #25). Footer chỉ «Đóng»; không Xuất / In.

import { ChangeDetectionStrategy, Component, DestroyRef, Inject, Injector, OnInit } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { PageEvent } from '@angular/material/paginator';
import { Subscription } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { formatNumberText, resolveNumberLocale } from '@core/utils/number-format.util';
import { GUEST_REPORT_PAGE_SIZE, GUEST_REPORT_PAGE_SIZES, GuestReportOrderDetailDTO, GuestReportOrderDetailRowDTO } from '../guest-report.model';
import { GuestReportService } from '../guest-report.service';
import { sttOffset } from '../guest-report.util';
import { orderDetailColumns } from '../parts/guest-report-columns';
import type { ContextChange } from '@core/services/role-context.service';
import { sameHotel } from '../../../shared/catalog-edit-stamp.util';

/** Dữ liệu mở hộp: mã đơn, mã đặt phòng (tiêu đề), mốc đọc của lần Xem. */
export interface GuestReportOrderDetailData { reservationId: number; bookingReference: string; readMark: number | null; }

@Component({
  selector: 'app-guest-report-order-detail',
  templateUrl: './guest-report-order-detail.component.html',
  imports: [SharedModule, GErrorStateComponent, GSkeletonComponent],
  providers: [GuestReportService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class GuestReportOrderDetailComponent extends BaseDialogModuleComponent<GuestReportOrderDetailData, never, GuestReportService> implements OnInit {
  override moduleName = 'GuestReport';
  override modulePrefix = 'guest-report';

  readonly columns = orderDetailColumns();
  /** Khoá dòng cho `g-simple-table` (review UX 2026-12-24 S4): vẽ lại đúng dòng khi đổi trang / nạp lại. */
  readonly trackRow = (_index: number, row: GuestReportOrderDetailRowDTO): unknown => row.id;
  readonly pageSizeOptions = [...GUEST_REPORT_PAGE_SIZES];
  detail: GuestReportOrderDetailDTO | null = null;
  pageIndex = 1;
  pageSize = GUEST_REPORT_PAGE_SIZE;
  state: 'loading' | 'ready' | 'error' = 'loading';
  errorMessage = '';
  private sub?: Subscription;

  /** Gắn GuestReportService + dialogRef vào lớp nền; form rỗng vì hộp chỉ đọc; huỷ lượt đọc đang bay khi đóng hộp. */
  constructor(
    dialogRef: MatDialogRef<GuestReportOrderDetailComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: { dto: GuestReportOrderDetailData; modulePrefix: string; roleKey: any; moduleName?: string },
    injector: Injector,
  ) {
    super(injector, GuestReportService, dialogRef as MatDialogRef<any>);
    this.form = this.fb.group({});
    injector.get(DestroyRef).onDestroy(() => this.sub?.unsubscribe());
  }

  /** Mở hộp ⇒ đọc trang 1. */
  ngOnInit() { this.load(); }

  /** Khách sạn lúc mở hộp. */
  private readonly openedHotel = this.roleContext.currentDepartment;

  /** Đổi khách sạn giữa chừng ⇒ đóng hộp (lessons #25). Lõi đồng bộ danh mục hay làm mới tài khoản CÙNG khách sạn thì GIỮ hộp — không làm mất phần đang nhập. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account' && !sameHotel(this.openedHotel, this.roleContext.currentDepartment)) this.close();
  }

  /** Tiêu đề «Giao dịch của đơn [Mã]». */
  get titleText(): string { return this.translate.instant('guest-report.orders.detailTitle', { code: this.data.dto.bookingReference }); }

  /** Số thứ tự bắt đầu của trang. */
  get sttStart(): number { return sttOffset(this.pageIndex, this.pageSize); }

  /** Chữ số tiền (dấu lưu). */
  money(value: number): string { return formatNumberText(value, resolveNumberLocale(this.translate.getCurrentLang()), { min: 0, max: 0 }); }

  /** Đọc một trang (lượt mới huỷ lượt cũ). */
  load(): void {
    this.sub?.unsubscribe();
    this.state = 'loading';
    const params: Record<string, unknown> = { reservationId: this.data.dto.reservationId, pageIndex: this.pageIndex, pageSize: this.pageSize };
    if (this.data.dto.readMark != null) params['readMark'] = this.data.dto.readMark;
    this.sub = this.service.orderDetail(params).subscribe({
      next: (res) => {
        const outcome = this.responseAdapter.mutation(res);
        this.detail = outcome.ok ? this.responseAdapter.payload<GuestReportOrderDetailDTO>(res) ?? null : null;
        this.state = this.detail ? 'ready' : 'error';
        this.errorMessage = this.detail ? '' : outcome.message || this.translate.instant('guest-report.loadFailed');
        this.cdr.markForCheck();
      },
      error: () => {
        this.state = 'error';
        this.errorMessage = this.translate.instant('guest-report.loadFailed');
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
