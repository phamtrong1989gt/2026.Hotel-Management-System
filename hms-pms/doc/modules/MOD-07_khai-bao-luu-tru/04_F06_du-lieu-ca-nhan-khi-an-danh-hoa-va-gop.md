---
part_of: MOD-07
file: 04_F06_du-lieu-ca-nhan-khi-an-danh-hoa-va-gop.md
kind: function
function: M07-F06
read_first: 00_index.md
also_read: [01_quy-tac-chung.md, 05_du-lieu.md, 07_nghiem-thu_F06.md]
---
### M07-F06 Dữ liệu cá nhân khi ẩn danh hoá và gộp khách

#### Mục đích
Bảo vệ dữ liệu cá nhân của khách đã bị ẩn danh hoá theo NĐ 13/2023: chặn ẩn danh hoá và gộp khách khi còn khai báo chưa gửi (GATE-11), dọn bản sao dữ liệu cá nhân trong hồ sơ chưa khai báo khi nhận EV-24 và giữ hồ sơ Đã khai báo tới hết thời hạn lưu CF-25, đổi tham chiếu khách của hồ sơ khi nhận EV-30, và cho quản trị viên xem việc đã dọn cùng hồ sơ hết thời hạn lưu.

#### Tác nhân và tiền điều kiện
Hệ thống (kiểm GATE-11, xử lý EV-24 và EV-30, dọn khi hết thời hạn lưu). Quản trị viên (xem). Phạm vi: màn hình xem là `per_hotel` (khách sạn đã chọn, chọn rồi không đổi); phần xử lý EV-24, EV-30 và kiểm GATE-11 tìm hồ sơ theo mã khách và `HotelId` của khách vì hồ sơ khách tách theo khách sạn (D75, BR-M07-001). Tiền điều kiện: người dùng đã đăng nhập qua core; việc ẩn danh hoá và gộp khách do MOD-03 thực hiện (XF-24, XF-29).

#### Hành động và nút

| Mã hành động | Nút hoặc điều khiển | Mô tả | Điều kiện hiển thị hoặc khoá |
|---|---|---|---|
| M07-F06-VIEW | Ba thẻ Đã dọn, Chờ dọn khi hết thời hạn lưu và Hết thời hạn lưu; bộ lọc Mã khách, Từ ngày dọn, Đến ngày dọn; phân trang; cột thẻ Đã dọn: Mã hồ sơ, Mã khách, Ngày giờ đến, Trạng thái, Thời điểm dọn; cột thẻ Chờ dọn khi hết thời hạn lưu: Mã hồ sơ, Mã khách, Ngày giờ đến, Trạng thái, Thời điểm yêu cầu ẩn danh hoá, Ngày hết thời hạn lưu; cột thẻ Hết thời hạn lưu: Mã hồ sơ, Mã khách, Ngày giờ đến, Trạng thái, Số năm đã lưu | Xem hồ sơ đã dọn do ẩn danh hoá hoặc hết thời hạn lưu, hồ sơ Đã khai báo đang giữ do khách yêu cầu ẩn danh hoá, và hồ sơ quá thời hạn lưu CF-25 của khách sạn đã chọn | Luôn hiện, chỉ đọc |

#### Trường dữ liệu

Cột của `StayDeclaration` và `StayDeclarationExport` mà chức năng ghi hoặc đọc (định nghĩa đầy đủ ở M07-F01 và M07-F02), vướng của GATE-11 và bộ lọc.

| Trường | Kiểu | Bắt buộc | Giới hạn | Mặc định | Quy tắc |
|---|---|---|---|---|---|
| `CustomerId` | int, tham chiếu `Customer.Id` | có | mã khách của EV-24, của lần kiểm GATE-11 (mỗi hồ sơ khách của một lần gộp khách được kiểm riêng) hoặc mã khách bị gộp của EV-30; tìm trong khách sạn có `HotelId` của sự kiện hoặc của lần kiểm | từ sự kiện hoặc cổng | BR-M07-050, BR-M07-052 |
| `FullName` | nvarchar | không | trống sau khi dọn | trống | BR-M07-050 |
| `IdentificationCard` | nvarchar | không | trống sau khi dọn | trống | BR-M07-050 |
| `Note` | nvarchar | không | trống sau khi dọn | trống | BR-M07-050 |
| `ErrorMessage` | nvarchar | không | trống sau khi dọn | trống | BR-M07-050 |
| `IsPersonalDataCleared` | bit | có | true sau khi dọn | false | BR-M07-050 |
| `PersonalDataClearedAt` | datetime2 | không | thời điểm xử lý EV-24 | trống | BR-M07-050, BR-M07-056 |
| `ErasureRequestedAt` | datetime2 | không | thời điểm xử lý EV-24 với hồ sơ Đã khai báo còn trong thời hạn CF-25; hồ sơ giữ nguyên nội dung và đóng băng với làm mới | trống | BR-M07-018, BR-M07-050 |
| `RetentionDueDate` | date, tính ra, không lưu | không | ngày của `ArrivedAt` cộng `RecordRetentionYears` năm; tới ngày này hồ sơ có `ErasureRequestedAt` bị dọn | - | BR-M07-054, BR-M07-067 |
| `KeepCustomerId` | int, tham chiếu `Customer.Id`, từ sự kiện | không | mã khách giữ của EV-30; hồ sơ của khách bị gộp (mọi `Status`) đổi `CustomerId` sang mã này khi phòng-đơn chưa có hồ sơ của khách giữ | từ sự kiện | BR-M07-063 |
| `MergedCustomerId` | int, tham chiếu `Customer.Id`, từ sự kiện | không | mã khách bị gộp của EV-30; tìm hồ sơ cùng `HotelId` của sự kiện | từ sự kiện | BR-M07-063 |
| `StayDeclarationExport.FileDeletedAt` | datetime2 | không | ghi khi xoá file tạm của lô có hồ sơ của khách | trống | BR-M07-051 |
| `ViolationCode` | nvarchar, kết quả kiểm, không lưu | có | `KHAI_BAO_CHUA_GUI`, hoặc `CON_TRONG_THOI_HAN_LUU` khi kiểm ẩn danh hoá theo lô hết thời hạn lưu | - | BR-M07-052, BR-M07-066 |
| `ViolationMessage` | nvarchar, kết quả kiểm, không lưu | có | `KHAI_BAO_CHUA_GUI`: "Khách còn [N] hồ sơ khai báo lưu trú đang chờ khai báo (trạng thái Sẵn sàng, Đã xuất hoặc Lỗi). Hãy xác nhận đã khai báo hoặc xử lý trước khi ẩn danh hoá." (gộp khách: kết thúc bằng "trước khi gộp khách."); `CON_TRONG_THOI_HAN_LUU`: "Khách còn [N] hồ sơ khai báo lưu trú trong thời hạn lưu [Y] năm." | - | BR-M07-052, BR-M07-066 |
| `ViolationLevel` | nvarchar, kết quả kiểm, không lưu | có | Chặn | Chặn | BR-M07-052, BR-M07-066 |
| `YearsStored` | int, tính ra, không lưu | không | số năm tròn từ ngày của `ArrivedAt` đến ngày hệ thống | - | BR-M07-054 |
| `CustomerIdFilter` | int, bộ lọc, không lưu | không | mã khách | trống | BR-M07-056 |
| `ClearedFrom` | date, bộ lọc, không lưu | không | không sau `ClearedTo` | trống | BR-M07-056 |
| `ClearedTo` | date, bộ lọc, không lưu | không | không trước `ClearedFrom` | trống | BR-M07-056 |

#### Quy tắc áp dụng
Quy tắc chung: BR-M07-001, BR-M07-002, BR-M07-003, BR-M07-004, BR-M07-005, BR-M07-006, BR-M07-007, BR-M07-008, BR-M07-009.

| Mã | Từ khoá | Quy tắc | Nguồn |
|---|---|---|---|
| BR-M07-050 | PHẢI | Nhận EV-24 (phong bì mang `HotelId` của khách, mang mã khách): tìm mọi hồ sơ có `CustomerId` bằng mã khách và `HotelId` bằng `HotelId` của phong bì (D75). Hồ sơ chưa Đã khai báo (`Status` 0, 1, 2 hoặc 4), và hồ sơ Đã khai báo mà ngày của `ArrivedAt` đã cách ngày hệ thống của khách sạn từ `RecordRetentionYears` (CF-25) năm trở lên: đặt `FullName`, `IdentificationCard`, `Note`, `ErrorMessage` về trống, `IdDocRevision` về trống, `IsPersonalDataCleared` true, `PersonalDataClearedAt` bằng thời điểm xử lý, và ghi lịch sử `EV-24` (`FromStatus` trống, `ToStatus` bằng `Status` hiện tại). Hồ sơ Đã khai báo còn trong thời hạn CF-25: GIỮ NGUYÊN mọi cột nội dung, chỉ đặt `ErasureRequestedAt` bằng thời điểm xử lý (nếu chưa có) và ghi lịch sử `EV-24`; hồ sơ đó bị đóng băng với làm mới (BR-M07-018), KHÔNG hiện ở M07-F01, M07-F03, M07-F04 kể từ lúc có `ErasureRequestedAt` (BR-M07-099) và được dọn khi hết thời hạn lưu (BR-M07-067). Giữ nguyên `Status`, `ArrivedAt`, `DepartedOn`, `NationalityId`, `CustomerId` cùng những cột kỹ thuật. Xử lý lặp lại được theo `EventId`: gặp lại thì bỏ qua. Việc giữ hồ sơ Đã khai báo, danh sách cột cần xoá và cách ẩn hồ sơ ở ba màn thường chờ pháp chế (PC-4 câu (e)). [CẦN XÁC NHẬN: OQ-M07-009] | XF-24 bước 4; EV-24; GAP-23; INV-22; CR-12; CF-25; PC-4; S3-29; D75; 0.4.0; D91 |
| BR-M07-051 | PHẢI | Khi nhận EV-24, MOD-07 xoá ngay file tạm còn hạn của mọi lô có chứa hồ sơ của khách (hồ sơ có `LastExportId` bằng mã lô và `CustomerId` bằng mã khách) và ghi `FileDeletedAt`, vì file chứa số giấy tờ đầy đủ. Các hồ sơ khác của lô không đổi và xuất lại được nếu cần. | INV-22; XF-24 bước 4; CF-04 |
| BR-M07-052 | PHẢI | MOD-07 đăng ký một kiểm tra vào GATE-11 (MOD-03 là chủ cổng): với mã khách và `HotelId` mà MOD-03 truyền (D75), đếm hồ sơ của khách trong khách sạn đó có `IsObsolete` false và `Status` thuộc Sẵn sàng (1), Đã xuất (2), Lỗi (4). Khi `Operation` là ẩn danh hoá, kiểm cho khách bị ẩn danh hoá; khi `Operation` là gộp khách, kiểm riêng cho từng hồ sơ khách trong hai hồ sơ (giữ và bị gộp). Đếm lớn hơn 0: trả một vướng mức Chặn mã `KHAI_BAO_CHUA_GUI` với thông điệp "Khách còn [N] hồ sơ khai báo lưu trú đang chờ khai báo (trạng thái Sẵn sàng, Đã xuất hoặc Lỗi). Hãy xác nhận đã khai báo hoặc xử lý trước khi ẩn danh hoá." (với gộp khách thì kết thúc bằng "trước khi gộp khách.") kèm danh sách (ngày đến, trạng thái; KHÔNG kèm họ tên hay số giấy tờ). Đếm bằng 0: không trả vướng. Hồ sơ Chưa đủ (0) KHÔNG chặn vì không có dữ liệu để khai; hồ sơ Đã khai báo (3) không chặn. | GATE-11 (OQ-M07-007); XF-24 bước 2; XF-29 bước 2; GAP-23; 0.4.0 |
| BR-M07-053 | PHẢI | Kiểm tra GATE-11 chỉ đọc, không ghi, trả kết quả trong một lần gọi. MOD-03 chạy lại kiểm tra trong giao dịch ẩn danh hoá (TX-09) nên MOD-07 chỉ cần trả đúng kết quả tại lúc được gọi. Kiểm tra lỗi hoặc quá thời gian được chủ cổng tính là vướng mức Chặn. | GATE-11; mục 3.4 hợp đồng; TX-09 |
| BR-M07-054 | PHẢI | Hồ sơ hết thời hạn lưu: ngày của `ArrivedAt` cách ngày hệ thống từ `RecordRetentionYears` (CF-25, mặc định 10 năm; M07-F05) năm trở lên và `IsPersonalDataCleared` false thì hiện ở thẻ Hết thời hạn lưu cho quản trị viên. Hồ sơ Đã khai báo hết thời hạn lưu (có hoặc không có `ErasureRequestedAt`) được tác vụ nền tự dọn theo BR-M07-067 nên chỉ nằm ở thẻ tới lần chạy kế tiếp. Hồ sơ chưa Đã khai báo hết thời hạn lưu: MOD-07 KHÔNG tự dọn và không tự ẩn danh hoá; xử lý bằng ẩn danh hoá khách ở MOD-03 theo XF-24 (từng khách hoặc theo lô). [CẦN XÁC NHẬN: OQ-M07-002] | CF-25; XF-15 (hợp đồng 0.4.1); XF-24; M3-14; M4-13; 0.4.0 |
| BR-M07-055 | KHÔNG ĐƯỢC | Việc dọn KHÔNG ĐƯỢC sửa hay xoá dữ liệu khách ở MOD-03 hoặc bản sao ở module khác (`Reservation.Orderer*`, hoá đơn, nhật ký gửi thông báo); mỗi module tự xử lý bản sao của mình khi nhận EV-24 hoặc EV-30. | XF-24 bước 4; GAP-23 |
| BR-M07-056 | PHẢI | Thẻ Đã dọn liệt kê hồ sơ có `IsPersonalDataCleared` true của khách sạn đã chọn, sắp xếp theo `PersonalDataClearedAt` giảm dần, lọc theo mã khách và khoảng ngày dọn; KHÔNG hiện họ tên hay số giấy tờ vì đã trống. Thẻ Chờ dọn khi hết thời hạn lưu liệt kê hồ sơ Đã khai báo có `ErasureRequestedAt` và `IsPersonalDataCleared` false, sắp theo `RetentionDueDate` tăng dần, cũng KHÔNG hiện họ tên hay số giấy tờ; đây là màn duy nhất (cùng lịch sử `EV-24` và nhật ký của core) còn hiện hồ sơ có `ErasureRequestedAt` (BR-M07-099). Dòng `EV-24` hoặc `RETENTION` của `StayDeclarationHistory` (không chứa dữ liệu cá nhân) là bằng chứng việc dọn. | XF-24 bước 4; INV-22; BR-M07-002 |
| BR-M07-063 | PHẢI | Khi nhận EV-30 (khách được gộp; MOD-03 phát, không đồng bộ; phong bì mang `HotelId` của khách; mang mã khách giữ và mã khách bị gộp, hai khách cùng khách sạn theo CMD-07), MOD-07 tìm mọi hồ sơ có `CustomerId` bằng mã khách bị gộp và `HotelId` bằng `HotelId` của phong bì, chưa đóng băng (BR-M07-018), và đổi tham chiếu trong bảng của chính mình, KHÔNG ghi chéo. Xử lý theo từng hồ sơ, tuỳ phòng-đơn của hồ sơ đã có hồ sơ của khách giữ hay chưa (khoá duy nhất `HotelId`, `ReservationRoomId`, `CustomerId`). (1) Phòng-đơn CHƯA có hồ sơ của khách giữ, ở mọi `Status` của hồ sơ khách bị gộp kể cả Đã khai báo (hợp đồng 0.4.43, D91): đổi `CustomerId` sang mã khách giữ, giữ nguyên `Status`, `DeclaredAt`, `DeclaredBy`, `DeclaredContentVersion` và mọi cột đã khai, KHÔNG tạo hồ sơ mới cho khách giữ ở phòng-đơn đó, ghi lịch sử `EV-30` (`FromStatus` trống, `ToStatus` bằng `Status`); rồi chạy LF-M07-01 cho phòng-đơn để so nội dung với khách giữ qua VW-09 và VW-21: cột nội dung khác thì `ContentVersion` tăng và theo LF-M07-02 hồ sơ Đã khai báo về Chưa đủ rồi Sẵn sàng khi dữ liệu đủ (cần khai báo lại đúng người), hồ sơ Đã xuất về Sẵn sàng; cột nội dung giống nhau thì `Status` giữ nguyên, hồ sơ Đã khai báo không bị nhắc khai báo lại cùng lượt lưu trú và NA-05 không báo quá hạn giả. Nếu lúc đó danh sách khách của phòng-đơn chưa đổi sang khách giữ (MOD-06 xử lý EV-30 không đồng bộ) thì hồ sơ giữ nguyên và được so nội dung ở lần làm mới sau (nút Làm mới dữ liệu hoặc sự kiện khác của phòng-đơn). MOD-06 KHÔNG phát EV-19 cho việc đổi khách này vì đó là đổi tham chiếu của `ReservationRoomCustomer` chứ không phải gán hoặc gỡ khách (hợp đồng 0.4.44, XF-29 bước 4), nên MOD-07 không chờ EV-19 để so lại; hai bộ xử lý EV-30 của MOD-06 và MOD-07 chạy theo thứ tự nào cũng cho cùng kết quả cuối. (2) Phòng-đơn ĐÃ có hồ sơ của khách giữ (khoá duy nhất sẽ trùng): KHÔNG đổi `CustomerId`, đặt `IsObsolete` true cho hồ sơ của khách bị gộp và ghi lịch sử `EV-30`; hồ sơ chưa Đã khai báo (`Status` 0, 1, 2 hoặc 4) còn dọn dữ liệu cá nhân như BR-M07-050 (bốn cột `FullName`, `IdentificationCard`, `Note`, `ErrorMessage` trống, `IsPersonalDataCleared` true; hợp đồng 0.4.2); hồ sơ Đã khai báo giữ nguyên văn và `Status` tới hết CF-25 (BR-M07-067), chỉ đặt cờ; hồ sơ của khách giữ ở phòng-đơn đó không đổi. Xử lý lặp lại được theo `EventId`. | XF-29 bước 4 (hợp đồng 0.4.44: MOD-06 không phát EV-19; hợp đồng 0.4.43, D91: hồ sơ Đã khai báo đổi `CustomerId`; hợp đồng 0.4.2: trùng khoá); EV-30; CMD-07; GAP-23; M3-18; OQ-M07-016 đã đóng; D75; 0.4.0 |
| BR-M07-066 | PHẢI | Khi ẩn danh hoá theo lô vì hết thời hạn lưu (XF-24), GATE-11 thêm kiểm "còn bản ghi trong thời hạn lưu" và MOD-07 trả lời theo CF-25 (truy vấn kèm `HotelId` của khách, D75): khách có ít nhất một hồ sơ (mọi `Status`, kể cả Đã khai báo và `IsObsolete` true) mà ngày của `ArrivedAt` cách ngày hệ thống của khách sạn chưa đủ `RecordRetentionYears` năm thì MOD-07 trả vướng mức Chặn mã `CON_TRONG_THOI_HAN_LUU` với thông điệp "Khách còn [N] hồ sơ khai báo lưu trú trong thời hạn lưu [Y] năm." kèm danh sách (ngày đến, trạng thái; KHÔNG kèm họ tên hay số giấy tờ). Kiểm này KHÔNG chạy khi ẩn danh hoá từng khách theo yêu cầu của chủ thể dữ liệu (hồ sơ Đã khai báo giữ theo BR-M07-050) và khi gộp khách. Kiểm tra chỉ đọc, dạng tập, trả lời trong CF-12 giây. | GATE-11 (ẩn danh hoá theo lô thêm kiểm còn bản ghi trong thời hạn lưu); XF-24; CF-25; M3-15; 0.4.0 |
| BR-M07-067 | PHẢI | Tác vụ nền riêng của MOD-07 (không qua EV-17), chạy ít nhất mỗi 24 giờ, dọn mọi hồ sơ Đã khai báo có `IsPersonalDataCleared` false và ngày của `ArrivedAt` cách ngày hệ thống của khách sạn từ `RecordRetentionYears` năm trở lên, có hoặc không có `ErasureRequestedAt` (hợp đồng XF-15: hết CF-25 thì MOD-07 tự xoá các cột dữ liệu cá nhân của hồ sơ Đã khai báo): đặt `FullName`, `IdentificationCard`, `Note`, `ErrorMessage` về trống, `IsPersonalDataCleared` true, `PersonalDataClearedAt` bằng thời điểm dọn và ghi lịch sử `RETENTION` (`ToStatus` 3, `Detail` trống); giữ `Status`, `ArrivedAt`, `NationalityId`, `CustomerId`. Dọn lặp lại được (hồ sơ đã dọn bị bỏ qua) và KHÔNG xoá dòng (BR-M07-005). Hồ sơ chưa Đã khai báo hết thời hạn lưu KHÔNG bị dọn tự động (BR-M07-054). Danh sách cột phải dọn chờ pháp chế. [CẦN XÁC NHẬN: OQ-M07-009] | XF-15 (hợp đồng 0.4.1, đoạn sau bảng); XF-24 bước 4; CF-25; GAP-23; S3-29; 0.4.0 |
| BR-M07-099 | PHẢI | Hồ sơ Đã khai báo có `ErasureRequestedAt` (khách đã yêu cầu ẩn danh hoá khi hồ sơ còn trong thời hạn CF-25, BR-M07-050) giữ nguyên văn nhưng KHÔNG hiện ở M07-F01, M07-F03 và M07-F04 kể từ lúc có `ErasureRequestedAt` (hợp đồng 0.4.43, XF-24 bước 4, D91): máy chủ loại hồ sơ đó khỏi mọi truy vấn danh sách, tìm nhanh, thẻ đếm và Xem chi tiết của ba chức năng, kể cả khi bật công tắc Hiện hồ sơ hết hiệu lực hoặc Chỉ hiện hồ sơ Cần huỷ khai báo, và từ chối Khai báo lại hồ sơ đó (BR-M07-059); hồ sơ không vào lô xuất (BR-M07-024). Hồ sơ đó chỉ còn ở thẻ Chờ dọn khi hết thời hạn lưu của M07-F06 (không họ tên, không số giấy tờ, BR-M07-056), ở lịch sử `EV-24` và ở nhật ký của core. Hồ sơ này vẫn tính vào vướng `KHAI_BAO_CO_DU_LIEU` của GATE-06 khi sửa ngày hệ thống dù không hiện ở ba màn (BR-M07-065): chấp nhận có điều kiện theo hợp đồng 0.4.45, nối PC-4 câu (e) (OQ-M07-038). Cột nội dung vẫn nằm trong bảng tới khi tác vụ nền dọn (BR-M07-067); khi cơ quan có thẩm quyền yêu cầu xem nội dung đã khai báo thì truy xuất ngoài phần mềm (OQ-M07-036). Chờ pháp chế xác nhận cách ẩn này có đủ không (PC-4 câu (e)) [CẦN XÁC NHẬN: OQ-M07-009]. | XF-24 bước 4; EV-24; GAP-23; PC-4; D91 (hợp đồng 0.4.43); R9-07-02 |

#### Luồng
Áp dụng LF-M07-03 cho ba thẻ của màn hình xem. Các luồng riêng:

Luồng nhận EV-24.

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | MOD-03 | Ẩn danh hoá khách thành công (XF-24 bước 3) rồi phát EV-24 vào hộp thư sự kiện, phong bì mang `HotelId` của khách | Giao sau commit, ít nhất một lần |
| 2 | MOD-07 | Nhận EV-24, kiểm `EventId` | Đã xử lý thì bỏ qua (BR-M07-050) |
| 3 | MOD-07 | Tìm mọi hồ sơ có `CustomerId` bằng mã khách và `HotelId` bằng `HotelId` của phong bì | Không có hồ sơ: kết thúc, không đổi gì |
| 4 | MOD-07 | Với mỗi hồ sơ chưa Đã khai báo (hoặc Đã khai báo đã đủ CF-25 năm): đặt `FullName`, `IdentificationCard`, `Note`, `ErrorMessage` về trống, đặt `IsPersonalDataCleared`, `PersonalDataClearedAt`, ghi lịch sử `EV-24`; với hồ sơ Đã khai báo còn trong thời hạn CF-25: giữ nguyên nội dung, chỉ đặt `ErasureRequestedAt` và ghi lịch sử `EV-24` | Hồ sơ đã dọn bị đóng băng (BR-M07-018); hồ sơ Đã khai báo giữ, đóng băng với làm mới và không hiện ở M07-F01, M07-F03, M07-F04 (BR-M07-050, BR-M07-099) |
| 5 | MOD-07 | Xoá file tạm còn hạn của các lô có hồ sơ của khách, ghi `FileDeletedAt` (BR-M07-051) | File không còn; lô và hồ sơ khác giữ nguyên |

Luồng kiểm GATE-11.

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | MOD-03 | Chạy GATE-11 cho một khách (ẩn danh hoá, XF-24 bước 2) hoặc cho từng khách trong hai khách của một lần gộp (XF-29 bước 2) và gọi kiểm tra đã đăng ký của MOD-07 với mã khách và `HotelId` | MOD-07 nhận mã khách, `HotelId` và `Operation` |
| 2 | MOD-07 | Đếm hồ sơ của khách trong khách sạn của lệnh có `IsObsolete` false và `Status` thuộc Sẵn sàng, Đã xuất, Lỗi (BR-M07-052) | Đếm bằng 0: trả danh sách vướng rỗng; hồ sơ Chưa đủ không chặn |
| 3 | MOD-07 | Đếm lớn hơn 0: trả vướng mức Chặn `KHAI_BAO_CHUA_GUI` kèm danh sách hồ sơ (ngày đến, trạng thái) | MOD-03 hiện vướng và chặn ẩn danh hoá |
| 4 | MOD-07 | Khi ẩn danh hoá theo lô hết thời hạn lưu: đếm hồ sơ của khách còn trong thời hạn CF-25 và trả vướng mức Chặn `CON_TRONG_THOI_HAN_LUU` (BR-M07-066) | MOD-03 loại khách khỏi danh sách lô |

Luồng nhận EV-30 (khách được gộp).

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | MOD-03 | Gộp khách thành công (XF-29 bước 3) rồi phát EV-30 vào hộp thư sự kiện, phong bì mang `HotelId` của khách | Giao sau commit, ít nhất một lần |
| 2 | MOD-07 | Nhận EV-30, kiểm `EventId` | Đã xử lý thì bỏ qua (BR-M07-063) |
| 3 | MOD-07 | Tìm mọi hồ sơ có `CustomerId` bằng mã khách bị gộp và `HotelId` bằng `HotelId` của phong bì | Không có hồ sơ: kết thúc, không đổi gì |
| 4 | MOD-07 | Hồ sơ mà phòng-đơn chưa có hồ sơ của khách giữ (mọi `Status`, kể cả Đã khai báo): đổi `CustomerId` sang mã khách giữ, giữ `Status` và mọi cột đã khai, rồi chạy LF-M07-01 cho phòng-đơn để so nội dung với khách giữ | Lịch sử `EV-30`; không tạo hồ sơ mới cho khách giữ; nội dung khác thì `ContentVersion` tăng và hồ sơ Đã khai báo về Chưa đủ để khai báo lại đúng người; MOD-06 không phát EV-19 nên nếu danh sách khách của phòng-đơn chưa đổi thì hồ sơ giữ nguyên tới lần làm mới sau (BR-M07-063) |
| 5 | MOD-07 | Hồ sơ mà phòng-đơn đã có hồ sơ của khách giữ (trùng khoá): không đổi `CustomerId`, đặt `IsObsolete` true; hồ sơ chưa Đã khai báo dọn dữ liệu cá nhân như BR-M07-050, hồ sơ Đã khai báo giữ nguyên văn | Lịch sử `EV-30`; hồ sơ Đã khai báo giữ tới hết CF-25 (BR-M07-063) |

Luồng dọn khi hết thời hạn lưu.

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Hệ thống | Tác vụ nền riêng của MOD-07, chạy ít nhất mỗi 24 giờ, tìm hồ sơ Đã khai báo (có hoặc không có `ErasureRequestedAt`), `IsPersonalDataCleared` false và ngày của `ArrivedAt` cách ngày hệ thống của khách sạn từ `RecordRetentionYears` năm trở lên | Danh sách hồ sơ cần dọn |
| 2 | Hệ thống | Với mỗi hồ sơ: đặt `FullName`, `IdentificationCard`, `Note`, `ErrorMessage` về trống, `IsPersonalDataCleared` true, `PersonalDataClearedAt`, ghi lịch sử `RETENTION` | Hồ sơ bị đóng băng; hồ sơ đã dọn bị bỏ qua ở lần chạy sau (BR-M07-067) |

#### Hậu điều kiện
Sau khi nhận EV-24: hồ sơ chưa Đã khai báo của khách trong khách sạn của sự kiện không còn họ tên, số giấy tờ, ghi chú và thông điệp lỗi, được đóng băng, có dòng lịch sử `EV-24`; hồ sơ Đã khai báo còn trong thời hạn CF-25 giữ nguyên nội dung kèm `ErasureRequestedAt` và dòng lịch sử `EV-24`, không hiện ở M07-F01, M07-F03, M07-F04; file tạm còn hạn của các lô liên quan đã xoá; `Status` cùng những cột kỹ thuật giữ nguyên. Sau khi nhận EV-30: hồ sơ của khách bị gộp đã mang mã khách giữ khi phòng-đơn chưa có hồ sơ của khách giữ (hồ sơ Đã khai báo giữ `Status` khi nội dung cùng, về Chưa đủ khi nội dung khác), hoặc có `IsObsolete` true khi trùng khoá (hồ sơ Đã khai báo giữ nguyên văn). Sau khi tác vụ dọn chạy: hồ sơ Đã khai báo đã hết thời hạn lưu (có hoặc không có `ErasureRequestedAt`) không còn họ tên, số giấy tờ, ghi chú và thông điệp lỗi. Sau kiểm GATE-11: dữ liệu không đổi. Sau khi xem: không dữ liệu nào đổi.

#### Nghiệm thu
AC-M07-001, AC-M07-004, AC-M07-053, AC-M07-054, AC-M07-055, AC-M07-056, AC-M07-057, AC-M07-058, AC-M07-074, AC-M07-075, AC-M07-076, AC-M07-077, AC-M07-128, AC-M07-129, AC-M07-130, AC-M07-131, AC-M07-137.

#### Nguồn
`M12_PhapLyTuanThu.md` mục 1 điểm 3 (NĐ 13/2023, ẩn danh hoá), mục 2 điểm 2; `M11_BaoMat.md` mục 1 điểm 2 (thay bởi D90); QĐ #10, #14; hợp đồng XF-24 bước 2 và 4, GATE-11, EV-24, GAP-23, INV-22, TX-09; từ 0.4.0: CF-25 (thay CF-09 cho hồ sơ khai báo), XF-29 bước 2 và 4, EV-30, TX-20, TX-17, PC-4, PC-6, PC-11; phiếu dòng S3-29, M3-14, M3-15, M3-18, M4-13; D91 (R9-07-01, R9-07-02: EV-30 đổi `CustomerId` của hồ sơ Đã khai báo; hồ sơ có `ErasureRequestedAt` không hiện ở ba màn thường, hợp đồng 0.4.43). Phần dọn bản sao là đề xuất theo GAP-23, chờ luật sư xác nhận.

