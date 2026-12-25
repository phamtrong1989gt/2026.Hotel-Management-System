// export-result/declaration-export-result.component.ts — M6 «Kết quả xuất» (screens.yaml DeclarationExportResult, detail-dialog `dialog-lg`; F-07-02 UI-07-02-4).
// Bảng kết quả từng lô (STT · Mã lô · Hồ sơ vào file · Hồ sơ lỗi · Hạn xoá file · «Tải file») + khối «Hồ sơ bị loại» (Họ tên · [Mã đặt phòng] · Lý do; dev 2026-12-24: KHÔNG hiện Id hồ sơ / mã lý do thô —
// họ tên lấy ở máy chủ hoặc từ lưới đã chọn, xuất tất cả thì thêm cột Mã đặt phòng khi có; DEV CHỐT 4: tên chỉ trong bộ nhớ)
// + g-note error khi có lô lỗi / warn khi không còn hồ sơ. Nút «Mở xác nhận đã khai báo» (sang M7) · «Đóng». Bảng = g-simple-table của lõi.

import { ChangeDetectionStrategy, Component, DestroyRef, Inject, Injector } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import type { SimpleTableColumn } from '@ui/simple-table';
import { SharedModule } from '@ui/shared.module';
import type { ContextChange } from '@core/services/role-context.service';
import { sameHotel } from '../../../shared/catalog-edit-stamp.util';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { cellDateTime } from '@ui/base/base-main-module.component';
import { DECLARATION_EXPORT_RESULT, DeclarationExportBatchDTO, DeclarationExportResultData } from '../declaration.model';
import { DeclarationService } from '../declaration.service';
import { canDownloadBatch, ExcludedExportRow, excludedExportRows, exclusionReasonKey } from '../declaration.util';
import { saveFileResponse } from '../parts/declaration-pills';

/** Cột bảng lô. */
const BATCH_COLUMNS: readonly SimpleTableColumn<DeclarationExportBatchDTO>[] = [
  { key: 'stt', type: 'stt' },
  { key: 'id', label: 'declaration.batch.id', mono: true, width: '6rem' },
  { key: 'rowCount', label: 'declaration.batch.rowCount', type: 'number', width: '8rem' },
  { key: 'failedCount', label: 'declaration.batch.failedCount', type: 'number', width: '8rem' },
  { key: 'fileExpiresAt', label: 'declaration.batch.fileExpiresAt', cell: cellDateTime(), width: '10rem' },
  { key: 'download', label: 'declaration.batch.download', hideLabel: true, width: '8rem' },
];

/** Cột bảng hồ sơ bị loại (không có cột mã hồ sơ; cột Mã đặt phòng chỉ khi có dòng nào mang mã). */
const EXCLUDED_COLUMNS: readonly SimpleTableColumn<ExcludedExportRow>[] = [
  { key: 'stt', type: 'stt' },
  { key: 'name', label: 'declaration.result.name', width: '14rem' },
  { key: 'bookingReference', label: 'declaration.result.bookingReference', width: '9rem' },
  { key: 'message', label: 'declaration.result.reason' },
];

@Component({
  selector: 'app-declaration-export-result',
  templateUrl: './declaration-export-result.component.html',
  imports: [SharedModule],
  providers: [DeclarationService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class DeclarationExportResultComponent extends BaseDialogModuleComponent<DeclarationExportResultData, never, DeclarationService> {
  override moduleName = 'Declaration';
  override modulePrefix = 'declaration';

  /** Khách sạn lúc mở hộp. */
  private readonly openedHotel = this.roleContext.currentDepartment;

  readonly batchColumns = BATCH_COLUMNS;
  readonly excludedColumns: readonly SimpleTableColumn<ExcludedExportRow>[];
  /** Hồ sơ bị loại (họ tên đọc được, lý do đã bỏ mã gợi ý). */
  readonly excluded: ExcludedExportRow[];
  /** Khoá dòng bảng hồ sơ bị loại: Id hồ sơ (không hiện ra màn). */
  readonly trackExcluded = (_index: number, row: ExcludedExportRow): number => row.id;
  /** Khoá dòng bảng lô: Id lô. */
  readonly trackBatch = (_index: number, row: DeclarationExportBatchDTO): number => row.id;
  /** Đang tải một file. */
  downloading = false;

  /** Gắn service (+ dialogRef với hộp) vào lớp nền; dựng dữ liệu hiển thị từ dữ liệu mở màn / hộp. */
  constructor(
    dialogRef: MatDialogRef<DeclarationExportResultComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: { dto: DeclarationExportResultData; roleKey: any },
    injector: Injector,
  ) {
    super(injector, DeclarationService, dialogRef);
    this.form = this.fb.group({});
    this.excluded = excludedExportRows(data.dto.excluded ?? [], { names: data.dto.names, bookingReferences: data.dto.bookingReferences }, (code) => this.translate.instant(exclusionReasonKey(code)));
    this.excludedColumns = this.excluded.some((r) => r.bookingReference !== '—') ? EXCLUDED_COLUMNS : EXCLUDED_COLUMNS.filter((c) => c.key !== 'bookingReference');
  }

  /** Các lô của kết quả. */
  get batches(): DeclarationExportBatchDTO[] { return this.data.dto.batches ?? []; }

  /** Có lô lỗi. */
  get anyFailed(): boolean { return this.batches.some((b) => b.result === DECLARATION_EXPORT_RESULT.Failed); }

  /** Không lô nào được tạo. */
  get nothing(): boolean { return this.batches.length === 0; }

  /** Lô tải được ngay lúc này. */
  canDownload(batch: DeclarationExportBatchDTO): boolean { return canDownloadBatch(batch, new Date()) && this.hasRole(this.data.roleKey?.Export); }

  /** Tải file của lô (cùng đường với lưới Lô đã xuất). */
  download(batch: DeclarationExportBatchDTO): void {
    if (this.downloading || !this.canDownload(batch)) return;
    this.downloading = true;
    this.service.downloadExport(batch.id).pipe(takeUntilDestroyed(this.injector.get(DestroyRef))).subscribe({
      next: async (resp) => {
        const error = await saveFileResponse(resp, `KhaiBaoLuuTru_${batch.id}.xml`, this.translate.instant('declaration.batch.downloadFailed'));
        this.downloading = false;
        if (error) this.gSnack.error({ title: error });
        this.cdr.markForCheck();
      },
      error: () => { this.downloading = false; this.gSnack.error({ title: this.translate.instant('declaration.batch.downloadFailed') }); this.cdr.markForCheck(); },
    });
  }

  /** «Mở xác nhận đã khai báo» ⇒ M7. */
  /** «Mở xác nhận đã khai báo»: đóng hộp, báo màn chính lọc chip Đã xuất (màn gộp — không còn route riêng). */
  openProcess(): void {
    this.close({ openProcess: true });
  }

  /** Đổi khách sạn khi hộp đang mở ⇒ đóng: hộp đang hiện hồ sơ của khách sạn trước (lessons #14). */
  protected override onContextChanged(change: ContextChange): void {
    super.onContextChanged(change);
    if (change.kind === 'account' && !sameHotel(this.openedHotel, this.roleContext.currentDepartment)) this.close(null);
  }
}
