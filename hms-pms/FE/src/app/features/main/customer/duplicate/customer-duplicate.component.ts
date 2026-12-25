// duplicate/customer-duplicate.component.ts — M3 «Cảnh báo trùng» (screens.yaml extraScreens CustomerDuplicateConfirm; F-03-03 R-03-03-24…26/31, UI-03-03-6): hộp `dialog-lg` tự dựng vì hộp xác nhận chuẩn chỉ nhận chuỗi.
// Bảng: STT · Họ tên · Số giấy tờ · Quốc tịch · Điện thoại · Ngày tạo · Tiêu chí khớp; mỗi dòng «Dùng hồ sơ này». Chân: Thêm ⇒ «Vẫn tạo mới» (ẨN khi có dòng chặn «Trùng giấy tờ và quốc tịch») / «Quay lại form»;
// Sửa ⇒ «Vẫn lưu» / «Quay lại». Nơi mở đặt `disableClose`; hộp KHÔNG gọi API và KHÔNG ghi — chỉ trả lựa chọn (mọi kết quả lạ = quay lại, `duplicateChoiceOf`).

import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import type { SimpleTableColumn } from '@ui/simple-table';
import { SharedModule } from '@ui/shared.module';
import { cellDateTime } from '@ui/base/base-main-module.component';
import { CUSTOMER_DUPLICATE_TYPE, CustomerDuplicate } from '../customer.model';
import { DuplicateChoice, hasBlockingRow } from '../customer.util';
import { trackById } from '../customer-ops.util';

/** Cột bảng khách trùng: STT · Họ tên · Số giấy tờ · Quốc tịch · Điện thoại · Ngày tạo · Tiêu chí khớp · Hành động («Dùng hồ sơ này»). */
const COLUMNS: readonly SimpleTableColumn<CustomerDuplicate>[] = [
  { key: 'stt', type: 'stt', label: 'customer.duplicate.no', width: '4rem' },
  { key: 'fullName', label: 'customer.fullName' },
  { key: 'identificationCard', label: 'customer.identificationCard', width: '10rem' },
  { key: 'nationalityName', label: 'customer.nationalityId', width: '9rem' },
  { key: 'phone', label: 'customer.phone', width: '9rem' },
  { key: 'createdDate', label: 'customer.createdDate', width: '10rem', cell: cellDateTime() },
  { key: 'matchTypeName', label: 'customer.duplicate.match', width: '12rem' },
  { key: 'action', label: 'base.action', width: '11rem' },
];

/** Dữ liệu mở hộp: danh sách khách trùng và chế độ (Thêm / Sửa). */
export interface CustomerDuplicateDialogData {
  rows: CustomerDuplicate[];
  isEdit: boolean;
}

@Component({
  selector: 'app-customer-duplicate',
  templateUrl: './customer-duplicate.component.html',
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class CustomerDuplicateComponent {
  readonly data = inject<CustomerDuplicateDialogData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<CustomerDuplicateComponent, DuplicateChoice<CustomerDuplicate>>>(MatDialogRef);

  readonly columns = COLUMNS;
  /** Khoá theo dõi dòng theo id khách trùng. */
  readonly trackId = trackById;

  /** Có khách trùng cả số giấy tờ lẫn quốc tịch (máy chủ đánh dấu `isBlocking`) ⇒ không được tạo / lưu — cả Thêm (R-03-03-26) lẫn Sửa (đổi luật A-142). */
  readonly blocked = hasBlockingRow(this.data.rows);

  /** Dòng thuộc tiêu chí «Trùng giấy tờ và quốc tịch» (pill nhấn màu cảnh báo; hai nhãn còn lại xám). */
  isStrongMatch(row: CustomerDuplicate): boolean {
    return row.matchType === CUSTOMER_DUPLICATE_TYPE.idAndNationality;
  }

  /** «Vẫn tạo mới» / «Vẫn lưu». */
  confirm(): void {
    if (this.blocked) return;
    this.dialogRef.close({ action: 'confirm' });
  }

  /** «Dùng hồ sơ này» của một dòng — nơi mở đóng hộp khách và lọc danh sách về khách đó. */
  useExisting(row: CustomerDuplicate): void {
    this.dialogRef.close({ action: 'use-existing', row });
  }

  /** «Quay lại» và nút × của đầu hộp: giữ form, không ghi. */
  readonly back = (): void => this.dialogRef.close({ action: 'back' });
}
