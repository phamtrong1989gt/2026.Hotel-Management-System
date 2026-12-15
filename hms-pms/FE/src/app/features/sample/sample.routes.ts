// sample.routes — MODULE MẪU UI (chỉ FE, chỉ môi trường dev) — dev chốt 2026-12-06, phiếu lõi `_bmad/_pending/2026-12-06_PMS_ban-mau-ui-module-sample-fe`.
// Vẽ trước màn phức tạp bằng control / lớp / token lõi thật + DỮ LIỆU GIẢ (`<màn>/<màn>.sample-data.ts`), chạy trong khung app thật (`/manage/<vai trò>/sample/<màn>`),
// KHÔNG BE / API / spec / quyền / menu. Dev «chốt UI» ⇒ chuyển `parts/` sang module thật, nối dữ liệu thật, XOÁ thư mục mẫu của màn đó.
// Luật: tệp ngoài `features/sample/**` KHÔNG import từ đây; route chỉ khớp khi `!environment.production` (canMatch ở pages.routes.ts).
import { Routes } from '@angular/router';

export const SAMPLE_ROUTES: Routes = [
  // mỗi màn mẫu MỘT khối: { path: '<kebab màn>', loadComponent: () => import('./<kebab>/<kebab>.sample.component').then(c => c.<Pascal>SampleComponent), data: { breadcrumb: '' } }
  { path: 'folio-adjust-preview', loadComponent: () => import('./folio-adjust-preview/folio-adjust-preview.sample.component').then(c => c.FolioAdjustPreviewSampleComponent), data: { breadcrumb: '' } },
  { path: 'early-late-fee', loadComponent: () => import('./early-late-fee/early-late-fee.sample.component').then(c => c.EarlyLateFeeSampleComponent), data: { breadcrumb: '' } },
  { path: 'e-invoice-list', loadComponent: () => import('./e-invoice-list/e-invoice-list.sample.component').then(c => c.EInvoiceListSampleComponent), data: { breadcrumb: '' } },
  { path: 'tax-lookup-source', loadComponent: () => import('./tax-lookup-source/tax-lookup-source.sample.component').then(c => c.TaxLookupSourceSampleComponent), data: { breadcrumb: '' } },
];
