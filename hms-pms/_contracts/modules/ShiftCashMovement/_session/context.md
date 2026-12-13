---
module: ShiftCashMovement
project: PMS          # App.Modules.PMS
feModule: main        # features/main/shift-cash-movement
# scope = glob (từ gốc 1.DzonAI) của DẤU VÂN TAY fp — chuẩn §4. Luôn loại: _session/**, logs/**, bin/**, obj/**, node_modules/**. Dòng bắt đầu `!` = glob LOẠI TRỪ (vd tệp tên ghép của module khác lọt vào `*{M}*`)
scope:
  - _contracts/modules/ShiftCashMovement/**
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*ShiftCashMovement*
  - src/Apps/PMS/BE/Tests/App.Tests.PMS/Modules/ShiftCashMovement/**
  - src/Apps/PMS/FE/src/app/features/main/shift-cash-movement/**
  - src/Apps/PMS/FE/scripts/tests/shift-cash-movement-*.test.mjs
  - src/Apps/PMS/scripts/sql/*shift-cash-movement*
  - "!src/Apps/PMS/BE/Modules/App.Modules.PMS/Application/DTO/ShiftCashMovementDTO.cs"
  - "!src/Apps/PMS/BE/Modules/App.Modules.PMS/Domain/ShiftCashMovement.cs"
  - "!src/Apps/PMS/BE/Modules/App.Modules.PMS/Persistence/**"
---

# Context — ShiftCashMovement

## Ý nghĩa module

Nộp quỹ và chi tiền mặt trong ca (MOD-10 · F-10-08): chủ ca ghi khoản tiền mặt đưa ra khỏi két (Nộp quỹ / Chi tiền mặt) để tiền mặt kỳ vọng lúc đóng ca khớp tiền thực có; huỷ khoản ghi nhầm (không xoá dòng); khoản Chi vượt hạn mức CF-19 chờ người THỨ HAI xác nhận hoặc từ chối. Không phải giao dịch; đếm mù (không màn nào hiện tổng / tiền kỳ vọng). THEO KHÁCH SẠN. Nguồn: PRD.md §0, §12.

## Đã sinh và đã vibe

| Lớp | Sinh bởi bộ sinh | Thêm bằng vibe |
|---|---|---|
| Spec | PRD · module · model · api (8 action) · screens (5 màn từ decisions #21) · flow (2026-12-01) | — |
| BE | Application 14 (dịch vụ 3 partial, luật, interface, 5 lệnh, 3 DTO) · Controller 1 (8 endpoint) — model / EF / repository DÙNG LẠI của #26 | — |
| FE | features/main/shift-cash-movement: hộp «Chi chờ xác nhận» + hộp ghi + hộp ghi chú (huỷ / xác nhận / từ chối) + hộp xem + i18n vi/en; không còn trang riêng (decisions #21) — khoản của ca nằm ở khối «Trong ca» của «Ca làm việc» | — |
| Test | BE 64 ca Modules.ShiftCashMovement + node 25 ca (util, wiring) | — |

## Điểm nối dùng chung đã sửa

- `BE/Modules/App.Modules.PMS/PmsModule.cs` — +1 `AddRoleService<IShiftCashMovementService, ShiftCashMovementService>` (khối «module #27» sau khối Shift).
- `BE/Modules/App.Modules.PMS/Application/ShiftService.Report.cs` (#26) — hằng `MaxMovementsPerBlock = 200`; khối 5a / 5b cắt 200 khoản mới nhất + `DropCount` / `PayoutCount`; `FillCashBlock` tính tổng trên MỌI khoản.
- `BE/Modules/App.Modules.PMS/Application/DTO/ShiftReportDTO.cs` (#26) — +`DropCount`, +`PayoutCount` (chú thích `// R88-OK`).
- `FE/src/app/features/main/shift/{shift.model.ts, report/shift-report.component.ts|.html, i18n/vi.json, i18n/en.json}` (#26) — `dropCount` / `payoutCount` + dòng «Chỉ hiện N khoản gần nhất (tổng M khoản)».
- `FE/src/app/features/main/main.routes.ts` — 2 đường dẫn cũ `shift-cash-movement`, `shift-cash-movement/pending` chuyển hướng về «Ca làm việc» (`shiftCashUrl`).
- `FE/src/app/features/main/shift/{shift.component, shift.util, mine/shift-mine, parts/shift-activity-block, i18n}` (#26) — nút «Chi chờ xác nhận», khối «Trong ca», mở hộp ghi / xem.
- `FE/src/assets/i18n-platform/{vi,en}.json` — sinh lại bằng `npm run i18n:build`.
- `scripts/sql/README.md` — +1 dòng sso-100.

## Việc còn mở

- Script SSO sso-100 CHƯA chạy (điều phối chạy); khoá TX-14 chưa thử trên SQL Server thật (backlog.md).
