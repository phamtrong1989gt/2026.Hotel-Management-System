---
module: RevenueReport
project: PMS          # App.Modules.PMS
feModule: main        # features/main/revenue-report
# scope = glob (từ gốc 1.DzonAI) của DẤU VÂN TAY fp — chuẩn §4. Luôn loại: _session/**, logs/**, bin/**, obj/**, node_modules/**. Dòng bắt đầu `!` = glob LOẠI TRỪ (vd tệp tên ghép của module khác lọt vào `*{M}*`)
# Root kỹ thuật Transaction là của Folio (#31) — KHÔNG đưa `*Transaction*` vào scope (dấu vân tay sẽ đổi theo Folio).
scope:
  - _contracts/modules/RevenueReport/**
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*RevenueReport*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/RevenueReconciliation*
  - src/Apps/PMS/BE/Tests/App.Tests.PMS/Modules/RevenueReport/**
  - src/Apps/PMS/BE/App.Api.PMS/Export/RevenueReport/**
  - src/Apps/PMS/FE/src/app/features/main/revenue-report/**
  - src/Apps/PMS/FE/scripts/tests/revenue-report-*.test.mjs
  - src/Apps/PMS/scripts/sql/*revenue-report*
---

# Context — RevenueReport

## Ý nghĩa module

Báo cáo doanh thu (MOD-15, module #46 — A-124): sáu báo cáo CHỈ ĐỌC của MỘT khách sạn cho Lễ tân, Quản lý, Kế toán — Công suất phòng (F-15-01), ADR (F-15-02), RevPAR (F-15-03), Doanh thu theo nhóm dịch vụ (F-15-04), Báo cáo Night Audit (F-15-08), Doanh thu và số đêm theo nhóm nguồn khách / đối tác (F-15-13), Đối chiếu doanh thu và hoá đơn (F-15-11, dựng 2026-12-20 — quyền riêng). Module KHÔNG sở hữu bảng, không lưu số liệu; mọi số tính khi đọc từ sổ giao dịch, phòng-đơn và nhật ký đóng ngày; F-15-11 còn đọc hoá đơn của #34 EInvoice (VW-12, `EInvoiceReservation.IsLocked`).

## Đã sinh và đã vibe

| Lớp | Sinh bởi bộ sinh | Thêm bằng vibe |
|---|---|---|
| Spec | PRD · module · model · api (14 endpoint) · screens (6 màn + 2 hộp) (pt-dev 2026-12-01, làm tay — module không bảng) | F-15-11: api 17 endpoint · screens 9 màn |
| BE | Controller RevenueReport · IRevenueReportService + RevenueReportService (.Context / .Occupancy / .Revenue / .ServiceRevenue / .NightAudit / .Source / .Output) · RevenueReportRules · RevenueReportMath · RevenueReportReader · lệnh / DTO · cấu hình Xuất · sso-110 | F-15-11: `RevenueReportService.Reconciliation` · `RevenueReconciliationWorkbook` · sso-132 |
| FE | chưa (lượt 2/2) | — |
| Test | Modules/RevenueReport (Rig · Math · Reports · Output · Permission · Wiring) | — |

## Điểm nối dùng chung đã sửa

- `BE/Modules/App.Modules.PMS/PmsModule.cs` — khối «MOD-15 · Báo cáo doanh thu (RevenueReport; module #46)»: `AddRoleService<IRevenueReportService, RevenueReportService>` (giữ khoá tệp).
- `scripts/sql/README.md` — một dòng cho `2026-12-01_sso-110_revenue-report.sql` (giữ khoá tệp).
- `BE/App.Api.PMS/Export/RevenueReport/*.json` — tệp cấu hình cột MỚI (không sửa tệp có sẵn).

## Việc còn mở

- FE lượt 2 (M1–M7, M9) · UI/UX bảng điều khiển HOÃN (DEV CHỐT 7) · decisions #3 chờ coder chốt · GAPS VW-03 / VW-05 / VW-14 dạng tổng gom và tiêu đề tệp Xuất (decisions #5, #10) — chi tiết ở `backlog.md`.
