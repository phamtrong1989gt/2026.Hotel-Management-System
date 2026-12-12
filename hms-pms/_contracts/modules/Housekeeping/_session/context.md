---
module: Housekeeping
project: PMS          # App.Modules.PMS
feModule: main        # features/main/housekeeping
# scope = glob (từ gốc 1.DzonAI) của DẤU VÂN TAY fp — chuẩn §4. Luôn loại: _session/**, logs/**, bin/**, obj/**, node_modules/**. Dòng bắt đầu `!` = glob LOẠI TRỪ (vd tệp tên ghép của module khác lọt vào `*{M}*`)
# Module KHÔNG sở hữu bảng: KHÔNG phủ `*Room*` (tệp của module Phòng #11). Bảng nền tảng dùng chung BatchOperation* tạo ở lượt này nên nằm trong scope; tệp nối chung — xem «Điểm nối dùng chung đã sửa».
scope:
  - _contracts/modules/Housekeeping/**
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*Housekeeping*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*BatchOperation*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/Domain/EBatchStatus.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/Domain/EBatchItemResult.cs
  - src/Apps/PMS/BE/Tests/App.Tests.PMS/Modules/Housekeeping/**
  - src/Apps/PMS/FE/src/app/features/main/housekeeping/**
  - src/Apps/PMS/FE/scripts/tests/housekeeping*
  - src/Apps/PMS/FE/scripts/tests/_hk-*
  - src/Apps/PMS/scripts/sql/*housekeeping*
---

# Context — Housekeeping

## Ý nghĩa module

Cập nhật trạng thái buồng phòng (MOD-05 · F-05-03, K65): nhân viên buồng phòng / lễ tân / GM đổi trạng thái (Bẩn · Đang dọn · Đã dọn sạch · Đã kiểm tra · Không làm phiền) và ghi chú của một phòng (M1), đổi nhanh (M2 — từ decisions #25 chỉ còn ở sơ đồ phòng), đặt trạng thái cho nhiều phòng theo lô có kết quả từng dòng / thử lại / tiếp tục (M3, M4). Hệ thống tự đặt Dirty khi Check-out, Đổi phòng, đóng ngày (K66). Module KHÔNG sở hữu bảng: ghi đúng ba cột buồng phòng của `Room`; tạo bảng nền tảng dùng chung `BatchOperation` / `BatchOperationItem`.

## Đã sinh và đã vibe

| Lớp | Sinh bởi bộ sinh | Thêm bằng vibe |
|---|---|---|
| Spec | PRD · module · model (root Room shared) · api (11 endpoint) · screens (3 màn + 1 extra) · flow — pt-dev 2026-12-01 | VIBE 2026-12-11 (#25): api +3 (`SearchZones` · `SearchFloors` · `SearchRoomTypes`), screens bỏ chế độ gọn / nút theo bộ lọc; FIX cùng ngày: model `search.filters`, ba cột vị trí `find: select` theo danh sách nạp sẵn |
| BE | Domain 4 · Persistence 9 · Application 28 (dịch vụ 4 phần, luật, ba bên nhận K66, 2 sự kiện, 10 lệnh, 7 DTO) · Controller 1 | VIBE 2026-12-11 (#25): `HousekeepingService.Lookup.cs`, `HousekeepingLookupCommand`, `HousekeepingOptionDTO`; lưới lọc qua `SearchBuilder` (tra cứu nâng cao); FIX cùng ngày: danh sách chọn trần 200, chữ chỉ là tên (trùng mới kèm mã / khu vực) |
| FE | `features/main/housekeeping/` 11 tệp (lưới + chế độ gọn, M1, M3 + M4, i18n vi/en) | VIBE 2026-12-11 (#25): bỏ chế độ gọn và nút theo bộ lọc, ô lọc mọi cột, radio; FIX cùng ngày: `loadOptions()` nạp sẵn ba danh sách khi mở màn / đổi khách sạn |
| Test | BE `Modules/Housekeeping/` 12 tệp · FE `scripts/tests/housekeeping-{util,wiring}.test.mjs` | FIX 2026-12-09: `housekeeping-batch.test.mjs` + `_hk-batch-harness.mjs` (thao tác thật của hộp lô, mượn bộ vẽ mẫu của `_rp-harness.mjs`); `housekeeping-edit.test.mjs` + `_hk-edit-harness.mjs` (thao tác thật của hộp sửa một phòng, chạy chân hộp và luồng lưu THẬT của lõi) · VIBE 2026-12-11: `HousekeepingFilterTests.cs`; bộ giả hộp lô nay ném ở `detailApi` như lõi |

## Điểm nối dùng chung đã sửa

- `src/Apps/PMS/BE/Modules/App.Modules.PMS/PmsModule.cs` — khối «MOD-05 · F-05-03 … Housekeeping»: 2 `AddRoutedRepository` (BatchOperation*) + `IHousekeepingRowLock` + `AddRoleService` dịch vụ + 3 bên nhận K66.
- `src/Apps/PMS/BE/Modules/App.Modules.PMS/Persistence/IPmsDbContext.cs` — 2 `DbSet` (BatchOperations, BatchOperationItems).
- `src/Apps/PMS/BE/Modules/App.Modules.PMS/README.md` — một dòng bảng «Hiện có».
- `src/Apps/PMS/BE/Tests/App.Tests.PMS/README.md` — một gạch đầu dòng gate + test hành vi.
- `src/Apps/PMS/BE/Tests/App.Tests.PMS/Modules/NightAudit/InProcessEventPublisherTests.cs` — test đăng ký H3: bên nhận khác EV-18 chỉ là ba bên nhận K66 (sửa có chủ đích).
- `src/Apps/PMS/FE/src/app/features/main/main.routes.ts` — khối «module 30 Housekeeping» (route `housekeeping`).
- `src/Apps/PMS/scripts/sql/README.md` — dòng `2026-12-01_sso-105_housekeeping.sql`.

## Việc còn mở

- K67 / EV-27, lô từ hộp đơn MOD-06, EV-10 bất đồng bộ, cột phụ bảng lô, lô chạy nền, điểm vào Lịch / Bảng phòng — `backlog.md`.
- Quyết định chờ coder: decisions #5 (độ dài RequestId lô), #11 (trần chọn tất cả — chỉ còn ở API). #13 đã thay bằng #25.
