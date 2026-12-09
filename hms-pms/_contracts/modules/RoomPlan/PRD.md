---
module: RoomPlan
modulePrefix: App
moduleName: Main
status: reviewed
source: prep-prompt.md (DEV CHỐT A-119, 2026-12-01) · F-05-01 / F-05-02 / F-05-04 (dev duyệt 2026-11-21, A-81)
---

# PRD — RoomPlan (Sơ đồ phòng) — MOD-05 · F-05-01 / 02 / 04 · module #29

> Nguồn sự thật: `_architecture/features/F-05-01-lich-phong-kieu-a.md` (R-05-01-1…44), `F-05-02-bang-phong-theo-tang-kieu-b.md` (R-05-02-1…41), `F-05-04-tao-don-keo-tha-cho-khach-vang-lai.md` (R-05-04-1…37) — KHÔNG chép lại, chỉ trích mã — + `prep-prompt.md` (DEV CHỐT A-119) + `_session/decisions.md`.

## 1. Mục đích
Lễ tân, GM và nhân viên buồng phòng nhìn toàn bộ phòng của khách sạn đang mở: **Lịch phòng** theo trục 7 / 15 / 31 ngày (M1) với bảy ô đếm kiêm hộp chọn, hàng công suất, khối Chưa gán phòng và thanh đơn; **Bảng phòng** theo tầng tại ngày hệ thống (M2) với mười hai ô đếm, chú giải chín màu, **bảng chi tiết phòng** (M3) và **chế độ gọn** (M4); lễ tân kéo chọn ô trống trên Lịch để **tạo đơn cho khách vãng lai** (M5, K02 — gọi CMD-01 của MOD-06). Cung cấp kiểm **NA-35** (khoá phòng quá hạn) cho Đóng ngày.

## 2. Thuộc tính
- Module KHÔNG sở hữu bảng: CHỈ ĐỌC (R-05-01-15, R-05-02-11); việc ghi của K02 do CMD-01 (MOD-06 #28) trong một giao dịch TX-01 (R-05-04-22); ba cột buồng phòng do F-05-03 (#30).
- Theo khách sạn (H1, A-83/84): mọi đọc qua repository có phạm vi; Id khách sạn khác ⇒ 403 (R-05-01-1, R-05-02-1, R-05-04-2).
- Trạng thái hiển thị là kết quả tính khi đọc, không lưu, không mã trạng thái (A-45).
- Quyền: `RoomPlan/Index` (xem) · `RoomPlan/CreateReservation` (K02, tệp luồng §3). NA-35 chạy dưới quyền Đóng ngày của MOD-11. Không Xuất / Nhập Excel (A-119 mục 5).

## 3. SQL
Đọc tại chỗ (không dán DDL), mọi bảng `chi-doc`: `_architecture/sql-table/Room.sql`, `Zone.sql`, `Floor.sql`, `RoomType.sql`, `RoomBlock.sql`, `ReservationRoom.sql`, `Reservation.sql`, `ReservationRoomCustomer.sql`, `Partner.sql`, `PartnerGroup.sql`, `Payment.sql`, `BookingStatus.sql`, `RoomAdvancedNote.sql`, `AdvancedNote.sql`, `Hotel.sql` (CF-07, CF-10, CF-12, CF-17, CF-31), `TimeSystem.sql`. Model + repository ĐÃ CÓ hết (entity-reuse-check Bước 0) — không tạo mới.

## 4. Cây thực thể
- Root KỸ THUẬT (dùng chung, KHÔNG sở hữu): `Room` (`shared: true`, `sharedOwner: Room`) — chỉ đọc.
- Đọc: `Zone`, `Floor`, `RoomType`, `RoomBlock` (VW-07), `ReservationRoom` + `Reservation` (VW-03 / VW-04), `Partner` (VW-09 nhóm (a)), `RoomAdvancedNote` + `AdvancedNote` (VW-10), `Hotel`, `TimeSystem` (VW-01). Họ tên khách qua `IReservationService.GetRoomGuests` (VW-21).
- Không quan hệ cha – con (R88): danh sách trong DTO là danh sách TÍNH TOÁN.

## 5. Chức năng / nút
M1: chuyển ngày, khoảng xem, Loại phòng, Màu, Hiển thị, Tìm phòng, Thêm mới (form MOD-06), Làm mới, mở / thu gọn nhóm, bấm thanh đơn (hộp sửa đơn MOD-06), nhấp đúp tên phòng (hộp F-05-03), kéo chọn ô ⇒ M5. M2: ô đếm kiêm lọc, Khu vực / Tầng / Loại phòng, Mã đặt phòng, Tìm phòng, bấm ô ⇒ M3, chọn nhiều + «Đặt trạng thái buồng phòng» (hộp lô F-05-03), Chế độ gọn (M4, năm nút đổi nhanh của F-05-03). M3: Đổi trạng thái buồng phòng, Mở đơn, Đóng. M5: Lưu · Lưu và mở đơn · Đóng.

## 6. Kiểm hợp lệ
R-05-01-18 (khoảng 7 / 15 / 31, ngày đầu D ± 366), R-05-02-29 (Mã đặt phòng 2–20 ký tự, ≤ 100 đơn), R-05-04-4 / 7 (ô chọn đặt được, ≤ CF-10 phòng), R-05-04-12…19 (người đặt, liên hệ, RentalType, giờ, số khách 0–100, màu, giá thủ công), R-05-04-36 (phòng thuộc tập hiển thị). Phần còn lại do CMD-01 kiểm ở máy chủ (R-05-04-13, 21, 23, 25, 30).

## 7. Quyền
| Action | Quyền |
|---|---|
| GetContext · GetSummary · GetRooms · GetCalendar · SearchRooms · GetRoomDetail | Index |
| GetCreateContext · SearchPartners · CheckRooms · CreateReservation | CreateReservation |

## 8. Trạng thái
Không máy trạng thái riêng. K02: — → `RR.Booked` (CMD-01). Trạng thái NỀN tính khi đọc: `ERoomPlanStatus` (Vacant · Occupied · Reserved · OutOfOrder · DueOut); HIỂN THỊ: `ERoomPlanDisplayStatus` (9 giá trị, R-05-01-13).

## 9. Ca biên
Xem «Ngoại lệ & mã lỗi» của ba tệp chức năng (NO_SYSTEM_DATE, DATE_OUT_OF_RANGE, RANGE_INVALID, HOTEL_MISMATCH, NO_MATCH, TOO_MANY_BOOKINGS, NO_BOOKING_MATCH, NOT_FOUND, CELL_NOT_BOOKABLE, ROOM_LIMIT, ERR-ROOM, ERR-LIMIT, ERR-BUSY, ERR-DUP, THIEU_MOC_GIO, PRICE_MISSING, ONLINE_CODE_DUPLICATE, KHOA_PHONG_QUA_HAN) + decisions #3–#9.

## 10. Ghi chú
- Tạo đơn theo phòng chưa có ở MOD-06 (PRD Reservation: «tạo theo phòng (MOD-05, đợt sau)») ⇒ điểm nối HẸP `IReservationByRoomCreator` (tệp mới, partial `ReservationService.CreateByRoom.cs`) TÁI DÙNG `RunCreateAsync` của K01 (decisions #3).
- VW-02 «dạng theo khách sạn» chưa được công bố ⇒ ô đếm tính từ `ReservationRoom` theo đúng định nghĩa (decisions #5).
- Lịch phòng / Bảng phòng: UI đã CHỐT 2026-12-06 trên bản mẫu `features/sample/room-plan` (DEV CHỐT 4 «HOÃN UI/UX» đã trả nợ — decisions #15, ui-debt.md): dựng bằng lớp lõi, không control mới; Bảng phòng mở sẵn.

## 11. CategoryData
Không thêm khoá mới. Dùng `housekeepingStatuses` (EHousekeepingStatus), `RoomBlockTypes` (ERoomBlockType); nhãn của `ERoomPlanStatus` / `ERoomPlanDisplayStatus` ở i18n FE.

## 12. Màn hình (F-05-01 / 02 / 04 Giao diện, dev duyệt 2026-11-21)
| Màn | Loại | Dùng |
|---|---|---|
| M1 `RoomPlanCalendar` — Lịch phòng (route `room-plan`, `?view=calendar`; Bảng phòng M2 là chế độ mở sẵn — Q6) | analytics-dashboard (lưới lịch bespoke — UI chốt 2026-12-06) | GetContext, GetSummary, GetCalendar, GetRooms, SearchRooms, CheckRooms |
| M2 `RoomPlanBoard` — Bảng phòng (cùng route, nút chuyển chế độ) | analytics-dashboard (lưới thẻ bespoke) | GetContext, GetSummary, GetRooms, SearchRooms, GetRoomDetail |
| M3 `RoomPlanRoomDetail` — bảng chi tiết phòng (dialog-xl, footer chỉ Đóng) | detail-dialog | GetRoomDetail |
| M4 `RoomPlanCompactMode` — chế độ gọn (công tắc của M2) | extraScreens STUB | GetRooms (+ Housekeeping/QuickUpdate) |
| M5 `RoomPlanCreateDialog` — tạo đơn từ sơ đồ phòng (dialog-xl) | form-dialog | GetCreateContext, SearchPartners, CheckRooms, CreateReservation |
