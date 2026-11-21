---
id: F-15-01
name: Công suất phòng (Occupancy)
module: Reporting
module_no: 15
actor: QUAN_LY — Quản lý khách sạn
trang_thai: de-xuat
ma: chua-sinh
sources: [16_NEW_BusinessFlow §2.13 §4, doc/modules/MOD-15_bao-cao-dashboard/04_F01_cong-suat-phong-occupancy.md, doc/modules/MOD-15_bao-cao-dashboard/01_quy-tac-chung.md, doc/modules/MOD-15_bao-cao-dashboard/05_du-lieu.md, doc/modules/MOD-15_bao-cao-dashboard/07_nghiem-thu_F01.md, doc/modules/MOD-15_bao-cao-dashboard/08_diem-mo.md, A-09, A-10, A-15, A-54, A-59, A-60, A-67, A-74, Q-69, BR-M15-004, BR-M15-006, BR-M15-007, BR-M15-013, BR-M15-014, BR-M15-017, BR-M15-018, BR-M15-019, BR-M15-147, DC-01, DC-14, EP-06, GAP-34, VW-01, VW-02, VW-03, VW-04, VW-07, VW-14, XF-19, XF-20, OQ-M15-021, OQ-M15-045, OQ-M15-055, OQ-M15-059]
tables:
  - sql-table/TimeSystem.sql | chi-doc
  - sql-table/Hotel.sql | chi-doc
  - sql-table/Zone.sql | chi-doc
  - sql-table/RoomType.sql | chi-doc
  - sql-table/Room.sql | chi-doc
  - sql-table/RoomBlock.sql | chi-doc
  - sql-table/ReservationRoom.sql | chi-doc
  - sql-table/Reservation.sql | chi-doc
  - sql-table/NightAuditLog.sql | chi-doc
  - sql-table/NightAuditAvailability.sql | chi-doc
enums: [ERentalType, EReservationRoomStatus, ENightAuditAction, EZoneType, ERoomBlockType]
open: [Q-70, OQ-M15-021, OQ-M15-045, OQ-M15-055, OQ-M15-059]
---

# F-15-01 — Công suất phòng (Occupancy)

## Mục tiêu
Cho Lễ tân và Quản lý khách sạn xem tỷ lệ phòng-đêm đã bán trên phòng-đêm khả dụng của MỘT khách sạn, theo từng ngày hoặc theo từng loại phòng, trong một khoảng ngày không vượt ngày hệ thống. Mẫu số loại trừ phòng bị khoá và phòng ngừng sử dụng để công suất phản ánh đúng số phòng có thể bán; ngày hệ thống chưa đóng ghi nhãn "Tạm tính". Báo cáo chỉ đọc qua khung nhìn của module khác, không ghi dữ liệu và không lưu số liệu (BR-M15-004).

Báo cáo thuộc luồng 13 "Xem dữ liệu" (tệp luồng `16_NEW_BusinessFlow.md` mục 2.13), nằm ở §4 (không đổi trạng thái, không phải key quy trình, không có hành động nhật ký quy trình); người xem chính ghi QUAN_LY ở tệp luồng, SRS ghi Lễ tân và GM (người xem chi tiết chốt ở GĐ 4, A-54).

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO; quyền theo `Controller/Action` ở SSO, giai đoạn 1 luồng phẳng nên vai trò quản trị có mọi quyền (A-09, D12).
- Khách sạn được chọn thuộc tập khách sạn xem được của người dùng khi lõi đã cấu hình phân quyền (INV-05); luồng phẳng thì mọi khách sạn.
- Khách sạn đã có dòng ngày hệ thống ở `TimeSystem` (VW-01); chưa có thì báo cáo không chạy (BR-M15-006).
- Các khung nhìn module chủ đã công bố: VW-02 và VW-03 (MOD-06), VW-14 (MOD-11), VW-07 (MOD-02), VW-04 (MOD-06, chỉ cho hộp chi tiết). MOD-15 không có bảng riêng (A-74).

## Luồng chính
**Xem báo cáo** (M15-F01-VIEW)
1. Người dùng mở báo cáo: giao diện hiện bộ lọc với giá trị mặc định (Từ ngày = D − 6, Đến ngày = D, Cách xem Theo ngày, Loại phòng trống nghĩa là mọi loại); ô Khách sạn chọn theo thứ tự BR-M15-001; máy chủ đọc ngày hệ thống D của khách sạn qua VW-01. Khách sạn chưa có ngày hệ thống: hiện "Khách sạn chưa có ngày hệ thống" và khoá nút Xem.
2. Người dùng chỉnh các ô lọc rồi bấm Xem: giao diện kiểm theo thứ tự BR-M15-006 và BR-M15-017 (ngày trống hoặc sai định dạng, Từ ngày không lớn hơn Đến ngày, Đến ngày không lớn hơn D, khoảng không quá 366 ngày); sai thì báo ngay dưới ô và không gửi.
3. Máy chủ kiểm lại mọi tham số, đối chiếu `HotelId` của yêu cầu với tập khách sạn đã gán và với `HotelId` của mọi mã loại phòng trong yêu cầu, rồi đọc: (a) VW-14 dòng Close của từng ngày đã đóng trong khoảng cùng các dòng `NightAuditAvailability` của dòng đó; (b) VW-02 MỘT lần dạng bảng theo khoảng ngày (ngày, loại phòng, `TotalRooms`, `HeldRooms`); (c) VW-03 dạng đếm nhóm theo (ngày, loại phòng, `RentalType`, `Status`) bằng một truy vấn logic (đọc mọi trang rồi cộng dồn); (d) VW-07 tên loại phòng và thứ tự.
4. Máy chủ ghép Phòng khả dụng, Phòng bán, Đã đặt chưa đến; tính Phòng chưa bán và Công suất; cộng theo ngày hoặc theo loại phòng; tính hàng Tổng từ tổng; gán nhãn Tạm tính cho đêm D; kiểm phép cộng; trả trang đầu kèm tổng số dòng, "Số liệu lúc" và ngày hệ thống D. Lỗi hoặc quá 60 giây ở một lần đọc: dừng, không hiện số một phần.
5. Giao diện hiện bảng và hàng Tổng. Đổi trang hoặc cỡ trang: máy chủ trả trang mới. Đổi khách sạn rồi bấm Xem lại: ô Loại phòng về trống và ô ngày về mặc định theo D của khách sạn mới; kết quả chỉ có số liệu của khách sạn mới.

**Xem chi tiết Phòng bán** (M15-F01-VIEW_DETAIL, theo LF-M15-03)
1. Người dùng bấm con số ở cột Phòng bán của một dòng ngày X (chỉ ở cách xem Theo ngày; khoá khi Phòng bán bằng 0): hộp chi tiết mở với đúng khách sạn và bộ lọc Loại phòng, khoá của dòng là ngày X.
2. Máy chủ đối chiếu `HotelId` như bước 3 ở trên, đọc VW-03 dạng danh sách (phân trang) các phòng-đơn thuê theo ngày, Checkin hoặc Checkout, giao đêm X, ghép `BookingReference` và `OrdererFullName` (VW-04), mã phòng và tên loại phòng (VW-07); bỏ phòng-đơn có ngày nhận bằng ngày trả.
3. Giao diện hiện danh sách phân trang; số dòng bằng đúng Phòng bán của dòng đã bấm. Người dùng bấm Đóng: đóng hộp, không đổi gì.

**Xuất và In** (M15-F01-EXPORT, M15-F01-PRINT, theo LF-M15-02)
1. Người dùng bấm Xuất hoặc In khi báo cáo đang hiện số liệu; hai nút khoá khi báo cáo chưa chạy hoặc đang lỗi.
2. Máy chủ chạy lại truy vấn với đúng bộ lọc của lần Xem gần nhất (cả Cách xem đang chọn), lấy mọi dòng khớp bộ lọc, qua cùng các kiểm tra của bước 3 ở trên; kiểm trần dòng (Xuất 50,000, In 2,000).
3. Máy chủ ghi nhật ký của lõi TRƯỚC khi tạo tệp hoặc mở bản in; không ghi được thì dừng, không tạo tệp, không mở bản in.
4. Máy chủ trả tệp `.xlsx` hoặc trang in kèm tiêu đề khách sạn, tên báo cáo, bộ lọc, "Số liệu lúc" của lần chạy lại này và người thực hiện; không lưu tệp ở máy chủ.

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-15-01-1 | Báo cáo thuộc luồng 13, không có key quy trình, không có trạng thái, không có hành động nhật ký quy trình; chỉ đọc. Quyền theo `Controller/Action` ở SSO (A-09); mã SRS `M15-F01-VIEW`, `M15-F01-VIEW_DETAIL`, `M15-F01-EXPORT`, `M15-F01-PRINT` chỉ là cột truy vết. | 16_NEW_BusinessFlow §2.13 §4, A-09, A-54, BR-M15-016 |
| R-15-01-2 | MOD-15 KHÔNG ghi dữ liệu nghiệp vụ, KHÔNG gọi lệnh ghi (CMD-01…CMD-09), KHÔNG nhận sự kiện, KHÔNG đăng ký kiểm vào cổng chặn nào, KHÔNG có bảng riêng và KHÔNG lưu số liệu báo cáo; một lần Xem, Xuất hoặc In không tạo, sửa, xoá bản ghi nào. | BR-M15-004, A-74, AC-M15-006 |
| R-15-01-3 | Mỗi lần xem tính số liệu của đúng MỘT khách sạn, chọn ở ô Khách sạn (bắt buộc), không có lựa chọn "Tất cả khách sạn" và không dòng cộng gộp hai khách sạn. Mặc định ô Khách sạn: tập xem được chỉ có một khách sạn thì tự chọn; không thì khách sạn chọn gần nhất ở một báo cáo bất kỳ trong cùng phiên, miễn là còn thuộc tập (mã không còn thuộc tập thì bỏ); chưa có thì trống và báo cáo chưa chạy. | BR-M15-001, D21, AC-M15-001, AC-M15-186 |
| R-15-01-4 | Khi đổi khách sạn: ô Loại phòng về trống (không gửi mã của khách sạn cũ), ô Từ ngày và Đến ngày về mặc định theo ngày hệ thống D của khách sạn mới; ô Cách xem giữ nguyên. | BR-M15-001, BR-M15-015, AC-M15-183 |
| R-15-01-5 | Danh sách ô Khách sạn đọc từ VW-07, gồm cả khách sạn Ngừng sử dụng kèm nhãn "Ngừng sử dụng" (báo cáo vẫn xem được dữ liệu cũ); khi lõi đã cấu hình phân quyền chỉ gồm khách sạn thuộc tập đã gán, chưa cấu hình (luồng phẳng) gồm mọi khách sạn. | BR-M15-002, GAP-35, INV-05, D12, AC-M15-002, AC-M15-003 |
| R-15-01-6 | Máy chủ chặn truy cập chéo khách sạn ở mọi yêu cầu, kể cả gọi thẳng API: `HotelId` của yêu cầu không thuộc tập đã gán thì từ chối "Bạn không có quyền xem dữ liệu của khách sạn này." và không trả dữ liệu; một mã loại phòng hoặc mã phòng-đơn trong yêu cầu không thuộc `HotelId` của yêu cầu thì trả "Không tìm thấy dữ liệu." cho CẢ yêu cầu, không bỏ riêng mã sai để chạy phần còn lại. Ẩn nút ở giao diện không thay được việc chặn này. | BR-M15-003, A-10, INV-05, INV-16, DC-02, AC-M15-004, AC-M15-005, AC-M15-188 |
| R-15-01-7 | Dữ liệu của module khác chỉ đọc qua khung nhìn do module chủ công bố (VW-01, VW-02, VW-03, VW-04, VW-07, VW-14), KHÔNG dùng cột ngoài danh sách công bố. Phòng khả dụng chỉ lấy từ VW-02 và từ số chốt của VW-14; MOD-15 KHÔNG tự tính tồn phòng. | BR-M15-005, AC-M15-007 |
| R-15-01-8 | Ngày hệ thống D đọc từ VW-01; mọi giá trị mặc định về ngày, nhãn "Tạm tính" và mọi phép so sánh ngày dùng D, không dùng ngày đồng hồ. Khách sạn chưa có ngày hệ thống: hiện "Khách sạn chưa có ngày hệ thống" và khoá nút Xem. Giờ hiển thị theo UTC+7. | BR-M15-006, DC-01, AC-M15-008, AC-M15-009 |
| R-15-01-9 | Mặc định Từ ngày là D trừ 6 ngày và Đến ngày là D (bảy ngày gần nhất); khoảng tính cả hai đầu. | BR-M15-017, AC-M15-025 |
| R-15-01-10 | Giao diện kiểm bộ lọc ngày theo thứ tự và báo lỗi đầu tiên gặp, ngay dưới ô, không chạy: (1) ô ngày trống thì "Hãy chọn Từ ngày và Đến ngày", sai định dạng thì "Ngày không hợp lệ"; (2) Từ ngày không lớn hơn Đến ngày, sai thì "Từ ngày phải nhỏ hơn hoặc bằng Đến ngày"; (3) Đến ngày không lớn hơn D, sai thì "Công suất chỉ tính tới ngày hệ thống; dự báo công suất không nằm trong phạm vi."; (4) số ngày không quá 366, sai thì "Khoảng ngày tối đa là 366 ngày". Máy chủ kiểm lại bằng cùng điều kiện và cùng thông điệp, không tin giao diện. | BR-M15-006, BR-M15-007, BR-M15-017, AC-M15-010, AC-M15-025 |
| R-15-01-11 | Máy chủ từ chối "Tham số không hợp lệ" và không trả dữ liệu khi `ViewMode` ngoài 0 và 1, hoặc cỡ trang ngoài 20, 50, 100. | BR-M15-006, AC-M15-184 |
| R-15-01-12 | Ô Loại phòng (`RoomTypeIds`) chọn nhiều, liệt kê loại phòng của khách sạn đang chọn kể cả loại Ngừng sử dụng kèm nhãn "Ngừng sử dụng"; không chọn loại nào được hiểu là mọi loại; có liên kết Chọn tất cả và Bỏ tất cả. Loại phòng chọn là tập con của mẫu số và của Phòng bán: chọn riêng một loại thì hàng Tổng chỉ tính loại đó. | BR-M15-015, BR-M15-022, AC-M15-019, AC-M15-027 |
| R-15-01-13 | Mỗi ngày X của khoảng là một đêm: đêm X bắt đầu ngày X và kết thúc ngày X cộng một. Đêm D (ngày hệ thống, chưa đóng) hiển thị nhãn "Tạm tính" ở cột Số liệu kèm câu "Ngày chưa đóng, số liệu có thể đổi tới khi đóng ngày."; ở cách xem Theo loại phòng và ở hàng Tổng, khi khoảng có đêm D thì hiện dòng chú thích "Gồm ngày hệ thống chưa đóng: số liệu của ngày [D] là Tạm tính."; đêm nhỏ hơn D không có nhãn. | BR-M15-017, DC-01, AC-M15-088 |
| R-15-01-14 | Phòng khả dụng của đêm X cho một loại phòng, nhóm (a): X nhỏ hơn D và dòng `NightAuditLog` loại Close có `Id` lớn nhất của ngày X có dòng `NightAuditAvailability` của loại phòng đó (VW-14) thì lấy `AvailableRooms` đã chốt lúc đóng ngày; loại phòng không có dòng lưu của một ngày đã có dòng lưu thì tính 0. Dòng `SetDate` và dòng `Reopen` không phải ngày đã đóng. | BR-M15-018, XF-31, OQ-M15-014 (đã đóng), AC-M15-090 |
| R-15-01-15 | Phòng khả dụng của đêm X, nhóm (b): X bằng D chưa đóng, ngày đã đóng trước bản 0.4.0 chưa có dòng lưu, ngày bị bỏ qua khi sửa ngày hệ thống, ngày đã mở lại và chưa đóng lại: lấy `TotalRooms` mà VW-02 trả cho loại phòng với khoảng một đêm [X, X+1), tính từ cấu hình hiện có. VW-02 được đọc MỘT lần dạng bảng theo khoảng ngày cho cả báo cáo, không gọi từng cặp (đêm, loại phòng). VW-02 chỉ tính phòng-đơn Booked và Checkin nên KHÔNG dùng để đếm Phòng bán. | BR-M15-018, BR-M15-007, AC-M15-090, AC-M15-091 |
| R-15-01-16 | Đổi cấu hình phòng sau khi đóng ngày (thêm phòng, ngừng sử dụng, khoá phòng có ngày bắt đầu trong quá khứ) KHÔNG đổi Phòng khả dụng của đêm thuộc nhóm (a); đêm thuộc nhóm (b) vẫn đổi theo cấu hình hiện có. | BR-M15-018, OQ-M15-011 (đã đóng) |
| R-15-01-17 | Mẫu số loại trừ phòng bị khoá hiệu lực (`RoomBlock.Type` OutOfOrder 0 hoặc OutOfService 1, hiệu lực theo GAP-34) và phòng ngừng sử dụng; `TotalRooms` là số phòng cho thuê của khu vực loại Hotel (0), phòng thuộc khu vực Kitchen, SPA, Other không tính. Phòng khả dụng của nhiều loại là tổng theo loại. | BR-M15-018, GAP-34, OQ-M15-006 (đã đóng), XF-19 |
| R-15-01-18 | Phòng bán của đêm X là số phòng-đơn trong VW-03 thoả cả năm điều kiện: cùng khách sạn; thuộc loại phòng được chọn; `RentalType` Day (0); `Status` Checkin (3) hoặc Checkout (4); ngày của `CheckInTime` không sau X và X nhỏ hơn ngày của `CheckOutTime`. Phòng-đơn Checkin có ngày trả bằng X (sắp trả) không tính đêm X; phòng-đơn Checkout tính các đêm từ ngày nhận tới trước ngày trả thực tế; Booked chưa đến, Cancel và NoShow KHÔNG tính. | BR-M15-019, OQ-M15-005 (đã đóng), SM-01, AC-M15-021, AC-M15-022 |
| R-15-01-19 | Phòng bán đếm từ VW-03 dạng đếm nhóm theo (ngày, loại phòng, `RentalType`, `Status`), lọc `RentalType` Day và `Status` Checkin hoặc Checkout, là MỘT truy vấn logic: máy chủ đọc mọi trang theo thứ tự cố định rồi cộng dồn (số trang bằng làm tròn lên của tổng số dòng nhóm chia 100), KHÔNG tải từng phòng-đơn của khoảng; báo cáo chỉ hiện số khi đã đọc xong mọi trang. `HeldRooms` và năm bộ đếm của VW-02 không dùng để đếm Phòng bán. | BR-M15-007, BR-M15-019, OQ-M15-013 (đã đóng), AC-M15-091, AC-M15-181 |
| R-15-01-20 | `CheckInTime` của VW-03 là ngày giờ nhận theo đơn và không đổi khi Check-in sớm hoặc muộn (giờ thực nằm ở `ActualCheckInTime`), nên Phòng bán đếm theo NGÀY NHẬN CỦA ĐƠN [CẦN XÁC NHẬN: OQ-M15-055]; mặc định giữ cách này. | BR-M15-019, OQ-M15-055, D91 |
| R-15-01-21 | Phòng-đơn `RentalType` Hour (1) KHÔNG tính vào Phòng bán, Phòng khả dụng hay Công suất, vì đơn vị của công suất là phòng-đêm (kể cả phòng-đơn thuê giờ qua nửa đêm). | BR-M15-020, OQ-M15-003 (đã đóng), AC-M15-023 |
| R-15-01-22 | Phòng chưa bán của đêm X bằng Phòng khả dụng trừ Phòng bán. Nhãn "Phòng chưa bán" (không dùng "Phòng trống") vì số này gồm cả phòng-đơn Booked chưa đến và phòng chưa có khách; khác "Phòng trống ngày mai" của Dashboard F-15-10 (theo `FreeRooms`) và khác ô Trống của sơ đồ phòng. | BR-M15-021, L1 H-07 |
| R-15-01-23 | Công suất (%) bằng Phòng bán chia Phòng khả dụng nhân 100, làm tròn nửa lên một chữ số thập phân; công suất của nhiều ngày hoặc nhiều loại phòng bằng tổng phòng-đêm bán chia tổng phòng-đêm khả dụng, KHÔNG phải trung bình cộng các phần trăm; Phòng khả dụng bằng 0 thì hiển thị "-" (không hiển thị 0, không báo lỗi); số tính ra hiển thị đúng, KHÔNG cắt về 100. Dấu thập phân là dấu chấm. | BR-M15-021, BR-M15-008, BR-M15-009, AC-M15-024, AC-M15-026 |
| R-15-01-24 | Cột Đã đặt chưa đến là số phòng-đơn `RentalType` Day, `Status` Booked (1), có ngày nhận không sau X và X nhỏ hơn ngày trả; gồm cả phòng-đơn của đơn tạm giữ (`IsHold`) vì chưa tách nhãn riêng [CẦN XÁC NHẬN: OQ-M15-059]; chỉ để tham khảo, KHÔNG nằm trong phép tính Phòng chưa bán và Công suất. | BR-M15-022, OQ-M15-059, AC-M15-022 |
| R-15-01-25 | Cách xem Theo ngày (`ViewMode` 0): mỗi ngày của khoảng một dòng, tăng dần, cột Ngày, Phòng khả dụng, Phòng bán, Đã đặt chưa đến, Phòng chưa bán, Công suất (%), Số liệu. Cách xem Theo loại phòng (`ViewMode` 1): mỗi loại phòng được chọn một dòng sắp theo `RoomType.Order` rồi `Code`, cột Loại phòng, Phòng-đêm khả dụng, Phòng-đêm bán, Phòng-đêm chưa bán, Công suất (%), cộng cả khoảng ngày. Cả hai cách có hàng Tổng ở cuối. | BR-M15-022, AC-M15-027 |
| R-15-01-26 | Cách xem Theo loại phòng đếm Phòng bán theo `RoomTypeId` HIỆN TẠI của phòng-đơn trong VW-03: phòng-đơn đã Đổi phòng sang loại khác thì mọi đêm của nó, kể cả các đêm trước khi đổi, tính vào loại phòng mới, trong khi Phòng khả dụng đã chốt của ngày đã đóng theo loại cũ; công suất một loại ở ngày đã qua có thể thấp hoặc vượt 100, tổng toàn khách sạn không đổi, không cắt về 100. Bảng có dòng chú thích "Phòng-đơn đã đổi sang loại phòng khác được tính theo loại phòng hiện tại của phòng-đơn." [CẦN XÁC NHẬN: OQ-M15-045; hạn chế chấp nhận ở giai đoạn 1]. | BR-M15-147, OQ-M15-045, AC-M15-217 |
| R-15-01-27 | Mọi bảng kết quả (kể cả bảng 366 dòng của cách Theo ngày) phân trang, sắp xếp và đếm tổng ở máy chủ: cỡ trang 20, 50 hoặc 100 (mặc định 50, tối đa 100), hiện tổng số dòng khớp bộ lọc; hàng Tổng tính trên TOÀN BỘ kết quả của bộ lọc, KHÔNG chỉ trang đang xem. Tối đa 366 ngày mỗi lần xem. | BR-M15-007, DC-14, AC-M15-011, AC-M15-092 |
| R-15-01-28 | Hộp chi tiết Phòng bán của ngày X liệt kê các phòng-đơn nằm trong Phòng bán của X: Mã đặt phòng (`BookingReference`), Phòng (`Room.Code`), Loại phòng, Ngày nhận, Ngày trả, Trạng thái (Đã nhận phòng cho Checkin, Đã trả phòng cho Checkout), Người đặt (`OrdererFullName`). Chỉ có ở cách Theo ngày, khoá khi Phòng bán của dòng bằng 0; danh sách phân trang theo DC-14; số dòng bằng đúng Phòng bán của dòng đã bấm. | BR-M15-023, BR-M15-007, AC-M15-028 |
| R-15-01-29 | Danh sách chi tiết chỉ giữ phòng-đơn có ngày của `CheckInTime` không sau X và X nhỏ hơn ngày của `CheckOutTime`, nên phòng-đơn thuê ngày có ngày nhận bằng ngày trả (ra trong ngày nhận, D80) không vào danh sách dù VW-03 trả về khi lọc khoảng ngày giao. | BR-M15-023, D80, AC-M15-217 |
| R-15-01-30 | Yêu cầu chi tiết chạy qua LF-M15-03 và máy chủ đối chiếu `HotelId`: mã phòng-đơn thuộc khách sạn khác bị từ chối ("Không tìm thấy dữ liệu."). | BR-M15-003, LF-M15-03, AC-M15-028 |
| R-15-01-31 | Báo cáo KHÔNG hiển thị, xuất hay in số giấy tờ của khách; cột Người đặt chỉ là họ tên người đặt đọc từ VW-04, đơn có người đặt đã ẩn danh hoá hiện đúng giá trị ẩn danh. VW-09 nhóm cột liên hệ và giấy tờ và VW-18 không được đọc. | BR-M15-012, BR-M15-160, AC-M15-016, AC-M15-225 |
| R-15-01-32 | Tên loại phòng và phòng đọc theo `Id` nên bản ghi Ngừng sử dụng vẫn hiện đúng tên ở dữ liệu cũ. | BR-M15-015, AC-M15-019 |
| R-15-01-33 | Cột đếm (Phòng khả dụng, Phòng bán, Đã đặt chưa đến, Phòng chưa bán và các cột Phòng-đêm) là số nguyên không âm; Phòng chưa bán có thể âm khi đặt vượt (Phòng bán lớn hơn Phòng khả dụng) và hiển thị số âm có dấu trừ. Dấu phân cách hàng nghìn là dấu phẩy. | BR-M15-008, BR-M15-021 [AI đề xuất phần Phòng chưa bán âm] |
| R-15-01-34 | Báo cáo ghi "Số liệu lúc" (ngày giờ UTC+7) của lần đọc đầu tiên của lần Xem và ngày hệ thống D tại thời điểm đó. F-15-01 không đọc VW-05 nên không có `ReadMark` và không có phần ngày D đọc lặp (BR-M15-010 không áp). Mỗi lần Xem, và mỗi lần chạy lại của Xuất hoặc In, lấy "Số liệu lúc" mới. | BR-M15-010 (c), AC-M15-014 |
| R-15-01-35 | Một truy vấn lỗi hoặc quá 60 giây (một lần Xem hoặc một lần Xuất), hoặc phép kiểm cộng sai (tổng các dòng khác hàng Tổng, tổng Phòng-đêm của hàng Tổng khác tổng cột đó của các dòng), thì hiện "Lỗi tính báo cáo, vui lòng thử lại.", KHÔNG hiện số nào của lần chạy đó kể cả tổng một phần, và khoá Xuất và In; máy chủ ghi nhật ký máy chủ (không phải nhật ký thao tác của lõi) tên phép kiểm, `HotelId`, bộ lọc và tối đa 20 mã gây lệch. Thông điệp riêng của khung nhìn không chuyển cho người dùng. | BR-M15-011, AC-M15-015, AC-M15-189 |
| R-15-01-36 | Không có dữ liệu trong khoảng đã chọn: hiện bảng rỗng kèm "Không có dữ liệu trong khoảng đã chọn" và hàng Tổng bằng 0. | LF-M15-01 bước 6 |
| R-15-01-37 | Xuất dùng đúng bộ lọc của lần Xem gần nhất, lấy mọi dòng khớp (không phân trang), tối đa 50,000 dòng mỗi tệp; In tối đa 2,000 dòng. Vượt trần thì KHÔNG tạo tệp, KHÔNG mở bản in, KHÔNG ghi nhật ký và hiện "Kết quả vượt [trần] dòng, hãy thu hẹp bộ lọc". Hai trần là hằng số giao diện [CẦN XÁC NHẬN: OQ-M15-021]. | BR-M15-014, OQ-M15-021, AC-M15-093 |
| R-15-01-38 | Tiêu đề tệp xuất và bản in gồm `CompanyReportTitle1`, `CompanyReportTitle2`, `Name`, `Address` và `Logo` của khách sạn (VW-07), tên báo cáo, bộ lọc, "Số liệu lúc" và người thực hiện. Tệp xuất là `.xlsx`; In mở bản xem trước in của trình duyệt; máy chủ trả tệp trong cùng yêu cầu và không lưu tệp. | BR-M15-014, VW-07, AC-M15-018 |
| R-15-01-39 | Mỗi lần Xuất hoặc In sinh MỘT dòng nhật ký của lõi (`adm.Log`) mang người thực hiện và thời điểm (do lõi ghi, DC-07), `ObjectType` là chức năng, `DepartmentId` là khách sạn, `Action` là chuỗi do PMS soạn gồm tên thao tác kèm mã truy vết `M15-F01-EXPORT` hoặc `M15-F01-PRINT`, khoảng ngày, Cách xem, Loại phòng đã chọn và số dòng của kết quả. Nhật ký ghi TRƯỚC khi tạo tệp hoặc mở bản in; không ghi được thì KHÔNG tạo tệp, KHÔNG mở bản in và hiện "Không ghi được nhật ký thao tác, vui lòng thử lại."; Xem và Xem chi tiết KHÔNG ghi nhật ký. | BR-M15-013, A-67, DC-07, AC-M15-017, AC-M15-094 |
| R-15-01-40 | Dòng nhật ký Xuất và In chỉ ghi tên thao tác, bộ lọc và số dòng; KHÔNG chép họ tên người đặt hay giá trị nào của `Customer` vào `adm.Log` (`adm.Log` chỉ ghi thêm, không xoá). | [AI đề xuất], Q-62 (1), A-67 |
| R-15-01-41 | Hai nút Xuất và In khoá khi báo cáo chưa chạy hoặc đang lỗi; Đặt lại bộ lọc đưa các ô lọc về mặc định và giữ nguyên khách sạn đang chọn; nút Đóng của hộp chi tiết chỉ đóng hộp. | BR-M15-016, LF-M15-02 bước 1, SRS bảng Hành động và nút |
| R-15-01-42 | Hộp chi tiết chỉ có nút Đóng: không có Xuất hay In riêng; tệp Xuất và bản In chỉ gồm bảng chính của Cách xem đang chọn, không gồm danh sách phòng-đơn của hộp chi tiết. | [AI đề xuất], SRS bảng Hành động và nút (M15-F01-EXPORT, M15-F01-PRINT: "bảng đang xem") |
| R-15-01-43 | Không có bảng đệm ở giai đoạn 1: một báo cáo chỉ được thêm bảng đệm dựng lại được (EP-06) khi đo vượt 10 giây ở cả ba lần chạy liên tiếp với khoảng 366 ngày của một khách sạn thật; chưa đo thì KHÔNG thêm [CẦN XÁC NHẬN: OQ-M15-021]. Chỉ mục phủ cho truy vấn báo cáo chưa thêm sớm (Q-69 điểm 13). | BR-M15-004, EP-06, OQ-M15-021, AC-M15-182, Q-69 |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý [AI đề xuất]. SRS MOD-15 không đặt mã `ERR-*`; thông điệp theo SRS.

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| Chưa chọn khách sạn | HOTEL_REQUIRED [AI đề xuất] | Báo cáo chưa chạy; nút Xem khoá |
| Khách sạn chưa có dòng `TimeSystem` | NO_TIME_SYSTEM [AI đề xuất] | "Khách sạn chưa có ngày hệ thống"; khoá nút Xem; lệnh gọi thẳng bị từ chối, không có bảng số liệu |
| Ô ngày trống | DATE_REQUIRED [AI đề xuất] | "Hãy chọn Từ ngày và Đến ngày" dưới ô; không gửi |
| Ngày sai định dạng | DATE_INVALID [AI đề xuất] | "Ngày không hợp lệ" dưới ô; không gửi |
| Từ ngày lớn hơn Đến ngày | DATE_ORDER [AI đề xuất] | "Từ ngày phải nhỏ hơn hoặc bằng Đến ngày"; không chạy |
| Đến ngày lớn hơn ngày hệ thống D | DATE_AFTER_SYSTEM [AI đề xuất] | "Công suất chỉ tính tới ngày hệ thống; dự báo công suất không nằm trong phạm vi."; không chạy; máy chủ từ chối cùng thông điệp khi gọi thẳng API |
| Khoảng quá 366 ngày | RANGE_TOO_LONG [AI đề xuất] | "Khoảng ngày tối đa là 366 ngày"; không chạy |
| `ViewMode` ngoài miền, cỡ trang ngoài 20, 50, 100 | PARAM_INVALID [AI đề xuất] | "Tham số không hợp lệ"; không trả dữ liệu |
| `HotelId` của yêu cầu không thuộc tập đã gán | FORBIDDEN_HOTEL [AI đề xuất] | "Bạn không có quyền xem dữ liệu của khách sạn này."; không trả dữ liệu nào |
| Mã loại phòng hoặc mã phòng-đơn không thuộc `HotelId` của yêu cầu | NOT_FOUND | "Không tìm thấy dữ liệu." cho cả yêu cầu; không bỏ riêng mã sai |
| Một truy vấn lỗi, quá 60 giây, hoặc phép kiểm cộng sai | CALC_ERROR [AI đề xuất] | "Lỗi tính báo cáo, vui lòng thử lại."; không hiện số nào; khoá Xuất và In; ghi nhật ký máy chủ |
| Không có dữ liệu trong khoảng đã chọn | EMPTY [AI đề xuất] | Bảng rỗng kèm "Không có dữ liệu trong khoảng đã chọn", hàng Tổng bằng 0; không phải lỗi |
| Xuất hoặc In vượt trần dòng | EXPORT_TOO_LARGE [AI đề xuất] | "Kết quả vượt [50,000 hoặc 2,000] dòng, hãy thu hẹp bộ lọc"; không tạo tệp, không ghi nhật ký |
| Lõi không ghi được nhật ký thao tác | LOG_FAILED [AI đề xuất] | "Không ghi được nhật ký thao tác, vui lòng thử lại."; không tạo tệp, không mở bản in |
| Người dùng không có quyền `Reporting/OccupancyIndex`, `…Detail`, `…Export` hoặc `…Print` | FORBIDDEN [AI đề xuất] | Nút tương ứng không dùng được; gọi thẳng API bị từ chối |

## Phạm vi dữ liệu & quyền
- Người xem (SRS): Lễ tân, Quản lý khách sạn (GM); tệp luồng ghi người xem chính QUAN_LY (A-54); giai đoạn 1 luồng phẳng, vai trò quản trị có mọi quyền (D12). Mỗi lần xem chỉ thấy MỘT khách sạn thuộc tập đã gán (INV-05); máy chủ luôn lọc theo `HotelId` của yêu cầu (A-10).
- Không có báo cáo tổng hợp nhiều khách sạn (D21). Hồ sơ khách và đối tác thuộc một khách sạn (D75): hộp chi tiết chỉ hiện người đặt của khách sạn đang xem.
- Quyền theo `Controller/Action` ở SSO (A-09): `Reporting/OccupancyIndex` (xem), `Reporting/OccupancyDetail` (xem chi tiết), `Reporting/OccupancyExport`, `Reporting/OccupancyPrint` [AI đề xuất; GĐ 6 chốt tên]. Mã truy vết SRS (không dùng làm tên quyền): M15-F01-VIEW, M15-F01-VIEW_DETAIL, M15-F01-EXPORT, M15-F01-PRINT. MOD-15 không có hành động nhạy cảm theo mục 12 của hợp đồng luồng.
- Không hiển thị, xuất hay in số giấy tờ của khách (BR-M15-012).

## Tác động bảng
MOD-15 không có bảng riêng và không ghi bảng nào của PMS (A-74). Mọi truy vấn qua khung nhìn của module chủ, kèm `HotelId`; bảng dưới là bảng nguồn mà các khung nhìn đọc.

| Bảng | Thao tác | Cột |
|---|---|---|
| `TimeSystem` | SELECT | `HotelId`, `Date` (VW-01, ngày hệ thống D) |
| `Hotel` | SELECT | `Id`, `Code`, `Name`, `Status`, `Address`, `CompanyReportTitle1`, `CompanyReportTitle2`, `Logo` (ô Khách sạn, tiêu đề Xuất và In; VW-07) |
| `Zone` | SELECT | `Type` (khu vực cho thuê phòng là `Type` 0) — gián tiếp qua `TotalRooms` của VW-02, MOD-15 không truy vấn trực tiếp |
| `RoomType` | SELECT | `Id`, `HotelId`, `Code`, `Name`, `Order`, `Status` (ô Loại phòng, tên và thứ tự dòng; VW-07) |
| `Room` | SELECT | `Id`, `HotelId`, `ZoneId`, `RoomTypeId`, `Code`, `Status` (mã phòng ở hộp chi tiết; `TotalRooms` của VW-02) |
| `RoomBlock` | SELECT | khoá phòng hiệu lực — gián tiếp qua `TotalRooms` của VW-02 và `AvailableRooms` của VW-14, MOD-15 không đọc trực tiếp (GAP-34) |
| `ReservationRoom` | SELECT | `Id`, `ReservationId`, `HotelId`, `RoomId`, `RoomTypeId`, `Status`, `RentalType`, `CheckInTime`, `CheckOutTime` (VW-03: dạng đếm nhóm theo ngày, loại phòng, `RentalType`, `Status`; dạng danh sách cho hộp chi tiết) |
| `Reservation` | SELECT | `Id`, `BookingReference`, `OrdererFullName` (VW-04, chỉ hộp chi tiết) |
| `NightAuditLog` | SELECT | `Id`, `HotelId`, `Date`, `Action` (chỉ dòng Close, `Id` lớn nhất của từng ngày; VW-14) |
| `NightAuditAvailability` | SELECT | `NightAuditLogId`, `RoomTypeId`, `AvailableRooms` (không có `HotelId`: khách sạn suy ra từ dòng Close mang `NightAuditLogId`) |
| `adm.Log` (lõi) | INSERT | một dòng cho mỗi lần Xuất hoặc In (R-15-01-39, R-15-01-40); Xem và Xem chi tiết không ghi |

Không INSERT, UPDATE, DELETE bảng nào của PMS; không phát sự kiện, không nhận sự kiện (không khai `EventOutbox` hay `EventInbox`).

## Giao diện
[AI đề xuất — chờ dev duyệt, Q-70] Căn cứ: loại màn, cỡ hộp thoại, nút và thông báo lấy từ khung FE (`analytics-dashboard` theo mục "Khuôn chuẩn màn XUẤT SỔ / THỐNG KÊ" của `ux/kinds/analytics-dashboard.md`; khối `readonly-table` có `paging: true`, `g-empty-state`, `g-error-state`, `g-note` trong `fe-ui-catalog.yaml`; hộp chi tiết chỉ đọc theo `detail-dialog.md` mục "Footer theo cỡ hộp"); nhãn ô, cột, nút và thông điệp lấy từ bảng Hành động và nút, Trường dữ liệu của SRS (`04_F01_cong-suat-phong-occupancy`) và AC-M15-021…028, 088…095, 181, 183, 186, 188, 217. **SRS chỉ mô tả bằng chữ, không có mockup** (bản cũ chưa có báo cáo này), nên bố cục là thiết kế mới của AI (D10). Điểm khung chưa kiểm template: bảng `readonly-table` phân trang ở máy chủ có hàng Tổng tính trên toàn kết quả; ô chọn nhiều kèm "Chọn tất cả · Bỏ tất cả"; hộp chi tiết có bảng phân trang máy chủ; nút `In` cho bảng nhiều trang.

**Màn và luồng.** M1 Báo cáo công suất phòng (trang, `analytics-dashboard`, một báo cáo chỉ đọc) → bấm con số Phòng bán của một dòng ngày (chỉ cách Theo ngày) → M2 Hộp chi tiết phòng bán (`detail-dialog`, `dialog-xl`, chỉ đọc) → `Đóng`. Từ M1: `Xuất Excel` tải tệp `.xlsx` ngay; `In` mở bản xem trước in của trình duyệt. Không có hộp xác nhận, không có màn thêm, sửa, xoá. **Màn xem thông tin (D11):** hộp chi tiết Phòng bán đã là hộp của SRS (M15-F01-VIEW_DETAIL); đề xuất KHÔNG thêm hộp xem một phòng-đơn (đơn xem ở MOD-06, UI-15-01-12).

**M1 — Báo cáo công suất phòng.** Đầu trang: `g-header` tiêu đề "Công suất phòng (Occupancy)" kèm tên khách sạn đang xem, nút trợ giúp. *Hàng lọc* (một hàng flex-wrap, ô cỡ `sm`, rộng theo nội dung):
| Ô (nhãn) | Bắt buộc | Loại ô | Ghi chú |
|---|---|---|---|
| Khách sạn | có | ô chọn (`ct-field type="select"`) | khách sạn Ngừng sử dụng kèm nhãn "Ngừng sử dụng"; mặc định theo R-15-01-3 |
| Từ ngày · Đến ngày | có | hai ô ngày CÙNG MỘT hàng | mặc định D − 6 và D; lỗi hiện dưới ô theo R-15-01-10 |
| Loại phòng | không | ô chọn nhiều (`multi-select`) kèm liên kết `Chọn tất cả` · `Bỏ tất cả` | trống nghĩa là mọi loại; loại Ngừng sử dụng kèm nhãn |
| Cách xem | có | nhóm nút phân đoạn (`ct-field type="choice"`): Theo ngày · Theo loại phòng | mặc định Theo ngày |
Cuối hàng: nút `Xem` (chính; khoá khi chưa chọn khách sạn, khách sạn chưa có ngày hệ thống hoặc đang chạy), nút icon `Đặt lại bộ lọc`, rồi `Xuất Excel` và `In` (`outlined`, giữ chữ; khoá khi chưa chạy, đang lỗi hoặc đang xử lý, tooltip nêu lý do; ẩn khi không có quyền). Dải thông tin dưới hàng lọc: "Ngày hệ thống [dd/MM/yyyy] · Số liệu lúc [dd/MM/yyyy HH:mm]".

*Thẻ kết quả* (`g-card--titled` lấp phần còn lại của trang): đầu thẻ "Công suất phòng" kèm phụ đề "[Từ] – [Đến] · [Theo ngày hoặc Theo loại phòng] · [N] dòng". Cách Theo ngày, tám cột: STT · Ngày · Phòng khả dụng · Phòng bán (số bấm được, dạng liên kết; khoá khi 0) · Đã đặt chưa đến · Phòng chưa bán · Công suất (%) · Số liệu (pill "Tạm tính" ở dòng ngày D, trống ở dòng khác). Cách Theo loại phòng, sáu cột: STT · Loại phòng · Phòng-đêm khả dụng · Phòng-đêm bán · Phòng-đêm chưa bán · Công suất (%). Hàng Tổng ở chân bảng (tính trên toàn khoảng, không chỉ trang đang xem). Dòng chú thích `g-note` ngay dưới bảng: "Gồm ngày hệ thống chưa đóng: số liệu của ngày [D] là Tạm tính." khi khoảng có D; thêm "Phòng-đơn đã đổi sang loại phòng khác được tính theo loại phòng hiện tại của phòng-đơn." ở cách Theo loại phòng. Chân thẻ: phân trang, ô chọn 20 · 50 · 100 dòng, "Tổng [N] dòng". Tiêu đề cột "Đã đặt chưa đến" có `title` giải thích "Phòng-đơn thuê theo ngày còn Booked; chỉ để tham khảo, không nằm trong Phòng chưa bán và Công suất". Số căn phải (`g-num`), số âm có dấu trừ, ô mẫu số 0 hiện "-".

**M2 — Hộp chi tiết phòng bán (`dialog-xl`, chỉ đọc).** Tiêu đề "Phòng bán ngày [dd/MM/yyyy]" kèm phụ đề "[N] phòng-đơn". Bảng tám cột: STT · Mã đặt phòng · Phòng · Loại phòng · Ngày nhận · Ngày trả · Trạng thái (pill: Đã nhận phòng, Đã trả phòng) · Người đặt; phân trang máy chủ 50 dòng (chọn 20 · 50 · 100). Footer chỉ nút `Đóng` (hộp `xl` có footer). Ô chữ bị cắt có `title` thuần.

*Trạng thái.* Chưa chạy (chưa có khách sạn): `g-empty-state` "Chọn khách sạn rồi bấm Xem để lập báo cáo". Khách sạn chưa có ngày hệ thống: `g-note` "Khách sạn chưa có ngày hệ thống", ẩn thẻ kết quả, khoá `Xem`. Đang tải: `g-skeleton` ở thẻ kết quả lần đầu, giữ dữ liệu cũ kèm vạch tiến trình khi đổi trang; chờ quá 10 giây kèm chữ "Đang tính báo cáo…". Rỗng: "Không có dữ liệu trong khoảng đã chọn" và hàng Tổng 0. Lỗi: `g-error-state` "Lỗi tính báo cáo, vui lòng thử lại." kèm `Thử lại`, không hiện số, khoá `Xuất Excel` và `In`. Lỗi bộ lọc ngày: dưới ô. Xuất: toast "Đang tạo tệp…" rồi tải xuống `CongSuatPhong_<HotelId>_<yyyyMMdd_HHmmss>.xlsx`; vượt trần hoặc lỗi nhật ký: toast lỗi với đúng thông điệp ở bảng Ngoại lệ. In: mở bản xem trước in.

*Bản in.* Đầu in: tên, địa chỉ khách sạn, `CompanyReportTitle1`, `CompanyReportTitle2`, logo; tiêu đề "CÔNG SUẤT PHÒNG"; khoảng ngày, Cách xem, Loại phòng; "Số liệu lúc"; người thực hiện. Bảng như M1 (mọi dòng khớp bộ lọc, dòng tiêu đề lặp mỗi trang), hàng Tổng, các dòng chú thích.

**Hình phác (M1 / M2).**
```
 M1  Công suất phòng (Occupancy) · KS Demo                                                    [?]
 Khách sạn [KS Demo v]  Từ ngày [12/11/2026]  Đến ngày [14/11/2026]  Loại phòng [Tất cả v] (Chọn tất cả | Bỏ tất cả)
 Cách xem (Theo ngày | Theo loại phòng)   [Xem] [x]   [Xuất Excel] [In]
 Ngày hệ thống 14/11/2026 · Số liệu lúc 14/11/2026 21:05
 +-- Công suất phòng · 12/11/2026 – 14/11/2026 · Theo ngày · 3 dòng --------------------------+
 | STT Ngày        Khả dụng  Bán  Đã đặt chưa đến  Chưa bán  Công suất (%)  Số liệu           |
 |  1  12/11/2026      8      5         1              3         62.5                         |
 |  2  13/11/2026      8      6         0              2         75.0                         |
 |  3  14/11/2026      8      4         2              4         50.0       [Tạm tính]        |
 | Tổng               24     15         3              9         62.5                         |
 | (i) Gồm ngày hệ thống chưa đóng: số liệu của ngày 14/11/2026 là Tạm tính.                   |
 |                                          Tổng 3 dòng      Trang 1/1     [50 v]              |
 +----------------------------------------------------------------------------------------------+
 M2 (xl)  Phòng bán ngày 14/11/2026 · 4 phòng-đơn
  STT Mã đặt phòng   Phòng  Loại phòng  Ngày nhận   Ngày trả    Trạng thái     Người đặt
   1  BK-2026-00031  101    Standard    13/11/2026  16/11/2026  Đã nhận phòng  Nguyễn An
   ...                                                                                   [Đóng]
```

**Điểm cần dev quyết** (sáu điểm đầu UI-15-01-1…6 là điểm chung của báo cáo MOD-15, cùng cách diễn đạt ở mọi báo cáo để gộp sau; từ UI-15-01-7 là điểm riêng của F-15-01)
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-15-01-1 | **Điểm chung của báo cáo MOD-15 — loại màn và bố cục.** Mỗi báo cáo là MỘT TRANG `analytics-dashboard` theo khuôn "xuất sổ / thống kê" (`g-header` tiêu đề, hàng lọc, dải thông tin, thẻ kết quả `g-card--titled` lấp phần còn lại, bảng chỉ đọc phân trang); mỗi báo cáo một mục menu riêng; chưa kiểm bằng lượt sinh thật | `list` với lọc ở tiêu đề cột (luật L4) và nút `Xuất Excel` chuẩn: quen thuộc hơn nhưng mỗi lần đổi ô lọc gọi máy chủ, lệch SRS (bộ lọc là tham số chạy rồi bấm Xem; Xuất và In dùng bộ lọc của lần Xem gần nhất); hoặc gom 19 báo cáo vào một màn có hàng tab chung (luật U21): bớt mục menu nhưng tab nặng, khó phân quyền theo báo cáo |
| UI-15-01-2 | **Điểm chung của báo cáo MOD-15 — bộ lọc khách sạn và ngày.** MỘT hàng lọc flex-wrap, ô cỡ `sm`: ô Khách sạn (bắt buộc, đứng đầu hàng; khách sạn Ngừng sử dụng kèm nhãn), các ô ngày của báo cáo CÙNG MỘT hàng (Từ ngày · Đến ngày), lỗi hiện dưới ô theo thứ tự BR-M15-006; đổi khách sạn thì ô theo danh mục về trống và ô ngày về mặc định theo D của khách sạn mới; nút `Xem` (chính) và nút icon `Đặt lại bộ lọc` (giữ khách sạn) | Bỏ ô Khách sạn, dùng khách sạn đang mở của ứng dụng (A-10): gọn hơn nhưng lệch SRS (BR-M15-001, D21: đổi khách sạn ngay trong bộ lọc) và buộc người dùng đổi ngữ cảnh toàn ứng dụng để xem khách sạn khác |
| UI-15-01-3 | **Điểm chung của báo cáo MOD-15 — chạy báo cáo.** Mở màn: khi đã xác định được khách sạn (BR-M15-001) và khách sạn có ngày hệ thống thì tự chạy MỘT lần với bộ lọc mặc định (LF-M15-01 bước 1); chưa thì hiện `g-empty-state` "Chọn khách sạn rồi bấm Xem để lập báo cáo". Sau đó đổi ô lọc KHÔNG tự chạy, chỉ chạy khi bấm `Xem`; `Xem` khoá khi chưa chọn khách sạn, khách sạn chưa có ngày hệ thống hoặc đang chạy [SRS không nói rõ có tự chạy khi mở màn] | Luôn chờ bấm `Xem` kể cả khi mở màn: thêm một thao tác nhưng không đọc số liệu ngoài ý người dùng; hoặc tự chạy mỗi lần đổi ô lọc: nhanh hơn nhưng nhiều lần đọc 366 ngày, trái "Xem lại" của LF-M15-01 bước 7 |
| UI-15-01-4 | **Điểm chung của báo cáo MOD-15 — Xuất Excel và In.** Hai nút `Xuất Excel` và `In` (`outlined`, giữ chữ) cuối hàng lọc sau `Xem`; khoá khi chưa chạy, đang lỗi hoặc đang xử lý (tooltip nêu lý do), ẩn khi không có quyền. `Xuất Excel` tải tệp `.xlsx` ngay; `In` mở bản xem trước in của trình duyệt cho MỌI dòng khớp bộ lọc (tối đa 2,000 dòng; dòng tiêu đề lặp mỗi trang); vượt trần thì báo "Kết quả vượt [trần] dòng, hãy thu hẹp bộ lọc"; mỗi lần ghi một dòng nhật ký của lõi trước khi tạo tệp; chưa kiểm khuôn in bảng nhiều trang | `In` bằng `window.print()` trên chính vùng báo cáo với kiểu in: đơn giản nhưng chỉ in được trang đang xem, trái BR-M15-014 (mọi dòng); máy chủ dựng PDF (mẫu `report-artifacts`): mẫu in ổn định nhưng ngoài SRS, cần endpoint; hoặc bỏ nút `In` và dặn dùng Excel rồi in |
| UI-15-01-5 | **Điểm chung của báo cáo MOD-15 — trạng thái đang tải, rỗng và lỗi.** Chưa chạy: `g-empty-state` có câu hướng dẫn; đang tải: `g-skeleton` lần đầu rồi giữ dữ liệu cũ kèm vạch tiến trình, chờ quá 10 giây kèm chữ trạng thái; rỗng: bảng rỗng kèm "Không có dữ liệu trong khoảng đã chọn" và hàng Tổng 0 (không phải lỗi); lỗi: `g-error-state` "Lỗi tính báo cáo, vui lòng thử lại." kèm `Thử lại`, KHÔNG hiện số một phần, khoá Xuất và In; lỗi bộ lọc hiện dưới ô, không chạy | Báo lỗi tải bằng toast rồi để vùng trống: ngắn hơn nhưng trái khung (mục "Bốn trạng thái" của `ux-global.md`) và mất chỗ bấm `Thử lại`; hiện số một phần kèm cảnh báo: trái BR-M15-011 |
| UI-15-01-6 | **Điểm chung của báo cáo MOD-15 — phân trang, hàng Tổng và nút phụ.** Phân trang máy chủ với ô chọn 20 · 50 · 100 dòng (mặc định 50) và "Tổng [N] dòng"; hàng Tổng nằm ở chân bảng, tính trên TOÀN kết quả; mọi cột tiền căn phải, số âm có dấu trừ, ô mẫu số 0 hiện "-"; không có nút `Lịch sử` (màn chỉ đọc; Xuất và In ghi nhật ký của lõi, xem ở màn nhật ký của lõi) | Thêm nút `Lịch sử` mở nhật ký lõi lọc theo chức năng để Quản lý xem ai đã xuất hoặc in khi nào: hữu ích kiểm soát, cần quyền xem nhật ký lõi; hàng Tổng cố định sát đáy khung cuộn: dễ thấy hơn nhưng chiếm chiều cao |
| UI-15-01-7 | Ô Cách xem là nhóm nút phân đoạn (`ct-field type="choice"`, hai giá trị: Theo ngày · Theo loại phòng), mặc định Theo ngày | Ô chọn thường: ít gọn hơn nhưng quen thuộc; hai tab trong thẻ kết quả: giữ cả hai bảng nhưng mỗi lần đổi vẫn phải chạy lại |
| UI-15-01-8 | Ô Loại phòng là ô chọn nhiều có hai liên kết `Chọn tất cả` · `Bỏ tất cả` đặt cạnh ô (đúng SRS); trống nghĩa là mọi loại; chưa kiểm control `ct-select-for-storage` có sẵn hai liên kết hay phải tự dựng | Bỏ hai liên kết, dùng nút `x` xoá hết của ô vì trống đã nghĩa là mọi loại: gọn hơn nhưng lệch chữ SRS (bảng Hành động và nút) |
| UI-15-01-9 | Nhãn Tạm tính là pill có viền màu `info` kèm chữ ở cột Số liệu của dòng ngày D; câu "Ngày chưa đóng, số liệu có thể đổi tới khi đóng ngày." đặt ở `title` thuần của ô và nhắc lại ở dòng chú thích dưới bảng | Hiện cả câu trong ô: đúng chữ SRS nhưng cột rộng và lặp ở mọi báo cáo có Tạm tính; chữ thuần "Tạm tính" không pill: kín đáo, dễ bỏ sót |
| UI-15-01-10 | Hộp chi tiết phòng bán là `detail-dialog` `dialog-xl`, chỉ đọc, bảng tám cột phân trang máy chủ, footer chỉ nút `Đóng`; mở bằng bấm con số Phòng bán (nút dạng liên kết) trên dòng ngày, khoá khi bằng 0 | Mở bằng bấm đúp cả dòng: quen với `list` nhưng lệch SRS (chỉ con số); hộp `fullscreen` không footer: rộng hơn nhưng quá lớn cho 7 cột; hộp `lg` ẩn cột Loại phòng: gọn nhưng mất cột |
| UI-15-01-11 | Cột Số liệu chỉ có ở cách Theo ngày (đúng SRS); cách Theo loại phòng và hàng Tổng dùng dòng chú thích `g-note` dưới bảng thay cho cột; tổng cột Theo ngày đúng tám cột (≤ 8 cột hiện mặc định của khung) | Thêm cột Số liệu cho cách Theo loại phòng: nhất quán hơn nhưng SRS không có cột này ở cách đó |
| UI-15-01-12 | KHÔNG có hộp xem thông tin một phòng-đơn và Mã đặt phòng ở M2 chỉ là chữ (D11: SRS đã có hộp chi tiết Phòng bán; xem một đơn thuộc MOD-06) | Mã đặt phòng là liên kết mở đơn ở MOD-06 theo quyền: tiện đối chiếu nhưng thêm lối điều hướng chéo module ngoài SRS và cần quyền xem đơn |
| UI-15-01-13 | Không có biểu đồ (SRS chỉ nêu bảng); công suất chỉ là cột số | Thêm biểu đồ đường công suất theo ngày (`echarts` `line`) phía trên bảng: dễ thấy xu hướng bảy ngày nhưng ngoài SRS, thêm thư viện biểu đồ vào màn |
| UI-15-01-14 | Pill Trạng thái ở M2: Đã nhận phòng màu `info`, Đã trả phòng màu `success` (theo quy ước màu §7 của khung) | Chữ thuần cho cả hai: gọn, khớp tệp Excel nhưng khó phân biệt khi danh sách dài |

## Còn mở
- Giao diện: chờ dev duyệt (Q-70); chưa có nhãn `[dev duyệt …]`. Sáu điểm UI-15-01-1…6 là điểm chung của báo cáo MOD-15, sẽ gộp với các báo cáo F-15-02…19 khi dev duyệt.
- **OQ-M15-021** (SRS) — ba hằng số do người viết SRS đề xuất: trần Xuất 50,000 dòng, trần In 2,000 dòng, 60 giây là thời gian tối đa một lần Xem hoặc Xuất, và ngưỡng 10 giây ở ba lần chạy liên tiếp để thêm bảng đệm (R-15-01-35, R-15-01-37, R-15-01-43). Đang dùng các số này như hằng số giao diện. Hiệu năng: khối lượng đo chính thức là AC-M15-182 trên F-15-04 (khách sạn 300 phòng, 366 ngày, 120,000 giao dịch); riêng F-15-01 có AC-M15-091 và AC-M15-181 (VW-03 đếm nhóm 15 trang cho 366 ngày); chưa đo. `IX_ReservationRoom_HotelId_RoomId_Status_CheckInTime_CheckOutTime` có `RoomId` ở giữa nên chưa phủ truy vấn theo khoảng ngày của VW-03; theo Q-69 (13) và BR-M15-004 chưa thêm chỉ mục sớm, chỉ thêm bằng script `migrate` ở bảng của module chủ khi đo chậm.
- **OQ-M15-045** (SRS) — công suất theo loại phòng của ngày đã qua khi phòng-đơn Đổi phòng sang loại khác: đang chấp nhận hạn chế, chú thích dưới bảng (R-15-01-26); muốn đếm theo loại phòng đang ở từng đêm cần MOD-06 công bố thêm dạng đọc.
- **OQ-M15-055** (SRS) — Phòng bán dùng ngày của `CheckInTime` (ngày nhận theo đơn); Check-in sớm hoặc muộn hơn ngày nhận có đổi `CheckInTime` không, khi `ActualCheckInTime` giữ giờ thực: đang giữ `CheckInTime` không đổi khi Check-in (R-15-01-20); chờ MOD-06 xác nhận. `ReservationRoom.sql` ghi `CheckInTime` là "ngày giờ nhận dự kiến".
- **OQ-M15-059** (SRS) — cột Đã đặt chưa đến đếm cả phòng-đơn của đơn tạm giữ (`IsHold` true) như Booked, chưa có nhãn riêng (R-15-01-24); nếu cần tách thì thêm nhãn "Tạm giữ" đọc `IsHold` của VW-04.
- Vì còn bốn OQ trên nên `trang_thai: de-xuat`.
- Ghi để theo dõi, không phải câu hỏi mở: (a) tệp luồng ghi người xem F-15-01 là QUAN_LY, SRS ghi Lễ tân và GM (R-15-01-1; luồng phẳng nên chưa lệch hành vi); (b) `NightAuditAvailability` không có `HotelId` (Q-60 điểm 11), máy chủ lọc khách sạn qua dòng Close mang `NightAuditLogId`; (c) `RoomBlock` và `Zone` khai ở `tables:` vì `TotalRooms` của VW-02 và `AvailableRooms` của VW-14 dựa vào hai bảng này (GAP-34), MOD-15 không đọc trực tiếp (`05_du-lieu.md`); (d) ô Khách sạn ở bộ lọc (BR-M15-001, D21) và "client gửi `HotelId` mỗi request" (A-10) cùng áp: `HotelId` gửi đi là khách sạn đang chọn ở ô; (e) tên quyền `Reporting/Occupancy*`, các mã lỗi và việc tự chạy khi mở màn (UI-15-01-3) là [AI đề xuất]; GĐ 6 chốt tên.
