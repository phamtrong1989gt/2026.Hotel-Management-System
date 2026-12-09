// export/declaration-export.component.ts — M4 «Xuất file khai báo» — lưới «Hồ sơ đủ điều kiện xuất» (screens.yaml DeclarationExportList, list + chọn dòng; F-07-02). Route `declaration/export`.
// Lưới «Lô đã xuất» là tab con `declaration/export/batches` (UI-07-02-1: hai lưới một màn ⇒ khung chưa có ⇒ hai route, GAP ghi ui-debt.md).
// Nút trang: «Xuất file khai báo (n)» (quyền Export; khoá khi chưa chọn / > 500 / đang xử lý, tooltip nêu lý do) · «Xuất tất cả theo bộ lọc (N)» (khoá khi N = 0) — cả hai mở M5.
// Chọn dòng chỉ trên TRANG ĐANG HIỆN (khung bỏ chọn khi đổi trang / lọc / sắp — lessons #19); «tất cả theo bộ lọc» gửi bộ lọc của LƯỢT TẢI gần nhất (lessons #14), không ô lọc chưa bấm tìm.
// Xong M5 ⇒ M6 kết quả (bảng lô + hồ sơ bị loại + «Mở xác nhận đã khai báo»), rồi nạp lại lưới. Bấm đúp ⇒ M2 (UI-07-02-8). KHÔNG Xuất Excel / Nhập / Lịch sử (UI-07-02-7).

import { ChangeDetectionStrategy, Component, DestroyRef, Injector, OnInit } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Observable, Subscription, tap } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';
import {
  BaseMainModuleComponent, TableColumnConfig,
  col, colSelect, colStt, colAction, pageBtn, rowBtn, bulkBtn, cellText, cellName, cellDateTime, cellPill, findText, findDateRange,
} from '@ui/base/base-main-module.component';
import { StatusOption } from '@ui/status-chips';
import type { ContextChange } from '@core/services/role-context.service';
import {
  DECLARATION_GUEST_KIND, DECLARATION_PAGE_SIZE, DECLARATION_ROLE_ACTIONS,
  DeclarationExportDialogData, DeclarationExportFilter, DeclarationExportResultDTO, DeclarationFilterDefaultsDTO, DeclarationItemDTO,
} from '../declaration.model';
import { DeclarationService } from '../declaration.service';
import { exportBlockReason, failClosedRoleKeys, filterRangeInverted, toDateOnly } from '../declaration.util';
import { DeclarationTabsComponent } from '../parts/declaration-tabs.component';
import { DECLARATION_GUEST_KIND_PILL, DECLARATION_STATUS_PILL } from '../parts/declaration-pills';
import { DeclarationDetailComponent } from '../detail/declaration-detail.component';
import { DeclarationExportConfirmComponent } from '../export-confirm/declaration-export-confirm.component';
import { DeclarationExportResultComponent } from '../export-result/declaration-export-result.component';

@Component({
  selector: 'app-declaration-export',
  templateUrl: './declaration-export.component.html',
  imports: [SharedModule, GEmptyStateComponent, DeclarationTabsComponent],
  providers: [DeclarationService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class DeclarationExportComponent extends BaseMainModuleComponent<DeclarationItemDTO, DeclarationService> implements OnInit {
  override moduleName = 'Declaration';
  override tableColumnSettingKey = 'DeclarationExport';
  override modulePrefix = 'declaration';
  override pageSizeOptions = [20, 50, 100];

  // Cột theo screens.yaml DeclarationExportList.columns; ô chọn dòng đầu tiên (bulkActions: [export]). Sắp được: arrivedAt · fullName · status.
  override columnConfigs: TableColumnConfig[] = [
    colSelect(),
    colStt(),
    col('fullName', { width: '200px', cell: cellName(), find: { ...findText(), param: 'keyword' } }),
    col('nationalityName', { width: '130px', sortable: false, cell: cellText() }),
    col('guestKind', { sortable: false, cell: cellPill(DECLARATION_GUEST_KIND_PILL), find: { type: 'select', items: () => this.guestKindOptions, isNumber: true, param: 'guestKind' } }),
    col('identificationTypeName', { width: '160px', sortable: false, cell: cellText() }),
    col('arrivedAt', { width: '150px', cell: cellDateTime(), find: { ...findDateRange(), param: 'arrivalDate' } }),
    col('roomCode', { width: '90px', sortable: false, codeLength: 6, cell: cellText() }),
    col('status', { cell: cellPill(DECLARATION_STATUS_PILL) }),
    col('lastExportedAt', { width: '150px', sortable: false, cell: cellDateTime() }),
    colAction(),
  ];

  guestKindOptions: StatusOption[] = [];
  /** Khoảng ngày lọc ngược (chỉ lọt qua URL — ô khoảng của lõi không cho chọn Từ > Đến) ⇒ không gọi máy chủ; không vẽ chữ lỗi dưới ô lọc (UL34). */
  rangeInvalid = false;
  /** Đang mở hộp xuất (khoá nút). */
  running = false;
  /** Tổng hồ sơ đủ điều kiện của lượt tải gần nhất (nút «Xuất tất cả theo bộ lọc (N)»). */
  total = 0;
  /** Giờ giữ file (GetFilterDefaults.ExportFileRetentionHours) cho câu của M5. */
  retentionHours: number | null = null;

  /** Bộ lọc của LƯỢT TẢI gần nhất (lessons #14). */
  private loadedFilter: DeclarationExportFilter = { arrivalDateFrom: null, arrivalDateTo: null, guestKind: null, keyword: null };
  private defaultsSub?: Subscription;

  constructor(injector: Injector) {
    super(injector, DeclarationService);
  }

  /** Cỡ trang mặc định 50 (DeclarationRules.DefaultPageSize; tối đa 100). */
  protected override get defaultPageSize(): number { return DECLARATION_PAGE_SIZE; }

  /** Dựng danh mục tĩnh đã dịch rồi chạy vòng đời lớp nền (và nạp dữ liệu phụ của màn). */
  override ngOnInit() {
    this.guestKindOptions = Object.values(DECLARATION_GUEST_KIND).map((id) => ({ id, name: this.translate.instant(`declaration.guestKinds.${id}`) }));
    super.ngOnInit();
    this.loadDefaults();
  }

  /** FAIL-CLOSED quyền (RD-75). */
  override initGetRoleKey() {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    failClosedRoleKeys(this.roleKey, declared, DECLARATION_ROLE_ACTIONS);
  }

  /** Khoảng ngày ngược ⇒ không gọi máy chủ. */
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

  /** GET SearchExportable; ghi lại bộ lọc + tổng của lượt này. */
  override searchPageApi(): Observable<any> {
    const p = this.convertArrayParamsToString(this.params) as Record<string, unknown>;
    const filter: DeclarationExportFilter = {
      arrivalDateFrom: toDateOnly(p['arrivalDateFrom']), arrivalDateTo: toDateOnly(p['arrivalDateTo']),
      guestKind: p['guestKind'] === undefined || p['guestKind'] === null || p['guestKind'] === '' ? null : Number(p['guestKind']),
      keyword: typeof p['keyword'] === 'string' && p['keyword'].trim() ? p['keyword'].trim() : null,
    };
    return this.service.searchExportable(p).pipe(tap((res) => {
      this.loadedFilter = filter;
      this.total = this.responseAdapter.paged<DeclarationItemDTO>(res).total;
    }));
  }

  /** Đổi VAI TRÒ (khách sạn khác — lessons #25): bỏ chọn / tổng, nạp lại mặc định và lưới. */
  protected override onContextChanged(change: ContextChange): void {
    this.retentionHours = null;
    this.selection.clear();   // mọi lần đổi ngữ cảnh: không giữ hồ sơ đã chọn của khách sạn / vai trò cũ (lessons #25)
    this.loadDefaults();
    if (change.kind === 'account') {
      this.total = 0;
      this.search();
    }
  }

  /** Nạp giờ giữ file một lần mỗi vai trò (lỗi ⇒ câu M5 không nêu số giờ). */
  private loadDefaults(): void {
    this.defaultsSub?.unsubscribe();
    this.defaultsSub = this.service.filterDefaults().pipe(takeUntilDestroyed(this.injector.get(DestroyRef))).subscribe({
      next: (res) => {
        const d = this.responseAdapter.mutation(res).ok ? this.responseAdapter.payload<DeclarationFilterDefaultsDTO>(res) : null;
        this.retentionHours = d?.exportFileRetentionHours ?? null;
        this.cdr.markForCheck();
      },
      error: () => undefined,
    });
  }

  /** Lý do khoá nút «Xuất file khai báo (n)» (khoá i18n) hoặc null. */
  get exportBlock(): string | null {
    const reason = exportBlockReason(this.selection.selected.length, this.running);
    return reason ? `declaration.export.block.${reason}` : null;
  }

  readonly runSearch = (): void => this.search();

  /** Tên tham số lọc của một cột ở hàng lọc (`param` của cột — lessons #23). */
  findKey(col: any): string { return col?.find?.param || this.getParamKey(col); }

  /** Ghi giá trị một ô lọc vào `params` (khoảng ngày ngược do `searchPage` chặn). */
  setFindValue(col: any, value: unknown): void {
    const p = this.params as Record<string, unknown>;
    p[this.findKey(col)] = value;
  }

  /** Nút trang (UI-07-02-2): Xuất đã chọn · Xuất tất cả theo bộ lọc · nút chung · trợ giúp. */
  get pageActions() {
    const block = this.exportBlock;
    return [
      pageBtn('file_download', this.translate.instant('declaration.export.selected', { n: this.selection.selected.length }), () => this.openConfirm(false), {
        role: this.roleKey['Export'], primary: true, out: true, disabled: !!block, loading: this.running, tooltip: block ? this.translate.instant(block, { max: 500 }) : '',
      }),
      pageBtn('select_all', this.translate.instant('declaration.export.all', { n: this.total }), () => this.openConfirm(true), {
        role: this.roleKey['Export'], out: true, disabled: this.total <= 0 || this.running,
      }),
      ...this.basePageActions,
      this.baseHelpAction,
    ];
  }

  /** Menu «Hành động (N)» (screens.yaml bulkActions: [export]). */
  get bulkActions() {
    return [bulkBtn('file_download', this.translate.instant('declaration.export.selected', { n: this.selection.selected.length }), () => this.openConfirm(false), { role: this.roleKey['Export'], disabled: !!this.exportBlock })];
  }

  /** Cột tác vụ: «Xem chi tiết» (Detail). */
  get rowActions() {
    return [
      rowBtn('visibility', (el: DeclarationItemDTO) => this.openDetail(el), {
        label: this.translate.instant('declaration.viewDetail'), tooltip: this.translate.instant('declaration.viewDetail'), role: this.roleKey['Detail'], out: true, readSafe: true,
      }),
    ];
  }

  /** M2 dùng chung (UI-07-02-8). */
  openDetail(row: DeclarationItemDTO | null): void {
    if (!row || !this.hasRole(this.roleKey['Detail'])) return;
    this.openEditDialogAny(DeclarationDetailComponent, row, 'dialog-xl', () => undefined);
  }

  /** «Mở danh sách khách» (rỗng chưa có dữ liệu). */
  openList(): void {
    void this.router.navigate(['/manage', this.roleContext.currentRoleCodePath, 'declaration']);
  }

  /**
   * M5 «Xác nhận xuất»: chọn từng dòng (Id của trang đang hiện) hoặc tất cả theo bộ lọc của lượt tải. Xác nhận xong ⇒ M6 kết quả rồi nạp lại lưới.
   * Hộp đóng không gửi ⇒ không làm gì.
   */
  openConfirm(selectAll: boolean): void {
    if (!this.hasRole(this.roleKey['Export']) || this.running) return;
    if (!selectAll && this.exportBlock) return;
    if (selectAll && this.total <= 0) return;
    const ids = selectAll ? [] : this.selection.selected.map((x) => x.id);
    const data: DeclarationExportDialogData = { ids, selectAllByFilter: selectAll, count: selectAll ? this.total : ids.length, filter: { ...this.loadedFilter }, retentionHours: this.retentionHours };
    this.running = true;
    this.openEditDialogAny(DeclarationExportConfirmComponent, data, 'dialog-md', (result: DeclarationExportResultDTO | null) => {
      this.running = false;
      if (!result) { this.cdr.markForCheck(); return; }
      this.searchPage();
      this.openEditDialogAny(DeclarationExportResultComponent, result, 'dialog-lg', () => undefined);
    });
  }
}
