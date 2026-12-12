// parts/folio-main-screen.component.ts — «MÀN FOLIO CỦA ĐƠN» (M1) VẼ LẠI TỪ MÀN THẬT `main/folio/main/folio-main.component.{html,ts}` (dev vòng 5: «Folio theo cả đơn kiến trúc gần như hiện tại chạy thật»; «chỉ vẽ cột phải là sai»).
// CÙNG hộp toàn màn hình (`dialog-fullscreen`), CÙNG khối, CÙNG thứ tự, CÙNG lớp `.fo-*` / lõi, CÙNG khoá i18n; CÙNG tên thành viên với màn thật (card · tabs · rows · selectedIds · columns · …) để `pt-dev` chuyển
// khối nào cũng đối chiếu được. KHÁC màn thật CHỈ ở điểm đã chốt (đánh dấu ở ui-design.md «Bám SRS»): (1) thẻ Folio đang chọn nổi bật + MỘT huy hiệu «Đang ghi vào: P.103 · Folio 10 · Trang 1» ở hàng B;
// (2) hai hộp ghi (Thêm dịch vụ · Thanh toán) bỏ ô Folio đích / Trang (dải ngữ cảnh chỉ đọc). Dữ liệu GIẢ có hình DTO thật (`folio-main.sample-data.ts`); không API, không quyền (mọi nút hiện), không làm mới tự động.
// Thanh dev mỏng «Bản mẫu» đứng dưới cùng của hộp (hộp phủ kín trang nên thanh không thể nằm sau hộp).
// CỘT DANH SÁCH FOLIO có HAI khung (`?layout=`): `tabs` (mặc định) = TAB DỌC liền khối với panel (dev vẽ tay 2026-12-06: «Có làm dạng tab như này được không, thì nó sẽ rõ ràng hơn») — `g-tabs vertical headerOnly`, MỘT panel dùng chung;
// `cards` = dãy thẻ rời như màn thật (để so). Tìm · lọc trạng thái phòng · chip dư nợ · phân trang 10 Folio chạy ở FE giả (`filterCards`); máy chủ thật làm việc này ở BE.
import { ChangeDetectionStrategy, Component, DestroyRef, ElementRef, OnInit, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, FormGroup, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialog, MatDialogRef } from '@angular/material/dialog';
import { PageEvent } from '@angular/material/paginator';
import { TranslateService } from '@ngx-translate/core';
import { SharedModule } from '@ui/shared.module';
import type { DialogHeaderAction } from '@ui/dialogs/dialog-header/dialog-header.component';
import type { SimpleTableColumn, SimpleTableRowTone } from '@ui/simple-table';
import type { StatusChip } from '@ui/status-chips/status-chips.state';
import { GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import type { ControlOptions } from '@core/models/app.model';
import { AppCommonService } from '@core/services/app.common.service';
import {
  FOLIO_CANCELLED_PAGE, FOLIO_CARD_PAGE_SIZE, FOLIO_MAX_SELECTED, FOLIO_ROOM_STATUS_KEYS, FOLIO_ROW_PAGE_SIZE,
  FolioCardDTO, FolioOverviewDTO, FolioServiceTypeTotalDTO, FolioTransactionDTO, FolioTransactionPageDTO,
} from '../../../main/folio/folio.model';
import {
  ActionState, FolioBalanceChip, TabVm, balanceChipFlags, balanceChipOf, balanceState, balanceTone, billWriteAction, buildTabs, delayVisible, folioDate, folioMoney,
  roomStatusTone, rowSelectable, selectedRows, selectionAction, toggleAllSelected, toggleSelected, writeAction,
  orderCharges,
} from '../../../main/folio/folio.util';
import { conditionTitleKey, conditionVisible } from '../../../main/folio/folio.dot2.util';
import { CTX_INFO, POST_PANEL, serviceTypesOf } from '../folio-write.sample-data';
import { MAIN_CASES, REPLACES, filterCards, overviewOf, txPageOf } from '../folio-main.sample-data';
import type { MainCase, MainState } from '../folio-main.sample-data';
import type { SampleDialogData, SampleLayout } from '../folio-sample.nav';
import { FolioContextStripComponent } from './folio-context-strip.component';
import { FolioSampleBarComponent } from './folio-sample-bar.component';
import type { FolioDebtBill, FolioServiceType, FolioWriteCtx } from './folio-write.model';
import { FolioCancelBoxComponent } from './folio-cancel-box.component';
import { FolioCompensationBoxComponent } from './folio-compensation-box.component';
import { FolioDiscountBoxComponent } from './folio-discount-box.component';
import { FolioOnBehalfBoxComponent } from './folio-onbehalf-box.component';
import { FolioDetailBoxComponent } from './folio-detail-box.component';
import { FolioPayBoxComponent } from './folio-pay-box.component';
import { FolioPostBoxComponent } from './folio-post-box.component';

export interface FolioMainSampleData extends SampleDialogData {
  state: MainState;
}

/** «Tất cả» của ô chọn số (id số, không dùng null) — như màn thật. */
const ALL = -1;
/** Số nút loại dịch vụ tối đa hiện thẳng ở thanh ghi (v2.8). Nhiều loại hơn ⇒ (MAX − 1) nút + «Khác (n) ▾»: một menu một mục là thừa nên chỉ gom khi dư từ HAI loại trở lên. */
const TYPE_BUTTONS_MAX = 5;


/** Tên đọc của một tab (T1 Folio · T2 Trang) cho trình đọc màn hình. */
interface TabAria { id: string; ariaLabel: string; }

@Component({
  selector: 'app-folio-main-screen',
  standalone: true,
  imports: [SharedModule, GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent, FolioContextStripComponent, FolioSampleBarComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './folio-main-screen.component.html',
  styleUrl: './folio-main-screen.component.scss',
})
export class FolioMainScreenComponent implements OnInit {
  private readonly dialog = inject(MatDialog);
  private readonly dialogRef = inject<MatDialogRef<FolioMainScreenComponent>>(MatDialogRef);
  private readonly translate = inject(TranslateService);
  private readonly fb = inject(FormBuilder);
  private readonly appCommon = inject(AppCommonService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  readonly data = inject<FolioMainSampleData>(MAT_DIALOG_DATA);

  readonly cardPageSize = FOLIO_CARD_PAGE_SIZE;
  readonly rowPageSize = FOLIO_ROW_PAGE_SIZE;
  readonly maxSelected = FOLIO_MAX_SELECTED;
  readonly cancelledPage = FOLIO_CANCELLED_PAGE;

  loadState: 'loading' | 'ready' | 'error' = 'loading';
  overview: FolioOverviewDTO | null = null;
  tabs: TabVm[] = [];
  page = 1;
  cardPage = 1;
  rowPage = 1;
  txPage: FolioTransactionPageDTO | null = null;
  txState: 'loading' | 'ready' | 'error' = 'ready';
  selectedIds: number[] = [];
  selectionNote: string | null = null;
  selectedKey: number | null = null;
  pickLocked = false;
  listDim = false;
  tableDim = false;
  /** Folio hiện trên cột danh sách (sau lọc + phân trang 10) · tổng sau lọc · định nghĩa tab · tab đang chọn. */
  visibleCards: FolioCardDTO[] = [];
  visibleTotal = 0;
  tabDefs: TabAria[] = [];
  tabIndex = 0;
  /** Folio đang chọn nhưng nằm ngoài kết quả lọc / trang thẻ: vẫn ghim đầu danh sách — lọc KHÔNG được đổi nơi ghi. */
  pinnedKey: number | null = null;
  /** Màn thấp: hàng lọc giao dịch gấp vào nút «Lọc». */
  filterOpen = false;
  /** v2.8 — LOẠI dịch vụ của thanh ghi (mỗi loại một nút). Màn thật gom từ `FolioPostContextDTO.services` (kind 'service') mà `loadFilterContext` ĐÃ nạp cho ô lọc «Dịch vụ» — không thêm API. */
  serviceTypes: FolioServiceType[] = [];
  /** Pha nạp RIÊNG của loại dịch vụ: chậm / lỗi không làm hỏng cả màn (cùng cách ô lọc «Dịch vụ» ở màn thật). */
  typesPhase: 'loading' | 'ready' | 'error' = 'ready';
  private loadToken = 0;
  /** T2 «Trang»: các tab bill (trang có giao dịch + HỦY + trang mới đang mở) · định nghĩa · tab sáng · thu gọn thành nhãn trong đường dẫn · nút «+ Trang mới» · đường dẫn «P.103 › Folio 10 › Trang 1». */
  t2Tabs: TabVm[] = [];
  condensed = false;
  newTab: TabVm | null = null;
  pathSegs: string[] = [];
  /** T3: dòng hiển thị của bảng. */
  tableRows: FolioTransactionDTO[] = [];
  form!: FormGroup;
  controlOptions: Record<string, ControlOptions> = {};
  readonly roomStatusOptions: { id: number; name: string }[] = [];
  txRoomOptions: { id: number; name: string }[] = [{ id: ALL, name: '' }];
  txServiceOptions: { id: number; name: string }[] = [{ id: ALL, name: '' }];
  columns: SimpleTableColumn<FolioTransactionDTO>[] = [];
  rowTone: SimpleTableRowTone<FolioTransactionDTO> = () => null;
  readonly trackTx = (_: number, row: FolioTransactionDTO): number => row.id;
  readonly byTypeColumns: SimpleTableColumn<FolioServiceTypeTotalDTO>[] = [
    { key: 'serviceTypeName', label: 'folio.col.serviceType', ellipsis: true },
    { key: 'count', label: 'folio.byType.count', type: 'number' },
    { key: 'total', label: 'folio.col.total', type: 'number', format: (v) => this.money(typeof v === 'number' ? v : Number(v ?? 0)) },
  ];
  balanceChips: StatusChip[] = [];
  byTypeFooter = { count: 0, total: 0 };
  tableFooter = { discount: 0, taxFee: 0, total: 0 };
  footerLabel: { key: string; params: Record<string, unknown> } = { key: 'folio.table.footer', params: { n: 0 } };
  selectionActions: { key: string; label: string; state: ActionState; click: () => void; danger?: boolean }[] = [];
  private lastCard: FolioCardDTO | null = null;
  private lastSearch = '';
  private current!: MainCase;

  /** Hộp mở: dựng form + nhãn như màn thật, nạp ca đang xem. */
  ngOnInit(): void {
    this.form = this.fb.group({
      search: [null, [Validators.maxLength(50)]], roomStatus: [ALL], showZero: [true], showNegative: [true], showPositive: [true],
      useReservationRoomId: [ALL], serviceId: [ALL], dateFrom: [null], dateTo: [null],
    });
    this.controlOptions = this.appCommon.getAllControlOptions(this.form, 'folio');
    this.roomStatusOptions.push({ id: ALL, name: this.translate.instant('folio.filter.all') });
    for (const [value, key] of FOLIO_ROOM_STATUS_KEYS.entries()) this.roomStatusOptions.push({ id: value, name: this.translate.instant(`folio.statusName.${key}`) });
    this.txRoomOptions = [{ id: ALL, name: this.translate.instant('folio.filter.all') }, { id: 10, name: 'P.103' }, { id: 11, name: 'P.105' }];
    this.txServiceOptions = [{ id: ALL, name: this.translate.instant('folio.filter.all') }, { id: 1, name: 'Ăn sáng buffet' }, { id: 2, name: 'Giặt ủi' }, { id: 3, name: 'Minibar' }];
    this.columns = this.buildColumns();
    // Lọc trạng thái phòng · chip dư nợ ⇒ về trang 1 và dựng lại danh sách (ô tìm chạy khi Enter / rời ô — `applySearch`).
    for (const name of ['roomStatus', 'showZero', 'showNegative', 'showPositive']) this.form.get(name)?.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.reconcileCards(true));
    this.boot();
  }

  /** Khung danh sách Folio đang xem (`?layout=`): `tabs` (mặc định) hoặc `cards`. */
  get layout(): SampleLayout { return this.data.nav.layout; }

  /** Dựng ca (`?state=`): nạp / lỗi giữ đứng yên đến khi bấm «Thử lại» (lỗi) — đúng như hộp thật lúc đó. */
  private boot(): void {
    this.current = MAIN_CASES[this.data.state];
    this.serviceTypes = serviceTypesOf(this.data.nav.types);
    this.typesPhase = this.current.types ?? 'ready';
    this.selectedKey = this.current.folioKey;
    this.page = this.current.page;
    if (this.current.phase !== 'ready') { this.loadState = this.current.phase; this.overview = null; this.txPage = null; return; }
    this.load(this.current.folioKey, this.current.page, this.current.selected);
  }

  /** «Tải lại» loại dịch vụ (lỗi nạp): giả lập một lượt nạp ngắn rồi hiện đủ nút loại. */
  retryTypes(): void {
    this.typesPhase = 'loading';
    setTimeout(() => { this.typesPhase = 'ready'; }, 600);
  }

  /** «Thử lại» ở hộp lỗi: nạp ca mặc định sau một nhịp ngắn (giả lập lượt nạp). */
  retry(): void {
    this.loadState = 'loading';
    setTimeout(() => { this.load(10, 1, []); }, 500);
  }

  /** Nạp đơn + giao dịch của bill (máy chủ giả: dựng từ dữ liệu mẫu). */
  private load(folioKey: number, page: number, selected: number[]): void {
    this.selectedKey = folioKey;
    this.page = page;
    this.overview = this.overviewFor(folioKey);
    this.tabs = buildTabs(this.overview.pages);
    this.txPage = txPageOf(folioKey, page, this.current === MAIN_CASES.deep);
    this.selectedIds = selected;
    this.loadState = 'ready';
    this.lastCard = this.overview.folios.find((c) => c.folioKey === folioKey) ?? null;
    this.syncOverviewView();
    this.syncCards();
    this.syncT2();
    this.syncTable();
    this.syncSelection();
  }

  private overviewFor(folioKey: number): FolioOverviewDTO {
    return overviewOf(folioKey, this.current === MAIN_CASES.deep, this.current.cards, this.current === MAIN_CASES['auto-move']);
  }

  // ───────────────────────────── Hiển thị (cùng tên với màn thật) ─────────────────────────────

  get titleText(): string {
    if (!this.overview) return this.translate.instant('folio.title');
    return this.translate.instant('folio.main.title', { ref: this.overview?.bookingReference ?? '', name: this.overview?.bookingName ?? '' }); }
  money(value: number | null | undefined): string { return folioMoney(value); }
  /** Tên tông của số dư (error / warn / success — R-08-01-12) để ghép lớp `fo-bi--…`, `g-status--…`. */
  toneName(balance: number): string { return balanceTone(balance); }
  balanceIcon(balance: number): string { return balance > 0 ? 'error' : balance < 0 ? 'savings' : 'check_circle'; }
  tone(balance: number): string { return `g-text--${balanceTone(balance) === 'success' ? 'success' : balanceTone(balance)}`; }
  balanceText(balance: number, kind: 'band' | 'chip'): string { return this.translate.instant(kind === 'band' ? `folio.band.state.${balanceState(balance)}` : `folio.list.chip.${balanceState(balance)}`); }
  get systemDateText(): string { return folioDate(this.overview?.systemDate ?? null); }
  get delayed(): boolean { return delayVisible(this.overview?.delayDays); }
  get delayTip(): string { const o = this.overview; return o && this.delayed ? this.translate.instant('folio.main.delay', { date: this.systemDateText, days: o.delayDays }) : ''; }
  get card(): FolioCardDTO | null { return this.overview?.folios.find((c) => c.folioKey === this.selectedKey) ?? (this.lastCard?.folioKey === this.selectedKey ? this.lastCard : null); }
  cardTitle(c: FolioCardDTO | null): string {
    if (!c) return '—';
    if (c.folioKey === 0) return this.translate.instant('folio.card.main');
    return c.roomCode ? this.translate.instant('folio.card.room', { room: c.roomCode }) : this.translate.instant('folio.card.noRoom');
  }
  /** Tên đầy đủ của Folio: «P.103 · Folio 10» (phòng) hoặc «Sổ quỹ chung» — dùng cho nhãn tab dọc và tiêu đề panel. */
  panelTitle(c: FolioCardDTO | null): string {
    if (!c) return '—';
    return c.folioKey === 0 ? this.cardTitle(c) : `${this.cardTitle(c)} · ${this.cardCode(c)}`;
  }
  cardCode(c: FolioCardDTO): string { return c.folioKey === 0 ? 'MAIN' : this.translate.instant('folio.main.folio', { code: c.code }); }
  roomStatusText(status: number | null | undefined): string { return status === null || status === undefined ? '' : this.translate.instant(`folio.statusName.${FOLIO_ROOM_STATUS_KEYS[status] ?? 'unknown'}`); }
  roomStatusShort(status: number | null | undefined): string { return status === null || status === undefined ? '' : this.translate.instant(`folio.statusShort.${FOLIO_ROOM_STATUS_KEYS[status] ?? 'unknown'}`); }
  roomStatusIcon(status: number | null | undefined): string { return ({ 0: 'person_off', 1: 'event', 2: 'cancel', 3: 'login', 4: 'logout' } as Record<number, string>)[status ?? -1] ?? 'help'; }
  roomTone(status: number | null | undefined): string { return roomStatusTone(status); }
  tabText(tab: TabVm): string {
    if (tab.kind === 'cancelled') return this.translate.instant('folio.pageTab.cancelled');
    if (tab.kind === 'new') return this.translate.instant('folio.pageTab.new');
    return this.translate.instant('folio.pageTab.tab', { page: tab.page, balance: this.balanceWords(tab.balance) });
  }
  /** Số dư bằng chữ, không dấu âm: «Còn nợ 1.830.000» · «Thừa 500.000» · «Đã cân». */
  balanceWords(balance: number): string {
    const word = this.balanceText(balance, 'chip');
    return balance === 0 ? word : `${word} ${this.money(Math.abs(balance))}`;
  }
  absMoney(value: number): string { return this.money(Math.abs(value)); }
  get currentTab(): TabVm | null { return this.tabs.find((t) => t.page === this.page) ?? null; }
  get groups(): FolioServiceTypeTotalDTO[] { return this.overview?.byServiceType ?? []; }
  get counts(): { zero: number; negative: number; positive: number } { return { zero: this.overview?.countZero ?? 0, negative: this.overview?.countNegative ?? 0, positive: this.overview?.countPositive ?? 0 }; }
  get chargeTotal(): number { return this.overview ? orderCharges(this.overview) : 0; }
  get ordererSub(): string { const c = this.counts; return this.translate.instant('folio.band.ordererSub', { n: c.zero + c.negative + c.positive, k: c.positive }); }
  get rows(): FolioTransactionDTO[] { return this.txPage?.rows ?? []; }
  get allSelected(): boolean { const ok = this.rows.filter(rowSelectable); return ok.length > 0 && ok.every((r) => this.selectedIds.includes(r.id)); }
  get anySelectable(): boolean { return !this.pickLocked && this.rows.some(rowSelectable); }
  canPick(row: FolioTransactionDTO): boolean { return !this.pickLocked && rowSelectable(row); }
  isSelected(row: FolioTransactionDTO): boolean { return this.selectedIds.includes(row.id); }
  rowBadges(row: FolioTransactionDTO): string[] {
    const badges: string[] = [];
    if (row.isCancelled) badges.push(this.translate.instant('folio.row.cancelled'));
    // SRS F-08-01 M1: nhãn «Thay thế [mã]» / «Đã được thay bởi [mã]».
    if (REPLACES[row.id]) badges.push(this.translate.instant('folio.row.replaces', { id: '#' + REPLACES[row.id] }));
    const by = Object.keys(REPLACES).find((k) => REPLACES[Number(k)] === row.id);
    if (by) badges.push(this.translate.instant('folio.row.replacedBy', { id: '#' + by }));
    return badges;
  }
  taxFeeTip(row: FolioTransactionDTO): string { return this.translate.instant('folio.col.taxFeeTip', { fee: this.money(row.totalService), tax: this.money(row.totalTax) }); }
  get filtered(): boolean { return false; }
  get rowPaged(): boolean { return (this.txPage?.total ?? 0) > this.rowPageSize; }
  get cardPaged(): boolean { return this.visibleTotal > this.cardPageSize; }
  readonly isBalanceChipActive = (chip: StatusChip): boolean => chip.key === balanceChipOf(this.form.getRawValue());
  chipText(chip: StatusChip): string { return chip.key === 'all' ? this.translate.instant('folio.list.chip.all') : chip.name; }

  // ───────────────────────────── Trạng thái nút (đúng hàm của màn thật) ─────────────────────────────

  hasRole(_role?: string | number): boolean { return true; }
  /** Quyền PostService: ca «Thiếu quyền ghi dịch vụ» ⇒ cả hàng nút loại ẨN (mục thiếu quyền ẨN, không khoá — luật hiện hành của nút «Thêm dịch vụ»). */
  get canPostService(): boolean { return !this.current?.noPostRole; }
  /** Nút loại hiện thẳng: ≤ 5 loại ⇒ tất cả; nhiều hơn ⇒ 4 nút đầu, phần còn lại vào «Khác (n) ▾». */
  get typeButtons(): FolioServiceType[] { return this.serviceTypes.length <= TYPE_BUTTONS_MAX ? this.serviceTypes : this.serviceTypes.slice(0, TYPE_BUTTONS_MAX - 1); }
  get typeMore(): FolioServiceType[] { return this.serviceTypes.length <= TYPE_BUTTONS_MAX ? [] : this.serviceTypes.slice(TYPE_BUTTONS_MAX - 1); }
  /** Tên đọc của nút loại («Thêm dịch vụ loại Ăn uống») — chứa đúng chữ hiện trên nút. */
  typeAria(t: FolioServiceType): string { return this.translate.instant('folio.btn.addServiceType', { type: t.name }); }
  writeState(): ActionState { return writeAction(this.card, true); }
  /** Nút ghi vào bill đang xem: bill Đã huỷ ⇒ khoá kèm lý do (vòng 4 R4-1). */
  postState(): ActionState { return billWriteAction(this.writeState(), this.page); }
  withRows(extra?: boolean): ActionState {
    const base = selectionAction(this.card, this.selectedIds.length, true);
    return base.enabled && extra === false ? { enabled: false, reasonKey: 'folio.lock.notAdjustable' } : base;
  }
  why(state: ActionState): string { return state.reasonKey ? this.translate.instant(state.reasonKey) : ''; }
  get chosenRows(): FolioTransactionDTO[] { return selectedRows(this.selectedIds, this.rows); }
  get infoState(): ActionState {
    const tab = this.currentTab;
    if (!tab || this.selectedKey === null) return { enabled: false, reasonKey: 'folio.lock.noFolio' };
    return tab.kind === 'cancelled' ? { enabled: false, reasonKey: 'folio.pageTab.infoCancelled' } : { enabled: true, reasonKey: null };
  }
  get conditionShown(): boolean { return conditionVisible(this.card, true); }
  get conditionLabelKey(): string { return conditionTitleKey(this.card?.roomStatus); }
  get headerActions(): DialogHeaderAction[] {
    return [
      { icon: 'refresh', label: '', tooltip: this.translate.instant('folio.refresh'), out: true, click: () => this.data.nav.reset(), readSafe: true, loading: this.loadState === 'loading' },
      { icon: 'settings', label: this.translate.instant('folio.menu.setting'), out: false, click: () => undefined, readSafe: true },
      { icon: 'person_off', label: this.translate.instant('folio.menu.clearInfo'), out: false, click: () => undefined, color: 'danger' },
    ];
  }

  /** Nơi GHI (điểm đổi #1): Folio + bill đang chọn — cùng chữ với dải «Ghi vào» của hai hộp ghi. */
  get writeCtx(): FolioWriteCtx {
    const c = this.card;
    const room = c && c.folioKey !== 0 ? c : null;
    const toMain = !room || !!this.overview?.autoMoveToMain;
    // Sổ quỹ chung: chỉ tự chọn phòng khi đơn có đúng MỘT phòng còn nhận ghi; nhiều phòng thì người ghi phải chọn.
    const only = !room && this.postRooms.length === 1 ? this.postRooms[0] : null;
    return {
      folioLabel: toMain ? this.translate.instant('folio.card.main') : `${this.cardTitle(room)} · ${this.cardCode(room!)}`,
      isMain: toMain, page: this.page > this.cancelledPage - 1 ? 1 : this.page,
      roomName: room ? this.cardTitle(room) : only?.name ?? null,
      roomId: room ? room.folioKey : only?.id ?? null,
      roomMode: room ? 'fixed' : only ? 'auto' : 'pick',
      autoMoved: !!room && toMain, info: CTX_INFO,
    };
  }
  /** Mọi bill còn nợ của đơn (Đền bù / Thu thay tự chọn khi chỗ đang đứng không nợ). */
  get debtBills(): FolioDebtBill[] {
    return (this.overview?.folios ?? []).flatMap((card) => {
      const pages = this.overviewFor(card.folioKey).pages;
      // Folio mẫu chưa có dòng giao dịch: số dư của thẻ nằm cả ở Trang 1.
      const owed = pages.every((p) => p.count === 0) ? (card.balance > 0 ? [{ page: 1, balance: card.balance }] : []) : pages.filter((p) => p.page !== this.cancelledPage && p.balance > 0);
      return owed.map((p): FolioDebtBill => ({ folioKey: card.folioKey, page: p.page, balance: p.balance, ctx: this.billCtx(card, p.page) }));
    });
  }
  private billCtx(card: FolioCardDTO, page: number): FolioWriteCtx {
    const main = card.folioKey === 0;
    return { folioLabel: main ? this.translate.instant('folio.card.main') : `${this.cardTitle(card)} · ${this.cardCode(card)}`, isMain: main, page, roomName: main ? null : this.cardTitle(card), roomId: main ? null : card.folioKey, roomMode: main ? 'pick' : 'fixed' };
  }
  /** Phòng còn nhận ghi dịch vụ (đã đặt / đang ở) — lựa chọn của ô «Phòng phát sinh». */
  get postRooms(): { id: number; name: string }[] {
    return (this.overview?.folios ?? []).filter((c) => c.folioKey !== 0 && (c.roomStatus === 1 || c.roomStatus === 3)).map((c) => ({ id: c.folioKey, name: this.cardTitle(c) }));
  }
  /** Số dư của ĐÚNG bill sẽ ghi (Folio đích + Trang) — không phải của cả Folio (R-08-03-11/13). */
  get billBalanceNow(): number {
    const ctx = this.writeCtx;
    const key = ctx.isMain ? 0 : this.selectedKey ?? 0;
    const pages = this.overviewFor(key).pages;
    // Folio mẫu chưa có dòng giao dịch: số dư của thẻ nằm cả ở Trang 1.
    if (pages.every((p) => p.count === 0)) return ctx.page === 1 ? this.overview?.folios.find((f) => f.folioKey === key)?.balance ?? 0 : 0;
    return pages.find((p) => p.page === ctx.page)?.balance ?? 0;
  }
  /** «Hoàn tiền» chỉ mở khi bill đang thừa tiền. */
  refundState(): ActionState {
    const base = this.postState();
    return base.enabled && this.billBalanceNow >= 0 ? { enabled: false, reasonKey: 'folio.pay.noCredit' } : base;
  }

  // ───────────────────────────── Tương tác ─────────────────────────────

  close(): void { this.dialogRef.close(); }

  /** Chọn Folio (thẻ hoặc tab): tab + tiêu đề panel đổi NGAY; bill / bảng giữ nội dung cũ mờ đi một nhịp ngắn rồi thay (không nháy trắng — stable-load); chọn liên tiếp: lượt cũ bị bỏ. */
  selectCard(card: FolioCardDTO): void {
    if (card.folioKey === this.selectedKey) return;
    this.selectedKey = card.folioKey;
    this.tabIndex = Math.max(0, this.visibleCards.findIndex((c) => c.folioKey === card.folioKey));
    this.syncT2();
    this.tableDim = true;
    const token = ++this.loadToken;
    setTimeout(() => {
      if (token !== this.loadToken) return;
      this.load(card.folioKey, buildTabs(this.overviewFor(card.folioKey).pages).find((t) => t.kind === 'page')?.page ?? 1, []);
      this.tableDim = false;
    }, 180);
  }
  /** Tab dọc đổi (nhấp hoặc phím): chọn Folio ở vị trí đó của trang đang xem. */
  onTab(index: number): void {
    const c = this.visibleCards[index];
    if (c) this.selectCard(c);
  }
  /** Mũi tên lên / xuống · Home · End đổi tab dọc (Material chỉ có trái / phải) — chọn ngay (kích hoạt tự động), tiêu điểm đi theo. */
  onTabKeys(e: KeyboardEvent): void {
    const last = this.visibleCards.length - 1;
    if (last < 0 || !(e.target instanceof HTMLElement) || !e.target.closest('[role="tab"]')) return;
    const next = e.key === 'ArrowDown' ? Math.min(last, this.tabIndex + 1) : e.key === 'ArrowUp' ? Math.max(0, this.tabIndex - 1) : e.key === 'Home' ? 0 : e.key === 'End' ? last : -1;
    if (next < 0) return;
    e.preventDefault();
    this.onTab(next);
    queueMicrotask(() => this.host.nativeElement.querySelectorAll<HTMLElement>('.fo-vtabs [role="tab"]')[next]?.focus());
  }
  selectTab(tab: TabVm): void {
    if (tab.page === this.page) return;
    this.page = tab.page;
    this.rowPage = 1;
    this.txPage = txPageOf(this.selectedKey ?? 0, tab.page, this.current === MAIN_CASES.deep);
    this.selectedIds = [];
    this.selectionNote = null;
    this.syncT2();
    this.syncTable();
    this.syncSelection();
  }
  /** Mũi tên trái / phải · Home · End đổi tab «Trang» (T2) — chọn ngay, tiêu điểm đi theo (đúng mẫu tablist của WAI-ARIA). */
  onT2Keys(e: KeyboardEvent): void {
    const last = this.t2Tabs.length - 1;
    if (last < 0 || !(e.target instanceof HTMLElement) || !e.target.closest('[role="tab"]')) return;
    const at = Math.max(0, this.t2Tabs.findIndex((x) => x.page === this.page));
    const next = e.key === 'ArrowRight' ? Math.min(last, at + 1) : e.key === 'ArrowLeft' ? Math.max(0, at - 1) : e.key === 'Home' ? 0 : e.key === 'End' ? last : -1;
    if (next < 0) return;
    e.preventDefault();
    this.selectTab(this.t2Tabs[next]);
    queueMicrotask(() => this.host.nativeElement.querySelectorAll<HTMLElement>('.fo-t2 [role="tab"]')[next]?.focus());
  }
  selectBalanceChip(chip: StatusChip): void {
    this.form.patchValue(balanceChipFlags(chip.key as FolioBalanceChip), { emitEvent: false });
    this.reconcileCards(true);
  }
  /** Ô tìm «Folio, phòng» (Enter / rời ô): lọc ở FE giả; chỉ dựng lại khi chữ đổi. */
  applySearch(): void { if ((this.form.value.search ?? '') !== this.lastSearch) this.reconcileCards(true); }
  /** Đổi trang danh sách Folio (10 mỗi trang): Folio đang chọn vẫn ghim. */
  onCardPage(e: PageEvent): void { this.cardPage = e.pageIndex + 1; this.reconcileCards(false); }
  onRowPage(_e: PageEvent): void { /* một trang */ }
  clearTxFilter(): void { this.form.patchValue({ useReservationRoomId: ALL, serviceId: ALL, dateFrom: null, dateTo: null }); }
  toggleRow(row: FolioTransactionDTO, on: boolean): void {
    const next = toggleSelected(this.selectedIds, row, on);
    this.selectedIds = next.ids;
    this.selectionNote = next.overLimit ? this.translate.instant('folio.lock.tooMany', { max: FOLIO_MAX_SELECTED }) : null;
    this.syncSelection();
  }
  toggleAll(on: boolean): void {
    const next = toggleAllSelected(this.rows, on);
    this.selectedIds = next.ids;
    this.selectionNote = next.overLimit ? this.translate.instant('folio.lock.tooMany', { max: FOLIO_MAX_SELECTED }) : null;
    this.syncSelection();
  }
  clearSelection(): void { this.selectedIds = []; this.selectionNote = null; this.syncSelection(); }

  // ───────────────────────────── Mở hộp con (hộp thật mở chồng lên M1; ở bản mẫu chỉ vẽ bốn hộp của dev) ─────────────────────────────

  /** Hộp ghi đóng bằng nút (tránh mất dữ liệu đang nhập); hộp chỉ đọc đóng được bằng Esc. */
  private open(component: unknown, data: object, panelClass: string | string[], readOnly = false): void {
    this.dialog.open(component as never, { data: { nav: this.data.nav, fromMain: true, ...data }, autoFocus: false, panelClass: [panelClass].flat(), disableClose: !readOnly });
  }
  /** Bấm nút một LOẠI dịch vụ ⇒ hộp Thêm dịch vụ ĐÃ CHỌN SẴN loại đó (hai cột `dialog-xl`, dòng 50). */
  openPostService(typeId: number): void { this.open(FolioPostBoxComponent, { state: 'room', typeId, ctx: this.writeCtx, rooms: this.postRooms, balance: this.billBalanceNow, bills: this.debtBills }, POST_PANEL); }
  /** Thu chi: 0 Thanh toán · 1 Đặt cọc · 2 Hoàn tiền · 3 Công nợ đối tác (đơn mẫu chỉ có «Khách lẻ» ⇒ hộp bị chặn). */
  openPayment(kind: 0 | 1 | 2 | 3): void {
    const state = (['owe', 'deposit', 'credit', 'receivable-blocked'] as const)[kind];
    this.open(FolioPayBoxComponent, { state, kind, ctx: this.writeCtx, balance: this.billBalanceNow }, 'dialog-lg');
  }
  openCompensation(): void { this.open(FolioCompensationBoxComponent, { state: 'default', ctx: this.writeCtx, balance: this.billBalanceNow, bills: this.debtBills, rooms: this.postRooms }, 'dialog-lg'); }
  openDiscount(): void { this.open(FolioDiscountBoxComponent, { state: 'default', ctx: this.writeCtx, balance: this.billBalanceNow, rooms: this.postRooms }, 'dialog-lg'); }
  openOnBehalf(): void { this.open(FolioOnBehalfBoxComponent, { state: 'default', ctx: this.writeCtx, balance: this.billBalanceNow, bills: this.debtBills }, 'dialog-lg'); }
  openDetail(row: FolioTransactionDTO | undefined): void { if (row) this.open(FolioDetailBoxComponent, { state: 'pct', rowId: row.id }, 'dialog-xl', true); }
  openCancel(): void { this.open(FolioCancelBoxComponent, { rows: this.chosenRows }, 'dialog-lg'); }

  // ───────────────────────────── Dựng lại phần hiển thị ─────────────────────────────

  private syncTable(): void {
    const rows = this.rows;
    this.tableFooter = rows.reduce((s, r) => ({ discount: s.discount + r.totalDiscount, taxFee: s.taxFee + r.totalTax + r.totalService, total: s.total + r.total }), { discount: 0, taxFee: 0, total: 0 });
    this.footerLabel = { key: 'folio.table.footer', params: { n: rows.length } };
    this.buildDisplay();
  }
  private syncSelection(): void {
    const chosen = new Set(this.selectedIds);
    const cancelled = this.cancelledPage;
    this.rowTone = (row) => (chosen.has(row.id) ? 'primary' : row.page === cancelled ? 'muted' : null);
    const t = (k: string) => this.translate.instant(k);
    const moveState = this.withRows();
    this.selectionActions = [
      { key: 'movePage', label: t('folio.menu.movePage'), state: moveState, click: () => undefined },
      { key: 'moveFolio', label: t('folio.menu.moveFolio'), state: moveState, click: () => undefined },
      { key: 'cancel', label: t('folio.menu.cancel'), state: this.withRows(), click: () => this.openCancel(), danger: true },
    ];
  }
  /** Dựng hàng tab «Trang» (T2) và đường dẫn: ẩn hàng tab khi Folio chỉ có MỘT bill và chưa có giao dịch HỦY (`?pages=auto`) — khi đó đường dẫn đã nói «Trang 1» và còn nút «+ Trang mới». */
  private syncT2(): void {
    const tabs = this.tabs;
    this.t2Tabs = tabs.filter((x) => x.kind !== 'new' || x.page === this.page);
    const fresh = tabs.find((x) => x.kind === 'new');
    this.newTab = fresh && fresh.page !== this.page ? fresh : null;
    const cancelled = this.t2Tabs.find((x) => x.kind === 'cancelled');
    this.condensed = this.layout === 'tabs' && this.data.nav.pages === 'auto' && this.page !== this.cancelledPage
      && this.t2Tabs.filter((x) => x.kind !== 'cancelled').length <= 1 && !(cancelled && cancelled.count > 0);
    const c = this.card;
    const folio = !c ? [] : c.folioKey === 0 ? [this.cardTitle(c)] : [this.cardTitle(c), this.cardCode(c)];
    this.pathSegs = [...folio, this.page === this.cancelledPage ? this.translate.instant('folio.pageTab.cancelled') : this.translate.instant('folio.ctx.page', { n: this.page })];
  }
  /** Dòng hiển thị của bảng = đúng các giao dịch của bill (Folio không có điều chỉnh: sai thì huỷ rồi ghi mới). */
  private buildDisplay(): void { this.tableRows = this.rows; }
  /** Dựng danh sách Folio đang xem: lọc (tìm · trạng thái phòng · chip dư nợ) rồi cắt trang 10; tab chọn = vị trí của Folio đang chọn trong trang. */
  private syncCards(): void {
    const all = this.overview?.folios ?? [];
    const f = this.form.getRawValue();
    this.lastSearch = f.search ?? '';
    const filtered = filterCards(all, { search: this.lastSearch, roomStatus: f.roomStatus ?? ALL, chip: balanceChipOf(f) }, ALL);
    this.visibleTotal = filtered.length;
    this.cardPage = Math.min(Math.max(1, this.cardPage), Math.max(1, Math.ceil(filtered.length / this.cardPageSize)));
    const shown = filtered.slice((this.cardPage - 1) * this.cardPageSize, this.cardPage * this.cardPageSize);
    const selected = all.find((c) => c.folioKey === this.selectedKey);
    this.pinnedKey = selected && !shown.some((c) => c.folioKey === selected.folioKey) ? selected.folioKey : null;
    this.visibleCards = this.pinnedKey !== null && selected ? [selected, ...shown] : shown;
    this.tabDefs = this.visibleCards.map((c) => ({
      id: String(c.folioKey),
      ariaLabel: [this.panelTitle(c), c.folioKey !== 0 ? this.roomStatusText(c.roomStatus) : '', `${this.balanceText(c.balance, 'chip')} ${this.money(c.balance)}`, c.isClosed ? this.translate.instant('folio.main.closed') : ''].filter(Boolean).join(', '),
    }));
    this.tabIndex = Math.max(0, this.visibleCards.findIndex((c) => c.folioKey === this.selectedKey));
  }
  /** Lọc / đổi trang xong: Folio đang chọn giữ nguyên (ghim đầu danh sách nếu không khớp) — chỉ người dùng bấm Folio khác mới đổi nơi ghi. */
  private reconcileCards(resetPage: boolean): void {
    if (resetPage) this.cardPage = 1;
    this.syncCards();
  }
  private syncOverviewView(): void {
    const c = this.counts;
    const t = (k: string) => this.translate.instant(`folio.list.chip.${k}`);
    this.balanceChips = [
      { key: 'all', id: null, name: '', count: c.zero + c.negative + c.positive }, { key: 'due', id: 1, name: t('due'), count: c.positive },
      { key: 'credit', id: 2, name: t('credit'), count: c.negative }, { key: 'even', id: 3, name: t('even'), count: c.zero },
    ];
    this.byTypeFooter = this.groups.reduce((sum, g) => ({ count: sum.count + g.count, total: sum.total + g.total }), { count: 0, total: 0 });
  }

  /** Cột bảng giao dịch — SAO NGUYÊN `buildColumns` của màn thật. */
  private buildColumns(): SimpleTableColumn<FolioTransactionDTO>[] {
    const money = (v: unknown) => this.money(typeof v === 'number' ? v : Number(v ?? 0));
    return [
      { key: 'sel', label: 'folio.col.pick', hideLabel: true, width: '44px', align: 'center' },
      { key: 'dateSystem', label: 'folio.col.dateShort', headerTooltip: 'folio.col.dateSystem', width: '84px', format: (v) => folioDate(v as string) },
      { key: 'service', label: 'folio.col.service', width: '132px', fill: true },
      { key: 'roomCode', label: 'folio.col.room', width: '64px', format: (v) => (v ? String(v) : '—') },
      { key: 'quantity', label: 'folio.col.quantity', type: 'number', width: '48px', decimals: { min: 0, max: 3 } },
      { key: 'price', label: 'folio.col.unitPrice', type: 'number', width: '96px', format: money },
      { key: 'discount', label: 'folio.col.discount', type: 'number', width: '88px', value: (r) => r.totalDiscount, format: money },
      { key: 'taxFee', label: 'folio.col.taxFee', type: 'number', width: '88px', value: (r) => r.totalTax + r.totalService, format: money },
      { key: 'total', label: 'folio.col.total', type: 'number', width: '104px', format: money, footerClass: (v) => (typeof v === 'number' && v < 0 ? 'g-text--strong g-text--success' : 'g-text--strong') },
      { key: 'createdUserName', label: 'folio.col.createdUser', width: '120px', ellipsis: true, format: (v) => (v ? String(v) : '—') },
      { key: 'view', label: 'folio.row.detail', hideLabel: true, width: '44px', align: 'center' },
    ];
  }
}
