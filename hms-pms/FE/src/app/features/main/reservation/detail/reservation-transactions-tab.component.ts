// detail/reservation-transactions-tab.component.ts — tab «Giao dịch» của hộp chi tiết đơn (CHỈ XEM — R-06-01-27, R-08-01-3; dev CHỐT 2026-12-11 trên bản mẫu, thay tab «Thanh toán»):
// MỌI giao dịch của đơn (dịch vụ + thanh toán) trong MỘT bảng nhóm Folio → Trang như màn Folio; lọc loại (chip có số) · Folio · phòng được đính · «Hiện đã huỷ» · thu / mở tất cả.
// Số ở dòng nhóm là số của Folio / trang (không đổi theo bộ lọc loại); đang lọc phòng thì hàng tổng là Tiền DV · Tiền thanh toán · còn thiếu CỦA PHÒNG.
// Một lần đọc, lọc tại chỗ. Ghi tiền ở Folio (bấm tên Folio — quyền Folio/Index do hộp đơn quyết). Đổi khách sạn ⇒ không nạp lại (`frozen`).
import { ChangeDetectionStrategy, ChangeDetectorRef, Component, EventEmitter, Input, OnChanges, OnDestroy, Output, SimpleChanges, inject } from '@angular/core';
import { Subscription } from 'rxjs';
import { LoadGate } from '../../../shared/stable-load.util';
import { TranslateService } from '@ngx-translate/core';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import type { SimpleTableCellSpan, SimpleTableColumn, SimpleTableRowTone } from '@ui/simple-table';
import type { StatusChip } from '@ui/status-chips';
import { GListToolbarComponent } from '@ui/advanced-search/g-list-toolbar.component';
import { RESPONSE_ADAPTER } from '@core/base/response-adapter';
import { formatMoneyVi } from '@core/utils/money.util';
import { folioRate } from '../../folio/folio.util';
import { RoleContextService } from '@core/services/role-context.service';
import { PAYMENT_KIND, ReservationFolioDTO, ReservationTransactionDTO, ReservationTransactionListDTO } from '../reservation.detail.model';
import { TX_ALL, TX_CANCELLED_PAGE, TX_NATURE, TxFilter, TxViewRow, txChipCounts, txFolios, txOpenKeys, txRows, txSummary } from '../reservation.transactions.util';
import { userText } from '../reservation.detail.util';
import { mustStop, statusKey } from '../reservation.util';
import { ReservationService } from '../reservation.service';
import { balanceToneClass } from '../../../shared/balance-tone.util';

/** Bộ lọc khi mở tab: mọi Folio, mọi phòng, mọi loại, ẩn dòng đã huỷ. */
const NO_FILTER: TxFilter = { folio: TX_ALL, room: TX_ALL, nature: null, showCancelled: false };

@Component({
  selector: 'app-reservation-transactions-tab',
  templateUrl: './reservation-transactions-tab.component.html',
  imports: [SharedModule, GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent, GListToolbarComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  standalone: true,
  styleUrl: './reservation-transactions-tab.component.scss',
})
export class ReservationTransactionsTabComponent implements OnChanges, OnDestroy {
  @Input({ required: true }) reservationId!: number;
  /** Tăng sau mỗi lần ghi của hộp đơn ⇒ nạp lại. */
  @Input() version = 0;
  /** Khách sạn đã đổi sau khi mở hộp ⇒ giữ dữ liệu đang có, không nạp lại (A-146). */
  @Input() frozen = false;
  /** Có quyền Folio/Index và đơn không chỉ xem ⇒ tên Folio bấm được. */
  @Input() folioAllowed = false;
  /** Mở màn Folio ở đúng Folio (khoá thẻ; 0 = sổ quỹ chung; null = Folio mặc định). */
  @Output() openFolio = new EventEmitter<number | null>();

  private readonly service = inject(ReservationService);
  private readonly adapter = inject(RESPONSE_ADAPTER);
  private readonly roleContext = inject(RoleContextService);
  private readonly translate = inject(TranslateService);
  private readonly cdr = inject(ChangeDetectorRef);
  private sub: Subscription | null = null;
  private destroyed = false;

  /** Trạng thái nạp. Gán 'loading' ⇒ bật `loadGate` (khung xương có trễ — chống nháy khi mở tab, features/shared/stable-load.util.ts). */
  get loadState(): 'loading' | 'ready' | 'error' { return this.loadStateValue; }
  /** Đặt trạng thái nạp: đi qua LoadGate — khung xương chỉ hiện khi chờ quá ~250 ms. Tham số: trạng thái mới. Trả về: không. */
  set loadState(value: 'loading' | 'ready' | 'error') { this.loadStateValue = value; this.loadGate.set(value === 'loading'); }
  private loadStateValue: 'loading' | 'ready' | 'error' = 'loading';
  readonly loadGate = new LoadGate(() => this.cdr.markForCheck());

  list: ReservationTransactionListDTO | null = null;
  filter: TxFilter = { ...NO_FILTER };
  chips: StatusChip[] = [];
  rows: TxViewRow[] = [];
  footer: Record<string, number> | null = null;
  footerLabel: { key: string; params: Record<string, unknown> } = { key: 'reservation.tx.footer', params: { n: 0 } };
  folioOptions: { id: number; name: string }[] = [];
  roomOptions: { id: number; name: string }[] = [];
  /** Mọi Folio có dòng để mở đều đang mở ⇒ nút đổi thành «Thu gọn tất cả». */
  allOpen = false;
  private folios: ReservationFolioDTO[] = [];
  private openKeys = new Set<number>();

  readonly columns: SimpleTableColumn<TxViewRow>[] = [
    { key: 'date', label: 'reservation.tx.col.date', width: '112px' },
    { key: 'service', label: 'reservation.tx.col.service', width: '220px', fill: true },
    { key: 'room', label: 'reservation.tx.col.room', width: '132px' },
    { key: 'qty', label: 'reservation.tx.col.qty', width: '52px', type: 'number', decimals: 0 },
    { key: 'price', label: 'reservation.tx.col.price', width: '112px', type: 'number', decimals: 0 },
    { key: 'discount', label: 'reservation.tx.col.discount', width: '96px', type: 'number', decimals: 0 },
    { key: 'feeRate', label: 'reservation.tx.col.feeRate', headerTooltip: 'reservation.tx.col.feeRateTip', width: '46px', type: 'number' },
    { key: 'taxRate', label: 'reservation.tx.col.taxRate', headerTooltip: 'reservation.tx.col.taxRateTip', width: '60px', type: 'number' },
    { key: 'total', label: 'reservation.tx.col.total', width: '156px', type: 'number', decimals: 0 },
    { key: 'user', label: 'reservation.tx.col.user', width: '140px' },
    { key: 'note', label: 'reservation.tx.col.note', width: '140px' },
  ];

  readonly isChipActive = (chip: StatusChip): boolean => (chip.id ?? null) === (this.filter.nature === null ? null : this.filter.nature + 1);
  readonly trackRow = (_: number, row: TxViewRow): string => row.id;
  readonly rowTone: SimpleTableRowTone<TxViewRow> = (row) => (row.type === 'folio' ? 'primary' : row.type === 'page' ? 'muted' : null);
  /** Dòng nhóm: tiêu đề trải từ «Ngày HT» tới trước cột «Tổng». */
  readonly cellSpan: SimpleTableCellSpan<TxViewRow> = (row, column) => (row.type !== 'tx' && column.key === 'date' ? 8 : 1);

  /** Nạp khi đổi đơn / phiên bản (không nạp khi khách sạn đã đổi). */
  ngOnChanges(changes: SimpleChanges): void {
    if ((changes['reservationId'] || changes['version']) && !this.frozen) this.load();
  }

  /** Huỷ lượt nạp đang bay. */
  ngOnDestroy(): void { this.destroyed = true; this.sub?.unsubscribe(); this.loadGate.dispose(); }

  /** Nạp toàn bộ giao dịch của đơn. Nạp lại cùng đơn ⇒ giữ bảng cũ trong lúc chờ, giữ bộ lọc và Folio đang mở. */
  load(): void {
    if (this.frozen) return;
    this.sub?.unsubscribe();
    const first = this.list?.reservationId !== this.reservationId || this.loadStateValue !== 'ready';
    if (first) this.loadState = 'loading';
    const turn = this.roleContext.currentDepartment;
    this.sub = this.service.transactions(this.reservationId).subscribe({
      next: (res) => {
        if (this.frozen || mustStop(this.destroyed, turn, this.roleContext.currentDepartment, false)) return;
        const list = this.adapter.mutation(res).ok ? this.adapter.payload<ReservationTransactionListDTO>(res) : null;
        if (!list) { this.loadState = 'error'; this.cdr.markForCheck(); return; }
        this.show(list);
        this.cdr.markForCheck();
      },
      error: () => { this.loadState = 'error'; this.cdr.markForCheck(); },
    });
  }

  /** Nhận dữ liệu mới: bỏ lựa chọn lọc không còn tồn tại, dựng hai ô lọc, vẽ lại. */
  private show(list: ReservationTransactionListDTO): void {
    const sameOrder = this.list?.reservationId === list.reservationId;
    this.list = list;
    this.folios = txFolios(list.folios, list.items);
    if (!sameOrder) this.filter = { ...NO_FILTER };
    const keys = new Set(this.folios.map((f) => f.key));
    if (this.filter.folio !== TX_ALL && !keys.has(this.filter.folio)) this.filter = { ...this.filter, folio: TX_ALL };
    if (this.filter.room > 0 && !keys.has(this.filter.room)) this.filter = { ...this.filter, room: TX_ALL };
    const all = { id: TX_ALL, name: this.translate.instant('reservation.tx.all') };
    this.folioOptions = [all, ...this.folios.map((f) => ({ id: f.key, name: this.folioTitle(f.key) }))];
    const rooms = this.folios.filter((f) => f.key !== 0);
    this.roomOptions = [all, { id: 0, name: this.translate.instant('reservation.tx.noRoom') }, ...rooms.map((f) => ({ id: f.key, name: this.roomName(f, rooms) }))];
    if (!sameOrder) this.openKeys = txOpenKeys(this.folios, list.items, this.filter);
    this.loadState = 'ready';
    this.build();
  }

  /** Dựng chip, dòng bảng và hàng tổng theo bộ lọc hiện tại. */
  private build(): void {
    const items = this.list?.items ?? [];
    const counts = txChipCounts(items, this.filter);
    this.chips = [
      { key: 'all', id: null, count: counts.all, name: this.translate.instant('reservation.tx.all') },
      { key: 'service', id: TX_NATURE.service + 1, count: counts.service, name: this.translate.instant('reservation.tx.service') },
      { key: 'payment', id: TX_NATURE.payment + 1, count: counts.payment, name: this.translate.instant('reservation.tx.payment') },
    ];
    this.rows = txRows(this.folios, items, this.filter, this.openKeys);
    const groups = this.rows.filter((r) => r.type === 'folio' && !r.bare);
    this.allOpen = groups.length > 0 && groups.every((r) => r.open);

    const sum = txSummary(items, this.filter);
    // Hàng tổng không cộng lẫn dịch vụ với thanh toán (dev 2026-12-25, cùng kiểu Màn Folio): «Tiền DV (n dòng)», hoặc «Tiền thanh toán (n dòng)» khi đang lọc riêng thanh toán; hai cột phần trăm không có tổng.
    // Đang cộng thanh toán thì ô «Giảm giá» của hàng tổng để trống như các dòng thanh toán (không ghi «0»).
    this.footer = sum.shown ? (sum.kind === 'payment' ? { total: sum.total } : { discount: sum.discount, total: sum.total }) : null;
    if (sum.room) {
      this.footerLabel = {
        key: 'reservation.tx.footerRoom',
        params: { room: this.roomOptions.find((o) => o.id === this.filter.room)?.name ?? '', service: this.money(sum.room.service), paid: this.money(sum.room.paid), balance: this.balanceText(sum.room.balance) },
      };
    } else {
      const base = sum.kind === 'payment' ? 'reservation.tx.footerPaid' : 'reservation.tx.footer';
      this.footerLabel = { key: sum.cancelled ? `${base}Cancelled` : base, params: { n: sum.count, k: sum.cancelled } };
    }
  }

  /** Bấm chip loại: lọc dòng theo bản chất; «Tất cả» = bỏ lọc (`id` chip = bản chất + 1, vì chip «Tất cả» dùng id trống). */
  selectChip(chip: StatusChip): void {
    const id = (chip.id ?? null) as number | null;
    this.filter = { ...this.filter, nature: id === null ? null : id - 1 };
    this.build();
  }

  /** Ô lọc Folio: chỉ hiện Folio đã chọn và mở sẵn. */
  pickFolio(key: number | null): void { this.refilter({ folio: key ?? TX_ALL }); }

  /** Ô lọc phòng: dòng tiền được đính phòng đó (ở mọi Folio). */
  pickRoom(id: number | null): void { this.refilter({ room: id ?? TX_ALL }); }

  /** Áp thay đổi bộ lọc (Folio / phòng): gộp vào bộ lọc hiện tại, mở sẵn các Folio khớp rồi dựng lại danh sách. */
  private refilter(change: Partial<TxFilter>): void {
    this.filter = { ...this.filter, ...change };
    this.openKeys = txOpenKeys(this.folios, this.list?.items ?? [], this.filter);
    this.build();
  }

  /** Công tắc «Hiện đã huỷ». */
  setCancelled(on: boolean): void {
    this.filter = { ...this.filter, showCancelled: on };
    this.build();
  }

  /** Mở / thu mọi Folio. */
  toggleAll(): void {
    this.openKeys = new Set(this.allOpen ? [] : this.folios.map((f) => f.key));
    this.build();
  }

  /** Mở / thu một Folio. */
  toggle(key: number): void {
    if (this.openKeys.has(key)) this.openKeys.delete(key); else this.openKeys.add(key);
    this.build();
  }

  /** Tên Folio: «Sổ quỹ chung» hoặc «P.301 · Folio 12» (số trùng số Folio ở màn Folio). */
  folioTitle(key: number): string {
    if (key === 0) return this.translate.instant('reservation.tx.mainFund');
    return this.translate.instant('reservation.tx.folioTitle', { room: this.roomText(this.folios.find((f) => f.key === key)), id: key });
  }

  /** Trạng thái của phòng-đơn giữ Folio (sổ quỹ chung không có). */
  stateText(key: number): string {
    const status = this.folios.find((f) => f.key === key)?.status;
    return key === 0 || status == null ? '' : this.translate.instant(`reservation.statusName.${statusKey(status)}`);
  }

  /** Nhãn phòng được đính khoản tiền; không đính ⇒ chuỗi rỗng (ô vẽ chữ cảnh báo). Phòng chưa xếp số kèm số Folio để phân biệt các phòng với nhau. */
  attachedRoom(row: ReservationTransactionDTO): string {
    const id = row.useReservationRoomId;
    if (id == null) return '';
    const folio = this.folios.find((f) => f.key === id);
    return folio?.roomCode ? this.roomText(folio) : this.translate.instant('reservation.tx.unassignedRef', { id });
  }

  /** Tên phòng của một Folio: «Phòng <mã>», hoặc nhãn «chưa gán phòng» khi chưa có mã phòng. */
  private roomText(folio: ReservationFolioDTO | undefined): string {
    return folio?.roomCode ? this.translate.instant('reservation.label.room', { code: folio.roomCode }) : this.translate.instant('reservation.tx.unassigned');
  }

  /** Tên trong ô lọc phòng — hai phòng-đơn cùng nhãn thì thêm số Folio để phân biệt. */
  private roomName(folio: ReservationFolioDTO, rooms: ReservationFolioDTO[]): string {
    const name = this.roomText(folio);
    return rooms.filter((x) => this.roomText(x) === name).length > 1 ? this.translate.instant('reservation.tx.folioTitle', { room: name, id: folio.key }) : name;
  }

  /** Nhãn dòng trang («Trang 2» / «Đã huỷ»). */
  pageText(page: number): string { return this.translate.instant(page === TX_CANCELLED_PAGE ? 'reservation.tx.cancelled' : 'reservation.tx.page', { n: page }); }

  /** Nhãn loại khoản thu khác «Thanh toán» thường (Đặt cọc · Hoàn tiền · Công nợ đối tác) — tên dịch vụ chỉ là hình thức trả. */
  kindBadge(row: ReservationTransactionDTO): string {
    return row.nature === TX_NATURE.payment && row.paymentKind != null && row.paymentKind !== PAYMENT_KIND.Payment ? this.translate.instant(`reservation.tx.kind.${row.paymentKind}`) : '';
  }

  /** Số tiền VND nguyên có phân cách hàng nghìn. */
  money(value: number): string { return formatMoneyVi(value, { maxDecimals: 0 }); }

  /** Phần trăm phí phục vụ / thuế của dòng dịch vụ: «8%» · «8,5%» · «0%»; máy chủ chưa trả tỷ lệ ⇒ «—» — dùng lại hàm của Màn Folio, không viết bản thứ hai. */
  rate(value: number | null | undefined): string { return folioRate(value); }

  /** Số lượng (giữ phần lẻ khi có). */
  quantity(value: number): string { return formatMoneyVi(value, { maxDecimals: 3 }); }

  /** Lớp màu số dư dùng chung (A-237). */
  readonly balanceToneClass = balanceToneClass;

  /** Số dư thành chữ như màn Folio: «Còn thiếu» · «Thừa» · «Đã cân». */
  balanceText(value: number): string {
    const key = value > 0 ? 'reservation.tx.due' : value < 0 ? 'reservation.tx.over' : 'reservation.tx.even';
    return this.translate.instant(key, { v: this.money(Math.abs(value)) });
  }

  /** Tên người ghi; không có tên ⇒ «—» (dev 2026-12-24, S1: không lộ Id nội bộ). */
  userName(row: ReservationTransactionDTO): string {
    return userText(row.createdUserObject) ?? '—';
  }

  /** Ghi chú + mã giao dịch của khoản thu. */
  noteText(row: ReservationTransactionDTO): string {
    const ref = row.paymentRef ? this.translate.instant('reservation.tx.ref', { ref: row.paymentRef }) : '';
    return [row.note, ref].filter((x) => !!x).join(' · ');
  }
}
