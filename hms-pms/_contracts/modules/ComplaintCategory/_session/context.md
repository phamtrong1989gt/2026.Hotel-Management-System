---
module: ComplaintCategory
project: PMS          # App.Modules.PMS
feModule: main        # features/main/complaint-category
# scope = glob (từ gốc 1.DzonAI) của DẤU VÂN TAY fp — chuẩn §4. Luôn loại: _session/**, logs/**, bin/**, obj/**, node_modules/**. Dòng bắt đầu `!` = glob LOẠI TRỪ (vd tệp tên ghép của module khác lọt vào `*{M}*`)
# Bổ sung tay so với bản init: entity chi-doc `Complaint` (tệp tên `Complaint*` không khớp `*ComplaintCategory*`) + đường dẫn test thật `Modules/ComplaintCategory/`.
scope:
  - _contracts/modules/ComplaintCategory/**
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*ComplaintCategory*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/Complaint.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/ComplaintConfiguration.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/ComplaintRepository.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/IComplaintRepository.cs
  - src/Apps/PMS/BE/Tests/App.Tests.PMS/Modules/ComplaintCategory/**
  - src/Apps/PMS/BE/App.Api.PMS/Export/ComplaintCategory/**
  - src/Apps/PMS/FE/src/app/features/main/complaint-category/**
  - src/Apps/PMS/scripts/sql/*complaint-category*
---

# Context — ComplaintCategory

## Ý nghĩa module

Danh mục **loại khiếu nại** THEO KHÁCH SẠN (Mã ≤ 50 + Tên ≤ 200 + Trạng thái Sử dụng / Ngừng sử dụng) cho Quản trị viên: có `HotelId` từ vai trò, entity `IHotelScoped`, không cache danh mục (A-97 2026-11-26 thay BR-M01-015 / phần danh mục của A-10; A-83, A-84). `Complaint` (MOD-13, module #41) tham chiếu qua `Complaint.ComplaintCategoryId`; module này chỉ ĐỌC `Complaint` để đếm tham chiếu trong khách sạn (xoá / ngừng sử dụng). Không có dữ liệu khởi tạo: mỗi khách sạn tự nạp bằng màn này hoặc Nhập Excel (R-01-06-11, R-01-06-17). Nguồn: PRD.md v2 §0 + §12, F-01-06.

## Đã sinh và đã vibe

| Lớp | Sinh bởi bộ sinh | Thêm bằng vibe |
|---|---|---|
| Spec | PRD.md v1 (`/spec-prep`) + module / model / api / screens.yaml (`/analyst`), 2026-11-21; `flow.md` không có (tuỳ chọn). Vòng hai: PRD §5.4 / §9.1 đổi câu báo trùng theo câu thực của lõi | — |
| BE | `/developer` 2026-11-21 vào `App.Modules.PMS` (S1): `ComplaintCategory` đủ Domain → Repository → Service → Controller (14 endpoint: tìm phân trang, chi tiết, thêm, sửa, xoá, Count, CountReferences, CountReferencesBatch, hàng loạt, Xuất, Nhập, mẫu Nhập) + `Complaint` chỉ model + EF + repository chỉ-đọc (B2, chủ #41) + `export.json` 5 cột + script SSO `sso-062` (r84 RA3 xanh). Vòng hai: bỏ `ct` ở 3 lời gọi vá cache sau commit, bỏ tham số `ct` thừa, sửa chữ chú thích | — |
| FE | `/fe-developer` 2026-11-21: `features/main/complaint-category` (list + form-dialog + hộp xác nhận đếm-trước M3 / M4 / M6 + Xuất / Nhập Excel + ô chọn dòng + hàng loạt, 39 khoá i18n vi = en) + khối route `module 05` | — |
| Test | Gate kiến trúc chung của PMS (do GuestClass dựng) + `Modules/ComplaintCategory/ComplaintCategoryControllersPermissionTests` (R67, 14 dòng); test HÀNH VI phần còn lại chưa sinh (D-32 / S11) | A-97: `ComplaintCategoryHotelScopeTests` (+ rig / request, 9 ca) · FE `scripts/tests/complaint-category-context.test.mjs` (12 ca) |

## Điểm nối dùng chung đã sửa

- `BE/Modules/App.Modules.PMS/PmsModule.cs` — khối DI ComplaintCategory + keyed `IImportService "ComplaintCategory"` + `IComplaintRepository` (chi-doc); A-97: bỏ cache danh mục
- `BE/Modules/App.Modules.PMS/Persistence/HotelReferenceTables.cs` — thêm `ComplaintCategory` (A-97)
- `BE/Modules/App.Modules.PMS/Persistence/IPmsDbContext.cs` — `DbSet<ComplaintCategory> ComplaintCategories`, `DbSet<Complaint> Complaints`
- `BE/Modules/App.Modules.PMS/Application/PmsMappingProfile.cs` — 5 cặp Mapster của ComplaintCategory
- `BE/Modules/App.Modules.PMS/Application/PmsCategoryRegistry.cs` — chỉ chú thích
- `BE/Modules/App.Modules.PMS/README.md` · `BE/Tests/App.Tests.PMS/README.md` — dòng "Hiện có"
- `FE/src/app/features/main/main.routes.ts` — một khối `module 05 ComplaintCategory` (path `complaint-category`)
- `_contracts/_plan/MODULES.md` · `_contracts/_plan/prompts/README.md` · `_contracts/_plan/prompts/05-ComplaintCategory.md` — trạng thái + nhật ký (Bước 5)

## Việc còn mở

- Dev build FE + xem bằng mắt M1–M4, M6, Nhập / Xuất Excel (chưa ai mở trình duyệt); chạy tay `sso-062`; tạo bảng `dbo.ComplaintCategory` + `dbo.Complaint` — chi tiết ở `backlog.md`.
- 8 quyết định lặp lại của danh mục đã chốt 2026-11-21 theo mặc định (dev «Làm đi»); xem `decisions.md`.
