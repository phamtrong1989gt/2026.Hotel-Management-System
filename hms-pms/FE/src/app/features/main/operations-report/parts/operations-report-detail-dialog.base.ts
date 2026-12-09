// parts/operations-report-detail-dialog.base.ts — LỚP NỀN của bốn hộp chi tiết CHỈ ĐỌC (M2 tiền cọc · M3 công nợ đối tác · M5 phòng-đơn của đơn · M8 biến động kho — detail-dialog, footer chỉ «Đóng»).
// Đọc bằng tham số GET ĐÃ DỰNG ở màn cha từ bộ lọc ĐÃ ÁP (lessons #14), phân trang máy chủ 50 dòng (20 · 50 · 100) khi hộp có phân trang; lượt mới huỷ lượt cũ; lỗi ⇒ `g-error-state` + «Thử lại»
// trong hộp; đổi khách sạn / tài khoản ⇒ đóng hộp (lessons #25). Kế thừa BaseDialogModuleComponent của lõi (form rỗng — hộp không ghi).

import { DestroyRef, Directive, Injector, OnInit } from '@angular/core';
import { MatDialogRef } from '@angular/material/dialog';
import { PageEvent } from '@angular/material/paginator';
import { Observable, Subscription } from 'rxjs';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { ApiResponseData } from '@core/models/app.model';
import { OPERATIONS_REPORT_PAGE_SIZE, OPERATIONS_REPORT_PAGE_SIZES } from '../operations-report.model';
import { OperationsReportService } from '../operations-report.service';
import { sttOffset } from '../operations-report.util';
import type { ContextChange } from '@core/services/role-context.service';
import { sameHotel } from '../../../shared/catalog-edit-stamp.util';

/** Dữ liệu mở hộp: tham số GET đã dựng ở màn cha + chữ cho tiêu đề. */
export interface OperationsReportDetailData { query: Record<string, unknown>; [extra: string]: unknown; }

@Directive()
export abstract class OperationsReportDetailDialogBase<Row> extends BaseDialogModuleComponent<OperationsReportDetailData, never, OperationsReportService> implements OnInit {
  override moduleName = 'OperationsReport';
  override modulePrefix = 'operations-report';

  readonly pageSizeOptions = [...OPERATIONS_REPORT_PAGE_SIZES];
  rows: Row[] = [];
  total = 0;
  pageIndex = 1;
  pageSize = OPERATIONS_REPORT_PAGE_SIZE;
  state: 'loading' | 'ready' | 'error' = 'loading';
  errorMessage = '';
  private sub?: Subscription;

  /** Hộp có phân trang máy chủ không (M2 không — một đơn ít bill). */
  protected readonly paged: boolean = true;

  /** Gắn service + dialogRef vào lớp nền; form rỗng vì hộp chỉ đọc; huỷ lượt đọc đang bay khi đóng hộp. */
  constructor(injector: Injector, dialogRef: MatDialogRef<unknown>) {
    super(injector, OperationsReportService, dialogRef as MatDialogRef<any>);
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

  /** Endpoint đọc của hộp. */
  protected abstract read(params: Record<string, unknown>): Observable<ApiResponseData<Row[]>>;

  /** Số thứ tự bắt đầu của trang. */
  get sttStart(): number { return this.paged ? sttOffset(this.pageIndex, this.pageSize) : 0; }

  /** Đọc một trang (lượt mới huỷ lượt cũ); hộp không phân trang ⇒ gửi đúng tham số đã dựng. */
  load(): void {
    this.sub?.unsubscribe();
    this.state = 'loading';
    const params = this.paged ? { ...this.data.dto.query, pageIndex: this.pageIndex, pageSize: this.pageSize } : { ...this.data.dto.query };
    this.sub = this.read(params).subscribe({
      next: (res) => {
        const outcome = this.responseAdapter.mutation(res);
        if (!outcome.ok) {
          this.state = 'error';
          this.errorMessage = outcome.message || this.translate.instant('operations-report.loadFailed');
        } else if (this.paged) {
          const paged = this.responseAdapter.paged<Row>(res);
          this.rows = paged.rows;
          this.total = paged.total;
          this.state = 'ready';
        } else {
          this.rows = this.responseAdapter.payload<Row[]>(res) ?? [];
          this.total = this.rows.length;
          this.state = 'ready';
        }
        this.cdr.markForCheck();
      },
      error: () => {
        this.state = 'error';
        this.errorMessage = this.translate.instant('operations-report.loadFailed');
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
