---
module: EInvoiceLog
project: PMS          # App.Modules.PMS
feModule: main        # features/main/e-invoice-log
# scope = glob (từ gốc 1.DzonAI) của DẤU VÂN TAY fp — chuẩn §4. Luôn loại: _session/**, logs/**, bin/**, obj/**, node_modules/**. Dòng bắt đầu `!` = glob LOẠI TRỪ (vd tệp tên ghép của module khác lọt vào `*{M}*`)
# (Khối dưới chỉ là MẪU: `module-session-tool init` GHI ĐÈ bằng scope sinh từ tên module + mọi entity trong model.yaml. Tệp dùng chung / DTO tên riêng thêm tay; kiểm: `scope-gaps`.)
scope:
  - _contracts/modules/EInvoiceLog/**
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*EInvoiceLog*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*EInvoiceProviderRef*
  - src/Apps/PMS/BE/Tests/App.Tests.PMS/Modules/EInvoiceLog/**/*EInvoiceLog*
  - src/Apps/PMS/BE/Tests/App.Tests.PMS/Modules/EInvoiceLog/**/*EInvoiceProviderRef*
  - src/Apps/PMS/BE/App.Api.PMS/Export/EInvoiceLog/**
  - src/Apps/PMS/FE/src/app/features/main/e-invoice-log/**
  - src/Apps/PMS/scripts/sql/*e-invoice-log*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/Application/EInvoiceFolioLockGateCheck.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/Application/EInvoiceNightAuditCheck.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/Application/EInvoiceNightCheckQuery.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/Application/*EInvoiceReport*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/Application/Command/EInvoiceProviderLogSearchCommand.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/Application/Command/EInvoiceLockSearchCommand.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/Application/DTO/EInvoiceLockBillDTO.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/Application/DTO/EInvoiceLineSourceDTO.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/Application/DTO/EInvoiceStatusHistoryDTO.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/Application/DTO/EInvoiceProviderLogListItemDTO.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/Application/DTO/EInvoiceProviderPayloadDTO.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/Domain/EInvoiceNightCheckFilter.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/Persistence/EInvoiceSourceMismatchRow.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/Persistence/EInvoiceRepository.NightAudit.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/Application/*FolioInvoiceLock*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/Application/FolioInvoiceBill.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/Application/FolioService.InvoiceLock.cs
  - src/Apps/PMS/BE/Tests/App.Tests.PMS/Modules/EInvoiceLog/**
  - src/Apps/PMS/FE/scripts/tests/e-invoice-log-util.test.mjs
---

# Context — EInvoiceLog

## Ý nghĩa module

Kế toán tra cứu (CHỈ ĐỌC) mọi hoá đơn điện tử của khách sạn, chi tiết + chuỗi quan hệ, nhật ký gọi nhà cung cấp (nội dung gửi / nhận cần quyền riêng ViewPayload, ghi adm.Log, no-store) và bill đã lập hoá đơn (MOD-09 · F-09-06). Kèm phần hệ thống: GATE-07 / GATE-09 phía hoá đơn (Folio hỏi qua IFolioInvoiceLockGate), NA-30 trong GATE-05, VW-12 cho MOD-15. M6 xem file HOÃN.

## Đã sinh và đã vibe

| Lớp | Sinh bởi bộ sinh | Thêm bằng vibe |
|---|---|---|
| Spec | PRD · module · model · api (7 endpoint) · screens (6 màn) · flow (#35 lượt 1, 2026-12-03) | — |
| BE | controller EInvoiceLog + dịch vụ (4 tệp) + 3 lệnh + 9 DTO + NA-30 + VW-12 (7 tệp) + GATE-07/09 (MOD-09 + 6 tệp hợp đồng phía Folio) + 1 hàm đọc repository; script sso-119 | — |
| FE | features/main/e-invoice-log: 3 tab (M1 / M3 / M5) + hộp M2 / M4 / M7, model + service + util + list-base + i18n vi/en; test node scripts/tests/e-invoice-log-util.test.mjs (8 ca) (#35 lượt 2) | — |
| Test | gate kiến trúc: quyền controller + nối dây DI (D-32: không test hành vi) | — |

## Điểm nối dùng chung đã sửa

- `PmsModule.cs`: khối Folio THÊM `TryAddScoped<IFolioInvoiceLockGate, NoFolioInvoiceLockGate>`; khối «MOD-09 · F-09-06» sau EInvoice THÊM 5 dòng (IFolioInvoiceLockGate → EInvoiceFolioLockGateCheck, EInvoiceNightCheckQuery, INightAuditCheck → EInvoiceNightAuditCheck, IEInvoiceReportView, AddRoleService IEInvoiceLogService).
- Folio (CHỈ THÊM lời gọi): `FolioService.cs` (tham số tuỳ chọn invoiceLockGate), `.Cancel`, `.Move`, `.Replace`, `.Post`, `.Special` (×2), `.Payment`, `.PayMore`, `.CancelFee`, `.CompensationPoster`, `.RoomCharge`, `.Adjust`, `.AdjustAfter` + tệp mới `FolioService.InvoiceLock.cs`.
- FE `features/main/main.routes.ts`: THÊM khối «module 35 EInvoiceLog» (3 route e-invoice-log, e-invoice-log/logs, e-invoice-log/locks). Bundle i18n-platform sinh lại bằng i18n-build (tệp sinh, gitignored).
- #34 EInvoice: `Persistence/IEInvoiceRepository.cs` THÊM `GetSourceMismatchesAsync` (cài ở tệp mới `EInvoiceRepository.NightAudit.cs`).

## Việc còn mở

- FE lượt 2; M6 hoãn; FixLink NA-30 sang màn #34 (decisions #16); GAP khung decisions #18, #19 — xem backlog.md.
