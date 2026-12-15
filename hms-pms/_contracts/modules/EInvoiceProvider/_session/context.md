---
module: EInvoiceProvider
project: PMS          # App.Modules.PMS
feModule: main        # features/main/einvoice-provider
# scope = glob (từ gốc 1.DzonAI) của DẤU VÂN TAY fp — chuẩn §4. Luôn loại: _session/**, logs/**, bin/**, obj/**, node_modules/**. Dòng bắt đầu `!` = glob LOẠI TRỪ (vd tệp tên ghép của module khác lọt vào `*{M}*`)
# (Khối dưới chỉ là MẪU: `module-session-tool init` GHI ĐÈ bằng scope sinh từ tên module + mọi entity trong model.yaml. Tệp dùng chung / DTO tên riêng thêm tay; kiểm: `scope-gaps`.)
scope:
  - _contracts/modules/EInvoiceProvider/**
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*EInvoiceProvider*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*EInvoiceProviderConfig*
  - src/Apps/PMS/BE/Tests/App.Tests.PMS/Modules/EInvoiceProvider/**
  - src/Apps/PMS/BE/Tests/App.Tests.PMS/Architecture/EncryptedColumnRulesTests.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*EInvoice*
  - _contracts/_architecture/sql-table/EInvoiceProviderConfig*.sql
  - src/Apps/PMS/scripts/sql/*einvoice-ma-hoa-khoa*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/ETaxRateType.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/Persistence/*TransactionRepository.cs
  - src/Apps/PMS/FE/src/app/features/shared/request-intent.util.ts
  - src/Apps/PMS/BE/App.Api.PMS/Export/EInvoiceProvider/**
  - src/Apps/PMS/FE/src/app/features/main/einvoice-provider/**
  - src/Apps/PMS/FE/scripts/tests/einvoice-provider-*.test.mjs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*EInvoiceSetting*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*EInvoiceTaxRateMap*
  - src/Apps/PMS/FE/src/app/features/main/einvoice-tax-rate-map/**
  - src/Apps/PMS/FE/scripts/tests/einvoice-tax-rate-map-*.test.mjs
  - src/Apps/PMS/FE/src/app/features/shared/request-intent.util.ts
  - src/Apps/PMS/scripts/sql/*einvoice-provider*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*EInvoice*.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/Domain/ETaxRateType.cs
  - src/Apps/PMS/BE/Tests/App.Tests.PMS/Architecture/EncryptedColumnRulesTests.cs
---

# Context — EInvoiceProvider

## Ý nghĩa module

Cấu hình hoá đơn điện tử của MỘT khách sạn: dòng cấu hình nhà cung cấp (khoá mã hoá, đổi nhà cung cấp bằng cách thêm dòng), thiết lập của module, bảng khả năng bộ chuyển đổi, và ánh xạ mức thuế sang loại thuế suất (F-09-04 R-09-04-1…42, F-09-05 R-09-05-1…24).

## Đã sinh và đã vibe

| Lớp | Sinh bởi bộ sinh | Thêm bằng vibe |
|---|---|---|
| Spec | PRD · module · model · api · screens + thư mục con `EInvoiceTaxRateMap/` (#33, 2026-11-28) | — |
| BE | Domain 8 tệp · Persistence + Configurations · Application (+ Command, DTO) · 2 controller (14 endpoint) · `scripts/sql/2026-11-28_sso-089_einvoice-provider.sql` | — |
| FE | `features/main/einvoice-provider/` (trang ba thẻ, hộp cấu hình, hộp bảng khả năng) · `features/main/einvoice-tax-rate-map/` (màn + hộp) · `features/shared/request-intent.util.ts` (#33, 2026-11-28) | — |
| Test | `Modules/EInvoiceProvider/` + `Architecture/EncryptedColumnRulesTests` · FE `scripts/tests/einvoice-*.test.mjs` (4 tệp) | — |

## Điểm nối dùng chung đã sửa

- `BE/Modules/App.Modules.PMS/PmsModule.cs`: khối đăng ký #33 (5 repository có phạm vi + 2 dịch vụ).
- `BE/Modules/App.Modules.PMS/Persistence/IPmsDbContext.cs`: 5 `DbSet` (`EInvoiceProviderConfigs`, `EInvoiceProviderConfigValues`, `EInvoiceSettings`, `EInvoiceTaxRateMaps`, `EInvoices`).
- `BE/Modules/App.Modules.PMS/README.md`: 2 dòng bảng «Hiện có gì».
- `BE/Tests/App.Tests.PMS/README.md`: 2 mục #33.
- `FE/src/app/features/main/main.routes.ts`: khối route #33 (`einvoice-provider` kèm `canDeactivate`, `einvoice-tax-rate-map`).
- `BE/Modules/App.Modules.PMS/Persistence/{ITransactionRepository,TransactionRepository}.cs` (tệp của module khác): thêm `CountRevenueByTaxRateAsync`.

## Việc còn mở

- Xem trình duyệt màn cấu hình (màn «Ánh xạ mức thuế» đã xem và chốt sửa 2026-12-15 — decisions #40); nợ UI/UX (`ui-debt.md`); R-09-04-17; Kiểm tra kết nối; giới hạn khi mất khoá chủ — `backlog.md`. Bốn quyết định chờ coder: `decisions.md` #10, #14, #20, #25.
