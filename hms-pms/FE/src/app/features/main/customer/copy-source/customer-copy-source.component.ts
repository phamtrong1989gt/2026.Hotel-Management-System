// customer-copy-source.component.ts — chọn KHÁCH SẠN NGUỒN của «Sao chép khách từ khách sạn khác» (menu ⋮ danh sách khách). Danh sách không có cột / ô lọc Khách sạn (dev 2026-12-11) nên đây là lối duy nhất xem khách sạn khác.
// Một ô chọn trong các khách sạn được phép làm nguồn (`copySourcesOf`). Không gọi API: «Xem khách» chỉ đóng và trả `{ hotelId }`; danh sách tự nạp khách của khách sạn đó ở chế độ chỉ đọc.

import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { FormBuilder, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { AppCommonService } from '@core/services/app.common.service';
import { SharedModule } from '@ui/shared.module';
import { CustomerHotelOption } from '../customer.model';

/** Dữ liệu mở hộp: các khách sạn được phép làm nguồn (không gồm khách sạn của vai trò). */
export interface CustomerCopySourceDialogData {
  dto: null;
  hotels: CustomerHotelOption[];
}

@Component({
  selector: 'app-customer-copy-source',
  templateUrl: './customer-copy-source.component.html',
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class CustomerCopySourceComponent {
  readonly data = inject<CustomerCopySourceDialogData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<CustomerCopySourceComponent, { hotelId: number }>>(MatDialogRef);

  /** Chỉ có một khách sạn nguồn ⇒ chọn sẵn. */
  readonly form = inject(FormBuilder).group({
    sourceHotelId: [this.data.hotels.length === 1 ? this.data.hotels[0].id : null as number | null, Validators.required],
  });
  readonly controlOptions = inject(AppCommonService).getAllControlOptions(this.form, 'customer.copySource');

  /** «Xem khách» / Enter: chưa chọn ⇒ hiện lỗi dưới ô; đã chọn ⇒ đóng và trả khách sạn. */
  confirm(): void {
    const hotelId = this.form.getRawValue().sourceHotelId;
    if (this.form.invalid || hotelId === null) {
      this.form.markAllAsTouched();
      return;
    }
    this.dialogRef.close({ hotelId });
  }

  /** Đóng, không đổi danh sách. */
  readonly closeDialog = (): void => this.dialogRef.close();
}
