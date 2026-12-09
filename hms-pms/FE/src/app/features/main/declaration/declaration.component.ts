// declaration.component.ts — M1 «Danh sách khách cần khai báo» (screens.yaml DeclarationList, list; F-07-01). Route `declaration` = RouterLink của controller Declaration (sso-108).
// Đầu trang: hàng tab chung của module; nút «Làm mới dữ liệu» (quyền Index — decisions #8; khoá khi khách sạn chưa có ngày hệ thống / khoảng trống / > 31 ngày / đang chạy, tooltip nêu lý do)
// và «Xuất file khai báo» (sang M4 mang bộ lọc). Dải ba thẻ quá hạn toàn khách sạn (GetOverdueCounts, không theo bộ lọc — R-07-04-15) bấm ⇒ M12 đã lọc.
// Hàng chip Trạng thái (Count) + hai nút lọc nhanh «Hồ sơ hết hiệu lực» (ShowObsolete) · «Cần huỷ khai báo» (OnlyCheckinReverted). Tìm ở TIÊU ĐỀ CỘT: Họ tên (Keyword) · Ngày giờ đến
// (khoảng — mặc định ngày hệ thống, UI-07-01-2) · Loại khách · Trạng thái. Bấm đúp / «Xem chi tiết» ⇒ M2 (quyền Detail). KHÔNG Xuất / Nhập Excel / Xoá (UI-07-01-8).
// FixLink của kiểm đóng ngày: `/main/declaration?arrivalDateFrom=…&arrivalDateTo=…` (NA-31) đọc thẳng từ URL; `?tab=overdue` (NA-05) ⇒ chuyển sang M12.

import { ChangeDetectionStrategy, Component, DestroyRef, Injector, OnInit } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Observable, Subscription, tap } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';
import {
  BaseMainModuleComponent, TableColumnConfig,
  col, colStt, colAction, pageBtn, rowBtn, cellText, cellName, cellDate, cellDateTime, cellPill, findText, findDateRange,
} from '@ui/base/base-main-module.component';
import { StatusOption } from '@ui/status-chips';
import type { ContextChange } from '@core/services/role-context.service';
import {
  DECLARATION_DEADLINE_STATE, DECLARATION_GUEST_KIND, DECLARATION_PAGE_SIZE, DECLARATION_ROLE_ACTIONS, DECLARATION_STATUS,
  DeclarationFilterDefaultsDTO, DeclarationItemDTO, DeclarationOverdueCountsDTO, DeclarationRefreshResultDTO,
} from './declaration.model';
import { DeclarationService } from './declaration.service';
import { failClosedRoleKeys, filterRangeInverted, messageText, refreshBlockReason, toDateOnly } from './declaration.util';
import { DeclarationTabsComponent } from './parts/declaration-tabs.component';
import { DECLARATION_GUEST_KIND_PILL, DECLARATION_STATUS_PILL } from './parts/declaration-pills';
import { DeclarationDetailComponent } from './detail/declaration-detail.component';
import { DeclarationRefreshResultComponent } from './refresh-result/declaration-refresh-result.component';

@Component({
  selector: 'app-declaration',
  templateUrl: './declaration.component.html',
  imports: [SharedModule, GEmptyStateComponent, DeclarationTabsComponent],
  providers: [DeclarationService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class DeclarationComponent extends BaseMainModuleComponent<DeclarationItemDTO, DeclarationService> implements OnInit {
  override moduleName = 'Declaration';                 // = id adm.RoleController (script sso-108)
  override tableColumnSettingKey = 'Declaration';
  override modulePrefix = 'declaration';

  // Cột theo screens.yaml DeclarationList.columns. Máy chủ chỉ sắp ArrivedAt · FullName · Status · Id (DeclarationService._sortableFields) ⇒ cột khác `sortable: false`.
  // `param` BẮT BUỘC ở ô lọc khác khoá cột (lessons #23): Họ tên ⇒ keyword; Ngày giờ đến ⇒ arrivalDateFrom / arrivalDateTo; Loại khách ⇒ guestKind.
  override columnConfigs: TableColumnConfig[] = [
    colStt(),
    col('fullName', { width: '200px', cell: cellName(), find: { ...findText(), param: 'keyword' } }),
    col('nationalityName', { width: '130px', sortable: false, cell: cellText() }),
    col('guestKind', { sortable: false, cell: cellPill(DECLARATION_GUEST_KIND_PILL), find: { type: 'select', items: () => this.guestKindOptions, isNumber: true, param: 'guestKind' } }),
    col('identificationTypeName', { width: '160px', sortable: false, cell: cellText() }),
    col('identificationCard', { width: '150px', sortable: false, codeLength: 14, cell: cellText() }),
    col('arrivedAt', { width: '150px', cell: cellDateTime(), find: { ...findDateRange(), param: 'arrivalDate' } }),
    col('departedOn', { width: '110px', sortable: false, cell: cellDate() }),
    col('roomCode', { width: '90px', sortable: false, codeLength: 6, cell: cellText() }),
    col('bookingReference', { width: '140px', sortable: false, codeLength: 14, cell: cellText() }),
    col('status', { cell: cellPill(DECLARATION_STATUS_PILL), find: { type: 'select', items: () => this.statusOptions, isNumber: true, multi: true, param: 'status' } }),
    col('missingLabels', { width: '200px', sortable: false, cell: cellText(undefined, { wrap: true }) }),
    col('deadline', { width: '150px', sortable: false, cell: cellDateTime() }),
    col('lastExportedAt', { width: '150px', hidden: true, sortable: false, cell: cellDateTime() }),
    col('note', { width: '200px', hidden: true, sortable: false, cell: cellText(undefined, { wrap: true }) }),
    colAction(),
  ];

  /** Phân trang 20 · 50 · 100 (F-07-01 M1). */
  override pageSizeOptions = [20, 50, 100];

  /** Danh mục tĩnh (chip + ô lọc). */
  statusOptions: StatusOption[] = [];
  guestKindOptions: StatusOption[] = [];

  /** Giá trị mặc định (ngày hệ thống, giờ giữ file…) — null khi chưa nạp / lỗi. */
  defaults: DeclarationFilterDefaultsDTO | null = null;
  /** Thẻ đếm quá hạn (giữ số cũ khi tải lại; lỗi ⇒ giữ ô + «Thử lại»). */
  counts: DeclarationOverdueCountsDTO | null = null;
  countsLoading = false;
  countsError = false;

  /** Khoảng ngày lọc ngược (Từ > Đến — chỉ lọt qua URL, ô khoảng của lõi không cho chọn): KHÔNG gọi máy chủ. Không vẽ chữ lỗi dưới ô lọc (kinds/list.md «Lỗi của ô lọc», UL34). */
  rangeInvalid = false;
  /** Đang chạy Làm mới. */
  refreshing = false;

  /** Khoảng ngày đến của LƯỢT TẢI gần nhất (lessons #14 — Làm mới dùng khoảng đã tải, không dùng ô lọc chưa bấm tìm). */
  private loadedFrom: string | null = null;
  private loadedTo: string | null = null;
  /** URL không mang khoảng ngày ⇒ điền ngày hệ thống khi nạp xong mặc định. */
  private needDefaultRange = false;
  private defaultsTried = false;
  private defaultsSub?: Subscription;
  private countsSub?: Subscription;

  /** Gắn service vào lớp nền rồi bật hàng chip Trạng thái (đếm qua GET Count, chọn nhiều). */
  constructor(injector: Injector) {
    super(injector, DeclarationService);
    this.initStatusChips({ param: 'status', multi: true }, () => this.statusOptions, (p) => this.service.count(p));
  }

  /** Cỡ trang mặc định 50 (R-07-01-40). */
  protected override get defaultPageSize(): number { return DECLARATION_PAGE_SIZE; }

  /** Dựng danh mục tĩnh đã dịch, chạy vòng đời lớp nền, nạp thẻ đếm. `?tab=overdue` (FixLink NA-05) ⇒ sang M12. */
  override ngOnInit() {
    this.statusOptions = Object.values(DECLARATION_STATUS).map((id) => ({ id, name: this.translate.instant(`declaration.statuses.${id}`) }));
    this.guestKindOptions = Object.values(DECLARATION_GUEST_KIND).map((id) => ({ id, name: this.translate.instant(`declaration.guestKinds.${id}`) }));
    if (new URLSearchParams(location.search).get('tab') === 'overdue') {
      void this.router.navigate(['/manage', this.roleContext.currentRoleCodePath, 'declaration', 'overdue'], { queryParams: { deadlineState: DECLARATION_DEADLINE_STATE.Overdue } });
      return;
    }
    super.ngOnInit();
    this.loadCounts();
  }

  /** FAIL-CLOSED quyền (RD-75). */
  override initGetRoleKey() {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    failClosedRoleKeys(this.roleKey, declared, DECLARATION_ROLE_ACTIONS);
  }

  /** Sau khi đọc URL: bỏ khoá `tab`; chưa có khoảng ngày ⇒ chờ ngày hệ thống để điền mặc định (UI-07-01-2). */
  override initParams() {
    const p = this.params as Record<string, unknown>;
    delete p['tab'];
    this.needDefaultRange = !p['arrivalDateFrom'] && !p['arrivalDateTo'];
  }

  /** Đường tải DUY NHẤT: lần đầu nạp mặc định (ngày hệ thống) trước; khoảng ngày ngược ⇒ không gọi máy chủ. */
  override searchPage(): void {
    if (!this.defaultsTried) {
      this.loadDefaults(() => super.searchPage());
      return;
    }
    const p = this.params as Record<string, unknown>;
    this.rangeInvalid = filterRangeInverted(p['arrivalDateFrom'], p['arrivalDateTo']);
    if (this.rangeInvalid) {
      this.isProcess.listDataTable = false;
      this.cdr.markForCheck();
      return;
    }
    super.searchPage();
  }

  /** Ghi lại khoảng ngày của lượt tải này (Làm mới dùng đúng khoảng đang hiện). */
  override searchPageApi(): Observable<any> {
    const p = this.params as Record<string, unknown>;
    const from = toDateOnly(p['arrivalDateFrom']);
    const to = toDateOnly(p['arrivalDateTo']);
    return super.searchPageApi().pipe(tap(() => { this.loadedFrom = from; this.loadedTo = to; }));
  }

  /** Đổi VAI TRÒ (khách sạn khác — lessons #25): bỏ khoảng ngày, nạp lại mặc định, thẻ đếm và lưới. */
  protected override onContextChanged(change: ContextChange): void {
    this.defaultsSub?.unsubscribe();
    this.countsSub?.unsubscribe();
    this.counts = null;
    if (change.kind === 'account') {
      const p = this.params as Record<string, unknown>;
      delete p['arrivalDateFrom'];
      delete p['arrivalDateTo'];
      this.defaults = null;
      this.defaultsTried = false;
      this.needDefaultRange = true;
      this.loadedFrom = this.loadedTo = null;
      this.search();
    }
    this.loadCounts();
  }

  /** Nạp GetFilterDefaults một lần mỗi vai trò rồi chạy `then` (lỗi vẫn chạy — nút Làm mới khoá vì chưa có ngày hệ thống). */
  private loadDefaults(then: () => void): void {
    this.defaultsSub?.unsubscribe();
    const turn = this.roleContext.currentDepartment;
    this.defaultsSub = this.service.filterDefaults().pipe(takeUntilDestroyed(this.injector.get(DestroyRef))).subscribe({
      next: (res) => {
        if (turn !== this.roleContext.currentDepartment) return;
        this.defaults = this.responseAdapter.mutation(res).ok ? this.responseAdapter.payload<DeclarationFilterDefaultsDTO>(res) ?? null : null;
        this.applyDefaultRange();
        this.defaultsTried = true;
        then();
      },
      error: () => { this.defaultsTried = true; then(); },
    });
  }

  /** Điền khoảng ngày đến = ngày hệ thống khi URL không mang (chỉ một lần). */
  private applyDefaultRange(): void {
    const day = toDateOnly(this.defaults?.systemDate);
    if (!this.needDefaultRange || !day) return;
    const p = this.params as Record<string, unknown>;
    p['arrivalDateFrom'] = day;
    p['arrivalDateTo'] = day;
    this.needDefaultRange = false;
  }

  /** Nạp thẻ đếm quá hạn (giữ số cũ khi đang tải; lỗi ⇒ cờ lỗi + «Thử lại»). Thiếu quyền Index thì không gọi. */
  loadCounts(): void {
    if (!this.hasRole(this.roleKey['Index'])) return;
    this.countsSub?.unsubscribe();
    this.countsLoading = true;
    this.countsError = false;
    this.countsSub = this.service.overdueCounts().pipe(takeUntilDestroyed(this.injector.get(DestroyRef))).subscribe({
      next: (res) => {
        const ok = this.responseAdapter.mutation(res).ok;
        if (ok) this.counts = this.responseAdapter.payload<DeclarationOverdueCountsDTO>(res) ?? null;
        this.countsError = !ok;
        this.countsLoading = false;
        this.cdr.markForCheck();
      },
      error: () => { this.countsError = true; this.countsLoading = false; this.cdr.markForCheck(); },
    });
  }

  /** Bấm thẻ quá hạn ⇒ M12 lọc Quá hạn + loại khách tương ứng. */
  openOverdue(guestKind: number): void {
    void this.router.navigate(['/manage', this.roleContext.currentRoleCodePath, 'declaration', 'overdue'], { queryParams: { deadlineState: DECLARATION_DEADLINE_STATE.Overdue, guestKind } });
  }

  /** Lý do khoá nút Làm mới (khoá i18n) hoặc null. */
  get refreshBlock(): string | null {
    const reason = refreshBlockReason(this.loadedFrom, this.loadedTo, this.defaults?.systemDate, this.refreshing);
    return reason ? `declaration.refresh.block.${reason}` : null;
  }

  /** Bật / tắt một nút lọc nhanh (ShowObsolete / OnlyCheckinReverted) rồi tìm lại. */
  toggleQuick(key: 'showObsolete' | 'onlyCheckinReverted'): void {
    const p = this.params as Record<string, unknown>;
    if (p[key] === true || p[key] === 'true') delete p[key];
    else p[key] = true;
    this.search();
  }

  /** Nút lọc nhanh đang bật. */
  quickOn(key: 'showObsolete' | 'onlyCheckinReverted'): boolean {
    const v = (this.params as Record<string, unknown>)[key];
    return v === true || v === 'true';
  }

  /** Ô lọc đóng danh sách / Enter ⇒ tìm. */
  readonly runSearch = (): void => this.search();

  /** Tên tham số lọc của một cột ở hàng lọc. */
  findKey(col: any): string { return col?.find?.param || this.getParamKey(col); }

  /** Ghi giá trị một ô lọc (khoảng ngày ngược do `searchPage` chặn). */
  setFindValue(col: any, value: unknown): void {
    const p = this.params as Record<string, unknown>;
    p[this.findKey(col)] = value;
  }

  /** Nút trang: Làm mới dữ liệu (Index) · Xuất file khai báo (Export, sang M4) · nút chung · trợ giúp (UI-07-01-7). */
  get pageActions() {
    const block = this.refreshBlock;
    return [
      pageBtn('sync', this.translate.instant('declaration.refresh.button'), () => this.refresh(), {
        role: this.roleKey['Index'], out: true, disabled: !!block, loading: this.refreshing, tooltip: block ? this.translate.instant(block) : '',
      }),
      pageBtn('file_download', this.translate.instant('declaration.export.open'), () => this.openExport(), { role: this.roleKey['Export'], primary: true, out: true, readSafe: true }),
      this.historyPageAction,
      ...this.basePageActions,
      this.baseHelpAction,
    ];
  }

  /** Cột tác vụ: «Xem chi tiết» (Detail) + ⋮ «Lịch sử» (nhật ký lõi). */
  get rowActions() {
    return [
      rowBtn('visibility', (el: DeclarationItemDTO) => this.openDetail(el), {
        label: this.translate.instant('declaration.viewDetail'), tooltip: this.translate.instant('declaration.viewDetail'), role: this.roleKey['Detail'], out: true, readSafe: true,
      }),
      this.historyRowAction,
    ];
  }

  /** M2 — hộp chi tiết chỉ đọc (dialog-xl); đóng KHÔNG tải lại lưới. */
  openDetail(row: DeclarationItemDTO | null): void {
    if (!row || !this.hasRole(this.roleKey['Detail'])) return;
    this.openEditDialogAny(DeclarationDetailComponent, row, 'dialog-xl', () => undefined);
  }

  /** «Xuất file khai báo» ⇒ M4 mang bộ lọc của lượt tải (ngày đến, loại khách, từ khoá). */
  openExport(): void {
    const p = this.params as Record<string, unknown>;
    const queryParams: Record<string, unknown> = {};
    for (const k of ['arrivalDateFrom', 'arrivalDateTo', 'guestKind', 'keyword']) if (p[k] !== undefined && p[k] !== null && p[k] !== '') queryParams[k] = p[k];
    void this.router.navigate(['/manage', this.roleContext.currentRoleCodePath, 'declaration', 'export'], { queryParams });
  }

  /** K44 «Làm mới dữ liệu» (R-07-01-37): khoảng ngày của lượt tải; xong ⇒ M3 bốn số rồi nạp lại lưới + thẻ đếm. Từ chối ⇒ toast đúng câu máy chủ. */
  refresh(): void {
    if (this.refreshBlock || !this.hasRole(this.roleKey['Index'])) return;
    this.refreshing = true;
    const turn = this.roleContext.currentDepartment;
    this.service.refresh({ arrivalDateFrom: this.loadedFrom, arrivalDateTo: this.loadedTo }).pipe(takeUntilDestroyed(this.injector.get(DestroyRef))).subscribe({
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
        this.openEditDialogAny(DeclarationRefreshResultComponent, result, 'dialog-md', () => { this.searchPage(); this.loadCounts(); });
      },
      error: () => { this.refreshing = false; this.cdr.markForCheck(); },
    });
  }
}
