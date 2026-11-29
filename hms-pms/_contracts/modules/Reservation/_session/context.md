---
module: Reservation
project: PMS          # App.Modules.PMS
feModule: main        # features/main/reservation
scope:
  - _contracts/modules/Reservation/**
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*Reservation*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/Persistence/IBookingReferenceSequence.cs
  - src/Apps/PMS/BE/Tests/App.Tests.PMS/Modules/Reservation/**
  - src/Apps/PMS/BE/App.Api.PMS/Export/Reservation/**
  - src/Apps/PMS/FE/src/app/features/main/reservation/**
  - src/Apps/PMS/FE/scripts/tests/reservation-*.test.mjs
  - src/Apps/PMS/scripts/sql/*reservation*
---

# Context — Reservation

## Ý nghĩa module

Đơn đặt phòng của MỘT khách sạn (MOD-06, module #28, ĐỢT 1 — A-104): Lễ tân xem / tìm đơn và phòng-đơn, tạo đơn theo loại phòng (K01, không thanh toán), xếp phòng (K04), Check-in (K05) và quản lý khách trong phòng (F-06-09). Nghiệp vụ đặc thù: năm giao dịch có khoá hàng (TX-01/02/03/10), chống trùng `RequestId`, INV-15 (không trùng lịch phòng), tra giá VW-08, cấp `BookingReference` toàn hệ thống. Đợt 2–4 (sửa đơn, đổi phòng, check-out, huỷ / noshow, hoàn tác, hàng loạt, nhập khách) chưa làm.

## Đã sinh và đã vibe

| Lớp | Sinh bởi bộ sinh | Thêm bằng vibe |
|---|---|---|
| Spec | PRD · module · model · api (21 endpoint) · screens (9 màn) · flow · ui-debt (2026-11-29) | — |
| BE | `ReservationService` (.Read · .Lookup · .Export · .Create · .Assign · .CheckIn · .Guests · .Helpers) · `ReservationRules` · `ReservationAvailability` (VW-02) · `ReservationRepository` (.Search · .Locks · .Sequence) · lệnh / DTO / sự kiện EV-01, 02, 03, 19 · controller (21 action) | — |
| FE | CHƯA (lượt 2) | — |
| Test | BE `Tests/App.Tests.PMS/Modules/Reservation` (xem history) | — |

## Điểm nối dùng chung đã sửa

- `BE/Modules/App.Modules.PMS/PmsModule.cs` — khối «MOD-06 Đặt phòng»: `IReservationRowLock`, `IBookingReferenceSequence` (cùng thể hiện `ReservationRepository`), `IReservationAvailability`, `IReservationService`.
- `BE/Modules/App.Modules.PMS/Domain/Reservation.cs` — thêm `IHotelScoped`; `Persistence/ReservationRepository.cs` — chuyển sang `HotelScopedRepository` (constructor thêm `IHotelContext`); `IReservationRepository.cs` — thêm `SearchFilteredAsync`, `CountOverdueHoldAsync`.
- Test module khác: 5 bộ dựng (BookingStatus, Customer, Partner, PartnerGroup, PaymentMethod) thêm `hotel` vào `new ReservationRepository(...)`; Partner / PartnerGroup gieo `Reservation` bằng SQL thô; `HotelScopeArchitectureTests` gỡ `typeof(Reservation)` khỏi `OutstandingReadOnlyModels`; `AppLogObjectIdRulesTests` thêm `Allow` cho `ReservationService.Helpers.cs`.
- `scripts/sql/2026-11-29_sso-095_reservation.sql` + dòng ở `scripts/sql/README.md`.

## Việc còn mở

- Lượt FE (lượt 2); GATE-11 / EV-24 / EV-30 / GATE-08 / VW-03 đếm nhóm / VW-04 / VW-21; cảnh báo đơn trùng đối tác / điện thoại; mã nhạy cảm giá nhập tay; bảng đếm `BookingReference` — xem `backlog.md`, `decisions.md` (#12, #13, #14, #20).
