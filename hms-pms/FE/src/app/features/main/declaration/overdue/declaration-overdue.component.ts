// overdue/declaration-overdue.component.ts — M12 «Nhắc khai báo quá hạn» (screens.yaml DeclarationOverdueList, list CHỈ ĐỌC; F-07-04). Route `declaration/overdue` (đích FixLink NA-05 qua M1 `?tab=overdue`).
// Dải bốn thẻ toàn khách sạn (GetOverdueCounts — L6: luôn đủ ô, mặc định «0», giữ số cũ khi tải, lỗi + «Thử lại»): Quá hạn · Việt Nam / Nước ngoài / Chưa có khách · Chưa xác định hạn; bấm ⇒ áp bộ lọc.
// Thẻ «Phòng đang ở chưa có hồ sơ (N)» + «Mở Làm mới dữ liệu» (sang M1 với khoảng ngày từ giờ Check-in sớm nhất, ≤ 31 ngày — UI-07-04-8). Máy chủ không có danh sách các phòng đó ⇒ chỉ số + nút
// (lưới thứ hai của UI-07-04-1 hoãn — GAP, ui-debt.md). Tình trạng hạn là ô lọc của cột Thời gian (mặc định «Quá hạn» bằng initParams — UI-07-04-5). «Tính lúc HH:mm:ss» cạnh nút tải lại (UI-07-04-4).
// Cột Thời gian: «Quá hạn X giờ Y phút» đỏ · «Còn …» xanh · «Chưa xác định hạn» cam (UI-07-04-3). Bấm đúp ⇒ M2. KHÔNG Xuất / Nhập / Lịch sử (UI-07-04-6).

import { ChangeDetectionStrategy, Component, DestroyRef, Injector, OnInit } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Observable, Subscription } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';
import {
  BaseMainModuleComponent, TableColumnConfig,
  col, colStt, colAction, pageBtn, rowBtn, cellText, cellName, cellDateTime, cellPill, findText, findDateRange,
} from '@ui/base/base-main-module.component';
import { StatusOption } from '@ui/status-chips';
import type { ContextChange } from '@core/services/role-context.service';
import {
  DECLARATION_DEADLINE_STATE, DECLARATION_GUEST_KIND, DECLARATION_PAGE_SIZE, DECLARATION_ROLE_ACTIONS,
  DeclarationFilterDefaultsDTO, DeclarationItemDTO, DeclarationOverdueCountsDTO,
} from '../declaration.model';
import { DeclarationService } from '../declaration.service';
import { failClosedRoleKeys, filterRangeInverted, overdueParts, refreshRangeFor } from '../declaration.util';
import { DeclarationTabsComponent } from '../parts/declaration-tabs.component';
import { DECLARATION_GUEST_KIND_PILL, DECLARATION_STATUS_PILL } from '../parts/declaration-pills';
import { DeclarationDetailComponent } from '../detail/declaration-detail.component';

@Component({
  selector: 'app-declaration-overdue',
  templateUrl: './declaration-overdue.component.html',
  imports: [SharedModule, GEmptyStateComponent, DeclarationTabsComponent],
  providers: [DeclarationService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class DeclarationOverdueComponent extends BaseMainModuleComponent<DeclarationItemDTO, DeclarationService> implements OnInit {
  override moduleName = 'Declaration';
  override tableColumnSettingKey = 'DeclarationOverdue';
  override modulePrefix = 'declaration';
  override pageSizeOptions = [20, 50, 100];

  // Cột theo screens.yaml DeclarationOverdueList.columns. Máy chủ sắp sẵn theo Deadline (tính trong bộ nhớ — decisions #14) ⇒ không cột nào sắp được.
  override columnConfigs: TableColumnConfig[] = [
    colStt(),
    col('fullName', { width: '200px', sortable: false, cell: cellName(), find: { ...findText(), param: 'keyword' } }),
    col('guestKind', { sortable: false, cell: cellPill(DECLARATION_GUEST_KIND_PILL), find: { type: 'select', items: () => this.guestKindOptions, isNumber: true, param: 'guestKind' } }),
    col('arrivedAt', { width: '150px', sortable: false, cell: cellDateTime(), find: { ...findDateRange(), param: 'arrivalDate' } }),
    col('roomCode', { width: '90px', sortable: false, codeLength: 6, cell: cellText() }),
    col('bookingReference', { width: '140px', sortable: false, codeLength: 14, cell: cellText() }),
    col('status', { sortable: false, cell: cellPill(DECLARATION_STATUS_PILL) }),
    col('missingLabels', { width: '200px', sortable: false, cell: cellText(undefined, { wrap: true }) }),
    col('deadline', { width: '150px', sortable: false, cell: cellDateTime() }),
    col('minutesOverdue', { width: '160px', sortable: false, cell: cellText(), find: { type: 'select', items: () => this.deadlineOptions, isNumber: true, param: 'deadlineState' } }),
    colAction(),
  ];

  guestKindOptions: StatusOption[] = [];
  deadlineOptions: StatusOption[] = [];
  /** Khoảng ngày lọc ngược (chỉ lọt qua URL — ô khoảng của lõi không cho chọn Từ > Đến) ⇒ không gọi máy chủ; không vẽ chữ lỗi dưới ô lọc (UL34). */
  rangeInvalid = false;
  counts: DeclarationOverdueCountsDTO | null = null;
  countsLoading = false;
  countsError = false;
  /** Giờ của lượt tải gần nhất («Tính lúc HH:mm:ss»). */
  computedAt: Date | null = null;
  private systemDate: string | null = null;
  private countsSub?: Subscription;
  private defaultsSub?: Subscription;

  constructor(injector: Injector) {
    super(injector, DeclarationService);
  }

  /** Cỡ trang mặc định 50 (DeclarationRules.DefaultPageSize; tối đa 100). */
  protected override get defaultPageSize(): number { return DECLARATION_PAGE_SIZE; }

  /** Dựng danh mục tĩnh đã dịch rồi chạy vòng đời lớp nền (và nạp dữ liệu phụ của màn). */
  override ngOnInit() {
    this.guestKindOptions = Object.values(DECLARATION_GUEST_KIND).map((id) => ({ id, name: this.translate.instant(`declaration.guestKinds.${id}`) }));
    this.deadlineOptions = Object.values(DECLARATION_DEADLINE_STATE).map((id) => ({ id, name: this.translate.instant(`declaration.deadlineStates.${id}`) }));
    super.ngOnInit();
    this.loadCounts();
    this.loadDefaults();
  }

  /** FAIL-CLOSED quyền (RD-75). */
  override initGetRoleKey() {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    failClosedRoleKeys(this.roleKey, declared, DECLARATION_ROLE_ACTIONS);
  }

  /** Tình trạng hạn mặc định «Quá hạn» khi URL không mang (UI-07-04-5). */
  override initParams() {
    const p = this.params as Record<string, unknown>;
    if (p['deadlineState'] === undefined || p['deadlineState'] === null || p['deadlineState'] === '') p['deadlineState'] = DECLARATION_DEADLINE_STATE.Overdue;
  }

  /** Khoảng ngày lọc ngược ⇒ không gọi máy chủ (giữ lưới hiện có); còn lại tải như lớp nền. */
  override searchPage(): void {
    const p = this.params as Record<string, unknown>;
    this.rangeInvalid = filterRangeInverted(p['arrivalDateFrom'], p['arrivalDateTo']);
    if (this.rangeInvalid) {
      this.isProcess.listDataTable = false;
      this.cdr.markForCheck();
      return;
    }
    super.searchPage();
  }

  /** GET SearchOverdue. */
  override searchPageApi(): Observable<any> {
    return this.service.searchOverdue(this.convertArrayParamsToString(this.params));
  }

  /** Ghi «Tính lúc» sau mỗi lượt tải. */
  override afterLoadData(): void {
    this.computedAt = new Date();
  }

  /** Đổi VAI TRÒ (lessons #25): nạp lại thẻ đếm, ngày hệ thống và lưới. */
  protected override onContextChanged(change: ContextChange): void {
    this.counts = null;
    this.systemDate = null;
    this.loadCounts();
    this.loadDefaults();
    if (change.kind === 'account') this.search();
  }

  /** Thẻ đếm toàn khách sạn (giữ số cũ khi tải; lỗi ⇒ «Thử lại»). */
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

  /** Ngày hệ thống cho khoảng của «Mở Làm mới dữ liệu». */
  private loadDefaults(): void {
    this.defaultsSub?.unsubscribe();
    this.defaultsSub = this.service.filterDefaults().pipe(takeUntilDestroyed(this.injector.get(DestroyRef))).subscribe({
      next: (res) => {
        const d = this.responseAdapter.mutation(res).ok ? this.responseAdapter.payload<DeclarationFilterDefaultsDTO>(res) : null;
        this.systemDate = d?.systemDate ?? null;
        this.cdr.markForCheck();
      },
      error: () => undefined,
    });
  }

  /** Bấm thẻ: ba thẻ quá hạn ⇒ Quá hạn + loại khách; thẻ cuối ⇒ Chưa xác định hạn (bỏ loại khách). */
  applyCard(deadlineState: number, guestKind: number | null): void {
    const p = this.params as Record<string, unknown>;
    p['deadlineState'] = deadlineState;
    if (guestKind === null) delete p['guestKind'];
    else p['guestKind'] = guestKind;
    this.search();
  }

  /** Khoảng ngày của «Mở Làm mới dữ liệu» (null ⇒ khoá nút). */
  get refreshRange(): { from: string; to: string } | null {
    return refreshRangeFor(this.counts?.earliestMissingCheckIn, this.systemDate);
  }

  /** «Mở Làm mới dữ liệu» ⇒ M1 với khoảng ngày (người dùng bấm Làm mới ở M1). */
  openRefresh(): void {
    const range = this.refreshRange;
    if (!range) return;
    void this.router.navigate(['/manage', this.roleContext.currentRoleCodePath, 'declaration'], { queryParams: { arrivalDateFrom: range.from, arrivalDateTo: range.to } });
  }

  /** Chữ + màu ô Thời gian. */
  timeCell(row: DeclarationItemDTO): { text: string; tone: string } {
    const parts = overdueParts(row.minutesOverdue, row.deadline);
    if (parts.kind === 'undetermined') return { text: this.translate.instant('declaration.overdue.undetermined'), tone: 'g-text--warning' };
    const key = parts.kind === 'overdue' ? 'declaration.overdue.late' : 'declaration.overdue.remaining';
    return { text: this.translate.instant(key, { h: parts.hours, m: parts.minutes }), tone: parts.kind === 'overdue' ? 'g-text--error' : 'g-text--success' };
  }

  readonly runSearch = (): void => this.search();

  /** Tên tham số lọc của một cột ở hàng lọc (`param` của cột — lessons #23). */
  findKey(col: any): string { return col?.find?.param || this.getParamKey(col); }

  /** Ghi giá trị một ô lọc vào `params` (khoảng ngày ngược do `searchPage` chặn). */
  setFindValue(col: any, value: unknown): void {
    const p = this.params as Record<string, unknown>;
    p[this.findKey(col)] = value;
  }

  /** «Tải lại»: lưới + thẻ đếm. */
  reloadAll(): void {
    this.searchPage();
    this.loadCounts();
  }

  /** Nút trang: Mở danh sách khách · Mở xuất file · Tải lại · nút chung · trợ giúp. */
  get pageActions() {
    return [
      pageBtn('badge', this.translate.instant('declaration.openList'), () => this.go([]), { role: this.roleKey['Index'], out: true, readSafe: true }),
      pageBtn('file_download', this.translate.instant('declaration.process.openExport'), () => this.go(['export']), { role: this.roleKey['Index'], out: true, readSafe: true }),
      pageBtn('refresh', '', () => this.reloadAll(), { out: true, readSafe: true, tooltip: this.translate.instant('declaration.reload') }),
      ...this.basePageActions,
      this.baseHelpAction,
    ];
  }

  /** Cột tác vụ: «Xem chi tiết» (M2, quyền Detail). */
  get rowActions() {
    return [
      rowBtn('visibility', (el: DeclarationItemDTO) => this.openDetail(el), {
        label: this.translate.instant('declaration.viewDetail'), tooltip: this.translate.instant('declaration.viewDetail'), role: this.roleKey['Detail'], out: true, readSafe: true,
      }),
    ];
  }

  /** M2 dùng chung — hộp chi tiết chỉ đọc `dialog-xl` (quyền Detail); đóng không tải lại lưới. */
  openDetail(row: DeclarationItemDTO | null): void {
    if (!row || !this.hasRole(this.roleKey['Detail'])) return;
    this.openEditDialogAny(DeclarationDetailComponent, row, 'dialog-xl', () => undefined);
  }

  /** «Xem tất cả chưa khai báo» (rỗng khi lọc Quá hạn). */
  showAll(): void {
    this.applyCard(DECLARATION_DEADLINE_STATE.All, null);
  }

  /** Điều hướng tới một màn của module dưới vai trò đang dùng. */
  private go(path: string[]): void {
    void this.router.navigate(['/manage', this.roleContext.currentRoleCodePath, 'declaration', ...path]);
  }
}
