---
module: OperationsReport
project: PMS          # App.Modules.PMS
feModule: main        # features/main/operations-report
# scope = glob (từ gốc 1.DzonAI) của DẤU VÂN TAY fp — chuẩn §4. Luôn loại: _session/**, logs/**, bin/**, obj/**, node_modules/**. Dòng bắt đầu `!` = glob LOẠI TRỪ (vd tệp tên ghép của module khác lọt vào `*{M}*`)
# Root kỹ thuật ReservationRoom là của Reservation (#28) — KHÔNG đưa `*ReservationRoom*` vào scope (dấu vân tay sẽ đổi theo Reservation).
scope:
  - _contracts/modules/OperationsReport/**
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*OperationsReport*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/Domain/EOperationsDataState.cs
  - src/Apps/PMS/BE/Tests/App.Tests.PMS/Modules/OperationsReport/**
  - src/Apps/PMS/BE/App.Api.PMS/Export/OperationsReport/**
  - src/Apps/PMS/FE/src/app/features/main/operations-report/**
  - src/Apps/PMS/scripts/sql/*operations-report*
---

# Context — OperationsReport

## Ý nghĩa module

Báo cáo vận hành (MOD-15, module #47 — A-128): sáu báo cáo CHỈ ĐỌC của MỘT khách sạn — Sổ công nợ đang mở (Guest Ledger / Tiền cọc nhận trước / City Ledger — F-15-05), Khách đến và đi (F-15-06), Báo cáo nhanh cuối ngày (F-15-07), Tồn kho (F-15-09), Dashboard của quản lý (F-15-10), Kiểm soát nội bộ (F-15-12). Module KHÔNG sở hữu bảng, không lưu số liệu; mọi số tính khi đọc qua repository có phạm vi và khung nhìn của module chủ (VW-01 / 02 / 06 / 09 / 13 / 15 / 20 / 22).

## Đã sinh và đã vibe

| Lớp | Sinh bởi bộ sinh | Thêm bằng vibe |
|---|---|---|
| Spec | PRD (định nghĩa chỉ số §3) · module · model (root ReservationRoom shared) · api (16 endpoint) · screens (6 màn + 4 hộp) (pt-dev 2026-12-01, làm tay — module không bảng) | — |
| BE | Controller OperationsReport · IOperationsReportService + OperationsReportService (.Data / .Context / .Ledger / .Arrival / .Flash / .Stock / .Dashboard / .Control / .Output) · OperationsReportRules · OperationsReportMath · lệnh / DTO · 2 enum Domain · cấu hình Xuất · sso-112 | — |
| FE | chưa (lượt 2/2) | — |
| Test | Modules/OperationsReport (Rig · Math · Reports · Output · Permission · Wiring) | — |

## Điểm nối dùng chung đã sửa

- `BE/Modules/App.Modules.PMS/PmsModule.cs` — khối «MOD-15 · Báo cáo vận hành (OperationsReport; module #47)»: `AddRoleService<IOperationsReportService, OperationsReportService>` (giữ khoá tệp).
- `scripts/sql/README.md` — một dòng cho `2026-12-01_sso-112_operations-report.sql` (giữ khoá tệp).
- `BE/App.Api.PMS/Export/OperationsReport/*/export.json` — tệp cấu hình cột MỚI (không sửa tệp có sẵn).

## Việc còn mở

- FE lượt 2 (M1–M10, route operations-report) · UI/UX Dashboard HOÃN (DEV CHỐT 3) · decisions #3 chờ coder chốt · GAPS VW-03 / VW-05 / VW-13 dạng tổng gom và tiêu đề / trang tính thứ hai của tệp Xuất (decisions #5, #16) — chi tiết ở `backlog.md`.
