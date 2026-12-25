// partner-duplicate.component.ts — M4 «Cảnh báo trùng» (screens.yaml extraScreens PartnerDuplicateConfirm, STUB; UI-03-02-9): hộp `dialog-lg` tự dựng vì hộp xác nhận chuẩn chỉ nhận chuỗi, không đủ bảng.
// Thân theo thứ tự hậu quả → đối tượng: dải cảnh báo «Đã có N đối tác trùng…» rồi bảng chỉ đọc Mã · Tên · Mã số thuế · Điện thoại · Ngày tạo, ô TRÙNG in đậm (cờ `match*` của máy chủ).
// Nút: Thêm ⇒ «Dùng đối tác này» (huỷ việc thêm) / «Vẫn tạo mới»; Sửa ⇒ «Quay lại» / «Vẫn lưu» (R-03-02-9/10). Nơi mở đặt `disableClose` (Esc / bấm nền không đóng).
// Hộp KHÔNG gọi API và KHÔNG ghi: chỉ trả lựa chọn; mọi kết quả khác `'confirm'` / `'use-existing'` (kể cả nút × của đầu hộp) = quay lại form, không ghi (`duplicateChoiceOf`).

import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { SharedModule } from '@ui/shared.module';
import type { SimpleTableColumn } from '@ui/simple-table';
import type { PartnerDuplicate } from '../partner.model';
import type { DuplicateChoice } from '../partner.util';

/** Dữ liệu mở hộp: danh sách đối tác trùng và chế độ (Thêm / Sửa). */
export interface PartnerDuplicateDialogData {
  rows: PartnerDuplicate[];
  isEdit: boolean;
}

@Component({
  selector: 'app-partner-duplicate',
  templateUrl: './partner-duplicate.component.html',
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class PartnerDuplicateComponent {
  readonly data = inject<PartnerDuplicateDialogData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<PartnerDuplicateComponent, DuplicateChoice>>(MatDialogRef);

  /** Cột bảng chỉ đọc: Mã · Tên · Mã số thuế · Điện thoại · Ngày tạo (Tên / MST / Điện thoại vẽ bằng ô tuỳ biến để in đậm ô trùng). */
  readonly columns: readonly SimpleTableColumn<PartnerDuplicate>[] = [
    { key: 'code', label: 'partner.code' },
    { key: 'name', label: 'partner.name' },
    { key: 'taxCode', label: 'partner.taxCode' },
    { key: 'phone', label: 'partner.phone' },
    { key: 'createdDate', label: 'partner.createdDate', cell: { type: 'datetime' } },
  ];

  /** Khoá theo dõi dòng của bảng: Id đối tác (mặc định của bảng là số thứ tự). */
  readonly trackRow = (_index: number, row: PartnerDuplicate): number => row.id;

  /** Đóng hộp, trả lựa chọn của người dùng cho hộp Thêm / Sửa. */
  choose(choice: DuplicateChoice): void {
    this.dialogRef.close(choice);
  }

  /** Nút × của đầu hộp = quay lại form, không ghi. */
  readonly back = (): void => this.choose('back');
}
