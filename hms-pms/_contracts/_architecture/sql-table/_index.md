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
| `BatchOperation` | [BatchOperation.sql](BatchOperation.sql) | 3 (2) | Nền tảng | chưa |
| `BatchOperationItem` | [BatchOperationItem.sql](BatchOperationItem.sql) | 1 (0) | Nền tảng | chưa |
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

<!-- Mỗi bảng một dòng, đúng định dạng (công cụ đọc bằng regex ở cột 1–2):
| `Order` | [Order.sql](Order.sql) | 3 (2) | #1 Order | chưa |
-->
