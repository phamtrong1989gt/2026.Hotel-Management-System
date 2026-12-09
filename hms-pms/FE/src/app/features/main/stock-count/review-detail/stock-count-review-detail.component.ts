// review-detail/stock-count-review-detail.component.ts — M5 «Màn phiếu để duyệt» (screens.yaml StockCountReviewDetail, detail-dialog, dialog-fullscreen, KHÔNG footer; F-12-06 M2).
// Đầu hộp: Duyệt (chính) · Từ chối · Lịch sử — chỉ phiếu Chờ duyệt; khoá kèm title khi người xem là người lập / người gửi (R-12-06-4) hoặc phiếu quá ngày (chỉ Duyệt — R-12-06-8).
// Cột trái ct-info đầu phiếu + g-note hướng dẫn (ResolveBlockedMessage của máy chủ — R-12-06-6, 9). Cột phải lưới dòng CHỈ ĐỌC (phân trang máy chủ): tồn lúc bắt đầu đếm · tồn hiện tại (cảnh báo khi khác) · số đếm ·
// lệch hiện tại · giá trị lệch hiện tại · kết quả. Tồn hiện tại của mọi dòng ĐÃ HIỆN được giữ để lệnh Duyệt mang theo (R-12-06-11).
import { ChangeDetectionStrategy, Component, Inject, Injector, OnDestroy, OnInit } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { Subscription, forkJoin } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { pageBtn } from '@ui/base/base-main-module.component';
import type { CtInfoOption } from '@ui/forms/ct-info/ct-info.model';
import { GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { formatMoneyVi } from '@core/utils/money.util';
import {
  STOCK_COUNT_DECIMALS, STOCK_COUNT_LINE_RESULT_KEYS, STOCK_COUNT_PAGE_SIZE, STOCK_COUNT_PAGE_SIZES, STOCK_COUNT_STATUS, STOCK_COUNT_STATUS_PILL, StockCountDTO, StockCountDetailDTO, StockCountLineDTO,
} from '../stock-count.model';
import { StockCountService } from '../stock-count.service';
import { StockCountWriteBase } from '../stock-count.write-base';
import { approveAllowed, approveItems, formatDmy, rejectAllowed } from '../stock-count.util';
import { StockCountResolveComponent, StockCountResolveMode } from '../resolve/stock-count-resolve.component';

export interface StockCountReviewDetailData { dto: Pick<StockCountDTO, 'id'>; modulePrefix: string; roleKey: any; moduleName?: string }

@Component({
  selector: 'app-stock-count-review-detail',
  templateUrl: './stock-count-review-detail.component.html',
  imports: [SharedModule, GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent],
  providers: [StockCountService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class StockCountReviewDetailComponent extends StockCountWriteBase implements OnInit, OnDestroy {
  loadState: 'loading' | 'ready' | 'missing' | 'error' = 'loading';
  errorMessage = '';
  detail: StockCountDetailDTO | null = null;
  info: CtInfoOption[] = [];
  lines: StockCountLineDTO[] = [];
  lineTotal = 0;
  linePage = 1;
  linePageSize = STOCK_COUNT_PAGE_SIZE;
  readonly linePageSizes = STOCK_COUNT_PAGE_SIZES;
  /** Mọi dòng ĐÃ HIỆN ở màn (theo Id) — nguồn ExpectedStock của lệnh Duyệt. */
  private readonly seen = new Map<number, StockCountLineDTO>();
  private loadSubscription?: Subscription;

  /** Gắn dịch vụ Kiểm kê, dựng form và bộ giữ RequestId của hộp. */
  constructor(
    dialogRef: MatDialogRef<StockCountReviewDetailComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: StockCountReviewDetailData,
    injector: Injector,
  ) {
    super(injector, dialogRef);
    this.form = this.fb.group({});
  }

  /** Dựng nhãn / danh mục đã dịch rồi nạp dữ liệu ban đầu. */
  ngOnInit(): void { this.reload(); }

  /** Huỷ lượt đọc còn đang bay khi đóng hộp. */
  ngOnDestroy(): void { this.loadSubscription?.unsubscribe(); }

  /** Tiêu đề hộp «Phiếu kiểm kê [số] · [Kho]» / tiêu đề Duyệt – Từ chối. */
  get titleText(): string { return this.translate.instant('stock-count.form.title', { id: this.data.dto.id, warehouse: this.detail?.warehouseName ?? '' }); }

  /** Phiếu đang Chờ duyệt. */
  get isPending(): boolean { return this.detail?.status === STOCK_COUNT_STATUS.PendingApproval; }

  /** Nút Duyệt bật: phiếu Chờ duyệt, người thứ hai, chưa quá ngày, có quyền Approve. */
  get canApprove(): boolean { return !!this.detail && approveAllowed(this.detail) && this.hasRole(this.data.roleKey?.Approve); }

  /** Nút Từ chối bật: phiếu Chờ duyệt, người thứ hai, có quyền Reject (phiếu quá ngày vẫn Từ chối được). */
  get canReject(): boolean { return !!this.detail && rejectAllowed(this.detail) && this.hasRole(this.data.roleKey?.Reject); }

  /** Lý do khoá hai nút (title + g-note). */
  get blockedText(): string { return this.detail?.resolveBlockedMessage ?? ''; }

  /** Nút đầu hộp: Duyệt · Từ chối (chỉ phiếu Chờ duyệt) + Lịch sử của lõi. */
  get headerActions() {
    const pending = this.isPending;
    return [
      ...(pending ? [
        pageBtn('verified', this.translate.instant('stock-count.approve.button'), () => this.openResolve('approve'), { role: this.data.roleKey?.Approve, primary: true, out: true, disabled: !this.canApprove, tooltip: this.blockedText } as any),
        pageBtn('block', this.translate.instant('stock-count.reject.button'), () => this.openResolve('reject'), { role: this.data.roleKey?.Reject, out: true, disabled: !this.canReject, tooltip: this.blockedText } as any),
      ] : []),
      ...this.dialogHeaderActions,
    ];
  }

  /** Nạp lại đầu phiếu + trang dòng (GET GetById + SearchLines). */
  reload(): void {
    this.loadSubscription?.unsubscribe();
    this.loadState = 'loading';
    this.seen.clear();
    const turn = this.turn;
    const id = this.data.dto.id;
    this.loadSubscription = forkJoin({ head: this.service.detail(id), lines: this.service.lines(this.lineQuery()) }).subscribe({
      next: ({ head, lines }) => {
        if (this.readStopped(turn)) return;
        const result = this.responseAdapter.mutation(head);
        const dto = result.ok ? this.responseAdapter.payload<StockCountDetailDTO>(head) : null;
        if (!dto) {
          this.loadState = 'missing';
          this.errorMessage = result.message ?? '';
        } else if (!this.responseAdapter.mutation(lines).ok) {
          this.loadState = 'error';
        } else {
          this.showHead(dto);
          this.showLines(lines);
          this.loadState = 'ready';
        }
        this.cdr.markForCheck();
      },
      error: () => { this.loadState = 'error'; this.cdr.markForCheck(); },
    });
  }

  /** Tham số trang dòng gửi GET SearchLines. */
  private lineQuery(): Record<string, unknown> {
    return { stockCountId: this.data.dto.id, pageIndex: this.linePage, pageSize: this.linePageSize };
  }

  /** Đổi trang lưới dòng: gọi GET SearchLines với trang / cỡ trang mới. */
  changePage(event: { pageIndex: number; pageSize: number }): void {
    this.linePage = event.pageIndex + 1;
    this.linePageSize = event.pageSize;
    const turn = this.turn;
    this.service.lines(this.lineQuery()).subscribe({
      next: (res) => { if (!this.readStopped(turn) && this.responseAdapter.mutation(res).ok) { this.showLines(res); this.cdr.markForCheck(); } },
      error: () => undefined,
    });
  }

  /** Dựng khối thông tin đầu phiếu (ct-info) từ DTO. */
  private showHead(dto: StockCountDetailDTO): void {
    this.detail = dto;
    const user = (u?: { displayName?: string; userName?: string } | null) => u?.displayName || u?.userName || '';
    const row = (key: string, value: unknown, extra: Partial<CtInfoOption> = {}): CtInfoOption => ({ label: this.translate.instant(`stock-count.${key}`), isTranslate: false, value: value === '' ? null : value, ...extra });
    this.info = [
      row('id', dto.id), row('countDate', formatDmy(dto.countDate)), row('warehouseName', dto.warehouseName),
      row('status', this.translate.instant(STOCK_COUNT_STATUS_PILL[dto.status as 0 | 1 | 2 | 3]?.textKey ?? '')), row('reason', dto.reason),
      row('createdUser', user(dto.createdUserObject)), row('submittedUser', user(dto.submittedUserObject)), row('submittedDate', dto.submittedDate, { type: 'datetime' }),
      row('thresholdAtSubmit', this.money(dto.thresholdAtSubmit)),
      ...(dto.resolvedUser ? [row('resolvedUser', user(dto.resolvedUserObject)), row('resolvedDate', dto.resolvedDate, { type: 'datetime' }), row('resolveNote', dto.resolveNote)] : []),
    ];
  }

  /** Gán trang dòng và tổng số dòng từ phong bì; dòng đã hiện được ghi nhớ. */
  private showLines(res: unknown): void {
    this.lines = this.responseAdapter.payload<StockCountLineDTO[]>(res) ?? [];
    this.lineTotal = Number((res as { total?: unknown })?.total ?? this.lines.length) || 0;
    for (const l of this.lines) this.seen.set(l.id, l);
  }

  /** Số đếm dòng tồn đã đổi sau Duyệt dở dang. */
  get changedCount(): number { return this.detail?.stockChangedLineCount ?? 0; }

  /** Định dạng số lượng 3 chữ số thập phân («—» khi trống). */
  qty(v: number | null | undefined): string { return v === null || v === undefined ? '—' : formatMoneyVi(v, { maxDecimals: STOCK_COUNT_DECIMALS }); }

  /** Định dạng tiền kiểu Việt Nam («—» khi trống). */
  money(v: number | null | undefined): string { return v === null || v === undefined ? '—' : formatMoneyVi(v); }

  /** Khoá i18n của kết quả dòng. */
  resultKey(result: number): string { return `stock-count.resultName.${STOCK_COUNT_LINE_RESULT_KEYS[result] ?? 'notPosted'}`; }

  /** Mở hộp Duyệt / Từ chối; xong ⇒ nạp lại (Duyệt dở dang giữ màn + g-note vàng). */
  openResolve(mode: StockCountResolveMode): void {
    const d = this.detail;
    if (!d || (mode === 'approve' ? !this.canApprove : !this.canReject)) return;
    this.openEditDialog(StockCountResolveComponent, null, 'dialog-md', (closed) => { if (closed) this.reload(); }, {
      detail: d, mode, items: mode === 'approve' ? approveItems(this.seen) : [], moduleName: this.moduleName,
    });
  }
}
