---
module: ShiftDefinition
project: PMS          # App.Modules.PMS
feModule: main        # features/main/shift-definition
# scope = glob (từ gốc 1.DzonAI) của DẤU VÂN TAY fp — chuẩn §4. Luôn loại: _session/**, logs/**, bin/**, obj/**, node_modules/**. Dòng bắt đầu `!` = glob LOẠI TRỪ (vd tệp tên ghép của module khác lọt vào `*{M}*`)
scope:
  - _contracts/modules/ShiftDefinition/**
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*ShiftDefinition*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/Shift.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/ShiftConfiguration.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/ShiftRepository.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/IShiftRepository.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/CommandRequestGuard.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/ICommandRequestResult.cs
  - src/Apps/PMS/BE/Tests/App.Tests.PMS/Modules/ShiftDefinition/**
  - src/Apps/PMS/BE/App.Api.PMS/Export/ShiftDefinition/**
  - src/Apps/PMS/FE/src/app/features/main/shift-definition/**
  - src/Apps/PMS/FE/scripts/tests/shift-definition*
  - src/Apps/PMS/scripts/sql/*shift-definition*
---

# Context — ShiftDefinition

## Ý nghĩa module

Danh mục ca (Sáng · Chiều · Đêm …) của MỘT khách sạn (MOD-10 · F-10-09) cho Quản lý khách sạn: tên + khoảng giờ HH:mm + thứ tự, dùng làm NHÃN và GỢI Ý theo giờ khi Mở ca (F-10-01); KHÔNG phải lịch phân ca. THEO KHÁCH SẠN (H1, `HotelId` từ vai trò). Không xoá: Ngừng dùng / Dùng lại. Ba cơ chế an toàn của lệnh ghi: chống gửi trùng `RequestId` + `CommandRequest` (lớp dùng chung MỚI `CommandRequestGuard`), khoá lạc quan `ExpectedUpdatedDate`, xác nhận `ConfirmUsed` khi đổi tên / giờ ca đã được chọn; hai cột tính ra `IsOvernight` · `UsedCount`.

## Đã sinh và đã vibe

| Lớp | Sinh bởi bộ sinh | Thêm bằng vibe |
|---|---|---|
| Spec | 2026-11-23 (pt-dev, gen-module #25): PRD.md + module / model / api / screens.yaml + `_session` (11 action; 1 màn danh sách + 1 hộp form + 1 hộp xác nhận STUB). | — |
| BE | `ShiftDefinition` (model + EF + repository, sở hữu) · `Shift` (model + EF + repository TỐI THIỂU chỉ đọc) · `CommandRequestGuard` + `ICommandRequestResult` (lớp dùng chung) · `ShiftDefinitionService` (4 tệp partial) + `ShiftDefinitionRules` · `ShiftDefinitionImportService` · `ShiftDefinitionController` (11 endpoint) · `export.json` · script SSO `sso-077`. | — |
| FE | `features/main/shift-definition` (model · util thuần · service · component + html · edit/ component + html · i18n vi + en) · route `shift-definition` · node test `shift-definition.util.test.mjs` + `shift-definition-wiring.test.mjs`. | — |
| Test | `Modules/ShiftDefinition/` (bảng quyền R67 + hành vi: rules thuần · ghi · khoá lạc quan + xác nhận · chống gửi trùng · đọc · nhập Excel · nối dây lệnh · hợp đồng `CommandRequestGuard`); đếm bằng `--filter "FullyQualifiedName~Modules.ShiftDefinition."`. | — |

## Điểm nối dùng chung đã sửa

- `BE/Modules/App.Modules.PMS/PmsModule.cs` — đăng ký `IShiftDefinitionRepository` / `IShiftRepository` / `IShiftDefinitionService` / `ShiftDefinitionImportService` (keyed `"ShiftDefinition"`) + dòng mô tả ở doc của lớp.
- `BE/Modules/App.Modules.PMS/Persistence/IPmsDbContext.cs` — thêm 2 `DbSet` (`ShiftDefinitions`, `Shifts`).
- `BE/Modules/App.Modules.PMS/Application/PmsMappingProfile.cs` — khối «ShiftDefinition» (`ShiftDefinition → ShiftDefinitionDTO`: giờ chuỗi HH:mm + `IsOvernight`; KHÔNG ánh xạ lệnh / `Shift`).
- `BE/Modules/App.Modules.PMS/README.md` + `BE/Tests/App.Tests.PMS/README.md` — bốn hàng «Hiện có gì» + hai mục test.
- `FE/src/app/features/main/main.routes.ts` — khối route `shift-definition` (module 25).

## Việc còn mở

- **Chạy script SSO** `scripts/sql/2026-11-23_sso-077_shift-definition.sql` (điều phối / dev; KHÔNG chạy SQL ở bước BE) rồi cấp quyền `ShiftDefinition/*` cho vai trò; tạo bảng `ShiftDefinition` + `Shift` ở CSDL PMS từ `_architecture/sql-table/` (R79 — chạy lại `gen-baseline.ps1`).
- **Chờ coder:** xem [decisions.md](decisions.md) mục 17 (chữ hai ca `ERR-STATE` Ngừng dùng ca đã ngừng / Dùng lại ca đang dùng).
- **Việc `/vibe` sau:** chuyển `RoomBlockService` (#12) sang `CommandRequestGuard` (lớp chung đã có test độc lập); module #26 Shift bổ sung đủ cột `Shift` và gọi `ShiftDefinitionRules.Contains` cho gợi ý chọn sẵn ca ở Mở ca.
- **Chưa kiểm:** SQL Server thật (`time(0)`, concurrency token `datetime2`, collation không phân biệt hoa thường của chỉ mục tên) · pipeline MVC thật · trình duyệt (hình dạng ô giờ `ct-field type="time"`).
