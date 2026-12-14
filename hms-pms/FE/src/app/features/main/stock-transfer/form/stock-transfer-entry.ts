// form/stock-transfer-entry.ts — MỘT lối mở hộp «Chuyển kho» và «Hộp xem phiếu» cho mọi nơi gọi (danh sách phiếu · Tồn kho · Sổ biến động · hộp xem dòng sổ):
// nạp trước rồi mới mở (`openWhenReady` — hộp không nháy), quyền luôn đọc theo controller StockTransfer (nơi gọi ở màn Stock có quyền của controller KHÁC) và fail-closed (RD-75).
// Nơi dùng tạo MỘT đối tượng, gọi `dispose()` khi rời màn / đổi khách sạn để lượt đang chờ không mở hộp muộn.

import { roleKeyOf } from '@ui/base/object-history';
import type { RoleContextService } from '@core/services/role-context.service';
import { openWhenReady } from '../../../shared/stable-load.util';
import { StockTransferService } from '../stock-transfer.service';
import { transferRoleKey } from '../stock-transfer.util';
import { loadTransferDetail } from '../detail/stock-transfer-detail.source';

/** Phần điền sẵn khi mở hộp «Chuyển kho» từ một dòng Tồn kho. */
export interface TransferPrefill {
  productId?: number | null;
  productLabel?: string | null;
  warehouseId?: number | null;
}

export class StockTransferEntry {
  /** Đang chờ lượt nạp trước ⇒ bỏ qua lần bấm thêm (không mở hai hộp). */
  private busy = false;
  private cancel?: () => void;

  constructor(private readonly service: StockTransferService, private readonly roleContext: RoleContextService) {}

  /** Quyền StockTransfer của vai trò hiện tại (khoá giả khi chưa có RoleAction ⇒ nút ẩn). */
  get roleKey(): Record<string, string> {
    return transferRoleKey((action) => roleKeyOf(this.roleContext, 'StockTransfer', action));
  }

  /** Mở hộp «Chuyển kho»: `open` nhận phần dữ liệu đè lên hộp (điền sẵn, lượt nạp trước, quyền và tên module của Chuyển kho). */
  openForm(prefill: TransferPrefill, open: (extra: Record<string, unknown>) => void): void {
    this.run((onBusy) => openWhenReady(this.service.formContext(), (ready) => open({ ...prefill, ready, ...this.identity() }), { onBusy }));
  }

  /** Mở «Hộp xem phiếu» theo số phiếu. */
  openDetail(id: number, open: (extra: Record<string, unknown>) => void): void {
    this.run((onBusy) => openWhenReady(loadTransferDetail(this.service, id), (ready) => open({ ready, ...this.identity() }), { onBusy }));
  }

  /** Huỷ lượt đang chờ (hộp chưa mở thì không mở nữa). */
  dispose(): void {
    this.cancel?.();
    this.cancel = undefined;
  }

  /** Quyền, tiền tố i18n và tên controller của Chuyển kho — đè giá trị của màn gọi. */
  private identity(): Record<string, unknown> {
    return { roleKey: this.roleKey, modulePrefix: 'stock-transfer', moduleName: 'StockTransfer' };
  }

  /** Chạy một lượt mở nếu không có lượt khác đang chờ. */
  private run(start: (onBusy: (busy: boolean) => void) => () => void): void {
    if (this.busy) return;
    this.cancel = start((busy) => { this.busy = busy; });
  }
}
