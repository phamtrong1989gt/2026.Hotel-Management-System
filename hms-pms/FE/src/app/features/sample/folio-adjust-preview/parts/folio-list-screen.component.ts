// parts/folio-list-screen.component.ts — LIST «Chọn đơn» (route `folio`, kind list). Cùng khối với màn thật (g-header → g-table-template → g-table-footer + paginator).
// Vẽ theo câu hỏi của THU NGÂN khi khách đến đóng tiền (dev 2026-12-09): «phòng mấy, tên gì, số điện thoại / mã đơn?» ⇒ mỗi ô MỘT dòng, CỘT NÀO MÁY CHỦ LỌC ĐƯỢC THÌ CÓ Ô LỌC (chữ · trạng thái · đối tác · khoảng ngày), đơn đang ở đứng trước,
// «Còn phải thu» đứng đầu nhóm tiền để màn 1366 thấy ngay. Tham số tìm là tham số ĐÃ có của `Reservation/SearchPaged`; RIÊNG ô «Tên đặt phòng» và thứ tự «đang ở trước» cần máy chủ thêm.
// Dữ liệu giả ở `folio-write.sample-data.ts`.
import { ChangeDetectionStrategy, Component, OnInit, inject, input } from '@angular/core';
import { PageEvent } from '@angular/material/paginator';
import { TranslateService } from '@ngx-translate/core';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';
import { GListToolbarComponent } from '@ui/advanced-search/g-list-toolbar.component';
import { StatusChipsState } from '@ui/status-chips/status-chips.state';
import type { StatusChip } from '@ui/status-chips/status-chips.state';
import { col, colAction, colStt, cellText, cellDate, cellUser, cellPill, pageBtn, rowBtn } from '@ui/base/table-builders';
import { findDateRange, findText } from '@ui/table/g-cell-find/find.model';
import type { HeaderAction } from '@ui/table/g-header/g-header.component';
import { PICKER_SHORTCUT_PARAM, balanceState, balanceTone, folioMoney } from '../../../main/folio/folio.util';
import { RESERVATION_STATUS_ORDER, RESERVATION_STATUS_PILL, collectedText, signedMoneyText } from '../../../main/reservation/reservation.list.util';
import { LIST_FIND_KEYS, briefList } from './folio-write.model';
import type { FolioListRow, ListFind } from './folio-write.model';
import { LIST_CASES, LIST_SHORTCUTS, hasFind, listVisible } from '../folio-write.sample-data';
import type { ListState } from '../folio-write.sample-data';
import type { SampleNav } from '../folio-sample.nav';
import { FolioSampleBarComponent } from './folio-sample-bar.component';

@Component({
  selector: 'app-folio-list-screen',
  standalone: true,
  imports: [SharedModule, GEmptyStateComponent, GListToolbarComponent, FolioSampleBarComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './folio-list-screen.component.html',
  styleUrl: './folio-list-screen.component.scss',
})
export class FolioListScreenComponent implements OnInit {
  private readonly translate = inject(TranslateService);

  readonly nav = input.required<SampleNav>();
  readonly state = input.required<ListState>();
  /** Mở «Màn Folio» của một đơn (trang mẫu mở hộp toàn màn hình). */
  readonly openRow = input.required<(row: FolioListRow) => void>();

  readonly columnConfigs = [
    colStt(),
    // Thứ tự: những gì thu ngân hỏi + «Còn phải thu» đứng trước để màn 1366 thấy ngay; ngay sau là cột NGÀY (không phải số tiền) để chỗ lấp ló mép phải không bị đọc nhầm số.
    col('roomCodes', { label: 'Phòng', width: '120px', sortable: false, cell: cellText(), find: { ...findText({ placeholder: 'Phòng', maxLength: 20 }), param: 'roomCode' } }),
    col('bookingName', { label: 'Tên đặt phòng', width: '128px', sortable: false, cell: cellText(), find: { ...findText({ placeholder: 'Tên đặt', maxLength: 100 }), param: 'bookingName' } }),
    col('ordererFullName', { label: 'Người đặt', width: '128px', sortable: false, cell: cellText(), find: { ...findText({ placeholder: 'Tên', maxLength: 100 }), param: 'keyword' } }),
    col('ordererPhone', { label: 'Điện thoại', width: '112px', sortable: false, cell: cellText(), find: { ...findText({ placeholder: 'SĐT', maxLength: 20 }), param: 'ordererPhone' } }),
    col('bookingReference', { label: 'folio.orderList.col.code', width: '132px', cell: cellText('strong'), find: { ...findText({ placeholder: 'Mã đơn', maxLength: 50 }), param: 'bookingReference' } }),
    col('status', { label: 'folio.status', sortable: false, cell: cellPill(RESERVATION_STATUS_PILL), find: { type: 'select', items: () => this.statusItems, isNumber: true, multi: true, param: 'status' } }),
    col('folioBalance', { label: 'Còn phải thu', width: '146px', sortable: false, align: 'right', cell: cellText(), headerTooltip: 'folio.orderList.tip.balance' }),
    col('arrival', { label: 'Ngày nhận', width: '116px', sortable: false, cell: cellText(), find: findDateRange({ compact: true }) }),
    col('departure', { label: 'Ngày trả', width: '116px', sortable: false, cell: cellText(), find: findDateRange({ compact: true }) }),
    col('serviceAmount', { label: 'Tiền dịch vụ', width: '110px', sortable: false, align: 'right', cell: cellText() }),
    col('paidAmount', { label: 'Đã thu', width: '110px', sortable: false, align: 'right', cell: cellText() }),
    col('partnerName', { label: 'folio.partnerName', width: '170px', sortable: false, cell: cellText(), find: { type: 'select', items: () => this.partnerItems, isNumber: true, multi: true, param: 'partnerId' } }),
    col('createdUser', { label: 'folio.createdUser', width: '170px', sortable: false, hidden: true, cell: cellUser('createdUserObject') }),
    col('createdDate', { label: 'folio.createdDate', width: '170px', hidden: true, cell: cellDate(), find: findDateRange({ compact: true }) }),
    colAction(),
  ];
  /** Mục chọn của ô lọc «Trạng thái» và «Đối tác» — GIỮ cùng một mảng (màn thật: đối tác tra qua `Reservation/SearchPartners`). */
  statusItems: { id: number; name: string }[] = [];
  readonly partnerItems = [{ id: 1, name: 'Khách lẻ' }, { id: 2, name: 'Công ty Hoàng Long' }];
  readonly shownColumns = this.columnConfigs.filter((c) => c.visible !== false);
  readonly displayedColumns = this.shownColumns.map((c) => c.key);
  readonly displayedColumnsFind = this.shownColumns.map((c) => c.key + '_find');
  readonly findColumnConfigs = this.columnConfigs.map((c) => ({ ...c, key: c.key + '_find' }));

  /** Tham số của bảng (mỗi ô tìm ghi một tham số theo `LIST_FIND_KEYS`; chip ghi `shortcut` — cùng mã lối tắt của Đặt phòng). */
  params: Record<string, unknown> = { pageIndex: 1, pageSize: 10 };
  all: FolioListRow[] = [];
  listData: FolioListRow[] = [];
  total = 0;
  phase: 'ready' | 'loading' | 'error' = 'ready';
  pageSizeOptions = [10, 20, 50];

  readonly chips = new StatusChipsState({ param: PICKER_SHORTCUT_PARAM, highlightMulti: true, multi: true }, () =>
    LIST_SHORTCUTS.map((s) => ({ id: s.id, name: this.translate.instant(s.label) })));
  readonly isChipActive = (chip: StatusChip): boolean => this.chips.isActive(chip, this.params);

  pageActions: HeaderAction[] = [];
  readonly headerActions = { action: [{ icon: 'refresh', tooltip: 'Tải lại', click: () => this.boot() }] };
  readonly rowActions = [rowBtn('receipt_long', (el: FolioListRow) => { this.actionAt = Date.now(); this.open(el); }, { label: this.translate.instant('folio.row.open'), tooltip: this.translate.instant('folio.row.open'), out: true })];
  readonly allow = (): boolean => true;
  readonly runSearch = (): void => { this.params['pageIndex'] = 1; this.refresh(); };
  private actionAt = 0;

  ngOnInit(): void {
    this.statusItems = RESERVATION_STATUS_ORDER.map((id) => ({ id, name: this.translate.instant(RESERVATION_STATUS_PILL[id].textKey) }));
    // «Cấu hình Folio» là việc hiếm ⇒ vào menu ⋮ cùng «Tải lại · Xóa bộ lọc · Cấu hình cột» của lõi.
    this.pageActions = [
      pageBtn('settings', this.translate.instant('folio.menu.setting'), () => undefined, { readSafe: true, out: false }),
      { label: 'Tải lại', icon: 'refresh', tooltip: 'Tải lại', readSafe: true, click: () => this.boot() },
      { label: 'Xóa bộ lọc', icon: 'filter_alt_off', readSafe: true, click: () => this.setDefaultFind() },
      { label: 'Cấu hình cột', icon: 'view_column', readSafe: true, click: () => undefined },
    ];
    this.boot();
  }

  /** Dựng lại ca đang xem (`?state=`). */
  boot(): void {
    const c = LIST_CASES[this.state()];
    this.phase = c.phase;
    this.all = c.all;
    this.params = { pageIndex: 1, pageSize: 10, ...(c.shortcut ? { [PICKER_SHORTCUT_PARAM]: c.shortcut } : {}), ...c.find };
    this.total = c.total;
    this.chips.build();
    this.refresh();
  }

  /** «Máy chủ giả»: lọc theo chip + ô tìm, đếm lại chip, cắt trang. */
  refresh(): void {
    const find = this.find;
    const picked = String(this.params[PICKER_SHORTCUT_PARAM] ?? '');
    const hits = listVisible(this.all, picked, find);
    const base = listVisible(this.all, '', find);
    const caseTotal = LIST_CASES[this.state()].total;
    // Ca nhiều đơn: chỉ một trang nằm trong bộ nhớ, số trên chip theo TỔNG của ca để khớp «Tổng».
    const scaled = caseTotal > this.all.length && !hasFind(find);
    const share = scaled ? caseTotal / this.all.length : 1;
    this.chips.applyCounts([
      { status: null, count: scaled ? caseTotal : base.length },
      ...LIST_SHORTCUTS.map((s) => ({ status: s.id, count: Math.round(listVisible(base, String(s.id), {}).length * share) })),
    ]);
    this.total = scaled && picked === '' ? caseTotal : hits.length;
    const size = Number(this.params['pageSize']);
    const start = (Number(this.params['pageIndex']) - 1) * size;
    this.listData = hits.slice(start, start + size);
  }

  /** Các ô tìm đang gõ. */
  private get find(): ListFind {
    return Object.fromEntries(LIST_FIND_KEYS.map((k) => [k, String(this.params[k] ?? '')]));
  }

  /** Đang tìm trong lúc chip còn sáng: nói rõ chip tạm không áp dụng. */
  get searchSkipsChips(): boolean { return hasFind(this.find) && String(this.params[PICKER_SHORTCUT_PARAM] ?? '') !== ''; }

  get filtered(): boolean { return Object.keys(this.params).some((k) => k !== 'pageIndex' && k !== 'pageSize' && String(this.params[k] ?? '') !== ''); }

  // ── Chữ trong ô ──
  rooms(row: FolioListRow): ReturnType<typeof briefList> { return briefList(row.roomCodes, 3, this.find.roomCode); }
  /** Chưa có giao dịch nào thì nói «Chưa phát sinh», không phải «Đã cân». */
  untouched(row: FolioListRow): boolean { return !row.serviceAmount && !row.paidAmount; }
  balanceWord(row: FolioListRow): string { return `folio.list.chip.${balanceState(row.folioBalance ?? 0)}`; }
  balanceText(row: FolioListRow): string { return folioMoney(Math.abs(row.folioBalance ?? 0)); }
  balanceClass(row: FolioListRow): string { return row.folioBalance ? `g-text--${balanceTone(row.folioBalance)}` : 'g-text--muted'; }
  money(v: number | null | undefined): string { return folioMoney(v); }
  service(row: FolioListRow): string { return signedMoneyText(row.serviceAmount); }
  collected(row: FolioListRow): string { return collectedText(row.paidAmount); }

  findKey(column: { key: string; find?: { param?: string }; field?: string }): string { return column.find?.param || column.field || column.key.replace('_find', ''); }
  setFindValue(column: { key: string; find?: { param?: string }; field?: string }, value: unknown): void { this.params[this.findKey(column)] = value; }
  chipSelect(chip: StatusChip): void { this.chips.select(chip, this.params); this.params['pageIndex'] = 1; this.refresh(); }

  /** «Xoá bộ lọc»: bỏ chip + ô tìm. Ca `empty` không có đơn ⇒ nạp bộ đơn mẫu để thấy kết quả. */
  setDefaultFind(): void {
    this.params = { pageIndex: 1, pageSize: Number(this.params['pageSize']) };
    if (this.all.length === 0) this.all = LIST_CASES['default'].all;
    this.refresh();
  }

  handlePage(e: PageEvent): void { this.params['pageIndex'] = e.pageIndex + 1; this.params['pageSize'] = e.pageSize; this.refresh(); }

  retry(): void {
    this.phase = 'loading';
    setTimeout(() => { this.phase = 'ready'; this.all = LIST_CASES['default'].all; this.params = { pageIndex: 1, pageSize: 10 }; this.refresh(); }, 600);
  }

  open(row: FolioListRow | null): void { if (row) this.openRow()(row); }

  /** Bấm dòng một lần mở Folio (như danh sách Đặt phòng); bỏ qua cú bấm vừa thuộc nút tác vụ của dòng. */
  rowClick(row: FolioListRow): void { if (Date.now() - this.actionAt > 400) this.open(row); }
}
