---
module: GuestReport
project: PMS          # App.Modules.PMS
feModule: main        # features/main/guest-report
# scope = glob (từ gốc 1.DzonAI) của DẤU VÂN TAY fp — chuẩn §4. Luôn loại: _session/**, logs/**, bin/**, obj/**, node_modules/**. Dòng bắt đầu `!` = glob LOẠI TRỪ (vd tệp tên ghép của module khác lọt vào `*{M}*`)
# Root kỹ thuật ReservationRoom là của Reservation (#28) — KHÔNG đưa `*ReservationRoom*` vào scope (dấu vân tay sẽ đổi theo Reservation).
scope:
  - _contracts/modules/GuestReport/**
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*GuestReport*
  - src/Apps/PMS/BE/Tests/App.Tests.PMS/Modules/GuestReport/**
  - src/Apps/PMS/BE/App.Api.PMS/Export/GuestReport/**
  - src/Apps/PMS/FE/src/app/features/main/guest-report/**
  - src/Apps/PMS/FE/scripts/tests/guest-report-*
  - src/Apps/PMS/scripts/sql/*guest-report*
---

# Context — GuestReport

## Ý nghĩa module

Báo cáo khách (MOD-15, module #48 — A-133): sáu báo cáo CHỈ ĐỌC của MỘT khách sạn cho Quản lý khách sạn và Chủ sở hữu — khách theo quốc tịch / hạng (F-15-14), tỷ lệ huỷ và NoShow (F-15-15), số đêm và số khách trung bình (F-15-16), danh sách dịch vụ sử dụng (F-15-17), thanh toán của khách (F-15-18), báo cáo theo đơn + hộp chi tiết (F-15-19). Module KHÔNG sở hữu bảng, không lưu số liệu; mọi số tính khi đọc từ phòng-đơn, dòng khách, hồ sơ khách (VW-09 cột Mod15), sổ giao dịch, bill (VW-22) và công nợ đối tác (VW-20).

## Đã sinh và đã vibe

| Lớp | Sinh bởi bộ sinh | Thêm bằng vibe |
|---|---|---|
| Spec | PRD · module · model · api (12 endpoint) · screens (6 màn + 1 hộp) (pt-dev 2026-12-01, làm tay — module không bảng) | — |
| BE | Controller GuestReport · IGuestReportService + GuestReportService (.Data / .Context / .Guests / .Cancel / .Stay / .ServiceUsage / .Payments / .Orders / .Output) · GuestReportRules · GuestReportMath · lệnh / DTO · cấu hình Xuất · sso-114 | — |
| FE | features/main/guest-report (model · service 12 endpoint · util · parts/ lớp nền trang + thanh chọn 6 báo cáo + hàng lọc + cột + khung in · 6 trang M1–M6 · hộp M7 · i18n vi/en) + 6 route (pt-dev 2026-12-01, lượt 2/2; nợ UI ở ../ui-debt.md) | — |
| Test | Modules/GuestReport (Rig · Math · Reports · Output · Binding · Permission · Wiring) · FE scripts/tests/guest-report-util.test.mjs + guest-report-wiring.test.mjs | — |

## Điểm nối dùng chung đã sửa

- `BE/Modules/App.Modules.PMS/PmsModule.cs` — khối «MOD-15 · Báo cáo khách (GuestReport; module #48)»: `AddRoleService<IGuestReportService, GuestReportService>` (giữ khoá tệp).
- `scripts/sql/README.md` — một dòng cho `2026-12-01_sso-114_guest-report.sql` (giữ khoá tệp).
- `FE/src/app/features/main/main.routes.ts` — khối «module 48 GuestReport» (6 route `guest-report`, `guest-report/cancel-no-show` · `stay-length` · `service-usage` · `payments` · `orders`; giữ khoá tệp).
- `BE/App.Api.PMS/Export/GuestReport/*/export.json` — tệp cấu hình cột MỚI (không sửa tệp có sẵn; csproj chép mọi `Export\**\export.json` bằng một dòng chung).

## Việc còn mở

- UI/UX HOÃN (DEV CHỐT 8 — ../ui-debt.md) · GAPS VW-03 / VW-05 dạng tổng gom, VW-20 theo đơn, tiêu đề tệp Xuất — chi tiết ở `backlog.md` / `decisions.md`.
