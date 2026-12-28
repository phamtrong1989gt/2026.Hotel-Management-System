// ledger/operations-report-ledger.component.ts — M1 «Sổ công nợ đang mở» (screens.yaml OperationsLedger, analytics-dashboard chỉ đọc; F-15-05). Route `operations-report/ledger` (từ review UX 2026-12-24 D4a gốc `operations-report`
// là Dashboard — RouterLink của controller OperationsReport, sso-112; cùng controller). Ba thẻ con `g-tabs segmented` (UI-15-05-8): Guest Ledger (mặc định) · Tiền cọc nhận trước · City Ledger — mỗi thẻ GIỮ ô lọc + bộ lọc đã áp riêng trong phiên;
// mở thẻ lần đầu KHÔNG tự chạy. Ô lọc: Tìm kiếm (Guest Ledger, Tiền cọc) · Loại số dư (Guest Ledger) · Đối tác (GetPartners) + Đến ngày (City Ledger; sau D chỉ chú thích — R-15-05-31).
// Bấm Tiền cọc ⇒ M2 (quyền Detail); bấm Công nợ phải thu ⇒ M3 (quyền Detail); nút «Mở Folio» ⇒ màn Folio của MOD-08 (F-08-01; quyền Folio/Index — ẩn khi thiếu, chỉ điều hướng, không ghi).
// Khách sạn = khách sạn của vai trò đang chọn (A-83, decisions #4 — không ô Khách sạn riêng).

import { ChangeDetectionStrategy, Component, Injector, OnInit } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import { Observable, Subscription, of } from 'rxjs';
import type { SimpleTableColumn } from '@ui/simple-table';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { GTabsComponent, GTabDef } from '@ui/tabs/g-tabs.component';
import { roleKeyOf } from '@ui/base/object-history';
import { CtSelectForApiComponent } from '@ui/forms/ct-select-for-api/ct-select-for-api.component';
import { ApiResponseData } from '@core/models/app.model';
import { HoldHeightDirective } from '../../../shared/hold-height.directive';
import { FolioMainComponent } from '../../folio/main/folio-main.component';
import { FOLIO_ROLE_ACTIONS } from '../../folio/folio.model';
import {
  OPERATIONS_REPORT_KIND, OPERATIONS_REPORT_OPTION_PAGE, OperationsReportCityLedgerRowDTO, OperationsReportContextDTO, OperationsReportDepositRowDTO,
  OperationsReportFilter, OperationsReportGuestLedgerRowDTO, OperationsReportKind, OperationsReportOptionDTO,
} from '../operations-report.model';
import { OperationsReportService } from '../operations-report.service';
import { buildQuery, canOpenCityLedger, canOpenDeposit, cityLedgerDetailQuery, defaultFilter, depositDetailQuery, folioKeyOf, mustStop, toChoices } from '../operations-report.util';
import { OperationsReportPageBase } from '../parts/operations-report-page.base';
import { cityLedgerColumns, depositColumns, guestLedgerColumns } from '../parts/operations-report-columns';
import { OperationsReportBackComponent } from '../parts/operations-report-back.component';
import { OperationsReportToolbarComponent } from '../parts/operations-report-toolbar.component';
import { OperationsReportPrintComponent } from '../parts/operations-report-print.component';
import { OperationsReportDepositDetailComponent } from '../deposit-detail/operations-report-deposit-detail.component';
import { OperationsReportCityLedgerDetailComponent } from '../city-ledger-detail/operations-report-city-ledger-detail.component';

/** Một dòng của ba thẻ. */
type LedgerRow = OperationsReportGuestLedgerRowDTO | OperationsReportDepositRowDTO | OperationsReportCityLedgerRowDTO;
/** Trạng thái giữ riêng của một thẻ con (ô lọc + bộ lọc đã áp — UI-15-05-8). */
interface LedgerTabState { filter: OperationsReportFilter; applied: OperationsReportFilter | null; viewed: boolean; }

/** Ba thẻ con theo thứ tự SRS: Guest Ledger · Tiền cọc nhận trước · City Ledger. */
export const LEDGER_TABS: readonly OperationsReportKind[] = [OPERATIONS_REPORT_KIND.GuestLedger, OPERATIONS_REPORT_KIND.Deposit, OPERATIONS_REPORT_KIND.CityLedger];

@Component({
  selector: 'app-operations-report-ledger',
  templateUrl: './operations-report-ledger.component.html',
  imports: [SharedModule, CtSelectForApiComponent, GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent, HoldHeightDirective, GTabsComponent, OperationsReportBackComponent, OperationsReportToolbarComponent, OperationsReportPrintComponent],
  providers: [OperationsReportService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class OperationsReportLedgerComponent extends OperationsReportPageBase<LedgerRow> implements OnInit {
  readonly K = OPERATIONS_REPORT_KIND;

  /** Thẻ con đang xem. */
  ledgerKind: OperationsReportKind = OPERATIONS_REPORT_KIND.GuestLedger;
  /** Ô Loại số dư (0 Tất cả khác 0 · 1 Chỉ dư nợ · 2 Chỉ dư có). */
  balanceOptions: { id: number; name: string }[] = [];
  /** Ô Đối tác (City Ledger): trang đầu làm danh sách ban đầu của `ct-select-for-api`; gõ ≥ 2 ký tự ⇒ tìm ở MÁY CHỦ (GetPartners — review #47 minor 8, không lọc trên 100 mục đầu). */
  partnerOptions: { id: number; name: string }[] = [];
  /** Danh sách ban đầu của ô Đối tác (trước khi gõ). */
  partnerInitial$: Observable<{ id: number; name: string }[]> = of([]);
  /** Tên đối tác đang chọn (hiện khi mục không nằm trong danh sách ban đầu). */
  private partnerName: { id: number; name: string } | null = null;
  partnersFailed = false;

  readonly guestColumns = guestLedgerColumns();
  readonly depositCols = depositColumns();
  readonly cityColumns = cityLedgerColumns();

  private readonly tabStates = new Map<OperationsReportKind, LedgerTabState>();
  private partnerSub?: Subscription;

  /** Mở từ ô «Công nợ đối tác» của Dashboard (`?book=city`) ⇒ đứng sẵn ở thẻ City Ledger; còn lại là Guest Ledger. */
  constructor(injector: Injector) {
    super(injector);
    if (injector.get(ActivatedRoute, null)?.snapshot.queryParamMap.get('book') === 'city') this.ledgerKind = OPERATIONS_REPORT_KIND.CityLedger;
  }

  /** Báo cáo của thẻ con đang xem. */
  get reportKey(): OperationsReportKind { return this.ledgerKind; }

  /** Dựng nhãn ô Loại số dư rồi khởi tạo lớp nền (quyền, nạp ngữ cảnh — KHÔNG tự chạy). */
  override ngOnInit() {
    this.balanceOptions = [0, 1, 2].map((id) => ({ id, name: this.translate.instant(`operations-report.ledger.balanceKinds.${id}`) }));
    super.ngOnInit();
  }

  /** GET của thẻ con đang xem theo bộ lọc đã áp. */
  protected readPage(applied: OperationsReportFilter, pageIndex: number, pageSize: number): Observable<ApiResponseData<unknown>> {
    const q = buildQuery(this.ledgerKind, applied, pageIndex, pageSize);
    if (this.ledgerKind === OPERATIONS_REPORT_KIND.Deposit) return this.service.deposits(q);
    if (this.ledgerKind === OPERATIONS_REPORT_KIND.CityLedger) return this.service.cityLedger(q);
    return this.service.guestLedger(q);
  }

  /** Nạp ô Đối tác sau ngữ cảnh; đặt mặc định cho ba thẻ (đổi khách sạn ⇒ mọi thẻ về mặc định). */
  protected override afterContext(ctx: OperationsReportContextDTO): void {
    for (const k of LEDGER_TABS) if (k !== this.ledgerKind && !this.tabStates.has(k)) this.tabStates.set(k, { filter: defaultFilter(k, ctx), applied: null, viewed: false });
    this.loadPartners();
  }

  /** Đổi khách sạn: bỏ trạng thái mọi thẻ + ô Đối tác cũ. */
  protected override resetOnContext(): void {
    this.tabStates.clear();
    this.partnerSub?.unsubscribe();
    this.partnerOptions = [];
    this.partnerInitial$ = of([]);
    this.partnerName = null;
  }

  /** GET GetPartners trang đầu (≤ 100, sắp Name — R-15-05-35); lỗi ⇒ ô Đối tác chỉ còn «Tất cả». */
  private loadPartners(): void {
    this.partnerSub?.unsubscribe();
    const gen = this.generation;
    const turn = this.turn;
    this.partnerSub = this.service.partners({ pageIndex: 1, pageSize: OPERATIONS_REPORT_OPTION_PAGE }).subscribe({
      next: (res) => {
        if (mustStop(this.destroyed, turn, this.turn, gen, this.generation)) return;
        const outcome = this.responseAdapter.mutation(res);
        const list = outcome.ok ? this.responseAdapter.payload<OperationsReportOptionDTO[]>(res) ?? [] : [];
        this.partnerOptions = toChoices(list, this.translate.instant('operations-report.stopped'));
        this.partnerInitial$ = of(this.partnerOptions);
        this.partnersFailed = !outcome.ok;
        this.cdr.markForCheck();
      },
      error: () => {
        if (mustStop(this.destroyed, turn, this.turn, gen, this.generation)) return;
        this.partnersFailed = true;
        this.cdr.markForCheck();
      },
    });
  }

  /** Đường dẫn tìm đối tác ở máy chủ cho `ct-select-for-api` (gửi `key`). */
  get partnerSearchUrl(): string { return this.service.partnersUrl; }

  /** Tên của đối tác đang chọn ở ô lọc (null khi trống / đã «Đặt lại bộ lọc»). */
  get partnerLabel(): string | null { return this.partnerName && this.partnerName.id === this.filter.partnerId ? this.partnerName.name : null; }

  /** Chọn đối tác ở ô lọc (mục máy chủ trả `{ id, name }`; trống ⇒ mọi đối tác). */
  selectPartner(value: unknown): void {
    const id = value == null || value === '' ? null : Number(value);
    const found = id == null ? null : this.partnerOptions.find((o) => o.id === id);
    this.partnerName = id == null ? null : { id, name: found?.name ?? this.partnerName?.name ?? '' };
    this.setField('partnerId', id != null && Number.isFinite(id) ? id : null);
  }

  /** Thẻ con của `g-tabs segmented`. */
  get ledgerTabs(): GTabDef[] {
    const icons = ['bed', 'savings', 'business'];
    const keys = ['guest', 'deposit', 'city'];
    return LEDGER_TABS.map((_k, i) => ({ id: keys[i], label: this.translate.instant(`operations-report.ledger.tabs.${keys[i]}`), icon: icons[i] }));
  }

  /** Vị trí thẻ con đang sáng. */
  get ledgerIndex(): number { return Math.max(0, LEDGER_TABS.indexOf(this.ledgerKind)); }

  /** Đổi thẻ con: cất ô lọc + bộ lọc đã áp của thẻ cũ, lấy lại của thẻ mới; thẻ mới đã Xem ⇒ đọc lại đúng bộ lọc đã áp của nó; chưa Xem ⇒ trạng thái «bấm Xem». */
  selectLedger(index: number): void {
    const next = LEDGER_TABS[index];
    if (next === undefined || next === this.ledgerKind) return;
    this.tabStates.set(this.ledgerKind, { filter: this.filter, applied: this.applied, viewed: this.viewed });
    const st = this.tabStates.get(next) ?? { filter: defaultFilter(next, this.context), applied: null, viewed: false };
    this.generation++;
    this.ledgerKind = next;
    this.filter = st.filter;
    this.applied = st.applied;
    this.viewed = st.viewed && !!st.applied;
    this.result = null;
    this.failedMessage = '';
    this.limitNote = '';
    this.printData = null;
    this.listData = [];
    this.loadError = false;
    if (this.viewed) this.search();
    else this.isProcess.listDataTable = false;
  }

  /** Cột của thẻ con đang xem. */
  get columns(): SimpleTableColumn<any>[] {
    if (this.ledgerKind === OPERATIONS_REPORT_KIND.Deposit) return this.depositCols;
    if (this.ledgerKind === OPERATIONS_REPORT_KIND.CityLedger) return this.cityColumns;
    return this.guestColumns;
  }

  /** Nhãn hàng Tổng: «N bill» (Guest Ledger) · «N đơn» (Tiền cọc) · «Tổng» (City Ledger). */
  get footerLabel(): string {
    const total = this.result?.total as { billCount?: number; reservationCount?: number } | null | undefined;
    if (this.ledgerKind === OPERATIONS_REPORT_KIND.GuestLedger) return this.translate.instant('operations-report.ledger.totalBills', { n: total?.billCount ?? 0 });
    if (this.ledgerKind === OPERATIONS_REPORT_KIND.Deposit) return this.translate.instant('operations-report.ledger.totalReservations', { n: total?.reservationCount ?? 0 });
    return this.translate.instant('operations-report.total');
  }

  /** Cột mang nhãn hàng Tổng. */
  get footerLabelColumn(): string { return this.ledgerKind === OPERATIONS_REPORT_KIND.CityLedger ? 'partnerName' : 'bookingReference'; }

  /** Hàng Tổng của lần đọc (toàn kết quả — R-15-05-40). */
  get footer(): object | null { return (this.result?.total as object | null | undefined) ?? null; }

  /** Chú thích của máy chủ dưới bảng — thẻ Tiền cọc đã có chú thích ở ĐẦU thẻ (R-15-05-24) nên không lặp. */
  override get notes(): string[] { return this.ledgerKind === OPERATIONS_REPORT_KIND.Deposit ? [] : super.notes; }

  /** Ô Tìm kiếm có ở thẻ con này không (Guest Ledger, Tiền cọc). */
  get hasKeyword(): boolean { return this.ledgerKind !== OPERATIONS_REPORT_KIND.CityLedger; }

  /** Nút «Mở Folio» hiện không: có quyền Folio/Index (module KHÁC — khoá đọc từ danh mục quyền; chưa seed ⇒ ẩn — UI-15-05-12). */
  get folioAllowed(): boolean {
    const key = roleKeyOf(this.roleContext, 'Folio', 'Index');
    return !!key && this.hasRole(key);
  }

  /** «Mở Folio»: màn Folio (hộp toàn màn hình) của ĐÚNG đơn + Folio của dòng; chỉ điều hướng, không ghi (F-08-01). */
  openFolio(row: OperationsReportGuestLedgerRowDTO | OperationsReportDepositRowDTO): void {
    if (!this.folioAllowed || !row?.reservationId) return;
    const roleKey: Record<string, string> = {};
    for (const action of FOLIO_ROLE_ACTIONS) roleKey[action] = roleKeyOf(this.roleContext, 'Folio', action) ?? `__no-role-${action}__`;
    const folioKey = 'folioReservationRoomId' in row ? folioKeyOf(row) : null;
    this.dialog.open(FolioMainComponent, {
      data: { reservationId: row.reservationId, folioKey, modulePrefix: 'folio', moduleName: 'Folio', roleKey }, autoFocus: false, panelClass: ['dialog-fullscreen'],
    });
  }

  /** Số Tiền cọc bấm được (Tiền cọc > 0, có quyền Detail). */
  canOpenDeposit(row: OperationsReportDepositRowDTO): boolean { return this.hasRole(this.roleKey['Detail']) && canOpenDeposit(row); }

  /** M2 «Tiền cọc của [Mã đặt phòng]» (dialog-md, chỉ đọc). */
  openDeposit(row: OperationsReportDepositRowDTO): void {
    const query = this.canOpenDeposit(row) ? depositDetailQuery(row) : null;
    if (!query) return;
    this.openEditDialogAny(OperationsReportDepositDetailComponent, { query, bookingReference: row.bookingReference, deposit: row.deposit }, 'dialog-md', () => undefined, undefined, { disableClose: false });
  }

  /** Số Công nợ phải thu bấm được (dòng đối tác, có quyền Detail). */
  canOpenCity(row: OperationsReportCityLedgerRowDTO): boolean { return this.hasRole(this.roleKey['Detail']) && canOpenCityLedger(row); }

  /** M3 «Công nợ của [Đối tác]» (dialog-lg, phân trang máy chủ) — CÙNG Đến ngày của lần Xem. */
  openCity(row: OperationsReportCityLedgerRowDTO): void {
    if (!this.applied || !this.canOpenCity(row)) return;
    const query = cityLedgerDetailQuery(this.applied, row, 1, this.defaultPageSize);
    if (!query) return;
    this.openEditDialogAny(OperationsReportCityLedgerDetailComponent, { query, partnerName: row.partnerName, asOf: this.dmy(this.applied.asOfDate ?? this.systemDate) }, 'dialog-lg', () => undefined, undefined, { disableClose: false });
  }
}
