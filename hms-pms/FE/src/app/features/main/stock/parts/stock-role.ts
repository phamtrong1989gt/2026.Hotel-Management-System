// parts/stock-role.ts — khoá quyền của màn ĐÍCH khi một màn Kho dẫn sang màn Kho khác (A-200: mỗi màn là MỘT controller riêng — Stock · StockMovement · StockReconciliation · StockIntegrity).
// Màn nguồn KHÔNG mượn khoá của chính nó (`roleKey.Index` là quyền của controller NGUỒN): lấy khoá của controller ĐÍCH; RoleAction chưa có ⇒ khoá giả ⇒ nút / liên kết ẩn (fail-closed, RD-75).

import { roleKeyOf } from '@ui/base/object-history';
import type { RoleContextService } from '@core/services/role-context.service';

/** Khoá quyền `controller/action` của vai trò đang dùng; chưa đăng ký ⇒ `__no-role-<Controller>-<Action>__`. */
export function stockRoleKey(roleContext: RoleContextService, controller: string, action: string): string {
  return roleKeyOf(roleContext, controller, action) ?? `__no-role-${controller}-${action}__`;
}
