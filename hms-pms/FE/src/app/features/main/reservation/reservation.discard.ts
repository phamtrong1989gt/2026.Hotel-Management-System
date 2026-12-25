// reservation.discard.ts — hỏi «Bỏ thông tin đã nhập?» khi đóng hộp ĐÃ SỬA (dev chốt 2026-12-24, review UX S10; form-dialog.md UL26): MỘT chỗ cho bốn hộp
// Tạo đơn · Sửa đơn · Thêm phòng · Khách mới. Hộp chưa sửa đóng thẳng (nơi gọi kiểm trước khi hỏi). Dùng hộp xác nhận «bỏ thay đổi» CỦA LÕI (`confirmDiscard`,
// id cố định ⇒ không mở hai hộp), chỉ đổi chữ qua khoá `reservation.dlg.discard*`.
import { MatDialog } from '@angular/material/dialog';
import { firstValueFrom } from 'rxjs';
import { confirmDiscard } from '@ui/dialogs/unsaved-changes/unsaved-changes.guard';

/**
 * Hỏi người dùng có bỏ phần đã nhập không.
 * @param dialog `MatDialog` của hộp đang đóng
 * @param translate dịch vụ dịch (khoá `reservation.dlg.discardTitle` · `discardMessage` · `discardOk`)
 * @returns true = bỏ và đóng; false = ở lại
 */
export function askDiscardInput(dialog: MatDialog, translate: { instant(key: string): string }): Promise<boolean> {
  return firstValueFrom(confirmDiscard(dialog, translate, {
    title: translate.instant('reservation.dlg.discardTitle'),
    message: translate.instant('reservation.dlg.discardMessage'),
    okLabel: translate.instant('reservation.dlg.discardOk'),
  }));
}
