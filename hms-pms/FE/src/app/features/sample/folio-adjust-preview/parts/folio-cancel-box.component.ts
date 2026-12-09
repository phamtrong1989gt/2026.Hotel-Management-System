// parts/folio-cancel-box.component.ts — HỘP «HUỶ GIAO DỊCH» (form-dialog create-only, `dialog-lg`), theo màn thật `main/folio/cancel`: HẬU QUẢ → bảng «Giao dịch sẽ huỷ» → Lý do (bắt buộc). Lưu = giả.
// Bản mẫu CHƯA vẽ cột «Có trả hoặc nhận tiền mặt thật» (dòng tiền mặt thuộc ca đã chốt) và các câu chặn của máy chủ — hộp thật giữ nguyên.
import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { FormBuilder, FormGroup, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { of } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import type { ControlOptions } from '@core/models/app.model';
import { AppCommonService } from '@core/services/app.common.service';
import type { FolioTransactionDTO } from '../../../main/folio/folio.model';
import { folioDate, folioMoney } from '../../../main/folio/folio.util';
import type { SampleDialogData } from '../folio-sample.nav';

export interface FolioCancelBoxData extends SampleDialogData {
  rows: FolioTransactionDTO[];
}

@Component({
  selector: 'app-folio-cancel-box',
  standalone: true,
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './folio-cancel-box.component.html',
})
export class FolioCancelBoxComponent {
  private readonly dialogRef = inject<MatDialogRef<FolioCancelBoxComponent>>(MatDialogRef);
  private readonly appCommon = inject(AppCommonService);
  readonly data = inject<FolioCancelBoxData>(MAT_DIALOG_DATA);

  readonly form: FormGroup = inject(FormBuilder).group({ reason: [null, [Validators.required, Validators.maxLength(500)]] });
  readonly options: Record<string, ControlOptions> = this.appCommon.getAllControlOptions(this.form, 'folio');
  readonly total = this.data.rows.reduce((sum, r) => sum + r.total, 0);
  readonly saveApi = () => of({ status: true, data: {} });
  readonly closeFn = (): void => this.dialogRef.close();

  money(v: number): string { return folioMoney(v); }
  date(v: string): string { return folioDate(v); }
}
