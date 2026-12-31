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
import { inject } from '@angular/core';
import { ActivatedRouteSnapshot, Router, RouterStateSnapshot, Routes } from '@angular/router';
import { unsavedChangesGuard } from '@ui/dialogs/unsaved-changes/unsaved-changes.guard';
import { shiftCashUrl, shiftRequestsUrl } from './shift/shift.util';
import { declarationRedirectUrl } from './declaration/declaration.util';
import { stockCountApproveUrl } from './stock-count/stock-count.util';
import { stockLegacyRouteUrl } from './stock/stock-route.util';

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

  // ── module 16 Product ──
  {
    path: 'product',   // = RouterLink của adm.RoleController Product (script sso-078) — KHÔNG đổi
    loadComponent: () => import('./product/product.component').then(c => c.ProductComponent),
    data: { breadcrumb: '' }
  },
  // ── hết module 16 ──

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

  // ── module 19 Partner ──
  {
    path: 'partner',   // = RouterLink của adm.RoleController Partner (script sso-079) — KHÔNG đổi
    loadComponent: () => import('./partner/partner.component').then(c => c.PartnerComponent),
    data: { breadcrumb: '' }
  },
  // ── hết module 19 ──

  // ── module 20 Customer ──
  {
    path: 'customer',   // = RouterLink của adm.RoleController Customer (script sso-081) — KHÔNG đổi
    loadComponent: () => import('./customer/customer.component').then(c => c.CustomerComponent),
    data: { breadcrumb: '' }
  },
  // ── hết module 20 ──


  // ── module 21 TicketPriceForDay ──
  {
    path: 'ticket-price-for-day',   // = RouterLink của adm.RoleController TicketPriceForDay (script sso-083) — KHÔNG đổi
    loadComponent: () => import('./ticket-price-for-day/ticket-price-for-day.component').then(c => c.TicketPriceForDayComponent),
    data: { breadcrumb: '' }
  },
  // ── hết module 21 ──


  // ── module 22 TicketPriceForHour ──
  {
    path: 'ticket-price-for-hour',   // = RouterLink của adm.RoleController TicketPriceForHour (script sso-084) — KHÔNG đổi
    loadComponent: () => import('./ticket-price-for-hour/ticket-price-for-hour.component').then(c => c.TicketPriceForHourComponent),
    data: { breadcrumb: '' },
    canDeactivate: [unsavedChangesGuard],   // rời trang khi còn giá đã gõ chưa lưu ⇒ hỏi (guard của lõi)
  },
  // ── hết module 22 ──


  // ── module 23 TicketPriceEarlyLate ──
  {
    path: 'ticket-price-early-late',   // = RouterLink của adm.RoleController TicketPriceEarlyLate (script sso-085) — KHÔNG đổi
    loadComponent: () => import('./ticket-price-early-late/ticket-price-early-late.component').then(c => c.TicketPriceEarlyLateComponent),
    data: { breadcrumb: '' },
    canDeactivate: [unsavedChangesGuard],   // rời trang khi còn giá đã gõ chưa lưu ⇒ hỏi (guard của lõi)
  },
  // ── hết module 23 ──


  // ── module 24 NightAudit ──
  {
    path: 'night-audit',   // = RouterLink của adm.RoleController NightAudit (script sso-080) — KHÔNG đổi; trang «Ngày hệ thống» (F-11-01 M1); Đóng ngày · Mở lại ngày · Nhật ký · Sửa ngày · Rà soát đều mở HỘP trên trang
    loadComponent: () => import('./night-audit/night-audit.component').then(c => c.NightAuditComponent),
    data: { breadcrumb: '' }
  },
  // ── hết module 24 ──


  // ── module 25 ShiftDefinition ──
  {
    path: 'shift-definition',   // = RouterLink của adm.RoleController ShiftDefinition (script sso-077) — KHÔNG đổi
    loadComponent: () => import('./shift-definition/shift-definition.component').then(c => c.ShiftDefinitionComponent),
    data: { breadcrumb: '' }
  },
  // ── hết module 25 ──

  // ── module 36 DeclarationSetting ──
  {
    path: 'declaration-setting',   // = RouterLink của adm.RoleController DeclarationSetting (script sso-087) — KHÔNG đổi
    loadComponent: () => import('./declaration-setting/declaration-setting.component').then(c => c.DeclarationSettingComponent),
    canDeactivate: [(page: import('./declaration-setting/declaration-setting.component').DeclarationSettingComponent) => page.canLeave()],   // rời trang khi còn sửa dở ⇒ hỏi bỏ thay đổi (F-07-05)
    data: { breadcrumb: '' }
  },
  // ── hết module 36 ──

  // ── module 40 StockTransfer ──
  {
    path: 'stock-transfer',   // = RouterLink của adm.RoleController StockTransfer (script sso-088) — KHÔNG đổi
    loadComponent: () => import('./stock-transfer/stock-transfer.component').then(c => c.StockTransferComponent),
    data: { breadcrumb: '' }
  },
  // ── hết module 40 ──
  // ── StockReceipt (MOD-12 · F-12-03; #28 Phiếu nhập kho) ──
  {
    path: 'stock-receipt',   // = RouterLink của adm.RoleController StockReceipt (script sso của #28) — KHÔNG đổi
    loadComponent: () => import('./stock-receipt/stock-receipt.component').then(c => c.StockReceiptComponent),
    data: { breadcrumb: '' }
  },
  // ── hết StockReceipt ──


  // ── module 38 Stock (MOD-12 · F-12-01, F-12-02, F-12-03, F-12-05) ──
  {
    path: 'stock',   // = RouterLink của adm.RoleController Stock (script sso-106) — KHÔNG đổi; M1 «Tồn kho»
    loadComponent: () => import('./stock/stock.component').then(c => c.StockComponent),
    data: { breadcrumb: '' }
  },
  {
    path: 'stock-movement',   // = RouterLink của adm.RoleController StockMovement (script sso-130; A-200 tách từ Stock) — KHÔNG đổi; M2 «Sổ biến động» (+ hộp M3, quyền Detail); = đích FixLink `/main/stock-movement` của BE
    loadComponent: () => import('./stock/movement/stock-movement.component').then(c => c.StockMovementComponent),
    data: { breadcrumb: '' }
  },
  {
    path: 'stock-reconciliation',   // = RouterLink của adm.RoleController StockReconciliation (script sso-130) — KHÔNG đổi; M5 «Đối soát kho» (dòng kho tự sinh, + hộp M6, quyền Detail)
    loadComponent: () => import('./stock/reconciliation/stock-reconciliation.component').then(c => c.StockReconciliationComponent),
    data: { breadcrumb: '' }
  },
  {
    path: 'stock-integrity',   // = RouterLink của adm.RoleController StockIntegrity (script sso-130) — KHÔNG đổi; M7 «Kiểm toàn vẹn kho» (+ hộp M8)
    loadComponent: () => import('./stock/integrity/stock-integrity.component').then(c => c.StockIntegrityComponent),
    data: { breadcrumb: '' }
  },
  // Ba đường dẫn CŨ (route con của `stock`) → route phẳng mới, GIỮ truy vấn (bookmark, liên kết đã gửi, FixLink lưu trước A-200). Không phải mục menu nào ⇒ không làm sáng thêm mục.
  {
    path: 'stock/movement',
    canActivate: [(_route: ActivatedRouteSnapshot, state: RouterStateSnapshot) => inject(Router).parseUrl(stockLegacyRouteUrl(state.url))],
    children: []
  },
  {
    path: 'stock/reconciliation',
    canActivate: [(_route: ActivatedRouteSnapshot, state: RouterStateSnapshot) => inject(Router).parseUrl(stockLegacyRouteUrl(state.url))],
    children: []
  },
  {
    path: 'stock/integrity',
    canActivate: [(_route: ActivatedRouteSnapshot, state: RouterStateSnapshot) => inject(Router).parseUrl(stockLegacyRouteUrl(state.url))],
    children: []
  },
  // ── hết module 38 ──

  // ── module 39 StockCount (MOD-12 · F-12-04, F-12-06) ──
  {
    path: 'stock-count',   // = RouterLink của adm.RoleController StockCount (script sso-113) — KHÔNG đổi; M1 «Danh sách phiếu kiểm kê»; = đích lối sửa NA-27 `/main/stock-count?id=` (phiếu Nháp)
    loadComponent: () => import('./stock-count/stock-count.component').then(c => c.StockCountComponent),
    data: { breadcrumb: '' }
  },
  {
    path: 'stock-count/approve',   // đường dẫn cũ của danh sách duyệt (đã gộp vào M1); đích lối sửa NA-27 và liên kết từ màn tồn kho — chuyển hướng: không ?id= ⇒ lọc Chờ duyệt, có ?id= ⇒ mở đúng phiếu
    canActivate: [(_route: ActivatedRouteSnapshot, state: RouterStateSnapshot) => inject(Router).parseUrl(stockCountApproveUrl(state.url))],
    children: []
  },
  // ── hết module 39 ──

  // ── module 26 Shift (MOD-10 · F-10-01…06, đợt 1) ──
  {
    path: 'shift',   // = RouterLink của adm.RoleController Shift (script sso-094) — KHÔNG đổi
    loadComponent: () => import('./shift/shift.component').then(c => c.ShiftComponent),
    data: { breadcrumb: '' }
  },
  {
    path: 'shift/close-requests',   // đường dẫn cũ của «Yêu cầu đóng ca» (Đóng ngày NA-08) → tab «Chờ duyệt» của trang Ca làm việc, giữ ?shiftId=
    canActivate: [(_route: ActivatedRouteSnapshot, state: RouterStateSnapshot) => inject(Router).parseUrl(shiftRequestsUrl(state.url))],
    children: []
  },
  // ── hết module 26 ──

  // ── module 27 ShiftCashMovement (MOD-10 · F-10-08, A-112, A-181) — không còn trang riêng: mọi việc ở «Ca làm việc»; hai đường dẫn cũ chuyển về đó ──
  {
    path: 'shift-cash-movement',
    canActivate: [(_route: ActivatedRouteSnapshot, state: RouterStateSnapshot) => inject(Router).parseUrl(shiftCashUrl(state.url))],
    children: []
  },
  {
    path: 'shift-cash-movement/pending',
    canActivate: [(_route: ActivatedRouteSnapshot, state: RouterStateSnapshot) => inject(Router).parseUrl(shiftCashUrl(state.url))],
    children: []
  },
  // ── hết module 27 ──

  // ── module 28 Reservation (MOD-06 · F-06-01, 02, 03, 05, 09 — ĐỢT 1) ──
  {
    path: 'reservation',   // = RouterLink của adm.RoleController Reservation (script sso-095) — KHÔNG đổi
    loadComponent: () => import('./reservation/reservation.component').then(c => c.ReservationComponent),
    data: { breadcrumb: '' }
  },
  // ── hết module 28 ──

  // ── module 29 RoomPlan (MOD-05 · F-05-01, 02, 04 — Sơ đồ phòng, A-119) ──
  {
    path: 'room-plan',   // = RouterLink của adm.RoleController RoomPlan (script sso-107) — KHÔNG đổi; menu «Nghiệp vụ ▸ Lễ tân ▸ Sơ đồ phòng»
    loadComponent: () => import('./room-plan/room-plan.component').then(c => c.RoomPlanComponent),
    data: { breadcrumb: '' }
  },
  // ── hết module 29 ──

  // ── module 30 Housekeeping (MOD-05 · F-05-03, A-117) ──
  {
    path: 'housekeeping',   // = RouterLink của adm.RoleController Housekeeping (script sso-105) — KHÔNG đổi; điểm vào M1–M4 tới khi có Lịch / Bảng phòng
    loadComponent: () => import('./housekeeping/housekeeping.component').then(c => c.HousekeepingComponent),
    data: { breadcrumb: '' }
  },
  // ── hết module 30 ──

  // ── module 31 Folio (MOD-08 · F-08-01, 02, 03, 04, 10 — ĐỢT 1, A-110) ──
  {
    path: 'folio',   // = RouterLink của adm.RoleController Folio (script sso-098) — KHÔNG đổi; màn chọn đơn → M1 «Màn Folio của đơn» (hộp toàn màn hình)
    loadComponent: () => import('./folio/folio.component').then(c => c.FolioComponent),
    data: { breadcrumb: '' }
  },
  // ── hết module 31 ──

  // ── module 32 PartnerReceipt (MOD-08 · F-08-11 Thu công nợ đối tác — A-115) ──
  {
    path: 'partner-receipt',   // = RouterLink của adm.RoleController PartnerReceipt (script sso-103) — KHÔNG đổi; M1 «Danh sách công nợ đối tác»
    loadComponent: () => import('./partner-receipt/partner-receipt.component').then(c => c.PartnerReceiptComponent),
    data: { breadcrumb: '' }
  },
  // ── hết module 32 ──

  // ── module 33 EInvoiceProvider ──
  {
    path: 'einvoice-provider',   // = RouterLink của adm.RoleController EInvoiceProvider (script sso-089) — KHÔNG đổi
    loadComponent: () => import('./einvoice-provider/einvoice-provider.component').then(c => c.EInvoiceProviderComponent),
    canDeactivate: [(page: import('./einvoice-provider/einvoice-provider.component').EInvoiceProviderComponent) => page.canLeave()],   // rời trang khi thiết lập còn sửa dở ⇒ hỏi bỏ thay đổi
    data: { breadcrumb: '' }
  },
  {
    path: 'einvoice-tax-rate-map',   // = RouterLink của adm.RoleController EInvoiceTaxRateMap (script sso-089) — KHÔNG đổi
    loadComponent: () => import('./einvoice-tax-rate-map/einvoice-tax-rate-map.component').then(c => c.EInvoiceTaxRateMapComponent),
    data: { breadcrumb: '' }
  },
  // ── hết module 33 ──

  // ── module 49 ChannelConfig ──
  {
    path: 'channel-config',   // = RouterLink của adm.RoleController ChannelConfig
    loadComponent: () => import('./channel-config/channel-config.component').then(c => c.ChannelConfigComponent),
    canDeactivate: [unsavedChangesGuard],   // rời trang khi còn sửa dở ⇒ hỏi bỏ thay đổi (guard của lõi)
    data: { breadcrumb: '' }
  },
  // ── hết module 49 ──

  // ── module 50 ChannelOrder ──
  {
    path: 'channel-order',   // = RouterLink của adm.RoleController ChannelOrder — màn «Đơn từ Hotel Link», quyền Index
    loadComponent: () => import('./channel-order/channel-order.component').then(c => c.ChannelOrderComponent),
    data: { breadcrumb: '' }
  },
  // ── hết module 50 ──

  // ── module 51 ChannelSync ──
  {
    path: 'channel-sync',   // = RouterLink của adm.RoleController ChannelSync — màn «Đồng bộ phòng trống», quyền Index
    loadComponent: () => import('./channel-sync/channel-sync.component').then(c => c.ChannelSyncComponent),
    canDeactivate: [unsavedChangesGuard],   // còn số sửa chưa đẩy ⇒ hỏi (guard của lõi)
    data: { breadcrumb: '' }
  },
  // ── hết module 51 ──

  // ── module 44 NotificationSetting ──
  {
    path: 'notification-setting',   // = RouterLink của adm.RoleController NotificationSetting (script sso-092) — KHÔNG đổi
    loadComponent: () => import('./notification-setting/notification-setting.component').then(c => c.NotificationSettingComponent),
    canDeactivate: [unsavedChangesGuard],   // rời trang khi còn sửa dở ⇒ hỏi bỏ thay đổi (guard của lõi)
    data: { breadcrumb: '' }
  },
  // ── hết module 44 ──

  // ── module 42 NotificationTemplate ──
  {
    path: 'notification-template',   // = RouterLink của adm.RoleController NotificationTemplate (script sso-091) — KHÔNG đổi
    loadComponent: () => import('./notification-template/notification-template.component').then(c => c.NotificationTemplateComponent),
    data: { breadcrumb: '' }
  },
  // ── hết module 42 ──

  // ── module 43 NotificationRule ──
  {
    path: 'notification-rule',   // = RouterLink của adm.RoleController NotificationRule (script sso-093) — KHÔNG đổi
    loadComponent: () => import('./notification-rule/notification-rule.component').then(c => c.NotificationRuleComponent),
    data: { breadcrumb: '' }
  },
  // ── hết module 43 ──

  // ── module 37 Declaration (MOD-07 · F-07-01, 02, 03, 04, 06, 07 — A-120) ──
  {
    path: 'declaration',   // = RouterLink của adm.RoleController Declaration (script sso-108) — KHÔNG đổi; màn gộp «Khai báo lưu trú»; đích FixLink NA-05 / NA-31 `/main/declaration?…`
    loadComponent: () => import('./declaration/declaration.component').then(c => c.DeclarationComponent),
    data: { breadcrumb: '' }
  },
  // Đường của các màn cũ (đợt gộp 2026-12-13, decisions #22–#24): chuyển hướng về màn gộp, giữ đúng ý (bộ lọc / hộp cần mở) — đích của FixLink NA-05 / NA-31, kiểm toán đêm, báo cáo vận hành.
  {
    path: 'declaration/export',
    canActivate: [(_route: ActivatedRouteSnapshot, state: RouterStateSnapshot) => inject(Router).parseUrl(declarationRedirectUrl(state.url))],
    children: [],
  },
  {
    path: 'declaration/export/batches',
    canActivate: [(_route: ActivatedRouteSnapshot, state: RouterStateSnapshot) => inject(Router).parseUrl(declarationRedirectUrl(state.url))],
    children: [],
  },
  {
    path: 'declaration/process',
    canActivate: [(_route: ActivatedRouteSnapshot, state: RouterStateSnapshot) => inject(Router).parseUrl(declarationRedirectUrl(state.url))],
    children: [],
  },
  {
    path: 'declaration/overdue',
    canActivate: [(_route: ActivatedRouteSnapshot, state: RouterStateSnapshot) => inject(Router).parseUrl(declarationRedirectUrl(state.url))],
    children: [],
  },
  {
    path: 'declaration/personal-data',
    canActivate: [(_route: ActivatedRouteSnapshot, state: RouterStateSnapshot) => inject(Router).parseUrl(declarationRedirectUrl(state.url))],
    children: [],
  },
  {
    path: 'declaration/personal-data/pending',
    canActivate: [(_route: ActivatedRouteSnapshot, state: RouterStateSnapshot) => inject(Router).parseUrl(declarationRedirectUrl(state.url))],
    children: [],
  },
  {
    path: 'declaration/personal-data/expired',
    canActivate: [(_route: ActivatedRouteSnapshot, state: RouterStateSnapshot) => inject(Router).parseUrl(declarationRedirectUrl(state.url))],
    children: [],
  },
  {
    path: 'declaration/guest-list',
    canActivate: [(_route: ActivatedRouteSnapshot, state: RouterStateSnapshot) => inject(Router).parseUrl(declarationRedirectUrl(state.url))],
    children: [],
  },
  // ── hết module 37 ──

  // ── module 41 Complaint (MOD-13 · F-13-01, 02, 03, 04 — A-116) ──
  {
    path: 'complaint',   // = RouterLink của adm.RoleController Complaint (script sso-104) — KHÔNG đổi; menu «Nghiệp vụ ▸ Lễ tân ▸ Khiếu nại»
    loadComponent: () => import('./complaint/complaint.component').then(c => c.ComplaintComponent),
    data: { breadcrumb: '' }
  },
  // ── hết module 41 ──

  // ── module 46 RevenueReport (MOD-15 · F-15-01, 02, 03, 04, 08, 11, 13 — A-124) ──
  {
    path: 'revenue-report',   // = RouterLink của adm.RoleController RevenueReport (script sso-110) — KHÔNG đổi; menu «Nghiệp vụ ▸ Báo cáo ▸ Doanh thu»; M1 «Công suất phòng»
    loadComponent: () => import('./revenue-report/occupancy/revenue-report-occupancy.component').then(c => c.RevenueReportOccupancyComponent),
    data: { breadcrumb: '' }
  },
  {
    path: 'revenue-report/adr',   // M3 «ADR» — cùng controller RevenueReport (quyền Index / Export / Print), vào từ thanh chọn báo cáo
    loadComponent: () => import('./revenue-report/adr/revenue-report-adr.component').then(c => c.RevenueReportAdrComponent),
    data: { breadcrumb: '' }
  },
  {
    path: 'revenue-report/revpar',   // M4 «RevPAR» — cùng controller RevenueReport
    loadComponent: () => import('./revenue-report/revpar/revenue-report-revpar.component').then(c => c.RevenueReportRevparComponent),
    data: { breadcrumb: '' }
  },
  {
    path: 'revenue-report/service-revenue',   // M5 «Doanh thu theo nhóm dịch vụ» (+ hộp M6, quyền Detail) — cùng controller RevenueReport
    loadComponent: () => import('./revenue-report/service-revenue/revenue-report-service-revenue.component').then(c => c.RevenueReportServiceRevenueComponent),
    data: { breadcrumb: '' }
  },
  {
    path: 'revenue-report/night-audit',   // M7 «Báo cáo Night Audit» (bảng giao dịch quyền Detail) — cùng controller RevenueReport
    loadComponent: () => import('./revenue-report/night-audit/revenue-report-night-audit.component').then(c => c.RevenueReportNightAuditComponent),
    data: { breadcrumb: '' }
  },
  {
    path: 'revenue-report/reconciliation',   // M8 «Đối chiếu doanh thu và hoá đơn» (quyền Reconciliation / ReconciliationExport — script sso-132) — cùng controller RevenueReport
    loadComponent: () => import('./revenue-report/reconciliation/revenue-report-reconciliation.component').then(c => c.RevenueReportReconciliationComponent),
    data: { breadcrumb: '' }
  },
  {
    path: 'revenue-report/source',   // M9 «Doanh thu và số đêm theo nguồn khách» — cùng controller RevenueReport
    loadComponent: () => import('./revenue-report/source/revenue-report-source.component').then(c => c.RevenueReportSourceComponent),
    data: { breadcrumb: '' }
  },
  // ── hết module 46 ──

  // ── module 47 OperationsReport (MOD-15 · F-15-05, 06, 07, 09, 10, 12 — A-128) ──
  {
    path: 'operations-report',   // = RouterLink của adm.RoleController OperationsReport (script sso-112) — KHÔNG đổi; menu «Nghiệp vụ ▸ Dashboard», mục đầu tiên sau «Bàn làm việc» (sso-140, A-228); M9 «Dashboard» là màn ĐẦU (review UX 2026-12-24 D4a; tự nạp, không Xuất / In)
    loadComponent: () => import('./operations-report/dashboard/operations-report-dashboard.component').then(c => c.OperationsReportDashboardComponent),
    data: { breadcrumb: '' }
  },
  {
    path: 'operations-report/ledger',   // M1 «Sổ công nợ đang mở» (+ hộp M2 / M3, quyền Detail) — cùng controller OperationsReport (trước 2026-12-24 nằm ở `operations-report`)
    loadComponent: () => import('./operations-report/ledger/operations-report-ledger.component').then(c => c.OperationsReportLedgerComponent),
    data: { breadcrumb: '' }
  },
  {
    path: 'operations-report/arrival-departure',   // M4 «Khách đến và đi» (+ hộp M5) — cùng controller OperationsReport; xem báo cáo ở màn «Báo cáo», năm trang này chỉ còn đường dẫn (2026-12-28, OperationsReport #48, #49)
    loadComponent: () => import('./operations-report/arrival/operations-report-arrival.component').then(c => c.OperationsReportArrivalComponent),
    data: { breadcrumb: '' }
  },
  {
    path: 'operations-report/daily-flash',   // M6 «Báo cáo nhanh cuối ngày» — cùng controller OperationsReport
    loadComponent: () => import('./operations-report/daily-flash/operations-report-daily-flash.component').then(c => c.OperationsReportDailyFlashComponent),
    data: { breadcrumb: '' }
  },
  {
    path: 'operations-report/stock',   // M7 «Báo cáo tồn kho» (+ hộp M8, quyền Detail) — cùng controller OperationsReport
    loadComponent: () => import('./operations-report/stock/operations-report-stock.component').then(c => c.OperationsReportStockComponent),
    data: { breadcrumb: '' }
  },
  {
    path: 'operations-report/dashboard',   // đường cũ của M9 (đã chuyển lên `operations-report`) — giữ cho liên kết / dấu trang đã lưu
    redirectTo: 'operations-report',
    pathMatch: 'full'
  },
  {
    path: 'operations-report/internal-control',   // M10 «Báo cáo kiểm soát nội bộ» (chỉ Xuất) — cùng controller OperationsReport
    loadComponent: () => import('./operations-report/internal-control/operations-report-internal-control.component').then(c => c.OperationsReportInternalControlComponent),
    data: { breadcrumb: '' }
  },
  // ── hết module 47 ──

  // ── module 48 GuestReport (MOD-15 · F-15-14, 15, 16, 17, 18, 19 — A-133) ──
  {
    path: 'guest-report',   // = RouterLink của adm.RoleController GuestReport (script sso-114) — KHÔNG đổi; menu «Nghiệp vụ ▸ Báo cáo ▸ Khách»; M1 «Khách theo quốc tịch và hạng khách»
    loadComponent: () => import('./guest-report/guests/guest-report-guests.component').then(c => c.GuestReportGuestsComponent),
    data: { breadcrumb: '' }
  },
  {
    path: 'guest-report/cancel-no-show',   // M2 «Tỷ lệ huỷ và NoShow» — cùng controller GuestReport (quyền Index / Export / Print), vào từ thanh chọn báo cáo
    loadComponent: () => import('./guest-report/cancel/guest-report-cancel.component').then(c => c.GuestReportCancelComponent),
    data: { breadcrumb: '' }
  },
  {
    path: 'guest-report/stay-length',   // M3 «Số đêm lưu trú trung bình và số khách» — cùng controller GuestReport
    loadComponent: () => import('./guest-report/stay/guest-report-stay.component').then(c => c.GuestReportStayComponent),
    data: { breadcrumb: '' }
  },
  {
    path: 'guest-report/service-usage',   // M4 «Danh sách dịch vụ sử dụng» — cùng controller GuestReport
    loadComponent: () => import('./guest-report/service-usage/guest-report-service-usage.component').then(c => c.GuestReportServiceUsageComponent),
    data: { breadcrumb: '' }
  },
  {
    path: 'guest-report/payments',   // M5 «Báo cáo thanh toán của khách» — cùng controller GuestReport
    loadComponent: () => import('./guest-report/payments/guest-report-payments.component').then(c => c.GuestReportPaymentsComponent),
    data: { breadcrumb: '' }
  },
  {
    path: 'guest-report/orders',   // M6 «Báo cáo theo đơn» (+ hộp M7, quyền Detail) — cùng controller GuestReport
    loadComponent: () => import('./guest-report/orders/guest-report-orders.component').then(c => c.GuestReportOrdersComponent),
    data: { breadcrumb: '' }
  },
  // ── hết module 48 ──

  // ── module 34 EInvoice (MOD-09 · F-09-01, 02, 03 — A-144) ──
  {
    path: 'e-invoice',   // = RouterLink của adm.RoleController EInvoice (script sso-118) — KHÔNG đổi; MỘT danh sách mọi trạng thái (decisions #35)
    loadComponent: () => import('./e-invoice/e-invoice.component').then(c => c.EInvoiceComponent),
    data: { breadcrumb: '' }
  },
  // Đường của bốn tab cũ (đã gộp vào một danh sách) — giữ để dấu trang cũ không lạc.
  { path: 'e-invoice/uninvoiced', redirectTo: 'e-invoice', pathMatch: 'full' },
  { path: 'e-invoice/bills', redirectTo: 'e-invoice', pathMatch: 'full' },
  { path: 'e-invoice/sign', redirectTo: 'e-invoice', pathMatch: 'full' },
  { path: 'e-invoice/issued', redirectTo: 'e-invoice', pathMatch: 'full' },
  // ── hết module 34 ──

  // ── module 35 EInvoiceLog (MOD-09 · F-09-06 — A-147) ── CHỈ ĐỌC; ba tab (U21)
  {
    path: 'e-invoice-log',   // = RouterLink của adm.RoleController EInvoiceLog (script sso-119) — KHÔNG đổi; M1 «Hoá đơn» (+ hộp M2 / M7)
    loadComponent: () => import('./e-invoice-log/e-invoice-log.component').then(c => c.EInvoiceLogComponent),
    data: { breadcrumb: '' }
  },
  {
    path: 'e-invoice-log/logs',   // M3 «Nhật ký nhà cung cấp» (+ hộp M4, quyền ViewPayload) — quyền LogIndex
    loadComponent: () => import('./e-invoice-log/logs/e-invoice-log-logs.component').then(c => c.EInvoiceLogLogsComponent),
    data: { breadcrumb: '' }
  },
  {
    path: 'e-invoice-log/locks',   // M5 «Bill đã lập hoá đơn» — quyền Locks
    loadComponent: () => import('./e-invoice-log/locks/e-invoice-log-locks.component').then(c => c.EInvoiceLogLocksComponent),
    data: { breadcrumb: '' }
  },
  // ── hết module 35 ──
  // ── module 45 NotificationLog (MOD-14 · F-14-04, 05, 06 — A-147) ── MỘT mục menu SSO (sso-120) ⇒ ba route con = ba tab (DEV CHỐT 6, GAP G2)
  {
    path: 'notification-log',   // = RouterLink của adm.RoleController NotificationLog (script sso-120) — KHÔNG đổi; M1 «Nhật ký gửi thông báo» — quyền Index
    loadComponent: () => import('./notification-log/notification-log.component').then(c => c.NotificationLogComponent),
    data: { breadcrumb: '' }
  },
  {
    path: 'notification-log/schedule',   // M5 «Tác vụ theo lịch» (+ hộp M6) — quyền Schedule / RunNow
    loadComponent: () => import('./notification-log/schedule/notification-schedule.component').then(c => c.NotificationScheduleComponent),
    data: { breadcrumb: '' }
  },
  {
    path: 'notification-log/alerts',   // M7 «Cảnh báo vận hành» (+ hộp M8) — quyền Alerts / MarkSeen
    loadComponent: () => import('./notification-log/alerts/notification-alerts.component').then(c => c.NotificationAlertsComponent),
    data: { breadcrumb: '' }
  },
  // ── hết module 45 ──
];
