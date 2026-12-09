// export/declaration-export-batches.component.ts — M4 «Xuất file khai báo» · lưới «Lô đã xuất» (screens.yaml DeclarationExportList uses SearchExports · DownloadExport; F-07-02 UI-07-02-1). Route `declaration/export/batches`.
// Cột: STT · Mã lô · Thời điểm · Người xuất · Số hồ sơ vào file · Số hồ sơ lỗi · Kết quả (pill) · File («Còn đến HH:mm» / «Đã xoá» / «Hết hạn» / «—»). Mới nhất trước (R-07-02-28), 50 dòng.
// Cột tác vụ: «Tải file» (quyền Export) CHỈ hiện khi tải được (`CanDownload` + file còn hạn — R-07-02-22); tên tệp có hậu tố mã lô do máy chủ đặt (Content-Disposition). File hết hạn xoá LƯỜI ở máy chủ
// (decisions #11) ⇒ sau mỗi lần tải nạp lại lưới. Máy chủ không lọc lô ⇒ KHÔNG hàng tìm ở cột (FIND-NA).

import { ChangeDetectionStrategy, Component, DestroyRef, Injector, OnInit } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Observable } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';
import { BaseMainModuleComponent, TableColumnConfig, col, colStt, colAction, rowBtn, cellText, cellDateTime, cellPill } from '@ui/base/base-main-module.component';
import type { ContextChange } from '@core/services/role-context.service';
import { DECLARATION_PAGE_SIZE, DECLARATION_ROLE_ACTIONS, DeclarationExportBatchDTO } from '../declaration.model';
import { DeclarationService } from '../declaration.service';
import { batchFileState, canDownloadBatch, failClosedRoleKeys, formatHm } from '../declaration.util';
import { DeclarationTabsComponent } from '../parts/declaration-tabs.component';
import { DECLARATION_EXPORT_RESULT_PILL, saveFileResponse } from '../parts/declaration-pills';

@Component({
  selector: 'app-declaration-export-batches',
  templateUrl: './declaration-export-batches.component.html',
  imports: [SharedModule, GEmptyStateComponent, DeclarationTabsComponent],
  providers: [DeclarationService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class DeclarationExportBatchesComponent extends BaseMainModuleComponent<DeclarationExportBatchDTO, DeclarationService> implements OnInit {
  override moduleName = 'Declaration';
  override tableColumnSettingKey = 'DeclarationExportBatches';
  override modulePrefix = 'declaration';

  override columnConfigs: TableColumnConfig[] = [
    colStt(),
    col('id', { label: 'declaration.batch.id', width: '90px', sortable: false, codeLength: 6, cell: cellText('strong') }),
    col('createdDate', { label: 'declaration.batch.createdDate', width: '150px', sortable: false, cell: cellDateTime() }),
    col('createdUser', { label: 'declaration.batch.createdUser', width: '120px', sortable: false, cell: cellText() }),
    col('rowCount', { label: 'declaration.batch.rowCount', width: '120px', sortable: false, cell: cellText() }),
    col('failedCount', { label: 'declaration.batch.failedCount', width: '120px', sortable: false, cell: cellText() }),
    col('result', { label: 'declaration.batch.result', sortable: false, cell: cellPill(DECLARATION_EXPORT_RESULT_PILL) }),
    col('fileState', { label: 'declaration.batch.file', width: '170px', sortable: false, cell: cellText() }),
    colAction(),
  ];

  /** Đang tải một file (khoá nút). */
  downloading = false;

  constructor(injector: Injector) {
    super(injector, DeclarationService);
  }

  /** Cỡ trang mặc định 50 (DeclarationRules.DefaultPageSize; tối đa 100). */
  protected override get defaultPageSize(): number { return DECLARATION_PAGE_SIZE; }

  /** FAIL-CLOSED quyền (RD-75). */
  override initGetRoleKey() {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    failClosedRoleKeys(this.roleKey, declared, DECLARATION_ROLE_ACTIONS);
  }

  /** GET SearchExports (chỉ phân trang). */
  override searchPageApi(): Observable<any> {
    const p = this.params as Record<string, unknown>;
    return this.service.searchExports({ pageIndex: p['pageIndex'] ?? 1, pageSize: p['pageSize'] ?? DECLARATION_PAGE_SIZE });
  }

  /** Đổi VAI TRÒ ⇒ nạp lại lưới của khách sạn mới (lessons #25). */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account') this.search();
  }

  /** Chữ cột File theo thời điểm hiện tại. */
  fileText(row: DeclarationExportBatchDTO): string {
    switch (batchFileState(row, new Date())) {
      case 'available': return this.translate.instant('declaration.batch.fileUntil', { time: formatHm(row.fileExpiresAt) });
      case 'deleted': return this.translate.instant('declaration.batch.fileDeleted', { time: formatHm(row.fileDeletedAt) });
      case 'expired': return this.translate.instant('declaration.batch.fileExpired');
      default: return '—';
    }
  }

  /** Người xuất (DTO chỉ mang mã tài khoản — GAP). */
  userText(id: number): string { return id ? `#${id}` : this.translate.instant('declaration.systemUser'); }

  /** Cột tác vụ: «Tải file» (Export) chỉ khi tải được. */
  get rowActions() {
    return [
      rowBtn('download', (el: DeclarationExportBatchDTO) => void this.download(el), {
        label: this.translate.instant('declaration.batch.download'), tooltip: this.translate.instant('declaration.batch.download'), role: this.roleKey['Export'], out: true,
        show: (el: DeclarationExportBatchDTO) => canDownloadBatch(el, new Date()),
      }),
    ];
  }

  /** Nút trang: nút chung + trợ giúp. */
  get pageActions() {
    return [...this.basePageActions, this.baseHelpAction];
  }

  /** Tải file của lô (GET DownloadExport): tệp ⇒ tải về; từ chối (hết hạn / không tồn tại) ⇒ toast đúng câu máy chủ. Sau đó nạp lại lưới. */
  async download(row: DeclarationExportBatchDTO): Promise<void> {
    if (this.downloading || !this.hasRole(this.roleKey['Export'])) return;
    this.downloading = true;
    const destroyRef = this.injector.get(DestroyRef);
    this.service.downloadExport(row.id).pipe(takeUntilDestroyed(destroyRef)).subscribe({
      next: async (resp) => {
        const error = await saveFileResponse(resp, `KhaiBaoLuuTru_${row.id}.xml`, this.translate.instant('declaration.batch.downloadFailed'));
        this.downloading = false;
        if (error) this.gSnack.error({ title: error });
        this.searchPage();
      },
      error: () => {
        this.downloading = false;
        this.gSnack.error({ title: this.translate.instant('declaration.batch.downloadFailed') });
        this.cdr.markForCheck();
      },
    });
  }
}
