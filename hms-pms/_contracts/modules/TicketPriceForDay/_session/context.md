---
module: TicketPriceForDay
project: PMS          # App.Modules.PMS
feModule: main        # features/main/ticket-price-for-day
# scope = glob (từ gốc 1.DzonAI) của DẤU VÂN TAY fp — chuẩn §4. Luôn loại: _session/**, logs/**, bin/**, obj/**, node_modules/**. Dòng bắt đầu `!` = glob LOẠI TRỪ (vd tệp tên ghép của module khác lọt vào `*{M}*`)
# (Khối dưới chỉ là MẪU: `module-session-tool init` GHI ĐÈ bằng scope sinh từ tên module + mọi entity trong model.yaml. Tệp dùng chung / DTO tên riêng thêm tay; kiểm: `scope-gaps`.)
scope:
  - _contracts/modules/TicketPriceForDay/**
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*TicketPriceForDay*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*DayPrice*
  - src/Apps/PMS/BE/Tests/App.Tests.PMS/Modules/TicketPriceForDay/**/*TicketPriceForDay*
  - src/Apps/PMS/BE/App.Api.PMS/Export/TicketPriceForDay/**
  - src/Apps/PMS/FE/src/app/features/main/ticket-price-for-day/**
  - src/Apps/PMS/BE/Tests/App.Tests.PMS/Modules/TicketPriceForDay/**
  - src/Apps/PMS/FE/scripts/tests/ticket-price-for-day-*.test.mjs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/Application/Events/RatePriceChangedEvent.cs
  - src/Apps/PMS/scripts/sql/*ticket-price-for-day*
---

# Context — TicketPriceForDay

## Ý nghĩa module

Giá phòng từng đêm của từng loại phòng cho một nhóm nguồn khách, của MỘT khách sạn: lưới loại phòng × ngày (Tìm kiếm → Lưu tạm trên màn → Áp dụng), Xoá giá, Sao chép giá có xem trước; dịch vụ tra giá ngày cho module khác (F-04-01).

## Đã sinh và đã vibe

| Lớp | Sinh bởi bộ sinh | Thêm bằng vibe |
|---|---|---|
| Spec | PRD · module · model · api · screens (flow.md không dùng) | 2026-11-28: R-04-01-51 (F-04-01, PRD, api, screens) |
| BE | 45 tệp: 3 enum · 25 tệp Application (dịch vụ 5 phần, phép tính sao chép, tra giá VW-08, đếm tham chiếu DC-12) · 7 command · 9 DTO · controller 6 endpoint | — |
| FE | `features/main/ticket-price-for-day` 10 tệp (trang M1, hộp M2, 2 tệp hàm thuần, i18n vi/en) | — |
| Test | BE `Modules/TicketPriceForDay` 13 tệp · FE 3 tệp `scripts/tests/ticket-price-for-day-*.test.mjs` | 2026-11-28: BE thêm `TicketPriceForDayStoppedRoomTypeTests` (14 tệp, 103 ca) · FE 46 ca |
| SQL | `scripts/sql/2026-11-27_sso-083_ticket-price-for-day.sql` · cấp quyền `2026-11-28_sso-086_hms-cap-quyen-bang-gia.sql` (đã chạy trên HMS.SSO 2026-11-28, điều phối chạy) | — |

## Điểm nối dùng chung đã sửa

- `BE/Modules/App.Modules.PMS/PmsModule.cs` — khối «MOD-04 · F-04-01»: `ITicketPriceForDayService` (AddRoleService), `IDayPriceLookup`, `IDayPriceReferenceCounter` (TryAdd).
- `BE/Modules/App.Modules.PMS/Persistence/Configurations/TicketPriceForDayConfiguration.cs` — `Price` làm concurrency token (R-04-01-25; không đổi lược đồ).
- `BE/Modules/App.Modules.PMS/Application/Events/RatePriceChangedEvent.cs` — tạo mới, DÙNG CHUNG với module bảng giá #22 / #23 (gỡ module này KHÔNG xoá khi module kia còn dùng).
- `FE/src/app/features/main/main.routes.ts` — khối «module 21».

## Việc còn mở

- Script SSO sso-083 (đăng ký) và sso-086 (cấp quyền) đã chạy trên HMS.SSO 2026-11-28 (điều phối chạy).
- Nợ UI/UX M2 Sao chép giá (DEV CHỐT 5); giới hạn trình bày lưới của `g-simple-table` — xem `backlog.md`.
