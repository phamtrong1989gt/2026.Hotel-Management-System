---
id: F-05-04
name: Tạo đơn kéo thả cho khách vãng lai
module: RoomBoard
module_no: 5
actor: LE_TAN — Lễ tân
trang_thai: chot
ma: chua-sinh
sources: [16_NEW_BusinessFlow §2.1 §3 K02, doc/modules/MOD-05_so-do-phong/04_F04_tao-don-keo-tha-cho-khach-vang-lai.md, doc/modules/MOD-05_so-do-phong/01_quy-tac-chung.md, doc/modules/MOD-05_so-do-phong/05_du-lieu.md, doc/modules/MOD-05_so-do-phong/06_tich-hop.md, doc/modules/MOD-05_so-do-phong/08_diem-mo.md, doc/modules/MOD-05_so-do-phong/07_nghiem-thu_F04.md, A-09, A-10, A-18, A-59, A-67, A-70, Q-62, Q-64, OQ-M05-008, OQ-M05-009, OQ-M05-021, OQ-M05-038, OQ-M05-039, BR-M05-001, BR-M05-016, BR-M05-027, BR-M05-057, BR-M05-058, BR-M05-059, BR-M05-060, BR-M05-061, BR-M05-062, BR-M05-063, BR-M05-064, BR-M05-065, BR-M05-066, BR-M05-067, BR-M05-068, BR-M05-069, BR-M05-070, BR-M05-071, BR-M05-072, BR-M05-073, BR-M05-094, BR-M05-095, BR-M05-100, BR-M05-101, BR-M05-103, BR-M05-104, BR-M05-105, BR-M05-109, BR-M05-110, CMD-01, GATE-01, TX-01, XF-03, DC-01, DC-06, DC-08, DC-11, INV-05, INV-14, INV-15, INV-16, INV-19, INV-21, INV-26, INV-37, VW-01, VW-02, VW-07, VW-09, VW-10, CR-13, GAP-02]
tables:
  - sql-table/Room.sql | chi-doc
  - sql-table/RoomType.sql | chi-doc
  - sql-table/RoomBlock.sql | chi-doc
  - sql-table/ReservationRoom.sql | chi-doc
  - sql-table/Reservation.sql | chi-doc
  - sql-table/Partner.sql | chi-doc
  - sql-table/PartnerGroup.sql | chi-doc
  - sql-table/Payment.sql | chi-doc
  - sql-table/BookingStatus.sql | chi-doc
  - sql-table/Hotel.sql | chi-doc
  - sql-table/TimeSystem.sql | chi-doc
enums: [ERentalType, EReservationRoomStatus, EProcessLogAction]
open: [Q-05]
---

# F-05-04 — Tạo đơn kéo thả cho khách vãng lai

## Mục tiêu
Cho lễ tân tạo nhanh một đơn cho khách vãng lai bằng cách kéo chọn hoặc bấm ô ngày trống của một hoặc nhiều phòng cụ thể trên Lịch phòng (F-05-01), mỗi phòng một phòng-đơn. Phòng được chọn đích danh nên trùng lịch bị chặn cứng (XF-03, BP-13b). Hộp thoại là form riêng của MOD-05, không dùng chung với form tạo đơn theo hạng phòng của MOD-06. MOD-05 chỉ làm phần giao diện và gọi lệnh tạo đơn CMD-01 ở chế độ theo phòng; MOD-06 làm chủ việc kiểm cổng GATE-01, giao dịch TX-01, giá từng đêm, cấp mã đặt phòng và phát sự kiện.

Chức năng là chức năng của một key ở luồng 1 (tệp luồng `16_NEW_BusinessFlow.md` mục 2.1 và §3), tác nhân Lễ tân (`LE_TAN`):

| Key | Tên | Hành động nhật ký | Trạng thái (từ → sang) | Quyền ở tệp luồng |
|---|---|---|---|---|
| **K02** | Tạo đơn kéo thả từ sơ đồ phòng | `Create` | — → `RR.Booked` | `RoomPlan/CreateReservation` |

K02 là đường tạo đơn theo PHÒNG ĐÍCH DANH; đường tạo theo hạng phòng là K01 (F-06-02 của MOD-06, `Reservation/Create`, cùng hành động nhật ký `Create` nhưng khác quyền). Một lệnh K02 tạo MỘT đơn và từ 1 đến CF-10 phòng-đơn, mỗi phòng-đơn bắt đầu ở `RR.Booked` (đối tượng giữ trạng thái là phòng-đơn của MOD-06). Hộp tạo đơn dùng cho khách vãng lai (người đặt nhập tay, đối tác thường là "Khách lẻ"); Lịch phòng (F-05-01) chỉ là nơi bắt đầu chọn ô.

## Tiền điều kiện
- Người dùng là lễ tân đã đăng nhập qua SSO và có quyền K02 (`RoomPlan/CreateReservation`, A-09; luồng phẳng D12); đang ở Lịch phòng của khách sạn đang mở (A-10, INV-05).
- Khách sạn đã có ngày hệ thống D (VW-01); chưa có thì không mở được hộp (R-05-04-3).
- Ô chọn thoả bốn điều kiện của R-05-04-4.
- Khách sạn đang chọn có ít nhất một đối tác của CHÍNH khách sạn đó (có thể là đối tác mặc định "Khách lẻ" tạo ở XF-01 bước 7) và ít nhất một hình thức thanh toán đang Sử dụng (VW-10); thiếu thì ô chọn tương ứng trống và nút lưu khoá.
- Bảng giá của khách sạn do MOD-06 kiểm lúc nhận CMD-01 (GAP-02; thuê giờ cần bảng giá giờ); MOD-05 không đọc giá.
- Bảng của đợt sau: không có. `Reservation`, `ReservationRoom` đã có tệp ở `sql-table/`; việc ghi là của CMD-01 (MOD-06), không phải của MOD-05.

## Luồng chính
**Chọn ô và mở hộp** (M05-F04-SELECT_RANGE; luồng LF-M05-04 bước 1 và 2)
1. Ở Lịch phòng, người dùng kéo chọn hoặc bấm một ô ngày trống ở hàng phòng; có thể thêm phòng khác cùng khoảng ngày bằng cách giữ Ctrl (hoặc bật công tắc "Chọn nhiều phòng" ở màn hình cảm ứng) rồi bấm ô cùng khoảng ngày ở hàng phòng khác.
2. Giao diện kiểm từng ô theo R-05-04-4: ô không đạt hiện lý do và không vào danh sách chọn; không có ô nào đạt thì không mở hộp.
3. Hệ thống mở hộp thoại Tạo đơn từ sơ đồ phòng, điền sẵn các phòng đã chọn (loại phòng suy từ từng phòng), ngày nhận, ngày trả, giờ chuẩn, số người lớn, đối tác mặc định "Khách lẻ" (nếu có); giao diện sinh MỘT `RequestId` cho ý định này.

**Nhập và lưu — key K02 `Create` (— → `RR.Booked`)** (M05-F04-ADD, M05-F04-ADD_AND_OPEN; LF-M05-04 bước 3 đến 11)
1. Người dùng nhập người đặt (họ tên bắt buộc; điện thoại hoặc email), tìm và chọn đối tác của khách sạn đang chọn, chọn hình thức thanh toán, nhập các trường còn lại (loại thuê, giờ nhận và trả, số khách, nguồn đặt phòng, mã trực tuyến, tên đoàn, màu, ghi chú; tuỳ quyền, giá thủ công kèm lý do). Nút lưu khoá khi form chưa hợp lệ; biểu tượng hợp lệ báo đủ hoặc thiếu.
2. Người dùng bấm Lưu, hoặc Lưu và mở đơn: giao diện khoá nút trong lúc xử lý và gọi CMD-01 ở chế độ theo phòng (`AllocationMode` bằng 1) với `HotelId`, danh sách `RoomId`, đối tác, `RentalType`, hình thức thanh toán, người đặt, khoảng ngày, số khách, giá thủ công nếu có cùng `RequestId`.
3. MOD-06 kiểm người đặt, chạy GATE-01 (trùng lịch, khoá hiệu lực, đủ giá, số phòng-đơn không vượt CF-10) và TX-01 (khoá `Room` theo mã tăng dần). Thất bại (`ERR-ROOM`, `ERR-LIMIT`, lỗi nhập, thiếu giá, `ERR-BUSY`): hộp hiện NGUYÊN VĂN thông điệp MOD-06 trả về, không tạo đơn nào, giữ hộp và dữ liệu đã nhập; nạp lại Lịch ở nền khi trùng lịch.
4. Thành công: MOD-06 tạo MỘT `Reservation` và, cho mỗi phòng đã chọn, MỘT `ReservationRoom` Booked có `RoomId`, cấp `BookingReference`, phát EV-01 và EV-02; MOD-05 hiện "Đã tạo đơn [BookingReference]".
5. Lưu: đóng hộp và nạp lại Lịch. Lưu và mở đơn: đóng hộp, nạp lại Lịch, mở hộp sửa đơn của MOD-06 cho đơn vừa tạo (form thêm khách của MOD-06 điền sẵn họ tên, điện thoại, email của người đặt cho đơn chưa có khách).
6. Gửi lại lệnh cùng `RequestId` (mất phản hồi): MOD-06 trả kết quả của lần đầu (`ERR-DUP`), không tạo đơn thứ hai; `ERR-BUSY` không lưu theo `RequestId` nên gửi lại sau đó vẫn chạy được.

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-05-04-1 | Chức năng thuộc MỘT key: K02 (Lễ tân, — → `RR.Booked`, hành động nhật ký `Create`, quyền `RoomPlan/CreateReservation`, tình trạng `chot`), tạo MỘT đơn và từ 1 đến CF-10 phòng-đơn Booked có `RoomId`; K01 (tạo theo loại phòng, F-06-02) là đường khác, không thuộc chức năng này. | 16_NEW_BusinessFlow §3 K02, A-18, XF-03 |
| R-05-04-2 | Mọi lệnh chỉ xử lý khách sạn đang mở: mang `HotelId` (DC-02); máy chủ từ chối lệnh có `RoomId`, đối tác hay nhóm nguồn khách thuộc khách sạn khác, kể cả gọi thẳng API; khách sạn đã chọn không đổi trong chức năng. | BR-M05-001, INV-05, INV-16, DC-02, D13 |
| R-05-04-3 | Ngày hệ thống D đọc từ VW-01 (DC-01). Khách sạn chưa có ngày hệ thống thì không mở được hộp (Lịch hiện "Khách sạn chưa có ngày hệ thống" và khoá chọn ô). | BR-M05-003, DC-01 |
| R-05-04-4 | Một phòng chỉ vào danh sách chọn và hộp chỉ mở khi ô của phòng đó đủ bốn điều kiện: ô thuộc hàng phòng (không thuộc hàng nhóm khu, nhóm tầng hay khối Chưa gán phòng); ngày nhận không nhỏ hơn D; không có khoá hiệu lực trong khoảng ngày (theo VW-07, giao khoảng nửa mở: khoá chưa bắt đầu sau ngày trả và khoá có hiệu lực rỗng không chặn); VW-02 báo phòng chưa bị giữ trong khoảng từ ngày nhận tới ngày trả. Không đạt thì phòng không vào danh sách và hiện "Phòng [mã phòng] không thể đặt trong khoảng ngày đã chọn: [lý do]" với lý do là một trong "ngày nhận nhỏ hơn ngày hệ thống", "phòng đang bị khoá", "phòng đã có đơn"; các phòng đã chọn trước đó giữ nguyên. Ô thuộc hàng nhóm khu, nhóm tầng hay khối Chưa gán phòng không phản ứng (không vào danh sách, không mở hộp, không thông báo). | BR-M05-058, BR-M05-103, INV-15, VW-02, VW-07 |
| R-05-04-5 | `CheckInTime` điền sẵn bằng ngày của ô đầu cộng giờ chuẩn nhận phòng; `CheckOutTime` bằng ngày của ô cuối cộng một ngày rồi cộng giờ chuẩn trả phòng; kéo qua N ô là N đêm, bấm một ô là một đêm; khi chọn nhiều phòng mọi phòng dùng chung khoảng ngày của phòng chọn đầu tiên. Giờ chuẩn đọc từ khách sạn qua VW-07 (CF-07, theo từng khách sạn). | BR-M05-057, BR-M05-094, CF-07 |
| R-05-04-6 | Giờ nhận mặc định luôn là giờ chuẩn, kể cả khi ô đầu là D: MOD-05 không điền giờ hiện tại vì khoảng chiếm phòng tính theo phút (INV-15) và đơn trước có thể còn giữ phòng tới giờ chuẩn trả; khách đến sớm thì lễ tân sửa giờ nhận tay (máy chủ vẫn chặn trùng lịch), còn Check-in sớm hơn giờ chuẩn chạy cảnh báo đến sớm và phụ phí `EAL_IN` của MOD-08 (GATE-02). | BR-M05-057, INV-15, GATE-02 |
| R-05-04-7 | Chọn từ một đến CF-10 phòng cùng khoảng ngày: thêm phòng khác bằng Ctrl (hoặc công tắc "Chọn nhiều phòng" ở màn cảm ứng) rồi bấm ô cùng ngày nhận và ngày trả; mỗi phòng thêm PHẢI thoả R-05-04-4; hộp hiện danh sách phòng đã chọn theo mã phòng tăng dần, mỗi phòng có nút bỏ chọn (hiện khi đã chọn từ 2 phòng, còn một phòng thì không có nút). Chọn phòng thứ CF-10 cộng 1 thì phòng đó không vào danh sách và hộp hiện "Một đơn tối đa [CF-10] phòng. Hãy tạo thêm đơn cho các phòng còn lại."; máy chủ vẫn trả `ERR-LIMIT` khi lệnh gọi thẳng vượt CF-10. | BR-M05-094, INV-26, CF-10 |
| R-05-04-8 | Hộp thoại là form riêng của MOD-05: không có bảng loại phòng và số lượng phòng, chỉ các phòng đã chọn đích danh (danh sách chỉ đọc kèm nút bỏ chọn từng phòng), loại phòng suy từ từng phòng và KHÔNG chọn tay. | BR-M05-059, BR-M05-066, XF-03 |
| R-05-04-9 | Đối tác bắt buộc, điền sẵn đối tác mặc định (`Partner.IsDefault` true, "Khách lẻ") của khách sạn đang chọn và đổi được; khách sạn chưa có đối tác này thì ô trống và PHẢI chọn. Người dùng gõ mã hoặc tên (từ 2 ký tự mới tìm; ngừng gõ 0,5 giây thì tìm qua VW-09 kèm `HotelId`), trả tối đa 20 dòng, chọn một dòng; kết quả chỉ gồm đối tác của khách sạn này. Sau khi chọn hiện chỉ đọc nhóm nguồn khách, email, điện thoại của đối tác; `PartnerGroupId` điền theo nhóm của đối tác và KHÔNG sửa được ở hộp này (đổi nhóm sau khi tạo bằng XF-21 bước 4, có lý do và nhật ký). | BR-M05-060, D75, XF-02 bước 1, XF-01 bước 7, OQ-M05-009 |
| R-05-04-10 | `PartnerId` và `PartnerGroupId` gửi vào CMD-01 PHẢI cùng `HotelId` với đơn (INV-37): hộp chỉ cho chọn đối tác của khách sạn đang chọn; khác khách sạn thì MOD-06 từ chối, hộp hiện nguyên văn thông điệp, giữ dữ liệu đã nhập và không tạo gì. | BR-M05-060, INV-37 |
| R-05-04-11 | Hình thức thanh toán (`PaymentId`) bắt buộc, chọn từ danh mục của MOD-01 qua VW-10, chỉ bản ghi đang Sử dụng. Nguồn đặt phòng (`BookingStatusId`) chọn từ danh mục của MOD-01, KHÔNG bắt buộc (theo từ điển dữ liệu; form bản cũ bắt buộc và tự điền giá trị đầu). | BR-M05-061, D15, OQ-M05-008 |
| R-05-04-12 | `OrdererFullName` bắt buộc, tối đa 100 ký tự; hệ thống cắt khoảng trắng đầu cuối, chuỗi trống sau khi cắt coi là trống, hộp hiện "Hãy nhập họ tên người đặt" và khoá nút lưu; MOD-06 kiểm lại ở máy chủ. `BookingName` tối đa 100; `OrdererPhone` tối đa 20; `OrdererEmail` tối đa 100; `OnlineCode` tối đa 100; `Note` tối đa 2000 ký tự; đều không bắt buộc riêng lẻ. | BR-M05-062 |
| R-05-04-13 | Người đặt PHẢI có điện thoại hoặc email: nút Lưu và Lưu và mở đơn khoá khi `OrdererFullName` trống hoặc khi cả điện thoại và email trống, hộp hiện "Hãy nhập điện thoại hoặc email của người đặt". Quy tắc do MOD-06 làm chủ và kiểm ở máy chủ trong CMD-01 (kể cả gọi thẳng API); giao diện chỉ kiểm sớm cùng điều kiện và độ dài cột để khoá nút, còn định dạng điện thoại và email do CMD-01 kiểm và hộp hiện nguyên văn thông điệp. Hai ô bắt đầu trống vì hộp chưa có ô chọn khách có hồ sơ; khi Lưu và mở đơn, form thêm khách của MOD-06 điền sẵn họ tên, điện thoại, email của người đặt. | BR-M05-100, D88, D89, OQ-M05-030 (đã đóng) |
| R-05-04-14 | `RentalType` bắt buộc: 0 là Day (ngày), 1 là Hour (giờ), mặc định 0. `CheckInTime` bắt buộc, ngày không nhỏ hơn D; `CheckOutTime` bắt buộc và sau `CheckInTime` tính theo phút; thuê ngày thì ngày trả sau ngày nhận; thuê giờ thì ngày trả được bằng ngày nhận (thuê giờ cùng ngày) miễn giờ trả sau giờ nhận, và được sang ngày kế (thuê giờ qua nửa đêm); giờ trả không sau giờ nhận thì khoá nút lưu kèm "Giờ trả phải sau giờ nhận". Giờ theo giờ Việt Nam UTC+7; bộ chọn ngày không cho chọn ngày nhỏ hơn D. | BR-M05-063, D28 |
| R-05-04-15 | Thuê giờ: khi `RentalType` là giờ, hộp đặt lại giờ nhận và giờ trả mặc định: ô đầu là D thì `CheckInTime` là D cộng giờ hiện tại giờ Việt Nam cắt giây; ô đầu sau D thì ngày ô đầu cộng giờ chuẩn nhận phòng; `CheckOutTime` là `CheckInTime` cộng 1 giờ (qua nửa đêm thì sang ngày kế); hai giờ sửa được. Đổi `RentalType` qua lại thì đặt lại hai giờ về mặc định của loại thuê mới, giữ ngày nhận của ô đầu. Mỗi lần đổi giờ nhận, giờ trả hay `RentalType`, hộp kiểm lại từng phòng bằng VW-02 dạng theo phòng theo khoảng giờ vừa đặt (tính theo phút) và khoá đã đọc ở VW-07; có đơn hoặc có khoá thì khoá nút Lưu kèm "Phòng [mã phòng] không thể đặt trong khoảng giờ đã chọn: phòng đã có đơn" hoặc "...: phòng đang bị khoá". | BR-M05-109, BR-M05-058, INV-15, OQ-M05-038 |
| R-05-04-16 | `Adults`, `Childrens`, `Babies` là số nguyên từ 0 đến 100; `Adults` mặc định bằng `RoomType.GuestNumber` của phòng (khi chọn nhiều phòng: của phòng đầu tiên theo mã phòng), hai trường còn lại mặc định 0; `IsBreakfast` mặc định false. Khi chọn từ 2 phòng trở lên, bốn trường này nhập một lần và áp cho mọi phòng-đơn của đơn; `ManualPrice` cũng là một giá cho mọi đêm của mọi phòng. | BR-M05-064, BR-M05-095, OQ-M05-021 |
| R-05-04-17 | `IsVisitors` KHÔNG có trong hộp và luôn được gửi bằng false; người dùng muốn đánh dấu đơn đoàn thì nhập `BookingName` và `ColorVisitors`; đoàn lớn dùng form theo hạng phòng của MOD-06. | BR-M05-062, BR-M05-095, OQ-M05-021 |
| R-05-04-18 | `ColorVisitors` không bắt buộc, chọn đúng một trong tám màu của bảng màu kèm tên (Đen `#000000`, Đỏ `#D32F2F`, Cam `#F57C00`, Vàng `#FBC02D`, Xanh lá `#388E3C`, Xanh dương `#1976D2`, Tím `#7B1FA2`, Nâu `#5D4037`; mã `#RRGGBB` 7 ký tự), không gõ tay; không chọn thì để trống và Lịch vẽ màu đen; Lịch vẽ đúng mọi mã `#RRGGBB` hợp lệ do nguồn khác ghi vào `Reservation.ColorVisitors`. | BR-M05-110, BR-M05-027, BR-M05-062, OQ-M05-039 |
| R-05-04-19 | Công tắc Giá thủ công mặc định tắt và KHOÁ ở trạng thái tắt khi `RentalType` là giờ; đổi `RentalType` sang giờ khi công tắc đang bật thì tự tắt và xoá giá cùng lý do. Bật thì bắt buộc nhập `ManualPrice` (số nguyên đồng từ 0 đến 9999999999999, DC-11; giá 0 được phép kèm lý do) và `ManualPriceReason` (bắt buộc, tối đa 500 ký tự); giá áp cho mọi đêm của mọi phòng đã chọn và là giá ĐÃ GỒM thuế phí (nhãn ô "Giá nhập tay (đã gồm thuế phí)"): MOD-06 ghi dòng giá `IsNET` true và `Total` bằng đúng giá nhập, không cộng thêm thuế phí. Nút lưu khoá khi công tắc bật mà giá trống, ngoài khoảng hoặc lý do trống. | BR-M05-065, DC-11, D66, D91, OQ-M05-011 (đã đóng) |
| R-05-04-20 | Giá thủ công là hành động nhạy cảm của XF-02 nên có mã riêng `M05-F04-SET_MANUAL_PRICE`, khai `default: deny` (CR-13): người dùng không có mã này thì công tắc ở chế độ chỉ đọc. MOD-06 lưu đêm đó là giá thủ công (`IsDefaultPrice` false) và ghi nhật ký kèm giá mặc định và lý do (INV-21); MOD-05 gửi `UseManualPrice`, `ManualPrice`, `ManualPriceReason` và KHÔNG gửi `ManualPrices`. | BR-M05-065, CR-13, INV-21, 16_NEW_BusinessFlow §3 |
| R-05-04-21 | Hộp gọi CMD-01 ở chế độ theo phòng (`AllocationMode` bằng 1) với danh sách tham số do MOD-06 quy định (MOD-06 là nguồn cuối cùng): `HotelId`; `PartnerId` (bắt buộc), `PartnerGroupId` (điền theo đối tác); `RentalType`, `PaymentId` (bắt buộc), `BookingStatusId` (không bắt buộc); `OnlineCode`; `OrdererFullName` (bắt buộc), `OrdererPhone` và `OrdererEmail` (ít nhất một); `BookingName`, `ColorVisitors`, `Note`, `IsBreakfast`, `IsVisitors` (luôn false); danh sách `RoomId` (theo mã tăng dần, tối đa CF-10); `CheckInTime`, `CheckOutTime`; `Adults`, `Childrens`, `Babies`; `UseManualPrice`, `ManualPrice`, `ManualPriceReason`; `RequestId`. MOD-05 KHÔNG gửi `OrdererCustomerId`, `AutoMoveToMain`, `HoldUntil`, `IsHold` (khớp R-06-02-31 của F-06-02) và `ManualPrices` (R-05-04-20). | BR-M05-066, CMD-01, R-06-02-31 (F-06-02); thêm `IsHold` [AI đề xuất, Q-73] |
| R-05-04-22 | MOD-05 KHÔNG ghi trực tiếp `Reservation`, `ReservationRoom`, `ReservationRoomPrice`, `RoomBlock` hay cột nào của `Room`: tạo đơn CHỈ qua CMD-01. MOD-06 chạy GATE-01 và TX-01, tạo MỘT `Reservation` và, cho mỗi phòng đã chọn, đúng một `ReservationRoom` Booked có `RoomId` ngay lúc tạo (không cần xếp phòng sau), cấp `BookingReference`, phát EV-01 và EV-02; giá từng đêm do MOD-06 chốt theo bảng giá (MOD-05 không đọc giá). | BR-M05-014, BR-M05-066, BR-M05-072, TX-01, GATE-01 |
| R-05-04-23 | Phòng đã có phòng-đơn Booked hoặc Checkin giao khoảng ngày, hoặc có khoá hiệu lực giao khoảng ngày (khoảng nửa mở), bị chặn cứng (INV-15): máy chủ trả `ERR-ROOM` và không tạo gì, kể cả khi chỉ một trong nhiều phòng đã chọn bị giữ (không đơn nào được tạo); số phòng-đơn vượt CF-10 thì `ERR-LIMIT` (INV-26) và không tạo gì; hộp hiện nguyên văn thông điệp MOD-06. Kiểm này chạy ở máy chủ dù giao diện đã kiểm; hai lễ tân cùng chọn một phòng thì đúng một người thành công. | BR-M05-067, INV-15, INV-26, TX-01 |
| R-05-04-24 | Hộp KHÔNG chặn theo tồn của loại phòng: số phòng còn trống của loại chỉ dùng để hiển thị trên lưới; điều kiện chặn duy nhất là phòng đã chọn bị giữ hoặc bị khoá. | BR-M05-068 |
| R-05-04-25 | Thuê ngày: đêm nào thiếu giá (không có ô giá và không có giá thủ công của đêm đó) thì MOD-06 chặn và nêu các ngày thiếu (GAP-02). Thuê giờ không chốt giá từng đêm nhưng MOD-06 kiểm bảng giá giờ: khi VW-08 trả `THIEU_MOC_GIO` thì MOD-06 chặn và hộp hiện NGUYÊN VĂN "Chưa có bảng giá giờ cho [tên loại phòng], [tên nhóm nguồn khách]. Thêm bảng giá giờ ở Bảng giá hoặc chọn thuê theo ngày." (liệt kê mọi cặp thiếu). Cả hai trường hợp giữ hộp và dữ liệu đã nhập, không tạo gì; lối ra là đổi `RentalType` sang ngày hoặc nhờ người phụ trách bảng giá thêm giá. | BR-M05-069, GAP-02, VW-08 |
| R-05-04-26 | Giao diện sinh MỘT `RequestId` khi mở hộp (ý định thao tác), giữ khi bấm lại, gửi lại hoặc tải lại, chỉ sinh mới sau Thành công, sau `ERR-STATE` hoặc khi mở hộp khác (DC-08); khoá nút lưu trong lúc xử lý. Khi không nhận được phản hồi, thử lại với đúng `RequestId`: MOD-06 trả kết quả cũ, không tạo đơn thứ hai (`ERR-DUP`); `ERR-BUSY` không lưu theo `RequestId` nên gửi lại sau đó vẫn chạy được. | BR-M05-070, BR-M05-105, DC-08, INV-19 |
| R-05-04-27 | Hai nút lưu có hành vi khác nhau: Lưu chỉ đóng hộp và nạp lại Lịch; Lưu và mở đơn còn mở hộp sửa đơn của MOD-06 cho đơn vừa tạo (bản cũ hai nút xử lý giống nhau và luôn mở sửa đơn; SRS mới không lặp lỗi này). | BR-M05-071, OQ-M05-007 (đã đóng) |
| R-05-04-28 | Hộp KHÔNG có ô nhập `BookingReference`: mã do máy chủ cấp trong giao dịch tạo đơn (DC-06) và hiện trong thông báo thành công "Đã tạo đơn [BookingReference]". | BR-M05-072, DC-06 |
| R-05-04-29 | Hộp KHÔNG tự Check-in: đơn mới ở trạng thái Booked; khách vãng lai đến ở ngay thì lễ tân Check-in bằng thao tác riêng của MOD-06 (XF-04). | BR-M05-073, SM-01 |
| R-05-04-30 | Ô `OnlineCode` (không bắt buộc, tối đa 100 ký tự) gửi vào CMD-01 cùng các trường khác; MOD-06 cắt khoảng trắng đầu cuối và kiểm trùng trong cùng khách sạn (không phân biệt hoa thường): mã đã gắn với đơn khác thì MOD-06 chặn bằng lỗi nhập riêng, hộp hiện nguyên văn "Mã đặt phòng trực tuyến [mã] đã gắn với đơn [BookingReference]. Nhập mã khác hoặc để trống.", đánh dấu lỗi ở ô `OnlineCode`, giữ hộp và dữ liệu, không tạo đơn nào; MOD-05 KHÔNG tự kiểm trùng và không hiện lại `BookingReference` bằng dữ liệu của mình. | BR-M05-101 |
| R-05-04-31 | MOD-05 chỉ đọc nhóm (a) của VW-09 (cột của `Partner` và `PartnerGroup`: mã hoặc tên để tìm, nhóm nguồn khách, email và điện thoại của đối tác) kèm `HotelId` của khách sạn đang chọn và KHÔNG xin cột nào của `Customer`; email và điện thoại ở hộp là của đối tác, không phải của khách. | BR-M05-104, D75 |
| R-05-04-32 | Mọi lệnh tạo đơn kéo thả chịu `ERR-BUSY`: CMD-01 (TX-01) lấy khoá chia sẻ `TimeSystem` nên khi Đóng ngày đang giữ khoá quá CF-31 giây cộng 5 giây thì hiện "Hệ thống đang đóng ngày, thử lại sau ít phút", không tạo đơn nào, giữ hộp và dữ liệu đã nhập, nút Lưu mở lại để bấm lại sau ít phút. | BR-M05-105, CF-31 |
| R-05-04-33 | Mỗi lần tạo đơn thành công sinh nhật ký thao tác `Create` (hành động của K02) do MOD-06 ghi qua CMD-01 cùng giao dịch, mang `HotelId` (`DepartmentId` là khách sạn), `ObjectType` / `ObjectId` là đơn; MOD-05 không ghi nhật ký riêng. Lỗi thì không có dòng nhật ký nào. | BR-M05-016, INV-14, A-67 |
| R-05-04-34 | Nhật ký không ghi giá trị cá nhân của người đặt: ba cột `OrdererFullName`, `OrdererPhone`, `OrdererEmail` là bản chép của `FullName`, `Phone`, `Email` của khách nên nếu nhật ký ghi từng trường lúc tạo thì chỉ ghi "Tên trường: đã đổi", KHÔNG ghi giá trị; `adm.Log` chỉ ghi thêm, không xoá [AI đề xuất, áp dụng Q-62 điểm 1 cho bản chép ở đơn; việc ghi do MOD-06]. | Q-62, A-67 |
| R-05-04-35 | MOD-05 không nhận EV-01 và EV-02 do MOD-06 phát: sau khi tạo, Lịch nạp lại bằng đọc VW-02, VW-03, VW-04 và hiện thanh đơn mới (màu theo `ColorVisitors` hoặc theo trạng thái). | BR-M05-066, BR-M05-071, BR-M05-093 |
| R-05-04-36 | Hộp chỉ gồm các phòng thuộc tập hiển thị của Lịch (đang Sử dụng, khu vực loại Hotel); phòng ở nhóm "Phòng ngoài tập cho thuê còn đơn mở" KHÔNG chọn được để tạo đơn. | BR-M05-106, BR-M05-021 |
| R-05-04-37 | Mã truy vết SRS (không dùng làm tên quyền, A-09): `M05-F04-SELECT_RANGE` kiểm quyền chọn ô; `M05-F04-ADD` và `M05-F04-ADD_AND_OPEN` hai nút lưu; `M05-F04-SET_MANUAL_PRICE` kiểm quyền công tắc giá thủ công (`default: deny`, CR-13). Tên quyền của key là `RoomPlan/CreateReservation` (K02). | A-09, CR-13, 16_NEW_BusinessFlow §3 K02 |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý [AI đề xuất] (mã `ERR-*` theo hợp đồng). Thông điệp theo SRS; câu không có ở SRS đánh dấu [AI đề xuất]. Lỗi của MOD-06 hiện NGUYÊN VĂN, MOD-05 không viết lại.

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| Khách sạn chưa có ngày hệ thống | NO_SYSTEM_DATE [AI đề xuất tên mã; đã đổi từ DAY_NOT_SET theo C1, Q-73] | Không mở hộp; Lịch hiện "Khách sạn chưa có ngày hệ thống" |
| Ô chọn không đạt điều kiện (ngày nhận nhỏ hơn D, phòng bị khoá, phòng đã có đơn) | CELL_NOT_BOOKABLE | "Phòng [mã phòng] không thể đặt trong khoảng ngày đã chọn: [lý do]"; phòng không vào danh sách; các phòng đã chọn giữ nguyên |
| Chọn phòng thứ CF-10 cộng 1 | ROOM_LIMIT | "Một đơn tối đa [CF-10] phòng. Hãy tạo thêm đơn cho các phòng còn lại."; phòng không vào danh sách |
| Họ tên người đặt trống sau khi cắt | REQUIRED | "Hãy nhập họ tên người đặt"; khoá nút lưu |
| Cả điện thoại và email người đặt trống | CONTACT_REQUIRED | "Hãy nhập điện thoại hoặc email của người đặt"; khoá nút lưu; MOD-06 cũng từ chối khi gọi thẳng API |
| Điện thoại hoặc email sai định dạng | (lỗi nhập của MOD-06) | Hiện nguyên văn thông điệp MOD-06; giữ hộp và dữ liệu; không tạo đơn |
| Chưa chọn đối tác hoặc hình thức thanh toán | REQUIRED | Khoá nút lưu; ô tương ứng báo bắt buộc |
| Đối tác hoặc nhóm nguồn khách khác khách sạn | HOTEL_MISMATCH | MOD-06 từ chối; hiện nguyên văn; giữ hộp; không tạo gì (INV-37) |
| Giờ trả không sau giờ nhận | TIME_ORDER | "Giờ trả phải sau giờ nhận"; khoá nút lưu |
| Giá thủ công: ngoài 0 đến 9999999999999, giá trống khi bật, lý do trống hoặc quá 500 ký tự | MANUAL_PRICE_INVALID | Khoá nút lưu; lỗi dưới ô tương ứng |
| Phòng trùng lịch, có khoá hiệu lực hoặc vừa bị đơn khác giữ | ERR-ROOM | Hiện nguyên văn thông điệp MOD-06; không tạo đơn nào (kể cả khi chỉ một phòng bị giữ); giữ hộp; nạp lại Lịch ở nền |
| Số phòng-đơn của đơn vượt CF-10 | ERR-LIMIT | Hiện nguyên văn; không tạo gì |
| `OnlineCode` đã gắn với đơn khác của khách sạn | ONLINE_CODE_DUPLICATE (lỗi nhập của MOD-06) | "Mã đặt phòng trực tuyến [mã] đã gắn với đơn [BookingReference]. Nhập mã khác hoặc để trống."; đánh dấu ô `OnlineCode`; giữ hộp |
| Thuê ngày thiếu giá một đêm và không có giá thủ công | PRICE_MISSING (GAP-02) | MOD-06 chặn, nêu các ngày thiếu; hiện nguyên văn; giữ hộp và dữ liệu |
| Thuê giờ chưa có bảng giá giờ | THIEU_MOC_GIO | "Chưa có bảng giá giờ cho [tên loại phòng], [tên nhóm nguồn khách]. Thêm bảng giá giờ ở Bảng giá hoặc chọn thuê theo ngày."; giữ hộp; không tạo gì |
| Đóng ngày đang giữ khoá quá CF-31 giây cộng 5 giây | ERR-BUSY | "Hệ thống đang đóng ngày, thử lại sau ít phút"; không tạo đơn; giữ hộp; không lưu theo `RequestId` |
| Gửi lại lệnh cùng `RequestId` đã Thành công | ERR-DUP | Trả kết quả của lần đầu; không tạo đơn thứ hai |
| Người dùng không có `M05-F04-SET_MANUAL_PRICE` | (quyền) | Công tắc giá thủ công chỉ đọc |
| Lệnh gọi thẳng có `RoomId` khác khách sạn | HOTEL_MISMATCH | Từ chối ở máy chủ, không tạo gì [AI đề xuất tên mã] |

## Phạm vi dữ liệu & quyền
- Chỉ lễ tân (tác nhân của K02). Chỉ phòng, đối tác, hình thức thanh toán của khách sạn đang mở (A-10, INV-05, INV-16, INV-37, D75); không tạo được đơn cho phòng của khách sạn khác.
- Quyền theo `Controller/Action` ở SSO (A-09), tên ở tệp luồng §3: K02 `RoomPlan/CreateReservation`. Mã truy vết SRS (không dùng làm tên quyền): M05-F04-SELECT_RANGE, -ADD, -ADD_AND_OPEN, -SET_MANUAL_PRICE (hành động nhạy cảm, `default: deny`, CR-13).
- Hộp hiện họ tên, điện thoại, email người đặt do lễ tân nhập tay (dữ liệu cá nhân); đối tác hiện email và điện thoại của đối tác (nhóm (a) của VW-09), không đọc cột của `Customer` (R-05-04-31).
- Hộp sửa đơn mở sau Lưu và mở đơn theo quyền của MOD-06.

## Tác động bảng
Vai trò `chi-doc` ở front matter: MOD-05 không tự ghi bảng nào; việc INSERT `Reservation`, `ReservationRoom`, `ReservationRoomPrice` và nhật ký là của CMD-01 (MOD-06, chức năng tạo đơn F-06-02), BR-M05-014.

| Bảng | Thao tác | Cột |
|---|---|---|
| `Room` | SELECT | `Id`, `HotelId`, `Code`, `RoomTypeId` (phòng đã chọn, kiểm cùng khách sạn, qua VW-07) |
| `RoomType` | SELECT | `Id`, `Name`, `GuestNumber` (loại phòng của từng phòng; `Adults` mặc định) |
| `RoomBlock` | SELECT | `RoomId`, `Type`, `Reason`; ba cột tính ra khi đọc, không lưu: `EffectiveFrom`, `EffectiveTo`, `IsOverdue` (kiểm sơ bộ khoá hiệu lực giao khoảng ngày; kiểm cuối ở MOD-06) |
| `ReservationRoom` | SELECT | `RoomId`, `Status`, `CheckInTime`, `CheckOutTime`, `RentalType` (VW-02 dạng theo phòng: phòng chưa bị giữ trong khoảng ngày hoặc khoảng giờ) |
| `ReservationRoom` | INSERT do CMD-01 | một dòng Booked có `RoomId` cho mỗi phòng đã chọn (`HotelId`, `RoomTypeId`, `RoomId`, `Status`, `RentalType`, `CheckInTime`, `CheckOutTime`, `Adults`, `Childrens`, `Babies`, `IsBreakfast`, giá, cột kiểm toán) — do MOD-06 ghi, không phải MOD-05 |
| `Reservation` | INSERT do CMD-01 | một dòng: `HotelId`, `BookingReference`, `PartnerId`, `PartnerGroupId`, `PaymentId`, `BookingStatusId`, `OrdererFullName`, `OrdererPhone`, `OrdererEmail`, `BookingName`, `ColorVisitors`, `OnlineCode`, `RentalType`, `IsVisitors` (false), `Note`, cột kiểm toán — do MOD-06 ghi; MOD-05 chỉ đọc `BookingReference` của đơn vừa tạo để hiện thông báo |
| `Partner` | SELECT | `Id`, `Name`, `PartnerGroupId`, `IsDefault`, `Status` (lọc `HotelId`; tìm đối tác, điền sẵn "Khách lẻ", email và điện thoại của đối tác; qua VW-09) |
| `PartnerGroup` | SELECT | `Id`, `Name`, `Status` (nhóm nguồn khách của đối tác, chỉ đọc) |
| `Payment` | SELECT | `Id`, `Name`, `Status` (hình thức thanh toán đang Sử dụng, qua VW-10) |
| `BookingStatus` | SELECT | `Id`, `Name`, `Status` (nguồn đặt phòng đang Sử dụng, qua VW-10) |
| `Hotel` | SELECT | `SettingCheckInTime`, `SettingCheckOutTime` (CF-07), `MaxRoomsPerReservation` (CF-10), `GateRunTimeoutSeconds` (CF-31) |
| `TimeSystem` | SELECT | `Date` (ngày hệ thống D, qua VW-01) |
| `adm.Log` (lõi; không khai ở front matter, A-67) | INSERT do MOD-06 | nhật ký thao tác `Create` cho đơn, `DepartmentId` là khách sạn; không ghi giá trị cá nhân của người đặt (R-05-04-34) |

`CommandRequest` (khoá chống lặp `RequestId`, DC-08) do CMD-01 của MOD-06 ghi, không khai ở đây vì MOD-05 không đụng trực tiếp. EV-01, EV-02 do MOD-06 phát qua outbox của lõi [chờ A-55]; MOD-05 không phát và không nhận sự kiện nào ở chức năng này.

## Giao diện
[dev duyệt 2026-11-21] (Q-64, theo mặc định: chấp nhận các điểm đề xuất và điểm chung ở decisions.md; A-81) Căn cứ: (a) nhãn, ô, nút và thông điệp lấy từ bảng Hành động và nút, Trường dữ liệu và quy tắc của SRS (`04_F04_tao-don-keo-tha-cho-khach-vang-lai`, `01_quy-tac-chung`); (b) loại màn, cỡ hộp thoại, nút và thông báo lấy từ khung FE (`form-dialog` trong `fe-ui-catalog.yaml`; `ux/kinds/form-dialog.md`, `confirm.md`); (c) luồng và quy tắc lấy từ chính chức năng. **SRS chỉ mô tả bằng chữ (ô, nút, thông điệp), không có mockup**, nên bố cục chi tiết là thiết kế mới của AI (D10). Hộp thoại là `form-dialog` thường có tiền lệ trong khung; phần chưa có tiền lệ là LỐI VÀO bằng kéo chọn ô của Lịch phòng (xem F-05-01, UI-05-01-1 và UI-05-01-2: khung chưa có wrapper lưới lịch và chưa có mẫu kéo chọn dù đã cài `angular-calendar` và CDK DragDrop) và ô chọn màu (UI-05-04-5). Mọi điểm "chưa kiểm" là chưa thử qua gate.

**Màn và luồng.** M0 Chọn ô ở Lịch phòng (F-05-01; kéo hoặc bấm-bấm, thêm phòng bằng Ctrl hoặc công tắc "Chọn nhiều phòng") → M1 Hộp tạo đơn từ sơ đồ phòng (`form-dialog`, `dialog-xl`, chỉ tạo). Từ M1: `Lưu` → đóng, Lịch nạp lại, thông báo nhanh "Đã tạo đơn [BookingReference]"; `Lưu và mở đơn` → thêm M2 Hộp sửa đơn của MOD-06 cho đơn vừa tạo (M2 mở form thêm khách M3 của MOD-06, điền sẵn thông tin người đặt). Không có màn xem riêng (D11): đây là hộp tạo; sau khi tạo, đơn xem ở Lịch và hộp sửa đơn của MOD-06. Không có nút `Lịch sử` (hộp tạo mới, chưa có bản ghi) và không Xuất / Nhập Excel.

**M1 — Hộp tạo đơn từ sơ đồ phòng (`dialog-xl`, footer của `form-dialog`).** Khoảng 20 ô nhập (dưới ngưỡng 25 ô của chuẩn hộp toàn màn hình) chia bốn nhóm có tiêu đề, lưới 3 cột. Đầu hộp: "Tạo đơn từ sơ đồ phòng". Lỗi chặn của MOD-06 hiện `g-note` tông lỗi ở đầu thân hộp, NGUYÊN VĂN, giữ mọi giá trị đã nhập, mở lại các nút. *Nhóm "Phòng và thời gian":* **Phòng đã chọn** (chỉ đọc; các chip "[Mã] · [Loại phòng]" theo mã tăng dần, chip có nút ✕ khi từ 2 phòng trở lên); **Loại thuê\*** (nhóm nút: Theo ngày · Theo giờ, mặc định Theo ngày); **Nhận phòng\*** và **Trả phòng\*** (hai ô ngày giờ CÙNG MỘT hàng, không chọn trước D; kèm dòng chỉ đọc "[N] đêm" hoặc "[h] giờ [m] phút"); **Người lớn\*** · **Trẻ em** · **Em bé** (ô số 0 đến 100); **Có bữa sáng** (công tắc). Lỗi kiểm sơ bộ ("Phòng [mã] không thể đặt trong khoảng giờ đã chọn: ...", "Giờ trả phải sau giờ nhận") hiện dưới nhóm này và khoá nút lưu. *Nhóm "Người đặt và nguồn khách":* **Họ tên người đặt\*** (≤ 100; lỗi "Hãy nhập họ tên người đặt") · **Điện thoại** (≤ 20) · **Email** (≤ 100) kèm dòng gợi ý chung "Nhập điện thoại hoặc email" (lỗi "Hãy nhập điện thoại hoặc email của người đặt" khi cả hai trống); **Đối tác\*** (ô gõ có gợi ý từ 2 ký tự, tối đa 20 dòng, điền sẵn "Khách lẻ") với hàng chỉ đọc "Nhóm nguồn khách · Email · Điện thoại" của đối tác; **Hình thức thanh toán\*** (ô chọn); **Nguồn đặt phòng** (ô chọn); **Mã đặt phòng trực tuyến** (≤ 100; lỗi trùng đánh dấu ngay ô này). *Nhóm "Thông tin thêm":* **Tên đoàn** (≤ 100); **Màu trên lịch** (ô chọn tám màu, mỗi lựa chọn có chấm màu và tên; để trống nghĩa là đen); **Ghi chú** (nhiều dòng, ≤ 2000, đếm ký tự). *Nhóm "Giá":* công tắc **Nhập giá thủ công** (mặc định tắt; khoá và tắt khi Theo giờ; chỉ đọc khi thiếu quyền kèm gợi ý "Bạn không có quyền nhập giá thủ công"); khi tắt hiện dòng "Giá theo bảng giá, chốt khi tạo đơn"; khi bật hiện **Giá nhập tay (đã gồm thuế phí)\*** (số nguyên đồng 0 đến 9,999,999,999,999) và **Lý do giá thủ công\*** (≤ 500), kèm dòng "Giá áp cho mọi đêm của mọi phòng đã chọn". Nút ở chân hộp: `Lưu` (chính), `Lưu và mở đơn`, `Đóng`; biểu tượng hợp lệ báo đủ hoặc thiếu; cả hai nút lưu khoá khi form chưa hợp lệ hoặc đang xử lý (kèm vòng xoay). Không có nút `Xoá` và "Lưu và thêm mới".

**Hình phác (M1).**
```
 M1 (xl)  Tạo đơn từ sơ đồ phòng
 [!] Phòng 305 đã có đơn trong khoảng ngày đã chọn (nguyên văn của MOD-06)           <- khi có lỗi chặn
 Phòng và thời gian
  Phòng đã chọn  [201 · Deluxe ✕] [202 · Deluxe ✕]        Loại thuê* (Theo ngày | Theo giờ)
  Nhận phòng*  [22/11/2026 14:00]   Trả phòng*  [24/11/2026 12:00]   2 đêm
  Người lớn* [2]  Trẻ em [0]  Em bé [0]   [ ] Có bữa sáng
 Người đặt và nguồn khách
  Họ tên người đặt* [____________]  Điện thoại [__________]  Email [____________]   Nhập điện thoại hoặc email
  Đối tác* [Khách lẻ v]  Nhóm nguồn khách: Khách lẻ · Email: — · Điện thoại: —
  Hình thức thanh toán* [Tiền mặt v]  Nguồn đặt phòng [ v ]  Mã đặt phòng trực tuyến [__________]
 Thông tin thêm
  Tên đoàn [__________]  Màu trên lịch [● Xanh dương v]  Ghi chú [__________________] 0/2000
 Giá
  [ ] Nhập giá thủ công      Giá theo bảng giá, chốt khi tạo đơn
                                              [Đóng] [Lưu và mở đơn] [Lưu] ✔
```

**Điểm cần dev quyết**
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-05-04-1 | Lối vào từ Lịch phòng (kéo con trỏ, hoặc bấm ô đầu rồi ô cuối, thêm phòng bằng Ctrl hoặc công tắc "Chọn nhiều phòng"); hộp M1 không phụ thuộc cách chọn ô, nên nếu dev bỏ kéo ở UI-05-01-2 thì hộp không đổi. Khung chưa có mẫu cho kéo chọn và lưới lịch (xem F-05-01) | Thêm lối vào thứ hai: menu "Tạo đơn" ở hàng phòng hoặc nút `Tạo đơn` trên thanh công cụ Lịch mở hộp với ô chọn phòng và ô chọn ngày: dùng được khi chưa có kéo chọn, nhưng thêm một đường và ngoài chữ SRS |
| UI-05-04-2 | M1 là MỘT `form-dialog` `dialog-xl` bốn nhóm (khoảng 20 ô, dưới ngưỡng 25 ô của chuẩn hộp toàn màn hình, nên có footer); không dùng `wizard` | `dialog-lg` hai cột: ít rộng hơn nhưng dài hơn và phải cuộn. Hộp `fullscreen` không footer (nút ở đầu hộp): dư chỗ, chỉ hợp khi dev muốn thêm ô sau này |
| UI-05-04-3 | Hai nút lưu `Lưu` và `Lưu và mở đơn` ở chân hộp: footer chuẩn `g-dialog-footer` có Lưu, Lưu và thêm mới, Xoá, Đóng, nên dùng nút "Lưu và thêm mới" làm chỗ cho `Lưu và mở đơn` (đổi nhãn và hành vi); chưa kiểm footer cho phép đổi nhãn và hành vi nút thứ hai | Một nút `Lưu` kèm thông báo nhanh có nút hành động "Mở đơn" sau khi tạo: đúng footer chuẩn nhưng lệch hai nút của SRS (M05-F04-ADD_AND_OPEN) |
| UI-05-04-4 | Ô Đối tác là ô gõ có gợi ý (tìm qua VW-09, từ 2 ký tự, ngừng gõ 0,5 giây, tối đa 20 dòng, hiện "mã — tên"), điền sẵn "Khách lẻ" nếu khách sạn có; hàng chỉ đọc dưới ô nêu nhóm nguồn khách, email, điện thoại | Ô chọn nạp sẵn mọi đối tác: không phù hợp khách sạn nhiều đối tác (SRS nêu tìm và trả tối đa 20 dòng). Cho sửa nhóm nguồn khách ở hộp: lệch SRS (OQ-M05-009) |
| UI-05-04-5 | Ô Màu là ô chọn tám màu, mỗi lựa chọn có chấm màu và tên. Khung chưa có ô chọn màu (`ct-field` không có kiểu màu) và chưa kiểm lựa chọn có kèm chấm màu; cần mẫu lựa chọn tuỳ biến | Tám nút tròn màu (swatch) tự dựng: dễ chọn nhưng thêm control mới. Ô chọn chỉ chữ tên màu: qua khung, nhưng người dùng không thấy màu |
| UI-05-04-6 | Cặp Nhận phòng và Trả phòng là hai ô ngày giờ cùng một hàng (không tách ngày và giờ), kèm dòng "[N] đêm" hoặc "[h] giờ [m] phút" tính tức thì | Bốn ô riêng (ngày nhận, giờ nhận, ngày trả, giờ trả): rõ nhưng chiếm chỗ, dễ tách cặp từ đến |
| UI-05-04-7 | Công tắc giá thủ công đặt ở nhóm "Giá" riêng; khoá khi Theo giờ; thiếu quyền thì chỉ đọc kèm gợi ý; khi bật hiện hai ô giá và lý do | Bỏ khỏi hộp, buộc mở hộp sửa đơn để nhập giá thủ công: gọn hơn nhưng lệch SRS (M05-F04-SET_MANUAL_PRICE ở hộp này) |
| UI-05-04-8 | Kiểm sơ bộ lại từng phòng ngay khi đổi giờ nhận, giờ trả hoặc loại thuê (VW-02 dạng theo phòng) và khoá nút lưu kèm câu lỗi dưới nhóm thời gian | Chỉ kiểm khi bấm Lưu (máy chủ trả `ERR-ROOM`): ít lời gọi nhưng lệch BR-M05-109 |
| UI-05-04-9 | Lỗi chặn của MOD-06 hiện NGUYÊN VĂN trong `g-note` tông lỗi ở đầu thân hộp, giữ mọi giá trị đã nhập; lỗi nhập gắn ô (`OnlineCode`, điện thoại, email) thì đánh dấu thêm ngay dưới ô đó | Thông báo nhanh (toast): gọn nhưng dễ mất khi câu dài (liệt kê nhiều ngày thiếu giá hoặc nhiều cặp thiếu bảng giá giờ) |
| UI-05-04-10 | Thông báo thành công "Đã tạo đơn [BookingReference]" là thông báo nhanh; sau đó Lịch nạp lại và hiện thanh đơn mới | Hộp xác nhận có nút "Mở đơn": thêm một lớp hộp, trái chữ "đóng hộp thoại, nạp lại Lịch" của Lưu |

## Còn mở
- Giao diện: dev đã duyệt theo mặc định ngày 2026-11-21 (A-81), gồm mười điểm ở bảng trên, đặc biệt UI-05-04-1 (lối vào bằng kéo chọn ô phụ thuộc UI-05-01-1 và UI-05-01-2 của Lịch phòng) và UI-05-04-5 (ô chọn màu).
- OQ-M05-008 (SRS, nguồn đặt phòng): đang dùng KHÔNG bắt buộc, theo từ điển dữ liệu (form bản cũ bắt buộc và điền sẵn giá trị đầu; CMD-01 không liệt kê).
- OQ-M05-009 (SRS, nhóm nguồn khách khi tạo đơn kéo thả): đang dùng chỉ đọc, điền theo nhóm của đối tác; đổi nhóm sau khi tạo bằng XF-21 bước 4 (có lý do và nhật ký).
- OQ-M05-021 (SRS, nhiều phòng): đang dùng số khách nhập một lần áp cho mọi phòng-đơn (`Adults` theo phòng đầu tiên), một giá thủ công cho mọi đêm của mọi phòng, `IsVisitors` luôn false, đoàn lớn dùng form theo hạng phòng của MOD-06.
- OQ-M05-038 (SRS, giờ mặc định khi thuê giờ): đang dùng ô đầu là D thì giờ hiện tại cắt giây, ô đầu sau D thì giờ chuẩn nhận phòng, giờ trả bằng giờ nhận cộng 1 giờ.
- OQ-M05-039 (SRS, bảng màu `ColorVisitors`): đang dùng đúng tám màu của BR-M05-110; Lịch vẽ mọi mã `#RRGGBB` hợp lệ do nguồn khác ghi.
- Quan hệ với MOD-06: danh sách tham số CMD-01 ở chế độ theo phòng, thông điệp và mã lỗi (`ERR-ROOM`, `ERR-LIMIT`, `THIEU_MOC_GIO`, lỗi nhập) do MOD-06 làm chủ; đã đối chiếu R-05-04-21 với R-06-02-31 của F-06-02: khớp (MOD-05 không gửi `OrdererCustomerId`, `AutoMoveToMain`, `HoldUntil`, `IsHold`, `ManualPrices`); nhật ký `Create` (R-05-04-33) khớp R-06-02-33 (đã sửa theo soát chéo, A-81).
- Vai trò bảng `chi-doc` của `Reservation`, `ReservationRoom` ở front matter là chủ ý (MOD-05 không ghi, BR-M05-014); việc INSERT do CMD-01 (MOD-06). Nếu dev muốn thể hiện F-05-04 "ghi" hai bảng này thì prompt module của MOD-05 phải chuyển hai bảng sang `doc-ghi` và trái BR-M05-014.
- Nhật ký không ghi giá trị cá nhân của người đặt (R-05-04-34) là [AI đề xuất] áp A-81 điểm 1 cho bản chép ở đơn, chờ pháp chế (Q-05).
- Tên module tạm `RoomBoard`; `/plan-modules` đổi lại nếu cần.
