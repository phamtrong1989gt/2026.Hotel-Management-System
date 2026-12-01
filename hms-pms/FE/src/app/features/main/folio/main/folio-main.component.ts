// main/folio-main.component.ts — M1 «Màn Folio của đơn» (detail-dialog FULLSCREEN, khung 1·2: cột trái thẻ Folio · cột phải thẻ Trang + bảng giao dịch; F-08-01 R-08-01-1…20). Không footer (UL10); nút ghi ở thanh công cụ cột phải,
// hành động cần chọn dòng ở menu ⋮ của đầu hộp. UI/UX HOÃN (ui-debt.md UI-08-01-1/2): dựng bằng `.g-split` + `.g-pick-list` + `g-table` của lõi, KHÔNG SCSS riêng (GAP G1: không có mẫu master-detail-dialog fullscreen).
// Tự làm mới: ô tổng hợp 5 giây / danh sách 20 giây (đơn ≥ 20 phòng-đơn: 30 / 60 giây), dừng khi đóng hộp; lần làm mới tự động GIỮ Folio, trang và dòng đã chọn, không nháy bảng. Khách sạn đổi ⇒ đóng hộp (lessons #25).
// Chức năng ĐỢT SAU (ghi theo số phòng, tiền phòng hệ thống, huỷ và ghi lại, chuyển trang / Folio, thanh toán thay khách bỏ đi / các bill còn dư, in phiếu, điều chỉnh sau Check-out) KHÔNG có nút — chỉ một dòng chú thích.
import { ChangeDetectionStrategy, Component, DestroyRef, Inject, Injector, OnInit } from '@angular/core';
import { Validators } from '@angular/forms';
import { PageEvent } from '@angular/material/paginator';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { Subscription } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import type { DialogHeaderAction } from '@ui/dialogs/dialog-header/dialog-header.component';
import type { CtInfoOption } from '@ui/forms/ct-info/ct-info.model';
import { formatMoneyVi } from '@core/utils/money.util';
import { GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import {
  FOLIO_CANCELLED_PAGE, FOLIO_CARD_PAGE_SIZE, FOLIO_MAX_SELECTED, FOLIO_PAYMENT_KIND, FOLIO_REFRESH, FOLIO_ROOM_STATUS_KEYS, FOLIO_ROW_PAGE_SIZE, FolioCardDTO, FolioOverviewDTO, FolioPageTabDTO,
  FolioPaymentKind, FolioPostContextDTO, FolioTransactionDTO, FolioTransactionPageDTO,
} from '../folio.model';
import { FolioService } from '../folio.service';
import {
  ActionState, TabVm, adjustableRows, balanceTone, buildClearPayload, buildTabs, cleanText, defaultPage, delayVisible, keepSelection, listDue, mustStop, numOrNull, rangeIssue, refreshPlan,
  rowSelectable, selectedRows, selectionAction, toDateParam, toggleAllSelected, toggleSelected, writeAction,
} from '../folio.util';
import { FolioTransactionDetailComponent } from '../detail/folio-transaction-detail.component';
import { FolioPageInfoFormComponent } from '../page-info/folio-page-info-form.component';
import { FolioPostServiceFormComponent } from '../post-service/folio-post-service-form.component';
import { FolioAdjustFormComponent } from '../adjust/folio-adjust-form.component';
import { FolioCompensationFormComponent } from '../compensation/folio-compensation-form.component';
import { FolioDiscountFormComponent } from '../discount/folio-discount-form.component';
import { FolioPaymentFormComponent } from '../payment/folio-payment-form.component';
import { FolioCancelFormComponent } from '../cancel/folio-cancel-form.component';
import { FolioSettingFormComponent } from '../setting/folio-setting-form.component';

export interface FolioMainData {
  reservationId: number;
  /** Folio mở sẵn (khoá thẻ; 0 = sổ quỹ chung) — trống ⇒ Folio đầu tiên sau lọc. */
  folioKey?: number | null;
  modulePrefix: string;
  roleKey: any;
  moduleName?: string;
  onChanged?: () => void;
}

/** «Tất cả» của ô chọn số (id số, không dùng null). */
const ALL = -1;

@Component({
  selector: 'app-folio-main',
  templateUrl: './folio-main.component.html',
  imports: [SharedModule, GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent],
  providers: [FolioService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class FolioMainComponent extends BaseDialogModuleComponent<FolioOverviewDTO, never, FolioService> implements OnInit {
  override moduleName = 'Folio';
  override modulePrefix = 'folio';

  readonly cardPageSize = FOLIO_CARD_PAGE_SIZE;
  readonly rowPageSize = FOLIO_ROW_PAGE_SIZE;
  readonly maxSelected = FOLIO_MAX_SELECTED;
  readonly cancelledPage = FOLIO_CANCELLED_PAGE;
  readonly paymentKind = FOLIO_PAYMENT_KIND;

  loadState: 'loading' | 'ready' | 'missing' | 'error' = 'loading';
  overview: FolioOverviewDTO | null = null;
  tabs: TabVm[] = [];
  page = 1;
  cardPage = 1;
  rowPage = 1;
  txPage: FolioTransactionPageDTO | null = null;
  txState: 'loading' | 'ready' | 'error' = 'loading';
  selectedIds: number[] = [];
  filterNote: string | null = null;
  selectionNote: string | null = null;
  selectedKey: number | null = null;
  lastCard: FolioCardDTO | null = null;

  readonly roomStatusOptions: { id: number; name: string }[] = [];
  txRoomOptions: { id: number; name: string }[] = [{ id: ALL, name: '' }];
  txServiceOptions: { id: number; name: string }[] = [{ id: ALL, name: '' }];

  private destroyed = false;
  private overviewSeq = 0;
  private txSeq = 0;
  private lastListAt = 0;
  private timer: ReturnType<typeof setInterval> | null = null;
  private timerMs = 0;
  private subscriptions: Subscription[] = [];
  private childOpen = 0;

  /** Dựng form lọc (ô Tìm · trạng thái · ba công tắc dư nợ · bốn ô lọc bảng giao dịch) — tên ô = khoá tham số của BE (lessons #23). */
  constructor(
    dialogRef: MatDialogRef<FolioMainComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: FolioMainData,
    injector: Injector,
  ) {
    super(injector, FolioService, dialogRef);
    this.form = this.fb.group({
      search: [null, [Validators.maxLength(50)]],
      roomStatus: [ALL],
      showZero: [true],
      showNegative: [true],
      showPositive: [true],
      useReservationRoomId: [ALL],
      serviceId: [ALL],
      dateFrom: [null],
      dateTo: [null],
    });
    injector.get(DestroyRef).onDestroy(() => {
      this.destroyed = true;
      this.stopTimer();
      this.subscriptions.forEach((s) => s.unsubscribe());
    });
  }

  /** Dựng nhãn lọc, nạp màn lần đầu (đơn + thẻ Folio + giao dịch), nạp danh sách phòng / dịch vụ cho bộ lọc bảng và bật bộ làm mới. */
  ngOnInit(): void {
    this.initFormWithDto();
    this.roomStatusOptions.push({ id: ALL, name: this.translate.instant('folio.filter.all') });
    for (const [value, key] of FOLIO_ROOM_STATUS_KEYS.entries()) this.roomStatusOptions.push({ id: value, name: this.translate.instant(`folio.statusName.${key}`) });
    this.txRoomOptions[0].name = this.translate.instant('folio.filter.all');
    this.txServiceOptions[0].name = this.translate.instant('folio.filter.all');
    this.selectedKey = this.data.folioKey ?? null;
    // Đổi trạng thái phòng hoặc một công tắc dư nợ ⇒ lọc lại danh sách thẻ Folio (R-08-01-3); ô Tìm áp bằng nút / Enter.
    for (const name of ['roomStatus', 'showZero', 'showNegative', 'showPositive']) {
      this.subscriptions.push(this.form.get(name)!.valueChanges.subscribe(() => this.applyCardFilter()));
    }
    this.loadOverview({ first: true });
    this.loadFilterContext();
  }

  /** Đổi khách sạn / tài khoản giữa chừng: dữ liệu cũ không còn đúng ⇒ đóng hộp (lessons #25). */
  protected override onContextChanged(): void {
    this.close();
  }

  // ───────────────────────────── Hiển thị ─────────────────────────────

  /** Dựng tiêu đề hộp từ khoá dịch của chức năng. */
  get titleText(): string {
    return this.translate.instant('folio.main.title', { ref: this.overview?.bookingReference ?? '', name: this.overview?.bookingName ?? '' });
  }

  /** Định dạng số tiền VND nguyên có dấu phân cách hàng nghìn; trống thì hiện dấu gạch. */
  money(value: number | null | undefined): string { return value === null || value === undefined ? '—' : formatMoneyVi(value, { maxDecimals: 0 }); }

  /** Lớp màu chữ theo dấu số dư. */
  tone(balance: number): string { return `g-text--${balanceTone(balance) === 'success' ? 'success' : balanceTone(balance)}`; }

  /** Lớp màu ô tổng hợp theo dấu số dư. */
  tileClass(balance: number): string { return balance > 0 ? 'g-stat-tile--error' : balance < 0 ? 'g-stat-tile--warn' : 'g-stat-tile--primary'; }

  /** Dải ngày hệ thống trễ ≥ 2 ngày (R-08-01-16). */
  get delayText(): string | null {
    const o = this.overview;
    return o && delayVisible(o.delayDays) ? this.translate.instant('folio.main.delay', { date: o.systemDate ? new Date(o.systemDate).toLocaleDateString('vi-VN') : '—', days: o.delayDays }) : null;
  }

  /** Thẻ Folio đang chọn (còn giữ thẻ cuối nhìn thấy khi người dùng lật sang trang thẻ khác). */
  get card(): FolioCardDTO | null {
    return this.overview?.folios.find((c) => c.folioKey === this.selectedKey) ?? (this.lastCard?.folioKey === this.selectedKey ? this.lastCard : null);
  }

  /** Nhãn trạng thái phòng-đơn của thẻ. */
  roomStatusText(status: number | null | undefined): string {
    return status === null || status === undefined ? '' : this.translate.instant(`folio.statusName.${FOLIO_ROOM_STATUS_KEYS[status] ?? 'unknown'}`);
  }

  /** Nhãn thẻ Trang: «TRANG n (DN …)» · «CHƯA TẠO» · «HỦY». */
  tabText(tab: TabVm): string {
    if (tab.kind === 'cancelled') return this.translate.instant('folio.pageTab.cancelled');
    if (tab.kind === 'new') return this.translate.instant('folio.pageTab.notCreated');
    return this.translate.instant('folio.pageTab.tab', { page: tab.page, balance: this.money(tab.balance) });
  }

  /** Bảng «Tổng theo loại dịch vụ» (ngay dưới hàng ô; dải thu gọn). */
  get groups() { return this.txPage?.groups ?? this.overview?.byServiceType ?? []; }

  /** Bộ đếm công tắc dư nợ (R-08-01-3). */
  get counts(): { zero: number; negative: number; positive: number } {
    return { zero: this.overview?.countZero ?? 0, negative: this.overview?.countNegative ?? 0, positive: this.overview?.countPositive ?? 0 };
  }

  /** Dòng giao dịch đang hiện của bảng. */
  get rows(): FolioTransactionDTO[] { return this.txPage?.rows ?? []; }

  /** Dòng chọn được trên trang đang hiện — quyết định trạng thái hộp «chọn cả trang». */
  get allSelected(): boolean {
    const ok = this.rows.filter(rowSelectable);
    return ok.length > 0 && ok.every((r) => this.selectedIds.includes(r.id));
  }

  /** Dòng đã được chọn hay chưa. */
  isSelected(row: FolioTransactionDTO): boolean { return this.selectedIds.includes(row.id); }

  /** Nhãn nhỏ của dòng: «Điều chỉnh» khi PostMode 1; «Thay thế / Đã được thay bởi» (R-08-01-11). */
  rowBadges(row: FolioTransactionDTO): string[] {
    const badges: string[] = [];
    if (row.postMode === 1) badges.push(this.translate.instant('folio.row.adjust'));
    if (row.isCancelled) badges.push(this.translate.instant('folio.row.cancelled'));
    return badges;
  }

  /** Thông tin đơn dưới tiêu đề (Người đặt …). */
  get headInfo(): CtInfoOption[] {
    const o = this.overview;
    return [{ label: this.translate.instant('folio.main.orderer'), value: o?.ordererFullName ?? '—' }] as CtInfoOption[];
  }

  // ───────────────────────────── Điều kiện nút (R-08-01-18) ─────────────────────────────

  /** Trạng thái một nút ghi theo quyền + Folio đang chọn. */
  writeState(role: string): ActionState { return writeAction(this.card, this.hasRole(role)); }

  /** Trạng thái mục menu cần dòng đã chọn. */
  withRows(role: string, extra?: boolean): ActionState {
    const base = selectionAction(this.card, this.selectedIds.length, this.hasRole(role));
    return base.enabled && extra === false ? { enabled: false, reasonKey: 'folio.lock.notAdjustable' } : base;
  }

  /** Lý do khoá đã dịch (rê chuột). */
  why(state: ActionState): string { return state.reasonKey ? this.translate.instant(state.reasonKey) : ''; }

  /** Các dòng ĐANG HIỆN đã chọn (lessons #19). */
  get chosenRows(): FolioTransactionDTO[] { return selectedRows(this.selectedIds, this.rows); }

  /** Đầu hộp: Làm mới (nút riêng) + menu ⋮ (Hành động: các mục cần dòng đã chọn, Xoá thông tin khách của đơn, Cấu hình). */
  get headerActions(): DialogHeaderAction[] {
    const rk = this.data.roleKey;
    const detail = this.selectedIds.length === 1 && this.hasRole(rk.Detail);
    const adjust = this.withRows(rk.AdjustPartial, adjustableRows(this.chosenRows));
    const cancel = this.withRows(rk.CancelTransaction);
    const clear = writeAction(this.card, this.hasRole(rk.ClearPageInfo));
    return [
      { icon: 'refresh', label: '', tooltip: this.translate.instant('folio.refresh'), out: true, click: () => this.refresh(true), readSafe: true, loading: this.loadState === 'loading' },
      { icon: 'visibility', label: this.translate.instant('folio.menu.detail'), out: false, click: () => this.openDetail(this.chosenRows[0]), disabled: !detail, tooltip: detail ? '' : this.translate.instant('folio.lock.oneRow'), readSafe: true },
      { icon: 'tune', label: this.translate.instant('folio.menu.adjust'), out: false, click: () => this.openAdjust(), disabled: !adjust.enabled, tooltip: this.why(adjust) },
      { icon: 'cancel', label: this.translate.instant('folio.menu.cancel'), out: false, click: () => this.openCancel(), disabled: !cancel.enabled, tooltip: this.why(cancel), color: 'danger' },
      { icon: 'person_off', label: this.translate.instant('folio.menu.clearInfo'), out: false, click: () => this.clearPageInfo(), disabled: !clear.enabled, tooltip: this.why(clear), color: 'danger', role: rk.ClearPageInfo },
      { icon: 'settings', label: this.translate.instant('folio.menu.setting'), out: false, click: () => this.openSetting(), readSafe: true, role: rk.Index },
    ];
  }

  // ───────────────────────────── Nạp dữ liệu ─────────────────────────────

  /** Dựng tham số đọc đơn từ ô lọc thẻ Folio và Folio đang chọn. */
  private overviewParams() {
    const raw = this.form.getRawValue();
    return {
      reservationId: this.data.reservationId, search: cleanText(raw.search), roomStatus: raw.roomStatus === ALL ? null : numOrNull(raw.roomStatus),
      showZero: raw.showZero !== false, showNegative: raw.showNegative !== false, showPositive: raw.showPositive !== false,
      folioKey: this.selectedKey, pageIndex: this.cardPage, pageSize: this.cardPageSize,
    };
  }

  /**
   * Nạp đơn + thẻ Folio + thẻ Trang. `first`: lần đầu (lỗi ⇒ trạng thái lỗi); `silent`: làm mới tự động — KHÔNG đổi Folio / trang đang chọn, chỉ áp danh sách khi đủ chu kỳ;
   * `resetTab`: đổi Folio ⇒ trang chọn sẵn theo giao dịch.
   */
  loadOverview(opts: { first?: boolean; silent?: boolean; resetTab?: boolean; applyList?: boolean } = {}): void {
    const turn = this.roleContext.currentDepartment;
    const seq = ++this.overviewSeq;
    if (opts.first) this.loadState = 'loading';
    const params = this.overviewParams();
    this.subscriptions.push(this.service.overview(params).subscribe({
      next: (res) => {
        if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, false) || seq !== this.overviewSeq) return;
        const outcome = this.responseAdapter.mutation(res);
        const dto = outcome.ok ? this.responseAdapter.payload<FolioOverviewDTO>(res) : null;
        if (!dto) {
          if (opts.silent) return;
          this.gSnack.warn({ title: outcome.message || this.translate.instant('folio.main.missing') });
          this.close();
          return;
        }
        this.apply(dto, opts);
        this.cdr.markForCheck();
      },
      error: () => {
        if (opts.first) this.loadState = 'error';
        this.cdr.markForCheck();
      },
    }));
  }

  /** Áp bản đọc mới nhất vào màn / form theo quy tắc gộp của hộp (ô người dùng đã sửa được giữ khi nạp lại — lessons #20). */
  private apply(dto: FolioOverviewDTO, opts: { first?: boolean; silent?: boolean; resetTab?: boolean; applyList?: boolean }): void {
    const now = Date.now();
    const plan = refreshPlan(dto.countZero + dto.countNegative + dto.countPositive - 1);
    const list = !opts.silent || opts.applyList === true || this.overview === null || listDue(now, this.lastListAt, plan.listMs);
    if (list || this.overview === null) {
      this.overview = dto;
      this.lastListAt = now;
      this.selectedKey = dto.selectedFolioKey ?? this.selectedKey;
      this.lastCard = dto.folios.find((c) => c.folioKey === this.selectedKey) ?? this.lastCard;
      this.tabs = buildTabs(dto.pages);
      const pageIds = new Set(dto.pages.map((p: FolioPageTabDTO) => p.page));
      if (opts.resetTab || !pageIds.has(this.page)) this.page = defaultPage(dto.pages);
    } else {
      // Chỉ ô tổng hợp: giữ nguyên thẻ Folio, thẻ Trang và dòng đã chọn.
      this.overview = {
        ...this.overview, totalBalance: dto.totalBalance, totalPaid: dto.totalPaid, totalRoom: dto.totalRoom, totalCancelFee: dto.totalCancelFee, totalCompensation: dto.totalCompensation,
        totalService: dto.totalService, partnerDebt: dto.partnerDebt, byServiceType: dto.byServiceType, systemDate: dto.systemDate, delayDays: dto.delayDays,
      };
    }
    this.loadState = 'ready';
    this.schedule(plan.totalsMs);
    if (list) this.loadTransactions({ silent: opts.silent === true });
  }

  /** Nạp bảng giao dịch của Folio + trang đang chọn (kiểm khoảng ngày trước khi gọi — R-08-01-10). */
  loadTransactions(opts: { silent?: boolean } = {}): void {
    const raw = this.form.getRawValue();
    const from = toDateParam(raw.dateFrom);
    const to = toDateParam(raw.dateTo);
    const issue = rangeIssue(from, to);
    this.filterNote = issue ? `folio.err.range.${issue}` : null;
    if (issue) return;
    const turn = this.roleContext.currentDepartment;
    const seq = ++this.txSeq;
    if (!opts.silent) this.txState = 'loading';
    this.subscriptions.push(this.service.transactions({
      reservationId: this.data.reservationId, folioKey: this.selectedKey ?? 0, page: this.page,
      useReservationRoomId: raw.useReservationRoomId === ALL ? null : numOrNull(raw.useReservationRoomId), serviceId: raw.serviceId === ALL ? null : numOrNull(raw.serviceId),
      dateFrom: from, dateTo: to, pageIndex: this.rowPage, pageSize: this.rowPageSize,
    }).subscribe({
      next: (res) => {
        if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, false) || seq !== this.txSeq) return;
        const outcome = this.responseAdapter.mutation(res);
        const dto = outcome.ok ? this.responseAdapter.payload<FolioTransactionPageDTO>(res) : null;
        if (!dto) {
          if (!opts.silent) this.txState = 'error';
        } else {
          this.txPage = dto;
          this.selectedIds = keepSelection(this.selectedIds, dto.rows);
          this.txState = 'ready';
        }
        this.cdr.markForCheck();
      },
      error: () => { if (!opts.silent) this.txState = 'error'; this.cdr.markForCheck(); },
    }));
  }

  /** Danh sách phòng-đơn / dịch vụ cho bộ lọc bảng giao dịch (lấy từ ngữ cảnh «service»; lỗi ⇒ bộ lọc chỉ còn «Tất cả»). */
  private loadFilterContext(): void {
    const turn = this.roleContext.currentDepartment;
    this.subscriptions.push(this.service.postContext(this.data.reservationId, 'service').subscribe({
      next: (res) => {
        if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, false)) return;
        const ctx = this.responseAdapter.mutation(res).ok ? this.responseAdapter.payload<FolioPostContextDTO>(res) : null;
        if (!ctx) return;
        const all = this.translate.instant('folio.filter.all');
        this.txRoomOptions = [{ id: ALL, name: all }, ...ctx.rooms.filter((r) => r.folioKey !== 0).map((r) => ({ id: r.folioKey, name: `${r.code} · ${r.roomCode ?? 'KXĐ'}` }))];
        this.txServiceOptions = [{ id: ALL, name: all }, ...ctx.services.map((s) => ({ id: s.id, name: s.name }))];
        this.cdr.markForCheck();
      },
    }));
  }

  /** Nạp lại: `all` = bấm nút Làm mới (áp luôn danh sách); tự động = chỉ ô tổng hợp trừ khi đủ chu kỳ danh sách. */
  refresh(all: boolean): void {
    this.loadOverview({ silent: !all, applyList: all });
  }

  // ───────────────────────────── Bộ làm mới ─────────────────────────────

  /** Đặt lại bộ đếm làm mới tự động theo chu kỳ của đơn. */
  private schedule(ms: number): void {
    if (this.timer !== null && this.timerMs === ms) return;
    this.stopTimer();
    this.timerMs = ms;
    this.timer = setInterval(() => this.tick(), ms);
  }

  /** Dừng bộ đếm làm mới tự động. */
  private stopTimer(): void {
    if (this.timer !== null) clearInterval(this.timer);
    this.timer = null;
  }

  /** Mỗi nhịp: bỏ qua khi tab ẩn hoặc đang có hộp con mở (tránh đè lên thao tác dở). */
  private tick(): void {
    if (this.destroyed || this.childOpen > 0 || (typeof document !== 'undefined' && document.hidden)) return;
    this.refresh(false);
  }

  // ───────────────────────────── Thao tác của người dùng ─────────────────────────────

  /** Bấm «Tìm» / đổi ô lọc thẻ Folio: về trang 1 của danh sách thẻ rồi nạp lại. */
  applyCardFilter(): void {
    if (this.form.get('search')!.invalid) return;
    this.cardPage = 1;
    this.selectedKey = null;
    this.loadOverview({ resetTab: true, applyList: true });
  }

  /** Đổi trang danh sách thẻ Folio rồi nạp lại. */
  onCardPage(event: PageEvent): void {
    this.cardPage = event.pageIndex + 1;
    this.loadOverview({ applyList: true });
  }

  /** Chọn một thẻ Folio: nạp lại đơn theo thẻ (thẻ Trang của thẻ đó) rồi giao dịch. */
  selectCard(card: FolioCardDTO): void {
    if (card.folioKey === this.selectedKey) return;
    this.selectedKey = card.folioKey;
    this.lastCard = card;
    this.selectedIds = [];
    this.rowPage = 1;
    this.loadOverview({ resetTab: true, applyList: true });
  }

  /** Chọn một thẻ Trang (bill) rồi nạp lại bảng giao dịch. */
  selectTab(tab: TabVm): void {
    if (tab.page === this.page) return;
    this.page = tab.page;
    this.rowPage = 1;
    this.selectedIds = [];
    this.loadTransactions();
  }

  /** Áp bộ lọc bảng giao dịch: về trang 1, bỏ chọn dòng rồi nạp lại. */
  applyTxFilter(): void {
    this.rowPage = 1;
    this.selectedIds = [];
    this.loadTransactions();
  }

  /** Xoá bốn ô lọc bảng giao dịch rồi nạp lại. */
  clearTxFilter(): void {
    this.form.patchValue({ useReservationRoomId: ALL, serviceId: ALL, dateFrom: null, dateTo: null }, { emitEvent: false });
    this.applyTxFilter();
  }

  /** Đổi trang bảng giao dịch rồi nạp lại. */
  onRowPage(event: PageEvent): void {
    this.rowPage = event.pageIndex + 1;
    this.loadTransactions();
  }

  /** Chọn / bỏ chọn một dòng giao dịch (tối đa 200). */
  toggleRow(row: FolioTransactionDTO, on: boolean): void {
    const next = toggleSelected(this.selectedIds, row, on);
    this.selectedIds = next.ids;
    this.selectionNote = next.overLimit ? this.translate.instant('folio.lock.tooMany', { max: FOLIO_MAX_SELECTED }) : null;
  }

  /** Chọn / bỏ chọn mọi dòng chọn được của trang đang hiện. */
  toggleAll(on: boolean): void {
    const next = toggleAllSelected(this.rows, on);
    this.selectedIds = next.ids;
    this.selectionNote = next.overLimit ? this.translate.instant('folio.lock.tooMany', { max: FOLIO_MAX_SELECTED }) : null;
  }

  // ───────────────────────────── Mở hộp con ─────────────────────────────

  /** Dữ liệu chung truyền cho hộp con ghi: Folio và trang đang xem điền sẵn; `onChanged` = nạp lại màn (R-08-01-9). */
  private writeData() {
    return {
      reservationId: this.data.reservationId, bookingReference: this.overview?.bookingReference ?? '', folioKey: this.selectedKey, page: this.page,
      modulePrefix: this.modulePrefix, moduleName: this.moduleName, roleKey: this.data.roleKey, onChanged: () => this.afterWrite(),
    };
  }

  /** Mở hộp con: tạm dừng làm mới tự động trong lúc hộp mở, nạp lại khi đóng. */
  private openChild(component: any, data: any, panelClass: string): void {
    this.childOpen++;
    this.dialog.open(component, { data, autoFocus: false, panelClass: [panelClass], disableClose: true }).afterClosed().subscribe(() => {
      this.childOpen = Math.max(0, this.childOpen - 1);
      this.cdr.markForCheck();
    });
  }

  /** Sau lệnh ghi: nạp lại đơn + giao dịch và báo màn gọi (danh sách đơn). */
  private afterWrite(): void {
    this.data.onChanged?.();
    this.selectedIds = [];
    this.refresh(true);
  }

  /** Mở M2 chi tiết giao dịch (quyền Detail). */
  openDetail(row: FolioTransactionDTO | undefined): void {
    if (!row || !this.hasRole(this.data.roleKey.Detail)) return;
    this.dialog.open(FolioTransactionDetailComponent, { data: { id: row.id, modulePrefix: this.modulePrefix, moduleName: this.moduleName, roleKey: this.data.roleKey }, autoFocus: false, panelClass: ['dialog-xl'] });
  }

  /** Mở M3 thông tin khách của một thẻ Trang (xem cần Index; Lưu cần SavePageInfo). */
  openPageInfo(tab: TabVm): void {
    if (!this.hasRole(this.data.roleKey.Index) || this.selectedKey === null) return;
    this.openChild(FolioPageInfoFormComponent, {
      reservationId: this.data.reservationId, folioKey: this.selectedKey, page: tab.page, folioLabel: this.card?.code ?? '', modulePrefix: this.modulePrefix, moduleName: this.moduleName,
      roleKey: this.data.roleKey, onChanged: () => this.afterWrite(),
    }, 'dialog-lg');
  }

  /** Mở M5 Thêm dịch vụ khi Folio cho ghi. */
  openPostService(): void {
    if (!this.writeState(this.data.roleKey.PostService).enabled) return;
    this.openChild(FolioPostServiceFormComponent, this.writeData(), 'dialog-xl');
  }

  /** Mở M8 Ghi đền bù khi Folio cho ghi. */
  openCompensation(): void {
    if (!this.writeState(this.data.roleKey.PostCompensation).enabled) return;
    this.openChild(FolioCompensationFormComponent, this.writeData(), 'dialog-lg');
  }

  /** Mở M9 Giảm giá toàn đơn khi Folio cho ghi. */
  openDiscount(): void {
    if (!this.writeState(this.data.roleKey.PostDiscount).enabled) return;
    this.openChild(FolioDiscountFormComponent, this.writeData(), 'dialog-lg');
  }

  /** Mở M10 hộp thanh toán theo loại (Thanh toán / Đặt cọc / Hoàn tiền / Công nợ). */
  openPayment(kind: FolioPaymentKind): void {
    if (!this.writeState(this.data.roleKey.PostPayment).enabled) return;
    this.openChild(FolioPaymentFormComponent, { ...this.writeData(), kind }, 'dialog-lg');
  }

  /** Mở M6 Điều chỉnh một phần cho các dòng đang chọn. */
  openAdjust(): void {
    const rows = this.chosenRows;
    if (!this.withRows(this.data.roleKey.AdjustPartial, adjustableRows(rows)).enabled) return;
    this.openChild(FolioAdjustFormComponent, { ...this.writeData(), rows }, 'dialog-lg');
  }

  /** Mở M13 Huỷ giao dịch cho các dòng đang chọn. */
  openCancel(): void {
    const rows = this.chosenRows;
    if (!this.withRows(this.data.roleKey.CancelTransaction).enabled || rows.length === 0) return;
    this.openChild(FolioCancelFormComponent, { ...this.writeData(), rows }, 'dialog-lg');
  }

  /** Mở M25 Cấu hình Folio. */
  openSetting(): void {
    if (!this.hasRole(this.data.roleKey.Index)) return;
    this.openChild(FolioSettingFormComponent, { modulePrefix: this.modulePrefix, moduleName: this.moduleName, roleKey: this.data.roleKey, onChanged: () => this.refresh(true) }, 'dialog-md');
  }

  /** M4 «Xoá thông tin khách của đơn» (confirm có ghi chú BẮT BUỘC, dialog-md): lệnh KHÔNG mang RequestId (xoá lặp an toàn — decisions #17); thành công ⇒ toast + nạp lại. */
  clearPageInfo(): void {
    if (!writeAction(this.card, this.hasRole(this.data.roleKey.ClearPageInfo)).enabled) return;
    this.confirmWithNote(
      {
        title: this.translate.instant('folio.clear.title', { ref: this.overview?.bookingReference ?? '' }), message: this.translate.instant('folio.clear.message'),
        showNote: true, noteRequired: true, irreversible: false, confirmLabel: this.translate.instant('folio.clear.confirm'), confirmColor: 'warn',
        noteLabel: this.translate.instant('folio.clear.reason'),
      },
      (note) => this.service.clearPageInfo(buildClearPayload(this.data.reservationId, note)),
      {
        onSuccess: (res) => {
          const deleted = (res?.result as { data?: { deleted?: number } } | undefined)?.data?.deleted ?? 0;
          this.gSnack.success({ title: this.translate.instant('folio.clear.done', { n: deleted }) });
          this.afterWrite();
        },
      },
    );
  }
}
