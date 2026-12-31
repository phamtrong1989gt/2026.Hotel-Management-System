# sql-table — DDL từng bảng (MỘT tệp một bảng)

> **Mục đích:** nguồn DDL duy nhất để prompt module chỉ cần ghi **đường dẫn** thay vì dán nguyên câu `CREATE TABLE` (dán nguyên văn vẫn dùng được). Mỗi tệp = `CREATE TABLE` + chỉ mục của đúng bảng đó (+ dữ liệu seed nếu có). Khởi tạo 2026-11-20.
> Sửa DDL → sửa **tệp bảng ở đây** rồi viết script migration theo ngày; đừng sửa chỉ ở prompt module.
> **Thứ tự dòng trong bảng dưới = thứ tự bảng trong script cài đặt** (`node scripts/sql-table/build-install-script.mjs --app <Mã>` — chạy ở thư mục DỰ ÁN, không phải ở repo phần mềm; xem [README](../README.md)). Thiếu / thừa so với các tệp `.sql` thì công cụ báo lỗi.
> Cấu hình riêng dự án (tên script, bảng guard, collation, câu kiểm seed): [`_config.json`](_config.json).

| Bảng | Tệp | Câu (chỉ mục) | Module | Đối chiếu DB |
|---|---|---|---|---|
| `SeedLedger` | [SeedLedger.sql](SeedLedger.sql) | 1 (0) | MOD-01 | chưa |
| `GuestClass` | [GuestClass.sql](GuestClass.sql) | 3 (2) | MOD-01 | chưa |
| `Unit` | [Unit.sql](Unit.sql) | 3 (2) | MOD-01 | chưa |
| `BookingStatus` | [BookingStatus.sql](BookingStatus.sql) | 3 (2) | MOD-01 | chưa |
| `AdvancedNote` | [AdvancedNote.sql](AdvancedNote.sql) | 3 (2) | MOD-01 | chưa |
| `ComplaintCategory` | [ComplaintCategory.sql](ComplaintCategory.sql) | 3 (2) | MOD-01 | chưa |
| `Payment` | [Payment.sql](Payment.sql) | 3 (2) | MOD-01 | chưa |
| `Hotel` | [Hotel.sql](Hotel.sql) | 3 (2) | MOD-02 | chưa |
| `Zone` | [Zone.sql](Zone.sql) | 3 (2) | MOD-02 | chưa |
| `Floor` | [Floor.sql](Floor.sql) | 4 (3) | MOD-02 | chưa |
| `RoomType` | [RoomType.sql](RoomType.sql) | 3 (2) | MOD-02 | chưa |
| `Room` | [Room.sql](Room.sql) | 5 (4) | MOD-02 | chưa |
| `RoomBlock` | [RoomBlock.sql](RoomBlock.sql) | 4 (3) | MOD-02 | chưa |
| `RoomConnection` | [RoomConnection.sql](RoomConnection.sql) | 2 (1) | MOD-02 | chưa |
| `RoomAdvancedNote` | [RoomAdvancedNote.sql](RoomAdvancedNote.sql) | 2 (1) | MOD-02 | chưa |
| `ServiceType` | [ServiceType.sql](ServiceType.sql) | 3 (2) | MOD-02 | chưa |
| `Service` | [Service.sql](Service.sql) | 6 (5) | MOD-02 | chưa |
| `Product` | [Product.sql](Product.sql) | 4 (3) | MOD-02 | chưa |
| `ProductsService` | [ProductsService.sql](ProductsService.sql) | 2 (1) | MOD-02 | chưa |
| `TaxAndServiceCharge` | [TaxAndServiceCharge.sql](TaxAndServiceCharge.sql) | 2 (1) | MOD-02 | chưa |
| `HotelServiceBinding` | [HotelServiceBinding.sql](HotelServiceBinding.sql) | 2 (1) | MOD-02 | chưa |
| `Warehouse` | [Warehouse.sql](Warehouse.sql) | 3 (2) | MOD-02 | chưa |
| `CommandRequest` | [CommandRequest.sql](CommandRequest.sql) | 1 (0) | Nền tảng | chưa |
| `BatchOperation` | [BatchOperation.sql](BatchOperation.sql) | 4 (3) | Nền tảng | chưa |
| `BatchOperationItem` | [BatchOperationItem.sql](BatchOperationItem.sql) | 2 (1) | Nền tảng | chưa |
| `ContractVersion` | [ContractVersion.sql](ContractVersion.sql) | 1 (0) | Nền tảng | chưa |
| `PartnerGroup` | [PartnerGroup.sql](PartnerGroup.sql) | 3 (2) | MOD-03 | chưa |
| `Partner` | [Partner.sql](Partner.sql) | 7 (6) | MOD-03 | chưa |
| `Customer` | [Customer.sql](Customer.sql) | 6 (5) | MOD-03 | chưa |
| `CustomerChannelConsent` | [CustomerChannelConsent.sql](CustomerChannelConsent.sql) | 2 (1) | MOD-03 | chưa |
| `TicketPriceForDay` | [TicketPriceForDay.sql](TicketPriceForDay.sql) | 4 (3) | MOD-04 | chưa |
| `TicketPriceForHour` | [TicketPriceForHour.sql](TicketPriceForHour.sql) | 5 (4) | MOD-04 | chưa |
| `TicketPriceForHourItem` | [TicketPriceForHourItem.sql](TicketPriceForHourItem.sql) | 2 (1) | MOD-04 | chưa |
| `TicketPriceHourSetting` | [TicketPriceHourSetting.sql](TicketPriceHourSetting.sql) | 2 (1) | MOD-04 | chưa |
| `TicketPriceEALCheckIn` | [TicketPriceEALCheckIn.sql](TicketPriceEALCheckIn.sql) | 5 (4) | MOD-04 | chưa |
| `TicketPriceEALCheckInItem` | [TicketPriceEALCheckInItem.sql](TicketPriceEALCheckInItem.sql) | 2 (1) | MOD-04 | chưa |
| `TimeSystem` | [TimeSystem.sql](TimeSystem.sql) | 2 (1) | MOD-11 | chưa |
| `NightAuditLog` | [NightAuditLog.sql](NightAuditLog.sql) | 3 (2) | MOD-11 | chưa |
| `NightAuditAvailability` | [NightAuditAvailability.sql](NightAuditAvailability.sql) | 2 (1) | MOD-11 | chưa |
| `Reservation` | [Reservation.sql](Reservation.sql) | 10 (9) | MOD-06 | chưa |
| `ReservationRoom` | [ReservationRoom.sql](ReservationRoom.sql) | 6 (5) | MOD-06 | chưa |
| `ReservationRoomPrice` | [ReservationRoomPrice.sql](ReservationRoomPrice.sql) | 4 (3) | MOD-06 | chưa |
| `RoomMoveHistory` | [RoomMoveHistory.sql](RoomMoveHistory.sql) | 6 (5) | MOD-06 | chưa |
| `ReservationRoomCustomer` | [ReservationRoomCustomer.sql](ReservationRoomCustomer.sql) | 3 (2) | MOD-06 | chưa |
| `StayDeclaration` | [StayDeclaration.sql](StayDeclaration.sql) | 9 (8) | MOD-07 | chưa |
| `StayDeclarationHistory` | [StayDeclarationHistory.sql](StayDeclarationHistory.sql) | 2 (1) | MOD-07 | chưa |
| `StayDeclarationExport` | [StayDeclarationExport.sql](StayDeclarationExport.sql) | 2 (1) | MOD-07 | chưa |
| `StayDeclarationSetting` | [StayDeclarationSetting.sql](StayDeclarationSetting.sql) | 2 (1) | MOD-07 | chưa |
| `Transaction` | [Transaction.sql](Transaction.sql) | 10 (9) | MOD-08 | chưa |
| `TransactionItem` | [TransactionItem.sql](TransactionItem.sql) | 4 (3) | MOD-08 | chưa |
| `FolioPageInfo` | [FolioPageInfo.sql](FolioPageInfo.sql) | 2 (1) | MOD-08 | chưa |
| `FolioSetting` | [FolioSetting.sql](FolioSetting.sql) | 2 (1) | MOD-08 | chưa |
| `PartnerReceipt` | [PartnerReceipt.sql](PartnerReceipt.sql) | 5 (4) | MOD-08 | chưa |
| `PartnerReceiptAllocation` | [PartnerReceiptAllocation.sql](PartnerReceiptAllocation.sql) | 3 (2) | MOD-08 | chưa |
| `Shift` | [Shift.sql](Shift.sql) | 6 (5) | MOD-10 | chưa |
| `ShiftOpeningEdit` | [ShiftOpeningEdit.sql](ShiftOpeningEdit.sql) | 2 (1) | MOD-10 | chưa |
| `ShiftCloseRequest` | [ShiftCloseRequest.sql](ShiftCloseRequest.sql) | 4 (3) | MOD-10 | chưa |
| `ShiftSetting` | [ShiftSetting.sql](ShiftSetting.sql) | 2 (1) | MOD-10 | chưa |
| `ShiftDayCut` | [ShiftDayCut.sql](ShiftDayCut.sql) | 4 (3) | MOD-10 | chưa |
| `ShiftCashMovement` | [ShiftCashMovement.sql](ShiftCashMovement.sql) | 3 (2) | MOD-10 | chưa |
| `ShiftDefinition` | [ShiftDefinition.sql](ShiftDefinition.sql) | 3 (2) | MOD-10 | chưa |
| `StockMovement` | [StockMovement.sql](StockMovement.sql) | 9 (8) | MOD-12 | chưa |
| `StockCount` | [StockCount.sql](StockCount.sql) | 3 (2) | MOD-12 | chưa |
| `StockCountLine` | [StockCountLine.sql](StockCountLine.sql) | 4 (3) | MOD-12 | chưa |
| `StockSetting` | [StockSetting.sql](StockSetting.sql) | 2 (1) | MOD-12 | chưa |
| `StockTransfer` | [StockTransfer.sql](StockTransfer.sql) | 5 (4) | MOD-12 | chưa |
| `StockReceipt` | [StockReceipt.sql](StockReceipt.sql) | 3 (2) | MOD-12 | chưa |
| `Complaint` | [Complaint.sql](Complaint.sql) | 10 (9) | MOD-13 | chưa |
| `EInvoice` | [EInvoice.sql](EInvoice.sql) | 12 (11) | MOD-09 | chưa |
| `EInvoiceItem` | [EInvoiceItem.sql](EInvoiceItem.sql) | 3 (2) | MOD-09 | chưa |
| `EInvoiceItemSource` | [EInvoiceItemSource.sql](EInvoiceItemSource.sql) | 4 (3) | MOD-09 | chưa |
| `EInvoiceReservation` | [EInvoiceReservation.sql](EInvoiceReservation.sql) | 4 (3) | MOD-09 | chưa |
| `EInvoiceTaxSummary` | [EInvoiceTaxSummary.sql](EInvoiceTaxSummary.sql) | 2 (1) | MOD-09 | chưa |
| `EInvoiceProviderRef` | [EInvoiceProviderRef.sql](EInvoiceProviderRef.sql) | 2 (1) | MOD-09 | chưa |
| `EInvoiceProviderConfig` | [EInvoiceProviderConfig.sql](EInvoiceProviderConfig.sql) | 2 (1) | MOD-09 | chưa |
| `EInvoiceProviderConfigValue` | [EInvoiceProviderConfigValue.sql](EInvoiceProviderConfigValue.sql) | 2 (1) | MOD-09 | chưa |
| `EInvoiceSetting` | [EInvoiceSetting.sql](EInvoiceSetting.sql) | 2 (1) | MOD-09 | chưa |
| `EInvoiceTaxRateMap` | [EInvoiceTaxRateMap.sql](EInvoiceTaxRateMap.sql) | 2 (1) | MOD-09 | chưa |
| `EInvoiceProviderLog` | [EInvoiceProviderLog.sql](EInvoiceProviderLog.sql) | 3 (2) | MOD-09 | chưa |
| `EInvoiceTaxLookupSource` | [EInvoiceTaxLookupSource.sql](EInvoiceTaxLookupSource.sql) | 2 (1) | MOD-09 | chưa |
| `NotificationTemplate` | [NotificationTemplate.sql](NotificationTemplate.sql) | 3 (2) | MOD-14 | chưa |
| `NotificationRule` | [NotificationRule.sql](NotificationRule.sql) | 3 (2) | MOD-14 | chưa |
| `NotificationBatchItem` | [NotificationBatchItem.sql](NotificationBatchItem.sql) | 6 (5) | MOD-14 | chưa |
| `NotificationHotelSetting` | [NotificationHotelSetting.sql](NotificationHotelSetting.sql) | 2 (1) | MOD-14 | chưa |
| `NotificationLog` | [NotificationLog.sql](NotificationLog.sql) | 8 (7) | MOD-14 | chưa |
| `NotificationScheduleState` | [NotificationScheduleState.sql](NotificationScheduleState.sql) | 2 (1) | MOD-14 | chưa |
| `NotificationAlertSeen` | [NotificationAlertSeen.sql](NotificationAlertSeen.sql) | 2 (1) | MOD-14 | chưa |
| `ChannelChange` | [ChannelChange.sql](ChannelChange.sql) | 2 (1) | MOD-16 | chưa |
| `ChannelConnection` | [ChannelConnection.sql](ChannelConnection.sql) | 3 (2) | MOD-16 | chưa |
| `ChannelConnectionState` | [ChannelConnectionState.sql](ChannelConnectionState.sql) | 2 (1) | MOD-16 | chưa |
| `ChannelRoomMap` | [ChannelRoomMap.sql](ChannelRoomMap.sql) | 3 (2) | MOD-16 | chưa |
| `ChannelSyncLog` | [ChannelSyncLog.sql](ChannelSyncLog.sql) | 3 (2) | MOD-16 | chưa |
| `ChannelOrder` | [ChannelOrder.sql](ChannelOrder.sql) | 4 (3) | MOD-16 | chưa |
| `ChannelOrderEvent` | [ChannelOrderEvent.sql](ChannelOrderEvent.sql) | 2 (1) | MOD-16 | chưa |

<!-- Mỗi bảng một dòng, đúng định dạng (công cụ đọc bằng regex ở cột 1–2):
| `Order` | [Order.sql](Order.sql) | 3 (2) | #1 Order | chưa |
-->
