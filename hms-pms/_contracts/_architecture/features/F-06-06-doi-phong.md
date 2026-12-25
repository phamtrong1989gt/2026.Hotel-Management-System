---
id: F-06-06
name: Đổi phòng
module: ReservationStay
module_no: 6
actor: LE_TAN — Lễ tân
trang_thai: chot
ma: chua-sinh
sources: [16_NEW_BusinessFlow §2.1 §2.15 §3 K06, doc/modules/MOD-06_dat-phong-luu-tru/04_F06_doi-phong.md, doc/modules/MOD-06_dat-phong-luu-tru/01_quy-tac-chung.md, doc/modules/MOD-06_dat-phong-luu-tru/05_du-lieu.md, doc/modules/MOD-06_dat-phong-luu-tru/07_nghiem-thu_F06.md, A-09, A-10, A-19, A-55, A-59, A-60, A-62, A-63, A-67, Q-62, Q-63, DC-01, DC-08, XF-09, TX-02, EV-04, GATE-01, GATE-06, CMD-05, INV-06, INV-07, INV-15, OQ-M06-021]
tables:
  - sql-table/ReservationRoom.sql | doc-ghi
  - sql-table/ReservationRoomPrice.sql | doc-ghi
  - sql-table/RoomMoveHistory.sql | doc-ghi
  - sql-table/Reservation.sql | chi-doc
  - sql-table/Room.sql | chi-doc
  - sql-table/RoomType.sql | chi-doc
  - sql-table/Zone.sql | chi-doc
  - sql-table/RoomBlock.sql | chi-doc
  - sql-table/Hotel.sql | chi-doc
  - sql-table/PartnerGroup.sql | chi-doc
  - sql-table/TicketPriceForDay.sql | chi-doc
  - sql-table/TicketPriceForHour.sql | chi-doc
  - sql-table/TicketPriceForHourItem.sql | chi-doc
  - sql-table/TicketPriceHourSetting.sql | chi-doc
  - sql-table/TimeSystem.sql | chi-doc
  - sql-table/CommandRequest.sql | doc-ghi
enums: [EReservationRoomStatus, ERentalType, ERoomBlockType, EHousekeepingStatus, EProcessLogAction]
open: []
---

# F-06-06 — Đổi phòng

> **Thuật ngữ:** «nhóm nguồn khách» (`PartnerGroup`) giữ trong đặc tả — **hiển thị: Nhóm đối tác** (dev chốt 2026-12-03, Q1 — `modules/Reservation/_session/decisions.md` #93; câu báo lỗi / nhật ký / tiêu đề cột xuất của BE đã đổi chữ, tên mã / mã lỗi / tên cột giữ nguyên).

## Mục tiêu
Cho lễ tân đổi phòng cho khách đang ở (phòng-đơn `Checkin`) sang một phòng khác cùng loại hoặc khác loại (nâng hoặc hạ hạng), ghi lịch sử đổi phòng, giữ nguyên giao dịch và giá của các đêm đã qua ở phòng cũ, để giao dịch phát sinh sau mang phòng mới. Đây là đường DUY NHẤT làm đổi `RoomId` của phòng-đơn đang `Checkin` (INV-06). Đổi phòng không đổi `Status` của phòng-đơn.

Chức năng này là chức năng của một key ở luồng 1 (tệp luồng `16_NEW_BusinessFlow.md` mục 2.1 và §3), tác nhân Lễ tân (`LE_TAN`):

| Key | Tên | Hành động nhật ký | Trạng thái (từ → sang) | Quyền ở tệp luồng |
|---|---|---|---|---|
| **K06** | Đổi phòng | `ChangeRoom` | `RR.Checkin` → giữ (không đổi `Status`, không ghi `StatusDateSystem` / `PrevStatusDateSystem`, D89) | `Reservation/ChangeRoom` |

Xếp phòng cho phòng-đơn Booked là K04 (F-06-03, F-06-12), không thuộc chức năng này. Khối "Lịch sử đổi phòng" là phần chỉ xem của chức năng, nằm trong hộp thoại đơn (F-06-01, F-06-04), không phải key.

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO và có vai trò Lễ tân (quyền theo `Controller/Action` ở SSO, A-09; luồng phẳng D12 nên vai trò quản trị có mọi quyền).
- Phòng-đơn đang `Checkin` (luôn đã có `RoomId`) thuộc khách sạn đang mở (A-10).
- Khách sạn có dòng `TimeSystem` (MOD-11, VW-01); chưa có thì chức năng khoá với "Khách sạn chưa có ngày hệ thống".
- Khách sạn có phòng đang trống trong khoảng còn lại từ ngày hệ thống tới ngày trả dự kiến (R-06-06-5); không có thì hộp hiện "Không còn phòng trống cho khoảng còn lại".
- Cổng GATE-01 do MOD-06 làm chủ; kiểm của MOD-04 đăng ký vào GATE-01 là việc về sau (EP-05), nên hiện chỉ có kiểm sẵn của MOD-06.
- Bên nhận đồng bộ EV-04 là MOD-05 (đặt phòng cũ về Dirty, K66 ở F-05-03).

## Luồng chính
**Xem lịch sử đổi phòng** (M06-F06-VIEW)
1. Người dùng mở hộp thoại đơn, chọn một phòng-đơn: khối Lịch sử đổi phòng ở khối IV liệt kê các dòng `RoomMoveHistory` của phòng-đơn đó theo `MovedDate` tăng dần.
2. Mỗi dòng hiện thời điểm, phòng cũ kèm loại phòng cũ, phòng mới kèm loại phòng mới, lý do, người đổi. Chưa đổi lần nào thì hiện "Chưa đổi phòng lần nào". Khối chỉ đọc, không có nút sửa hay xoá.

**Đổi phòng — key K06 `ChangeRoom` (`RR.Checkin` → giữ)** (M06-F06-MOVE_ROOM)
1. Người dùng bấm "Đổi phòng" ở dòng phòng-đơn `Checkin`: hệ thống nạp lại phòng-đơn mới nhất (không còn `Checkin` thì `ERR-STATE`) và tìm phòng trống cho khoảng còn lại; giao diện sinh MỘT `RequestId` cho ý định này và giữ nó khi bấm lại hoặc tải lại.
2. Người dùng chọn Phòng mới, nhập Lý do; nếu phòng-đơn thuê ngày và phòng mới khác loại phòng thì chọn cách tính giá (giữ giá đã bán hoặc tính lại theo loại mới); nếu muốn thì bật Khoá phòng cũ kèm ngày cuối khoá dự kiến (ngày cuối cùng phòng cũ còn bị khoá, tính cả ngày đó) và lý do khoá.
3. Bấm Xác nhận đổi: hộp xác nhận hiện "Đổi phòng [mã phòng cũ] sang [mã phòng mới]? Giao dịch đã ghi giữ nguyên phòng cũ; giao dịch ghi sau mang phòng mới." Từ chối thì dừng, không đổi gì.
4. Giao diện gửi lệnh kèm `ExpectedStatus` 3 và `ExpectedRoomId` (phòng đã đọc lúc mở hộp). Máy chủ tra `RequestId` TRƯỚC mọi so sánh (đã Thành công hoặc `ERR-STATE` thì trả kết quả cũ, không ghi lần hai).
5. Máy chủ mở TX-02: lấy khoá chia sẻ `TimeSystem`, khoá `Room` của phòng cũ và phòng mới theo mã tăng dần, rồi khoá `ReservationRoom`; so `ExpectedStatus` và `ExpectedRoomId` với dữ liệu đọc lại (lệch thì `ERR-STATE`, không đổi gì); chạy GATE-01 với INV-15; phòng-đơn thuê giờ đổi sang loại khác thì tra thử bảng giá giờ của loại mới.
6. Hợp lệ, trong cùng TX-02: ghi MỘT dòng `RoomMoveHistory`; đặt `ReservationRoom.RoomId` và `RoomTypeId` theo phòng mới; đặt `RoomId` của các dòng giá hiệu lực có `Date` từ ngày hệ thống trở đi bằng phòng mới (tính lại `Price` nếu chọn tính lại); ghi `UpdatedUser`, `UpdatedDate` của phòng-đơn; KHÔNG ghi đè `StatusDateSystem`, `PrevStatusDateSystem`, `StatusChangedAt`; có tuỳ chọn Khoá phòng cũ thì gọi CMD-05 của MOD-02 SAU khi `RoomId` đã đổi.
7. Ghi EV-04: MOD-05 nhận đồng bộ và đặt phòng cũ về Dirty trong cùng giao dịch; phần không đồng bộ (MOD-07 làm mới khai báo lưu trú) ghi vào hàng đợi sự kiện, phát qua outbox của lõi [chờ A-55]; lõi ghi nhật ký thao tác (hành động `ChangeRoom`) và nhật ký đổi giá trị; commit.
8. Thành công: hộp đóng, hộp thoại đơn nạp lại, khối Lịch sử đổi phòng có thêm một dòng. Phòng mới chưa sạch (buồng phòng khác Clean và Inspected) chỉ hiện cảnh báo mềm, không chặn.

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-06-06-1 | Chức năng thuộc key K06 `ChangeRoom`, tác nhân `LE_TAN`, trạng thái `RR.Checkin` → giữ (Đổi phòng không đổi `Status`), quyền `Reservation/ChangeRoom`; mỗi lần Đổi phòng thành công ghi nhật ký với đúng hành động `ChangeRoom`. | 16_NEW_BusinessFlow §3 K06, §2.15, A-18, D89 |
| R-06-06-2 | Mọi lệnh và truy vấn chỉ xử lý khách sạn đang mở và mang `HotelId`; máy chủ đối chiếu `HotelId` của phòng-đơn, phòng cũ, phòng mới, loại phòng và `RoomMoveHistory` và từ chối khi khác khách sạn, kể cả gọi thẳng API; `RoomMoveHistory.HotelId` chép từ đơn lúc ghi và không đổi. | BR-M06-001, BR-M06-002, INV-16, A-10 |
| R-06-06-3 | Chỉ đổi phòng cho phòng-đơn đang `Checkin` (lệnh mang `ExpectedStatus` 3); phòng-đơn Booked dùng xếp phòng (F-06-03), phòng-đơn nhóm Cuối (Checkout, Cancel, NoShow) không đổi được; không còn `Checkin` thì `ERR-STATE`, không đổi gì. | BR-M06-069, BR-M06-071, BR-M06-005 |
| R-06-06-4 | KHÔNG có đường sửa trực tiếp `RoomId` của phòng-đơn `Checkin` ngoài Đổi phòng; Đổi phòng KHÔNG tạo `ReservationRoom` mới: mã `ReservationRoomId` giữ nguyên, chỉ đổi `RoomId` và `RoomTypeId` của chính dòng đó; VW-03 công bố `RoomId` mới ngay khi TX-02 commit. | BR-M06-074, BR-M06-199, INV-06 |
| R-06-06-5 | Danh sách và kiểm tra phòng mới dùng hàm gán phòng của F-06-03 cho khoảng từ ngày hệ thống tới ngày trả dự kiến: không trùng lịch (khoảng chiếm tính theo phút kèm khoảng đệm CF-17), không có khoá hiệu lực (đọc VW-07), không có phòng-đơn `Checkin` khác (INV-15), `Room.Status` true; phòng hiện tại KHÔNG nằm trong danh sách. Phòng của loại đã hết chỗ cũng không nằm trong danh sách (R-06-06-34). Ngày trả bằng ngày hệ thống thì khoảng nửa mở rỗng nhưng phòng mới vẫn phải không có phòng-đơn `Checkin` khác và không khoá hiệu lực tại ngày hệ thống. | BR-M06-070, BR-M06-039, BR-M06-037, INV-15, GATE-01 |
| R-06-06-6 | Danh sách phòng mới xếp theo trạng thái buồng phòng (đọc VW-07): Inspected, Clean, rồi còn lại; chọn phòng chưa Clean hoặc Inspected thì hiện cảnh báo mềm "Phòng [mã phòng] chưa sạch (trạng thái buồng phòng: [trạng thái])" và VẪN cho đổi. Phòng không hợp lệ thì chặn; phòng vừa bị giữ đồng thời thì `ERR-ROOM`. | BR-M06-070, AC-M06-179 |
| R-06-06-7 | `Reason` BẮT BUỘC ở MỌI lần đổi, tối đa 500 ký tự sau khi cắt khoảng trắng đầu và cuối; trống sau khi cắt coi như trống: máy chủ từ chối "Lý do không được để trống" kể cả khi gọi thẳng không qua giao diện; nút Xác nhận đổi khoá khi chưa nhập lý do. | BR-M06-069, BR-M06-071 |
| R-06-06-8 | Đổi sang phòng khác loại phòng là hành động nhạy cảm (mục 12 hợp đồng, CR-13): nhật ký ghi trước và sau, `RoomMoveHistory` ghi loại cũ và loại mới; lý do bắt buộc ở cả khi cùng loại. | BR-M06-069, BR-M06-010, GAP-22, GAP-44 |
| R-06-06-9 | Trước khi ghi, hộp xác nhận hiện "Đổi phòng [mã phòng cũ] sang [mã phòng mới]? Giao dịch đã ghi giữ nguyên phòng cũ; giao dịch ghi sau mang phòng mới."; từ chối thì dừng, không đổi gì. | BR-M06-076, INV-07 |
| R-06-06-10 | Đổi phòng là MỘT giao dịch TX-02 theo thứ tự khoá `TimeSystem` (chia sẻ), `Room` phòng cũ và phòng mới theo mã tăng dần, `ReservationRoom`; so sánh-rồi-ghi `ExpectedStatus` 3 và `ExpectedRoomId` với dữ liệu đọc lại, lệch thì `ERR-STATE`; một bước lỗi thì không đổi gì; mỗi giao dịch chỉ đổi một phòng-đơn (INV-27), Đổi phòng không có thao tác hàng loạt. | BR-M06-071, BR-M06-008, INV-27, 16_NEW_BusinessFlow §2.15 |
| R-06-06-11 | Lệnh mang `RequestId` do giao diện sinh MỘT lần cho mỗi ý định (khi mở hộp), giữ khi bấm lại, gửi lại hoặc tải lại, sinh mới sau Thành công hoặc `ERR-STATE`; máy chủ chỉ lưu kết quả Thành công và `ERR-STATE` theo (`HotelId`, `RequestId`) ở `CommandRequest`; `ERR-BUSY`, `ERR-ROOM` và mọi từ chối khác KHÔNG lưu; tra `RequestId` TRƯỚC khi so `ExpectedStatus`, `ExpectedRoomId` hay lấy khoá; gửi lại sau khi lần đầu đã commit trả kết quả cũ (`ERR-DUP`). | BR-M06-007, DC-08, CommandRequest.sql |
| R-06-06-12 | Ghi MỘT dòng `RoomMoveHistory` mỗi lần đổi: `FromRoomId` bằng `RoomId` của phòng-đơn ngay trước khi đổi (KHÔNG được trống), `ToRoomId` khác `FromRoomId`, `FromRoomTypeId`, `ToRoomTypeId`, `MovedDate` (giờ UTC+7 lúc ghi), `MovedDateSystem` (ngày hệ thống lúc đổi, đọc dưới khoá chia sẻ `TimeSystem`), `Reason`, `HotelId`, `CreatedDate`, `CreatedUser`. | BR-M06-071, BR-M06-074, RoomMoveHistory.sql |
| R-06-06-13 | Hai cột loại phòng của `RoomMoveHistory` cho phép NULL ở cơ sở dữ liệu chỉ vì dòng cũ trống (CR-01): dòng ghi mới LUÔN mang `FromRoomTypeId` và `ToRoomTypeId` (máy chủ kiểm); tên hai cột do AI đặt vì hợp đồng không đặt tên. | BR-M06-071, OQ-M06-021, Q-63 [AI đề xuất] |
| R-06-06-14 | `RoomMoveHistory` CHỈ ghi thêm: KHÔNG sửa, KHÔNG xoá dòng nào qua ứng dụng; không có hoàn tác Đổi phòng. | BR-M06-074, BR-M06-005, INV-01 |
| R-06-06-15 | Đổi phòng KHÔNG ghi đè `StatusDateSystem`, `PrevStatusDateSystem` và `StatusChangedAt` (giữ ngày và giờ của lần Check-in để hoàn tác Check-in cùng ngày khôi phục đúng và Đổi phòng không kéo dài thời hạn CF-48); ngày đổi phòng chỉ lưu ở `RoomMoveHistory.MovedDateSystem`. Đổi phòng KHÔNG bị tính ở GATE-06 nên không chặn Mở lại ngày. | BR-M06-012, BR-M06-234, D89, D91 |
| R-06-06-16 | Mọi lệnh đổi phòng ghi `UpdatedUser` và `UpdatedDate` của phòng-đơn trong cùng giao dịch, để MOD-08 và kiểm NA-25 lấy được `ActorUser`, `ActedAt`. | BR-M06-162, BR-M06-058 |
| R-06-06-17 | Dòng giá hiệu lực (`IsEffective` true) có `Date` không nhỏ hơn ngày hệ thống đổi `RoomId` sang phòng mới; dòng giá của đêm trước ngày hệ thống GIỮ phòng cũ và mọi giá trị. | BR-M06-071, BR-M06-072 |
| R-06-06-18 | MOD-06 KHÔNG ghi và KHÔNG sửa `Transaction`: giao dịch đã ghi giữ `RoomId` lúc phát sinh (phòng cũ), giao dịch ghi sau Đổi phòng mang phòng mới vì MOD-08 chép `RoomId` hiện tại của phòng-đơn lúc ghi. | BR-M06-072, BR-M06-011, INV-07, DC-05 |
| R-06-06-19 | Khi phòng-đơn thuê ngày và phòng mới khác loại phòng, người dùng chọn cách tính giá từ đêm đổi (ngày hệ thống): `PriceMode` 0 giữ giá đã bán (mặc định, cũng là lựa chọn mặc định khi phòng cũ hỏng) hoặc 1 tính lại theo loại mới bằng VW-08 với nhóm nguồn khách của đơn; thiếu giá và không có giá thủ công thì CHẶN (GAP-02); đêm trước ngày hệ thống KHÔNG đổi giá; cùng loại phòng thì không có lựa chọn này và luôn là 0. | BR-M06-122, GAP-02, AC-M06-177 |
| R-06-06-20 | Chọn tính lại giá (`PriceMode` 1): ghi nhật ký đổi giá trị trước và sau cho `ReservationRoomPrice.Price` của từng đêm đổi (INV-21) và `RoomMoveHistory` ghi loại cũ, loại mới. | BR-M06-122, INV-21, A-67 |
| R-06-06-21 | Phòng-đơn `RentalType` giờ không có dòng `ReservationRoomPrice`: hộp ẩn lựa chọn `PriceMode`, lệnh không mang `PriceMode`; tiền giờ tính ở Check-out bằng VW-08 theo `RoomTypeId` hiện tại (loại của phòng mới), không có phần giá "giữ theo loại cũ"; tiền `EAL_IN` đã ghi trước lúc đổi giữ nguyên. | BR-M06-208 |
| R-06-06-22 | Phòng-đơn thuê giờ đổi sang phòng khác loại: trước khi ghi tra thử VW-08 giá giờ (`RentalType` Hour, `EalType` trống) cho cặp (loại phòng mới, nhóm nguồn khách của đơn) với ngày hệ thống và `Minutes` bằng `Hotel.MinutesBlock` cộng 1; nhận `THIEU_MOC_GIO` thì CHẶN, không đổi gì, "Chưa có bảng giá giờ cho [tên loại phòng mới], [tên nhóm nguồn khách]. Thêm bảng giá giờ ở Bảng giá rồi đổi phòng lại."; đổi cùng loại thì không tra; kiểm chỉ xem có bảng giá, không chốt giá và không ghi gì. | BR-M06-208, BR-M06-063, BR-M06-188, VW-08 |
| R-06-06-23 | Tuỳ chọn Khoá phòng cũ: bật `LockOldRoom` thì ngày cuối khoá dự kiến (nhãn "Ngày cuối khoá dự kiến": ngày cuối cùng phòng cũ còn bị khoá theo kế hoạch, TÍNH CẢ ngày đó; KHÔNG phải "ngày mở lại dự kiến") và lý do khoá (tối đa 500 ký tự) là BẮT BUỘC; MOD-06 gọi CMD-05 của MOD-02 (`Type` `OutOfOrder`, MOD-06 chỉ tạo loại này nên `PlannedEndDate` = ngày cuối khoá dự kiến này, khớp R-02-06-5, bắt buộc và không nhỏ hơn ngày bắt đầu là ngày hệ thống) trong CÙNG TX-02, SAU khi `RoomId` đã đổi nên phòng cũ không còn phòng-đơn `Checkin` và GATE-08 không tự chặn; CMD-05 lỗi thì Đổi phòng không thành công; MOD-06 KHÔNG ghi `RoomBlock` trực tiếp. | BR-M06-123, BR-M06-011, CMD-05, GATE-08, GAP-34, R-02-06-25, R-02-06-5 (F-02-06); tên và nghĩa `PlannedEndDate` theo C8 [AI đề xuất, Q-73] |
| R-06-06-24 | Chặn lúc ghi (INV-15): sau khi khoá `Room` phòng cũ và phòng mới theo mã tăng dần, kiểm lại phòng mới không có phòng-đơn `Checkin` khác và không giao lịch Booked; phòng vừa bị giữ thì `ERR-ROOM` "Phòng vừa được giữ bởi đơn khác. Chọn phòng khác.", không đổi gì. | BR-M06-164, BR-M06-009, GATE-01, GAP-46 |
| R-06-06-25 | Chốt cuối là chỉ mục duy nhất `UX_ReservationRoom_RoomId_Checkin` (lọc `Status` 3): hai lệnh cùng đổi sang một phòng mà cùng tới bước ghi thì lệnh ghi sau nhận `ERR-ROOM` và hoàn lại cả giao dịch (không ghi `RoomMoveHistory`, không đổi `RoomId` hay dòng giá, không gọi CMD-05, không ghi EV-04); người ghi trước giữ nguyên kết quả. Bộ nhớ đệm hoặc khoá nhanh (nếu có) chỉ để từ chối sớm, KHÔNG là nguồn chân lý. | BR-M06-164, A-62, ReservationRoom.sql |
| R-06-06-26 | Hai phòng-đơn `Checkin` đổi chéo (ở 101 sang 102 và ở 102 sang 101) KHÔNG lệnh nào thành công vì phòng đích đang có phòng-đơn `Checkin` khác; muốn hoán đổi thì đổi một phòng-đơn sang phòng trống thứ ba trước. | BR-M06-164, INV-15, AC-M06-180 |
| R-06-06-27 | Trong TX-02 ghi EV-04 (phòng được đổi) mang mã phòng-đơn, phòng cũ, phòng mới, loại phòng cũ và mới, thời điểm: MOD-05 nhận ĐỒNG BỘ và đặt phòng cũ về Dirty (K66) trong cùng giao dịch, MOD-05 lỗi thì Đổi phòng không thành công; MOD-07 làm mới khai báo lưu trú không đồng bộ; phần không đồng bộ phát qua outbox của lõi [chờ A-55]. MOD-06 KHÔNG ghi `Room.HousekeepingStatus`. | BR-M06-073, BR-M06-011, EV-04, GAP-15, A-55 |
| R-06-06-28 | Chỗ bị giữ trong VW-02 tính theo loại phòng của phòng thực tế đang ở (`RoomTypeId` mới sau khi đổi). | BR-M06-071, VW-02 |
| R-06-06-29 | TX-02 giữ khoá `Room` nên khoá phòng, gia hạn khoá, ngừng sử dụng phòng và đổi loại phòng của MOD-02 (TX-11) chờ; Đóng ngày, Mở lại ngày hoặc Sửa ngày (MOD-11) giữ khoá `TimeSystem` hoặc `Room` quá CF-31 cộng 5 giây (CF-31 trống tính 60) thì lệnh nhận `ERR-BUSY` "Hệ thống đang đóng ngày, thử lại sau ít phút.", không ghi gì, không lưu theo `RequestId`. | BR-M06-008, BR-M06-009, R-02-06-12 (F-02-06) |
| R-06-06-30 | Nhật ký: mỗi lần Đổi phòng thành công lõi ghi nhật ký thao tác (hành động `ChangeRoom`, người thực hiện, `HotelId`) và nhật ký đổi giá trị vào `adm.Log`, MỘT dòng mỗi trường đổi (`ReservationRoom.RoomId`: cũ → mới, `RoomTypeId`, `RoomId` và `Price` của dòng giá khi có đổi), `ObjectType` / `ObjectId` là chức năng / bản ghi, `DepartmentId` là khách sạn; ghi cùng TX-02, lõi từ chối ghi thì rollback; không có bảng `AuditLog`. | BR-M06-010, A-67, Q-58, Q-62 |
| R-06-06-31 | Khối Lịch sử đổi phòng liệt kê `RoomMoveHistory` của phòng-đơn theo `MovedDate` tăng dần (thời điểm, phòng cũ và loại phòng cũ, phòng mới và loại phòng mới, lý do, người đổi); chỉ đọc, không nút sửa hay xoá; chưa có dòng thì "Chưa đổi phòng lần nào". | BR-M06-075, M06-F06-VIEW |
| R-06-06-32 | Lệnh Đổi phòng không mang `ExpectedDate`: ngày hệ thống đọc dưới khoá chia sẻ `TimeSystem` trong TX-02 là ngày dùng cho `MovedDateSystem`, cho khoảng trống còn lại và cho các dòng giá "từ ngày hệ thống trở đi"; chức năng không có mã lỗi `ERR-DAY`. | BR-M06-071, BR-M06-008 [AI đề xuất] |
| R-06-06-33 | CHẶN Đổi phòng giữa loại phòng thường và loại phòng **Không lưu trú** (R-02-04-22), cả hai chiều, ở mọi đường vào kể cả gọi thẳng API: "Không đổi được giữa phòng lưu trú và phòng không lưu trú", không ghi gì. Đổi giữa hai phòng cùng kiểu (sảnh sang sảnh) vẫn được. Hộp Đổi phòng chỉ liệt kê phòng cùng kiểu với phòng đang ở. | A-186 (dev 2026-12-13); câu thông báo và lọc danh sách [AI đề xuất] |
| R-06-06-34 | CHẶN đặt vượt khi đổi sang phòng KHÁC LOẠI (cùng luật "phòng nào không đủ thì không cho" của R-06-02-8 / R-06-04-12): phòng mới trống thật CHƯA đủ khi các phòng-đơn `Booked` chưa xếp phòng cùng loại đã giữ hết chỗ. Khi loại của phòng mới khác loại mà VW-02 đang đếm phòng-đơn này (R-06-06-28: loại của phòng thực tế đang ở; phòng đang ở không thuộc tập phòng của VW-02 thì là loại đã đặt), lệnh kiểm VW-02 của loại ĐÍCH cho phần phòng-đơn sẽ chiếm: từ giờ nghiệp vụ hiện tại tới giờ trả dự kiến cộng đệm CF-17 (đang ở quá hạn thì tới hết ngày hệ thống); thiếu thì `HET_PHONG` "Loại [tên] chỉ còn [n] phòng trống …" dưới ô Phòng mới, không ghi gì, không lưu theo `RequestId`. Kiểm dưới khoá tồn của khách sạn, trước lần ghi đầu. Phòng-đơn thuê giờ không kiểm (thuê giờ không chiếm chỗ của loại). Đổi sang phòng cùng loại đang đếm không kiểm (không loại nào giữ thêm). Danh sách phòng đổi được lọc CÙNG luật: phòng của loại đích đã hết chỗ không hiện. Khi danh sách rỗng CHỈ vì lọc này thì báo "Các phòng trống còn lại thuộc loại phòng đã được đơn khác giữ hết chỗ, không đổi sang được" thay cho câu không còn phòng trống. Thứ tự chặn ở lệnh ghi: phòng mới hợp lệ (`ERR-ROOM`), chặn lưu trú / không lưu trú (R-06-06-33), rồi `HET_PHONG`, rồi mới tới bảng giá giờ (`THIEU_MOC_GIO`) và `PriceMode`. Khoảng kiểm bắt đầu từ giờ nghiệp vụ hiện tại kể cả khi giờ nhận dự kiến của phòng-đơn còn ở phía sau (khách nhận sớm): khách đang ở thật nên chiếm chỗ từ bây giờ. Luật "loại mà VW-02 đếm phòng-đơn" có MỘT nguồn trong mã (`ReservationStockTimeline.StockTypeOf`). | Review độc lập 2026-12-25 mục A1-2 (dev "sửa các mục chặn không cần quyết trước"); Reservation decisions #95, #104, #107; phạm vi khoảng kiểm và việc lọc danh sách [AI đề xuất] |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý (mã `ERR-*` và mã vướng theo hợp đồng và SRS; tên có [AI đề xuất] do AI đặt). Thông điệp theo SRS; câu không có ở SRS đánh dấu [AI đề xuất].

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| Phòng-đơn không còn `Checkin` hoặc `RoomId` đã đổi so với `ExpectedRoomId` | ERR-STATE | "Trạng thái đã thay đổi so với lúc bạn mở. Tải lại rồi làm lại."; lưu theo `RequestId`; giao diện sinh `RequestId` mới |
| Phòng mới vừa bị giữ bởi đơn khác, hoặc chỉ mục duy nhất từ chối lệnh ghi sau | ERR-ROOM | "Phòng vừa được giữ bởi đơn khác. Chọn phòng khác."; hoàn lại cả giao dịch; không lưu theo `RequestId` |
| Phòng mới khác loại mà loại đó đã hết chỗ cho phần còn lại của phòng-đơn (R-06-06-34) | HET_PHONG | "Loại [tên] chỉ còn [n] phòng trống từ [ngày] đến [ngày]" dưới ô Phòng mới; không ghi; không lưu theo `RequestId` |
| `Reason` trống hoặc vượt 500 ký tự | REASON_REQUIRED / LENGTH [AI đề xuất tên mã] | "Lý do không được để trống" hoặc câu độ dài dưới ô; không ghi |
| Phòng mới không có trong danh sách (trùng lịch, khoá hiệu lực, phòng-đơn `Checkin` khác, ngừng sử dụng) khi gọi thẳng | ROOM_UNAVAILABLE [AI đề xuất tên mã] | Từ chối, không ghi; hiện vướng của cổng |
| Phòng mới bằng phòng hiện tại | SAME_ROOM [AI đề xuất tên mã] | Từ chối, không ghi (cũng bị `CK_RoomMoveHistory_Rooms`) |
| Phòng mới hoặc loại phòng thuộc khách sạn khác | HOTEL_MISMATCH [AI đề xuất tên mã] | Từ chối ở máy chủ, không ghi |
| Chọn tính lại giá mà thiếu giá đêm và không có giá thủ công | THIEU_GIA [AI đề xuất tên mã] | Chặn, không ghi; nêu đêm và loại phòng thiếu giá |
| Thuê giờ đổi sang loại thiếu bảng giá giờ | THIEU_MOC_GIO | "Chưa có bảng giá giờ cho [tên loại phòng mới], [tên nhóm nguồn khách]. Thêm bảng giá giờ ở Bảng giá rồi đổi phòng lại."; không ghi |
| Bật Khoá phòng cũ mà thiếu ngày cuối khoá dự kiến hoặc lý do khoá | LOCK_FIELDS_REQUIRED [AI đề xuất tên mã] | Nút Xác nhận đổi khoá; máy chủ từ chối, không ghi |
| CMD-05 lỗi (ví dụ ngày cuối khoá dự kiến trước ngày hệ thống) | CMD05_FAILED [AI đề xuất tên mã] | Hiện nguyên thông điệp của MOD-02; hoàn lại cả Đổi phòng |
| Kiểm tra đăng ký vào GATE-01 không trả được kết quả (lỗi, quá CF-12 giây) | KIEM_TRA_LOI / QUA_THOI_GIAN | Tính là vướng mức Chặn "Không kiểm tra được điều kiện của [module]"; không ghi |
| MOD-05 lỗi khi nhận EV-04 đồng bộ | EV04_SYNC_FAILED [AI đề xuất tên mã] | Đổi phòng không thành công, không đổi gì |
| Gửi lại cùng `RequestId` đã Thành công | ERR-DUP | Trả kết quả cũ, không ghi lần hai |
| Đóng ngày, Mở lại ngày hoặc Sửa ngày giữ khoá quá CF-31 cộng 5 giây | ERR-BUSY | "Hệ thống đang đóng ngày, thử lại sau ít phút."; giữ hộp và mọi giá trị đã nhập; không lưu theo `RequestId` |
| Khách sạn chưa có dòng `TimeSystem` | NO_SYSTEM_DATE [AI đề xuất tên mã; đã đổi từ NO_TIME_SYSTEM theo C1, Q-73] | "Khách sạn chưa có ngày hệ thống"; khoá Đổi phòng |
| Sửa hoặc xoá dòng `RoomMoveHistory`, sửa trực tiếp `RoomId` phòng-đơn `Checkin` | NOT_SUPPORTED | Từ chối, dòng lịch sử còn nguyên |
| Phòng-đơn hoặc phòng không còn | NOT_FOUND | "Dữ liệu không tồn tại" |

## Phạm vi dữ liệu & quyền
- Lễ tân chỉ thấy và đổi phòng cho phòng-đơn của khách sạn đang mở; không thấy phòng, lịch sử đổi phòng hay giá của khách sạn khác (A-10).
- Quyền theo `Controller/Action` ở SSO (A-09), tên ở tệp luồng §3: K06 `Reservation/ChangeRoom`. Xem khối Lịch sử đổi phòng là thao tác chỉ xem đi cùng quyền xem đơn (F-06-01), không phải key. Mã truy vết SRS (không dùng làm tên quyền): M06-F06-VIEW, M06-F06-MOVE_ROOM.
- Đổi sang loại phòng khác là hành động nhạy cảm (mục 12 hợp đồng): vai trò nào được dùng do lõi cấu hình sau (CR-04, CR-13); giai đoạn 1 luồng phẳng, vai trò quản trị có mọi quyền (D12).
- Tuỳ chọn Khoá phòng cũ chạy lệnh CMD-05 của MOD-02 dưới danh nghĩa người đang đổi phòng; MOD-06 không cấp quyền khoá phòng riêng [AI đề xuất].

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `ReservationRoom` | SELECT | `Id`, `ReservationId`, `HotelId`, `RoomTypeId`, `RoomId`, `Status`, `RentalType`, `CheckInTime`, `CheckOutTime`, `ActualCheckInTime`, `StatusDateSystem` (khoá `ReservationRoom` trong TX-02; so `ExpectedStatus`, `ExpectedRoomId`) |
| `ReservationRoom` | UPDATE | `RoomId`, `RoomTypeId`, `UpdatedDate`, `UpdatedUser`; KHÔNG ghi `Status`, `StatusDateSystem`, `PrevStatusDateSystem`, `StatusChangedAt` |
| `RoomMoveHistory` | SELECT | `Id`, `ReservationRoomId`, `HotelId`, `FromRoomId`, `ToRoomId`, `FromRoomTypeId`, `ToRoomTypeId`, `MovedDate`, `Reason`, `CreatedUser` — khối Lịch sử đổi phòng |
| `RoomMoveHistory` | INSERT | `ReservationRoomId`, `HotelId`, `FromRoomId`, `ToRoomId`, `FromRoomTypeId`, `ToRoomTypeId`, `MovedDate`, `MovedDateSystem`, `Reason`, `CreatedDate`, `CreatedUser`; không UPDATE, không DELETE |
| `ReservationRoomPrice` | SELECT / UPDATE | SELECT `ReservationRoomId`, `Date`, `Price`, `IsEffective`, `RoomId`; UPDATE `RoomId` của dòng hiệu lực có `Date` từ ngày hệ thống trở đi, và `Price` khi `PriceMode` 1 (ngoại lệ có tên của INV-01 theo INV-21); không INSERT, không DELETE |
| `Reservation` | SELECT | `Id`, `HotelId`, `BookingReference`, `PartnerGroupId`, `RentalType` (mã đặt phòng trong thông điệp, nhóm nguồn khách cho VW-08); không khoá, không ghi, `Status` của đơn không đổi |
| `Room` | SELECT | `Id`, `HotelId`, `RoomTypeId`, `Code`, `Status`, `HousekeepingStatus` (khoá `Room` phòng cũ và phòng mới theo mã tăng dần; xếp danh sách; MOD-05 ghi `HousekeepingStatus` của phòng cũ trong cùng giao dịch, MOD-06 KHÔNG ghi) |
| `RoomType` | SELECT | `Id`, `HotelId`, `Name` (tên loại phòng cũ và mới trong thông điệp, lịch sử) |
| `Zone` | SELECT | `Id`, `Type` (chỉ phòng thuộc khu vực loại Hotel: cùng tập phòng của VW-02, dùng cho danh sách phòng đổi được và cho "loại mà VW-02 đếm phòng-đơn" của R-06-06-34); không ghi |
| `RoomBlock` | SELECT | qua VW-07: ba cột tính ra `EffectiveFrom`, `EffectiveTo`, `IsOverdue` (MOD-02 định nghĩa) để loại phòng đang khoá; MOD-06 KHÔNG ghi, phòng cũ do CMD-05 của MOD-02 tạo khoá |
| `Hotel` | SELECT | `MinutesBlock`, `GateCheckTimeoutSeconds` (CF-12), `GateRunTimeoutSeconds` (CF-31), `CleaningBufferMinutes` (CF-17) |
| `PartnerGroup` | SELECT | `Id`, `HotelId`, `Name` (nhóm nguồn khách của đơn, thông điệp thiếu bảng giá giờ) |
| `TicketPriceForDay`, `TicketPriceForHour`, `TicketPriceForHourItem`, `TicketPriceHourSetting` | SELECT | chỉ qua VW-08 của MOD-04: giá đêm cho `PriceMode` 1 và kiểm có bảng giá giờ cho cặp (loại phòng mới, nhóm nguồn khách); MOD-06 không đọc trực tiếp, không ghi |
| `TimeSystem` | SELECT | `Date` qua VW-01 (khoá chia sẻ hàng của khách sạn trong TX-02, giữ tới commit) |
| `CommandRequest` | SELECT / INSERT | `HotelId`, `RequestId`, `ResultCode` (`OK` hoặc `ERR-STATE`), `ReasonCode`, `ResultJson`, `CreatedDate` — tra trước mọi so sánh, lưu kết quả Thành công và `ERR-STATE` |
| `adm.Log` (lõi) | INSERT | nhật ký thao tác và nhật ký đổi giá trị từng trường (A-67), cùng TX-02 |

Sự kiện EV-04 phần không đồng bộ (MOD-07 làm mới khai báo lưu trú) phát qua outbox của lõi [chờ A-55]; chưa có bảng `EventOutbox` ở PMS nên không khai ở `tables:`. CMD-05 ghi `RoomBlock` do MOD-02 làm chủ, không phải thao tác ghi của chức năng này. Chức năng không đụng bảng nào của ca làm việc, hoá đơn, kho, khiếu nại, thông báo (MOD-09, MOD-10, MOD-12, MOD-13, MOD-14; các bảng đó đã có ở `sql-table/`, A-72, A-74).

## Giao diện
[dev duyệt 2026-11-21] (Q-64, theo mặc định: chấp nhận các điểm đề xuất và điểm chung ở decisions.md; A-81) Căn cứ: loại màn, cỡ hộp, nút và thông báo lấy từ khung FE (`form-dialog`, `confirm` trong `fe-ui-catalog.yaml`; `ux/kinds/form-dialog.md`, `confirm.md`); ô, nút và thông điệp lấy từ bảng Trường dữ liệu và Hành động của SRS (`04_F06_doi-phong`). **SRS chỉ mô tả bằng chữ, không có mockup**, nên bố cục chi tiết là thiết kế mới của AI (D10). Hộp thoại đơn (khối thông tin đơn, menu hành động của dòng phòng-đơn, khối IV) thuộc F-06-01 và F-06-04: chức năng này chỉ thêm MỘT mục menu, MỘT hộp nhập, MỘT hộp xác nhận và MỘT khối chỉ đọc. Danh sách phòng trống dùng control chọn của khung; chưa kiểm control có nhóm tiêu đề trong danh sách (ghi "chưa kiểm").

**Màn và luồng.** M1 Mục "Đổi phòng" ở menu hành động của dòng phòng-đơn trong hộp thoại đơn (chỉ hiện khi phòng-đơn `Checkin`) → M2 Hộp Đổi phòng (`form-dialog`, `dialog-lg`) → bấm Xác nhận đổi → M3 Hộp xác nhận (`confirm`, `dialog-md`) → thành công thì đóng cả hai hộp, toast, nạp lại hộp thoại đơn. M4 Khối Lịch sử đổi phòng chỉ đọc ở khối IV của hộp thoại đơn. Không có màn xem riêng: khối M4 đã hiện đủ cột (D11).

**M2 — Hộp Đổi phòng (`dialog-lg`, 3 nhóm vì có ≥ 5 ô).** Đầu thân là dải chỉ đọc (`ct-info` ngang): "Phòng [mã] · Loại [tên loại] · Đơn [BookingReference] · Khoảng còn lại [ngày hệ thống] đến [ngày trả dự kiến]". Nhóm **Phòng mới**: Phòng mới* (ô chọn có tìm, mỗi lựa chọn hiện mã phòng, loại phòng và pill buồng phòng; xếp Inspected, Clean, còn lại; nút icon "Làm mới danh sách phòng"), Lý do* (nhiều dòng, ≤ 500, đếm ký tự). Nhóm **Giá** (chỉ hiện khi phòng-đơn thuê ngày và phòng mới khác loại): Cách tính giá* (hai lựa chọn có nhãn: "Giữ giá đã bán" mặc định, "Tính lại theo loại mới từ ngày [ngày hệ thống]"); ghi chú "Các đêm trước ngày [ngày hệ thống] không đổi giá". Phòng-đơn thuê giờ: nhóm này ẩn. Nhóm **Phòng cũ**: công tắc "Khoá phòng cũ" (đứng TRƯỚC các ô phụ thuộc), Ngày cuối khoá dự kiến* (ô ngày, cùng hàng với công tắc khi bật; tính cả ngày đó) và Lý do khoá* (≤ 500); hai ô khoá `disabled` thật khi công tắc tắt. Cảnh báo phòng chưa sạch hiện bằng `g-note` tông cảnh báo ngay dưới ô Phòng mới khi chọn, không chặn. Lỗi chặn của cổng, `ERR-STATE`, `ERR-ROOM`, `ERR-BUSY`, `THIEU_MOC_GIO` hiện `g-note` tông lỗi ở đầu thân, giữ mọi giá trị đã nhập, mở lại nút. Danh sách rỗng: ô Phòng mới khoá kèm "Không còn phòng trống cho khoảng còn lại". Nút: `Xác nhận đổi` (chính; khoá khi chưa chọn phòng mới, chưa nhập lý do, đang xử lý, hoặc đang bật Khoá phòng cũ mà thiếu ngày hay lý do), `Huỷ`. KHÔNG có `Lưu và thêm mới` và `Xoá`.

**M3 — Hộp xác nhận (`confirm`).** Tiêu đề "Đổi phòng [mã cũ] sang [mã mới]?"; nội dung "Giao dịch đã ghi giữ nguyên phòng cũ; giao dịch ghi sau mang phòng mới." kèm, khi bật khoá phòng cũ, "Phòng [mã cũ] sẽ bị khoá hỏng tạm thời tới hết ngày [ngày]"; nút `Xác nhận đổi` (chính, không phải nút nguy hiểm), `Huỷ`.

**M4 — Khối Lịch sử đổi phòng (chỉ đọc, ở khối IV của hộp thoại đơn).** Lưới ≤ 8 cột: Thời điểm · Phòng cũ (kèm loại phòng ở chữ phụ) · Phòng mới (kèm loại phòng) · Lý do (xuống dòng) · Người đổi; sắp theo thời điểm tăng dần; không phân trang (ít dòng); trống hiện "Chưa đổi phòng lần nào"; lỗi tải có `Thử lại`.

**Hình phác (M2).**
```
 M2 (lg) Đổi phòng 201                                                   [x]
  Phòng 201 · Standard · Đơn BK-2026-00017 · Khoảng còn lại 14/11 – 17/11/2026
  -- Phòng mới ---------------------------------------------------------
  Phòng mới*  [ 205 · Standard · (Clean)                    v ] [↻]
              (!) Phòng 207 chưa sạch (trạng thái buồng phòng: Dirty)
  Lý do*      [ Điều hoà hỏng                                   ]  16/500
  -- Giá (khác loại phòng, thuê ngày) ----------------------------------
  Cách tính giá*  ( ) Giữ giá đã bán   ( ) Tính lại theo loại mới từ 14/11
  -- Phòng cũ ----------------------------------------------------------
  [ ] Khoá phòng cũ   Ngày cuối khoá dự kiến* [ 18/11/2026 ]
  Lý do khoá*  [ Sửa điều hoà                                   ]
                                                 [Huỷ] [Xác nhận đổi]
```

**Điểm cần dev quyết**
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-06-06-1 | Hộp Đổi phòng là `form-dialog` `dialog-lg` ba nhóm (Phòng mới, Giá, Phòng cũ), nhóm Giá ẩn khi không áp dụng | `dialog-md` một lưới khi cùng loại (ít ô hơn, nhưng cỡ hộp đổi theo ngữ cảnh, khó đoán); hộp tự dựng nhiều bước: lệch khung |
| UI-06-06-2 | Ô Phòng mới là ô chọn có tìm, mỗi dòng hiện mã phòng, loại phòng và pill buồng phòng, xếp theo Inspected, Clean, còn lại; chưa kiểm control có nhóm tiêu đề | Lưới chọn phòng trong hộp (`list-in-dialog`, chưa kiểm template) có cột Mã, Loại, Tầng, Buồng phòng và tìm ở tiêu đề cột: dễ chọn khi khách sạn nhiều phòng trống nhưng nặng hơn |
| UI-06-06-3 | Hai bước theo SRS và AC-M06-091: hộp nhập rồi hộp xác nhận (`confirm`) trước khi ghi | Gộp xác nhận vào hộp nhập (nút `Xác nhận đổi` kèm dải hậu quả `g-note`): tránh "hai lớp xác nhận chồng nhau" của `confirm.md` nhưng lệch chữ SRS và AC-M06-091 |
| UI-06-06-4 | "Cách tính giá" là hai lựa chọn CÓ nhãn đầy đủ (giữ select hoặc nhóm nút có nhãn, không dùng nhóm nút ẩn nhãn vì cần đọc nghĩa), mặc định "Giữ giá đã bán" | Công tắc "Tính lại theo loại mới": gọn hơn nhưng nghĩa của trạng thái tắt không rõ |
| UI-06-06-5 | Khoá phòng cũ là công tắc đứng trước hai ô phụ thuộc, hai ô `disabled` khi tắt; ngày cuối khoá dự kiến không chọn được ngày trước ngày hệ thống | Tách thành hộp riêng sau khi đổi phòng thành công: lệch SRS (phải cùng TX-02 để khoá phòng cũ không có khoảng hở) |
| UI-06-06-6 | Cảnh báo "phòng chưa sạch" hiện ngay khi chọn phòng bằng `g-note` cảnh báo, không chặn | Hiện thêm ở hộp xác nhận M3: người dùng thấy hai lần |
| UI-06-06-7 | Khối Lịch sử đổi phòng là lưới chỉ đọc trong khối IV của hộp thoại đơn, đúng SRS (dòng thời gian của phòng-đơn) | Dùng nút `Lịch sử` ở đầu hộp thoại (nhật ký của lõi): không đủ vì lịch sử đổi phòng là dữ liệu nghiệp vụ (`RoomMoveHistory`) có loại phòng và lý do riêng |
| UI-06-06-8 | Không có Xuất / Nhập Excel và không có nút Lịch sử riêng cho hộp Đổi phòng (điểm chung C3) | Thêm `Xuất Excel` lịch sử đổi phòng: ngoài SRS, cần endpoint `Export` |

> **dev 2026-12-03 (decisions #92 — thiết kế lại hộp vệ tinh nhóm A, `_contracts/modules/Reservation/ui-review-ve-tinh-A.md`):** Hộp Đổi phòng `dialog-lg`: khối ngữ cảnh 2 cột; hàng [Phòng mới* · Cách tính giá*] — «Cách tính giá» CHỈ khi thuê ngày VÀ phòng mới khác loại (GetMoveRooms trả `roomTypeId` / `roomTypeName` của từng phòng), ẩn ⇒ gửi Giữ giá; Lý do* cả hàng (tooltip «Không ghi số giấy tờ…»); bỏ dòng lỗi xám ở đáy (lỗi đỏ trên ô); ⟳ ở đầu nhóm; nút «Đổi sang phòng ‹mã›»; hộp xác nhận M3 thêm câu hậu quả tiền khi chọn Tính lại. Nhóm «Khoá phòng cũ» VẪN chưa dựng (CMD-05 ở ChangeRoomCommand — ghi nợ, không đổi ở lượt này). Khuôn chung nhóm A: thứ tự thân theo `confirm.md` của lõi (hậu quả → đối tượng → tiền → MỘT hộp cảnh báo gộp → ô nhập); MỘT nút chính tô đặc, bo pill, ghi đúng động từ + đối tượng; lỗi ô đỏ trên ô (nút chính chỉ khoá khi vướng không thuộc ô); không dòng lỗi xám ở đáy; ngày giờ `dd/MM/yyyy HH:mm` qua formatter lõi; không mã nội bộ phòng-đơn ở tiêu đề / bảng.

## Còn mở
- Giao diện: dev đã duyệt theo mặc định ngày 2026-11-21 (A-81).
- OQ-M06-021 (SRS) — hợp đồng nêu `RoomMoveHistory` ghi loại phòng cũ và loại phòng mới nhưng không đặt tên cột: đang dùng `FromRoomTypeId` và `ToRoomTypeId` (khoá ngoài tới `RoomType` theo A-60 chỉ là chỉ mục thường, cho NULL vì dòng cũ trống theo CR-01; dòng ghi mới luôn có giá trị, R-06-06-13). Nếu hợp đồng đặt tên khác thì đổi `RoomMoveHistory.sql` bằng script migration.
- A-81 điểm 3 — SRS tự mâu thuẫn: bảng Trường của F06 ghi hai cột loại phòng và `MovedDateSystem` "bắt buộc: có" trong khi mục 5 ghi "dòng cũ trống": bảng chọn cho NULL; dòng ghi mới do máy chủ bắt buộc.
- Lệnh Đổi phòng không mang `ExpectedDate` (SRS chỉ liệt kê `ExpectedStatus`, `ExpectedRoomId`), khác hoàn tác và dòng lô; đang theo SRS (R-06-06-32): nếu hợp đồng muốn `ERR-DAY` cho Đổi phòng thì thêm tham số và mã lỗi.
- Phần "đủ giá đêm" khi `PriceMode` 1 và phần tra thử bảng giá giờ do MOD-06 tự gọi VW-08 của MOD-04 ngay trong GATE-01; kiểm do MOD-04 đăng ký vào GATE-01 (EP-05) là việc về sau nên không nằm trong chức năng này.
- Mã hành động của Khoá phòng cũ và quyền của CMD-05 thuộc F-02-06 (không thuộc chức năng này).
- Đã sửa theo soát chéo: tên và nghĩa của ngày truyền cho CMD-05 là "ngày cuối khoá dự kiến, tính cả ngày đó" (C8, khớp R-02-06-5 của F-02-06) thay cho "ngày mở lại dự kiến"; mã lỗi khách sạn chưa có ngày hệ thống là `NO_SYSTEM_DATE` (C1).
- **ĐỢT 2 (A-104): không hiện thực ở đợt 1 của #28.**
