// parts/declaration-batches-box.component.ts — HỘP «Lô đã xuất» (dialog-2xl; danh sách trong hộp, fe-patterns §B17) thay tab «Lô đã xuất» cũ. Tác vụ dòng: «Tải file» (quyền Export, lô còn file)
// và «Xem hồ sơ trong lô» (đóng hộp, trả {exportId} cho màn chính lọc). «Người xuất» hiện TÊN máy chủ trả.

import { ChangeDetectionStrategy, Component, DestroyRef, Injector, Inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { Observable } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';
import { BaseMainModuleComponent, TableColumnConfig, col, colAction, colStt, cellDateTime, cellPill, cellText, rowBtn } from '@ui/base/base-main-module.component';
import type { ContextChange } from '@core/services/role-context.service';
import { sameHotel } from '../../../shared/catalog-edit-stamp.util';
import { DECLARATION_ROLE_ACTIONS, DeclarationExportBatchDTO } from '../declaration.model';
import { DeclarationService } from '../declaration.service';
import { formatDateTime } from '@core/utils/date.util';
import { batchFileState, canDownloadBatch, failClosedRoleKeys } from '../declaration.util';
import { DECLARATION_EXPORT_RESULT_PILL, saveFileResponse } from './declaration-pills';

const BATCH_PAGE_SIZE = 10;

@Component({
  selector: 'app-dcs-batches-box',
  standalone: true,
  imports: [SharedModule, GEmptyStateComponent],
  providers: [DeclarationService],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './declaration-batches-box.component.html',
})
export class DeclarationBatchesBoxComponent extends BaseMainModuleComponent<DeclarationExportBatchDTO, DeclarationService> {
  override moduleName = 'Declaration';
  override modulePrefix = 'declaration';
  override tableColumnSettingKey = 'DeclarationBatches';
  override isChangeUrl = false;                 // hộp không đọc / ghi URL của trang đứng sau
  override isPathToParrams = false;
  override isAutoHeightTable = false;
  override heightTable = 360;
  override pageSizeOptions = [10, 20, 50];

  override columnConfigs: TableColumnConfig[] = [
    colStt(),
    col('id', { label: 'declaration.batch.id', width: '80px', sortable: false, codeLength: 4, cell: cellText('strong') }),
    col('createdDate', { label: 'declaration.batch.createdDate', width: '140px', sortable: false, cell: cellDateTime() }),
    col('createdUserName', { label: 'declaration.batch.createdUser', width: '150px', sortable: false, cell: cellText() }),
    col('rowCount', { label: 'declaration.batch.rowCount', width: '100px', sortable: false, align: 'right', cell: cellText() }),
    col('failedCount', { label: 'declaration.batch.failedCount', width: '90px', sortable: false, align: 'right', cell: cellText() }),
    col('result', { label: 'declaration.batch.result', sortable: false, cell: cellPill(DECLARATION_EXPORT_RESULT_PILL) }),
    col('fileState', { label: 'declaration.batch.file', width: '160px', sortable: false, cell: cellText() }),
    colAction(),
  ];

  downloading = false;
  private readonly openedHotel = this.roleContext.currentDepartment;

  constructor(
    injector: Injector,
    private readonly dialogRef: MatDialogRef<DeclarationBatchesBoxComponent>,
    @Inject(MAT_DIALOG_DATA) public data: { roleKey: any; modulePrefix: string; moduleName?: string },
  ) {
    super(injector, DeclarationService);
  }

  /** Cỡ trang của hộp. */
  protected override get defaultPageSize(): number { return BATCH_PAGE_SIZE; }

  /** Khoá quyền fail-closed. */
  override initGetRoleKey() {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    failClosedRoleKeys(this.roleKey, declared, DECLARATION_ROLE_ACTIONS);
  }

  /** Tải danh sách lô (GET SearchExports). */
  override searchPageApi(): Observable<any> {
    const p = this.params as Record<string, unknown>;
    return this.service.searchExports({ pageIndex: p['pageIndex'] ?? 1, pageSize: p['pageSize'] ?? BATCH_PAGE_SIZE });
  }

  /** Đổi khách sạn thì đóng hộp. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account' && !sameHotel(this.openedHotel, this.roleContext.currentDepartment)) this.close();
  }

  /** Chữ cột File: còn tải tới NGÀY + giờ nào / đã xoá / hết hạn (dd/MM HH:mm — file giữ nhiều giờ nên có thể sang ngày khác; dev 2026-12-24). */
  fileText(row: DeclarationExportBatchDTO): string {
    switch (batchFileState(row, new Date())) {
      case 'available': return this.translate.instant('declaration.batch.fileUntil', { time: formatDateTime(row.fileExpiresAt, 'dd/MM HH:mm') });
      case 'deleted': return this.translate.instant('declaration.batch.fileDeleted', { time: formatDateTime(row.fileDeletedAt, 'dd/MM HH:mm') });
      case 'expired': return this.translate.instant('declaration.batch.fileExpired');
      default: return '—';
    }
  }

  /** Tải file của lô; xem hồ sơ trong lô (đóng hộp, trả mã lô). */
  get rowActions() {
    return [
      rowBtn('download', (el: DeclarationExportBatchDTO) => this.download(el), {
        label: this.translate.instant('declaration.batch.download'), tooltip: this.translate.instant('declaration.batch.download'), role: this.roleKey['Export'], out: true,
        show: (el: DeclarationExportBatchDTO) => canDownloadBatch(el, new Date()),
      }),
      rowBtn('filter_alt', (el: DeclarationExportBatchDTO) => this.dialogRef.close({ exportId: el.id }), {
        label: this.translate.instant('declaration.merged.viewBatchRows'), tooltip: this.translate.instant('declaration.merged.viewBatchRows'), out: true, readSafe: true,
      }),
    ];
  }

  /** Hộp không có nút đầu. */
  get pageActions() { return []; }

  /** Lưới chỉ xem. */
  get bulkActions() { return []; }

  /** Tải file của lô (GET DownloadExport) rồi tải lại danh sách. */
  download(row: DeclarationExportBatchDTO): void {
    if (this.downloading || !this.hasRole(this.roleKey['Export'])) return;
    this.downloading = true;
    this.service.downloadExport(row.id).pipe(takeUntilDestroyed(this.injector.get(DestroyRef))).subscribe({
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

  /** Đóng hộp, không lọc. */
  close(): void { this.dialogRef.close(); }
}
