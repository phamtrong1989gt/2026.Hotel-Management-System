---
part_of: MOD-14
file: 04_F01_mau-thong-bao.md
kind: function
function: M14-F01
read_first: 00_index.md
also_read: [01_quy-tac-chung.md, 05_du-lieu.md, 07_nghiem-thu_F01.md]
---
## 4. Đặc tả chức năng

### M14-F01 Mẫu thông báo

#### Mục đích
Quản lý mẫu nội dung (tiêu đề và thân thông báo có biến) cho từng loại thông báo và từng kênh. Mẫu dùng chung cho mọi khách sạn (`HotelId` trống) hoặc riêng của một khách sạn tự tuỳ biến. Hệ thống tạo bộ mẫu chung mặc định khi nhận EV-18.

#### Tác nhân và tiền điều kiện
Quản trị viên (thao tác); Hệ thống (tạo bộ mẫu mặc định khi nhận EV-18). Phạm vi `mixed`: chọn Chung hoặc một khách sạn khi vào, chọn rồi không đổi (BR-M14-001). Tiền điều kiện: người dùng đã đăng nhập qua core; khi chọn một khách sạn, khách sạn thuộc tập khách sạn được gán (INV-05). Phạm vi Chung không yêu cầu chọn khách sạn.

#### Hành động và nút

| Mã hành động | Nút hoặc điều khiển | Mô tả | Điều kiện hiển thị hoặc khoá |
|---|---|---|---|
| M14-F01-VIEW | Ô Phạm vi (Chung hoặc tên khách sạn, chọn một lần khi vào); ô tìm nhanh; bộ lọc Loại thông báo, Kênh, Trạng thái (Tất cả, Hoạt động, Ngừng hoạt động); phân trang; tiêu đề cột | Xem, tìm, lọc, sắp xếp danh sách mẫu của phạm vi đã chọn; cột: `Code`, `Name`, `TriggerCode`, `Channel`, `Subject`, `IsActive`, ngày tạo, ngày sửa; ô tìm nhanh khớp khi `Code`, `Name` hoặc `Subject` chứa chuỗi nhập | Luôn hiện |
| M14-F01-ADD | Nút Thêm mới; nút Lưu khi thêm | Mở hộp thoại trống và lưu mẫu mới vào phạm vi đã chọn | Lưu khoá khi form chưa hợp lệ hoặc đang xử lý |
| M14-F01-EDIT | Nút Sửa trên dòng; nút Lưu khi sửa; công tắc Hoạt động | Sửa mẫu, đổi trạng thái hoạt động | Lưu khoá khi form chưa hợp lệ hoặc đang xử lý; ô `Code`, `TriggerCode` và `Channel` chỉ đọc khi sửa (BR-M14-010, BR-M14-106) |
| M14-F01-DELETE | Nút Xoá trong hộp thoại sửa | Xoá mẫu không hoạt động và chưa được tham chiếu | Chỉ hiện khi sửa; khoá khi đang xử lý; chặn khi mẫu đang hoạt động hoặc đã được tham chiếu (BR-M14-015) |
| M14-F01-PREVIEW | Nút Xem trước trong hộp thoại thêm và sửa | Hiện Subject và nội dung đã thay biến bằng giá trị xem trước cố định; không gửi, không ghi nhật ký gửi | Khoá khi `TriggerCode`, `Channel` hoặc `BodyTemplate` chưa nhập |
| M14-F01-COPY_SHARED | Nút Tạo bản riêng từ mẫu chung; hộp thoại chọn mẫu chung; nút Tạo | Chép một mẫu chung được chọn thành mẫu riêng của khách sạn đang chọn | Chỉ hiện khi phạm vi là một khách sạn; nút Tạo khoá khi chưa chọn mẫu |
| - | Danh sách biến cho phép trong hộp thoại thêm và sửa | Hiện các biến cho phép của `TriggerCode` đã chọn; bấm một biến để chèn vào ô đang nhập | Luôn hiện trong hộp thoại |
| - | Nút Đóng | Đóng hộp thoại không lưu | Luôn hiện trong hộp thoại |
| - | Biểu tượng hợp lệ | Báo đã nhập đủ hoặc chưa đủ thông tin | Luôn hiện trong hộp thoại |

#### Trường dữ liệu

| Trường | Kiểu | Bắt buộc | Giới hạn | Mặc định | Quy tắc |
|---|---|---|---|---|---|
| `Id` | int, tự tăng | có | - | tự sinh | Không nhập |
| `HotelId` | int, tham chiếu `Hotel.Id` | không | trống là mẫu chung; không đổi sau khi tạo | phạm vi đã chọn khi vào | BR-M14-001 |
| `Code` | nvarchar | có | từ 1 đến 50 ký tự, chỉ chữ hoa, số, gạch dưới; không đổi sau khi tạo | - | BR-M14-008, BR-M14-106 |
| `Name` | nvarchar | có | tối đa 200 ký tự | - | BR-M14-009 |
| `TriggerCode` | nvarchar | có | một trong mười bốn giá trị của danh mục loại thông báo; không đổi sau khi tạo | - | BR-M14-005, BR-M14-010 |
| `Channel` | tinyint | có | 0 Email; 1 SMS; 2 Internal; thuộc kênh cho phép của `TriggerCode`; không đổi sau khi tạo | - | BR-M14-004, BR-M14-010 |
| `Subject` | nvarchar | không | tối đa 200 ký tự, một dòng, không ký tự điều khiển; bắt buộc khi `Channel` là Email hoặc Internal; để trống khi SMS | trống | BR-M14-011, BR-M14-013, BR-M14-106 |
| `BodyTemplate` | nvarchar | có | tối đa 20000 ký tự khi Email, 500 ký tự khi SMS, 2000 ký tự khi Internal; văn bản thuần | - | BR-M14-012, BR-M14-013, BR-M14-106 |
| `IsActive` | bit | có | true hoặc false | true | BR-M14-014 |
| `RowVersion` | rowversion | có | đổi sau mỗi lần lưu; không hiển thị, không nhập | tự sinh | BR-M14-106 |
| `CreatedDate` | datetime2 | có | giờ UTC+7 | thời điểm tạo | BR-M14-002, BR-M14-003 |
| `CreatedUser` | int, mã người dùng của core | có | - | người dùng đang đăng nhập | BR-M14-003 |
| `UpdatedDate` | datetime2 | không | giờ UTC+7 | trống | BR-M14-002, BR-M14-003 |
| `UpdatedUser` | int, mã người dùng của core | không | - | trống | BR-M14-003 |

#### Quy tắc áp dụng
Quy tắc chung: BR-M14-001, BR-M14-002, BR-M14-003, BR-M14-004, BR-M14-005, BR-M14-006, BR-M14-007.

| Mã | Từ khoá | Quy tắc | Nguồn |
|---|---|---|---|
| BR-M14-008 | PHẢI | `Code` bắt buộc, tối đa 50 ký tự, duy nhất trong phạm vi `HotelId`: các mẫu chung (`HotelId` trống) là một phạm vi, mẫu của mỗi khách sạn là một phạm vi. So sánh không phân biệt hoa thường, bỏ khoảng trắng đầu và cuối, tính cả mẫu không hoạt động. Mẫu chung và mẫu của một khách sạn được cùng `Code`. `Code` được chuẩn hoá và kiểm định dạng theo BR-M14-106 trước khi so sánh. Trùng thì từ chối lưu, hiện lỗi "Mã đã tồn tại" dưới ô `Code` và không ghi dữ liệu. `Code` do người viết bổ sung để khởi tạo lặp lại được; nguồn cũ không có cột này [CẦN XÁC NHẬN: OQ-M14-011]. | INV-10; CR-10; DB Phần B.8 |
| BR-M14-009 | PHẢI | `Name` bắt buộc, tối đa 200 ký tự. `Name` KHÔNG duy nhất: hai mẫu khác kênh được cùng tên. | DB Phần B.8 (cột bổ sung, OQ-M14-011) |
| BR-M14-010 | PHẢI | `TriggerCode` và `Channel` chọn khi thêm và KHÔNG ĐƯỢC đổi khi sửa, vì quy tắc và nhật ký dựa vào hai giá trị này; `Code` cũng KHÔNG ĐƯỢC đổi khi sửa (BR-M14-106). `Channel` PHẢI thuộc kênh cho phép của `TriggerCode` ở bảng danh mục loại thông báo; sai thì chặn lưu, hiện "Loại thông báo này không dùng kênh đã chọn". | DB Phần B.8; BR-M14-005 |
| BR-M14-011 | PHẢI | `Subject` bắt buộc và tối đa 200 ký tự khi `Channel` là Email hoặc Internal (Internal dùng làm tiêu đề cảnh báo). Ô `Subject` bị khoá và PHẢI để trống khi `Channel` là SMS. | DB Phần B.8 (`Subject` chỉ dùng khi Channel là Email) |
| BR-M14-012 | PHẢI | `BodyTemplate` bắt buộc; là văn bản thuần, không HTML; tối đa 20000 ký tự khi Email, 500 ký tự khi SMS, 2000 ký tự khi Internal. Vượt giới hạn thì nút Lưu khoá [CẦN XÁC NHẬN: OQ-M14-012]. | DB Phần B.8 (`BodyTemplate` nvarchar(max)) |
| BR-M14-013 | PHẢI | Mọi biến dạng `{{Tên}}` trong `Subject` và `BodyTemplate` PHẢI nằm trong danh sách biến cho phép của `TriggerCode` ở mục 3. Có biến ngoài danh sách, hoặc `{{` không có `}}` đóng, thì chặn lưu và hiện "Mẫu có biến không hợp lệ: [danh sách biến sai]". | DB Phần B.8; BR-M14-006 |
| BR-M14-014 | PHẢI | `IsActive` mặc định true khi thêm. Tắt một mẫu đang được quy tắc hoạt động tham chiếu thì CÓ THỂ lưu sau khi hộp thoại cảnh báo nêu số quy tắc hoạt động đang dùng mẫu; từ lúc lưu, thông báo dùng mẫu đó bị bỏ qua với `MAU_KHONG_HOAT_DONG`. | CR-07; M19 mục 4 |
| BR-M14-015 | PHẢI | Xoá mẫu: chặn khi `IsActive` true, thông điệp "Mẫu đang hoạt động. Ngừng hoạt động trước khi xoá."; chặn khi còn dòng `NotificationRule` hoặc `NotificationLog` tham chiếu `TemplateId` (đếm bằng DC-12), thông điệp "Không thể xoá vì đã có N bản ghi khác sử dụng" với N là số đếm được (mẫu chung đếm tham chiếu ở mọi khách sạn theo ngoại lệ bản dùng chung của INV-05; N là tổng và thông điệp không nêu khách sạn nào); các trường hợp còn lại xoá thật sau hộp thoại xác nhận. | M19 mục 4; DB Phần D; DC-12; INV-10 |
| BR-M14-016 | PHẢI | Xem trước dựng `Subject` và `BodyTemplate` bằng giá trị xem trước cố định của từng biến (bảng ở mục 3), theo cách định dạng của BR-M14-050. Xem trước KHÔNG đọc dữ liệu thật, KHÔNG gửi, KHÔNG ghi `NotificationLog`. | BR-M14-050 |
| BR-M14-017 | PHẢI | Tạo bản riêng từ mẫu chung (chỉ khi phạm vi là một khách sạn): chép `Code`, `Name`, `TriggerCode`, `Channel`, `Subject`, `BodyTemplate` của mẫu chung được chọn thành mẫu mới có `HotelId` là khách sạn đang chọn và `IsActive` true. Khách sạn đã có mẫu cùng `Code` thì chặn, hiện "Khách sạn đã có mẫu mã [Code]". Mẫu mới chỉ có hiệu lực khi một quy tắc riêng của khách sạn tham chiếu nó (BR-M14-022). | DB Phần B.8 (`HotelId` có giá trị là khách sạn tự tuỳ biến) |
| BR-M14-018 | PHẢI | Khi sửa hoặc tắt mẫu chung (`HotelId` trống), hộp thoại cảnh báo "Mẫu chung: thay đổi áp dụng cho mọi khách sạn đang dùng mẫu này" và chỉ lưu sau khi người dùng xác nhận. | DB Phần B.8; BR-M14-001 |
| BR-M14-019 | PHẢI | Khi nhận EV-18 (LF-M14-12), MOD-14 tạo các mẫu chung và quy tắc chung còn thiếu trong bảng dữ liệu khởi tạo ở mục 5 (mười bảy mẫu, mười bảy quy tắc): tìm mẫu theo `Code`, tìm quy tắc theo (`TriggerCode`, `Channel`) trước khi tạo (CR-10). Bản đã có KHÔNG bị sửa. Việc làm khi nhận EV-18 đúng như hợp đồng ghi ở XF-01 bước 9 và ở EV-18 (D89): tạo bộ mẫu và quy tắc chung còn thiếu, nên khách sạn mới chỉ cần cấu hình nhà cung cấp gửi. Mặc định kênh theo hợp đồng 0.4.46 (D93, BR-M14-004): quy tắc chung kênh SMS tạo sẵn không hoạt động, quy tắc chung kênh Email hoạt động trừ `BIRTHDAY_GREETING` và `EV-20`; vì `EV-03` từng chỉ có mẫu SMS nên bảng thêm mẫu Email chào mừng `TPL_WELCOME_CHECKIN_EMAIL` [CẦN XÁC NHẬN: OQ-M14-050]. Hàm tạo KHÔNG sửa bản đã có, nên cơ sở dữ liệu đã có quy tắc `EV-03` SMS hoạt động giữ nguyên quy tắc đó. Khi triển khai bản 0.6 (thêm `EV-10`), bản 0.7 (thêm `EV-32`), bản 0.9 (thêm hai mẫu và hai quy tắc SMS của nhóm giao dịch) và bản 0.15 (thêm mẫu và quy tắc Email chào mừng của `EV-03`), hàm tạo còn thiếu này chạy một lần cho phạm vi chung, không đợi EV-18, để thêm mẫu và quy tắc chung còn thiếu vào cơ sở dữ liệu đã có. MOD-14 KHÔNG tạo mẫu, quy tắc hay cấu hình nhà cung cấp riêng cho khách sạn mới [CẦN XÁC NHẬN: OQ-M14-010]. Hành vi với dòng mặc định đã bị xoá và `CreatedUser` của bản ghi nạp: BR-M14-110. | EV-18; XF-01 bước 9; CR-10; QĐ #35; D89 |
| BR-M14-078 | NÊN | Mẫu thuộc nhóm nhắc và tiếp thị (`TriggerCode` `EV-03`, `CHECKIN_REMINDER`, `CHECKOUT_REMINDER`, `BIRTHDAY_GREETING`) NÊN có biến `{{OptOutText}}` trong `BodyTemplate`. Lưu mẫu của bốn loại này khi `BodyTemplate` không có `{{OptOutText}}` thì hiện cảnh báo "Mẫu nhắc và tiếp thị nên có {{OptOutText}} (hướng dẫn từ chối nhận thông báo)" và chỉ lưu sau khi người dùng xác nhận; không chặn. Các loại khác không có biến này trong danh sách biến cho phép (BR-M14-013). Giá trị của biến theo bảng nguồn dữ liệu ở mục 3; dữ liệu khởi tạo của bốn loại đều có biến này. Nội dung hướng dẫn từ chối và cách xử lý trả lời từ chối qua SMS chờ pháp chế [CẦN XÁC NHẬN: OQ-M14-022]. | GAP-12; XF-17 bước 1; mục 14 hợp đồng (PC-5) |
| BR-M14-106 | PHẢI | Nhập liệu mẫu và sửa đồng thời: (a) `Code` bỏ khoảng trắng hai đầu và đổi sang chữ hoa trước khi kiểm, chỉ gồm chữ hoa A đến Z, số 0 đến 9 và gạch dưới, từ 1 đến 50 ký tự; trống hoặc sai thì hiện "Mã không được trống, tối đa 50 ký tự, chỉ gồm chữ hoa, số, gạch dưới"; `Code` KHÔNG ĐƯỢC đổi khi sửa vì hàm khởi tạo ở BR-M14-019 tìm mẫu theo `Code` (đổi tên sẽ tạo bản trùng); (b) `Subject` là một dòng, không có xuống dòng và ký tự điều khiển; khi bắt buộc mà trống hoặc quá 200 ký tự thì hiện "Tiêu đề không được trống, không xuống dòng, tối đa 200 ký tự"; (c) `BodyTemplate` đếm theo ký tự Unicode, không kiểm thẻ HTML (gửi nguyên văn); trống hoặc vượt giới hạn của kênh thì hiện "Nội dung không được trống và tối đa [N] ký tự"; (d) biến `{{Tên}}` phân biệt chữ hoa chữ thường, không cho khoảng trắng trong ngoặc; `}}` đứng riêng và `{{` không đóng bị chặn cùng thông điệp của BR-M14-013; (e) mẫu có cột `RowVersion` đổi sau mỗi lần lưu: lúc Lưu so với `RowVersion` đã nạp ở bước 1 của luồng sửa, lệch thì chặn và hiện "Mẫu đã bị người khác sửa, hãy nạp lại", không ghi đè; (f) giai đoạn 1 không lưu phiên bản cũ của mẫu: lần thử lại dựng bằng mẫu hiện hành nên chữ có thể khác lần gửi đầu, và không tra lại được nội dung khách đã nhận [CẦN XÁC NHẬN: OQ-M14-040]. | INV-10; BR-M14-013; D89; CR-01 |
| BR-M14-110 | PHẢI | Bản ghi mặc định do hàm khởi tạo (BR-M14-019, LF-M14-12) tạo ra. (a) Hàm tạo tìm theo mã nên mẫu chung hoặc quy tắc chung mặc định đã bị xoá thật sẽ được tạo lại ở lần nhận EV-18 kế tiếp (khi có khách sạn mới) hoặc ở lần chạy hàm tạo khi triển khai bản mới; MOD-14 chấp nhận hành vi này và KHÔNG thêm bảng ghi nhận dòng đã tạo (hợp đồng 0.4.41 không bắt buộc cách ghi nhận ở CR-10). Muốn ngừng dùng một mẫu hay quy tắc mặc định thì tắt `IsActive` thay vì xoá: hộp xác nhận xoá (BR-M14-015) một mẫu chung hoặc quy tắc chung có `Code` hoặc (`TriggerCode`, `Channel`) thuộc bảng dữ liệu khởi tạo ở mục 5 thêm dòng "Mẫu hoặc quy tắc mặc định sẽ được tạo lại khi có khách sạn mới hoặc khi triển khai bản mới; muốn ngừng dùng hãy tắt hoạt động"; mẫu và quy tắc riêng của khách sạn, hoặc không thuộc bảng khởi tạo, không có dòng này. (b) Bản ghi do hàm tạo ghi có `CreatedUser` và `UpdatedUser` là người dùng hệ thống do core cấp, hoặc trống nếu core chưa cấp (ngoại lệ có tên của DC-07, yêu cầu CO-6 ở mục 14 của hợp đồng 0.4.41); hàm tạo KHÔNG sửa bản đã có nên không đổi `UpdatedUser` của bản mà khách sạn đã sửa [CẦN XÁC NHẬN: OQ-M14-041]. | EV-18; CR-10; DC-07; XF-01 bước 9; D89 |
| BR-M14-116 | PHẢI | Biến `{{BookingTerms}}` in điều khoản chung và chính sách huỷ (CF-49, hợp đồng 0.4.46, D93): (a) biến chỉ nằm trong danh sách biến cho phép của `TriggerCode` `EV-01` và chỉ dùng trong `BodyTemplate` của mẫu kênh Email; có biến này ở `Subject`, ở mẫu kênh SMS hoặc ở mẫu của loại thông báo khác thì chặn lưu theo BR-M14-013 với thông điệp "Mẫu có biến không hợp lệ: [danh sách biến sai]", vì điều khoản dài tới 2.000 ký tự không vừa giới hạn 500 ký tự của SMS; (b) khi dựng, giá trị là `Hotel.BookingTerms` của khách sạn của đơn, đọc qua VW-07 tại lúc dựng và in nguyên văn: giữ các dòng xuống hàng (đổi cặp CR LF thành một xuống dòng), vẫn bỏ ký tự điều khiển khác; đây là ngoại lệ có tên của BR-M14-099 điểm (a) vì biến không nằm ở `Subject` nên không chèn được tiêu đề thư; (c) `Hotel.BookingTerms` trống thì biến dựng ra chuỗi rỗng, không phải biến bắt buộc nên không ghi Failed `KHONG_DOC_DUOC_DU_LIEU` (BR-M14-099 điểm (b)) và thư vẫn gửi; (d) mẫu chung `TPL_BOOKING_CONFIRMED_EMAIL` đặt biến ở cuối thư, mẫu SMS của `EV-01` không có biến; (e) khách sạn đổi điều khoản sau khi gửi thì thư đã gửi giữ nguyên, thử lại và Gửi lại dựng bằng điều khoản hiện hành (cùng cách của BR-M14-106 điểm (f)); (f) thông báo `EV-20` KHÔNG in điều khoản [CẦN XÁC NHẬN: OQ-M14-051]. | CF-49; VW-07; BR-M14-013; BR-M14-099; D93 |

#### Luồng
Phần xử lý EV-18 áp dụng LF-M14-12. Luồng riêng của chức năng:

Luồng xem danh sách mẫu.

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Người dùng | Mở chức năng và chọn phạm vi Chung hoặc một khách sạn | Hệ thống hiện trang đầu của danh sách mẫu thuộc phạm vi, sắp xếp ngày tạo mới nhất trước |
| 2 | Người dùng | Nhập chuỗi vào ô tìm nhanh | Danh sách chỉ còn mẫu có `Code`, `Name` hoặc `Subject` chứa chuỗi nhập |
| 3 | Người dùng | Chọn bộ lọc Loại thông báo, Kênh, Trạng thái | Danh sách chỉ còn mẫu khớp mọi bộ lọc đã chọn |
| 4 | Người dùng | Đổi trang, đổi số dòng, hoặc bấm tiêu đề cột | Danh sách tải lại theo trang và thứ tự sắp xếp mới |

Luồng thêm mẫu.

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Người dùng | Bấm Thêm mới | Hộp thoại trống mở; công tắc Hoạt động bật; `HotelId` là phạm vi đã chọn |
| 2 | Người dùng | Chọn `TriggerCode` rồi `Channel` | Danh sách `Channel` chỉ còn kênh cho phép của `TriggerCode` (BR-M14-010); danh sách biến cho phép hiện theo `TriggerCode`; ô `Subject` khoá khi chọn SMS (BR-M14-011) |
| 3 | Người dùng | Nhập `Code`, `Name`, `Subject`, `BodyTemplate`; bấm Xem trước nếu cần | Biểu tượng hợp lệ báo đủ hoặc thiếu; nút Lưu khoá khi form chưa hợp lệ |
| 4 | Người dùng | Bấm Lưu | Hệ thống kiểm `Code` trùng (BR-M14-008), độ dài (BR-M14-012), biến hợp lệ (BR-M14-013) |
| 5 | Hệ thống | Có lỗi | Hiện lỗi dưới ô sai, giữ hộp thoại, không ghi |
| 6 | Hệ thống | Hợp lệ | Ghi mẫu, điền `CreatedDate` và `CreatedUser`; core ghi nhật ký thao tác (BR-M14-003); đóng hộp thoại và nạp lại danh sách |

Luồng sửa mẫu.

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Người dùng | Bấm Sửa trên một dòng | Hệ thống nạp lại mẫu mới nhất theo `Id` (kèm `RowVersion`) rồi mở hộp thoại; mẫu không còn hoặc thuộc khách sạn khác báo "Dữ liệu không tồn tại"; `Code`, `TriggerCode` và `Channel` chỉ đọc |
| 2 | Người dùng | Đổi trường rồi bấm Lưu | Hệ thống kiểm như luồng thêm; so `RowVersion` đã nạp với giá trị hiện tại, lệch thì chặn "Mẫu đã bị người khác sửa, hãy nạp lại" (BR-M14-106) |
| 3 | Hệ thống | Mẫu chung (`HotelId` trống) | Hiện cảnh báo của BR-M14-018 và chờ xác nhận |
| 4 | Hệ thống | Tắt mẫu đang được quy tắc hoạt động tham chiếu | Hiện cảnh báo nêu số quy tắc (BR-M14-014) và chờ xác nhận |
| 5 | Hệ thống | Hợp lệ và đã xác nhận | Ghi mẫu, điền `UpdatedDate` và `UpdatedUser`; core ghi nhật ký trước và sau; đóng hộp thoại và nạp lại danh sách |

Luồng xoá mẫu.

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Người dùng | Bấm Xoá trong hộp thoại sửa | Hệ thống kiểm `IsActive` và đếm tham chiếu (BR-M14-015) |
| 2 | Hệ thống | `IsActive` true | Chặn, hiện "Mẫu đang hoạt động. Ngừng hoạt động trước khi xoá." |
| 3 | Hệ thống | Có tham chiếu | Chặn, hiện "Không thể xoá vì đã có N bản ghi khác sử dụng" |
| 4 | Hệ thống | Không bị chặn | Hiện hộp thoại xác nhận xoá |
| 5 | Người dùng | Xác nhận | Xoá thật; core ghi nhật ký; đóng hộp thoại và nạp lại danh sách |
| 6 | Người dùng | Từ chối ở hộp thoại xác nhận | Không xoá, giữ hộp thoại sửa |

Luồng xem trước mẫu.

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Người dùng | Bấm Xem trước | Hệ thống kiểm biến hợp lệ (BR-M14-013) |
| 2 | Hệ thống | Có biến sai | Hiện lỗi như khi lưu, không dựng |
| 3 | Hệ thống | Hợp lệ | Hiện Subject và nội dung với giá trị xem trước của từng biến (BR-M14-016); không gửi, không ghi nhật ký |

Luồng tạo bản riêng từ mẫu chung.

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Người dùng | Ở phạm vi một khách sạn, bấm Tạo bản riêng từ mẫu chung | Hộp thoại liệt kê mẫu chung đang có với cột `Code`, `Name`, `TriggerCode`, `Channel` |
| 2 | Người dùng | Chọn một mẫu rồi bấm Tạo | Hệ thống kiểm khách sạn chưa có mẫu cùng `Code` (BR-M14-017) |
| 3 | Hệ thống | Đã có mẫu cùng `Code` | Chặn, hiện "Khách sạn đã có mẫu mã [Code]" |
| 4 | Hệ thống | Chưa có | Ghi mẫu mới với `HotelId` là khách sạn đang chọn; core ghi nhật ký; mở hộp thoại sửa mẫu mới |

#### Hậu điều kiện
Sau thêm hoặc sửa thành công: mẫu có trong danh sách với giá trị vừa lưu; core có nhật ký trước và sau. Sau xoá thành công: mẫu không còn. Sau xem trước: không dữ liệu nào đổi. Sau EV-18: bộ mẫu chung mặc định có đủ mười sáu mẫu, mẫu đã có giữ nguyên.

#### Nghiệm thu
AC-M14-001, AC-M14-002, AC-M14-003, AC-M14-004, AC-M14-005, AC-M14-006, AC-M14-007, AC-M14-008, AC-M14-009, AC-M14-010, AC-M14-011, AC-M14-012, AC-M14-013, AC-M14-014, AC-M14-015, AC-M14-016, AC-M14-017, AC-M14-018, AC-M14-019, AC-M14-020, AC-M14-021, AC-M14-081, AC-M14-117, AC-M14-118, AC-M14-123, AC-M14-124, AC-M14-125, AC-M14-157, AC-M14-163, AC-M14-177, AC-M14-178.

#### Nguồn
`M19_ThongBaoTuDong.md` mục 2, 3, 4; DB Phần B.8 (`NotificationTemplate`), Phần C Nguyên tắc 1 và 2, Phần D, Phần E (`ENotificationChannel`, `ENotificationEventType`); `M16_OnboardingHotelMoi.md` mục 3 bước 15; QĐ #35; EV-18; CR-10; hợp đồng 0.4.40 (D89): XF-01 bước 9, EV-18, INV-05.

