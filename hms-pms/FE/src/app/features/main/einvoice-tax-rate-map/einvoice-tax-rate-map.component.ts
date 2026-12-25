// einvoice-tax-rate-map.component.ts — M1 «Ánh xạ mức thuế» (screens.yaml EInvoiceTaxRateMapList, list không phân trang; MOD-09 · F-09-05, module #33). Gen bởi fe-developer.
// Khung «Mức thuế chưa ánh xạ» (chỉ đọc, thu gọn được) TRÊN lưới tối đa bốn dòng, thứ tự máy chủ (mức tăng dần); không hàng tìm (FIND-NA), không chọn dòng, không Excel.
// Dữ liệu: KHÔNG có SearchPaged — lưới và khung cùng đọc GetOverview (ghi đè `searchPageApi`). Quyền: Index · Create · Edit · Delete · SeedDefault.
// «Thêm ba mức phổ biến»: chạy ngay, `requestId` theo `RequestIntent` (R-09-05-19); mức lạ không có nút Thêm ánh xạ (A-100).

import { ChangeDetectionStrategy, Component, Injector, OnInit } from '@angular/core';
import { Observable, map, tap } from 'rxjs';
import { appSessionStorage } from '@core/storage/ns-storage';
import type { ContextChange } from '@core/services/role-context.service';
import { SharedModule } from '@ui/shared.module';
import type { SimpleTableColumn } from '@ui/simple-table';
import {
  BaseMainModuleComponent, TableColumnConfig, cellDateTime, cellPill, col, colAction, colStt, editRow, pageBtn,
} from '@ui/base/base-main-module.component';
import { GEmptyStateComponent, GSkeletonComponent } from '@ui/states';
import { RequestIntent, pendingKey, readCommandOutcome } from '../../shared/request-intent.util';
import {
  EINVOICE_TAX_RATE_MAP_ROLE_ACTIONS, EInvoiceTaxRateMapDTO, EInvoiceTaxRateMapOverviewDTO, EInvoiceTaxRateMapSaveResultDTO, EInvoiceUnmappedTaxRateDTO,
} from './einvoice-tax-rate-map.model';
import { EInvoiceTaxRateMapService } from './einvoice-tax-rate-map.service';
import { EINVOICE_TAX_RATE_TYPE_PILL } from './einvoice-tax-rate-map.pills';
import { SEED_FINGERPRINT, formatRate, isUnmappedOpen } from './einvoice-tax-rate-map.util';
import { EInvoiceTaxRateMapEditComponent } from './edit/einvoice-tax-rate-map-edit.component';

@Component({
  selector: 'app-einvoice-tax-rate-map',
  templateUrl: './einvoice-tax-rate-map.component.html',
  imports: [SharedModule, GEmptyStateComponent, GSkeletonComponent],
  providers: [EInvoiceTaxRateMapService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class EInvoiceTaxRateMapComponent extends BaseMainModuleComponent<EInvoiceTaxRateMapDTO, EInvoiceTaxRateMapService> implements OnInit {
  override moduleName = 'EInvoiceTaxRateMap';          // = id adm.RoleController (script sso-089) và tên đối tượng nhật ký
  override tableColumnSettingKey = this.moduleName;
  override modulePrefix = 'einvoice-tax-rate-map';
  override isAutoHeightTable = false;

  override columnConfigs: TableColumnConfig[] = [
    colStt(),
    col('taxRate', { width: '130px', sortable: false }),
    col('taxRateType', { sortable: false, cell: cellPill(EINVOICE_TAX_RATE_TYPE_PILL) }),
    col('createdDate', { width: '170px', hidden: true, sortable: false, cell: cellDateTime() }),   // D13 (2026-12-24): Ngày tạo / Ngày sửa ẩn mặc định
    col('updatedDate', { width: '170px', hidden: true, sortable: false, cell: cellDateTime() }),
    colAction(),
  ];

  readonly formatRate = formatRate;
  /** Khoá theo dõi dòng của bảng «Mức thuế chưa ánh xạ» (mặc định của bảng là số thứ tự): mức thuế (duy nhất trong danh sách). */
  readonly trackUnmapped = (_index: number, row: EInvoiceUnmappedTaxRateDTO): number => row.taxRate;

  /** Cột của bảng «Mức thuế chưa ánh xạ» (ô «Hành động» vẽ ở template). */
  readonly unmappedColumns: SimpleTableColumn[] = [
    { key: 'taxRate', label: 'einvoice-tax-rate-map.taxRate', width: '8rem', fill: true, format: (v) => formatRate(v) },
    { key: 'transactionCount', label: 'einvoice-tax-rate-map.transactionCount', type: 'number', width: '10rem' },
    { key: 'action', label: 'base.action', width: '14rem' },
  ];
  /** Lượt đọc gần nhất hỏng ⇒ bỏ khung chờ của thẻ (lưới đã có «Thử lại»). */
  loadFailed = false;
  /** Bản đọc gần nhất (khung «chưa ánh xạ», cờ nút nạp mặc định). */
  overview: EInvoiceTaxRateMapOverviewDTO | null = null;
  collapsedByUser = false;
  seeding = false;
  private seedIntent!: RequestIntent;

  constructor(injector: Injector) {
    super(injector, EInvoiceTaxRateMapService);
  }

  /** FAIL-CLOSED quyền (RD-75): màn đã khai ở danh mục mà hành động chưa có RoleAction ⇒ khoá giả để nút tự ẩn. */
  override initGetRoleKey() {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    if (declared) for (const a of EINVOICE_TAX_RATE_MAP_ROLE_ACTIONS) this.roleKey[a] ??= `__no-role-${a}__`;
  }

  /** Lớp nền lo quyền + lưới; dựng thêm ý định của nút nạp mặc định. */
  override ngOnInit() {
    super.ngOnInit();
    this.seedIntent = this.newSeedIntent();
  }

  /** Lưới và khung cùng một lượt đọc; phong bì lỗi ⇒ ném để lưới hiện «Thử lại». */
  override searchPageApi(): Observable<any> {
    this.loadFailed = false;
    return this.service.overview().pipe(map((res) => {
      const outcome = this.responseAdapter.mutation(res);
      const overview = outcome.ok ? this.responseAdapter.payload<EInvoiceTaxRateMapOverviewDTO>(res) : null;
      if (!overview) throw new Error(outcome.message || 'GetOverview');
      this.overview = overview;
      return { status: true, data: overview.items, totalRecord: overview.items.length, page: 1 };
    }), tap({ error: () => { this.loadFailed = true; this.cdr.markForCheck(); } }));
  }

  /** Đổi vai trò (khách sạn khác): bỏ bản đang hiện, tải lại; lần chờ theo khách sạn mới. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind !== 'account') return;
    this.seedIntent = this.newSeedIntent();
    this.overview = null;
    this.listData = [];
    this.searchPage();
  }

  /** Nút đầu trang: Thêm ánh xạ · Thêm ba mức phổ biến (chỉ khi còn thiếu) · Lịch sử · Trợ giúp (tải lại: nút của lưới lõi). */
  get pageActions() {
    return [
      pageBtn('add', this.t('add'), () => this.openMap(null), { role: this.roleKey.Create, primary: true }),
      pageBtn('playlist_add', this.t('seed'), () => this.seed(), { role: this.roleKey.SeedDefault, show: !!this.overview?.canSeedDefault, disabled: this.seeding }),
      { ...this.historyPageAction, out: true },
      this.baseHelpAction,
    ];
  }

  /** Nút dòng: Sửa (quyền Edit) và Lịch sử. */
  get rowActions() {
    return [
      editRow((el: EInvoiceTaxRateMapDTO) => this.openMap(el), this.roleKey.Edit),
      { ...this.historyRowAction, out: true },
    ];
  }

  /** Có quyền thêm ánh xạ. */
  get canCreate(): boolean { return this.hasRole(this.roleKey.Create); }

  /** Hiện được nút «Thêm ba mức phổ biến» (còn thiếu mức và có quyền SeedDefault). */
  get canSeed(): boolean { return !!this.overview?.canSeedDefault && this.hasRole(this.roleKey.SeedDefault); }

  /** Số mức thuế đang dùng mà chưa ánh xạ. */
  get unmappedCount(): number { return this.overview?.unmapped.length ?? 0; }

  /** Khung «chưa ánh xạ» đang mở. */
  get unmappedOpen(): boolean { return isUnmappedOpen(this.unmappedCount, this.collapsedByUser); }

  /** Mở hộp: thêm (row null, có thể điền sẵn mức) hoặc sửa / xoá một dòng. */
  openMap(row: EInvoiceTaxRateMapDTO | null, presetRate: number | null = null): void {
    if (row ? !(this.hasRole(this.roleKey.Edit) || this.hasRole(this.roleKey.Delete)) : !this.canCreate) return;
    this.openEditDialog(EInvoiceTaxRateMapEditComponent, row, 'dialog-md', undefined,
      { command: row ? { id: row.id } : null, presetRate, onRecorded: () => this.searchPage() });
  }

  /** «Thêm ba mức phổ biến» (R-09-05-9 / 10): chạy ngay, báo câu của máy chủ. */
  seed(): void {
    if (this.seeding || !this.hasRole(this.roleKey.SeedDefault)) return;
    this.seeding = true;
    const intent = this.seedIntent;
    const attempt = intent.next(SEED_FINGERPRINT);
    this.service.seedDefault(attempt.requestId).subscribe({
      next: (res) => {
        const outcome = readCommandOutcome(res);
        if (outcome.settled) intent.settle(attempt.requestId);
        else if (outcome.rejected) intent.reject(attempt.requestId);
        this.seeding = false;
        const notice = this.responseAdapter.payload<EInvoiceTaxRateMapSaveResultDTO>(res)?.notice || outcome.message;
        // Kết quả cũ là ảnh chụp: các mức nó nêu có thể đã bị xoá ⇒ luôn cảnh báo, không toast «đã thêm» (màn nạp lại ngay dưới).
        if (outcome.duplicate) this.gSnack.warn({ title: this.t('seedRecorded') });
        else if (outcome.ok) this.gSnack.success({ title: notice });
        else this.gSnack.warn({ title: outcome.message || this.t('saveFailed') });
        this.searchPage();
        this.cdr.markForCheck();
      },
      error: () => { this.seeding = false; this.cdr.markForCheck(); },
    });
  }

  /** Ý định của nút nạp mặc định theo người dùng + khách sạn. */
  private newSeedIntent(): RequestIntent {
    return new RequestIntent(appSessionStorage, pendingKey(this.modulePrefix, this.roleContext.accountInfo?.id, this.roleContext.currentDepartment, 'seed'));
  }

  /** Dịch một khoá i18n của trang (tự nối `modulePrefix`). */
  private t(key: string): string { return this.translate.instant(`${this.modulePrefix}.${key}`); }
}
