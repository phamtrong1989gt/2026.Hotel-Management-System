// einvoice-provider-capability.component.ts — M5/M6 «Hộp bảng khả năng» (detail-dialog xl, chỉ đọc, footer Đóng; R-09-04-26, UI-09-04-9: không hiện mức bằng chứng; 5 nhóm theo việc, decisions #45).

import { ChangeDetectionStrategy, Component, DestroyRef, Inject, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { TranslateService } from '@ngx-translate/core';
import { CtInfoComponent } from '@ui/forms/ct-info/ct-info.component';
import type { CtInfoOption } from '@ui/forms/ct-info/ct-info.model';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';
import { EInvoiceProviderAdapterDTO } from '../einvoice-provider.model';
import { capabilityOptions } from '../einvoice-provider.util';

@Component({
  selector: 'app-einvoice-provider-capability',
  templateUrl: './einvoice-provider-capability.component.html',
  imports: [SharedModule, CtInfoComponent, GEmptyStateComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class EInvoiceProviderCapabilityComponent {
  private readonly translate = inject(TranslateService);
  private readonly destroyRef = inject(DestroyRef);
  /** Bảng nhãn – giá trị đã chia nhóm (rỗng khi bộ chuyển đổi không khai khả năng nào). */
  options: CtInfoOption[] = [];
  /** Bề rộng ô nhãn: nhãn dài nhất «Nhà cung cấp tự gửi email người mua» đo bằng Chrome ≈ 227px + vài px, để không xuống dòng. */
  readonly labelWidth = '232px';

  /** Dựng các dòng của bảng từ bộ chuyển đổi được truyền vào và dựng lại khi đổi ngôn ngữ lúc hộp đang mở (tên nhóm và câu «không có» là chữ đã dịch lúc dựng); huỷ đăng ký khi hộp đóng. */
  constructor(
    private readonly dialogRef: MatDialogRef<EInvoiceProviderCapabilityComponent>,
    @Inject(MAT_DIALOG_DATA) public data: { adapter: EInvoiceProviderAdapterDTO },
  ) {
    this.build();
    this.translate.onLangChange.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.build());
  }

  /** Dựng lại `options` theo ngôn ngữ hiện tại (không gọi API; không đổi chữ mô tả do máy chủ trả). */
  private build(): void {
    this.options = capabilityOptions(
      this.data.adapter,
      (key) => this.translate.instant(`einvoice-provider.capGroup.${key}`),
      this.translate.instant('einvoice-provider.notSupported'),
    );
  }

  /** Đóng hộp (chỉ đọc, không trả kết quả). */
  close(): void { this.dialogRef.close(); }
}
