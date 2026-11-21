---
id: F-15-14
name: Khách theo quốc tịch và hạng khách
module: Reporting
module_no: 15
actor: QUAN_LY — Quản lý khách sạn
trang_thai: de-xuat
ma: chua-sinh
sources: [16_NEW_BusinessFlow §2.13 §4, doc/modules/MOD-15_bao-cao-dashboard/04_F14_khach-theo-quoc-tich-va-hang-khach.md, doc/modules/MOD-15_bao-cao-dashboard/01_quy-tac-chung.md, doc/modules/MOD-15_bao-cao-dashboard/05_du-lieu.md, doc/modules/MOD-15_bao-cao-dashboard/07_nghiem-thu_F14.md, doc/modules/MOD-15_bao-cao-dashboard/07_nghiem-thu.md, doc/modules/MOD-15_bao-cao-dashboard/08_diem-mo.md, A-09, A-10, A-15, A-54, A-58, A-59, A-67, A-74, Q-62, Q-70, OQ-M15-021, OQ-M15-033, BR-M15-001, BR-M15-002, BR-M15-003, BR-M15-004, BR-M15-005, BR-M15-006, BR-M15-007, BR-M15-008, BR-M15-009, BR-M15-010, BR-M15-011, BR-M15-012, BR-M15-013, BR-M15-014, BR-M15-015, BR-M15-016, BR-M15-063, BR-M15-115, BR-M15-116, BR-M15-117, BR-M15-118, BR-M15-119, BR-M15-160, D75, D78, D79, D90, VW-01, VW-03, VW-07, VW-09, VW-10, VW-21, DC-14, SM-01, INV-05, INV-22, INV-37, EV-30]
tables:
  - sql-table/TimeSystem.sql | chi-doc
  - sql-table/Hotel.sql | chi-doc
  - sql-table/ReservationRoom.sql | chi-doc
  - sql-table/ReservationRoomCustomer.sql | chi-doc
  - sql-table/Customer.sql | chi-doc
  - sql-table/GuestClass.sql | chi-doc
enums: [EReservationRoomStatus]
open: [Q-70, OQ-M15-033, OQ-M15-021]
---

# F-15-14 — Khách theo quốc tịch và hạng khách

## Mục tiêu
Cho Quản lý khách sạn và Chủ sở hữu xem **số khách khác nhau đã lưu trú** trong một khoảng ngày của MỘT khách sạn, nhóm theo **quốc tịch** (kèm cờ khách trong nước) hoặc theo **hạng khách**, để biết cơ cấu khách. Báo cáo CHỈ hiện số đếm: không liệt kê khách, không có ô tìm khách, không hộp chi tiết và không hiện dữ liệu cá nhân; khách đã ẩn danh hoá hiện ở một dòng riêng.

Chức năng nằm ở §4 của tệp luồng (`16_NEW_BusinessFlow.md`, luồng 13 "Xem dữ liệu", mục 2.13), KHÔNG thuộc key nào: ô tác nhân ghi `QUAN_LY` là người xem chính theo đề xuất (A-54); SRS gán Quản lý khách sạn và Chủ sở hữu.

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO; khách sạn chọn ở bộ lọc thuộc tập được gán nếu core đã cấu hình phân quyền (INV-05); giai đoạn 1 luồng phẳng (A-10, D12). Hồ sơ khách thuộc đúng MỘT khách sạn nên mỗi lần xem chỉ đếm khách của khách sạn đang chọn (D75).
- Khách sạn đã có ngày hệ thống D (`TimeSystem`); chưa có thì không chạy được (R-15-14-5).
- Bảng nguồn đã có tệp: `TimeSystem`, `Hotel`, `ReservationRoom`, `ReservationRoomCustomer`, `Customer`, `GuestClass`; quốc tịch là bảng của lõi (`adm.Nationality`, không có tệp ở `sql-table/`, A-58). MOD-15 không có bảng riêng, không ghi cột nào và không lưu số liệu báo cáo (BR-M15-004, A-74).

## Luồng chính
**Xem báo cáo** (M15-F14-VIEW; luồng chung LF-M15-01)
1. Người dùng mở chức năng: hệ thống hiện bộ lọc với khách sạn mặc định (R-15-14-3), `Từ ngày` là ngày đầu của tháng chứa D, `Đến ngày` là D, Xem theo "Theo quốc tịch"; chưa chọn khách sạn thì chưa chạy.
2. Người dùng chọn khách sạn: hệ thống đọc D qua VW-01; chưa có ngày hệ thống thì hiện "Khách sạn chưa có ngày hệ thống" và khoá nút Xem.
3. Người dùng chỉnh kỳ và cách xem rồi bấm Xem: giao diện kiểm bộ lọc theo thứ tự của R-15-14-7; sai thì báo ngay dưới ô và không gửi.
4. Máy chủ đối chiếu `HotelId` của yêu cầu với tập đã gán (R-15-14-4), kiểm lại mọi tham số.
5. Máy chủ lấy tập phòng-đơn lưu trú trong kỳ và dòng khách của chúng: VW-21 theo khoảng ngày giao lọc `Status` Checkin và Checkout; VW-03 dạng danh sách lọc khoảng ngày trả đúng `Từ ngày` rồi VW-21 theo danh sách mã đơn (R-15-14-24).
6. Hệ thống khử trùng `CustomerId`, đếm số phòng-đơn của tập và số phòng-đơn có dòng khách (R-15-14-25); đọc VW-09 kèm `HotelId` lấy `NationalityId`, `GuestClassId`, `IsAnonymized` theo danh sách tối đa 100 mã khách mỗi lần; tra tên và cờ ở VW-10.
7. Hệ thống đếm khách theo cách xem đã chọn, tính khối tổng hợp, tỷ trọng và thứ tự; kiểm tổng các dòng bằng Tổng số khách (R-15-14-23).
8. Hệ thống hiện khối tổng hợp và bảng kèm "Số liệu lúc" và ngày hệ thống D; khoảng có ngày D thì hàng Tổng có chú thích Tạm tính (R-15-14-9). Kỳ không có phòng-đơn lưu trú: bảng rỗng kèm "Không có dữ liệu trong khoảng đã chọn", Tổng số khách 0, tỷ trọng "-". Một truy vấn lỗi hoặc quá 60 giây: "Lỗi tính báo cáo, vui lòng thử lại." và không hiện số nào kể cả khối tổng hợp (R-15-14-28).

**Xuất / In** (M15-F14-EXPORT, M15-F14-PRINT; LF-M15-02)
1. Người dùng bấm Xuất hoặc In khi báo cáo đang hiện số liệu: hệ thống chạy lại truy vấn với đúng bộ lọc của lần Xem gần nhất, kiểm trần (Xuất 50,000 dòng, In 2,000 dòng).
2. Hệ thống ghi nhật ký thao tác của lõi TRƯỚC khi tạo tệp hoặc mở bản in (R-15-14-34); không ghi được thì dừng.
3. Xuất: tạo tệp `.xlsx` gồm khối tổng hợp và bảng đang xem. In: mở bản xem trước in của trình duyệt. Cả hai kèm tiêu đề khách sạn, tên báo cáo, bộ lọc, "Số liệu lúc" và người thực hiện; không màn hình, tệp hay bản in nào có dữ liệu cá nhân của khách.

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-15-14-1 | Báo cáo CHỈ ĐỌC: không ghi cột nào của bảng nghiệp vụ, không gọi lệnh ghi nào (CMD-01…09), không nhận sự kiện, không đăng ký kiểm tra vào cổng chặn; Xem, Xuất, In không tạo, sửa hay xoá bản ghi nào (không đổi hồ sơ khách, hạng hay quốc tịch). MOD-15 không có bảng riêng và không lưu số liệu báo cáo; bảng đệm dựng lại được (EP-06) chỉ thêm khi một báo cáo đo vượt 10 giây ba lần liên tiếp, chưa đo thì không thêm. | BR-M15-004, A-74, XF-20 |
| R-15-14-2 | Mỗi lần xem tính đúng MỘT khách sạn chọn ở ô Khách sạn (bắt buộc; không có "Tất cả khách sạn"; không cộng gộp hai khách sạn). Hồ sơ của hai khách sạn là hai hồ sơ độc lập, không tự liên kết và không gộp (D75), nên khách ở hai khách sạn chỉ được đếm ở khách sạn đang xem. Đổi khách sạn thì hai ô ngày về mặc định theo ngày hệ thống D của khách sạn mới; ô Xem theo giữ nguyên. | BR-M15-001, BR-M15-116, A-10, D21, D75, AC-M15-137 |
| R-15-14-3 | Danh sách ô Khách sạn đọc qua VW-07, gồm cả khách sạn Ngừng sử dụng kèm nhãn "Ngừng sử dụng"; khi core đã cấu hình phân quyền chỉ gồm khách sạn thuộc tập đã gán, giai đoạn 1 luồng phẳng gồm mọi khách sạn. Mặc định: tập chỉ có một khách sạn thì tự chọn; không thì khách sạn chọn gần nhất ở một báo cáo bất kỳ trong phiên nếu còn thuộc tập; chưa có thì để trống và chưa chạy. | BR-M15-001, BR-M15-002, A-09, D12, INV-05 |
| R-15-14-4 | Máy chủ chặn truy cập chéo khách sạn ở mọi yêu cầu, kể cả gọi thẳng API: `HotelId` không thuộc tập đã gán thì từ chối "Bạn không có quyền xem dữ liệu của khách sạn này." và không trả dữ liệu. Mọi lời gọi VW-03, VW-21, VW-09 mang `HotelId` của báo cáo, không trả hồ sơ khách của khách sạn khác (INV-37). Yêu cầu của báo cáo này chỉ mang `HotelId`, hai ngày và `ViewMode` (không có mã bản ghi nào khác để đối chiếu). Ẩn nút ở giao diện không thay được việc chặn này. | BR-M15-003, A-10, INV-05, INV-16, INV-37, AC-M15-137 |
| R-15-14-5 | Ngày hệ thống D của khách sạn đọc từ `TimeSystem` qua VW-01; mọi mặc định ngày và phép so ngày dùng D, không dùng ngày đồng hồ. Khách sạn chưa có ngày hệ thống thì hiện "Khách sạn chưa có ngày hệ thống" và khoá nút Xem. | BR-M15-006, DC-01, VW-01 |
| R-15-14-6 | Phạm vi: đúng một khách sạn và một khoảng ngày tính cả hai đầu, tối đa 366 ngày; mặc định `Từ ngày` là ngày đầu của tháng chứa D và `Đến ngày` là D; `Đến ngày` KHÔNG lớn hơn D. | BR-M15-115, BR-M15-007, DC-01 |
| R-15-14-7 | Giao diện kiểm theo thứ tự và báo lỗi đầu tiên gặp, ngay dưới ô, không gửi: (1) ngày trống "Hãy chọn Từ ngày và Đến ngày", sai định dạng "Ngày không hợp lệ"; (2) `Từ ngày` lớn hơn `Đến ngày` "Từ ngày phải nhỏ hơn hoặc bằng Đến ngày"; (3) `Đến ngày` lớn hơn D "Đến ngày không được lớn hơn ngày hệ thống [D]"; (4) quá 366 ngày "Khoảng ngày tối đa là 366 ngày". Máy chủ kiểm lại cùng điều kiện và cùng thông điệp; `ViewMode` ngoài 0, 1 hoặc cỡ trang ngoài 20, 50, 100 bị từ chối "Tham số không hợp lệ" và không trả dữ liệu. | BR-M15-006, BR-M15-007, AC-M15-184 |
| R-15-14-8 | Ô Xem theo (`ViewMode`: 0 Theo quốc tịch, mặc định; 1 Theo hạng khách) chọn một trong hai cách; mỗi cách là một bảng, cả hai cùng có khối tổng hợp đầu bảng. Báo cáo KHÔNG có ô tìm khách, KHÔNG liệt kê khách và KHÔNG có hộp thoại chi tiết: chỉ hiện số đếm. | BR-M15-115, BR-M15-012, AC-M15-138 |
| R-15-14-9 | Khi khoảng có ngày D, hàng Tổng hiện chú thích "Gồm ngày hệ thống chưa đóng: số liệu của ngày [D] là Tạm tính." vì khách đang ở ngày D có thể còn thay đổi. | BR-M15-115, DC-01 |
| R-15-14-10 | Khách lưu trú trong kỳ là hồ sơ khách (`CustomerId`) có ít nhất một dòng trong VW-21 ở một phòng-đơn trong VW-03 thoả: cùng khách sạn; `Status` Checkin (3) hoặc Checkout (4); ngày của `CheckInTime` không sau `Đến ngày` và ngày của `CheckOutTime` không trước `Từ ngày` (cả phòng-đơn thuê ngày lẫn thuê giờ; phòng-đơn Checkin chưa trả thì `CheckOutTime` là giờ trả dự kiến). Phòng-đơn Booked, Cancel, NoShow không có khách lưu trú. | BR-M15-116, VW-03, VW-21, SM-01, AC-M15-135 |
| R-15-14-11 | Dòng khách chỉ tính khi khách còn ở phòng-đơn trong kỳ theo định nghĩa khách của phòng-đơn: ngày của giờ vào riêng của khách (trống thì lấy `CheckInTime` của phòng-đơn) không sau `Đến ngày` và ngày của giờ rời riêng (trống thì lấy `CheckOutTime` của phòng-đơn) không trước `Từ ngày`; khách đã gỡ khỏi phòng-đơn trước `Từ ngày` không tính. Việc tính cả phòng-đơn thuê giờ và cách tính theo giờ riêng của khách là lựa chọn của người viết SRS. | BR-M15-116, BR-M15-063, OQ-M15-033 (mở), AC-M15-205 |
| R-15-14-12 | Số khách đếm theo hồ sơ KHÁC NHAU: một khách ở nhiều phòng-đơn, nhiều đêm hoặc nhiều lần trong kỳ chỉ đếm một lần. Khách đã gộp vào hồ sơ giữ đã được MOD-06 đổi tham chiếu (EV-30) nên không đếm hai lần. | BR-M15-116, EV-30, AC-M15-135 |
| R-15-14-13 | Số khách của báo cáo là số khách ĐÃ GÁN cho phòng-đơn (dòng của VW-21), không phải số nhập `Adults`, `Childrens`, `Babies`; Check-in chỉ cảnh báo mềm khi số đã gán nhỏ hơn Người lớn cộng Trẻ em, nên số khách của báo cáo có thể thấp hơn số nhập khi lễ tân bỏ qua cảnh báo. | BR-M15-117, INV-22, OQ-M15-033 (mở) |
| R-15-14-14 | Phòng-đơn thuộc tập lưu trú mà chưa gán khách nào (chỉ còn từ dữ liệu cũ hoặc khi mọi khách đã gỡ) không thêm khách và được đếm ở dòng "Phòng-đơn lưu trú chưa gán khách" của khối tổng hợp; số này bằng số phòng-đơn của tập trừ số `ReservationRoomId` khác nhau có dòng khách. | BR-M15-116, BR-M15-118, BR-M15-119, AC-M15-152 |
| R-15-14-15 | Quốc tịch và hạng của khách đọc từ hồ sơ khách (`NationalityId`, `GuestClassId`) qua VW-09 kèm `HotelId` của báo cáo; tên quốc tịch, cờ khách trong nước, tên hạng và cờ `IsHighlighted` tra theo `Id` ở VW-10 nên bản ghi Ngừng sử dụng vẫn hiện đúng tên. | BR-M15-117, BR-M15-015, VW-09, VW-10 |
| R-15-14-16 | Cờ khách trong nước đọc từ `Nationality.IsMainCurrency` của lõi (luôn đúng MỘT quốc tịch mang cờ, là nước của phần mềm, `VN`), THAY CHO `Nationality.IsDomestic` mà SRS ghi ở VW-10, BR-M15-117 và BR-M15-118; do đó "khách trong nước" chỉ có một quốc tịch. | A-15, A-58, [AI đề xuất] |
| R-15-14-17 | Cách xem Theo quốc tịch: mỗi quốc tịch có khách một dòng, kèm cột Trong nước ("Có" khi quốc tịch mang cờ khách trong nước theo R-15-14-16, "Không" khi không, trống ở dòng "Đã ẩn danh hoá"). | BR-M15-117 |
| R-15-14-18 | Cách xem Theo hạng khách: mỗi hạng một dòng kèm cột Nổi bật ("Có" khi `GuestClass.IsHighlighted` true, ngược lại "Không"); hồ sơ khách không có hạng vào dòng "Chưa phân hạng". | BR-M15-117 |
| R-15-14-19 | Khách có `IsAnonymized` true vào MỘT dòng riêng "Đã ẩn danh hoá" ở cả hai cách xem và KHÔNG chia theo quốc tịch hay hạng, dù hồ sơ còn giữ hai cột này sau ẩn danh hoá, để số đếm không giúp suy ra ai là chủ hồ sơ đã ẩn danh; dòng này vào hàng Tổng. Việc gộp khách đã ẩn danh hoá vào một dòng riêng là lựa chọn của người viết SRS. | BR-M15-117, OQ-M15-033 (mở), AC-M15-135, AC-M15-136 |
| R-15-14-20 | Thứ tự dòng: Số khách giảm dần, bằng nhau thì theo tên tăng dần; "Chưa phân hạng" và "Đã ẩn danh hoá" ở cuối (theo thứ tự đó). | BR-M15-117, AC-M15-136 |
| R-15-14-21 | Khối tổng hợp đầu bảng, tính một lần cho kỳ và không đổi theo ô Xem theo: Khách trong nước là số khách chưa ẩn danh hoá có quốc tịch trong nước (R-15-14-16); Khách nước ngoài là số khách chưa ẩn danh hoá có quốc tịch không phải trong nước; Đã ẩn danh hoá là số khách `IsAnonymized` true; Tổng số khách là tổng ba số; Phòng-đơn lưu trú chưa gán khách (R-15-14-14). | BR-M15-118, AC-M15-135 |
| R-15-14-22 | Tỷ trọng (%) của một dòng bằng Số khách của dòng chia Tổng số khách nhân 100, làm tròn nửa lên một chữ số thập phân; hàng Tổng hiện 100.0 khi Tổng số khách khác 0, ngược lại "-"; tổng các tỷ trọng có thể lệch 100.0 một chút do làm tròn. | BR-M15-118, BR-M15-008, BR-M15-009, BR-M15-041 |
| R-15-14-23 | Tổng các dòng của bảng PHẢI bằng Tổng số khách của khối tổng hợp; khác nhau hoặc một truy vấn lỗi thì báo "Lỗi tính báo cáo, vui lòng thử lại." và không hiện số. | BR-M15-118, BR-M15-011 |
| R-15-14-24 | Cách lấy tập phòng-đơn và dòng khách: (a) đọc VW-21 theo khoảng ngày giao từ `Từ ngày` đến `Đến ngày` của phòng-đơn (nửa mở [ngày nhận, ngày trả); phòng-đơn có ngày nhận bằng ngày trả giao khoảng khi ngày nhận nằm trong kỳ) lọc `Status` của phòng-đơn là Checkin và Checkout, lấy `ReservationRoomId`, `CustomerId`, `CheckInTime` và `CheckOutTime` riêng của khách rồi giữ dòng thoả R-15-14-11; (b) phòng-đơn trả đúng `Từ ngày` (ngày trả bằng `Từ ngày`, ngày nhận trước `Từ ngày`) không giao khoảng nửa mở nên không có ở (a): đọc VW-03 dạng danh sách lọc `Status` Checkin hoặc Checkout và khoảng ngày trả từ `Từ ngày` đến `Từ ngày`, giữ phòng-đơn có ngày nhận trước `Từ ngày`, rồi đọc VW-21 theo danh sách `ReservationId` của chúng (mỗi lần 1 đến 100 mã đơn; không gọi khi phần này không có phòng-đơn). Không gọi VW-21 cho từng đơn riêng lẻ. | BR-M15-119, BR-M15-007, D79, AC-M15-152 |
| R-15-14-25 | Cách đếm: khử trùng `CustomerId` của (a) và (b); số phòng-đơn của tập bằng tổng số dòng (DC-14) của VW-03 dạng danh sách lọc `Status` Checkin hoặc Checkout và khoảng ngày giao của kỳ, cộng số phòng-đơn của (b); đọc VW-09 kèm `HotelId` lấy `NationalityId`, `GuestClassId`, `IsAnonymized` của các khách khác nhau theo danh sách tối đa 100 mã khách mỗi lần (danh sách rỗng hoặc quá 100 bị từ chối nên không gửi); tra VW-10 theo `Id`. Máy chủ cộng dồn từng trang của VW-21, chỉ giữ tập mã khách và tập mã phòng-đơn có khách, KHÔNG giữ dòng khách (ngoại lệ có tên (b) của BR-M15-007). | BR-M15-119, BR-M15-007, DC-14, INV-05 |
| R-15-14-26 | Cột của VW-09 mà báo cáo xin (mọi truy vấn kèm `HotelId`, D75): chỉ nhóm (b) khách ở mức nhận diện là `Id`, `FullName`, `NationalityId`, `GuestClassId`, `IsAnonymized` (F-15-14 không dùng `FullName` vì không hiện họ tên, dù cột nằm trong danh sách cố định). Báo cáo KHÔNG xin nhóm (c) liên hệ và giấy tờ: điện thoại, email, địa chỉ, ngày sinh, `Sex`, số giấy tờ (VW-09 trả nguyên văn, D90), `IdDocRevision`, đồng ý nhận thông báo kèm `ConsentSource`; cũng không xin `IdentificationType`, nhãn chăm sóc khách hàng và `MergedIntoId`. | BR-M15-160, D75, D90, AC-M15-221 |
| R-15-14-27 | Đọc nhất quán: VW-03, VW-21, VW-09 và VW-10 không có mốc đọc (không đọc VW-05 nên không có `ReadMark`): mỗi lần gọi đọc trạng thái tại lúc gọi và báo cáo không có một giao dịch đọc chung cho mọi khung nhìn; "Số liệu lúc" ghi thời điểm lần đọc đầu tiên (giờ UTC+7) và ngày hệ thống D; Xuất và In chạy lại truy vấn nên có thể khác lần Xem nếu dữ liệu đã đổi giữa hai lần. | BR-M15-010, DC-01 |
| R-15-14-28 | Một truy vấn lỗi hoặc quá 60 giây cho một lần Xem, Xuất hoặc In thì hiện "Lỗi tính báo cáo, vui lòng thử lại." và KHÔNG hiện số nào của lần chạy đó, kể cả khối tổng hợp; Xuất và In khoá. Phép kiểm tổng sai ghi nhật ký máy chủ (không phải nhật ký thao tác của lõi) tên phép kiểm, `HotelId` và bộ lọc. Thông điệp riêng của khung nhìn ("Danh sách đơn không được rỗng", "Danh sách đơn tối đa 100 mã") không chuyển cho người dùng. | BR-M15-011, AC-M15-139 |
| R-15-14-29 | Bảng phân trang, đếm và sắp thứ tự ở máy chủ (DC-14): cỡ trang 20, 50, 100 (mặc định 50, tối đa 100); hiện tổng số dòng khớp; hàng Tổng tính trên TOÀN BỘ kết quả, không chỉ trang đang xem; khối tổng hợp là khối có số ô cố định nên không phân trang. Số khách là số nguyên không âm; số đếm không có đơn vị tiền. | BR-M15-007, BR-M15-118, DC-14 |
| R-15-14-30 | Báo cáo KHÔNG hiển thị, xuất hay in họ tên, số giấy tờ, điện thoại, email, ngày sinh hay địa chỉ của khách; khách đã ẩn danh hoá chỉ góp vào số đếm của dòng "Đã ẩn danh hoá"; không có ô tìm khách, danh sách khách hay hộp chi tiết. | BR-M15-012, BR-M15-115, BR-M15-117, AC-M15-138, AC-M15-221 |
| R-15-14-31 | Tên quốc tịch và tên hạng đọc theo `Id` nên bản ghi Ngừng sử dụng vẫn hiện đúng tên ở dữ liệu cũ; ô Khách sạn liệt kê cả khách sạn Ngừng sử dụng kèm nhãn. | BR-M15-015, BR-M15-117 |
| R-15-14-32 | Xuất tạo tệp Excel `.xlsx` gồm khối tổng hợp và bảng đang xem (mọi dòng khớp bộ lọc, tới trần 50,000 dòng); In mở bản xem trước in của trình duyệt (tối đa 2,000 dòng) với cùng nội dung. | BR-M15-014, BR-M15-016 |
| R-15-14-33 | Tiêu đề tệp Xuất và bản In gồm `CompanyReportTitle1`, `CompanyReportTitle2`, `Name`, `Address`, `Logo` của khách sạn (VW-07), tên báo cáo, bộ lọc (khoảng ngày, cách xem), "Số liệu lúc" và người thực hiện; thao tác chạy ở máy chủ, trả trong cùng yêu cầu, không lưu tệp. | BR-M15-014, AC-M15-018 |
| R-15-14-34 | Mỗi lần Xuất hoặc In PHẢI ghi một dòng nhật ký thao tác của lõi (`adm.Log`), mang người thực hiện, thời điểm, tên báo cáo, khách sạn (`DepartmentId`) và bộ lọc; ghi TRƯỚC khi tạo tệp hoặc mở bản in; không ghi được thì KHÔNG tạo tệp, KHÔNG mở bản in và hiện "Không ghi được nhật ký thao tác, vui lòng thử lại."; Xem không ghi nhật ký. | BR-M15-013, D14, INV-14, A-67, AC-M15-094 |
| R-15-14-35 | Dòng nhật ký Xuất và In chỉ ghi bộ lọc bằng ngày và mã (khách sạn, kỳ, cách xem), không ghi tên khách, số giấy tờ, quốc tịch hay hạng của từng khách và không dữ liệu cá nhân nào (bảy cột cá nhân của `Customer`: `FullName`, `IdentificationCard`, `Birthday`, `Phone`, `Email`, `Address`, `Note` và mọi bản chép của chúng), vì `adm.Log` chỉ ghi thêm, không xoá. | [AI đề xuất], Q-62, A-67 |
| R-15-14-36 | Xuất và In lấy đúng bộ lọc của lần Xem gần nhất và mọi dòng khớp (không phân trang) nhưng không quá trần: Xuất 50,000 dòng, In 2,000 dòng; vượt thì KHÔNG tạo tệp hoặc bản in, hiện "Kết quả vượt [trần] dòng, hãy thu hẹp bộ lọc" và không ghi nhật ký. Hai trần và mốc 60 giây là hằng số giao diện, chờ xác nhận. | BR-M15-014, OQ-M15-021 (mở), AC-M15-093 |
| R-15-14-37 | Mã hành động SRS (cột truy vết, không dùng làm tên quyền): `M15-F14-VIEW`, `M15-F14-EXPORT`, `M15-F14-PRINT`; ba mã mới khai `default: deny` (CR-13); không có `VIEW_DETAIL`. Quyền theo `Controller/Action` ở SSO (A-09): `Reporting/GuestsByNationality`, `Reporting/GuestsByNationalityExport`, `Reporting/GuestsByNationalityPrint` [AI đề xuất tên]; giai đoạn 1 luồng phẳng, vai trò quản trị có tất cả quyền (D12). MOD-15 không có hành động nhạy cảm. | BR-M15-016, A-09, D12, CR-13 |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý [AI đề xuất]. Thông điệp theo SRS.

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| Khách sạn chưa có ngày hệ thống | NO_SYSTEM_DATE | "Khách sạn chưa có ngày hệ thống"; khoá nút Xem, không có bảng |
| Ngày trống hoặc sai định dạng | DATE_INVALID | "Hãy chọn Từ ngày và Đến ngày" hoặc "Ngày không hợp lệ"; không gửi |
| `Từ ngày` lớn hơn `Đến ngày` | RANGE_ORDER | "Từ ngày phải nhỏ hơn hoặc bằng Đến ngày"; không gửi |
| `Đến ngày` lớn hơn D | DATE_AFTER_D | "Đến ngày không được lớn hơn ngày hệ thống [D]"; không chạy |
| Khoảng quá 366 ngày | RANGE_TOO_LONG | "Khoảng ngày tối đa là 366 ngày"; không chạy |
| `ViewMode` hoặc cỡ trang ngoài miền | PARAM_INVALID | "Tham số không hợp lệ"; từ chối, không trả dữ liệu |
| `HotelId` không thuộc tập đã gán | HOTEL_FORBIDDEN | "Bạn không có quyền xem dữ liệu của khách sạn này."; không trả dữ liệu |
| Một truy vấn (VW-03, VW-21, VW-09) lỗi, quá 60 giây, hoặc tổng các dòng khác Tổng số khách | REPORT_FAILED | "Lỗi tính báo cáo, vui lòng thử lại."; không hiện số nào kể cả khối tổng hợp; Xuất và In khoá |
| Kỳ không có phòng-đơn lưu trú | (không lỗi) | Bảng rỗng kèm "Không có dữ liệu trong khoảng đã chọn"; Tổng số khách 0, tỷ trọng "-" |
| Phòng-đơn lưu trú chưa gán khách | (không lỗi) | Không thêm khách; đếm ở ô "Phòng-đơn lưu trú chưa gán khách" |
| Xuất vượt 50,000 dòng hoặc In vượt 2,000 dòng | EXPORT_LIMIT, PRINT_LIMIT | "Kết quả vượt [trần] dòng, hãy thu hẹp bộ lọc"; không tạo tệp hoặc bản in, không ghi nhật ký |
| Không ghi được nhật ký thao tác của lõi | LOG_FAILED | "Không ghi được nhật ký thao tác, vui lòng thử lại."; không tạo tệp, không mở bản in |

## Phạm vi dữ liệu & quyền
- Người dùng chỉ xem đúng MỘT khách sạn mỗi lần, chọn ở ô Khách sạn; khi core đã cấu hình phân quyền chỉ thấy khách sạn thuộc tập đã gán, giai đoạn 1 luồng phẳng thấy mọi khách sạn (A-10, A-56, D12). Máy chủ chặn truy cập chéo khách sạn kể cả khi gọi thẳng API (R-15-14-4); hồ sơ khách của khách sạn khác không được đọc.
- Báo cáo chỉ hiện số đếm, không có dữ liệu cá nhân của khách ở màn, tệp hay bản in (R-15-14-30). SRS gán Quản lý khách sạn và Chủ sở hữu, tệp luồng ghi `QUAN_LY`; luồng phẳng cấp quyền cho vai trò quản trị.
- Ba quyền theo `Controller/Action` ở SSO (A-09): `Reporting/GuestsByNationality`, `Reporting/GuestsByNationalityExport`, `Reporting/GuestsByNationalityPrint` [AI đề xuất tên]. Mã truy vết SRS: `M15-F14-VIEW`, `M15-F14-EXPORT`, `M15-F14-PRINT`. Không có quyền ghi vì chức năng không ghi.

## Tác động bảng
Toàn bộ là SELECT qua khung nhìn công bố (VW-xx); chức năng không INSERT, UPDATE hay DELETE bảng nghiệp vụ nào.

| Bảng | Thao tác | Cột |
|---|---|---|
| `TimeSystem` | SELECT | `HotelId`, `Date` (ngày hệ thống D, VW-01) |
| `Hotel` | SELECT | `Id`, `Code`, `Name`, `Status`, `Address`, `CompanyReportTitle1`, `CompanyReportTitle2`, `Logo` (ô Khách sạn và tiêu đề tệp Xuất, In, VW-07) |
| `ReservationRoom` | SELECT | `Id`, `ReservationId`, `HotelId`, `Status`, `CheckInTime`, `CheckOutTime` (VW-03 dạng danh sách lọc khoảng ngày giao, khoảng ngày trả; số phòng-đơn của tập là tổng số dòng) |
| `ReservationRoomCustomer` | SELECT | `ReservationRoomId`, `HotelId`, `CustomerId`, `CheckInTime`, `CheckOutTime` (VW-21: giờ vào và giờ rời riêng của khách; mỗi dòng trả kèm `Status` của phòng-đơn) |
| `Customer` | SELECT | `Id`, `HotelId`, `NationalityId`, `GuestClassId`, `IsAnonymized` (VW-09 nhóm (b); KHÔNG đọc bảy cột cá nhân, số giấy tờ hay liên hệ; `FullName` có trong danh sách cột cố định của VW-09 nhưng báo cáo này không dùng) |
| `GuestClass` | SELECT | `Id`, `Name`, `IsHighlighted` (VW-10, tra theo `Id`) |
| `adm.Nationality` (lõi) | SELECT | `Id`, `Name`, `IsMainCurrency` (VW-10, tra theo `Id`; cờ khách trong nước, R-15-14-16). Bảng lõi, không nằm ở `sql-table/` nên không khai ở `tables:` (A-58) |
| `adm.User` (lõi) | SELECT | `Id`, `DisplayName` — hiện tên người thực hiện ở tiêu đề tệp Xuất và bản In. Bảng lõi, không khai ở `tables:` |
| `adm.Log` (lõi) | INSERT | một dòng mỗi lần Xuất và mỗi lần In (R-15-14-34): người thực hiện, thời điểm, tên báo cáo, `DepartmentId` là khách sạn, bộ lọc; Xem không ghi. Bảng lõi, không khai ở `tables:` |
| Mọi bảng nghiệp vụ | INSERT / UPDATE / DELETE | Không có |

## Giao diện
[AI đề xuất — chờ dev duyệt, Q-70] Căn cứ (D10): bố cục, cỡ, nút và trạng thái lấy từ khung FE (`analytics-dashboard` — khuôn "xuất sổ / thống kê", khối `stat-card` (`.g-stat-tiles` và `card-stat`), `readonly-table` có `paging`, `ct-field` loại `choice` và `date`, `g-empty-state`, `g-error-state`, `g-loading` trong `fe-ui-catalog.yaml`, `ux/kinds/analytics-dashboard.md`, `ux/kinds/list.md` L6, `ux-global.md` §1); cột, bộ lọc và thông điệp lấy từ bảng Hành động, Trường dữ liệu và AC-M15-135…139, 152, 205, 221 của SRS. **SRS chỉ mô tả bằng chữ, không có mockup**, nên bố cục là thiết kế mới của AI. **Màn xem (D11):** không áp dụng — dòng của bảng là số đếm theo quốc tịch hoặc hạng chứ không phải một bản ghi, và SRS cấm hộp chi tiết, ô tìm khách và danh sách khách (BR-M15-115). Năm điểm UI-15-14-1…5 là **điểm chung của báo cáo MOD-15** (cùng cách diễn đạt ở mọi tệp F-15-xx để dễ gộp); UI-15-14-6…11 riêng của báo cáo này.

**Màn và luồng.** M1 Khách theo quốc tịch và hạng khách (`analytics-dashboard`, chỉ đọc, một trang): hàng lọc → khối tổng hợp 5 ô số → card báo cáo (MỘT bảng, đổi cột theo ô Xem theo). Không có hộp thoại, không có hộp xác nhận, không có hành động trên dòng.

**Hàng lọc (M1).** Khách sạn (bắt buộc) · Từ ngày (bắt buộc, `date`) · Đến ngày (bắt buộc, `date`) · Xem theo (`choice` hai nút: Theo quốc tịch · Theo hạng khách; mặc định Theo quốc tịch) · `Xem` (primary; khoá khi chưa chọn khách sạn, chưa có ngày hệ thống hoặc đang chạy) · `Đặt lại bộ lọc` (icon-only, giữ khách sạn) · `Xuất Excel` và `In` (outlined; khoá khi chưa chạy hoặc đang lỗi). KHÔNG có ô tìm khách.

**Khối tổng hợp (5 ô).** Dải `g-stat-tiles`, mỗi ô `card-stat` có số, đơn vị và kỳ: Khách trong nước · Khách nước ngoài · Đã ẩn danh hoá · Tổng số khách (đơn vị "khách") · Phòng-đơn lưu trú chưa gán khách (đơn vị "phòng-đơn"). Luôn hiện đủ 5 ô với "0" rồi điền khi có kết quả (UI-15-14-6). Khối không đổi khi đổi ô Xem theo.

**Card báo cáo.** Đầu card: tiêu đề, dòng phụ "Số liệu lúc dd/MM/yyyy HH:mm · Ngày hệ thống dd/MM/yyyy". Bảng không có cột STT (bảng tổng hợp theo nhóm). Theo quốc tịch: Quốc tịch · Trong nước (pill có viền "Có" hoặc "Không") · Số khách · Tỷ trọng (%) (4 cột). Theo hạng khách: Hạng khách · Nổi bật (pill "Có" hoặc "Không") · Số khách · Tỷ trọng (%) (4 cột). Hai dòng đặc biệt ở cuối bảng: "Chưa phân hạng" (chỉ Theo hạng) rồi "Đã ẩn danh hoá" (UI-15-14-8). Hàng Tổng ở cuối kèm chú thích Tạm tính khi khoảng có ngày D (UI-15-14-9); phân trang 20 / 50 / 100 (mặc định 50) kèm tổng số dòng.

**Trạng thái.** Theo UI-15-14-5; kỳ không có phòng-đơn lưu trú: bảng rỗng, năm ô số hiện 0, tỷ trọng "-". **Thông báo.** Lỗi bộ lọc dưới ô theo R-15-14-7; lỗi Xuất, In theo bảng "Ngoại lệ & mã lỗi" (toast). Không có hộp xác nhận.

**Hình phác (M1, Theo quốc tịch).**
```
 M1  Khách theo quốc tịch và hạng khách                                              [?]
 Khách sạn [Khách sạn A v]  Từ [01/11/2026]  Đến [10/11/2026]  Xem theo (Theo quốc tịch|Theo hạng khách)
 [Xem] [↺] [Xuất Excel] [In]

 ┌ Trong nước ┐┌ Nước ngoài ┐┌ Đã ẩn danh hoá ┐┌ Tổng số khách ┐┌ Phòng-đơn chưa gán khách ┐
 │     3 khách ││    2 khách ││       1 khách  ││     6 khách   ││         1 phòng-đơn      │
 └────────────┘└────────────┘└────────────────┘└───────────────┘└──────────────────────────┘
 ┌ Khách theo quốc tịch ─ Số liệu lúc 10/11/2026 09:30 · Ngày hệ thống 10/11/2026 ─────────────┐
 │ Quốc tịch            Trong nước     Số khách    Tỷ trọng (%)                               │
 │ Việt Nam               [Có]               3            50.0                                │
 │ Hàn Quốc               [Không]            2            33.3                                │
 │ Đã ẩn danh hoá          —                 1            16.7                                │
 │ Tổng                                      6           100.0                                │
 │                                  Hiển thị 1–3 / 3 dòng   Dòng/trang [50 v]                 │
 └──────────────────────────────────────────────────────────────────────────────────────────────┘
```

**Điểm cần dev quyết**
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-15-14-1 | **Điểm chung của báo cáo MOD-15 — bố cục.** `analytics-dashboard` theo khuôn "xuất sổ / thống kê": `fix-page--fill` > `g-header` > hàng lọc cỡ `sm` > card báo cáo `g-card--titled` có dòng phụ "Số liệu lúc dd/MM/yyyy HH:mm · Ngày hệ thống dd/MM/yyyy"; bảng `readonly-table` phân trang ở máy chủ (20 / 50 / 100, mặc định 50; bảng có số dòng cố định nhỏ không phân trang) kèm hàng Tổng; bảng tổng hợp theo nhóm không có cột STT, bảng liệt kê bản ghi có STT; không có ô tìm ở tiêu đề cột (mọi bộ lọc nằm ở hàng lọc chung) | `list` (L4: tìm ở tiêu đề cột, `Xuất` ở `pageActions`): quen với màn danh mục, nhưng báo cáo là truy vấn tổng hợp theo kỳ chứ không phải danh sách bản ghi, và `list` đòi `SearchPaged`, `Count` và ô tìm từng cột (ngoài SRS) |
| UI-15-14-2 | **Điểm chung của báo cáo MOD-15 — bộ lọc khách sạn và ngày.** Hàng lọc theo thứ tự: Khách sạn (bắt buộc, chọn một, gồm khách sạn Ngừng sử dụng kèm nhãn; tự chọn khi chỉ có một khách sạn; nhớ lần chọn gần nhất trong phiên) → Từ ngày → Đến ngày (ô `date`, mặc định theo ngày hệ thống D của khách sạn) → ô riêng của báo cáo → `Xem` (primary) → `Đặt lại bộ lọc` (icon-only, giữ khách sạn). Chỉ bấm `Xem` mới chạy; lỗi ngày hiện dưới ô theo thứ tự BR-M15-006 và không gửi; đổi khách sạn thì ô lọc theo danh mục về trống và ngày về mặc định theo D mới | Chạy ngay khi đổi ô (bỏ nút `Xem`): ít thao tác hơn nhưng mỗi lần đổi ô là một truy vấn tới 366 ngày (có thể vài giây); hoặc đặt ô Khách sạn lên thanh dùng chung của MOD-15 (cần khung chọn khách sạn dùng chung, chưa kiểm) |
| UI-15-14-3 | **Điểm chung của báo cáo MOD-15 — Xuất.** Nút `Xuất Excel` (outlined, giữ chữ) ở cuối hàng lọc, vai trò `Export`; khoá khi báo cáo chưa chạy hoặc đang lỗi; lúc chạy khoá nút và toast "Đang tạo tệp…"; lỗi (vượt trần dòng, không ghi được nhật ký) hiện toast đúng câu của máy chủ; tệp lấy bộ lọc của lần Xem gần nhất, không phải ô đang sửa dở | Cảnh báo "Bộ lọc đã đổi, bấm Xem lại trước khi xuất" khi ô lọc khác lần Xem gần nhất (chặt hơn, thêm một bước); hoặc đặt nút ở đầu từng card (mẫu `place-statistics`, nhưng báo cáo nhiều bảng vẫn xuất MỘT tệp) |
| UI-15-14-4 | **Điểm chung của báo cáo MOD-15 — In.** Chỉ báo cáo có mã PRINT trong SRS mới có nút `In` (outlined, cạnh `Xuất Excel`, khoá cùng điều kiện): máy chủ ghi nhật ký rồi giao diện mở bản xem trước in của trình duyệt (`window.print()` trên khung in `@media print` gồm tiêu đề khách sạn, tên báo cáo, bộ lọc, "Số liệu lúc", người thực hiện, bảng); khung FE CHƯA có tiền lệ nút In (catalog không có loại in; chưa kiểm) nên đây là phương án tự dựng. **Báo cáo này có mã PRINT nên CÓ nút `In`** | Bỏ `In`, chỉ giữ Xuất (khớp F-15-11 và F-15-12 của SRS nhưng lệch mã `M15-F14-PRINT`); hoặc `In` = tải PDF từ máy chủ (cần thư viện tạo PDF ở BE, ngoài SRS) |
| UI-15-14-5 | **Điểm chung của báo cáo MOD-15 — trạng thái rỗng, lỗi, đang tải.** Chưa chọn khách sạn: câu hướng dẫn "Chọn khách sạn để xem báo cáo", nút `Xem` khoá; chưa có ngày hệ thống: "Khách sạn chưa có ngày hệ thống" và khoá `Xem`. Đang tải: lần đầu `g-skeleton`, chạy lại giữ bảng cũ kèm lớp phủ `g-loading` mờ nhẹ, quá 5 giây thêm chữ "Đang tính báo cáo…". Rỗng: `g-empty-state` "Không có dữ liệu trong khoảng đã chọn", hàng Tổng 0. Lỗi: `g-error-state` "Lỗi tính báo cáo, vui lòng thử lại." kèm `Thử lại`, KHÔNG hiện số một phần, `Xuất` và `In` khoá | Giữ số cũ khi lỗi: lệch BR-M15-011 và dễ nhầm với kỳ mới; skeleton cả khi chạy lại: bố cục nhảy |
| UI-15-14-6 | Khối tổng hợp là dải 5 ô `card-stat` (không dựng biểu đồ); luôn vẽ đủ 5 ô với "0" rồi điền khi có kết quả (không skeleton, không khối lỗi thay ô, đúng L6); mỗi ô kèm đơn vị và kỳ; ô "Phòng-đơn lưu trú chưa gán khách" dùng `card-stat--alert` khi lớn hơn 0 (dữ liệu cũ cần rà) | Bốn ô và dòng chú thích riêng cho phòng-đơn chưa gán khách (gọn nhưng dễ bỏ sót); hoặc bảng nhỏ hai cột thay dải ô (đọc nhanh kém hơn) |
| UI-15-14-7 | Ô Xem theo là nhóm nút `choice` hai giá trị; đổi cách xem rồi bấm `Xem`; khối tổng hợp không đổi, bảng đổi cột đầu và cột cờ (Trong nước hoặc Nổi bật) | Hiện hai bảng cạnh nhau cùng lúc (không cần ô Xem theo, nhưng gấp đôi truy vấn đếm và lệch SRS "mỗi cách là một bảng") |
| UI-15-14-8 | Dòng "Chưa phân hạng" rồi "Đã ẩn danh hoá" nằm cuối bảng, trước hàng Tổng; "Đã ẩn danh hoá" chữ xám, ô cờ hiện "—" (không có Trong nước hay Nổi bật); có `title` giải thích "không chia theo quốc tịch hay hạng" | Tách "Đã ẩn danh hoá" thành chú thích ngoài bảng: gọn hơn nhưng hàng Tổng không còn khớp tổng các dòng nhìn thấy |
| UI-15-14-9 | Chú thích Tạm tính là dòng chữ nhỏ ngay dưới hàng Tổng, chỉ hiện khi khoảng có ngày D, có trong Xuất và In | Dải `g-note--warn` ở đầu card: dễ thấy hơn nhưng đẩy bảng xuống |
| UI-15-14-10 | KHÔNG có hành động nào trên dòng: không bấm số khách để xem danh sách khách, không ô tìm khách, không hộp chi tiết (BR-M15-115, BR-M15-012) | Bấm số khách mở danh sách khách (ngoài SRS: cần mã `M15-F14-VIEW_DETAIL` mới, đọc cột nhóm (c) của VW-09 là điều SRS cấm; phải rà lại BR-M15-012, BR-M15-160, D90) |
| UI-15-14-11 | Không có biểu đồ (SRS chỉ đòi khối số và bảng) | Thêm biểu đồ tròn Trong nước, Nước ngoài, Đã ẩn danh hoá (ba phần, đúng giới hạn ≤ 6 phần của khung) cạnh khối tổng hợp (ngoài SRS; cần `echarts.use` và thêm vùng bố cục) |

## Còn mở
- Giao diện (Q-70): M1 và mười một điểm UI-15-14-1…11 ở trên (UI-15-14-1…5 là điểm chung của báo cáo MOD-15), chờ dev duyệt (D2).
- **OQ-M15-033** (SRS) — các định nghĩa do người viết SRS chọn cho bốn báo cáo thống kê, chờ Quản lý khách sạn xác nhận; phần của F-15-14 là (b) và (f): khách đã ẩn danh hoá vào một dòng riêng không chia theo quốc tịch và hạng; khách lưu trú tính theo khoảng ngày của phòng-đơn Checkin và Checkout kể cả thuê giờ (khách trả phòng đúng `Từ ngày` vẫn tính); khách của phòng-đơn tính theo giờ vào và giờ rời riêng của khách, khách đã gỡ không tính, số khách là số đã gán. Đang dùng đúng các định nghĩa này (R-15-14-11, R-15-14-13, R-15-14-19).
- **OQ-M15-021** (SRS) — trần Xuất 50,000 dòng, trần In 2,000 dòng và mốc 60 giây là hằng số giao diện do người viết đề xuất (R-15-14-36); ngưỡng 10 giây thêm bảng đệm (EP-06) chưa đo.
- Vì còn các câu trên nên `trang_thai: de-xuat`.
- **Điểm lệch cờ khách trong nước (đã chốt ở A-15, A-58, ghi để đối chiếu với tài liệu cũ):** SRS (VW-10, `05_du-lieu.md`, BR-M15-117, BR-M15-118, cột "Trong nước" của bảng Trường dữ liệu) ghi `Nationality.IsDomestic`; lõi KHÔNG có cột này mà có `Nationality.IsMainCurrency` ("Nội tệ", luôn đúng MỘT bản ghi, `VN`). Đang dùng: `IsMainCurrency` (R-15-14-16), nên chỉ MỘT quốc tịch là "trong nước" (SRS cho đặt cờ ở nhiều quốc tịch là chỗ lỏng của SRS, không giữ); không ảnh hưởng DDL (bảng lõi, không tạo tệp); khách thuộc quốc tịch trong nước nhưng ở dòng "Đã ẩn danh hoá" không vào Khách trong nước. Dữ liệu khởi tạo `VN` mang `IsMainCurrency` = 1 là việc của SSO (A-58 (4)), PMS chỉ đọc.
- Ghi nhận lệch để dev biết (không có mã câu hỏi): (a) `Nationality` là bảng của lõi nên báo cáo đọc `adm.Nationality.Name` và `IsMainCurrency` qua VW-10; tên cột lõi chưa kiểm ngoài script `adm`; (b) `GuestClass` là danh mục dùng chung không có `HotelId` (MOD-01), còn `Customer.GuestClassId` theo hồ sơ khách của khách sạn đang xem, nên hạng hiện đúng tên dùng chung; (c) danh sách cột cố định của VW-09 (BR-M15-160) gồm `FullName` dù F-15-14 không hiện họ tên: chấp nhận theo SRS, có thể bỏ `FullName` khỏi lời gọi của báo cáo này để giảm dữ liệu cá nhân đi qua máy chủ [AI đề xuất]; (d) `AC-M15-225` (số giấy tờ không lọt vào báo cáo) được `04_F14` liệt kê trong mục Nghiệm thu nhưng nằm ở `07_nghiem-thu.md` chung, không ở `07_nghiem-thu_F14.md`; (e) hiệu năng (AC-M15-182): `ReservationRoom` chưa có chỉ mục bắt đầu bằng `HotelId` cho khoảng ngày trả (VW-03 lọc ngày trả); theo BR-M15-004 chưa đo thì không thêm chỉ mục; (f) người xem: SRS gán Quản lý khách sạn và Chủ sở hữu, tệp luồng ghi `QUAN_LY` (A-54), chưa lệch hành vi vì luồng phẳng; (g) tên người dùng của Người thực hiện đọc `adm.User.DisplayName`, tên cột lõi chưa kiểm; (h) `Controller/Action` của ba quyền là tên đề xuất, chốt ở GĐ 6.
