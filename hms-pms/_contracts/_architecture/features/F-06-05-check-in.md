---
id: F-06-05
name: Check-in
module: ReservationStay
module_no: 6
actor: LE_TAN — Lễ tân
trang_thai: chot
ma: chua-sinh
sources: [16_NEW_BusinessFlow §2.1 §2.15 §3, doc/modules/MOD-06_dat-phong-luu-tru/04_F05_check-in.md, doc/modules/MOD-06_dat-phong-luu-tru/01_quy-tac-chung.md, doc/modules/MOD-06_dat-phong-luu-tru/05_du-lieu.md, A-09, A-10, A-18, A-19, A-55, A-59, A-62, A-67, Q-62, Q-63, Q-64, OQ-M06-056, BR-M06-012, BR-M06-018, BR-M06-019, BR-M06-061, BR-M06-062, BR-M06-063, BR-M06-064, BR-M06-065, BR-M06-066, BR-M06-067, BR-M06-068, BR-M06-163, BR-M06-181, BR-M06-187, BR-M06-188, BR-M06-193, BR-M06-196, BR-M06-230, BR-M06-231, BR-M06-232, BR-M06-234, DC-01, DC-08, DC-18, GATE-02, INV-11, INV-15, INV-27, TX-03, XF-04, EV-03, CMD-09, D88, D89, D91, D92, D93]
tables:
  - sql-table/ReservationRoom.sql | doc-ghi
  - sql-table/ReservationRoomPrice.sql | doc-ghi
  - sql-table/Reservation.sql | doc-ghi
  - sql-table/ReservationRoomCustomer.sql | doc-ghi
  - sql-table/Customer.sql | chi-doc
  - sql-table/CustomerChannelConsent.sql | chi-doc
  - sql-table/GuestClass.sql | chi-doc
  - sql-table/Room.sql | chi-doc
  - sql-table/RoomType.sql | chi-doc
  - sql-table/RoomBlock.sql | chi-doc
  - sql-table/PartnerGroup.sql | chi-doc
  - sql-table/Hotel.sql | chi-doc
  - sql-table/HotelServiceBinding.sql | chi-doc
  - sql-table/TicketPriceForDay.sql | chi-doc
  - sql-table/TicketPriceForHour.sql | chi-doc
  - sql-table/TicketPriceForHourItem.sql | chi-doc
  - sql-table/TicketPriceHourSetting.sql | chi-doc
  - sql-table/Transaction.sql | chi-doc
  - sql-table/TimeSystem.sql | chi-doc
  - sql-table/CommandRequest.sql | doc-ghi
enums: [EReservationRoomStatus, ERentalType, EHousekeepingStatus, EBindingCode, EIdentificationType, EConsentSource, ENotificationChannel, EProcessLogAction]
open: []
---

# F-06-05 — Check-in

## Mục tiêu
Cho Lễ tân nhận khách vào MỘT phòng-đơn: chuyển phòng-đơn từ `RR.Booked` sang `RR.Checkin` sau khi kiểm phòng, ngày, đơn tạm giữ, dịch vụ tiền phòng, giá và giấy tờ của khách trong phòng (D88, D92, D93), để phòng bắt đầu ghi tiền và hiện đang ở. Phòng-đơn đầu tiên Check-in đưa đơn sang Checkin (trạng thái đơn là hàm của các phòng-đơn, INV-11).

Chức năng là chức năng của một key ở luồng 1 (tệp luồng `16_NEW_BusinessFlow.md` mục 2.1 và §3), tác nhân Lễ tân (`LE_TAN`):

| Key | Tên | Hành động nhật ký | Trạng thái (từ → sang) | Quyền ở tệp luồng |
|---|---|---|---|---|
| **K05** | Check-in | `CheckIn` | `RR.Booked` → `RR.Checkin` | `Reservation/CheckIn` |

K05 đứng sau K04 Xếp phòng (F-06-03, phải có `RoomId`) và là cửa vào của K06 Đổi phòng (F-06-06), K07 Check-out (F-06-07) và K10 Hoàn tác Check-in (F-06-10, về `RR.Booked`). Check-in bị chặn khi đơn đang tạm giữ (`IsHold`) tới khi Xác nhận đặt phòng ở F-06-04 (cờ, không phải key, A-18); bị chặn khi thiếu khách hoặc giấy tờ khách, quản lý ở F-06-09 (thao tác con, không phải key). Mọi đường vào Check-in (menu dòng phòng-đơn, sơ đồ phòng của MOD-05, dòng lô F-06-11) gọi cùng một lệnh.

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO và có vai trò gán đủ quyền (quyền theo `Controller/Action` ở SSO, A-09; luồng phẳng D12).
- Phòng-đơn đang `RR.Booked` (nhóm Giữ chỗ); khách sạn đang mở là khách sạn của phòng-đơn (A-10).
- Khách sạn có dòng `TimeSystem` (ngày hệ thống đọc qua VW-01, DC-01); chưa có thì mọi lệnh ghi bị khoá "Khách sạn chưa có ngày hệ thống" (BR-M06-006).
- Các điều kiện về phòng, ngày, đơn tạm giữ, gán dịch vụ tiền phòng, giá và giấy tờ khách được kiểm khi bấm (R-06-05-4 đến R-06-05-12), không phải tiền điều kiện cố định.
- MOD-08 đã đăng ký kiểm tra vào GATE-02 (kiểm Chặn thiếu gán `ROOM_DAY` hoặc `ROOM_HOUR`; Cảnh báo đến sớm chưa có `EAL_IN`); khi chưa có bên đăng ký thì GATE-02 không có kiểm sẵn của họ (hợp đồng, bảng GATE).

## Luồng chính
**Check-in một phòng-đơn — key K05 `CheckIn` (`RR.Booked` → `RR.Checkin`)** (M06-F05-CHECKIN)
1. Người dùng bấm "Khách đã CheckIn" ở menu hành động của dòng phòng-đơn Booked (bảng Danh sách phòng của hộp thoại đơn, F-06-01): hệ thống nạp lại phòng-đơn mới nhất.
2. Máy chủ chạy các kiểm tra Chặn theo thứ tự (R-06-05-4), dừng ở lỗi đầu tiên và không đổi gì: có `RoomId`; phòng dùng được; đơn không tạm giữ; đã gán dịch vụ tiền phòng; ngày nhận là ngày hệ thống; phòng chưa có phòng-đơn Checkin khác; rồi kiểm giấy tờ khách trong phòng (R-06-05-10). Lỗi hiện thông điệp nguyên văn; lỗi giấy tờ hoặc chưa có khách kèm nút Mở khách trong phòng (F-06-09).
3. Qua hết kiểm Chặn: hiện hộp xác nhận Check-in có banner khách hạng cao (nếu có), các cảnh báo mềm (nếu có), danh sách khách trong phòng kèm ô tick đồng ý nhận thông báo cho khách chưa có đồng ý. Có cảnh báo thì hộp hỏi "Vẫn Check-in?".
4. Người dùng bấm Tiếp tục Check-in (hoặc Huỷ: dừng, không đổi gì): giao diện sinh `RequestId` mới cho ý định này (giữ khi bấm lại hoặc tải lại, DC-08), gửi lệnh kèm `ExpectedStatus` 1, `ExpectedRoomId`, `ExpectedDate` và `AcknowledgedWarnings`.
5. Máy chủ tra `RequestId` (đã Thành công thì trả kết quả cũ), mở giao dịch TX-03: khoá chia sẻ `TimeSystem`, khoá chia sẻ `Room`, khoá `Reservation` độc quyền rồi đọc lại tập phòng-đơn của đơn, khoá `ReservationRoom`; so `ExpectedStatus`, `ExpectedRoomId`, `ExpectedDate` (lệch trạng thái hoặc phòng thì `ERR-STATE`, lệch ngày thì `ERR-DAY`, không đổi gì).
6. Dưới khoá kiểm lại phòng dùng được, phòng chưa có người ở và còn ít nhất một khách trong phòng; kiểm đủ giá các đêm còn lại và ghi dòng giá đêm thiếu, hoặc kiểm có bảng giá giờ (R-06-05-16); thiếu giá thì chặn, chưa đổi gì.
7. Hợp lệ: chuyển `ReservationRoom.Status` sang `Checkin`, ghi `ActualCheckInTime` (giờ máy chủ UTC+7), `StatusDateSystem`, `PrevStatusDateSystem`, `StatusChangedAt`, `UpdatedDate`, `UpdatedUser`; đặt `RoomId` và `Status` 3 cho các dòng giá hiệu lực từ ngày hệ thống; đặt `CheckInTime` của khách gán lúc Booked bằng `ActualCheckInTime`; tính lại `Reservation.Status`; ghi EV-03 vào hàng đợi sự kiện; lõi ghi nhật ký `CheckIn`; commit.
8. Khách được tick ô đồng ý: SAU khi giao dịch commit, hệ thống gọi CMD-09 hai lần (kênh Email rồi kênh SMS) với nguồn `CHECK_IN` (R-06-05-24). Hiện toast thành công; đóng hộp và nạp lại bảng Danh sách phòng.

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-06-05-1 | Chức năng thuộc key K05 `CheckIn` (`RR.Booked` → `RR.Checkin`, quyền `Reservation/CheckIn`): mỗi lần Check-in thành công ghi nhật ký với đúng hành động `CheckIn` và tính lại `Reservation.Status` (phòng-đơn Checkin đầu tiên đưa đơn sang Checkin; có Booked và có Checkout thì đơn Checkin; chỉ Booked thì giữ Booked). Check-in KHÔNG phải thao tác hàng loạt (lô F-06-11 chạy lại K05 từng dòng, mỗi dòng một giao dịch, không có key riêng). | 16_NEW_BusinessFlow §3, A-18, BR-M06-004, BR-M06-064, INV-11 |
| R-06-05-2 | Mọi thao tác chỉ xử lý khách sạn đang mở: `HotelId` của lệnh khớp `HotelId` của phòng-đơn, máy chủ từ chối khi sai, kể cả gọi thẳng API. Hồ sơ khách đọc qua VW-09 kèm `HotelId` của đơn (D75). | BR-M06-001, A-10, D75 |
| R-06-05-3 | Check-in chỉ làm được khi phòng-đơn đang `RR.Booked`; nút "Khách đã CheckIn" chỉ hiện trên phòng-đơn Booked và khoá khi đang xử lý. Phòng-đơn nhóm Cuối và Checkin không Check-in được (`ERR-STATE`). | BR-M06-064, BR-M06-003 |
| R-06-05-4 | Thứ tự kiểm Chặn của Check-in (GATE-02, XF-04), dừng ở lỗi đầu tiên và KHÔNG đổi gì: (1) `RoomId` có giá trị; (2) phòng dùng được; (2A) đơn không tạm giữ (R-06-05-8); (2B) khách sạn đã gán dịch vụ tiền phòng (R-06-05-9); (3) `CheckInTime` cùng ngày hệ thống; (4) không có phòng-đơn Checkin khác của phòng này; rồi kiểm giấy tờ khách (R-06-05-10); rồi cảnh báo mềm (R-06-05-13). Phòng-đơn vướng nhiều lỗi cùng lúc thì hiện lỗi đầu tiên theo thứ tự này. Hộp xác nhận không bao giờ hiện trước khi mọi kiểm Chặn đạt. | BR-M06-061, XF-04, GATE-02 |
| R-06-05-5 | Kiểm (1) và (2): thiếu `RoomId` thì "Bạn chưa chọn phòng cho đơn". Phòng dùng được là: không bị khoá hiệu lực tại ngày hệ thống (đọc ba cột hiệu lực của `RoomBlock` qua VW-07); `Room.Status` true; `Room.RoomTypeId` bằng `ReservationRoom.RoomTypeId`. Sai thì "Phòng đang [lý do] không thể nhận khách" (`[lý do]` là `Reason` của khoá), "Phòng đã ngừng sử dụng" hoặc "Phòng đã đổi loại, hãy xếp lại phòng hoặc đổi loại phòng". | BR-M06-061, GAP-22, GAP-34 |
| R-06-05-6 | Kiểm (3) và (4): `CheckInTime` không cùng ngày với ngày hệ thống (DC-01) thì "Ngày checkIn phải bằng ngày hệ thống"; khách đến sớm hoặc muộn thì sửa ngày nhận bằng F-06-04 trước. Phòng đã có phòng-đơn khác đang Checkin thì "Phòng đang có khách (đơn [BookingReference])" với `[BookingReference]` của đơn đang giữ phòng; đổi phòng bằng F-06-06 hoặc xếp lại phòng bằng F-06-03. | BR-M06-061, BR-M06-048, INV-15 |
| R-06-05-7 | Khoá phòng đọc qua VW-07 theo khoảng nửa mở [`EffectiveFrom`, `EffectiveTo`) và MOD-06 không tự suy: khoá chưa bắt đầu (`EffectiveFrom` lớn hơn ngày hệ thống) KHÔNG chặn Check-in hôm nay (phòng không bị khoá tại ngày hệ thống); khoá có hiệu lực rỗng không chặn; khoá quá hạn dự kiến (`IsOverdue` true) vẫn hiệu lực nên vẫn chặn tới khi đóng. | BR-M06-196, BR-M06-037, GAP-34 |
| R-06-05-8 | Đơn tạm giữ (`Reservation.IsHold` true) CHẶN Check-in "Đơn đang tạm giữ, hãy xác nhận đặt phòng trước khi Check-in", theo thứ tự sau (1) và (2), cho mọi đường vào; `IsHold` đọc lại dưới khoá `Reservation` trong TX-03. Trong lô, dòng bị chặn là Lỗi mã `DON_TAM_GIU`, Thử lại được sau khi Xác nhận đặt phòng (F-06-04). | BR-M06-230, D93, GATE-02 |
| R-06-05-9 | Khách sạn chưa gán dịch vụ tiền phòng CHẶN Check-in: MOD-08 đăng ký kiểm vào GATE-02 — phòng-đơn `RentalType` ngày mà chưa gán `ROOM_DAY` ở `HotelServiceBinding`, hoặc `RentalType` giờ mà chưa gán `ROOM_HOUR` (đọc VW-07) thì hiện nguyên văn "Khách sạn chưa cấu hình dịch vụ Tiền phòng theo ngày" (thuê giờ: "…theo giờ") kèm lối mở màn gán dịch vụ của khách sạn (F-02-12; điều hướng giao diện, MOD-06 không ghi). Chỉ chặn Check-in, KHÔNG chặn tạo đơn, xếp phòng, sửa đơn. Trong lô: Lỗi mã `THIEU_GAN_TIEN_PHONG`, Thử lại được sau khi gán. NA-06, NA-24 của Đóng ngày (F-11-02) giữ làm lưới an toàn. | BR-M06-231, D92, GATE-02, CF-01 |
| R-06-05-10 | Kiểm giấy tờ khách trong phòng (D88) chạy ngay sau bốn kiểm Chặn của R-06-05-4 và TRƯỚC cảnh báo mềm, cho mọi đường vào kể cả lô và gọi thẳng API. Khách trong phòng là dòng `ReservationRoomCustomer` chưa có `CheckOutTime` (đọc VW-21), hồ sơ khách đọc VW-09. Đạt khi: (1) phòng-đơn có ít nhất một khách; (2) mọi khách ở trạng thái Đủ hoặc Không có giấy tờ (đã tick, F-06-09). Không đạt thì CHẶN, KHÔNG ghi `ActualCheckInTime`, EV-03, dòng giá hay trạng thái. Chưa có khách: "Phòng-đơn chưa có khách trong phòng. Hãy thêm ít nhất một khách trước khi Check-in." Thiếu giấy tờ: "Khách thiếu giấy tờ: [họ tên] ([lý do]); … Hãy bổ sung giấy tờ của khách hoặc tick Không có giấy tờ rồi Check-in lại." với `[lý do]` là "thiếu số giấy tờ", "thiếu loại giấy tờ" hoặc "thiếu số và loại giấy tờ"; liệt kê tối đa 10 khách theo `Id` dòng khách, quá 10 thì thêm "và [n] khách khác". Thông báo kèm nút Mở khách trong phòng mở thẳng F-06-09. Trong lô: Lỗi mã `THIEU_GIAY_TO`. | BR-M06-181, BR-M06-187, D88, GATE-02 |
| R-06-05-11 | Kiểm giấy tờ chạy HAI phần: phần giấy tờ (ý 2) chạy một lần trước TX-03 và KHÔNG chạy lại dưới khoá (hồ sơ khách do MOD-03 làm chủ, TX-03 không khoá `Customer`; Check-in không ghi giấy tờ nên khách bị đổi giấy tờ giữa hai bước không làm hỏng dữ liệu); phần có khách (ý 1) chạy lại dưới khoá `ReservationRoom` trong TX-03: đếm lại số dòng khách chưa có `CheckOutTime`, bằng 0 thì từ chối đúng thông điệp "Phòng-đơn chưa có khách…", không ghi gì. Gỡ khách (F-06-09, TX-10) cũng giữ khoá `ReservationRoom` độc quyền nên Check-in và gỡ khách xếp thành một thứ tự duy nhất: phòng-đơn không bao giờ sang Checkin khi đã hết khách. | BR-M06-181, D91, OQ-M06-046 (đã đóng) |
| R-06-05-12 | Thông điệp chặn Check-in, thông báo lỗi và nhật ký của chức năng KHÔNG chứa số giấy tờ (chỉ họ tên và lý do thiếu); số giấy tờ chỉ hiện ở khối Danh sách khách hàng của F-06-01 cho người core cho vào (D90). MOD-06 KHÔNG lưu bản sao số giấy tờ ở bảng của mình. | BR-M06-018, BR-M06-181, D90 |
| R-06-05-13 | Cảnh báo mềm, KHÔNG chặn, gộp MỘT hộp "Vẫn Check-in?": (a) `Room.HousekeepingStatus` là Dirty (0), Cleaning (1) hoặc DoNotDisturb (4) đọc qua VW-07 — "Phòng [mã phòng] chưa sạch (trạng thái buồng phòng: [trạng thái])"; (b) khách đến sớm so với `StdCheckInTime` mà chưa có phụ phí `EAL_IN` hiệu lực — MOD-08 đăng ký kiểm vào GATE-02 mức Cảnh báo, MOD-06 hiện nguyên văn; (c) số khách đã gán (dòng khách chưa có `CheckOutTime`, VW-21) nhỏ hơn `Adults` cộng `Childrens` — "Phòng [mã phòng] có [n] khách đã gán, ít hơn số khách đặt ([Adults] người lớn, [Childrens] trẻ em)", `Babies` không tính; (d) ngày đồng hồ UTC+7 trừ ngày hệ thống từ 2 ngày trở lên — dải "Ngày hệ thống [ngày] trễ [n] ngày so với ngày đồng hồ [ngày]. Hãy Đóng ngày; Check-in vẫn ghi theo ngày hệ thống" (trễ 1 ngày không hiện). Người dùng xác nhận thì tiếp tục (`AcknowledgedWarnings` true), từ chối thì dừng, không đổi gì. Trong lô, cảnh báo của mọi dòng gộp một hộp cho cả lô. | BR-M06-062, BR-M06-232, XF-04 bước 5, GATE-02, DC-01 |
| R-06-05-14 | Phòng-đơn chưa có khách trong phòng KHÔNG còn là cảnh báo mềm mà là điều kiện CHẶN của R-06-05-10; hộp cảnh báo chỉ hiện sau khi điều kiện đó đạt. Cảnh báo (c) của R-06-05-13 chỉ nhắc nhập đủ khách (số khách của báo cáo lấy từ danh sách khách đã gán). | BR-M06-062, BR-M06-181, BR-M06-232 |
| R-06-05-15 | Khi bấm Check-in, hiện banner nổi bật nếu người đặt có liên kết hồ sơ (`OrdererCustomerId`) hoặc một khách trong phòng-đơn có hạng khách cao (`GuestClass.IsHighlighted` true, đọc VW-09 và VW-10); banner nêu họ tên, tên hạng và phòng-đơn; KHÔNG chặn Check-in, KHÔNG ảnh hưởng giá hay giao dịch (hạng khách chỉ là nhãn CRM). Banner đứng trước hộp xác nhận. | BR-M06-019, BR-M06-066, QĐ #5 |
| R-06-05-16 | Kiểm giá trong TX-03, trước khi đổi trạng thái: với `RentalType` ngày, mỗi đêm từ ngày hệ thống tới trước ngày trả mà phòng-đơn chưa có dòng giá hiệu lực thì tra VW-08 (hoặc dùng giá thủ công nếu `IsDefaultPrice` false) rồi ghi dòng `ReservationRoomPrice`; thiếu giá và không giá thủ công thì CHẶN "Chưa có giá của loại phòng [tên loại], nhóm nguồn khách [tên nhóm], đêm [ngày]. Cập nhật bảng giá hoặc nhập giá thủ công." (liệt kê mọi đêm thiếu), chưa đổi gì. Với `RentalType` giờ không có đêm để đồng bộ nhưng PHẢI có bảng giá giờ: tra thử VW-08 giá giờ cho cặp (loại phòng, nhóm nguồn khách của đơn) với ngày hệ thống và `Minutes` bằng `Hotel.MinutesBlock` cộng 1; nhận `THIEU_MOC_GIO` thì CHẶN "Chưa có bảng giá giờ cho [tên loại phòng], [tên nhóm nguồn khách]. Thêm bảng giá giờ ở Bảng giá rồi Check-in lại." Chỉ xem có bảng giá, không chốt giá, không ghi gì; trong lô: Lỗi `THIEU_MOC_GIO`. | BR-M06-063, BR-M06-188, BR-M06-026, GAP-02, GATE-02, F-04-01, F-04-02 |
| R-06-05-17 | Check-in là MỘT giao dịch TX-03 theo LF-M06-02: khoá chia sẻ `TimeSystem` trước tiên, khoá chia sẻ `Room` (chặn khoá phòng và ngừng sử dụng phòng của MOD-02 chen vào), khoá `Reservation` độc quyền rồi đọc lại tập phòng-đơn của đơn, khoá `ReservationRoom`; so sánh-rồi-ghi: phòng-đơn PHẢI đang Booked (`ExpectedStatus` 1) và phòng PHẢI là `ExpectedRoomId` (lệch thì `ERR-STATE`); ngày hệ thống PHẢI bằng `ExpectedDate` (bắt buộc với dòng lô; lệch thì `ERR-DAY` và lô dừng). Kiểm lại dưới khoá: phòng dùng được, phòng chưa có phòng-đơn Checkin khác, còn ít nhất một khách. Chỉ đổi đúng MỘT phòng-đơn mỗi giao dịch (INV-27). | BR-M06-064, BR-M06-008, LF-M06-02, TX-03, INV-27 |
| R-06-05-18 | Hợp lệ thì trong cùng giao dịch: `ReservationRoom.Status` đổi 1 → 3 (Checkin); ghi `ActualCheckInTime`, `StatusDateSystem` (ngày hệ thống), `PrevStatusDateSystem` (giá trị cũ của `StatusDateSystem`, để hoàn tác khôi phục), `StatusChangedAt` (giờ máy chủ UTC+7), `UpdatedDate`, `UpdatedUser`; đặt `RoomId` và `Status` 3 cho các dòng `ReservationRoomPrice` hiệu lực có `Date` không nhỏ hơn ngày hệ thống; tính lại `Reservation.Status` (BR-M06-004). Lỗi một bước thì không đổi gì. `StatusChangedAt` sau hoàn tác Check-out hoặc Huỷ chờ OQ-M06-079 (F-06-14, F-06-15). | BR-M06-064, BR-M06-012, BR-M06-234, BR-M06-004, OQ-M06-079 |
| R-06-05-19 | `ActualCheckInTime` là giờ MÁY CHỦ theo đồng hồ UTC+7 lúc Check-in (GAP-36), không phải giờ người dùng nhập (sửa chỉ qua F-06-04, hành động nhạy cảm); khách đã gán lúc Booked nhận `ReservationRoomCustomer.CheckInTime` bằng `ActualCheckInTime`, khách gán sau Check-in giữ `CheckInTime` riêng (F-06-09). | BR-M06-068, GAP-36 |
| R-06-05-20 | Check-in KHÔNG đổi `CheckInTime` và `CheckOutTime` (ngày giờ dự kiến) của phòng-đơn, KHÔNG ghi giao dịch tiền, KHÔNG kiểm hay thu số dư (số dư chỉ kiểm khi Check-out, F-06-07; số dư bill ở F-08-09), KHÔNG đổi `Room.HousekeepingStatus`, KHÔNG ghi `Customer`, `Transaction`, `Room`. Phòng bắt đầu ghi tiền được sau Check-in (F-08-06). | BR-M06-068, BR-M06-011 |
| R-06-05-21 | Chặn lúc ghi hai phòng-đơn Checkin cùng một phòng (INV-15), không chờ tới Đóng ngày, theo ba lớp: (1) khoá và kiểm trong TX-03 (kiểm (4) của R-06-05-4 chạy lại dưới khoá `Room` và `Reservation`); (2) bộ nhớ đệm hoặc khoá nhanh, nếu dùng, chỉ để từ chối sớm và KHÔNG là nguồn chân lý (D27), nên bộ nhớ đệm trống, cũ hoặc sai không làm Check-in ghi sai; (3) chốt cuối là ràng buộc duy nhất `UX_ReservationRoom_RoomId_Checkin` (duy nhất theo `RoomId` cho dòng `Status` Checkin). Hai người Check-in cùng một phòng cho hai đơn khác nhau (hai phiên giữ khoá chia sẻ `Room` nên không loại trừ nhau) thì cơ sở dữ liệu từ chối người ghi sau; MOD-06 hoàn lại cả giao dịch (không đổi `Status`, không ghi `ActualCheckInTime`, không ghi EV-03, không đổi dòng giá) và trả `ERR-ROOM` "Phòng đang có khách (đơn [BookingReference])" (`BookingReference` đọc lại ngoài giao dịch đã hoàn; đọc không ra thì "Phòng đang có khách"); người ghi trước KHÔNG bị ảnh hưởng. Kiểm lại lúc Đóng ngày bằng NA-25. | BR-M06-163, INV-15, GAP-46, D27, A-62 |
| R-06-05-22 | Hai phiên cùng Check-in MỘT phòng-đơn cho đúng một kết quả hợp lệ (phiên sau `ERR-STATE` hoặc `ERR-DUP`); hai phiên Check-in hai phòng-đơn khác nhau của MỘT đơn đều thành công và đơn tính đúng trạng thái. | BR-M06-064, M15 test 1 và 2 |
| R-06-05-23 | Trong cùng giao dịch TX-03 ghi EV-03 vào hàng đợi sự kiện: mã phòng-đơn, `RoomId`, danh sách khách trong phòng (mỗi khách kèm cờ `ConsentGivenAtCheckIn`: true khi khách được tick ô đồng ý ở hộp Check-in này; false khi không tick, khi khách đã đồng ý cả hai kênh nên ô không hiện, và ở mọi dòng của lô), ngày hệ thống, `ActualCheckInTime`, `BatchId` (trống nếu thao tác đơn lẻ). Giao dịch lỗi thì không có sự kiện; bên nhận chỉ xử lý sau khi commit (DC-18). MOD-14 gửi thông báo chào mừng (coi khách mang cờ true là đã đồng ý cả hai kênh, chỉ cho chính EV-03 đó); MOD-07 làm mới danh sách khai báo lưu trú; MOD-05 đọc VW-02, VW-03 (không nhận EV-03). Phát qua outbox của lõi [chờ A-55]. | BR-M06-065, EV-03, DC-18, D91, A-55 |
| R-06-05-24 | Ô tick "Khách đồng ý nhận thông báo qua Email, SMS": hộp xác nhận Check-in ĐƠN LẺ hiện cho mỗi khách trong phòng chưa có đồng ý ở ít nhất một trong hai kênh (đọc VW-09), mặc định KHÔNG tick, không bắt buộc, không chặn và KHÔNG đổi `AcknowledgedWarnings`; khách đã đồng ý cả hai kênh thì không hiện ô; khách mới đồng ý một kênh vẫn hiện ô và kênh đã bật giữ nguyên giá trị (CMD-09 không đổi giá trị đã bật). Khách được tick: cờ `ConsentGivenAtCheckIn` true vào EV-03 trong TX-03, rồi SAU khi commit MOD-06 gọi CMD-09 hai lần (Email rồi SMS, mỗi khách một cặp lệnh) với `IsAllowed` true và `ConsentSource` `CHECK_IN`; ghi do F-03-04 làm chủ. Lỗi CMD-09 (khách ẩn danh hoá hoặc đã gộp: `ERR-STATE`; lệnh Email lỗi thì không gọi lệnh SMS) KHÔNG hoàn tác Check-in: hiện "Đã Check-in; chưa ghi được đồng ý nhận thông báo của [họ tên], hãy bật lại ở màn khách". Check-in theo lô KHÔNG có ô tick và không gọi CMD-09. Điều kiện hiện ô khi khách đã có một kênh: OQ-M06-056. | BR-M06-193, CMD-09, TX-25, D89, D91, OQ-M06-056 |
| R-06-05-25 | Mọi đường vào Check-in (menu dòng phòng-đơn, sơ đồ phòng của MOD-05 — F-05-01, F-05-02 —, dòng lô F-06-11 và lệnh gọi thẳng) gọi CÙNG một lệnh, cùng kiểm Chặn, cùng cảnh báo. Cổng GATE-02 chạy theo LF-M06-01; kiểm tra đã đăng ký không trả được kết quả (lỗi hoặc quá CF-12 giây) là một vướng mức Chặn "Không kiểm tra được điều kiện của [module]" (quá thời gian có mã vướng `QUA_THOI_GIAN`). Trong lô, dòng không đạt là Lỗi kèm mã (`THIEU_GIAY_TO`, `DON_TAM_GIU`, `THIEU_GAN_TIEN_PHONG`, `THIEU_MOC_GIO`), các dòng khác vẫn chạy. | BR-M06-067, BR-M06-187, LF-M06-01, GATE-02, CF-12 |
| R-06-05-26 | Lệnh Check-in mang `RequestId` (DC-08): giao diện sinh MỘT lần cho mỗi ý định, giữ khi bấm lại hoặc tải lại, sinh mới sau Thành công, sau `ERR-STATE` hoặc khi bắt đầu thao tác khác; máy chủ tra `RequestId` TRƯỚC khi so `ExpectedStatus`, `ExpectedRoomId`, `ExpectedDate` hay lấy khoá, chỉ lưu kết quả Thành công và `ERR-STATE` ở `CommandRequest`; gửi lại sau khi lần đầu đã commit trả kết quả cũ (`ERR-DUP`), không ghi lần hai, không nhận `ERR-DAY` hay `ERR-STATE` oan; `ERR-BUSY`, `ERR-DAY`, `ERR-ROOM` KHÔNG lưu. TX-03 chờ khoá mà Đóng ngày đang giữ quá CF-31 cộng 5 giây thì `ERR-BUSY`, không ghi gì. | BR-M06-007, BR-M06-008, BR-M06-009, DC-08, CF-31 |
| R-06-05-27 | Thông điệp theo mã xung đột chung: `ERR-STATE` "Trạng thái đã thay đổi so với lúc bạn mở. Tải lại rồi làm lại."; `ERR-ROOM` "Phòng đang có khách (đơn [BookingReference])" (R-06-05-21); `ERR-DAY` "Ngày hệ thống đã đổi từ [ngày cũ] sang [ngày mới]. Tải lại màn hình rồi làm lại."; `ERR-BUSY` "Hệ thống đang đóng ngày, thử lại sau ít phút."; `ERR-DUP` không hiện lỗi. | BR-M06-009 |
| R-06-05-28 | Hoàn tác Check-in (K10, F-06-10) KHÔNG kiểm giấy tờ; khách bị sửa giấy tờ sau Check-in không làm phòng-đơn Checkin bị đảo trạng thái. Phòng-đơn Checkin đổi phòng bằng F-06-06 và trả phòng bằng F-06-07; gỡ khách cuối cùng của phòng-đơn Checkin bị chặn ở F-06-09 (OQ-M06-054). | BR-M06-181, OQ-M06-054 |
| R-06-05-29 | Nhật ký ghi vào `adm.Log` của lõi, cùng giao dịch với dữ liệu nghiệp vụ: MỘT dòng thao tác `CheckIn` cho mỗi lần Check-in thành công, kèm dòng đổi giá trị "Status: Booked → Checkin" (cột không phải dữ liệu cá nhân); `ObjectType` / `ObjectId` = chức năng / phòng-đơn, `DepartmentId` = khách sạn (A-56, A-67). Nhật ký KHÔNG ghi họ tên, số giấy tờ hay cột cá nhân nào của khách (họ tên chỉ nằm ở thông điệp hiện cho người dùng, không ghi vào nhật ký) — áp thống nhất với Q-62 điểm 1 vì `adm.Log` chỉ ghi thêm, không xoá. | A-67, Q-62, BR-M06-010, BR-M06-018 [AI đề xuất] |
| R-06-05-30 | Bốn cột kiểm toán: `ReservationRoom.UpdatedDate`, `UpdatedUser` tự điền khi Check-in (để MOD-08 lấy `ActorUser`, `ActedAt` qua VW-03); `CreatedDate`, `CreatedUser` không đổi; dữ liệu nạp ghi `CreatedUser` = 0 (A-59). Cột `Reservation.UpdatedDate` KHÔNG điền khi Check-in (chỉ `Status` do hàm tính lại), để không làm lệch `ExpectedUpdatedDate` của người đang sửa đơn ở F-06-04 [AI đề xuất]. `ReservationRoom.Nights` KHÔNG phải cột lưu (Q-63 điểm 1). | BR-M06-058, BR-M06-162, BR-M06-206, A-59, Q-63 [AI đề xuất] |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý [AI đề xuất] (mã `ERR-*` theo hợp đồng). Thông điệp theo SRS.

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| Phòng-đơn chưa có `RoomId` | ROOM_REQUIRED | "Bạn chưa chọn phòng cho đơn"; không đổi gì |
| Phòng bị khoá, ngừng sử dụng hoặc đã đổi loại | ROOM_UNUSABLE | "Phòng đang [lý do] không thể nhận khách" / "Phòng đã ngừng sử dụng" / "Phòng đã đổi loại, hãy xếp lại phòng hoặc đổi loại phòng"; không đổi gì |
| Đơn đang tạm giữ | DON_TAM_GIU | "Đơn đang tạm giữ, hãy xác nhận đặt phòng trước khi Check-in"; không đổi gì |
| Chưa gán dịch vụ tiền phòng | THIEU_GAN_TIEN_PHONG | "Khách sạn chưa cấu hình dịch vụ Tiền phòng theo ngày" (hoặc "theo giờ") kèm lối mở màn gán dịch vụ; không đổi gì |
| `CheckInTime` không cùng ngày hệ thống | CHECKIN_DATE_MISMATCH | "Ngày checkIn phải bằng ngày hệ thống"; sửa ngày nhận ở F-06-04 |
| Phòng đã có phòng-đơn Checkin khác | ERR-ROOM | "Phòng đang có khách (đơn [BookingReference])"; không đổi gì; không lưu theo `RequestId` |
| Phòng-đơn chưa có khách trong phòng | THIEU_KHACH | "Phòng-đơn chưa có khách trong phòng. Hãy thêm ít nhất một khách trước khi Check-in." kèm nút Mở khách trong phòng; không đổi gì |
| Có khách thiếu giấy tờ | THIEU_GIAY_TO | "Khách thiếu giấy tờ: [họ tên] ([lý do]); …" tối đa 10 khách rồi "và [n] khách khác"; không chứa số giấy tờ; kèm nút Mở khách trong phòng |
| Thiếu giá các đêm còn lại và không giá thủ công | THIEU_GIA | "Chưa có giá của loại phòng [tên loại], nhóm nguồn khách [tên nhóm], đêm [ngày]. Cập nhật bảng giá hoặc nhập giá thủ công."; liệt kê mọi đêm thiếu; không đổi gì |
| Thuê giờ chưa có bảng giá giờ | THIEU_MOC_GIO | "Chưa có bảng giá giờ cho [tên loại phòng], [tên nhóm nguồn khách]. Thêm bảng giá giờ ở Bảng giá rồi Check-in lại."; không đổi gì |
| Kiểm tra đã đăng ký vào GATE-02 không trả được kết quả | GATE_UNAVAILABLE | Tính là Chặn "Không kiểm tra được điều kiện của [module]"; quá CF-12 giây có mã vướng `QUA_THOI_GIAN` |
| Phòng-đơn không còn Booked hoặc `ExpectedRoomId` lệch | ERR-STATE | "Trạng thái đã thay đổi so với lúc bạn mở. Tải lại rồi làm lại."; lưu theo `RequestId`; giao diện sinh `RequestId` mới |
| Ngày hệ thống đã đổi giữa lúc mở hộp và lúc xác nhận | ERR-DAY | "Ngày hệ thống đã đổi từ [ngày cũ] sang [ngày mới]. Tải lại màn hình rồi làm lại."; dòng lô: lô dừng; không lưu theo `RequestId` |
| Chờ khoá `TimeSystem` hoặc `Room` quá CF-31 cộng 5 giây | ERR-BUSY | "Hệ thống đang đóng ngày, thử lại sau ít phút."; không ghi gì; Thử lại được |
| Gửi lại cùng `RequestId` đã Thành công | ERR-DUP | Trả kết quả của lần đầu, không ghi lần hai |
| Khách sạn chưa có dòng `TimeSystem` | NO_SYSTEM_DATE [AI đề xuất tên mã; C1, Q-73] | "Khách sạn chưa có ngày hệ thống"; khoá lệnh ghi |
| CMD-09 lỗi sau khi Check-in đã commit | CONSENT_NOT_SAVED | Check-in giữ nguyên; "Đã Check-in; chưa ghi được đồng ý nhận thông báo của [họ tên], hãy bật lại ở màn khách" |
| Phòng-đơn hoặc đơn không còn | NOT_FOUND | "Dữ liệu không tồn tại" |

## Phạm vi dữ liệu & quyền
- Lễ tân thấy và Check-in phòng-đơn của khách sạn đang mở; không thấy phòng-đơn, khách của khách sạn khác (A-10, D75); `HotelId` lệnh khác `HotelId` bản ghi bị từ chối.
- Quyền theo `Controller/Action` ở SSO (A-09), tên ở tệp luồng §3: K05 `Reservation/CheckIn`. Mã truy vết SRS (không dùng làm tên quyền): M06-F05-CHECKIN. Tách quyền riêng về sau theo CR-13; giai đoạn 1 luồng phẳng (D12).
- Ô tick đồng ý nhận thông báo chỉ gọi CMD-09 của F-03-04 sau Check-in; người dùng không cần quyền sửa khách để tick (quyền của lệnh CMD-09 do MOD-03 kiểm).
- Kiểm tra GATE-02 do MOD-08 đăng ký là hợp đồng giữa module (A-08), không có quyền người dùng.

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `ReservationRoom` | SELECT | `Id`, `ReservationId`, `HotelId`, `RoomTypeId`, `RoomId`, `Status`, `RentalType`, `CheckInTime`, `CheckOutTime`, `StdCheckInTime`, `Adults`, `Childrens`, `Babies`, `IsDefaultPrice`, `StatusDateSystem`, `UpdatedDate` — kiểm, đọc lại dưới khoá |
| `ReservationRoom` | UPDATE | `Status` (1 → 3), `ActualCheckInTime`, `StatusDateSystem`, `PrevStatusDateSystem`, `StatusChangedAt`, `UpdatedDate`, `UpdatedUser`; KHÔNG đổi `CheckInTime`, `CheckOutTime`, `RoomId` |
| `ReservationRoomPrice` | SELECT / INSERT / UPDATE | SELECT `ReservationRoomId`, `Date`, `IsEffective`; INSERT dòng đêm thiếu (`HotelId`, `ReservationRoomId`, `RoomId`, `Date`, `Price`, `IsEffective`, `IsNET`, `Status` 3, `CreatedDate`, `CreatedUser`); UPDATE `RoomId`, `Status` 3 của dòng hiệu lực có `Date` không nhỏ hơn ngày hệ thống; không DELETE |
| `Reservation` | SELECT / UPDATE | SELECT `Id`, `HotelId`, `PartnerGroupId`, `OrdererCustomerId`, `IsHold`, `BookingReference`; UPDATE `Status` (tính lại theo hàm của phòng-đơn); không điền `UpdatedDate` (R-06-05-30) |
| `ReservationRoomCustomer` | SELECT / UPDATE | SELECT `ReservationRoomId`, `CustomerId`, `CheckInTime`, `CheckOutTime`, `NoIdDocument` — khách trong phòng (chưa có `CheckOutTime`); UPDATE `CheckInTime` của khách gán lúc Booked bằng `ActualCheckInTime` |
| `Customer` | SELECT | `Id`, `FullName`, `IdentificationCard`, `IdentificationType`, `GuestClassId`, `IsAnonymized`, `MergedIntoId` — kiểm giấy tờ, banner (qua VW-09); KHÔNG ghi, số giấy tờ không vào thông điệp |
| `CustomerChannelConsent` | SELECT | `CustomerId`, `Channel`, `IsAllowed`, `ConsentSource` — quyết định hiện ô tick; ghi do CMD-09 (F-03-04), MOD-06 không ghi trực tiếp |
| `GuestClass` | SELECT | `Name`, `IsHighlighted` — banner khách hạng cao (VW-10) |
| `Room` | SELECT | `Id`, `HotelId`, `Code`, `RoomTypeId`, `Status`, `HousekeepingStatus` — giữ khoá chia sẻ `Room` trong TX-03; KHÔNG ghi `HousekeepingStatus` |
| `RoomType` | SELECT | `Id`, `Name` — thông điệp thiếu giá |
| `RoomBlock` | SELECT | khoá phòng hiệu lực qua VW-07 (`EffectiveFrom`, `EffectiveTo`, `IsOverdue` tính ra, không lưu) |
| `PartnerGroup` | SELECT | `Id`, `Name` — khoá tra giá và tên nhóm trong thông điệp |
| `Hotel` | SELECT | `MinutesBlock`, `GateCheckTimeoutSeconds` (CF-12), `GateRunTimeoutSeconds` (CF-31), `SettingCheckInTime` (CF-07) |
| `HotelServiceBinding` | SELECT | `BindingCode`, `ServiceId` — có gán `ROOM_DAY` hoặc `ROOM_HOUR` (MOD-08 kiểm ở GATE-02) |
| `TicketPriceForDay`, `TicketPriceForHour`, `TicketPriceForHourItem`, `TicketPriceHourSetting` | SELECT | giá từng đêm qua VW-08; kiểm có bảng giá giờ cho (loại phòng, nhóm nguồn khách); KHÔNG ghi, KHÔNG chốt giá giờ |
| `Transaction` | SELECT | phụ phí `EAL_IN` hiệu lực của phòng-đơn (qua VW-06, MOD-08 kiểm cảnh báo đến sớm); KHÔNG ghi |
| `TimeSystem` | SELECT | `Date` — ngày hệ thống (VW-01); khoá chia sẻ đầu chuỗi khoá |
| `CommandRequest` | SELECT / INSERT | `HotelId`, `RequestId`, `ResultCode` (`OK` hoặc `ERR-STATE`), `ReasonCode`, `ResultJson`, `CreatedDate` — tra trước khi ghi, lưu kết quả Thành công và `ERR-STATE` |

Sự kiện EV-03 phát qua outbox của lõi [chờ A-55]; chưa có bảng `EventOutbox` ở PMS nên không khai ở `tables:`. Hồ sơ khai báo lưu trú (MOD-07, `StayDeclaration`) do MOD-07 nhận EV-03 và làm mới, F-06-05 không ghi bảng đó.

## Giao diện
[dev duyệt 2026-11-21] (Q-64, theo mặc định: chấp nhận các điểm đề xuất và điểm chung ở decisions.md; A-81) Căn cứ (D10): loại màn, cỡ hộp thoại, nút, thứ tự thân hộp xác nhận và thông báo lấy từ khung FE (`confirm`, `form-dialog` trong `fe-ui-catalog.yaml`; `ux/kinds/confirm.md`, `form-dialog.md`); tên nút, ô tick và thông điệp lấy từ bảng Hành động, Trường dữ liệu và BR của SRS (`04_F05_check-in`). **SRS chỉ mô tả bằng chữ, không có mockup**, nên bố cục chi tiết là thiết kế mới của AI. Chưa kiểm: hộp xác nhận tự dựng gồm khối cảnh báo, danh sách khách có ô tick và hai nút (hộp lõi `confirmWithNote` chỉ có một ô ghi chú, không có danh sách ô tick); ghi "chưa kiểm" cho `ct-checkbox` trong hàng bảng khách của hộp.

**Màn và luồng.** Chức năng không có trang riêng: bắt đầu từ mục **Khách đã CheckIn** ở menu ⋮ (biểu tượng bánh răng) của dòng phòng-đơn Booked trong bảng Danh sách phòng (M2 của F-06-01); cùng lệnh được gọi từ sơ đồ phòng của MOD-05. Bấm mục này: máy chủ chạy các kiểm Chặn trước (R-06-05-4, R-06-05-10) → nếu chặn thì M1 Thông báo chặn Check-in (`confirm` thông báo, `dialog-md`, nút `Đóng`; kèm nút `Mở khách trong phòng` khi chặn vì khách) → nếu đạt thì M2 Hộp xác nhận Check-in (`dialog-md`, hộp tự dựng theo khung `confirm`) → bấm `Tiếp tục Check-in` thành công thì đóng và nạp lại bảng. Không có màn xem riêng (D11): chức năng là một hành động có hộp xác nhận.

**M1 — Thông báo chặn Check-in (`dialog-md`).** Tiêu đề "Chưa Check-in được phòng [mã phòng]". Thân: `g-note` tông lỗi nêu đúng thông điệp của lỗi đầu tiên (R-06-05-5 đến R-06-05-10, R-06-05-16); khi chặn vì khách: danh sách khách thiếu (họ tên + lý do, tối đa 10) và nút phụ `Mở khách trong phòng` (điều hướng sang F-06-09 của phòng-đơn này, không ghi gì); khi chặn vì thiếu gán dịch vụ tiền phòng: nút phụ `Mở gán dịch vụ` (F-02-12). Footer: `Đóng`. Thông điệp KHÔNG chứa số giấy tờ.

**M2 — Hộp xác nhận Check-in (`dialog-md`).** Thứ tự thân theo khung `confirm` (hậu quả → đối tượng → ô nhập → footer). (1) Banner khách hạng cao (`g-note` tông thông tin, chỉ khi có): "Khách hạng cao: [họ tên] — [tên hạng] — phòng [mã phòng]". (2) Hậu quả (`g-note` tông thông tin): "Phòng-đơn chuyển sang Khách đã CheckIn và bắt đầu ghi tiền; giờ vào ghi theo giờ máy chủ." (3) Đối tượng (`ct-info layout="table" [bordered]`): Đơn [BookingReference] · Phòng [mã] · Loại phòng · Ngày nhận → Ngày trả · Ngày hệ thống [dd/MM/yyyy]. (4) Cảnh báo (chỉ khi có; mỗi cảnh báo một `g-note` tông cảnh báo): chưa sạch; đến sớm chưa có phụ phí; ít khách hơn số đặt; ngày hệ thống trễ. (5) Bảng khách trong phòng (chỉ đọc, ≤ 8 cột): Họ tên · Giấy tờ (pill "Đủ" hoặc "Không có giấy tờ") · Giờ vào; cột cuối là ô tick **"Khách đồng ý nhận thông báo qua Email, SMS"** (`ct-checkbox`, mặc định không tick) CHỈ ở khách chưa có đồng ý cả hai kênh; khách đã đồng ý hiện "Đã đồng ý". (6) Khi có cảnh báo: dòng câu hỏi đậm "Vẫn Check-in?". Footer: `Tiếp tục Check-in` (chính; khoá khi đang xử lý), `Huỷ`. Lỗi sau khi bấm (`ERR-ROOM`, `ERR-STATE`, `ERR-DAY`, `ERR-BUSY`, thiếu giá, thiếu khách dưới khoá) hiện `g-note` tông lỗi ở đầu thân, giữ hộp; `ERR-STATE` và `ERR-DAY` hiện nút `Tải lại`; `ERR-BUSY` mở lại nút để bấm lại sau ít phút.

**Trạng thái và thông báo.** Đang kiểm: nút quay vòng, nút `Huỷ` khoá. Thành công: toast "Đã Check-in phòng [mã phòng]"; lỗi CMD-09 sau Check-in: toast cảnh báo "Đã Check-in; chưa ghi được đồng ý nhận thông báo của [họ tên], hãy bật lại ở màn khách". Chế độ đọc: mục menu ẩn khi phòng-đơn không còn Booked (hộp đơn chỉ xem, F-06-01). Check-in nhầm hoàn tác ở F-06-10 (không phải ở hộp này).

**Hình phác (M2).**
```
 M2 (md) Check-in phòng 203                                         [x]
  ⓘ Khách hạng cao: Nguyễn Văn A — VIP — phòng 203
  ⓘ Phòng-đơn chuyển sang "Khách đã CheckIn" và bắt đầu ghi tiền.
  Đơn BK-2026-00123 · Phòng 203 · Deluxe · 21/11 → 23/11/2026 · Ngày HT 21/11/2026
  ⚠ Phòng 203 chưa sạch (trạng thái buồng phòng: Bẩn)
  ⚠ Phòng 203 có 1 khách đã gán, ít hơn số khách đặt (2 người lớn, 0 trẻ em)
  Khách trong phòng
   Nguyễn Văn A   Đủ   14:05   [ ] Khách đồng ý nhận thông báo qua Email, SMS
  Vẫn Check-in?
                                       [Huỷ] [Tiếp tục Check-in]
```

**Điểm cần dev quyết**
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-06-05-1 | LUÔN hiện hộp xác nhận M2 (kể cả không có cảnh báo) vì hộp chứa banner khách hạng cao và ô tick đồng ý nhận thông báo; câu "Vẫn Check-in?" chỉ hiện khi có cảnh báo. SRS tự lệch: bước 3 của luồng cho "không có cảnh báo thì sang bước 5" (bỏ hộp) còn BR-M06-193 nói hộp xác nhận hiện ô tick cho khách chưa có đồng ý | Bỏ hộp khi không có cảnh báo và mọi khách đã đồng ý: nhanh hơn nhưng mất chỗ nhắc đồng ý và banner khi không có cảnh báo |
| UI-06-05-2 | Lỗi chặn trước Check-in hiện ở hộp thông báo M1 (có nút `Mở khách trong phòng`, `Mở gán dịch vụ`) | Toast lỗi: nhẹ hơn nhưng không chứa nút hành động và danh sách tối đa 10 khách khó đọc trong toast |
| UI-06-05-3 | Ô tick đồng ý nhận thông báo nằm ngay hàng từng khách trong M2, mặc định không tick, chỉ hiện cho khách chưa đồng ý đủ hai kênh | Một ô tick chung cho cả phòng: gọn nhưng không phân biệt từng khách (SRS yêu cầu theo từng khách, `CustomerId`) |
| UI-06-05-4 | Cảnh báo mềm nằm cùng hộp M2, mỗi cảnh báo một dòng `g-note`; tick/Tiếp tục là xác nhận `AcknowledgedWarnings`, không có ô "Tôi đã đọc" riêng | Thêm ô tick "Tôi đã xem các cảnh báo trên" khoá nút Tiếp tục: chống bấm nhầm nhưng thêm một thao tác cho mọi Check-in có cảnh báo (cảnh báo chỉ là mềm) |
| UI-06-05-5 | Nhãn mục menu là **"Khách đã CheckIn"** (đúng SRS và tên trạng thái `Checkin`) dù key K05 tên "Check-in"; nút chính trong hộp là `Tiếp tục Check-in` | Đổi nhãn menu thành "Check-in" cho khớp tên key: ngắn gọn nhưng lệch chữ SRS |
| UI-06-05-6 | Hộp xác nhận tự dựng (không dùng `confirmWithNote` vì cần danh sách khách có ô tick); cỡ `dialog-md`, bảng khách ≤ 8 cột | Mở rộng hộp lõi `confirmWithNote` thêm vùng tuỳ biến: thuộc việc lõi (R-fe.27), hỏi dev, AI không tự chạm |

## Còn mở
- Giao diện: dev đã duyệt theo mặc định ngày 2026-11-21 (A-81) sáu điểm ở bảng trên; điểm UI-06-05-1 nêu chỗ SRS tự lệch giữa luồng bước 3 và BR-M06-193 về việc có luôn hiện hộp xác nhận hay không.
- **OQ-M06-056** (đang mở ở SRS): khách đã đồng ý nhận thông báo ở một kênh thì ô tick ở hộp Check-in hiện hay ẩn? Mặc định đang dùng: ô hiện khi còn ít nhất một kênh chưa đồng ý, tick thì gọi cả hai lệnh CMD-09 và kênh đã bật giữ nguyên giá trị; ô ẩn khi cả hai kênh đã đồng ý (R-06-05-24).
- OQ-M06-079 (thuộc F-06-14 và F-06-15; chưa đóng): `StatusChangedAt` sau hoàn tác Check-out hoặc hoàn tác Huỷ hoặc NoShow ghi giờ hoàn tác hay giữ giá trị cũ; chức năng này ghi `StatusChangedAt` lúc Check-in theo mặc định "giờ đổi trạng thái gần nhất" (R-06-05-18).
- SRS không nói Check-in có điền `Reservation.UpdatedDate`, `UpdatedUser` khi trạng thái đơn đổi hay không; đang chọn KHÔNG điền [AI đề xuất] để `ExpectedUpdatedDate` của người đang sửa đơn (F-06-04) không bị `ERR-STATE` oan; GĐ 6 chốt.
- Nhật ký `adm.Log` của chức năng KHÔNG ghi họ tên hay số giấy tờ khách [AI đề xuất, thống nhất với A-81 điểm 1]; SRS không nêu nội dung nhật ký của Check-in ngoài "nhật ký thao tác do core ghi kèm người thực hiện" (BR-M06-010).
- EV-03 chưa có bên nhận ở PMS (MOD-07, MOD-14 nhận); phát qua outbox của lõi [chờ A-55].
- Hộp xác nhận cần danh sách ô tick theo từng khách: hộp lõi `confirmWithNote` không đủ; hộp tự dựng cần kiểm bằng `/gen-module` (UI-06-05-6).
