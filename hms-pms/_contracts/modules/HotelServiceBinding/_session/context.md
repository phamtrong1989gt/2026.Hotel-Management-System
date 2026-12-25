---
module: HotelServiceBinding
project: PMS          # App.Modules.PMS
feModule: main        # features/main/hotel-service-binding
# scope = glob (từ gốc 1.DzonAI) của DẤU VÂN TAY fp — chuẩn §4. Luôn loại: _session/**, logs/**, bin/**, obj/**, node_modules/**. Dòng bắt đầu `!` = glob LOẠI TRỪ (vd tệp tên ghép của module khác lọt vào `*{M}*`)
# (Khối dưới chỉ là MẪU: `module-session-tool init` GHI ĐÈ bằng scope sinh từ tên module + mọi entity trong model.yaml. Tệp dùng chung / DTO tên riêng thêm tay; kiểm: `scope-gaps`.)
scope:
  - _contracts/modules/HotelServiceBinding/**
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*HotelServiceBinding*
  - src/Apps/PMS/BE/Tests/App.Tests.PMS/Modules/Service/HotelServiceBindingTests.cs
  - src/Apps/PMS/BE/Tests/App.Tests.PMS/Modules/Service/HotelServiceBindingStateTests.cs
  - src/Apps/PMS/FE/src/app/features/main/hotel-service-binding/**
  - src/Apps/PMS/scripts/sql/*sso-072*
  - src/Apps/PMS/FE/scripts/tests/hotel-service-binding*
---

# Context — HotelServiceBinding

## Ý nghĩa module

Gán dịch vụ cấu hình: bảy mã cố định (ROOM_DAY · ROOM_HOUR · EAL_IN · EAL_OUT · CANCEL_FEE · COMPENSATION · DEPOSIT) mỗi mã trỏ tới MỘT dịch vụ của khách sạn — sáu mã đầu là dịch vụ Revenue để hệ thống tự ghi tiền, DEPOSIT là dịch vụ Payment đặt cọc chọn sẵn ở form Tạo đơn. Màn riêng route `hotel-service-binding`, KHÔNG ô chọn Khách sạn (2026-12-13, decisions #13 — khách sạn = đơn vị của vai trò); API vẫn nhận `hotelId` như lựa chọn (A-88) — khác tập được phép ⇒ 403. Module anh em của #15 Service (cùng lượt sinh). Menu: «Thiết lập ▸ Dịch vụ và sản phẩm» (sso-096).

## Đã sinh và đã vibe

| Lớp | Sinh bởi bộ sinh | Thêm bằng vibe |
|---|---|---|
| Spec | PRD.md + module / model / api / screens.yaml, 2026-11-22 (5 action, 1 bảng cố định 6 dòng + 1 hộp Gán / Đổi + 1 hộp xác nhận Bỏ gán) | — |
| BE | `/developer` 2026-11-22: `HotelServiceBindingService` + `HotelServiceBindingController` (5 endpoint) + `HotelServiceBinding` / `HotelServiceBindingCodes` / EF / repository (khoá tổ hợp, `IHotelScoped`); dùng chung điểm nối với module Service |  2026-12-03 (A-142): `ExpectedServiceId` (Save + `DeleteHotelServiceBindingCommand`), giao dịch Serializable, deadlock ⇒ ConcurrentWrite, catch `HotelAccessDeniedException` riêng; sso-072 bỏ `Detail` · 2026-12-14: `SearchEligibleServices` trả tối đa 500 (trước 50) |
| FE | `pt-dev` PHASES fe 2026-11-22: `features/main/hotel-service-binding` (9 tệp: lưới SÁU dòng cố định + ô lọc Khách sạn · hộp Gán / Đổi (Khách sạn chọn sẵn + khoá) · xác nhận Bỏ gán · i18n vi = en 57 khoá) + route `hotel-service-binding`; 9 + 12 ca node (`hotel-service-binding.util` · `-wiring`) |  2026-12-03: `onContextChanged` khuôn Floor (`contextChangeAction` · `acceptHotels`), Bỏ gán chụp lượt + dịch vụ đang thấy, hộp Gán / Đổi chặn khi đổi khách sạn + ERR-STATE ⇒ đóng hộp; i18n `hotelChanged` · 2026-12-13: bỏ ô Khách sạn (màn + hộp), FE không gửi `hotelId`, ẩn cột mã, tiêu đề / câu xác nhận không nêu mã · 2026-12-13/14: hộp Gán / Đổi (`dialog-lg`) chọn dịch vụ bằng `g-simple-table` (radio + bấm dòng, Loại · Giá · Thuế · Phí), lọc theo tên (không dấu) và loại trên danh sách đã nạp; nạp trước khi mở (`openWhenReady`) |
| Test | `Modules/Service/HotelServiceBindingTests` (8 ca) + `ServiceControllersPermissionTests.BangQuyen_HotelServiceBinding` |  2026-12-03: `HotelServiceBindingStateTests` (6 ca) + node `hotel-service-binding.util` (hàm thuần mới) / `-wiring` |

## Điểm nối dùng chung đã sửa

Xem `modules/Service/_session/context.md` (cùng lượt, cùng điểm nối: `PmsModule.cs`, `IPmsDbContext.cs`, README, script `sso-072`).

## Việc còn mở

- Q-75 — một đơn vị nhiều khách sạn (quyết định kiến trúc riêng).
- Việc để sau: xem [backlog.md](backlog.md). Đợt sửa UI 2026-12-13/14 đã đóng (decisions #16).
