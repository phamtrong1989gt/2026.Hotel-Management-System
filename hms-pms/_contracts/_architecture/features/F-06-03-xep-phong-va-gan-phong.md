---
id: F-06-03
name: Xếp phòng và gán phòng
module: ReservationStay
module_no: 6
actor: LE_TAN — Lễ tân
trang_thai: chot
ma: da-sinh
sources: [16_NEW_BusinessFlow §2.1 §3, doc/modules/MOD-06_dat-phong-luu-tru/04_F03_xep-phong-va-gan-phong.md, doc/modules/MOD-06_dat-phong-luu-tru/01_quy-tac-chung.md, doc/modules/MOD-06_dat-phong-luu-tru/05_du-lieu.md, A-09, A-10, A-18, A-55, A-59, A-60, A-62, A-67, Q-63, Q-64, BR-M06-037, BR-M06-038, BR-M06-039, BR-M06-040, BR-M06-041, BR-M06-042, BR-M06-043, BR-M06-044, BR-M06-045, BR-M06-165, BR-M06-196, DC-08, DC-14, GATE-01, GATE-08, INV-06, INV-15, INV-16, TX-02, TX-11, VW-02, VW-07, XF-02, EV-02]
tables:
  - sql-table/ReservationRoom.sql | doc-ghi
  - sql-table/ReservationRoomPrice.sql | doc-ghi
  - sql-table/Reservation.sql | chi-doc
  - sql-table/Room.sql | chi-doc
  - sql-table/RoomType.sql | chi-doc
  - sql-table/Floor.sql | chi-doc
  - sql-table/Zone.sql | chi-doc
  - sql-table/RoomBlock.sql | chi-doc
  - sql-table/RoomConnection.sql | chi-doc
  - sql-table/Hotel.sql | chi-doc
  - sql-table/TimeSystem.sql | chi-doc
  - sql-table/CommandRequest.sql | doc-ghi
enums: [EReservationRoomStatus, ERentalType, EHousekeepingStatus, EProcessLogAction]
open: []
---

# F-06-03 — Xếp phòng và gán phòng

## Mục tiêu
Cho Lễ tân gán phòng cụ thể (`RoomId`) cho phòng-đơn còn `RR.Booked` và sửa sang phòng khác cùng loại, bằng hàm gán phòng dùng chung của MOD-06. Chức năng còn công bố khung nhìn khả dụng phòng VW-02 (công thức tồn) cho MOD-05 và MOD-15, và đăng ký kiểm tra của MOD-06 vào cổng khoá phòng GATE-08 do MOD-02 làm chủ (F-02-06, F-02-05, F-02-01).

Chức năng là chức năng của một key ở luồng 1 (tệp luồng `16_NEW_BusinessFlow.md` mục 2.1 và §3), tác nhân Lễ tân (`LE_TAN`):

| Key | Tên | Hành động nhật ký | Trạng thái (từ → sang) | Quyền ở tệp luồng |
|---|---|---|---|---|
| **K04** | Xếp phòng (thủ công hoặc tự động) | `AssignRoom` | `RR.Booked` → giữ (không đổi trạng thái) | `Reservation/AssignRoom` |

F-06-03 là đường **thủ công** của K04 (xếp từng phòng-đơn); đường tự động xếp nhiều phòng-đơn của một đơn là F-06-12 cùng key K04. Xếp phòng không đổi `Status` nhưng là điều kiện bắt buộc của K05 Check-in (phải có `RoomId`, F-06-05). Hàm gán phòng này cũng được F-06-02 (tạo đơn theo phòng), F-06-04 (thêm phòng) và F-06-06 (Đổi phòng) dùng lại. VW-02 và kiểm tra GATE-08 là phần máy chủ, không phải key.

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO và có vai trò gán đủ quyền (quyền theo `Controller/Action` ở SSO, A-09; luồng phẳng D12).
- Phòng-đơn đang `RR.Booked` (phòng-đơn `RR.Checkin` dùng F-06-06; nhóm Cuối `RR.Checkout`, `RR.Cancel`, `RR.NoShow` không gán được); khách sạn đang mở là khách sạn của phòng-đơn (A-10).
- Khách sạn có dòng `TimeSystem` (ngày hệ thống đọc qua VW-01, DC-01) và có ít nhất một phòng đang Sử dụng cùng loại với phòng-đơn.
- Khoá phòng hiệu lực đọc qua ba cột tính ra `EffectiveFrom`, `EffectiveTo`, `IsOverdue` của VW-07 (MOD-02, F-02-06).
- Bên đăng ký thêm vào GATE-01 (MOD-04, về sau): giai đoạn 1 chưa có bên đăng ký nào (EP-05, EP-12).

## Luồng chính
**Xem phòng trống của một phòng-đơn** (M06-F03-VIEW; thao tác chỉ xem, không phải key)
1. Người dùng chọn phòng-đơn `RR.Booked` ở bảng Danh sách phòng của hộp thoại đơn (F-06-01) rồi bấm mục Xếp phòng ở menu hành động của dòng, hoặc mở ô Phòng trong hộp thoại cập nhật đơn phòng (F-06-04): hệ thống nạp lại phòng-đơn mới nhất; không còn Booked thì khoá và báo `ERR-STATE`.
2. Hệ thống tìm phòng trống đúng loại phòng và khoảng ngày của phòng-đơn (BR-M06-039, BR-M06-041), hiện danh sách kèm Tồn của loại phòng đọc qua VW-02; đơn có từ 2 phòng-đơn thì phòng có phòng thông nhau còn trống xếp đầu danh sách kèm nhãn "thông nhau".
3. Nút Làm mới lại phòng hợp lệ chạy lại truy vấn vì phòng trống đổi liên tục.

**Gán hoặc sửa phòng — key K04 `AssignRoom` (`RR.Booked` → giữ)** (M06-F03-ASSIGN)
1. Người dùng chọn một phòng rồi bấm Gán phòng: giao diện dùng `RequestId` sinh MỘT lần cho ý định này (khi mở hộp thoại, giữ khi bấm lại hoặc tải lại, DC-08), gửi lệnh kèm `ExpectedStatus` 1 và `ExpectedRoomId` (trống khi gán lần đầu).
2. Máy chủ tra `RequestId` (đã Thành công thì trả kết quả cũ, không ghi lần hai), mở giao dịch TX-02: khoá chia sẻ `TimeSystem`, khoá `Room` (phòng mới và, khi sửa sang phòng khác, cả phòng cũ là `ExpectedRoomId`, theo mã tăng dần), khoá `ReservationRoom`.
3. Đọc lại phòng-đơn dưới khoá, so `ExpectedStatus` và `ExpectedRoomId` (lệch thì `ERR-STATE`, không đổi gì); chạy GATE-01 theo LF-M06-01 với INV-15 dưới khoá (phòng vừa bị phòng-đơn khác giữ thì `ERR-ROOM` nêu `BookingReference` của đơn đang giữ).
4. Hợp lệ: ghi `ReservationRoom.RoomId`, `UpdatedDate`, `UpdatedUser`; đặt `RoomId` của các dòng `ReservationRoomPrice` hiệu lực có `Date` không nhỏ hơn ngày hệ thống; ghi EV-02 vào hàng đợi sự kiện trong cùng giao dịch; lõi ghi nhật ký `AssignRoom`; commit; đóng hộp thoại và nạp lại bảng Danh sách phòng.

**Công bố khả dụng phòng — VW-02** (chỉ đọc, phục vụ MOD-05 và MOD-15; không phải key)
1. MOD-05 hoặc MOD-15 gọi VW-02 kèm `HotelId`, một phòng, danh sách phòng hoặc một loại phòng và khoảng ngày; máy chủ đối chiếu `HotelId`.
2. MOD-06 tính theo công thức tồn trên phòng-đơn Booked, Checkin và khoá phòng hiệu lực, trả đúng đầu ra ở R-06-03-15 và R-06-03-16; không ghi gì.

**Kiểm tra đăng ký vào GATE-08** (MOD-02 chạy khi khoá phòng, đổi loại phòng hoặc ngừng sử dụng phòng; không phải key)
1. MOD-02 trong TX-11 giữ khoá độc quyền `Room`, gọi kiểm tra của MOD-06 kèm `RoomId` và khoảng xét.
2. MOD-06 chỉ đọc: tìm phòng-đơn Checkin và phòng-đơn Booked giao khoảng xét, trả danh sách vướng (Chặn hoặc Cảnh báo) cho MOD-02 gộp (R-06-03-18).

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-06-03-1 | Chức năng thuộc key K04 `AssignRoom` (`RR.Booked` → giữ, quyền `Reservation/AssignRoom`): xếp phòng KHÔNG đổi `ReservationRoom.Status` hay `Reservation.Status`, KHÔNG ghi `RoomMoveHistory`, KHÔNG ghi `Room` hay `StatusDateSystem`. F-06-03 là đường thủ công, đường tự động cùng key K04 ở F-06-12; xếp nhiều phòng-đơn của một đơn là lô (mỗi phòng-đơn một TX-02, dòng thua nhận `ERR-ROOM`). | 16_NEW_BusinessFlow §3, BR-M06-045, BR-M06-165, A-18 |
| R-06-03-2 | Mọi thao tác chỉ xử lý khách sạn đang mở: `HotelId` của lệnh và truy vấn khớp `HotelId` của phòng-đơn, máy chủ từ chối khi sai, kể cả gọi thẳng API. `RoomId` và `RoomTypeId` của lệnh phải cùng `HotelId` với phòng-đơn (INV-16); phòng không có ở khách sạn của phòng-đơn thì từ chối "Phòng không thuộc khách sạn này". | BR-M06-001, BR-M06-039, A-10, INV-16 |
| R-06-03-3 | Chỉ gán được khi phòng-đơn đang `RR.Booked`. Phòng-đơn `RR.Checkin` KHÔNG có đường sửa trực tiếp `RoomId` (phải dùng Đổi phòng F-06-06, INV-06); phòng-đơn nhóm Cuối không gán được. Mục Xếp phòng ở menu chỉ hiện trên phòng-đơn Booked. | BR-M06-040, INV-06 |
| R-06-03-4 | Hàm gán phòng chỉ chấp nhận phòng thoả đủ: cùng `HotelId` và cùng `RoomTypeId` với phòng-đơn; `Room.Status` true; không bị khoá hiệu lực giao [ngày nhận, ngày trả) của phòng-đơn; không có phòng-đơn Booked hoặc Checkin khác (loại trừ chính phòng-đơn đang gán) có khoảng chiếm giao khoảng đó (INV-15). Kiểm theo thứ tự này và dừng ở lỗi đầu tiên, kể cả khi gọi thẳng API: "Phòng không thuộc khách sạn này"; "Phòng [mã phòng] đã ngừng sử dụng"; "Phòng [mã phòng] không cùng loại phòng đã đặt"; "Phòng [mã phòng] đang [lý do] trong khoảng [ngày nhận] đến [ngày trả]"; trùng lịch thì `ERR-ROOM`. | BR-M06-039, INV-15, INV-16 |
| R-06-03-5 | Khi phòng-đơn còn Booked, Lễ tân gán và sửa `RoomId` tự do: gán lần đầu từ trống hoặc sửa sang phòng khác cùng loại; việc này KHÔNG ghi `RoomMoveHistory` (chỉ Đổi phòng khi Checkin mới ghi). Chức năng KHÔNG có thao tác đưa `RoomId` về trống; muốn đổi thì gán sang phòng khác. `RoomId` về trống chỉ do F-06-04 (đổi loại phòng) và F-06-15 (hoàn tác Huỷ hoặc NoShow khi phòng đã bị giữ) làm, rồi xếp lại ở đây. | BR-M06-040, GAP-07 |
| R-06-03-6 | Danh sách phòng trống gồm các phòng thoả R-06-03-4, sắp theo `Floor.Order`, rồi `Room.Order` trong cùng tầng, rồi mã phòng tăng dần. Với đơn có từ 2 phòng-đơn (không cần `IsVisitors`, không cần cùng loại), phòng có `RoomConnection` tới một phòng trống khác xếp đầu danh sách kèm nhãn "thông nhau"; đây chỉ là ưu tiên hiển thị, KHÔNG bắt buộc. Danh sách rỗng thì hiện "Không còn phòng trống đúng loại và khoảng ngày". Mỗi dòng nêu mã phòng, tầng, khu vực, trạng thái buồng phòng (chỉ đọc, `Room.HousekeepingStatus`). | BR-M06-041, VW-19, VW-07 |
| R-06-03-7 | Khoảng chiếm của phòng-đơn là [`CheckInTime`, `CheckOutTime`) tính theo PHÚT cho cả `RentalType` ngày và giờ (ngày nhận và ngày trả ghép với giờ chuẩn của phòng-đơn), cộng khoảng đệm CF-17 (`Hotel.CleaningBufferMinutes`) sau thời điểm trả của phòng-đơn đứng trước; hai phòng-đơn Booked hoặc Checkin cùng phòng KHÔNG ĐƯỢC giao nhau. Phòng-đơn nhóm Cuối KHÔNG giữ lịch phòng. **ĐỔI 2026-12-04 theo dev (Reservation decisions #107 mục 1, 4 — thay cách tính quá hạn của #106 mục 5 «ngày trả ≤ ngày hệ thống», chỉ thuê ngày):** phòng-đơn Checkin là QUÁ HẠN ⇔ `CheckOutTime` < GIỜ NGHIỆP VỤ HIỆN TẠI (= ngày hệ thống + giờ đồng hồ hiện tại; đồng hồ đã sang ngày sau ngày hệ thống ⇒ cuối ngày hệ thống — `ReservationActualTimeRules.BusinessNow`) và chưa Check-out. Không quá hạn ⇒ chiếm [`CheckInTime`, `CheckOutTime` + đệm CF-17); quá hạn ⇒ chiếm tới 0:00 SAU ngày hệ thống (nếu muộn hơn giờ trả + đệm) — áp MỌI kiểu thuê (khách thuê GIỜ ở quá giờ giữ phòng thật tới hết ngày hệ thống; Tồn vẫn không tính thuê giờ — R-06-03-15) và MỌI chỗ kiểm phòng thật: phòng trống (GetEmptyRooms), Xếp phòng (Assign), Đổi phòng (Move), Sửa ngày (EditRoom — gia hạn vẫn loại chính phòng-đơn của nó, #106 mục 1), Tạo đơn theo phòng / kiểm phòng của Sơ đồ phòng (MOD-05), hoàn tác Check-out (khoảng SAU hoàn tác — F-06-14) / Huỷ. Giờ nghiệp vụ đọc ở MỘT chỗ (`IReservationAvailability.BusinessNow`, đồng hồ tiêm được cho test). Ví dụ: khách trả X 12:00 — lúc 08:00 ngày X phòng TRỐNG từ 12:00 + đệm (xếp khách khác được, gia hạn khách sắp đến được); lúc 13:00 chưa Check-out ⇒ phòng BẬN tới hết ngày X (`ERR-ROOM`). (Cũ, #106 mục 5: quá hạn ⇔ ngày trả ≤ ngày hệ thống, chỉ thuê ngày — giữ để đối chiếu.) | BR-M06-038, INV-15, CF-17, CF-07 |
| R-06-03-8 | Phòng bị khoá hiệu lực là phòng có `RoomBlock` mà MOD-06 đọc ba cột tính ra `EffectiveFrom`, `EffectiveTo`, `IsOverdue` của VW-07 (MOD-02 làm chủ, F-02-06); MOD-06 KHÔNG tự suy hiệu lực từ `StartDate`, `PlannedEndDate`, `ActualEndDate`. Khoảng hiệu lực nửa mở [`EffectiveFrom`, `EffectiveTo`); `EffectiveTo` trống là hiệu lực tới khi đóng; `IsOverdue` true thì khoá vẫn hiệu lực. Xét khoảng lưu trú: hiệu lực khi `EffectiveFrom` nhỏ hơn ngày trả và (`EffectiveTo` trống hoặc ngày nhận nhỏ hơn `EffectiveTo`). Phép so này dùng NGÀY của khoảng lưu trú [ngày nhận, ngày trả) (nhận và trả cùng ngày ⇒ chiếm đúng ngày nhận), KHÔNG dùng giờ: khoá bắt đầu đúng ngày trả không chặn phòng-đơn đó (review 2026-12-25 A2-3 — mã từng so theo giờ nên chặn oan; sửa 2026-12-26). Lý do hiện cho người dùng là `Reason` của khoá. | BR-M06-037, GAP-34, INV-15, dev 2026-12-26 |
| R-06-03-9 | Khoá chưa bắt đầu (`EffectiveFrom` lớn hơn ngày hệ thống) vẫn chặn gán phòng và tạo đơn khi khoảng [ngày nhận, ngày trả) giao khoảng hiệu lực, nhưng KHÔNG chặn Check-in hôm nay (F-06-05). Khoá có hiệu lực rỗng (`EffectiveTo` không lớn hơn `EffectiveFrom`) không chặn gì ở mọi phép xét và không làm phòng-đơn Booked của phòng đó mang huy hiệu "cần xếp lại". | BR-M06-196, GAP-34 |
| R-06-03-10 | Gán phòng là MỘT giao dịch TX-02 theo thứ tự khoá `TimeSystem` (chia sẻ), `Room` (theo mã tăng dần), `ReservationRoom`; so sánh-rồi-ghi với `ExpectedStatus` 1 và `ExpectedRoomId` (trống khi gán lần đầu, bằng `RoomId` giao diện đã đọc khi sửa sang phòng khác): lệch một trong hai thì `ERR-STATE`, không đổi gì, không ghi đè im lặng (hai Lễ tân cùng sửa phòng-đơn đang ở phòng 201, người thứ nhất đổi sang 203 thì người thứ hai gửi `ExpectedRoomId` 201 và nhận `ERR-STATE`). | BR-M06-042, BR-M06-008, TX-02 |
| R-06-03-11 | Dưới khoá, chạy GATE-01 theo LF-M06-01 với INV-15: phòng vừa bị phòng-đơn Booked hoặc Checkin khác giữ trong khoảng chiếm (kể cả CF-17) thì `ERR-ROOM` với thông điệp nêu `BookingReference` của đơn đang giữ; người ghi sau nhận lỗi và KHÔNG gán trùng. Hai phiên gán cùng phòng cho hai phòng-đơn trùng khoảng ngày cho đúng một kết quả hợp lệ. | BR-M06-042, BR-M06-165, INV-15 |
| R-06-03-12 | Phòng-đơn Booked KHÔNG có chốt chặn ràng buộc duy nhất ở cơ sở dữ liệu (khoảng chiếm giao nhau không biểu diễn được); chốt của việc gán là khoá `Room` và kiểm lại INV-15 trong TX-02. Ràng buộc duy nhất `UX_ReservationRoom_RoomId_Checkin` chỉ chạm khi phòng-đơn sang Checkin (F-06-05). Bộ nhớ đệm hoặc khoá nhanh, nếu dùng, chỉ để từ chối sớm và KHÔNG là nguồn chân lý. Kiểm lại lúc Đóng ngày bằng NA-25 phần (c). | BR-M06-165, BR-M06-163, GAP-46, A-62 |
| R-06-03-13 | MOD-06 làm chủ GATE-01 (tạo, gán, đổi, sửa ngày phòng-đơn). Kiểm sẵn: không trùng lịch và không khoá hiệu lực (INV-15, khoảng chiếm theo phút kèm CF-17); số phòng-đơn của đơn không vượt CF-10 (INV-26, `ERR-LIMIT`); ~~khi CF-16 đã đặt thì vượt tồn quá giới hạn là chặn `ERR-LIMIT`~~ **ĐỔI 2026-12-04 theo dev (không cho đặt vượt):** số phòng giữ của mỗi (loại phòng, đêm) không vượt Tồn THẬT ở bất kỳ đêm nào khi tạo / thêm / làm dài thêm / đổi loại / hoàn tác Huỷ — thiếu ⇒ `HET_PHONG` (F-06-02 R-06-02-8; CF-16 không dùng); đủ giá từng đêm hoặc có giá thủ công (GAP-02). Mọi kiểm tra đã đăng ký vào cổng chạy theo LF-M06-01: không trả được kết quả (lỗi, quá CF-12 giây) thì tính là một vướng mức Chặn "Không kiểm tra được điều kiện của [module]" (quá thời gian có mã vướng `QUA_THOI_GIAN`). | BR-M06-043, LF-M06-01, CF-10, CF-12, CF-16, GATE-01 |
| R-06-03-14 | Gán phòng ghi `ReservationRoom.RoomId` kèm `UpdatedDate`, `UpdatedUser` (để MOD-08 quy trách nhiệm qua VW-03) và đặt `RoomId` của các dòng `ReservationRoomPrice` hiệu lực có `Date` không nhỏ hơn ngày hệ thống; dòng giá của đêm trước ngày hệ thống GIỮ NGUYÊN (INV-01). Ghi EV-02 (mã phòng-đơn, `RoomId`, khoảng ngày, `BatchId` khi chạy lô) vào hàng đợi sự kiện trong cùng giao dịch; chưa có bên nhận EV-02, MOD-05 làm mới sơ đồ phòng bằng đọc VW-02, VW-03. Phát sự kiện qua outbox của lõi [chờ A-55]. | BR-M06-042, BR-M06-162, INV-01, EV-02, A-55 |
| R-06-03-15 | VW-02 dạng một nhận `HotelId`, một phòng, danh sách tối đa 50 `RoomId` (một trang) hoặc một loại phòng, kèm khoảng ngày nửa mở: với phòng hoặc danh sách phòng trả, cho từng phòng, các phòng-đơn Booked hoặc Checkin đang giữ phòng (mã phòng-đơn, mã đơn, `BookingReference`, ngày nhận, ngày trả, `Status`) và cờ khoá hiệu lực kèm lý do; với loại phòng trả `TotalRooms`, `HeldRooms`, `Available` (Tồn, có thể âm) và danh sách phòng trống. Tồn của một loại phòng cho đêm d: số phòng `Status` true thuộc khu vực cho thuê (`Zone` loại Hotel) không bị khoá hiệu lực giao đêm d, trừ số phòng-đơn Booked hoặc Checkin của loại đó giao đêm d (**ĐỔI 2026-12-04 theo dev: thuê giờ không chiếm tồn** — CHỈ phòng-đơn `RentalType` ngày vào `HeldRooms`; phòng-đơn thuê giờ coi như phòng TRỐNG với Tồn, nhưng VẪN giữ lịch PHÒNG THẬT theo R-06-03-7 / INV-15 — module Reservation decisions #95.1); chỗ bị giữ tính theo loại của phòng thực tế đang ở (`Room.RoomTypeId`), không theo loại đã đặt. **ĐỔI 2026-12-04 theo dev (Reservation decisions #104 — Tồn theo KHOẢNG THỜI GIAN):** khi có khoảng của đơn đang lập (ô Tồn / GetAvailability, kiểm `HET_PHONG`, phòng trống của Xếp phòng) mỗi phòng-đơn thuê ngày Booked / Checkin chiếm [giờ nhận, giờ trả + đệm dọn CF-17) (Checkin quá hạn: tới 0:00 sau ngày hệ thống — giữ như #102), khoá phòng hiệu lực các đêm [f, e) chiếm [f + giờ nhận chuẩn, e + giờ trả chuẩn); Tồn = nhỏ nhất theo THỜI ĐIỂM trong [giờ nhận, giờ trả + đệm) của đơn (quét theo mốc — `ReservationStockTimeline`, O(n log n)); đúng giờ chuẩn và đệm < giờ nhận − giờ trả chuẩn ⇒ y hệt theo đêm (test đối chiếu ngẫu nhiên). Không có khoảng đơn (sơ đồ phòng RoomPlan, dashboard, báo cáo) ⇒ giữ THEO ĐÊM. **ĐỔI 2026-12-04 theo dev (Reservation decisions #102 mục 2, 3):** phòng-đơn ĐANG Ở (Checkin) thuê ngày có ngày trả dự kiến ≤ ngày hệ thống (ở quá hạn — chưa Check-out / chưa gia hạn) VẪN giữ đêm NGÀY HỆ THỐNG (CHỈ đêm đó; đêm sau ngày hệ thống không tính; Booked quá hạn và thuê giờ không) cho tới khi Check-out / gia hạn — áp mọi nơi đọc VW-02 (ô Tồn / GetAvailability, `HET_PHONG`, Available của phòng trống theo loại, sơ đồ phòng, dashboard); phép tính = CỘNG DỒN THEO MỐC (mỗi phòng-đơn +1 đêm đầu / −1 sau đêm cuối theo loại, khoá phòng gộp khoảng theo phòng rồi trừ cùng cách, cộng dồn tiền tố theo đêm — `ReservationStockMath`) thay đếm lồng, kết quả y hệt (test đối chiếu ngẫu nhiên). Danh sách `RoomId` rỗng hoặc quá 50 bị từ chối. **ĐỔI 2026-12-04 theo dev (Reservation decisions #107 mục 1 — thay «ngày trả dự kiến ≤ ngày hệ thống» của #102 và «Checkin quá hạn: tới 0:00 sau ngày hệ thống» của #104 ở trên):** «quá hạn» tính theo GIỜ: phòng-đơn Checkin quá hạn ⇔ `CheckOutTime` < giờ nghiệp vụ hiện tại (ngày hệ thống + giờ đồng hồ — cùng định nghĩa R-06-03-7, `ReservationStockMath.IsOverdue`); quá hạn ⇒ theo KHOẢNG: chiếm tới 0:00 sau ngày hệ thống, theo ĐÊM: vẫn giữ đêm ngày hệ thống; CHƯA quá hạn (vd lúc 08:00 khách trả 12:00 hôm nay) ⇒ chỉ [giờ nhận, giờ trả + đệm) / các đêm trước ngày trả — đêm ngày hệ thống được tính TRỐNG. Áp như nhau cho Tồn theo khoảng (`ReservationStockTimeline`) và theo đêm (`ReservationStockMath.Nightly` — RoomPlan, dashboard, báo cáo); thuê GIỜ ở quá giờ vẫn KHÔNG vào Tồn (#95.1 — chỉ giữ phòng thật, R-06-03-7). Test đối chiếu ngẫu nhiên theo khoảng ↔ theo đêm dùng giờ nghiệp vụ ngẫu nhiên trong ngày hệ thống. | BR-M06-038, VW-02, XF-02 bước 2 |
| R-06-03-16 | VW-02 dạng hai (lịch phòng và báo cáo) nhận `HotelId` và khoảng ngày, lọc được theo khu vực, tầng, loại phòng; trả bảng (ngày, loại phòng, `TotalRooms`, `HeldRooms`, `FreeRooms`) kèm năm bộ đếm `InHouseRooms`, `DueOutRooms`, `BookedRooms`, `ArrivalRooms`, `BookedExclDueOutRooms`. `FreeRooms` bằng số lớn hơn trong 0 và `TotalRooms` trừ `HeldRooms`, KHÁC ô Trống của sơ đồ phòng. Năm bộ đếm chỉ đếm phòng thuộc tập cho thuê; `HeldRooms` tính mọi phòng-đơn Booked hoặc Checkin giao đêm đó kể cả phòng ngoài tập (thận trọng để không bán dư). `InHouseRooms` và `DueOutRooms` KHÔNG giao nhau (Sắp trả ưu tiên). Thuê giờ: Checkin có ngày trả bằng ngày nhận chỉ vào `DueOutRooms` của ngày nhận; Booked thuê giờ không giao đêm nào chỉ vào `ArrivalRooms`. | BR-M06-038, D91, D89, hợp đồng 0.4.43, 0.4.44 |
| R-06-03-17 | VW-02 chỉ tính phòng-đơn Booked và Checkin nên KHÔNG dùng cho công suất của ngày nhỏ hơn ngày hệ thống (công suất ngày đã qua tính từ `NightAuditAvailability`, VW-14, và VW-03 — F-11-02, F-15-01); lịch phòng hiện dấu "-" cho ngày đã qua. MOD-05 và MOD-15 KHÔNG tự tính khả dụng; MOD-15 chỉ đọc `TotalRooms`, `HeldRooms`, `FreeRooms`. Một lần đọc KHÔNG ghi gì. | BR-M06-038, VW-14 |
| R-06-03-18 | MOD-06 đăng ký kiểm tra vào GATE-08 (MOD-02 làm chủ, TX-11), chỉ đọc dưới khoá `Room` độc quyền của MOD-02. (a) Phòng có phòng-đơn Checkin mà khoảng khoá bắt đầu trước ngày trả của phòng-đơn đó thì vướng mức Chặn "Phòng [mã phòng] đang có khách (đơn [BookingReference])"; khoá bắt đầu từ ngày trả trở đi thì vướng mức Cảnh báo "Phòng [mã phòng] đang có khách, dự kiến trả ngày [ngày trả] (đơn [BookingReference])"; phòng-đơn đã Check-out rời sớm không còn là Checkin nên không chặn. (b) Mỗi đơn Booked giao khoảng xét (khoảng khoá; với đổi `RoomTypeId` hoặc ngừng sử dụng phòng là từ ngày hệ thống trở đi) là một vướng mức Cảnh báo "Phòng [mã phòng] có đơn [BookingReference] từ [ngày nhận] đến [ngày trả] trùng khoảng xét" (khi khoá phòng, từ 2026-12-31: "… trùng với thời gian khoá"); phòng-đơn đó mang huy hiệu "cần xếp lại". (c) Khoá nhiều phòng một lần thì trả kết quả theo từng phòng trong một danh sách gộp. Khoá vẫn được phép khi chỉ có cảnh báo; Lễ tân xếp lại đơn trùng bằng F-06-03 hoặc F-06-12. Dev 2026-12-09 — bản kiểm tra ĐÃ chạy ở máy chủ [AI đề xuất các điểm SRS chưa nêu]: (1) khoảng khoá là nửa mở [ngày bắt đầu, ngày cuối dự kiến + 1) vì ngày cuối dự kiến tính cả ngày đó; ngày cuối trống ⇒ không giới hạn; đổi loại phòng / ngừng sử dụng ⇒ [ngày hệ thống, vô hạn); (2) phòng-đơn Booked chiếm [ngày nhận, ngày trả), thuê giờ chiếm đúng ngày nhận (cùng cách tính huy hiệu «cần xếp lại», R-05-01-33), chỉ xét đơn còn ngày trả sau ngày hệ thống; (3) «ngày trả» của phòng-đơn Checkin là ngày của giờ trả dự kiến, kể cả khi đã quá hạn; (4) nhiều phòng-đơn của cùng một đơn trên cùng phòng gộp thành MỘT dòng cảnh báo (khoảng trùng từ ngày nhỏ nhất đến ngày lớn nhất); (5) chỉ đọc phòng-đơn của khách sạn đang mở, ngày theo ngày hệ thống của khách sạn. Từ 2026-12-26 (dev «ok làm theo mặc định»; review kiến trúc 2026-12-25 K1-1 / K2-3) — (d) kiểm TỒN THEO LOẠI PHÒNG bằng MỘT hàm chung của VW-02 (cùng phép quét tồn theo thời gian của lệnh tạo đơn: phòng đang Sử dụng ở khu vực loại Hotel, trừ khoá hiệu lực, trừ phòng-đơn Booked / Checkin thuê ngày kể cả đệm dọn và ở quá hạn): dựng tồn SAU thay đổi (bớt phòng sắp ngừng sử dụng / xoá — phòng-đơn đã xếp vào phòng đó tính về loại đã đặt; phòng đổi loại rời loại cũ cùng các phòng-đơn đã xếp vào nó; thêm khoá sắp ghi) rồi so với tồn TRƯỚC thay đổi từ giờ nghiệp vụ hiện tại trở đi; loại phòng nào có lúc tồn sau thay đổi âm VÀ nhỏ hơn trước thay đổi là «thiếu», kèm số phòng thiếu lớn nhất và ngày đầu tiên thiếu. Ngừng sử dụng / đổi loại / xoá phòng ⇒ vướng mức Chặn cho MỌI phòng của loại đó trong lần gọi (R-02-05-10, R-02-05-14); riêng ngừng sử dụng / xoá còn chặn phòng thuộc loại KHÁC đang có phòng-đơn đã xếp mà loại đã đặt là loại thiếu (đơn rơi về loại đã đặt, ví dụ đơn đặt loại B xếp ở phòng loại A); khoá phòng ⇒ vướng mức Cảnh báo, vẫn ghi (R-02-06-13). Loại đã thiếu sẵn mà thay đổi không làm thiếu thêm thì không tính. Bên gọi (MOD-02) chạy kiểm tra này trong giao dịch ghi, sau khi lấy khoá tồn phòng của khách sạn và khoá độc quyền hàng `Room`. | BR-M06-044, GATE-08, TX-11, XF-19 bước 4, F-02-06, dev 2026-12-09, dev 2026-12-26 |
| R-06-03-19 | Lệnh gán phòng mang `RequestId` (DC-08): giao diện sinh MỘT lần cho mỗi ý định, giữ khi bấm lại hoặc tải lại; máy chủ tra `RequestId` TRƯỚC khi so `ExpectedStatus`, `ExpectedRoomId` hay lấy khoá; chỉ lưu kết quả Thành công và `ERR-STATE` ở `CommandRequest`; gửi lại sau khi lần đầu đã commit trả kết quả cũ (`ERR-DUP`), không ghi lần hai; `ERR-ROOM`, `ERR-BUSY` và mọi từ chối khác KHÔNG lưu. TX-02 chờ khoá mà Đóng ngày đang giữ quá CF-31 cộng 5 giây thì `ERR-BUSY`, không ghi gì. | BR-M06-007, BR-M06-008, BR-M06-009, DC-08, CF-31 |
| R-06-03-20 | Thông điệp theo mã xung đột chung: `ERR-STATE` "Trạng thái đã thay đổi so với lúc bạn mở. Tải lại rồi làm lại."; `ERR-ROOM` "Phòng vừa được giữ bởi đơn khác. Chọn phòng khác." (kèm `BookingReference` của đơn đang giữ ở dạng thông điệp của R-06-03-11); `ERR-BUSY` "Hệ thống đang đóng ngày, thử lại sau ít phút." | BR-M06-009 |
| R-06-03-21 | Nhật ký ghi vào `adm.Log` của lõi cùng giao dịch với dữ liệu nghiệp vụ: MỘT dòng thao tác `AssignRoom` cho mỗi lần gán, kèm dòng đổi giá trị "RoomId: [mã phòng cũ hoặc trống] → [mã phòng mới]" (cột không phải dữ liệu cá nhân nên ghi cũ → mới); `ObjectType` / `ObjectId` = chức năng / phòng-đơn, `DepartmentId` = khách sạn (A-56). Mỗi lần đổi `RoomId` của dòng giá ghi nhật ký vì bảng giá không có cột người sửa (INV-21). | A-67, BR-M06-010, INV-21 |
| R-06-03-22 | Mọi bản ghi do chức năng ghi mang `HotelId` bất biến; `ReservationRoom` giữ bốn cột kiểm toán: `UpdatedDate`, `UpdatedUser` tự điền mỗi lần gán, `CreatedDate`, `CreatedUser` không đổi; dữ liệu nạp ghi `CreatedUser` = 0 (A-59). `ReservationRoom.Nights` KHÔNG phải cột lưu (tính ra, Q-63 điểm 1) nên chức năng không đọc hay ghi cột này. | BR-M06-058, A-59, Q-63 |
| R-06-03-23 | Chức năng KHÔNG được ghi `Room` (kể cả `HousekeepingStatus`), `RoomBlock`, `Customer`, `Transaction`; MOD-06 đọc dữ liệu module khác chỉ qua khung nhìn (VW-01, VW-07). Trạng thái buồng phòng chỉ hiện để tham khảo, KHÔNG chặn gán; phòng chưa sạch chỉ là cảnh báo mềm ở Check-in (F-06-05). | BR-M06-011, BR-M06-062 |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý [AI đề xuất] (mã `ERR-*` theo hợp đồng). Thông điệp theo SRS.

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| Phòng-đơn không còn Booked, hoặc `ExpectedRoomId` lệch `RoomId` đang lưu | ERR-STATE | "Trạng thái đã thay đổi so với lúc bạn mở. Tải lại rồi làm lại."; không đổi gì; lưu theo `RequestId`; giao diện sinh `RequestId` mới |
| Phòng vừa bị phòng-đơn khác giữ trong khoảng chiếm | ERR-ROOM | "Phòng vừa được giữ bởi đơn khác. Chọn phòng khác." kèm `BookingReference`; tải lại danh sách phòng trống; không lưu theo `RequestId` |
| Phòng không có ở khách sạn của phòng-đơn | HOTEL_MISMATCH | "Phòng không thuộc khách sạn này", không ghi (kể cả gọi thẳng API) |
| Phòng ngừng sử dụng | ROOM_INACTIVE | "Phòng [mã phòng] đã ngừng sử dụng", không ghi |
| Phòng khác loại với phòng-đơn | ROOM_TYPE_MISMATCH | "Phòng [mã phòng] không cùng loại phòng đã đặt", không ghi |
| Phòng bị khoá hiệu lực giao khoảng | ROOM_BLOCKED | "Phòng [mã phòng] đang [lý do] trong khoảng [ngày nhận] đến [ngày trả]", không ghi |
| Phòng-đơn nhóm Cuối hoặc Checkin | NOT_ASSIGNABLE | Không gán được (Checkin dùng F-06-06); mục Xếp phòng ẩn; từ chối nếu gọi thẳng API [AI đề xuất tên mã] |
| GATE-01 có vướng mức Chặn (kể cả bên đăng ký) | GATE_BLOCKED | Không ghi; hiện nguyên văn thông điệp của kiểm tra |
| Kiểm tra đã đăng ký không trả được kết quả | GATE_UNAVAILABLE | Tính là Chặn "Không kiểm tra được điều kiện của [module]"; quá CF-12 giây thì mã vướng `QUA_THOI_GIAN` |
| Danh sách phòng trống rỗng | (thông báo) | "Không còn phòng trống đúng loại và khoảng ngày" |
| Chờ khoá `Room` quá CF-31 cộng 5 giây | ERR-BUSY | "Hệ thống đang đóng ngày, thử lại sau ít phút."; giữ hộp thoại; không lưu theo `RequestId` |
| Gửi lại cùng `RequestId` đã Thành công | ERR-DUP | Trả kết quả của lần đầu, không ghi lần hai, không hiện lỗi |
| Khách sạn chưa có dòng `TimeSystem` | NO_SYSTEM_DATE [AI đề xuất tên mã; C1, Q-73] | "Khách sạn chưa có ngày hệ thống"; khoá lệnh ghi (BR-M06-006) |
| VW-02 nhận danh sách `RoomId` rỗng hoặc quá 50 | LIST_INVALID | Từ chối, không cắt bớt, không coi là không lọc |
| Phòng-đơn hoặc phòng không còn | NOT_FOUND | "Dữ liệu không tồn tại" |

## Phạm vi dữ liệu & quyền
- Lễ tân thấy và gán phòng cho phòng-đơn của khách sạn đang mở; không thấy phòng-đơn của khách sạn khác (A-10); `HotelId` lệnh khác `HotelId` bản ghi bị từ chối.
- Quyền theo `Controller/Action` ở SSO (A-09), tên ở tệp luồng §3: K04 `Reservation/AssignRoom`; xem danh sách phòng trống là thao tác chỉ xem, không phải key (tên `Reservation/EmptyRooms` [AI đề xuất]). Mã truy vết SRS (không dùng làm tên quyền): M06-F03-VIEW, M06-F03-ASSIGN.
- VW-02 và kiểm tra GATE-08 là hợp đồng giữa module: đọc qua DI / khung nhìn, không có quyền người dùng; MOD-05, MOD-15 đọc VW-02; MOD-02 gọi kiểm tra GATE-08 (A-08).

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `ReservationRoom` | SELECT | `Id`, `ReservationId`, `HotelId`, `RoomTypeId`, `RoomId`, `Status`, `RentalType`, `CheckInTime`, `CheckOutTime`, `StdCheckInTime`, `StdCheckOutTime`, `UpdatedDate` — nạp phòng-đơn, đọc lại dưới khoá, tìm phòng-đơn Booked hoặc Checkin giữ phòng (INV-15, VW-02, GATE-08) |
| `ReservationRoom` | UPDATE | `RoomId`, `UpdatedDate`, `UpdatedUser` — gán hoặc sửa phòng; không đổi `Status`, `StatusDateSystem` |
| `ReservationRoomPrice` | SELECT / UPDATE | `ReservationRoomId`, `Date`, `IsEffective`; UPDATE `RoomId` của dòng hiệu lực có `Date` không nhỏ hơn ngày hệ thống; không INSERT, không DELETE |
| `Reservation` | SELECT | `Id`, `HotelId`, `BookingReference`, `IsVisitors` — nêu mã đơn trong thông điệp, nhận biết đơn có từ 2 phòng-đơn để xếp phòng thông nhau; không ghi |
| `Room` | SELECT | `Id`, `HotelId`, `ZoneId`, `FloorId`, `RoomTypeId`, `Code`, `Status`, `Order`, `HousekeepingStatus` — giữ khoá `Room` trong TX-02; KHÔNG ghi |
| `RoomType`, `Floor`, `Zone` | SELECT | `RoomType.Id`, `Name`; `Floor.Order`, `Name`; `Zone.Type` (khu vực cho thuê) — sắp danh sách, tính Tồn |
| `RoomBlock` | SELECT | khoá phòng hiệu lực, đọc qua VW-07 (`EffectiveFrom`, `EffectiveTo`, `IsOverdue` tính ra, không lưu) |
| `RoomConnection` | SELECT | `RoomId`, `ConnectedRoomId` — nhãn "thông nhau" (VW-19) |
| `Hotel` | SELECT | `CleaningBufferMinutes` (CF-17), `GateCheckTimeoutSeconds` (CF-12), `GateRunTimeoutSeconds` (CF-31), `SettingCheckInTime`, `SettingCheckOutTime` (CF-07), `MaxRoomsPerReservation` (CF-10), ~~`OverbookingLimit` (CF-16)~~ (không dùng theo dev 2026-12-04) |
| `TimeSystem` | SELECT | `Date` — ngày hệ thống (VW-01); khoá chia sẻ đầu chuỗi khoá |
| `CommandRequest` | SELECT / INSERT | `HotelId`, `RequestId`, `ResultCode` (`OK` hoặc `ERR-STATE`), `ReasonCode`, `ResultJson`, `CreatedDate` — tra trước khi ghi, lưu kết quả Thành công và `ERR-STATE` |

Chức năng không đụng bảng nào chưa có tệp ở `sql-table/`. Bên đăng ký thêm vào GATE-01 (MOD-04, EP-05) là về sau, không có bảng. Sự kiện EV-02 phát qua outbox của lõi [chờ A-55]; chưa có bảng `EventOutbox` ở PMS nên không khai ở `tables:`.

## Giao diện
[dev duyệt 2026-11-21] (Q-64, theo mặc định: chấp nhận các điểm đề xuất và điểm chung ở decisions.md; A-81) Căn cứ (D10): loại màn, cỡ hộp thoại, nút và thông báo lấy từ khung FE (`form-dialog` trong `fe-ui-catalog.yaml`; `ux/kinds/form-dialog.md`, `confirm.md`); tên nút, ô và thông điệp lấy từ bảng Hành động, Trường dữ liệu và BR của SRS (`04_F03_xep-phong-va-gan-phong`). **SRS chỉ mô tả bằng chữ, không có mockup**, nên bố cục chi tiết là thiết kế mới của AI. Chưa kiểm: ô chọn có nhóm "thông nhau" và hai dòng chữ phụ trong `ct-field type="select"` (control có tìm sẵn, chưa kiểm `optionFormat` đủ ba cột).

**Màn và luồng.** Chức năng không có trang riêng: mở từ mục **Xếp phòng** ở menu ⋮ của dòng phòng-đơn Booked trong bảng Danh sách phòng (M2 của F-06-01), hoặc từ ô **Phòng** của hộp thoại cập nhật đơn phòng (F-06-04). M1 Hộp xếp phòng (`form-dialog`, `dialog-md`) → bấm `Gán phòng` thành công thì đóng và nạp lại bảng; lỗi chặn hiện ngay trong hộp. Không có màn xem riêng (D11): chức năng là một hộp chọn một giá trị. VW-02 và GATE-08 là máy chủ, không màn (MOD-05 hiện kết quả trên sơ đồ phòng, F-05-01 và F-05-02).

**M1 — Hộp xếp phòng (`dialog-md`, ≤ 5 ô).** Đầu hộp: "Xếp phòng — đơn [BookingReference]". Dải chỉ đọc (`ct-info`): Phòng-đơn · Loại phòng · Ngày nhận → Ngày trả · Phòng hiện tại ("Chưa xếp" khi trống). Ô: **Phòng*** (`ct-field type="select"` có tìm; mỗi lựa chọn một dòng "201 · Tầng 2 · Khu A · [pill buồng phòng]"; phòng thông nhau xếp đầu nhóm "Thông nhau" kèm biểu tượng móc xích; giá trị mặc định trống khi gán lần đầu, bằng phòng hiện tại khi sửa). Dòng phụ dưới ô: "Còn [n] phòng trống loại [tên loại] trong khoảng này" (Tồn đọc VW-02, có thể âm thì hiện "Vượt [N] phòng trống" — âm chỉ còn ở dữ liệu đặt vượt TRƯỚC 2026-12-04). Nút phụ biểu tượng `Làm mới lại phòng hợp lệ` cạnh ô. Footer lõi: `Gán phòng` (chính; khoá khi chưa chọn phòng, khi chọn đúng phòng đang gán, hoặc đang xử lý), `Đóng`. KHÔNG có `Xoá`, KHÔNG có "Lưu và thêm mới", KHÔNG có nút đưa phòng về trống.

**Trạng thái.** Đang nạp danh sách: `g-skeleton` ở ô Phòng. Rỗng: dòng thông báo "Không còn phòng trống đúng loại và khoảng ngày" kèm nút `Làm mới`; ô và nút Gán phòng khoá. Lỗi tải: `g-error-state` + Thử lại. Chế độ đọc: phòng-đơn không còn Booked thì hộp hiện `g-note` "Phòng-đơn không còn ở trạng thái Đã đặt, không xếp được" và khoá ô. Lỗi chặn (R-06-03-4, `ERR-ROOM`, `ERR-STATE`, `ERR-BUSY`, GATE-01) hiện `g-note` tông lỗi ở đầu thân hộp, GIỮ ô đã chọn; `ERR-ROOM` tự nạp lại danh sách; `ERR-STATE` hiện nút `Tải lại`.

**Thông báo.** Thành công: toast "Đã xếp phòng [mã phòng] cho phòng-đơn". Không có hộp xác nhận ở M1 (gán và sửa tự do khi Booked, không phá huỷ).

**Hình phác (M1).**
```
 M1 (md) Xếp phòng — đơn BK-2026-00123                              [x]
  Phòng-đơn #4512 · Deluxe · 21/11/2026 → 23/11/2026 · Hiện tại: Chưa xếp
  Phòng*  [ 203 · Tầng 2 · Khu A · Sạch                         v ]  (làm mới)
          ── Thông nhau ──
            201 · Tầng 2 · Khu A · Sạch  ⛓
            202 · Tầng 2 · Khu A · Bẩn   ⛓
          ── Còn lại ──
            203 · Tầng 2 · Khu A · Sạch
  Còn 7 phòng trống loại Deluxe trong khoảng này
                                                     [Đóng] [Gán phòng]
```

**Điểm cần dev quyết**
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-06-03-1 | Chọn phòng bằng ô `select` có tìm trong hộp `dialog-md`, nhóm "Thông nhau" đứng đầu (một ô đủ vì loại phòng thường có vài chục phòng) | Lưới chọn MỘT dòng trong hộp `dialog-lg` với cột Phòng · Tầng · Khu vực · Buồng phòng · Thông nhau và ô lọc ở tiêu đề cột: dễ so sánh nhiều phòng nhưng khung chưa kiểm template `list-in-dialog` chọn một dòng |
| UI-06-03-2 | Mở từ menu ⋮ của dòng phòng-đơn Booked (đúng chữ SRS "mục Xếp phòng ở menu hành động") và từ ô Phòng của hộp cập nhật đơn phòng (F-06-04); cả hai gọi cùng lệnh và cùng hộp | Chỉ một lối (menu ⋮): bỏ ô Phòng khỏi hộp cập nhật; lệch SRS (F-06-04 có ô Phòng) |
| UI-06-03-3 | Trạng thái buồng phòng hiện dưới dạng pill chỉ để tham khảo, phòng chưa sạch KHÔNG bị mờ hay chặn (chỉ cảnh báo mềm ở Check-in, F-06-05) | Làm mờ phòng Dirty / Cleaning khi chọn: dễ nhầm là bị chặn, lệch BR-M06-062 |
| UI-06-03-4 | Hiện dòng phụ Tồn của loại phòng đọc VW-02 để Lễ tân biết còn bao nhiêu phòng, âm thì ghi "Vượt [N] phòng trống" (âm chỉ còn ở dữ liệu đã đặt vượt TRƯỚC 2026-12-04 — từ đó máy chủ chặn `HET_PHONG`) | Bỏ dòng Tồn: đỡ một lần đọc VW-02 mỗi lần mở hộp nhưng mất thông tin overbooking khi xếp |
| UI-06-03-5 | Thông báo thành công bằng toast, không hộp xác nhận (gán và sửa tự do khi Booked, hoàn tác bằng gán lại) | Hộp xác nhận khi sửa sang phòng khác ("Đổi từ 201 sang 203?"): thêm một lớp xác nhận cho việc không phá huỷ (khung cấm xác nhận thao tác vô hại) |

> **dev 2026-12-03 (decisions #92 — thiết kế lại hộp vệ tinh nhóm A, `_contracts/modules/Reservation/ui-review-ve-tinh-A.md`):** Hộp Xếp phòng `dialog-md`: tiêu đề «Xếp phòng — đơn ‹mã đặt phòng›» / «Đổi phòng đã xếp — đơn ‹mã›» (KHÔNG mã nội bộ phòng-đơn); khối ngữ cảnh Phòng · Lưu trú · Khách; nhóm «Phòng trống · còn n phòng · Tồn của loại» (Tồn VW-02 — GetEmptyRooms trả `available`, `roomTypeName`) + ⟳ ở đầu nhóm; ô chọn bắt buộc, tên lựa chọn MÃ ĐẦU + hậu tố «thông nhau»; đổi phòng đã xếp ⇒ mặc định phòng hiện tại, nút «Gán phòng ‹mã›» KHOÁ khi chọn lại đúng phòng cũ (UI-06-03-1…4 giữ). Gợi ý xếp phòng mở «Xếp tay» dùng chính hộp này. Khuôn chung nhóm A: thứ tự thân theo `confirm.md` của lõi (hậu quả → đối tượng → tiền → MỘT hộp cảnh báo gộp → ô nhập); MỘT nút chính tô đặc, bo pill, ghi đúng động từ + đối tượng; lỗi ô đỏ trên ô (nút chính chỉ khoá khi vướng không thuộc ô); không dòng lỗi xám ở đáy; ngày giờ `dd/MM/yyyy HH:mm` qua formatter lõi; không mã nội bộ phòng-đơn ở tiêu đề / bảng.

## Còn mở
- Giao diện: dev đã duyệt theo mặc định ngày 2026-11-21 (A-81) năm điểm ở bảng trên; chưa kiểm template khung cho ô chọn có nhóm và dòng phụ.
- Bên đăng ký thêm vào GATE-01 (MOD-04: số đêm tối thiểu, ràng buộc giá, EP-05, EP-12) chưa có ở giai đoạn 1; khi MOD-04 đăng ký thì thông điệp Chặn của họ hiện nguyên văn ở hộp xếp phòng (R-06-03-13).
- EV-02 chưa có bên nhận (MOD-05 đọc VW-02, VW-03); phát qua outbox của lõi [chờ A-55].
- OQ-M06-058 (thuật toán gợi ý xếp phòng tự động chưa tối ưu) thuộc F-06-12, không thuộc chức năng này.
- Tên quyền xem danh sách phòng trống (`Reservation/EmptyRooms`) và tên mã lỗi ở bảng "Ngoại lệ" là gợi ý [AI đề xuất]; GĐ 6 chốt.
