// parts/declaration-personal-box.component.ts — HỘP «Dữ liệu cá nhân» (dialog-xl; danh sách trong hộp, fe-patterns §B17): ba chip Đã dọn / Chờ dọn / Hết hạn lưu thay ba màn con; cột theo từng thẻ
// (F-07-06); chỉ đọc — không nút dòng, không Xuất, KHÔNG họ tên / số giấy tờ. Thẻ Đã dọn lọc theo mã khách và khoảng ngày dọn (lọc ở cột).

import { ChangeDetectionStrategy, Component, DestroyRef, Injector, Inject, OnInit } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { Observable, Subscription, forkJoin } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';
import { BaseMainModuleComponent, TableColumnConfig, col, colStt, cellDate, cellDateTime, cellPill, cellText, findDateRange, findNumber } from '@ui/base/base-main-module.component';
import type { StatusChip } from '@ui/status-chips/status-chips.state';
import type { ContextChange } from '@core/services/role-context.service';
import { sameHotel } from '../../../shared/catalog-edit-stamp.util';
import { DECLARATION_PERSONAL_VIEW, DECLARATION_ROLE_ACTIONS, DeclarationPersonalDataItemDTO } from '../declaration.model';
import { DeclarationService } from '../declaration.service';
import { failClosedRoleKeys, filterRangeInverted } from '../declaration.util';
import { DECLARATION_STATUS_PILL } from './declaration-pills';

const PERSONAL_PAGE_SIZE = 10;
const VIEWS = [DECLARATION_PERSONAL_VIEW.Cleared, DECLARATION_PERSONAL_VIEW.PendingErasure, DECLARATION_PERSONAL_VIEW.RetentionExpired] as const;
const VIEW_LABELS = ['declaration.tabs.personalCleared', 'declaration.tabs.personalPending', 'declaration.tabs.personalExpired'];

/** Ba cột đầu chung của ba thẻ (không họ tên, không số giấy tờ). */
function leadColumns(withFind: boolean): TableColumnConfig[] {
  return [
    colStt(),
    col('id', { label: 'declaration.personal.id', width: '100px', sortable: false, codeLength: 8, cell: cellText() }),
    col('customerId', { label: 'declaration.personal.customerId', width: '110px', sortable: false, codeLength: 8, cell: cellText(), ...(withFind ? { find: { ...findNumber(), param: 'customerId' } } : {}) }),
  ];
}

/** Cột theo từng thẻ Đã dọn / Chờ dọn / Hết hạn lưu (F-07-06). */
export function personalColumns(view: number): TableColumnConfig[] {
  const status = col('status', { label: 'declaration.status', sortable: false, cell: cellPill(DECLARATION_STATUS_PILL) });
  const arrived = col('arrivedAt', { label: 'declaration.arrivedAt', width: '150px', sortable: false, cell: cellDateTime() });
  if (view === DECLARATION_PERSONAL_VIEW.PendingErasure) {
    return [...leadColumns(false), arrived, status,
      col('erasureRequestedAt', { label: 'declaration.personal.erasureRequestedAt', width: '170px', sortable: false, cell: cellDateTime() }),
      col('retentionDueDate', { label: 'declaration.personal.retentionDueDate', width: '140px', sortable: false, cell: cellDate() })];
  }
  if (view === DECLARATION_PERSONAL_VIEW.RetentionExpired) {
    return [...leadColumns(false), arrived, status,
      col('retentionDueDate', { label: 'declaration.personal.retentionDueDate', width: '140px', sortable: false, cell: cellDate() }),
      col('yearsStored', { label: 'declaration.personal.yearsStored', width: '120px', sortable: false, align: 'right', cell: cellText() })];
  }
  return [...leadColumns(true), arrived,
    col('bookingReference', { label: 'declaration.bookingReference', width: '140px', sortable: false, codeLength: 14, cell: cellText() }),
    status,
    col('personalDataClearedAt', { label: 'declaration.personal.clearedAt', width: '170px', sortable: false, cell: cellDateTime(), find: { ...findDateRange({ compact: true }), param: 'date' } })];
}

@Component({
  selector: 'app-dcs-personal-box',
  standalone: true,
  imports: [SharedModule, GEmptyStateComponent],
  providers: [DeclarationService],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './declaration-personal-box.component.html',
})
export class DeclarationPersonalBoxComponent extends BaseMainModuleComponent<DeclarationPersonalDataItemDTO, DeclarationService> implements OnInit {
  override moduleName = 'Declaration';
  override modulePrefix = 'declaration';
  override isChangeUrl = false;                 // hộp không đọc / ghi URL của trang đứng sau
  override isPathToParrams = false;
  override isAutoHeightTable = false;
  override heightTable = 360;
  override pageSizeOptions = [10, 20, 50];

  view: number = DECLARATION_PERSONAL_VIEW.Cleared;
  chips: StatusChip[] = [];
  private readonly openedHotel = this.roleContext.currentDepartment;
  private countsSub?: Subscription;

  readonly isChipActive = (chip: StatusChip): boolean => chip.id === this.view;
  readonly runSearch = (): void => this.search();

  /** Mở đúng thẻ được yêu cầu. */
  constructor(
    injector: Injector,
    private readonly dialogRef: MatDialogRef<DeclarationPersonalBoxComponent>,
    @Inject(MAT_DIALOG_DATA) public data: { roleKey: any; modulePrefix: string; moduleName?: string; view?: number },
  ) {
    super(injector, DeclarationService);
    this.view = data.view === 1 || data.view === 2 ? data.view : DECLARATION_PERSONAL_VIEW.Cleared;
    this.tableColumnSettingKey = `DeclarationPersonal${this.view}`;
    this.columnConfigs = personalColumns(this.view);
  }

  /** Cỡ trang của hộp. */
  protected override get defaultPageSize(): number { return PERSONAL_PAGE_SIZE; }

  /** Dựng ba chip, mở lưới và đếm ba thẻ. */
  override ngOnInit() {
    this.buildChips([null, null, null]);
    super.ngOnInit();
    this.loadCounts();
  }

  /** Khoá quyền fail-closed. */
  override initGetRoleKey() {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    failClosedRoleKeys(this.roleKey, declared, DECLARATION_ROLE_ACTIONS);
  }

  /** Khoảng ngày ngược thì không gọi máy chủ. */
  override searchPage(): void {
    const p = this.params as Record<string, unknown>;
    if (filterRangeInverted(p['dateFrom'], p['dateTo'])) {
      this.isProcess.listDataTable = false;
      this.cdr.markForCheck();
      return;
    }
    super.searchPage();
  }

  /** Tải thẻ đang chọn (GET SearchPersonalData); chỉ thẻ Đã dọn gửi bộ lọc. */
  override searchPageApi(): Observable<any> {
    const p = this.convertArrayParamsToString(this.params) as Record<string, unknown>;
    const query: Record<string, unknown> = { view: this.view, pageIndex: p['pageIndex'] ?? 1, pageSize: p['pageSize'] ?? PERSONAL_PAGE_SIZE };
    if (this.view === DECLARATION_PERSONAL_VIEW.Cleared) for (const k of ['customerId', 'dateFrom', 'dateTo']) if (p[k] !== undefined && p[k] !== null && p[k] !== '') query[k] = p[k];
    return this.service.searchPersonalData(query);
  }

  /** Đổi khách sạn thì đóng hộp. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account' && !sameHotel(this.openedHotel, this.roleContext.currentDepartment)) this.close();
  }

  /** Đổi thẻ: đổi cột, bỏ bộ lọc, tải lại. */
  setView(view: number): void {
    if (view === this.view) return;
    this.view = view;
    this.listData = [];                        // bỏ dòng của thẻ cũ ⇒ lúc chờ hiện khung nạp, không vẽ dòng cũ dưới cột mới
    if (this.paginator) this.paginator.length = 0;
    this.tableColumnSettingKey = `DeclarationPersonal${view}`;
    this.columnConfigs = personalColumns(view);
    this.initSettings();
    this.updateTableColumns();
    this.params = { pageIndex: 1, pageSize: (this.params as Record<string, unknown>)['pageSize'] as number };
    this.search();
  }

  /** Ba chip kèm số dòng từng thẻ. */
  private buildChips(counts: (number | null)[]): void {
    this.chips = VIEWS.map((id) => ({ key: `v${id}`, id, name: this.translate.instant(VIEW_LABELS[id]), count: counts[id] }));
  }

  /** Số của ba chip = tổng dòng từng thẻ (không lọc) — xin một dòng mỗi thẻ. Lỗi ⇒ chip không có số. */
  private loadCounts(): void {
    this.countsSub?.unsubscribe();
    this.countsSub = forkJoin(VIEWS.map((view) => this.service.searchPersonalData({ view, pageIndex: 1, pageSize: 1 })))
      .pipe(takeUntilDestroyed(this.injector.get(DestroyRef)))
      .subscribe({
        next: (all) => {
          this.buildChips(all.map((res) => (this.responseAdapter.mutation(res).ok ? this.responseAdapter.paged<DeclarationPersonalDataItemDTO>(res).total : null)));
          this.cdr.markForCheck();
        },
        error: () => undefined,
      });
  }

  /** Câu rỗng của thẻ đang chọn. */
  get emptyKey(): string { return `declaration.personal.empty${this.view}`; }

  /** Tên tham số của ô lọc cột. */
  findKey(col: any): string { return col?.find?.param || this.getParamKey(col); }

  /** Ghi giá trị ô lọc cột vào tham số tìm. */
  setFindValue(col: any, value: unknown): void {
    const p = this.params as Record<string, unknown>;
    p[this.findKey(col)] = value;
  }

  /** Hộp không có nút đầu. */
  get pageActions() { return []; }

  /** Lưới chỉ xem. */
  get rowActions() { return []; }

  /** Lưới chỉ xem. */
  get bulkActions() { return []; }

  /** Đóng hộp. */
  close(): void { this.dialogRef.close(); }
}
