---
module: PartnerReceipt
project: PMS          # App.Modules.PMS
feModule: main        # features/main/partner-receipt
# scope = glob (từ gốc 1.DzonAI) của DẤU VÂN TAY fp — chuẩn §4. Luôn loại: _session/**, logs/**, bin/**, obj/**, node_modules/**. Dòng bắt đầu `!` = glob LOẠI TRỪ
scope:
  - _contracts/modules/PartnerReceipt/**
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*PartnerReceipt*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*PartnerDebt*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/Application/*FolioReceivable*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/Application/DTO/PartnerReceivableLineDTO.cs
  - src/Apps/PMS/BE/Tests/App.Tests.PMS/Modules/PartnerReceipt/**
  - src/Apps/PMS/FE/src/app/features/main/partner-receipt/**
  - src/Apps/PMS/FE/scripts/tests/partner-receipt-*.test.mjs
  - src/Apps/PMS/scripts/sql/*partner-receipt*
  - "!src/Apps/PMS/BE/Modules/App.Modules.PMS/Domain/PartnerReceipt.cs"
  - "!src/Apps/PMS/BE/Modules/App.Modules.PMS/Persistence/PartnerReceiptRepository.cs"
  - "!src/Apps/PMS/BE/Modules/App.Modules.PMS/Persistence/IPartnerReceiptRepository.cs"
  - "!src/Apps/PMS/BE/Modules/App.Modules.PMS/Persistence/Configurations/PartnerReceiptConfiguration.cs"
---

# Context — PartnerReceipt

## Ý nghĩa module

Thu công nợ đối tác (MOD-08 · F-08-11): kế toán xem công nợ còn lại, tuổi nợ, Receivable còn nợ và phiếu thu của từng đối tác; lập phiếu thu KHÔNG gắn đơn phân bổ vào Receivable cũ nhất (K20); đảo phiếu ghi sai bằng phiếu Kind 1 (K21). Chỉ ghi thêm; công nợ luôn tính ra; không tiền mặt, không ca, không Excel. THEO KHÁCH SẠN. Nguồn: PRD.md §0, §12.

## Đã sinh và đã vibe

| Lớp | Sinh bởi bộ sinh | Thêm bằng vibe |
|---|---|---|
| Spec | PRD · module · model (2 entity) · api (8 action + 2 dịch vụ trong tiến trình) · screens (5 màn) · flow (2026-12-01) | — |
| BE | Domain 1 (PartnerReceiptAllocation) · Persistence 5 (EF, repository, khoá TX-19) · Application 29 (dịch vụ 3 partial, luật, công thức, bộ đọc, VW-20, kiểm R-08-11-39, điểm nối Folio 3, 6 lệnh, 9 DTO) · Controller 1 (8 endpoint) | — |
| FE | features/main/partner-receipt: M1 list · M2 hộp công nợ (xl, dòng tóm tắt + hai nhóm bảng, mở chi tiết phiếu tại dòng) · M3 hộp thu (lg, tự phân bổ) + M4 xác nhận · M5 hộp đảo phiếu · parts/ (4 khối trình bày) · i18n vi/en | thiết kế lại + sửa 2 lỗi (2026-12-13, dev «chốt UI») |
| Test | BE Modules.PartnerReceipt (công thức, K20, K21, đọc, VW-20, quyền) + node 23 ca (util, wiring) | — |

## Điểm nối dùng chung đã sửa

- `BE/Modules/App.Modules.PMS/PmsModule.cs` — khối «MOD-08 · F-08-11» sau khối Folio đợt 2: repository PartnerReceiptAllocation, IPartnerReceiptRowLock, IFolioReceivableView, IPartnerDebtView, IPartnerReceiptAllocationCheck, AddRoleService<IPartnerReceiptService>.
- `BE/Modules/App.Modules.PMS/Persistence/IPmsDbContext.cs` — +1 DbSet `PartnerReceiptAllocations`.
- `BE/Modules/App.Modules.PMS/Persistence/PartnerReceiptRepository.cs` — `class` ⇒ `partial class` (thêm phần khoá ở tệp mới).
- Folio (#31): CHỈ tệp MỚI `Application/IFolioReceivableView.cs`, `FolioReceivableView.cs`, `FolioReceivableRow.cs`.
- `FE/src/app/features/main/main.routes.ts` — route `partner-receipt` (khối module 32).
- `scripts/sql/README.md` — +1 dòng sso-103.

## Việc còn mở

- Script SSO sso-103 CHƯA chạy (điều phối chạy); bảng `dbo.PartnerReceiptAllocation` phải có ở CSDL PMS.
- R-08-11-39 chưa nối vào FolioService.Cancel / .Adjust (backlog.md, decisions #22).
