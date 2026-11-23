---
part_of: MOD-06
file: 04_F06_doi-phong.md
kind: function
function: M06-F06
read_first: 00_index.md
also_read: [01_quy-tac-chung.md, 05_du-lieu.md, 07_nghiem-thu_F06.md]
---
### M06-F06 Đổi phòng

#### Mục đích
Cho lễ tân đổi phòng cho khách đang ở sang một phòng khác (cùng loại hoặc khác loại phòng: nâng hoặc hạ hạng), ghi lịch sử đổi phòng, giữ nguyên giao dịch và giá của các đêm đã qua ở phòng cũ và để giao dịch phát sinh sau mang phòng mới. Đây là đường duy nhất làm đổi `RoomId` của phòng-đơn đang Checkin (INV-06).

#### Tác nhân và tiền điều kiện
Lễ tân. Phạm vi `per_hotel`: khách sạn đã chọn, chọn rồi không đổi. Tiền điều kiện: phòng-đơn đang Checkin (luôn đã có `RoomId`); khách sạn có phòng đang trống trong khoảng còn lại (BR-M06-070); khách sạn có dòng `TimeSystem`.

#### Hành động và nút

| Mã hành động | Nút hoặc điều khiển | Mô tả | Điều kiện hiển thị hoặc khoá |
|---|---|---|---|
| M06-F06-VIEW | Khối Lịch sử đổi phòng ở khối IV của hộp thoại đơn | Xem dòng thời gian đổi phòng của phòng-đơn đang chọn: thời điểm, phòng cũ, phòng mới, lý do, người thực hiện | Luôn hiện, chỉ đọc; trống thì hiện "Chưa đổi phòng lần nào" |
| M06-F06-MOVE_ROOM | Mục "Đổi phòng" ở menu hành động của dòng phòng-đơn; hộp thoại Đổi phòng: ô Phòng mới, ô Lý do (bắt buộc), lựa chọn Giữ giá đã bán hoặc Tính lại theo loại mới (chỉ hiện khi phòng-đơn thuê ngày và phòng mới khác loại phòng, BR-M06-122), ô Khoá phòng cũ (kèm ngày mở lại dự kiến và lý do khoá), nút Xác nhận đổi | Đổi phòng cho phòng-đơn đang Checkin | Mục chỉ hiện khi phòng-đơn Checkin; nút Xác nhận đổi khoá khi chưa chọn phòng mới, chưa nhập lý do hoặc đang xử lý |
| - | Nút Huỷ trong hộp thoại Đổi phòng; nút Làm mới danh sách phòng | Đóng không đổi; chạy lại danh sách phòng trống | Luôn hiện trong hộp thoại |

#### Trường dữ liệu

| Trường | Kiểu | Bắt buộc | Giới hạn | Mặc định | Quy tắc |
|---|---|---|---|---|---|
| `ReservationRoomId` | int | có | phòng-đơn của khách sạn đã chọn, đang Checkin | dòng phòng-đơn đang chọn | BR-M06-069 |
| `NewRoomId` (ô Phòng mới) | int, tham chiếu `Room` | có | phòng trong danh sách phòng trống (cùng loại hoặc khác loại phòng), khác phòng hiện tại | trống | BR-M06-069, BR-M06-070 |
| `PriceMode` | tinyint | không | bắt buộc chọn khi phòng-đơn thuê ngày và phòng mới khác loại: 0 giữ giá đã bán (mặc định khi phòng hỏng), 1 tính lại theo loại mới từ ngày hệ thống (VW-08); cùng loại thì luôn 0; phòng-đơn thuê giờ ẩn ô và không gửi (BR-M06-208) | 0 | BR-M06-122, BR-M06-208 |
| `LockOldRoom`, `LockPlannedEndDate`, `LockReason` | bit; date; nvarchar | không | `LockPlannedEndDate` và `LockReason` bắt buộc khi `LockOldRoom` true; `LockOldRoom` true gọi CMD-05 tạo khoá loại `OutOfOrder` cho phòng cũ; ngày mở lại dự kiến tính cả ngày đó; lý do tối đa 500 ký tự | false | BR-M06-123 |
| `Reason` (ô Lý do) | nvarchar | có | tối đa 500 ký tự sau khi cắt khoảng trắng đầu và cuối; trống sau khi cắt coi như trống, thông điệp "Lý do không được để trống" | trống | BR-M06-069, BR-M06-071 |
| `ExpectedStatus`, `ExpectedRoomId` | tinyint; int | có | bằng 3 Checkin và phòng hiện tại mà giao diện đã đọc | giá trị lúc mở hộp thoại | BR-M06-071 |
| `RequestId` | chuỗi định danh | có | duy nhất theo (`HotelId`, `RequestId`) | giao diện sinh mỗi lần bấm | BR-M06-007 |
| `RoomMoveHistory.Id` | int, tự tăng | có | tự sinh | tự sinh | BR-M06-074 |
| `RoomMoveHistory.ReservationRoomId` | int | có | tham chiếu `ReservationRoom` | phòng-đơn được đổi | BR-M06-071 |
| `RoomMoveHistory.HotelId` | int | có | bằng `HotelId` của đơn; bất biến (cột mới theo GAP-27) | `HotelId` của đơn | BR-M06-002, BR-M06-071 |
| `RoomMoveHistory.FromRoomId` | int, tham chiếu `Room` | có | không được trống; bằng `RoomId` của phòng-đơn ngay trước khi đổi | `RoomId` hiện tại | BR-M06-071, BR-M06-074 |
| `RoomMoveHistory.ToRoomId` | int, tham chiếu `Room` | có | cùng hoặc khác loại phòng với `FromRoomId` | `NewRoomId` | BR-M06-069, BR-M06-071 |
| `RoomMoveHistory.MovedDate` | datetime2 | có | thời điểm đổi theo đồng hồ giờ Việt Nam UTC+7 lúc ghi | thời điểm ghi | BR-M06-071 |
| `RoomMoveHistory.MovedDateSystem` | date | có | ngày hệ thống lúc đổi (đọc VW-01 dưới khoá chia sẻ `TimeSystem`); chỉ để tra cứu, GATE-06 KHÔNG đọc cột này (D91); bất biến sau khi ghi; dòng cũ có thể trống (CR-01) | ngày hệ thống lúc ghi | BR-M06-071, BR-M06-208 |
| `RoomMoveHistory.Reason` | nvarchar | có | tối đa 500 ký tự | trống | BR-M06-069, BR-M06-071 |
| `RoomMoveHistory.FromRoomTypeId`, `ToRoomTypeId` | int, tham chiếu `RoomType` | có | loại phòng của phòng cũ và phòng mới lúc đổi; cột mới, tên cột [CẦN XÁC NHẬN: OQ-M06-021] | loại của hai phòng | BR-M06-071 |
| `RoomMoveHistory.CreatedDate`, `CreatedUser` | datetime2; int | có | bảng nhật ký chỉ có hai cột audit (AUD2); không có `UpdatedDate`, `UpdatedUser` | thời điểm và người đổi | BR-M06-074 |
| `ReservationRoom.RoomId` | int, tham chiếu `Room` | có | đổi sang phòng mới | phòng cũ | BR-M06-071 |
| `ReservationRoom.RoomTypeId` | int, tham chiếu `RoomType` | có | đổi theo loại của phòng mới khi khác loại | loại cũ | BR-M06-071 |
| `ReservationRoomPrice.RoomId` | int | có | dòng giá hiệu lực có `Date` không nhỏ hơn ngày hệ thống đổi sang phòng mới; đêm trước ngày hệ thống giữ phòng cũ | - | BR-M06-071, BR-M06-072 |

#### Quy tắc áp dụng
Quy tắc chung: BR-M06-001, BR-M06-002, BR-M06-003, BR-M06-004, BR-M06-005, BR-M06-006, BR-M06-007, BR-M06-008, BR-M06-009, BR-M06-010, BR-M06-011, BR-M06-012, BR-M06-013.

Quy tắc của chức năng khác cùng áp dụng: BR-M06-037 (khoá phòng hiệu lực), BR-M06-039 (điều kiện chọn phòng của hàm gán phòng), BR-M06-043 (GATE-01).

| Mã | Từ khoá | Quy tắc | Nguồn |
|---|---|---|---|
| BR-M06-069 | PHẢI | Chỉ đổi phòng cho phòng-đơn đang Checkin; phòng-đơn Booked dùng xếp phòng (M06-F03), phòng-đơn nhóm Cuối không đổi được. Phòng mới có thể cùng loại hoặc khác loại phòng (nâng hoặc hạ hạng, GAP-22, GAP-44); đổi sang loại khác là hành động nhạy cảm. `Reason` PHẢI có ở mọi lần đổi (tối đa 500 ký tự); thiếu thì khoá lưu và không lưu. `Reason` được cắt khoảng trắng đầu và cuối trước khi kiểm; trống sau khi cắt thì máy chủ từ chối với "Lý do không được để trống", kể cả khi gọi thẳng không qua giao diện. Người dùng chọn cách tính giá từ đêm đổi (ngày hệ thống) theo BR-M06-122. | XF-09 bước 1; GAP-22; GAP-44; mục 12 hợp đồng; `03_DoiPhong.md` mục 4 (Điều kiện chặn) |
| BR-M06-070 | PHẢI | Danh sách và kiểm tra phòng mới dùng hàm gán phòng (BR-M06-039) cho khoảng còn lại từ ngày hệ thống đến ngày trả dự kiến: phòng mới không trùng lịch, không khoá hiệu lực, không có phòng-đơn Checkin khác (INV-15), `Room.Status` true; phòng hiện tại KHÔNG nằm trong danh sách. Khi ngày trả bằng ngày hệ thống, khoảng nửa mở rỗng nhưng phòng mới vẫn PHẢI không có phòng-đơn Checkin khác và không khoá hiệu lực tại ngày hệ thống. Danh sách xếp theo trạng thái buồng phòng: Inspected, Clean, rồi còn lại (đọc VW-07); phòng mới chưa Clean hoặc Inspected thì hiện cảnh báo mềm "Phòng [mã phòng] chưa sạch (trạng thái buồng phòng: [trạng thái])" và vẫn cho đổi. Phòng không hợp lệ thì chặn; phòng vừa bị giữ đồng thời thì `ERR-ROOM`. | XF-09 bước 2; INV-15; GAP-22; `03_DoiPhong.md` mục 4 |
| BR-M06-071 | PHẢI | Đổi phòng là một giao dịch TX-02: lấy khoá chia sẻ `TimeSystem`, khoá `Room` của phòng cũ và phòng mới theo mã tăng dần, rồi khoá `ReservationRoom`; so `ExpectedStatus` 3 và `ExpectedRoomId` với dữ liệu đọc lại (lệch thì `ERR-STATE`); chạy GATE-01; ghi một dòng `RoomMoveHistory` (`FromRoomId` bằng `RoomId` hiện tại, `ToRoomId`, loại phòng cũ và loại phòng mới, `MovedDate`, `MovedDateSystem` (ngày hệ thống lúc đổi, chỉ để tra cứu: GATE-06 không đọc cột này nên Đổi phòng KHÔNG chặn Mở lại ngày, D91), `Reason`, `HotelId`, `CreatedDate`, `CreatedUser`); đặt `ReservationRoom.RoomId` bằng phòng mới và `ReservationRoom.RoomTypeId` bằng loại của phòng mới; đặt `RoomId` của các dòng giá hiệu lực có `Date` không nhỏ hơn ngày hệ thống bằng phòng mới (tính lại `Price` nếu `PriceMode` 1); KHÔNG ghi đè `StatusDateSystem` và `PrevStatusDateSystem` (giữ ngày của lần Check-in để hoàn tác Check-in cùng ngày vẫn khôi phục đúng, BR-M06-012, hợp đồng 0.4.40 T37); khi có tuỳ chọn Khoá phòng cũ thì gọi CMD-05 sau khi `RoomId` đã đổi (BR-M06-123). Chỗ bị giữ trong VW-02 tính theo loại của phòng thực tế đang ở. Một trong các bước lỗi thì không đổi gì. Chốt cuối chống hai Checkin cùng một phòng là ràng buộc duy nhất của cơ sở dữ liệu (BR-M06-164). | XF-09 bước 3; TX-02; GAP-27; GAP-06; GAP-44; hợp đồng 0.4.40 (T37); `03_DoiPhong.md` mục 4 (Logic chi tiết) |
| BR-M06-199 | PHẢI | Đổi phòng giữ nguyên phòng-đơn (hợp đồng 0.4.41: XF-09 bước 3, VW-03). Đổi phòng KHÔNG tạo `ReservationRoom` mới: mã `ReservationRoomId` giữ nguyên, chỉ đổi `RoomId` và `RoomTypeId` của chính dòng đó và ghi một dòng `RoomMoveHistory` (BR-M06-071). VW-03 công bố `RoomId` hiện tại của phòng-đơn, đổi ngay khi TX-02 commit. MOD-13 chép `RoomId` lúc gắn khiếu nại vào `Complaint.RoomId` nên khiếu nại đã ghi giữ phòng lúc ghi, không đổi theo Đổi phòng về sau; phòng cũ của phòng-đơn tra ở `RoomMoveHistory`. | XF-09 bước 3; VW-03; BR-M06-020; BR-M06-071 |
| BR-M06-072 | PHẢI | Mọi giao dịch và dòng giá của đêm trước ngày hệ thống giữ nguyên `RoomId` lúc phát sinh (phòng cũ); MOD-06 KHÔNG ghi hay sửa `Transaction`. Giao dịch phát sinh sau đổi phòng mang phòng mới vì MOD-08 chép `RoomId` hiện tại của phòng-đơn lúc ghi. Ví dụ: khách ở phòng 201 từ 1 đến 5 tháng 9, ghi minibar ngày 2 tháng 9 vào phòng 201; ngày 3 tháng 9 đổi sang phòng 205: minibar ngày 2 vẫn thuộc 201, tiền phòng đêm 3 và dịch vụ mới thuộc 205. | XF-09 bước 4; INV-07; DC-05; `03_DoiPhong.md` mục 4 (ví dụ) |
| BR-M06-073 | PHẢI | Trong TX-02, ghi EV-04 vào `EventOutbox` mang mã phòng-đơn, phòng cũ, phòng mới, loại phòng cũ và mới, thời điểm. MOD-05 nhận EV-04 đồng bộ và đặt phòng cũ về Dirty (GAP-15) trong cùng giao dịch (MOD-05 lỗi thì đổi phòng không thành công); MOD-07 làm mới khai báo lưu trú (không đồng bộ). MOD-06 KHÔNG ĐƯỢC ghi `Room.HousekeepingStatus`. | XF-09 bước 5; EV-04; GAP-15; BR-M06-011 |
| BR-M06-074 | KHÔNG ĐƯỢC | `RoomMoveHistory` chỉ ghi thêm: KHÔNG sửa, KHÔNG xoá dòng nào qua ứng dụng (INV-01). `FromRoomId` KHÔNG ĐƯỢC trống. KHÔNG có đường sửa trực tiếp `RoomId` của phòng-đơn Checkin ngoài Đổi phòng (INV-06). | INV-01; INV-06; `DB_CoSoDuLieu.md` Phần C Nguyên tắc 3; QĐ #33 |
| BR-M06-075 | PHẢI | Khối Lịch sử đổi phòng liệt kê các dòng `RoomMoveHistory` của phòng-đơn đang chọn theo thứ tự `MovedDate` tăng dần: thời điểm, phòng cũ và loại phòng cũ, phòng mới và loại phòng mới, lý do, người đổi. Chỉ đọc, không có nút sửa hay xoá. | `03_DoiPhong.md` mục 3 (danh sách là timeline) |
| BR-M06-076 | PHẢI | Trước khi ghi, hộp thoại xác nhận hiện "Đổi phòng [mã phòng cũ] sang [mã phòng mới]? Giao dịch đã ghi giữ nguyên phòng cũ; giao dịch ghi sau mang phòng mới." Từ chối thì dừng, không đổi gì. | XF-09; INV-07 |
| BR-M06-122 | PHẢI | Khi phòng mới khác loại phòng, người dùng chọn cách tính giá từ đêm đổi (ngày hệ thống): giữ giá đã bán (`PriceMode` 0, mặc định và cũng là lựa chọn mặc định khi phòng cũ hỏng) hoặc tính lại theo loại mới bằng VW-08 với nhóm nguồn khách của đơn (`PriceMode` 1; thiếu giá và không giá thủ công thì chặn, GAP-02). Đêm trước ngày hệ thống KHÔNG đổi giá. Khi tính lại, MOD-06 ghi `AuditLog` trước và sau cho `ReservationRoomPrice.Price` (INV-21) và `RoomMoveHistory` ghi loại cũ và loại mới. Đổi cùng loại phòng thì không có lựa chọn này. Phòng-đơn `RentalType` giờ không có giá từng đêm nên cũng không có lựa chọn này (BR-M06-208). | XF-09 bước 1; GAP-22; GAP-44; INV-21 |
| BR-M06-123 | PHẢI | Tuỳ chọn Khoá phòng cũ: người dùng bật `LockOldRoom`, nhập ngày mở lại dự kiến (tính cả ngày đó, GAP-34) và lý do (bắt buộc). MOD-06 gọi CMD-05 của MOD-02 (`Type` `OutOfOrder`; MOD-06 chỉ tạo loại này) trong cùng TX-02, sau khi `ReservationRoom.RoomId` đã đổi sang phòng mới nên phòng cũ không còn phòng-đơn Checkin và GATE-08 không tự chặn; CMD-05 lỗi thì đổi phòng không thành công. MOD-06 KHÔNG ghi `RoomBlock` trực tiếp. Phòng cũ vẫn do MOD-05 đặt Dirty khi nhận EV-04. | XF-09 bước 2 và 3; CMD-05; GATE-08; GAP-34; TX-02 |
| BR-M06-164 | PHẢI | Chặn lúc ghi khi đổi phòng (INV-15, GAP-46). Đổi phòng đặt `RoomId` của phòng-đơn Checkin sang phòng mới nên chạm ràng buộc duy nhất của BR-M06-163. (1) Trong TX-02, sau khi khoá `Room` phòng cũ và phòng mới theo mã tăng dần, MOD-06 kiểm lại phòng mới không có phòng-đơn Checkin khác và không giao lịch Booked (BR-M06-070); phòng vừa bị giữ thì dừng với `ERR-ROOM` (BR-M06-009), không đổi gì. (2) Bộ nhớ đệm hoặc khoá nhanh, nếu có, chỉ để từ chối sớm trước khi mở giao dịch và KHÔNG là nguồn chân lý: kết quả không phụ thuộc bộ nhớ đệm. (3) Nếu hai lệnh đổi cùng sang một phòng, vẫn cùng tới bước ghi (khoá hụt, nhiều máy chủ) thì ràng buộc duy nhất từ chối lệnh ghi sau: người ghi sau nhận `ERR-ROOM` "Phòng vừa được giữ bởi đơn khác. Chọn phòng khác.", MOD-06 hoàn lại cả giao dịch (không ghi `RoomMoveHistory`, không đổi `RoomId` hay dòng giá, không gọi CMD-05, không ghi EV-04) và người ghi trước giữ nguyên kết quả. Hai lệnh đổi chéo (phòng-đơn ở 101 sang 102 và phòng-đơn ở 102 sang 101) KHÔNG có lệnh nào thành công: mỗi phòng đích đang có phòng-đơn Checkin khác nên bị chặn ở (1) hoặc bởi ràng buộc duy nhất; muốn hoán đổi hai phòng-đơn Checkin thì đổi một phòng-đơn sang phòng trống thứ ba trước. | INV-15; GAP-46; TX-02; XF-09 bước 2; hợp đồng 0.4.41 (U35: XF-09 bước 2 và INV-15, hoán đổi chéo hai phòng-đơn Checkin phải qua phòng trống thứ ba) |
| BR-M06-208 | PHẢI | Đổi phòng của phòng-đơn `RentalType` giờ sang phòng khác loại phòng (D91, R9-06-19). Phòng-đơn thuê giờ không có dòng `ReservationRoomPrice` nên hộp thoại ẩn lựa chọn Giữ giá đã bán hoặc Tính lại (`PriceMode`) và lệnh không mang `PriceMode`. Tiền giờ tính ở Check-out bằng VW-08 theo `RoomTypeId` hiện tại của phòng-đơn, tức loại của phòng mới sau khi đổi (BR-M06-071), `Minutes` kể từ `ActualCheckInTime` đến giờ rời thực và nhóm nguồn khách của đơn; không có phần giá "giữ theo loại cũ"; tiền `EAL_IN` đã ghi trước lúc đổi giữ nguyên vì MOD-06 không đụng giao dịch. Trước khi ghi, khi phòng mới khác loại phòng, MOD-06 tra thử VW-08 giá giờ (`RentalType` Hour, `EalType` trống) cho cặp (loại phòng mới, nhóm nguồn khách của đơn) với ngày hệ thống và `Minutes` bằng `MinutesBlock` của khách sạn (đọc VW-07) cộng 1, cùng cách với BR-M06-063; nhận `THIEU_MOC_GIO` thì CHẶN, không đổi gì, với "Chưa có bảng giá giờ cho [tên loại phòng mới], [tên nhóm nguồn khách]. Thêm bảng giá giờ ở Bảng giá rồi đổi phòng lại." Đổi cùng loại phòng thì không tra thử. Kiểm chỉ xem có bảng giá, không chốt giá và không ghi gì. | XF-09 bước 1 và 3; VW-08; GATE-01; BR-M06-063; BR-M06-188; R9-06-19 |

#### Luồng
Áp dụng LF-M06-01 ở bước 6 của luồng dưới đây. Luồng đổi phòng (XF-09):

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Người dùng | Ở dòng phòng-đơn Checkin bấm "Đổi phòng" | Hệ thống nạp lại phòng-đơn mới nhất; không còn Checkin thì báo `ERR-STATE` |
| 2 | Hệ thống | Tìm phòng trống (cùng loại hoặc khác loại) cho khoảng còn lại (BR-M06-070) | Hiện danh sách xếp theo Inspected, Clean, rồi còn lại; rỗng thì hiện "Không còn phòng trống cho khoảng còn lại" |
| 3 | Người dùng | Chọn Phòng mới, nhập Lý do, chọn cách tính giá khi thuê ngày và khác loại (BR-M06-122; thuê giờ không có lựa chọn này, BR-M06-208), tuỳ chọn Khoá phòng cũ (BR-M06-123), bấm Xác nhận đổi | Hộp thoại xác nhận của BR-M06-076; từ chối: dừng |
| 4 | Giao diện | Sinh `RequestId`, gửi lệnh kèm `ExpectedStatus` 3 và `ExpectedRoomId` | Lệnh mang `HotelId`, người thực hiện |
| 5 | MOD-06 | Mở TX-02; lấy khoá chia sẻ `TimeSystem`, khoá `Room` của phòng cũ và phòng mới theo mã tăng dần, khoá `ReservationRoom` | Lệch `ExpectedStatus` hoặc `ExpectedRoomId`: `ERR-STATE`; phòng vừa bị giữ: `ERR-ROOM` |
| 6 | MOD-06 | Chạy GATE-01 theo LF-M06-01 với INV-15; phòng-đơn thuê giờ đổi sang loại khác thì tra thử bảng giá giờ của loại mới (BR-M06-208) | Có vướng Chặn: dừng, không đổi gì; thiếu bảng giá giờ: "Chưa có bảng giá giờ cho [tên loại phòng mới], [tên nhóm nguồn khách]. Thêm bảng giá giờ ở Bảng giá rồi đổi phòng lại." |
| 7 | MOD-06 | Ghi `RoomMoveHistory` kèm loại cũ và mới; đổi `RoomId` và `RoomTypeId` của phòng-đơn, `RoomId` của dòng giá từ ngày hệ thống trở đi (tính lại giá nếu `PriceMode` 1); ghi `MovedDateSystem` của dòng `RoomMoveHistory` (không đổi `StatusDateSystem` và `PrevStatusDateSystem`); gọi CMD-05 nếu có Khoá phòng cũ | Cùng một giao dịch; lỗi một bước thì không đổi gì |
| 8 | MOD-06 | Ghi EV-04 vào `EventOutbox`; commit | MOD-05 đặt phòng cũ Dirty đồng bộ trong TX-02 (lỗi thì không đổi); MOD-07 làm mới; core ghi nhật ký |

#### Hậu điều kiện
Sau khi đổi thành công: `ReservationRoom.RoomId` là phòng mới; có thêm một dòng `RoomMoveHistory` ghi loại phòng cũ và mới; `RoomTypeId` của phòng-đơn theo phòng mới; dòng giá từ ngày hệ thống trở đi mang phòng mới, đêm trước đó giữ phòng cũ; giao dịch đã ghi không đổi; phòng-đơn vẫn Checkin; EV-04 nằm trong `EventOutbox`. Đổi lỗi thì không đổi gì.

#### Nghiệm thu
AC-M06-001, AC-M06-002, AC-M06-003, AC-M06-004, AC-M06-005, AC-M06-006, AC-M06-007, AC-M06-008, AC-M06-009, AC-M06-010, AC-M06-011, AC-M06-012, AC-M06-013, AC-M06-014, AC-M06-083, AC-M06-084, AC-M06-085, AC-M06-086, AC-M06-087, AC-M06-088, AC-M06-089, AC-M06-090, AC-M06-091, AC-M06-177, AC-M06-178, AC-M06-179, AC-M06-180, AC-M06-274, AC-M06-353, AC-M06-381, AC-M06-382, AC-M06-421.

#### Nguồn
`05_DatPhongLuuTru/03_DoiPhong.md` mục 1 đến 6 (BP-12 Đổi phòng, Validate, Quy tắc Sửa/Xoá) và hai điểm lệch đã chốt ở GAP-07; `UX_PhanTichManHinh.md` mục 4 (khung màn hình đề xuất); `DB_CoSoDuLieu.md` Phần B.4 (`RoomMoveHistory`) và Phần C Nguyên tắc 3; `M9_QuyTacValidate.md` §5 dòng 9; QĐ #24 và #33; XF-09; TX-02; EV-04; INV-06; INV-07; INV-15; GAP-15; GAP-22; GAP-46.

