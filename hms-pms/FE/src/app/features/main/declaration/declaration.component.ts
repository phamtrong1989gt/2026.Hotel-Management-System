// declaration.component.ts — MÀN GỘP «Khai báo lưu trú» (decisions #22–#24; bản mẫu dev chốt 2026-12-13): một lưới thay Danh sách khách · Xuất file · Xác nhận và lỗi · Nhắc quá hạn.
// [host] + hàng chip của lõi, ba nút bật / tắt (Quá hạn · Hết hiệu lực · Cần huỷ khai báo — giữ ở tham số URL nên «Xóa bộ lọc» đặt lại được), dòng «N phòng đang ở chưa có hồ sơ»,
// «Hành động (n)» ghi số dòng ĐỦ ĐIỀU KIỆN từng lệnh theo cờ máy chủ, «Xuất tất cả theo bộ lọc (N)» khi chỉ chip Sẵn sàng (decisions #23). Ba lưới phụ là HỘP danh sách.
// Đường cũ (/declaration/export, /process, /overdue, …) chuyển hướng về đây (`declarationRedirectUrl`); `?box=` mở hộp tương ứng.

import { ChangeDetectionStrategy, Component, DestroyRef, Injector, OnInit } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Observable, Subscription, firstValueFrom, tap } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';
import {
  BaseMainModuleComponent, TableColumnConfig,
  bulkBtn, col, colAction, colSelect, colStt, pageBtn, rowBtn, cellText, cellName, cellDate, cellDateTime, cellPill, findText, findDateRange,
} from '@ui/base/base-main-module.component';
import { StatusOption } from '@ui/status-chips';
import type { ContextChange } from '@core/services/role-context.service';
import { appSessionStorage } from '@core/storage/ns-storage';
import { RequestIntent, pendingKey, readCommandOutcome } from '../../shared/request-intent.util';
import { sameHotel } from '../../shared/catalog-edit-stamp.util';
import {
  DECLARATION_GUEST_KIND, DECLARATION_PAGE_SIZE, DECLARATION_PROCESS_MAX, DECLARATION_ROLE_ACTIONS, DECLARATION_STATUS,
  DeclarationExportDialogData, DeclarationExportFilter, DeclarationExportResultData, DeclarationExportResultDTO, DeclarationFilterDefaultsDTO, DeclarationItemDTO, DeclarationOverdueCountsDTO,
  DeclarationProcessAction, DeclarationProcessDialogData, DeclarationProcessResultData, DeclarationProcessResultDTO, DeclarationRefreshResultDTO,
} from './declaration.model';
import { DeclarationService, DeclarationCountRow } from './declaration.service';
import {
  DeclarationBox, buildProcessCommand, exportBlockReason, exportCountParams, exportLabelsOf, failClosedRoleKeys, filterRangeInverted, formatDmy, formatHm, gridFilterOf, isOn, isReadyOnly,
  issueText, mergedRefreshRange, messageText, mustStop, processFingerprint, processSelectionReason, processSummary, refreshRangeFor, takeScreenIntent, timeCell,
} from './declaration.util';
import { DECLARATION_GUEST_KIND_PILL, DECLARATION_STATUS_PILL } from './parts/declaration-pills';
import { DeclarationNoticeComponent } from './parts/declaration-notice.component';
import { DeclarationQuickFiltersComponent, DeclarationQuickKey } from './parts/declaration-quick-filters.component';
import { DeclarationBatchesBoxComponent } from './parts/declaration-batches-box.component';
import { DeclarationPoliceBoxComponent } from './parts/declaration-police-box.component';
import { DeclarationPersonalBoxComponent } from './parts/declaration-personal-box.component';
import { DeclarationDetailComponent } from './detail/declaration-detail.component';
import { DeclarationRefreshResultComponent } from './refresh-result/declaration-refresh-result.component';
import { DeclarationExportConfirmComponent } from './export-confirm/declaration-export-confirm.component';
import { DeclarationExportResultComponent } from './export-result/declaration-export-result.component';
import { DeclarationProcessDialogComponent } from './process-dialog/declaration-process-dialog.component';
import { DeclarationProcessResultComponent } from './process-result/declaration-process-result.component';

/** Quyền của bốn lệnh hàng loạt — thiếu cả bốn thì không vẽ cột chọn. */
const BULK_ACTIONS = ['Export', 'Confirm', 'ReportError', 'Redeclare'] as const;
/** Thứ tự chip Trạng thái: Chưa đủ · Sẵn sàng · Đã xuất · Lỗi · Đã khai báo. */
const STATUS_ORDER = [DECLARATION_STATUS.Incomplete, DECLARATION_STATUS.Ready, DECLARATION_STATUS.Exported, DECLARATION_STATUS.Error, DECLARATION_STATUS.Declared];

@Component({
  selector: 'app-declaration',
  templateUrl: './declaration.component.html',
  styleUrl: './declaration.component.scss',
  imports: [SharedModule, GEmptyStateComponent, DeclarationNoticeComponent, DeclarationQuickFiltersComponent],
  providers: [DeclarationService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class DeclarationComponent extends BaseMainModuleComponent<DeclarationItemDTO, DeclarationService> implements OnInit {
  override moduleName = 'Declaration';                 // = id adm.RoleController (script sso-108)
  override tableColumnSettingKey = 'DeclarationMerged';
  override modulePrefix = 'declaration';
  override pageSizeOptions = [20, 50, 100];

  override columnConfigs: TableColumnConfig[] = [
    colSelect(),
    colStt(),
    col('fullName', { width: '190px', sticky: true, cell: cellName(), find: { ...findText({ placeholder: 'declaration.merged.keywordHint', maxLength: 100 }), param: 'keyword' } }),
    col('roomCode', { width: '80px', sticky: true, sortable: false, codeLength: 4, cell: cellText() }),
    // WIDTH-OK: giữ 130px theo bản mẫu dev chốt 2026-12-13 (cột vừa nhãn dài nhất, không đẩy «Ngày giờ đến» khỏi màn 1366).
    col('status', { width: '130px', cell: cellPill(DECLARATION_STATUS_PILL), find: { type: 'select', items: () => this.statusOptions, isNumber: true, multi: true, param: 'status' } }),
    // Còn thiếu (Chưa đủ) và Lỗi (cổng từ chối) không bao giờ cùng có trên một dòng ⇒ MỘT cột (UI-07-01-4).
    col('issue', { label: 'declaration.merged.issue', width: '190px', sortable: false, cell: cellText() }),
    col('minutesOverdue', { width: '165px', sortable: false, headerTooltip: 'declaration.merged.timeHint', cell: cellText() }),
    col('arrivedAt', { width: '130px', cell: cellDateTime(), find: { ...findDateRange({ compact: true }), param: 'arrivalDate' } }),
    col('identificationCard', { width: '150px', sortable: false, codeLength: 12, cell: cellText() }),
    col('deadline', { width: '140px', sortable: false, hidden: true, cell: cellDateTime() }),
    col('guestKind', { sortable: false, hidden: true, cell: cellPill(DECLARATION_GUEST_KIND_PILL), find: { type: 'select', items: () => this.guestKindOptions, isNumber: true, param: 'guestKind' } }),
    col('nationalityName', { width: '130px', sortable: false, hidden: true, cell: cellText() }),
    col('bookingReference', { width: '140px', sortable: false, hidden: true, codeLength: 14, cell: cellText() }),
    col('lastExportId', { width: '100px', sortable: false, hidden: true, codeLength: 4, cell: cellText() }),
    col('departedOn', { width: '110px', sortable: false, hidden: true, cell: cellDate() }),
    col('identificationTypeName', { width: '160px', sortable: false, hidden: true, cell: cellText() }),
    col('declaredAt', { width: '140px', sortable: false, hidden: true, cell: cellDateTime() }),
    col('note', { width: '200px', sortable: false, hidden: true, cell: cellText() }),
    colAction(),
  ];

  statusOptions: StatusOption[] = [];
  guestKindOptions: StatusOption[] = [];

  defaults: DeclarationFilterDefaultsDTO | null = null;
  counts: DeclarationOverdueCountsDTO | null = null;
  countsError = false;
  /** Đã có kết quả của GetOverdueCounts (kể cả lỗi) — dải «N phòng chưa có hồ sơ» chỉ GIỮ CHỖ tới lúc này (dev 2026-12-24, R7); đổi khách sạn ⇒ về false. */
  countsSettled = false;
  private countsAt = '';

  rangeInvalid = false;
  refreshing = false;
  running = false;
  /** Số hồ sơ «Xuất tất cả» sẽ lấy (0 ⇒ không vẽ nút). */
  exportAllN = 0;
  private exportAllKey = '';            // bộ lọc của số đang hiện — cùng bộ lọc thì giữ số trong lúc đếm lại

  /** Bộ lọc của lượt tải gần nhất (lessons #14 / #19). */
  private loadedFilter: DeclarationExportFilter = gridFilterOf({});
  private dataHotel = this.roleContext.currentDepartment;
  private boxIntent: { box: DeclarationBox | null; view: number } = { box: null, view: 0 };
  private readonly retryIntents = new Map<number, RequestIntent>();
  private defaultsSub?: Subscription;
  private countsSub?: Subscription;
  private exportAllSub?: Subscription;
  private destroyed = false;

  /** Nạp lớp nền, bật hàng chip Trạng thái (đếm bằng Count) và ghi nhận khi màn bị huỷ. */
  constructor(injector: Injector) {
    super(injector, DeclarationService);
    this.initStatusChips({ param: 'status', multi: true, order: STATUS_ORDER }, () => this.statusOptions, (p) => this.service.count(p));
    injector.get(DestroyRef).onDestroy(() => { this.destroyed = true; });
  }

  /** Cỡ trang mặc định của lưới hồ sơ. */
  protected override get defaultPageSize(): number { return DECLARATION_PAGE_SIZE; }

  /** Dựng danh mục lọc, mở lưới, nạp ngày hệ thống + thẻ đếm, mở hộp nếu đường cũ yêu cầu (`?box=`). */
  override ngOnInit() {
    this.statusOptions = STATUS_ORDER.map((id) => ({ id, name: this.translate.instant(`declaration.statuses.${id}`) }));
    this.guestKindOptions = Object.values(DECLARATION_GUEST_KIND).map((id) => ({ id, name: this.translate.instant(`declaration.guestKinds.${id}`) }));
    super.ngOnInit();
    this.headerActions = { ...this.headerActions, action: (this.headerActions['action'] ?? []).map((a) => ({ ...a, click: () => this.reloadWithCounts() })) };
    this.loadDefaults();
    this.loadCounts();
    if (this.boxIntent.box) setTimeout(() => this.openRequestedBox(), 0);
  }

  /** Khoá quyền fail-closed; không có quyền lệnh hàng loạt nào thì bỏ cột chọn. */
  override initGetRoleKey() {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    failClosedRoleKeys(this.roleKey, declared, DECLARATION_ROLE_ACTIONS);
    if (!BULK_ACTIONS.some((a) => this.hasRole(this.roleKey[a]))) this.columnConfigs = this.columnConfigs.filter((c) => c.key !== 'select');
  }

  /** Đọc ý muốn mở màn trên URL (đường cũ chuyển hướng) rồi bỏ khỏi tham số tìm. */
  override initParams() {
    this.boxIntent = takeScreenIntent(this.params as Record<string, unknown>);
  }

  /** Tải lưới; khoảng ngày ngược (chỉ lọt qua URL) thì không gọi máy chủ. */
  override searchPage(): void {
    const p = this.params as Record<string, unknown>;
    this.rangeInvalid = filterRangeInverted(p['arrivalDateFrom'], p['arrivalDateTo']);
    if (this.rangeInvalid) {
      this.isProcess.listDataTable = false;
      this.exportAllSub?.unsubscribe();
      this.dropExportAllCount();
      this.cdr.markForCheck();
      return;
    }
    super.searchPage();
  }

  /** Gọi SearchPaged và chụp bộ lọc của lượt tải để «Xuất tất cả» / «Làm mới» dùng đúng. */
  override searchPageApi(): Observable<any> {
    const p = this.params as Record<string, unknown>;
    const filter = gridFilterOf(p);
    const readyOnly = isReadyOnly(p['status']);
    return super.searchPageApi().pipe(tap({
      next: (res) => {
        this.loadedFilter = filter;
        this.dataHotel = this.roleContext.currentDepartment;
        this.loadExportAllCount(readyOnly && this.responseAdapter.mutation(res).ok, filter);
      },
      error: () => { this.exportAllSub?.unsubscribe(); this.dropExportAllCount(); },
    }));
  }

  /** Đồng bộ tài khoản CÙNG khách sạn không xoá bộ lọc / kết quả / dòng đang chọn (lessons #14); đổi khách sạn ⇒ dựng lại từ đầu. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind !== 'account' || sameHotel(this.dataHotel, this.roleContext.currentDepartment)) return;
    this.dataHotel = this.roleContext.currentDepartment;
    this.defaultsSub?.unsubscribe();
    this.countsSub?.unsubscribe();
    this.exportAllSub?.unsubscribe();
    this.retryIntents.clear();
    this.selection.clear();
    this.dropExportAllCount();
    this.counts = null;
    this.countsSettled = false;
    this.defaults = null;
    this.loadedFilter = gridFilterOf({});
    this.params = this.freshParams();
    this.search();
    this.loadDefaults();
    this.loadCounts();
  }

  // ── Dữ liệu phụ: ngày hệ thống, thẻ đếm, số «Xuất tất cả» ──

  /** Lấy ngày hệ thống và giờ giữ file của khách sạn. */
  private loadDefaults(): void {
    this.defaultsSub?.unsubscribe();
    this.defaultsSub = this.service.filterDefaults().pipe(takeUntilDestroyed(this.injector.get(DestroyRef))).subscribe({
      next: (res) => {
        this.defaults = this.responseAdapter.mutation(res).ok ? this.responseAdapter.payload<DeclarationFilterDefaultsDTO>(res) ?? null : null;
        this.cdr.markForCheck();
      },
      error: () => undefined,
    });
  }

  /** Lấy thẻ đếm quá hạn và số phòng còn thiếu hồ sơ (GET GetOverdueCounts). */
  loadCounts(): void {
    if (!this.hasRole(this.roleKey['Index'])) return;
    this.countsSub?.unsubscribe();
    this.countsError = false;
    this.countsSub = this.service.overdueCounts().pipe(takeUntilDestroyed(this.injector.get(DestroyRef))).subscribe({
      next: (res) => {
        const ok = this.responseAdapter.mutation(res).ok;
        if (ok) {
          this.counts = this.responseAdapter.payload<DeclarationOverdueCountsDTO>(res) ?? null;
          this.countsAt = new Date().toTimeString().slice(0, 5);
        }
        this.countsError = !ok;
        this.countsSettled = true;
        this.cdr.markForCheck();
      },
      error: () => { this.countsError = true; this.countsSettled = true; this.cdr.markForCheck(); },
    });
  }

  /** Đếm số hồ sơ «Xuất tất cả» sẽ xuất (Count + exportableOnly) khi chỉ chip Sẵn sàng; cùng bộ lọc thì giữ số cũ trong lúc đếm lại để nút không chớp. */
  private loadExportAllCount(wanted: boolean, filter: DeclarationExportFilter): void {
    this.exportAllSub?.unsubscribe();
    if (!wanted || !this.hasRole(this.roleKey['Export'])) { this.dropExportAllCount(); return; }
    const params = exportCountParams(filter);
    const key = JSON.stringify(params);
    if (key !== this.exportAllKey) this.dropExportAllCount();
    this.exportAllKey = key;
    this.exportAllSub = this.service.count(params).pipe(takeUntilDestroyed(this.injector.get(DestroyRef))).subscribe({
      next: (res) => {
        const rows = this.responseAdapter.mutation(res).ok ? this.responseAdapter.payload<DeclarationCountRow[]>(res) ?? [] : [];
        this.exportAllN = rows.find((r) => r.status === DECLARATION_STATUS.Ready)?.count ?? 0;
        this.cdr.markForCheck();
      },
      error: () => { this.dropExportAllCount(); this.cdr.markForCheck(); },
    });
  }

  /** Bỏ số «Xuất tất cả» đang hiện (đổi bộ lọc, đổi khách sạn, nạp lỗi). */
  private dropExportAllCount(): void {
    this.exportAllN = 0;
    this.exportAllKey = '';
  }

  /** «Tải lại» của màn: như lõi (về trang 1) và nạp lại số «Quá hạn (n)», số phòng còn thiếu hồ sơ. */
  reloadWithCounts(): void {
    this.search();
    this.loadCounts();
  }

  /** Mục «Tải lại» trong menu ⋮ dùng cùng đường với nút ↻ của bảng. */
  override get basePageActions() {
    return super.basePageActions.map((a) => (a.icon === 'refresh' ? { ...a, click: () => this.reloadWithCounts() } : a));
  }

  /** Tải lại lưới và thẻ đếm sau một lệnh ghi. */
  private reloadAll(): void {
    this.searchPage();
    this.loadCounts();
  }

  // ── Nút bật / tắt, dòng báo, lọc theo lô ──

  /** Nút bật / tắt đang bật (đọc từ tham số lọc). */
  quickOn(key: 'overdueOnly' | 'showObsolete' | 'onlyCheckinReverted'): boolean {
    return isOn((this.params as Record<string, unknown>)[key]);
  }

  /** Bật / tắt một nút lọc nhanh rồi tải lại từ trang 1. */
  toggleQuick(key: DeclarationQuickKey): void {
    const param = key === 'onlyReverted' ? 'onlyCheckinReverted' : key;
    const p = this.params as Record<string, unknown>;
    if (isOn(p[param])) delete p[param];
    else p[param] = true;
    this.search();
    if (this.countsError) this.loadCounts();
  }

  /** Số hồ sơ quá hạn toàn khách sạn; null khi chưa có số. */
  get overdueCount(): number | null {
    return this.counts ? this.counts.overdueVietnam + this.counts.overdueForeign + this.counts.overdueNoGuest : null;
  }

  /** Chữ rê chuột của nút Quá hạn: tách theo loại khách và giờ tính. */
  get overdueTip(): string {
    const c = this.counts;
    if (!c) return this.countsError ? this.translate.instant('declaration.loadError') : '';
    return this.translate.instant('declaration.merged.overdueTip', {
      vn: c.overdueVietnam, foreign: c.overdueForeign, noGuest: c.overdueNoGuest, undetermined: c.undetermined, time: this.countsAt,
    });
  }

  /** Số phòng còn thiếu hồ sơ khai báo (cùng tập với NA-31 của Đóng ngày). */
  get roomsWithoutRecord(): number { return this.counts?.roomsWithoutRecord ?? 0; }

  /** Giữ chỗ cho dải «N phòng chưa có hồ sơ»: chỉ khi người dùng có quyền xem lưới (mới có lượt nạp thẻ đếm) và thẻ đếm chưa về — về rồi thì hiện dải hoặc thu lại một lần, không chiếm chỗ thường trực (R7). */
  get holdWarnSlot(): boolean { return !this.countsSettled && this.hasRole(this.roleKey['Index']); }

  /** Mã lô đang lọc (chọn ở hộp Lô đã xuất). */
  get batchFilterId(): string { return String((this.params as Record<string, unknown>)['exportId'] ?? ''); }

  /** Bỏ lọc theo lô. */
  clearBatch(): void {
    delete (this.params as Record<string, unknown>)['exportId'];
    this.search();
  }

  /** Bỏ mọi bộ lọc đang có rồi lọc theo một điều kiện (xem hồ sơ của một lô · mở việc xác nhận sau khi xuất). */
  private showOnly(extra: Record<string, unknown>): void {
    this.params = { ...this.freshParams(), pageSize: (this.params as Record<string, unknown>)['pageSize'] as number, ...extra };
    this.search();
  }

  // ── Làm mới dữ liệu ──

  /** Khoảng ngày sẽ làm mới hoặc lý do khoá. */
  private get refreshPlan() {
    return mergedRefreshRange(this.loadedFilter.arrivalDateFrom, this.loadedFilter.arrivalDateTo, this.defaults?.systemDate, this.refreshing);
  }

  /** Khoá i18n lý do khoá nút Làm mới, null khi bấm được. */
  get refreshBlock(): string | null {
    const block = this.refreshPlan.block;
    return block ? `declaration.refresh.block.${block}` : null;
  }

  /** Nút «Làm mới dữ liệu» ở đầu trang (POST Refresh). */
  refresh(): void {
    const range = this.refreshPlan.range;
    if (range) this.runRefresh(range);
  }

  /** Nút ở dòng báo phòng chưa có hồ sơ: làm mới từ ngày nhận phòng sớm nhất còn thiếu (tối đa 31 ngày). */
  refreshMissing(): void {
    const range = refreshRangeFor(this.counts?.earliestMissingCheckIn, this.defaults?.systemDate);
    if (range && !this.refreshing) this.runRefresh(range);
  }

  /** Gửi Refresh cho một khoảng ngày rồi mở hộp kết quả. */
  private runRefresh(range: { from: string; to: string }): void {
    if (!this.hasRole(this.roleKey['Index'])) return;
    this.refreshing = true;
    const turn = this.roleContext.currentDepartment;
    this.service.refresh({ arrivalDateFrom: range.from, arrivalDateTo: range.to }).pipe(takeUntilDestroyed(this.injector.get(DestroyRef))).subscribe({
      next: (res) => {
        this.refreshing = false;
        if (turn !== this.roleContext.currentDepartment) return;
        const outcome = this.responseAdapter.mutation(res);
        const result = outcome.ok ? this.responseAdapter.payload<DeclarationRefreshResultDTO>(res) : null;
        if (!result) {
          this.gSnack.error({ title: messageText(outcome.message) || this.translate.instant('declaration.refresh.failed') });
          this.cdr.markForCheck();
          return;
        }
        this.openEditDialogAny(DeclarationRefreshResultComponent, result, 'dialog-md', () => this.reloadAll());
      },
      error: () => { this.refreshing = false; this.cdr.markForCheck(); },
    });
  }

  // ── Xuất file ──

  /** Mở hộp xác nhận xuất: các dòng chọn đủ điều kiện hoặc «Xuất tất cả theo bộ lọc»; xong thì mở hộp kết quả. */
  openExport(selectAll: boolean): void {
    if (!this.hasRole(this.roleKey['Export']) || this.running) return;
    const ids = selectAll ? [] : this.selection.selected.filter((r) => r.canExport).map((r) => r.id);
    if (!selectAll) {
      const reason = exportBlockReason(ids.length, false);
      if (reason) {
        this.gSnack.warn({ title: this.translate.instant(`declaration.export.block.${reason}`, { max: 500 }) });
        return;
      }
    }
    const count = selectAll ? this.exportAllN : ids.length;
    if (count <= 0) return;
    // Họ tên / mã đặt phòng của các dòng ĐANG HIỆN (chọn ⇒ đúng các dòng chọn; xuất tất cả ⇒ cả trang) — chỉ trong bộ nhớ, để hộp Kết quả xuất chỉ ra hồ sơ bị loại bằng chữ đọc được (dev 2026-12-24).
    const labels = exportLabelsOf(selectAll ? this.listData : this.selection.selected);
    const data: DeclarationExportDialogData = { ids, selectAllByFilter: selectAll, count, filter: { ...this.loadedFilter }, retentionHours: this.defaults?.exportFileRetentionHours ?? null };
    this.running = true;
    this.openEditDialogAny(DeclarationExportConfirmComponent, data, 'dialog-md', (result: DeclarationExportResultDTO | null) => {
      this.running = false;
      if (!result) { this.cdr.markForCheck(); return; }
      this.reloadAll();
      this.openEditDialogAny(DeclarationExportResultComponent, { ...result, ...labels } satisfies DeclarationExportResultData, 'dialog-lg', (next: unknown) => {
        if ((next as { openProcess?: boolean } | null)?.openProcess) this.showOnly({ status: String(DECLARATION_STATUS.Exported) });
      });
    });
  }

  // ── Xác nhận · Báo lỗi · Khai báo lại · Thử lại ──

  /** Mở hộp Xác nhận / Báo lỗi / Khai báo lại cho các dòng chọn đủ điều kiện. */
  openProcess(action: Exclude<DeclarationProcessAction, 'retry'>): void {
    if (this.running) return;
    const rows = [...this.selection.selected].filter((r) => (action === 'confirm' ? r.canConfirm : action === 'reportError' ? r.canReportError : r.canRedeclare));
    const reason = processSelectionReason(rows.length);
    if (reason) {
      this.gSnack.warn({ title: this.translate.instant(`declaration.process.select.${reason}`, { max: DECLARATION_PROCESS_MAX }) });
      return;
    }
    const names = this.namesOf(rows);
    const data: DeclarationProcessDialogData = { action, ids: rows.map((r) => r.id) };
    this.running = true;
    this.openEditDialogAny(DeclarationProcessDialogComponent, data, 'dialog-md', (result: DeclarationProcessResultDTO | null) => {
      this.running = false;
      if (result) this.showResult(action, result, names);
      else this.cdr.markForCheck();
    });
  }

  /** Thử lại một hồ sơ Lỗi ngay ở dòng (POST Retry, giữ mã yêu cầu khi mất phản hồi). */
  async retry(row: DeclarationItemDTO): Promise<void> {
    if (this.running || !this.hasRole(this.roleKey['Retry'])) return;
    const intent = this.retryIntentOf(row.id);
    const body = buildProcessCommand('retry', [row.id], null, false, '');
    const { requestId: _unused, ...content } = body;
    const attempt = intent.next(processFingerprint('retry', content));
    const turn = this.roleContext.currentDepartment;
    this.running = true;
    try {
      const res = await firstValueFrom(this.service.process('retry', { ...body, requestId: attempt.requestId }));
      if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, false)) return;
      const outcome = readCommandOutcome(res);
      if (outcome.settled) intent.settle(attempt.requestId);
      else if (outcome.rejected) intent.reject(attempt.requestId);
      const result = outcome.ok ? this.responseAdapter.payload<DeclarationProcessResultDTO>(res) : null;
      if (result) this.showResult('retry', result, this.namesOf([row]));
      else this.gSnack.error({ title: messageText(outcome.message) || this.translate.instant('declaration.process.failed') });
    } catch {
      this.gSnack.error({ title: this.translate.instant('declaration.lostResponse') });
    } finally {
      this.running = false;
      this.cdr.markForCheck();
    }
  }

  /** Báo kết quả lệnh: toast, hoặc hộp từng dòng khi có hồ sơ bị loại; tải lại. */
  private showResult(action: DeclarationProcessAction, result: DeclarationProcessResultDTO, names: Record<number, string>): void {
    const summary = processSummary(result);
    if (result.isDuplicate) this.gSnack.warn({ title: this.translate.instant('declaration.process.duplicate') });
    if (summary.showDialog) {
      const data: DeclarationProcessResultData = { action, result, names };
      this.openEditDialogAny(DeclarationProcessResultComponent, data, 'dialog-lg', () => undefined);
    } else {
      this.gSnack.success({ title: this.translate.instant('declaration.process.done', { n: summary.processed }) });
    }
    this.reloadAll();
  }

  /** Tên khách của các dòng đang xử lý (chỉ giữ trong bộ nhớ cho hộp kết quả). */
  private namesOf(rows: readonly DeclarationItemDTO[]): Record<number, string> {
    const names: Record<number, string> = {};
    for (const r of rows) names[r.id] = r.fullName ?? '';
    return names;
  }

  /** Mã yêu cầu «Thử lại» của từng hồ sơ, giữ theo tài khoản và khách sạn. */
  private retryIntentOf(id: number): RequestIntent {
    let intent = this.retryIntents.get(id);
    if (!intent) {
      intent = new RequestIntent(appSessionStorage, pendingKey('declaration', this.roleContext.accountInfo?.id, this.roleContext.currentDepartment, `retry:${id}`));
      this.retryIntents.set(id, intent);
    }
    return intent;
  }

  // ── Hộp danh sách ──

  /** Mở hộp danh sách mà đường cũ yêu cầu (một lần). */
  private openRequestedBox(): void {
    const { box, view } = this.boxIntent;
    this.boxIntent = { box: null, view: 0 };
    if (this.destroyed) return;
    if (box === 'batches') this.openBatches();
    else if (box === 'police') this.openPolice();
    else if (box === 'personal') this.openPersonal(view);
  }

  /** Hộp «Lô đã xuất»; chọn «Xem hồ sơ trong lô» thì lọc lưới theo lô. */
  openBatches(): void {
    if (!this.hasRole(this.roleKey['Index'])) return;
    this.openEditDialogAny(DeclarationBatchesBoxComponent, null, 'dialog-2xl', (result: unknown) => {
      const exportId = (result as { exportId?: number } | null | undefined)?.exportId;
      if (exportId) this.showOnly({ exportId });
    });
  }

  /** Hộp «Danh sách khách lưu trú giao công an». */
  openPolice(): void {
    if (!this.hasRole(this.roleKey['Index'])) return;
    this.openEditDialogAny(DeclarationPoliceBoxComponent, null, 'dialog-2xl', () => undefined);
  }

  /** Hộp «Dữ liệu cá nhân», mở đúng thẻ được yêu cầu. */
  openPersonal(view: number): void {
    if (!this.hasRole(this.roleKey['Index'])) return;
    this.openEditDialogAny(DeclarationPersonalBoxComponent, null, 'dialog-xl', () => undefined, { view });
  }

  // ── Bảng ──

  readonly runSearch = (): void => this.search();

  /** Tên tham số của ô lọc cột. */
  findKey(col: any): string { return col?.find?.param || this.getParamKey(col); }

  /** Ghi giá trị ô lọc cột vào tham số tìm. */
  setFindValue(col: any, value: unknown): void {
    const p = this.params as Record<string, unknown>;
    p[this.findKey(col)] = value;
  }

  /** Hộp chi tiết hồ sơ (chỉ đọc). */
  openDetail(row: DeclarationItemDTO | null): void {
    if (!row || !this.hasRole(this.roleKey['Detail'])) return;
    this.openEditDialogAny(DeclarationDetailComponent, row, 'dialog-xl', () => undefined);
  }

  /** Chữ ô «Còn thiếu / Lỗi». */
  issueOf(row: DeclarationItemDTO): string { return issueText(row); }

  /** Chữ rê chuột ô «Còn thiếu / Lỗi», kèm nhắc ngày sinh. */
  issueTitle(row: DeclarationItemDTO): string { return [issueText(row), row.birthdayHint].filter(Boolean).join(' · '); }

  /** Chữ, màu và chữ rê chuột của ô «Thời gian». */
  timeOf(row: DeclarationItemDTO): { text: string; late: boolean; muted: boolean; title: string } {
    const cell = timeCell(row);
    if (cell.kind === 'none') return { text: '—', late: false, muted: true, title: '' };
    if (cell.kind === 'undetermined') return { text: this.translate.instant('declaration.overdue.undetermined'), late: false, muted: true, title: '' };
    const late = cell.kind === 'overdue';
    return {
      text: this.translate.instant(late ? 'declaration.overdue.late' : 'declaration.overdue.remaining', { h: cell.hours, m: cell.minutes }),
      late,
      muted: false,
      title: this.translate.instant('declaration.merged.deadlineAt', { at: `${formatDmy(row.deadline)} ${formatHm(row.deadline)}` }),
    };
  }

  /** Nút dòng: Xem; Thử lại khi máy chủ cho. */
  get rowActions() {
    return [
      rowBtn('visibility', (el: DeclarationItemDTO) => this.openDetail(el), {
        label: this.translate.instant('declaration.viewDetail'), tooltip: this.translate.instant('declaration.viewDetail'), role: this.roleKey['Detail'], out: true, readSafe: true,
      }),
      rowBtn('replay', (el: DeclarationItemDTO) => void this.retry(el), {
        label: this.translate.instant('declaration.retry'), tooltip: this.translate.instant('declaration.process.retry'), role: this.roleKey['Retry'], out: true,
        show: (el: DeclarationItemDTO) => el.canRetry,
      }),
    ];
  }

  /** Menu «Hành động»: mỗi lệnh ghi số dòng đủ điều kiện, 0 thì khoá. */
  get bulkActions() {
    const picked = this.selection.selected;
    const n = (test: (r: DeclarationItemDTO) => boolean): number => picked.filter(test).length;
    const exportN = n((r) => r.canExport);
    const confirmN = n((r) => r.canConfirm);
    const reportN = n((r) => r.canReportError);
    const redeclareN = n((r) => r.canRedeclare);
    const t = (key: string, count: number): string => this.translate.instant(key, { n: count });
    return [
      bulkBtn('file_download', t('declaration.merged.exportEligible', exportN), () => this.openExport(false), { role: this.roleKey['Export'], disabled: !exportN || this.running }),
      bulkBtn('verified', t('declaration.process.confirm', confirmN), () => this.openProcess('confirm'), { role: this.roleKey['Confirm'], disabled: !confirmN || this.running }),
      bulkBtn('report', t('declaration.merged.reportErrorN', reportN), () => this.openProcess('reportError'), { role: this.roleKey['ReportError'], disabled: !reportN || this.running }),
      bulkBtn('restart_alt', t('declaration.merged.redeclareN', redeclareN), () => this.openProcess('redeclare'), { role: this.roleKey['Redeclare'], disabled: !redeclareN || this.running }),
    ];
  }

  /** Nút đầu trang: Xuất tất cả, Làm mới, ba hộp danh sách, Lịch sử, nút chuẩn. */
  get pageActions() {
    const block = this.refreshBlock;
    const exportAll = this.exportAllN > 0;
    const t = (key: string, p?: object): string => this.translate.instant(key, p);
    return [
      ...(exportAll ? [pageBtn('select_all', t('declaration.export.all', { n: this.exportAllN }), () => this.openExport(true), { role: this.roleKey['Export'], primary: true, loading: this.running })] : []),
      pageBtn('sync', t('declaration.refresh.button'), () => this.refresh(), {
        role: this.roleKey['Index'], primary: !exportAll, disabled: !!block, loading: this.refreshing, tooltip: block ? t(block) : t('declaration.merged.refreshHint'),
      }),
      pageBtn('inventory_2', t('declaration.tabs.exportBatches'), () => this.openBatches(), { role: this.roleKey['Index'], readSafe: true }),
      pageBtn('local_police', t('declaration.merged.policeList'), () => this.openPolice(), { role: this.roleKey['Index'], readSafe: true }),
      pageBtn('privacy_tip', t('declaration.personal.title'), () => this.openPersonal(0), { role: this.roleKey['Index'], readSafe: true }),
      this.historyPageAction,
      ...this.basePageActions,
      this.baseHelpAction,
    ];
  }
}
