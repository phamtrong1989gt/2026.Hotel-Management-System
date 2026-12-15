// stock/stock-route.util.ts — đường dẫn CŨ của ba màn Kho đã đổi sang route PHẲNG (A-200, dev 2026-12-15 bỏ hàng tab chung; menu lõi sáng mục khi đường dẫn = route HOẶC bắt đầu bằng route + «/»,
// nên route con `stock/movement` làm sáng HAI mục ⇒ mỗi màn một route phẳng). Hàm thuần, KHÔNG import gì: nạp cùng `main.routes.ts` mà không kéo theo mã màn Kho.

/** Ba màn có route cũ dạng `stock/<màn>`; route mới là `stock-<màn>` (= RouterLink của controller StockMovement · StockReconciliation · StockIntegrity, script sso-130). */
export const STOCK_LEGACY_SCREENS: readonly string[] = ['movement', 'reconciliation', 'integrity'];

/**
 * Đổi `…/stock/movement|reconciliation|integrity[?truy vấn]` thành `…/stock-movement|stock-reconciliation|stock-integrity[?truy vấn]` — GIỮ NGUYÊN truy vấn (vd `?productId=7`, `?date=…&checkCode=NA-27`) và phần đầu đường dẫn
 * (`/manage/<vai trò>`). Đường dẫn không khớp ba màn trên (hoặc đã là route phẳng) ⇒ trả lại đúng chuỗi vào. Dùng cho ba route chuyển hướng cũ của `main.routes.ts` (bookmark, liên kết đã gửi, FixLink lưu từ trước).
 */
export function stockLegacyRouteUrl(url: string): string {
  const at = url.indexOf('?');
  const path = at < 0 ? url : url.slice(0, at);
  const rest = at < 0 ? '' : url.slice(at);
  const next = path.replace(/\/stock\/(movement|reconciliation|integrity)\/?$/, '/stock-$1');
  return next + rest;
}
