# MODULES — kế hoạch chia module PMS (Property Management System)

> **Bản chốt 2026-11-21** (`/plan-modules --app PMS`, vòng 1; dev trả lời "chốt theo mặc định"). Tệp DUY NHẤT của kế hoạch (S12). Nguồn: `../_architecture` (86 bảng, 127 chức năng, tệp luồng 80 key, 50 enum) — dựng từ SRS ở `hms-pms/doc/` (đọc tại chỗ, A-03). Chạy từng module một (S8); sau mỗi module chạy `/plan-modules --cap-nhat` để cập nhật cột Trạng thái (mục 2), nhật ký (mục 8) và mục 10.
> Kiểm máy (mô hình sinh tệp này): 86 bảng mỗi bảng đúng một ô · 127 chức năng mỗi cái một ô · 80 key mỗi key đúng một module (E5) · không chu trình phụ thuộc cứng · không phụ thuộc trỏ ngược thứ tự xây · không module nào > 5 entity (R34).

## 1. Số liệu chốt

- **48 module = 19 📚 danh mục + 9 🗂 nghiệp vụ + 14 🔁 quy trình + 4 📊 tổng hợp + 2 ⚙ vận hành** — mọi module trong project Main (S1; `moduleName: Main`, route `api/main/<controller>`).
- **Thêm 2026-12-30 (A-255): 3 module kênh bán Hotel Link #49 ChannelConfig, #50 ChannelOrder, #51 ChannelSync** (7 chức năng `F-16-*`, 7 bảng). Các số 48 / 85 / 127 / 80 ở mục này là số của bản chốt 2026-11-21, chưa gồm ba module này.
- **85 bảng nguồn = 80 vào module (43 module có bảng; 37 bảng là bảng con / nội bộ) + 5 hạ tầng + 0 lõi/bỏ. Bảng dư không thuộc module nào: 0.** (A-101, 2026-11-29: bỏ bảng `NotificationProviderConfig`; trước đó 86 / 81 / 38.)
- **127 chức năng = 126 vào module + 1 dùng lại lõi (F-01-01 Quốc tịch, A-58).** Key quy trình: **80 = 80 gán + 0 chưa gán** (mỗi key đúng một module — E5).
- Cổng luồng S12: **48/48 module ✅ luồng** (mọi chức năng đã `chot` — dev chốt theo mặc định toàn bộ ở A-81, 2026-11-21; D-15 thay D-03). Prompt module: **đã sinh 48/48** (10 module đợt đầu + 38 module sinh 2026-11-21 sau khi chốt luồng) ở `prompts/`; việc còn lại là SINH MÃ từng module bằng `/gen-module`. Khuôn v2 đã sửa (`plan_no`, QP-1 ✔).
- Ngưỡng R34 (≥ 5 entity = cảnh báo, > 5 = lỗi): Shift (5), Reservation (5), EInvoice (5) — không lỗi.
- 5 module không có bảng (RoomPlan, Housekeeping, RevenueReport, OperationsReport, GuestReport): làm tay / đọc khung nhìn, không qua bộ sinh.

## 2. Bảng module

Loại: 📚 danh mục (khớp bộ sinh baseline 01) · 🗂 nghiệp vụ CRUD · 🔁 quy trình (khung CRUD sinh, quy trình làm tay / `/vibe`) · 📊 tổng hợp / màn tuỳ biến · ⚙ vận hành. Trạng thái: ⬜ chưa · 🔄 đang · ✔ xong · ⏸ hoãn. **Controller = tên spec** (duy nhất toàn repo — R74, đã kiểm 49 tên với 60 controller lõi: chỉ `Nationality` trùng và đó là lõi).

| # | Module (spec = controller) | Loại | Bảng sở hữu (số · cột lớn nhất) | CN | Key | Luồng | Phụ thuộc (phải ✔ trước) | Lớp | TT |
|---|---|---|---|---|---|---|---|---|---|
| 1 | **GuestClass** | 📚 | 1 (10 cột) | 1 | — | ✅ | — | L1 | ✔ |
| 2 | **MeasureUnit** (Unit) | 📚 | 1 (8 cột) | 1 | — | ✅ | — | L1 | ✔ |
| 3 | **BookingStatus** | 📚 | 1 (8 cột) | 1 | — | ✅ | — | L1 | ✔ |
| 4 | **AdvancedNote** | 📚 | 1 (9 cột) | 1 | — | ✅ | — | L1 | ✔ (D-23) |
| 5 | **ComplaintCategory** | 📚 | 1 (8 cột) | 1 | — | ✅ | — | L1 | ✔ |
| 6 | **PaymentMethod** (Payment) | 📚 | 1 (8 cột) | 1 | — | ✅ | — | L1 | ✔ |
| 7 | **Hotel** | 🗂 | 1 (38 cột) | 3 | K77 | ✅ | — | L2 | ✔ phần 1 (D-20, D-21; hoãn F-02-14 / F-02-15 + tab 2–7 — «phần 2») |
| 8 | **Zone** | 📚 | 1 (10 cột) | 1 | — | ✅ | — | L2 | ✔ (D-22) |
| 9 | **Floor** | 📚 | 1 (10 cột) | 1 | — | ✅ | #8 Zone | L2 | ✔ (D-23) |
| 10 | **RoomType** | 📚 | 1 (10 cột) | 1 | — | ✅ | — | L2 | ✔ (D-22) |
| 11 | **Room** | 🗂 | 3 (14 cột) | 3 | — | ✅ | #8 Zone, #9 Floor, #10 RoomType, #4 AdvancedNote | L2 | ✔ (D-25) |
| 12 | **RoomBlock** | 🔁 | 1 (12 cột) | 1 | K78, K79, K80 | ✅ | #11 Room | L2 | ✔ (D-26) |
| 13 | **ServiceType** | 📚 | 1 (12 cột) | 1 | — | ✅ | — | L2 | ✔ (D-22) |
| 14 | **Warehouse** | 📚 | 1 (9 cột) | 1 | — | ✅ | — | L2 | ✔ (D-23) |
| 15 | **Service** | 🗂 | 2 (23 cột) | 2 | — | ✅ | #13 ServiceType, #2 MeasureUnit, #14 Warehouse | L2 | ✔ (D-24) |
| 16 | **Product** | 🗂 | 2 (15 cột) | 1 | — | ✅ | #2 MeasureUnit, #15 Service | L2 | ✔ (D-35) |
| 17 | **TaxAndServiceCharge** | 📚 | 1 (9 cột) | 1 | — | ✅ | — | L2 | ✔ (D-27) |
| 18 | **PartnerGroup** | 📚 | 1 (10 cột) | 1 | — | ✅ | — | L3 | ✔ (D-28) |
| 19 | **Partner** | 🗂 | 1 (15 cột) | 1 | — | ✅ | #18 PartnerGroup | L3 | ✔ (D-30) |
| 20 | **Customer** | 🗂 | 2 (21 cột) | 5 | K68…K72 (5) | ✅ | #1 GuestClass | L3 | ✔ (D-32, D-57) |
| 21 | **TicketPriceForDay** | 🗂 | 1 (10 cột) | 1 | — | ✅ | #18 PartnerGroup, #10 RoomType | L3 | ✔ (D-36) |
| 22 | **TicketPriceForHour** | 🗂 | 3 (10 cột) | 1 | — | ✅ | #18 PartnerGroup, #10 RoomType | L3 | ✔ (D-37) |
| 23 | **TicketPriceEarlyLate** (TicketPriceEALCheckIn) | 🗂 | 2 (10 cột) | 1 | — | ✅ | #18 PartnerGroup, #10 RoomType | L3 | ✔ (D-38) |
| 24 | **NightAudit** (TimeSystem) | 🔁 | 3 (16 cột) | 6 | K22…K25 (4) | ✅ | #10 RoomType | L4 | ✔ (D-31, D-54, D-65) |
| 25 | **ShiftDefinition** | 📚 | 1 (10 cột) | 1 | — | ✅ | — | L4 | ✔ (D-29) |
| 26 | **Shift** | 🔁 | 5 (30 cột) | 7 | K26…K36 (7) | ✅ | #25 ShiftDefinition, #24 NightAudit | L4 | ✔ (D-46, D-60) |
| 27 | **ShiftCashMovement** | 🔁 | 1 (17 cột) | 1 | K32…K35 (4) | ✅ | #26 Shift | L4 | ✔ (D-51) |
| 28 | **Reservation** | 🔁 | 5 (29 cột) | 15 | K01…K12 (11) | ✅ | #19 Partner, #18 PartnerGroup, #6 PaymentMethod, #3 BookingStatus, #20 Customer, #10 RoomType, #11 Room | L5 | ✔ (D-47, D-52, D-63, D-69) |
| 29 | **RoomPlan** | 📊 | — | 3 | K02 | ✅ | — | L5 | ✔ (D-62) |
| 30 | **Housekeeping** | 🔁 | — | 1 | K65, K66, K67 | ✅ | — | L5 | ✔ (D-55) |
| 31 | **Folio** (Transaction) | 🔁 | 4 (39 cột) | 10 | K13…K19 (7) | ✅ | #28 Reservation, #11 Room, #15 Service, #26 Shift, #16 Product, #14 Warehouse | L6 | ✔ (D-49, D-50, D-68) |
| 32 | **PartnerReceipt** | 🔁 | 2 (12 cột) | 1 | K20, K21 | ✅ | #19 Partner, #15 Service, #31 Folio | L6 | ✔ (D-58) |
| 33 | **EInvoiceProvider** (EInvoiceProviderConfig) | 📚 | 4 (16 cột) | 2 | — | ✅ | — | L7 | ✔ (D-42) |
| 34 | **EInvoice** | 🔁 | 5 (56 cột) | 3 | K37…K42 (6) | ✅ | #31 Folio, #28 Reservation | L7 | ✔ (D-70) |
| 35 | **EInvoiceLog** (EInvoiceProviderRef) | ⚙ | 2 (11 cột) | 1 | — | ✅ | #34 EInvoice | L7 | ✔ (D-71) |
| 36 | **DeclarationSetting** (StayDeclarationSetting) | 📚 | 1 (13 cột) | 1 | — | ✅ | — | L8 | ✔ (D-40) |
| 37 | **Declaration** (StayDeclaration) | 🔁 | 3 (36 cột) | 6 | K43…K50 (8) | ✅ | #28 Reservation, #20 Customer, #11 Room | L8 | ✔ (D-59) |
| 38 | **Stock** (StockMovement) | 🔁 | 2 (12 cột) | 4 | K57, K59 | ✅ | #16 Product, #14 Warehouse, #31 Folio | L9 | ✔ (D-53) |
| 39 | **StockCount** | 🔁 | 2 (17 cột) | 2 | K60…K64 (5) | ✅ | #14 Warehouse, #16 Product, #38 Stock | L9 | ✔ (D-66) |
| 40 | **StockTransfer** | 🔁 | 1 (10 cột) | 1 | K58 | ✅ | #14 Warehouse, #16 Product | L9 | ✔ (D-41) |
| 41 | **Complaint** | 🔁 | 1 (19 cột) | 4 | K51…K56 (6) | ✅ | #28 Reservation, #11 Room, #5 ComplaintCategory, #31 Folio | L10 | ✔ (D-61) |
| 42 | **NotificationTemplate** | 📚 | 1 (14 cột) | 1 | — | ✅ | — | L11 | ✔ (D-43) |
| 43 | **NotificationRule** | 📚 | 1 (12 cột) | 1 | — | ✅ | — | L11 | 🔄 một phần, đợt 1 (D-45) |
| 44 | **NotificationSetting** (NotificationHotelSetting) | 📚 | 1 (16 cột) | 1 | — | ✅ | — | L11 | ✔ (D-44) |
| 45 | **NotificationLog** | ⚙ | 4 (28 cột) | 3 | K73…K76 (4) | ✅ | #28 Reservation, #34 EInvoice, #20 Customer | L11 | ✔ (D-72) |
| 46 | **RevenueReport** | 📊 | — | 7 | — | ✅ | — | L12 | ✔ (D-56) |
| 47 | **OperationsReport** | 📊 | — | 6 | — | ✅ | — | L12 | ✔ (D-64) |
| 48 | **GuestReport** | 📊 | — | 6 | — | ✅ | — | L12 | ✔ (D-67) |
| 49 | **ChannelConfig** | 🗂 | 4 (23 cột) | 2 | — | ✅ | #7, #10, #3, #19, #6 | L13 | ✔ (D-79) |
| 50 | **ChannelOrder** | 🔁 | 2 (31 cột) | 2 | — | ✅ | #49, #28 | L13 | ✔ (D-79) |
| 51 | **ChannelSync** | 🔁 | 1 (16 cột) | 3 | — | ✅ | #49, #50 | L13 | ✔ (D-79) |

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
| `ReservationRoom` | 29 | #28 Reservation (bảng con / nội bộ của module) |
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
| `NotificationHotelSetting` | 16 | **#44 NotificationSetting** (bảng gốc) |
| `NotificationLog` | 28 | **#45 NotificationLog** (bảng gốc) |
| `NotificationScheduleState` | 8 | #45 NotificationLog (bảng con / nội bộ của module) |
| `NotificationAlertSeen` | 4 | #45 NotificationLog (bảng con / nội bộ của module) |
| `ChannelConnection` | 20 | **#49 ChannelConfig** (bảng gốc) |
| `ChannelConnectionState` | 23 | #49 ChannelConfig (bảng con / nội bộ của module) |
| `ChannelRoomMap` | 10 | #49 ChannelConfig (bảng con / nội bộ của module) |
| `ChannelSyncLog` | 13 | #49 ChannelConfig (bảng con / nội bộ của module) |
| `ChannelOrder` | 31 | **#50 ChannelOrder** (bảng gốc) |
| `ChannelOrderEvent` | 7 | #50 ChannelOrder (bảng con / nội bộ của module) |
| `ChannelChange` | 16 | **#51 ChannelSync** (bảng gốc) |

**Tổng: 85 bảng = 80 vào module (43 gốc + 37 con / nội bộ; A-101 bỏ `NotificationProviderConfig`) + 5 hạ tầng + 0 lõi / bỏ → BẢNG DƯ KHÔNG THUỘC MODULE NÀO: 0.** Bảng chưa có tệp: `EventOutbox`, `EventInbox` — chờ outbox dùng chung ở lõi (A-55, QP-3).

**Thêm 2026-12-30 (A-255, MOD-16):** 7 bảng `Channel*` vào ba module #49–#51 (3 gốc + 4 con).

**Dùng lại lõi (không tính module):**
- Quốc tịch (F-01-01, chỉ xem — A-58): bảng `adm.Nationality` là bản ĐỒNG BỘ từ SSO trong CSDL phần mềm (D-01).
- Đơn vị: `adm.Department` đồng bộ từ SSO; `Hotel.Code` = mã `Department`, nối bằng `Hotel.DepartmentMappingId` = `adm.Department.Id` (A-56, A-57, A-83); được join trong CSDL phần mềm, không ghi (D-01).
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

### 4b. Đợt chạy song song (D-16, 2026-11-21)

Tính từ phụ thuộc CỨNG ở mục 2, coi #4, #5, #6 (đang dở ở tab dev) là sắp xong. Mỗi đợt chỉ gồm module mà MỌI phụ thuộc đã ở đợt trước ⇒ các module cùng đợt **ĐỘC LẬP** nhau; chia nhóm **≤ 3 module** cho MỘT tab (`/gen-module N N N` — mục «NHIỀU MODULE TRONG MỘT TAB» của `gen-module`; build đã tuần tự hoá bằng khoá `build`, nhiều hơn 3 chỉ tốn token chờ). Nhóm cùng đợt chạy song song được ở nhiều tab (khoá `tab-lock`, `--repo` = `hms-pms`). Module không có bảng / làm tay (#29, #30, #46, #47, #48) không qua bộ sinh CRUD: để `/vibe`. Sắp nhóm theo giá trị MỞ KHOÁ (module mở được nhiều module sau đứng trước).

| Đợt | Nhóm (mỗi nhóm một tab) | Mở khoá |
|---|---|---|
| 0 | **Hạ tầng H1 `HotelContext`** (mục 6 — không phải module) — **✔ 2026-11-22: `IHotelResolver` thật đã cài ở #7 + đường ghi hẹp H1b (D-20, A-86 ◐); còn thử thật trên SQL Server / MVC** | MỌI module có `HotelId` (cả 42 module của Đợt 1–7; chỉ #1…#6 MOD-01 không cần) |
| 1 | **A:** #10 RoomType · #13 ServiceType · #14 Warehouse — **B:** #7 Hotel · #8 Zone · #18 PartnerGroup — **C:** #17 TaxAndServiceCharge · #25 ShiftDefinition · #20 Customer — **D:** #33 EInvoiceProvider · #36 DeclarationSetting · #42 NotificationTemplate — **E:** #43 NotificationRule · #44 NotificationSetting | mọi đợt sau (A mở: Service, ba bảng giá, NightAudit, Room) |
| 2 | **A:** #9 Floor · #15 Service · #19 Partner — **B:** #21 · #22 · #23 (ba bảng giá) — **C:** #24 NightAudit | Room, Product, Shift |
| 3 | **A:** #11 Room · #16 Product · #26 Shift | RoomBlock, Reservation, ShiftCashMovement, StockTransfer |
| 4 | **A:** #12 RoomBlock · #27 ShiftCashMovement · #28 Reservation — **B:** #40 StockTransfer | Folio, Declaration |
| 5 | **A:** #31 Folio · #37 Declaration | PartnerReceipt, EInvoice, Stock, Complaint |
| 6 | **A:** #32 PartnerReceipt · #34 EInvoice · #38 Stock — **B:** #41 Complaint | EInvoiceLog, StockCount, NotificationLog |
| 7 | **A:** #35 EInvoiceLog · #39 StockCount · #45 NotificationLog | — |

Tổng 42 module sinh được trong 7 đợt (+ 5 làm tay + #1…#6).

**Sửa 2026-11-21 (D-16):** bảng đợt lúc đầu chỉ tính phụ thuộc CỨNG giữa module, QUÊN điều kiện «cần có: H1 `HotelContext`» (mục 6: «cần trước L2 trở đi»; lõi chưa có H1 — A-10, A-57). Cả 42 module Đợt 1–7 đều có `HotelId` nên đều cần H1 ⇒ thêm **Đợt 0 = H1**. Chưa có H1: khoảng phỏng vấn + spec (Bước 0–3a) vẫn làm được, nhưng KHÔNG sinh mã BE/FE (mã không lọc / không từ chối theo `HotelId` là sai A-10 và test M15 số 4). **Cách H1 đọc `HotelId` (header? token? cặp RoleCode↔HotelId?) CHƯA có thiết kế chi tiết — dev quyết, AI không tự bịa.**

Lượt THỬ nhiều module một tab (D-16): **#5 ComplaintCategory + #6 PaymentMethod** (MOD-01 — không `HotelId`, không cần H1; phỏng vấn dev đã «chốt» ở tab vệ tinh), chạy ở phiên LÕI. Nhóm A của Đợt 1 (#10 · #13 · #14) định thử ban đầu BỊ HUỶ vì thiếu H1.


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
| H1 | `HotelContext` | `HotelId` SUY từ `DepartmentId` của vai trò đang dùng (header `RoleCode`) qua `Hotel.DepartmentMappingId` — client KHÔNG gửi, KHÔNG sửa lõi (A-83); lọc mọi truy vấn theo `HotelId` và TỪ CHỐI bản ghi khách sạn khác (A-10, test M15 số 4) bằng `IHotelContext` + `HotelScopedRepository<T,TRepo>`; bản `IHotelResolver` thật do module `Hotel` (#7) cài. **✔ Xây xong 2026-11-21 (D-18)**: 316/316 test, 190 test H1, lõi KHÔNG sửa; **H1b đường ghi hẹp cho K77 xong 2026-11-22** (A-86 ◐, 346 test `HotelScope`); `IHotelResolver` thật đã cài ở #7 (D-20) (`_plan/infra/H1-HotelContext.state.md`). | L2 trở đi (mọi bảng có `HotelId`, trừ MOD-01) |
| H2 | Bảng nền tảng + sổ nạp | `CommandRequest` (idempotency, DC-08), `BatchOperation`, `BatchOperationItem` (DC-10), `ContractVersion` (CR-14); `SeedLedger` (sổ nạp dữ liệu khởi tạo, cùng giao dịch với script cài đặt BR-M01-049). Cột phụ của từng module thêm sau bằng script migration. | L1 |
| H3 | Cổng sự kiện (outbox) | Giao diện `IEventPublisher` / `IEventHandler` trong Main (D-04); bản đầu ghi log, cắm outbox thật khi lõi có (A-55 — dev tự làm ở lõi). Bảng `EventOutbox`, `EventInbox` CHƯA viết tệp. **Bản đầu (ghi log) ✔ 2026-11-22 trong #7 (D-20): `Application/Events/{IEventPublisher, IEventHandler, HotelCreatedEvent, LoggingEventPublisher}`; chưa outbox (A-55 chờ lõi).** | module phát / nhận EV (Reservation trở đi) |
| H4 | Worker `App.Worker` | Tiến trình riêng (S5, D-06): lập lịch thông báo (F-14-05), nhắc khai báo quá hạn (F-07-04), consumer outbox. Context riêng. Lõi không thấy các job này. | `NotificationLog`, `Declaration` |
| H5 | Bộ đếm mã `BK-<năm>-<5 số>` | `BookingReference` (R-06-02-14): đếm theo năm toàn hệ thống, duy nhất toàn hệ thống; lõi chưa có bộ đếm mã và 86 bảng không có bảng đếm — đề xuất đếm trong giao dịch tạo đơn có khoá `TimeSystem` (cách đếm chốt ở `/sql-interview` của `Reservation`). | `Reservation` |

**Di trú dữ liệu cũ: 0** (PMS là hệ thống mới, không có hệ thống cũ). MOD-16 Kết nối kênh bán (Hotel Link) mở lại 2026-12-30 (A-255, thay phần loại trừ của A-05): module #49–#51.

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
| D-03 | 2026-11-21 | **Cổng luồng S12:** chỉ sinh prompt cho 10 module ✅ luồng (GuestClass, MeasureUnit, BookingStatus, ComplaintCategory, PaymentMethod, RoomType, RoomBlock, ServiceType, Warehouse, Product); 38 module còn lại giữ ◐ tới khi dev chốt luồng theo thứ tự xây (duyệt mặc định Q-60…Q-73 theo từng nhóm), KHÔNG duyệt hàng loạt. **→ THAY BẰNG D-15** (dev đổi ý cùng ngày). | dev (theo mặc định) | ✅ |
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
| D-14 | 2026-11-21 | **`/gen-module 03` (BookingStatus) — module ĐẦU TIÊN của PMS có Xuất / Nhập Excel + ô chọn dòng + menu hàng loạt; chuỗi agent chuẩn 1.0.4 xong.** Dev đảo UI-01-04-2 ngay ở phỏng vấn (CÓ xuất / nhập / hàng loạt; hộp xác nhận chung M6 cho «Đặt Ngừng sử dụng») ⇒ sửa `F-01-04` TRƯỚC (+ R-01-04-18…22, M5, M6, UI-01-04-4) rồi prompt 03 (quyền + bảng màn). Chuỗi: `dev-spec-writer` (12,7 phút · 373K) → `dev-backend` (10,5 phút · 292K, không làm lại) → (`gate-code-reviewer` BE ‖ `dev-frontend` 5,6 phút · 199K) → `gate-code-reviewer` FE. **Kết quả (điều phối chạy lại):** `App.Tests.PMS` 111 đạt / 0 đỏ / 0 skip · `entity-reuse-check` 2/2 ĐỦ, 0 trùng · r84 PASS (hết 4 RA3 nhờ sso-060) · screens-check PASS (C1–C38) · FE tsc / ngc exit 0 · `check:all` 16/19 (3 đỏ nền RD-90). **Review:** BE 9/14 — 1 blocker (`isReadOnly: true` ở `CountReferencesBatch` — đã bỏ), 5 minor; FE PASS-WITH-WARN — 4 minor (2 đã sửa: cờ bận + thu hẹp `try`). **KHÁC bản dev đã duyệt:** (1) nhật ký lô = MỘT dòng tổng kết do executor ghi (khung cấm `AddLogAsync` trong `PerRow`, spec-lint R53.E) — chữ R-01-04-20 «mỗi dòng ghi nhật ký» KHÔNG thực hiện được; (2) cột Trạng thái icon, không pill (như #1, #2); (3) cột Mã 190px (N chưa chốt); (4) Nhập Excel: nhập dòng hợp lệ, bỏ qua dòng lỗi (mặc định khung); (5) máy chủ KHÔNG ép xác nhận ngừng sử dụng (chỉ giao diện); (6) thêm `CountReferencesBatch` (quyền Index). **Điểm kẹt khung:** 1 `_pending` (`bulk-bat-tat-bool-khong-co-xac-nhan-theo-so-tham-chieu`, degrade). Chưa xem bằng mắt: M1 / M4 / M5 / M6 + menu hàng loạt. **Tệp nối chung (D-10):** `PmsModule.cs` · `IPmsDbContext.cs` · `PmsMappingProfile.cs` · `PmsCategoryRegistry.cs` (chú thích) · `README.md` ×2 · `main.routes.ts` (+9 dòng). |
| D-15 | 2026-11-21 | **Dev chốt theo mặc định toàn bộ (A-81) — THAY D-03 («không duyệt hàng loạt»).** Dev: «vậy làm hết đi», «nguyên tắc là tài liệu cho đủ hết đi mới gen-module» → đóng Q-60…Q-73 và 272 điểm mở SRS theo mặc định; 107 chức năng → `chot` (127/127); cổng luồng S12 **48/48 ✅**; sinh 38 prompt module còn lại (`prompts/`, bộ sinh theo khuôn v2, `check-features` 0 lỗi). **Có sửa thiết kế:** thêm cột `ReservationRoom.PrevHousekeepingStatus` (Q-73 điểm 3; #28 Reservation: bảng 28 → 29 cột; F-06-07, F-06-14). **Prompt mới theo chuẩn list (`list.md` / checklist):** Xuất · Nhập · ô chọn dòng + hàng loạt CÓ mặc định — KHÔNG chép «không có Xuất / Nhập» của tệp chức năng; module nghiệp vụ không có màn chi tiết ghi «Màn xem: không có» (luật D11). Q-05 vẫn mở (chờ pháp chế, không chặn). Thứ tự SINH MÃ vẫn theo lớp / phụ thuộc (mục 4). | dev (theo mặc định) | ✅ |
| D-16 | 2026-11-21 | **Nhóm module chạy song song (mục 4b) + lượt THỬ nhiều module một tab.** Dev: «xem module nào có thể thực hiện song song rồi nhóm lại, bạn chạy thử ở đây rồi check». 7 đợt, nhóm ≤ 3 module; nhóm thử = **#5 ComplaintCategory + #6 PaymentMethod** (MOD-01, không `HotelId`) chạy ở phiên LÕI bằng chuỗi agent `pt-agent-*` (chuẩn 1.0.4), mỗi module một chuỗi, `tab-lock` với `--repo` = `hms-pms`, owner = tên module; phỏng vấn đã được dev «chốt» ở tab vệ tinh 17:59 (không phỏng vấn lại). **Đổi so với lúc đầu** (đợt 1 nhóm A #10/#13/#14): phát hiện bảng đợt thiếu **Đợt 0 = H1 `HotelContext`** — 42 module cần H1, lõi chưa có (mục 4b, sửa 2026-11-21). Kết quả ghi ở D-17. | dev (uỷ quyền) · AI | 🔄 |
| D-17 | 2026-11-21 | **`/gen-module 05 06` — lượt THỬ nhiều module ở phiên LÕI (D-16), MỖI MODULE MỘT AGENT MỖI LÚC: đạt.** Chuỗi mỗi module: `dev-spec-writer` → `dev-backend` → `gate-test-runner` → `gate-code-reviewer` (BE) → sửa BE (`SendMessage`) → `dev-frontend` → `gate-code-reviewer` (FE) → sửa PRD → tự rà 4c → chốt; hai module chạy song song, `tab-lock` (`--repo`, owner = module) không lần nào BẬN. #5 ComplaintCategory + #6 PaymentMethod (MOD-01, không `HotelId`; phỏng vấn dev đã «chốt» ở tab vệ tinh 17:59, không phỏng vấn lại). **Điều phối TỰ chạy lại:** `App.Tests.PMS` 115/115 (0 skipped) · `ngc --noEmit` 0 lỗi · r81–r88 / `screens-check` / `module-session-check` PASS · `entity-reuse-check` 2 bảng đủ, 0 trùng · `check-features` 0 lỗi. Review: BE #5 0 chặn / 9 minor; BE #6 0 chặn / 3 major chờ dev / 6 minor; FE #5 + #6 PASS-WITH-WARN 0 chặn. **Điều lệch kế hoạch:** (1) nhóm thử đổi từ đợt 1 nhóm A (#10 · #13 · #14) sang #5 + #6 vì thiếu **H1 `HotelContext`** (mục 4b, Đợt 0); (2) PaymentMethod: thư mục Export + khoá Nhập theo TÊN CONTROLLER (không theo entity `Payment`) — tài liệu khung tự mâu thuẫn, đã ghi `_pending`; (3) mỗi module còn 8 quyết định chờ dev (icon hay pill, độ dài Mã N, quyền hai hàm đếm, ép xác nhận ở máy chủ, nhật ký lô, Lưu không đổi gì, Nhập có dòng lỗi, QP-5) — ở `_session/decisions.md`; (4) `gen-module.state.md` được GIỮ (không dọn như Bước 5.5) để xem trên bảng theo dõi `gen-module-dashboard`. **Chi phí đo** (token do công cụ báo, cộng dồn mỗi agent, chưa tính điều phối): #5 ≈ 1,42 triệu · #6 ≈ 1,47 triệu (spec ≈ 0,25 / 0,30 · BE ≈ 0,32 / 0,33 · gate ≈ 0,10 / 0,09 · FE ≈ 0,20 / 0,22 · review BE ≈ 0,30 / 0,25 · review FE ≈ 0,25 / 0,27). **Quy tắc rút ra** (đã ghi vào prompt `gen-module` + chuẩn agent §16): trong MỘT module chỉ MỘT agent chạy mỗi lúc, agent `dev-*` tự ghi state, agent chỉ-đọc thì điều phối ghi; nhãn agent `#<số> - <bước>`; FULL BE + FE một thể (bất biến #8). Còn nợ: đợt 0 H1 trước khi chạy 42 module có `HotelId`. | dev (uỷ quyền) · AI | ✔ |
| D-18 | 2026-11-21 | **H1 `HotelContext` (hạ tầng, Đợt 0) xây xong về MÃ.** Thiết kế: A-83 (dev: `HotelId` suy từ `DepartmentId` qua cột mới `Hotel.DepartmentMappingId`; «không nên sửa core có sẵn») + A-84 (AI siết bảo mật, ◐ chờ dev). Chuỗi MỘT agent mỗi lúc: `dev-backend` → review bảo mật → sửa → re-review bảo mật → sửa → review BE → sửa (4 vòng). **Lọc ở HAI lớp, đều trong DỰ ÁN:** `OperationalContext` (kế thừa `HotelScopedDbContext`: query filter CÓ TÊN `HotelScope` + `HotelId` làm concurrency token + kiểm lúc lưu) và `HotelScopedRepository<T,TRepo>` (ghi đè / che 29 hàm, 5 hàm cho phép có lý do); `IHotelContext` phân giải bất đồng bộ trước khi EF cần (`PrefetchAsync`), tự kiểm vai trò thuộc tài khoản; bản ghi khách sạn khác theo Id ⇒ 403. **Kết quả (điều phối tự chạy lại sau mỗi vòng):** `App.Tests.PMS` 316/316 (190 test H1 + 126 cũ); 3/3 lỗi chặn bảo mật cũ ĐÃ ĐÓNG (thực thể rời + `AddLogAsync` tự lưu · `BatchActionExecutor` nạp thẳng từ context · cache danh mục theo tên kiểu); đột biến hành vi chứng minh bắt được (kể cả 2 ca A / B từng sống); câu `SELECT` / `UPDATE` / `DELETE` kiểm NGOẠI TUYẾN trên nhà cung cấp SQL Server. **Điều lệch kế hoạch / thiết kế:** (1) A-82 mục (3) SAI tiền đề («EF filter cần DbContext của lõi») — `OperationalContext` là mã dự án, đã đính chính ở A-84; (2) bỏ header `HotelId` (A-83). **CHƯA kiểm:** pipeline MVC thật (thiếu gói TestHost), SQL Server thật, `App.Worker` (không có HttpContext ⇒ ngữ cảnh rỗng ⇒ bị chặn). **Còn chờ dev:** A-83 / A-84, Q-74 (hẹp theo vai trò + đọc chéo), cho `UpdateWhereAsync` có phạm vi không (chuẩn R55 / R88 đang dùng nó), cache resolver theo đơn vị, nhánh FE cho 3 mã `HOTEL_ACCESS_DENIED` / `HOTEL_NOT_ASSIGNED` / `HOTEL_RESOLVE_FAILED` (lõi đang đá SPA sang trang lỗi với 403 mã lạ), nợ 5 mô hình chỉ đọc có `HotelId`. **Điều kiện cho `Hotel` #7:** cài `IHotelResolver` (đọc `Hotel.DepartmentMappingId`) KHÔNG dùng `OperationalContext` của request, cache theo đơn vị. | dev (uỷ quyền) · AI | ✔ |
| D-19 | 2026-11-21 | **`/pending` sau lượt thử 05 + 06: cổng tài liệu, probe, helper lõi, nợ `Status`.** (1) `check-features --ready` = CỔNG TÀI LIỆU của `/gen-module` (dev: «gen xong doc cho phần mềm mới được chạy gen-module»; PMS SẴN SÀNG, cảnh báo 2: F-01-01 dùng lại lõi, Q-05). (2) 3 probe mới (`r51-cache-no-ct` · `edit-command-bool-default` · `export-module-folder`). (3) Helper LÕI FE `count-confirm` (3 tệp MỚI, không sửa lõi có sẵn; dev chọn «TỆP MỚI, chỉ thêm») thay khối «đếm-trước rồi xác nhận» lặp ở #3 #5 #6; #5 #6 đã chuyển (BookingStatus còn chờ tab vệ tinh). (4) Nợ khuôn `Status = true` ở lệnh Sửa: #5 #6 đã sửa (`bool?` + `[Required]` + guard `is null`, test; host dùng Newtonsoft nên `required bool` KHÔNG chặn được); còn GuestClass · MeasureUnit (chờ dev duyệt) · BookingStatus (tab vệ tinh). (5) Dev đóng `rejected` mục `runExport` lõi FE («không nên sửa core có sẵn»). **Còn chờ dev:** ghi `CHANGELOG` / `versions.ts` (`ui/dialogs` 2.5.0 → 2.6.0) + cập nhật recipe B24 + `check:shared` + commit lõi TRƯỚC module; nợ mã #1 #2 #3. | dev (uỷ quyền) · AI | ✔ |
| D-20 | 2026-11-22 | **Module #7 Hotel sinh MỘT PHẦN + H1b + `IHotelResolver` thật + H3 tối thiểu.** Dev chốt phạm vi: F-02-01 trọn + resolver thật + H3 ghi log (HOÃN F-02-14, F-02-15, tab 2–7 của hộp khách sạn). Chuỗi MỘT agent mỗi lúc, MỌI agent chạy Sonnet (dev: «tất cả chi nên chạy sonet»): spec ×2 → **H1 - BE** (đường ghi hẹp `AddForNewHotelAsync`, A-86 ◐) → rv bảo mật (0 chặn) → sửa vòng hai → `#7 - BE` → gate → rv BE (FIX REQUIRED: 1 chặn — Sửa khách sạn báo thành công nhưng KHÔNG lưu khi chỉ đổi phần sau ký tự 120 của một chuỗi) → sửa ×2 → rv BE lại PASS-WITH-WARN → `#7 - FE` → rv FE (PASS-WITH-WARN, 0 chặn, 16 nhỏ) → sửa FE. **Điều phối TỰ chạy lại:** `App.Tests.PMS` 549/549 (316 trước H1b → 472 → 505 → 548 → 549) · `ngc` + `tsc` sạch · 16 test node FE · `verify.ps1` KHỚP 86 bảng (LocalDB tạm) · lõi KHÔNG sửa · 4 đột biến tự chạy đều đỏ (H1b ×2, F1, N1). **CHƯA kiểm:** SQL Server thật, pipeline MVC thật, trình duyệt thật, `App.Worker`. **Lệch kế hoạch (nêu, KHÔNG tự sửa kế hoạch):** (1) #7 MỘT PHẦN — prompt `07-Hotel.md` vẫn `chua-sinh` và `features:` còn F-02-14 / F-02-15; chưa module nào có `phu_thuoc` trỏ #7; (2) bộ list: Xuất CÓ, Nhập / Xoá / hàng loạt TẮT (đảo UI-02-01-3); (3) thêm H3 tối thiểu + `IHotelResolver` ngoài danh sách chức năng. **Còn chờ dev:** A-86 xác nhận · G10 (đọc chéo cho vai trò chưa gán khách sạn) · quyền riêng cho đổi `Code` · QP-5 (nơi giữ danh sách DC-12) · collation A-60 · nhãn 13 tham số + «đóng / chốt ngày» · gác quyền `Detail` · toast thành công (BE trả câu riêng?) · nợ `HOTEL_*` ở `error.interceptor` (lõi). | dev (uỷ quyền) · AI | ✔ |
| D-21 | 2026-11-22 | **Lần CHẠY THẬT đầu tiên của PMS (SQL Server + SSO + trình duyệt) — K77 THÀNH CÔNG.** Dev giao toàn quyền SQL cho AI ở giai đoạn này (có DryRun + sao lưu). **Dữ liệu nền đã nạp:** SSO `sso-058…065` (hms = AppId 12: 6 controller / 29 hành động; vai trò `QUAN_TRI` 29/29 quyền; đơn vị RIÊNG `HO` · `KS01` · `KS02` + gốc; gán `admin`); PMS: 60 dòng danh mục (`seed-danh-muc-khach-san`: hạng khách 8 · đơn vị tính 19 · nguồn đặt phòng 14 · thanh toán 8 · loại khiếu nại 12 · ghi chú nâng cao 15) + dọn 219 dòng quyền BPHCM (`pms-don-du-lieu-quyen-bphcm`); sao lưu HMS.SSO + HMS.OPER. **Phát hiện:** (1) SSO coi MỖI PHẦN MỀM CÓ ĐƠN VỊ RIÊNG (`Department.AppId`; người dùng thuộc phần mềm chỉ khi role.AppId = dept.AppId = app) — bản seed đầu của AI gán vào đơn vị của app 11 nên đồng bộ Users bị chặn «SSO trả 0 mục» 670+ lượt, đã sửa; (2) CSDL PMS từng chứa dữ liệu quyền app 11 (BPHCM) từ lần đồng bộ cũ; chốt chặn `MassDeactivate` bắt xác nhận — dev duyệt nâng ngưỡng tạm; (3) collation thật `SQL_Latin1_General_CP1_CI_AS` ≠ A-60. **Kết quả (điều phối đối chiếu bằng truy vấn):** dev đăng nhập `admin` (qua FE SSO) và thêm khách sạn đầu tiên: `Hotel` Id 1 (`KS01`, `DepartmentMappingId` = 2038, CreatedUser = 91) + 3 mức thuế phí (Tax 8 · Tax 10 · ServiceCharge 5) + `Warehouse` `KHO_CHINH` + dòng nhật ký `CreateHotel` — đường ghi hẹp H1b (A-86) chạy đúng trên SQL Server thật. **Đã kiểm trên SQL Server thật:** DC-12 70/70 bảng có `HotelId`, câu `UNION ALL` chạy được (≈ 1,2 s); cột EF = DDL (Hotel 39 · TaxAndServiceCharge 9 · Warehouse 9). **Quan sát:** `Hotel/GetDefaultRateOptions` bị H1 chặn (`HOTEL_NOT_ASSIGNED`, 2 lượt lúc mở hộp sau khi thêm) khi vai trò ở đơn vị cấp công ty `HO` — đúng GAP G10; FE xử lý nhã nhặn; chọn vai trò ở đơn vị đã gắn khách sạn (`QUAN_TRI-KS01`) thì đọc được. **Còn chờ dev:** các kịch bản 3–10 của runbook · G10 (mở đọc chéo cho quản trị cấp công ty?) · A-86 · collation A-60 · QP-5. | dev (uỷ quyền) · AI | ✔ |
| D-22 | 2026-11-22 | **Ba danh mục THEO KHÁCH SẠN #8 Zone · #10 RoomType · #13 ServiceType sinh đủ BE + FE** bằng chuỗi agent `pt-agent-*` (mỗi module một chuỗi, chạy song song, mọi agent Sonnet; spec → BE → gate → review BE → sửa → FE → review FE → sửa → 4c → 5). **Dev chốt ở phỏng vấn («chốt hết»):** MÀN RIÊNG — route `zone` / `room-type` / `service-type` trong menu «Cấu hình khách sạn», KHÔNG phải tab của hộp khách sạn (tab nhúng làm ở phần 2 của #7); bộ list chuẩn ĐẦY ĐỦ (Xuất · Nhập Excel · ô chọn dòng · hàng loạt Sử dụng / Ngừng sử dụng / Xoá); Zone KHÔNG làm lối «Ngừng sử dụng các phòng của khu vực» (R-02-02-12 — Room #11 chưa có, làm cùng #11); ServiceType: UI/UX hộp M2 HOÃN → `ui-debt.md`, không `.g-split` / SPLIT-OK; cột Trạng thái là icon (`cell: status`, `preset: active`, `find: bool`). Dev hỏi vì sao mỗi danh mục một controller (không gộp một module) rồi chốt «giữ thiết kế như hiện tại»: R34 (> 5 bảng ⇒ lỗi) · R35 (> 25 endpoint ⇒ lỗi) · R74 (tên controller duy nhất). **Số liệu (lệnh thật):** `dotnet test` toàn App.Tests.PMS (`-c Release`, qua `tab-lock`) **604/604** (ca mới: Zone 13 · RoomType 16 · ServiceType 26); FE `tsc` + `ngc` exit 0 · node test **80/80** (Zone 6 · RoomType 10 · ServiceType 12) · i18n vi = en (45 · 54 · 51 khoá lá) · `fe-layout-lint` 0 lỗi (9 tệp mỗi module) · `r88-child-volume` PASS · `entity-reuse-check` 3 module: mọi bảng ĐỦ, 0 trùng · review độc lập (đọc mã thật): BE 2 vòng — Zone vòng 1 có 2 major (helper §13) và ServiceType vòng 1 có 1 major (test) đã sửa, vòng 2 PASS-WITH-WARN; RoomType 0 major; FE — ServiceType vòng 1 có 1 major (Gắn phòng bị ép) đã sửa, vòng 2 PASS-WITH-WARN; Zone / RoomType 0 blocker, 0 major (các sửa nhỏ sau review do điều phối tự chạy lại tsc / ngc / test). **Bảng:** Zone sở hữu `Zone` + chi-doc `Floor` · `Room` (model + EF + repository — #9 Floor và #11 Room DÙNG NGUYÊN, KHÔNG sinh lại, B2); RoomType + chi-doc `Room` · `ReservationRoom` · `RoomMoveHistory` · `TicketPriceForDay` · `TicketPriceForHour` · `TicketPriceEALCheckIn` · `NightAuditAvailability`; ServiceType + chi-doc `Service` (đã có). **Lệch / phát sinh so với kế hoạch:** (1) enum của ServiceType đặt `EServiceTypeNature` / `EServiceTypePaymentKind` (R5 bắt đầu bằng tên entity; `enums.md` ghi `EServiceNature` / `EPaymentKind`) — dev đã cho lõi khai `shared: true` (2026-11-22) nhưng module giữ tên R5 cho tới khi module Transaction (MOD-08) dùng chung; (2) thêm HÀM ĐỌC vào repository chi-doc: `IRoomRepository.CountByZoneAsync` / `CountByRoomTypeAsync` (tạo ở chuỗi Zone; hàm thứ hai thêm ở chuỗi RoomType) và `IServiceRepository.CountByServiceTypeAsync` (tệp đã có — chỉ THÊM, không đổi thành viên khác; viết lại bằng `ScopedQueryAsync` khi #15 Service thành `IHotelScoped`); (3) nhật ký thao tác hàng loạt = MỘT dòng tổng kết (lệch A-67 «mỗi dòng một nhật ký») — chờ dev xác nhận; (4) hộp M6 «Ngừng sử dụng hàng loạt» đếm cả dòng sẽ bị chặn và ghi «sẽ bị chặn» (thống nhất ba module). **Khoảng trống khung đã xử lý (lõi Platform 2.33.0, CHƯA commit):** `ct-info` dịch nhãn mặc định · `titleParams` cho `count-confirm` · `ct-select` / công tắc tự hiện lỗi `server` · token `INLINE_FORBIDDEN_CODES` · `ExcelImportService` nhận ô số của enum nền `byte` · `ListStandard` / `ChangeLogText` · R5 `shared: true` · nhãn agent `#N - UI` · khoảng dọc chuẩn `--g-space-6` (24px); còn mở ở `_pending`: `ServiceType_slc-thieu-visiblewhen…` (recipe B25 xong, khoá SLS hoãn). **Việc tay của dev:** chạy `scripts/sql/2026-11-22_sso-066_zone.sql` · `sso-067_room-type.sql` · `sso-068_service-type.sql` lên HMS.SSO (`@DryRun = 1` rồi `0`), cấp quyền cho vai trò QUAN_TRI, dựng lại + khởi động lại API PMS, đăng nhập lại. |
| D-23 | 2026-11-22 | **Ba danh mục #4 AdvancedNote · #9 Floor · #14 Warehouse sinh đủ BE + FE** bằng chuỗi agent `pt-agent-*` (mỗi module một chuỗi, chạy song song, mọi agent Sonnet; spec → BE → gate → review BE → sửa → FE → review FE → sửa → 4c → 5). **Dev chốt:** «Đồng ý và ko có xuất nhập excel» — KHÔNG Xuất / Nhập Excel cho cả ba (AdvancedNote đảo UI-01-05-2 đã chốt có Excel 2026-11-21; Floor / Warehouse khớp UI-02-03-4 / UI-02-16-5), VẪN có ô chọn dòng + hàng loạt (Đặt Sử dụng / Ngừng sử dụng / Xoá); MÀN RIÊNG route `advanced-note` / `floor` / `warehouse` (Floor và Warehouse trong menu «Cấu hình khách sạn»; hộp nhúng tab của hộp khách sạn làm ở phần 2 của #7); cột Trạng thái là icon (`cell: status`, `preset: active`, `find: bool`). **Số liệu (lệnh thật):** `dotnet test` toàn App.Tests.PMS (`-c Release`, qua `tab-lock`) **664/664** (ca mới: AdvancedNote 16 · Floor 17 · Warehouse 26); FE `tsc` + `ngc` exit 0 · node test **176/176** (AdvancedNote 37 · Floor 32 · Warehouse 27) · i18n vi = en (40 · 54 · 50 khoá lá) · `fe-layout-lint` 0 lỗi (10 · 9 · 9 tệp) · `r88-child-volume` PASS · `r83` PASS (LS5 tắt Xuất / Nhập có lý do «dev chốt 2026-11-22») · `screens-check` PASS · `entity-reuse-check`: mọi bảng ĐỦ, 0 trùng (AdvancedNote 2 · Floor 3 · Warehouse 6) · endpoint = số action có `[AuthorizePermission]` (11 · 14 · 11). **Review độc lập (đọc mã thật):** AdvancedNote — BE vòng 1 FIX REQUIRED (1 major §13: tự viết 4 hàm đã có ở lõi — lỗi của lời giao việc điều phối, đã sửa dùng `ListStandard` + `ChangeLogText`), FE vòng 1 BLOCK (1 blocker: hàng lọc của lõi dựng khoá `<cột>_find` nên ô lọc Loại không bao giờ hiện «Chưa phân loại»; 1 major: test chỉ grep chuỗi nên mù) đã sửa, vòng 2 PASS-WITH-WARN; Floor — BE 0 blocker / 0 major (8 minor), FE PASS-WITH-WARN (8 minor, 5 đã sửa); Warehouse — BE 0 / 0 (7 minor), FE PASS-WITH-WARN (6 minor + 2 khung, F2–F6 đã sửa). **Bảng:** AdvancedNote + chi-doc `RoomAdvancedNote` (model + EF + repository, chỉ để đếm tham chiếu DC-12; MOD-02 dùng nguyên); Floor DÙNG model / EF / repository có sẵn từ chuỗi Zone (chỉ THÊM hàm đọc `IRoomRepository.CountByFloorAsync`); Warehouse + chi-doc `StockCount` · `StockMovement` · `StockTransfer` · `TransactionItem` (model + EF + repository, bảng do MOD-08 / MOD-12 tạo) + hàm đọc `IServiceRepository.CountByWarehouseAsync` + `IWarehouseRepository.CountByIsActiveAsync`. **Lệch / phát sinh so với bản dev đã OK:** (1) Floor — `ZoneId` BẤT BIẾN sau khi tạo (R-02-03-2); prompt chuẩn bị (lỗi của điều phối) từng ghi «cho đổi»; còn `chờ coder chốt` (decisions Floor #1); (2) Floor — ô lọc Khu vực chọn MỘT (prompt viết chọn nhiều; khung chưa có lọc chọn nhiều theo API cho khoá ngoại theo khách sạn); (3) Floor — lối «Ngừng sử dụng các phòng của tầng» hoãn cùng #11 Room; (4) Warehouse — hộp M6 không hiện khi chỉ có Kho chính 0 tham chiếu (helper lõi lọc dòng đếm 0; máy chủ vẫn chặn); (5) AdvancedNote — «Lưu và thêm mới» = nút chuẩn của footer lõi (decisions #8 còn `chờ coder chốt`: giữ / không giữ Loại + Trạng thái giữa các lần); (6) nhãn nút hộp M4 chưa thống nhất giữa 4 module (Zone / ServiceType «Xác nhận / Từ chối» ↔ Floor / RoomType «Ngừng sử dụng / Huỷ») — chờ dev chọn một. **Khoảng trống khung (đã ghi `_pending`):** xem mục «ĐIỂM KẸT» của báo cáo lượt này. **Việc tay của dev:** chạy `scripts/sql/2026-11-22_sso-069_advanced-note.sql` · `sso-070_floor.sql` · `sso-071_warehouse.sql` lên HMS.SSO (`@DryRun = 1` rồi `0`; cùng với sso-066 / 067 / 068 nếu chưa chạy), cấp quyền cho vai trò QUAN_TRI (Kho: QUAN_LY_KHO), dựng lại + khởi động lại API PMS, đăng nhập lại; tạo bảng vật lý `dbo.AdvancedNote` · `dbo.RoomAdvancedNote` · `dbo.StockCount` · `dbo.StockMovement` · `dbo.StockTransfer` · `dbo.TransactionItem` theo DDL ở `sql-table/` khi cần dùng Xoá / Ngừng sử dụng; xem bằng mắt các màn mới (CHƯA ai xem trình duyệt). |
| D-24 | 2026-11-22 | **Module #15 Service sinh đủ BE + FE — LƯỢT THỬ THẬT ĐẦU TIÊN của bộ 4 agent (chuẩn 1.1.0)**: `pt-dev` (spec + BE một lượt; FE một lượt riêng, module lớn) → gate máy do điều phối tự chạy → `pt-rev` (BE + FE MỘT lượt) → sửa vòng hai qua `SendMessage` tới đúng `pt-dev` → `pt-rev` đọc lại phần sửa → 4c → 5. **Dev chốt (phỏng vấn + trả lời):** màn Dịch vụ MÀN RIÊNG route `service` (một lưới, lọc Loại dịch vụ ở tiêu đề cột); «Gán dịch vụ cấu hình» MÀN RIÊNG route `hotel-service-binding` có ô lọc Khách sạn + hộp Gán chọn sẵn / khoá (giữ H1; Q-75 mở: «một đơn vị quản lý nhiều khách sạn» — đụng A-83 + `UX_Hotel_DepartmentMappingId`); Xuất + Nhập Excel CÓ; chọn dòng + hàng loạt CÓ, thêm Đổi thuế suất / Đổi phí dịch vụ hàng loạt (nhập MỘT giá trị, quyền riêng `ChangePricing`); thuế suất + phí nhập TỰ DO 0–100 kèm chọn từ danh mục lấy GIÁ TRỊ (A-87 nới D92 cho riêng Service — sửa `sql-table/Service.sql` + F-02-10 / 12 / 13 / 15; dev chấp nhận hệ quả hoá đơn điện tử lấy nguyên, sửa tay được — A-89); bỏ nút «Mức thuế phí» / «Chọn mức»; hộp M2 phức tạp ⇒ HOÃN UI/UX (`ui-debt.md`). **Số liệu (lệnh thật, điều phối tự chạy):** `dotnet test` toàn App.Tests.PMS (`-c Release`, `tab-lock`) **749/749** (Service 85 ca đếm bằng `--filter "FullyQualifiedName~Modules.Service."` CÓ dấu chấm; điều phối từng báo nhầm «100 ca / thiếu 26» vì filter chuỗi con kéo cả ServiceType); endpoint Service 22 + HotelServiceBinding 5, mỗi action một `[AuthorizePermission]`; FE `tsc` + `ngc` exit 0 · node test **249/249** (Service 50 · Gán 23 ca của module) · `fe-layout-lint` 22 tệp PASS · `check-i18n` ✓ · i18n vi = en (128 · 57 khoá lá); `screens-check` / r83 / r88 / r84 PASS ×2; `entity-reuse-check` 11 bảng đủ, 0 trùng; `verify.ps1` (LocalDB) KHỚP 86 bảng sau khi sửa DDL. **Review độc lập (đọc mã thật):** vòng 1 BE BLOCK (1 blocker R47.K thiếu `IExportRowsEnricher` ⇒ «Xuất đã chọn» ra cột tra cứu TRỐNG; 2 major: khoá idempotency lõi không băm `Value`, MeasureUnit đếm `Service.UnitId` chỉ trong khách sạn hiện tại; 11 minor) · FE PASS-WITH-WARN; sau sửa: BE PASS-WITH-WARN (0 blocker, 0 major, chờ dev xác nhận 1 dòng sửa hạ tầng H1) · FE PASS-WITH-WARN. **Chi phí (số của công cụ Agent; chưa gồm token của điều phối):** `pt-dev` spec + BE 790.873 token (730.667 + 60.206 vòng sửa) · 236 + 29 lượt · 44 + 10 phút; `pt-dev` FE 734.561 (687.803 + 46.758) · 200 + 21 lượt · 33 + 5 phút; `pt-rev` 465.253 (413.283 + 51.970) · 111 + 24 lượt · 12 + 3 phút ⇒ **≈ 1,99 triệu token cho MỘT module lớn (27 endpoint, 2 bảng sở hữu — `Service` đã có sẵn dạng chỉ-đọc nay chuyển theo khách sạn, `HotelServiceBinding` mới — và 4 bảng chi-doc mới ProductsService · TimeSystem · Transaction · PartnerReceipt)** — lượt trước mỗi module nhỏ (11–14 endpoint) tốn ≈ 1,7–1,95 triệu CHỈ tới hết review FE chưa kể review lại; không so thẳng được vì khác cỡ, nhưng chi phí MỖI endpoint thấp hơn rõ. **Lệch / phát sinh:** (1) tách `HotelServiceBinding` thành module riêng (thư mục spec + controller + quyền riêng) — R35 (> 25 endpoint là lỗi) + khung buộc MỘT controller một menu; (2) `Service` chuyển `IHotelScoped` ⇒ sửa MỘT dòng hạ tầng H1 `HotelScopedDbContext.cs:287` (entity khoá tổ hợp làm lộ lỗi che lỗi gốc) — chờ dev xác nhận; (3) nợ S1 MeasureUnit — đơn vị tính (dùng chung) phải đếm tham chiếu `Service.UnitId` XUYÊN khách sạn (A-84 mục 6b); chưa làm, cần trước khi bảng `Service` có dữ liệu; (4) nhật ký hàng loạt đổi thuế / phí một dòng tổng kết (lệch A-67). **Khoảng trống khung (đã ghi `_pending`):** preset hàng loạt «nhập MỘT giá trị» · khoá idempotency lõi · `ct-select-for-api` thiếu `disabled` · cột ẩn mặc định ở `screens.yaml`. **Việc tay của dev:** chạy `scripts/sql/2026-11-22_sso-072_service.sql` (DryRun rồi thật) + cấp quyền; tạo 6 bảng vật lý `dbo.Service` · `dbo.HotelServiceBinding` · `dbo.ProductsService` · `dbo.TimeSystem` · `dbo.Transaction` · `dbo.PartnerReceipt` theo DDL (**`CK_Service_TaxRate` đã 0–100**); dựng lại + khởi động lại API PMS; xem bằng mắt các màn mới. |
| D-25 | 2026-11-23 | **Module #11 Room sinh đủ BE + FE — LƯỢT THỬ THỨ HAI của bộ 4 agent (chuẩn 1.1.0) + bộ tra cứu rẻ** (`fe-platform-api` · `be-core-api` · `module-outline` · `feature-section` · `agent-cost`): `pt-dev` spec + BE → gate máy do điều phối chạy lại → `pt-dev` FE (agent MỚI, không đọc prep-prompt / PRD vì mọi DEV CHỐT đã chép vào `decisions.md`) → `pt-rev` BE + FE MỘT lượt → sửa vòng hai qua `SendMessage` → `pt-rev` đọc lại → 4c → 5. **Dev chốt (phỏng vấn «chốt hết theo đề xuất» — A-90):** TÁCH BA controller trong MỘT lượt (`Room` 22 endpoint · `RoomConnection` 4 · `RoomAdvancedNote` 4; FE MỘT màn `room`, hai khối con trong hộp Sửa); khung lô DC-13 CHƯA có mã ⇒ BA thao tác hàng loạt (Đổi loại phòng · Gán ghi chú · Ngừng sử dụng) dùng hàng loạt CHUẨN lõi, HOÃN R-02-05-31…37 / 41 / 42 và không tạo model BatchOperation / BatchOperationItem / CommandRequest; khoá phòng hàng loạt DỜI sang #12 RoomBlock; `IRoomChangeGate` mặc định «chưa có bên đăng ký ⇒ cho qua» (lệch chữ R-02-05-10 có chủ đích); Nhập từ file = hộp Nhập Excel CHUẨN lõi (mã trùng = lỗi dòng, dòng đúng vẫn tạo — hệ quả ghi A-90 mục 10); KHÔNG xoá / bật lại hàng loạt (R-02-05-43); EV-31 qua `IEventPublisher`; hộp M2 / M3 HOÃN UI/UX (`ui-debt.md`). **Số liệu (lệnh thật, điều phối tự chạy):** `dotnet test` toàn App.Tests.PMS (`-c Release`, `tab-lock`) **790/790** (Room 34 · RoomConnection 4 · RoomAdvancedNote 3, đếm `grep -c "\[Fact\]"` theo thư mục); endpoint 22 + 4 + 4 = 30 (`grep -c "\[Http"`), mỗi action đúng MỘT `[AuthorizePermission]`; FE `tsc` + `ngc` exit 0 · node test **48/48** (Room util 24 · wiring 24) · `fe-layout-lint` 25 tệp PASS · `check-i18n` exit 0 · (agent báo, điều phối CHƯA chạy lại: i18n vi = en = 177 khoá lá; `check:all` 17/19, hai đỏ baseline RD-90 ngoài module: `check-platform-sync` PS-05, `check-unit`); `screens-check` / r83 / r88 / r84 PASS ×3; `entity-reuse-check` 16 đủ · 3 chưa có CỐ Ý (bảng lô DC-13) · 0 trùng. **Review độc lập:** vòng 1 BE PASS-WITH-WARN (0 blocker, 4 major: DC-12 chỉ có ca cho 2/7 bảng, nhánh «một phòng lỗi ghi KHÔNG hoàn lại phòng khác» của Tạo theo dải không có ca, cô lập hai bảng nối thiếu ca, ghi quyết định Nhập Excel; 8 minor) · FE PASS-WITH-WARN; sau sửa: BE PASS-WITH-WARN (4 major đã đóng; test mới LỘ LỖI THẬT — bản cũ `DetachFailedRoom` gọi `Delete` gắn lại thực thể Added đã bị lõi gỡ ⇒ phòng KẾ TIẾP ghi lỗi trên đường vỡ ràng buộc; đã sửa) · FE PASS-WITH-WARN. **Chi phí (số của công cụ Agent; chưa gồm token điều phối):** `pt-dev` spec + BE 835.315 token (762.282 + 73.033 vòng sửa) · 291 lệnh · 59 phút; `pt-dev` FE 570.947 · 192 lệnh · 31 phút; `pt-rev` 472.429 (428.010 + 44.419 đọc lại) · 142 lệnh · 15 phút ⇒ **≈ 1,88 triệu token cho MỘT module lớn (30 endpoint, 41 ca test BE, 3 controller)** so Service 1,99 triệu (27 endpoint, 85 ca) ⇒ −5,6% tổng, ≈ 62,6K / endpoint so 73,7K (−15%); đo byte bằng `agent-cost.mjs` (khử trùng): FE −24% (1025 → 776 KB; đọc mã `platform` −62 KB nhờ `fe-platform-api.md`), BE −1%, review 0%, số lượt 498 → 506 ⇒ bộ tra cứu rẻ chỉ có tác dụng rõ ở pha FE; BE / review cần trần grep + gộp lệnh (kế hoạch tối ưu giai đoạn 3). **Lệch / phát sinh:** (1) tách `RoomConnection` + `RoomAdvancedNote` thành module riêng (R35 + quyền theo tác nhân); (2) `IRoomChangeGate` mặc định cho qua (A-90 mục 4) — MOD-06 #28 cài bản thật; (3) Nhập Excel chuẩn khác chữ SRS (mã trùng = lỗi dòng, không chặn cả tệp); (4) cổng hàng loạt chạy MỘT lần, không chạy lại trong giao dịch từng phòng (decisions #27, chờ dev); (5) lệnh Thêm nhận `Status` từ client, hộp Thêm có công tắc Trạng thái ⇒ tạo được phòng đã ngừng (decisions #29, chờ dev); (6) cỡ lô con dùng hằng 50, không đọc `Hotel.BatchChunkSize`. **Khoảng trống khung (đã ghi `_pending`):** khuôn script SSO đặt cứng `IsShow = 1` (controller con ẩn) · ô chọn phụ thuộc `select-api` (Tầng theo Khu vực) chưa có trong từ vựng · khối con nhỏ có nút ghi (R88 đòi `SearchPaged`, `readonly-table` chỉ xem) · Nhập Excel chuẩn không kiểm chéo cột trong dòng (giả thuyết) · `count-confirm.inDialog` không nhận dòng cảnh báo cổng (giả thuyết); `batch-preset` thêm lần gặp 2. **Việc tay của dev:** chạy `scripts/sql/2026-11-22_sso-073_room.sql` (DryRun rồi thật) + cấp quyền (Room: Index · Edit · Delete · Export; hai controller con ẩn nhưng cần quyền để khối con hiện); tạo bảng vật lý còn thiếu (`dbo.Room` · `dbo.RoomConnection` · `dbo.RoomAdvancedNote` · `dbo.ReservationRoomPrice` · `dbo.RoomBlock` · `dbo.StayDeclaration` — bảng nào chưa có); dựng lại + khởi động lại API PMS; xem bằng mắt màn `room`; chốt ba mục `chờ coder chốt` (#17 tiêu đề cột Excel, #27 cổng hàng loạt, #29 công tắc Trạng thái ở hộp Thêm). |
| D-26 | 2026-11-23 | **Module #12 RoomBlock sinh đủ BE + FE — LƯỢT THỨ BA của bộ 4 agent (chuẩn 1.1.0), lượt ĐẦU dùng `code-find` + `module-outline --budget` + luật gộp lệnh** (giai đoạn 3 tối ưu): `pt-dev` spec + BE → gate máy do điều phối chạy lại → `pt-dev` FE (agent MỚI, không đọc prep-prompt / PRD) → `pt-rev` BE + FE MỘT lượt → sửa vòng hai + vòng ba qua `SendMessage` → `pt-rev` đọc lại → 4c → 5. **Dev chốt (phỏng vấn «chốt hết theo đề xuất» — A-91):** MỘT controller `RoomBlock` 8 endpoint; khoá phòng HÀNG LOẠT dời từ #11 làm Ở ĐÂY (`BatchCreate` quyền riêng cho Quản trị viên; hàng loạt chuẩn lõi) + sửa THÊM màn Room (#11) để mở hộp khoá; chống gửi trùng `RequestId` + `CommandRequest` (DC-08); `IRoomChangeGate.CheckBlockAsync` (mặc định cho qua; hộp cảnh báo M5 dựng đủ, test bằng cổng giả); CÓ Xuất Excel, KHÔNG Nhập Excel; KHÔNG TX-11 / `ERR-BUSY` / `ERR-DAY` (chỉ mục duy nhất + giao dịch thường ⇒ `ERR-STATE`); ba cột tính ra là hàm thuần; EV-21 qua `IEventPublisher`; mọi màn đơn giản ⇒ không nợ UI/UX. **Số liệu (lệnh thật, điều phối tự chạy):** `dotnet test` toàn App.Tests.PMS (`-c Release`, `tab-lock`) **871/871** sau mỗi vòng (859 → 868 → 871; RoomBlock 81 ca đếm `FullyQualifiedName~Modules.RoomBlock.`); endpoint 8 (`grep -c "\[Http"`), mỗi action đúng MỘT `[AuthorizePermission]`; FE `tsc` + `ngc` exit 0 · node test RoomBlock **41/41** + Room **48/48** (màn Room còn nguyên sau sửa thêm) · `fe-layout-lint` 12 tệp PASS · `check-i18n` exit 0; `screens-check` / r83 / r88 / r84 PASS; `entity-reuse-check` 5 bảng = 5 đủ · 0 trùng; (agent báo, điều phối CHƯA chạy lại: i18n vi = en = 71 khoá lá; `check:all` 17/19, hai đỏ baseline RD-90). **Review độc lập:** vòng 1 BE **BLOCK** (1 blocker — khoá hàng loạt không nguyên tử: `PerRow` lưu rồi ghi nhật ký / phát EV-21 ngoài giao dịch, lõi `BatchActionExecutor` không bọc ở chế độ per-row; điều phối ĐÃ xác minh bằng đọc mã; 8 minor) · FE PASS-WITH-WARN; sau sửa: BE PASS-WITH-WARN (blocker đóng; 4 minor mới → hai việc nhỏ làm luôn ở vòng ba: Extend đọc lại trong giao dịch, `PublishAsync` cuối giao dịch) · FE PASS-WITH-WARN. **Chi phí (số của công cụ Agent; chưa gồm token điều phối):** `pt-dev` spec + BE 754.747 token (626.424 + 96.162 vòng hai + 32.161 vòng ba) · 273 lệnh · 61 phút; `pt-dev` FE 550.141 · 178 lệnh · 28 phút; `pt-rev` 457.070 (390.421 + 66.649 đọc lại) · 105 lệnh · 13 phút ⇒ **≈ 1,76 triệu token** so Room 1,88 triệu (−6,2%) — module nhỏ hơn nhiều (8 endpoint vs 30) nên KHÔNG so mỗi endpoint. Đo byte bằng `agent-cost.mjs` (`_plan/agent-cost/12-RoomBlock.json` vs `11-Room.json`): BE −13% (1078 → 933 KB), FE −8% (776 → 714 KB), review −5% (657 → 625 KB), cả ba −10%; SỐ LƯỢT 506 → 423 (−16%; review 135 → 70). Hành vi tìm kiếm: `code-find` 18 lần (BE) / 10 lần (FE) nhưng `grep` thô vẫn 74 / 56 lệnh; lượt có ≥ 2 lệnh song song 41/202 (BE) so 31/220 (Room BE) ⇒ giai đoạn 3 mới được tuân thủ MỘT PHẦN, khó tách hiệu quả khỏi chuyện module nhỏ hơn. **Lệch / phát sinh:** (1) `IRoomChangeGate` thêm `CheckBlockAsync` (mặc định cho qua, lệch chữ R-02-06-14 có chủ đích); (2) sửa THÊM FE màn Room #11 (`room.component.ts` + i18n + bỏ một khẳng định cũ trong `room-wiring.test.mjs`) ⇒ Room có drift; (3) action tạo khoá tên `CreateRoomBlock` + `permission: Create` (bảng R67 ép `Create` ⇒ `Edit`); (4) endpoint `GetSystemDate` ngoài prep-prompt; (5) bỏ chữ phụ «bắt đầu dd/MM/yyyy» ở khoá chưa bắt đầu (decisions #27, chờ dev); (6) cột Trạng thái là chữ Việt nguyên văn (PILL-01, `_pending`). **Khoảng trống khung (đã ghi `_pending`):** `list-in-dialog` chưa có hàng chip · nhãn pill theo dòng không dịch được · `ct-date` thiếu `messageKey` · review R53.E mâu thuẫn chức năng (khuôn script SSO `IsShow` đã có từ #11, seen 2 khi áp ở sso-074). **Việc tay của dev:** chạy `scripts/sql/2026-11-23_sso-074_room-block.sql` (DryRun rồi thật) + cấp quyền (`Create` / `Extend` / `Close` / `Index` / `Export` → Quản lý khách sạn; `BatchCreate` → Quản trị viên); tạo `dbo.CommandRequest` + chỉ mục `UX_RoomBlock_RoomId_Type_Open` (bảng `dbo.RoomBlock` nếu chưa có); xuất lại baseline EF↔DDL (`EfModelVsDatabaseSchemaTests`); tạo `export.xlsx` nếu muốn mẫu; dựng lại + khởi động lại API PMS; xem bằng mắt hộp khoá phòng; chốt ba mục `chờ coder chốt` (#15 · #27 · #29). |
| D-27 | 2026-11-23 | **Module #17 TaxAndServiceCharge sinh đủ BE + FE — một trong BA module chạy SONG SONG trong một tab (`/gen-module 17 18 25`, LƯỢT THỨ TƯ của bộ 4 agent chuẩn 1.1.0)**: `pt-dev` spec + BE + FE MỘT lượt (module nhỏ, một agent) → gate máy do điều phối chạy lại → `pt-rev` BE + FE → sửa qua `SendMessage` tới đúng `pt-dev` → `pt-rev` đọc lại → 4c → 5. **Dev chốt (phỏng vấn «hốt hết theo đề xuất» — A-92):** màn RIÊNG route `tax-and-service-charge`; thuế chỉ {0, 5, 8, 10}, phí dịch vụ 0-100 (tối đa 2 chữ số thập phân); bộ list chuẩn đầy đủ (Xuất + Nhập Excel, ô chọn dòng, hàng loạt); mức MẶC ĐỊNH của khách sạn bị khoá sửa / xoá / ngừng ở BE và FE; UNIQUE theo CẶP (Loại, Mức). **Số liệu (lệnh thật, điều phối tự chạy lại):** `dotnet test` toàn App.Tests.PMS (`-c Release`, `tab-lock`) **1133/1133** (Skipped 0), riêng module 109 ca (`FullyQualifiedName~Modules.TaxAndServiceCharge.`); endpoint 12 (`grep -c "\[Http"` = `grep -c AuthorizePermission`); FE `tsc` + `ngc` exit 0 · node test **29/29** · i18n 36 khoá lá vi = en · `screens-check` / r83 / r88 / r84 PASS; `entity-reuse-check --specs` 0 lỗi; `check:all` 2/19 đỏ, cả hai là baseline RD-90. **Review độc lập:** vòng 1 BE + FE PASS-WITH-WARN (0 blocker, 0 major, 7 minor) → sửa 5 điểm → đọc lại: đóng 5, thêm 3 minor, trong đó MỘT điểm đáng kể — ô SỐ nhỏ hơn 1 định dạng 3 chữ số thập phân trên máy chủ dấu-phẩy-thập-phân (vd 0,1 hiện «0,100» ⇒ đọc 100) sẽ GHI SAI LẶNG LẼ ⇒ đã chặn ở cột Mức; điều phối còn bắt một regex bị MẤT dấu gạch chéo ngược khi agent ghi tệp (vô hại nhờ Trim, đã sửa). **Chi phí (số của công cụ Agent, chưa gồm token điều phối):** `pt-dev` 852.329 + `pt-rev` 378.580 = **≈ 1,23 triệu token**. **Lệch / phát sinh:** (1) không hộp B24 / M6 vì số tham chiếu luôn 0 (dev đã chốt); (2) nhật ký hàng loạt MỘT dòng tổng kết do khung lô (decisions #8 — chờ coder chốt); (3) hộp Sửa khoá cả ba ô và ẩn Lưu khi mức mặc định đang Ngừng sử dụng, dù BE cho bật lại (decisions #24 — chờ coder chốt); (4) Nhập Excel đọc CHỮ hiển thị của ô nên ô có «%» và dạng 3 chữ số thập phân bị TỪ CHỐI (giới hạn của khung — `_pending`); (5) `NormalizeNumber` của lõi chép bản sao + test khoá giống lõi vì PMS không tham chiếu Platform; (6) sửa THÊM module cũ (chỉ THÊM): `ETaxServiceChargeType` CategoryEnum + Display, entity SearchDefaultSort, repository `CountByStatusAsync`. **Việc dev làm tay:** chạy `sso-075` (DryRun rồi thật) + cấp quyền TaxAndServiceCharge/*; bảng `TaxAndServiceCharge` ở CSDL PMS thật; xem giao diện bằng mắt. Mở khoá: không (phụ thuộc rỗng). |
| D-28 | 2026-11-23 | **Module #18 PartnerGroup sinh đủ BE + FE — module thứ hai trong lượt song song `/gen-module 17 18 25`** (chuỗi như D-27; `pt-rev` đọc lại KHÔNG cần vòng hai vì phần sửa chỉ là chú thích, test và chữ spec — điều phối đọc diff). **Dev chốt (A-93):** danh mục Nhóm đối tác THEO khách sạn; ô lọc «Khách sạn» là ĐỌC CHÉO tường minh, chỉ đọc; lệnh GHI tới khách sạn khác ⇒ 403 (hàng loạt ⇒ NOT_FOUND từng dòng, decisions #4); bộ list chuẩn đầy đủ; Ngừng sử dụng KHÔNG cảnh báo đếm tham chiếu (Xoá có đếm 5 bảng: Partner · Reservation · TicketPriceForDay · TicketPriceForHour · TicketPriceEALCheckIn). **Số liệu (lệnh thật):** `dotnet test` toàn bộ **1133/1133**, riêng module 33 ca; endpoint 15 (`grep -c "\[Http"` = `grep -c AuthorizePermission`); FE `tsc` + `ngc` exit 0 · node test **17/17** · i18n 40 khoá lá vi = en · `screens-check` / r83 / r88 / r84 PASS · `entity-reuse-check --specs` 0 lỗi. **Review độc lập:** BE + FE PASS-WITH-WARN (0 blocker, 0 major, 5 minor); phạm vi khách sạn (điểm rủi ro số 1) ĐẠT — không tìm thấy đường GHI nào chạm khách sạn khác. **Chi phí:** `pt-dev` 758.762 + `pt-rev` 303.848 = **≈ 1,06 triệu token**. **Lệch / phát sinh:** (1) prompt nói «ô chọn nạp categoryData» nhưng A-84 mục 4 cấm cache danh mục cho thực thể theo khách sạn ⇒ nạp qua API có phạm vi; (2) nhật ký hàng loạt MỘT dòng tổng kết (decisions #13); (3) cột «Khách sạn» làm ô lọc vì khung CHƯA có «ô lọc phạm vi» + «chế độ chỉ đọc» (`_pending`); (4) `HotelId (int?)` CHỈ để đối chiếu trong lệnh Thêm / Sửa (khuôn A-88, Mapster Ignore, không ghi vào entity); (5) câu báo trùng giữ câu của lõi, không phải «Mã đã tồn tại» của SRS (`DuplicateValidator` không nhận câu riêng — `_pending`); (6) nút «Lịch sử» ở dòng khách sạn khác vẫn bấm được và API nhật ký lõi KHÔNG lọc theo khách sạn (đọc mã, decisions #17 — CẦN dev quyết); (7) 8 repository cũ được THÊM `CountByPartnerGroupAsync`. **Việc dev làm tay:** `sso-076` (nhóm menu MỚI «Khách hàng và đối tác») + cấp quyền; bảng `PartnerGroup` + `Partner` ở CSDL thật; xem giao diện bằng mắt. Mở khoá: #19 Partner, #21 / #22 / #23 TicketPrice* (còn cần #10 đã ✔). |
| D-29 | 2026-11-23 | **Module #25 ShiftDefinition sinh đủ BE + FE — module thứ ba trong lượt song song `/gen-module 17 18 25`** (chuỗi như D-27; `pt-rev` đọc lại sau sửa: major ĐÓNG). **Dev chốt (A-94):** danh mục Ca làm việc theo khách sạn; giờ `HH:mm` (nhận CHUỖI, ca qua nửa đêm khi giờ kết thúc nhỏ hơn giờ bắt đầu); Xuất + Nhập Excel, không chọn dòng / hàng loạt / xoá; lớp DÙNG CHUNG MỚI `CommandRequestGuard` (chống gửi trùng `RequestId` + `ExpectedUpdatedDate` + `ConfirmUsed`). **Số liệu (lệnh thật):** `dotnet test` toàn bộ **1133/1133**, riêng module 120 ca; endpoint 11 (`grep -c "\[Http"` = `grep -c AuthorizePermission`); FE `tsc` + `ngc` exit 0 · node test **24/24** · i18n 47 khoá lá vi = en · `screens-check` / r83 / r88 / r84 PASS · `entity-reuse-check --specs` 0 lỗi. **Review độc lập:** vòng 1 BE PASS-WITH-WARN với **1 major THẬT** (điều phối đã xác minh bằng đọc mã): hai yêu cầu CÙNG `RequestId` đồng thời ở Sửa / Ngừng dùng / Dùng lại trả ERR-STATE «ca đã bị đổi» dù lần đầu ĐÃ thành công; sửa ở `CommandRequestGuard.RejectStateAsync` (tra lại và phát lại kết quả đã lưu) + 13 ca test mới + đột biến chứng minh đỏ khi bỏ sửa ⇒ `pt-rev` đọc lại: đóng, thêm 2 minor nhẹ. **Chi phí:** `pt-dev` 919.625 + `pt-rev` 366.473 = **≈ 1,29 triệu token**. **Lệch / phát sinh:** (1) `RoomBlock` #12 KHÔNG đổi (chưa chuyển sang `CommandRequestGuard`; việc `/vibe` sau); (2) tên action `CreateShiftDefinition` / `DeactivateShiftDefinition` / `ReactivateShiftDefinition` + `permission:` tường minh; Import / ImportTemplate dùng quyền Edit; (3) ô giờ khai `control: text` vì SLS chưa có `time` (FE dùng `ct-field type="time"`), cột giờ đặt tên `startTimeText` / `endTimeText` để qua UI-07 (khung — `_pending`); (4) câu ERR-STATE «Ca này đã ngừng dùng.» / «Ca này đang dùng.» do AI đề xuất (decisions #17); (5) `CommandRequest` chưa có chính sách giữ / dọn, RequestId chưa gắn loại lệnh (decisions #22 #23 — chờ coder chốt); (6) đọc `UsedCount` trong giao dịch RepeatableRead có thể giữ khoá đọc dòng `Shift` — chưa đo trên SQL Server (backlog). **Việc dev làm tay:** `sso-077` + cấp quyền; bảng `ShiftDefinition` + `Shift` (và `CommandRequest` nếu chưa chạy baseline #12) ở CSDL thật; xem giao diện bằng mắt. Mở khoá: #26 Shift còn cần #24. |
| D-30 | 2026-11-26 | **Module #19 Partner sinh đủ BE + FE** (lượt `/gen-module 16 19 20 24` trong một tab): `pt-dev` spec + BE → gate điều phối → `pt-dev` FE → `pt-rev` → sửa hai vòng → rà 4c → 5. **Dev chốt:** CÓ Xuất + Nhập Excel + hàng loạt (đảo SRS «không xuất file»); hoãn tra cứu mã số thuế; xem khách sạn khác chỉ đọc; hàng loạt giữ một dòng nhật ký; KHACH_LE chỉ sửa câu nhắc. `_pending` 3. Còn: chạy `sso-079`, xem trình duyệt, 3 quyết định mặc định ở `decisions.md` module. | ✅ |
| D-31 | 2026-11-26 | **Module #24 NightAudit — ĐỢT 1 (chỉ F-11-01 Ngày hệ thống)**, cùng lượt. H3: `IEventPublisher` gọi handler đồng bộ trong giao dịch; mở đường ghi hẹp H1b cho `TimeSystem` (A-95), #12 / #15 đọc thẳng là ngoại lệ tạm (A-96). HOÃN F-11-02…06 tới khi các module đăng ký kiểm đã sinh ⇒ prompt giữ `chua-sinh`, **#26 Shift cần hỏi dev trước khi chạy**. Khách sạn tạo trước chưa có ngày hệ thống (không nạp bù). Còn: chạy `sso-080`, xem trình duyệt. | ✅ |
| D-32 | 2026-11-27 | **Module #20 Customer — ĐỢT 1 (F-03-03 + F-03-04)** (lượt `/gen-module 16 19 20 24`). Dev chốt: xuất quyền riêng, không số giấy tờ / ngày sinh; nhập trùng = lỗi dòng; không xoá hàng loạt; nhật ký đối tác tạo từ khách chỉ «đã đổi»; nút tạo đối tác đòi thêm Partner/Index. HOÃN F-03-05 / 07 / 08 ⇒ prompt giữ `chua-sinh`, **#28 / #37 / #45 cần hỏi dev trước khi chạy**. | ✅ |
| D-33 | 2026-11-27 | **Đổi sáu danh mục MOD-01 (#1–#6) sang THEO KHÁCH SẠN (A-97)**: sql-table → tệp chức năng → mã (mỗi module một chuỗi `/vibe`) → review → script `2026-11-27_mod01-danh-muc-theo-khach-san.sql` ĐÃ CHẠY trên HMS.OPER (gán 76 dòng cho khách sạn duy nhất, 45 phép kiểm = 0). Kèm sửa chỗ dùng ở #11, #15, #16, #20. Còn: khách sạn mới tự tạo danh mục mặc định (làm sau), tệp luồng chờ dev duyệt. | ✅ |
| D-34 | 2026-11-27 | **#16 Product CHƯA chốt**: spec + BE + FE đã sinh và sửa theo dev chốt (tìm dịch vụ phía máy chủ, chữ «phân hệ Kho»), nhưng review chặn do lỗi LÕI `ct-select-for-storage` (`track $index` làm mất / thêm nhầm mục chọn nhiều — `_pending` 2026-11-27). Chờ dev cho sửa lõi. | ⏸ |
| D-35 | 2026-11-27 | **Module #16 Product chốt** (gỡ D-34; dev «theo đề xuất»): sửa lõi `ct-select-for-storage` (khoá theo dõi chứa giá trị, dòng CHANGELOG lõi, test) rồi đóng. BE 17 action + FE + nhập / xuất Excel + `StockCountLine` (chỉ đọc); `sso-078` đã chạy, quyền cấp cho `QUAN_TRI` bằng `sso-082` (cùng Partner · NightAudit · Customer). Gate 2026-11-27: `dotnet test -c Release` 1303/0 · node FE PMS 588/0 · ngc 0 · review hai lớp PASS-WITH-WARN. Còn: nợ UI/UX hộp M2; cảnh báo review và khoảng trống lõi ở `backlog.md` + `_pending` 2026-11-27; chưa xem trên trình duyệt. | ✔ |
| D-36 | 2026-11-28 | **Module #21 TicketPriceForDay sinh đủ BE + FE** (lượt `/gen-module 21 22 23`, dev «chốt hết theo đề xuất», A-98): lưới giá loại phòng × ngày (`g-simple-table` cột sinh lúc chạy), Sao chép giá có xem trước, tra giá ngày nội bộ (VW-08), sự kiện giá đổi qua H3, không Excel. `sso-083` CHƯA chạy. Gate 2026-11-28: `dotnet test -c Release` toàn PMS 1522/0 · node FE PMS 693/0 · review hai lớp sau sửa PASS-WITH-WARN. Còn (chờ dev): ô tiền lõi đổi giá trị khi gõ dấu phẩy; nhật ký ghi từng dòng chậm; hai điểm nghiệp vụ ở `decisions.md` #9, #10; nợ UI/UX hộp Sao chép; chưa xem trên trình duyệt. | ✔ |
| D-37 | 2026-11-28 | **Module #22 TicketPriceForHour sinh đủ BE + FE** (lượt `/gen-module 21 22 23`, A-98): tiêu đề giá giờ (một bản bật mỗi loại phòng × nhóm), mốc giờ, tham số giá giờ, hàng loạt Ngừng + Xoá (R-04-02-46 / -47), tra giá giờ nội bộ (VW-08), không Excel. `sso-084` CHƯA chạy. Review FE chặn một lỗi (lệnh Sửa gửi công tắc theo dữ liệu cũ) — sửa cùng #23, đọc lại BE / FE PASS-WITH-WARN. Gate 2026-11-28: `dotnet test -c Release` toàn PMS 1525/0 · node FE PMS 700/0. Còn (chờ dev): dán «80,000» lưu thành 80; trần 15 dòng hộp giá bất thường; nợ UI/UX hộp tiêu đề; chưa xem trên trình duyệt. | ✔ |
| D-38 | 2026-11-28 | **Module #23 TicketPriceEarlyLate sinh đủ BE + FE** (lượt `/gen-module 21 22 23`, A-98): phụ phí đến sớm / về muộn (tiêu đề + mốc hai loại), hàng loạt Ngừng + Xoá (R-04-03-45 / -46), tra phụ phí nội bộ (VW-08), không Excel. Model `TicketPriceEALCheckInItem`, `TicketPriceHourSetting` tạo ở đây; hàm giá dùng chung `RatePriceRules`, `RatePriceChangeLog`, `features/shared/rate-price.util.ts`. `sso-085` CHƯA chạy. Review BE PASS, FE PASS-WITH-WARN. Gate như D-37. Còn (chờ dev): dán «80,000»; menu dòng không «Xoá»; hộp xoá của lõi; nợ UI/UX hộp tiêu đề; chưa xem trên trình duyệt. | ✔ |
| D-39 | 2026-11-28 | **Sau sinh #16 · #21–#23 (A-99)**: sửa lõi ô tiền (chế độ từ chối, PMS bật) và ghi nhật ký gộp; R-04-01-51, R-04-02-48, R-04-03-47; «Lưu tạm» không tính ô giá lỗi; tồn kho hàng hoá 2 chữ số lẻ; đổi loại dịch vụ không ghi đè ô thuế đang lỗi. `sso-083…086` đã chạy HMS.SSO (có sao lưu). Gate 2026-11-28: `dotnet test -c Release` 1535/0 · node FE PMS 720/0 · ngc 0 · `check:all` 2/19 đỏ nền · review lại PASS-WITH-WARN (8 lỗi nhỏ). | ✔ |
| D-40 | 2026-11-28 | **#36 DeclarationSetting (A-100)**: spec + BE 3 action + FE trang cấu hình hai thẻ, menu «Khai báo lưu trú» (sso-087); bảng `StayDeclarationSetting` mỗi khách sạn một hàng. Khác prompt: không bộ list chuẩn (chỉ Index · Edit), màn đứng riêng. Review 3 lượt, lượt cuối BE PASS / FE PASS-WITH-WARN. Gate 2026-11-28: `dotnet test -c Release` toàn PMS 1689/0 (trước lượt sửa FE cuối) · node module 30/0 · ngc 0 · `check:all` 2/19 đỏ nền. Chưa xem trên trình duyệt; nợ UI/UX M1. | ✔ |
| D-41 | 2026-11-28 | **#40 StockTransfer (A-100)**: spec + BE 8 endpoint + FE (danh sách, hộp Chuyển kho, hộp xem phiếu), menu «Kho hàng» (sso-088); khoá TX-28 `TimeSystem` rồi `Product`, EV-13 trong tiến trình. Khác prompt: không Export, màn đứng riêng, lối mở từ F-12-01 / F-12-02 làm sau. Review 2 lượt, lượt cuối PASS-WITH-WARN rồi sửa hẹp (không review lại). Gate 2026-11-28: `dotnet test -c Release` toàn PMS 1822/0 · node module 67/0 · ngc 0 · khoá kiểm trên SQL Server LocalDB 10/10. Chưa xem trên trình duyệt; nợ UI/UX M2. | ✔ |
| D-42 | 2026-11-28 | **#33 EInvoiceProvider (A-100)**: spec 2 thư mục + BE 14 endpoint (cấu hình nhà cung cấp, thiết lập, ánh xạ mức thuế) + FE 2 màn, menu «Hoá đơn điện tử» (sso-089); khoá nhà cung cấp mã hoá ở cột, không hiện lại (đổi D90; `2026-11-28_einvoice-ma-hoa-khoa-nha-cung-cap.sql` đã chạy HMS.OPER). Khác prompt: hai controller, không bộ list chuẩn; Kiểm tra kết nối đợt sau. Review 2 lượt, lượt cuối BE PASS-WITH-WARN / FE PASS. Gate 2026-11-28: `dotnet test -c Release` toàn PMS 1838/0 · node FE PMS 867/0 · ngc 0 · `check:all` 2/19 đỏ nền · SQL Server LocalDB 22/22 (19 ca #33, 3 ca #36). Chưa xem trên trình duyệt; nợ UI/UX M1, M2. | ✔ |
| D-43 | 2026-11-29 | **#42 NotificationTemplate (A-101)**: mẫu thông báo THEO KHÁCH SẠN, spec + BE 13 endpoint + FE danh sách, hộp thêm / sửa, xem trước, bật / tắt / xoá hàng loạt, menu «Thông báo» (sso-091 đã chạy), 17 mẫu mặc định đã nạp trên HMS.OPER; tạo model `NotificationRule` cho #43. Lệch đặc tả gốc: không mẫu chung, không nạp tự động cho khách sạn mới (làm sau). Còn: cấp quyền cho vai trò, xem trình duyệt, nợ UI/UX; #43 phải kiểm mẫu đang hoạt động trong giao dịch của nó. | ✔ |
| D-44 | 2026-11-29 | **#44 NotificationSetting (A-101)**: nhà cung cấp gửi tin dùng của LÕI (bỏ bảng `NotificationProviderConfig` khỏi đặc tả; bảng cũ trên HMS.OPER còn, rỗng); spec + BE 2 action + FE trang tham số gửi 9 ô theo khách sạn (sso-092 đã chạy). Còn: cấp quyền, xem trình duyệt, nợ UI/UX; #45 phải gửi qua `IMessageDispatcher` của lõi (mã mục đích chưa chốt). | ✔ |
| D-45 | 2026-11-29 | **#43 NotificationRule — ĐỢT 1 (A-102)**: quản lý quy tắc thông báo THEO KHÁCH SẠN, spec + BE 11 endpoint + FE danh sách, hộp thêm / sửa, Bật / Tắt / Xoá hàng loạt, menu «Thông báo» (sso-093 đã chạy), 17 quy tắc mặc định đã nạp trên HMS.OPER (11 bật, 6 tắt); tạo lớp dùng chung cho #42. HOÃN đợt 2 R-14-02-31…71 (xử lý sự kiện, người nhận, đồng ý, vùng đệm, gộp lô) chờ #28, #34 (đang tạm dừng, A-103), #45 và hộp sự kiện của lõi ⇒ prompt giữ `chua-sinh`, **#45 phải hỏi dev trước khi chạy**. Còn: xem trình duyệt, nợ UI/UX, thử tranh chấp #42 ↔ #43 trên SQL Server thật. | 🔄 |
| D-46 | 2026-11-30 | **#26 Shift — ĐỢT 1 (A-104, A-108)**: BE 18 endpoint + FE (danh sách ca, ca của tôi, mở / sửa tiền đầu ca, đóng ca, yêu cầu đóng / duyệt / từ chối, đóng cưỡng bức, báo cáo bàn giao, tham số kiểm soát), 5 model + repository, menu «Nghiệp vụ ▸ Thu ngân ▸ Ca làm việc» (sso-094 CHƯA chạy). Giữ «đếm mù»: chủ ca của ca chưa đóng không thấy số kỳ vọng. HOÃN F-10-07 (chờ #24 đợt 2 + hộp sự kiện lõi) ⇒ prompt giữ `chua-sinh`, #27 / #31 nối vào sau; số tiền mặt = 0 tới #31. Còn: backlog (token đồng thời SaveSetting, trần Drops / Payouts khi #27), khoá TX-14 chưa thử trên SQL Server thật, nợ UI/UX. | 🔄 |
| D-47 | 2026-11-30 | **#28 Reservation — ĐỢT 1 (A-104, A-109)**: BE 21 endpoint + FE (danh sách / tìm đơn, hộp đơn, tạo đơn, xếp phòng, Check-in, khách trong phòng, xuất Excel); Reservation chuyển IHotelScoped; menu «Nghiệp vụ ▸ Lễ tân ▸ Đặt phòng» (sso-095 CHƯA chạy). Đợt 2 = F-06-04, 06; đợt 3 (sau #31) = F-06-07, 08, 10, 14, 15; đợt 4 = F-06-11, 12, 13 ⇒ prompt giữ `chua-sinh`, module phụ thuộc (#29, #30, #31) hỏi dev trước khi chạy. Còn: ô giá theo đêm, bộ lọc phòng-đơn, cảnh báo đơn trùng; applock / khoá hàng chưa thử trên SQL Server thật; nợ UI/UX. | 🔄 |
| D-48 | 2026-11-30 | **Bộ danh mục + cấu hình chuẩn của khách sạn (A-106, A-107)**: script `seed-bo-chuan-khach-san.sql` (đã chạy HMS.OPER) và bên nhận EV-18 `HotelDefaultsHotelCreatedHandler` nạp ĐỒNG BỘ cho khách sạn MỚI (đường ghi hẹp H1b: 3 người gọi, 20 đích). Đổi R-03-02-23, R-14-01-25, R-14-02-23 (khách sạn mới tự có Khách lẻ + 17 mẫu + 17 quy tắc). Kèm: menu hai vùng Nghiệp vụ / Thiết lập (A-105, sso-096) và vùng Hệ thống (sso-097). Còn: chưa thử tạo khách sạn trên SQL Server thật; luật bố cục UL22 / UL24 của lõi 7.2 làm 26 màn cũ báo lỗi (nợ). | ✅ |
| D-49 | 2026-12-01 | **#31 Folio — ĐỢT 1 (A-110)**: BE 16 endpoint + FE (chọn đơn, màn Folio toàn màn, 10 hộp: chi tiết, thông tin khách, ghi dịch vụ / bán sản phẩm, điều chỉnh một phần, đền bù, giảm giá, thanh toán / cọc / hoàn tiền / công nợ, huỷ, cấu hình số trang); 2 model mới (FolioPageInfo, FolioSetting; Transaction và TransactionItem dùng lại từ #26); ghi sổ gắn đúng ca mở của người ghi nên số tiền mặt của #26 có dữ liệu thật (test hợp đồng ca); menu «Nghiệp vụ ▸ Thu ngân ▸ Folio» (sso-098 ĐÃ chạy, chưa cấp quyền). Test hành vi 55 ca + 51 đột biến BE, 29 đột biến FE. HOÃN đợt 2 (F-08-05, 07, 09 + M11, M12, M14) và đợt 3 (F-08-06, 08 + M7) ⇒ prompt giữ `chua-sinh`, #32 / #34 / #37 / #38 / #41 và Check-out của #28 đợt 3 hỏi dev trước khi chạy; không trừ kho khi bán sản phẩm (chờ #38), không phát EV-05 / EV-26. Còn: backlog (nhóm tổng bill trong bộ nhớ, MaxPage không khoá, số còn lại theo sản phẩm, đền bù FE / BE lệch hiển thị, màn chọn đơn cần quyền Reservation/Index, RowVersion R49), khoá hàng TX-05 / TX-07 chưa thử trên SQL Server thật, chưa xem trình duyệt, nợ UI/UX. | 🔄 |
| D-50 | 2026-12-01 | **#31 Folio — ĐỢT 2 (A-111)**: BE thêm 7 endpoint (23 tổng) — chuyển trang / chuyển Folio, thanh toán thay khách bỏ đi, thanh toán các bill còn số dư, huỷ và ghi lại, phiếu thanh toán (xem + ghi nhận lần in), điều kiện trả phòng; dịch vụ trong tiến trình `IFolioBalanceView` (VW-06, VW-22, DC-16) và `IFolioCheckoutGate` (GATE-03 / 04) cho Check-out của #28 đợt 3 (chưa nối); dọn nợ đợt 1 (số còn lại theo sản phẩm, số bill có thông tin khách, mã giao dịch vướng GATE-07). FE: 6 hộp / khối mới + nút «Mở Folio» ở hộp đơn Đặt phòng (điểm nối duy nhất vào #28). sso-099 ĐÃ chạy (18 hành động Folio, đã cấp QUAN_TRI). Test BE Folio 163 ca, FE 109 ca; ≈ 62 đột biến BE và 59 đột biến FE đều đỏ. Review: 0 blocker, 3 major đã xử lý (Huỷ-và-ghi-lại mất chiết khấu cũ ⇒ BE fail-closed + trả giá trị cũ; phiếu lộ thông tin khách khi thiếu Index ⇒ nút in cần cả ReceiptView và Index; in phiếu in cả khung ⇒ GHI NỢ UI-08-07-1). HOÃN đợt 3 (F-08-06, 08, M7) — cần #24 đợt 2; GATE-05 / 06 / 10 / 12, NA-34, EV-07, hoá đơn #34, trừ kho chờ module chủ. Còn: backlog (gom bill trong bộ nhớ, đổi thanh toán nhỏ hơn có thể làm Refund vượt, chuyển trang chỉ kèm dòng điều chỉnh đang hiện), khoá hàng chưa thử trên SQL Server thật, chưa xem trình duyệt, nợ UI/UX. Việc dev: commit lại (cfb3ffb chụp 6 tệp ở dạng đột biến). | 🔄 |
| D-51 | 2026-12-01 | **#27 ShiftCashMovement — sinh đủ BE + FE (A-112)**: F-10-08 trọn — 8 endpoint, trang hai bảng (Khoản của ca / Chi chờ xác nhận), hộp ghi Nộp két / Chi tiền mặt (vượt hạn mức CF-19 ⇒ chờ xác nhận), huỷ, xác nhận / từ chối (người thứ hai), xem khoản; khoản Bị từ chối / Đã huỷ không trừ tiền kỳ vọng; giữ đếm mù A-108; không Excel. Điểm nối #26: báo cáo bàn giao khối 5a / 5b có trần 200 ở CSDL + tổng dùng chung với tiền kỳ vọng; SỬA LỖI của #26 (SuggestedOpeningCash bị nuốt vào chú thích). sso-100 ĐÃ chạy + cấp QUAN_TRI. Review 0 blocker, 2 major đã sửa. Gate: test lọc 270/270; cả bộ BE chưa chạy được do cây chung có chuỗi khác sửa dở. Còn: khoá TX-14 chưa thử SQL Server thật, chưa xem trình duyệt. | ✔ |
| D-52 | 2026-12-01 | **#28 Reservation — ĐỢT 2 (A-113)**: sửa đơn, đổi phòng, Check-out (qua cổng Folio GATE-03 / 04), Huỷ / NoShow một phòng-đơn + phí huỷ qua Folio; 16 endpoint mới (37 tổng), FE 6 nhóm hộp. sso-101 ĐÃ chạy + cấp QUAN_TRI. Review 1 blocker + 2 major đã sửa. Gate: Reservation + Folio 313/313 trong cây. HOÃN đợt 3 (hoàn tác Check-in / Check-out / Huỷ), đợt 4 (lô, nhập file) ⇒ prompt giữ `chua-sinh`. Còn: khoá phòng cũ khi đổi phòng (lõi chưa có), ô chọn nhóm nguồn khách, ba thao tác sửa đơn hoãn, chưa xem trình duyệt. | 🔄 |
| D-53 | 2026-12-01 | **#38 Stock — sinh đủ BE + FE (A-118, A-125)**: tồn kho, sổ biến động, nhập kho, ghi kho tự động từ Folio + đối soát + kiểm toàn vẹn; 13 endpoint, 8 màn; Folio khoá trước hợp sản phẩm theo Id tăng dần (A-125). sso-106 ĐÃ chạy + cấp QUAN_TRI. Gate Stock + Folio 353/353 trong cây. Còn: chế độ Scan của kiểm NA, lối Kiểm kê chờ #39, khoá thật SQL Server, chưa xem trình duyệt. | ✔ |
| D-54 | 2026-12-01 | **#24 NightAudit — ĐỢT 2 (A-114, A-122, A-123)**: đóng ngày F-11-02 (cổng kiểm theo đăng ký, xem trước + xác nhận), mở lại ngày F-11-03, nhật ký; NA-32 cảnh báo khi module chưa xây; EV-10 / EV-11 phát sau commit. sso-102 ĐÃ chạy + cấp QUAN_TRI (script đã sửa nhóm menu). Gate NightAudit + Housekeeping 162/163 trong cây. Còn: chế độ Scan (MOD-11), khoá thật SQL Server, chưa xem trình duyệt, nợ UI/UX. | 🔄 |
| D-55 | 2026-12-01 | **#30 Housekeeping — sinh đủ BE + FE (A-117)**: trạng thái phòng, cập nhật nhanh / hàng loạt, luật tự động; bên nhận EV-10 / Check-out / đổi phòng mỗi phòng một giao dịch + khoá dòng. sso-105 ĐÃ chạy + cấp QUAN_TRI. Gate 162/163 trong cây. Còn: bên nhận hoàn tác Check-out (chờ #28 đợt 3), khoá thật SQL Server, chưa xem trình duyệt. | ✔ |
| D-56 | 2026-12-01 | **#46 RevenueReport — sinh đủ BE + FE (A-124, A-131)**: công suất / ADR / RevPAR, doanh thu nhóm dịch vụ, báo cáo Night Audit, nguồn khách / đối tác; module xem, đọc qua dịch vụ có sẵn; binder danh sách cho query + trần quét cứng (A-131). sso-110 ĐÃ chạy (nhóm «Báo cáo» dưới Nghiệp vụ) + cấp QUAN_TRI. Gate RevenueReport 58/58 trong cây. Còn: gom tổng ở CSDL + đo hiệu năng AC-M15-182, chưa xem trình duyệt, nợ UI/UX. | ✔ |
| D-57 | 2026-12-01 | **#20 Customer — ĐỢT 2, đủ module (A-121, A-129)**: ẩn danh khách (một khách + lô), gộp khách, sao chép hồ sơ từ khách sạn khác; GATE-11 tối thiểu phía Reservation / Declaration, khoá hàng, bên nhận EV-24 / EV-30. sso-109 ĐÃ chạy (đã sửa nhóm menu) + cấp QUAN_TRI. Gate 632/632 trong cây. Còn: khoá thật SQL Server, perf lô, phần MOD-06 / 07 / 09 / #45 ở backlog. | ✔ |
| D-58 | 2026-12-01 | **#32 PartnerReceipt — sinh đủ BE + FE (A-115)**: phiếu thu đối tác, phân bổ tự động, đảo phiếu; Folio Cancel chặn huỷ Receivable đã phân bổ (R-08-11-39). sso-103 ĐÃ chạy + cấp QUAN_TRI. Gate 443/443 trong cây. Còn: F-08-08 phải gọi kiểm phân bổ, Q2 công nợ âm chờ dev, khoá thật SQL Server. | ✔ |
| D-59 | 2026-12-01 | **#37 Declaration — sinh đủ BE + FE (A-120, A-130)**: khai báo lưu trú M1–M16, xuất file theo đặc tả, xác nhận / lỗi / thử lại / khai báo lại, NA-05 / NA-31; giữ chỗ RequestId, kho tệp tạm an toàn, khoá hàng. sso-108 ĐÃ chạy (đã rút tên hành động) + cấp QUAN_TRI. Gate 443/443 trong cây. Còn: CHECK DDL cho mã ký tự lỗi, khoá thật SQL Server, chưa xem trình duyệt. | ✔ |
| D-60 | 2026-12-01 | **#26 Shift — F-10-07, đủ module (A-126)**: nhận EV-10 / EV-11 ghi mốc ShiftDayCut, báo cáo bàn giao chia theo ngày kinh doanh, kiểm đóng ngày NA-11…14 + GATE-06 (gom ở CSDL). Không có quyền mới. Gate 1252 đạt trong cây. Còn: GATE-07 / 09, VW-11, FixLink mở đúng ca, nút Mở lại ngày ở xem trước NightAudit (chờ dev), khoá thật SQL Server. | ✔ |
| D-61 | 2026-12-01 | **#41 Complaint — sinh đủ BE + FE (A-116)**: khiếu nại F-13-01…04, đền bù / hoàn tiền qua Folio; binder Status, ERR-DUP, IDOR, deadlock ⇒ ERR-BUSY. sso-104 ĐÃ chạy + cấp QUAN_TRI. Gate 1252 đạt trong cây. Còn: giới hạn người phụ trách theo khách sạn, khoá thật SQL Server, chưa xem trình duyệt. | ✔ |
| D-62 | 2026-12-01 | **#29 RoomPlan — sinh đủ BE + FE (A-119)**: lịch phòng, bảng phòng theo tầng + chi tiết + chế độ gọn, tạo đơn từ lịch qua dịch vụ của #28; NA-35. Binder dấu phẩy + luật rỗng = cả năm (A-131). sso-107 ĐÃ chạy + cấp QUAN_TRI. Gate 613/613 trong cây. Còn: route sửa NA-35 ở #33, kéo chọn ô / lưới thẻ chờ lõi, nợ UI/UX, chưa xem trình duyệt. | ✔ |
| D-63 | 2026-12-01 | **#28 Reservation — ĐỢT 3 (A-127)**: hoàn tác Check-in / Check-out / Huỷ-NoShow một phòng-đơn; 4 endpoint (41 tổng), hộp hoàn tác FE. sso-111 ĐÃ chạy + cấp QUAN_TRI. Gate Reservation + Folio + Housekeeping 422/423 trong cây. Drift#1 khoá Folio ↔ phòng-đơn giao #31 đợt 3. HOÃN đợt 4 (lô, nhập file) ⇒ prompt giữ `chua-sinh`. | 🔄 |
| D-64 | 2026-12-01 | **#47 OperationsReport — sinh đủ BE + FE (A-128, A-131)**: công nợ đang mở, khách đến / đi, báo cáo nhanh, tồn kho, Dashboard, kiểm soát nội bộ; trần quét cứng + đếm trước khi đọc. sso-112 ĐÃ chạy (đã rút tên hành động) + cấp QUAN_TRI. Gate 65/65 trong cây. Còn: lọc từ khoá ở CSDL, Dashboard HOÃN UI/UX, chưa xem trình duyệt. | ✔ |
| D-65 | 2026-12-01 | **#24 NightAudit — ĐỢT 3, đủ module (A-135, A-138)**: Sửa ngày hệ thống + Rà soát dữ liệu (chế độ Scan), BlockCount chỉ mức Chặn; kiểm khai báo lưu trú cho Sửa ngày (Declaration) + cảnh báo kiểm chưa đăng ký. sso-115 ĐÃ chạy + cấp QUAN_TRI. Gate 302/302 trong cây. Còn: Scan chạy nền / tiến độ, kiểm MOD-09 (#34), cổng UI-06 lõi báo nhầm, khoá thật SQL Server, chưa xem trình duyệt. | ✔ |
| D-66 | 2026-12-01 | **#39 StockCount — sinh đủ BE + FE (A-132, A-139)**: phiếu kiểm kê đếm mù, ghi / duyệt có người thứ hai, CF-21, ghi kho qua sổ của #38; review chặn lỗ đếm mù + ô số sai, đã sửa theo A-139. sso-113 ĐÃ chạy + cấp QUAN_TRI. Gate 159/159 trong cây. Còn: ct-money chuyển validator (lõi), hàm Điều chỉnh ở IStockService, khoá thật SQL Server, chưa xem trình duyệt. | ✔ |
| D-67 | 2026-12-01 | **#48 GuestReport — sinh đủ BE + FE (A-133)**: 6 báo cáo khách (quốc tịch / hạng, huỷ / NoShow, số đêm, dịch vụ, thanh toán, theo đơn); khuôn #46 / #47 + bài học review. sso-114 ĐÃ chạy + cấp QUAN_TRI. Gate 77/77 trong cây. Còn: GROUP BY ở lõi, ô Người ghi, dòng con mở rộng, đo hiệu năng, chưa xem trình duyệt. | ✔ |
| D-68 | 2026-12-01 | **#31 Folio — ĐỢT 3, đủ module (A-136)**: tính tiền phòng hàng loạt, điều chỉnh sau Check-out / sau đóng ngày, M7; khoá phòng-đơn trước khi ghi giao dịch (đóng drift#1 của #28); sửa BR-M08-047. sso-116 ĐÃ chạy + cấp QUAN_TRI. Gate 549/549 trong cây. Còn: lối vào M17 có giờ rời (drift Folio), dựng lại M1 theo ui-design, khoá thật SQL Server, chưa xem trình duyệt. | ✔ |
| D-69 | 2026-12-01 | **#28 Reservation — ĐỢT 4, đủ module (A-137)**: thao tác hàng loạt trên phòng-đơn, xếp phòng tự động, nhập danh sách khách từ file; migration BatchOperation (4 cột) ĐÃ chạy HMS.OPER; sso-117 ĐÃ chạy + cấp QUAN_TRI. Gate 595/596 trong cây. Còn: trần thời gian vòng chạy dòng, chọn tất cả theo bộ lọc, khoá thật SQL Server, chưa xem trình duyệt. | ✔ |
| D-70 | 2026-12-03 | **#34 EInvoice — sinh đủ BE + FE (A-144, mở lại hoá đơn điện tử)**: F-09-01 / 02 / 03 (K37…K42), 23 action, 11 màn; MỘT giao diện bộ chuyển đổi nhà cung cấp + bộ GIẢ LẬP (chỉ cấu hình nhãn Thử; #33 thêm danh sách TestOnly / Catalog, chỉ THÊM); MINVOICE / FAST / VIETTEL chưa viết (OQ-M09-001, backlog); sự kiện EV-11 / 12 / 24 / 30 chỉ điểm móc (A-55). Review 4 vòng: blocker 2 + major 12 đã sửa (ghi nháp một phần khi tách nhóm, xuất dòng chọn, chống phát hành hai lần, payload thô, tìm bill quét toàn bộ); điểm nghiệp vụ phát hiện ở review áp fail-closed (decisions #22–#29, 7 «chờ coder chốt»). Gate: dotnet test PMS 3789/0/1 · tsc / ngc 0 · check:all 21/21. sso-118 ĐÃ chạy trên HMS.SSO (controller +1, hành động +9, không cấp quyền); 7 bảng có sẵn trên HMS.OPER. Nợ UI/UX: M4 / M5 / M10 (ui-debt.md). Mở khoá #35, #45. |
| D-71 | 2026-12-03 | **#35 EInvoiceLog — sinh đủ BE + FE (A-147, cùng lượt /gen-module 35 45)**: F-09-06 chỉ đọc, MỘT controller `EInvoiceLog` (Index · Detail · LogIndex · ViewPayload mặc định không cấp · Locks), 7 endpoint, 6 màn (ba tab M1 / M3 / M5 + hộp M2 / M4 / M7); M6 xem file HOÃN (D87). Phần hệ thống: GATE-07 + GATE-09 phía hoá đơn qua giao diện MỚI `IFolioInvoiceLockGate` (Folio chỉ THÊM lời gọi ở 3 lối huỷ / chuyển / sửa + 11 lối ghi tiền), NA-30 đăng ký GATE-05, VW-12 giao diện + bản cài (chưa nối MOD-15). Review 3 vòng: major 3 + 1 hồi quy (R-09-06-44 lọc XF-22 làm Chuyển bỏ kiểm bill đích) đã sửa, đọc HẸP fail-closed (decisions #21 «chờ coder chốt»); test hành vi cổng giữ D-32 (drift #1, hạn 2026-12-31); đường dẫn bộ lọc từ GATE-05 hoãn (#22). Gate: dotnet test PMS 4016/0/0 · tsc / ngc 0 · check:all 18/21 (3 đỏ ngoài module). sso-119 ĐÃ chạy trên HMS.SSO (controller +1, hành động +5, không cấp quyền). Nợ UI/UX: M2 (ui-debt.md). |
| D-72 | 2026-12-03 | **#45 NotificationLog — sinh đủ BE + FE (A-147)**: F-14-04 / 05 / 06 (K73…K76), MỘT controller `NotificationLog` (Index · Detail · Resend · Schedule · RunNow · Alerts · MarkSeen), 12 endpoint, 8 màn (một mục menu + hàng tab ba trang); tạo 3 entity NotificationBatchItem / ScheduleState / AlertSeen. Gửi qua `IMessageDispatcher` của lõi (Purpose `pms.notification`, Mode mặc định Fake); job quét lịch BackgroundService trong API chạy dưới tài khoản RunAs cấu hình — CHƯA cấu hình ⇒ không quét (fail-closed, dải cảnh báo ở M5); cảnh báo EV-10/13/14/23 (bên nhận không ném); EV-24/30 che TRONG giao dịch nơi phát (khác chữ DEV CHỐT 1, decisions #14 «chờ coder chốt»); K75 STUB; gửi theo sự kiện đặt phòng = #43 đợt 2. Thêm 2 mã lý do KHONG_RO_KET_QUA / CHUA_CAU_HINH_TUYEN (sql-table + enums.md + script nới CK ĐÃ chạy HMS.OPER). Review 3 vòng: major 4 đã sửa. Gate: dotnet test PMS 4016/0/0 · tsc / ngc 0 · check:all 18/21 (3 đỏ ngoài module). sso-120 ĐÃ chạy (controller +1, hành động +7, không cấp quyền). Mở khoá #43 đợt 2. |
| D-73 | 2026-12-14 | **Đóng nợ UI/UX #23 TicketPriceEarlyLate** (nợ D-13 / D-38): dev xem màn thật và chốt («ok chốt giao diện phụ phí, đóng nợ giao diện đi»). Màn hiện hành: một trang hai cột, một bảng hai phần «Đến sớm» / «Về muộn» (decisions #35-#44 của module, commit 7283f21; bản thiết kế `modules/TicketPriceEarlyLate/ui-design.md`). |
| D-74 | 2026-12-14 | **Đóng nợ UI/UX #39 StockCount** (dev «oke đóng nợ giao diện kiểm kê đi»). Màn hiện hành: một danh sách phiếu (bỏ màn Duyệt riêng), màn đếm và màn xem theo bản mẫu đã chốt (decisions #26-#28 của module, commit 9916117; bản thiết kế `modules/StockCount/ui-design.md`). Đã bấm thử trên `ng serve`: lập phiếu, thêm / bỏ / chọn thêm dòng, Enter xuống dòng, Lưu nháp rồi mở lại, lọc «Chưa đếm», Ghi phiếu khi còn thiếu; xem phiếu Đã ghi. Chưa thử: ghi / duyệt / từ chối thật, phân trang. Còn lại: UI-39-1 (khung chưa có bảng con có ô nhập), UI-39-6 (chờ có phiếu Chờ duyệt). |
| D-75 | 2026-12-14 | **Đóng nợ UI/UX #22 TicketPriceForHour** (nợ D-13 / D-37): dev xem màn thật và chốt («CHỐT XONG»), gồm cách báo lỗi ô giá (chỉ viền đỏ, câu lỗi ở chân thẻ). Màn hiện hành: một trang hai cột, lưu cả bảng một lần (decisions #44-#55 của module, commit f37f9df, 6f13b27; bản thiết kế `modules/TicketPriceForHour/ui-design.md`). |
| D-76 | 2026-12-15 | **Đóng nợ UI/UX #33 EInvoiceProvider** (nợ D-13 / D-42): dev xem màn thật và chốt («đóng nợ giao diện einvoice-provider»). Ba màn đã trả cùng ngày: trang Cấu hình hoá đơn điện tử bố cục A (decisions #41, commit eb52fde) · hộp Thêm / Sửa cấu hình «Bảng tài khoản và khoá» (decisions #43, commit 74bf93d) · hộp Bảng khả năng «Nhóm theo việc» (decisions #45, commit 93625cb), kèm sửa sau /fe-review (e8396aa, bba258b: đổi ngôn ngữ lúc hộp đang mở); bản thiết kế `modules/EInvoiceProvider/ui-design.md`. `/fe-review` PASS 2026-12-15; ui-snap `--probe-form` hộp Thêm XANH. Chưa thử trên dữ liệu thật: «Xoá giá trị» / «Hoàn tác» / dòng khoá đã đặt (khách sạn mẫu chỉ có cấu hình SIMULATOR). Còn lại ở `ui-debt.md` mục 1–5 (tên người cập nhật ở thẻ Thiết lập, cột «Kiểu phát hành», khoá riêng chỉ có ô chữ, lỗi máy chủ ô chọn / ngày giờ ở đầu hộp, hộp xác nhận lõi cho danh sách hoá đơn chưa phát hành). |
| D-77 | 2026-12-20 | **#46 RevenueReport — bổ sung F-15-11 «Đối chiếu doanh thu và hoá đơn»** (A-215, gỡ phần hoãn của A-124): thêm 2 endpoint, 2 quyền (`sso-132`, đã chạy HMS.SSO dev, chưa cấp vai trò), một tab. Chưa thử trên màn thật, chưa review độc lập; tệp Excel chưa có Logo. |
| D-78 | 2026-12-30 | **Thêm ba module kênh bán Hotel Link #49–#51** (A-255): dev chốt giao diện ba bản mẫu và phạm vi bản đầu. Thứ tự #49 → #50 → #51. F-16-03 Đóng bán hoãn (A-251). | dev | ✅ |
| D-79 | 2026-12-30 | **#49 ChannelConfig, #50 ChannelOrder, #51 ChannelSync — sinh đủ BE + FE (A-255).** Ba màn theo bản mẫu đã chốt; đơn kênh tự áp vào đặt phòng, đơn vướng vào Cần xử lý; đẩy số phòng trống theo hàng đợi và đẩy tay. CHƯA gọi Hotel Link thật: chỉ chạy với bản giả `scripts/hotellink-sim`. Script bảng, sso-149, sso-150 ĐÃ chạy ở dev, cấp QUAN_TRI. Kiểm: test BE 6604 đạt / 0 lỗi / 32 bỏ qua · luồng `e2e --story channel` 161/161 · FE check:all 24/24. Còn: thử với Hotel Link thật (drift #1 của ba module), việc ở `backlog.md` từng module. | dev | ✅ |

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

- **Tên / thư mục:** spec = controller = `BookingStatus` · FE `features/main/booking-status` · route `api/main/BookingStatus` · loại 📚 · tệp prompt: `03-BookingStatus.md` (**đã sinh 2026-11-21**, ✔ — D-14) · lớp L1, thứ 3/48.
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

- **Tên / thư mục:** spec = controller = `AdvancedNote` · FE `features/main/advanced-note` · route `api/main/AdvancedNote` · loại 📚 · tệp prompt: `04-AdvancedNote.md` (**đã sinh 2026-11-21**, D-15) · lớp L1, thứ 4/48.
- **Mục tiêu:** Quản lý danh mục nhãn ghi chú nâng cao gắn vào phòng (ví dụ "Phòng hướng biển", "Cần dọn kỹ"); mỗi nhãn có thể phân loại hiển thị cho khách hoặc chỉ nhân viên.
- **Nguồn:** `F-01-05-ghi-chu-nang-cao`; SRS doc/modules/MOD-01_danh-muc-dung-chung.
- **Chức năng (1):** F-01-05 Ghi chú nâng cao [chốt]
- **Bảng sở hữu:** `AdvancedNote` (9 cột, gốc).
- **Quan hệ logic:** không trỏ bảng của module khác.
- **Vai trò → controller:** QUAN_TRI — Quản trị viên → `AdvancedNote`.
- **Key quy trình:** không · **quy tắc** 18 dòng `R-…` ở các tệp chức năng · **quyết định liên quan:** A-58, A-62, A-63 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** không (cứng).
- **Còn mở:** OQ-M01-003.
- **Phần bộ sinh KHÔNG làm:** KHÔNG Xuất / Nhập Excel (dev chốt 2026-11-22; lệch bộ sinh baseline 01).
- **Đã sinh:** ✔ 2026-11-22 (D-23) — màn RIÊNG route `advanced-note`; KHÔNG Xuất / Nhập Excel (dev 2026-11-22), có ô chọn dòng + hàng loạt; ô lọc Loại có «Chưa phân loại» (`typeUnclassified`); chi-doc `RoomAdvancedNote` đã có model + repository (MOD-02 dùng nguyên).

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

- **Tên / thư mục:** spec = controller = `Hotel` · FE `features/main/hotel` · route `api/main/Hotel` · loại 🗂 · tệp prompt: `07-Hotel.md` (**đã sinh 2026-11-21**, D-15) · lớp L2, thứ 7/48.
- **Mục tiêu:** Quản lý danh sách khách sạn của công ty và thông tin chung của từng khách sạn: liên hệ và pháp lý, giờ chuẩn nhận và trả phòng, phút ân hạn, mười ba tham số vận hành, công tắc kết nối kênh bán, mức thuế và phí dịch vụ mặc định.
- **Nguồn:** `F-02-01-khach-san`, `F-02-14-kiem-tra-san-sang-khach-san`, `F-02-15-sao-chep-danh-muc-tu-khach-san-khac`; SRS doc/modules/MOD-02_cau-hinh-khach-san.
- **Chức năng (3):** F-02-01 Khách sạn [chốt] · F-02-14 Kiểm tra sẵn sàng khách sạn [chốt] · F-02-15 Sao chép danh mục từ khách sạn khác [chốt]
- **Bảng sở hữu:** `Hotel` (38 cột, gốc).
- **Quan hệ logic:** không trỏ bảng của module khác; `Hotel.Code` = `adm.Department.Code` (nối bằng mã, join được trong CSDL — A-57, D-01).
- **Vai trò → controller:** QUAN_TRI — Quản trị viên → `Hotel`; quyền riêng (tệp luồng §3): Create.
- **Key quy trình:** K77 · **quy tắc** 106 dòng `R-…` ở các tệp chức năng · **quyết định liên quan:** A-52…A-54, A-56, A-57, A-62 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** không (cứng) · cần có: H1 HotelContext, H3 cổng sự kiện (1 chức năng nhắc EV).
- **Còn mở:** OQ-M02-005, OQ-M02-009, OQ-M02-027, OQ-M02-035, OQ-M02-037, OQ-M02-040, OQ-M02-054.
- **Phần bộ sinh KHÔNG làm:** CRUD do bộ sinh; phần nghiệp vụ ngoài CRUD (quy tắc `R-…` của các chức năng, thao tác ghi nhiều bảng) làm ở `*.Custom.cs` / `/vibe`.
- **PHẦN 2 (hoãn có chủ đích — dev 2026-11-22; phần 1 ĐÃ XONG + chạy thật, xem D-20 / D-21):** F-02-14 «Kiểm tra sẵn sàng khách sạn» · F-02-15 «Sao chép danh mục từ khách sạn khác» · tab 2–7 của hộp khách sạn (Mã giao dịch – Dịch vụ · Khu vực · Tầng · Loại phòng · Phòng · Mặt hàng — mỗi module #8…#17 tự thêm tab của mình ở `hotel-edit.component.ts`, có khoá `tab-lock`) · nút «Kiểm tra sẵn sàng» / «Sao chép danh mục». Làm khi các module danh mục có mã (`/vibe` hoặc `/gen-module 07` phần 2). **Nợ UI/UX** M2 / M3: `modules/Hotel/ui-debt.md` (trả sau, `/ui-design Hotel --tra-no`).

### 9.8 Zone

- **Tên / thư mục:** spec = controller = `Zone` · FE `features/main/zone` · route `api/main/Zone` · loại 📚 · tệp prompt: `08-Zone.md` (**đã sinh 2026-11-21**, D-15) · lớp L2, thứ 8/48.
- **Mục tiêu:** Quản lý các khu vực của MỘT khách sạn (khu phòng nghỉ, bếp, SPA, khu khác).
- **Nguồn:** `F-02-02-khu-vuc`; SRS doc/modules/MOD-02_cau-hinh-khach-san.
- **Chức năng (1):** F-02-02 Khu vực [chốt]
- **Bảng sở hữu:** `Zone` (10 cột, gốc).
- **Quan hệ logic:** không trỏ bảng của module khác.
- **Vai trò → controller:** QUAN_TRI — Quản trị viên → `Zone`.
- **Key quy trình:** không · **quy tắc** 19 dòng `R-…` ở các tệp chức năng · **quyết định liên quan:** A-52…A-54, A-56, A-57, A-62 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** không (cứng) · cần có: H1 HotelContext.
- **Còn mở:** OQ-M02-013, OQ-M02-051.
- **Phần bộ sinh KHÔNG làm:** Không — khớp bộ sinh baseline 01 (CRUD + Export/Import; ô chọn qua `categoryData`).
- **Đã sinh:** ✔ 2026-11-22 (D-22) — màn RIÊNG route `zone`, list chuẩn đầy đủ; lối «Ngừng sử dụng các phòng của khu vực» (R-02-02-12) hoãn cùng #11; `Floor` · `Room` đã có model + repository (từ chuỗi Zone) — #9 / #11 dùng nguyên.

### 9.9 Floor

- **Tên / thư mục:** spec = controller = `Floor` · FE `features/main/floor` · route `api/main/Floor` · loại 📚 · tệp prompt: `09-Floor.md` (**đã sinh 2026-11-21**, D-15) · lớp L2, thứ 9/48.
- **Mục tiêu:** Quản lý các tầng của một khu vực trong khách sạn đang mở.
- **Nguồn:** `F-02-03-tang`; SRS doc/modules/MOD-02_cau-hinh-khach-san.
- **Chức năng (1):** F-02-03 Tầng [chốt]
- **Bảng sở hữu:** `Floor` (10 cột, gốc).
- **Quan hệ logic:** Zone (Floor→Zone).
- **Vai trò → controller:** QUAN_TRI — Quản trị viên → `Floor`.
- **Key quy trình:** không · **quy tắc** 19 dòng `R-…` ở các tệp chức năng · **quyết định liên quan:** A-52…A-54, A-56, A-57, A-62 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** #8 Zone · cần có: H1 HotelContext.
- **Còn mở:** OQ-M02-028.
- **Phần bộ sinh KHÔNG làm:** KHÔNG Xuất / Nhập Excel (UI-02-03-4; dev chốt 2026-11-22).
- **Đã sinh:** ✔ 2026-11-22 (D-23) — màn RIÊNG route `floor` (menu «Cấu hình khách sạn»); KHÔNG Excel; `ZoneId` bất biến sau khi tạo; ô lọc Khu vực chọn MỘT; lối «Ngừng sử dụng các phòng của tầng» hoãn cùng #11 Room; tab nhúng trong hộp khách sạn làm ở phần 2 của #7.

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
- **Đã sinh:** ✔ 2026-11-22 (D-22) — màn RIÊNG route `room-type`, list chuẩn đầy đủ; 7 bảng chi-doc (Room · ReservationRoom · RoomMoveHistory · TicketPriceForDay · TicketPriceForHour · TicketPriceEALCheckIn · NightAuditAvailability); lối «Ngừng sử dụng các phòng của loại phòng» hoãn cùng #11.

### 9.11 Room

- **Tên / thư mục:** spec = controller = `Room` · FE `features/main/room` · route `api/main/Room` · loại 🗂 · tệp prompt: `11-Room.md` (**đã sinh 2026-11-21**, D-15) · lớp L2, thứ 11/48.
- **Mục tiêu:** Quản lý các phòng vật lý của MỘT khách sạn: thêm lẻ, thêm theo dải (tối đa 1000 phòng mỗi lần, có bước xem trước), nhập từ file CSV (tối đa 1000 dòng và 2 MB, có bước xem trước), sửa, xoá, và bốn thao tác hàng loạt trên các…
- **Nguồn:** `F-02-05-phong`, `F-02-07-phong-thong-nhau`, `F-02-08-ghi-chu-nang-cao-gan-phong`; SRS doc/modules/MOD-02_cau-hinh-khach-san.
- **Chức năng (3):** F-02-05 Phòng [chốt] · F-02-07 Phòng thông nhau [chốt] · F-02-08 Ghi chú nâng cao gắn phòng [chốt]
- **Bảng sở hữu:** `Room` (14 cột, gốc) · `RoomConnection` (2 cột, con / nội bộ) · `RoomAdvancedNote` (2 cột, con / nội bộ).
- **Quan hệ logic:** Zone (Room→Zone) · Floor (Room→Floor) · RoomType (Room→RoomType) · AdvancedNote (RoomAdvancedNote→AdvancedNote).
- **Vai trò → controller:** QUAN_TRI — Quản trị viên · QUAN_LY — Quản lý khách sạn → `Room`.
- **Key quy trình:** không · **quy tắc** 67 dòng `R-…` ở các tệp chức năng · **quyết định liên quan:** A-52…A-54, A-56, A-57, A-62 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** #8 Zone, #9 Floor, #10 RoomType, #4 AdvancedNote · cần có: H1 HotelContext, H3 cổng sự kiện (1 chức năng nhắc EV).
- **Còn mở:** OQ-M02-046.
- **Phần bộ sinh KHÔNG làm:** CRUD do bộ sinh; phần nghiệp vụ ngoài CRUD (quy tắc `R-…` của các chức năng, thao tác ghi nhiều bảng) làm ở `*.Custom.cs` / `/vibe`.
- **Đã sinh:** ✔ 2026-11-23 (D-25) — màn `room` + hai module anh em `RoomConnection` (Phòng thông nhau) · `RoomAdvancedNote` (Ghi chú nâng cao gắn phòng) tách vì R35; phạm vi bộ sinh theo A-90 (không khung lô DC-13, không khoá phòng hàng loạt — dời #12, `IRoomChangeGate` mặc định cho qua, Nhập Excel chuẩn); hộp M2 / M3 HOÃN UI/UX (`ui-debt.md`).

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
- **Đã sinh:** ✔ 2026-11-23 (D-26) — MỘT controller `RoomBlock` (khoá phòng K78 / K79 / K80 + khoá HÀNG LOẠT dời từ #11) + hộp danh sách khoá mở từ menu ⋮ của màn Room (sửa THÊM FE của #11); chống gửi trùng `RequestId` + `CommandRequest`; phạm vi bộ sinh theo A-91 (không TX-11 / `ERR-BUSY` / `ERR-DAY`; không Nhập Excel; `CheckBlockAsync` mặc định cho qua); không nợ UI/UX.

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
- **Đã sinh:** ✔ 2026-11-22 (D-22) — màn RIÊNG route `service-type`, list chuẩn đầy đủ; enum `EServiceTypeNature` / `EServiceTypePaymentKind` (R5); UI/UX M2 HOÃN → `ui-debt.md`; khung phải «Dịch vụ của loại đang chọn» + tab 2 của hộp khách sạn làm cùng #15 / phần 2 của #7.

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
- **Phần bộ sinh KHÔNG làm:** KHÔNG Xuất / Nhập Excel (UI-02-16-5; dev chốt 2026-11-22).
- **Đã sinh:** ✔ 2026-11-22 (D-23) — màn RIÊNG route `warehouse` (menu «Cấu hình khách sạn»); KHÔNG Excel; Kho chính (`KHO_CHINH`) khoá Mã + Trạng thái + ẩn Xoá; chi-doc `StockCount` · `StockMovement` · `StockTransfer` · `TransactionItem` đã có model + repository (bảng do MOD-08 / MOD-12 tạo); hộp nhúng tab 7 của hộp khách sạn làm ở phần 2 của #7.

### 9.15 Service

- **Tên / thư mục:** spec = controller = `Service` · FE `features/main/service` · route `api/main/Service` · loại 🗂 · tệp prompt: `15-Service.md` (**đã sinh 2026-11-21**, D-15) · lớp L2, thứ 15/48.
- **Mục tiêu:** Quản lý các dịch vụ cụ thể của MỘT khách sạn: dịch vụ khách dùng (Revenue) và phương thức thanh toán (Payment).
- **Nguồn:** `F-02-10-dich-vu`, `F-02-12-gan-dich-vu-cau-hinh`; SRS doc/modules/MOD-02_cau-hinh-khach-san.
- **Chức năng (2):** F-02-10 Dịch vụ (kể cả giá, thuế, phí) [chốt] · F-02-12 Gán dịch vụ cấu hình [chốt]
- **Bảng sở hữu:** `Service` (23 cột, gốc) · `HotelServiceBinding` (7 cột, con / nội bộ).
- **Quan hệ logic:** ServiceType (Service→ServiceType) · MeasureUnit (Service→Unit) · Warehouse (Service→Warehouse).
- **Vai trò → controller:** QUAN_TRI — Quản trị viên → `Service`.
- **Key quy trình:** không · **quy tắc** 60 dòng `R-…` ở các tệp chức năng · **quyết định liên quan:** A-52…A-54, A-56, A-57, A-62 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** #13 ServiceType, #2 MeasureUnit, #14 Warehouse · cần có: H1 HotelContext.
- **Còn mở:** OQ-M02-005, OQ-M02-017, OQ-M02-042, OQ-M02-044, OQ-M02-045, OQ-M02-006.
- **Phần bộ sinh KHÔNG làm:** CRUD do bộ sinh; phần nghiệp vụ ngoài CRUD (quy tắc `R-…` của các chức năng, thao tác ghi nhiều bảng) làm ở `*.Custom.cs` / `/vibe`.
- **Đã sinh:** ✔ 2026-11-22 (D-24) — màn RIÊNG route `service` (Xuất + Nhập Excel, hàng loạt kể cả Đổi thuế / phí, thuế suất tự do 0–100 — A-87) + module anh em `HotelServiceBinding` (màn «Gán dịch vụ cấu hình» route `hotel-service-binding`, tách vì R35); lượt thử bộ 4 agent; hộp M2 UI/UX HOÃN (`ui-debt.md`); nợ S1 MeasureUnit.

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

- **Tên / thư mục:** spec = controller = `TaxAndServiceCharge` · FE `features/main/tax-and-service-charge` · route `api/main/TaxAndServiceCharge` · loại 📚 · tệp prompt: `17-TaxAndServiceCharge.md` (**đã sinh 2026-11-21**, D-15) · lớp L2, thứ 17/48.
- **Mục tiêu:** Quản lý danh sách các mức phần trăm thuế và phí dịch vụ của MỘT khách sạn để chọn nhanh khi cấu hình thuế suất (TaxRate) và phí dịch vụ (ServiceCharge) của dịch vụ, tránh gõ tay lặp lại.
- **Nguồn:** `F-02-13-thue-va-phi`; SRS doc/modules/MOD-02_cau-hinh-khach-san.
- **Chức năng (1):** F-02-13 Thuế và phí [chốt]
- **Bảng sở hữu:** `TaxAndServiceCharge` (9 cột, gốc).
- **Quan hệ logic:** không trỏ bảng của module khác.
- **Vai trò → controller:** QUAN_TRI — Quản trị viên → `TaxAndServiceCharge`.
- **Key quy trình:** không · **quy tắc** 16 dòng `R-…` ở các tệp chức năng · **quyết định liên quan:** A-52…A-54, A-56, A-57, A-62 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** không (cứng) · cần có: H1 HotelContext.
- **Còn mở:** OQ-M02-005, OQ-M02-007, OQ-M02-008.
- **Phần bộ sinh KHÔNG làm:** Không — khớp bộ sinh baseline 01 (CRUD + Export/Import; ô chọn qua `categoryData`).
- **Đã sinh:** ✔ 2026-11-23 (D-27) — màn RIÊNG route `tax-and-service-charge` (Xuất + Nhập Excel, hàng loạt); thuế {0,5,8,10} + phí dịch vụ 0-100; mức mặc định khoá sửa / xoá / ngừng; UNIQUE theo cặp (Loại, Mức) kể cả Nhập Excel; phạm vi theo A-92; không nợ UI/UX.

### 9.18 PartnerGroup

- **Tên / thư mục:** spec = controller = `PartnerGroup` · FE `features/main/partner-group` · route `api/main/PartnerGroup` · loại 📚 · tệp prompt: `18-PartnerGroup.md` (**đã sinh 2026-11-21**, D-15) · lớp L3, thứ 18/48.
- **Mục tiêu:** Quản lý danh mục nhóm nguồn khách (kênh bán) của MỘT khách sạn: Khách lẻ, Đại lý, OTA, Khách quen hoặc Công ty… Nhóm nguồn khách là khoá tra bảng giá mặc định khi đặt phòng (MOD-04) và là nhóm mà mỗi đối tác (F-03-02) thuộc…
- **Nguồn:** `F-03-01-nhom-nguon-khach`; SRS doc/modules/MOD-03_khach-hang-doi-tac.
- **Chức năng (1):** F-03-01 Nhóm nguồn khách [chốt]
- **Bảng sở hữu:** `PartnerGroup` (10 cột, gốc).
- **Quan hệ logic:** không trỏ bảng của module khác.
- **Vai trò → controller:** QUAN_TRI — Quản trị viên → `PartnerGroup`.
- **Key quy trình:** không · **quy tắc** 22 dòng `R-…` ở các tệp chức năng · **quyết định liên quan:** A-46…A-48 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** không (cứng) · cần có: H1 HotelContext.
- **Còn mở:** OQ-M03-001, OQ-M03-002, OQ-M03-010.
- **Phần bộ sinh KHÔNG làm:** Không — khớp bộ sinh baseline 01 (CRUD + Export/Import; ô chọn qua `categoryData`).
- **Đã sinh:** ✔ 2026-11-23 (D-28) — màn RIÊNG route `partner-group`; danh mục theo khách sạn + ĐỌC CHÉO chỉ đọc qua ô lọc «Khách sạn» (A-93); đếm 5 bảng khi Xoá; nhóm menu mới KHDT «Khách hàng và đối tác»; không nợ UI/UX. Còn chờ dev: nhật ký lõi không lọc theo khách sạn (decisions #17).

### 9.19 Partner

- **Tên / thư mục:** spec = controller = `Partner` · FE `features/main/partner` · route `api/main/Partner` · loại 🗂 · tệp prompt: `19-Partner.md` (**đã sinh 2026-11-21**, D-15) · lớp L3, thứ 19/48.
- **Mục tiêu:** Quản lý đối tác của MỘT khách sạn: bên đặt hoặc bên chịu trách nhiệm giá (doanh nghiệp, đại lý, OTA, hoặc một cá nhân khách quen), kèm đối tác mặc định "Khách lẻ" của khách sạn đó.
- **Nguồn:** `F-03-02-doi-tac`; SRS doc/modules/MOD-03_khach-hang-doi-tac.
- **Chức năng (1):** F-03-02 Đối tác [chốt]
- **Bảng sở hữu:** `Partner` (15 cột, gốc).
- **Quan hệ logic:** PartnerGroup (Partner→PartnerGroup).
- **Vai trò → controller:** QUAN_TRI — Quản trị viên → `Partner`.
- **Key quy trình:** không · **quy tắc** 32 dòng `R-…` ở các tệp chức năng · **quyết định liên quan:** A-46…A-48 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** #18 PartnerGroup · cần có: H1 HotelContext.
- **Còn mở:** OQ-M03-001, OQ-M03-002, OQ-M03-005, OQ-M03-006, OQ-M03-007, OQ-M03-010, OQ-M03-011, OQ-M03-035, OQ-M03-047.
- **Phần bộ sinh KHÔNG làm:** CRUD do bộ sinh; phần nghiệp vụ ngoài CRUD (quy tắc `R-…` của các chức năng, thao tác ghi nhiều bảng) làm ở `*.Custom.cs` / `/vibe`.

### 9.20 Customer

- **Tên / thư mục:** spec = controller = `Customer` · FE `features/main/customer` · route `api/main/Customer` · loại 🗂 · tệp prompt: `20-Customer.md` (**đã sinh 2026-11-21**, D-15) · lớp L3, thứ 20/48.
- **Mục tiêu:** Quản lý hồ sơ khách (người thực sự ở phòng) của MỘT khách sạn: xem, tìm, lọc; thêm kèm cảnh báo mềm khi trùng khách; sửa; xoá hồ sơ tạo nhầm chưa được tham chiếu.
- **Nguồn:** `F-03-03-khach-hang`, `F-03-04-dong-y-nhan-thong-bao`, `F-03-05-an-danh-hoa-khach`, `F-03-07-gop-khach`, `F-03-08-sao-chep-ho-so-khach-tu-khach-san-khac`; SRS doc/modules/MOD-03_khach-hang-doi-tac.
- **Chức năng (5):** F-03-03 Khách hàng [chốt] · F-03-04 Đồng ý nhận thông báo [chốt] · F-03-05 Ẩn danh hoá khách [chốt] · F-03-07 Gộp khách [chốt] · F-03-08 Sao chép hồ sơ khách từ khách sạn khác [chốt]
- **Bảng sở hữu:** `Customer` (21 cột, gốc) · `CustomerChannelConsent` (9 cột, con / nội bộ).
- **Quan hệ logic:** GuestClass (Customer→GuestClass); `NationalityId` → `adm.Nationality` (bản đồng bộ, chỉ đọc — D-01).
- **Vai trò → controller:** LE_TAN — Lễ tân · QUAN_TRI — Quản trị viên → `Customer`; quyền riêng (tệp luồng §3): Anonymize, Copy, Create, Delete, Merge.
- **Key quy trình:** K68, K69, K70, K71, K72 · **quy tắc** 177 dòng `R-…` ở các tệp chức năng · **quyết định liên quan:** A-46…A-48 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** #1 GuestClass · cần có: H1 HotelContext, H3 cổng sự kiện (5 chức năng nhắc EV).
- **Còn mở:** OQ-M03-003, OQ-M03-005, OQ-M03-008, OQ-M03-010, OQ-M03-011, OQ-M03-023, OQ-M03-024, OQ-M03-031, OQ-M03-038, OQ-M03-045, OQ-M03-047, OQ-M03-048, OQ-M03-049 … (+8).
- **Phần bộ sinh KHÔNG làm:** CRUD do bộ sinh; phần nghiệp vụ ngoài CRUD (quy tắc `R-…` của các chức năng, thao tác ghi nhiều bảng) làm ở `*.Custom.cs` / `/vibe`.

### 9.21 TicketPriceForDay

- **Tên / thư mục:** spec = controller = `TicketPriceForDay` · FE `features/main/ticket-price-for-day` · route `api/main/TicketPriceForDay` · loại 🗂 · tệp prompt: `21-TicketPriceForDay.md` (**đã sinh 2026-11-21**, D-15) · lớp L3, thứ 21/48.
- **Mục tiêu:** Cho Quản lý khách sạn xem và sửa hàng loạt giá phòng từng đêm của từng loại phòng, cho MỘT nhóm nguồn khách, trên lưới loại phòng và ngày (Tìm kiếm, rồi Lưu tạm, rồi Áp dụng); dựng nhanh bảng giá bằng Sao chép giá từ nhóm…
- **Nguồn:** `F-04-01-gia-theo-ngay`; SRS doc/modules/MOD-04_bang-gia.
- **Chức năng (1):** F-04-01 Giá theo ngày [chốt]
- **Bảng sở hữu:** `TicketPriceForDay` (10 cột, gốc).
- **Quan hệ logic:** PartnerGroup (TicketPriceForDay→PartnerGroup) · RoomType (TicketPriceForDay→RoomType).
- **Vai trò → controller:** QUAN_LY — Quản lý khách sạn → `TicketPriceForDay`.
- **Key quy trình:** không · **quy tắc** 50 dòng `R-…` ở các tệp chức năng · **quyết định liên quan:** A-68 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** #18 PartnerGroup, #10 RoomType · cần có: H1 HotelContext, H3 cổng sự kiện (1 chức năng nhắc EV).
- **Còn mở:** OQ-M04-001, OQ-M04-005, OQ-M04-006, OQ-M04-015, OQ-M04-018, OQ-M04-021.
- **Phần bộ sinh KHÔNG làm:** CRUD do bộ sinh; phần nghiệp vụ ngoài CRUD (quy tắc `R-…` của các chức năng, thao tác ghi nhiều bảng) làm ở `*.Custom.cs` / `/vibe`.

### 9.22 TicketPriceForHour

- **Tên / thư mục:** spec = controller = `TicketPriceForHour` · FE `features/main/ticket-price-for-hour` · route `api/main/TicketPriceForHour` · loại 🗂 · tệp prompt: `22-TicketPriceForHour.md` (**đã sinh 2026-11-21**, D-15) · lớp L3, thứ 22/48.
- **Mục tiêu:** Cho Quản lý khách sạn khai báo giá thuê phòng theo giờ: mỗi tiêu đề gắn với MỘT loại phòng và MỘT nhóm nguồn khách, chứa các mốc giờ, mỗi mốc có bảy giá theo thứ trong tuần.
- **Nguồn:** `F-04-02-gia-theo-gio`; SRS doc/modules/MOD-04_bang-gia.
- **Chức năng (1):** F-04-02 Giá theo giờ [chốt]
- **Bảng sở hữu:** `TicketPriceForHour` (10 cột, gốc) · `TicketPriceForHourItem` (10 cột, con / nội bộ) · `TicketPriceHourSetting` (8 cột, con / nội bộ).
- **Quan hệ logic:** PartnerGroup (TicketPriceForHour→PartnerGroup) · RoomType (TicketPriceForHour→RoomType).
- **Vai trò → controller:** QUAN_LY — Quản lý khách sạn → `TicketPriceForHour`.
- **Key quy trình:** không · **quy tắc** 45 dòng `R-…` ở các tệp chức năng · **quyết định liên quan:** A-68 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** #18 PartnerGroup, #10 RoomType · cần có: H1 HotelContext, H3 cổng sự kiện (1 chức năng nhắc EV).
- **Còn mở:** OQ-M04-001, OQ-M04-002, OQ-M04-004, OQ-M04-005, OQ-M04-007, OQ-M04-009, OQ-M04-019, OQ-M04-021.
- **Phần bộ sinh KHÔNG làm:** CRUD do bộ sinh; phần nghiệp vụ ngoài CRUD (quy tắc `R-…` của các chức năng, thao tác ghi nhiều bảng) làm ở `*.Custom.cs` / `/vibe`.

### 9.23 TicketPriceEarlyLate

- **Tên / thư mục:** spec = controller = `TicketPriceEarlyLate` · FE `features/main/ticket-price-early-late` · route `api/main/TicketPriceEarlyLate` · loại 🗂 · tệp prompt: `23-TicketPriceEarlyLate.md` (**đã sinh 2026-11-21**, D-15) · lớp L3, thứ 23/48.
- **Mục tiêu:** Cho Quản lý khách sạn khai báo phụ phí khi khách nhận phòng sớm hơn giờ chuẩn hoặc trả phòng muộn hơn giờ chuẩn: mỗi tiêu đề gắn với MỘT loại phòng và MỘT nhóm nguồn khách, chứa các mốc giờ lệch chia hai nhóm (đến sớm, về…
- **Nguồn:** `F-04-03-phu-phi-den-som-va-ve-muon`; SRS doc/modules/MOD-04_bang-gia.
- **Chức năng (1):** F-04-03 Phụ phí đến sớm và về muộn [chốt]
- **Bảng sở hữu:** `TicketPriceEALCheckIn` (10 cột, gốc) · `TicketPriceEALCheckInItem` (10 cột, con / nội bộ).
- **Quan hệ logic:** PartnerGroup (TicketPriceEALCheckIn→PartnerGroup) · RoomType (TicketPriceEALCheckIn→RoomType).
- **Vai trò → controller:** QUAN_LY — Quản lý khách sạn → `TicketPriceEarlyLate`.
- **Key quy trình:** không · **quy tắc** 44 dòng `R-…` ở các tệp chức năng · **quyết định liên quan:** A-68 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** #18 PartnerGroup, #10 RoomType · cần có: H1 HotelContext, H3 cổng sự kiện (1 chức năng nhắc EV).
- **Còn mở:** OQ-M04-001, OQ-M04-002, OQ-M04-004, OQ-M04-005, OQ-M04-007, OQ-M04-009, OQ-M04-021.
- **Phần bộ sinh KHÔNG làm:** CRUD do bộ sinh; phần nghiệp vụ ngoài CRUD (quy tắc `R-…` của các chức năng, thao tác ghi nhiều bảng) làm ở `*.Custom.cs` / `/vibe`.

### 9.24 NightAudit

- **Tên / thư mục:** spec = controller = `NightAudit` · FE `features/main/night-audit` · route `api/main/NightAudit` · loại 🔁 · tệp prompt: `24-NightAudit.md` (**đã sinh 2026-11-21**, D-15) · lớp L4, thứ 24/48.
- **Mục tiêu:** Giữ ngày hệ thống (ngày kinh doanh) của từng khách sạn: mỗi khách sạn có đúng một dòng TimeSystem, công bố qua VW-01 cho mọi module đọc, và hiển thị cho người dùng.
- **Nguồn:** `F-11-01-ngay-he-thong`, `F-11-02-dong-ngay`, `F-11-03-mo-lai-ngay`, `F-11-04-nhat-ky-dong-ngay`, `F-11-05-sua-ngay-he-thong`, `F-11-06-ra-soat-du-lieu`; SRS doc/modules/MOD-11_dong-ngay.
- **Chức năng (6):** F-11-01 Ngày hệ thống [chốt] · F-11-02 Đóng ngày [chốt] · F-11-03 Mở lại ngày [chốt] · F-11-04 Nhật ký đóng ngày [chốt] · F-11-05 Sửa ngày hệ thống [chốt] · F-11-06 Rà soát dữ liệu [chốt]
- **Bảng sở hữu:** `TimeSystem` (3 cột, gốc) · `NightAuditLog` (16 cột, con / nội bộ) · `NightAuditAvailability` (3 cột, con / nội bộ).
- **Quan hệ logic:** RoomType (NightAuditAvailability→RoomType).
- **Vai trò → controller:** Hệ thống — Hệ thống · LE_TAN — Lễ tân · QUAN_LY — Quản lý khách sạn · KE_TOAN — Kế toán → `NightAudit`; quyền riêng (tệp luồng §3): CloseDay, ReopenDay, SetDate.
- **Key quy trình:** K22, K23, K24, K25 · **quy tắc** 203 dòng `R-…` ở các tệp chức năng · **quyết định liên quan:** A-25…A-27 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** #10 RoomType · cần có: H1 HotelContext, H3 cổng sự kiện (5 chức năng nhắc EV).
- **Còn mở:** OQ-M11-018, OQ-M11-022, OQ-M11-027, OQ-M11-030, OQ-M11-032, OQ-M11-002, OQ-M11-031, OQ-M11-006, OQ-M11-007, OQ-M11-020.
- **Phần bộ sinh KHÔNG làm:** Bộ sinh chỉ dựng khung CRUD đọc / sửa dữ liệu; **toàn bộ quy trình** (chuyển trạng thái, GATE, TX, sự kiện EV, nhật ký quy trình) làm tay / `/vibe`.

### 9.25 ShiftDefinition

- **Tên / thư mục:** spec = controller = `ShiftDefinition` · FE `features/main/shift-definition` · route `api/main/ShiftDefinition` · loại 📚 · tệp prompt: `25-ShiftDefinition.md` (**đã sinh 2026-11-21**, D-15) · lớp L4, thứ 25/48.
- **Mục tiêu:** Cho Quản lý (và Quản trị viên) khai danh mục ca của khách sạn (ví dụ ca sáng, chiều, đêm; mỗi ca có tên, giờ bắt đầu, giờ kết thúc, thứ tự) để lễ tân và thu ngân chọn khi Mở ca (F-10-01).
- **Nguồn:** `F-10-09-danh-muc-ca`; SRS doc/modules/MOD-10_ca-lam-viec.
- **Chức năng (1):** F-10-09 Danh mục ca [chốt]
- **Bảng sở hữu:** `ShiftDefinition` (10 cột, gốc).
- **Quan hệ logic:** không trỏ bảng của module khác.
- **Vai trò → controller:** QUAN_LY — Quản lý → `ShiftDefinition`.
- **Key quy trình:** không · **quy tắc** 23 dòng `R-…` ở các tệp chức năng · **quyết định liên quan:** A-28…A-30 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** không (cứng) · cần có: H1 HotelContext.
- **Còn mở:** OQ-M10-044, OQ-M10-045.
- **Phần bộ sinh KHÔNG làm:** Không — khớp bộ sinh baseline 01 (CRUD + Export/Import; ô chọn qua `categoryData`).
- **Đã sinh:** ✔ 2026-11-23 (D-29) — màn RIÊNG route `shift-definition` (Xuất + Nhập Excel; không hàng loạt / xoá); giờ HH:mm + ca qua nửa đêm; lớp dùng chung mới `CommandRequestGuard` (A-94); nhóm menu «Ca làm việc»; không nợ UI/UX.

### 9.26 Shift

- **Tên / thư mục:** spec = controller = `Shift` · FE `features/main/shift` · route `api/main/Shift` · loại 🔁 · tệp prompt: `26-Shift.md` (**đã sinh 2026-11-21**, D-15) · lớp L4, thứ 26/48.
- **Mục tiêu:** Cho thu ngân (hoặc lễ tân, luồng phẳng) mở ca làm việc với số tiền mặt đầu ca, để mọi giao dịch tiền mặt của người đó trong ca được gắn vào ca và đối soát lúc đóng ca.
- **Nguồn:** `F-10-01-mo-ca`, `F-10-02-dong-ca`, `F-10-03-duyet-chenh-lech-ca`, `F-10-04-dong-ca-cuong-buc`, `F-10-05-danh-sach-ca-va-bao-cao-ban-giao-ca`, `F-10-06-nguong-chenh-lech-va-tham-so-kiem-soat`, `F-10-07-kiem-tra-ca-cho-cong-chan-moc-dong-ngay`; SRS doc/modules/MOD-10_ca-lam-viec.
- **Chức năng (7):** F-10-01 Mở ca [chốt] · F-10-02 Đóng ca [chốt] · F-10-03 Duyệt chênh lệch ca [chốt] · F-10-04 Đóng ca cưỡng bức [chốt] · F-10-05 Danh sách ca và báo cáo bàn giao ca [chốt] · F-10-06 Ngưỡng chênh lệch và tham số kiểm soát ca [chốt] · F-10-07 Kiểm tra ca cho cổng chặn và mốc đóng ngày [chốt]
- **Bảng sở hữu:** `Shift` (30 cột, gốc) · `ShiftOpeningEdit` (8 cột, con / nội bộ) · `ShiftCloseRequest` (15 cột, con / nội bộ) · `ShiftSetting` (12 cột, con / nội bộ) · `ShiftDayCut` (9 cột, con / nội bộ).
- **Quan hệ logic:** ShiftDefinition (Shift→ShiftDefinition) · NightAudit (ShiftDayCut→NightAuditLog).
- **Vai trò → controller:** THU_NGAN — Thu ngân · QUAN_LY — Quản lý khách sạn · Hệ thống — Hệ thống → `Shift`; quyền riêng (tệp luồng §3): Approve, Close, ForceClose, Open, Reject, WithdrawClose.
- **Key quy trình:** K26, K27, K28, K29, K30, K31, K36 · **quy tắc** 231 dòng `R-…` ở các tệp chức năng · **quyết định liên quan:** A-28…A-30 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** #25 ShiftDefinition, #24 NightAudit · cần có: H1 HotelContext, H3 cổng sự kiện (5 chức năng nhắc EV), cổng ITransactionCashReader (Folio cài sau — D-05).
- **Còn mở:** OQ-M10-045, OQ-M10-021, OQ-M10-036, OQ-M10-030, OQ-M10-043.
- **Phần bộ sinh KHÔNG làm:** Bộ sinh chỉ dựng khung CRUD đọc / sửa dữ liệu; **toàn bộ quy trình** (chuyển trạng thái, GATE, TX, sự kiện EV, nhật ký quy trình) làm tay / `/vibe`. Ghi chú: 5 entity = ngưỡng cảnh báo R34.

### 9.27 ShiftCashMovement

- **Tên / thư mục:** spec = controller = `ShiftCashMovement` · FE `features/main/shift-cash-movement` · route `api/main/ShiftCashMovement` · loại 🔁 · tệp prompt: `27-ShiftCashMovement.md` (**đã sinh 2026-11-21**, D-15) · lớp L4, thứ 27/48.
- **Mục tiêu:** Cho chủ ca ghi khoản tiền mặt đưa ra khỏi két trong ca (nộp về két sắt, hoặc chi tiền mặt) để tiền mặt kỳ vọng khi đóng ca khớp tiền thực có trong két; huỷ khoản ghi nhầm; và cho người thứ hai xác nhận hoặc từ chối khoản chi…
- **Nguồn:** `F-10-08-nop-ket-va-chi-tien-mat-trong-ca`; SRS doc/modules/MOD-10_ca-lam-viec.
- **Chức năng (1):** F-10-08 Nộp két và chi tiền mặt trong ca [chốt]
- **Bảng sở hữu:** `ShiftCashMovement` (17 cột, gốc).
- **Quan hệ logic:** Shift (ShiftCashMovement→Shift).
- **Vai trò → controller:** THU_NGAN — Thu ngân → `ShiftCashMovement`; quyền riêng (tệp luồng §3): Add, Confirm, Reject, Void.
- **Key quy trình:** K32, K33, K34, K35 · **quy tắc** 34 dòng `R-…` ở các tệp chức năng · **quyết định liên quan:** A-28…A-30 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** #26 Shift · cần có: H1 HotelContext.
- **Còn mở:** OQ-M10-021, OQ-M10-022.
- **Phần bộ sinh KHÔNG làm:** Bộ sinh chỉ dựng khung CRUD đọc / sửa dữ liệu; **toàn bộ quy trình** (chuyển trạng thái, GATE, TX, sự kiện EV, nhật ký quy trình) làm tay / `/vibe`.

### 9.28 Reservation

- **Tên / thư mục:** spec = controller = `Reservation` · FE `features/main/reservation` · route `api/main/Reservation` · loại 🔁 · tệp prompt: `28-Reservation.md` (**đã sinh 2026-11-21**, D-15) · lớp L5, thứ 28/48.
- **Mục tiêu:** Cho Lễ tân (và Nhân viên đặt phòng, Quản lý) xem danh sách đơn đặt phòng của MỘT khách sạn, tìm và lọc theo trạng thái, từ khoá, khoảng ngày nhận, khoảng ngày trả và đối tác, rồi mở hộp thoại đơn: nơi xem thông tin người đặt…
- **Nguồn:** `F-06-01-xem-va-tim-don`, `F-06-02-tao-don`, `F-06-03-xep-phong-va-gan-phong`, `F-06-04-sua-don`, `F-06-05-check-in`, `F-06-06-doi-phong`, `F-06-07-check-out`, `F-06-08-huy-va-noshow`, `F-06-09-khach-trong-phong`, `F-06-10-hoan-tac-check-in`, `F-06-11-thao-tac-hang-loat-tren-phong-don`, `F-06-12-xep-phong-tu-dong`, `F-06-13-nhap-danh-sach-khach-tu-file`, `F-06-14-hoan-tac-check-out`, `F-06-15-hoan-tac-huy-hoac-noshow`; SRS doc/modules/MOD-06_dat-phong-luu-tru.
- **Chức năng (15):** F-06-01 Xem và tìm đơn [chốt] · F-06-02 Tạo đơn [chốt] · F-06-03 Xếp phòng và gán phòng [chốt] · F-06-04 Sửa đơn [chốt] · F-06-05 Check-in [chốt] · F-06-06 Đổi phòng [chốt] · F-06-07 Check-out [chốt] · F-06-08 Huỷ và NoShow [chốt] · F-06-09 Khách trong phòng [chốt] · F-06-10 Hoàn tác Check-in [chốt] · F-06-11 Thao tác hàng loạt trên phòng-đơn [chốt] · F-06-12 Xếp phòng tự động [chốt] · F-06-13 Nhập danh sách khách từ file [chốt] · F-06-14 Hoàn tác Check-out [chốt] · F-06-15 Hoàn tác Huỷ hoặc NoShow [chốt]
- **Bảng sở hữu:** `Reservation` (26 cột, gốc) · `ReservationRoom` (28 cột, con / nội bộ) · `ReservationRoomPrice` (10 cột, con / nội bộ) · `RoomMoveHistory` (12 cột, con / nội bộ) · `ReservationRoomCustomer` (9 cột, con / nội bộ).
- **Quan hệ logic:** Partner (Reservation→Partner) · PartnerGroup (Reservation→PartnerGroup) · PaymentMethod (Reservation→Payment) · BookingStatus (Reservation→BookingStatus) · Customer (Reservation→Customer; ReservationRoomCustomer→Customer) · RoomType (ReservationRoom→RoomType; RoomMoveHistory→RoomType) · Room (ReservationRoom→Room; ReservationRoomPrice→Room).
- **Vai trò → controller:** LE_TAN — Lễ tân → `Reservation`; quyền riêng (tệp luồng §3): AddRoom, AssignRoom, Cancel, ChangeRoom, CheckIn, CheckOut, Create, NoShow, UndoCancel, UndoCheckIn, UndoCheckOut.
- **Key quy trình:** K01, K03, K04, K05, K06, K07, K08, K09, K10, K11, K12 · **quy tắc** 468 dòng `R-…` ở các tệp chức năng · **quyết định liên quan:** A-16…A-21, A-70 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** #19 Partner, #18 PartnerGroup, #6 PaymentMethod, #3 BookingStatus, #20 Customer, #10 RoomType, #11 Room · cần có: H1 HotelContext, H3 cổng sự kiện (15 chức năng nhắc EV), H5 bộ đếm BookingReference, NightAudit (ngày hệ thống, cổng VW-01).
- **Còn mở:** OQ-M06-040, OQ-M06-041, OQ-M06-057, OQ-M06-060, OQ-M06-002, OQ-M06-004, OQ-M06-078, OQ-M06-080, OQ-M06-018, OQ-M06-050, OQ-M06-065, OQ-M06-076, OQ-M06-081 … (+14).
- **Phần bộ sinh KHÔNG làm:** Bộ sinh chỉ dựng khung CRUD đọc / sửa dữ liệu; **toàn bộ quy trình** (chuyển trạng thái, GATE, TX, sự kiện EV, nhật ký quy trình) làm tay / `/vibe`. Ghi chú: 5 entity = ngưỡng cảnh báo R34.

### 9.29 RoomPlan

- **Tên / thư mục:** spec = controller = `RoomPlan` · FE `features/main/room-plan` · route `api/main/RoomPlan` · loại 📊 · tệp prompt: `29-RoomPlan.md` (**đã sinh 2026-11-21**, D-15) · lớp L5, thứ 29/48.
- **Mục tiêu:** Cho lễ tân (và GM, nhân viên buồng phòng) nhìn toàn bộ phòng của khách sạn đang mở theo trục ngày trong 7, 15 hoặc 31 ngày: phòng nào trống, đang ở, đã đặt, sắp trả hay hỏng, kèm bảy ô đếm kiêm bộ lọc, hàng công suất, khối…
- **Nguồn:** `F-05-01-lich-phong-kieu-a`, `F-05-02-bang-phong-theo-tang-kieu-b`, `F-05-04-tao-don-keo-tha-cho-khach-vang-lai`; SRS doc/modules/MOD-05_so-do-phong.
- **Chức năng (3):** F-05-01 Lịch phòng (kiểu A) [chốt] · F-05-02 Bảng phòng theo tầng (kiểu B) [chốt] · F-05-04 Tạo đơn kéo thả cho khách vãng lai [chốt]
- **Bảng sở hữu:** không có (không bảng riêng).
- **Quan hệ logic:** không trỏ bảng của module khác.
- **Vai trò → controller:** LE_TAN — Lễ tân · BUONG_PHONG — Buồng phòng → `RoomPlan`; quyền riêng (tệp luồng §3): CreateReservation.
- **Key quy trình:** K02 · **quy tắc** 122 dòng `R-…` ở các tệp chức năng · **quyết định liên quan:** A-43…A-45 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** không (cứng) · cần có: H3 cổng sự kiện (3 chức năng nhắc EV).
- **Còn mở:** OQ-M05-001, OQ-M05-003, OQ-M05-004, OQ-M05-015, OQ-M05-023, OQ-M05-031, OQ-M05-032, OQ-M05-020, OQ-M05-029, OQ-M05-040, OQ-M05-008, OQ-M05-009, OQ-M05-021 … (+2).
- **Phần bộ sinh KHÔNG làm:** Không qua bộ sinh: màn / báo cáo làm tay, đọc khung nhìn (VW), không bảng riêng. Ghi chú: không có bảng — màn làm tay.

### 9.30 Housekeeping

- **Tên / thư mục:** spec = controller = `Housekeeping` · FE `features/main/housekeeping` · route `api/main/Housekeeping` · loại 🔁 · tệp prompt: `30-Housekeeping.md` (**đã sinh 2026-11-21**, D-15) · lớp L5, thứ 30/48.
- **Mục tiêu:** Cho nhân viên buồng phòng (cùng lễ tân, GM) đổi trạng thái buồng phòng của một hoặc nhiều phòng giữa năm giá trị Dirty, Cleaning, Clean, Inspected, DoNotDisturb và ghi chú buồng phòng, kể cả trên màn hình nhỏ; cho hệ thống tự…
- **Nguồn:** `F-05-03-cap-nhat-trang-thai-buong-phong`; SRS doc/modules/MOD-05_so-do-phong.
- **Chức năng (1):** F-05-03 Cập nhật trạng thái buồng phòng [chốt]
- **Bảng sở hữu:** không có (không bảng riêng).
- **Quan hệ logic:** không trỏ bảng của module khác.
- **Vai trò → controller:** BUONG_PHONG — Buồng phòng → `Housekeeping`; quyền riêng (tệp luồng §3): Update.
- **Key quy trình:** K65, K66, K67 · **quy tắc** 39 dòng `R-…` ở các tệp chức năng · **quyết định liên quan:** A-43…A-45 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** không (cứng) · cần có: H3 cổng sự kiện (1 chức năng nhắc EV).
- **Còn mở:** OQ-M05-012, OQ-M05-023, OQ-M05-024, OQ-M05-041.
- **Phần bộ sinh KHÔNG làm:** Bộ sinh chỉ dựng khung CRUD đọc / sửa dữ liệu; **toàn bộ quy trình** (chuyển trạng thái, GATE, TX, sự kiện EV, nhật ký quy trình) làm tay / `/vibe`. Ghi chú: không có bảng — trạng thái buồng phòng lưu ở cột của Room / ReservationRoom.

### 9.31 Folio

- **Tên / thư mục:** spec = controller = `Folio` · FE `features/main/folio` · route `api/main/Folio` · loại 🔁 · tệp prompt: `31-Folio.md` (**đã sinh 2026-11-21**, D-15) · lớp L6, thứ 31/48.
- **Mục tiêu:** Cho xem tập giao dịch của MỘT đơn theo Folio và theo trang (bill): số dư Balance của từng Folio, từng bill và cả đơn, kèm các ô tổng hợp.
- **Nguồn:** `F-08-01-folio-va-so-giao-dich-cua-don`, `F-08-02-ghi-dich-vu-va-ban-hang-san-pham`, `F-08-03-thanh-toan-dat-coc-hoan-tien-va-ghi-cong`, `F-08-04-huy-giao-dich`, `F-08-05-chuyen-trang-va-chuyen-folio`, `F-08-06-tinh-tien-phong-hang-loat`, `F-08-07-phieu-thanh-toan-folio`, `F-08-08-dieu-chinh-sau-check-out-hoac-sau-dong`, `F-08-09-so-du-va-kiem-tra-dieu-kien-cua-folio`, `F-08-10-so-trang-folio-toi-da`; SRS doc/modules/MOD-08_giao-dich-folio.
- **Chức năng (10):** F-08-01 Folio và sổ giao dịch của đơn [chốt] · F-08-02 Ghi dịch vụ và bán hàng sản phẩm [chốt] · F-08-03 Thanh toán, đặt cọc, hoàn tiền và ghi công nợ đối tác [chốt] · F-08-04 Huỷ giao dịch [chốt] · F-08-05 Chuyển trang và chuyển Folio [chốt] · F-08-06 Tính tiền phòng hàng loạt [chốt] · F-08-07 Phiếu thanh toán Folio [chốt] · F-08-08 Điều chỉnh sau Check-out hoặc sau đóng ngày [chốt] · F-08-09 Số dư và kiểm tra điều kiện của Folio [chốt] · F-08-10 Số trang Folio tối đa [chốt]
- **Bảng sở hữu:** `Transaction` (39 cột, gốc) · `TransactionItem` (11 cột, con / nội bộ) · `FolioPageInfo` (15 cột, con / nội bộ) · `FolioSetting` (9 cột, con / nội bộ).
- **Quan hệ logic:** Reservation (Transaction→Reservation; Transaction→ReservationRoom) · Room (Transaction→Room) · Service (Transaction→Service) · Shift (Transaction→Shift) · Product (TransactionItem→Product) · Warehouse (TransactionItem→Warehouse).
- **Vai trò → controller:** THU_NGAN — Thu ngân · KE_TOAN — Kế toán · QUAN_TRI — Quản trị viên → `Folio`; quyền riêng (tệp luồng §3): Adjust, CancelTransaction, MoveTransaction, PostPayment, PostRoomCharge, PostService, ReplaceTransaction.
- **Key quy trình:** K13, K14, K15, K16, K17, K18, K19 · **quy tắc** 377 dòng `R-…` ở các tệp chức năng · **quyết định liên quan:** A-22…A-24 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** #28 Reservation, #11 Room, #15 Service, #26 Shift, #16 Product, #14 Warehouse · cần có: H1 HotelContext, H3 cổng sự kiện (6 chức năng nhắc EV).
- **Còn mở:** OQ-M08-012, OQ-M08-020, OQ-M08-024, OQ-M08-026, OQ-M08-062, OQ-M08-064, OQ-M08-001, OQ-M08-002, OQ-M08-010, OQ-M08-011, OQ-M08-032, OQ-M08-070, OQ-M08-034 … (+11).
- **Phần bộ sinh KHÔNG làm:** Bộ sinh chỉ dựng khung CRUD đọc / sửa dữ liệu; **toàn bộ quy trình** (chuyển trạng thái, GATE, TX, sự kiện EV, nhật ký quy trình) làm tay / `/vibe`.

### 9.32 PartnerReceipt

- **Tên / thư mục:** spec = controller = `PartnerReceipt` · FE `features/main/partner-receipt` · route `api/main/PartnerReceipt` · loại 🔁 · tệp prompt: `32-PartnerReceipt.md` (**đã sinh 2026-11-21**, D-15) · lớp L6, thứ 32/48.
- **Mục tiêu:** Cho kế toán thu tiền công nợ của đối tác (các giao dịch Receivable ghi ở F-08-03 hoặc F-08-08) bằng phiếu thu KHÔNG gắn đơn, phân bổ vào các giao dịch Receivable cũ nhất; theo dõi công nợ còn lại và tuổi nợ của từng đối tác;…
- **Nguồn:** `F-08-11-thu-cong-no-doi-tac`; SRS doc/modules/MOD-08_giao-dich-folio.
- **Chức năng (1):** F-08-11 Thu công nợ đối tác [chốt]
- **Bảng sở hữu:** `PartnerReceipt` (12 cột, gốc) · `PartnerReceiptAllocation` (7 cột, con / nội bộ).
- **Quan hệ logic:** Partner (PartnerReceipt→Partner) · Service (PartnerReceipt→Service) · Folio (PartnerReceiptAllocation→Transaction).
- **Vai trò → controller:** KE_TOAN — Kế toán → `PartnerReceipt`; quyền riêng (tệp luồng §3): Create, Reverse.
- **Key quy trình:** K20, K21 · **quy tắc** 53 dòng `R-…` ở các tệp chức năng · **quyết định liên quan:** A-22…A-24 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** #19 Partner, #15 Service, #31 Folio · cần có: H1 HotelContext.
- **Còn mở:** OQ-M08-031.
- **Phần bộ sinh KHÔNG làm:** Bộ sinh chỉ dựng khung CRUD đọc / sửa dữ liệu; **toàn bộ quy trình** (chuyển trạng thái, GATE, TX, sự kiện EV, nhật ký quy trình) làm tay / `/vibe`.

### 9.33 EInvoiceProvider

- **Tên / thư mục:** spec = controller = `EInvoiceProvider` · FE `features/main/e-invoice-provider` · route `api/main/EInvoiceProvider` · loại 📚 · tệp prompt: `33-EInvoiceProvider.md` (**đã sinh 2026-11-21**, D-15) · lớp L7, thứ 33/48.
- **Mục tiêu:** Khai báo nhà cung cấp hoá đơn điện tử của khách sạn (ProviderCode chọn trong danh sách bộ chuyển đổi đã cài, mẫu số, ký hiệu, địa chỉ kết nối, tài khoản, khoá, các khoá riêng của nhà cung cấp, nhãn môi trường Thử hoặc Thật);…
- **Nguồn:** `F-09-04-cau-hinh-nha-cung-cap-va-thiet-lap`, `F-09-05-anh-xa-muc-thue`; SRS doc/modules/MOD-09_hoa-don-dien-tu.
- **Chức năng (2):** F-09-04 Cấu hình nhà cung cấp và thiết lập [chốt] · F-09-05 Ánh xạ mức thuế [chốt]
- **Bảng sở hữu:** `EInvoiceProviderConfig` (16 cột, gốc) · `EInvoiceProviderConfigValue` (9 cột, con / nội bộ) · `EInvoiceSetting` (12 cột, con / nội bộ) · `EInvoiceTaxRateMap` (8 cột, con / nội bộ).
- **Quan hệ logic:** không trỏ bảng của module khác.
- **Vai trò → controller:** QUAN_TRI — Quản trị viên · KE_TOAN — Kế toán → `EInvoiceProvider`.
- **Key quy trình:** không · **quy tắc** 66 dòng `R-…` ở các tệp chức năng · **quyết định liên quan:** A-31…A-33 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** không (cứng) · cần có: H1 HotelContext.
- **Còn mở:** OQ-M09-001, OQ-M09-011, OQ-M09-019, OQ-M09-036, OQ-M09-044, OQ-M09-065, OQ-M09-069, OQ-M09-003, OQ-M09-038.
- **Phần bộ sinh KHÔNG làm:** Không — khớp bộ sinh baseline 01 (CRUD + Export/Import; ô chọn qua `categoryData`).

### 9.34 EInvoice

- **Tên / thư mục:** spec = controller = `EInvoice` · FE `features/main/e-invoice` · route `api/main/EInvoice` · loại 🔁 · tệp prompt: `34-EInvoice.md` (**đã sinh 2026-11-21**, D-15) · lớp L7, thứ 34/48.
- **Mục tiêu:** Lập hoá đơn điện tử ở trạng thái Nháp (Draft) từ bill (một trang của một Folio) của một hoặc nhiều đơn hoàn tất cùng khách sạn: chọn bill, chọn người mua (điền sẵn từ thông tin khách của bill, đối tác của đơn), kiểm điều kiện…
- **Nguồn:** `F-09-01-lap-hoa-don-nhap`, `F-09-02-ky-va-phat-hanh`, `F-09-03-dieu-chinh-thay-the-va-huy-hoa-don-da`; SRS doc/modules/MOD-09_hoa-don-dien-tu.
- **Chức năng (3):** F-09-01 Lập hoá đơn nháp [chốt] · F-09-02 Ký và phát hành [chốt] · F-09-03 Điều chỉnh, thay thế và huỷ hoá đơn đã phát hành [chốt]
- **Bảng sở hữu:** `EInvoice` (56 cột, gốc) · `EInvoiceItem` (16 cột, con / nội bộ) · `EInvoiceItemSource` (10 cột, con / nội bộ) · `EInvoiceReservation` (8 cột, con / nội bộ) · `EInvoiceTaxSummary` (6 cột, con / nội bộ).
- **Quan hệ logic:** Folio (EInvoiceItem→Transaction; EInvoiceItem→TransactionItem) · Reservation (EInvoiceReservation→Reservation; EInvoiceReservation→ReservationRoom).
- **Vai trò → controller:** KE_TOAN — Kế toán → `EInvoice`; quyền riêng (tệp luồng §3): CancelIssued, CancelSigned, CreateDraft, DeleteDraft, Issue, Sign.
- **Key quy trình:** K37, K38, K39, K40, K41, K42 · **quy tắc** 128 dòng `R-…` ở các tệp chức năng · **quyết định liên quan:** A-31…A-33 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** #31 Folio, #28 Reservation · cần có: H1 HotelContext, H3 cổng sự kiện (3 chức năng nhắc EV).
- **Còn mở:** OQ-M09-001, OQ-M09-002, OQ-M09-003, OQ-M09-011, OQ-M09-013, OQ-M09-014, OQ-M09-015, OQ-M09-019, OQ-M09-021, OQ-M09-022, OQ-M09-023, OQ-M09-026, OQ-M09-033 … (+27).
- **Phần bộ sinh KHÔNG làm:** Bộ sinh chỉ dựng khung CRUD đọc / sửa dữ liệu; **toàn bộ quy trình** (chuyển trạng thái, GATE, TX, sự kiện EV, nhật ký quy trình) làm tay / `/vibe`. Ghi chú: 5 entity = ngưỡng cảnh báo R34.

### 9.35 EInvoiceLog

- **Tên / thư mục:** spec = controller = `EInvoiceLog` · FE `features/main/e-invoice-log` · route `api/main/EInvoiceLog` · loại ⚙ · tệp prompt: `35-EInvoiceLog.md` (**đã sinh 2026-11-21**, D-15) · lớp L7, thứ 35/48.
- **Mục tiêu:** Chức năng CHỈ ĐỌC của module hoá đơn điện tử: tra cứu mọi hoá đơn của khách sạn theo trạng thái và người mua, xem chi tiết và chuỗi quan hệ, xem nhật ký các lần gọi nhà cung cấp và nội dung gửi nhận, xem bill nào đang bị hoá…
- **Nguồn:** `F-09-06-tra-cuu-hoa-don-va-nhat-ky-nha-cung-cap`; SRS doc/modules/MOD-09_hoa-don-dien-tu.
- **Chức năng (1):** F-09-06 Tra cứu hoá đơn và nhật ký nhà cung cấp [chốt]
- **Bảng sở hữu:** `EInvoiceProviderRef` (7 cột, gốc) · `EInvoiceProviderLog` (11 cột, con / nội bộ).
- **Quan hệ logic:** EInvoice (EInvoiceProviderRef→EInvoice; EInvoiceProviderLog→EInvoice).
- **Vai trò → controller:** KE_TOAN — Kế toán → `EInvoiceLog`.
- **Key quy trình:** không · **quy tắc** 56 dòng `R-…` ở các tệp chức năng · **quyết định liên quan:** A-31…A-33 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** #34 EInvoice · cần có: H1 HotelContext, H3 cổng sự kiện (1 chức năng nhắc EV).
- **Còn mở:** OQ-M09-001, OQ-M09-019, OQ-M09-020, OQ-M09-055, OQ-M09-056, OQ-M09-057, OQ-M09-058, OQ-M09-059, OQ-M09-068.
- **Phần bộ sinh KHÔNG làm:** Do hệ thống / worker ghi; màn chỉ xem hoặc thao tác phụ — làm tay.

### 9.36 DeclarationSetting

- **Tên / thư mục:** spec = controller = `DeclarationSetting` · FE `features/main/declaration-setting` · route `api/main/DeclarationSetting` · loại 📚 · tệp prompt: `36-DeclarationSetting.md` (**đã sinh 2026-11-21**, D-15) · lớp L8, thứ 36/48.
- **Mục tiêu:** Cho quản trị viên xem và chỉnh bảy tham số khai báo lưu trú của MỘT khách sạn: hạn khai báo (CF-04: giờ hạn trong ngày và giờ hạn sáng hôm sau của khách trong nước, số giờ hạn của khách nước ngoài), số giờ giữ file xuất…
- **Nguồn:** `F-07-05-han-khai-bao-va-thoi-han-luu`; SRS doc/modules/MOD-07_khai-bao-luu-tru.
- **Chức năng (1):** F-07-05 Hạn khai báo và thời hạn lưu [chốt]
- **Bảng sở hữu:** `StayDeclarationSetting` (13 cột, gốc).
- **Quan hệ logic:** không trỏ bảng của module khác.
- **Vai trò → controller:** QUAN_TRI — Quản trị viên → `DeclarationSetting`.
- **Key quy trình:** không · **quy tắc** 22 dòng `R-…` ở các tệp chức năng · **quyết định liên quan:** A-34…A-36 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** không (cứng) · cần có: H1 HotelContext.
- **Còn mở:** OQ-M07-001, OQ-M07-002, OQ-M07-007.
- **Phần bộ sinh KHÔNG làm:** Không — khớp bộ sinh baseline 01 (CRUD + Export/Import; ô chọn qua `categoryData`).

### 9.37 Declaration

- **Tên / thư mục:** spec = controller = `Declaration` · FE `features/main/declaration` · route `api/main/Declaration` · loại 🔁 · tệp prompt: `37-Declaration.md` (**đã sinh 2026-11-21**, D-15) · lớp L8, thứ 37/48.
- **Mục tiêu:** Lập và hiển thị danh sách khách đã đến cần khai báo lưu trú theo giờ Check-in thực: họ tên, quốc tịch, số giấy tờ cùng loại giấy tờ, ngày đến, trạng thái khai báo (năm trạng thái KB.*) và các mục còn thiếu.
- **Nguồn:** `F-07-01-danh-sach-khach-can-khai-bao`, `F-07-02-xuat-file-khai-bao`, `F-07-03-xac-nhan-da-khai-bao-xu-ly-loi-va-khai`, `F-07-04-nhac-khai-bao-qua-han`, `F-07-06-du-lieu-ca-nhan-khi-an-danh-hoa-va-gop`, `F-07-07-danh-sach-khach-luu-tru-giao-cong-an`; SRS doc/modules/MOD-07_khai-bao-luu-tru.
- **Chức năng (6):** F-07-01 Danh sách khách cần khai báo [chốt] · F-07-02 Xuất file khai báo [chốt] · F-07-03 Xác nhận đã khai báo, xử lý lỗi và khai báo lại [chốt] · F-07-04 Nhắc khai báo quá hạn [chốt] · F-07-06 Dữ liệu cá nhân khi ẩn danh hoá và gộp khách [chốt] · F-07-07 Danh sách khách lưu trú giao cơ quan công an [chốt]
- **Bảng sở hữu:** `StayDeclaration` (36 cột, gốc) · `StayDeclarationHistory` (9 cột, con / nội bộ) · `StayDeclarationExport` (13 cột, con / nội bộ).
- **Quan hệ logic:** Reservation (StayDeclaration→Reservation; StayDeclaration→ReservationRoom) · Customer (StayDeclaration→Customer) · Room (StayDeclaration→Room).
- **Vai trò → controller:** Hệ thống — Hệ thống · LE_TAN — Lễ tân → `Declaration`; quyền riêng (tệp luồng §3): Confirm, Export, Redeclare, ReportError, Retry.
- **Key quy trình:** K43, K44, K45, K46, K47, K48, K49, K50 · **quy tắc** 207 dòng `R-…` ở các tệp chức năng · **quyết định liên quan:** A-34…A-36 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** #28 Reservation, #20 Customer, #11 Room · cần có: H1 HotelContext, H3 cổng sự kiện (4 chức năng nhắc EV), H4 Worker.
- **Còn mở:** OQ-M07-001, OQ-M07-002, OQ-M07-007, OQ-M07-009, OQ-M07-012, OQ-M07-031, OQ-M07-032, OQ-M07-033, OQ-M07-036, OQ-M07-038, Q-05, OQ-M07-035, OQ-M07-034 … (+7).
- **Phần bộ sinh KHÔNG làm:** Bộ sinh chỉ dựng khung CRUD đọc / sửa dữ liệu; **toàn bộ quy trình** (chuyển trạng thái, GATE, TX, sự kiện EV, nhật ký quy trình) làm tay / `/vibe`.

### 9.38 Stock

- **Tên / thư mục:** spec = controller = `Stock` · FE `features/main/stock` · route `api/main/Stock` · loại 🔁 · tệp prompt: `38-Stock.md` (**đã sinh 2026-11-21**, D-15) · lớp L9, thứ 38/48.
- **Mục tiêu:** Cho Quản lý kho (và Thu ngân, Quản lý theo SRS) tra cứu tồn hiện tại và tồn tại một ngày bất kỳ của từng sản phẩm theo dõi kho, cộng các kho hoặc theo từng kho, kèm Tình trạng so với ngưỡng tối thiểu và tối đa của sản phẩm.
- **Nguồn:** `F-12-01-ton-kho-theo-san-pham`, `F-12-02-so-bien-dong-kho`, `F-12-03-nhap-kho`, `F-12-05-ghi-kho-tu-dong-va-doi-soat-giao-dich`; SRS doc/modules/MOD-12_kho-toi-thieu.
- **Chức năng (4):** F-12-01 Tồn kho theo sản phẩm [chốt] · F-12-02 Sổ biến động kho [chốt] · F-12-03 Nhập kho [chốt] · F-12-05 Ghi kho tự động và đối soát giao dịch [chốt]
- **Bảng sở hữu:** `StockMovement` (12 cột, gốc) · `StockSetting` (7 cột, con / nội bộ).
- **Quan hệ logic:** Product (StockMovement→Product) · Warehouse (StockMovement→Warehouse) · Folio (StockMovement→TransactionItem).
- **Vai trò → controller:** QUAN_LY_KHO — Quản lý kho · Hệ thống — Hệ thống → `Stock`; quyền riêng (tệp luồng §3): Receive.
- **Key quy trình:** K57, K59 · **quy tắc** 119 dòng `R-…` ở các tệp chức năng · **quyết định liên quan:** A-40…A-42 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** #16 Product, #14 Warehouse, #31 Folio · cần có: H1 HotelContext, H3 cổng sự kiện (3 chức năng nhắc EV).
- **Còn mở:** OQ-M12-007, OQ-M12-014, OQ-M12-015.
- **Phần bộ sinh KHÔNG làm:** Bộ sinh chỉ dựng khung CRUD đọc / sửa dữ liệu; **toàn bộ quy trình** (chuyển trạng thái, GATE, TX, sự kiện EV, nhật ký quy trình) làm tay / `/vibe`.

### 9.39 StockCount

- **Tên / thư mục:** spec = controller = `StockCount` · FE `features/main/stock-count` · route `api/main/StockCount` · loại 🔁 · tệp prompt: `39-StockCount.md` (**đã sinh 2026-11-21**, D-15) · lớp L9, thứ 39/48.
- **Mục tiêu:** Đưa tồn hệ thống khớp tồn thực tế sau kiểm kê bằng MỘT phiếu nhiều dòng của MỘT kho: người dùng nhập số đếm của từng sản phẩm, hệ thống tính lệch và ghi một dòng Adjustment cho mỗi sản phẩm có lệch, vào ngày hệ thống (BP-24).
- **Nguồn:** `F-12-04-dieu-chinh-kiem-ke-phieu-kiem-ke`, `F-12-06-duyet-phieu-kiem-ke`; SRS doc/modules/MOD-12_kho-toi-thieu.
- **Chức năng (2):** F-12-04 Điều chỉnh kiểm kê (phiếu kiểm kê) [chốt] · F-12-06 Duyệt phiếu kiểm kê [chốt]
- **Bảng sở hữu:** `StockCount` (16 cột, gốc) · `StockCountLine` (17 cột, con / nội bộ).
- **Quan hệ logic:** Warehouse (StockCount→Warehouse) · Product (StockCountLine→Product) · Stock (StockCountLine→StockMovement).
- **Vai trò → controller:** QUAN_LY_KHO — Quản lý kho · QUAN_LY — Quản lý khách sạn → `StockCount`; quyền riêng (tệp luồng §3): Approve, Create, Delete, Post, Reject.
- **Key quy trình:** K60, K61, K62, K63, K64 · **quy tắc** 83 dòng `R-…` ở các tệp chức năng · **quyết định liên quan:** A-40…A-42 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** #14 Warehouse, #16 Product, #38 Stock · cần có: H1 HotelContext, H3 cổng sự kiện (2 chức năng nhắc EV).
- **Còn mở:** OQ-M12-007, OQ-M12-011, OQ-M12-013, OQ-M12-019, OQ-M12-023, OQ-M12-018.
- **Phần bộ sinh KHÔNG làm:** Bộ sinh chỉ dựng khung CRUD đọc / sửa dữ liệu; **toàn bộ quy trình** (chuyển trạng thái, GATE, TX, sự kiện EV, nhật ký quy trình) làm tay / `/vibe`.

### 9.40 StockTransfer

- **Tên / thư mục:** spec = controller = `StockTransfer` · FE `features/main/stock-transfer` · route `api/main/StockTransfer` · loại 🔁 · tệp prompt: `40-StockTransfer.md` (**đã sinh 2026-11-21**, D-15) · lớp L9, thứ 40/48.
- **Mục tiêu:** Chuyển hàng của MỘT sản phẩm từ kho này sang kho khác của cùng khách sạn: mỗi phiếu chuyển đúng một sản phẩm, được ghi trong MỘT giao dịch gồm một phiếu StockTransfer và hai dòng sổ kho cùng TransferId — dòng Export ở kho…
- **Nguồn:** `F-12-07-chuyen-kho`; SRS doc/modules/MOD-12_kho-toi-thieu.
- **Chức năng (1):** F-12-07 Chuyển kho [chốt]
- **Bảng sở hữu:** `StockTransfer` (10 cột, gốc).
- **Quan hệ logic:** Warehouse (StockTransfer→Warehouse) · Product (StockTransfer→Product).
- **Vai trò → controller:** QUAN_LY_KHO — Quản lý kho → `StockTransfer`; quyền riêng (tệp luồng §3): Create.
- **Key quy trình:** K58 · **quy tắc** 31 dòng `R-…` ở các tệp chức năng · **quyết định liên quan:** A-40…A-42 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** #14 Warehouse, #16 Product · cần có: H1 HotelContext, H3 cổng sự kiện (1 chức năng nhắc EV).
- **Còn mở:** OQ-M12-007, OQ-M12-029.
- **Phần bộ sinh KHÔNG làm:** Bộ sinh chỉ dựng khung CRUD đọc / sửa dữ liệu; **toàn bộ quy trình** (chuyển trạng thái, GATE, TX, sự kiện EV, nhật ký quy trình) làm tay / `/vibe`.

### 9.41 Complaint

- **Tên / thư mục:** spec = controller = `Complaint` · FE `features/main/complaint` · route `api/main/Complaint` · loại 🔁 · tệp prompt: `41-Complaint.md` (**đã sinh 2026-11-21**, D-15) · lớp L10, thứ 41/48.
- **Mục tiêu:** Ghi nhận khiếu nại của khách gắn với MỘT đơn đặt phòng của khách sạn đang mở, kèm loại khiếu nại, mức độ, phòng liên quan (tuỳ chọn) và mô tả; sửa nội dung khi khiếu nại còn thuộc nhóm Chưa xử lý xong.
- **Nguồn:** `F-13-01-ghi-khieu-nai`, `F-13-02-den-bu-bang-tien`, `F-13-03-theo-doi-xu-ly`, `F-13-04-danh-sach-va-tim-kiem-khieu-nai`; SRS doc/modules/MOD-13_khieu-nai-den-bu.
- **Chức năng (4):** F-13-01 Ghi khiếu nại [chốt] · F-13-02 Đền bù bằng tiền [chốt] · F-13-03 Theo dõi xử lý [chốt] · F-13-04 Danh sách và tìm kiếm khiếu nại [chốt]
- **Bảng sở hữu:** `Complaint` (19 cột, gốc).
- **Quan hệ logic:** Reservation (Complaint→Reservation; Complaint→ReservationRoom) · Room (Complaint→Room) · ComplaintCategory (Complaint→ComplaintCategory) · Folio (Complaint→Transaction).
- **Vai trò → controller:** LE_TAN — Lễ tân → `Complaint`; quyền riêng (tệp luồng §3): Compensate, Create, Reopen, Resolve, Start.
- **Key quy trình:** K51, K52, K53, K54, K55, K56 · **quy tắc** 125 dòng `R-…` ở các tệp chức năng · **quyết định liên quan:** A-37…A-39 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** #28 Reservation, #11 Room, #5 ComplaintCategory, #31 Folio · cần có: H1 HotelContext, H3 cổng sự kiện (3 chức năng nhắc EV).
- **Còn mở:** OQ-M13-009, OQ-M13-021, OQ-M13-025, OQ-M13-026, OQ-M13-011, OQ-M13-027.
- **Phần bộ sinh KHÔNG làm:** Bộ sinh chỉ dựng khung CRUD đọc / sửa dữ liệu; **toàn bộ quy trình** (chuyển trạng thái, GATE, TX, sự kiện EV, nhật ký quy trình) làm tay / `/vibe`.

### 9.42 NotificationTemplate

- **Tên / thư mục:** spec = controller = `NotificationTemplate` · FE `features/main/notification-template` · route `api/main/NotificationTemplate` · loại 📚 · tệp prompt: `42-NotificationTemplate.md` (**đã sinh 2026-11-21**, D-15) · lớp L11, thứ 42/48.
- **Mục tiêu:** Quản lý mẫu nội dung thông báo (tiêu đề và thân thông báo có biến {{Tên}}) của khách sạn đang mở cho từng loại thông báo (TriggerCode, mười bốn loại) và từng kênh (Channel: Email, SMS, Internal) (A-101).
- **Nguồn:** `F-14-01-mau-thong-bao`; SRS doc/modules/MOD-14_thong-bao-tu-dong.
- **Chức năng (1):** F-14-01 Mẫu thông báo [chốt]
- **Bảng sở hữu:** `NotificationTemplate` (14 cột, gốc).
- **Quan hệ logic:** không trỏ bảng của module khác.
- **Vai trò → controller:** QUAN_TRI — Quản trị viên → `NotificationTemplate`.
- **Key quy trình:** không · **quy tắc** 38 dòng `R-…` ở các tệp chức năng (6 dòng BỎ / HOÃN theo A-101) · **quyết định liên quan:** A-49…A-51, A-55, A-97, A-101 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** không (cứng) · cần có: H1 HotelContext (H3 cổng sự kiện chưa cần: phần EV-18 hoãn, A-101).
- **Còn mở:** OQ-M14-001, OQ-M14-010, OQ-M14-011, OQ-M14-012, OQ-M14-022, OQ-M14-026, OQ-M14-028, OQ-M14-036, OQ-M14-040, OQ-M14-041, OQ-M14-050, OQ-M14-051 … (+1).
- **Phần bộ sinh KHÔNG làm:** script SQL nạp 17 mẫu mặc định cho khách sạn đang có (viết tay trong lượt sinh); Xem trước và hộp xác nhận Tắt hàng loạt làm tay. KHÔNG Export / Import (A-101).

### 9.43 NotificationRule

- **Tên / thư mục:** spec = controller = `NotificationRule` · FE `features/main/notification-rule` · route `api/main/NotificationRule` · loại 📚 · tệp prompt: `43-NotificationRule.md` (**đã sinh 2026-11-21**, D-15) · lớp L11, thứ 43/48.
- **Mục tiêu:** Khai báo, cho từng loại thông báo (TriggerCode) và từng kênh (Channel), mẫu nào được dùng (TemplateId) và với bốn loại mốc nhắc thì nhắc trước bao lâu (LeadOffset) và gửi lúc mấy giờ (SendAtTime), thay cho enum loại sự kiện và… Quy tắc theo khách sạn, 17 quy tắc mặc định nạp khi sinh module (A-101).
- **Nguồn:** `F-14-02-quy-tac-thong-bao`; SRS doc/modules/MOD-14_thong-bao-tu-dong.
- **Chức năng (1):** F-14-02 Quy tắc thông báo [chốt]
- **Bảng sở hữu:** `NotificationRule` (12 cột, gốc).
- **Quan hệ logic:** không trỏ bảng của module khác.
- **Vai trò → controller:** QUAN_TRI — Quản trị viên → `NotificationRule`.
- **Key quy trình:** không · **quy tắc** 71 dòng `R-…` ở các tệp chức năng (5 dòng BỎ / HOÃN theo A-101) · **quyết định liên quan:** A-49…A-51, A-55, A-97, A-101 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** không (cứng) · cần có: H1 HotelContext, H3 cổng sự kiện (1 chức năng nhắc EV).
- **Còn mở:** OQ-M14-001, OQ-M14-005, OQ-M14-010, OQ-M14-011, OQ-M14-020, OQ-M14-021, OQ-M14-022, OQ-M14-026, OQ-M14-028, OQ-M14-031, OQ-M14-036, OQ-M14-041, OQ-M14-043, OQ-M14-048 … (+5).
- **Phần bộ sinh KHÔNG làm:** xử lý sự kiện và gộp lô, nạp 17 quy tắc mặc định làm tay. Màn bỏ phần quy tắc chung (A-101); bộ quyền và Export / Import chốt ở phỏng vấn.

### 9.44 NotificationSetting

- **Tên / thư mục:** spec = controller = `NotificationSetting` · FE `features/main/notification-setting` · route `api/main/NotificationSetting` · loại 📚 · tệp prompt: `44-NotificationSetting.md` (**đã sinh 2026-11-21**, D-15) · lớp L11, thứ 44/48.
- **Mục tiêu:** Cho từng khách sạn xem và sửa tham số gửi thông báo trên một trang (chín ô); nhà cung cấp và tuyến gửi dùng của lõi (A-101).
- **Nguồn:** `F-14-03-cau-hinh-nha-cung-cap`; SRS doc/modules/MOD-14_thong-bao-tu-dong.
- **Chức năng (1):** F-14-03 Tham số gửi thông báo của khách sạn [chốt]
- **Bảng sở hữu:** `NotificationHotelSetting` (16 cột, gốc). Bảng `NotificationProviderConfig` đã bỏ (A-101).
- **Quan hệ logic:** không trỏ bảng của module khác.
- **Vai trò → controller:** QUAN_TRI — Quản trị viên → `NotificationSetting`.
- **Key quy trình:** không · **quy tắc** 36 dòng `R-…` ở các tệp chức năng (20 dòng BỎ theo A-101) · **quyết định liên quan:** A-49…A-51, A-55, A-101 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** không (cứng) · cần có: H1 HotelContext.
- **Còn mở:** OQ-M14-015, OQ-M14-019, OQ-M14-030, OQ-M14-031, OQ-M14-032.
- **Phần bộ sinh KHÔNG làm:** trang tham số một bản ghi, quyền `Index` · `Edit`, hai kiểm chéo / cảnh báo làm tay; KHÔNG thêm, xoá, Export / Import (A-101).

### 9.45 NotificationLog

- **Tên / thư mục:** spec = controller = `NotificationLog` · FE `features/main/notification-log` · route `api/main/NotificationLog` · loại ⚙ · tệp prompt: `45-NotificationLog.md` (**đã sinh 2026-11-21**, D-15) · lớp L11, thứ 45/48.
- **Mục tiêu:** Gửi từng thông báo email hoặc SMS qua `IMessageDispatcher` của lõi (A-101) theo MỘT khung chung (kiểm mẫu, đồng ý, địa chỉ, dựng nội dung, giao lõi gửi) và ghi đúng MỘT dòng nhật ký cho mỗi lần xử lý, kể cả lần bị bỏ qua kèm lý do;…
- **Nguồn:** `F-14-04-gui-thong-bao-va-nhat-ky-gui`, `F-14-05-tac-vu-theo-lich-va-nhac`, `F-14-06-canh-bao-van-hanh-noi-bo`; SRS doc/modules/MOD-14_thong-bao-tu-dong.
- **Chức năng (3):** F-14-04 Gửi thông báo và nhật ký gửi [chốt] · F-14-05 Tác vụ theo lịch và nhắc [chốt] · F-14-06 Cảnh báo vận hành nội bộ [chốt]
- **Bảng sở hữu:** `NotificationLog` (28 cột, gốc) · `NotificationBatchItem` (12 cột, con / nội bộ) · `NotificationScheduleState` (8 cột, con / nội bộ) · `NotificationAlertSeen` (4 cột, con / nội bộ).
- **Quan hệ logic:** Reservation (NotificationLog→Reservation; NotificationLog→ReservationRoom) · EInvoice (NotificationLog→EInvoice) · Customer (NotificationLog→Customer).
- **Vai trò → controller:** Hệ thống — Hệ thống · QUAN_LY — Quản lý khách sạn → `NotificationLog`; quyền riêng (tệp luồng §3): Resend.
- **Key quy trình:** K73, K74, K75, K76 · **quy tắc** 117 dòng `R-…` ở các tệp chức năng · **quyết định liên quan:** A-49…A-51, A-55, A-101 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** #28 Reservation, #34 EInvoice, #20 Customer · cần có: H1 HotelContext, H3 cổng sự kiện (3 chức năng nhắc EV), H4 Worker.
- **Còn mở:** Q-05, OQ-M14-011, OQ-M14-015, OQ-M14-019, OQ-M14-022, OQ-M14-035, OQ-M14-038, OQ-M14-001, OQ-M14-021, OQ-M14-023, OQ-M14-030, OQ-M14-046 … (+6).
- **Phần bộ sinh KHÔNG làm:** Do hệ thống / worker ghi; màn chỉ xem hoặc thao tác phụ — làm tay.

### 9.46 RevenueReport

- **Tên / thư mục:** spec = controller = `RevenueReport` · FE `features/main/revenue-report` · route `api/main/RevenueReport` · loại 📊 · tệp prompt: `46-RevenueReport.md` (**đã sinh 2026-11-21**, D-15) · lớp L12, thứ 46/48.
- **Mục tiêu:** Cho Lễ tân và Quản lý khách sạn xem tỷ lệ phòng-đêm đã bán trên phòng-đêm khả dụng của MỘT khách sạn, theo từng ngày hoặc theo từng loại phòng, trong một khoảng ngày không vượt ngày hệ thống.
- **Nguồn:** `F-15-01-cong-suat-phong-occupancy`, `F-15-02-adr-gia-phong-binh-quan-thuc-thu`, `F-15-03-revpar-doanh-thu-tren-phong-kha-dung`, `F-15-04-doanh-thu-theo-nhom-dich-vu`, `F-15-08-bao-cao-night-audit`, `F-15-11-doi-chieu-doanh-thu-va-hoa-don`, `F-15-13-doanh-thu-va-so-dem-theo-nhom-nguon-khach-va-doi-tac`; SRS doc/modules/MOD-15_bao-cao-dashboard.
- **Chức năng (7):** F-15-01 Công suất phòng (Occupancy) [chốt] · F-15-02 ADR (giá phòng bình quân thực thu) [chốt] · F-15-03 RevPAR (doanh thu trên phòng khả dụng) [chốt] · F-15-04 Doanh thu theo nhóm dịch vụ [chốt] · F-15-08 Báo cáo Night Audit [chốt] · F-15-11 Đối chiếu doanh thu và hoá đơn [chốt] · F-15-13 Doanh thu và số đêm theo nhóm nguồn khách và đối tác [chốt]
- **Bảng sở hữu:** không có (không bảng riêng).
- **Quan hệ logic:** không trỏ bảng của module khác.
- **Vai trò → controller:** QUAN_LY — Quản lý khách sạn → `RevenueReport`.
- **Key quy trình:** không · **quy tắc** 274 dòng `R-…` ở các tệp chức năng · **quyết định liên quan:** A-54 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** không (cứng).
- **Còn mở:** OQ-M15-021, OQ-M15-045, OQ-M15-055, OQ-M15-059, OQ-M15-056, OQ-M15-053, OQ-M15-026, OQ-M15-043, OQ-M15-052, OQ-M15-017, OQ-M15-033.
- **Phần bộ sinh KHÔNG làm:** Không qua bộ sinh: màn / báo cáo làm tay, đọc khung nhìn (VW), không bảng riêng. Ghi chú: đọc VW, không bảng.

### 9.47 OperationsReport

- **Tên / thư mục:** spec = controller = `OperationsReport` · FE `features/main/operations-report` · route `api/main/OperationsReport` · loại 📊 · tệp prompt: `47-OperationsReport.md` (**đã sinh 2026-11-21**, D-15) · lớp L12, thứ 47/48.
- **Mục tiêu:** Cho Lễ tân và Kế toán xem công nợ đang mở của MỘT khách sạn trên ba thẻ.
- **Nguồn:** `F-15-05-so-cong-no-dang-mo-guest-ledger-tien-coc`, `F-15-06-danh-sach-khach-den-va-di-arrival-va`, `F-15-07-bao-cao-nhanh-cuoi-ngay-cua-quan-ly`, `F-15-09-ton-kho`, `F-15-10-dashboard-cua-quan-ly-khach-san`, `F-15-12-bao-cao-kiem-soat-noi-bo`; SRS doc/modules/MOD-15_bao-cao-dashboard.
- **Chức năng (6):** F-15-05 Sổ công nợ đang mở (Guest Ledger, tiền cọc nhận trước và City Ledger) [chốt] · F-15-06 Danh sách khách đến và đi (Arrival, Departure) [chốt] · F-15-07 Báo cáo nhanh cuối ngày của quản lý (Daily Flash) [chốt] · F-15-09 Báo cáo tồn kho [chốt] · F-15-10 Dashboard của quản lý khách sạn [chốt] · F-15-12 Báo cáo kiểm soát nội bộ [chốt]
- **Bảng sở hữu:** không có (không bảng riêng).
- **Quan hệ logic:** không trỏ bảng của module khác.
- **Vai trò → controller:** QUAN_LY — Quản lý khách sạn → `OperationsReport`.
- **Key quy trình:** không · **quy tắc** 208 dòng `R-…` ở các tệp chức năng · **quyết định liên quan:** A-54 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** không (cứng) · cần có: H3 cổng sự kiện (1 chức năng nhắc EV).
- **Còn mở:** OQ-M15-021, OQ-M15-044, OQ-M15-048, OQ-M15-033, OQ-M15-059, OQ-M15-053, OQ-M15-055, OQ-M15-056, OQ-M15-043, OQ-M15-023.
- **Phần bộ sinh KHÔNG làm:** Không qua bộ sinh: màn / báo cáo làm tay, đọc khung nhìn (VW), không bảng riêng. Ghi chú: đọc VW, không bảng.

### 9.48 GuestReport

- **Tên / thư mục:** spec = controller = `GuestReport` · FE `features/main/guest-report` · route `api/main/GuestReport` · loại 📊 · tệp prompt: `48-GuestReport.md` (**đã sinh 2026-11-21**, D-15) · lớp L12, thứ 48/48.
- **Mục tiêu:** Cho Quản lý khách sạn và Chủ sở hữu xem số khách khác nhau đã lưu trú trong một khoảng ngày của MỘT khách sạn, nhóm theo quốc tịch (kèm cờ khách trong nước) hoặc theo hạng khách, để biết cơ cấu khách.
- **Nguồn:** `F-15-14-khach-theo-quoc-tich-va-hang-khach`, `F-15-15-ty-le-huy-va-noshow`, `F-15-16-so-dem-luu-tru-trung-binh-va-so-khach`, `F-15-17-danh-sach-dich-vu-su-dung`, `F-15-18-bao-cao-thanh-toan-cua-khach`, `F-15-19-bao-cao-theo-don`; SRS doc/modules/MOD-15_bao-cao-dashboard.
- **Chức năng (6):** F-15-14 Khách theo quốc tịch và hạng khách [chốt] · F-15-15 Tỷ lệ huỷ và NoShow [chốt] · F-15-16 Số đêm lưu trú trung bình và số khách [chốt] · F-15-17 Danh sách dịch vụ sử dụng [chốt] · F-15-18 Báo cáo thanh toán của khách [chốt] · F-15-19 Báo cáo theo đơn [chốt]
- **Bảng sở hữu:** không có (không bảng riêng).
- **Quan hệ logic:** không trỏ bảng của module khác.
- **Vai trò → controller:** QUAN_LY — Quản lý khách sạn → `GuestReport`.
- **Key quy trình:** không · **quy tắc** 221 dòng `R-…` ở các tệp chức năng · **quyết định liên quan:** A-54 + chung (mục 9.0).
- **Phụ thuộc (phải ✔ trước):** không (cứng) · cần có: H3 cổng sự kiện (1 chức năng nhắc EV).
- **Còn mở:** OQ-M15-033, OQ-M15-021, OQ-M15-059, OQ-M15-056, OQ-M15-039, OQ-M15-043, OQ-M15-046, OQ-M15-053, OQ-M15-052, OQ-M15-051.
- **Phần bộ sinh KHÔNG làm:** Không qua bộ sinh: màn / báo cáo làm tay, đọc khung nhìn (VW), không bảng riêng. Ghi chú: đọc VW, không bảng.

### 9.49 ChannelConfig

- **Tên / thư mục:** spec = controller = `ChannelConfig` · FE `features/main/channel-config` · route `api/main/ChannelConfig` · loại 🗂 · tệp prompt: `49-ChannelConfig.md` · lớp L13.
- **Mục tiêu:** Trang cấu hình Hotel Link của một khách sạn (công tắc, kết nối, ghép loại phòng, mặc định cho đơn, lịch chạy) và BỘ GỌI Hotel Link dùng chung cho #50, #51.
- **Chức năng (2):** F-16-01 Cấu hình kết nối Hotel Link [chốt] · F-16-02 Ghép loại phòng và mặc định cho đơn kênh [chốt]
- **Bảng sở hữu:** `ChannelConnection`, `ChannelConnectionState`, `ChannelRoomMap`, `ChannelSyncLog`.
- **Key quy trình:** không · **quyết định liên quan:** A-201, A-202, A-204…A-207, A-209…A-212, A-251, A-255.
- **Phụ thuộc (phải ✔ trước):** #7, #10, #3, #19, #6.
- **Bản mẫu:** M1 Cấu hình Hotel Link: có, đã chốt 2026-12-30.
- **Đã sinh:** ✔ 2026-12-30 (D-79) — màn route `channel-config`; tài khoản API chung ở `.env` máy chủ, màn chỉ nhập mã khách sạn và khoá; công tắc chỉ bật được khi máy chủ đã khai tài khoản đó.
- **Phần bộ sinh KHÔNG làm:** xem `Hint` của tệp prompt.

### 9.50 ChannelOrder

- **Tên / thư mục:** spec = controller = `ChannelOrder` · FE `features/main/channel-order` · route `api/main/ChannelOrder` · loại 🔁 · tệp prompt: `50-ChannelOrder.md` · lớp L13.
- **Mục tiêu:** Hộp thư đơn từ Hotel Link: kéo mỗi phút, webhook xin kéo ngay, tự áp vào đặt phòng (tạo, sửa, huỷ), màn danh sách và hộp chi tiết để xử lý đơn vướng.
- **Chức năng (2):** F-16-06 Nhận đơn từ Hotel Link [chốt] · F-16-07 Áp đơn kênh vào đặt phòng và danh sách đơn [chốt]
- **Bảng sở hữu:** `ChannelOrder`, `ChannelOrderEvent`.
- **Key quy trình:** không · **quyết định liên quan:** A-201, A-202, A-204…A-207, A-209…A-212, A-251, A-255.
- **Phụ thuộc (phải ✔ trước):** #49, #28.
- **Bản mẫu:** M1 Đơn từ Hotel Link · M2 Chi tiết đơn: có, đã chốt 2026-12-30.
- **Đã sinh:** ✔ 2026-12-30 (D-79) — màn route `channel-order`; kéo mỗi phút, webhook chỉ xin kéo ngay; cọc, phí, dịch vụ thêm chỉ hiện để tham khảo.
- **Phần bộ sinh KHÔNG làm:** xem `Hint` của tệp prompt.

### 9.51 ChannelSync

- **Tên / thư mục:** spec = controller = `ChannelSync` · FE `features/main/channel-sync` · route `api/main/ChannelSync` · loại 🔁 · tệp prompt: `51-ChannelSync.md` · lớp L13.
- **Mục tiêu:** Đẩy số phòng trống lên Hotel Link: job tự động theo hàng đợi, màn lịch để đối chiếu và đẩy tay, nhật ký gửi nhận.
- **Chức năng (3):** F-16-04 Đẩy số phòng trống lên Hotel Link theo lịch [chốt] · F-16-05 Đồng bộ phòng trống thủ công [chốt] · F-16-08 Nhật ký Hotel Link [chốt]
- **Bảng sở hữu:** `ChannelChange`.
- **Key quy trình:** không · **quyết định liên quan:** A-201, A-202, A-204…A-207, A-209…A-212, A-251, A-255.
- **Phụ thuộc (phải ✔ trước):** #49, #50.
- **Bản mẫu:** M1 Đồng bộ phòng trống · M2 Nhật ký Hotel Link · M3 Dữ liệu gửi nhận: có, đã chốt 2026-12-30.
- **Đã sinh:** ✔ 2026-12-30 (D-79) — màn route `channel-sync`; kéo đơn trước mỗi lượt đẩy, chưa nhận đủ đơn thì chỉ đẩy ô giảm; chưa đẩy giá và đóng bán.
- **Phần bộ sinh KHÔNG làm:** xem `Hint` của tệp prompt.

## 10. Còn mở

**Của kế hoạch (`QP-n`):**

| # | Câu hỏi / việc | Mặc định đang dùng | Chặn module nào |
|---|---|---|---|
| QP-1 | ✔ **XONG 2026-11-21** — khuôn prompt v2 / `check-features` giả định MỘT prompt = MỘT `module_no`: đã sửa (khoá `plan_no`; xem D-09). | — | — |
| QP-2 | ✔ **XONG 2026-11-21** — chốt luồng nâng ◐ → ✅ cho 38 module: dev chốt theo mặc định toàn bộ (A-81, D-15); 48/48 ✅ luồng, 48/48 prompt. | — | — |
| QP-3 | Outbox / inbox dùng chung ở lõi chưa có (A-55; dev tự làm ở lõi). | cổng `IEventPublisher` ghi log (D-04) | **chạy thật** các EV (71/127 chức năng), không chặn xây mã |
| QP-4 | ✔ **XONG 2026-11-21** — K67 / `PrevHousekeepingStatus`: đã thêm cột `ReservationRoom.PrevHousekeepingStatus` (A-81; F-06-07 ghi, F-06-14 đọc); thêm cột bằng script migration (CR-01) khi sinh mã `Reservation`; CHƯA chạy `verify.ps1`. | — | — |
| QP-5 | Nơi giữ danh sách tham chiếu logic để DC-12 đếm khi xoá (PMS không có FK vật lý — Q-73 mục C6). | `sql-table/_config.json` (dev chốt theo mặc định, A-81; làm khi sinh mã) | chức năng xoá của mọi module có bảng được tham chiếu |
| QP-6 | `Hotel` ↔ `adm.Department`: khi SSO vô hiệu một đơn vị đã có khách sạn thì chặn thế nào (cần `PmsDepartmentUsage` kiểm `Hotel`)? | không thêm (◐) | `Hotel` |
| QP-7 | Cách đếm `BookingReference` (H5) chưa có trong lõi. | đếm trong giao dịch tạo đơn có khoá `TimeSystem`, chốt ở `/sql-interview` | `Reservation` |
| QP-8 | Thư mục SRS `hms-pms/doc/` chưa được git theo dõi (repo công khai). | không đẩy trước khi dev quyết | — (trước khi push) |
| QP-9 | Chạy nhiều tab song song (D-10): công cụ KHOÁ `scripts/tab-lock.mjs` (khoá tệp nối chung + khoá build) đã có ở dự án `hms` (2026-11-21, `/pending` — selftest 4 test + 15 ca đạt). Còn: dev thử thật với ≥ 2 tab chạy cùng lúc rồi báo; `PT_TAB_OWNER` đặt mỗi tab. | `node ../hms/scripts/tab-lock.mjs status` · `_architecture/_session/shared-files.md` (danh sách khoá đã đo ở GuestClass) | an toàn khi > 2 tab song song |
| QP-10 | **In bill cho khách bằng PDF** (ghi 2026-12-09, dev nói «khả năng», CHƯA tới bước này). Hướng dự kiến: mẫu cố định dựng ở BE bằng QuestPDF (đã có ở `PTCore.Host`, giấy phép Community — xem lại điều khoản; lõi đặt `UseSystemFonts = true` ⇒ máy chủ phải có phông tiếng Việt), FE chỉ mở file PDF. Cần chốt khi tới bước: khổ giấy (A4 hay máy in nhiệt K80 / K58), nội dung bill; số liệu lấy từ sổ ghi nhận của `Folio`, KHÔNG tự tính lại ở lớp PDF. **Đổi 2026-12-20 (dev: «phần mềm hotel thì dc dùng dev thế nên phần nào cần dùng dev cứ dùng»):** PMS được dùng DevExpress (qua Report Service, D-CORE-205) ở mọi phần cần, gồm cả bản in chứng từ — thay hướng QuestPDF ở trên. Xuất / nhập danh sách vẫn EPPlus, không bỏ EPPlus. | chưa làm | nút «In bill» của `Folio` — không chặn xây mã |
| QP-11 | **Báo cáo: trước mắt chỉ xem trước bằng màn HTML + xuất Excel** (ghi 2026-12-09). Excel chủ yếu cho báo cáo: EPPlus ở BE, `export.json` mỗi module; màn `RevenueReport` / `OperationsReport` / `GuestReport` đã có; biểu đồ dùng ECharts. KHÔNG đưa công cụ thiết kế mẫu (DevExpress Reporting, Stimulsoft, Telerik, ActiveReports, Bold Reports, FastReport, jsreport, pdfme) vào; chỉ xét lại khi khách thật sự cần tự thiết kế mẫu — khi đó kiểm gói đã hỗ trợ Angular 22 chưa và giá bản quyền hiện hành (chưa kiểm). **Đổi 2026-12-20 (dev: «ốp vào report của hotel dùng luôn devexpress»):** nút «In» của `RevenueReport` / `OperationsReport` / `GuestReport` xuất PDF qua Report Service của lõi (DevExpress Reporting, D-CORE-205; mẫu chung `chung-tu`, PMS không tham chiếu DevExpress). Trình xem / thiết kế mẫu trên FE vẫn CHƯA đưa vào. | màn HTML + xuất Excel + In ra PDF | — |

**Của kiến trúc (`Q-nn` ở `_architecture/_session/decisions.md`; mã xuất hiện ở `open:` của chức năng):**

| Q | Nội dung | Module liên quan |
|---|---|---|
| Q-05 | Ẩn danh hoá khách mâu thuẫn với nhật ký bất biến | Customer, Declaration, NotificationLog |

Ngoài ra 272 mã OQ của SRS đã chốt theo mặc định (A-81, 2026-11-21) — còn ghi ở mục `## Còn mở` của từng tệp chức năng; Q-60…Q-73 đã đóng (→ A-81). Chỉ **Q-05** còn mở (chờ pháp chế).

## 11. Lệnh mở đầu cho module đầu tiên

**Module nên chạy đầu tiên: #1 GuestClass** (L1, ✅ luồng, không phụ thuộc, danh mục đơn giản nhất; cũng là phép thử xác nhận S1 — bộ sinh chỉ thêm theo entity vào project Main).

1. **Điều kiện:** hạ tầng H2 (bảng nền tảng + `SeedLedger`) đã có trong CSDL; script cài đặt `_architecture/sql/schema.current.sql` chạy trên CSDL phần mềm (dev tự chạy, `@DryRun` trước).
2. **Chạy:** `/gen-module 01` (prompt `prompts/01-GuestClass.md` đã sinh; khuôn v2 đã sửa bằng `plan_no`). `/gen-module` đọc prompt → `/sql-interview` (điểm duyệt duy nhất của dev) → `/spec-prep` → `/scaffold` → `/fe-developer` → `/review` + `/fe-review`.
3. **Đã chạy 2026-11-21:** `/gen-module 01` xong — xem D-11. **Kế tiếp:** `GuestClass` xong ⇒ module ✅ khác không phụ thuộc module ◐ — `MeasureUnit` (#2), `BookingStatus` (#3), `ComplaintCategory` (#5), `PaymentMethod` (#6), `RoomType` (#10), `ServiceType` (#13), `Warehouse` (#14); `RoomBlock` (#12) và `Product` (#16) cần Room (#11) / Service (#15) trước (luồng ◐ — chốt luồng rồi sinh prompt).
