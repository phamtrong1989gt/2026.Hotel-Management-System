// sample.routes — BẢN MẪU UI của các màn phức tạp (chỉ FE, dữ liệu giả, chỉ bản dev). Chuẩn duy nhất: lõi `_bmad/custom/prompts/ui-design.prompt.md` «Bản mẫu sample». Tóm tắt:
//   • Khối giao diện nằm ở module thật (`features/<module>/<màn>/parts/`), trang mẫu import từ đó và chỉ giữ dữ liệu giả `<màn>.sample-data.ts`. Mẫu vẽ trước 2026-12-26 còn `parts/` riêng: giữ nguyên, chạm tới thì dời.
//   • Hai địa chỉ: `/sample/<màn>` (không cần đăng nhập, khung `sample-shell` — PUBLIC_SAMPLE_ROUTES, app.routes.ts nạp) và `/manage/<vai trò>/sample/<màn>` (khung app thật — SAMPLE_ROUTES, pages.routes.ts nạp).
//   • KHÔNG vào bản phát hành: angular.json (production, uat) thay tệp này bằng `sample.routes.off.ts`. Vì vậy mọi thứ của thư mục mẫu phải đi QUA tệp này; nơi khác nạp thẳng một tệp mẫu là mã mẫu lọt vào bản phát hành (`scripts/tests/sample-release.test.mjs`).
//   • Thư mục mẫu KHÔNG có `i18n/`: i18n-build gộp mọi `features/**/i18n` vào tệp dịch của cả bản phát hành. Nhãn mới đặt ở module thật (`features/main/<module>/i18n`); màn của lõi thì để trong mã như `report-view/report.sample-labels.ts`.
//   • KHÔNG BE / API / spec / quyền / menu; tệp ngoài `features/sample/**` KHÔNG import từ đây (fe-layout-lint UL35); hai route `sample` còn chốt `!environment.production` (canMatch).
import { Routes } from '@angular/router';
import { unsavedChangesGuard } from '@ui/dialogs/unsaved-changes/unsaved-changes.guard';
import { provideReportSampleLabels } from './report-view/report.sample-labels';

/** Các trang mẫu trong khung app thật: `/manage/<vai trò>/sample/<màn>`. */
export const SAMPLE_ROUTES: Routes = [
  // mỗi màn mẫu MỘT khối: { path: '<kebab màn>', loadComponent: () => import('./<kebab>/<kebab>.sample.component').then(c => c.<Pascal>SampleComponent), data: { breadcrumb: '' } }
  { path: 'reservation-today-work', loadComponent: () => import('./reservation-today-work/reservation-today-work.sample.component').then(c => c.ReservationTodayWorkSampleComponent), data: { breadcrumb: '' } },
  { path: 'folio-adjust-preview', loadComponent: () => import('./folio-adjust-preview/folio-adjust-preview.sample.component').then(c => c.FolioAdjustPreviewSampleComponent), data: { breadcrumb: '' } },
  { path: 'early-late-fee', loadComponent: () => import('./early-late-fee/early-late-fee.sample.component').then(c => c.EarlyLateFeeSampleComponent), data: { breadcrumb: '' } },
  { path: 'e-invoice-list', loadComponent: () => import('./e-invoice-list/e-invoice-list.sample.component').then(c => c.EInvoiceListSampleComponent), data: { breadcrumb: '' } },
  { path: 'tax-lookup-source', loadComponent: () => import('./tax-lookup-source/tax-lookup-source.sample.component').then(c => c.TaxLookupSourceSampleComponent), data: { breadcrumb: '' } },
  // Kênh bán Hotel Link (A-202, A-207): bốn màn.
  { path: 'channel-config', loadComponent: () => import('./channel-config/channel-config.sample.component').then(c => c.ChannelConfigSampleComponent), canDeactivate: [unsavedChangesGuard], data: { breadcrumb: '' } },
  { path: 'channel-order', loadComponent: () => import('./channel-order/channel-order.sample.component').then(c => c.ChannelOrderSampleComponent), data: { breadcrumb: '' } },
  { path: 'channel-sync', loadComponent: () => import('./channel-sync/channel-sync.sample.component').then(c => c.ChannelSyncSampleComponent), canDeactivate: [unsavedChangesGuard], data: { breadcrumb: '' } },
  { path: 'channel-stop-sell', loadComponent: () => import('./channel-stop-sell/channel-stop-sell.sample.component').then(c => c.ChannelStopSellSampleComponent), data: { breadcrumb: '' } },
  { path: 'hotel', loadComponent: () => import('./hotel/hotel.sample.component').then(c => c.HotelSampleComponent), data: { breadcrumb: '' } },
  // Quản lý báo cáo (lõi, D-CORE-206 đợt 3): xem báo cáo · quản lý báo cáo. Màn thật là module dùng chung của lõi.
  { path: 'report-view', providers: [provideReportSampleLabels()], loadComponent: () => import('./report-view/report-view.sample.component').then(c => c.ReportViewSampleComponent), data: { breadcrumb: '' } },
  { path: 'report-manage', providers: [provideReportSampleLabels()], loadComponent: () => import('./report-manage/report-manage.sample.component').then(c => c.ReportManageSampleComponent), data: { breadcrumb: '' } },
];

/** Cùng các trang mẫu, mở KHÔNG đăng nhập ở `/sample/<màn>` trong khung `sample-shell` (danh sách mẫu bên trái). */
export const PUBLIC_SAMPLE_ROUTES: Routes = [
  { path: '', loadComponent: () => import('./sample-shell.component').then(c => c.SampleShellComponent), children: SAMPLE_ROUTES },
];
