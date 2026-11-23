---
module: PaymentMethod
project: PMS          # App.Modules.PMS
feModule: main        # features/main/payment-method
# scope = glob (từ gốc 1.DzonAI) của DẤU VÂN TAY fp — chuẩn §4. Luôn loại: _session/**, logs/**, bin/**, obj/**, node_modules/**. Dòng bắt đầu `!` = glob LOẠI TRỪ (vd tệp tên ghép của module khác lọt vào `*{M}*`)
# Bổ sung tay so với bản init: đường dẫn test thật `Modules/PaymentMethod/` (glob init chỉ có `Modules/PMS/`).
scope:
  - _contracts/modules/PaymentMethod/**
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*PaymentMethod*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*Payment*
  - src/Apps/PMS/BE/Tests/App.Tests.PMS/Modules/PaymentMethod/**
  - src/Apps/PMS/BE/App.Api.PMS/Export/PaymentMethod/**
  - src/Apps/PMS/FE/src/app/features/main/payment-method/**
  - src/Apps/PMS/scripts/sql/*payment-method*
---

# Context — PaymentMethod

## Ý nghĩa module

Danh mục DÙNG CHUNG **hình thức thanh toán** (Mã ≤ 50 + Tên ≤ 200 + Trạng thái Sử dụng / Ngừng sử dụng) cho Quản trị viên, KHÔNG có `HotelId` (MOD-01, A-10, BR-M01-015). Tên spec / controller là `PaymentMethod`, entity gốc là `Payment` (D-02, cùng kiểu MeasureUnit / Unit). `Reservation.PaymentId` (module #28, model + repository do #3 tạo) tham chiếu tới đây; module chỉ ĐỌC `Reservation` để đếm tham chiếu (xoá / ngừng sử dụng). Dữ liệu khởi tạo `TIEN_MAT` / `CHUYEN_KHOAN` / `THE` nạp bằng script cài đặt có `SeedLedger` (R-01-07-13, R-01-07-18), không có endpoint seed. Nguồn: PRD.md §0 + §12, F-01-07.

## Đã sinh và đã vibe

| Lớp | Sinh bởi bộ sinh | Thêm bằng vibe |
|---|---|---|
| Spec | PRD.md v1 (`/spec-prep`) + module / model / api / screens.yaml (`/analyst`), 2026-11-21; `flow.md` không có (tuỳ chọn). Vòng hai: ghi chú Export / Nhập đổi sang tên controller; PRD §5.4 / §6 / §9.1 + api.yaml đổi câu báo trùng theo câu thực của lõi | — |
| BE | `/developer` 2026-11-21 vào `App.Modules.PMS` (S1): `Payment` đủ Domain → Repository → Service → `PaymentMethodController` (14 endpoint: tìm phân trang, chi tiết, thêm, sửa, xoá, Count, CountReferences, CountReferencesBatch, hàng loạt, Xuất, Nhập, mẫu Nhập) + Import + `Export/PaymentMethod/export.json` (5 cột) + script SSO `sso-063` (r84 RA3 xanh). Vòng hai: bỏ `ct` ở 3 lời gọi vá cache sau commit, bỏ tham số `ct` thừa, sửa chữ chú thích | — |
| FE | `/fe-developer` 2026-11-21: `features/main/payment-method` (list + form-dialog + hộp xác nhận đếm-trước M3 / M4 / M6 + Xuất / Nhập Excel + ô chọn dòng + hàng loạt, 38 khoá i18n vi = en) + khối route `module 06` | — |
| Test | Gate kiến trúc chung của PMS (do GuestClass dựng) + `Modules/PaymentMethod/PaymentMethodControllersPermissionTests` (R67, 14 dòng); test HÀNH VI chưa sinh (D-32 / S11) | — |

## Điểm nối dùng chung đã sửa

- `BE/Modules/App.Modules.PMS/PmsModule.cs` — khối DI Payment + keyed `IImportService "PaymentMethod"`
- `BE/Modules/App.Modules.PMS/Persistence/IPmsDbContext.cs` — `DbSet<Payment> Payments`
- `BE/Modules/App.Modules.PMS/Application/PmsMappingProfile.cs` — 5 cặp Mapster của Payment
- `BE/Modules/App.Modules.PMS/Application/PmsCategoryRegistry.cs` — chỉ chú thích
- `BE/Modules/App.Modules.PMS/README.md` · `BE/Tests/App.Tests.PMS/README.md` — dòng "Hiện có"
- `FE/src/app/features/main/main.routes.ts` — một khối `module 06 PaymentMethod` (path `payment-method`)
- `_contracts/_plan/MODULES.md` · `_contracts/_plan/prompts/README.md` · `_contracts/_plan/prompts/06-PaymentMethod.md` — trạng thái + nhật ký (Bước 5)
- PHỤ THUỘC (không sửa): `Domain/Reservation.cs`, `IReservationRepository` (do #3 BookingStatus tạo, tab vệ tinh) — hoàn nguyên thì DI của module thiếu.

## Việc còn mở

- Dev build FE + xem bằng mắt M1–M4, M6, Nhập / Xuất Excel (chưa ai mở trình duyệt); chạy tay `sso-063`; tạo bảng `dbo.Payment` + nạp 3 dòng khởi tạo + `SeedLedger` — chi tiết ở `backlog.md`.
- 8 quyết định lặp lại của danh mục đã chốt 2026-11-21 theo mặc định (dev «Làm đi»); xem `decisions.md`.
