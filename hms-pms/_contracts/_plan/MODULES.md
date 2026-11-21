# MODULES — kế hoạch chia module PMS (Property Management System)

> **Bản chốt 2026-11-21** (`/plan-modules --app PMS`, vòng 1; dev trả lời "chốt theo mặc định"). Tệp DUY NHẤT của kế hoạch (S12). Nguồn: `../_architecture` (86 bảng, 127 chức năng, tệp luồng 80 key, 50 enum) — dựng từ SRS ở `hms-pms/doc/` (đọc tại chỗ, A-03). Chạy từng module một (S8); sau mỗi module chạy `/plan-modules --cap-nhat` để cập nhật cột Trạng thái (mục 2), nhật ký (mục 8) và mục 10.
> Kiểm máy (mô hình sinh tệp này): 86 bảng mỗi bảng đúng một ô · 127 chức năng mỗi cái một ô · 80 key mỗi key đúng một module (E5) · không chu trình phụ thuộc cứng · không phụ thuộc trỏ ngược thứ tự xây · không module nào > 5 entity (R34).

## 1. Số liệu chốt

- **48 module = 19 📚 danh mục + 9 🗂 nghiệp vụ + 14 🔁 quy trình + 4 📊 tổng hợp + 2 ⚙ vận hành** — mọi module trong project Main (S1; `moduleName: Main`, route `api/main/<controller>`).
- **86 bảng nguồn = 81 vào module (43 module có bảng; 38 bảng là bảng con / nội bộ) + 5 hạ tầng + 0 lõi/bỏ. Bảng dư không thuộc module nào: 0.**
- **127 chức năng = 126 vào module + 1 dùng lại lõi (F-01-01 Quốc tịch, A-58).** Key quy trình: **80 = 80 gán + 0 chưa gán** (mỗi key đúng một module — E5).
- Cổng luồng S12: **10/48 module ✅ luồng** (mọi chức năng đã `chot`), 38 ◐. Prompt module: **đã sinh 10/10 module ✅** (2026-11-21) ở `prompts/`; 38 module ◐ chờ chốt luồng (D-03). Khuôn v2 đã sửa (`plan_no`, QP-1 ✔).
- Ngưỡng R34 (≥ 5 entity = cảnh báo, > 5 = lỗi): Shift (5), Reservation (5), EInvoice (5) — không lỗi.
- 5 module không có bảng (RoomPlan, Housekeeping, RevenueReport, OperationsReport, GuestReport): làm tay / đọc khung nhìn, không qua bộ sinh.

## 2. Bảng module

Loại: 📚 danh mục (khớp bộ sinh baseline 01) · 🗂 nghiệp vụ CRUD · 🔁 quy trình (khung CRUD sinh, quy trình làm tay / `/vibe`) · 📊 tổng hợp / màn tuỳ biến · ⚙ vận hành. Trạng thái: ⬜ chưa · 🔄 đang · ✔ xong · ⏸ hoãn. **Controller = tên spec** (duy nhất toàn repo — R74, đã kiểm 49 tên với 60 controller lõi: chỉ `Nationality` trùng và đó là lõi).

| # | Module (spec = controller) | Loại | Bảng sở hữu (số · cột lớn nhất) | CN | Key | Luồng | Phụ thuộc (phải ✔ trước) | Lớp | TT |
|---|---|---|---|---|---|---|---|---|---|
| 1 | **GuestClass** | 📚 | 1 (10 cột) | 1 | — | ✅ | — | L1 | ✔ |
| 2 | **MeasureUnit** (Unit) | 📚 | 1 (8 cột) | 1 | — | ✅ | — | L1 | ✔ |
| 3 | **BookingStatus** | 📚 | 1 (8 cột) | 1 | — | ✅ | — | L1 | ⬜ |
| 4 | **AdvancedNote** | 📚 | 1 (9 cột) | 1 | — | ◐ (0/1 chốt) | — | L1 | ⬜ |
| 5 | **ComplaintCategory** | 📚 | 1 (8 cột) | 1 | — | ✅ | — | L1 | ⬜ |
| 6 | **PaymentMethod** (Payment) | 📚 | 1 (8 cột) | 1 | — | ✅ | — | L1 | ⬜ |
| 7 | **Hotel** | 🗂 | 1 (38 cột) | 3 | K77 | ◐ (2/3 chốt) | — | L2 | ⬜ |
| 8 | **Zone** | 📚 | 1 (10 cột) | 1 | — | ◐ (0/1 chốt) | — | L2 | ⬜ |
| 9 | **Floor** | 📚 | 1 (10 cột) | 1 | — | ◐ (0/1 chốt) | #8 Zone | L2 | ⬜ |
| 10 | **RoomType** | 📚 | 1 (10 cột) | 1 | — | ✅ | — | L2 | ⬜ |
| 11 | **Room** | 🗂 | 3 (14 cột) | 3 | — | ◐ (2/3 chốt) | #8 Zone, #9 Floor, #10 RoomType, #4 AdvancedNote | L2 | ⬜ |
| 12 | **RoomBlock** | 🔁 | 1 (12 cột) | 1 | K78, K79, K80 | ✅ | #11 Room | L2 | ⬜ |
| 13 | **ServiceType** | 📚 | 1 (12 cột) | 1 | — | ✅ | — | L2 | ⬜ |
| 14 | **Warehouse** | 📚 | 1 (9 cột) | 1 | — | ✅ | — | L2 | ⬜ |
| 15 | **Service** | 🗂 | 2 (23 cột) | 2 | — | ◐ (0/2 chốt) | #13 ServiceType, #2 MeasureUnit, #14 Warehouse | L2 | ⬜ |
| 16 | **Product** | 🗂 | 2 (15 cột) | 1 | — | ✅ | #2 MeasureUnit, #15 Service | L2 | ⬜ |
| 17 | **TaxAndServiceCharge** | 📚 | 1 (9 cột) | 1 | — | ◐ (0/1 chốt) | — | L2 | ⬜ |
| 18 | **PartnerGroup** | 📚 | 1 (10 cột) | 1 | — | ◐ (0/1 chốt) | — | L3 | ⬜ |
| 19 | **Partner** | 🗂 | 1 (15 cột) | 1 | — | ◐ (0/1 chốt) | #18 PartnerGroup | L3 | ⬜ |
| 20 | **Customer** | 🗂 | 2 (21 cột) | 5 | K68…K72 (5) | ◐ (0/5 chốt) | #1 GuestClass | L3 | ⬜ |
| 21 | **TicketPriceForDay** | 🗂 | 1 (10 cột) | 1 | — | ◐ (0/1 chốt) | #18 PartnerGroup, #10 RoomType | L3 | ⬜ |
| 22 | **TicketPriceForHour** | 🗂 | 3 (10 cột) | 1 | — | ◐ (0/1 chốt) | #18 PartnerGroup, #10 RoomType | L3 | ⬜ |
| 23 | **TicketPriceEarlyLate** (TicketPriceEALCheckIn) | 🗂 | 2 (10 cột) | 1 | — | ◐ (0/1 chốt) | #18 PartnerGroup, #10 RoomType | L3 | ⬜ |
| 24 | **NightAudit** (TimeSystem) | 🔁 | 3 (16 cột) | 6 | K22…K25 (4) | ◐ (2/6 chốt) | #10 RoomType | L4 | ⬜ |
| 25 | **ShiftDefinition** | 📚 | 1 (10 cột) | 1 | — | ◐ (0/1 chốt) | — | L4 | ⬜ |
| 26 | **Shift** | 🔁 | 5 (30 cột) | 7 | K26…K36 (7) | ◐ (1/7 chốt) | #25 ShiftDefinition, #24 NightAudit | L4 | ⬜ |
| 27 | **ShiftCashMovement** | 🔁 | 1 (17 cột) | 1 | K32…K35 (4) | ◐ (0/1 chốt) | #26 Shift | L4 | ⬜ |
| 28 | **Reservation** | 🔁 | 5 (28 cột) | 15 | K01…K12 (11) | ◐ (1/15 chốt) | #19 Partner, #18 PartnerGroup, #6 PaymentMethod, #3 BookingStatus, #20 Customer, #10 RoomType, #11 Room | L5 | ⬜ |
| 29 | **RoomPlan** | 📊 | — | 3 | K02 | ◐ (0/3 chốt) | — | L5 | ⬜ |
| 30 | **Housekeeping** | 🔁 | — | 1 | K65, K66, K67 | ◐ (0/1 chốt) | — | L5 | ⬜ |
| 31 | **Folio** (Transaction) | 🔁 | 4 (39 cột) | 10 | K13…K19 (7) | ◐ (1/10 chốt) | #28 Reservation, #11 Room, #15 Service, #26 Shift, #16 Product, #14 Warehouse | L6 | ⬜ |
| 32 | **PartnerReceipt** | 🔁 | 2 (12 cột) | 1 | K20, K21 | ◐ (0/1 chốt) | #19 Partner, #15 Service, #31 Folio | L6 | ⬜ |
| 33 | **EInvoiceProvider** (EInvoiceProviderConfig) | 📚 | 4 (16 cột) | 2 | — | ◐ (0/2 chốt) | — | L7 | ⬜ |
| 34 | **EInvoice** | 🔁 | 5 (56 cột) | 3 | K37…K42 (6) | ◐ (0/3 chốt) | #31 Folio, #28 Reservation | L7 | ⬜ |
| 35 | **EInvoiceLog** (EInvoiceProviderRef) | ⚙ | 2 (11 cột) | 1 | — | ◐ (0/1 chốt) | #34 EInvoice | L7 | ⬜ |
| 36 | **DeclarationSetting** (StayDeclarationSetting) | 📚 | 1 (13 cột) | 1 | — | ◐ (0/1 chốt) | — | L8 | ⬜ |
| 37 | **Declaration** (StayDeclaration) | 🔁 | 3 (36 cột) | 6 | K43…K50 (8) | ◐ (0/6 chốt) | #28 Reservation, #20 Customer, #11 Room | L8 | ⬜ |
| 38 | **Stock** (StockMovement) | 🔁 | 2 (12 cột) | 4 | K57, K59 | ◐ (0/4 chốt) | #16 Product, #14 Warehouse, #31 Folio | L9 | ⬜ |
| 39 | **StockCount** | 🔁 | 2 (17 cột) | 2 | K60…K64 (5) | ◐ (0/2 chốt) | #14 Warehouse, #16 Product, #38 Stock | L9 | ⬜ |
| 40 | **StockTransfer** | 🔁 | 1 (10 cột) | 1 | K58 | ◐ (0/1 chốt) | #14 Warehouse, #16 Product | L9 | ⬜ |
| 41 | **Complaint** | 🔁 | 1 (19 cột) | 4 | K51…K56 (6) | ◐ (0/4 chốt) | #28 Reservation, #11 Room, #5 ComplaintCategory, #31 Folio | L10 | ⬜ |
| 42 | **NotificationTemplate** | 📚 | 1 (14 cột) | 1 | — | ◐ (0/1 chốt) | — | L11 | ⬜ |
| 43 | **NotificationRule** | 📚 | 1 (12 cột) | 1 | — | ◐ (0/1 chốt) | — | L11 | ⬜ |
| 44 | **NotificationSetting** (NotificationProviderConfig) | 📚 | 2 (16 cột) | 1 | — | ◐ (0/1 chốt) | — | L11 | ⬜ |
| 45 | **NotificationLog** | ⚙ | 4 (28 cột) | 3 | K73…K76 (4) | ◐ (0/3 chốt) | #28 Reservation, #34 EInvoice, #20 Customer | L11 | ⬜ |
| 46 | **RevenueReport** | 📊 | — | 7 | — | ◐ (0/7 chốt) | — | L12 | ⬜ |
| 47 | **OperationsReport** | 📊 | — | 6 | — | ◐ (0/6 chốt) | — | L12 | ⬜ |
| 48 | **GuestReport** | 📊 | — | 6 | — | ◐ (0/6 chốt) | — | L12 | ⬜ |

Lớp xây (chủ trước): L1 danh mục chung (MOD-01) · L2 cấu hình khách sạn (MOD-02) · L3 đối tác, khách, giá (MOD-03, 04) · L4 ngày và ca (MOD-11, 10) · L5 đặt phòng (MOD-06, 05) · L6 ghi tiền (MOD-08) · L7 hoá đơn điện tử (MOD-09) · L8 khai báo lưu trú (MOD-07) · L9 kho (MOD-12) · L10 khiếu nại (MOD-13) · L11 thông báo (MOD-14) · L12 báo cáo (MOD-15). Trước L1 là **hạ tầng** (mục 6). Thứ tự này theo phụ thuộc, KHÁC thứ tự đợt thiết kế SRS (A-14) ở một điểm: `Shift` (L4) trước `Folio` (L6) — D-05.

## 3. Đối chiếu bảng ↔ module (S2)

| Bảng nguồn | Cột | Ô (đúng MỘT) |
|---|---|---|
| `SeedLedger` | 3 | **H1 cài đặt** — hạ tầng (không phải module) |
| `GuestClass` | 10 | **#1 GuestClass** (bảng gốc) |
| `Unit` | 8 | **#2 MeasureUnit** (bảng gốc) |
| `BookingStatus` | 8 | **#3 BookingStatus** (bảng gốc) |
| `AdvancedNote` | 9 | **#4 AdvancedNote** (bảng gốc) |
| `ComplaintCategory` | 8 | **#5 ComplaintCategory** (bảng gốc) |
| `Payment` | 8 | **#6 PaymentMethod** (bảng gốc) |
| `Hotel` | 38 | **#7 Hotel** (bảng gốc) |
| `Zone` | 10 | **#8 Zone** (bảng gốc) |
| `Floor` | 10 | **#9 Floor** (bảng gốc) |
| `RoomType` | 10 | **#10 RoomType** (bảng gốc) |
| `Room` | 14 | **#11 Room** (bảng gốc) |
| `RoomBlock` | 12 | **#12 RoomBlock** (bảng gốc) |
| `RoomConnection` | 2 | #11 Room (bảng con / nội bộ của module) |
| `RoomAdvancedNote` | 2 | #11 Room (bảng con / nội bộ của module) |
| `ServiceType` | 12 | **#13 ServiceType** (bảng gốc) |
| `Service` | 23 | **#15 Service** (bảng gốc) |
| `Product` | 15 | **#16 Product** (bảng gốc) |
| `ProductsService` | 2 | #16 Product (bảng con / nội bộ của module) |
| `TaxAndServiceCharge` | 9 | **#17 TaxAndServiceCharge** (bảng gốc) |
| `HotelServiceBinding` | 7 | #15 Service (bảng con / nội bộ của module) |
| `Warehouse` | 9 | **#14 Warehouse** (bảng gốc) |
| `CommandRequest` | 7 | **H2 nền tảng** — hạ tầng (không phải module) |
| `BatchOperation` | 11 | **H2 nền tảng** — hạ tầng (không phải module) |
| `BatchOperationItem` | 5 | **H2 nền tảng** — hạ tầng (không phải module) |
| `ContractVersion` | 4 | **H2 nền tảng** — hạ tầng (không phải module) |
| `PartnerGroup` | 10 | **#18 PartnerGroup** (bảng gốc) |
| `Partner` | 15 | **#19 Partner** (bảng gốc) |
| `Customer` | 21 | **#20 Customer** (bảng gốc) |
| `CustomerChannelConsent` | 9 | #20 Customer (bảng con / nội bộ của module) |
| `TicketPriceForDay` | 10 | **#21 TicketPriceForDay** (bảng gốc) |
| `TicketPriceForHour` | 10 | **#22 TicketPriceForHour** (bảng gốc) |
| `TicketPriceForHourItem` | 10 | #22 TicketPriceForHour (bảng con / nội bộ của module) |
| `TicketPriceHourSetting` | 8 | #22 TicketPriceForHour (bảng con / nội bộ của module) |
| `TicketPriceEALCheckIn` | 10 | **#23 TicketPriceEarlyLate** (bảng gốc) |
| `TicketPriceEALCheckInItem` | 10 | #23 TicketPriceEarlyLate (bảng con / nội bộ của module) |
| `TimeSystem` | 3 | **#24 NightAudit** (bảng gốc) |
| `NightAuditLog` | 16 | #24 NightAudit (bảng con / nội bộ của module) |
| `NightAuditAvailability` | 3 | #24 NightAudit (bảng con / nội bộ của module) |
| `Reservation` | 26 | **#28 Reservation** (bảng gốc) |
| `ReservationRoom` | 28 | #28 Reservation (bảng con / nội bộ của module) |
| `ReservationRoomPrice` | 10 | #28 Reservation (bảng con / nội bộ của module) |
| `RoomMoveHistory` | 12 | #28 Reservation (bảng con / nội bộ của module) |
| `ReservationRoomCustomer` | 9 | #28 Reservation (bảng con / nội bộ của module) |
| `StayDeclaration` | 36 | **#37 Declaration** (bảng gốc) |
| `StayDeclarationHistory` | 9 | #37 Declaration (bảng con / nội bộ của module) |
| `StayDeclarationExport` | 13 | #37 Declaration (bảng con / nội bộ của module) |
| `StayDeclarationSetting` | 13 | **#36 DeclarationSetting** (bảng gốc) |
| `Transaction` | 39 | **#31 Folio** (bảng gốc) |
| `TransactionItem` | 11 | #31 Folio (bảng con / nội bộ của module) |
| `FolioPageInfo` | 15 | #31 Folio (bảng con / nội bộ của module) |
| `FolioSetting` | 9 | #31 Folio (bảng con / nội bộ của module) |
| `PartnerReceipt` | 12 | **#32 PartnerReceipt** (bảng gốc) |
| `PartnerReceiptAllocation` | 7 | #32 PartnerReceipt (bảng con / nội bộ của module) |
| `Shift` | 30 | **#26 Shift** (bảng gốc) |
| `ShiftOpeningEdit` | 8 | #26 Shift (bảng con / nội bộ của module) |
| `ShiftCloseRequest` | 15 | #26 Shift (bảng con / nội bộ của module) |
| `ShiftSetting` | 12 | #26 Shift (bảng con / nội bộ của module) |
| `ShiftDayCut` | 9 | #26 Shift (bảng con / nội bộ của module) |
| `ShiftCashMovement` | 17 | **#27 ShiftCashMovement** (bảng gốc) |
| `ShiftDefinition` | 10 | **#25 ShiftDefinition** (bảng gốc) |
| `StockMovement` | 12 | **#38 Stock** (bảng gốc) |
| `StockCount` | 16 | **#39 StockCount** (bảng gốc) |
| `StockCountLine` | 17 | #39 StockCount (bảng con / nội bộ của module) |
| `StockSetting` | 7 | #38 Stock (bảng con / nội bộ của module) |
| `StockTransfer` | 10 | **#40 StockTransfer** (bảng gốc) |
| `Complaint` | 19 | **#41 Complaint** (bảng gốc) |
| `EInvoice` | 56 | **#34 EInvoice** (bảng gốc) |
| `EInvoiceItem` | 16 | #34 EInvoice (bảng con / nội bộ của module) |
| `EInvoiceItemSource` | 10 | #34 EInvoice (bảng con / nội bộ của module) |
| `EInvoiceReservation` | 8 | #34 EInvoice (bảng con / nội bộ của module) |
| `EInvoiceTaxSummary` | 6 | #34 EInvoice (bảng con / nội bộ của module) |
| `EInvoiceProviderRef` | 7 | **#35 EInvoiceLog** (bảng gốc) |
| `EInvoiceProviderConfig` | 16 | **#33 EInvoiceProvider** (bảng gốc) |
| `EInvoiceProviderConfigValue` | 9 | #33 EInvoiceProvider (bảng con / nội bộ của module) |
| `EInvoiceSetting` | 12 | #33 EInvoiceProvider (bảng con / nội bộ của module) |
| `EInvoiceTaxRateMap` | 8 | #33 EInvoiceProvider (bảng con / nội bộ của module) |
| `EInvoiceProviderLog` | 11 | #35 EInvoiceLog (bảng con / nội bộ của module) |
| `NotificationTemplate` | 14 | **#42 NotificationTemplate** (bảng gốc) |
| `NotificationRule` | 12 | **#43 NotificationRule** (bảng gốc) |
| `NotificationBatchItem` | 12 | #45 NotificationLog (bảng con / nội bộ của module) |
| `NotificationProviderConfig` | 15 | **#44 NotificationSetting** (bảng gốc) |
| `NotificationHotelSetting` | 16 | #44 NotificationSetting (bảng con / nội bộ của module) |
| `NotificationLog` | 28 | **#45 NotificationLog** (bảng gốc) |
| `NotificationScheduleState` | 8 | #45 NotificationLog (bảng con / nội bộ của module) |
| `NotificationAlertSeen` | 4 | #45 NotificationLog (bảng con / nội bộ của module) |

**Tổng: 86 bảng = 81 vào module (43 gốc + 38 con / nội bộ) + 5 hạ tầng + 0 lõi / bỏ → BẢNG DƯ KHÔNG THUỘC MODULE NÀO: 0.** Bảng chưa có tệp: `EventOutbox`, `EventInbox` — chờ outbox dùng chung ở lõi (A-55, QP-3).

**Dùng lại lõi (không tính module):**
- Quốc tịch (F-01-01, chỉ xem — A-58): bảng `adm.Nationality` là bản ĐỒNG BỘ từ SSO trong CSDL phần mềm (D-01).
- Đơn vị: `adm.Department` đồng bộ từ SSO; `Hotel.Code` = mã `Department`, nối bằng MÃ (A-56, A-57); được join trong CSDL phần mềm, không ghi (D-01).
- Tài khoản, vai trò, quyền (SSO; header `RoleCode` — S4), nhật ký `adm.Log` (A-67), cache danh mục (`ICategoryCacheService`, `categoryData`), xuất Excel (`IExportService`), tải tệp (`IUploadService`).
- Tỉnh / Xã (`adm.City`, `adm.Ward`): có sẵn nhưng PMS không dùng (địa chỉ khách sạn là văn bản tự do).

## 4. Phụ thuộc và thứ tự xây

Mũi tên = "phải xây trước" (phụ thuộc CỨNG theo cột `XId` trỏ bảng của module khác, `parent: Entity@Module` / `/spec-prep` 1.7). Phụ thuộc MỀM (đọc / gọi qua cổng giao diện, không có cột trỏ) ghi ở từng gói. Chu trình cứng: **0**.

```mermaid
graph LR
  subgraph L1["L1 Danh mục chung"]
    GuestClass["#1 GuestClass"]
    MeasureUnit["#2 MeasureUnit"]
    BookingStatus["#3 BookingStatus"]
    AdvancedNote["#4 AdvancedNote"]
    ComplaintCategory["#5 ComplaintCategory"]
    PaymentMethod["#6 PaymentMethod"]
  end
  subgraph L2["L2 Cấu hình khách sạn"]
    Hotel["#7 Hotel"]
    Zone["#8 Zone"]
    Floor["#9 Floor"]
    RoomType["#10 RoomType"]
    Room["#11 Room"]
    RoomBlock["#12 RoomBlock"]
    ServiceType["#13 ServiceType"]
    Warehouse["#14 Warehouse"]
    Service["#15 Service"]
    Product["#16 Product"]
    TaxAndServiceCharge["#17 TaxAndServiceCharge"]
  end
  subgraph L3["L3 Đối tác, khách, giá"]
    PartnerGroup["#18 PartnerGroup"]
    Partner["#19 Partner"]
    Customer["#20 Customer"]
    TicketPriceForDay["#21 TicketPriceForDay"]
    TicketPriceForHour["#22 TicketPriceForHour"]
    TicketPriceEarlyLate["#23 TicketPriceEarlyLate"]
  end
  subgraph L4["L4 Ngày và ca"]
    NightAudit["#24 NightAudit"]
    ShiftDefinition["#25 ShiftDefinition"]
    Shift["#26 Shift"]
    ShiftCashMovement["#27 ShiftCashMovement"]
  end
  subgraph L5["L5 Đặt phòng"]
    Reservation["#28 Reservation"]
    RoomPlan["#29 RoomPlan"]
    Housekeeping["#30 Housekeeping"]
  end
  subgraph L6["L6 Ghi tiền"]
    Folio["#31 Folio"]
    PartnerReceipt["#32 PartnerReceipt"]
  end
  subgraph L7["L7 Hoá đơn điện tử"]
    EInvoiceProvider["#33 EInvoiceProvider"]
    EInvoice["#34 EInvoice"]
    EInvoiceLog["#35 EInvoiceLog"]
  end
  subgraph L8["L8 Khai báo lưu trú"]
    DeclarationSetting["#36 DeclarationSetting"]
    Declaration["#37 Declaration"]
  end
  subgraph L9["L9 Kho"]
    Stock["#38 Stock"]
    StockCount["#39 StockCount"]
    StockTransfer["#40 StockTransfer"]
  end
  subgraph L10["L10 Khiếu nại"]
    Complaint["#41 Complaint"]
  end
  subgraph L11["L11 Thông báo"]
    NotificationTemplate["#42 NotificationTemplate"]
    NotificationRule["#43 NotificationRule"]
    NotificationSetting["#44 NotificationSetting"]
    NotificationLog["#45 NotificationLog"]
  end
  subgraph L12["L12 Báo cáo"]
    RevenueReport["#46 RevenueReport"]
    OperationsReport["#47 OperationsReport"]
    GuestReport["#48 GuestReport"]
  end
  Zone --> Floor
  Zone --> Room
  Floor --> Room
  RoomType --> Room
  AdvancedNote --> Room
  Room --> RoomBlock
  ServiceType --> Service
  MeasureUnit --> Service
  Warehouse --> Service
  MeasureUnit --> Product
  Service --> Product
  PartnerGroup --> Partner
  GuestClass --> Customer
  PartnerGroup --> TicketPriceForDay
  RoomType --> TicketPriceForDay
  PartnerGroup --> TicketPriceForHour
  RoomType --> TicketPriceForHour
  PartnerGroup --> TicketPriceEarlyLate
  RoomType --> TicketPriceEarlyLate
  RoomType --> NightAudit
  ShiftDefinition --> Shift
  NightAudit --> Shift
  Shift --> ShiftCashMovement
  Partner --> Reservation
  PartnerGroup --> Reservation
  PaymentMethod --> Reservation
  BookingStatus --> Reservation
  Customer --> Reservation
  RoomType --> Reservation
  Room --> Reservation
  Reservation --> Folio
  Room --> Folio
  Service --> Folio
  Shift --> Folio
  Product --> Folio
  Warehouse --> Folio
  Partner --> PartnerReceipt
  Service --> PartnerReceipt
  Folio --> PartnerReceipt
  Folio --> EInvoice
  Reservation --> EInvoice
  EInvoice --> EInvoiceLog
  Reservation --> Declaration
  Customer --> Declaration
  Room --> Declaration
  Product --> Stock
  Warehouse --> Stock
  Folio --> Stock
  Warehouse --> StockCount
  Product --> StockCount
  Stock --> StockCount
  Warehouse --> StockTransfer
  Product --> StockTransfer
  Reservation --> Complaint
  Room --> Complaint
  ComplaintCategory --> Complaint
  Folio --> Complaint
  Reservation --> NotificationLog
  EInvoice --> NotificationLog
  Customer --> NotificationLog
```

**Phụ thuộc mềm đáng chú ý** (không có cột trỏ nhưng cần cổng giao diện — chủ ở module thấp, cài ở module cao):
- `Shift` đọc `Transaction` (khung nhìn VW-05) để tính tiền mặt trong ca → cổng `ITransactionCashReader` do `Shift` công bố, `Folio` cài (D-05). `Folio` ghi `Transaction.ShiftId` nên cần `Shift` có trước.
- Mọi module ghi / đọc ngày kinh doanh dùng `NightAudit` (`TimeSystem`) qua cổng ngày hệ thống (VW-01); `Reservation` chạy được sau `NightAudit`.
- Module phát / nhận sự kiện EV (71/127 chức năng nhắc EV) dùng cổng `IEventPublisher` (hạ tầng H3, D-04); `NotificationLog` nhận EV-01…EV-32 từ các module khác.
- Báo cáo (L12) chỉ ĐỌC khung nhìn của các module L2…L10, nên đứng cuối.

## 5. Tiêu chuẩn S1–S12 áp dụng

| Mã | Áp dụng cho PMS |
|---|---|
| S1 | ✔ Mọi nghiệp vụ trong project Main (`App.Modules.PMS`, `config_key: Main`); không sửa lõi. |
| S2 | ✔ Mục 1 và 3: số theo loại + khối đối chiếu 86 bảng, dư 0. |
| S3 | ✔ Không tạo bảng phiên bản danh mục (`ContractVersion` là phiên bản HỢP ĐỒNG CR-14, không phải phiên bản danh mục). Dùng lại `ICategoryCacheService`. |
| S4 | ✔ Danh tính = header `RoleCode: {role}-{dept}` (A-56); quyền `Controller/Action` đăng ký ở SSO (`permission_registry: sso`, A-09). |
| S5 | ✔ Job nền ở tiến trình RIÊNG `App.Worker` (D-06): lập lịch thông báo F-14-05, nhắc khai báo quá hạn F-07-04, consumer outbox. Cần context riêng cài `I{AppPascal}DbContext`. |
| S6 | ✘ Không áp dụng — PMS không có bản đồ / toạ độ (đã quét 127 chức năng và 86 bảng). |
| S7 | **Làm rõ D-01:** CSDL phần mềm chứa nghiệp vụ + bản đồng bộ danh mục SSO (`adm.*`), join / cache được, KHÔNG ghi; vẫn cấm truy cập CSDL SSO / phần mềm khác. Chữ S7 trong prompt `plan-modules` đã sửa theo (`/pending` 2026-11-21, `_bmad/_pending/_done/2026-11-21_Chung_plan-modules-s7-cu-hon-bang-adm-dong-bo`). |
| S8 | ✔ Từng module một; module sau chỉ phụ thuộc module đã ✔. **Nới theo D-10 (2026-11-21):** nhiều tab song song cho module KHÔNG phụ thuộc cứng nhau, tuần tự hoá tệp nối chung và build (mục 9.0b). |
| S9 | ✔ Tên mang nội dung + chức năng; `Unit` → `MeasureUnit`, `Payment` → `PaymentMethod` (D-02; bảng giữ tên SRS). |
| S10 | ✘ Không áp dụng nguyên văn — PMS không chia theo cấp mà theo chức năng; phân quyền bằng gán vai trò → controller (luồng phẳng, D12 / A-09), không `if (role)`. |
| S11 | ✔ Viết mã trước, kiểm thử sau (hoãn `/test`); gate kiến trúc vẫn phải xanh. Điều nghi vấn ghi ở mục 10. |
| S12 | ✔ Một tệp kế hoạch + thư mục `prompts/`; **prompt chỉ sinh cho module ✅ luồng** — đã sinh 10 prompt (khuôn v2 sửa bằng `plan_no`, QP-1 ✔). |

## 6. Việc hạ tầng / di trú

Làm TRONG Main (S1), xong TRƯỚC L1 (trừ H3/H4 chỉ cần trước module dùng chúng). Không phải module, không có màn quản trị.

| # | Việc | Nội dung | Cần trước |
|---|---|---|---|
| H1 | `HotelContext` | Đọc `HotelId` từ request; lọc mọi truy vấn theo `HotelId` và TỪ CHỐI bản ghi khách sạn khác (A-10, test M15 số 4); kiểm cặp (header `RoleCode` đơn vị ↔ `HotelId`) khớp nhau (A-57). Lõi chưa có. | L2 trở đi (mọi bảng có `HotelId`, trừ MOD-01) |
| H2 | Bảng nền tảng + sổ nạp | `CommandRequest` (idempotency, DC-08), `BatchOperation`, `BatchOperationItem` (DC-10), `ContractVersion` (CR-14); `SeedLedger` (sổ nạp dữ liệu khởi tạo, cùng giao dịch với script cài đặt BR-M01-049). Cột phụ của từng module thêm sau bằng script migration. | L1 |
| H3 | Cổng sự kiện (outbox) | Giao diện `IEventPublisher` / `IEventHandler` trong Main (D-04); bản đầu ghi log, cắm outbox thật khi lõi có (A-55 — dev tự làm ở lõi). Bảng `EventOutbox`, `EventInbox` CHƯA viết tệp. | module phát / nhận EV (Reservation trở đi) |
| H4 | Worker `App.Worker` | Tiến trình riêng (S5, D-06): lập lịch thông báo (F-14-05), nhắc khai báo quá hạn (F-07-04), consumer outbox. Context riêng. Lõi không thấy các job này. | `NotificationLog`, `Declaration` |
| H5 | Bộ đếm mã `BK-<năm>-<5 số>` | `BookingReference` (R-06-02-14): đếm theo năm toàn hệ thống, duy nhất toàn hệ thống; lõi chưa có bộ đếm mã và 86 bảng không có bảng đếm — đề xuất đếm trong giao dịch tạo đơn có khoá `TimeSystem` (cách đếm chốt ở `/sql-interview` của `Reservation`). | `Reservation` |

**Di trú dữ liệu cũ: 0** (PMS là hệ thống mới, không có hệ thống cũ). **Loại trừ:** MOD-16 Kết nối kênh bán (Hotel Link) — giai đoạn 2 (A-05); không có dữ liệu GĐ 2 trong kế hoạch.

## 7. Bản đồ nguồn

| Chủ đề | Tệp | Vai | Thẩm quyền |
|---|---|---|---|
| Luồng, key, trạng thái, tác nhân | `_architecture/16_NEW_BusinessFlow.md` (80 key, 13 luồng) | thiết kế quy trình | **nguồn chuẩn** của luồng và số key (luật E5/E7) |
| Dữ liệu | `_architecture/sql-table/*.sql` (86) + `_index.md`, `_config.json` | thiết kế dữ liệu | nguồn chuẩn DDL (A-03, A-07: đứng trên SRS) |
| Chức năng + quy tắc | `_architecture/features/F-NN-MM-*.md` (127; 4172 quy tắc `R-…`) | yêu cầu / chức năng | nguồn chuẩn chức năng; 107 `de-xuat`, 20 `chot` |
| Enum | `_architecture/enums.md` (50) | thiết kế dữ liệu | — |
| Quyết định kiến trúc | `_architecture/_session/decisions.md` (A-01…A-79, Q-01…Q-73), `conventions.md` | nhật ký / quyết định | quyết định dev chốt (✅) thắng; ◐ là mặc định AI chờ dev |
| Yêu cầu gốc | `hms-pms/doc/` (`00`…`06`, `modules/MOD-01…16`) | SRS (bản nháp) | đứng SAU `_architecture` khi lệch (A-07); đọc tại chỗ theo mục |
| Danh mục SSO đồng bộ | `hms-pms/scripts/sql/2026-11-20_adm-tables-for-app-db.sql` (43 bảng `adm`) | script SQL | D-01 |

**Mâu thuẫn đã giải quyết:** (1) S7 (CSDL Core riêng) ↔ PMS A-58 / CO-7 → D-01. (2) Tên chung `Unit` / `Payment` ↔ S9 → D-02. (3) Thứ tự đợt SRS (Folio trước Shift) ↔ phụ thuộc cứng (`Transaction.ShiftId` → `Shift`) → D-05. **Mâu thuẫn còn lại:** không. (Khuôn prompt v2 ↔ kế hoạch nhiều module / module SRS: đã giải quyết bằng `plan_no` — D-09.)

**CHƯA ĐỌC ĐƯỢC: không có** (mọi tệp là `.md` / `.sql`). `doc/03_luong-xuyen-module.md` (~680 KB) không đọc nguyên tệp — kế hoạch dựa vào `_architecture` đã tổng hợp từ nó; chỗ cần chi tiết đọc theo mục ở bước `/sql-interview` của từng module.

## 8. Nhật ký quyết định `D-xx`

> Nhãn ✅ = dev chốt. Các D-02…D-09 do dev nói **"chốt theo mặc định"** (2026-11-21) cho bản đề xuất vòng 1 (mặc định AI nêu kèm hệ quả ở từng câu).

| # | Ngày | Nội dung | Người chốt | Nhãn |
|---|---|---|---|---|
| D-01 | 2026-11-21 | **Làm rõ S7 — bảng danh mục của SSO là bản ĐỒNG BỘ nằm trong CSDL của phần mềm.** Phần mềm SSO giữ một số bảng danh mục; phần mềm vệ tinh cần join hoặc cache danh mục mà các phần mềm KHÔNG được truy cập CSDL của nhau, nên các bảng đó được đồng bộ từ lõi (SSO) về CSDL nghiệp vụ của phần mềm để dùng. Hệ quả cho kế hoạch: **(1)** trong CSDL của PMS được JOIN và cache các bảng `adm.*` đã đồng bộ (`Department`, `City`, `Ward`, `Nationality`…) — không còn là "điểm cần chỉnh"; **(2)** PMS chỉ ĐỌC các bảng này, KHÔNG ghi (đổi ở SSO rồi đồng bộ về — A-58); **(3)** vẫn cấm truy cập CSDL của SSO hay của phần mềm khác, cấm FK / giao dịch xuyên database (`data-context-standard` điều 4); **(4)** `Hotel.Code` nối `adm.Department.Code` bằng MÃ (A-57) và có thể join trong CSDL. Nguồn kiểm: lõi D-CORE-94 (a): 14 bảng `adm` ĐỒNG BỘ từ SSO bằng SCIM (`User`, `Department`, `Role`, `RoleGroup`, `RoleController`, `RoleAction`, `RoleDetail`, `DepartmentRole`, `UserRole`, `UserRoleDepartment`, `RoleActionCustom`, `City`, `Ward`, `Nationality`; `SsoSyncKind`); script `scripts/sql/2026-11-20_adm-tables-for-app-db.sql` tạo 43 bảng `adm` trong CSDL nghiệp vụ (D-CORE-93/94); PMS A-58, CO-7. Chữ S7 của prompt `plan-modules` là bản cũ ⇒ xếp hàng sửa ở `_bmad/_pending/2026-11-21_Chung_plan-modules-s7-cu-hon-bang-adm-dong-bo.prompt.md`. | dev | ✅ |
| D-02 | 2026-11-21 | **Tên theo S9:** giữ tên bảng `Unit` và `Payment` (khớp SRS, cột `UnitId` / `PaymentId` không đổi); đặt tên module / controller / thư mục spec là **`MeasureUnit`** và **`PaymentMethod`**. Hệ quả: tên quyền `MeasureUnit/…`, `PaymentMethod/…`; gói 9.2 và 9.6 ghi rõ "chạy `/gen-module` với tên spec …, entity gốc `Unit` / `Payment`". | dev (theo mặc định) | ✅ |
| D-03 | 2026-11-21 | **Cổng luồng S12:** chỉ sinh prompt cho 10 module ✅ luồng (GuestClass, MeasureUnit, BookingStatus, ComplaintCategory, PaymentMethod, RoomType, RoomBlock, ServiceType, Warehouse, Product); 38 module còn lại giữ ◐ tới khi dev chốt luồng theo thứ tự xây (duyệt mặc định Q-60…Q-73 theo từng nhóm), KHÔNG duyệt hàng loạt. | dev (theo mặc định) | ✅ |
| D-04 | 2026-11-21 | **Outbox (A-55):** xây trước bằng cổng giao diện `IEventPublisher` trong Main (bản đầu ghi log), cắm outbox thật khi lõi có; không chờ lõi mới xây `Reservation`. | dev (theo mặc định) | ✅ |
| D-05 | 2026-11-21 | **Thứ tự `Shift` trước `Folio`** (phụ thuộc cứng `Transaction.ShiftId` → `Shift`): `Shift` (L4) xây trước, đọc `Transaction` qua cổng `ITransactionCashReader` do `Folio` cài sau. Khác thứ tự đợt SRS (A-14). | dev (theo mặc định) | ✅ |
| D-06 | 2026-11-21 | **Mặc định ◐ đã xác nhận một lần:** Worker ở `{app_be}/App.Worker` ngoài lõi + context riêng · KHÔNG làm hộp thư thông báo trong ứng dụng riêng (chỉ `NotificationAlertSeen` của F-14-06) · bảng nội bộ không màn gắn module chủ ghi chúng (`NotificationScheduleState`, `NotificationAlertSeen` → `NotificationLog`). Không áp: endpoint bản đồ (S6), cấm đổi `WardId`, script SQL theo module (PMS dùng `sql-table/`). | dev (theo mặc định) | ✅ |
| D-07 | 2026-11-21 | **Ranh giới:** giữ `Reservation`, `Shift`, `EInvoice` mỗi cái 5 bảng (cảnh báo R34, không lỗi; chỉ tách khi gate đỏ) · 19 báo cáo MOD-15 gom 3 module (`RevenueReport` 7, `OperationsReport` 6, `GuestReport` 6) · `RoomPlan` và `Housekeeping` không có bảng, làm tay · `RoomBlock` tách khỏi `Room` (controller riêng theo tệp luồng) · `Hotel` giữ K77, F-02-14, F-02-15 (làm tay). | dev (theo mặc định) | ✅ |
| D-08 | 2026-11-21 | **Chốt danh sách 48 module** như mục 2 (số theo loại mục 1; đối chiếu bảng mục 3, dư 0; key → module đủ 80). | dev | ✅ |
| D-09 | 2026-11-21 | **Khuôn prompt v2 chặn việc sinh prompt — đã giải quyết.** Thử prompt `GuestClass` khuôn v2 cũ → `check-features` báo 7 lỗi vì khuôn giả định MỘT prompt = MỘT `module_no` của chức năng (PMS có 48 module trên 15 module SRS). `/pending` 2026-11-21 sửa khung (không phải PMS): khoá `plan_no` = số module kế hoạch = tiền tố tệp, `module_no` chỉ là nhóm chức năng; nhiều prompt được chung `module_no`; mỗi chức năng chỉ ở MỘT prompt; dự án cũ không đổi. Cùng prompt `GuestClass` + `plan_no: 1` + bảng `Customer` (chi-doc) → 0 lỗi. Đã sinh **10 prompt** cho module ✅ luồng. | AI (khung) · dev uỷ quyền "toàn quyền" | ✅ |
| D-10 | 2026-11-21 | **Nới S8: chạy NHIỀU TAB Claude song song, mỗi tab MỘT module — chỉ cho module KHÔNG phụ thuộc cứng nhau.** Dev (2026-11-21): "có thể đồng thời thực hiện nhiều module danh mục không", "mỗi tab Claude chạy 1 module", và xác nhận chuỗi từ `/arch-init` (init SRS) trở đi làm được ở phần mềm vệ tinh (mở tab ở `hms-pms`; lệnh `/…` và 16 agent lấy từ `.claude` đã đồng bộ; `_bmad/…` → `../../0.Core/_bmad/…`, `scripts/…` → `../hms/scripts/…`). Điều kiện (mục 9.0b — AI đề xuất ◐): (1) chỉ song song các module có cột "Phụ thuộc" không trỏ nhau — hiện 8 module độc lập: #1 GuestClass, #2 MeasureUnit, #3 BookingStatus, #5 ComplaintCategory, #6 PaymentMethod, #10 RoomType, #13 ServiceType, #14 Warehouse; (2) bước phỏng vấn + spec song song tự do (mỗi module chỉ ghi vào thư mục của nó); (3) tệp nối chung (BE: `PmsModule.cs`, `IPmsDbContext.cs`, mapping profile, danh sách quyền ở dự án test; FE: `main.routes.ts`, i18n) CHỈ MỘT tab sửa tại một thời điểm; (4) `dotnet build` / `dotnet test` / `npm run check` chạy TUẦN TỰ (một tab một lúc — cùng cây làm việc thì cùng khoá DLL); (5) không tab nào commit (dev commit sau mỗi đợt). Công cụ khoá: `scripts/tab-lock.mjs` (QP-9). | dev (chỉ đạo) · AI (điều kiện ◐) | ✅ |
| D-11 | 2026-11-21 | **`/gen-module 01` (GuestClass) chạy xong bằng chuỗi agent `pt-agent-*` ở phiên LÕI — thí điểm đạt.** Chuỗi: `dev-spec-writer` → `dev-backend` (+1 lượt sửa) → `gate-test-runner` + `gate-code-reviewer` (BE, độc lập) + `dev-frontend` → `gate-code-reviewer` (FE, độc lập) → điều phối tự rà 4c (`GuestClass/logs/4c-tu-ra.md`). Kết quả: spec lint sạch · BE build Release 0 lỗi / 0 cảnh báo · `App.Tests.PMS` 107 đạt / 0 đỏ (7 gate kiến trúc + bảng quyền R67) · r84 PASS · `entity-reuse-check` 2 ĐỦ · FE tsc / ngc sạch (bản sao — FE chưa `npm install`) · review BE: 0 chặn (2 nên sửa đã sửa) · review FE: 0 chặn, 1 chờ dev (cột Trạng thái icon hay pill — `decisions.md` #25). **Số đo (D-10):** tệp nối chung bộ sinh THẬT SỰ chạm — BE: `PmsModule.cs` (+8 using, registry, `AddRoutedRepository`/`AddRoleService`, `AddOperationalCategoryCache<GuestClass>`), `Persistence/IPmsDbContext.cs` (+2 `DbSet`), `Application/PmsMappingProfile.cs` (MỚI, dùng chung — module sau thêm khối), `Application/PmsCategoryRegistry.cs` (MỚI, 1 registry cho cả project), `README.md` của module, `App.Tests.PMS` (`AppSchemaRulesTests` + README + 7 gate dùng chung, `AppLogObjectIdRulesTests` Allow); FE: `features/main/main.routes.ts` (+10 dòng). Điểm kẹt khung: 11 mục `GAPS`/`DEVIATIONS` từ 3 agent → 4 `_pending` mới (cỡ trang · lỗi trùng không khoá ô · footer xoá · R27 concurrency), 1 mục trùng RD-90, còn lại là lỗi đầu vào / luật bắt buộc / nhiễu. **Còn lại cho coder:** build FE + xem bằng mắt M1–M4, chạy `scripts/sql/2026-11-21_sso-058_guest-class.sql` (SSO) + tạo bảng `dbo.GuestClass` / `dbo.Customer` (MOD-03) + chốt #25 và 6 quyết định nghiệp vụ ở `decisions.md`. | AI (thí điểm) · dev (uỷ quyền "toàn quyền") | ✅ |
| D-12 | 2026-11-21 | **`/gen-module 02` (MeasureUnit) — lượt THỬ chuẩn agent 1.0.3 / 1.0.4 (envelope §16 + `tab-lock`): đạt, tốt hơn GuestClass.** Chuỗi: `dev-spec-writer` → `dev-backend` → (`gate-test-runner` ‖ `gate-code-reviewer` BE ‖ `dev-frontend`) → `gate-code-reviewer` FE → tự rà 4c. **Số đo (MeasureUnit vs GuestClass):** spec 13,3 / 10,3 phút · BE **11,4 phút, 296K token, KHÔNG làm lại** vs 20 + 7,3 phút, 522K+ · test-runner 3,3 vs 3,4 · review BE 7 vs 11 phút (0 chặn; 1 nên sửa = câu báo trùng, trước 2 nên sửa là lỗi thật) · FE **10 phút, 270K, không làm lại** vs 17,5 phút, 456K · review FE 7,3 vs 14,5 phút (0 chặn, 1 cần dev chốt N của `CODE-LEN`). **Khoá `tab-lock`:** 6 tệp nối chung + khoá build, 3 agent build đồng thời — KHÔNG lần nào BẬN. **Tệp nối chung bộ sinh chạm (D-10):** `PmsModule.cs` · `Persistence/IPmsDbContext.cs` · `Application/PmsMappingProfile.cs` · `Application/PmsCategoryRegistry.cs` (chỉ chú thích) · `README.md` module + test · `FE/main/main.routes.ts` (+9 dòng). **Kết quả:** `App.Tests.PMS` 109 đạt / 0 đỏ · r84 PASS · `entity-reuse-check` 3/3 ĐỦ · FE tsc / ngc exit 0 (đối chứng dương) · `check:all` 16/19 (3 đỏ nền RD-90). **Điểm kẹt khung:** 6 mục `GAPS` ⇒ 0 `_pending` mới (`commandOnly` là khoá có sẵn; mã lỗi chuỗi / sqlCache = nhiễu; `trigger` = GuestClass #4). **Lỗi của điều phối:** prep-prompt diễn đạt sai chỗ khai `ConfirmUnitRename`; envelope ghi `Service` 26 cột (thật 23). **Kết luận kỹ thuật:** đủ điều kiện để dev cho CHẠY NHIỀU TAB (D-10) — còn việc dev: thử hai tab Claude thật, xem trình duyệt M1–M5, chốt `CODE-LEN` + #10 icon / pill. | AI (thí điểm) · dev (uỷ quyền) | ✅ |
| D-13 | 2026-11-21 | **UI/UX agent = NỢ, MẶC ĐỊNH HOÃN.** Dev: «UI agent có thể có tính năng nợ chưa cần chạy ngay vì tôi muốn chạy cơ bản hết đã, khi đó nó sẽ là việc tồn đọng». `/gen-module` Bước 1b: màn PHỨC TẠP (> 12 ô · ≥ 3 nhóm · ô phụ thuộc · lưới con · ≥ 2 tab / wizard · dev nói «phức tạp») ⇒ sinh bản CƠ BẢN theo `ux/kinds` (vẫn modal toàn màn, KHÔNG trang mới) + ghi nợ `modules/<Module>/ui-debt.md`; `--ui-ngay` (hoặc «làm đẹp <màn> ngay») chạy agent ngay. Trả nợ SAU KHI chạy hết module cơ bản: `/ui-design <Module> --tra-no` (giữ route / API / tên trường, chỉ đổi trình bày; áp bằng `/vibe`); `/ui-design --no` liệt kê nợ. Agent ƯU TIÊN control + style lõi có sẵn (Angular hiện hành); control hay chưa có ⇒ `_pending`. | dev | ✅ |

## 9. Gói đầu vào từng module

### 9.0 Phần chung của mọi gói

- **Chuỗi lệnh (mỗi module một phiên, S8):** `/gen-module NN` (đọc prompt module → `/sql-interview` [điểm duyệt duy nhất của dev] → `/spec-prep` → `/scaffold` hoặc `/analyst` → `/spec-lint` → `/developer` → `/fe-developer` → `/review` + `/fe-review`; hoãn `/test` — S11) → cập nhật mục 2 và 8 bằng `/plan-modules --cap-nhat`. Phần quy trình / tuỳ biến ngoài bộ sinh làm bằng `/vibe` (**lớp kiến trúc sửa TRƯỚC mã**).
- **Mặc định:** `moduleName: Main`, route `api/main/<controller>`, `dataContext` **B = Operational** (CSDL của phần mềm; chứa bảng `dbo` nghiệp vụ + bảng `adm` đồng bộ chỉ đọc — D-01), không FK vật lý, FE `features/main/<kebab>`, collation `Vietnamese_100_CI_AS` ◐ (A-60).
- **Quyết định chung áp mọi module:** A-10 (`HotelId`), A-59 (cột kiểm toán AUD4), A-60 (quy ước bảng), A-67 (nhật ký `adm.Log` một dòng mỗi trường), `_architecture/_session/conventions.md`.
- **Quyền cần seed:** bộ sinh tạo `Index · Detail · Edit · Delete · Export` (+ `Import` với danh mục); quyền riêng của quy trình lấy từ bảng key §3 của tệp luồng. Đăng ký chức năng ở SSO bằng script khuôn `sso-register-functions.sql` (`@AppCode = hms`) — dev tự chạy; tên quyền theo `Controller/Action`, mã hành động SRS chỉ làm cột truy vết (A-09).
- **Điều kiện hoàn thành:** build 0 lỗi · `/review` + `/fe-review` · gate kiến trúc xanh (`check-features`, `check-flow-keys`) · script SQL đã đăng ký quyền được dev chạy · cập nhật `_session` của module.
- **Không được làm:** sửa lõi (S1) · chạy song song module khác (S8) · đụng module khác · chạy SQL trên CSDL thật · build production FE từ phiên.
- **Không có cột `DepartmentId`** trong 86 bảng (PMS dùng `HotelId`) nên không phải thêm truy vấn vào `{AppPascal}DepartmentUsage` — trừ `Hotel` (QP-6).


### 9.0b Chạy nhiều tab song song (D-10)

- **Mở tab:** thư mục `hms-pms` (phần mềm vệ tinh), gõ `/gen-module NN`. Lệnh và agent lấy từ `.claude` đã đồng bộ; `.claude/settings.json` đã cấp quyền lõi + dự án. Dịch đường dẫn: `_bmad/…` → `../../0.Core/_bmad/…` (công cụ `_bmad/tests/*` CHẠY Ở thư mục lõi), `scripts/…` → `../hms/scripts/…` (công cụ dự án chạy ở `../hms`).
- **Chọn module song song:** chỉ những module mà cột "Phụ thuộc" (mục 2) không chứa nhau và `luong` ✅. Hiện: #1, #2, #3, #5, #6, #10, #13, #14. `RoomBlock` (#12) chờ Room (#11); `Product` (#16) chờ Service (#15).
- **Song song tự do:** `/sql-interview` (bạn duyệt) · `/spec-prep` · `/analyst` · `/spec-lint` — mỗi module chỉ ghi vào `modules/<Tên>/`.
- **MỘT tab một lúc (tuần tự hoá):** (a) tệp nối chung — BE: `PmsModule.cs`, `Persistence/IPmsDbContext.cs`, `Application/PmsMappingProfile.cs`, `Application/PmsCategoryRegistry.cs`, `README.md` của module, `PmsDepartmentUsage` (nếu chạm), ở `BE/Tests/App.Tests.PMS`: `Architecture/AppLogObjectIdRulesTests.cs` (Allow) + `AppSchemaRulesTests.cs` + `README.md`; FE: `main/main.routes.ts`, tệp i18n vi / en (đã đo ở GuestClass: chỉ `main.routes.ts`; i18n của module nằm trong thư mục module); (b) `dotnet build`, `dotnet test`, `npm run check:all`, `tsc`, `ngc`. Trước khi sửa một tệp nối chung hoặc chạy build, tab ghi dòng "đang sửa nối chung / đang build" vào `logs/gen-module.state.md` của module mình và NHÌN state của module khác; có tab đang giữ thì đợi. **Công cụ khoá: `node ../hms/scripts/tab-lock.mjs` (ở tab `hms-pms`; `PT_TAB_OWNER=<Module>` mỗi tab) — `acquire --file <tệp nối chung> --wait 600` / `release`, và `run --name build -- <lệnh>` cho mọi build / test / check; danh sách tệp ở `_architecture/_session/shared-files.md`; QP-9.**
- **Không tab nào commit / push.** Dev commit sau mỗi đợt (gom theo module để hoàn tác dễ).
- **Điểm cần theo dõi ở đợt đầu:** tệp nối chung nào bộ sinh thật sự sửa; có tệp nào bị tab này đè của tab kia không; thời gian một module (số đo ghi vào chuẩn agent §11).

### 9.0c Nợ UI/UX (D-13)

- **Xem nợ:** `/ui-design --no` (hoặc `Glob _contracts/modules/*/ui-debt.md`, đọc `trang_thai`: `no` · `dang-lam` · `da-tra`). Mỗi module có MÀN PHỨC TẠP chạy mặc định sẽ có một `ui-debt.md` (tab nào sinh module nấy tạo, không đụng tệp chung ⇒ không cần khoá).
- **Trả nợ:** chạy hết module cơ bản trước; sau đó theo lô cùng KIỂU màn (DỰ ĐOÁN, chưa đếm ô — chỉ `Service` đã có bản thử M2; còn lại đếm ở Bước 1b khi sinh: `Product`, `Hotel`, `Partner`, `RoomType`…) để thiết kế nhất quán: `/ui-design <Module> --tra-no` → dev duyệt `ui-design.md` (mục 8 «VIỆC ÁP DỤNG») → áp bằng `/vibe`. Bản thử có sẵn: `_plan/ui-design-trials/Service-M2.md` (form Dịch vụ) — dùng làm mẫu so với thiết kế Claude web.
- **Chưa có nợ nào:** GuestClass và MeasureUnit đều là màn đơn giản.

### 9.1 GuestClass

- **Tên / thư mục:** spec = controller = `GuestClass` · FE `features/main/guest-class` · route `api/main/GuestClass` · loại 📚 · tệp prompt: `01-GuestClass.md` (**đã sinh 2026-11-21**) · lớp L1, thứ 1/48.
- **Mục tiêu:** Quản lý danh mục phân hạng khách (ví dụ Thường, VIP, VVIP) gán cho khách hàng.
- **Nguồn:** `F-01-02-hang-khach`; SRS doc/modules/MOD-01_danh-muc-dung-chung.
- **Chức năng (1):** F-01-02 Hạng khách [chốt]
- **Bảng sở hữu:** `GuestClass` (10 cột, gốc).
- **Quan hệ logic:** không trỏ bảng của module khác.
- **Vai trò → controller:** QUAN_TRI — Quản trị viên → `GuestClass`.
- **Key quy trình:** không · **quy tắc** 19 dòng `R-…` ở các tệp chức năng · **quyết định liên quan:** A-58, A-62, A-63 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** không (cứng).
- **Còn mở:** —.
- **Phần bộ sinh KHÔNG làm:** Không — khớp bộ sinh baseline 01 (CRUD + Export/Import; ô chọn qua `categoryData`).

### 9.2 MeasureUnit — chạy `/gen-module` với tên spec **MeasureUnit**, entity gốc `Unit` (D-02)

- **Tên / thư mục:** spec = controller = `MeasureUnit` · FE `features/main/measure-unit` · route `api/main/MeasureUnit` · loại 📚 · tệp prompt: `02-MeasureUnit.md` (**đã sinh 2026-11-21**) · lớp L1, thứ 2/48.
- **Mục tiêu:** Quản lý danh mục đơn vị đo (Cái, Chai, Lon, Đêm, Giờ, Phần…) gán cho dịch vụ và sản phẩm.
- **Nguồn:** `F-01-03-don-vi-tinh`; SRS doc/modules/MOD-01_danh-muc-dung-chung.
- **Chức năng (1):** F-01-03 Đơn vị tính [chốt]
- **Bảng sở hữu:** `Unit` (8 cột, gốc).
- **Quan hệ logic:** không trỏ bảng của module khác.
- **Vai trò → controller:** QUAN_TRI — Quản trị viên → `MeasureUnit`.
- **Key quy trình:** không · **quy tắc** 19 dòng `R-…` ở các tệp chức năng · **quyết định liên quan:** A-58, A-62, A-63 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** không (cứng).
- **Còn mở:** —.
- **Phần bộ sinh KHÔNG làm:** Không — khớp bộ sinh baseline 01 (CRUD + Export/Import; ô chọn qua `categoryData`).

### 9.3 BookingStatus

- **Tên / thư mục:** spec = controller = `BookingStatus` · FE `features/main/booking-status` · route `api/main/BookingStatus` · loại 📚 · tệp prompt: `03-BookingStatus.md` (**đã sinh 2026-11-21**) · lớp L1, thứ 3/48.
- **Mục tiêu:** Quản lý danh mục nguồn đặt phòng (Trực tiếp, Điện thoại, Website, OTA…) gắn vào đơn đặt phòng làm nhãn tham khảo.
- **Nguồn:** `F-01-04-nguon-dat-phong`; SRS doc/modules/MOD-01_danh-muc-dung-chung.
- **Chức năng (1):** F-01-04 Nguồn đặt phòng [chốt]
- **Bảng sở hữu:** `BookingStatus` (8 cột, gốc).
- **Quan hệ logic:** không trỏ bảng của module khác.
- **Vai trò → controller:** QUAN_TRI — Quản trị viên → `BookingStatus`.
- **Key quy trình:** không · **quy tắc** 17 dòng `R-…` ở các tệp chức năng · **quyết định liên quan:** A-58, A-62, A-63 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** không (cứng).
- **Còn mở:** —.
- **Phần bộ sinh KHÔNG làm:** Không — khớp bộ sinh baseline 01 (CRUD + Export/Import; ô chọn qua `categoryData`).

### 9.4 AdvancedNote

- **Tên / thư mục:** spec = controller = `AdvancedNote` · FE `features/main/advanced-note` · route `api/main/AdvancedNote` · loại 📚 · tệp prompt: `04-AdvancedNote.md` (**chưa sinh** — chờ chốt luồng, D-03) · lớp L1, thứ 4/48.
- **Mục tiêu:** Quản lý danh mục nhãn ghi chú nâng cao gắn vào phòng (ví dụ "Phòng hướng biển", "Cần dọn kỹ"); mỗi nhãn có thể phân loại hiển thị cho khách hoặc chỉ nhân viên.
- **Nguồn:** `F-01-05-ghi-chu-nang-cao`; SRS doc/modules/MOD-01_danh-muc-dung-chung.
- **Chức năng (1):** F-01-05 Ghi chú nâng cao [đề xuất]
- **Bảng sở hữu:** `AdvancedNote` (9 cột, gốc).
- **Quan hệ logic:** không trỏ bảng của module khác.
- **Vai trò → controller:** QUAN_TRI — Quản trị viên → `AdvancedNote`.
- **Key quy trình:** không · **quy tắc** 18 dòng `R-…` ở các tệp chức năng · **quyết định liên quan:** A-58, A-62, A-63 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** không (cứng).
- **Còn mở:** OQ-M01-003.
- **Phần bộ sinh KHÔNG làm:** Không — khớp bộ sinh baseline 01 (CRUD + Export/Import; ô chọn qua `categoryData`).

### 9.5 ComplaintCategory

- **Tên / thư mục:** spec = controller = `ComplaintCategory` · FE `features/main/complaint-category` · route `api/main/ComplaintCategory` · loại 📚 · tệp prompt: `05-ComplaintCategory.md` (**đã sinh 2026-11-21**) · lớp L1, thứ 5/48.
- **Mục tiêu:** Quản lý danh mục loại khiếu nại dùng khi ghi khiếu nại ở MOD-13 (Khiếu nại và đền bù).
- **Nguồn:** `F-01-06-loai-khieu-nai`; SRS doc/modules/MOD-01_danh-muc-dung-chung.
- **Chức năng (1):** F-01-06 Loại khiếu nại [chốt]
- **Bảng sở hữu:** `ComplaintCategory` (8 cột, gốc).
- **Quan hệ logic:** không trỏ bảng của module khác.
- **Vai trò → controller:** QUAN_TRI — Quản trị viên → `ComplaintCategory`.
- **Key quy trình:** không · **quy tắc** 15 dòng `R-…` ở các tệp chức năng · **quyết định liên quan:** A-58, A-62, A-63 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** không (cứng).
- **Còn mở:** —.
- **Phần bộ sinh KHÔNG làm:** Không — khớp bộ sinh baseline 01 (CRUD + Export/Import; ô chọn qua `categoryData`).

### 9.6 PaymentMethod — chạy `/gen-module` với tên spec **PaymentMethod**, entity gốc `Payment` (D-02)

- **Tên / thư mục:** spec = controller = `PaymentMethod` · FE `features/main/payment-method` · route `api/main/PaymentMethod` · loại 📚 · tệp prompt: `06-PaymentMethod.md` (**đã sinh 2026-11-21**) · lớp L1, thứ 6/48.
- **Mục tiêu:** Quản lý danh mục hình thức thanh toán (Tiền mặt, Chuyển khoản, Thẻ…) chọn khi tạo đơn đặt phòng; chỉ là nhãn tham khảo, không phải dịch vụ thanh toán.
- **Nguồn:** `F-01-07-hinh-thuc-thanh-toan`; SRS doc/modules/MOD-01_danh-muc-dung-chung.
- **Chức năng (1):** F-01-07 Hình thức thanh toán [chốt]
- **Bảng sở hữu:** `Payment` (8 cột, gốc).
- **Quan hệ logic:** không trỏ bảng của module khác.
- **Vai trò → controller:** QUAN_TRI — Quản trị viên → `PaymentMethod`.
- **Key quy trình:** không · **quy tắc** 18 dòng `R-…` ở các tệp chức năng · **quyết định liên quan:** A-58, A-62, A-63 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** không (cứng).
- **Còn mở:** —.
- **Phần bộ sinh KHÔNG làm:** Không — khớp bộ sinh baseline 01 (CRUD + Export/Import; ô chọn qua `categoryData`).

### 9.7 Hotel

- **Tên / thư mục:** spec = controller = `Hotel` · FE `features/main/hotel` · route `api/main/Hotel` · loại 🗂 · tệp prompt: `07-Hotel.md` (**chưa sinh** — chờ chốt luồng, D-03) · lớp L2, thứ 7/48.
- **Mục tiêu:** Quản lý danh sách khách sạn của công ty và thông tin chung của từng khách sạn: liên hệ và pháp lý, giờ chuẩn nhận và trả phòng, phút ân hạn, mười ba tham số vận hành, công tắc kết nối kênh bán, mức thuế và phí dịch vụ mặc định.
- **Nguồn:** `F-02-01-khach-san`, `F-02-14-kiem-tra-san-sang-khach-san`, `F-02-15-sao-chep-danh-muc-tu-khach-san-khac`; SRS doc/modules/MOD-02_cau-hinh-khach-san.
- **Chức năng (3):** F-02-01 Khách sạn [đề xuất] · F-02-14 Kiểm tra sẵn sàng khách sạn [chốt] · F-02-15 Sao chép danh mục từ khách sạn khác [chốt]
- **Bảng sở hữu:** `Hotel` (38 cột, gốc).
- **Quan hệ logic:** không trỏ bảng của module khác; `Hotel.Code` = `adm.Department.Code` (nối bằng mã, join được trong CSDL — A-57, D-01).
- **Vai trò → controller:** QUAN_TRI — Quản trị viên → `Hotel`; quyền riêng (tệp luồng §3): Create.
- **Key quy trình:** K77 · **quy tắc** 106 dòng `R-…` ở các tệp chức năng · **quyết định liên quan:** A-52…A-54, A-56, A-57, A-62 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** không (cứng) · cần có: H1 HotelContext, H3 cổng sự kiện (1 chức năng nhắc EV).
- **Còn mở:** OQ-M02-005, OQ-M02-009, OQ-M02-027, OQ-M02-035, OQ-M02-037, OQ-M02-040, OQ-M02-054.
- **Phần bộ sinh KHÔNG làm:** CRUD do bộ sinh; phần nghiệp vụ ngoài CRUD (quy tắc `R-…` của các chức năng, thao tác ghi nhiều bảng) làm ở `*.Custom.cs` / `/vibe`.

### 9.8 Zone

- **Tên / thư mục:** spec = controller = `Zone` · FE `features/main/zone` · route `api/main/Zone` · loại 📚 · tệp prompt: `08-Zone.md` (**chưa sinh** — chờ chốt luồng, D-03) · lớp L2, thứ 8/48.
- **Mục tiêu:** Quản lý các khu vực của MỘT khách sạn (khu phòng nghỉ, bếp, SPA, khu khác).
- **Nguồn:** `F-02-02-khu-vuc`; SRS doc/modules/MOD-02_cau-hinh-khach-san.
- **Chức năng (1):** F-02-02 Khu vực [đề xuất]
- **Bảng sở hữu:** `Zone` (10 cột, gốc).
- **Quan hệ logic:** không trỏ bảng của module khác.
- **Vai trò → controller:** QUAN_TRI — Quản trị viên → `Zone`.
- **Key quy trình:** không · **quy tắc** 19 dòng `R-…` ở các tệp chức năng · **quyết định liên quan:** A-52…A-54, A-56, A-57, A-62 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** không (cứng) · cần có: H1 HotelContext.
- **Còn mở:** OQ-M02-013, OQ-M02-051.
- **Phần bộ sinh KHÔNG làm:** Không — khớp bộ sinh baseline 01 (CRUD + Export/Import; ô chọn qua `categoryData`).

### 9.9 Floor

- **Tên / thư mục:** spec = controller = `Floor` · FE `features/main/floor` · route `api/main/Floor` · loại 📚 · tệp prompt: `09-Floor.md` (**chưa sinh** — chờ chốt luồng, D-03) · lớp L2, thứ 9/48.
- **Mục tiêu:** Quản lý các tầng của một khu vực trong khách sạn đang mở.
- **Nguồn:** `F-02-03-tang`; SRS doc/modules/MOD-02_cau-hinh-khach-san.
- **Chức năng (1):** F-02-03 Tầng [đề xuất]
- **Bảng sở hữu:** `Floor` (10 cột, gốc).
- **Quan hệ logic:** Zone (Floor→Zone).
- **Vai trò → controller:** QUAN_TRI — Quản trị viên → `Floor`.
- **Key quy trình:** không · **quy tắc** 19 dòng `R-…` ở các tệp chức năng · **quyết định liên quan:** A-52…A-54, A-56, A-57, A-62 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** #8 Zone · cần có: H1 HotelContext.
- **Còn mở:** OQ-M02-028.
- **Phần bộ sinh KHÔNG làm:** Không — khớp bộ sinh baseline 01 (CRUD + Export/Import; ô chọn qua `categoryData`).

### 9.10 RoomType

- **Tên / thư mục:** spec = controller = `RoomType` · FE `features/main/room-type` · route `api/main/RoomType` · loại 📚 · tệp prompt: `10-RoomType.md` (**đã sinh 2026-11-21**) · lớp L2, thứ 10/48.
- **Mục tiêu:** Quản lý các hạng phòng của một khách sạn (ví dụ Standard, Deluxe).
- **Nguồn:** `F-02-04-loai-phong`; SRS doc/modules/MOD-02_cau-hinh-khach-san.
- **Chức năng (1):** F-02-04 Loại phòng [chốt]
- **Bảng sở hữu:** `RoomType` (10 cột, gốc).
- **Quan hệ logic:** không trỏ bảng của module khác.
- **Vai trò → controller:** QUAN_TRI — Quản trị viên → `RoomType`.
- **Key quy trình:** không · **quy tắc** 20 dòng `R-…` ở các tệp chức năng · **quyết định liên quan:** A-52…A-54, A-56, A-57, A-62 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** không (cứng) · cần có: H1 HotelContext, H3 cổng sự kiện (1 chức năng nhắc EV).
- **Còn mở:** —.
- **Phần bộ sinh KHÔNG làm:** Không — khớp bộ sinh baseline 01 (CRUD + Export/Import; ô chọn qua `categoryData`).

### 9.11 Room

- **Tên / thư mục:** spec = controller = `Room` · FE `features/main/room` · route `api/main/Room` · loại 🗂 · tệp prompt: `11-Room.md` (**chưa sinh** — chờ chốt luồng, D-03) · lớp L2, thứ 11/48.
- **Mục tiêu:** Quản lý các phòng vật lý của MỘT khách sạn: thêm lẻ, thêm theo dải (tối đa 1000 phòng mỗi lần, có bước xem trước), nhập từ file CSV (tối đa 1000 dòng và 2 MB, có bước xem trước), sửa, xoá, và bốn thao tác hàng loạt trên các…
- **Nguồn:** `F-02-05-phong`, `F-02-07-phong-thong-nhau`, `F-02-08-ghi-chu-nang-cao-gan-phong`; SRS doc/modules/MOD-02_cau-hinh-khach-san.
- **Chức năng (3):** F-02-05 Phòng [đề xuất] · F-02-07 Phòng thông nhau [chốt] · F-02-08 Ghi chú nâng cao gắn phòng [chốt]
- **Bảng sở hữu:** `Room` (14 cột, gốc) · `RoomConnection` (2 cột, con / nội bộ) · `RoomAdvancedNote` (2 cột, con / nội bộ).
- **Quan hệ logic:** Zone (Room→Zone) · Floor (Room→Floor) · RoomType (Room→RoomType) · AdvancedNote (RoomAdvancedNote→AdvancedNote).
- **Vai trò → controller:** QUAN_TRI — Quản trị viên · QUAN_LY — Quản lý khách sạn → `Room`.
- **Key quy trình:** không · **quy tắc** 67 dòng `R-…` ở các tệp chức năng · **quyết định liên quan:** A-52…A-54, A-56, A-57, A-62 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** #8 Zone, #9 Floor, #10 RoomType, #4 AdvancedNote · cần có: H1 HotelContext, H3 cổng sự kiện (1 chức năng nhắc EV).
- **Còn mở:** OQ-M02-046.
- **Phần bộ sinh KHÔNG làm:** CRUD do bộ sinh; phần nghiệp vụ ngoài CRUD (quy tắc `R-…` của các chức năng, thao tác ghi nhiều bảng) làm ở `*.Custom.cs` / `/vibe`.

### 9.12 RoomBlock

- **Tên / thư mục:** spec = controller = `RoomBlock` · FE `features/main/room-block` · route `api/main/RoomBlock` · loại 🔁 · tệp prompt: `12-RoomBlock.md` (**đã sinh 2026-11-21**) · lớp L2, thứ 12/48.
- **Mục tiêu:** Khoá một phòng khỏi việc nhận khách khi phòng hỏng hoặc cần bảo trì (OutOfOrder: hỏng tạm thời, bắt buộc có ngày cuối dự kiến; OutOfService: ngừng phục vụ dài hạn, không có ngày cuối).
- **Nguồn:** `F-02-06-khoa-phong`; SRS doc/modules/MOD-02_cau-hinh-khach-san.
- **Chức năng (1):** F-02-06 Khoá phòng [chốt]
- **Bảng sở hữu:** `RoomBlock` (12 cột, gốc).
- **Quan hệ logic:** Room (RoomBlock→Room).
- **Vai trò → controller:** QUAN_LY — Quản lý khách sạn → `RoomBlock`; quyền riêng (tệp luồng §3): Close, Create, Extend.
- **Key quy trình:** K78, K79, K80 · **quy tắc** 29 dòng `R-…` ở các tệp chức năng · **quyết định liên quan:** A-52…A-54, A-56, A-57, A-62 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** #11 Room · cần có: H1 HotelContext, H3 cổng sự kiện (1 chức năng nhắc EV).
- **Còn mở:** —.
- **Phần bộ sinh KHÔNG làm:** Bộ sinh chỉ dựng khung CRUD đọc / sửa dữ liệu; **toàn bộ quy trình** (chuyển trạng thái, GATE, TX, sự kiện EV, nhật ký quy trình) làm tay / `/vibe`.

### 9.13 ServiceType

- **Tên / thư mục:** spec = controller = `ServiceType` · FE `features/main/service-type` · route `api/main/ServiceType` · loại 📚 · tệp prompt: `13-ServiceType.md` (**đã sinh 2026-11-21**) · lớp L2, thứ 13/48.
- **Mục tiêu:** Quản lý các loại dịch vụ và loại thanh toán của MỘT khách sạn (ví dụ "Phòng", "Minibar", "Thanh toán tiền", "Đặt cọc", "Hoàn tiền").
- **Nguồn:** `F-02-09-loai-dich-vu`; SRS doc/modules/MOD-02_cau-hinh-khach-san.
- **Chức năng (1):** F-02-09 Loại dịch vụ [chốt]
- **Bảng sở hữu:** `ServiceType` (12 cột, gốc).
- **Quan hệ logic:** không trỏ bảng của module khác.
- **Vai trò → controller:** QUAN_TRI — Quản trị viên → `ServiceType`.
- **Key quy trình:** không · **quy tắc** 23 dòng `R-…` ở các tệp chức năng · **quyết định liên quan:** A-52…A-54, A-56, A-57, A-62 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** không (cứng) · cần có: H1 HotelContext.
- **Còn mở:** —.
- **Phần bộ sinh KHÔNG làm:** Không — khớp bộ sinh baseline 01 (CRUD + Export/Import; ô chọn qua `categoryData`).

### 9.14 Warehouse

- **Tên / thư mục:** spec = controller = `Warehouse` · FE `features/main/warehouse` · route `api/main/Warehouse` · loại 📚 · tệp prompt: `14-Warehouse.md` (**đã sinh 2026-11-21**) · lớp L2, thứ 14/48.
- **Mục tiêu:** Quản lý danh sách kho của MỘT khách sạn (Kho chính, kho quầy bar, kho tầng).
- **Nguồn:** `F-02-16-danh-muc-kho`; SRS doc/modules/MOD-02_cau-hinh-khach-san.
- **Chức năng (1):** F-02-16 Danh mục kho [chốt]
- **Bảng sở hữu:** `Warehouse` (9 cột, gốc).
- **Quan hệ logic:** không trỏ bảng của module khác.
- **Vai trò → controller:** QUAN_LY_KHO — Quản lý kho → `Warehouse`.
- **Key quy trình:** không · **quy tắc** 19 dòng `R-…` ở các tệp chức năng · **quyết định liên quan:** A-52…A-54, A-56, A-57, A-62 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** không (cứng) · cần có: H1 HotelContext.
- **Còn mở:** —.
- **Phần bộ sinh KHÔNG làm:** Không — khớp bộ sinh baseline 01 (CRUD + Export/Import; ô chọn qua `categoryData`).

### 9.15 Service

- **Tên / thư mục:** spec = controller = `Service` · FE `features/main/service` · route `api/main/Service` · loại 🗂 · tệp prompt: `15-Service.md` (**chưa sinh** — chờ chốt luồng, D-03) · lớp L2, thứ 15/48.
- **Mục tiêu:** Quản lý các dịch vụ cụ thể của MỘT khách sạn: dịch vụ khách dùng (Revenue) và phương thức thanh toán (Payment).
- **Nguồn:** `F-02-10-dich-vu`, `F-02-12-gan-dich-vu-cau-hinh`; SRS doc/modules/MOD-02_cau-hinh-khach-san.
- **Chức năng (2):** F-02-10 Dịch vụ (kể cả giá, thuế, phí) [đề xuất] · F-02-12 Gán dịch vụ cấu hình [đề xuất]
- **Bảng sở hữu:** `Service` (23 cột, gốc) · `HotelServiceBinding` (7 cột, con / nội bộ).
- **Quan hệ logic:** ServiceType (Service→ServiceType) · MeasureUnit (Service→Unit) · Warehouse (Service→Warehouse).
- **Vai trò → controller:** QUAN_TRI — Quản trị viên → `Service`.
- **Key quy trình:** không · **quy tắc** 60 dòng `R-…` ở các tệp chức năng · **quyết định liên quan:** A-52…A-54, A-56, A-57, A-62 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** #13 ServiceType, #2 MeasureUnit, #14 Warehouse · cần có: H1 HotelContext.
- **Còn mở:** OQ-M02-005, OQ-M02-017, OQ-M02-042, OQ-M02-044, OQ-M02-045, OQ-M02-006.
- **Phần bộ sinh KHÔNG làm:** CRUD do bộ sinh; phần nghiệp vụ ngoài CRUD (quy tắc `R-…` của các chức năng, thao tác ghi nhiều bảng) làm ở `*.Custom.cs` / `/vibe`.

### 9.16 Product

- **Tên / thư mục:** spec = controller = `Product` · FE `features/main/product` · route `api/main/Product` · loại 🗂 · tệp prompt: `16-Product.md` (**đã sinh 2026-11-21**) · lớp L2, thứ 16/48.
- **Mục tiêu:** Quản lý hàng hoá bán kèm của MỘT khách sạn (ví dụ bia, nước ngọt trong Minibar) và gắn mỗi sản phẩm vào một hoặc nhiều dịch vụ có BillType 1 (BillItems) qua bảng nối ProductsService.
- **Nguồn:** `F-02-11-san-pham-va-lien-ket-voi-dich-vu`; SRS doc/modules/MOD-02_cau-hinh-khach-san.
- **Chức năng (1):** F-02-11 Sản phẩm và liên kết với dịch vụ [chốt]
- **Bảng sở hữu:** `Product` (15 cột, gốc) · `ProductsService` (2 cột, con / nội bộ).
- **Quan hệ logic:** MeasureUnit (Product→Unit) · Service (ProductsService→Service).
- **Vai trò → controller:** QUAN_LY_KHO — Quản lý kho → `Product`.
- **Key quy trình:** không · **quy tắc** 24 dòng `R-…` ở các tệp chức năng · **quyết định liên quan:** A-52…A-54, A-56, A-57, A-62 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** #2 MeasureUnit, #15 Service · cần có: H1 HotelContext.
- **Còn mở:** —.
- **Phần bộ sinh KHÔNG làm:** CRUD do bộ sinh; phần nghiệp vụ ngoài CRUD (quy tắc `R-…` của các chức năng, thao tác ghi nhiều bảng) làm ở `*.Custom.cs` / `/vibe`.

### 9.17 TaxAndServiceCharge

- **Tên / thư mục:** spec = controller = `TaxAndServiceCharge` · FE `features/main/tax-and-service-charge` · route `api/main/TaxAndServiceCharge` · loại 📚 · tệp prompt: `17-TaxAndServiceCharge.md` (**chưa sinh** — chờ chốt luồng, D-03) · lớp L2, thứ 17/48.
- **Mục tiêu:** Quản lý danh sách các mức phần trăm thuế và phí dịch vụ của MỘT khách sạn để chọn nhanh khi cấu hình thuế suất (TaxRate) và phí dịch vụ (ServiceCharge) của dịch vụ, tránh gõ tay lặp lại.
- **Nguồn:** `F-02-13-thue-va-phi`; SRS doc/modules/MOD-02_cau-hinh-khach-san.
- **Chức năng (1):** F-02-13 Thuế và phí [đề xuất]
- **Bảng sở hữu:** `TaxAndServiceCharge` (9 cột, gốc).
- **Quan hệ logic:** không trỏ bảng của module khác.
- **Vai trò → controller:** QUAN_TRI — Quản trị viên → `TaxAndServiceCharge`.
- **Key quy trình:** không · **quy tắc** 16 dòng `R-…` ở các tệp chức năng · **quyết định liên quan:** A-52…A-54, A-56, A-57, A-62 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** không (cứng) · cần có: H1 HotelContext.
- **Còn mở:** OQ-M02-005, OQ-M02-007, OQ-M02-008.
- **Phần bộ sinh KHÔNG làm:** Không — khớp bộ sinh baseline 01 (CRUD + Export/Import; ô chọn qua `categoryData`).

### 9.18 PartnerGroup

- **Tên / thư mục:** spec = controller = `PartnerGroup` · FE `features/main/partner-group` · route `api/main/PartnerGroup` · loại 📚 · tệp prompt: `18-PartnerGroup.md` (**chưa sinh** — chờ chốt luồng, D-03) · lớp L3, thứ 18/48.
- **Mục tiêu:** Quản lý danh mục nhóm nguồn khách (kênh bán) của MỘT khách sạn: Khách lẻ, Đại lý, OTA, Khách quen hoặc Công ty… Nhóm nguồn khách là khoá tra bảng giá mặc định khi đặt phòng (MOD-04) và là nhóm mà mỗi đối tác (F-03-02) thuộc…
- **Nguồn:** `F-03-01-nhom-nguon-khach`; SRS doc/modules/MOD-03_khach-hang-doi-tac.
- **Chức năng (1):** F-03-01 Nhóm nguồn khách [đề xuất]
- **Bảng sở hữu:** `PartnerGroup` (10 cột, gốc).
- **Quan hệ logic:** không trỏ bảng của module khác.
- **Vai trò → controller:** QUAN_TRI — Quản trị viên → `PartnerGroup`.
- **Key quy trình:** không · **quy tắc** 22 dòng `R-…` ở các tệp chức năng · **quyết định liên quan:** A-46…A-48 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** không (cứng) · cần có: H1 HotelContext.
- **Còn mở:** OQ-M03-001, OQ-M03-002, OQ-M03-010, Q-61.
- **Phần bộ sinh KHÔNG làm:** Không — khớp bộ sinh baseline 01 (CRUD + Export/Import; ô chọn qua `categoryData`).

### 9.19 Partner

- **Tên / thư mục:** spec = controller = `Partner` · FE `features/main/partner` · route `api/main/Partner` · loại 🗂 · tệp prompt: `19-Partner.md` (**chưa sinh** — chờ chốt luồng, D-03) · lớp L3, thứ 19/48.
- **Mục tiêu:** Quản lý đối tác của MỘT khách sạn: bên đặt hoặc bên chịu trách nhiệm giá (doanh nghiệp, đại lý, OTA, hoặc một cá nhân khách quen), kèm đối tác mặc định "Khách lẻ" của khách sạn đó.
- **Nguồn:** `F-03-02-doi-tac`; SRS doc/modules/MOD-03_khach-hang-doi-tac.
- **Chức năng (1):** F-03-02 Đối tác [đề xuất]
- **Bảng sở hữu:** `Partner` (15 cột, gốc).
- **Quan hệ logic:** PartnerGroup (Partner→PartnerGroup).
- **Vai trò → controller:** QUAN_TRI — Quản trị viên → `Partner`.
- **Key quy trình:** không · **quy tắc** 32 dòng `R-…` ở các tệp chức năng · **quyết định liên quan:** A-46…A-48 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** #18 PartnerGroup · cần có: H1 HotelContext.
- **Còn mở:** OQ-M03-001, OQ-M03-002, OQ-M03-005, OQ-M03-006, OQ-M03-007, OQ-M03-010, OQ-M03-011, OQ-M03-035, OQ-M03-047, Q-61.
- **Phần bộ sinh KHÔNG làm:** CRUD do bộ sinh; phần nghiệp vụ ngoài CRUD (quy tắc `R-…` của các chức năng, thao tác ghi nhiều bảng) làm ở `*.Custom.cs` / `/vibe`.

### 9.20 Customer

- **Tên / thư mục:** spec = controller = `Customer` · FE `features/main/customer` · route `api/main/Customer` · loại 🗂 · tệp prompt: `20-Customer.md` (**chưa sinh** — chờ chốt luồng, D-03) · lớp L3, thứ 20/48.
- **Mục tiêu:** Quản lý hồ sơ khách (người thực sự ở phòng) của MỘT khách sạn: xem, tìm, lọc; thêm kèm cảnh báo mềm khi trùng khách; sửa; xoá hồ sơ tạo nhầm chưa được tham chiếu.
- **Nguồn:** `F-03-03-khach-hang`, `F-03-04-dong-y-nhan-thong-bao`, `F-03-05-an-danh-hoa-khach`, `F-03-07-gop-khach`, `F-03-08-sao-chep-ho-so-khach-tu-khach-san-khac`; SRS doc/modules/MOD-03_khach-hang-doi-tac.
- **Chức năng (5):** F-03-03 Khách hàng [đề xuất] · F-03-04 Đồng ý nhận thông báo [đề xuất] · F-03-05 Ẩn danh hoá khách [đề xuất] · F-03-07 Gộp khách [đề xuất] · F-03-08 Sao chép hồ sơ khách từ khách sạn khác [đề xuất]
- **Bảng sở hữu:** `Customer` (21 cột, gốc) · `CustomerChannelConsent` (9 cột, con / nội bộ).
- **Quan hệ logic:** GuestClass (Customer→GuestClass); `NationalityId` → `adm.Nationality` (bản đồng bộ, chỉ đọc — D-01).
- **Vai trò → controller:** LE_TAN — Lễ tân · QUAN_TRI — Quản trị viên → `Customer`; quyền riêng (tệp luồng §3): Anonymize, Copy, Create, Delete, Merge.
- **Key quy trình:** K68, K69, K70, K71, K72 · **quy tắc** 177 dòng `R-…` ở các tệp chức năng · **quyết định liên quan:** A-46…A-48 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** #1 GuestClass · cần có: H1 HotelContext, H3 cổng sự kiện (5 chức năng nhắc EV).
- **Còn mở:** Q-61, OQ-M03-003, OQ-M03-005, OQ-M03-008, OQ-M03-010, OQ-M03-011, OQ-M03-023, OQ-M03-024, OQ-M03-031, OQ-M03-038, OQ-M03-045, OQ-M03-047, OQ-M03-048, OQ-M03-049 … (+8).
- **Phần bộ sinh KHÔNG làm:** CRUD do bộ sinh; phần nghiệp vụ ngoài CRUD (quy tắc `R-…` của các chức năng, thao tác ghi nhiều bảng) làm ở `*.Custom.cs` / `/vibe`.

### 9.21 TicketPriceForDay

- **Tên / thư mục:** spec = controller = `TicketPriceForDay` · FE `features/main/ticket-price-for-day` · route `api/main/TicketPriceForDay` · loại 🗂 · tệp prompt: `21-TicketPriceForDay.md` (**chưa sinh** — chờ chốt luồng, D-03) · lớp L3, thứ 21/48.
- **Mục tiêu:** Cho Quản lý khách sạn xem và sửa hàng loạt giá phòng từng đêm của từng loại phòng, cho MỘT nhóm nguồn khách, trên lưới loại phòng và ngày (Tìm kiếm, rồi Lưu tạm, rồi Áp dụng); dựng nhanh bảng giá bằng Sao chép giá từ nhóm…
- **Nguồn:** `F-04-01-gia-theo-ngay`; SRS doc/modules/MOD-04_bang-gia.
- **Chức năng (1):** F-04-01 Giá theo ngày [đề xuất]
- **Bảng sở hữu:** `TicketPriceForDay` (10 cột, gốc).
- **Quan hệ logic:** PartnerGroup (TicketPriceForDay→PartnerGroup) · RoomType (TicketPriceForDay→RoomType).
- **Vai trò → controller:** QUAN_LY — Quản lý khách sạn → `TicketPriceForDay`.
- **Key quy trình:** không · **quy tắc** 50 dòng `R-…` ở các tệp chức năng · **quyết định liên quan:** A-68 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** #18 PartnerGroup, #10 RoomType · cần có: H1 HotelContext, H3 cổng sự kiện (1 chức năng nhắc EV).
- **Còn mở:** Q-61, OQ-M04-001, OQ-M04-005, OQ-M04-006, OQ-M04-015, OQ-M04-018, OQ-M04-021.
- **Phần bộ sinh KHÔNG làm:** CRUD do bộ sinh; phần nghiệp vụ ngoài CRUD (quy tắc `R-…` của các chức năng, thao tác ghi nhiều bảng) làm ở `*.Custom.cs` / `/vibe`.

### 9.22 TicketPriceForHour

- **Tên / thư mục:** spec = controller = `TicketPriceForHour` · FE `features/main/ticket-price-for-hour` · route `api/main/TicketPriceForHour` · loại 🗂 · tệp prompt: `22-TicketPriceForHour.md` (**chưa sinh** — chờ chốt luồng, D-03) · lớp L3, thứ 22/48.
- **Mục tiêu:** Cho Quản lý khách sạn khai báo giá thuê phòng theo giờ: mỗi tiêu đề gắn với MỘT loại phòng và MỘT nhóm nguồn khách, chứa các mốc giờ, mỗi mốc có bảy giá theo thứ trong tuần.
- **Nguồn:** `F-04-02-gia-theo-gio`; SRS doc/modules/MOD-04_bang-gia.
- **Chức năng (1):** F-04-02 Giá theo giờ [đề xuất]
- **Bảng sở hữu:** `TicketPriceForHour` (10 cột, gốc) · `TicketPriceForHourItem` (10 cột, con / nội bộ) · `TicketPriceHourSetting` (8 cột, con / nội bộ).
- **Quan hệ logic:** PartnerGroup (TicketPriceForHour→PartnerGroup) · RoomType (TicketPriceForHour→RoomType).
- **Vai trò → controller:** QUAN_LY — Quản lý khách sạn → `TicketPriceForHour`.
- **Key quy trình:** không · **quy tắc** 45 dòng `R-…` ở các tệp chức năng · **quyết định liên quan:** A-68 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** #18 PartnerGroup, #10 RoomType · cần có: H1 HotelContext, H3 cổng sự kiện (1 chức năng nhắc EV).
- **Còn mở:** Q-61, OQ-M04-001, OQ-M04-002, OQ-M04-004, OQ-M04-005, OQ-M04-007, OQ-M04-009, OQ-M04-019, OQ-M04-021.
- **Phần bộ sinh KHÔNG làm:** CRUD do bộ sinh; phần nghiệp vụ ngoài CRUD (quy tắc `R-…` của các chức năng, thao tác ghi nhiều bảng) làm ở `*.Custom.cs` / `/vibe`.

### 9.23 TicketPriceEarlyLate

- **Tên / thư mục:** spec = controller = `TicketPriceEarlyLate` · FE `features/main/ticket-price-early-late` · route `api/main/TicketPriceEarlyLate` · loại 🗂 · tệp prompt: `23-TicketPriceEarlyLate.md` (**chưa sinh** — chờ chốt luồng, D-03) · lớp L3, thứ 23/48.
- **Mục tiêu:** Cho Quản lý khách sạn khai báo phụ phí khi khách nhận phòng sớm hơn giờ chuẩn hoặc trả phòng muộn hơn giờ chuẩn: mỗi tiêu đề gắn với MỘT loại phòng và MỘT nhóm nguồn khách, chứa các mốc giờ lệch chia hai nhóm (đến sớm, về…
- **Nguồn:** `F-04-03-phu-phi-den-som-va-ve-muon`; SRS doc/modules/MOD-04_bang-gia.
- **Chức năng (1):** F-04-03 Phụ phí đến sớm và về muộn [đề xuất]
- **Bảng sở hữu:** `TicketPriceEALCheckIn` (10 cột, gốc) · `TicketPriceEALCheckInItem` (10 cột, con / nội bộ).
- **Quan hệ logic:** PartnerGroup (TicketPriceEALCheckIn→PartnerGroup) · RoomType (TicketPriceEALCheckIn→RoomType).
- **Vai trò → controller:** QUAN_LY — Quản lý khách sạn → `TicketPriceEarlyLate`.
- **Key quy trình:** không · **quy tắc** 44 dòng `R-…` ở các tệp chức năng · **quyết định liên quan:** A-68 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** #18 PartnerGroup, #10 RoomType · cần có: H1 HotelContext, H3 cổng sự kiện (1 chức năng nhắc EV).
- **Còn mở:** Q-61, OQ-M04-001, OQ-M04-002, OQ-M04-004, OQ-M04-005, OQ-M04-007, OQ-M04-009, OQ-M04-021.
- **Phần bộ sinh KHÔNG làm:** CRUD do bộ sinh; phần nghiệp vụ ngoài CRUD (quy tắc `R-…` của các chức năng, thao tác ghi nhiều bảng) làm ở `*.Custom.cs` / `/vibe`.

### 9.24 NightAudit

- **Tên / thư mục:** spec = controller = `NightAudit` · FE `features/main/night-audit` · route `api/main/NightAudit` · loại 🔁 · tệp prompt: `24-NightAudit.md` (**chưa sinh** — chờ chốt luồng, D-03) · lớp L4, thứ 24/48.
- **Mục tiêu:** Giữ ngày hệ thống (ngày kinh doanh) của từng khách sạn: mỗi khách sạn có đúng một dòng TimeSystem, công bố qua VW-01 cho mọi module đọc, và hiển thị cho người dùng.
- **Nguồn:** `F-11-01-ngay-he-thong`, `F-11-02-dong-ngay`, `F-11-03-mo-lai-ngay`, `F-11-04-nhat-ky-dong-ngay`, `F-11-05-sua-ngay-he-thong`, `F-11-06-ra-soat-du-lieu`; SRS doc/modules/MOD-11_dong-ngay.
- **Chức năng (6):** F-11-01 Ngày hệ thống [chốt] · F-11-02 Đóng ngày [đề xuất] · F-11-03 Mở lại ngày [đề xuất] · F-11-04 Nhật ký đóng ngày [đề xuất] · F-11-05 Sửa ngày hệ thống [chốt] · F-11-06 Rà soát dữ liệu [đề xuất]
- **Bảng sở hữu:** `TimeSystem` (3 cột, gốc) · `NightAuditLog` (16 cột, con / nội bộ) · `NightAuditAvailability` (3 cột, con / nội bộ).
- **Quan hệ logic:** RoomType (NightAuditAvailability→RoomType).
- **Vai trò → controller:** Hệ thống — Hệ thống · LE_TAN — Lễ tân · QUAN_LY — Quản lý khách sạn · KE_TOAN — Kế toán → `NightAudit`; quyền riêng (tệp luồng §3): CloseDay, ReopenDay, SetDate.
- **Key quy trình:** K22, K23, K24, K25 · **quy tắc** 203 dòng `R-…` ở các tệp chức năng · **quyết định liên quan:** A-25…A-27 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** #10 RoomType · cần có: H1 HotelContext, H3 cổng sự kiện (5 chức năng nhắc EV).
- **Còn mở:** Q-61, OQ-M11-018, OQ-M11-022, OQ-M11-027, OQ-M11-030, OQ-M11-032, OQ-M11-002, OQ-M11-031, OQ-M11-006, OQ-M11-007, OQ-M11-020.
- **Phần bộ sinh KHÔNG làm:** Bộ sinh chỉ dựng khung CRUD đọc / sửa dữ liệu; **toàn bộ quy trình** (chuyển trạng thái, GATE, TX, sự kiện EV, nhật ký quy trình) làm tay / `/vibe`.

### 9.25 ShiftDefinition

- **Tên / thư mục:** spec = controller = `ShiftDefinition` · FE `features/main/shift-definition` · route `api/main/ShiftDefinition` · loại 📚 · tệp prompt: `25-ShiftDefinition.md` (**chưa sinh** — chờ chốt luồng, D-03) · lớp L4, thứ 25/48.
- **Mục tiêu:** Cho Quản lý (và Quản trị viên) khai danh mục ca của khách sạn (ví dụ ca sáng, chiều, đêm; mỗi ca có tên, giờ bắt đầu, giờ kết thúc, thứ tự) để lễ tân và thu ngân chọn khi Mở ca (F-10-01).
- **Nguồn:** `F-10-09-danh-muc-ca`; SRS doc/modules/MOD-10_ca-lam-viec.
- **Chức năng (1):** F-10-09 Danh mục ca [đề xuất]
- **Bảng sở hữu:** `ShiftDefinition` (10 cột, gốc).
- **Quan hệ logic:** không trỏ bảng của module khác.
- **Vai trò → controller:** QUAN_LY — Quản lý → `ShiftDefinition`.
- **Key quy trình:** không · **quy tắc** 23 dòng `R-…` ở các tệp chức năng · **quyết định liên quan:** A-28…A-30 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** không (cứng) · cần có: H1 HotelContext.
- **Còn mở:** OQ-M10-044, OQ-M10-045, Q-67.
- **Phần bộ sinh KHÔNG làm:** Không — khớp bộ sinh baseline 01 (CRUD + Export/Import; ô chọn qua `categoryData`).

### 9.26 Shift

- **Tên / thư mục:** spec = controller = `Shift` · FE `features/main/shift` · route `api/main/Shift` · loại 🔁 · tệp prompt: `26-Shift.md` (**chưa sinh** — chờ chốt luồng, D-03) · lớp L4, thứ 26/48.
- **Mục tiêu:** Cho thu ngân (hoặc lễ tân, luồng phẳng) mở ca làm việc với số tiền mặt đầu ca, để mọi giao dịch tiền mặt của người đó trong ca được gắn vào ca và đối soát lúc đóng ca.
- **Nguồn:** `F-10-01-mo-ca`, `F-10-02-dong-ca`, `F-10-03-duyet-chenh-lech-ca`, `F-10-04-dong-ca-cuong-buc`, `F-10-05-danh-sach-ca-va-bao-cao-ban-giao-ca`, `F-10-06-nguong-chenh-lech-va-tham-so-kiem-soat`, `F-10-07-kiem-tra-ca-cho-cong-chan-moc-dong-ngay`; SRS doc/modules/MOD-10_ca-lam-viec.
- **Chức năng (7):** F-10-01 Mở ca [đề xuất] · F-10-02 Đóng ca [đề xuất] · F-10-03 Duyệt chênh lệch ca [chốt] · F-10-04 Đóng ca cưỡng bức [đề xuất] · F-10-05 Danh sách ca và báo cáo bàn giao ca [đề xuất] · F-10-06 Ngưỡng chênh lệch và tham số kiểm soát ca [đề xuất] · F-10-07 Kiểm tra ca cho cổng chặn và mốc đóng ngày [đề xuất]
- **Bảng sở hữu:** `Shift` (30 cột, gốc) · `ShiftOpeningEdit` (8 cột, con / nội bộ) · `ShiftCloseRequest` (15 cột, con / nội bộ) · `ShiftSetting` (12 cột, con / nội bộ) · `ShiftDayCut` (9 cột, con / nội bộ).
- **Quan hệ logic:** ShiftDefinition (Shift→ShiftDefinition) · NightAudit (ShiftDayCut→NightAuditLog).
- **Vai trò → controller:** THU_NGAN — Thu ngân · QUAN_LY — Quản lý khách sạn · Hệ thống — Hệ thống → `Shift`; quyền riêng (tệp luồng §3): Approve, Close, ForceClose, Open, Reject, WithdrawClose.
- **Key quy trình:** K26, K27, K28, K29, K30, K31, K36 · **quy tắc** 231 dòng `R-…` ở các tệp chức năng · **quyết định liên quan:** A-28…A-30 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** #25 ShiftDefinition, #24 NightAudit · cần có: H1 HotelContext, H3 cổng sự kiện (5 chức năng nhắc EV), cổng ITransactionCashReader (Folio cài sau — D-05).
- **Còn mở:** OQ-M10-045, Q-67, OQ-M10-021, OQ-M10-036, OQ-M10-030, OQ-M10-043.
- **Phần bộ sinh KHÔNG làm:** Bộ sinh chỉ dựng khung CRUD đọc / sửa dữ liệu; **toàn bộ quy trình** (chuyển trạng thái, GATE, TX, sự kiện EV, nhật ký quy trình) làm tay / `/vibe`. Ghi chú: 5 entity = ngưỡng cảnh báo R34.

### 9.27 ShiftCashMovement

- **Tên / thư mục:** spec = controller = `ShiftCashMovement` · FE `features/main/shift-cash-movement` · route `api/main/ShiftCashMovement` · loại 🔁 · tệp prompt: `27-ShiftCashMovement.md` (**chưa sinh** — chờ chốt luồng, D-03) · lớp L4, thứ 27/48.
- **Mục tiêu:** Cho chủ ca ghi khoản tiền mặt đưa ra khỏi két trong ca (nộp về két sắt, hoặc chi tiền mặt) để tiền mặt kỳ vọng khi đóng ca khớp tiền thực có trong két; huỷ khoản ghi nhầm; và cho người thứ hai xác nhận hoặc từ chối khoản chi…
- **Nguồn:** `F-10-08-nop-ket-va-chi-tien-mat-trong-ca`; SRS doc/modules/MOD-10_ca-lam-viec.
- **Chức năng (1):** F-10-08 Nộp két và chi tiền mặt trong ca [đề xuất]
- **Bảng sở hữu:** `ShiftCashMovement` (17 cột, gốc).
- **Quan hệ logic:** Shift (ShiftCashMovement→Shift).
- **Vai trò → controller:** THU_NGAN — Thu ngân → `ShiftCashMovement`; quyền riêng (tệp luồng §3): Add, Confirm, Reject, Void.
- **Key quy trình:** K32, K33, K34, K35 · **quy tắc** 34 dòng `R-…` ở các tệp chức năng · **quyết định liên quan:** A-28…A-30 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** #26 Shift · cần có: H1 HotelContext.
- **Còn mở:** OQ-M10-021, OQ-M10-022, Q-67.
- **Phần bộ sinh KHÔNG làm:** Bộ sinh chỉ dựng khung CRUD đọc / sửa dữ liệu; **toàn bộ quy trình** (chuyển trạng thái, GATE, TX, sự kiện EV, nhật ký quy trình) làm tay / `/vibe`.

### 9.28 Reservation

- **Tên / thư mục:** spec = controller = `Reservation` · FE `features/main/reservation` · route `api/main/Reservation` · loại 🔁 · tệp prompt: `28-Reservation.md` (**chưa sinh** — chờ chốt luồng, D-03) · lớp L5, thứ 28/48.
- **Mục tiêu:** Cho Lễ tân (và Nhân viên đặt phòng, Quản lý) xem danh sách đơn đặt phòng của MỘT khách sạn, tìm và lọc theo trạng thái, từ khoá, khoảng ngày nhận, khoảng ngày trả và đối tác, rồi mở hộp thoại đơn: nơi xem thông tin người đặt…
- **Nguồn:** `F-06-01-xem-va-tim-don`, `F-06-02-tao-don`, `F-06-03-xep-phong-va-gan-phong`, `F-06-04-sua-don`, `F-06-05-check-in`, `F-06-06-doi-phong`, `F-06-07-check-out`, `F-06-08-huy-va-noshow`, `F-06-09-khach-trong-phong`, `F-06-10-hoan-tac-check-in`, `F-06-11-thao-tac-hang-loat-tren-phong-don`, `F-06-12-xep-phong-tu-dong`, `F-06-13-nhap-danh-sach-khach-tu-file`, `F-06-14-hoan-tac-check-out`, `F-06-15-hoan-tac-huy-hoac-noshow`; SRS doc/modules/MOD-06_dat-phong-luu-tru.
- **Chức năng (15):** F-06-01 Xem và tìm đơn [đề xuất] · F-06-02 Tạo đơn [đề xuất] · F-06-03 Xếp phòng và gán phòng [chốt] · F-06-04 Sửa đơn [đề xuất] · F-06-05 Check-in [đề xuất] · F-06-06 Đổi phòng [đề xuất] · F-06-07 Check-out [đề xuất] · F-06-08 Huỷ và NoShow [đề xuất] · F-06-09 Khách trong phòng [đề xuất] · F-06-10 Hoàn tác Check-in [đề xuất] · F-06-11 Thao tác hàng loạt trên phòng-đơn [đề xuất] · F-06-12 Xếp phòng tự động [đề xuất] · F-06-13 Nhập danh sách khách từ file [đề xuất] · F-06-14 Hoàn tác Check-out [đề xuất] · F-06-15 Hoàn tác Huỷ hoặc NoShow [đề xuất]
- **Bảng sở hữu:** `Reservation` (26 cột, gốc) · `ReservationRoom` (28 cột, con / nội bộ) · `ReservationRoomPrice` (10 cột, con / nội bộ) · `RoomMoveHistory` (12 cột, con / nội bộ) · `ReservationRoomCustomer` (9 cột, con / nội bộ).
- **Quan hệ logic:** Partner (Reservation→Partner) · PartnerGroup (Reservation→PartnerGroup) · PaymentMethod (Reservation→Payment) · BookingStatus (Reservation→BookingStatus) · Customer (Reservation→Customer; ReservationRoomCustomer→Customer) · RoomType (ReservationRoom→RoomType; RoomMoveHistory→RoomType) · Room (ReservationRoom→Room; ReservationRoomPrice→Room).
- **Vai trò → controller:** LE_TAN — Lễ tân → `Reservation`; quyền riêng (tệp luồng §3): AddRoom, AssignRoom, Cancel, ChangeRoom, CheckIn, CheckOut, Create, NoShow, UndoCancel, UndoCheckIn, UndoCheckOut.
- **Key quy trình:** K01, K03, K04, K05, K06, K07, K08, K09, K10, K11, K12 · **quy tắc** 468 dòng `R-…` ở các tệp chức năng · **quyết định liên quan:** A-16…A-21, A-70 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** #19 Partner, #18 PartnerGroup, #6 PaymentMethod, #3 BookingStatus, #20 Customer, #10 RoomType, #11 Room · cần có: H1 HotelContext, H3 cổng sự kiện (15 chức năng nhắc EV), H5 bộ đếm BookingReference, NightAudit (ngày hệ thống, cổng VW-01).
- **Còn mở:** Q-64, OQ-M06-040, OQ-M06-041, OQ-M06-057, OQ-M06-060, OQ-M06-002, OQ-M06-004, OQ-M06-078, OQ-M06-080, OQ-M06-018, OQ-M06-050, OQ-M06-065, OQ-M06-076, OQ-M06-081 … (+14).
- **Phần bộ sinh KHÔNG làm:** Bộ sinh chỉ dựng khung CRUD đọc / sửa dữ liệu; **toàn bộ quy trình** (chuyển trạng thái, GATE, TX, sự kiện EV, nhật ký quy trình) làm tay / `/vibe`. Ghi chú: 5 entity = ngưỡng cảnh báo R34.

### 9.29 RoomPlan

- **Tên / thư mục:** spec = controller = `RoomPlan` · FE `features/main/room-plan` · route `api/main/RoomPlan` · loại 📊 · tệp prompt: `29-RoomPlan.md` (**chưa sinh** — chờ chốt luồng, D-03) · lớp L5, thứ 29/48.
- **Mục tiêu:** Cho lễ tân (và GM, nhân viên buồng phòng) nhìn toàn bộ phòng của khách sạn đang mở theo trục ngày trong 7, 15 hoặc 31 ngày: phòng nào trống, đang ở, đã đặt, sắp trả hay hỏng, kèm bảy ô đếm kiêm bộ lọc, hàng công suất, khối…
- **Nguồn:** `F-05-01-lich-phong-kieu-a`, `F-05-02-bang-phong-theo-tang-kieu-b`, `F-05-04-tao-don-keo-tha-cho-khach-vang-lai`; SRS doc/modules/MOD-05_so-do-phong.
- **Chức năng (3):** F-05-01 Lịch phòng (kiểu A) [đề xuất] · F-05-02 Bảng phòng theo tầng (kiểu B) [đề xuất] · F-05-04 Tạo đơn kéo thả cho khách vãng lai [đề xuất]
- **Bảng sở hữu:** không có (không bảng riêng).
- **Quan hệ logic:** không trỏ bảng của module khác.
- **Vai trò → controller:** LE_TAN — Lễ tân · BUONG_PHONG — Buồng phòng → `RoomPlan`; quyền riêng (tệp luồng §3): CreateReservation.
- **Key quy trình:** K02 · **quy tắc** 122 dòng `R-…` ở các tệp chức năng · **quyết định liên quan:** A-43…A-45 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** không (cứng) · cần có: H3 cổng sự kiện (3 chức năng nhắc EV).
- **Còn mở:** Q-64, OQ-M05-001, OQ-M05-003, OQ-M05-004, OQ-M05-015, OQ-M05-023, OQ-M05-031, OQ-M05-032, OQ-M05-020, OQ-M05-029, OQ-M05-040, OQ-M05-008, OQ-M05-009, OQ-M05-021 … (+2).
- **Phần bộ sinh KHÔNG làm:** Không qua bộ sinh: màn / báo cáo làm tay, đọc khung nhìn (VW), không bảng riêng. Ghi chú: không có bảng — màn làm tay.

### 9.30 Housekeeping

- **Tên / thư mục:** spec = controller = `Housekeeping` · FE `features/main/housekeeping` · route `api/main/Housekeeping` · loại 🔁 · tệp prompt: `30-Housekeeping.md` (**chưa sinh** — chờ chốt luồng, D-03) · lớp L5, thứ 30/48.
- **Mục tiêu:** Cho nhân viên buồng phòng (cùng lễ tân, GM) đổi trạng thái buồng phòng của một hoặc nhiều phòng giữa năm giá trị Dirty, Cleaning, Clean, Inspected, DoNotDisturb và ghi chú buồng phòng, kể cả trên màn hình nhỏ; cho hệ thống tự…
- **Nguồn:** `F-05-03-cap-nhat-trang-thai-buong-phong`; SRS doc/modules/MOD-05_so-do-phong.
- **Chức năng (1):** F-05-03 Cập nhật trạng thái buồng phòng [đề xuất]
- **Bảng sở hữu:** không có (không bảng riêng).
- **Quan hệ logic:** không trỏ bảng của module khác.
- **Vai trò → controller:** BUONG_PHONG — Buồng phòng → `Housekeeping`; quyền riêng (tệp luồng §3): Update.
- **Key quy trình:** K65, K66, K67 · **quy tắc** 39 dòng `R-…` ở các tệp chức năng · **quyết định liên quan:** A-43…A-45 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** không (cứng) · cần có: H3 cổng sự kiện (1 chức năng nhắc EV).
- **Còn mở:** Q-64, OQ-M05-012, OQ-M05-023, OQ-M05-024, OQ-M05-041.
- **Phần bộ sinh KHÔNG làm:** Bộ sinh chỉ dựng khung CRUD đọc / sửa dữ liệu; **toàn bộ quy trình** (chuyển trạng thái, GATE, TX, sự kiện EV, nhật ký quy trình) làm tay / `/vibe`. Ghi chú: không có bảng — trạng thái buồng phòng lưu ở cột của Room / ReservationRoom.

### 9.31 Folio

- **Tên / thư mục:** spec = controller = `Folio` · FE `features/main/folio` · route `api/main/Folio` · loại 🔁 · tệp prompt: `31-Folio.md` (**chưa sinh** — chờ chốt luồng, D-03) · lớp L6, thứ 31/48.
- **Mục tiêu:** Cho xem tập giao dịch của MỘT đơn theo Folio và theo trang (bill): số dư Balance của từng Folio, từng bill và cả đơn, kèm các ô tổng hợp.
- **Nguồn:** `F-08-01-folio-va-so-giao-dich-cua-don`, `F-08-02-ghi-dich-vu-va-ban-hang-san-pham`, `F-08-03-thanh-toan-dat-coc-hoan-tien-va-ghi-cong`, `F-08-04-huy-giao-dich`, `F-08-05-chuyen-trang-va-chuyen-folio`, `F-08-06-tinh-tien-phong-hang-loat`, `F-08-07-phieu-thanh-toan-folio`, `F-08-08-dieu-chinh-sau-check-out-hoac-sau-dong`, `F-08-09-so-du-va-kiem-tra-dieu-kien-cua-folio`, `F-08-10-so-trang-folio-toi-da`; SRS doc/modules/MOD-08_giao-dich-folio.
- **Chức năng (10):** F-08-01 Folio và sổ giao dịch của đơn [đề xuất] · F-08-02 Ghi dịch vụ và bán hàng sản phẩm [đề xuất] · F-08-03 Thanh toán, đặt cọc, hoàn tiền và ghi công nợ đối tác [đề xuất] · F-08-04 Huỷ giao dịch [đề xuất] · F-08-05 Chuyển trang và chuyển Folio [chốt] · F-08-06 Tính tiền phòng hàng loạt [đề xuất] · F-08-07 Phiếu thanh toán Folio [đề xuất] · F-08-08 Điều chỉnh sau Check-out hoặc sau đóng ngày [đề xuất] · F-08-09 Số dư và kiểm tra điều kiện của Folio [đề xuất] · F-08-10 Số trang Folio tối đa [đề xuất]
- **Bảng sở hữu:** `Transaction` (39 cột, gốc) · `TransactionItem` (11 cột, con / nội bộ) · `FolioPageInfo` (15 cột, con / nội bộ) · `FolioSetting` (9 cột, con / nội bộ).
- **Quan hệ logic:** Reservation (Transaction→Reservation; Transaction→ReservationRoom) · Room (Transaction→Room) · Service (Transaction→Service) · Shift (Transaction→Shift) · Product (TransactionItem→Product) · Warehouse (TransactionItem→Warehouse).
- **Vai trò → controller:** THU_NGAN — Thu ngân · KE_TOAN — Kế toán · QUAN_TRI — Quản trị viên → `Folio`; quyền riêng (tệp luồng §3): Adjust, CancelTransaction, MoveTransaction, PostPayment, PostRoomCharge, PostService, ReplaceTransaction.
- **Key quy trình:** K13, K14, K15, K16, K17, K18, K19 · **quy tắc** 377 dòng `R-…` ở các tệp chức năng · **quyết định liên quan:** A-22…A-24 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** #28 Reservation, #11 Room, #15 Service, #26 Shift, #16 Product, #14 Warehouse · cần có: H1 HotelContext, H3 cổng sự kiện (6 chức năng nhắc EV).
- **Còn mở:** Q-64, OQ-M08-012, OQ-M08-020, OQ-M08-024, OQ-M08-026, OQ-M08-062, OQ-M08-064, OQ-M08-001, OQ-M08-002, OQ-M08-010, OQ-M08-011, OQ-M08-032, OQ-M08-070, OQ-M08-034 … (+11).
- **Phần bộ sinh KHÔNG làm:** Bộ sinh chỉ dựng khung CRUD đọc / sửa dữ liệu; **toàn bộ quy trình** (chuyển trạng thái, GATE, TX, sự kiện EV, nhật ký quy trình) làm tay / `/vibe`.

### 9.32 PartnerReceipt

- **Tên / thư mục:** spec = controller = `PartnerReceipt` · FE `features/main/partner-receipt` · route `api/main/PartnerReceipt` · loại 🔁 · tệp prompt: `32-PartnerReceipt.md` (**chưa sinh** — chờ chốt luồng, D-03) · lớp L6, thứ 32/48.
- **Mục tiêu:** Cho kế toán thu tiền công nợ của đối tác (các giao dịch Receivable ghi ở F-08-03 hoặc F-08-08) bằng phiếu thu KHÔNG gắn đơn, phân bổ vào các giao dịch Receivable cũ nhất; theo dõi công nợ còn lại và tuổi nợ của từng đối tác;…
- **Nguồn:** `F-08-11-thu-cong-no-doi-tac`; SRS doc/modules/MOD-08_giao-dich-folio.
- **Chức năng (1):** F-08-11 Thu công nợ đối tác [đề xuất]
- **Bảng sở hữu:** `PartnerReceipt` (12 cột, gốc) · `PartnerReceiptAllocation` (7 cột, con / nội bộ).
- **Quan hệ logic:** Partner (PartnerReceipt→Partner) · Service (PartnerReceipt→Service) · Folio (PartnerReceiptAllocation→Transaction).
- **Vai trò → controller:** KE_TOAN — Kế toán → `PartnerReceipt`; quyền riêng (tệp luồng §3): Create, Reverse.
- **Key quy trình:** K20, K21 · **quy tắc** 53 dòng `R-…` ở các tệp chức năng · **quyết định liên quan:** A-22…A-24 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** #19 Partner, #15 Service, #31 Folio · cần có: H1 HotelContext.
- **Còn mở:** Q-64, OQ-M08-031.
- **Phần bộ sinh KHÔNG làm:** Bộ sinh chỉ dựng khung CRUD đọc / sửa dữ liệu; **toàn bộ quy trình** (chuyển trạng thái, GATE, TX, sự kiện EV, nhật ký quy trình) làm tay / `/vibe`.

### 9.33 EInvoiceProvider

- **Tên / thư mục:** spec = controller = `EInvoiceProvider` · FE `features/main/e-invoice-provider` · route `api/main/EInvoiceProvider` · loại 📚 · tệp prompt: `33-EInvoiceProvider.md` (**chưa sinh** — chờ chốt luồng, D-03) · lớp L7, thứ 33/48.
- **Mục tiêu:** Khai báo nhà cung cấp hoá đơn điện tử của khách sạn (ProviderCode chọn trong danh sách bộ chuyển đổi đã cài, mẫu số, ký hiệu, địa chỉ kết nối, tài khoản, khoá, các khoá riêng của nhà cung cấp, nhãn môi trường Thử hoặc Thật);…
- **Nguồn:** `F-09-04-cau-hinh-nha-cung-cap-va-thiet-lap`, `F-09-05-anh-xa-muc-thue`; SRS doc/modules/MOD-09_hoa-don-dien-tu.
- **Chức năng (2):** F-09-04 Cấu hình nhà cung cấp và thiết lập [đề xuất] · F-09-05 Ánh xạ mức thuế [đề xuất]
- **Bảng sở hữu:** `EInvoiceProviderConfig` (16 cột, gốc) · `EInvoiceProviderConfigValue` (9 cột, con / nội bộ) · `EInvoiceSetting` (12 cột, con / nội bộ) · `EInvoiceTaxRateMap` (8 cột, con / nội bộ).
- **Quan hệ logic:** không trỏ bảng của module khác.
- **Vai trò → controller:** QUAN_TRI — Quản trị viên · KE_TOAN — Kế toán → `EInvoiceProvider`.
- **Key quy trình:** không · **quy tắc** 66 dòng `R-…` ở các tệp chức năng · **quyết định liên quan:** A-31…A-33 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** không (cứng) · cần có: H1 HotelContext.
- **Còn mở:** Q-70, OQ-M09-001, OQ-M09-011, OQ-M09-019, OQ-M09-036, OQ-M09-044, OQ-M09-065, OQ-M09-069, OQ-M09-003, OQ-M09-038.
- **Phần bộ sinh KHÔNG làm:** Không — khớp bộ sinh baseline 01 (CRUD + Export/Import; ô chọn qua `categoryData`).

### 9.34 EInvoice

- **Tên / thư mục:** spec = controller = `EInvoice` · FE `features/main/e-invoice` · route `api/main/EInvoice` · loại 🔁 · tệp prompt: `34-EInvoice.md` (**chưa sinh** — chờ chốt luồng, D-03) · lớp L7, thứ 34/48.
- **Mục tiêu:** Lập hoá đơn điện tử ở trạng thái Nháp (Draft) từ bill (một trang của một Folio) của một hoặc nhiều đơn hoàn tất cùng khách sạn: chọn bill, chọn người mua (điền sẵn từ thông tin khách của bill, đối tác của đơn), kiểm điều kiện…
- **Nguồn:** `F-09-01-lap-hoa-don-nhap`, `F-09-02-ky-va-phat-hanh`, `F-09-03-dieu-chinh-thay-the-va-huy-hoa-don-da`; SRS doc/modules/MOD-09_hoa-don-dien-tu.
- **Chức năng (3):** F-09-01 Lập hoá đơn nháp [đề xuất] · F-09-02 Ký và phát hành [đề xuất] · F-09-03 Điều chỉnh, thay thế và huỷ hoá đơn đã phát hành [đề xuất]
- **Bảng sở hữu:** `EInvoice` (56 cột, gốc) · `EInvoiceItem` (16 cột, con / nội bộ) · `EInvoiceItemSource` (10 cột, con / nội bộ) · `EInvoiceReservation` (8 cột, con / nội bộ) · `EInvoiceTaxSummary` (6 cột, con / nội bộ).
- **Quan hệ logic:** Folio (EInvoiceItem→Transaction; EInvoiceItem→TransactionItem) · Reservation (EInvoiceReservation→Reservation; EInvoiceReservation→ReservationRoom).
- **Vai trò → controller:** KE_TOAN — Kế toán → `EInvoice`; quyền riêng (tệp luồng §3): CancelIssued, CancelSigned, CreateDraft, DeleteDraft, Issue, Sign.
- **Key quy trình:** K37, K38, K39, K40, K41, K42 · **quy tắc** 128 dòng `R-…` ở các tệp chức năng · **quyết định liên quan:** A-31…A-33 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** #31 Folio, #28 Reservation · cần có: H1 HotelContext, H3 cổng sự kiện (3 chức năng nhắc EV).
- **Còn mở:** Q-70, OQ-M09-001, OQ-M09-002, OQ-M09-003, OQ-M09-011, OQ-M09-013, OQ-M09-014, OQ-M09-015, OQ-M09-019, OQ-M09-021, OQ-M09-022, OQ-M09-023, OQ-M09-026, OQ-M09-033 … (+27).
- **Phần bộ sinh KHÔNG làm:** Bộ sinh chỉ dựng khung CRUD đọc / sửa dữ liệu; **toàn bộ quy trình** (chuyển trạng thái, GATE, TX, sự kiện EV, nhật ký quy trình) làm tay / `/vibe`. Ghi chú: 5 entity = ngưỡng cảnh báo R34.

### 9.35 EInvoiceLog

- **Tên / thư mục:** spec = controller = `EInvoiceLog` · FE `features/main/e-invoice-log` · route `api/main/EInvoiceLog` · loại ⚙ · tệp prompt: `35-EInvoiceLog.md` (**chưa sinh** — chờ chốt luồng, D-03) · lớp L7, thứ 35/48.
- **Mục tiêu:** Chức năng CHỈ ĐỌC của module hoá đơn điện tử: tra cứu mọi hoá đơn của khách sạn theo trạng thái và người mua, xem chi tiết và chuỗi quan hệ, xem nhật ký các lần gọi nhà cung cấp và nội dung gửi nhận, xem bill nào đang bị hoá…
- **Nguồn:** `F-09-06-tra-cuu-hoa-don-va-nhat-ky-nha-cung-cap`; SRS doc/modules/MOD-09_hoa-don-dien-tu.
- **Chức năng (1):** F-09-06 Tra cứu hoá đơn và nhật ký nhà cung cấp [đề xuất]
- **Bảng sở hữu:** `EInvoiceProviderRef` (7 cột, gốc) · `EInvoiceProviderLog` (11 cột, con / nội bộ).
- **Quan hệ logic:** EInvoice (EInvoiceProviderRef→EInvoice; EInvoiceProviderLog→EInvoice).
- **Vai trò → controller:** KE_TOAN — Kế toán → `EInvoiceLog`.
- **Key quy trình:** không · **quy tắc** 56 dòng `R-…` ở các tệp chức năng · **quyết định liên quan:** A-31…A-33 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** #34 EInvoice · cần có: H1 HotelContext, H3 cổng sự kiện (1 chức năng nhắc EV).
- **Còn mở:** Q-70, OQ-M09-001, OQ-M09-019, OQ-M09-020, OQ-M09-055, OQ-M09-056, OQ-M09-057, OQ-M09-058, OQ-M09-059, OQ-M09-068.
- **Phần bộ sinh KHÔNG làm:** Do hệ thống / worker ghi; màn chỉ xem hoặc thao tác phụ — làm tay.

### 9.36 DeclarationSetting

- **Tên / thư mục:** spec = controller = `DeclarationSetting` · FE `features/main/declaration-setting` · route `api/main/DeclarationSetting` · loại 📚 · tệp prompt: `36-DeclarationSetting.md` (**chưa sinh** — chờ chốt luồng, D-03) · lớp L8, thứ 36/48.
- **Mục tiêu:** Cho quản trị viên xem và chỉnh bảy tham số khai báo lưu trú của MỘT khách sạn: hạn khai báo (CF-04: giờ hạn trong ngày và giờ hạn sáng hôm sau của khách trong nước, số giờ hạn của khách nước ngoài), số giờ giữ file xuất…
- **Nguồn:** `F-07-05-han-khai-bao-va-thoi-han-luu`; SRS doc/modules/MOD-07_khai-bao-luu-tru.
- **Chức năng (1):** F-07-05 Hạn khai báo và thời hạn lưu [đề xuất]
- **Bảng sở hữu:** `StayDeclarationSetting` (13 cột, gốc).
- **Quan hệ logic:** không trỏ bảng của module khác.
- **Vai trò → controller:** QUAN_TRI — Quản trị viên → `DeclarationSetting`.
- **Key quy trình:** không · **quy tắc** 22 dòng `R-…` ở các tệp chức năng · **quyết định liên quan:** A-34…A-36 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** không (cứng) · cần có: H1 HotelContext.
- **Còn mở:** Q-64, OQ-M07-001, OQ-M07-002, OQ-M07-007.
- **Phần bộ sinh KHÔNG làm:** Không — khớp bộ sinh baseline 01 (CRUD + Export/Import; ô chọn qua `categoryData`).

### 9.37 Declaration

- **Tên / thư mục:** spec = controller = `Declaration` · FE `features/main/declaration` · route `api/main/Declaration` · loại 🔁 · tệp prompt: `37-Declaration.md` (**chưa sinh** — chờ chốt luồng, D-03) · lớp L8, thứ 37/48.
- **Mục tiêu:** Lập và hiển thị danh sách khách đã đến cần khai báo lưu trú theo giờ Check-in thực: họ tên, quốc tịch, số giấy tờ cùng loại giấy tờ, ngày đến, trạng thái khai báo (năm trạng thái KB.*) và các mục còn thiếu.
- **Nguồn:** `F-07-01-danh-sach-khach-can-khai-bao`, `F-07-02-xuat-file-khai-bao`, `F-07-03-xac-nhan-da-khai-bao-xu-ly-loi-va-khai`, `F-07-04-nhac-khai-bao-qua-han`, `F-07-06-du-lieu-ca-nhan-khi-an-danh-hoa-va-gop`, `F-07-07-danh-sach-khach-luu-tru-giao-cong-an`; SRS doc/modules/MOD-07_khai-bao-luu-tru.
- **Chức năng (6):** F-07-01 Danh sách khách cần khai báo [đề xuất] · F-07-02 Xuất file khai báo [đề xuất] · F-07-03 Xác nhận đã khai báo, xử lý lỗi và khai báo lại [đề xuất] · F-07-04 Nhắc khai báo quá hạn [đề xuất] · F-07-06 Dữ liệu cá nhân khi ẩn danh hoá và gộp khách [đề xuất] · F-07-07 Danh sách khách lưu trú giao cơ quan công an [đề xuất]
- **Bảng sở hữu:** `StayDeclaration` (36 cột, gốc) · `StayDeclarationHistory` (9 cột, con / nội bộ) · `StayDeclarationExport` (13 cột, con / nội bộ).
- **Quan hệ logic:** Reservation (StayDeclaration→Reservation; StayDeclaration→ReservationRoom) · Customer (StayDeclaration→Customer) · Room (StayDeclaration→Room).
- **Vai trò → controller:** Hệ thống — Hệ thống · LE_TAN — Lễ tân → `Declaration`; quyền riêng (tệp luồng §3): Confirm, Export, Redeclare, ReportError, Retry.
- **Key quy trình:** K43, K44, K45, K46, K47, K48, K49, K50 · **quy tắc** 207 dòng `R-…` ở các tệp chức năng · **quyết định liên quan:** A-34…A-36 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** #28 Reservation, #20 Customer, #11 Room · cần có: H1 HotelContext, H3 cổng sự kiện (4 chức năng nhắc EV), H4 Worker.
- **Còn mở:** OQ-M07-001, OQ-M07-002, OQ-M07-007, OQ-M07-009, OQ-M07-012, OQ-M07-031, OQ-M07-032, OQ-M07-033, OQ-M07-036, OQ-M07-038, Q-05, Q-64, OQ-M07-035, OQ-M07-034 … (+7).
- **Phần bộ sinh KHÔNG làm:** Bộ sinh chỉ dựng khung CRUD đọc / sửa dữ liệu; **toàn bộ quy trình** (chuyển trạng thái, GATE, TX, sự kiện EV, nhật ký quy trình) làm tay / `/vibe`.

### 9.38 Stock

- **Tên / thư mục:** spec = controller = `Stock` · FE `features/main/stock` · route `api/main/Stock` · loại 🔁 · tệp prompt: `38-Stock.md` (**chưa sinh** — chờ chốt luồng, D-03) · lớp L9, thứ 38/48.
- **Mục tiêu:** Cho Quản lý kho (và Thu ngân, Quản lý theo SRS) tra cứu tồn hiện tại và tồn tại một ngày bất kỳ của từng sản phẩm theo dõi kho, cộng các kho hoặc theo từng kho, kèm Tình trạng so với ngưỡng tối thiểu và tối đa của sản phẩm.
- **Nguồn:** `F-12-01-ton-kho-theo-san-pham`, `F-12-02-so-bien-dong-kho`, `F-12-03-nhap-kho`, `F-12-05-ghi-kho-tu-dong-va-doi-soat-giao-dich`; SRS doc/modules/MOD-12_kho-toi-thieu.
- **Chức năng (4):** F-12-01 Tồn kho theo sản phẩm [đề xuất] · F-12-02 Sổ biến động kho [đề xuất] · F-12-03 Nhập kho [đề xuất] · F-12-05 Ghi kho tự động và đối soát giao dịch [đề xuất]
- **Bảng sở hữu:** `StockMovement` (12 cột, gốc) · `StockSetting` (7 cột, con / nội bộ).
- **Quan hệ logic:** Product (StockMovement→Product) · Warehouse (StockMovement→Warehouse) · Folio (StockMovement→TransactionItem).
- **Vai trò → controller:** QUAN_LY_KHO — Quản lý kho · Hệ thống — Hệ thống → `Stock`; quyền riêng (tệp luồng §3): Receive.
- **Key quy trình:** K57, K59 · **quy tắc** 119 dòng `R-…` ở các tệp chức năng · **quyết định liên quan:** A-40…A-42 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** #16 Product, #14 Warehouse, #31 Folio · cần có: H1 HotelContext, H3 cổng sự kiện (3 chức năng nhắc EV).
- **Còn mở:** Q-67, OQ-M12-007, OQ-M12-014, OQ-M12-015.
- **Phần bộ sinh KHÔNG làm:** Bộ sinh chỉ dựng khung CRUD đọc / sửa dữ liệu; **toàn bộ quy trình** (chuyển trạng thái, GATE, TX, sự kiện EV, nhật ký quy trình) làm tay / `/vibe`.

### 9.39 StockCount

- **Tên / thư mục:** spec = controller = `StockCount` · FE `features/main/stock-count` · route `api/main/StockCount` · loại 🔁 · tệp prompt: `39-StockCount.md` (**chưa sinh** — chờ chốt luồng, D-03) · lớp L9, thứ 39/48.
- **Mục tiêu:** Đưa tồn hệ thống khớp tồn thực tế sau kiểm kê bằng MỘT phiếu nhiều dòng của MỘT kho: người dùng nhập số đếm của từng sản phẩm, hệ thống tính lệch và ghi một dòng Adjustment cho mỗi sản phẩm có lệch, vào ngày hệ thống (BP-24).
- **Nguồn:** `F-12-04-dieu-chinh-kiem-ke-phieu-kiem-ke`, `F-12-06-duyet-phieu-kiem-ke`; SRS doc/modules/MOD-12_kho-toi-thieu.
- **Chức năng (2):** F-12-04 Điều chỉnh kiểm kê (phiếu kiểm kê) [đề xuất] · F-12-06 Duyệt phiếu kiểm kê [đề xuất]
- **Bảng sở hữu:** `StockCount` (16 cột, gốc) · `StockCountLine` (17 cột, con / nội bộ).
- **Quan hệ logic:** Warehouse (StockCount→Warehouse) · Product (StockCountLine→Product) · Stock (StockCountLine→StockMovement).
- **Vai trò → controller:** QUAN_LY_KHO — Quản lý kho · QUAN_LY — Quản lý khách sạn → `StockCount`; quyền riêng (tệp luồng §3): Approve, Create, Delete, Post, Reject.
- **Key quy trình:** K60, K61, K62, K63, K64 · **quy tắc** 83 dòng `R-…` ở các tệp chức năng · **quyết định liên quan:** A-40…A-42 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** #14 Warehouse, #16 Product, #38 Stock · cần có: H1 HotelContext, H3 cổng sự kiện (2 chức năng nhắc EV).
- **Còn mở:** Q-67, OQ-M12-007, OQ-M12-011, OQ-M12-013, OQ-M12-019, OQ-M12-023, OQ-M12-018.
- **Phần bộ sinh KHÔNG làm:** Bộ sinh chỉ dựng khung CRUD đọc / sửa dữ liệu; **toàn bộ quy trình** (chuyển trạng thái, GATE, TX, sự kiện EV, nhật ký quy trình) làm tay / `/vibe`.

### 9.40 StockTransfer

- **Tên / thư mục:** spec = controller = `StockTransfer` · FE `features/main/stock-transfer` · route `api/main/StockTransfer` · loại 🔁 · tệp prompt: `40-StockTransfer.md` (**chưa sinh** — chờ chốt luồng, D-03) · lớp L9, thứ 40/48.
- **Mục tiêu:** Chuyển hàng của MỘT sản phẩm từ kho này sang kho khác của cùng khách sạn: mỗi phiếu chuyển đúng một sản phẩm, được ghi trong MỘT giao dịch gồm một phiếu StockTransfer và hai dòng sổ kho cùng TransferId — dòng Export ở kho…
- **Nguồn:** `F-12-07-chuyen-kho`; SRS doc/modules/MOD-12_kho-toi-thieu.
- **Chức năng (1):** F-12-07 Chuyển kho [đề xuất]
- **Bảng sở hữu:** `StockTransfer` (10 cột, gốc).
- **Quan hệ logic:** Warehouse (StockTransfer→Warehouse) · Product (StockTransfer→Product).
- **Vai trò → controller:** QUAN_LY_KHO — Quản lý kho → `StockTransfer`; quyền riêng (tệp luồng §3): Create.
- **Key quy trình:** K58 · **quy tắc** 31 dòng `R-…` ở các tệp chức năng · **quyết định liên quan:** A-40…A-42 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** #14 Warehouse, #16 Product · cần có: H1 HotelContext, H3 cổng sự kiện (1 chức năng nhắc EV).
- **Còn mở:** Q-67, OQ-M12-007, OQ-M12-029.
- **Phần bộ sinh KHÔNG làm:** Bộ sinh chỉ dựng khung CRUD đọc / sửa dữ liệu; **toàn bộ quy trình** (chuyển trạng thái, GATE, TX, sự kiện EV, nhật ký quy trình) làm tay / `/vibe`.

### 9.41 Complaint

- **Tên / thư mục:** spec = controller = `Complaint` · FE `features/main/complaint` · route `api/main/Complaint` · loại 🔁 · tệp prompt: `41-Complaint.md` (**chưa sinh** — chờ chốt luồng, D-03) · lớp L10, thứ 41/48.
- **Mục tiêu:** Ghi nhận khiếu nại của khách gắn với MỘT đơn đặt phòng của khách sạn đang mở, kèm loại khiếu nại, mức độ, phòng liên quan (tuỳ chọn) và mô tả; sửa nội dung khi khiếu nại còn thuộc nhóm Chưa xử lý xong.
- **Nguồn:** `F-13-01-ghi-khieu-nai`, `F-13-02-den-bu-bang-tien`, `F-13-03-theo-doi-xu-ly`, `F-13-04-danh-sach-va-tim-kiem-khieu-nai`; SRS doc/modules/MOD-13_khieu-nai-den-bu.
- **Chức năng (4):** F-13-01 Ghi khiếu nại [đề xuất] · F-13-02 Đền bù bằng tiền [đề xuất] · F-13-03 Theo dõi xử lý [đề xuất] · F-13-04 Danh sách và tìm kiếm khiếu nại [đề xuất]
- **Bảng sở hữu:** `Complaint` (19 cột, gốc).
- **Quan hệ logic:** Reservation (Complaint→Reservation; Complaint→ReservationRoom) · Room (Complaint→Room) · ComplaintCategory (Complaint→ComplaintCategory) · Folio (Complaint→Transaction).
- **Vai trò → controller:** LE_TAN — Lễ tân → `Complaint`; quyền riêng (tệp luồng §3): Compensate, Create, Reopen, Resolve, Start.
- **Key quy trình:** K51, K52, K53, K54, K55, K56 · **quy tắc** 125 dòng `R-…` ở các tệp chức năng · **quyết định liên quan:** A-37…A-39 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** #28 Reservation, #11 Room, #5 ComplaintCategory, #31 Folio · cần có: H1 HotelContext, H3 cổng sự kiện (3 chức năng nhắc EV).
- **Còn mở:** OQ-M13-009, OQ-M13-021, OQ-M13-025, OQ-M13-026, Q-67, OQ-M13-011, OQ-M13-027.
- **Phần bộ sinh KHÔNG làm:** Bộ sinh chỉ dựng khung CRUD đọc / sửa dữ liệu; **toàn bộ quy trình** (chuyển trạng thái, GATE, TX, sự kiện EV, nhật ký quy trình) làm tay / `/vibe`.

### 9.42 NotificationTemplate

- **Tên / thư mục:** spec = controller = `NotificationTemplate` · FE `features/main/notification-template` · route `api/main/NotificationTemplate` · loại 📚 · tệp prompt: `42-NotificationTemplate.md` (**chưa sinh** — chờ chốt luồng, D-03) · lớp L11, thứ 42/48.
- **Mục tiêu:** Quản lý mẫu nội dung thông báo (tiêu đề và thân thông báo có biến {{Tên}}) cho từng loại thông báo (TriggerCode, mười bốn loại) và từng kênh (Channel: Email, SMS, Internal).
- **Nguồn:** `F-14-01-mau-thong-bao`; SRS doc/modules/MOD-14_thong-bao-tu-dong.
- **Chức năng (1):** F-14-01 Mẫu thông báo [đề xuất]
- **Bảng sở hữu:** `NotificationTemplate` (14 cột, gốc).
- **Quan hệ logic:** không trỏ bảng của module khác.
- **Vai trò → controller:** QUAN_TRI — Quản trị viên → `NotificationTemplate`.
- **Key quy trình:** không · **quy tắc** 33 dòng `R-…` ở các tệp chức năng · **quyết định liên quan:** A-49…A-51, A-55 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** không (cứng) · cần có: H1 HotelContext, H3 cổng sự kiện (1 chức năng nhắc EV).
- **Còn mở:** OQ-M14-001, OQ-M14-010, OQ-M14-011, OQ-M14-012, OQ-M14-022, OQ-M14-026, OQ-M14-028, OQ-M14-036, OQ-M14-040, OQ-M14-041, OQ-M14-050, OQ-M14-051, Q-69, Q-70 … (+1).
- **Phần bộ sinh KHÔNG làm:** Không — khớp bộ sinh baseline 01 (CRUD + Export/Import; ô chọn qua `categoryData`).

### 9.43 NotificationRule

- **Tên / thư mục:** spec = controller = `NotificationRule` · FE `features/main/notification-rule` · route `api/main/NotificationRule` · loại 📚 · tệp prompt: `43-NotificationRule.md` (**chưa sinh** — chờ chốt luồng, D-03) · lớp L11, thứ 43/48.
- **Mục tiêu:** Khai báo, cho từng loại thông báo (TriggerCode) và từng kênh (Channel), mẫu nào được dùng (TemplateId) và với bốn loại mốc nhắc thì nhắc trước bao lâu (LeadOffset) và gửi lúc mấy giờ (SendAtTime), thay cho enum loại sự kiện và…
- **Nguồn:** `F-14-02-quy-tac-thong-bao`; SRS doc/modules/MOD-14_thong-bao-tu-dong.
- **Chức năng (1):** F-14-02 Quy tắc thông báo [đề xuất]
- **Bảng sở hữu:** `NotificationRule` (12 cột, gốc).
- **Quan hệ logic:** không trỏ bảng của module khác.
- **Vai trò → controller:** QUAN_TRI — Quản trị viên → `NotificationRule`.
- **Key quy trình:** không · **quy tắc** 71 dòng `R-…` ở các tệp chức năng · **quyết định liên quan:** A-49…A-51, A-55 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** không (cứng) · cần có: H1 HotelContext, H3 cổng sự kiện (1 chức năng nhắc EV).
- **Còn mở:** OQ-M14-001, OQ-M14-005, OQ-M14-010, OQ-M14-011, OQ-M14-020, OQ-M14-021, OQ-M14-022, OQ-M14-026, OQ-M14-028, OQ-M14-031, OQ-M14-036, OQ-M14-041, OQ-M14-043, OQ-M14-048 … (+5).
- **Phần bộ sinh KHÔNG làm:** Không — khớp bộ sinh baseline 01 (CRUD + Export/Import; ô chọn qua `categoryData`).

### 9.44 NotificationSetting

- **Tên / thư mục:** spec = controller = `NotificationSetting` · FE `features/main/notification-setting` · route `api/main/NotificationSetting` · loại 📚 · tệp prompt: `44-NotificationSetting.md` (**chưa sinh** — chờ chốt luồng, D-03) · lớp L11, thứ 44/48.
- **Mục tiêu:** Cho từng khách sạn khai báo nhà cung cấp gửi Email và SMS mà không gắn một nhà cung cấp cụ thể: mã nhà cung cấp (ProviderCode) là chuỗi tự do, mỗi mã ứng với một bộ chuyển đổi ở mã (EP-03).
- **Nguồn:** `F-14-03-cau-hinh-nha-cung-cap`; SRS doc/modules/MOD-14_thong-bao-tu-dong.
- **Chức năng (1):** F-14-03 Cấu hình nhà cung cấp gửi thông báo [đề xuất]
- **Bảng sở hữu:** `NotificationProviderConfig` (15 cột, gốc) · `NotificationHotelSetting` (16 cột, con / nội bộ).
- **Quan hệ logic:** không trỏ bảng của module khác.
- **Vai trò → controller:** QUAN_TRI — Quản trị viên → `NotificationSetting`.
- **Key quy trình:** không · **quy tắc** 34 dòng `R-…` ở các tệp chức năng · **quyết định liên quan:** A-49…A-51, A-55 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** không (cứng) · cần có: H1 HotelContext.
- **Còn mở:** OQ-M14-011, OQ-M14-015, OQ-M14-019, OQ-M14-030, OQ-M14-031, OQ-M14-032, OQ-M14-045, Q-69, Q-70.
- **Phần bộ sinh KHÔNG làm:** Không — khớp bộ sinh baseline 01 (CRUD + Export/Import; ô chọn qua `categoryData`).

### 9.45 NotificationLog

- **Tên / thư mục:** spec = controller = `NotificationLog` · FE `features/main/notification-log` · route `api/main/NotificationLog` · loại ⚙ · tệp prompt: `45-NotificationLog.md` (**chưa sinh** — chờ chốt luồng, D-03) · lớp L11, thứ 45/48.
- **Mục tiêu:** Gửi từng thông báo email hoặc SMS qua nhà cung cấp theo MỘT khung chung (kiểm mẫu, đồng ý, địa chỉ, nhà cung cấp, dựng nội dung, gọi bộ chuyển đổi) và ghi đúng MỘT dòng nhật ký cho mỗi lần xử lý, kể cả lần bị bỏ qua kèm lý do;…
- **Nguồn:** `F-14-04-gui-thong-bao-va-nhat-ky-gui`, `F-14-05-tac-vu-theo-lich-va-nhac`, `F-14-06-canh-bao-van-hanh-noi-bo`; SRS doc/modules/MOD-14_thong-bao-tu-dong.
- **Chức năng (3):** F-14-04 Gửi thông báo và nhật ký gửi [đề xuất] · F-14-05 Tác vụ theo lịch và nhắc [đề xuất] · F-14-06 Cảnh báo vận hành nội bộ [đề xuất]
- **Bảng sở hữu:** `NotificationLog` (28 cột, gốc) · `NotificationBatchItem` (12 cột, con / nội bộ) · `NotificationScheduleState` (8 cột, con / nội bộ) · `NotificationAlertSeen` (4 cột, con / nội bộ).
- **Quan hệ logic:** Reservation (NotificationLog→Reservation; NotificationLog→ReservationRoom) · EInvoice (NotificationLog→EInvoice) · Customer (NotificationLog→Customer).
- **Vai trò → controller:** Hệ thống — Hệ thống · QUAN_LY — Quản lý khách sạn → `NotificationLog`; quyền riêng (tệp luồng §3): Resend.
- **Key quy trình:** K73, K74, K75, K76 · **quy tắc** 114 dòng `R-…` ở các tệp chức năng · **quyết định liên quan:** A-49…A-51, A-55 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** #28 Reservation, #34 EInvoice, #20 Customer · cần có: H1 HotelContext, H3 cổng sự kiện (3 chức năng nhắc EV), H4 Worker.
- **Còn mở:** Q-70, Q-05, OQ-M14-011, OQ-M14-015, OQ-M14-019, OQ-M14-022, OQ-M14-035, OQ-M14-038, OQ-M14-001, OQ-M14-021, OQ-M14-023, OQ-M14-030, OQ-M14-046, Q-73 … (+6).
- **Phần bộ sinh KHÔNG làm:** Do hệ thống / worker ghi; màn chỉ xem hoặc thao tác phụ — làm tay.

### 9.46 RevenueReport

- **Tên / thư mục:** spec = controller = `RevenueReport` · FE `features/main/revenue-report` · route `api/main/RevenueReport` · loại 📊 · tệp prompt: `46-RevenueReport.md` (**chưa sinh** — chờ chốt luồng, D-03) · lớp L12, thứ 46/48.
- **Mục tiêu:** Cho Lễ tân và Quản lý khách sạn xem tỷ lệ phòng-đêm đã bán trên phòng-đêm khả dụng của MỘT khách sạn, theo từng ngày hoặc theo từng loại phòng, trong một khoảng ngày không vượt ngày hệ thống.
- **Nguồn:** `F-15-01-cong-suat-phong-occupancy`, `F-15-02-adr-gia-phong-binh-quan-thuc-thu`, `F-15-03-revpar-doanh-thu-tren-phong-kha-dung`, `F-15-04-doanh-thu-theo-nhom-dich-vu`, `F-15-08-bao-cao-night-audit`, `F-15-11-doi-chieu-doanh-thu-va-hoa-don`, `F-15-13-doanh-thu-va-so-dem-theo-nhom-nguon-khach-va-doi-tac`; SRS doc/modules/MOD-15_bao-cao-dashboard.
- **Chức năng (7):** F-15-01 Công suất phòng (Occupancy) [đề xuất] · F-15-02 ADR (giá phòng bình quân thực thu) [đề xuất] · F-15-03 RevPAR (doanh thu trên phòng khả dụng) [đề xuất] · F-15-04 Doanh thu theo nhóm dịch vụ [đề xuất] · F-15-08 Báo cáo Night Audit [đề xuất] · F-15-11 Đối chiếu doanh thu và hoá đơn [đề xuất] · F-15-13 Doanh thu và số đêm theo nhóm nguồn khách và đối tác [đề xuất]
- **Bảng sở hữu:** không có (không bảng riêng).
- **Quan hệ logic:** không trỏ bảng của module khác.
- **Vai trò → controller:** QUAN_LY — Quản lý khách sạn → `RevenueReport`.
- **Key quy trình:** không · **quy tắc** 274 dòng `R-…` ở các tệp chức năng · **quyết định liên quan:** A-54 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** không (cứng).
- **Còn mở:** Q-70, OQ-M15-021, OQ-M15-045, OQ-M15-055, OQ-M15-059, OQ-M15-056, OQ-M15-053, OQ-M15-026, OQ-M15-043, OQ-M15-052, OQ-M15-017, OQ-M15-033.
- **Phần bộ sinh KHÔNG làm:** Không qua bộ sinh: màn / báo cáo làm tay, đọc khung nhìn (VW), không bảng riêng. Ghi chú: đọc VW, không bảng.

### 9.47 OperationsReport

- **Tên / thư mục:** spec = controller = `OperationsReport` · FE `features/main/operations-report` · route `api/main/OperationsReport` · loại 📊 · tệp prompt: `47-OperationsReport.md` (**chưa sinh** — chờ chốt luồng, D-03) · lớp L12, thứ 47/48.
- **Mục tiêu:** Cho Lễ tân và Kế toán xem công nợ đang mở của MỘT khách sạn trên ba thẻ.
- **Nguồn:** `F-15-05-so-cong-no-dang-mo-guest-ledger-tien-coc`, `F-15-06-danh-sach-khach-den-va-di-arrival-va`, `F-15-07-bao-cao-nhanh-cuoi-ngay-cua-quan-ly`, `F-15-09-ton-kho`, `F-15-10-dashboard-cua-quan-ly-khach-san`, `F-15-12-bao-cao-kiem-soat-noi-bo`; SRS doc/modules/MOD-15_bao-cao-dashboard.
- **Chức năng (6):** F-15-05 Sổ công nợ đang mở (Guest Ledger, tiền cọc nhận trước và City Ledger) [đề xuất] · F-15-06 Danh sách khách đến và đi (Arrival, Departure) [đề xuất] · F-15-07 Báo cáo nhanh cuối ngày của quản lý (Daily Flash) [đề xuất] · F-15-09 Báo cáo tồn kho [đề xuất] · F-15-10 Dashboard của quản lý khách sạn [đề xuất] · F-15-12 Báo cáo kiểm soát nội bộ [đề xuất]
- **Bảng sở hữu:** không có (không bảng riêng).
- **Quan hệ logic:** không trỏ bảng của module khác.
- **Vai trò → controller:** QUAN_LY — Quản lý khách sạn → `OperationsReport`.
- **Key quy trình:** không · **quy tắc** 208 dòng `R-…` ở các tệp chức năng · **quyết định liên quan:** A-54 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** không (cứng) · cần có: H3 cổng sự kiện (1 chức năng nhắc EV).
- **Còn mở:** Q-70, OQ-M15-021, OQ-M15-044, OQ-M15-048, OQ-M15-033, OQ-M15-059, OQ-M15-053, OQ-M15-055, OQ-M15-056, OQ-M15-043, OQ-M15-023.
- **Phần bộ sinh KHÔNG làm:** Không qua bộ sinh: màn / báo cáo làm tay, đọc khung nhìn (VW), không bảng riêng. Ghi chú: đọc VW, không bảng.

### 9.48 GuestReport

- **Tên / thư mục:** spec = controller = `GuestReport` · FE `features/main/guest-report` · route `api/main/GuestReport` · loại 📊 · tệp prompt: `48-GuestReport.md` (**chưa sinh** — chờ chốt luồng, D-03) · lớp L12, thứ 48/48.
- **Mục tiêu:** Cho Quản lý khách sạn và Chủ sở hữu xem số khách khác nhau đã lưu trú trong một khoảng ngày của MỘT khách sạn, nhóm theo quốc tịch (kèm cờ khách trong nước) hoặc theo hạng khách, để biết cơ cấu khách.
- **Nguồn:** `F-15-14-khach-theo-quoc-tich-va-hang-khach`, `F-15-15-ty-le-huy-va-noshow`, `F-15-16-so-dem-luu-tru-trung-binh-va-so-khach`, `F-15-17-danh-sach-dich-vu-su-dung`, `F-15-18-bao-cao-thanh-toan-cua-khach`, `F-15-19-bao-cao-theo-don`; SRS doc/modules/MOD-15_bao-cao-dashboard.
- **Chức năng (6):** F-15-14 Khách theo quốc tịch và hạng khách [đề xuất] · F-15-15 Tỷ lệ huỷ và NoShow [đề xuất] · F-15-16 Số đêm lưu trú trung bình và số khách [đề xuất] · F-15-17 Danh sách dịch vụ sử dụng [đề xuất] · F-15-18 Báo cáo thanh toán của khách [đề xuất] · F-15-19 Báo cáo theo đơn [đề xuất]
- **Bảng sở hữu:** không có (không bảng riêng).
- **Quan hệ logic:** không trỏ bảng của module khác.
- **Vai trò → controller:** QUAN_LY — Quản lý khách sạn → `GuestReport`.
- **Key quy trình:** không · **quy tắc** 221 dòng `R-…` ở các tệp chức năng · **quyết định liên quan:** A-54 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** không (cứng) · cần có: H3 cổng sự kiện (1 chức năng nhắc EV).
- **Còn mở:** Q-70, OQ-M15-033, OQ-M15-021, OQ-M15-059, OQ-M15-056, OQ-M15-039, OQ-M15-043, OQ-M15-046, OQ-M15-053, OQ-M15-052, OQ-M15-051.
- **Phần bộ sinh KHÔNG làm:** Không qua bộ sinh: màn / báo cáo làm tay, đọc khung nhìn (VW), không bảng riêng. Ghi chú: đọc VW, không bảng.

## 10. Còn mở

**Của kế hoạch (`QP-n`):**

| # | Câu hỏi / việc | Mặc định đang dùng | Chặn module nào |
|---|---|---|---|
| QP-1 | ✔ **XONG 2026-11-21** — khuôn prompt v2 / `check-features` giả định MỘT prompt = MỘT `module_no`: đã sửa (khoá `plan_no`; xem D-09). | — | — |
| QP-2 | Chốt luồng nâng ◐ → ✅ cho 38 module (duyệt Q-60…Q-73 theo từng nhóm, theo thứ tự xây). | duyệt theo thứ tự xây, không hàng loạt (D-03) | sinh prompt của module ◐ |
| QP-3 | Outbox / inbox dùng chung ở lõi chưa có (A-55; dev tự làm ở lõi). | cổng `IEventPublisher` ghi log (D-04) | **chạy thật** các EV (71/127 chức năng), không chặn xây mã |
| QP-4 | K67 / `PrevHousekeepingStatus` chưa có nơi lưu (đề xuất thêm cột `ReservationRoom.PrevHousekeepingStatus` — đổi DDL; Q-73). | chưa đổi DDL | `Housekeeping`, `Reservation` (hoàn tác Check-out, F-06-14) |
| QP-5 | Nơi giữ danh sách tham chiếu logic để DC-12 đếm khi xoá (PMS không có FK vật lý — Q-73 mục C6). | `sql-table/_config.json` (chưa chốt) | chức năng xoá của mọi module có bảng được tham chiếu |
| QP-6 | `Hotel` ↔ `adm.Department`: khi SSO vô hiệu một đơn vị đã có khách sạn thì chặn thế nào (cần `PmsDepartmentUsage` kiểm `Hotel`)? | không thêm (◐) | `Hotel` |
| QP-7 | Cách đếm `BookingReference` (H5) chưa có trong lõi. | đếm trong giao dịch tạo đơn có khoá `TimeSystem`, chốt ở `/sql-interview` | `Reservation` |
| QP-8 | Thư mục SRS `hms-pms/doc/` chưa được git theo dõi (repo công khai). | không đẩy trước khi dev quyết | — (trước khi push) |
| QP-9 | Chạy nhiều tab song song (D-10): công cụ KHOÁ `scripts/tab-lock.mjs` (khoá tệp nối chung + khoá build) đã có ở dự án `hms` (2026-11-21, `/pending` — selftest 4 test + 15 ca đạt). Còn: dev thử thật với ≥ 2 tab chạy cùng lúc rồi báo; `PT_TAB_OWNER` đặt mỗi tab. | `node ../hms/scripts/tab-lock.mjs status` · `_architecture/_session/shared-files.md` (danh sách khoá đã đo ở GuestClass) | an toàn khi > 2 tab song song |

**Của kiến trúc (`Q-nn` ở `_architecture/_session/decisions.md`; mã xuất hiện ở `open:` của chức năng):**

| Q | Nội dung | Module liên quan |
|---|---|---|
| Q-05 | Ẩn danh hoá khách mâu thuẫn với nhật ký bất biến | Customer, Declaration, NotificationLog |
| Q-61 | Duyệt giao diện đợt 2 — 16 tệp chức năng của MOD-03, MOD-04, MOD-11 | PartnerGroup, Partner, Customer, TicketPriceForDay, TicketPriceForHour, TicketPriceEarlyLate, NightAudit |
| Q-64 | Duyệt giao diện đợt 3 — 37 tệp chức năng của MOD-05, MOD-06, MOD-07, MOD-08 | Reservation, RoomPlan, Housekeeping, Folio, PartnerReceipt, DeclarationSetting, Declaration |
| Q-67 | Duyệt giao diện đợt 4 — 20 tệp chức năng của MOD-10, MOD-12, MOD-13 | ShiftDefinition, Shift, ShiftCashMovement, Stock, StockCount, StockTransfer, Complaint |
| Q-69 | Các điểm AI tự đặt ở bảng đợt 5 (MOD-09, MOD-14) và câu về MOD-15 — dev duyệt | NotificationTemplate, NotificationRule, NotificationSetting |
| Q-70 | Duyệt giao diện đợt 5 — 31 tệp chức năng của MOD-09, MOD-14, MOD-15 | EInvoiceProvider, EInvoice, EInvoiceLog, NotificationTemplate, NotificationRule, NotificationSetting, NotificationLog, RevenueReport … (+2) |
| Q-73 | Mặc định ◐ đã áp và điểm còn chờ dev sau soát chéo toàn bộ 127 tệp | NotificationTemplate, NotificationRule, NotificationLog |

Ngoài ra 272 mã OQ của SRS còn mở ở `open:` của các tệp chức năng — chỉ ghi lại, đi tiếp bằng mặc định của SRS, **không chặn** (A-06).

## 11. Lệnh mở đầu cho module đầu tiên

**Module nên chạy đầu tiên: #1 GuestClass** (L1, ✅ luồng, không phụ thuộc, danh mục đơn giản nhất; cũng là phép thử xác nhận S1 — bộ sinh chỉ thêm theo entity vào project Main).

1. **Điều kiện:** hạ tầng H2 (bảng nền tảng + `SeedLedger`) đã có trong CSDL; script cài đặt `_architecture/sql/schema.current.sql` chạy trên CSDL phần mềm (dev tự chạy, `@DryRun` trước).
2. **Chạy:** `/gen-module 01` (prompt `prompts/01-GuestClass.md` đã sinh; khuôn v2 đã sửa bằng `plan_no`). `/gen-module` đọc prompt → `/sql-interview` (điểm duyệt duy nhất của dev) → `/spec-prep` → `/scaffold` → `/fe-developer` → `/review` + `/fe-review`.
3. **Đã chạy 2026-11-21:** `/gen-module 01` xong — xem D-11. **Kế tiếp:** `GuestClass` xong ⇒ module ✅ khác không phụ thuộc module ◐ — `MeasureUnit` (#2), `BookingStatus` (#3), `ComplaintCategory` (#5), `PaymentMethod` (#6), `RoomType` (#10), `ServiceType` (#13), `Warehouse` (#14); `RoomBlock` (#12) và `Product` (#16) cần Room (#11) / Service (#15) trước (luồng ◐ — chốt luồng rồi sinh prompt).
