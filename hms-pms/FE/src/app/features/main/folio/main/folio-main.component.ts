// main/folio-main.component.ts — M1 «Màn Folio của đơn» (detail-dialog FULLSCREEN, không footer — UL10; F-08-01 R-08-01-1…20). BỐ CỤC v2 (ui-design.md «v2.3», 2026-12-06 — mẫu cùng họ
// đã duyệt: hộp Chi tiết đơn Reservation v2): đầu hộp (Ngày HT / Tự chuyển sổ quỹ chung = huy hiệu · Làm mới · In phiếu · ⋮ Cấu hình + Xoá thông tin khách) · dải [summary-band] 7 ô bằng nhau
// (cấp ĐƠN; dư nợ có CHỮ nghĩa) · khung 2 cột giãn tới đáy: trái = danh sách Folio (ô tìm + trạng thái MỘT hàng, chip dư nợ chọn một, thẻ số phòng) · phải = hàng A (Folio + dãy nút bill +
// Thông tin khách + Điều kiện), hàng B (ghi: MỘT nút tô đặc + menu «Thu chi khác ▾» / «Ghi khác ▾»), bảng = g-table-wrap + hàng lọc .fo-toolbar (4 ô lọc đổi là lọc; CÓ dòng chọn ⇒ dải chọn THAY
// cùng chỗ cùng cao) + g-simple-table dính đầu / chân + chân «Đã chọn n / tối đa 200» và phân trang.
// GIỮ NGUYÊN: API / DTO / tên ô form / quyền / writeState · withRows · moveState · clearInfoAction / luồng mở hộp con / RequestId của hộp con / tự làm mới.
// Nạp không nháy (memory dev): lần mở = LoadGate (khung xương đúng chỗ, hiện sau 250 ms); đổi Folio / bill / lọc / sau ghi = GIỮ dải + bảng cũ, mờ nhẹ (`is-loading`) + dấu chờ nhỏ, thay một lượt.
// Tự làm mới: ô tổng hợp 5 giây / danh sách 20 giây (đơn ≥ 20 phòng-đơn: 30 / 60 giây), dừng khi đóng hộp / có hộp con mở; im lặng. Khách sạn đổi ⇒ đóng hộp (lessons #25).
// Style màn ở khối `styles` (tiền tố `.fo-*`): CHỈ token `--g-*`, không !important, không ::ng-deep, không ghi đè cỡ icon của lõi — phần lõi chưa có (khung flex giãn, tab liền khối, dải chọn cùng cao).
// Ngoại lệ có chủ đích (v2.8, dev dòng 46 / 47): icon TỰ ĐẶT trong tab Trang và icon CUỐI của nút menu đặt cỡ bằng lớp riêng .fo-t2ic / .fo-menuic (lớp icon nhỏ của lõi thua Material, g-button chưa có icon cuối) — đề xuất phiếu lõi.
// [dev 2026-12-08, bản mẫu folio-adjust-preview đã chốt] Cột Folio = tab DỌC liền khối với vùng phải (328 px — đủ để bốn chip dư nợ nằm MỘT hàng; Folio đang xem không khớp lọc thì ghim đầu — lọc / tìm / phân trang không đổi Folio đang chọn);
// đầu vùng phải = đường dẫn «P.103 › Folio 10 › Trang n»; hàng tab Trang số dư bằng chữ, ẩn khi chỉ một bill; «Hoàn tiền» khoá khi bill không thừa; màn thấp / hẹp thì dải gọn + lọc gấp vào «Lọc».
// Đã GỠ lối vào «Điều chỉnh một phần» (mã adjust/ chờ dọn — backlog).
// [dev 2026-12-10, bản mẫu folio-adjust-preview v2.8 «áp vào thật đi»] (1) «+ Trang mới» = TAB GIẢ «+» cuối dải tab Trang (nét đứt, nhạt, ngoài role=tablist); (2) «Thêm dịch vụ» = MỘT nút RỜI cho MỖI loại dịch vụ ghi được
// (loại gom từ ngữ cảnh «service» mà `loadFilterContext` ĐÃ gọi — không API mới; > 5 loại ⇒ 4 nút + «Khác (n) ▾»; bill rỗng ⇒ MỘT nút menu); bấm nút loại mở hộp M5 đã chốt loại (hai cột, hoặc một cột khi loại chỉ có một dịch vụ);
// (5) dải tab Trang CAO ĐỀU dù có hay không tab «Đã huỷ» (hộp icon trong tab = cỡ glyph 16 px) + tab «Đã huỷ» nhạt; (6) mũi tên cuối nút menu theo khuôn icon của nút (`--_icon`), thẳng tâm chữ.
import { ChangeDetectionStrategy, Component, DestroyRef, Inject, Injector, OnInit, inject } from '@angular/core';
import { AbstractControl, Validators } from '@angular/forms';
import { PageEvent } from '@angular/material/paginator';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { Subscription, debounceTime, merge, of } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import type { DialogHeaderAction } from '@ui/dialogs/dialog-header/dialog-header.component';
import type { SimpleTableColumn, SimpleTableRowTone } from '@ui/simple-table';
import type { StatusChip } from '@ui/status-chips/status-chips.state';
import { GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import {
  FOLIO_CANCELLED_PAGE, FOLIO_CARD_PAGE_SIZE, FOLIO_MAX_SELECTED, FOLIO_PAYMENT_KIND, FOLIO_REFERENT_SPLIT, FOLIO_ROOM_STATUS_KEYS, FOLIO_ROW_PAGE_SIZE, FolioAdjustResultDTO, FolioCardDTO, FolioOverviewDTO, FolioPageTabDTO,
  FolioMoveMode, FolioPaymentKind, FolioPostContextDTO, FolioRoomChargePreviewDTO, FolioServiceOptionDTO, FolioServiceType, FolioServiceTypeTotalDTO, FolioTransactionDTO, FolioTransactionPageDTO,
} from '../folio.model';
import { ConfirmationDialogComponent } from '@ui/dialogs/confirmation/confirmation.component';
import { FolioService } from '../folio.service';
import {
  ActionState, FOLIO_TYPE_BUTTONS_MAX, FolioBalanceChip, TabVm, balanceChipFlags, balanceChipOf, balanceState, balanceTone, balanceWords, billRowOf, billWriteAction, cancelAction, buildClearPayload, buildTabs, cardOfSelected, cleanText, defaultPage,
  delayVisible, folioDate, folioMainTitle, folioMoney, folioRoomName, folioSegments, txRoomText,
  keepSelection, listDue, listToolsNeeded, menuAction, mustStop, numOrNull, postBoxModeOf, postBoxPanelOf, railCards, rangeIssue, refreshPlan, refundAction, rowSelectable, selectedRows, selectionAction, serviceTypesOf, splitRoomType, splitTypeButtons, tabKeyTarget, toDateParam, toggleAllSelected,
  toggleSelected, txFilterActive, writeAction,
  orderCharges, txRate, txRateText, txServiceFooter,
} from '../folio.util';
import { MovePlan, clearInfoAction, conditionTitleKey, conditionVisible, moveAction, movePlan } from '../folio.dot2.util';
import { LoadGate, openWhenReady } from '../../../shared/stable-load.util';
import { FolioTransactionDetailComponent } from '../detail/folio-transaction-detail.component';
import { FolioPageInfoFormComponent } from '../page-info/folio-page-info-form.component';
import { FolioPostServiceFormComponent } from '../post-service/folio-post-service-form.component';
import { FolioCompensationFormComponent } from '../compensation/folio-compensation-form.component';
import { FolioDiscountFormComponent } from '../discount/folio-discount-form.component';
import { FolioPaymentFormComponent } from '../payment/folio-payment-form.component';
import { FolioCancelFormComponent } from '../cancel/folio-cancel-form.component';
import { FolioSettingFormComponent } from '../setting/folio-setting-form.component';
import { FolioMoveFormComponent } from '../move/folio-move-form.component';
import { FolioSplitFormComponent } from '../split/folio-split-form.component';
import { canSplit } from '../folio.split.util';
import { FolioOnBehalfFormComponent } from '../on-behalf/folio-on-behalf-form.component';
import { FolioPayAllFormComponent } from '../pay-all/folio-pay-all-form.component';
import { FolioRoomDueDialogComponent } from '../room-charge/folio-room-due-dialog.component';
import { loadRoomDue } from '../room-charge/folio-room-due.load';
import { FolioServiceByRoomFormComponent } from '../service-by-room/folio-service-by-room-form.component';
import { FolioAdjustAfterFormComponent, loadAdjustAfterStart } from '../adjust-after/folio-adjust-after-form.component';
import { FolioReceiptDialogComponent } from '../receipt/folio-receipt-dialog.component';
import { FolioCheckoutConditionComponent } from '../checkout-condition/folio-checkout-condition.component';
import type { ContextChange } from '@core/services/role-context.service';
import { sameHotel } from '../../../shared/catalog-edit-stamp.util';
import { balanceToneClass, nothingPosted } from '../../../shared/balance-tone.util';
import { PmsLinkHost, canCreateInvoice, openInvoiceCreate } from '../../../shared/pms-links';
import { RESERVATION_STATUS } from '../../reservation/reservation.model';
import { ReservationService } from '../../reservation/reservation.service';
import { TodayWorkComponent } from '../../reservation/detail/parts/today-work.component';
import { FolioTodayWork } from './folio-today-work';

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
/** Nạp trước M21 (H6): chờ tới khi BIẾT điều kiện mở rồi mới mở hộp — nút quay trong lúc chờ (không mở hộp toàn màn hình trắng). */
const ADJUST_AFTER_OPEN_WAIT_MS = 15000;
/** Đổi ô lọc bảng: gom các lần đổi liền nhau (chọn ngày bằng bàn phím) rồi lọc MỘT lần. */
const TX_FILTER_DEBOUNCE_MS = 300;

@Component({
  selector: 'app-folio-main',
  templateUrl: './folio-main.component.html',
  imports: [SharedModule, GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent, FolioCheckoutConditionComponent, TodayWorkComponent],
  providers: [FolioService, ReservationService],   // ReservationService: «Hôm nay: n việc» đọc việc của đơn
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
  // Style RIÊNG của màn (v2.3 #2, #7, #11; dev 2026-12-08) — chỉ phần lõi chưa có: thân hộp = cột flex (dải cố định, khung 2 cột GIÃN tới đáy, cuộn BÊN TRONG — như rv-content / rv-fill của Reservation v2);
  // dải 4 ô dùng KHUÔN lõi `.g-band-items` / `.g-band-item` (lớp màn đặt số cột 4 × 1fr, thêm đĩa biểu tượng); hàng lọc `.fo-toolbar` và dải chọn `.fo-selbar` CÙNG khuôn `.rv-guide`
  // (vòng 2 R2-3: CÙNG cao — ô sm 32 px = `.input-sm` của lõi ⇒ 32 px + đệm + kẻ đáy). Cột Folio = tab dọc, hàng Trang = tab ngang liền khối (lõi `g-tabs` không vẽ được tab «hở về phía khung»).
  styleUrl: './folio-main.component.scss',
})
export class FolioMainComponent extends BaseDialogModuleComponent<FolioOverviewDTO, never, FolioService> implements OnInit {
  override moduleName = 'Folio';
  override modulePrefix = 'folio';

  readonly cardPageSize = FOLIO_CARD_PAGE_SIZE;
  readonly rowPageSize = FOLIO_ROW_PAGE_SIZE;
  readonly maxSelected = FOLIO_MAX_SELECTED;
  readonly cancelledPage = FOLIO_CANCELLED_PAGE;
  readonly paymentKind = FOLIO_PAYMENT_KIND;

  loadState: 'loading' | 'ready' | 'error' = 'loading';
  overview: FolioOverviewDTO | null = null;
  tabs: TabVm[] = [];
  page = 1;
  cardPage = 1;
  rowPage = 1;
  txPage: FolioTransactionPageDTO | null = null;
  txState: 'loading' | 'ready' | 'error' = 'loading';
  selectedIds: number[] = [];
  selectionNote: string | null = null;
  /**
   * Vòng 4 R4-3: bảng đang nạp lại sau khi ĐỔI Folio / bill / lọc / trang — bật NGAY lúc đổi (dòng cũ còn hiện nhưng KHÔNG chọn được, dải chọn khoá); tắt khi bảng mới về / lỗi.
   * Phần làm mờ vẫn trễ 250 ms như cũ (txGate / listGate).
   */
  pickLocked = false;
  selectedKey: number | null = null;
  lastCard: FolioCardDTO | null = null;
  /** Tăng sau mỗi lần nạp lại / ghi ⇒ khối «Điều kiện trả phòng» (M24) tải lại (UI-08-09-2). */
  conditionReload = 0;
  /** M21 đang nạp điều kiện mở TRƯỚC khi mở hộp (H6) — «Ghi khác ▾» quay, bấm lặp bị bỏ. */
  opening = false;
  /** Đang nạp khoản tiền phòng còn thiếu trước khi mở hộp (nút «Tiền phòng» báo đang chờ). */
  roomOpening = false;

  /** Cột tab Folio: thẻ đang lọc + Folio đang xem ghim đầu (`pinnedKey`) khi nó không nằm trong danh sách. */
  visibleCards: FolioCardDTO[] = [];
  pinnedKey: number | null = null;
  /** Hàng tab Trang (luôn hiện): các tab, TAB GIẢ «+» (Trang mới); đường dẫn «P.103 › Folio 10 › Trang n». */
  t2Tabs: TabVm[] = [];
  newTab: TabVm | null = null;
  pathSegs: string[] = [];
  /** Màn thấp / hẹp: hàng lọc giao dịch gấp vào nút «Lọc». */
  filterOpen = false;
  /**
   * LOẠI dịch vụ ghi được của thanh ghi (v2.8): gom từ `FolioPostContextDTO.services` mà `loadFilterContext` nạp cho ô lọc «Dịch vụ» (kind 'service') — KHÔNG thêm API. Mỗi loại một nút;
   * `typeButtons` hiện thẳng (tối đa FOLIO_TYPE_BUTTONS_MAX), `typeMore` gom vào «Khác (n) ▾». Loại không có dịch vụ ghi được thì không có trong danh sách ⇒ không có nút.
   */
  serviceTypes: FolioServiceType[] = [];
  typeButtons: FolioServiceType[] = [];
  typeMore: FolioServiceType[] = [];
  /** Loại có NÚT riêng (mọi loại trừ tiền phòng) và dịch vụ ghi tay của loại tiền phòng — mục của «Ghi khác ▾». */
  otherTypes: FolioServiceType[] = [];
  roomManual: FolioServiceOptionDTO[] = [];
  /** Pha nạp RIÊNG của loại dịch vụ: chậm / lỗi không làm hỏng cả màn (cùng cuộc gọi của ô lọc «Dịch vụ»): khung xương đúng chỗ khi nạp, một dòng báo + «Tải lại» khi lỗi. */
  typesPhase: 'loading' | 'ready' | 'error' = 'loading';
  /** Mọi phòng-đơn của đơn (từ ngữ cảnh) — để vẫn dựng được thẻ của Folio đang xem khi nó không khớp bộ lọc. */
  private knownCards: FolioCardDTO[] = [];
  /** Vừa đổi Folio, thẻ Trang của Folio mới chưa về ⇒ chưa mở hộp ghi (tránh ghi theo trang của Folio cũ). */
  private billStale = false;

  /** Chống nháy lần mở (LoadGate): khung xương chỉ hiện khi nạp > 250 ms, đã hiện thì giữ ≥ 300 ms. */
  readonly loadGate = new LoadGate(() => this.cdr.markForCheck());
  /** Nạp lại danh sách Folio / dải (đổi thẻ, lọc thẻ, sau ghi): GIỮ nội dung cũ, quá 250 ms mới mờ nhẹ. */
  readonly listGate = new LoadGate(() => this.cdr.markForCheck());
  /** Nạp lại bảng giao dịch (đổi bill / lọc / trang): GIỮ bảng cũ, quá 250 ms mới mờ nhẹ + dấu chờ nhỏ ở hàng công cụ. */
  readonly txGate = new LoadGate(() => this.cdr.markForCheck());

  readonly roomStatusOptions: { id: number; name: string }[] = [];
  txRoomOptions: { id: number; name: string }[] = [{ id: ALL, name: '' }];
  txServiceOptions: { id: number; name: string }[] = [{ id: ALL, name: '' }];

  /** Cột bảng giao dịch (v2.3 #8) — dựng một lần ở ngOnInit (nhãn là khoá i18n, bảng tự dịch); tổng bề rộng cố định ≤ cột phải ở 1366 px. */
  columns: SimpleTableColumn<FolioTransactionDTO>[] = [];
  /** Tô nền dòng (đã chọn ⇒ primary · trang Huỷ ⇒ mờ) — gán HÀM MỚI khi lựa chọn đổi (bảng OnPush). */
  rowTone: SimpleTableRowTone<FolioTransactionDTO> = () => null;
  /** Khoá dòng của bảng giao dịch (mã giao dịch). */
  readonly trackTx = (_: number, row: FolioTransactionDTO): number => row.id;
  /** Cột bảng nhỏ «Σ theo loại dịch vụ» (popover ô Dịch vụ của dải): Loại DV · Số GD · Tổng. */
  readonly byTypeColumns: SimpleTableColumn<FolioServiceTypeTotalDTO>[] = [
    { key: 'serviceTypeName', label: 'folio.col.serviceType', ellipsis: true },
    { key: 'count', label: 'folio.byType.count', type: 'number' },
    { key: 'total', label: 'folio.col.total', type: 'number', format: (v) => this.money(typeof v === 'number' ? v : Number(v ?? 0)) },
  ];

  private destroyed = false;
  private overviewSeq = 0;
  private txSeq = 0;
  private lastListAt = 0;
  private timer: ReturnType<typeof setInterval> | null = null;
  private timerMs = 0;
  private subscriptions: Subscription[] = [];
  private childOpen = 0;
  private lastSearch: string | null = null;
  private cancelOpening: (() => void) | null = null;
  /** Việc chờ bill của Folio vừa chọn về rồi mới làm (nút «Thanh toán» của «Hôm nay: n việc»); chọn Folio khác hoặc nạp lỗi ⇒ bỏ. */
  private afterBill: (() => void) | null = null;

  /** Nhãn «Hôm nay: n việc» về tiền của đơn (R-08-01-39). */
  readonly today = new FolioTodayWork({
    service: inject(ReservationService), links: () => this.links, roleKey: () => this.data.roleKey, reservationId: () => this.data.reservationId, bookingReference: () => this.overview?.bookingReference ?? '',
    destroyed: () => this.destroyed, busy: () => this.childOpen > 0 || this.cancelOpening !== null || this.billStale, pages: () => this.overview?.pages ?? [], page: () => this.page,
    read: <T>(res: unknown): T | null => (this.responseAdapter.mutation(res as never).ok ? this.responseAdapter.payload<T>(res as never) : null),
    warn: (key) => { this.gSnack.warn({ title: this.translate.instant(key) }); }, changed: () => this.cdr.markForCheck(),
    openRoomDue: () => this.openRoomDue(), openPayAll: () => this.openPayAll(), showFolio: (key, then) => this.showFolio(key, then), payBill: (page, refund) => this.payBill(page, refund), reloadFolios: () => this.loadFilterContext(), written: () => this.afterWrite(),
  });

  /** Dựng form lọc (ô Tìm · trạng thái · ba ô dư nợ của chip · bốn ô lọc bảng giao dịch) — tên ô = khoá tham số của BE (lessons #23); hai ô ngày mang luật khoảng ngày (R-08-01-10). */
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
      dateFrom: [null, [(c: AbstractControl) => this.rangeRule(c)]],
      dateTo: [null, [(c: AbstractControl) => this.rangeRule(c)]],
    });
    injector.get(DestroyRef).onDestroy(() => {
      this.destroyed = true;
      this.stopTimer();
      this.cancelOpening?.();
      this.loadGate.dispose();
      this.listGate.dispose();
      this.txGate.dispose();
      this.today.dispose();
      this.subscriptions.forEach((s) => s.unsubscribe());
    });
  }

  /** Dựng nhãn lọc + cột bảng, nạp màn lần đầu (đơn + thẻ Folio + giao dịch), nạp danh sách phòng / dịch vụ cho bộ lọc bảng và bật bộ làm mới. */
  ngOnInit(): void {
    this.initFormWithDto();
    this.roomStatusOptions.push({ id: ALL, name: this.translate.instant('folio.filter.all') });
    for (const [value, key] of FOLIO_ROOM_STATUS_KEYS.entries()) this.roomStatusOptions.push({ id: value, name: this.translate.instant(`folio.statusName.${key}`) });
    this.txRoomOptions[0].name = this.translate.instant('folio.filter.all');
    this.txServiceOptions[0].name = this.translate.instant('folio.filter.all');
    this.selectedKey = this.data.folioKey ?? null;
    this.columns = this.buildColumns();
    // Đổi trạng thái phòng ⇒ lọc lại danh sách thẻ Folio (R-08-01-3); chip dư nợ đặt ba ô một lượt rồi lọc MỘT lần; ô Tìm áp khi Enter / rời ô.
    this.subscriptions.push(this.form.get('roomStatus')!.valueChanges.subscribe(() => this.applyCardFilter()));
    // Bốn ô lọc bảng (v2.3 #7): đổi ô là lọc ngay — bỏ nút «Lọc».
    const txControls = ['useReservationRoomId', 'serviceId', 'dateFrom', 'dateTo'].map((n) => this.form.get(n)!.valueChanges);
    this.subscriptions.push(merge(...txControls).pipe(debounceTime(TX_FILTER_DEBOUNCE_MS)).subscribe(() => this.applyTxFilter()));
    this.loadGate.start();
    this.loadOverview({ first: true });
    this.loadFilterContext();
    this.today.load();
  }

  /** Nạp lại sau lỗi lần mở («Thử lại»): khung xương đúng chỗ như lần mở. */
  retry(): void {
    this.loadGate.start();
    this.loadOverview({ first: true });
  }

  /** Khách sạn lúc mở hộp. */
  private readonly openedHotel = this.roleContext.currentDepartment;

  /** Đổi khách sạn giữa chừng ⇒ đóng hộp (lessons #25). Lõi đồng bộ danh mục hay làm mới tài khoản CÙNG khách sạn thì GIỮ hộp — không làm mất phần đang nhập. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account' && !sameHotel(this.openedHotel, this.roleContext.currentDepartment)) this.close();
  }

  // ───────────────────────────── Hiển thị ─────────────────────────────

  /** Tiêu đề hộp: mã đơn và tên đặt phòng, phần nào trống thì bỏ. */
  get titleText(): string {
    return folioMainTitle(this.overview, (key) => this.translate.instant(key));
  }

  /** Định dạng số tiền VND nguyên có dấu phân cách hàng nghìn («2.000.000»); trống thì hiện dấu gạch. */
  money(value: number | null | undefined): string { return folioMoney(value); }

  /** Lớp màu chữ theo dấu số dư. */
  tone(balance: number): string { return balanceToneClass(balance); }

  /** Màu số dư trên thẻ Folio: đơn chưa phát sinh gì ⇒ số dư 0 chữ mờ (DTO thẻ không có số đã phát sinh của riêng Folio). */
  cardTone(balance: number): string { return balanceToneClass(balance, this.bandUntouched); }

  /** Tên tông số dư (lớp của ô Dư nợ trên dải). */
  toneName(balance: number): string { return balanceTone(balance); }
  /** Đơn CHƯA phát sinh phí / thu / số dư ⇒ ô Số dư ở dải đầu chữ mờ (A-237, như danh sách Folio). */
  get bandUntouched(): boolean { return !!this.overview && nothingPosted(this.chargeTotal, this.overview.totalPaid, this.overview.totalBalance); }

  /** Số dư viết bằng chữ, không dấu âm: «Còn nợ …» · «Thừa …» · «Đã cân». */
  words(balance: number): string { return balanceWords(balance, (key) => this.translate.instant(key)); }

  /** Số của ô số dư ở dải đầu: luôn dương, chiều do nhãn nói («Còn nợ» / «Khách thừa»). */
  amountOf(balance: number): string { return folioMoney(Math.abs(balance)); }

  /** Khoá i18n nghĩa CHỮ của số dư: `kind` = 'band' (ô Dư nợ của đơn — câu đủ) · 'chip' (thẻ Folio — gọn). */
  balanceText(balance: number, kind: 'band' | 'chip'): string {
    return this.translate.instant(kind === 'band' ? `folio.band.state.${balanceState(balance)}` : `folio.list.chip.${balanceState(balance)}`);
  }

  /** Ngày hệ thống dd/MM/yyyy cho huy hiệu đầu hộp. */
  get systemDateText(): string { return folioDate(this.overview?.systemDate ?? null); }

  /** Ngày hệ thống trễ ≥ 2 ngày (R-08-01-16) ⇒ huy hiệu cảnh báo + câu đủ ở tooltip (thay băng cảnh báo toàn chiều ngang — v2.3 #1). */
  get delayed(): boolean { return delayVisible(this.overview?.delayDays); }

  /** Câu đầy đủ của huy hiệu Ngày HT (tooltip). */
  get delayTip(): string {
    const o = this.overview;
    return o && this.delayed ? this.translate.instant('folio.main.delay', { date: this.systemDateText, days: o.delayDays }) : '';
  }

  /** Thẻ Folio đang chọn (còn giữ thẻ cuối nhìn thấy khi người dùng lật sang trang thẻ khác). */
  get card(): FolioCardDTO | null {
    return this.overview?.folios.find((c) => c.folioKey === this.selectedKey) ?? (this.lastCard?.folioKey === this.selectedKey ? this.lastCard : null);
  }

  /** Dòng 1 của thẻ / tiêu đề hàng A: SỐ PHÒNG («P.103»; MAIN ⇒ «Sổ quỹ chung»; chưa gán phòng ⇒ câu riêng) — thu ngân tìm theo số phòng (P9). */
  cardTitle(c: FolioCardDTO | null): string {
    if (!c) return '—';
    if (c.folioKey === 0) return this.translate.instant('folio.card.main');
    return c.roomCode ? this.translate.instant('folio.card.room', { room: c.roomCode }) : this.translate.instant('folio.card.noRoom');
  }

  /** «Folio 10» / «Sổ quỹ chung». */
  cardCode(c: FolioCardDTO): string { return c.folioKey === 0 ? this.translate.instant('folio.card.main') : this.translate.instant('folio.main.folio', { code: c.code }); }

  /** Nhãn tab Folio: «P.103 · Folio 10» / «Sổ quỹ chung». */
  panelTitle(c: FolioCardDTO | null): string {
    if (!c) return '—';
    return c.folioKey === 0 ? this.cardTitle(c) : `${this.cardTitle(c)} · ${this.cardCode(c)}`;
  }

  /** Câu đủ của một tab Folio (đọc màn hình + rê chuột): tên · trạng thái phòng · số dư · đã đóng · đang xem. */
  tabAria(c: FolioCardDTO): string {
    return [
      this.panelTitle(c), c.folioKey === 0 ? '' : this.roomStatusText(c.roomStatus), this.words(c.balance),
      c.isClosed ? this.translate.instant('folio.main.closed') : '', c.folioKey === this.pinnedKey ? this.translate.instant('folio.list.pinned') : '',
    ].filter((x) => !!x).join(' · ');
  }

  /** Nhãn trạng thái phòng-đơn của thẻ. */
  roomStatusText(status: number | null | undefined): string {
    return status === null || status === undefined ? '' : this.translate.instant(`folio.statusName.${FOLIO_ROOM_STATUS_KEYS[status] ?? 'unknown'}`);
  }

  /** Nhãn NGẮN của pill trạng thái trên thẻ Folio (cột 320 px) — nhãn đủ ở `title`. */
  roomStatusShort(status: number | null | undefined): string {
    return status === null || status === undefined ? '' : this.translate.instant(`folio.statusShort.${FOLIO_ROOM_STATUS_KEYS[status] ?? 'unknown'}`);
  }

  /** Nhãn tab Trang (câu thường — P7): «Trang n · {số dư bằng chữ}» · «Trang mới» · «Đã huỷ». */
  tabText(tab: TabVm): string {
    if (tab.kind === 'cancelled') return this.translate.instant('folio.pageTab.cancelled');
    // Folio chưa có bill nào: tab trống duy nhất là «Trang 1», không phải «Trang mới»
    if (tab.kind === 'new') return this.tabs.some((t) => t.kind === 'page') ? this.translate.instant('folio.pageTab.new') : this.translate.instant('folio.ctx.page', { n: tab.page });
    return this.translate.instant('folio.pageTab.tab', { page: tab.page, balance: this.words(tab.balance) });
  }

  /** Bill (thẻ Trang) đang xem. */
  get currentTab(): TabVm | null { return this.tabs.find((t) => t.page === this.page) ?? null; }

  /** Chip dư nợ của danh sách Folio (v2.3 #3): Tất cả · Còn nợ · Thừa · Đã cân — dựng MỘT lần khi bản đọc về (vòng 4 R4-10, `syncOverviewView`). */
  balanceChips: StatusChip[] = [];

  /** Chip dư nợ đang sáng theo ba ô form — hàm MŨI TÊN. */
  readonly isBalanceChipActive = (chip: StatusChip): boolean => chip.key === balanceChipOf(this.form.getRawValue());

  /** Chữ của một chip dư nợ (chip đầu = «Tất cả»). */
  chipText(chip: StatusChip): string { return chip.name || this.translate.instant('folio.list.chip.all'); }

  /** Bảng nhỏ «Σ theo loại dịch vụ» của ô Dịch vụ trong dải — CẤP ĐƠN như dải (R-08-01-13, `FolioOverviewDTO.byServiceType`). */
  get groups() { return this.overview?.byServiceType ?? []; }

  /** Hàng tổng của bảng «Σ theo loại dịch vụ» — tính MỘT lần khi bản đọc về (vòng 4 R4-10, `syncOverviewView`). */
  byTypeFooter: { count: number; total: number } = { count: 0, total: 0 };

  /** Bộ đếm chip dư nợ (R-08-01-3). */
  get counts(): { zero: number; negative: number; positive: number } {
    return { zero: this.overview?.countZero ?? 0, negative: this.overview?.countNegative ?? 0, positive: this.overview?.countPositive ?? 0 };
  }

  /** Số của ô «Tiền dịch vụ» ({@link orderCharges}); chưa có đơn ⇒ 0. */
  get chargeTotal(): number { return this.overview ? orderCharges(this.overview) : 0; }

  /** Dòng phụ ô Người đặt: «{n} Folio · {k} còn nợ». */
  get ordererSub(): string {
    const c = this.counts;
    return this.translate.instant('folio.band.ordererSub', { n: c.zero + c.negative + c.positive, k: c.positive });
  }

  /** Dòng giao dịch đang hiện của bảng. */
  get rows(): FolioTransactionDTO[] { return this.txPage?.rows ?? []; }

  /** Dòng chọn được trên trang đang hiện — quyết định trạng thái ô «Chọn cả trang». */
  get allSelected(): boolean {
    const ok = this.rows.filter(rowSelectable);
    return ok.length > 0 && ok.every((r) => this.selectedIds.includes(r.id));
  }

  /** Trang đang hiện còn dòng chọn được (ô «Chọn cả trang» bật được). */
  get anySelectable(): boolean { return !this.pickLocked && this.rows.some(rowSelectable); }

  /** Dòng chọn được (chưa huỷ, không ở trang Huỷ — R-08-01-11); bảng đang nạp lại sau khi đổi (R4-3) ⇒ không chọn được dòng cũ. */
  canPick(row: FolioTransactionDTO): boolean { return !this.pickLocked && rowSelectable(row); }

  /** Dòng đã được chọn hay chưa. */
  isSelected(row: FolioTransactionDTO): boolean { return this.selectedIds.includes(row.id); }

  /** Nhãn nhỏ của dòng: «Điều chỉnh» khi PostMode 1; «Đã huỷ» (R-08-01-11). */
  rowBadges(row: FolioTransactionDTO): string[] {
    const badges: string[] = [];
    if (row.postMode === 1) badges.push(this.translate.instant('folio.row.adjust'));
    if (row.isCancelled) badges.push(this.translate.instant(row.referentType === FOLIO_REFERENT_SPLIT ? 'folio.row.split' : 'folio.row.cancelled'));
    return badges;
  }

  /**
   * Hàng tổng dính chân bảng «Tiền DV (n dòng)» (dev 2026-12-25): Σ Giảm giá · Σ Tổng của các dòng DỊCH VỤ đang hiện — KHÔNG cộng dòng thanh toán (cộng lẫn thì «Tổng» ra số dư,
   * bill đã cân hiện 0); hai cột phần trăm không có tổng. Tính MỘT lần khi bảng về (đầu vào tín hiệu của bảng: giữ tham chiếu).
   */
  tableFooter: { discount: number; total: number } = { discount: 0, total: 0 };

  /** Nhãn hàng tổng: «Tiền DV ({n} dòng)», n = số dòng dịch vụ đang hiện — cùng lượt với `tableFooter`. */
  footerLabel: { key: string; params: Record<string, unknown> } = { key: 'folio.table.footerService', params: { n: 0 } };

  /** Bảng giao dịch đang lọc (ít nhất một ô khác «Tất cả» / trống) ⇒ «Xoá lọc» + câu rỗng theo lọc. */
  get filtered(): boolean { return txFilterActive(this.form.getRawValue(), ALL); }

  /** Dải / danh sách thẻ đang nạp lại quá 250 ms (giữ số cũ, mờ nhẹ). */
  get listDim(): boolean { return this.listGate.shown && this.overview !== null; }

  /** Bảng đang nạp lại quá 250 ms (giữ bảng cũ, mờ nhẹ + dấu chờ nhỏ ở hàng công cụ). */
  get tableDim(): boolean { return (this.txGate.shown || this.listGate.shown) && this.txPage !== null; }

  /** Phân trang bảng chỉ khi nhiều hơn một trang (v2.3 #9). */
  get rowPaged(): boolean { return (this.txPage?.total ?? 0) > this.rowPageSize; }

  /** Đầu cột Folio có ô tìm / lọc hay chỉ còn tiêu đề (A-259, {@link listToolsNeeded}). */
  get listToolsShown(): boolean {
    const c = this.counts;
    return listToolsNeeded(c.zero + c.negative + c.positive, this.form.getRawValue(), ALL);
  }

  /** Phân trang danh sách thẻ chỉ khi nhiều hơn một trang (v2.3 #4). */
  get cardPaged(): boolean { return (this.overview?.folioTotal ?? 0) > this.cardPageSize; }

  // ───────────────────────────── Điều kiện nút (R-08-01-18) ─────────────────────────────

  /** Trạng thái một nút ghi theo quyền + Folio đang chọn. */
  writeState(role: string): ActionState { return writeAction(this.card, this.hasRole(role)); }

  /** Đơn còn ít nhất một Folio chưa đóng sổ (phòng khác đang ở, sổ quỹ chung…) — việc cấp đơn còn chỗ để ghi. */
  private get orderOpen(): boolean { return this.receiptCards().some((c) => !c.isClosed); }

  /** Nút mở menu «Ghi khác ▾»: việc cấp đơn bên trong là «Ghi theo số phòng» ({@link menuAction}). */
  get moreWriteState(): ActionState { return menuAction(this.card, this.orderOpen && this.hasRole(this.data.roleKey.PostService)); }

  /** Nút mở menu «Thu chi khác ▾»: việc cấp đơn bên trong là «Thanh toán các bill còn số dư» ({@link menuAction}). */
  get morePayState(): ActionState { return menuAction(this.card, this.orderOpen && this.hasRole(this.data.roleKey.PostPaymentAllBills)); }

  /** «Ghi khác» chỉ còn Điều chỉnh sau Check-out làm được ⇒ hiện thẳng một nút thay cho menu toàn mục khoá (A-259). */
  get adjustOnly(): boolean { return !!this.card?.isClosed && this.hasRole(this.data.roleKey.Adjust) && !this.moreWriteState.enabled; }

  /** Nút ghi vào BILL ĐANG XEM (hàng B, mục «Thu chi khác ▾» / «Ghi khác ▾»): như `writeState`, thêm khoá bill Đã huỷ kèm lý do (vòng 4 R4-1, ui-design v2.3 #6). */
  postState(role: string): ActionState { return billWriteAction(this.writeState(role), this.page); }

  /** «Hoàn tiền»: như `postState`, thêm khoá kèm lý do khi bill đang xem không thừa tiền (R-08-01-18 d). */
  refundState(): ActionState {
    return refundAction(this.postState(this.data.roleKey.PostPayment), this.currentTab?.balance ?? 0, !!this.overview?.autoMoveToMain, this.selectedKey);
  }

  /** Trạng thái thao tác cần dòng đã chọn. */
  withRows(role: string): ActionState {
    if (this.pickLocked) return { enabled: false, reasonKey: 'folio.main.txLoading' };
    return selectionAction(this.card, this.selectedIds.length, this.hasRole(role));
  }

  /** «Huỷ giao dịch»: mở cả trên Folio đóng sổ khi các dòng đã chọn là phí huỷ cần huỷ để hoàn tác (R-08-04-8). */
  cancelState(): ActionState {
    if (this.pickLocked) return { enabled: false, reasonKey: 'folio.main.txLoading' };
    return cancelAction(this.card, this.chosenRows, this.selectedIds.length, this.hasRole(this.data.roleKey.CancelTransaction));
  }

  /** Lý do khoá đã dịch (rê chuột). */
  why(state: ActionState): string { return state.reasonKey ? this.translate.instant(state.reasonKey) : ''; }

  /** Phiếu thanh toán cần CẢ HAI quyền: `ReceiptView` và `Index` — phiếu kèm thông tin khách của bill (FolioPageInfo) mà máy chủ không có cách an toàn kiểm quyền `Index` trong dịch vụ (decisions #35). */
  get receiptRoleOk(): boolean { return this.hasRole(this.data.roleKey.ReceiptView) && this.hasRole(this.data.roleKey.Index); }

  /** Các dòng ĐANG HIỆN đã chọn (lessons #19). */
  get chosenRows(): FolioTransactionDTO[] { return selectedRows(this.selectedIds, this.rows); }

  /** Nút «Thông tin khách» của bill đang chọn (thay nút 👤 lặp trên từng thẻ — P7): xem cần Index; bill Đã huỷ khoá. */
  get infoState(): ActionState {
    const tab = this.currentTab;
    if (!tab || this.selectedKey === null) return { enabled: false, reasonKey: 'folio.lock.noFolio' };
    return tab.kind === 'cancelled' ? { enabled: false, reasonKey: 'folio.pageTab.infoCancelled' } : { enabled: true, reasonKey: null };
  }

  /**
   * Đầu hộp (v2.3 #1): Làm mới (nút riêng) + menu ⋮ = việc cấp ĐƠN ít dùng (Cấu hình Folio, Xoá thông tin khách của đơn — đỏ, cuối). «In phiếu» là nút viền ở khe header-actions
   * (cấp đơn, chỉ đọc). Thao tác cần dòng chọn RỜI khỏi ⋮ — về dải chọn của hàng C (`selectionActions`).
   */
  get headerActions(): DialogHeaderAction[] {
    const rk = this.data.roleKey;
    const clear = clearInfoAction(this.card, this.hasRole(rk.ClearPageInfo), this.overview?.billsWithInfoCount);
    return [
      // A-238 (K4-5): Folio của đơn đã trả phòng ⇒ lập hoá đơn ngay tại đây, lọc sẵn đơn này
      { icon: 'request_quote', label: this.translate.instant('pmsLink.invoice'), out: true, show: this.invoiceShown, click: () => this.createInvoice() },
      { icon: 'refresh', label: '', tooltip: this.translate.instant('folio.refresh'), out: true, click: () => this.refresh(true), readSafe: true, loading: this.loadState === 'loading' },
      { icon: 'settings', label: this.translate.instant('folio.menu.setting'), out: false, click: () => this.openSetting(), readSafe: true, role: rk.Index },
      { icon: 'person_off', label: this.translate.instant('folio.menu.clearInfo'), out: false, click: () => this.clearPageInfo(), disabled: !clear.enabled, tooltip: this.why(clear), color: 'danger', role: rk.ClearPageInfo },
    ];
  }

  /** Nơi mở lối tắt sang module khác. */
  private get links(): PmsLinkHost { return { dialog: this.dialog, roleContext: this.roleContext, hasRole: (k) => this.hasRole(k) }; }

  /** Đơn đã trả phòng: không còn phòng-đơn Đã đặt / Đang ở và có phòng đã trả. */
  get reservationEnded(): boolean {
    const rooms = this.knownCards.filter((c) => c.folioKey !== 0);
    return rooms.some((c) => c.roomStatus === RESERVATION_STATUS.Checkout)
      && !rooms.some((c) => c.roomStatus === RESERVATION_STATUS.Booked || c.roomStatus === RESERVATION_STATUS.Checkin);
  }

  /** «Thêm hoá đơn»: đơn đã trả + quyền lập hoá đơn + đã biết mã đơn. */
  get invoiceShown(): boolean { return this.reservationEnded && !!this.overview?.bookingReference && canCreateInvoice(this.links); }

  /** Lập hoá đơn cho đơn của Folio; ghi xong ⇒ nạp lại (giữ nội dung cũ). */
  createInvoice(): void {
    if (!this.invoiceShown) return;
    openInvoiceCreate(this.links, this.injector, this.overview!.bookingReference, () => { if (!this.destroyed) this.refresh(true); });
  }

  /**
   * Dải chọn của hàng C (v2.3 #7 — P4): thao tác trên dòng đã chọn ĐÚNG chỗ chọn. Mục khai `role` ẩn khi thiếu quyền (như menu cũ); mục khác hiện khoá + lý do (withRows).
   * Điều kiện từng nút = hàm cũ: moveState · withRows · replaceAction (giữ nguyên).
   */
  selectionActions: { key: string; label: string; icon: string; state: ActionState; click: () => void; danger?: boolean; role?: string }[] = [];

  /** Dựng các nút của dải chọn (vòng 4 R4-10: gọi khi lựa chọn / bảng / Folio đổi — `syncSelection`, không dựng lại mỗi vòng vẽ). */
  private buildSelectionActions(): FolioMainComponent['selectionActions'] {
    const rk = this.data.roleKey;
    const move = this.moveState();
    const actions = [
      { key: 'movePage', icon: 'swap_horiz', label: this.translate.instant('folio.menu.movePage'), state: move, click: () => this.openMove('page'), role: rk.MoveTransaction },
      { key: 'moveFolio', icon: 'drive_file_move', label: this.translate.instant('folio.menu.moveFolio'), state: move, click: () => this.openMove('folio'), role: rk.MoveTransaction },
      // «Chia cho các phòng»: chỉ hiện khi chọn đúng MỘT phiếu thu / đặt cọc còn hiệu lực.
      ...(this.splitRow ? [{ key: 'split', icon: 'call_split', label: this.translate.instant('folio.menu.split'), state: this.splitState(), click: () => this.openSplit(), role: rk.MoveTransaction }] : []),
      { key: 'cancel', icon: 'cancel', label: this.translate.instant('folio.menu.cancel'), state: this.cancelState(), click: () => this.openCancel(), danger: true },
    ];
    return actions.filter((a) => !a.role || this.hasRole(a.role));
  }

  /** «Thu chi khác ▾» có ít nhất một mục người dùng được thấy (mục thiếu quyền ẨN — v2.3 #6). */
  get morePayShown(): boolean {
    const rk = this.data.roleKey;
    return this.hasRole(rk.PostPayment) || this.hasRole(rk.PostPaymentAllBills) || this.hasRole(rk.PostPaymentOnBehalf);
  }

  /** Nhóm dưới vạch của «Thu chi khác ▾» (Thanh toán các bill · Thanh toán thay) có mục ⇒ vẽ vạch ngăn sau nhóm Hoàn tiền / Công nợ. */
  get payExtraShown(): boolean {
    const rk = this.data.roleKey;
    return this.hasRole(rk.PostPaymentAllBills) || this.hasRole(rk.PostPaymentOnBehalf);
  }

  /** Quyền ghi dịch vụ: thiếu quyền ⇒ hàng nút loại ẨN (mục thiếu quyền ẨN, không khoá — ux-global). Bill huỷ / Folio đóng sổ thì hàng HIỆN nhưng KHOÁ kèm lý do ở tooltip (`postState`). */
  get canPostService(): boolean { return this.hasRole(this.data.roleKey.PostService); }

  /** Nút «Tiền phòng» (đầu thanh ghi) hiện theo quyền tính tiền phòng. */
  get roomButtonShown(): boolean { return this.hasRole(this.data.roleKey.PostRoomCharge); }

  /** Bảng rỗng của bill ⇒ nút «Thêm dịch vụ ▾» (menu các loại) trong trạng thái rỗng chỉ khi ghi được và đã có loại. */
  get addServiceShown(): boolean {
    return this.canPostService && this.typesPhase === 'ready' && this.serviceTypes.length > 0 && this.postState(this.data.roleKey.PostService).enabled;
  }

  /** «Ghi khác ▾» có ít nhất một mục người dùng được thấy. */
  get moreWriteShown(): boolean {
    const rk = this.data.roleKey;
    return [rk.PostCompensation, rk.PostDiscount, rk.PostService, rk.Adjust].some((r) => this.hasRole(r));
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
   * `resetTab`: đổi Folio ⇒ trang chọn sẵn theo giao dịch. Lần nạp không im lặng GIỮ dải / thẻ cũ (mờ nhẹ sau 250 ms — listGate), không về khung xương.
   */
  loadOverview(opts: { first?: boolean; silent?: boolean; resetTab?: boolean; applyList?: boolean } = {}): void {
    const turn = this.roleContext.currentDepartment;
    const seq = ++this.overviewSeq;
    if (opts.first) this.loadState = 'loading';
    if (!opts.silent && !opts.first) {
      this.listGate.start();
      this.setPickLocked(true);
    }
    const params = this.overviewParams();
    this.subscriptions.push(this.service.overview(params).subscribe({
      next: (res) => {
        if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, false) || seq !== this.overviewSeq) return;
        // Vừa đổi Folio mà lượt này (kể cả lượt im lặng) đè lượt đổi ⇒ nó là lượt phải trả bill: không được coi là im lặng.
        const silent = opts.silent === true && !this.billStale;
        if (!silent) this.listGate.stop();
        if (opts.first) this.loadGate.stop();
        const outcome = this.responseAdapter.mutation(res);
        const dto = outcome.ok ? this.responseAdapter.payload<FolioOverviewDTO>(res) : null;
        if (!dto) {
          if (silent) return;
          this.gSnack.warn({ title: outcome.message || this.translate.instant('folio.main.missing') });
          this.close();
          return;
        }
        this.apply(dto, opts);
        this.cdr.markForCheck();
      },
      error: () => {
        if (seq === this.overviewSeq && (!opts.silent || this.billStale)) {
          this.listGate.stop();
          this.setPickLocked(false);
          this.afterBill = null;
          if (this.billStale) this.dropStaleRows();
        }
        if (opts.first) { this.loadGate.stop(); this.loadState = 'error'; }
        this.cdr.markForCheck();
      },
    }));
  }

  /** Áp bản đọc mới nhất vào màn / form theo quy tắc gộp của hộp (ô người dùng đã sửa được giữ khi nạp lại — lessons #20). */
  private apply(dto: FolioOverviewDTO, opts: { first?: boolean; silent?: boolean; resetTab?: boolean; applyList?: boolean }): void {
    const now = Date.now();
    const plan = refreshPlan(dto.countZero + dto.countNegative + dto.countPositive - 1);
    // Folio vừa đổi mà bill của nó chưa về: LUÔN áp danh sách và đặt trang mặc định — số trang đang giữ là của Folio cũ.
    const stale = this.billStale;
    const list = stale || !opts.silent || opts.applyList === true || this.overview === null || listDue(now, this.lastListAt, plan.listMs);
    const opening = this.overview === null;   // lần đầu có dữ liệu (kể cả sau «Thử lại») ⇒ cũng phải tự chọn trang còn nợ, không đứng mãi ở trang 1
    if (list || this.overview === null) {
      this.overview = dto;
      this.lastListAt = now;
      this.selectedKey = dto.selectedFolioKey ?? this.selectedKey;
      this.lastCard = cardOfSelected(dto.folios, this.selectedKey, [this.lastCard, ...this.knownCards], dto.pages) ?? this.lastCard;
      this.tabs = buildTabs(dto.pages);
      const pageIds = new Set(dto.pages.map((p: FolioPageTabDTO) => p.page));
      if (opening || stale || opts.resetTab || !pageIds.has(this.page)) this.page = defaultPage(dto.pages);
      this.billStale = false;
    } else {
      // Chỉ ô tổng hợp: giữ nguyên thẻ Folio, thẻ Trang và dòng đã chọn.
      this.overview = {
        ...this.overview, totalBalance: dto.totalBalance, totalPaid: dto.totalPaid, totalRoom: dto.totalRoom, totalCancelFee: dto.totalCancelFee, totalCompensation: dto.totalCompensation,
        totalService: dto.totalService, partnerDebt: dto.partnerDebt, byServiceType: dto.byServiceType, systemDate: dto.systemDate, delayDays: dto.delayDays,
      };
    }
    this.syncOverviewView();
    this.syncSelection();
    this.loadState = 'ready';
    this.schedule(plan.totalsMs);
    if (!list) return;
    this.loadTransactions({ silent: opts.silent === true && !stale });
    const then = this.afterBill;
    this.afterBill = null;
    if (this.childOpen === 0) then?.();   // trong lúc chờ đã mở hộp khác (vd «In phiếu») ⇒ không bật hộp thu chồng lên
  }

  /** Nạp bill của Folio vừa đổi bị hỏng: bỏ bảng / hàng Trang của Folio cũ (không còn dòng nào chọn được dưới tiêu đề mới), hiện lỗi kèm «Thử lại». */
  private dropStaleRows(): void {
    this.txSeq++;
    this.txGate.stop();
    this.txPage = null;
    this.txState = 'error';
    this.tabs = [];
    this.syncFooter([]);
    this.resetSelection();
    this.syncBill();
  }

  /** Chốt trước khi mở hộp ghi: Folio vừa đổi mà bill của nó chưa về ⇒ chỉ nạp lại, KHÔNG mở hộp (Folio / trang sẽ gửi đi chưa khớp nhau). */
  private billPending(): boolean {
    if (!this.billStale) return false;
    this.refresh(true);
    return true;
  }

  /**
   * Nạp bảng giao dịch của Folio + trang đang chọn (khoảng ngày sai ⇒ lỗi ĐỎ trên hai ô ngày, không gọi — R-08-01-10). Chỉ lần ĐẦU (chưa có bảng) mới về khung xương;
   * các lần sau GIỮ bảng cũ, mờ nhẹ sau 250 ms (txGate) rồi thay MỘT lượt (v2.3 #10 — P11).
   */
  loadTransactions(opts: { silent?: boolean } = {}): void {
    // «Thử lại» / đổi lọc / đổi trang khi bill của Folio vừa đổi chưa về: nạp lại cả đơn trước (lượt đó tự nạp giao dịch).
    if (this.billStale) { this.loadOverview({ resetTab: true, applyList: true }); return; }
    const raw = this.form.getRawValue();
    const from = toDateParam(raw.dateFrom);
    const to = toDateParam(raw.dateTo);
    if (rangeIssue(from, to)) {
      this.setPickLocked(false);
      this.showRangeError();
      return;
    }
    const turn = this.roleContext.currentDepartment;
    const seq = ++this.txSeq;
    if (!opts.silent) {
      this.txGate.start();
      this.setPickLocked(true);
      if (this.txPage === null) this.txState = 'loading';
    }
    this.subscriptions.push(this.service.transactions({
      reservationId: this.data.reservationId, folioKey: this.selectedKey ?? 0, page: this.page,
      useReservationRoomId: raw.useReservationRoomId === ALL ? null : numOrNull(raw.useReservationRoomId), serviceId: raw.serviceId === ALL ? null : numOrNull(raw.serviceId),
      dateFrom: from, dateTo: to, pageIndex: this.rowPage, pageSize: this.rowPageSize,
    }).subscribe({
      next: (res) => {
        if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, false) || seq !== this.txSeq) return;
        // Lượt được nhận (kể cả lượt im lặng đè lượt thường): tắt mờ + mở chọn dòng.
        this.txGate.stop();
        this.pickLocked = false;
        const outcome = this.responseAdapter.mutation(res);
        const dto = outcome.ok ? this.responseAdapter.payload<FolioTransactionPageDTO>(res) : null;
        if (!dto) {
          if (!opts.silent) this.txState = 'error';
        } else {
          this.txPage = dto;
          this.syncFooter(dto.rows);
          this.selectedIds = keepSelection(this.selectedIds, dto.rows);
          if (this.selectedIds.length === 0) this.selectionNote = null;
          this.txState = 'ready';
        }
        this.syncSelection();
        this.cdr.markForCheck();
      },
      error: () => {
        if (seq === this.txSeq) {
          this.txGate.stop();
          this.setPickLocked(false);
          if (!opts.silent) this.txState = 'error';
        }
        this.cdr.markForCheck();
      },
    }));
  }

  /** Danh sách phòng-đơn / dịch vụ cho bộ lọc bảng giao dịch (lấy từ ngữ cảnh «service»; lỗi ⇒ bộ lọc chỉ còn «Tất cả»). */
  private loadFilterContext(): void {
    const turn = this.roleContext.currentDepartment;
    this.subscriptions.push(this.service.postContext(this.data.reservationId, 'service').subscribe({
      next: (res) => {
        if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, false)) return;
        const ctx = this.responseAdapter.mutation(res).ok ? this.responseAdapter.payload<FolioPostContextDTO>(res) : null;
        if (!ctx) {
          if (this.typesPhase !== 'ready') this.typesPhase = 'error';   // đọc lại mà lỗi thì giữ các nút đang dùng được
          this.cdr.markForCheck();
          return;
        }
        this.serviceTypes = serviceTypesOf(ctx.services);
        ({ types: this.otherTypes, manual: this.roomManual } = splitRoomType(ctx.services, ctx.elsewhereServices ?? [], this.serviceTypes));
        // «Tiền phòng» chiếm một chỗ ở thanh ghi ⇒ các loại còn lại bớt một nút.
        ({ buttons: this.typeButtons, more: this.typeMore } = splitTypeButtons(this.otherTypes, this.roomButtonShown ? FOLIO_TYPE_BUTTONS_MAX - 1 : FOLIO_TYPE_BUTTONS_MAX));
        this.typesPhase = 'ready';
        const all = this.translate.instant('folio.filter.all');
        const noRoom = this.translate.instant('folio.card.noRoom');
        this.txRoomOptions = [{ id: ALL, name: all }, ...ctx.rooms.filter((r) => r.folioKey !== 0).map((r) => ({ id: r.folioKey, name: folioRoomName(r, noRoom) }))];
        this.txServiceOptions = [{ id: ALL, name: all }, ...ctx.services.map((s) => ({ id: s.id, name: s.name }))];
        this.knownCards = ctx.rooms;
        // Folio đang xem nằm ngoài trang thẻ ⇒ lấy bản vừa đọc (sổ có thể vừa đóng / mở lại); đang chờ bill thì bill về sẽ dựng lại.
        const listed = !!this.overview?.folios.some((c) => c.folioKey === this.selectedKey);
        if (this.overview && (!this.card || (!listed && !this.billStale))) {
          this.lastCard = cardOfSelected(this.overview.folios, this.selectedKey, ctx.rooms, this.overview.pages) ?? this.lastCard;
          this.syncRail();
          this.syncBill();
        }
        this.cdr.markForCheck();
      },
      error: () => {
        if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, false)) return;
        if (this.typesPhase !== 'ready') this.typesPhase = 'error';
        this.cdr.markForCheck();
      },
    }));
  }

  /** «Tải lại» loại dịch vụ sau lỗi nạp: nạp lại cùng ngữ cảnh «service» (ô lọc «Dịch vụ» cũng được làm mới); các nút khác của màn vẫn dùng được trong lúc chờ. */
  retryTypes(): void {
    this.typesPhase = 'loading';
    this.cdr.markForCheck();
    this.loadFilterContext();
  }

  /** Tên đọc của nút loại («Thêm dịch vụ loại Ăn uống») — chứa đúng chữ hiện trên nút. */
  typeAria(type: FolioServiceType): string { return this.translate.instant('folio.btn.addServiceType', { type: type.name }); }

  /** Nạp lại: `all` = bấm nút Làm mới (áp luôn danh sách, đọc lại «Hôm nay»); tự động = chỉ ô tổng hợp trừ khi đủ chu kỳ danh sách. */
  refresh(all: boolean): void {
    if (all) {
      this.conditionReload++;
      this.today.load();
    }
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

  /** Đổi ô lọc thẻ Folio (trạng thái phòng / chip dư nợ / ô Tìm): về trang 1 của danh sách thẻ rồi nạp lại — KHÔNG đổi Folio / trang đang chọn (thẻ đang xem được ghim đầu). */
  applyCardFilter(): void {
    if (this.form.get('search')!.invalid) return;
    this.lastSearch = cleanText(this.form.get('search')!.value);
    this.cardPage = 1;
    this.loadOverview({ applyList: true });
  }

  /** Ô Tìm (v2.3 #3 — bỏ nút «Tìm»): Enter / rời ô ⇒ lọc, chỉ khi chữ đã đổi so với lần lọc trước. */
  applySearch(): void {
    if (cleanText(this.form.get('search')!.value) === this.lastSearch) return;
    this.applyCardFilter();
  }

  /** Bấm chip dư nợ: đặt ba ô form MỘT lượt (không phát sự kiện) rồi lọc MỘT lần. */
  selectBalanceChip(chip: StatusChip): void {
    this.form.patchValue(balanceChipFlags(chip.key as FolioBalanceChip), { emitEvent: false });
    this.applyCardFilter();
  }

  /** Đổi trang danh sách thẻ Folio rồi nạp lại. */
  onCardPage(event: PageEvent): void {
    this.cardPage = event.pageIndex + 1;
    this.loadOverview({ applyList: true });
  }

  /** Chọn một thẻ Folio: nạp lại đơn theo thẻ (thẻ Trang của thẻ đó) rồi giao dịch. */
  selectCard(card: FolioCardDTO): void {
    if (card.folioKey !== this.selectedKey) this.showCard(card);
  }

  /** Chuyển tới một Folio của đơn theo khoá thẻ (0 = sổ quỹ chung), LUÔN đọc lại bill của nó rồi chạy `then`; màn không biết Folio đó ⇒ false. */
  private showFolio(folioKey: number, then?: () => void): boolean {
    const card = [...(this.overview?.folios ?? []), ...this.knownCards].find((c) => c.folioKey === folioKey);
    if (card) this.showCard(card, then);
    return !!card;
  }

  /** Đặt thẻ đang xem rồi nạp bill của nó; `then` chạy khi bill đã về. */
  private showCard(card: FolioCardDTO, then?: () => void): void {
    this.afterBill = then ?? null;
    this.selectedKey = card.folioKey;
    this.lastCard = card;
    this.billStale = true;
    this.syncRail();
    this.syncBill();
    this.resetSelection();
    this.rowPage = 1;
    this.loadOverview({ resetTab: true, applyList: true });
  }

  /** Phím mũi tên lên / xuống, Home, End trong cột tab Folio: chọn tab kế và đưa tiêu điểm theo. */
  onCardKeys(event: KeyboardEvent): void {
    const at = this.visibleCards.findIndex((c) => c.folioKey === this.selectedKey);
    const next = tabKeyTarget(event.key, Math.max(at, 0), this.visibleCards.length, 'y');
    if (next === null) return;
    const card = this.visibleCards[next];
    this.focusTab(event, card.folioKey);
    this.selectCard(card);
  }

  /** Phím mũi tên trái / phải, Home, End trong hàng tab Trang. */
  onPageKeys(event: KeyboardEvent): void {
    const at = this.t2Tabs.findIndex((x) => x.page === this.page);
    const next = tabKeyTarget(event.key, Math.max(at, 0), this.t2Tabs.length, 'x');
    if (next === null) return;
    const tab = this.t2Tabs[next];
    this.focusTab(event, tab.page);
    this.selectTab(tab);
  }

  /** Đưa tiêu điểm sang tab có khoá `key` của hàng / cột tab đang nhận phím. */
  private focusTab(event: KeyboardEvent, key: number): void {
    event.preventDefault();
    const list = event.currentTarget as HTMLElement;
    queueMicrotask(() => list.querySelector<HTMLElement>(`[role="tab"][data-key="${key}"]`)?.focus());
  }

  /** Chọn một thẻ Trang (bill) rồi nạp lại bảng giao dịch. */
  selectTab(tab: TabVm): void {
    if (tab.page === this.page) return;
    this.page = tab.page;
    this.rowPage = 1;
    this.syncBill();
    this.resetSelection();
    this.loadTransactions();
  }

  /** Áp bộ lọc bảng giao dịch (đổi ô là lọc): kiểm khoảng ngày trên hai ô; hợp lệ ⇒ về trang 1, bỏ chọn dòng rồi nạp lại. */
  applyTxFilter(): void {
    for (const name of ['dateFrom', 'dateTo']) this.form.get(name)!.updateValueAndValidity({ emitEvent: false });
    const raw = this.form.getRawValue();
    if (rangeIssue(toDateParam(raw.dateFrom), toDateParam(raw.dateTo))) {
      this.showRangeError();
      return;
    }
    this.rowPage = 1;
    this.resetSelection();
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
    if (this.pickLocked) return;
    const next = toggleSelected(this.selectedIds, row, on);
    this.selectedIds = next.ids;
    this.selectionNote = next.overLimit ? this.translate.instant('folio.lock.tooMany', { max: FOLIO_MAX_SELECTED }) : null;
    this.syncSelection();
  }

  /** Chọn / bỏ chọn mọi dòng chọn được của trang đang hiện. */
  toggleAll(on: boolean): void {
    if (this.pickLocked) return;
    const next = toggleAllSelected(this.rows, on);
    this.selectedIds = next.ids;
    this.selectionNote = next.overLimit ? this.translate.instant('folio.lock.tooMany', { max: FOLIO_MAX_SELECTED }) : null;
    this.syncSelection();
  }

  /** Bỏ chọn mọi dòng (nút «Bỏ chọn» của dải chọn). */
  clearSelection(): void { this.resetSelection(); }

  // ───────────────────────────── Bảng + luật lọc (nội bộ) ─────────────────────────────

  /** Luật khoảng ngày của bộ lọc (R-08-01-10) trên CẢ HAI ô ngày (luật «cặp» ⇒ lỗi ở cả hai ô); chạy cả lúc dựng form (`this.form` còn chưa gán). */
  private rangeRule(_c: AbstractControl): { [key: string]: unknown } | null {
    const from = toDateParam(this.form?.get('dateFrom')?.value);
    const to = toDateParam(this.form?.get('dateTo')?.value);
    const issue = rangeIssue(from, to);
    return issue ? { range: { messageKey: `folio.err.range.${issue}` } } : null;
  }

  /** Khoảng ngày sai: giữ bảng cũ, lỗi đỏ trên hai ô ngày. «Đến ngày < Từ ngày» ⇒ đánh dấu đã chạm (hiện NGAY); «mới nhập một đầu» ⇒ không ép hiện ở ô chưa chạm (người dùng đang nhập dở). */
  private showRangeError(): void {
    const raw = this.form.getRawValue();
    const reversed = rangeIssue(toDateParam(raw.dateFrom), toDateParam(raw.dateTo)) === 'reversed';
    for (const name of ['dateFrom', 'dateTo']) {
      const control = this.form.get(name)!;
      if (reversed) control.markAsTouched();
      control.updateValueAndValidity({ emitEvent: false });
    }
    this.cdr.markForCheck();
  }

  /** Hàng tổng + nhãn hàng tổng của các dòng vừa về (tham chiếu mới chỉ khi bảng đổi). */
  private syncFooter(rows: readonly FolioTransactionDTO[]): void {
    const sum = txServiceFooter(rows);
    this.tableFooter = { discount: sum.discount, total: sum.total };
    this.footerLabel = { key: 'folio.table.footerService', params: { n: sum.count } };
  }

  /** Bỏ MỌI lựa chọn cùng câu nhắc vượt trần (vòng 4 R4-3: `selectionNote` xoá CÙNG lúc với `selectedIds`). */
  private resetSelection(): void {
    this.selectedIds = [];
    this.selectionNote = null;
    this.syncSelection();
  }

  /** Bật / tắt cờ «bảng đang nạp lại» (R4-3); đổi thật ⇒ dựng lại dải chọn. */
  private setPickLocked(on: boolean): void {
    if (this.pickLocked === on) return;
    this.pickLocked = on;
    this.syncSelection();
  }

  /** Lựa chọn / bảng / Folio vừa đổi: tô dòng + dựng lại các nút của dải chọn MỘT lần (vòng 4 R4-10). */
  private syncSelection(): void {
    this.syncRowTone();
    this.selectionActions = this.buildSelectionActions();
  }

  /** Bản đọc đơn vừa về: dựng chip dư nợ + hàng tổng «Σ theo loại dịch vụ» MỘT lần (vòng 4 R4-10 — thay getter dựng lại mỗi vòng vẽ). */
  private syncOverviewView(): void {
    const c = this.counts;
    const t = (k: string) => this.translate.instant(`folio.list.chip.${k}`);
    this.balanceChips = [
      { key: 'all', id: null, name: '', count: c.zero + c.negative + c.positive },
      { key: 'due', id: 1, name: t('due'), count: c.positive },
      { key: 'credit', id: 2, name: t('credit'), count: c.negative },
      { key: 'even', id: 3, name: t('even'), count: c.zero },
    ];
    this.byTypeFooter = this.groups.reduce((sum, g) => ({ count: sum.count + g.count, total: sum.total + g.total }), { count: 0, total: 0 });
    this.syncRail();
    this.syncBill();
  }

  /** Cột tab Folio theo danh sách đang lọc + Folio đang xem. */
  private syncRail(): void {
    const rail = railCards(this.overview?.folios ?? [], this.card);
    this.visibleCards = rail.cards;
    this.pinnedKey = rail.pinnedKey;
  }

  /** Hàng tab Trang + đường dẫn của bill đang xem. */
  private syncBill(): void {
    const row = billRowOf(this.tabs, this.page);
    this.t2Tabs = row.tabs;
    this.newTab = row.newTab;
    const page = this.page === FOLIO_CANCELLED_PAGE ? this.translate.instant('folio.pageTab.cancelled') : this.translate.instant('folio.ctx.page', { n: this.page });
    this.pathSegs = this.selectedKey === null ? ['—'] : [...folioSegments(this.card, this.selectedKey, (key, params) => this.translate.instant(key, params)), page];
  }

  /** Gán HÀM tô dòng mới theo lựa chọn hiện tại (bảng OnPush chỉ vẽ lại khi đầu vào đổi tham chiếu). */
  private syncRowTone(): void {
    const chosen = new Set(this.selectedIds);
    const cancelled = this.cancelledPage;
    this.rowTone = (row) => (chosen.has(row.id) ? 'primary' : row.page === cancelled ? 'muted' : null);
  }

  /**
   * Cột bảng giao dịch (v2.3 #8; dev 2026-12-25): ☐ · Ngày HT · Dịch vụ (phần dư) · Phòng · SL · Đơn giá · Giảm giá · Phí (%) · Thuế (%) · Tổng · Người ghi (≥ 150 px — R2-5) · 👁 — tổng bề rộng tối thiểu 942 px như trước (vừa cột phải ở 1366).
   * Nhãn cột là «Phí» (chú thích «Phí phục vụ (%)» — tên sẵn có của module) chứ không «Phí DV»: đủ chữ thì bảng tràn 16 px ở 1366 và dễ lẫn với «Tiền DV» ở chân bảng.
   * Danh sách KHÔNG hiện số tiền phí / thuế (xem ở hộp chi tiết của dòng); dòng thanh toán hiện dấu trống «—» ở hai cột phần trăm.
   */
  private buildColumns(): SimpleTableColumn<FolioTransactionDTO>[] {
    const money = (v: unknown) => this.money(typeof v === 'number' ? v : Number(v ?? 0));
    return [
      { key: 'sel', label: 'folio.col.pick', hideLabel: true, width: '44px', align: 'center' },
      { key: 'dateSystem', label: 'folio.col.dateShort', headerTooltip: 'folio.col.dateSystem', width: '84px', format: (v) => folioDate(v as string) },
      { key: 'service', label: 'folio.col.service', width: '132px', fill: true },
      { key: 'roomCode', label: 'folio.col.room', width: '64px', value: (r) => txRoomText(r, this.translate.instant('folio.card.noRoomShort')), format: (v) => (v ? String(v) : '—') },
      { key: 'quantity', label: 'folio.col.quantity', type: 'number', width: '46px', decimals: { min: 0, max: 3 } },
      { key: 'price', label: 'folio.col.unitPrice', type: 'number', width: '92px', format: money },
      { key: 'discount', label: 'folio.col.discount', type: 'number', width: '80px', value: (r) => r.totalDiscount, format: money },
      { key: 'feeRate', label: 'folio.col.feeRate', headerTooltip: 'folio.col.feeRateTip', type: 'number', width: '48px', mutedWhenZero: true, value: (r) => txRate(r, r.serviceRate), format: (_v, r) => txRateText(r, r.serviceRate) },
      { key: 'taxRate', label: 'folio.col.taxRate', headerTooltip: 'folio.col.taxRateTip', type: 'number', width: '54px', mutedWhenZero: true, value: (r) => txRate(r, r.taxRate), format: (_v, r) => txRateText(r, r.taxRate) },
      { key: 'total', label: 'folio.col.total', type: 'number', width: '104px', format: money, footerClass: (v) => (typeof v === 'number' && v < 0 ? 'g-text--strong g-text--success' : 'g-text--strong') },
      { key: 'createdUserName', label: 'folio.col.createdUser', width: '150px', ellipsis: true, format: (v) => (v ? String(v) : '—') },
      { key: 'view', label: 'folio.row.detail', hideLabel: true, width: '44px', align: 'center' },
    ];
  }

  // ───────────────────────────── Mở hộp con ─────────────────────────────

  /** Dữ liệu chung truyền cho hộp con ghi: Folio và trang đang xem điền sẵn; `onChanged` = nạp lại màn (R-08-01-9). */
  private writeData() {
    return {
      reservationId: this.data.reservationId, bookingReference: this.overview?.bookingReference ?? '', folioKey: this.selectedKey, page: this.page,
      modulePrefix: this.modulePrefix, moduleName: this.moduleName, roleKey: this.data.roleKey, onChanged: () => this.afterWrite(), autoMoveToMain: !!this.overview?.autoMoveToMain,
    };
  }

  /** Mở hộp con: tạm dừng làm mới tự động trong lúc hộp mở, nạp lại khi đóng. `extra` = lớp khung thêm (hộp cao). */
  private openChild(component: any, data: any, panelClass: string, ...extra: string[]): void {
    if (this.billPending()) return;   // MỘT chốt cho mọi hộp con mang Folio / trang đang xem (Thêm dịch vụ, đền bù, giảm giá, thu thay, theo phòng, tiền phòng, thông tin khách …)
    this.childOpen++;
    this.dialog.open(component, { data, autoFocus: false, panelClass: [panelClass, ...extra], disableClose: true }).afterClosed().subscribe(() => {
      this.childOpen = Math.max(0, this.childOpen - 1);
      this.cdr.markForCheck();
    });
  }

  /** Sau lệnh ghi: nạp lại đơn + giao dịch (GIỮ nội dung cũ, mờ nhẹ) và báo màn gọi (danh sách đơn). */
  private afterWrite(): void {
    this.data.onChanged?.();
    this.resetSelection();
    this.refresh(true);
  }

  // ── ĐỢT 3 (A-136): mục menu «Ghi khác ▾» mở theo QUYỀN — máy chủ vẫn kiểm lại mọi điều kiện ──
  /** M7 ghi dịch vụ theo số phòng (thao tác con của K13 ⇒ quyền PostService). */
  openServiceByRoom(): void {
    if (!this.hasRole(this.data.roleKey.PostService)) return;
    this.openChild(FolioServiceByRoomFormComponent, this.writeData(), 'dialog-xl');
  }

  /**
   * Nút «Tiền phòng» (nút khoá theo Folio đang xem như các nút ghi khác; nhãn «Hôm nay: n việc» gọi thẳng hàm này vì hộp tính cho cả đơn): nạp mọi khoản tiền phòng còn thiếu của đơn TRƯỚC (nút báo đang chờ) rồi mở hộp với danh sách đã có — hộp không nhảy. Nạp lỗi vẫn mở hộp: hộp dùng chính lỗi đó để hiện lỗi + Thử lại.
   */
  openRoomDue(): void {
    if (!this.hasRole(this.data.roleKey.PostRoomCharge) || this.cancelOpening || this.billPending()) return;
    const turn = this.roleContext.currentDepartment;
    const read = (res: unknown): FolioRoomChargePreviewDTO | null => (this.responseAdapter.mutation(res).ok ? this.responseAdapter.payload<FolioRoomChargePreviewDTO>(res) : null);
    this.cancelOpening = openWhenReady(loadRoomDue(this.service, this.data.reservationId, read), (ready) => {
      this.cancelOpening = null;
      if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, false)) return;
      this.openChild(FolioRoomDueDialogComponent, { ...this.writeData(), ready }, 'dialog-xl');
    }, { onBusy: (busy) => { this.roomOpening = busy; this.cdr.markForCheck(); } });
  }

  /**
   * M21 điều chỉnh sau Check-out / sau đóng ngày (quyền Adjust): mang các giao dịch ĐANG chọn làm gốc. H6 (ui-design.md v2.2): nạp điều kiện mở TRƯỚC (`openWhenReady` —
   * «Ghi khác ▾» quay trong lúc chờ); không thoả (M23) ⇒ CHỈ hộp thông báo, KHÔNG mở hộp toàn màn hình phía sau; thoả ⇒ mở hộp với kết quả đã nạp (hộp không gọi lại);
   * lượt nạp lỗi ⇒ vẫn mở hộp để hộp tự báo lỗi + «Thử lại» như trước.
   */
  openAdjustAfter(): void {
    if (!this.hasRole(this.data.roleKey.Adjust)) return;
    if (this.cancelOpening) return;
    const rows = this.chosenRows;
    const turn = this.roleContext.currentDepartment;
    const source = loadAdjustAfterStart(this.service, this.data.reservationId, (r) => this.responseAdapter.payload<FolioPostContextDTO>(r));
    this.cancelOpening = openWhenReady(source, (ready) => {
      this.cancelOpening = null;
      this.subscriptions.push(ready.subscribe({
        next: (start) => {
          if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, false)) return;
          const head = this.responseAdapter.mutation(start.head).ok ? this.responseAdapter.payload<FolioAdjustResultDTO>(start.head) : null;
          if (head && !head.eligible) {
            this.dialog.open(ConfirmationDialogComponent, {
              data: { title: this.translate.instant('folio.adjustAfter.notEligibleTitle'), message: head.notEligibleMessage ?? '', icon: 'block', variant: 'warn', okLabel: this.translate.instant('folio.close'), hideCancel: true, focusOk: true },
              autoFocus: false, panelClass: ['dialog-sm', 'dialog-confirmation'],
            });
            return;
          }
          this.openChild(FolioAdjustAfterFormComponent, { ...this.writeData(), rows, ready: of(start) }, 'dialog-fullscreen');
        },
        error: () => {
          if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, false)) return;
          this.openChild(FolioAdjustAfterFormComponent, { ...this.writeData(), rows }, 'dialog-fullscreen');
        },
      }));
    }, { wait: ADJUST_AFTER_OPEN_WAIT_MS, onBusy: (busy) => { this.opening = busy; this.cdr.markForCheck(); } });
  }

  /** Mở M2 chi tiết giao dịch (quyền Detail) — nút 👁 của dòng / bấm đúp tên dịch vụ. */
  openDetail(row: FolioTransactionDTO | undefined): void {
    if (!row || !this.hasRole(this.data.roleKey.Detail)) return;
    this.dialog.open(FolioTransactionDetailComponent, { data: { id: row.id, modulePrefix: this.modulePrefix, moduleName: this.moduleName, roleKey: this.data.roleKey }, autoFocus: false, panelClass: ['dialog-xl'] });
  }

  /** Mở M3 thông tin khách của một thẻ Trang (xem cần Index; Lưu cần SavePageInfo). */
  openPageInfo(tab: TabVm | null): void {
    if (!tab || !this.hasRole(this.data.roleKey.Index) || this.selectedKey === null) return;
    this.openChild(FolioPageInfoFormComponent, {
      reservationId: this.data.reservationId, folioKey: this.selectedKey, page: tab.page, folioLabel: this.card?.code ?? '', modulePrefix: this.modulePrefix, moduleName: this.moduleName,
      roleKey: this.data.roleKey, onChanged: () => this.afterWrite(),
    }, 'dialog-lg');
  }

  /**
   * Mở M5 Thêm dịch vụ khi Folio cho ghi. Bấm nút một LOẠI ⇒ hộp ĐÃ CHỌN SẴN loại đó: loại có nhiều dịch vụ ⇒ hai cột `dialog-xl`; loại chỉ MỘT dịch vụ ⇒ một cột `dialog-lg`, dịch vụ chọn sẵn (hộp tự chọn khi nạp xong).
   * Không truyền loại (hoặc loại không còn dịch vụ ghi được) ⇒ hộp ba cột `dialog-2xl` như cũ.
   */
  openPostService(typeId?: number, serviceId?: number): void {
    if (!this.postState(this.data.roleKey.PostService).enabled) return;
    const mode = postBoxModeOf(this.serviceTypes, typeId);
    // Hộp CAO (dev 2026-12-11, dòng 59): neo sát đỉnh hơn để bảng sản phẩm được nhiều dòng. Dịch vụ ghi ở chỗ khác (mờ trong hộp) mở đúng hộp từ đây.
    this.openChild(FolioPostServiceFormComponent, {
      ...this.writeData(), typeId: mode === 'triple' ? undefined : typeId, serviceId, elsewhereRoutes: this.elsewhereRoutes(),
      openElsewhere: (route: string) => this.openElsewhere(route),
    }, postBoxPanelOf(mode), 'pms-dialog-tall');
  }

  /** Nơi ghi khác mà người dùng mở được từ hộp Thêm dịch vụ (đúng quyền của từng hộp). */
  private elsewhereRoutes(): string[] {
    const rk = this.data.roleKey;
    return [['compensation', rk.PostCompensation], ['discount', rk.PostDiscount]].filter(([, role]) => this.hasRole(role)).map(([route]) => route);
  }

  /** Dịch vụ không ghi được ở hộp Thêm dịch vụ: mở đúng hộp (mỗi hộp tự giữ điều kiện mở của nó). */
  private openElsewhere(route: string): void {
    if (route === 'compensation') this.openCompensation();
    else if (route === 'discount') this.openDiscount();
  }

  /** Mở M8 Ghi đền bù khi Folio cho ghi. */
  openCompensation(): void {
    if (!this.postState(this.data.roleKey.PostCompensation).enabled) return;
    this.openChild(FolioCompensationFormComponent, this.writeData(), 'dialog-lg');
  }

  /** Mở M9 Giảm giá toàn đơn khi Folio cho ghi. */
  openDiscount(): void {
    if (!this.postState(this.data.roleKey.PostDiscount).enabled) return;
    this.openChild(FolioDiscountFormComponent, this.writeData(), 'dialog-lg');
  }

  /** Mở M10 hộp thanh toán theo loại (Thanh toán / Đặt cọc / Hoàn tiền / Công nợ đối tác). */
  openPayment(kind: FolioPaymentKind): void {
    if (!this.postState(this.data.roleKey.PostPayment).enabled) return;
    if (this.billPending()) return;   // trước khi xét «Hoàn tiền»: số dư đang hiện còn là của Folio cũ
    if (kind === FOLIO_PAYMENT_KIND.Refund && !this.refundState().enabled) return;
    this.openChild(FolioPaymentFormComponent, { ...this.writeData(), kind, shownBalance: this.currentTab?.balance ?? 0 }, 'dialog-lg');
  }

  /** Mở M10 Thanh toán (`refund`: Hoàn tiền) ở một trang của Folio đang xem (nút của «Hôm nay: n việc»); trang không có hoặc không ghi được ⇒ false, không mở. */
  private payBill(page: number, refund: boolean): boolean {
    const tab = this.tabs.find((x) => x.page === page);
    if (!tab) return false;
    this.selectTab(tab);
    if (!(refund ? this.refundState() : this.postState(this.data.roleKey.PostPayment)).enabled) return false;
    this.openPayment(refund ? FOLIO_PAYMENT_KIND.Refund : FOLIO_PAYMENT_KIND.Payment);
    return true;
  }

  /** Mở M13 Huỷ giao dịch cho các dòng đang chọn. */
  openCancel(): void {
    const rows = this.chosenRows;
    if (!this.cancelState().enabled || rows.length === 0) return;
    this.openChild(FolioCancelFormComponent, { ...this.writeData(), rows }, 'dialog-lg');
  }

  /** Khối «Điều kiện trả phòng» (M24): chỉ Folio phòng-đơn Booked / Checkin và người dùng có quyền «CheckoutCondition». */
  get conditionShown(): boolean { return conditionVisible(this.card, this.hasRole(this.data.roleKey.CheckoutCondition)); }

  /** Nhãn nút mở khối điều kiện = tiêu đề khối (H9): Đã đặt ⇒ «Điều kiện huỷ phòng», Đang ở ⇒ «Điều kiện trả phòng». */
  get conditionLabelKey(): string { return conditionTitleKey(this.card?.roomStatus); }

  /** Kế hoạch chuyển từ các dòng ĐANG HIỆN đã chọn (tự kèm dòng điều chỉnh của gốc; lessons #19). */
  private movePlanNow(): MovePlan { return movePlan(this.chosenRows, this.rows); }

  /** Trạng thái «Chuyển trang» / «Chuyển Folio» (một quyền `MoveTransaction`; khoá khi vượt 200 kèm dòng chọn kèm, khác bill nguồn, còn dòng điều chỉnh lẻ). */
  moveState(): ActionState {
    if (this.pickLocked) return { enabled: false, reasonKey: 'folio.main.txLoading' };
    return moveAction(this.card, this.movePlanNow(), this.hasRole(this.data.roleKey.MoveTransaction));
  }

  /** Phiếu chia được đang chọn: đúng MỘT dòng và là phiếu thu / đặt cọc còn hiệu lực. */
  private get splitRow(): FolioTransactionDTO | null {
    const rows = this.chosenRows;
    return rows.length === 1 && canSplit(rows[0]) ? rows[0] : null;
  }

  /** Trạng thái «Chia cho các phòng» (quyền `MoveTransaction`; khoá khi Folio đã đóng sổ hoặc bảng đang nạp lại). */
  splitState(): ActionState {
    if (this.pickLocked) return { enabled: false, reasonKey: 'folio.main.txLoading' };
    return selectionAction(this.card, 1, this.hasRole(this.data.roleKey.MoveTransaction));
  }

  /** Mở hộp «Chia cho các phòng» cho phiếu đang chọn. */
  openSplit(): void {
    const row = this.splitRow;
    if (!row || !this.splitState().enabled) return;
    this.openChild(FolioSplitFormComponent, { ...this.writeData(), row }, 'dialog-lg');
  }

  /** Nhãn Folio đang xem cho hộp Chuyển: «P.103 · Folio 10» / «Sổ quỹ chung» (cùng cách đặt tên với tab Folio; không «MAIN», không Id trần — dev 2026-12-24, S1b). */
  private cardLabel(): string {
    const c = this.card;
    return c ? this.panelTitle(c) : this.translate.instant('folio.card.main');
  }

  /** Mở M15 (chuyển trang) hoặc M16 (chuyển Folio) cho các dòng đang chọn. */
  openMove(mode: FolioMoveMode): void {
    const plan = this.movePlanNow();
    if (!this.moveState().enabled) return;
    this.openChild(FolioMoveFormComponent, { ...this.writeData(), mode, plan, sourceLabel: this.cardLabel() }, 'dialog-lg');
  }

  /** Mở M11 Thanh toán thay khách bỏ đi (hành động nhạy cảm; Folio mở sổ). */
  openOnBehalf(): void {
    if (!this.postState(this.data.roleKey.PostPaymentOnBehalf).enabled) return;
    this.openChild(FolioOnBehalfFormComponent, this.writeData(), 'dialog-lg');
  }

  /** Mở M12 Thanh toán các bill còn số dư của cả đơn (không cần chọn Folio; quyền riêng). */
  openPayAll(): void {
    if (!this.hasRole(this.data.roleKey.PostPaymentAllBills)) return;
    this.openChild(FolioPayAllFormComponent, this.writeData(), 'dialog-xl');
  }

  /** Mở M20 Phiếu thanh toán Folio: Folio + Trang đang xem chọn sẵn, đổi được (D1c; trước đây để trống — UI-08-07-6); «Thông tin khách» mở lại M3 của bill đang xem. */
  openReceipt(): void {
    if (!this.receiptRoleOk) return;
    this.childOpen++;
    this.dialog.open(FolioReceiptDialogComponent, {
      data: {
        reservationId: this.data.reservationId, bookingReference: this.overview?.bookingReference ?? '', modulePrefix: this.modulePrefix, moduleName: this.moduleName, roleKey: this.data.roleKey,
        // Thẻ Folio đã biết: hộp tự dựng TÊN Folio («P.103 · Folio 10» / «Sổ quỹ chung»), không hiện nhãn «FOLIO 10 - 103» của máy chủ (review 2026-12-24, R4).
        cards: this.receiptCards(),
        // Folio + Trang ĐANG XEM làm lựa chọn sẵn (vẫn đổi được): mở ra là thấy bản xem trước (dev 2026-12-24, D1c).
        folioKey: this.selectedKey, page: this.page,
        openPageInfo: (folioKey: number, page: number, folioLabel: string, onClosed?: () => void) => this.openPageInfoOf(folioKey, page, folioLabel, onClosed),
      },
      autoFocus: false, panelClass: ['dialog-xl'], disableClose: false,
    }).afterClosed().subscribe(() => {
      this.childOpen = Math.max(0, this.childOpen - 1);
      this.cdr.markForCheck();
    });
  }

  /** Các thẻ Folio màn đang biết (hộp «In phiếu», xét đơn còn Folio mở): danh sách phòng của đơn (ngữ cảnh) rồi danh sách đang hiện; trùng khoá lấy thẻ đầu. */
  private receiptCards(): FolioCardDTO[] {
    return [...this.knownCards, ...(this.overview?.folios ?? [])];
  }

  /** Mở M3 cho một bill bất kỳ (dùng từ M20); `onClosed` chạy khi hộp con đóng (M20 nạp lại thân phiếu — thông tin khách có thể vừa đổi). */
  private openPageInfoOf(folioKey: number, page: number, folioLabel: string, onClosed?: () => void): void {
    if (!this.hasRole(this.data.roleKey.Index)) return;
    const ref = this.dialog.open(FolioPageInfoFormComponent, {
      data: { reservationId: this.data.reservationId, folioKey, page, folioLabel, modulePrefix: this.modulePrefix, moduleName: this.moduleName, roleKey: this.data.roleKey, onChanged: () => this.afterWrite() },
      autoFocus: false, panelClass: ['dialog-lg'], disableClose: true,
    });
    if (onClosed) this.subscriptions.push(ref.afterClosed().subscribe(() => onClosed()));
  }

  /** Mở M25 Cấu hình Folio. */
  openSetting(): void {
    if (!this.hasRole(this.data.roleKey.Index)) return;
    this.openChild(FolioSettingFormComponent, { modulePrefix: this.modulePrefix, moduleName: this.moduleName, roleKey: this.data.roleKey, onChanged: () => this.refresh(true) }, 'dialog-md');
  }

  /** M4 «Xoá thông tin khách của đơn» (confirm có ghi chú BẮT BUỘC, dialog-md): lệnh KHÔNG mang RequestId (xoá lặp an toàn — decisions #17); thành công ⇒ toast + nạp lại. */
  clearPageInfo(): void {
    if (!clearInfoAction(this.card, this.hasRole(this.data.roleKey.ClearPageInfo), this.overview?.billsWithInfoCount).enabled) return;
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
