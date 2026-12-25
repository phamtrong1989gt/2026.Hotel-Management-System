// sample.routes — MODULE MẪU UI (chỉ FE, chỉ môi trường dev) — dev chốt 2026-12-06, phiếu lõi `_bmad/_pending/2026-12-06_PMS_ban-mau-ui-module-sample-fe`.
// Vẽ trước màn phức tạp bằng control / lớp / token lõi thật + DỮ LIỆU GIẢ (`<màn>/<màn>.sample-data.ts`), chạy ở hai đường: `/sample/<màn>` (không cần đăng nhập, khung `sample-shell`) và `/manage/<vai trò>/sample/<màn>` (khung app thật),
// KHÔNG BE / API / spec / quyền / menu. Dev «chốt UI» ⇒ chuyển `parts/` sang module thật, nối dữ liệu thật, XOÁ thư mục mẫu của màn đó.
// Luật: tệp ngoài `features/sample/**` KHÔNG import từ đây; route chỉ khớp khi `!environment.production` (canMatch ở app.routes.ts và pages.routes.ts).
import { Routes } from '@angular/router';
import { unsavedChangesGuard } from '@ui/dialogs/unsaved-changes/unsaved-changes.guard';

export const SAMPLE_ROUTES: Routes = [
  // mỗi màn mẫu MỘT khối: { path: '<kebab màn>', loadComponent: () => import('./<kebab>/<kebab>.sample.component').then(c => c.<Pascal>SampleComponent), data: { breadcrumb: '' } }
  { path: 'folio-adjust-preview', loadComponent: () => import('./folio-adjust-preview/folio-adjust-preview.sample.component').then(c => c.FolioAdjustPreviewSampleComponent), data: { breadcrumb: '' } },
  { path: 'early-late-fee', loadComponent: () => import('./early-late-fee/early-late-fee.sample.component').then(c => c.EarlyLateFeeSampleComponent), data: { breadcrumb: '' } },
  { path: 'e-invoice-list', loadComponent: () => import('./e-invoice-list/e-invoice-list.sample.component').then(c => c.EInvoiceListSampleComponent), data: { breadcrumb: '' } },
  { path: 'tax-lookup-source', loadComponent: () => import('./tax-lookup-source/tax-lookup-source.sample.component').then(c => c.TaxLookupSourceSampleComponent), data: { breadcrumb: '' } },
  // Kênh bán Hotel Link (A-202, A-207): bốn màn.
  { path: 'channel-config', loadComponent: () => import('./channel-config/channel-config.sample.component').then(c => c.ChannelConfigSampleComponent), canDeactivate: [unsavedChangesGuard], data: { breadcrumb: '' } },
  { path: 'channel-order', loadComponent: () => import('./channel-order/channel-order.sample.component').then(c => c.ChannelOrderSampleComponent), data: { breadcrumb: '' } },
  { path: 'channel-sync', loadComponent: () => import('./channel-sync/channel-sync.sample.component').then(c => c.ChannelSyncSampleComponent), canDeactivate: [unsavedChangesGuard], data: { breadcrumb: '' } },
  { path: 'channel-stop-sell', loadComponent: () => import('./channel-stop-sell/channel-stop-sell.sample.component').then(c => c.ChannelStopSellSampleComponent), data: { breadcrumb: '' } },
  // Quản lý báo cáo (lõi, D-CORE-206 đợt 3): xem báo cáo · quản lý báo cáo. Màn thật là module dùng chung của lõi.
  { path: 'report-view', loadComponent: () => import('./report-view/report-view.sample.component').then(c => c.ReportViewSampleComponent), data: { breadcrumb: '' } },
  { path: 'report-manage', loadComponent: () => import('./report-manage/report-manage.sample.component').then(c => c.ReportManageSampleComponent), data: { breadcrumb: '' } },
];
