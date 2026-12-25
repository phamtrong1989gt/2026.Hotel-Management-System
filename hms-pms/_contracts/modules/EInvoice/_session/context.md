---
module: EInvoice
project: PMS          # App.Modules.PMS
feModule: main        # features/main/e-invoice
# scope = glob (từ gốc 1.DzonAI) của DẤU VÂN TAY fp — chuẩn §4. Luôn loại: _session/**, logs/**, bin/**, obj/**, node_modules/**. Dòng bắt đầu `!` = glob LOẠI TRỪ (vd tệp tên ghép của module khác lọt vào `*{M}*`)
# (Khối dưới chỉ là MẪU: `module-session-tool init` GHI ĐÈ bằng scope sinh từ tên module + mọi entity trong model.yaml. Tệp dùng chung / DTO tên riêng thêm tay; kiểm: `scope-gaps`.)
scope:
  - _contracts/modules/EInvoice/**
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*EInvoice*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/EInvoiceItem.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/EInvoiceItemConfiguration.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/EInvoiceItemRepository.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/IEInvoiceItemRepository.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/EInvoiceItemDTO.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/MinEInvoiceItemDTO.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/EInvoiceItemSource.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/EInvoiceItemSourceConfiguration.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/EInvoiceItemSourceRepository.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/IEInvoiceItemSourceRepository.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/EInvoiceItemSourceDTO.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/MinEInvoiceItemSourceDTO.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/EInvoiceReservation.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/EInvoiceReservationConfiguration.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/EInvoiceReservationRepository.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/IEInvoiceReservationRepository.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/EInvoiceReservationDTO.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/MinEInvoiceReservationDTO.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/EInvoiceTaxSummary.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/EInvoiceTaxSummaryConfiguration.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/EInvoiceTaxSummaryRepository.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/IEInvoiceTaxSummaryRepository.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/EInvoiceTaxSummaryDTO.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/MinEInvoiceTaxSummaryDTO.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/EInvoiceProviderLog.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/EInvoiceProviderLogConfiguration.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/EInvoiceProviderLogRepository.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/IEInvoiceProviderLogRepository.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/EInvoiceProviderLogDTO.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/MinEInvoiceProviderLogDTO.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/EInvoiceProviderRef.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/EInvoiceProviderRefConfiguration.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/EInvoiceProviderRefRepository.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/IEInvoiceProviderRefRepository.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/EInvoiceProviderRefDTO.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/MinEInvoiceProviderRefDTO.cs
  - src/Apps/PMS/BE/Tests/App.Tests.PMS/Modules/EInvoice/**/*EInvoice*
  - src/Apps/PMS/BE/App.Api.PMS/Export/EInvoice/**
  - src/Apps/PMS/FE/src/app/features/main/e-invoice/**
  - src/Apps/PMS/scripts/sql/*e-invoice*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/EPaymentMethodType.cs
  - src/Apps/PMS/FE/scripts/tests/e-invoice-*.test.mjs
  - src/Apps/PMS/FE/scripts/tests/_e-invoice-harness.mjs
  - src/Apps/PMS/BE/Tests/App.Tests.PMS/Modules/EInvoiceTaxLookup/**
  - src/Apps/PMS/scripts/sql/*einvoice-nguoi-mua*
  - _contracts/_architecture/sql-table/EInvoice.sql
  - _contracts/_architecture/sql-table/EInvoiceTaxLookupSource.sql
  - _contracts/_architecture/features/F-09-01*
  - "!src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*EInvoiceProviderA*"
  - "!src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*EInvoiceProviderC*"
  - "!src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*EInvoiceProviderE*"
  - "!src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*EInvoiceProviderI*"
  - "!src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*EInvoiceProviderK*"
  - "!src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*EInvoiceProviderO*"
  - "!src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*EInvoiceProviderRea*"
  - "!src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*EInvoiceProviderReq*"
  - "!src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*EInvoiceProviderRu*"
  - "!src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*EInvoiceProviderS*"
  - "!src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*CreateEInvoiceProvider*"
  - "!src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*EditEInvoiceProvider*"
  - "!src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*IEInvoiceProviderConfig*"
  - "!src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*IEInvoiceProviderService*"
  - "!src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*EInvoiceTaxRate*"
  - "!src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*EInvoiceSetting*"
  - "!src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*EInvoiceSecret*"
  - "!src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*EInvoiceCodes*"
  - "!src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*EInvoiceInputError*"
  - "!src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*EInvoiceResponses*"
  - "!src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*EInvoiceCloseConfirm*"
  - "!src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*EInvoiceRemoveConfirm*"
  - "!src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*EInvoiceUnmappedTaxRate*"
  - "!src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*EInvoiceUnissuedSummary*"
  - "!src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*EInvoiceEnvironment*"
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/PmsModule.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/Persistence/IPmsDbContext.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/Application/PmsMappingProfile.cs
  - src/Apps/PMS/FE/src/app/features/main/main.routes.ts
---

# Context — EInvoice

## Ý nghĩa module

Kế toán lập hoá đơn điện tử NHÁP từ bill của đơn hoàn tất (K37, tách k nháp khi vượt trần, gộp dòng), sửa / kiểm / xem trước / xoá nháp (K38); ký khoá bill (K39), phát hành qua bộ chuyển đổi nhà cung cấp — giao diện chung + GIẢ LẬP, ba bộ thật chưa viết ⇒ fail-closed (K40, thử lại, đối soát), huỷ đã ký (K41); nháp điều chỉnh / thay thế và huỷ hoá đơn đã phát hành (K42). Mọi bảng theo khách sạn (H1). Nguồn PRD.md §0, §12; F-09-01…03; DEV CHỐT 1–12 (A-144).

## Đã sinh và đã vibe

| Lớp | Sinh bởi bộ sinh | Thêm bằng vibe |
|---|---|---|
| Spec | PRD · module · model (7 entity: root + 4 con + 2 dùng chung) · api (23 action) · screens (11 màn) · flow (pt-dev #34 lượt 1, 2026-12-03) | — |
| BE | 6 entity + EF + repository mới, 6 enum, khoá TX-15 trên EInvoiceRepository, `EInvoiceService` (7 partial), bộ đọc bill, dựng dòng / tiền / chữ thuần, giao diện bộ chuyển đổi + giả lập, điểm móc EV, GATE-11, controller 23 endpoint, export.json (pt-dev #34 lượt 1, 2026-12-03) | — |
| FE | features/main/e-invoice: 5 màn danh sách (M1 · M2 · M3 · M6 · M8, tab chung) + 6 hộp (M4 lập · M5 sửa · M7 ký / phát hành · M9 + hộp lý do chung · M10 điều chỉnh · M11 chi tiết) + model / service / util / lớp nền + i18n vi / en (pt-dev #34 lượt 2, 2026-12-03) | — |
| Test | bảng quyền R67 + nối dây (không test hành vi — D-32) | — |

## Điểm nối dùng chung đã sửa

- `BE/Modules/App.Modules.PMS/PmsModule.cs` — khối «MOD-09 · F-09-01 / 02 / 03 Hoá đơn điện tử (EInvoice; module #34)»: 6 `AddRoutedRepository`, `IEInvoiceRowLock` (factory = IEInvoiceRepository), `EInvoiceBillReader`, `IEInvoiceAdapter` (giả lập) + `IEInvoiceAdapterRegistry`, `IEInvoiceIssuedPublisher` (no-op), `ICustomerGateCheck` (GATE-11), `AddRoleService<IEInvoiceService, EInvoiceService>`.
- `BE/Modules/App.Modules.PMS/Persistence/IPmsDbContext.cs` — 6 `DbSet` (EInvoiceItem · ItemSource · Reservation · TaxSummary · ProviderLog · ProviderRef).
- `BE/Modules/App.Modules.PMS/README.md` — hai hàng bảng «Hiện có gì».
- Tệp của #33 dùng chung đã SỬA (thêm, không đổi cột / EF): `Domain/EInvoiceStatus.cs` (+`[CategoryEnum]`), `Persistence/EInvoiceRepository.cs` (partial + `CountByStatusAsync`), `Persistence/IEInvoiceRepository.cs` (+ `CountByStatusAsync`).
- `FE/src/app/features/main/main.routes.ts` — khối «module 34 EInvoice»: 5 route (e-invoice · /uninvoiced · /create · /sign · /issued).
- `scripts/sql/2026-12-03_sso-118_e-invoice.sql` (đăng ký SSO, CHƯA chạy).

## Việc còn mở

- 2026-12-25: luồng phát hành có test hành vi (`EInvoiceIssueInterruptedTests` + bộ chuyển đổi giả `EInvoiceScriptedAdapter`, khung `EInvoiceServiceRig.Service(adapter)`); hoá đơn trong các ca này được đưa về Đã ký bằng SQL — ca đi qua lệnh Ký thật còn nợ (drift #2).
- Xem `backlog.md` (bộ chuyển đổi thật, mã SIMULATOR ở danh sách F-09-04, EV hộp sự kiện, GATE-06, chỉ mục EF của EInvoice, khung nhìn Folio) và `decisions.md` #13+.
