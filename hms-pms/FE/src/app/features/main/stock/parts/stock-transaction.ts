// parts/stock-transaction.ts — «Xem giao dịch» của module Kho (R-12-02-18, UI-12-05-9): mở HỘP CHI TIẾT GIAO DỊCH của MOD-08 (`folio/detail`, F-08-01 M2) chồng lên màn hiện tại.
// Quyền xem giao dịch do MOD-08 kiểm ở máy chủ (GET Folio/…): không có quyền ⇒ hộp của MOD-08 hiện thông báo từ chối (UI-12-05-9: nút luôn hiện). Kho KHÔNG đọc bảng giao dịch ở FE.

import { MatDialog } from '@angular/material/dialog';
import { FolioTransactionDetailComponent } from '../../folio/detail/folio-transaction-detail.component';

/** Mở hộp chi tiết giao dịch nguồn `transactionId` (dialog-xl, chỉ đọc). Id trống / ≤ 0 ⇒ không mở, trả false để nơi gọi báo «không tìm thấy giao dịch nguồn». */
export function openSourceTransaction(dialog: MatDialog, transactionId: number | null | undefined): boolean {
  if (typeof transactionId !== 'number' || !Number.isInteger(transactionId) || transactionId <= 0) return false;
  dialog.open(FolioTransactionDetailComponent, {
    data: { id: transactionId, modulePrefix: 'folio', moduleName: 'Folio', roleKey: {} },
    autoFocus: false,
    panelClass: ['dialog-xl'],
  });
  return true;
}
