// form/stock-receipt-entry.ts — MỘT lối mở hộp «Phiếu nhập kho» (lập phiếu) và «Xem / huỷ phiếu» cho mọi nơi gọi (danh sách phiếu · Tồn kho · Sổ biến động · hộp xem dòng sổ):
// nạp trước rồi mới mở (`openWhenReady` — hộp không nháy), quyền luôn đọc theo controller StockReceipt (nơi gọi ở màn Stock có quyền của controller KHÁC) và fail-closed (RD-75).
// Nơi dùng tạo MỘT đối tượng, gọi `dispose()` khi rời màn / đổi khách sạn để lượt đang chờ không mở hộp muộn.

import { roleKeyOf } from '@ui/base/object-history';
import type { RoleContextService } from '@core/services/role-context.service';
import { openWhenReady } from '../../../shared/stable-load.util';
import { StockReceiptService } from '../stock-receipt.service';
import { receiptRoleKey } from '../stock-receipt.util';

/** Phần điền sẵn khi mở hộp lập phiếu từ một dòng Tồn kho / Sổ biến động: sản phẩm đã nằm trong bảng dòng (số lượng để trống), kho điền sẵn nếu biết. */
export interface ReceiptPrefill {
  productId?: number | null;
  warehouseId?: number | null;
}

export class StockReceiptEntry {
  /** Đang chờ lượt nạp trước ⇒ bỏ qua lần bấm thêm (không mở hai hộp). */
  private busy = false;
  private cancel?: () => void;

  constructor(private readonly service: StockReceiptService, private readonly roleContext: RoleContextService) {}

  /** Quyền StockReceipt của vai trò hiện tại (khoá giả khi chưa có RoleAction ⇒ nút ẩn). */
  get roleKey(): Record<string, string> {
    return receiptRoleKey((action) => roleKeyOf(this.roleContext, 'StockReceipt', action));
  }

  /** Mở hộp lập phiếu: `open` nhận phần dữ liệu đè lên hộp (điền sẵn, lượt nạp trước, quyền và tên module của Phiếu nhập). */
  openForm(prefill: ReceiptPrefill, open: (extra: Record<string, unknown>) => void): void {
    this.run((onBusy) => openWhenReady(this.service.formContext(), (ready) => open({ ...prefill, ready, ...this.identity() }), { onBusy }));
  }

  /** Mở hộp xem phiếu theo số phiếu; `askCancel` = mở thẳng hộp xác nhận «Huỷ phiếu» sau khi phiếu hiện (nút «Huỷ phiếu» ở dòng danh sách). */
  openDetail(id: number, open: (extra: Record<string, unknown>) => void, askCancel = false): void {
    this.run((onBusy) => openWhenReady(this.service.detail(id), (ready) => open({ ready, askCancel, ...this.identity() }), { onBusy }));
  }

  /** Huỷ lượt đang chờ (hộp chưa mở thì không mở nữa). */
  dispose(): void {
    this.cancel?.();
    this.cancel = undefined;
  }

  /** Quyền, tiền tố i18n và tên controller của Phiếu nhập — đè giá trị của màn gọi. */
  private identity(): Record<string, unknown> {
    return { roleKey: this.roleKey, modulePrefix: 'stock-receipt', moduleName: 'StockReceipt' };
  }

  /** Chạy một lượt mở nếu không có lượt khác đang chờ. */
  private run(start: (onBusy: (busy: boolean) => void) => () => void): void {
    if (this.busy) return;
    this.cancel = start((busy) => { this.busy = busy; });
  }
}
