---
module: TicketPriceEarlyLate
project: PMS          # App.Modules.PMS
feModule: main        # features/main/ticket-price-early-late
# scope = glob (từ gốc 1.DzonAI) của DẤU VÂN TAY fp — chuẩn §4. Luôn loại: _session/**, logs/**, bin/**, obj/**, node_modules/**. Dòng bắt đầu `!` = glob LOẠI TRỪ (vd tệp tên ghép của module khác lọt vào `*{M}*`)
# (Khối dưới chỉ là MẪU: `module-session-tool init` GHI ĐÈ bằng scope sinh từ tên module + mọi entity trong model.yaml. Tệp dùng chung / DTO tên riêng thêm tay; kiểm: `scope-gaps`.)
scope:
  - _contracts/modules/TicketPriceEarlyLate/**
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*TicketPriceEarlyLate*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*TicketPriceEALCheckIn*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*TicketPriceEAL*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*EarlyLatePrice*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/Persistence/AccentInsensitiveSearch.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/Persistence/ConcurrentWriteConflict.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/Application/RatePriceRules.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/Application/RatePriceChangeLog.cs
  - src/Apps/PMS/FE/src/app/features/shared/rate-price.util.ts
  - src/Apps/PMS/BE/Tests/App.Tests.PMS/Modules/TicketPriceEarlyLate/**/*TicketPriceEarlyLate*
  - src/Apps/PMS/BE/Tests/App.Tests.PMS/Modules/TicketPriceEarlyLate/**/*TicketPriceEALCheckIn*
  - src/Apps/PMS/BE/App.Api.PMS/Export/TicketPriceEarlyLate/**
  - src/Apps/PMS/FE/src/app/features/main/ticket-price-early-late/**
  - src/Apps/PMS/BE/Tests/App.Tests.PMS/Modules/TicketPriceEarlyLate/**
  - src/Apps/PMS/FE/scripts/tests/ticket-price-early-late-*.test.mjs
  - src/Apps/PMS/scripts/sql/*ticket-price-early-late*
---

# Context — TicketPriceEarlyLate

## Ý nghĩa module

Phụ phí đến sớm và về muộn của MỘT khách sạn: tiêu đề (loại phòng × nhóm nguồn khách, tối đa một tiêu đề bật), mốc giờ lệch hai loại với bảy giá theo thứ; dịch vụ tra phụ phí cho module khác (F-04-03).

## Đã sinh và đã vibe

| Lớp | Sinh bởi bộ sinh | Thêm bằng vibe |
|---|---|---|
| Spec | PRD · module · model · api · screens · flow (2026-11-27) | — |
| BE | entity gốc có sẵn (thêm 2 hàm repository) · mốc + tham số giờ (model, cấu hình, repository) · 2 dịch vụ + tra phụ phí · controller 17 action · script sso-085 (cấp quyền sso-086; đã chạy trên HMS.SSO 2026-11-28, điều phối chạy) | — |
| FE | `features/main/ticket-price-early-late/` 13 tệp (list · hộp tiêu đề hai tab · lưới mốc · hộp mốc · util · i18n) | — |
| Test | BE `Modules/TicketPriceEarlyLate/` (SQLite + dịch vụ thật) · FE `scripts/tests/ticket-price-early-late-{util,wiring}.test.mjs` | — |

Vibe 2026-11-28: R-04-03-47 — ô Tên chưa sửa của hộp tiêu đề lấy giá trị mới nhất (`decideName` trong `features/shared/rate-price.util.ts`); ghi chép các điểm giao diện dev chấp nhận.

## Điểm nối dùng chung đã sửa

- `BE/Modules/App.Modules.PMS/PmsModule.cs` — khối «F-04-03 Phụ phí» (6 dòng đăng ký) trước `return services`.
- `BE/Modules/App.Modules.PMS/Persistence/IPmsDbContext.cs` — 2 `DbSet`: `TicketPriceEALCheckInItems`, `TicketPriceHourSettings`.
- `BE/Modules/App.Modules.PMS/Application/PmsMappingProfile.cs` — khối ánh xạ đọc (2 cặp).
- `BE/Modules/App.Modules.PMS/README.md` — 1 dòng bảng «Hiện có gì».
- `BE/Tests/App.Tests.PMS/Architecture/AppLogObjectIdRulesTests.cs` — thêm `Allow` (mốc ghi nhật ký theo cha).
- `BE/Modules/App.Modules.PMS/Persistence/{I,}TicketPriceEALCheckInRepository.cs` (module #10 tạo) — thêm `CountByStatusAsync`, `NameContains`.
- Dùng nguyên: `Application/Events/RatePriceChangedEvent.cs` (module #21 tạo).
- Dùng CHUNG với #22 giá theo giờ (sửa ở đây phải chạy test cả hai module): `Application/RatePriceRules.cs` (miền giá, số giờ tính, giờ thiếu mốc) · `Application/RatePriceChangeLog.cs` (dòng nhật ký cờ Hoạt động). Vòng sửa 2026-11-28 đổi đúng chỗ gọi ở `HourPriceLookup.cs`, `TicketPriceForHour{Rules,ChangeLog,Service.Batch,Service.Helpers}.cs`.
- `FE/src/app/features/main/main.routes.ts` — khối «module 23 TicketPriceEarlyLate» (route `ticket-price-early-late`).
- Bảng của #22 do module này tạo (chỉ model + repository, KHÔNG xoá khi gỡ #23 nếu #22 đã dùng): `Domain/TicketPriceHourSetting.cs` (+ `EHourTierMode`), `Persistence/{I,}TicketPriceHourSettingRepository.cs`, `Persistence/Configurations/TicketPriceHourSettingConfiguration.cs`.

## Việc còn mở

- Nợ UI/UX M2 (`backlog.md`); script `sso-085` / `sso-086` đã chạy trên HMS.SSO 2026-11-28; xem màn bằng mắt.
