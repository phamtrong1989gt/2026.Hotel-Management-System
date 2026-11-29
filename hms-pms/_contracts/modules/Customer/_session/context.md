---
module: Customer
project: PMS          # App.Modules.PMS
feModule: main        # features/main/customer
# scope = glob (từ gốc 1.DzonAI) của DẤU VÂN TAY fp — chuẩn §4. Luôn loại: _session/**, logs/**, bin/**, obj/**, node_modules/**. Dòng bắt đầu `!` = glob LOẠI TRỪ (vd tệp tên ghép của module khác lọt vào `*{M}*`)
# (Khối dưới chỉ là MẪU: `module-session-tool init` GHI ĐÈ bằng scope sinh từ tên module + mọi entity trong model.yaml. Tệp dùng chung / DTO tên riêng thêm tay; kiểm: `scope-gaps`.)
scope:
  - _contracts/modules/Customer/**
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*Customer*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/Domain/EConsentSource.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/Domain/ENotificationChannel.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/Domain/ConsentSourceCodes.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/NotificationLog*
  - src/Apps/PMS/BE/Tests/App.Tests.PMS/Modules/Customer/**
  - src/Apps/PMS/BE/App.Api.PMS/Export/Customer/**
  - src/Apps/PMS/FE/src/app/features/main/customer/**
  - src/Apps/PMS/scripts/sql/*customer*
---

# Context — Customer

## Ý nghĩa module

Hồ sơ khách (người thực sự ở phòng) của MỘT khách sạn cho lễ tân: xem / tìm / lọc, xem khách sạn khác chỉ đọc, thêm kèm cảnh báo trùng, sửa, xoá hồ sơ tạo nhầm, đồng ý nhận thông báo, tạo đối tác từ khách, xuất / nhập Excel; công bố CMD-04, CMD-09, VW-09, VW-18 cho module khác. Dữ liệu CÁ NHÂN, THEO KHÁCH SẠN. Nguồn: PRD.md §0 + §12, F-03-03, F-03-04.

## Đã sinh và đã vibe

| Lớp | Sinh bởi bộ sinh | Thêm bằng vibe |
|---|---|---|
| Spec | PRD.md · module.yaml · model.yaml · api.yaml (16 action) · screens.yaml (2026-11-26) | A-97: `SearchGuestClasses`; vòng sửa review 2026-11-27 |
| BE | CustomerController (16 endpoint) · CustomerService (4 partial) · CustomerCommands · CustomerDirectory · CustomerExportSource · CustomerImportService · repository + EF cho CustomerChannelConsent, ReservationRoomCustomer, NotificationLog (2026-11-26) | A-97 (hạng khách theo khách sạn); 2026-11-27: nhật ký đối tác chỉ «đã đổi», đếm dòng xuất, khoảng trắng điện thoại |
| FE | `features/main/customer` (M1–M6) + 2 tệp test node (2026-11-26) | 2026-11-27: quyền Partner/Index, cảnh báo mềm đối tác, `autocomplete`, `hotelId` khi Thêm |
| Test | `Tests/App.Tests.PMS/Modules/Customer/` (R67, cách ly, dữ liệu cá nhân, xuất, nhập, luật ghi, đăng ký DI) | — |

## Điểm nối dùng chung đã sửa

- `PmsModule.cs` — khối «MOD-03 · F-03-03 / F-03-04 Khách hàng» (2 repository chi-doc + 1 repository đồng ý, validator, bộ đếm tham chiếu, lệnh, hợp đồng đọc, nguồn xuất, cửa đối tác, dịch vụ, bộ nhập keyed `Customer`) + hàm `AddCustomerPartnerGateway` + `using PTCore.Persistence.Base`; sửa chú thích khối repository khách và dòng doc của lớp.
- `Persistence/IPmsDbContext.cs` — 3 `DbSet` (CustomerChannelConsents, ReservationRoomCustomers, NotificationLogs) + chú thích dòng Customers.
- `Application/PmsMappingProfile.cs` — khối «Customer» (2 ánh xạ chiều đọc).
- `README.md` của module — 2 dòng bảng bố cục + sửa dòng nợ A-84 (b).
- `Tests/App.Tests.PMS/HotelScope/HotelScopeArchitectureTests.cs` — GỠ `Customer` khỏi danh sách nợ «mô hình chỉ đọc» (siết gate, không nới).
- Mô hình do module khác tạo trước, nay module này sở hữu và đã sửa: `Domain/Customer.cs` (`IHotelScoped`, `[CategoryEnum]`), `Persistence/{I,}CustomerRepository.cs` (repository có phạm vi), `Configurations/CustomerConfiguration.cs` (`UpdatedDate` mốc đồng thời) — GuestClass (#1) dùng repository này để đếm trong khách sạn đang mở (đúng từ A-97).
- FE: `FE/src/app/features/main/main.routes.ts` — khối route của module 20 (`customer`).

## Việc còn mở

- FE chưa chạy trên trình duyệt · seed SSO `sso-081` (dev chạy) · bảng vật lý `CustomerChannelConsent`, `ReservationRoomCustomer`, `NotificationLog`, `Customer` ở CSDL Operational.
- Quyết định chờ coder ở `decisions.md`; nợ / đề xuất lõi ở `backlog.md`.
