// review-detail/stock-count-review-detail.component.ts — M5 «Màn xem / duyệt phiếu» (screens.yaml StockCountReviewDetail, detail-dialog, dialog-fullscreen, KHÔNG footer; F-12-06 M2, dev duyệt 2026-12-14 L2, L3, L9).
// Mở cho MỌI phiếu không phải Nháp: Chờ duyệt, Đã ghi (kể cả không qua duyệt — không có người gửi / ngưỡng lúc gửi), Từ chối.
// Đầu hộp: pill trạng thái (+ «Quá ngày» khi đang chờ) · Duyệt (chính) · Từ chối · Lịch sử — Duyệt / Từ chối chỉ phiếu Chờ duyệt; khoá kèm title khi người xem là người lập / người gửi (R-12-06-4) hoặc phiếu quá ngày (chỉ Duyệt — R-12-06-8).
// Cột trái ct-info đầu phiếu + g-note hướng dẫn (ResolveBlockedMessage của máy chủ — R-12-06-6, 9). Cột phải: tóm tắt «dòng · lệch · vượt ngưỡng», chip Tất cả · Có lệch · Tồn đã đổi (khi có) · Vượt ngưỡng + ô tìm (máy chủ lọc, phân trang — R-12-06-36),
// bảng chỉ đọc `parts/count-view-lines` (cột theo trạng thái). Tồn hiện tại của mọi dòng ĐÃ HIỆN được giữ để lệnh Duyệt mang theo (R-12-06-11).
import { ChangeDetectionStrategy, Component, Inject, Injector, OnDestroy, OnInit } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { Subscription, forkJoin } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GListToolbarComponent } from '@ui/advanced-search/g-list-toolbar.component';
import { pageBtn } from '@ui/base/base-main-module.component';
import type { CtInfoOption } from '@ui/forms/ct-info/ct-info.model';
import { GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import type { StatusChip } from '@ui/status-chips/status-chips.state';
import { formatDateTime } from '@core/utils/date.util';
import { formatMoneyVi } from '@core/utils/money.util';
import {
  STOCK_COUNT_PAGE_SIZE, STOCK_COUNT_PAGE_SIZES, STOCK_COUNT_STATUS, STOCK_COUNT_STATUS_PILL, StockCountDTO, StockCountDetailDTO, StockCountLineDTO,
} from '../stock-count.model';
import { StockCountService } from '../stock-count.service';
import { StockCountWriteBase } from '../stock-count.write-base';
import { StockCountViewFilter, approveAllowed, approveItems, formatDmy, pageBeyondEnd, rejectAllowed, viewLineQuery } from '../stock-count.util';
import { StockCountResolveComponent, StockCountResolveMode } from '../resolve/stock-count-resolve.component';
import { StockCountViewLinesComponent } from '../parts/count-view-lines.component';

export interface StockCountReviewDetailData { dto: Pick<StockCountDTO, 'id'>; modulePrefix: string; roleKey: any; moduleName?: string }

const VIEW_FILTERS: readonly StockCountViewFilter[] = ['all', 'diff', 'changed', 'over'];

@Component({
  selector: 'app-stock-count-review-detail',
  templateUrl: './stock-count-review-detail.component.html',
  styleUrl: './stock-count-review-detail.component.scss',
  imports: [SharedModule, GListToolbarComponent, GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent, StockCountViewLinesComponent],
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
  /** Chip đang chọn (Tất cả · Có lệch · Vượt ngưỡng) và chữ tìm — máy chủ lọc. */
  filter: StockCountViewFilter = 'all';
  search = '';
  chips: StatusChip[] = [];
  /** Đang nạp lại ngầm (giữ nội dung cũ, khoá thao tác). */
  reloading = false;
  /** Mọi dòng ĐÃ HIỆN ở màn (theo Id) — nguồn ExpectedStock của lệnh Duyệt. */
  private readonly seen = new Map<number, StockCountLineDTO>();
  private loadSubscription?: Subscription;
  private lineSubscription?: Subscription;

  /** Gắn dịch vụ Kiểm kê, dựng form và bộ giữ RequestId của hộp. */
  constructor(
    dialogRef: MatDialogRef<StockCountReviewDetailComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: StockCountReviewDetailData,
    injector: Injector,
  ) {
    super(injector, dialogRef);
    this.form = this.fb.group({});
  }

  /** Nạp dữ liệu ban đầu. */
  ngOnInit(): void { this.reload(); }

  /** Huỷ lượt đọc còn đang bay khi đóng hộp. */
  ngOnDestroy(): void { this.loadSubscription?.unsubscribe(); this.lineSubscription?.unsubscribe(); }

  /** Tiêu đề hộp «Phiếu kiểm kê [số] · [Kho]». */
  get titleText(): string { return this.translate.instant('stock-count.form.title', { id: this.data.dto.id, warehouse: this.detail?.warehouseName ?? '' }); }

  /** Pill trạng thái ở tiêu đề. */
  get pill(): { textKey: string; icon: string; color: string } | null { return this.detail ? STOCK_COUNT_STATUS_PILL[this.detail.status as 0 | 1 | 2 | 3] ?? null : null; }

  /** Phiếu đang Chờ duyệt. */
  get isPending(): boolean { return this.detail?.status === STOCK_COUNT_STATUS.PendingApproval; }

  /** Nút Duyệt bật: phiếu Chờ duyệt, người thứ hai, chưa quá ngày, có quyền Approve. */
  get canApprove(): boolean { return !!this.detail && approveAllowed(this.detail) && this.hasRole(this.data.roleKey?.Approve); }

  /** Nút Từ chối bật: phiếu Chờ duyệt, người thứ hai, có quyền Reject (phiếu quá ngày vẫn Từ chối được). */
  get canReject(): boolean { return !!this.detail && rejectAllowed(this.detail) && this.hasRole(this.data.roleKey?.Reject); }

  /** Lý do khoá hai nút (title + g-note). */
  get blockedText(): string { return this.detail?.resolveBlockedMessage ?? ''; }

  /** Số dòng tồn đã đổi sau Duyệt dở dang. */
  get changedCount(): number { return this.detail?.stockChangedLineCount ?? 0; }

  /** Phiếu đã có dòng được xử lý (Đã ghi / Khớp / Bỏ qua / Tồn đã đổi) — bảng hiện cột Kết quả. */
  get processed(): boolean { return (this.detail?.doneLineCount ?? 0) > 0 || this.changedCount > 0; }

  /** Câu tóm tắt «N dòng · M dòng lệch · K dòng vượt ngưỡng». */
  get summary(): string {
    const d = this.detail;
    if (!d) return '';
    const over = d.overThresholdLineCount ?? 0;
    return this.translate.instant('stock-count.review.summary', { lines: d.lineCount, diff: d.viewDiffLineCount ?? 0 })
      + (over ? this.translate.instant('stock-count.review.summaryOver', { over }) : '');
  }

  /** Nút đầu hộp: Duyệt · Từ chối (chỉ phiếu Chờ duyệt) + Lịch sử của lõi; title chỉ khi nút bị khoá. */
  get headerActions() {
    return [
      ...(this.isPending ? [
        pageBtn('verified', this.translate.instant('stock-count.approve.button'), () => this.openResolve('approve'), { role: this.data.roleKey?.Approve, primary: true, out: true, disabled: !this.canApprove, tooltip: this.canApprove ? '' : this.blockedText } as any),
        pageBtn('block', this.translate.instant('stock-count.reject.button'), () => this.openResolve('reject'), { role: this.data.roleKey?.Reject, out: true, disabled: !this.canReject, tooltip: this.canReject ? '' : this.blockedText } as any),
      ] : []),
      ...this.dialogHeaderActions,
    ];
  }

  /** Nạp đầu phiếu + trang dòng (GET GetById + SearchLines). Lần đầu hiện khung xương; nạp lại sau Duyệt / Từ chối giữ nội dung cũ tới khi có dữ liệu mới. */
  reload(): void {
    this.loadSubscription?.unsubscribe();
    this.lineSubscription?.unsubscribe();
    if (this.loadState === 'ready') this.reloading = true;
    else this.loadState = 'loading';
    this.seen.clear();
    const turn = this.turn;
    const id = this.data.dto.id;
    this.loadSubscription = forkJoin({ head: this.service.detail(id), lines: this.service.lines(this.lineQuery()) }).subscribe({
      next: ({ head, lines }) => {
        if (this.readStopped(turn)) return;
        this.reloading = false;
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
          // chip đang chọn không còn dòng nào để lọc (vd sau Duyệt) ⇒ về «Tất cả»
          if ((this.filter === 'over' && !dto.overThresholdLineCount) || (this.filter === 'changed' && !dto.stockChangedLineCount)) this.selectFilter('all');
          else if (this.stepBack()) this.loadLines();
        }
        this.cdr.markForCheck();
      },
      error: () => { this.reloading = false; this.loadState = 'error'; this.cdr.markForCheck(); },
    });
  }

  /** Tham số trang dòng theo chip / ô tìm / trang. */
  private lineQuery(): Record<string, unknown> {
    return viewLineQuery(this.data.dto.id, this.filter, this.search, this.linePage, this.linePageSize);
  }

  /** Nạp lại riêng trang dòng (sau đổi trang / chip / tìm). */
  private loadLines(): void {
    this.lineSubscription?.unsubscribe();
    const turn = this.turn;
    this.lineSubscription = this.service.lines(this.lineQuery()).subscribe({
      next: (res) => {
        if (this.readStopped(turn)) return;
        if (this.responseAdapter.mutation(res).ok) { this.showLines(res); if (this.stepBack()) this.loadLines(); }
        else this.topNote = { tone: 'error', text: this.responseAdapter.mutation(res).message || this.translate.instant('stock-count.form.linesFailed') };
        this.cdr.markForCheck();
      },
      error: () => { this.topNote = { tone: 'error', text: this.translate.instant('stock-count.form.linesFailed') }; this.cdr.markForCheck(); },
    });
  }

  /** Trang đang xem vượt trang cuối ⇒ đặt về trang cuối (trả true để nạp lại). */
  private stepBack(): boolean {
    const back = pageBeyondEnd(this.linePage, this.linePageSize, this.lineTotal, this.lines.length);
    if (back === null) return false;
    this.linePage = back;
    return true;
  }

  readonly isChipActive = (chip: StatusChip): boolean => chip.key === this.filter;

  /** Đổi chip lọc dòng. */
  selectChip(chip: StatusChip): void {
    this.selectFilter(VIEW_FILTERS.find((f) => f === chip.key) ?? 'all');
  }

  /** Đổi chip lọc dòng: về trang 1 rồi nạp lại. */
  private selectFilter(filter: StockCountViewFilter): void {
    this.filter = filter;
    this.linePage = 1;
    this.loadLines();
  }

  /** Tìm trong phiếu (tên / mã sản phẩm). */
  applySearch(value: string): void {
    if (value.trim() === this.search.trim()) return;
    this.search = value;
    this.linePage = 1;
    this.loadLines();
  }

  /** Đổi trang lưới dòng: gọi GET SearchLines với trang / cỡ trang mới. */
  changePage(event: { pageIndex: number; pageSize: number }): void {
    this.linePage = event.pageIndex + 1;
    this.linePageSize = event.pageSize;
    this.loadLines();
  }

  /** Dựng khối thông tin (ct-info) và chip từ DTO; không lặp Số phiếu / Kho / Trạng thái đã có ở tiêu đề (L3). */
  private showHead(dto: StockCountDetailDTO): void {
    this.detail = dto;
    const user = (u?: { displayName?: string; userName?: string } | null) => u?.displayName || u?.userName || '';
    const row = (key: string, value: unknown): CtInfoOption => ({ label: this.translate.instant(`stock-count.${key}`), isTranslate: false, value: value === '' ? null : value });
    const stamp = (v: string | null) => (v ? formatDateTime(v, 'dd/MM/yyyy HH:mm') : null);
    const rejected = dto.status === STOCK_COUNT_STATUS.Rejected;
    this.info = [
      row('countDate', formatDmy(dto.countDate)), row('reason', dto.reason), row('createdUser', user(dto.createdUserObject)),
      ...(dto.submittedUser ? [
        row('submittedUser', user(dto.submittedUserObject)), row('submittedDate', stamp(dto.submittedDate)),
        row('thresholdAtSubmit', dto.thresholdAtSubmit === null ? null : `${formatMoneyVi(dto.thresholdAtSubmit)} đ`),
      ] : []),
      ...(dto.resolvedUser ? [
        row(rejected ? 'review.rejectedBy' : 'review.approvedBy', user(dto.resolvedUserObject)), row(rejected ? 'review.rejectedAt' : 'review.approvedAt', stamp(dto.resolvedDate)),
        row(rejected ? 'reject.note' : 'approve.note', dto.resolveNote),
      ] : []),
    ];
    const t = (key: string) => this.translate.instant(key);
    const over = dto.overThresholdLineCount ?? 0;
    this.chips = [
      { key: 'all', id: null, name: '', count: dto.lineCount },
      { key: 'diff', id: 1, name: t('stock-count.review.chipDiff'), count: dto.viewDiffLineCount ?? 0 },
      ...(dto.stockChangedLineCount ? [{ key: 'changed', id: 3, name: t('stock-count.form.chipChanged'), count: dto.stockChangedLineCount }] : []),
      ...(over ? [{ key: 'over', id: 2, name: t('stock-count.line.over'), count: over }] : []),
    ];
  }

  /** Gán trang dòng và tổng số dòng khớp bộ lọc; dòng đã hiện được ghi nhớ. */
  private showLines(res: unknown): void {
    this.lines = this.responseAdapter.payload<StockCountLineDTO[]>(res) ?? [];
    this.lineTotal = Number((res as { total?: unknown })?.total ?? this.lines.length) || 0;
    for (const l of this.lines) this.seen.set(l.id, l);
  }

  /** Mở hộp Duyệt / Từ chối; xong ⇒ nạp lại (Duyệt dở dang giữ màn + g-note vàng). */
  openResolve(mode: StockCountResolveMode): void {
    const d = this.detail;
    if (!d || (mode === 'approve' ? !this.canApprove : !this.canReject)) return;
    this.openEditDialog(StockCountResolveComponent, null, 'dialog-md', (closed) => { if (closed) this.reload(); }, {
      detail: d, mode, items: mode === 'approve' ? approveItems(this.seen) : [], moduleName: this.moduleName,
    });
  }
}
