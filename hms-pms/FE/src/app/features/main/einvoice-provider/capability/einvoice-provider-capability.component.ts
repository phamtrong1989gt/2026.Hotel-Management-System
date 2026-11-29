// einvoice-provider-capability.component.ts — M5/M6 «Hộp bảng khả năng» (detail-dialog xl, chỉ đọc, footer Đóng; R-09-04-26, UI-09-04-9: không hiện mức bằng chứng).

import { ChangeDetectionStrategy, Component, Inject, inject } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { TranslateService } from '@ngx-translate/core';
import { SharedModule } from '@ui/shared.module';
import { EInvoiceProviderAdapterDTO } from '../einvoice-provider.model';
import { capabilityRows } from '../einvoice-provider.util';

@Component({
  selector: 'app-einvoice-provider-capability',
  templateUrl: './einvoice-provider-capability.component.html',
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class EInvoiceProviderCapabilityComponent {
  private readonly translate = inject(TranslateService);
  readonly rows: { label: string; value: string; muted: boolean }[];

  /** Dựng sẵn các dòng của bảng từ bộ chuyển đổi được truyền vào (câu «không có» đã dịch). */
  constructor(
    private readonly dialogRef: MatDialogRef<EInvoiceProviderCapabilityComponent>,
    @Inject(MAT_DIALOG_DATA) public data: { adapter: EInvoiceProviderAdapterDTO },
  ) {
    this.rows = capabilityRows(data.adapter, this.translate.instant('einvoice-provider.notSupported'));
  }

  /** Đóng hộp (chỉ đọc, không trả kết quả). */
  close(): void { this.dialogRef.close(); }
}
