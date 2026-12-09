---
module: Partner
project: PMS          # App.Modules.PMS
feModule: main        # features/main/partner
# scope = glob (từ gốc 1.DzonAI) của DẤU VÂN TAY fp — chuẩn §4. Luôn loại: _session/**, logs/**, bin/**, obj/**, node_modules/**. Dòng bắt đầu `!` = glob LOẠI TRỪ (tệp của PartnerGroup / PartnerReceipt lọt vào `*Partner*`).
scope:
  - _contracts/modules/Partner/**
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*Partner*
  - !src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*PartnerGroup*
  - !src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*PartnerReceipt*
  - src/Apps/PMS/BE/Tests/App.Tests.PMS/Modules/Partner/**
  - src/Apps/PMS/BE/App.Api.PMS/Export/Partner/**
  - src/Apps/PMS/FE/src/app/features/main/partner/**
  - src/Apps/PMS/FE/scripts/tests/partner.*
  - src/Apps/PMS/scripts/sql/*sso-079_partner.sql
---

# Context — Partner

## Ý nghĩa module

Đối tác (bên đặt / bên chịu trách nhiệm giá, người mua hoá đơn) của MỘT khách sạn cho Quản trị viên, kèm đối tác mặc định «Khách lẻ» (`IsDefault` do hệ thống đặt khi tạo mã `KHACH_LE`). THEO KHÁCH SẠN (`HotelId` từ vai trò — A-83); xem khách sạn khác CHỈ ĐỌC, xuất / ghi khách sạn khác ⇒ 403. Một đường Thêm duy nhất `IPartnerService.Create` (module #20 Customer gọi lại); VW-09 phần đối tác = `IPartnerDirectory`. Nguồn: PRD.md §0 + §12, prep-prompt.md (dev chốt 2026-11-26), F-03-02.

## Đã sinh và đã vibe

| Lớp | Sinh bởi bộ sinh | Thêm bằng vibe |
|---|---|---|
| Spec | PRD.md + module / model / api / screens.yaml + prep-prompt.md, 2026-11-26 (18 action; 1 màn danh sách + 1 hộp form + 2 hộp bespoke M3 / M4). | — |
| BE | pt-dev 2026-11-26 vào `App.Modules.PMS`: `PartnerService` (4 tệp partial) · `PartnerRules` · `PartnerReferenceCounts` · `IPartnerDirectory` / `PartnerDirectory` · `PartnerImportService` · `PartnerController` (18 endpoint) · lệnh / DTO · `export.json` · script SSO `sso-079`. Model / EF / repository `Partner` có sẵn từ #18. | — |
| FE | pt-dev 2026-11-26 `features/main/partner` (danh sách M1 · hộp M2 · M3 hộp xác nhận chuẩn · M4 `duplicate/` · model / service / util · i18n vi, en); route `partner`. | — |
| Test | `Modules/Partner`: 1 bảng quyền R67 + 2 ca Nhập / Xuất (hai lượt nhập giống nhau; xuất: tên nhóm + chặn khách sạn khác) + 4 ca cách ly / bảo vệ khi xoá (`PartnerIsolationTests`) + 7 ca khoá lạc quan / nhật ký từng trường / Serializable / bế tắc / Next(ctx.Now) / trần đọc chéo (`PartnerStampAndIsolationTests`, 2026-12-03) + giàn `PartnerServiceRig`. FE: `partner.util.test.mjs` 18 ca · `partner.wiring.test.mjs` 13 ca. | — |

## Điểm nối dùng chung đã sửa

- `BE/Modules/App.Modules.PMS/PmsModule.cs` — khối «MOD-03 · F-03-02 Đối tác»: `IPartnerService`, `IPartnerDirectory`, `PartnerImportService` (keyed "Partner").
- `BE/Modules/App.Modules.PMS/Application/PmsMappingProfile.cs` — khối «Partner» (4 cặp ánh xạ).
- `BE/Modules/App.Modules.PMS/Persistence/{IPartnerRepository,PartnerRepository}.cs` — thêm `ICrossHotelReadRepository<Partner>` + `CountByStatusAsync`.
- `BE/Modules/App.Modules.PMS/Persistence/{IReservationRepository,ReservationRepository,IPartnerReceiptRepository,PartnerReceiptRepository}.cs` — CHỈ THÊM `CountByPartnerAsync`.
- `BE/Modules/App.Modules.PMS/README.md` + `BE/Tests/App.Tests.PMS/README.md` — hàng «Hiện có gì» + mục test của module.
- `FE/src/app/features/main/main.routes.ts` — khối `module 19 Partner` (route `partner`).

## Việc còn mở

- **Rà FE độc lập** (`/fe-review Module: Partner`) và xem trên trình duyệt.
- **Dev chạy script SSO** `scripts/sql/2026-11-26_sso-079_partner.sql` rồi cấp quyền `Partner/*`.
- **Chờ coder chốt:** không còn (decisions #5–#7 chốt theo mã 2026-12-03).
- **Điều phối gỡ `Partner/Detail`** trên CSDL SSO (script sso-079 đã bỏ, khối gỡ ở cuối tệp).
- **Đợt 2026-12-03 (A-142):** khoá lạc quan Sửa + Serializable Xoá đơn / Xoá lô + trần đọc chéo 1000 + FE đổi khách sạn — xem decisions #25–#29; test `PartnerStampAndIsolationTests`.
- **Chưa kiểm:** SQL Server thật (collation, `LOWER` trên chữ có dấu) · pipeline MVC thật · trình duyệt.
