---
id: F-07-07
name: Danh sách khách lưu trú giao cơ quan công an
module: StayDeclaration
module_no: 7
actor: LE_TAN — Lễ tân
trang_thai: chot
ma: chua-sinh
sources: [16_NEW_BusinessFlow §2.6 §4, doc/modules/MOD-07_khai-bao-luu-tru/04_F07_danh-sach-khach-luu-tru-giao-cong-an.md, doc/modules/MOD-07_khai-bao-luu-tru/01_quy-tac-chung.md, doc/modules/MOD-07_khai-bao-luu-tru/05_du-lieu.md, doc/modules/MOD-07_khai-bao-luu-tru/07_nghiem-thu_F07.md, A-09, A-10, A-15, A-36, A-58, A-59, A-67, A-70, Q-29, Q-62, Q-63, D12, D13, D21, D23, D32, D75, D84, D88, D90, D91, VW-01, VW-03, VW-07, VW-09, VW-10, VW-18, VW-21, CR-04, CR-11, CR-13, CR-14, DC-01, DC-07, DC-14, INV-05, INV-37, GAP-24, PC-1, PC-2, OQ-M07-020, OQ-M07-022, OQ-M07-023, OQ-M07-024, OQ-M07-025, OQ-M07-027, OQ-M07-028]
tables:
  - sql-table/StayDeclaration.sql | chi-doc
  - sql-table/StayDeclarationSetting.sql | chi-doc
  - sql-table/ReservationRoom.sql | chi-doc
  - sql-table/ReservationRoomCustomer.sql | chi-doc
  - sql-table/Customer.sql | chi-doc
  - sql-table/Room.sql | chi-doc
  - sql-table/Hotel.sql | chi-doc
  - sql-table/TimeSystem.sql | chi-doc
enums: [EStayDeclarationStatus, EIdentificationType, ESex, EReservationRoomStatus]
open: []
---

# F-07-07 — Danh sách khách lưu trú giao cơ quan công an

## Mục tiêu
Lập danh sách khách đang lưu trú hoặc đã lưu trú trong một ngày hoặc một khoảng ngày để lễ tân (hoặc quản lý) giao cho cơ quan công an khi kiểm tra: xem trên màn hình, xuất Excel và in. Khác F-07-02 (xuất file khai báo cho cổng dịch vụ công), đây là báo cáo chỉ đọc theo yêu cầu của cơ quan có thẩm quyền, không đổi trạng thái khai báo của hồ sơ nào; số giấy tờ hiện nguyên văn cho người core cho vào màn đó (D90).

Chức năng thuộc §4 của tệp luồng `16_NEW_BusinessFlow.md` ("Danh sách khách lưu trú giao cơ quan công an: xem, xuất, in", tác nhân `LE_TAN`; "Đọc / xuất theo yêu cầu của cơ quan có thẩm quyền, có nhật ký nhưng không đổi hồ sơ khai báo"): **không phải key** (A-36, Q-29). Có ba thao tác đọc, mỗi thao tác có nhật ký thao tác của lõi: Xem, Xuất Excel, In.

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO, đang mở một khách sạn (A-10) và có quyền xem; có thêm quyền xuất hoặc in khi dùng nút tương ứng (ba quyền khai `default: deny`, giai đoạn 1 luồng phẳng nên vai trò quản trị có đủ, A-09, D12).
- Khách sạn có ngày hệ thống (MOD-11, VW-01, bảng `TimeSystem`) để làm giá trị mặc định của bộ lọc ngày; chưa có thì ô ngày trống và nút Xem khoá cho tới khi nhập ngày.
- Dữ liệu phòng-đơn (MOD-06, VW-03, VW-21), khách (MOD-03, VW-09, VW-18), quốc tịch (VW-10), phòng và khách sạn (MOD-02, VW-07) đọc qua khung nhìn của module chủ; hồ sơ khai báo (`StayDeclaration`) đã lập bởi F-07-01. Chức năng không tạo hồ sơ còn thiếu.

## Luồng chính
**Xem danh sách** (M07-F07-VIEW)
1. Người dùng mở chức năng với khách sạn đang mở: hiện bộ lọc mặc định (kiểu Một ngày, ngày hệ thống), chưa chạy.
2. Chọn kiểu lọc ngày, ngày hoặc khoảng ngày, quốc tịch, trạng thái khai báo, số phòng, số dòng mỗi trang; bấm Xem. Khoảng ngày quá 31 ngày thì báo "Khoảng ngày tối đa 31 ngày" và không chạy.
3. Máy chủ kiểm quyền xem và ghi một dòng nhật ký thao tác của lõi (xong mới trả dữ liệu; ghi lỗi thì hiện "Không ghi được nhật ký thao tác, vui lòng thử lại." và không trả danh sách).
4. Đọc phòng-đơn Checkin và Checkout của khách sạn giao khoảng ngày lọc (VW-03), khách theo phòng-đơn (VW-21) cùng khoảng ngày giao, bỏ khách đã rời phòng trước ngày đầu khoảng lọc.
5. Đọc khách (VW-09, theo lô tối đa 100 mã, tám cột) và loại, số giấy tờ của khách của trang (VW-18, một lệnh theo lô), quốc tịch (VW-10), số phòng (VW-07), hồ sơ khai báo cùng (`HotelId`, phòng-đơn, khách); ghép dòng, lọc quốc tịch, trạng thái khai báo, số phòng, sắp xếp, đánh STT, đếm tổng, trả trang. Không có dòng: "Không có khách lưu trú trong khoảng ngày đã chọn."
6. Đổi trang hoặc số dòng: tải lại trang và đọc lại VW-18 cho khách của trang mới; không ghi thêm nhật ký.

**Xuất Excel và In** (M07-F07-EXPORT, M07-F07-PRINT)
1. Người dùng bấm `Xuất Excel` hoặc `In` sau khi đã Xem (chạy ngay, không có hộp thoại).
2. Máy chủ kiểm quyền xuất hoặc in và số dòng của kết quả lọc từ 1 đến 5.000 (vượt thì "Kết quả vượt 5.000 dòng, hãy thu hẹp bộ lọc", dừng, không đọc VW-18, không ghi nhật ký của hành động đó); ghi một dòng nhật ký thao tác; lỗi ghi thì không tạo tệp, không mở bản in.
3. Chạy lại truy vấn như bước 4 đến 5 của luồng Xem nhưng lấy MỌI dòng (VW-09 theo lô 100 mã, VW-18 một lệnh cho mọi khách); lỗi đọc thì không tạo tệp và hiện thông điệp tương ứng.
4. Xuất: dựng tệp `.xlsx` trả về trình duyệt. In: dựng trang in và mở bản xem trước in của trình duyệt. Máy chủ không lưu tệp.

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-07-07-1 | Chức năng không phải key quy trình: thuộc §4 của tệp luồng (đọc và xuất theo yêu cầu của cơ quan có thẩm quyền, có nhật ký, không đổi hồ sơ khai báo). Tác nhân của tệp luồng là Lễ tân; SRS cho cả Quản lý khách sạn dùng, theo luồng phẳng (D12) Quản lý dùng được. | 16_NEW_BusinessFlow §4, A-36, Q-29, D12 [AI đề xuất phần Quản lý] |
| R-07-07-2 | Xem, Xuất Excel và In chỉ đọc: KHÔNG tạo, sửa hay xoá dòng của bốn bảng MOD-07 hoặc của module khác; KHÔNG đổi `Status` hay `ContentVersion` của hồ sơ; KHÔNG ghi `StayDeclarationHistory`; KHÔNG phát sự kiện; KHÔNG dùng `RequestId` (BR-M07-009 chỉ áp cho lệnh ghi). Việc ghi duy nhất là nhật ký thao tác của lõi. | BR-M07-073, BR-M07-009, A-36 |
| R-07-07-3 | Tệp Excel và bản in được dựng ngay khi bấm và trả về người dùng trong cùng yêu cầu; máy chủ KHÔNG lưu tệp và KHÔNG giữ bản sao danh sách hay số giấy tờ giữa hai yêu cầu, kể cả trong bộ nhớ đệm; phản hồi đặt không cho đệm ở trình duyệt và proxy [AI đề xuất]. | BR-M07-073, D84, D90 |
| R-07-07-4 | Mỗi lần chỉ xem MỘT khách sạn (khách sạn đang mở), không có báo cáo tổng hợp nhiều khách sạn; lệnh mang `HotelId` khác khách sạn đang mở bị từ chối, không trả dòng nào của khách sạn khác. Mọi lần đọc VW-09, VW-18, VW-10 kèm `HotelId` của khách sạn đó; hồ sơ khai báo chỉ trỏ tới khách cùng khách sạn. SRS bắt chọn khách sạn khi vào rồi khoá (D13); theo A-10 client gửi khách sạn đang mở. | BR-M07-001, BR-M07-073, D21, D75, INV-05, INV-37, A-10 |
| R-07-07-5 | Danh sách có MỘT dòng cho mỗi cặp (phòng-đơn, khách đang gán) với phòng-đơn `Status` Checkin hoặc Checkout (VW-03) mà khoảng [ngày nhận, ngày trả) giao khoảng ngày lọc theo quy ước của VW-03: hai đầu của khoảng lọc tính cả; phòng-đơn có ngày nhận bằng ngày trả giao khi ngày nhận nằm trong khoảng lọc. Phòng-đơn Booked, Cancel, NoShow và `Status` thêm sau chưa khai nhóm (CR-11) KHÔNG vào danh sách. | BR-M07-074, VW-03, CR-11, AC-M07-094 |
| R-07-07-6 | Khách đọc từ VW-21 lọc cùng khoảng ngày giao và `Status` Checkin, Checkout; khách có `CheckOutTime` riêng mà ngày đồng hồ UTC+7 của nó trước ngày đầu khoảng lọc (khách đã rời phòng trước khoảng lọc) KHÔNG hiện. Khách ở hai phòng-đơn khác nhau trong khoảng lọc hiện hai dòng. | BR-M07-074, VW-21, AC-M07-095 |
| R-07-07-7 | Phòng-đơn đã Check-in mà chưa gán khách KHÔNG có dòng (danh sách chỉ gồm khách; phòng-đơn chưa có khách được nhắc ở F-07-04). | BR-M07-074, OQ-M07-028 [CẦN XÁC NHẬN] |
| R-07-07-8 | Phòng-đơn trả phòng sáng ngày D không giao ngày D (khoảng [ngày nhận, ngày trả)) nên không nằm trong danh sách ngày D; muốn thấy khách vừa trả phòng thì chọn Khoảng ngày gồm cả ngày D trừ 1. | BR-M07-074, VW-03, OQ-M07-027 [CẦN XÁC NHẬN] |
| R-07-07-9 | Thứ tự cố định: số phòng tăng dần theo thứ tự tự nhiên (phòng 2 trước phòng 10 và phòng 201), rồi họ tên tăng dần theo bảng chữ cái tiếng Việt, rồi mã khách tăng dần; tiêu đề cột KHÔNG sắp xếp được. STT đánh từ 1 liên tục trên toàn kết quả, không đánh lại theo trang. Dòng Tổng số khách bằng số dòng của toàn kết quả đang lọc, không chỉ trang đang xem. | BR-M07-074, AC-M07-095, AC-M07-097 |
| R-07-07-10 | Bộ lọc mặc định: Kiểu lọc ngày Một ngày; Ngày lưu trú, Từ ngày và Đến ngày bằng ngày hệ thống (VW-01); Quốc tịch Tất cả; Trạng thái khai báo Tất cả; Số phòng trống; 50 dòng mỗi trang (chọn 20, 50 hoặc 100). Khách sạn chưa có ngày hệ thống thì ô ngày trống và nút Xem khoá. Nút `Đặt lại bộ lọc` đưa mọi ô về mặc định và không chạy lại. | BR-M07-075, VW-01, AC-M07-096 |
| R-07-07-11 | Kiểu Khoảng ngày: Từ ngày không sau Đến ngày và số ngày tính cả hai đầu tối đa 31; vượt thì báo "Khoảng ngày tối đa 31 ngày" và không chạy. Nút Xem khoá khi ô ngày đang dùng trống, khi Từ ngày sau Đến ngày hoặc khi đang chạy. | BR-M07-075, AC-M07-096 |
| R-07-07-12 | Bộ lọc Quốc tịch: Trong nước là khách có quốc tịch nội tệ (`Nationality.IsMainCurrency` true, A-15, thay `IsDomestic` của SRS), Nước ngoài là `IsMainCurrency` false, tra theo `NationalityId` của khách qua VW-10 (kể cả bản ghi Ngừng sử dụng); khách có quốc tịch không tra được chỉ hiện khi chọn Tất cả; KHÔNG so mã quốc tịch với danh sách mã. Đổi cờ ở lõi có hiệu lực ngay ở lần Xem kế tiếp. | BR-M07-075, BR-M07-015, A-15, A-58, AC-M07-097 |
| R-07-07-13 | Số phòng khớp ĐÚNG `Room.Code` của phòng-đơn (không phân biệt chữ hoa chữ thường, bỏ khoảng trắng hai đầu; "201" không khớp "2010"); trống là mọi phòng. Các bộ lọc kết hợp bằng "và"; lọc, sắp xếp, đếm và phân trang ở máy chủ (mặc định 50, tối đa 100 dòng mỗi trang). | BR-M07-075, DC-14, AC-M07-097 |
| R-07-07-14 | Cột Trạng thái khai báo lấy từ hồ sơ `StayDeclaration` cùng (`HotelId`, phòng-đơn, khách) có `IsObsolete` false: `Status` 0 hiện "Chưa đủ"; 1 (Sẵn sàng) và 2 (Đã xuất) hiện "Chờ khai báo"; 3 hiện "Đã khai báo"; 4 hiện "Lỗi"; khách chưa có hồ sơ như vậy hiện "Chưa có hồ sơ". | BR-M07-076, SM-07, AC-M07-098 |
| R-07-07-15 | Hồ sơ quá hạn theo BR-M07-042 (`Status` khác Đã khai báo, hạn xác định theo cấu hình F-07-05 tính từ `DeadlineBasisAt`, giờ hiện tại UTC+7 lớn hơn hạn, không thuộc diện không tính quá hạn của BR-M07-095) hiện thêm " (quá hạn)" ngay sau nhãn. Bộ lọc Chưa đủ, Chờ khai báo, Đã khai báo, Lỗi giữ các dòng có nhãn đó; bộ lọc Quá hạn giữ các dòng quá hạn dù nhãn là gì; Tất cả giữ mọi dòng kể cả "Chưa có hồ sơ". Chức năng KHÔNG đổi `Status` và KHÔNG tạo hồ sơ: hồ sơ còn thiếu tạo bằng nút Làm mới dữ liệu ở F-07-01. | BR-M07-076, BR-M07-042, BR-M07-041, BR-M07-095, BR-M07-003 |
| R-07-07-16 | Cột lấy từ khung nhìn, KHÔNG đọc bảng của module khác (D23): Họ và tên, Giới tính, Ngày sinh, Địa chỉ và quốc tịch từ VW-09 kèm `HotelId`, mỗi khách đọc một lần, theo lô tối đa 100 mã khách khác nhau mỗi lệnh và chỉ xin đúng tám cột `Id`, `HotelId`, `FullName`, `NationalityId`, `Sex`, `Birthday`, `Address`, `IsAnonymized` (không xin số giấy tờ, `Phone`, `Email`); tên quốc tịch từ VW-10; số phòng từ VW-03 và VW-07; cờ `NoIdDocument` từ VW-21. | BR-M07-077, BR-M07-100, BR-M07-102, D23, D75, AC-M07-133, AC-M07-139 |
| R-07-07-17 | Cột Ngày đến là ngày đồng hồ UTC+7 của `ActualCheckInTime` của phòng-đơn (VW-03); trống (dữ liệu cũ) thì dùng `CheckInTime` của phòng-đơn. Định dạng dd/MM/yyyy. Mọi so sánh giờ trong ngày dùng đồng hồ UTC+7. | BR-M07-077, CR-14, BR-M07-003, DC-01 |
| R-07-07-18 | Cột Ngày đi: khách có `CheckOutTime` riêng thì ngày đó; không thì phòng-đơn Checkout dùng ngày của `ActualCheckOutTime`, trống thì `StatusDateSystem`; phòng-đơn Checkin dùng ngày trả của phòng-đơn kèm "(dự kiến)". | BR-M07-077, AC-M07-099 |
| R-07-07-19 | Giới tính hiện Nam, Nữ hoặc Khác theo 0, 1, 2 của `Customer.Sex`; Ngày sinh chỉ phần ngày dạng dd/MM/yyyy (trống khi chưa nhập hoặc đã ẩn danh hoá); Địa chỉ lấy `Customer.Address` (tối đa 200 ký tự, trống khi chưa nhập hoặc đã ẩn danh hoá): SRS cần địa chỉ thường trú nhưng hồ sơ khách chỉ có một cột địa chỉ. | BR-M07-077, OQ-M07-025 [CẦN XÁC NHẬN] |
| R-07-07-20 | Khách có `IsAnonymized` true hiện "ĐÃ ẨN DANH" ở cột Họ và tên, giữ giới tính và quốc tịch, các ô ngày sinh, địa chỉ và Loại và số giấy tờ trống; dòng vẫn hiện và tính vào Tổng số khách. | BR-M07-077, OQ-M07-024 [CẦN XÁC NHẬN], AC-M07-100 |
| R-07-07-21 | Khách mà VW-09 không trả trong khách sạn đó hiện "Không đọc được hồ sơ khách" ở cột Họ và tên, các cột cá nhân còn lại trống; các cột phòng và ngày vẫn hiện. | BR-M07-077, INV-37, AC-M07-100 |
| R-07-07-22 | Ô Loại và số giấy tờ (màn hình, tệp Excel và bản in dùng cùng nội dung) có đúng một trong năm dạng, kiểm theo thứ tự: (1) khách đã ẩn danh hoá: trống (loại đứng một mình không hiện); (2) khách mà VW-09 không trả: trống; (3) khách có số: `<tên loại>: <số>` với tên loại là Căn cước công dân (0), Chứng minh nhân dân (1), Hộ chiếu (2), Giấy phép lái xe (3) hoặc Khác (9), số nguyên văn; khách có số mà `IdentificationType` trống chỉ hiện số, không tiền tố; (4) chưa có số và `NoIdDocument` true: "Không có giấy tờ"; (5) chưa có số và không tick: trống. Dòng của khách tick Không có giấy tờ vẫn nằm trong danh sách và tính vào Tổng số khách. | BR-M07-090, BR-M07-078, D88, OQ-M07-023 [CẦN XÁC NHẬN], AC-M07-113 |
| R-07-07-23 | Xem, Xuất Excel và In hiện số giấy tờ NGUYÊN VĂN (D90) lấy qua VW-18; MOD-07 KHÔNG tự che và KHÔNG tự cắt. KHÔNG có hộp thoại lý do, nút Hiện hoặc Ẩn số giấy tờ đầy đủ, chế độ hiện số đầy đủ, ô ghi chú hay số văn bản yêu cầu, và KHÔNG có mã hành động riêng để xem số giấy tờ; quyền xem do mã `M07-F07-VIEW`. | BR-M07-078, BR-M07-098, D90, AC-M07-104, AC-M07-127 |
| R-07-07-24 | Loại và số giấy tờ chỉ lấy qua VW-18 kèm `HotelId` của khách sạn, không có mục đích đọc, mã lý do, số văn bản yêu cầu hay mã đơn ngữ cảnh. Mỗi lượt đọc là MỘT lệnh theo lô với các mã khách khác nhau của đúng các dòng cần hiện: khách của trang đang xem khi hiện trên màn hình, mọi dòng khi Xuất Excel hoặc In (tối đa 5.000 mã mỗi lệnh); MOD-03 không ghi nhật ký riêng cho lệnh này. | BR-M07-080, VW-18, INV-37, D75, AC-M07-103 |
| R-07-07-25 | VW-18 lỗi hoặc từ chối: màn hình giữ các cột khác, để trống cột Loại và số giấy tờ và hiện "Không đọc được số giấy tờ. Hãy bấm Xem để thử lại."; Xuất Excel hoặc In KHÔNG tạo tệp, KHÔNG mở bản in và hiện cùng thông điệp. | BR-M07-080, AC-M07-103 |
| R-07-07-26 | Một lệnh VW-09 lỗi hoặc bị từ chối: Xem không trả danh sách và hiện "Không đọc được hồ sơ khách. Hãy bấm Xem để thử lại."; Xuất Excel hoặc In không tạo tệp, không mở bản in. | BR-M07-100, AC-M07-133 |
| R-07-07-27 | Số giấy tờ chỉ nằm trong bộ nhớ của yêu cầu, trong phản hồi hiện trên màn hình, trong tệp Excel hoặc bản in trả về người dùng; KHÔNG được ghi vào bảng, nhật ký, thông điệp lỗi, tên tệp hay bộ nhớ đệm. | BR-M07-004, BR-M07-080, AC-M07-101 |
| R-07-07-28 | Xuất Excel dựng tệp `.xlsx` bằng đúng bộ lọc của lần Xem gần nhất, lấy MỌI dòng khớp (không phân trang) theo thứ tự R-07-07-9. Tên tệp `DanhSachKhachLuuTru_<HotelId>_<yyyyMMdd_HHmmss>.xlsx`, không chứa dữ liệu cá nhân. Một trang tính gồm: khối đầu (tên, địa chỉ, mã số thuế khách sạn đọc từ VW-07 — `Hotel.Name`, `Hotel.Address`, `Hotel.TaxCode`; tiêu đề "DANH SÁCH KHÁCH LƯU TRÚ"; khoảng ngày; ngày giờ lập; người lập), bảng mười một cột (STT, Họ và tên, Giới tính, Ngày sinh, Quốc tịch, Loại và số giấy tờ, Địa chỉ, Số phòng, Ngày đến, Ngày đi, Trạng thái khai báo), dòng "Tổng số khách" và hai dòng chữ ký "Người lập" và "Đại diện khách sạn". Ô Loại và số giấy tờ lưu dạng văn bản để giữ chữ số 0 đầu. Định dạng tệp và cột chờ yêu cầu của công an địa phương. | BR-M07-082, VW-07, OQ-M07-020 [CẦN XÁC NHẬN], AC-M07-105 |
| R-07-07-29 | In mở bản xem trước in của trình duyệt (máy chủ KHÔNG dựng PDF), cùng nội dung và cùng bộ lọc với tệp Excel: đầu in (tên, địa chỉ, mã số thuế; tiêu đề; khoảng ngày; ngày giờ in; người lập), bảng mười một cột lặp lại dòng tiêu đề ở mỗi trang in, dòng Tổng số khách ở cuối, chân in có chỗ ký của "Người lập" và "Đại diện khách sạn". Ngày giờ lập là giờ máy chủ UTC+7 lúc bấm; người lập là tên người dùng core (DC-07). | BR-M07-083, DC-07, AC-M07-106 |
| R-07-07-30 | Số liệu của tệp Excel và bản in là của lần chạy lại lúc bấm Xuất hoặc In (có thể khác lần Xem nếu dữ liệu đổi giữa hai lần), ngày giờ lập ghi đúng thời điểm chạy lại. | BR-M07-082, BR-M07-083 |
| R-07-07-31 | Xuất Excel và In chỉ chạy khi kết quả lọc có từ 1 đến 5.000 dòng: không có dòng thì hai nút khoá; vượt 5.000 dòng thì KHÔNG tạo tệp, KHÔNG mở bản in, KHÔNG đọc VW-18, KHÔNG ghi nhật ký của hành động đó và hiện "Kết quả vượt 5.000 dòng, hãy thu hẹp bộ lọc"; màn hình vẫn xem được kết quả có phân trang. 5.000 là hằng số của chức năng, không phải cấu hình khách sạn. | BR-M07-084, OQ-M07-022 [CẦN XÁC NHẬN], AC-M07-107 |
| R-07-07-32 | Nhật ký: lõi ghi MỘT dòng vào `adm.Log` cho mỗi lần bấm Xem (đổi trang và đổi số dòng không ghi thêm), Xuất Excel, In; `ObjectType` là chức năng, `DepartmentId` là khách sạn, `Action` là chuỗi do PMS soạn gồm tên thao tác (kèm mã truy vết `M07-F07-VIEW`, `M07-F07-EXPORT` hoặc `M07-F07-PRINT`), `FromDate` và `ToDate` (kiểu Một ngày thì hai ngày bằng nhau), các bộ lọc khác và số dòng (số khách) của kết quả; người thực hiện và thời điểm do lõi ghi (DC-07). | BR-M07-085, DC-07, A-67, AC-M07-108 |
| R-07-07-33 | Nhật ký của chức năng này chỉ chứa khoảng ngày, bộ lọc và số dòng; KHÔNG chứa số giấy tờ, họ tên, ngày sinh hay địa chỉ của khách, cũng không chứa mã khách của từng dòng. Lõi chỉ ghi thêm, không xoá, nên mọi dữ liệu cá nhân đưa vào nhật ký sẽ ở lại mãi (Q-62 điểm 1). | BR-M07-085, BR-M07-004, D32, Q-62, A-67 [AI đề xuất phần "không có mã khách"] |
| R-07-07-34 | Nhật ký ghi XONG mới trả dữ liệu: ghi nhật ký lỗi thì KHÔNG trả danh sách, tệp hay số giấy tờ và hiện "Không ghi được nhật ký thao tác, vui lòng thử lại.". | BR-M07-085, AC-M07-108 |
| R-07-07-35 | Chức năng có ba mã hành động `M07-F07-VIEW`, `M07-F07-EXPORT`, `M07-F07-PRINT`, cả ba khai `default: deny` và không khai `inherit_from`; lõi kiểm quyền theo mã ở mỗi lệnh. Người chỉ có quyền xem xem được danh sách nhưng Xuất Excel và In bị từ chối. Giai đoạn 1 luồng phẳng: mã có sẵn, chưa phân quyền. | BR-M07-086, CR-04, CR-13, D12, AC-M07-109 |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý [AI đề xuất]. Thông điệp theo SRS; câu không có ở SRS đánh dấu [AI đề xuất].

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| Khoảng ngày quá 31 ngày (tính cả hai đầu) | RANGE_TOO_LONG | "Khoảng ngày tối đa 31 ngày"; không chạy |
| Ô ngày trống hoặc Từ ngày sau Đến ngày | DATE_INVALID | Nút Xem khoá; gọi thẳng API thì máy chủ từ chối [AI đề xuất tên mã và câu chữ] |
| Khách sạn chưa có ngày hệ thống | NO_SYSTEM_DATE | Ô ngày trống, nút Xem khoá cho tới khi nhập ngày |
| Không có khách trong khoảng ngày | (rỗng) | "Không có khách lưu trú trong khoảng ngày đã chọn." |
| `HotelId` của lệnh khác khách sạn đang mở | HOTEL_MISMATCH | Từ chối ở máy chủ, không trả dòng nào của khách sạn khác [AI đề xuất tên mã] |
| Lệnh VW-09 lỗi hoặc bị từ chối | GUEST_READ_FAILED | "Không đọc được hồ sơ khách. Hãy bấm Xem để thử lại."; không trả danh sách; Xuất Excel và In không tạo tệp |
| VW-18 lỗi hoặc bị từ chối | IDDOC_READ_FAILED | Màn hình giữ cột khác, cột Loại và số giấy tờ trống kèm "Không đọc được số giấy tờ. Hãy bấm Xem để thử lại."; Xuất Excel và In không tạo tệp |
| Ghi nhật ký thao tác lỗi | LOG_FAILED | "Không ghi được nhật ký thao tác, vui lòng thử lại."; không trả danh sách, tệp, bản in hay số giấy tờ |
| Kết quả lọc vượt 5.000 dòng khi Xuất hoặc In | RESULT_TOO_LARGE | "Kết quả vượt 5.000 dòng, hãy thu hẹp bộ lọc"; không tạo tệp, không mở bản in, không đọc VW-18, không ghi nhật ký của hành động đó |
| Kết quả không có dòng khi Xuất hoặc In | EMPTY_RESULT | Hai nút khoá; gọi thẳng API thì từ chối [AI đề xuất] |
| Thiếu quyền xuất hoặc in | FORBIDDEN | Từ chối, không ghi nhật ký; người chỉ có quyền xem vẫn xem được |

## Phạm vi dữ liệu & quyền
- Lễ tân (và Quản lý khách sạn, theo luồng phẳng) thấy khách của khách sạn đang mở; không thấy khách sạn khác (A-10, D21). Giai đoạn 1 mọi người dùng có mọi quyền (D12).
- Quyền theo `Controller/Action` ở SSO (A-09): `Declaration/GuestListIndex` (xem), `Declaration/GuestListExport` (xuất Excel), `Declaration/GuestListPrint` (in), cùng controller `Declaration` với K45…K49 [AI đề xuất tên, chốt ở GĐ 6]; tệp luồng không có key nên không có tên quyền ở §3. Ba mã truy vết SRS (không dùng làm tên quyền): M07-F07-VIEW, M07-F07-EXPORT, M07-F07-PRINT; cả ba `default: deny` (CR-13). Không có quyền riêng để xem số giấy tờ (D90).
- Số giấy tờ nguyên văn hiện cho người có quyền vào màn này; nhật ký thao tác chỉ ghi ai, khi nào, khoảng ngày, bộ lọc, số dòng.

## Tác động bảng
Chức năng chỉ đọc; các bảng của module khác đọc QUA khung nhìn của module chủ (D23), không đọc bảng trực tiếp; cột dưới đây là cột mà khung nhìn công bố cho MOD-07.

| Bảng | Thao tác | Cột |
|---|---|---|
| `StayDeclaration` | SELECT | `HotelId`, `ReservationRoomId`, `CustomerId`, `Status`, `IsObsolete`, `IsPersonalDataCleared`, `DeadlineBasisAt`, `ArrivedAt`, `NationalityId`, `MissingCodes` — nhãn trạng thái khai báo và quá hạn (lọc `HotelId`); không ghi |
| `StayDeclarationSetting` | SELECT | `DomesticCutoffTime`, `DomesticNextDayDeadlineTime`, `ForeignDeadlineHours` — tính hạn để thêm " (quá hạn)" (BR-M07-041); không ghi |
| `ReservationRoom` | SELECT (qua VW-03) | `Id`, `HotelId`, `RoomId`, `Status`, `CheckInTime`, `CheckOutTime`, `ActualCheckInTime`, `ActualCheckOutTime`, `StatusDateSystem` — phòng-đơn Checkin và Checkout giao khoảng ngày |
| `ReservationRoomCustomer` | SELECT (qua VW-21) | `ReservationRoomId`, `HotelId`, `CustomerId`, `CheckInTime`, `CheckOutTime`, `NoIdDocument` — khách theo phòng-đơn |
| `Customer` | SELECT (qua VW-09, VW-18) | VW-09: `Id`, `HotelId`, `FullName`, `NationalityId`, `Sex`, `Birthday`, `Address`, `IsAnonymized`; VW-18: `IdentificationCard`, `IdentificationType` — số giấy tờ nguyên văn, một lệnh theo lô |
| `Room` | SELECT (qua VW-07) | `Id`, `HotelId`, `Code` — số phòng |
| `Hotel` | SELECT (qua VW-07) | `Id`, `Name`, `Address`, `TaxCode` — đầu tệp Excel và đầu bản in |
| `TimeSystem` | SELECT (qua VW-01) | `HotelId`, `Date` — ngày hệ thống làm mặc định bộ lọc ngày |
| `adm.Nationality` (lõi) | SELECT (qua VW-10) | `Id`, `Name`, `IsMainCurrency` — tên quốc tịch và lọc Trong nước, Nước ngoài (A-15, A-58); không có tệp ở `sql-table/` nên không khai ở `tables:` |
| `adm.Log` (lõi) | INSERT | một dòng cho mỗi lần Xem, Xuất Excel, In; chỉ khoảng ngày, bộ lọc, số dòng (R-07-07-32, R-07-07-33) |

Không ghi `StayDeclarationHistory`, `StayDeclarationExport` hay bảng nghiệp vụ nào; không phát sự kiện; không có tệp hay bản sao danh sách ở máy chủ.

## Giao diện
[dev duyệt 2026-11-21] (Q-64, theo mặc định: chấp nhận các điểm đề xuất và điểm chung ở decisions.md; A-81) Căn cứ: loại màn, nút và thông báo lấy từ khung FE (`analytics-dashboard` theo mục "Khuôn chuẩn màn XUẤT SỔ / THỐNG KÊ" của `ux/kinds/analytics-dashboard.md`, khối `readonly-table` có `paging` và `actions: [Export]`, `g-empty-state`, `g-note` trong `fe-ui-catalog.yaml`; `list.md` L2 và L6); nhãn ô, cột, nút, giới hạn và thông điệp lấy từ bảng Hành động và Trường dữ liệu của SRS (`04_F07_danh-sach-khach-luu-tru-giao-cong-an`) và AC-M07-093…139. **SRS chỉ mô tả bằng chữ (bộ lọc, bảng mười một cột, ba nút), không có mockup**, nên bố cục là thiết kế mới của AI (D10). Điểm khung chưa kiểm: nút `In` mở bản xem trước in của trình duyệt cho bảng nhiều trang có dòng tiêu đề lặp (chưa thấy tiền lệ in bảng trong khung), và khối `readonly-table` có hàng chứa tới mười một cột với cột Họ và tên cố định.

**Màn và luồng.** M1 Danh sách khách lưu trú (`analytics-dashboard`, trang, một báo cáo chỉ đọc) → `Xuất Excel` tải tệp `.xlsx` ngay; `In` mở bản xem trước in của trình duyệt. Không có hộp xác nhận (SRS: chạy ngay, không hộp thoại, BR-M07-098), không có màn thêm, sửa, xoá. **Màn xem thông tin (D11):** bản ghi 11 trường (đạt tiêu chí a) và người dùng chủ yếu đọc (đạt tiêu chí b), nhưng đề xuất KHÔNG thêm hộp xem một khách: mười một cột đã đủ mọi trường và không có dữ liệu con; hộp xem thêm sẽ là lối đọc số giấy tờ thứ tư ngoài ba hành động đã khai (BR-M07-086, BR-M07-098) — xem UI-07-07-4.

**M1 — Danh sách khách lưu trú.** Màn đứng ở hàng tab đầu trang chung của module "Khai báo lưu trú" cùng F-07-01…06 (UI-07-01-1; luật U21 nên không có `g-header` tiêu đề riêng, UI-07-07-11); tên màn là nhãn của tab. Nút `Xuất Excel` và `In` (`outlined`, giữ chữ; ẩn khi không có quyền xuất hoặc in; khoá khi chưa chạy Xem, kết quả không có dòng, vượt 5.000 dòng hoặc đang xử lý, tooltip nêu lý do) nằm CUỐI hàng lọc, sau `Xem`; nút trợ giúp ở dải hành động của hàng tab.

*Hàng lọc* (MỘT hàng flex-wrap, ô cỡ `sm`, rộng theo nội dung):
| Ô (nhãn) | Bắt buộc | Loại ô | Ghi chú |
|---|---|---|---|
| Kiểu lọc ngày | có | nhóm nút phân đoạn `ct-field type="choice"`: Một ngày · Khoảng ngày (mặc định Một ngày) | đổi kiểu thì hiện ô ngày tương ứng |
| Ngày lưu trú | có khi Một ngày | ô ngày; mặc định ngày hệ thống | ẩn khi Khoảng ngày |
| Từ ngày · Đến ngày | có khi Khoảng ngày | hai ô ngày CÙNG MỘT hàng; mặc định ngày hệ thống | lỗi "Khoảng ngày tối đa 31 ngày" dưới ô |
| Quốc tịch | không | ô chọn: Tất cả · Trong nước · Nước ngoài | mặc định Tất cả |
| Trạng thái khai báo | không | ô chọn: Tất cả · Chưa đủ · Chờ khai báo · Đã khai báo · Lỗi · Quá hạn | mặc định Tất cả |
| Số phòng | không | ô chữ ≤ 50 ký tự | khớp đúng mã phòng |
Cuối hàng: nút `Xem` (chính; khoá khi ô ngày đang dùng trống, Từ ngày sau Đến ngày hoặc đang chạy), nút icon `Đặt lại bộ lọc` (không chạy lại), rồi `Xuất Excel` và `In`. Dòng chú thích dưới hàng: "Ngày hệ thống: dd/MM/yyyy · Tối đa 31 ngày · Mỗi lần bấm Xem, Xuất Excel hoặc In được ghi nhật ký".

*Thẻ kết quả* (card lấp phần còn lại của trang): đầu thẻ "Danh sách khách lưu trú" kèm phụ đề "[Từ] – [Đến] · Tổng số khách: N". Bảng 11 cột theo thứ tự của SRS: STT · Họ và tên · Giới tính · Ngày sinh · Quốc tịch · Loại và số giấy tờ (chữ đơn cách, nguyên văn) · Địa chỉ · Số phòng · Ngày đến · Ngày đi · Trạng thái khai báo (pill có viền: Chưa đủ cam, Chờ khai báo xanh dương, Đã khai báo xanh lá, Lỗi đỏ, Chưa có hồ sơ xám; dòng quá hạn thêm chữ " (quá hạn)" và pill đỏ). Họ và tên: "ĐÃ ẨN DANH" và "Không đọc được hồ sơ khách" hiện chữ mờ, có `title`; mọi ô bị cắt có `title` thuần. Tiêu đề cột không sắp xếp, không có hàng tìm ở cột (lọc ở hàng lọc). Chân bảng: phân trang, ô chọn 20 · 50 · 100 dòng, dòng "Tổng số khách: N" (toàn kết quả). Khi kết quả vượt 5.000 dòng, dòng chữ "Kết quả vượt 5.000 dòng, hãy thu hẹp bộ lọc" hiện cạnh Tổng số khách và hai nút Xuất, In khoá.

*Trạng thái.* Chưa bấm Xem: `g-empty-state` "Chọn bộ lọc rồi bấm Xem để lập danh sách". Đang tải: `g-skeleton` lần đầu, giữ dữ liệu cũ + vạch tiến trình khi đổi trang. Rỗng: "Không có khách lưu trú trong khoảng ngày đã chọn." Lỗi đọc hồ sơ khách, lỗi ghi nhật ký: dải `g-note` tông lỗi dưới hàng lọc với đúng thông điệp ở bảng Ngoại lệ, giữ bộ lọc; lỗi đọc số giấy tờ: cột Loại và số giấy tờ trống kèm dải `g-note` "Không đọc được số giấy tờ. Hãy bấm Xem để thử lại.". Xuất Excel: toast "Đang tạo tệp…" rồi tải xuống `DanhSachKhachLuuTru_<HotelId>_<yyyyMMdd_HHmmss>.xlsx`; In: mở bản xem trước in.

*Bản in.* Đầu in: tên, địa chỉ, mã số thuế khách sạn; tiêu đề "DANH SÁCH KHÁCH LƯU TRÚ"; khoảng ngày; ngày giờ in; người lập. Bảng 11 cột, dòng tiêu đề lặp mỗi trang; cuối: "Tổng số khách"; chân: chỗ ký "Người lập" và "Đại diện khách sạn".

**Hình phác (M1).**
```
 [Khách cần khai báo] ... [Khách lưu trú giao công an] ...  (hàng tab chung của module)  [?]
 (Một ngày | Khoảng ngày) Ngày lưu trú [19/11/2026]  Quốc tịch [Tất cả v]
 Trạng thái khai báo [Tất cả v]  Số phòng [     ]  [Xem] [Đặt lại] [Xuất Excel] [In]
 Ngày hệ thống 19/11/2026 · Tối đa 31 ngày · Mỗi lần Xem, Xuất, In được ghi nhật ký
 +-- Danh sách khách lưu trú · 19/11/2026 – 19/11/2026 · Tổng số khách: 37 --------+
 | STT Họ và tên   GT  Ngày sinh Quốc tịch Loại và số giấy tờ         Địa chỉ ...  |
 |  1  Lê Văn An   Nam 20/05/1990 Việt Nam  Căn cước công dân: 0790000...  12 Đường |
 |  2  ĐÃ ẨN DANH  Nữ  —          Việt Nam  —                            —        |
 | Số phòng Ngày đến  Ngày đi          Trạng thái khai báo                         |
 |   201    18/11/2026 20/11/2026 (dự kiến)  Chờ khai báo (quá hạn)                |
 |                       Tổng số khách: 37        Trang 1/1   [50 v]               |
 +--------------------------------------------------------------------------------+
```

**Điểm cần dev quyết**
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-07-07-1 | Loại màn `analytics-dashboard` theo khuôn "xuất sổ / thống kê" (một báo cáo chỉ đọc, hàng lọc, bảng phân trang); chưa kiểm bằng lượt sinh thật | `list` (máy bảng đầy đủ, lọc ở tiêu đề cột theo L4, nút `Xuất Excel` chuẩn): quen thuộc hơn nhưng mỗi lần đổi lọc gọi máy chủ nên khó giữ đúng "mỗi lần bấm Xem ghi một dòng nhật ký" (BR-M07-085) |
| UI-07-07-2 | Bộ lọc ở hàng riêng phía trên và nút `Xem` chạy truy vấn có ghi nhật ký (đúng SRS: bộ lọc là tham số chạy, không phải lọc cột) | Đưa quốc tịch, trạng thái khai báo, số phòng xuống ô lọc ở tiêu đề cột (L4): đồng bộ với các màn list khác nhưng lệch SRS, và mỗi lần đổi ô phải tính là một lần Xem hay không thì cần quyết thêm |
| UI-07-07-3 | Hiện đủ 11 cột mặc định (đúng SRS, khớp tệp Excel và bản in), cuộn ngang khi hẹp, cột STT và Họ và tên cố định bên trái | Chỉ hiện 8 cột mặc định theo luật "≤ 8 cột" của khung (ẩn Giới tính, Địa chỉ, Ngày đi), bật thêm qua cấu hình cột; tệp Excel và bản in vẫn đủ 11 cột nên màn và tệp lệch nhau |
| UI-07-07-4 | KHÔNG có hộp xem thông tin một khách (D11: dòng đã hiện đủ mọi trường; thêm hộp là thêm lối đọc số giấy tờ ngoài ba hành động của SRS) | Thêm hộp `detail-dialog` `dialog-lg` mở bằng bấm đúp, chỉ đọc: tiện đọc từng khách khi nhiều cột, nhưng cần quyết có ghi nhật ký riêng và mã hành động riêng hay không |
| UI-07-07-5 | `In` dựng trang in riêng (cùng nội dung tệp Excel, dòng tiêu đề lặp mỗi trang, chân chữ ký) và mở hộp in của trình duyệt; chưa kiểm khung có khuôn in bảng nhiều trang | In chính màn hình (`window.print` với kiểu in): đơn giản nhưng chỉ in được trang đang xem, trái BR-M07-083 (mọi dòng); hoặc bỏ nút `In` và dặn dùng Excel rồi in |
| UI-07-07-6 | Hai nút `Xuất Excel` và `In` KHOÁ khi chưa Xem, kết quả rỗng hoặc vượt 5.000 dòng, tooltip nêu lý do (SRS: khoá hoặc từ chối khi gọi thẳng API) | Nút luôn bấm được và báo "Kết quả vượt 5.000 dòng, hãy thu hẹp bộ lọc" khi bấm: người dùng biết lý do ngay nhưng thêm một lượt gọi máy chủ không tạo tệp |
| UI-07-07-7 | Cột Trạng thái khai báo là pill có viền theo màu §7 của khung, " (quá hạn)" tô đỏ; các cột còn lại chữ thuần | Chữ thuần không màu cho mọi cột (đúng tệp Excel): gọn nhưng khó thấy dòng quá hạn khi giao danh sách |
| UI-07-07-8 | Kiểu lọc ngày là nhóm nút phân đoạn hai giá trị (`ct-field type="choice"`, quy tắc 2–4 lựa chọn cố định), Từ ngày và Đến ngày cùng một hàng | Ô chọn thường: ít gọn hơn; hai hàng riêng cho Từ ngày và Đến ngày: trái quy tắc cặp ngày cùng một hàng |
| UI-07-07-9 | Không có nút `Lịch sử` của lõi ở đầu trang (màn chỉ đọc; SRS không nêu) | Thêm `Lịch sử` mở nhật ký lõi lọc theo chức năng để Quản lý xem ai đã xem, xuất, in danh sách khi nào: hữu ích kiểm soát dữ liệu nhạy cảm, cần quyền xem nhật ký lõi |
| UI-07-07-10 | Chưa bấm Xem thì chưa có dữ liệu (mở màn không tự chạy) vì mỗi lần Xem ghi nhật ký và đọc số giấy tờ | Tự chạy một lần khi mở màn với bộ lọc mặc định: nhanh hơn nhưng mỗi lần mở màn đều đọc số giấy tờ của cả ngày và ghi nhật ký ngoài ý người dùng |
| UI-07-07-11 | Màn đứng chung hàng tab đầu trang của module "Khai báo lưu trú" (theo UI-07-01-1, luật U21: không tiêu đề trang riêng); tập tab cuối cùng chốt ở cấp module | Mục menu riêng cho danh sách giao công an với `g-header` tiêu đề: tách một báo cáo dữ liệu cá nhân nhạy cảm (ba quyền `default: deny`) khỏi các màn thao tác hằng ngày, thêm một mục menu |

## Còn mở
- Giao diện: dev đã duyệt theo mặc định ngày 2026-11-21 (A-81); chưa duyệt thì không tự chốt các điểm UI-07-07-1…11.
- OQ-M07-020 (SRS, chờ pháp chế, mục 14 hợp đồng): cơ quan công an địa phương có yêu cầu mẫu danh sách riêng (tên cột, thứ tự cột, thêm cột như nơi thường trú, lý do lưu trú, giờ đến) không. Đang dùng mười một cột của R-07-07-28 theo thứ tự đó.
- OQ-M07-022 (SRS): trần 5.000 dòng mỗi lần Xuất Excel và In có đủ cho khách đoàn không, hay cần trần cao hơn hoặc xuất nhiều tệp. Đang dùng hằng số 5.000, vượt thì thu hẹp bộ lọc (R-07-07-31).
- OQ-M07-023 (SRS, PC-1, PC-2): trẻ em chưa có giấy tờ và khách không mang giấy tờ có hiện trong danh sách giao công an không, và có hiện giấy tờ thay thế không. Đang vẫn hiện dòng, ô giấy tờ "Không có giấy tờ" khi khách tick và trống khi không tick (R-07-07-22).
- OQ-M07-024 (SRS): khách đã ẩn danh hoá nằm trong phòng-đơn của khoảng lọc có hiện không, và công an có quyền yêu cầu dữ liệu đã ẩn danh hoá không. Đang hiện dòng "ĐÃ ẨN DANH" như R-07-07-20.
- OQ-M07-025 (SRS): danh sách cần địa chỉ thường trú nhưng hồ sơ khách (MOD-03) chỉ có một cột `Address`; đang lấy `Address`, MOD-03 thêm cột địa chỉ thường trú khi pháp chế đòi (R-07-07-19).
- OQ-M07-027 (SRS): khách trả phòng sáng ngày D không nằm trong danh sách ngày D theo quy ước của VW-03; đang theo VW-03, người dùng chọn Khoảng ngày gồm D trừ 1 (R-07-07-8).
- OQ-M07-028 (SRS): phòng-đơn Check-in mà chưa gán khách không có dòng; đang không có dòng, phòng-đơn chưa có khách nhắc ở F-07-04 (R-07-07-7).
- Lệch SRS khi đọc theo A-15: SRS lọc Trong nước, Nước ngoài bằng `Nationality.IsDomestic` (nhiều quốc tịch đặt tay được); theo A-15 chỉ quốc tịch nội tệ `IsMainCurrency` là trong nước (R-07-07-12); đã ghi ở §6 của tệp luồng.
- Dựa vào khung nhìn của module khác: VW-03, VW-21 (MOD-06), VW-09, VW-18 (MOD-03), VW-10, VW-07, VW-01 (MOD-01, MOD-02, MOD-11) là hợp đồng của module chủ; tệp chức năng của MOD-06 đã công bố đủ ba cột cần dùng: `CheckOutTime` riêng của khách và `NoIdDocument` ở VW-21 (F-06-01, R-06-01-25), `StatusDateSystem` ở VW-03 (F-06-01, R-06-01-21).
- Tên quyền `Declaration/GuestListIndex`, `Declaration/GuestListExport`, `Declaration/GuestListPrint`, các mã lỗi và việc phản hồi không cho đệm (R-07-07-3) là [AI đề xuất]; GĐ 6 chốt. Các điểm AI tự đặt ở bảng của MOD-07 (chỉ mục `IX_StayDeclaration_HotelId_ArrivedAt` và các CHECK) đã gom ở A-81.
