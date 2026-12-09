// parts/rsv-rooms-grid.component.ts — LƯỚI «phòng-đơn × đêm» của tab «Phòng & giá». HÀNH VI GIỮ NGUYÊN theo các điểm dev đã chốt (#113 cột tiền · #114 khối dính / lọc trong cột · #114b ô tìm khách + thứ tự khung hẹp ·
// #118 mặc định CHỈ đêm của ngày hệ thống, «Sửa giá» chỉ khi xem mọi đêm). Bề rộng / thứ tự / tông = hàm thuần THẬT của màn (reservation.detail.util). Khối hiển thị: nhận phòng-đơn giả, phát (picked);
// lọc chip / cột / tên khách / phân trang là trạng thái XEM tại chỗ (màn thật lọc ở máy chủ). Chế độ gõ giá KHÔNG vẽ lại (ngoài phạm vi đợt này).
// Dev 2026-12-08: chip «Chưa xếp» · «Chưa có khách» đứng ngay sau «Tất cả» · cột «Hôm nay» nền trung tính (chỉ dòng đang chọn có màu chính) · số phòng đang chọn thành nhãn đậm + «›»
// · ô «chọn tất cả» ba trạng thái ở tiêu đề cột tick (gSimpleHead).
import { ChangeDetectionStrategy, ChangeDetectorRef, Component, ElementRef, NgZone, OnDestroy, OnInit, ViewChild, inject, input, output } from '@angular/core';
import { SelectionModel } from '@angular/cdk/collections';
import type { PageEvent } from '@angular/material/paginator';
import { TranslateService } from '@ngx-translate/core';
import { formatDateTime } from '@core/utils/date.util';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';
import { GListToolbarComponent } from '@ui/advanced-search/g-list-toolbar.component';
import type { StatusChip } from '@ui/status-chips/status-chips.state';
import type { BulkActionItem } from '@ui/table/g-table-footer/g-table-footer.component';
import type { SimpleTableCellSpan, SimpleTableCellTone, SimpleTableColumn, SimpleTableRowTone } from '@ui/simple-table';
import type { SimpleTableFindValue } from '@ui/simple-table/simple-table-find';
import { findText } from '@ui/table/g-cell-find/find.model';
import { RESERVATION_STATUS_PILL, moneyText, signedMoneyText, statusIconName, statusToneClass } from '../../../main/reservation/reservation.list.util';
import {
  GRID_END_COLS, GRID_LEFT_COLS, GRID_NIGHT_WIDTH, GRID_ROOM_WIDTH, GRID_TODAY_WIDTH, GRID_TOTAL_WIDTH, arrangeGridEnd, dayShort, folioColumnTone, gridStickyEnd, hourlySpan, roomMoneyColumns,
  shownNights, stickyEndWidth, todayScrollLeft, typeColumnWidth, visibleChips,
} from '../../../main/reservation/reservation.detail.util';
import { BATCH_OP_KEYS, BATCH_SELECTION_OPS } from '../../../main/reservation/reservation.batch.model';
import type { BatchOp } from '../../../main/reservation/reservation.batch.model';
import { eligibleIds } from '../../../main/reservation/reservation.batch.util';
import type { SampleRoom } from '../reservation.sample-data';

interface Cell { price: number; icon: string | null; tone: SimpleTableCellTone | null; past: boolean }
interface TimeView { text: string; actual: boolean; tip: string }
interface Row {
  id: number; filler: boolean; source: SampleRoom | null; cells: Record<string, Cell>; total: number; label: string; typeName: string; statusText: string; statusTone: string; statusIcon: string;
  hourly: boolean; hourlyText: string; selected: boolean; guestsText: string; noGuest: boolean; manual: boolean;
  serviceText: string; serviceClass: string; serviceTip: string; paidText: string; paidClass: string; folioText: string; folioClass: string;
  timeIn: TimeView; timeOut: TimeView;
}
interface NightCol { key: string; day: string; today: boolean; label: { key: string; params: Record<string, unknown> } }

/** Cột «Nhận / Trả» (dev 2026-12-09): đứng sau khối dính trái, trước các cột đêm; hai dòng để khung 1366 không phải cuộn ngang. */
const TIMES_WIDTH = 116;
const NO_TIME: TimeView = { text: '', actual: false, tip: '' };

const FILLER: Row = { id: -1, filler: true, source: null, cells: {}, total: 0, label: '', typeName: '', statusText: '', statusTone: '', statusIcon: '', hourly: false, hourlyText: '', selected: false, guestsText: '', noGuest: false, manual: false, serviceText: '', serviceClass: '', serviceTip: '', paidText: '', paidClass: '', folioText: '', folioClass: '', timeIn: NO_TIME, timeOut: NO_TIME };

@Component({
  selector: 'app-rsv-rooms-grid',
  standalone: true,
  imports: [SharedModule, GEmptyStateComponent, GListToolbarComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './rsv-rooms-grid.component.html',
  styleUrl: './rsv-rooms-grid.component.scss',
})
export class RsvRoomsGridComponent implements OnInit, OnDestroy {
  private readonly translate = inject(TranslateService);
  private readonly cdr = inject(ChangeDetectorRef);
  private readonly zone = inject(NgZone);

  readonly rooms = input.required<SampleRoom[]>();
  readonly nights = input.required<string[]>();
  readonly systemDate = input.required<string>();
  readonly viewAll = input(false);
  readonly canWrite = input(true);
  readonly selectedId = input<number | null>(null);
  /** Phòng đã tick sẵn (ca chụp «chọn một phần» / «chọn tất cả»). */
  readonly preselected = input<number[]>([]);
  readonly picked = output<number>();
  /** Chọn một mục «Thao tác lô» ở chân lưới: loại lô + các phòng hợp lệ trong số đã tick. */
  readonly bulk = output<{ op: BatchOp; ids: number[] }>();

  all = false;
  chip = 'all';
  guestSearch = '';
  find: SimpleTableFindValue = {};
  page = 1;
  pageSize = 50;
  readonly pageSizeOptions = [20, 50, 100];
  stickyEnd: number = GRID_END_COLS.length;
  columns: SimpleTableColumn<Row>[] = [];
  shownCols: NightCol[] = [];
  rows: Row[] = [];
  gridRows: Row[] = [];
  chips: StatusChip[] = [];
  footer: Record<string, number | null> | null = null;
  legend: ('manual' | 'posted' | 'out')[] = [];
  filteredTotal = 0;
  outside: 'before' | 'after' | null = null;
  current: number | null = null;

  readonly selection = new SelectionModel<number>(true, []);
  bulkActions: BulkActionItem[] = [];
  /** Trần một lô (cấu hình CF-10 của màn thật). */
  readonly maxBatch = 100;

  readonly isChipActive = (c: StatusChip): boolean => c.key === this.chip;
  readonly rowTone: SimpleTableRowTone<Row> = (row) => (row.selected ? 'primary' : null);
  readonly cellSpan: SimpleTableCellSpan<Row> = (row, column) => hourlySpan(row.hourly && !row.filler, column.key, this.shownCols[0]?.key ?? null, this.shownCols.length);
  readonly trackRow = (_i: number, row: Row): number => row.id;
  readonly money = moneyText;

  ngOnInit(): void {
    this.all = this.viewAll();
    this.current = this.selectedId() ?? this.rooms()[0]?.room.id ?? null;
    this.selection.select(...this.preselected());
    this.buildBulk();
    this.buildChips();
    this.buildColumns();
  }

  /** Nút thao tác lô như màn thật: nhãn kèm số phòng HỢP LỆ trong số đã chọn; 0 ⇒ khoá. */
  private buildBulk(): void {
    const chosen = new Set(this.selection.selected);
    const rooms = this.rooms().map((r) => r.room);
    this.bulkActions = BATCH_SELECTION_OPS.map((op) => {
      const count = eligibleIds(op, rooms, chosen).length;
      return { icon: 'checklist', label: `${this.translate.instant(`reservation.batch.op.${BATCH_OP_KEYS[op]}`)} (${count})`, disabled: count === 0, click: () => this.bulk.emit({ op, ids: eligibleIds(op, rooms, new Set(this.selection.selected)) }) };
    });
  }

  // Ô «chọn tất cả»: phạm vi = các phòng của TRANG ĐANG XEM (sau lọc) mà thao tác lô được (Đã đặt / Đang ở).
  private get pageSelectable(): Row[] { return this.rows.filter((r) => this.selectable(r)); }
  get canSelectAll(): boolean { return this.pageSelectable.length > 0; }
  get allPicked(): boolean { const list = this.pageSelectable; return list.length > 0 && list.every((r) => this.selection.isSelected(r.id)); }
  get somePicked(): boolean { return this.pageSelectable.some((r) => this.selection.isSelected(r.id)); }
  toggleAll(on: boolean): void {
    const ids = this.pageSelectable.map((r) => r.id);
    if (on) this.selection.select(...ids); else this.selection.deselect(...ids);
    this.buildBulk();
  }
  /** Còn cột đêm KHÔNG phải hôm nay đang hiện ⇒ ô giá có tô nền (giá tay / đã ghi) ⇒ chú giải mới vẽ ô màu. */
  get tintedNights(): boolean { return this.shownCols.some((n) => !n.today); }

  get canToggle(): boolean { return this.nights().length > 1; }
  get seesAll(): boolean { return this.all || this.nights().length <= 1; }
  get showToolbar(): boolean { return this.rooms().length > 1 || this.canToggle || this.canWrite(); }
  get showPager(): boolean { return this.filteredTotal > this.pageSizeOptions[0]; }
  // +24: đầu cột «Hôm nay · T3 01/12» cỡ 14px (bảng Material) cần rộng hơn khuôn 13px của màn thật.
  private get nightWidth(): number { return this.all || this.nights().length <= 1 ? GRID_NIGHT_WIDTH : GRID_TODAY_WIDTH + 24; }

  toggleNights(): void { this.all = !this.all; this.buildColumns(); this.scrollPending = true; setTimeout(() => this.fit(), 0); }
  selectChip(c: StatusChip): void { this.chip = c.key; this.page = 1; this.refresh(); }
  searchGuest(value: string): void { this.guestSearch = value ?? ''; this.page = 1; this.refresh(); }
  onFind(value: SimpleTableFindValue): void { this.find = value; this.page = 1; this.refresh(); }
  clearFilter(): void { this.chip = 'all'; this.guestSearch = ''; this.find = {}; this.page = 1; this.refresh(); }
  onPage(e: PageEvent): void { this.pageSize = e.pageSize; this.page = e.pageIndex + 1; this.refresh(); }
  pick(row: Row): void { if (row.filler) return; this.current = row.id; this.refresh(); this.picked.emit(row.id); }
  selectable(row: Row): boolean { return !!row.source && this.canWrite() && (row.source.room.status === 1 || row.source.room.status === 3); }
  toggleSelect(row: Row): void { this.selection.toggle(row.id); this.buildBulk(); }

  private matches(key: string, r: SampleRoom): boolean {
    const s = r.room.status;
    switch (key) {
      case 'booked': return s === 1;
      case 'checkin': return s === 3;
      case 'checkout': return s === 4;
      case 'cancel': return s === 2;
      case 'noShow': return s === 0;
      case 'unassigned': return !r.room.roomCode;
      case 'noGuest': return r.room.guestCount === 0;
      default: return true;
    }
  }

  private buildChips(): void {
    // «Chưa xếp» · «Chưa có khách» đứng ngay sau «Tất cả»: hàng chip của lõi gom vào «+N» từ CUỐI ⇒ hai việc cần làm không bị giấu (đoàn 34 phòng, 1366).
    const keys = ['all', 'unassigned', 'noGuest', 'booked', 'checkin', 'checkout', 'cancel', 'noShow'];
    const chips: StatusChip[] = keys.map((key, i) => ({
      key, id: key === 'all' ? null : i, name: key === 'all' ? '' : this.translate.instant(`reservation.chip.${key}`), count: this.rooms().filter((r) => this.matches(key, r)).length,
    }));
    this.chips = this.rooms().length > 1 ? visibleChips(chips, this.isChipActive) : [];
  }

  private typeItems(): { id: number; name: string }[] {
    const seen = new Map<number, string>();
    for (const r of this.rooms()) seen.set(r.room.roomTypeId, r.room.roomTypeName ?? '');
    return [...seen].map(([id, name]) => ({ id, name }));
  }
  private typeCache: { id: number; name: string }[] | null = null;

  private buildColumns(): void {
    const sys = this.systemDate();
    const days = [...this.nights()].sort();
    const pick = shownNights(days, sys, this.all);
    this.outside = days.length > 1 ? pick.outside : null;
    this.shownCols = pick.days.map((day) => {
      const dow = new Date(+day.slice(0, 4), +day.slice(5, 7) - 1, +day.slice(8, 10)).getDay();
      const head = day === sys ? (this.all ? 'reservation.grid.nightToday' : 'reservation.grid.todayHead') : 'reservation.grid.night';
      return { key: `n:${day}`, day, today: day === sys, label: { key: head, params: { dow: this.translate.instant(`reservation.grid.dow.${dow}`), day: dayShort(day) } } };
    });
    this.typeCache ??= this.typeItems();
    this.columns = arrangeGridEnd<SimpleTableColumn<Row>>([
      { key: 'sel', label: 'reservation.grid.colSelect', hideLabel: true, width: `${GRID_LEFT_COLS[0].width}px`, align: 'center' },
      { key: 'room', label: 'reservation.grid.colRoom', width: `${GRID_LEFT_COLS[1].width}px`, find: { ...findText({ placeholder: 'reservation.grid.findRoom', maxLength: 100 }), param: 'roomCode' } },
      { key: 'status', label: 'reservation.grid.colStatus', width: `${GRID_LEFT_COLS[2].width}px` },
      { key: 'type', label: 'reservation.grid.colType', width: `var(--rv-type-w, ${GRID_LEFT_COLS[3].width}px)`, ellipsis: true, value: (row) => row.typeName || null,
        find: { type: 'select' as const, items: () => this.typeCache!, isNumber: true, param: 'roomTypeId' } },
      { key: 'guests', label: 'reservation.grid.colGuests', width: `${GRID_LEFT_COLS[4].width}px`, align: 'end' },
      { key: 'times', label: 'reservation.grid.colTimes', width: `${TIMES_WIDTH}px` },
      ...this.shownCols.map((n): SimpleTableColumn<Row> => ({
        key: n.key, label: n.label, type: 'number', decimals: 0, width: `${this.nightWidth}px`,
        // Cột HÔM NAY nền TRUNG TÍNH (tiêu đề + ô); dòng đang chọn để màu của dòng (primary) xuyên suốt.
        ...(n.today ? { headerClass: 'g-simple-table__tone--muted', headerTooltip: 'reservation.grid.todayTip' } : {}),
        value: (row) => row.cells[n.day]?.price ?? null,
        cellTone: (_v, row) => (row.filler ? null : n.today ? (row.selected ? null : 'muted') : row.cells[n.day]?.tone ?? (row.hourly ? null : 'muted')),
      })),
      { key: 'total', label: 'reservation.grid.total', type: 'number', decimals: 0, width: `${GRID_TOTAL_WIDTH}px`, headerTooltip: 'reservation.grid.totalTip', value: (row) => row.total },
      { key: 'service', label: 'reservation.grid.colService', width: `${GRID_END_COLS[1].width}px`, align: 'end', headerTooltip: 'reservation.grid.colServiceTip' },
      { key: 'paid', label: 'reservation.grid.colPaid', width: `${GRID_END_COLS[2].width}px`, align: 'end', headerTooltip: 'reservation.grid.colPaidTip' },
      { key: 'folio', label: 'reservation.grid.colFolio', width: `${GRID_END_COLS[3].width}px`, align: 'end', headerTooltip: 'reservation.grid.colFolioTip' },
    ], this.stickyEnd);
    this.refresh();
  }

  /** Giờ THỰC (chữ thường) nếu đã có, chưa có thì giờ DỰ KIẾN (chữ mờ); tooltip nói rõ cả hai. */
  private timeView(kind: 'In' | 'Out', planned: string, actual: string | null | undefined): TimeView {
    const full = (v: string): string => formatDateTime(v, 'dd/MM/yyyy HH:mm') || '—';
    const key = `reservation.grid.time${kind}${actual ? 'Actual' : 'Planned'}`;
    // Trong ô: năm hai số (cột hẹp) — vẫn phân biệt được khi khách ở vắt qua năm mới; tooltip ghi đủ.
    return { text: formatDateTime(actual ?? planned, 'dd/MM/yy HH:mm') || '—', actual: !!actual, tip: this.translate.instant(key, { at: full(actual ?? planned), plan: full(planned) }) };
  }

  private toRow(r: SampleRoom): Row {
    const room = r.room;
    const sys = this.systemDate();
    const cells: Record<string, Cell> = {};
    for (const [day, p] of Object.entries(r.prices)) {
      cells[day] = { price: p.price, icon: p.posted ? 'check_circle' : p.manual ? 'edit' : null, tone: p.posted ? 'success' : p.manual ? 'primary' : null, past: day < sys };
    }
    const pill = RESERVATION_STATUS_PILL[room.status];
    const hourly = room.rentalType === 1;
    const money = roomMoneyColumns(room, null, { money: moneyText, t: (key, params) => this.translate.instant(key, params) });
    const tone = folioColumnTone(room.folioBalance);
    return {
      id: room.id, filler: false, source: r, cells, total: Object.values(r.prices).reduce((a, p) => a + p.price, 0),
      label: room.roomCode ? this.translate.instant('reservation.label.room', { code: room.roomCode }) : this.translate.instant('reservation.grid.unassignedShort'),
      typeName: room.roomTypeName ?? '', statusText: pill ? this.translate.instant(pill.textKey) : '—', statusTone: statusToneClass(room.status), statusIcon: statusIconName(room.status) || 'help',
      hourly, hourlyText: hourly ? this.translate.instant('reservation.grid.hourly', { n: Math.round((Date.parse(room.checkOutTime) - Date.parse(room.checkInTime)) / 3_600_000) }) : '',
      selected: this.current === room.id, guestsText: `${room.guestCount}/${room.adults + room.childrens}`, noGuest: room.guestCount === 0, manual: Object.values(r.prices).some((p) => p.manual),
      serviceText: money.service.text, serviceClass: money.service.cls, serviceTip: money.service.tip, paidText: money.paid.text, paidClass: money.paid.cls,
      folioText: signedMoneyText(room.folioBalance), folioClass: tone ? `g-text--${tone}` : '',
      timeIn: this.timeView('In', room.checkInTime, room.actualCheckInTime), timeOut: this.timeView('Out', room.checkOutTime, room.actualCheckOutTime),
    };
  }

  refresh(): void {
    const code = String(this.find['roomCode'] ?? '').trim().toLowerCase();
    const type = Number(this.find['roomTypeId'] ?? 0);
    const guest = this.guestSearch.trim().toLowerCase();
    const hits = this.rooms().filter((r) => this.matches(this.chip, r) && (!code || (r.room.roomCode ?? '').toLowerCase().includes(code)) && (!type || r.room.roomTypeId === type)
      && (guest.length < 2 || r.guests.some((g) => (g.fullName ?? '').toLowerCase().includes(guest))));
    this.filteredTotal = hits.length;
    const start = (this.page - 1) * this.pageSize;
    const views = hits.slice(start, start + this.pageSize).map((r) => this.toRow(r));
    this.rows = views;
    this.gridRows = views.length ? [...views, FILLER] : [];
    const footer: Record<string, number | null> = { total: views.reduce((a, v) => a + v.total, 0) };
    for (const n of this.shownCols) footer[n.key] = views.reduce((a, v) => a + (v.cells[n.day]?.price ?? 0), 0);
    this.footer = views.length ? footer : null;
    const shown = this.shownCols.map((n) => n.day);
    const cells = views.flatMap((v) => shown.map((d) => v.cells[d]).filter((c): c is Cell => !!c));
    this.legend = [
      ...(cells.some((c) => c.icon === 'edit') ? ['manual' as const] : []),
      ...(cells.some((c) => c.icon === 'check_circle') ? ['posted' as const] : []),
      ...(views.some((v) => !v.hourly && shown.some((d) => !v.cells[d])) ? ['out' as const] : []),
    ];
  }

  // ───── Đo khung lưới (như màn thật): hàng đệm giữ «Tổng theo đêm» ở đáy · cột «Loại phòng» nhận phần dư · số cột dính phải theo bề rộng ─────

  private host: HTMLElement | null = null;
  private frame: HTMLElement | null = null;
  private observer: ResizeObserver | null = null;
  private fillerPx = 0;
  private typePx = 0;
  private scrollPending = true;

  @ViewChild('grid', { read: ElementRef }) set grid(ref: ElementRef<HTMLElement> | undefined) {
    const host = ref?.nativeElement ?? null;
    if (host === this.host) return;
    this.observer?.disconnect();
    this.host = host;
    this.fillerPx = 0;
    this.typePx = 0;
    if (host) setTimeout(() => this.bind(), 0);
  }

  private bind(): void {
    if (!this.host) return;
    this.frame = this.host.querySelector<HTMLElement>('.g-simple-table__scroll');
    if (!this.frame) return;
    this.frame.style.scrollbarWidth = 'thin';
    this.observer = new ResizeObserver(() => this.fit());
    this.observer.observe(this.host);
    this.observer.observe(this.frame);
    const table = this.frame.querySelector('table');
    if (table) this.observer.observe(table);
    this.fit();
  }

  private fit(): void {
    const { host, frame } = this;
    const table = frame?.querySelector('table');
    if (!host || !frame || !table) return;
    const end = gridStickyEnd(frame.clientWidth - TIMES_WIDTH);
    if (end !== this.stickyEnd) this.zone.run(() => { this.stickyEnd = end; this.buildColumns(); this.cdr.markForCheck(); });
    let type = typeColumnWidth(frame.clientWidth - TIMES_WIDTH, this.shownCols.length, this.nightWidth);
    // Khung hẹp (chỉ «Tổng» dính) + chỉ cột hôm nay: dồn phần lẻ cho «Loại phòng» để không cột tiền nào bị «Tổng» che DỞ («400.000» còn «40»).
    if (end === 1 && this.shownCols.length === 1) {
      const free = frame.clientWidth - (GRID_ROOM_WIDTH + TIMES_WIDTH + this.nightWidth + GRID_TOTAL_WIDTH);
      let whole = 0;
      for (const column of GRID_END_COLS.slice(1)) { if (whole + column.width > free) break; whole += column.width; }
      if (free > whole) type = GRID_LEFT_COLS[3].width + (free - whole);
    }
    if (type !== this.typePx) { this.typePx = type; host.style.setProperty('--rv-type-w', `${type}px`); }
    const bar = frame.offsetHeight - frame.clientHeight;
    const filler = Math.max(0, Math.floor(host.clientHeight - bar - (table.offsetHeight - this.fillerPx)));
    if (filler !== this.fillerPx) { this.fillerPx = filler; host.style.setProperty('--rv-filler-h', `${filler}px`); }
    if (this.scrollPending) {
      this.scrollPending = false;
      const block = GRID_ROOM_WIDTH - GRID_LEFT_COLS[3].width + this.typePx;
      const today = this.shownCols.findIndex((n) => n.today);
      const left = todayScrollLeft(today, this.shownCols.length, frame.clientWidth, block + TIMES_WIDTH, stickyEndWidth(this.stickyEnd));
      frame.scrollLeft = today > 0 ? left + TIMES_WIDTH : left;
    }
  }

  ngOnDestroy(): void { this.observer?.disconnect(); }
}
