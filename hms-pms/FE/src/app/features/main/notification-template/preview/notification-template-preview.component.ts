/**
 * notification-template-preview.component.ts — M3 «Xem trước» (detail-dialog, dialog-lg, mở CHỒNG lên hộp sửa): tiêu đề + nội dung đã dựng bằng giá trị xem trước cố định của máy chủ (R-14-01-18). Chỉ đọc, chỉ nút «Đóng».
 */
import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { SharedModule } from '@ui/shared.module';
import { NotificationTemplatePreview } from '../notification-template.model';

@Component({
  selector: 'app-notification-template-preview',
  templateUrl: './notification-template-preview.component.html',
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class NotificationTemplatePreviewComponent {
  readonly data = inject<{ preview: NotificationTemplatePreview; hasSubject: boolean; modulePrefix: string }>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<NotificationTemplatePreviewComponent>>(MatDialogRef);

  /** Đóng hộp xem trước, hộp sửa bên dưới giữ nguyên. */
  close(): void {
    this.dialogRef.close();
  }
}
