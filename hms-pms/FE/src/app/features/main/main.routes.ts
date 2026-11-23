// main.routes — route của MODULE NGHIỆP VỤ App.Modules.PMS (module chính, tên logic `Main`, D1 của khung FE). features/pages.routes.ts CHỈ mount `...MAIN_ROUTES`; mỗi màn mới của Main thêm MỘT khối ở đây
// (cùng khuôn CATEGORY_ROUTES của lõi). Vỏ mới CHƯA có màn nghiệp vụ nào ⇒ mảng rỗng; `/gen-module` thêm khối cho từng module sinh ra.
//
// QUY ƯỚC:
//   • `path` = kebab của tên controller = RouterLink của adm.RoleController đã đăng ký ở SSO / script seed quyền — ĐỔI path là làm menu mất màn.
//   • Mỗi route MỘT đối tượng `{ path: '<kebab>', loadComponent: () => import('./<kebab>/<kebab>.component').then(c => c.<Pascal>Component), data: { breadcrumb: '' } }`
//     (hoặc `loadChildren: () => import('./<kebab>/<kebab>.routes').then(r => r.<UPPER_SNAKE>_ROUTES)` khi màn có route con).
//   • KHÔNG route `:id` / `create` / `edit` (hộp Thêm / Sửa là dialog mở từ danh sách).
//   • Khi nhiều module sinh SONG SONG: mỗi module một khối bao bằng hai dòng chú thích `// ── module NN <Tên> ──` … `// ── hết module NN ──`, chỉ sửa BÊN TRONG khối của mình, cách khối kề ≥ 2 dòng
//     không đổi để gộp nhánh không xung đột.
// Đứng TRƯỚC route '**' của pages.routes.ts (đã đảm bảo ở nơi mount).
import { Routes } from '@angular/router';

export const MAIN_ROUTES: Routes = [
  // (chưa có màn nghiệp vụ nào — /gen-module sẽ thêm khối ở đây)


  // ── module 01 GuestClass ──
  {
    path: 'guest-class',   // = RouterLink của adm.RoleController GuestClass (script sso-058) — KHÔNG đổi
    loadComponent: () => import('./guest-class/guest-class.component').then(c => c.GuestClassComponent),
    data: { breadcrumb: '' }
  },
  // ── hết module 01 ──


  // ── module 02 MeasureUnit ──
  {
    path: 'measure-unit',   // = RouterLink của adm.RoleController MeasureUnit (script sso-059) — KHÔNG đổi
    loadComponent: () => import('./measure-unit/measure-unit.component').then(c => c.MeasureUnitComponent),
    data: { breadcrumb: '' }
  },
  // ── hết module 02 ──


  // ── module 03 BookingStatus ──
  {
    path: 'booking-status',   // = RouterLink của adm.RoleController BookingStatus (script sso-060) — KHÔNG đổi
    loadComponent: () => import('./booking-status/booking-status.component').then(c => c.BookingStatusComponent),
    data: { breadcrumb: '' }
  },
  // ── hết module 03 ──


  // ── module 04 AdvancedNote ──
  {
    path: 'advanced-note',   // = RouterLink của adm.RoleController AdvancedNote (script sso-069) — KHÔNG đổi
    loadComponent: () => import('./advanced-note/advanced-note.component').then(c => c.AdvancedNoteComponent),
    data: { breadcrumb: '' }
  },
  // ── hết module 04 ──


  // ── module 05 ComplaintCategory ──
  {
    path: 'complaint-category',   // = RouterLink của adm.RoleController ComplaintCategory (script sso-062) — KHÔNG đổi
    loadComponent: () => import('./complaint-category/complaint-category.component').then(c => c.ComplaintCategoryComponent),
    data: { breadcrumb: '' }
  },
  // ── hết module 05 ──


  // ── module 06 PaymentMethod ──
  {
    path: 'payment-method',   // = RouterLink của adm.RoleController PaymentMethod (script sso-063) — KHÔNG đổi
    loadComponent: () => import('./payment-method/payment-method.component').then(c => c.PaymentMethodComponent),
    data: { breadcrumb: '' }
  },
  // ── hết module 06 ──


  // ── module 07 Hotel ──
  {
    path: 'hotel',   // = RouterLink của adm.RoleController Hotel (script sso-064) — KHÔNG đổi
    loadComponent: () => import('./hotel/hotel.component').then(c => c.HotelComponent),
    data: { breadcrumb: '' }
  },
  // ── hết module 07 ──


  // ── module 08 Zone ──
  {
    path: 'zone',   // = RouterLink của adm.RoleController Zone (script sso-066) — KHÔNG đổi
    loadComponent: () => import('./zone/zone.component').then(c => c.ZoneComponent),
    data: { breadcrumb: '' }
  },
  // ── hết module 08 ──


  // ── module 09 Floor ──
  {
    path: 'floor',   // = RouterLink của adm.RoleController Floor (script sso-070) — KHÔNG đổi
    loadComponent: () => import('./floor/floor.component').then(c => c.FloorComponent),
    data: { breadcrumb: '' }
  },
  // ── hết module 09 ──


  // ── module 10 RoomType ──
  {
    path: 'room-type',   // = RouterLink của adm.RoleController RoomType (script sso-067) — KHÔNG đổi
    loadComponent: () => import('./room-type/room-type.component').then(c => c.RoomTypeComponent),
    data: { breadcrumb: '' }
  },
  // ── hết module 10 ──


  // ── module 11 Room ──
  {
    path: 'room',   // = RouterLink của adm.RoleController Room (script sso-073) — KHÔNG đổi; hai khối con RoomConnection / RoomAdvancedNote nằm trong hộp Sửa, KHÔNG route riêng
    loadComponent: () => import('./room/room.component').then(c => c.RoomComponent),
    data: { breadcrumb: '' }
  },
  // ── hết module 11 ──


  // ── module 13 ServiceType ──
  {
    path: 'service-type',   // = RouterLink của adm.RoleController ServiceType (script sso-068) — KHÔNG đổi
    loadComponent: () => import('./service-type/service-type.component').then(c => c.ServiceTypeComponent),
    data: { breadcrumb: '' }
  },
  // ── hết module 13 ──


  // ── module 14 Warehouse ──
  {
    path: 'warehouse',   // = RouterLink của adm.RoleController Warehouse (script sso-071) — KHÔNG đổi
    loadComponent: () => import('./warehouse/warehouse.component').then(c => c.WarehouseComponent),
    data: { breadcrumb: '' }
  },
  // ── hết module 14 ──


  // ── module 15 Service ──
  {
    path: 'service',   // = RouterLink của adm.RoleController Service (script sso-072) — KHÔNG đổi
    loadComponent: () => import('./service/service.component').then(c => c.ServiceComponent),
    data: { breadcrumb: '' }
  },
  {
    path: 'hotel-service-binding',   // = RouterLink của adm.RoleController HotelServiceBinding (script sso-072) — KHÔNG đổi
    loadComponent: () => import('./hotel-service-binding/hotel-service-binding.component').then(c => c.HotelServiceBindingComponent),
    data: { breadcrumb: '' }
  },
  // ── hết module 15 ──

  // ── module 17 TaxAndServiceCharge ──
  {
    path: 'tax-and-service-charge',   // = RouterLink của adm.RoleController TaxAndServiceCharge (script sso-075) — KHÔNG đổi
    loadComponent: () => import('./tax-and-service-charge/tax-and-service-charge.component').then(c => c.TaxAndServiceChargeComponent),
    data: { breadcrumb: '' }
  },
  // ── hết module 17 ──

  // ── module 18 PartnerGroup ──
  {
    path: 'partner-group',   // = RouterLink của adm.RoleController PartnerGroup (script sso-076) — KHÔNG đổi
    loadComponent: () => import('./partner-group/partner-group.component').then(c => c.PartnerGroupComponent),
    data: { breadcrumb: '' }
  },
  // ── hết module 18 ──


  // ── module 25 ShiftDefinition ──
  {
    path: 'shift-definition',   // = RouterLink của adm.RoleController ShiftDefinition (script sso-077) — KHÔNG đổi
    loadComponent: () => import('./shift-definition/shift-definition.component').then(c => c.ShiftDefinitionComponent),
    data: { breadcrumb: '' }
  },
  // ── hết module 25 ──

];
