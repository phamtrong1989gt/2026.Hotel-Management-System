import { Routes } from '@angular/router';
import { PagesComponent } from './pages.component';
import { CATEGORY_ROUTES } from '@modules/category/category.routes';
import { ACCOUNT_ROUTES } from '@modules/identity/account/account.routes';
import { NOTIFICATION_ROUTES } from '@modules/notification/notification.routes';
import { AUDIT_LOG_ROUTES } from '@modules/audit-log/audit-log.routes';
import { PLATFORM_ROUTES } from '@modules/platform/platform.routes';
import { OPERATIONS_ROUTES } from '@modules/operations/operations.routes';
import { REPORT_CENTER_ROUTES } from '@modules/report-center/report-center.routes';
import { MAIN_ROUTES } from './main/main.routes';
import { environment } from '../../environments/environment';

/** Module MẪU UI `features/sample` (chỉ FE, dữ liệu giả) — CHỈ khớp ngoài production, giống `/doc-v3` ở app.routes.ts; mã mẫu rời bản phát hành nhờ angular.json thay `sample.routes.ts` bằng `sample.routes.off.ts`. */
const sampleOnlyInDev = () => !environment.production;

/**
 * Bảng route con của khung `PagesComponent` (cha `manage/:roleCode` có AuthGuard ở app.routes.ts).
 * KHÔNG sửa tệp này khi thêm màn nghiệp vụ PMS: mọi màn của module nghiệp vụ App.Modules.PMS khai ở `features/main/main.routes.ts` (MAIN_ROUTES) — xem README.md của FE.
 */
export const routes: Routes = [
  {
    path: '',
    component: PagesComponent,
    children: [
      {
        // TRANG ĐÍCH sau đăng nhập / đổi vai trò / "về trang đầu" = Bàn làm việc: logic của CORE (vai trò đang dùng + bản đồ chức năng theo quyền; menu do SSO trả theo
        // adm.RoleController đã đăng ký cho PMS) — vai trò nào cũng mở được; HÌNH THỨC giống Bàn làm việc của SSO (PmsHomeComponent kế thừa AccountHomeComponent, dev 2026-12-17).
        path: '',
        loadComponent: () => import('./shared/home/pms-home.component').then(c => c.PmsHomeComponent),
        data: { breadcrumb: '' }
      },
      // ⭐ Account (sau đăng nhập) = module chung (@modules/identity/account)
      ...ACCOUNT_ROUTES,
      // ⭐ Category (Đơn vị · Tỉnh · Phường/Xã · Quốc gia; ở Linked chỉ-xem) = module chung (@modules/category)
      ...CATEGORY_ROUTES,
      // Messaging administration (provider, route, template, delivery audit).
      ...NOTIFICATION_ROUTES,
      // Nhật ký hành động (adm.Log) — chỉ đọc
      ...AUDIT_LOG_ROUTES,
      ...PLATFORM_ROUTES,     // Platform (cấu hình hệ thống, bảo trì, thương hiệu)
      ...OPERATIONS_ROUTES,   // Operations (giám sát, lịch sử thay đổi, thống kê, cảnh báo)
      ...REPORT_CENTER_ROUTES, // Báo cáo (xem theo loại) + Quản lý báo cáo (D-CORE-206): route report-center · report-setup, khớp RouterLink đăng ký ở SSO (sso-133)
      // KHÔNG có STORAGE_EXPLORER_ROUTES: vỏ mới chưa lưu tệp qua File API nên chưa cần Kho lưu trữ — muốn thêm: khai `storage-explorer` ở fe-app.json → sharedModules rồi trải route vào đây (import { STORAGE_EXPLORER_ROUTES } from '@modules/storage-explorer/storage-explorer.routes').
      // Màn của module nghiệp vụ dự án App.Modules.PMS: MỌI màn khai ở features/main/main.routes.ts (MAIN_ROUTES) — KHÔNG khai thẳng ở đây (nhiều module sinh song song không được cùng sửa tệp này).
      ...MAIN_ROUTES,
      {
        // Bản mẫu UI vẽ trước bằng FE thật (dev chốt 2026-12-06) — không vào menu, không qua quyền, production không khớp (rơi xuống '**').
        path: 'sample',
        canMatch: [sampleOnlyInDev],
        loadChildren: () => import('./sample/sample.routes').then(r => r.SAMPLE_ROUTES),
        data: { breadcrumb: '' }
      },
      {
        // Trang giới thiệu (khung trống — không nội dung; dựng nội dung theo dự án ở landing-page.component.ts).
        path: 'landing-page',
        loadComponent: () => import('./landing-page/landing-page.component').then(c => c.LandingPageComponent),
        data: { breadcrumb: '' }
      },
      {
        // Màn không còn hoặc gõ sai → về Bàn làm việc của vai trò đang chọn (không khớp route thì spinner toàn màn quay mãi). PHẢI đứng CUỐI children.
        path: '**',
        redirectTo: ''
      }
    ]
  }
];
