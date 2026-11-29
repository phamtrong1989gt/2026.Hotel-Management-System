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

Bảng giá thuê theo giờ của MỘT khách sạn: tiêu đề (loại phòng × nhóm nguồn khách, tối đa một tiêu đề bật), mốc giờ với bảy giá theo thứ, tham số giá giờ của khách sạn; dịch vụ tra giá giờ cho module khác (F-04-02).

## Đã sinh và đã vibe

| Lớp | Sinh bởi bộ sinh | Thêm bằng vibe |
|---|---|---|
| Spec | PRD · module · model · api · screens · flow (2026-11-27) | — |
| BE | tiêu đề + tham số giờ có sẵn model (thêm 2 hàm repository) · mốc (model, cấu hình, repository) · 3 dịch vụ + tra giá giờ · controller 19 action · script sso-084 (cấp quyền sso-086; đã chạy trên HMS.SSO 2026-11-28, điều phối chạy) | — |
| FE | `features/main/ticket-price-for-hour/`: danh sách + dải tham số · hộp tiêu đề + lưới mốc · hộp mốc · hộp tham số + cảnh báo · i18n vi / en (2026-11-28) | — |
| Test | `Modules/TicketPriceForHour/` (SQLite + dịch vụ thật) · FE node `scripts/tests/ticket-price-for-hour-{util,wiring}.test.mjs` | — |

Vibe 2026-11-28: R-04-02-48 — ô Tên chưa sửa của hộp tiêu đề lấy giá trị mới nhất (`decideName` trong `features/shared/rate-price.util.ts`); ghi chép các điểm giao diện dev chấp nhận.

## Điểm nối dùng chung đã sửa

- `BE/Modules/App.Modules.PMS/PmsModule.cs` — khối «F-04-02 Giá theo giờ» (6 đăng ký; không đăng ký lại repository tiêu đề và tham số giờ).
- `BE/Modules/App.Modules.PMS/Persistence/IPmsDbContext.cs` — `DbSet<TicketPriceForHourItem>`.
- `BE/Modules/App.Modules.PMS/Application/PmsMappingProfile.cs` — khối 2 ánh xạ.
- `BE/Modules/App.Modules.PMS/README.md` — 2 dòng bảng «Hiện có gì».
- `BE/Tests/App.Tests.PMS/Architecture/AppLogObjectIdRulesTests.cs` — một dòng Allow cho dịch vụ mốc.
- `FE/src/app/features/main/main.routes.ts` — khối «module 22» (một route `ticket-price-for-hour`).
- Tách dùng chung `Persistence/{AccentInsensitiveSearch,ConcurrentWriteConflict}.cs`; sửa theo ở #23: `TicketPriceEALCheckInRepository.cs` (NameContains gọi hàm chung), `TicketPriceEALCheckInService.cs` (bộ lọc catch), xoá `TicketPriceEALConflict.cs`, test `TicketPriceEarlyLateHeaderTests.cs`.

- Dùng chung với #23 (giá theo ngày không dùng): `BE/Modules/App.Modules.PMS/Application/{RatePriceRules,RatePriceChangeLog}.cs` (hàm số giờ tính, miền giá, nhãn / dòng nhật ký cờ Hoạt động) và `FE/src/app/features/shared/rate-price.util.ts` (ô giá, thân lệnh Sửa, quyết định công tắc Hoạt động trên dữ liệu vừa đọc lại, tiêu đề bật khác, cảnh báo giá); sửa các tệp này phải chạy test của CẢ HAI module.

## Việc còn mở

- Nợ ghi ở `backlog.md`; điểm chờ coder chốt ở `decisions.md` (#11).
