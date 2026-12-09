// detail/reservation-payments-tab.component.ts — tab «Thanh toán» của hộp chi tiết đơn (CHỈ XEM — R-06-01-27, R-08-01-3; ui-design-detail.md 2.5, DT-5).
// v2 (dev CHỐT 2026-12-04, decisions #108 — V2-11…13): BỎ 5 thẻ card-stat (lặp dải đầu); lọc loại bằng CHIP CÓ SỐ của g-list-toolbar (Tất cả · Đặt cọc · Thanh toán · Hoàn tiền ·
// Công nợ đối tác; số = totalsByKind[].count — giao dịch hiệu lực, KHÔNG theo bộ lọc; ẩn chip 0 — UI-06-01-17); tổng tiền theo loại = hàng tổng của bảng khi bấm chip («Tổng đặt cọc»);
// «Hiện giao dịch đã huỷ» = nút bật / tắt ở khe toolbar-actions (mặc định BẬT); 0 giao dịch kể cả đã huỷ ⇒ CHỈ trạng thái rỗng. Ghi tiền ở Folio (nút Folio đầu hộp / ở trạng thái
// rỗng / liên kết «Folio · trang» trên dòng — quyền Folio/Index do hộp đơn quyết). Đổi khách sạn ⇒ không nạp lại (`frozen`).
import { ChangeDetectionStrategy, ChangeDetectorRef, Component, EventEmitter, Input, OnChanges, OnDestroy, Output, SimpleChanges, inject } from '@angular/core';
import { Subscription } from 'rxjs';
import { LoadGate } from '../../../shared/stable-load.util';
import { TranslateService } from '@ngx-translate/core';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import type { SimpleTableColumn } from '@ui/simple-table';
import type { StatusChip } from '@ui/status-chips';
import { GListToolbarComponent } from '@ui/advanced-search/g-list-toolbar.component';
import { RESPONSE_ADAPTER } from '@core/base/response-adapter';
import { cellDate, cellDateTime } from '@ui/base/base-main-module.component';
import { formatMoneyVi } from '@core/utils/money.util';
import { RoleContextService } from '@core/services/role-context.service';
import { PAYMENT_KIND, ReservationPaymentDTO, ReservationPaymentListDTO } from '../reservation.detail.model';
import { paymentChipCounts, paymentsAllEmpty, signedAmount, visibleChips, visibleNet } from '../reservation.detail.util';
import { mustStop } from '../reservation.util';
import { ReservationService } from '../reservation.service';

/** Cỡ trang Thanh toán (≤ 200 dòng một lượt — B4, decisions #89). */
export const PAYMENT_PAGE_SIZE = 200;

@Component({
  selector: 'app-reservation-payments-tab',
  templateUrl: './reservation-payments-tab.component.html',
  imports: [SharedModule, GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent, GListToolbarComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  standalone: true,
})
export class ReservationPaymentsTabComponent implements OnChanges, OnDestroy {
  @Input({ required: true }) reservationId!: number;
  /** Tăng sau mỗi lần ghi của hộp đơn ⇒ nạp lại. */
  @Input() version = 0;
  /** Khách sạn đã đổi sau khi mở hộp ⇒ giữ dữ liệu đang có, không nạp lại (A-146). */
  @Input() frozen = false;
  /** Có quyền Folio/Index và đơn không chỉ xem ⇒ hiện nút / liên kết mở Folio. */
  @Input() folioAllowed = false;
  @Output() openFolio = new EventEmitter<void>();

  private readonly service = inject(ReservationService);
  private readonly adapter = inject(RESPONSE_ADAPTER);
  private readonly roleContext = inject(RoleContextService);
  private readonly translate = inject(TranslateService);
  private readonly cdr = inject(ChangeDetectorRef);
  private sub: Subscription | null = null;
  private destroyed = false;

  /** Trạng thái nạp. Gán 'loading' ⇒ bật `loadGate` (khung xương có trễ — chống nháy khi mở tab, features/shared/stable-load.util.ts). */
  get loadState(): 'loading' | 'ready' | 'error' { return this.loadStateValue; }
  /** Đặt trạng thái nạp: đi qua LoadGate (stable-load.util) — khung xương chỉ hiện khi chờ quá ~250 ms, tránh chớp khi mở hộp. Tham số: trạng thái mới. Trả về: không. */
  set loadState(value: 'loading' | 'ready' | 'error') { this.loadStateValue = value; this.loadGate.set(value === 'loading'); }
  private loadStateValue: 'loading' | 'ready' | 'error' = 'loading';
  readonly loadGate = new LoadGate(() => this.cdr.markForCheck());
  list: ReservationPaymentListDTO | null = null;
  /** Loại đang lọc (bấm chip); null = mọi loại. */
  kind: number | null = null;
  includeCancelled = true;
  /** Chip ĐANG VẼ (V2-11): Tất cả + chip đang chọn + chip có số &gt; 0 — dựng khi nạp (mảng giữ nguyên giữa các vòng kiểm). */
  shownChips: StatusChip[] = [];
  /** Đơn chưa có giao dịch nào, kể cả đã huỷ ⇒ chỉ trạng thái rỗng (V2-13). */
  allEmpty = false;
  readonly isChipActive = (chip: StatusChip): boolean => (chip.id ?? null) === this.kind;
  rows: ReservationPaymentDTO[] = [];
  footer: Record<string, number | null> | null = null;
  readonly KIND = PAYMENT_KIND;
  readonly columns: SimpleTableColumn<ReservationPaymentDTO>[] = [
    { key: 'dateSystem', label: 'reservation.pay.col.dateSystem', width: '104px', cell: cellDate() },
    { key: 'createdDate', label: 'reservation.pay.col.createdDate', width: '160px', muted: true, cell: cellDateTime() },
    { key: 'kind', label: 'reservation.pay.col.kind', width: '196px' },
    { key: 'serviceName', label: 'reservation.pay.col.method' },
    { key: 'folioLabel', label: 'reservation.pay.col.folio', width: '172px' },
    { key: 'paymentRef', label: 'reservation.pay.col.ref', width: '128px' },
    { key: 'amount', label: 'reservation.pay.col.amount', type: 'number', decimals: 0, width: '128px' },
    { key: 'user', label: 'reservation.pay.col.user', width: '148px', value: (r) => r.createdUserObject?.displayName ?? null },
    { key: 'note', label: 'reservation.pay.col.note' },
  ];

  /** Nạp khi đổi đơn / phiên bản (không nạp khi khách sạn đã đổi). */
  ngOnChanges(changes: SimpleChanges): void {
    if ((changes['reservationId'] || changes['version']) && !this.frozen) this.load();
  }

  /** Huỷ lượt nạp đang bay. */
  ngOnDestroy(): void { this.destroyed = true; this.sub?.unsubscribe(); this.loadGate.dispose(); }

  /** Nạp giao dịch theo bộ lọc hiện tại (loại + có dòng đã huỷ). */
  load(): void {
    if (this.frozen) return;
    this.sub?.unsubscribe();
    this.loadState = 'loading';
    const turn = this.roleContext.currentDepartment;
    const params: Record<string, unknown> = { reservationId: this.reservationId, includeCancelled: this.includeCancelled, pageIndex: 1, pageSize: PAYMENT_PAGE_SIZE };
    if (this.kind !== null) params['kind'] = this.kind;
    this.sub = this.service.payments(params).subscribe({
      next: (res) => {
        if (this.frozen || mustStop(this.destroyed, turn, this.roleContext.currentDepartment, false)) return;
        const ok = this.adapter.mutation(res).ok;
        this.list = ok ? this.adapter.payload<ReservationPaymentListDTO>(res) : null;
        this.loadState = ok && this.list ? 'ready' : 'error';
        this.rows = this.list?.items ?? [];
        this.allEmpty = paymentsAllEmpty(this.list, this.kind, this.includeCancelled);
        this.buildChips();
        this.footer = this.rows.length ? { amount: visibleNet(this.rows) } : null;
        this.footerLabel = this.kind === null
          ? { key: 'reservation.pay.footerNet', params: { n: this.rows.length } }
          : { key: 'reservation.pay.footerKind', params: { kind: this.kindText(this.kind).toLocaleLowerCase('vi') } };
        this.cdr.markForCheck();
      },
      error: () => { this.loadState = 'error'; this.cdr.markForCheck(); },
    });
  }

  /** Chip loại (số = giao dịch hiệu lực); ẩn chip 0 trừ Tất cả + chip đang chọn (visibleChips — lõi chưa có [hideZero], phiếu P-1). */
  private buildChips(): void {
    const chips: StatusChip[] = paymentChipCounts(this.list).map((c) => ({
      key: c.key, id: c.kind, count: c.count, name: c.kind === null ? this.translate.instant('reservation.pay.chipAll') : this.kindText(c.kind),
    }));
    this.shownChips = visibleChips(chips, this.isChipActive);
  }

  /** Bấm chip loại: lọc bảng theo loại (máy chủ lọc); «Tất cả» = bỏ lọc. */
  selectChip(chip: StatusChip): void {
    const kind = (chip.id ?? null) as number | null;
    if (this.frozen || kind === this.kind) return;
    this.kind = kind;
    this.load();
  }

  /** Công tắc «Hiện giao dịch đã huỷ». */
  setIncludeCancelled(on: boolean): void {
    if (this.frozen || on === this.includeCancelled) return;
    this.includeCancelled = on;
    this.load();
  }

  /** Nhãn loại đã dịch. */
  kindText(kind: number): string { return this.translate.instant(`reservation.pay.kind.${kind}`); }
  /** Lớp pill theo loại (màu luôn kèm chữ + icon). */
  kindTone(kind: number): string { return ['g-status--success', 'g-status--primary', 'g-status--warn', 'g-status--info'][kind] ?? ''; }
  /** Icon pill theo loại. */
  kindIcon(kind: number): string { return ['payments', 'savings', 'undo', 'handshake'][kind] ?? 'payments'; }
  /** Số tiền VND nguyên có phân cách hàng nghìn (0 ⇒ «0» — dải ô số liệu mặc định hiện số). */
  money(value: number): string { return formatMoneyVi(value, { maxDecimals: 0 }); }
  /** Số tiền có dấu theo loại (Hoàn tiền âm). */
  amountOf(row: ReservationPaymentDTO): number { return signedAmount(row.kind, row.amount); }
  /** «T1» / «Huỷ» (trang 100) — khoá i18n `reservation.label.page` (nit #109: hết chuỗi cứng «T»). */
  pageText(page: number): string { return this.translate.instant(page === 100 ? 'reservation.pay.cancelledPage' : 'reservation.label.page', { n: page }); }
  /** Nhãn hàng tổng «n dòng · tổng ròng» / «Tổng đặt cọc» khi lọc theo chip (V2-11 — dựng khi nạp, đối tượng giữ nguyên giữa các vòng kiểm). */
  footerLabel: { key: string; params: Record<string, unknown> } = { key: 'reservation.pay.footerNet', params: { n: 0 } };
}
