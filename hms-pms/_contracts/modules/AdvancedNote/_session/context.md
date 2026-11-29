---
module: AdvancedNote
project: PMS          # App.Modules.PMS
feModule: main        # features/main/advanced-note
# scope = glob (từ gốc 1.DzonAI) của DẤU VÂN TAY fp — chuẩn §4. Luôn loại: _session/**, logs/**, bin/**, obj/**, node_modules/**. Dòng bắt đầu `!` = glob LOẠI TRỪ (vd tệp tên ghép của module khác lọt vào `*{M}*`)
# (Khối dưới chỉ là MẪU: `module-session-tool init` GHI ĐÈ bằng scope sinh từ tên module + mọi entity trong model.yaml. Tệp dùng chung / DTO tên riêng thêm tay; kiểm: `scope-gaps`.)
scope:
  - _contracts/modules/AdvancedNote/**
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*AdvancedNote*
  - src/Apps/PMS/BE/Tests/App.Tests.PMS/Modules/AdvancedNote/**
  - src/Apps/PMS/BE/App.Api.PMS/Export/AdvancedNote/**
  - src/Apps/PMS/FE/src/app/features/main/advanced-note/**
  - src/Apps/PMS/FE/scripts/tests/advanced-note*
  - src/Apps/PMS/scripts/sql/*advanced-note*
---

# Context — AdvancedNote

## Ý nghĩa module

Danh mục THEO KHÁCH SẠN (A-97, 2026-11-26) ghi chú nâng cao gắn vào phòng (ví dụ «Phòng hướng biển», «Cần dọn kỹ») cho Quản trị viên: `IHotelScoped`, `HotelId` từ vai trò (A-83, A-84), Mã / Tên duy nhất trong khách sạn, không cache danh mục; `RoomAdvancedNote.AdvancedNoteId` của MOD-02 tham chiếu theo `Id` và phòng chỉ gắn được ghi chú CÙNG khách sạn. Điểm đặc thù: cột Loại (`EAdvancedNoteType?`, cho trống = «Chưa phân loại», có lọc theo Loại); nút «Lưu và tạo mới tiếp» khi thêm; KHÔNG dữ liệu khởi tạo; KHÔNG Xuất / Nhập Excel (dev chốt 2026-11-22) nhưng CÓ ô chọn dòng + hàng loạt (Đặt Sử dụng · Đặt Ngừng sử dụng · Xoá hàng loạt — R-01-05-21…23); xoá / ngừng sử dụng đếm tham chiếu MỘT bảng (`RoomAdvancedNote`, DC-12), ngừng sử dụng hàng loạt có MỘT hộp xác nhận chung (M6). Tên module = entity = controller = `AdvancedNote`. Nguồn: PRD.md §0 + §12, F-01-05.

## Đã sinh và đã vibe

| Lớp | Sinh bởi bộ sinh | Thêm bằng vibe |
|---|---|---|
| Spec | PRD.md v1 (`/spec-prep`) + module / model / api / screens.yaml (`/analyst`), 2026-11-22 — `flow.md` không có (tuỳ chọn) | — |
| BE | `/developer` 2026-11-22: `AdvancedNoteService` (partial `.cs` / `.Read` / `.Batch` / `.Helpers`) + `IAdvancedNoteService` + `AdvancedNoteController` (11 endpoint, mỗi action 1 `[AuthorizePermission]`) + 4 lệnh (Create · Edit · SearchPaged · Count) + 4 DTO + model / EF / repository `AdvancedNote` + bảng nối chỉ-đọc `RoomAdvancedNote` (đếm tham chiếu DC-12); script SSO `scripts/sql/2026-11-22_sso-069_advanced-note.sql` (r84 PASS). Dùng helper lõi `ListStandard` + `ChangeLogText` (sửa vòng ba sau review BE) | — |
| FE | `/fe-developer` 2026-11-22: `features/main/advanced-note` (model · service · 2 util thuần · màn danh sách · hộp Thêm / Sửa · i18n vi + en 40 khoá lá) + route `advanced-note` ở `main.routes.ts`. M1 danh sách chuẩn KHÔNG Excel (ô chọn dòng + hàng loạt), M2 hộp 4 ô + nút «Lưu và thêm mới» chuẩn của footer lõi, M3 / M4 / M6 hộp xác nhận theo recipe B24; ô lọc Loại «Chưa phân loại» (G6) làm bằng `[headerFind]` + `typeUnclassified`. Sửa vòng hai sau review FE BLOCK: khoá `type_find` (hàng lọc của lõi) | — |
| Test | BE `Modules/AdvancedNote/` — 16 ca (bảng quyền R67 + hành vi: trùng Tên, Edit Status null, hàng loạt có / không commit, Reload cache) · FE `scripts/tests/advanced-note-{filter.util,payload.util,wiring}.test.mjs` — 37 ca (wiring 15 gồm ca nối với lõi `_find`) | — |

**VIBE 2026-11-26/27 (A-97):** spec v2 · BE theo khách sạn (+ phần dùng ở Room / RoomAdvancedNote) · FE tải lại khi `account`, ô chọn ghi chú ở Phòng nạp theo lượt · test `AdvancedNoteHotelScopeTests`, `RoomAdvancedNoteHotelNoteTests`, `FE/scripts/tests/room-note-options.test.mjs`.

## Điểm nối dùng chung đã sửa

Đã sửa (2026-11-22, chỉ THÊM): `PmsModule.cs` (đăng ký `IAdvancedNoteService` + repository `AdvancedNote` / `RoomAdvancedNote`) · `Persistence/IPmsDbContext.cs` (2 `DbSet`) · `Application/PmsMappingProfile.cs` (khối «AdvancedNote») · (`AddOperationalCategoryCache<AdvancedNote>` ĐÃ BỎ theo A-97) · `Persistence/HotelReferenceTables.cs` (thêm `AdvancedNote`, A-97) · chú thích `PmsCategoryRegistry.cs` · README module PMS + README test · FE `features/main/main.routes.ts` (khối «module 04 AdvancedNote»).

## Việc còn mở

- **Dev chạy tay:** script SSO `2026-11-22_sso-069_advanced-note.sql` (DryRun trước) + cấp quyền cho vai trò; bảng `dbo.AdvancedNote` (không dữ liệu khởi tạo) và `dbo.RoomAdvancedNote` (MOD-02) phải có TRƯỚC khi dùng Xoá / Ngừng sử dụng (xem backlog).
- **Chưa kiểm bằng mắt:** ô lọc Loại («Chưa phân loại» trong ô chọn nhiều), ô lưới Loại trống / pill, hộp M3 / M4 / M6; chưa chạy SQL Server thật / pipeline MVC thật.
- Điểm mở và GAP khung: `decisions.md` (#1…#14 + FE); việc còn lại / nợ: `backlog.md`. `chờ coder chốt` còn: #8 (nút «Lưu và thêm mới» giữ / không giữ Loại + Trạng thái).
