---
module: Reservation
modulePrefix: App
dataContext: B
version: 1
bmad_artifact: PRD
format_version: 1
generated: 2026-11-29
generator: /spec-prep (pt-dev, gen-module #28, lượt 1 — spec + be)
status: draft
---

# PRD — Reservation (Đơn đặt phòng) — MOD-06 · ĐỢT 1 (A-104)

> Đầu vào: `prep-prompt.md` (DEV CHỐT A-104, 2026-11-29; KHÔNG sửa) thắng prompt module `_plan/prompts/28-Reservation.md` · `_architecture/features/F-06-01, 02, 03, 05, 09` (nguồn chuẩn của quy tắc `R-06-0n-*`, KHÔNG chép lại ở đây) · conventions §3 (H1).
> MỘT module / MỘT controller `Reservation` (route `api/main/Reservation`): 21 endpoint đợt 1. Đợt 2 (F-06-04, 06), đợt 3 (F-06-07, 08, 10, 14, 15 — sau #31 Folio), đợt 4 (F-06-11, 12, 13) KHÔNG hiện thực.

## 0. Executive Summary
- **Mục đích:** Lễ tân xem / tìm đơn của MỘT khách sạn, mở hộp đơn xem phòng-đơn, giá, khách; tạo đơn theo loại phòng (K01, không thanh toán); xếp phòng (K04); Check-in (K05); quản lý khách trong phòng (F-06-09).
- **Độ phức tạp:** Very High — năm giao dịch có khoá hàng (TX-01/02/03/10), chống trùng `RequestId`, INV-15 (không trùng lịch phòng, khoảng chiếm theo phút + CF-17), tra giá VW-08, cấp `BookingReference` toàn hệ thống, ba hợp đồng với module khác (CMD-04, CMD-09, VW-09).
- **Rủi ro chính:** (1) `Reservation` chuyển sang `IHotelScoped` đổi constructor repository ⇒ sửa 5 bộ dựng test của module khác; (2) chưa có bảng đếm `BookingReference` (H5, QP-7) — dùng khoá ứng dụng + chỉ mục duy nhất (GAP); (3) khoá hàng chỉ kiểm được trên SQL Server thật (test chỉ đo câu lệnh / thứ tự gọi); (4) GATE-11, EV-24, EV-30, GATE-08 chưa có bên nối (module Customer / RoomBlock chưa phát) — hoãn có ghi.

## 1. Phạm vi đợt 1
| Chức năng | Có | Không |
|---|---|---|
| F-06-01 Xem và tìm đơn | danh sách, hộp đơn bốn khối (đọc), dải tạm giữ quá hạn, banner hạng cao, xuất danh sách phòng-đơn | VW-03 đếm nhóm, VW-04 / VW-21 cho module khác (hợp đồng đọc chưa ai gọi), số dư Folio (MOD-08) |
| F-06-02 Tạo đơn | K01 theo loại phòng, giá VW-08, giá nhập tay, tạm giữ, `OnlineCode`, EV-01 | thanh toán / đặt cọc, tạo theo phòng (MOD-05, đợt sau), CMD-08 |
| F-06-03 Xếp phòng | gán / sửa phòng khi Booked, phòng trống, VW-02 dạng loại phòng | GATE-08, VW-02 dạng lịch phòng, xếp tự động (đợt 4) |
| F-06-05 Check-in | kiểm chặn thứ tự, cảnh báo mềm, giá đêm còn lại, EV-03, CMD-09 sau commit | hoàn tác Check-in (F-06-10), kiểm của MOD-08 (GATE-02 phần MOD-08) — chưa có bên đăng ký |
| F-06-09 Khách trong phòng | xem, gán có sẵn, thêm mới (CMD-04), sửa giờ, gỡ, tick Không có giấy tờ, EV-19 | GATE-11, EV-24, EV-30 (chưa có phát từ Customer) |

## 2. Dữ liệu
- Năm bảng đã có model + repository: `Reservation` (26 cột), `ReservationRoom` (28), `ReservationRoomPrice` (10), `ReservationRoomCustomer` (9), `RoomMoveHistory` (12, chưa ghi). Dùng nguyên, chỉ thêm hàm. Không `Nights`.
- Đọc: Partner, PartnerGroup, Customer (qua `ICustomerDirectory`), Room, RoomType, Zone, Floor, RoomBlock, RoomConnection, Hotel, HotelServiceBinding, Payment, BookingStatus, GuestClass, TimeSystem. Ghi: `CommandRequest`.
- KHÔNG tạo `BatchOperation`, `BatchOperationItem`, `FolioSetting`.

## 3. Quyền (`Reservation/<Action>`, R67)
`Index` · `Detail` · `Export` · `Create` (K01) · `AssignRoom` (K04) · `CheckIn` (K05) · `ManageGuest` (F-06-09; [AI-PROPOSED] gộp sáu mã M06-F09-* thành một quyền). Các quyền `AddRoom`, `Cancel`, `ChangeRoom`, `CheckOut`, `NoShow`, `UndoCancel`, `UndoCheckIn`, `UndoCheckOut` thuộc đợt sau — script `sso-095` chỉ đăng ký quyền đã có endpoint. Mã nhạy cảm `M06-F02-SET_MANUAL_PRICE`, `M06-F02-OVERRIDE_PRICE_GROUP` giai đoạn 1 luồng phẳng (D12): chưa kiểm riêng ở máy chủ — ghi backlog.

## 4. Không làm / để sau
Xem `api.yaml → deferred` và `_session/backlog.md`.
