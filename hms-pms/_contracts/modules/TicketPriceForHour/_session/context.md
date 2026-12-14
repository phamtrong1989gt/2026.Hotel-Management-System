---
module: TicketPriceForHour
project: PMS          # App.Modules.PMS
feModule: main        # features/main/ticket-price-for-hour
# scope = glob (từ gốc 1.DzonAI) của DẤU VÂN TAY fp — chuẩn §4. Luôn loại: _session/**, logs/**, bin/**, obj/**, node_modules/**. Dòng bắt đầu `!` = glob LOẠI TRỪ (vd tệp tên ghép của module khác lọt vào `*{M}*`)
# (Khối dưới chỉ là MẪU: `module-session-tool init` GHI ĐÈ bằng scope sinh từ tên module + mọi entity trong model.yaml. Tệp dùng chung / DTO tên riêng thêm tay; kiểm: `scope-gaps`.)
scope:
  - _contracts/modules/TicketPriceForHour/**
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*TicketPriceForHour*
  - src/Apps/PMS/BE/Tests/App.Tests.PMS/Modules/TicketPriceForHour/**
  - src/Apps/PMS/BE/App.Api.PMS/Export/TicketPriceForHour/**
  - src/Apps/PMS/FE/src/app/features/main/ticket-price-for-hour/**
  - src/Apps/PMS/BE/Tests/App.Tests.PMS/Modules/TicketPriceForHour/**
  - src/Apps/PMS/FE/scripts/tests/ticket-price-for-hour-*.test.mjs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*TicketPriceHourSetting*
  - src/Apps/PMS/scripts/sql/*ticket-price-for-hour*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*HourPrice*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/Application/RatePriceRules.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/Application/RatePriceChangeLog.cs
  - src/Apps/PMS/FE/src/app/features/shared/rate-price.util.ts
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/Persistence/AccentInsensitiveSearch.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/Persistence/ConcurrentWriteConflict.cs
---

# Context — TicketPriceForHour

## Ý nghĩa module

Bảng giá thuê theo giờ của MỘT khách sạn: bảng giá (loại phòng × nhóm đối tác, tối đa một bảng đang áp dụng), mốc giờ với bảy giá theo thứ, tham số giá giờ của khách sạn; dịch vụ tra giá giờ cho module khác (F-04-02).

## Đã sinh và đã vibe

| Lớp | Sinh bởi bộ sinh | Thêm bằng vibe |
|---|---|---|
| Spec | PRD · module · model · api · screens · flow (2026-11-27) | — |
| BE | tiêu đề + tham số giờ có sẵn model · mốc (model, cấu hình, repository) · dịch vụ + tra giá giờ · script sso-084 (cấp quyền sso-086; đã chạy trên HMS.SSO 2026-11-28) | 2026-12-13: controller còn 5 action (xem dưới), API cũ đã gỡ |
| FE | (bản đầu 2026-11-28: danh sách + hộp — ĐÃ THAY) | 2026-12-13…14: trang 2 cột `features/main/ticket-price-for-hour/` |
| Test | `Modules/TicketPriceForHour/` (SQLite + dịch vụ thật) · FE node `scripts/tests/ticket-price-for-hour-{util,wiring}.test.mjs` | — |

Vibe 2026-12-13 (dev chốt trên bản mẫu, `ui-design.md`): màn thật là MỘT trang 2 cột `features/main/ticket-price-for-hour/` (`ticket-price-for-hour.component.*` + `parts/tpfh-{price-board,room-list,setting-fields}` + `setting/`), thay danh sách + hộp tiêu đề + hộp mốc; BE còn 5 action: `GetBoard` · `SaveTable` · `DeleteTable` · `GetSetting` · `SaveSetting` (lưu cả bảng một giao dịch: `TicketPriceForHourService.{Save,Delete,Read}.cs`); API cũ đã gỡ. Quyết định #44…#49, #54 (sắp bật bảng thì đọc lại `GetBoard` rồi mới hỏi). Đã commit + push: `f37f9df`, `6f13b27`.

Chỉnh UI 2026-12-13…14 (#50…#52): loại phòng là tab dọc kiểu Folio (chỉ tên + biểu tượng trạng thái), ô «Nhóm đối tác» đầu cột đó; lưới đầu bảng tô màu, viền mảnh, cột «Số giờ» 84px; ô sai chỉ viền đỏ, câu lỗi ở chân thẻ; ≤ 1100px tab thành hàng ngang. Đang chạy được: đường `/manage/<vai trò>/ticket-price-for-hour`.

Vibe 2026-11-28 (lịch sử): R-04-02-48 ở hộp tiêu đề cũ (`decideName`) — hộp và hàm đã gỡ; nay cả bảng khoá theo `UpdatedDate`.

## Điểm nối dùng chung đã sửa

- `BE/Modules/App.Modules.PMS/PmsModule.cs` — khối «F-04-02 Giá theo giờ» (5 đăng ký; không đăng ký lại repository tiêu đề và tham số giờ).
- `BE/Modules/App.Modules.PMS/Persistence/IPmsDbContext.cs` — `DbSet<TicketPriceForHourItem>`.
- `BE/Modules/App.Modules.PMS/Application/PmsMappingProfile.cs` — khối 2 ánh xạ.
- `BE/Modules/App.Modules.PMS/README.md` — 2 dòng bảng «Hiện có gì».
- `FE/src/app/features/main/main.routes.ts` — khối «module 22» (một route `ticket-price-for-hour`, có `canDeactivate` hỏi khi còn giá chưa lưu).
- `FE/src/app/features/shared/screen-snapshot.util.ts` — bản chụp hiện ngay khi mở lại màn (dùng chung, màn này gọi).
- Tách dùng chung `Persistence/{AccentInsensitiveSearch,ConcurrentWriteConflict}.cs`; sửa theo ở #23: `TicketPriceEALCheckInRepository.cs` (NameContains gọi hàm chung), `TicketPriceEALCheckInService.cs` (bộ lọc catch), xoá `TicketPriceEALConflict.cs`, test `TicketPriceEarlyLateHeaderTests.cs`.

- Dùng chung với #23 (giá theo ngày không dùng): `BE/Modules/App.Modules.PMS/Application/{RatePriceRules,RatePriceChangeLog}.cs` (hàm số giờ tính, miền giá, nhãn / dòng nhật ký cờ Hoạt động) và `FE/src/app/features/shared/rate-price.util.ts` (bảy trường giá, miền giá, kiểm ô, cảnh báo giá bất thường / bằng 0); sửa các tệp này phải chạy test của CẢ HAI module.

## Việc còn mở

- Nợ ghi ở `backlog.md`; không còn điểm chờ coder chốt trong `decisions.md`.
