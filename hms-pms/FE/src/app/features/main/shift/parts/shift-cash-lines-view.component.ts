// parts/shift-cash-lines-view.component.ts — THÂN hộp «Chi tiết tiền mặt trong ca» (dev CHỐT 2026-12-12): MỘT hộp 4 thẻ Thu | Hoàn | Nộp két | Chi (mỗi thẻ ghi (số dòng) · tổng tiền; thẻ 0 dòng vẫn hiện) →
// bảng LÕI `g-simple-table` có HÀNG LỌC dưới tiêu đề (`column.find`: mỗi cột một ô; dev 2026-12-12 «find cho vào row dùng table core») + tiêu đề cột bấm để sắp → chân LÕI `g-table-footer`:
// ĐẦU BẢNG + HÀNG LỌC LUÔN DÍNH, cuộn chỉ trong khung bảng (dev 2026-12-12 «cố định head các danh sách»): chuỗi chiều cao nằm ở scss + `fillHeight` ở template; mọi trạng thái (chờ · lỗi · rỗng · không khớp) vẽ TRONG bảng.
// «Cộng N dòng = số ở phiếu đóng ca: X» (+ «Đang lọc: M dòng · Y»), «Đã tick k dòng = Z», ✕ bỏ chọn (của lõi, theo `SelectionModel`), phân trang.
// LỌC · SẮP · PHÂN TRANG đều làm ở MÁY CHỦ: thân này CHỈ phát `queryChange` (lời gọi mới) và vẽ `page` do hộp bọc nạp về — không gọi API, không inject service dữ liệu. THUẦN Input / Output.
// Độ dài ô lọc chữ = trần từ khoá của máy chủ (ô lọc của lõi không có khe báo lỗi nên chặn ngay lúc gõ).
// Ô «Số tiền» là ô CHỮ: ô số của trình duyệt đọc «300.000» thành 300. Chữ được đổi ra số lúc gửi (`parseAmountFind`); đọc không được ⇒ «Không có dòng khớp».
// Tick bị bỏ khi số dòng / tổng của khoản đổi giữa hai lượt đọc (dòng đã tick có thể không còn).
// TICK «đã đối chiếu» chỉ giữ TRONG thân này (một `SelectionModel` của CDK cho mỗi thẻ): không lưu, không gọi API, mất khi hộp đóng; giữ khi đổi thẻ / lọc / sang trang.
import { ChangeDetectionStrategy, Component, computed, effect, inject, input, output, signal, untracked } from '@angular/core';
import { SelectionModel } from '@angular/cdk/collections';
import type { PageEvent } from '@angular/material/paginator';
import { TranslateService } from '@ngx-translate/core';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { GTabsComponent } from '@ui/tabs/g-tabs.component';
import type { GTabDef } from '@ui/tabs/g-tabs.component';
import type { SimpleTableColumn, SimpleTableFindValue } from '@ui/simple-table';
import { findText } from '@ui/table/g-cell-find/find.model';
import { formatMoneyVi } from '@core/utils/money.util';
import { SHIFT_LINE_FIND_MAX, SHIFT_LINE_KIND, SHIFT_LINE_PAGE_SIZES } from '../shift.model';
import type { ShiftCashLineDTO, ShiftCashLinesPageDTO, ShiftCashLinesQuery, ShiftCloseSheetDTO, ShiftLineFind, ShiftLineKind, ShiftLineSort, ShiftTick } from '../shift.model';
import { defaultLineQuery, hasLineFind, isTransactionLineKind, lineFigures, systemAt, ticksStale } from '../shift.util';

/** Bốn thẻ theo thứ tự: id = hậu tố khoá i18n `shift.lines.tab.<id>` · `shift.lines.emptyKind.<id>`. */
const LINE_TABS = [
  { id: 'receipt', kind: SHIFT_LINE_KIND.Receipt },
  { id: 'refund', kind: SHIFT_LINE_KIND.Refund },
  { id: 'drop', kind: SHIFT_LINE_KIND.Drop },
  { id: 'payout', kind: SHIFT_LINE_KIND.Payout },
] as const;

/** Đủ cho số tiền lớn nhất có dấu ngăn và chữ «đ». */
const AMOUNT_FIND_MAX = 24;

/** Cột tick (ô ở tiêu đề = tick cả trang). */
const TICK_COLUMN: SimpleTableColumn<ShiftCashLineDTO> = { key: 'tick', label: 'shift.lines.col.tick', hideLabel: true, width: '3rem' };
// Độ rộng cột có ô lọc: chữ gợi ý + số gõ vào phải lọt trong ô (ô lọc của lõi mất ≈ 81px cho đệm ô + đệm khung + biểu tượng lọc: «Mã tham chiếu» 86px ⇒ cột ≥ 11rem; số 10 ký tự «45.000.000» 65px ⇒ cột ≥ 10rem).
/**
 * Thẻ Thu / Hoàn: Đơn · Khách · Phòng nhận phần dư của khung (`fill`, bảng `fixed`, mọi cột khai `width` tuyệt đối). Ô lọc = khoá cột (`who` · `content` · `ref` · `amount`) — cũng là tên tham số gửi máy chủ.
 * Cột Giờ ghi KHÔNG có ô lọc: giờ do hệ thống ghi, một ca chỉ vài chục giờ — người dùng tìm theo đơn / số tiền, không theo giờ.
 */
const TX_COLUMNS: SimpleTableColumn<ShiftCashLineDTO>[] = [
  TICK_COLUMN,
  { key: 'time', label: 'shift.movement.createdDate', width: '9.5rem' },
  { key: 'who', label: 'shift.lines.col.order', width: '18rem', fill: true, find: findText({ placeholder: 'shift.lines.find.order', maxLength: SHIFT_LINE_FIND_MAX }) },
  { key: 'content', label: 'shift.lines.col.method', width: '12rem', find: findText({ placeholder: 'shift.lines.find.content', maxLength: SHIFT_LINE_FIND_MAX }) },
  { key: 'ref', label: 'shift.tx.ref', width: '11.5rem', find: findText({ placeholder: 'shift.lines.find.ref', maxLength: SHIFT_LINE_FIND_MAX }) },
  { key: 'amount', label: 'shift.movement.amount', align: 'end', width: '10rem', find: findText({ placeholder: 'shift.lines.find.amount', maxLength: AMOUNT_FIND_MAX }) },
];
/** Thẻ Nộp két / Chi: cột «Người nhận» thay Đơn · Khách · Phòng, «Lý do» thay phương thức, không có mã tham chiếu. */
const BOOK_COLUMNS: SimpleTableColumn<ShiftCashLineDTO>[] = [
  TICK_COLUMN,
  { key: 'time', label: 'shift.movement.createdDate', width: '9.5rem' },
  { key: 'who', label: 'shift.movement.recipient', width: '18rem', find: findText({ placeholder: 'shift.lines.find.recipient', maxLength: SHIFT_LINE_FIND_MAX }) },
  { key: 'content', label: 'shift.movement.reason', width: '18rem', fill: true, find: findText({ placeholder: 'shift.lines.find.reason', maxLength: SHIFT_LINE_FIND_MAX }) },
  { key: 'amount', label: 'shift.movement.amount', align: 'end', width: '10rem', find: findText({ placeholder: 'shift.lines.find.amount', maxLength: AMOUNT_FIND_MAX }) },
];

@Component({
  selector: 'app-shift-cash-lines-view',
  standalone: true,
  imports: [SharedModule, GTabsComponent, GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './shift-cash-lines-view.component.html',
  styleUrl: './shift-cash-lines-view.component.scss',
})
export class ShiftCashLinesViewComponent {
  private readonly translate = inject(TranslateService);

  /** Phiếu đóng ca (số dòng + tổng tiền của cả bốn khoản) — chữ của thẻ và số «= số ở phiếu». */
  readonly sheet = input<ShiftCloseSheetDTO | null>(null);
  /** Lời gọi đang xem: thẻ · bộ lọc theo cột · cột sắp · trang. Do hộp bọc giữ (đổi qua `queryChange`). */
  readonly query = input.required<ShiftCashLinesQuery>();
  /** Kết quả của lời gọi (một trang); null = chưa có. Gán đối tượng MỚI mỗi lần nạp xong (bảng lõi là OnPush). */
  readonly page = input<ShiftCashLinesPageDTO | null>(null);
  /** Lần nạp ĐẦU chưa xong · đã có · nạp lỗi (hiện «Thử lại»). */
  readonly phase = input<'loading' | 'ready' | 'error'>('ready');
  /** Câu máy chủ từ chối lượt đọc (ca đã đổi…); null = lỗi kết nối. */
  readonly errorMessage = input<string | null>(null);
  /** Đang nạp lại KHI đã có dòng: giữ dòng cũ, mờ nhẹ (chỉ khi chờ quá 250 ms — hộp bọc dùng `LoadGate`). */
  readonly dim = input(false);
  /** Người xem được mở hộp đơn đặt phòng (Reservation/Detail) — không thì mã đơn chỉ là chữ. */
  readonly canOpenOrder = input(false);
  /** Dấu chờ nhỏ ở chân bảng (cùng điều kiện với `dim`). */
  readonly mark = input(false);
  /** Số ms ô lọc chữ / số ngừng gõ rồi tự áp (lõi mặc định 0 = chỉ Enter; cùng số 400 với lưới phòng của Đơn đặt phòng). */
  readonly findDebounce = 400;

  readonly queryChange = output<ShiftCashLinesQuery>();
  readonly retry = output<void>();
  /** Bấm mã đơn: mở chi tiết đơn (hộp bọc lo — chỉ phát khi `canOpenOrder`). */
  readonly openOrder = output<ShiftCashLineDTO>();

  readonly pageSizeOptions = [...SHIFT_LINE_PAGE_SIZES];

  /**
   * Dòng đã tick — MỘT `SelectionModel` (CDK, cùng loại mà `g-table-footer [selection]` đọc) cho MỖI thẻ nên chân bảng chỉ đếm / bỏ chọn của thẻ đang xem; so theo mã dòng (mã dòng không trùng giữa bốn khoản,
   * và trang mới nạp là đối tượng mới). `tickRev` là tín hiệu «tick vừa đổi» để template / `computed` vẽ lại (SelectionModel không phải signal).
   */
  private readonly selections: Record<ShiftLineKind, SelectionModel<ShiftTick>> = {
    [SHIFT_LINE_KIND.Receipt]: this.newSelection(),
    [SHIFT_LINE_KIND.Refund]: this.newSelection(),
    [SHIFT_LINE_KIND.Drop]: this.newSelection(),
    [SHIFT_LINE_KIND.Payout]: this.newSelection(),
  };
  readonly tickRev = signal(0);
  /** Số dòng + tổng của mỗi khoản ở lượt đọc gần nhất — mốc để biết tick còn đúng không. */
  private readonly seen: Partial<Record<ShiftLineKind, ShiftCashLinesPageDTO>> = {};

  /** Mỗi trang mới về: khoản đang xem đổi số dòng / tổng so với lượt trước ⇒ bỏ tick của khoản đó. */
  constructor() {
    effect(() => {
      const page = this.page();
      if (!page) return;
      untracked(() => {
        const kind = this.kind();
        if (ticksStale(this.seen[kind], page)) this.selections[kind].clear();
        this.seen[kind] = page;
      });
    });
  }

  /** Bộ tick của một thẻ: chọn nhiều, so theo mã dòng, đổi thì báo `tickRev`. */
  private newSelection(): SelectionModel<ShiftTick> {
    const model = new SelectionModel<ShiftTick>(true, [], true, (a, b) => a.id === b.id);
    model.changed.subscribe(() => this.tickRev.update((n) => n + 1));
    return model;
  }

  readonly kind = computed<ShiftLineKind>(() => this.query().kind);
  readonly isTx = computed(() => isTransactionLineKind(this.kind()));
  readonly tabIndex = computed(() => LINE_TABS.findIndex((tab) => tab.kind === this.kind()));
  /** Hậu tố khoá i18n của thẻ đang xem (`receipt` · `refund` · `drop` · `payout`). */
  readonly tabId = computed(() => LINE_TABS[Math.max(0, this.tabIndex())].id);
  /**
   * Thân bảng đang ở trạng thái nào. Bảng (đầu bảng + hàng lọc dính) LUÔN được vẽ; chỉ phần dưới hàng lọc đổi:
   * chờ lần nạp đầu / vừa đổi thẻ (khung chờ) · lỗi nạp (nút «Thử lại») · khoản không có dòng nào trong ca (theo máy chủ) · lọc không khớp (nút «Xoá lọc») · có dòng.
   */
  readonly view = computed<'loading' | 'error' | 'emptyKind' | 'noMatch' | 'rows'>(() => {
    if (this.phase() === 'error') return 'error';
    const page = this.page();
    if (this.phase() === 'loading' || !page) return 'loading';
    if (page.allCount === 0) return 'emptyKind';
    return page.items.length === 0 ? 'noMatch' : 'rows';
  });
  /** Ba cột bấm tiêu đề để sắp (khoá cột = tên cột sắp). */
  readonly sortKeys: readonly ShiftLineSort[] = ['time', 'who', 'amount'];
  readonly columns = computed(() => (this.isTx() ? TX_COLUMNS : BOOK_COLUMNS));
  readonly rows = computed(() => (this.view() === 'rows' ? (this.page()?.items ?? []) : []));
  /** Bộ lọc theo cột đang áp (cùng đối tượng với ô lọc của bảng — bảng bỏ qua giá trị dội lại để giữ chữ đang gõ). */
  readonly find = computed(() => this.query().find);
  readonly filtered = computed(() => hasLineFind(this.find()));

  /** Nhãn thẻ «Thu (12) · 11.540.000»; thẻ 0 dòng vẫn hiện «Chi (0) · 0». Chưa có phiếu ⇒ chỉ tên thẻ. */
  readonly tabs = computed<GTabDef[]>(() => LINE_TABS.map((tab) => {
    const name = this.translate.instant(`shift.lines.tab.${tab.id}`);
    const fig = lineFigures(this.sheet(), tab.kind);
    return { id: tab.id, label: fig ? this.translate.instant('shift.lines.tabLabel', { name, count: fig.count, amount: this.money(fig.amount) }) : name };
  }));

  /** «Cộng N dòng = số ở phiếu đóng ca: X» — của CẢ khoản (không theo tìm kiếm). Chưa có trang ⇒ lấy số ở phiếu. */
  readonly totalText = computed(() => {
    const p = this.page();
    const fig = lineFigures(this.sheet(), this.kind());
    const count = p?.allCount ?? fig?.count ?? 0;
    const amount = p?.allAmount ?? fig?.amount ?? 0;
    return this.translate.instant('shift.lines.total', { count, amount: this.money(amount) });
  });
  readonly filteredText = computed(() => {
    const p = this.page();
    return this.translate.instant('shift.lines.filtered', { count: p?.total ?? 0, amount: this.money(p?.amount ?? 0) });
  });

  // ── Tick «đã đối chiếu» (chỉ trên màn) ──
  /** `SelectionModel` của thẻ đang xem (đưa thẳng cho `g-table-footer [selection]`). */
  readonly selection = computed(() => this.selections[this.kind()]);
  readonly tickedCount = computed(() => { this.tickRev(); return this.selection().selected.length; });
  readonly tickedAmount = computed(() => { this.tickRev(); return this.selection().selected.reduce((sum, tick) => sum + tick.amount, 0); });
  readonly tickedText = computed(() => this.translate.instant('shift.lines.ticked', { count: this.tickedCount(), amount: this.money(this.tickedAmount()) }));
  /** Cả trang đã tick / một phần (ô ở tiêu đề cột). */
  readonly pageAll = computed(() => { this.tickRev(); return this.rows().length > 0 && this.rows().every((row) => this.isTicked(row)); });
  readonly pageSome = computed(() => { this.tickRev(); return !this.pageAll() && this.rows().some((row) => this.isTicked(row)); });
  /** Tô nhẹ dòng đã tick (tông `primary` = màu dòng được chọn của bảng lõi). Hàm MỚI mỗi lần tick đổi (bảng lõi là OnPush: cùng tham chiếu thì không vẽ lại). */
  readonly rowTone = computed(() => {
    this.tickRev();
    const selection = this.selection();
    return (row: ShiftCashLineDTO): 'primary' | null => (selection.isSelected(this.asTick(row)) ? 'primary' : null);
  });

  /** Dòng của thẻ đang xem thành giá trị tick (mã, khoản, số tiền). */
  private asTick(row: ShiftCashLineDTO): ShiftTick { return { id: row.id, kind: this.kind(), amount: row.amount }; }

  /** Dòng đang được tick «đã đối chiếu» chưa. */
  isTicked(row: ShiftCashLineDTO): boolean { this.tickRev(); return this.selection().isSelected(this.asTick(row)); }

  /** Tick / bỏ tick một dòng. */
  tickRow(row: ShiftCashLineDTO, on: boolean): void {
    if (on) this.selection().select(this.asTick(row)); else this.selection().deselect(this.asTick(row));
  }

  /** Tick / bỏ tick CẢ TRANG đang xem (chỉ các dòng đang hiện; dòng ở trang khác giữ nguyên). */
  tickPage(on: boolean): void {
    const ticks = this.rows().map((row) => this.asTick(row));
    if (on) this.selection().select(...ticks); else this.selection().deselect(...ticks);
  }

  // ── Lời gọi mới (máy chủ tìm / sắp / phân trang) ──
  /** Đổi thẻ: bắt đầu lại từ lời gọi mặc định của thẻ đó (mới nhất trước, trang 1, XOÁ bộ lọc vì mỗi thẻ có cột khác nhau); cỡ trang và tick giữ. */
  pickTab(index: number): void {
    const tab = LINE_TABS[index];
    if (!tab || tab.kind === this.kind()) return;
    this.queryChange.emit(defaultLineQuery(tab.kind, this.query().pageSize));
  }

  /** Ô lọc ở hàng lọc áp (ngừng gõ / Enter / chọn xong): lời gọi mới từ trang 1. `value` là CHÍNH đối tượng bảng vừa phát — giữ nguyên tham chiếu để bảng không đặt lại ô đang gõ. */
  onFind(value: SimpleTableFindValue): void {
    this.queryChange.emit({ ...this.query(), find: value as ShiftLineFind, pageIndex: 1 });
  }

  /** «Xoá lọc» ở trạng thái «Không có dòng khớp»: về bộ lọc rỗng (bảng nhận `findValue` mới ⇒ xoá chữ trong mọi ô lọc, không phát lại). */
  clearFind(): void { this.queryChange.emit({ ...this.query(), find: {}, pageIndex: 1 }); }

  /** Bấm tiêu đề cột: cột đang sắp ⇒ đảo chiều; cột mới ⇒ giờ ghi mới nhất trước, còn lại tăng dần. Về trang 1. */
  toggleSort(sort: ShiftLineSort): void {
    const q = this.query();
    const dir = q.sort === sort ? (q.dir === 'asc' ? 'desc' : 'asc') : (sort === 'time' ? 'desc' : 'asc');
    this.queryChange.emit({ ...q, sort, dir, pageIndex: 1 });
  }

  /** Chiều sắp của cột (null = không sắp theo cột này). */
  sortDir(sort: ShiftLineSort): 'asc' | 'desc' | null { return this.query().sort === sort ? this.query().dir : null; }

  /** Mũi tên của nút sắp: chỉ chiều đang sắp; cột chưa sắp hiện mũi tên đôi. */
  sortIcon(sort: ShiftLineSort): string {
    const dir = this.sortDir(sort);
    return dir === 'asc' ? 'arrow_upward' : dir === 'desc' ? 'arrow_downward' : 'swap_vert';
  }

  /** Tên truy cập của nút sắp: «Sắp xếp theo Giờ ghi, đang tăng dần». */
  sortLabel(labelKey: string, sort: ShiftLineSort): string {
    const dir = this.sortDir(sort);
    const base = this.translate.instant('shift.lines.sortBy', { column: this.translate.instant(labelKey) });
    return dir ? `${base}, ${this.translate.instant(dir === 'asc' ? 'shift.lines.sortAsc' : 'shift.lines.sortDesc')}` : base;
  }

  /** Đổi trang / cỡ trang ở chân bảng (đổi cỡ trang thì về trang 1). */
  onPage(event: PageEvent): void {
    const q = this.query();
    this.queryChange.emit({ ...q, pageSize: event.pageSize, pageIndex: event.pageSize !== q.pageSize ? 1 : event.pageIndex + 1 });
  }

  /** Giờ ghi hiện «ngày hệ thống + giờ» (decisions #43); rê chuột xem giờ máy thật. */
  readonly at = systemAt;

  readonly trackRow = (_index: number, row: ShiftCashLineDTO): number => row.id;

  /** Câu cho trình đọc màn hình của ô tick một dòng: mã đơn / người nhận + số tiền. */
  tickName(row: ShiftCashLineDTO): string {
    return this.translate.instant('shift.lines.tickRow', { what: `${row.reservationRef ?? row.note ?? row.id} · ${this.money(row.amount)}` });
  }

  /** Định dạng số tiền VND nguyên có dấu phân cách hàng nghìn. */
  money(value: number): string { return formatMoneyVi(value, { maxDecimals: 0 }); }
}
