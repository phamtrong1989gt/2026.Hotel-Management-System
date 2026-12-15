// parts/stock-document.ts — «Chứng từ» của một dòng sổ kho (R-12-02-26): quyền của màn ĐÍCH (controller khác màn Kho) — RoleAction chưa có ⇒ khoá giả ⇒ ô chỉ là chữ (fail-closed, RD-75).
// Phiếu chuyển kho theo StockTransfer/Detail (cùng lối mở `StockTransferEntry`), phiếu nhập kho theo StockReceipt/Detail (hộp xem phiếu của `StockReceiptEntry`), phiếu kiểm kê theo StockCount/Detail (màn `stock-count?id=`), giao dịch theo Folio/Detail (hộp của MOD-08).

import { roleKeyOf } from '@ui/base/object-history';
import type { RoleContextService } from '@core/services/role-context.service';
import type { StockDocumentKind } from '../stock.util';

const TARGET: Record<Exclude<StockDocumentKind, 'transfer'>, readonly [string, string]> = {
  receipt: ['StockReceipt', 'Detail'],
  count: ['StockCount', 'Detail'],
  transaction: ['Folio', 'Detail'],
};

/** Khoá quyền để mở chứng từ loại `kind`; `transferKey` = quyền StockTransfer/Detail đã tính bởi `StockTransferEntry`. */
export function documentRoleKey(roleContext: RoleContextService, kind: StockDocumentKind, transferKey: string): string {
  if (kind === 'transfer') return transferKey;
  const [controller, action] = TARGET[kind];
  return roleKeyOf(roleContext, controller, action) ?? `__no-role-${controller}-${action}__`;
}
