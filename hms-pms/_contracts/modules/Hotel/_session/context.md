---
module: Hotel
project: PMS          # App.Modules.PMS
feModule: main        # features/main/hotel
# scope = glob (từ gốc 1.DzonAI) của DẤU VÂN TAY fp — chuẩn §4. Luôn loại: _session/**, logs/**, bin/**, obj/**, node_modules/**. Dòng bắt đầu `!` = glob LOẠI TRỪ (vd tệp tên ghép của module khác lọt vào `*{M}*`)
# (Khối dưới chỉ là MẪU: `module-session-tool init` GHI ĐÈ bằng scope sinh từ tên module + mọi entity trong model.yaml. Tệp dùng chung / DTO tên riêng thêm tay; kiểm: `scope-gaps`.)
scope:
  - src/Apps/PMS/scripts/sql/*seed-bo-chuan*
  - _contracts/modules/Hotel/**
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*Hotel*
  - src/Apps/PMS/BE/Tests/App.Tests.PMS/Modules/Hotel/**
  - src/Apps/PMS/BE/Tests/App.Tests.PMS/Architecture/HotelReferenceTablesTests.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*TaxAndServiceCharge*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*Warehouse*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/Application/Events/**
  - src/Apps/PMS/FE/scripts/tests/hotel-payload.util.test.mjs
  - "!src/Apps/PMS/BE/Modules/App.Modules.PMS/**/HotelScope/**"
  - "!src/Apps/PMS/BE/Tests/App.Tests.PMS/HotelScope/**"
  - src/Apps/PMS/BE/App.Api.PMS/Export/Hotel/**
  - src/Apps/PMS/FE/src/app/features/main/hotel/**
  - src/Apps/PMS/scripts/sql/*hotel*
---

# Context — Hotel

## Ý nghĩa module

Danh sách khách sạn của công ty và thông tin chung từng khách sạn (liên hệ, pháp lý, giờ chuẩn, 13 tham số vận hành, kết nối kênh bán, mức thuế phí mặc định) cho Quản trị viên. `Hotel` là dữ liệu CHUNG toàn công ty (không `HotelId`, R-02-01-48). Thêm khách sạn (K77) là MỘT giao dịch ghi `Hotel` + 3 mức thuế phí + Kho chính + EV-18; module cài `IHotelResolver` THẬT (H1) và H3 tối thiểu. **MỘT PHẦN (dev chốt 2026-11-22):** lượt đầu = F-02-01 trọn; F-02-14 (Kiểm tra sẵn sàng), F-02-15 (Sao chép danh mục) và tab 2–7 của hộp khách sạn HOÃN tới khi các module danh mục có mã. Nguồn: PRD.md v2 §0 + §12, F-02-01.

## Đã sinh và đã vibe

| Lớp | Sinh bởi bộ sinh | Thêm bằng vibe |
|---|---|---|
| Spec | PRD.md v2 + module / model / api / screens.yaml, 2026-11-22 (hai vòng; vòng hai đồng bộ H1b / A-86 và quyết định dev); 10 action, 3 màn + 3 hộp xác nhận; không có `flow.md`. | — |
| BE | `/developer` 2026-11-22 vào `App.Modules.PMS` (60 tệp mới, kể cả test và script SSO): `Hotel` (`IAggregateRoot` + `IHotelRoot`, Id IDENTITY, 39 cột) + `TaxAndServiceCharge` + `Warehouse` (chỉ model / EF / repository, `AllowNewHotelWrites`) · `HotelService` (4 tệp partial: K77 · đọc · sửa · kiểm) · `HotelController` (10 endpoint) · `IHotelResolver` THẬT (`HotelLookupDbContext` + `HotelResolverCache`) · bộ đếm DC-12 (`HotelReferenceCounter`, 70 bảng, kết nối riêng) · H3 tối thiểu (`Application/Events`) · `export.json` · script `sso-064`. | 2026-12-03 (review đợt 2, A-142): khoá lạc quan Sửa + ChannelSync (`ExpectedUpdatedDate`, `CatalogEditStamp`, `UpdatedDate` concurrency token), deadlock ⇒ ConcurrentWrite, `ListStandard` lõi, CF-27 bắt buộc |
| FE | `/fe-developer` 2026-11-22: `features/main/hotel` — danh sách (chip trạng thái, tìm ở tiêu đề cột, Xuất Excel + «Xuất đã chọn») · MỘT `HotelEditComponent` cho M2 (thêm K77) và M3 (CHỈ tab 1) + hộp xác nhận M4 / M5 / M6 · `hotel-payload.util.ts` (hàm thuần dựng lệnh PUT toàn phần) · i18n vi = en = 141 khoá. | 2026-12-03: hộp Sửa gửi mốc (`withEditStamp`) + `isStaleReply` ⇒ toast + nạp lại; `hotel.refTable` đủ 75 bảng |
| Test | `Modules/Hotel` (77 ca hành vi: K77 nguyên tử · lệnh Sửa · resolver · bộ đếm · phát hiện đổi · ngày bắt đầu · Ngừng sử dụng · kênh bán · đọc + chạy đua · quyền R67) + `HotelReferenceTablesTests` (danh sách DC-12 khớp DDL) + `FE/scripts/tests/hotel-payload.util.test.mjs` (16 ca). `App.Tests.PMS` 549/549 tổng (346 ca `HotelScope` là của H1 / H1b, ngoài fp module này). | 2026-12-03 (A-142): `HotelStampAndIsolationTests` (6 ca: thiếu / lệch mốc, mốc luôn tăng, concurrency token, ghi chen ⇒ ERR-STATE, deadlock ⇒ ConcurrentWrite, Ngừng không Serializable) |

## Điểm nối dùng chung đã sửa

- `BE/Modules/App.Modules.PMS/PmsModule.cs` — đăng ký Hotel / TaxAndServiceCharge / Warehouse / resolver thật / bộ đếm / H3.
- `BE/Modules/App.Modules.PMS/Persistence/IPmsDbContext.cs` — thêm 3 DbSet.
- `BE/Modules/App.Modules.PMS/Application/PmsMappingProfile.cs` — ánh xạ `Hotel` → `HotelDTO`.
- `BE/Modules/App.Modules.PMS/Persistence/PmsDepartmentUsage.cs` — thêm `Hotel.DepartmentMappingId`.
- `BE/App.Api.PMS/Composition/ProjectComposition.cs` — `AddDbContextFactory<HotelLookupDbContext>` (resolver / bộ đếm cần kết nối riêng).
- `BE/Modules/App.Modules.PMS/README.md` + `BE/Tests/App.Tests.PMS/README.md` — mục «Nợ module Hotel».
- `FE/src/app/features/main/main.routes.ts` — một khối «module 07 Hotel» (path `hotel`).

## Việc còn mở

- **Hoãn có chủ đích (dev 2026-11-22):** F-02-14, F-02-15, tab 2–7 của M3, nút «Kiểm tra sẵn sàng» / «Sao chép danh mục» — làm khi các module #8–#17 có mã (`/vibe` hoặc `/gen-module 07` phần 2).
- **Chờ dev:** xác nhận A-86 (đường ghi hẹp H1b) · collation A-60. ĐÃ CHỐT 2026-12-03 (giữ như mã — A-142): G10 · quyền đổi `Code` · QP-5 · nhãn 13 tham số + «đóng / chốt ngày» · quyền `Detail` · toast chung (decisions #6 #8 #9 #10 #12 #13) · gác quyền `Detail` · câu toast thành công — xem [decisions.md](decisions.md), [backlog.md](backlog.md).
- **Nợ UI/UX:** M2 / M3 (≈ 32 ô, 6 nhóm) HOÃN — [../ui-debt.md](../ui-debt.md); trả bằng `/ui-design Hotel --tra-no` (nên gộp lô với danh mục cấp khách sạn).
- **Chưa kiểm:** SQL Server thật · pipeline MVC thật · trình duyệt thật · `App.Worker`.
