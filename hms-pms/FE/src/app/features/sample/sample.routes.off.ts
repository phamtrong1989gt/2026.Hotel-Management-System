import { Routes } from '@angular/router';

/**
 * Bảng route bản mẫu RỖNG — bản thay thế dùng trong bản PHÁT HÀNH (cấu hình `production` / `uat` ở angular.json → fileReplacements:
 * `sample.routes.ts` → tệp này). Lý do (dev 2026-12-26: «sample không build»): chỉ chặn route bằng `canMatch: !environment.production` thì mã bản mẫu
 * vẫn nằm trong bản phát hành. Thay bằng bảng rỗng thì mọi trang mẫu + dữ liệu giả rơi khỏi đồ thị module của bản phát hành —
 * ở dev (development / agent / linked / gateway) vẫn đầy đủ. Cùng cách với doc-v3 (`doc-v3.routes.off.ts`).
 *
 * Giữ ĐÚNG hai tên export như `sample.routes.ts`: `pages.routes.ts` và `app.routes.ts` không cần đổi.
 * Tệp này KHÔNG import gì từ thư mục mẫu (nếu import thì kéo lại mã mẫu vào bản build).
 */
export const SAMPLE_ROUTES: Routes = [];
export const PUBLIC_SAMPLE_ROUTES: Routes = [];
