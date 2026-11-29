// partner-duplicate/customer-partner-duplicate.component.ts — M6 «Cảnh báo đối tác trùng» (F-03-03 R-03-03-56): bảng Mã · Tên · Mã số thuế · Điện thoại, mỗi dòng «Dùng hồ sơ này» (đóng, không ghi), chân «Vẫn tạo mới».
// Nơi mở đặt `disableClose`; hộp KHÔNG gọi API và KHÔNG ghi — chỉ trả lựa chọn (× = quay lại form, `duplicateChoiceOf`).

import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { SharedModule } from '@ui/shared.module';
import type { CustomerPartnerDuplicate } from '../customer.model';
import type { DuplicateChoice } from '../customer.util';

/** Dữ liệu mở hộp: danh sách đối tác trùng mềm. */
export interface CustomerPartnerDuplicateDialogData {
  rows: CustomerPartnerDuplicate[];
}

@Component({
  selector: 'app-customer-partner-duplicate',
  templateUrl: './customer-partner-duplicate.component.html',
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class CustomerPartnerDuplicateComponent {
  readonly data = inject<CustomerPartnerDuplicateDialogData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<CustomerPartnerDuplicateComponent, DuplicateChoice<CustomerPartnerDuplicate>>>(MatDialogRef);

  /** «Vẫn tạo mới». */
  confirm(): void {
    this.dialogRef.close({ action: 'confirm' });
  }

  /** «Dùng hồ sơ này» của một dòng — không ghi gì. */
  useExisting(row: CustomerPartnerDuplicate): void {
    this.dialogRef.close({ action: 'use-existing', row });
  }

  /** Nút × của đầu hộp: quay lại form, không ghi. */
  readonly back = (): void => this.dialogRef.close({ action: 'back' });
}
