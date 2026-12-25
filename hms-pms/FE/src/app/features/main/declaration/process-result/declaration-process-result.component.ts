// process-result/declaration-process-result.component.ts — M11 «Kết quả từng dòng» (screens.yaml DeclarationProcessResult, detail-dialog `dialog-lg`; F-07-03 UI-07-03-5).
// Tiêu đề theo lệnh; thanh tóm tắt «x đã xử lý, y bị loại»; bảng (STT · Họ tên LẤY TỪ LƯỚI (không hiện Id hồ sơ — dev 2026-12-24) · Kết quả (chữ có biểu tượng) · Lý do loại — câu máy chủ bỏ mã gợi ý). Nút «Đóng».
// Chỉ mở khi có hồ sơ bị loại (nơi mở lo). Họ tên chỉ nằm trong bộ nhớ của hộp (không lưu — DEV CHỐT 4).

import { ChangeDetectionStrategy, Component, Inject, Injector } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import type { SimpleTableColumn } from '@ui/simple-table';
import { SharedModule } from '@ui/shared.module';
import type { ContextChange } from '@core/services/role-context.service';
import { sameHotel } from '../../../shared/catalog-edit-stamp.util';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { DeclarationProcessResultData } from '../declaration.model';
import { DeclarationService } from '../declaration.service';
import { ProcessResultRow, processResultRows, processSummary } from '../declaration.util';

/** Cột bảng kết quả. */
const RESULT_COLUMNS: readonly SimpleTableColumn<ProcessResultRow>[] = [
  { key: 'stt', type: 'stt' },
  { key: 'name', label: 'declaration.result.name', width: '14rem' },
  { key: 'ok', label: 'declaration.result.outcome', width: '9rem' },
  { key: 'message', label: 'declaration.result.reason' },
];

@Component({
  selector: 'app-declaration-process-result',
  templateUrl: './declaration-process-result.component.html',
  imports: [SharedModule],
  providers: [DeclarationService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class DeclarationProcessResultComponent extends BaseDialogModuleComponent<DeclarationProcessResultData, never, DeclarationService> {
  override moduleName = 'Declaration';
  override modulePrefix = 'declaration';

  /** Khách sạn lúc mở hộp. */
  private readonly openedHotel = this.roleContext.currentDepartment;

  readonly columns = RESULT_COLUMNS;
  /** Khoá dòng: Id hồ sơ (không hiện ra màn). */
  readonly trackRow = (_index: number, row: ProcessResultRow): number => row.id;
  readonly rows: ProcessResultRow[];
  readonly summary: { processed: number; excluded: number };

  /** Gắn service (+ dialogRef với hộp) vào lớp nền; dựng dữ liệu hiển thị từ dữ liệu mở màn / hộp. */
  constructor(
    dialogRef: MatDialogRef<DeclarationProcessResultComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: { dto: DeclarationProcessResultData },
    injector: Injector,
  ) {
    super(injector, DeclarationService, dialogRef);
    this.form = this.fb.group({});
    this.rows = processResultRows(data.dto.result.rows ?? [], data.dto.names ?? {});
    this.summary = processSummary(data.dto.result);
  }

  /** Đổi khách sạn khi hộp đang mở ⇒ đóng: hộp đang hiện hồ sơ của khách sạn trước (lessons #14). */
  protected override onContextChanged(change: ContextChange): void {
    super.onContextChanged(change);
    if (change.kind === 'account' && !sameHotel(this.openedHotel, this.roleContext.currentDepartment)) this.close(null);
  }
}
