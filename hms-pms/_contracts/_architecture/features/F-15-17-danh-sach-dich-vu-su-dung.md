---
id: F-15-17
name: Danh sách dịch vụ sử dụng
module: Reporting
module_no: 15
actor: QUAN_LY — Quản lý khách sạn
trang_thai: de-xuat
ma: chua-sinh
sources: [16_NEW_BusinessFlow §2.13 §4, doc/modules/MOD-15_bao-cao-dashboard/04_F17_danh-sach-dich-vu-su-dung.md, doc/modules/MOD-15_bao-cao-dashboard/01_quy-tac-chung.md, doc/modules/MOD-15_bao-cao-dashboard/05_du-lieu.md, doc/modules/MOD-15_bao-cao-dashboard/07_nghiem-thu_F17.md, doc/modules/MOD-15_bao-cao-dashboard/08_diem-mo.md, A-09, A-10, A-54, A-59, A-67, A-74, Q-62, Q-70, D12, D21, D66, D83, D84, D89, D91, VW-01, VW-03, VW-04, VW-05, VW-07, XF-05, XF-08, XF-20, DC-01, DC-04, DC-05, DC-07, DC-09, DC-14, DC-15, INV-04, INV-05, INV-07, INV-12, INV-16, INV-25, CR-13, GAP-35, BR-M15-001, BR-M15-002, BR-M15-003, BR-M15-004, BR-M15-005, BR-M15-006, BR-M15-007, BR-M15-008, BR-M15-009, BR-M15-010, BR-M15-011, BR-M15-012, BR-M15-013, BR-M15-014, BR-M15-015, BR-M15-016, BR-M15-110, BR-M15-130, BR-M15-131, BR-M15-132, BR-M15-133, BR-M15-134, BR-M15-157, BR-M15-159, OQ-M15-021, OQ-M15-037, OQ-M15-039, OQ-M15-043, OQ-M15-046, OQ-M15-049, OQ-M15-053, OQ-M15-056]
tables:
  - sql-table/TimeSystem.sql | chi-doc
  - sql-table/Hotel.sql | chi-doc
  - sql-table/Room.sql | chi-doc
  - sql-table/ServiceType.sql | chi-doc
  - sql-table/Service.sql | chi-doc
  - sql-table/Reservation.sql | chi-doc
  - sql-table/ReservationRoom.sql | chi-doc
  - sql-table/Transaction.sql | chi-doc
  - sql-table/TransactionItem.sql | chi-doc
enums: [EServiceNature, EBillType, EReferentType]
open: [Q-70, OQ-M15-021, OQ-M15-039, OQ-M15-043, OQ-M15-046, OQ-M15-053, OQ-M15-056]
---

# F-15-17 — Danh sách dịch vụ sử dụng

## Mục tiêu
Cho Kế toán, Quản lý khách sạn và Lễ tân xem từng giao dịch dịch vụ (doanh thu) đã ghi trong một khoảng ngày kinh doanh, mỗi dòng một giao dịch, đủ đơn giá, chiết khấu, doanh thu thuần, phí dịch vụ, thuế và tổng cộng, để đối chiếu với khách và với hoá đơn. Đây là báo cáo chi tiết nên hiện đủ các cột thuế và phí, là ngoại lệ có tên của quy tắc "số tổng bằng `Total`" (R-15-17-19).

Chức năng thuộc luồng 13 "Xem dữ liệu" (mục 2.13 và §4 của tệp luồng `16_NEW_BusinessFlow.md`), tác nhân `QUAN_LY`, KHÔNG phải key quy trình (A-54): chỉ đọc sổ giao dịch qua khung nhìn của module khác, không đổi trạng thái hồ sơ nào. Việc ghi duy nhất là nhật ký thao tác của lõi cho mỗi lần Xuất hoặc In (BR-M15-013); Xem không ghi.

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO và có quyền xem báo cáo; có thêm quyền xuất hoặc in khi dùng nút tương ứng (ba mã hành động khai `default: deny`; giai đoạn 1 luồng phẳng nên vai trò quản trị có đủ, A-09, D12).
- Khách sạn thuộc tập khách sạn xem được (INV-05) và đã có ngày hệ thống (MOD-11, VW-01, bảng `TimeSystem`); chưa có thì màn hiện "Khách sạn chưa có ngày hệ thống" và khoá nút Xem.
- Sổ giao dịch (MOD-08, VW-05), đơn và phòng-đơn (MOD-06, VW-04, VW-03), danh mục dịch vụ, phòng, khách sạn (MOD-02, VW-07) đọc qua khung nhìn của module chủ; chức năng không đọc bảng nội bộ của module khác (BR-M15-005). Người ghi lấy tên từ danh sách người dùng của lõi (DC-07, OQ-M15-046).

## Luồng chính
**Xem báo cáo** (M15-F17-VIEW)
1. Người dùng mở chức năng: hiện bộ lọc mặc định (Khách sạn theo thứ tự ưu tiên của R-15-17-3, `Từ ngày` là ngày đầu của tháng chứa D, `Đến ngày` là D, các ô lọc khác trống, hộp "Gồm giao dịch đã huỷ và dòng đảo dấu" tắt), chưa chạy.
2. Chọn khách sạn: hệ thống đọc ngày hệ thống D (VW-01); ô lọc theo danh mục của khách sạn cũ (loại dịch vụ, dịch vụ, người ghi) về trống và ô ngày về mặc định theo D của khách sạn mới.
3. Chỉnh bộ lọc rồi bấm Xem. Giao diện kiểm theo thứ tự của R-15-17-7 và báo lỗi đầu tiên gặp ngay dưới ô, không gửi.
4. Máy chủ kiểm lại mọi tham số, đối chiếu `HotelId` của yêu cầu với tập đã gán và với `HotelId` của mọi mã mang trong yêu cầu (R-15-17-4); sai thì từ chối, không trả dữ liệu.
5. Máy chủ đọc VW-05 dạng danh sách phân trang theo bộ lọc (R-15-17-12, R-15-17-13), sắp `DateSystem` rồi `Id`; với trang đang dựng gom các mã đơn khác nhau, đọc VW-04 và VW-03 theo lô tối đa 100 mã đơn mỗi khung nhìn một lần, đọc VW-07 lấy mã phòng, mã dịch vụ, nhóm dịch vụ (R-15-17-28, R-15-17-29).
6. Ở lần gọi đầu của lần Xem, máy chủ đọc lần lượt mọi trang khớp bộ lọc để cộng số giao dịch và hàng Tổng rồi bỏ trang (R-15-17-30); mọi lần đọc VW-05 của lần Xem dùng cùng mốc đọc (R-15-17-31).
7. Kiểm phép cộng và từng dòng; hiện bảng, hàng Tổng, "Số liệu lúc" và ngày hệ thống D. Dòng lệch tổng ba khoản chỉ gắn nhãn và dải cảnh báo (R-15-17-20); phép cộng sai hoặc một truy vấn lỗi thì hiện "Lỗi tính báo cáo, vui lòng thử lại." và không hiện số nào (R-15-17-32).
8. Lật trang: chỉ đọc đúng trang cần với cùng mốc đọc; hàng Tổng giữ nguyên. Đổi bộ lọc hoặc bấm Xem lại: lấy mốc mới và tính lại từ bước 3.

**Mở rộng dòng sản phẩm** (cùng M15-F17-VIEW): bấm nút mở rộng ở dòng giao dịch bán theo sản phẩm để xem các dòng con (R-15-17-26); không gọi thêm máy chủ, dùng dòng con đã nạp cùng trang.

**Xuất và In** (M15-F17-EXPORT, M15-F17-PRINT)
1. Người dùng bấm `Xuất` hoặc `In` khi báo cáo đang hiện số liệu (chạy ngay, không hộp thoại).
2. Máy chủ chạy lại truy vấn với đúng bộ lọc của lần Xem gần nhất, lấy mọi dòng, qua cùng các kiểm tra ở bước 4 và 5, với mốc đọc mới; kiểm trần dòng (R-15-17-35, R-15-17-36).
3. Ghi một dòng nhật ký thao tác của lõi TRƯỚC khi tạo tệp (R-15-17-37); không ghi được thì dừng, không tạo tệp, không mở bản in.
4. Xuất: dựng tệp `.xlsx` trả về trình duyệt, hàng Tổng là hàng cuối. In: dựng trang in và mở bản xem trước in của trình duyệt. Máy chủ không lưu tệp.

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-15-17-1 | Chức năng không phải key quy trình: thuộc luồng 13, §4 của tệp luồng ("Báo cáo chỉ đọc", tác nhân `QUAN_LY`). SRS cho Kế toán, Quản lý khách sạn và Lễ tân xem; theo luồng phẳng (D12) vai trò quản trị dùng được cả ba nút, vai trò nào dùng mã hành động nào do lõi cấu hình về sau. | 16_NEW_BusinessFlow §4, A-54, D12 |
| R-15-17-2 | Chức năng CHỈ ĐỌC: KHÔNG tạo, sửa hay xoá bản ghi nào, KHÔNG gọi lệnh ghi (CMD-01 đến CMD-09), KHÔNG nhận hay phát sự kiện, KHÔNG đăng ký vào cổng chặn, KHÔNG dùng `RequestId`, KHÔNG có bảng lưu số liệu báo cáo. Xem, Xuất và In không đổi bản ghi nào; việc ghi duy nhất là nhật ký thao tác của lõi ở Xuất và In (R-15-17-37). | BR-M15-004, XF-20 |
| R-15-17-3 | Mỗi lần xem tính số liệu của ĐÚNG MỘT khách sạn, chọn ở ô Khách sạn (bắt buộc), không có "tất cả khách sạn" và không cộng gộp hai khách sạn. Mặc định: tập khách sạn xem được chỉ có một thì tự chọn; không thì khách sạn chọn gần nhất ở một báo cáo bất kỳ trong cùng phiên đăng nhập nếu còn thuộc tập xem được; chưa có thì để trống và báo cáo chưa chạy. Danh sách gồm cả khách sạn Ngừng sử dụng kèm nhãn "Ngừng sử dụng"; khi lõi đã gán khách sạn cho người dùng thì chỉ gồm khách sạn đã gán, chưa cấu hình (luồng phẳng) thì gồm mọi khách sạn. Khi đổi khách sạn, ô Loại dịch vụ, Dịch vụ, Người ghi về trống và ô ngày về mặc định theo D của khách sạn mới; ô Mã đơn hoặc số phòng và hộp huỷ giữ nguyên. | BR-M15-001, BR-M15-002, D21, A-10, INV-05, GAP-35 |
| R-15-17-4 | Máy chủ chặn truy cập chéo khách sạn ở mọi yêu cầu, kể cả gọi thẳng API. (a) `HotelId` của yêu cầu không thuộc tập đã gán: từ chối "Bạn không có quyền xem dữ liệu của khách sạn này." và không trả dữ liệu. (b) Một mã loại dịch vụ hoặc mã dịch vụ mang trong yêu cầu không thuộc `HotelId` của yêu cầu: trả "Không tìm thấy dữ liệu." cho CẢ yêu cầu, không bỏ riêng mã sai để chạy phần còn lại. Mọi lần đọc VW-03, VW-04, VW-05, VW-07 kèm `HotelId` của báo cáo. Ẩn nút ở giao diện không thay được việc chặn này. | BR-M15-003, A-10, INV-05, INV-16, DC-02 |
| R-15-17-5 | Ngày hệ thống D của khách sạn đọc từ VW-01 và là nguồn duy nhất cho giá trị mặc định về ngày và mọi phép so sánh theo ngày; KHÔNG dùng ngày đồng hồ. Khách sạn chưa có ngày hệ thống: hiện "Khách sạn chưa có ngày hệ thống" và khoá nút Xem. | BR-M15-006, DC-01, INV-04 |
| R-15-17-6 | Mặc định `Từ ngày` là ngày đầu của tháng chứa D và `Đến ngày` là D; `Đến ngày` KHÔNG lớn hơn D; khoảng tính cả hai đầu. Ngày lọc là `DateSystem` của giao dịch (ngày kinh doanh), KHÔNG phải `CreatedDate` (ngày giờ ghi thật). | BR-M15-130, BR-M15-006, DC-01 |
| R-15-17-7 | Giao diện kiểm theo thứ tự và báo lỗi đầu tiên gặp, ngay dưới ô, không gửi: (1) ô ngày trống "Hãy chọn Từ ngày và Đến ngày", sai định dạng "Ngày không hợp lệ"; (2) `Từ ngày` không lớn hơn `Đến ngày`, sai thì "Từ ngày phải nhỏ hơn hoặc bằng Đến ngày"; (3) `Đến ngày` không lớn hơn D, sai thì "Đến ngày không được lớn hơn ngày hệ thống [D]"; (4) số ngày không quá 366, sai thì "Khoảng ngày tối đa là 366 ngày". Máy chủ kiểm lại bằng cùng điều kiện và cùng thông điệp; cỡ trang ngoài 20, 50, 100 hoặc giá trị ngoài miền bị từ chối "Tham số không hợp lệ" và không trả dữ liệu. Ô chuỗi tìm kiếm cắt khoảng trắng hai đầu, chặn ở giới hạn độ dài của ô, mọi ký tự là ký tự thường (không ký tự đại diện), so khớp không phân biệt hoa thường và dấu; ô trắng nghĩa là không lọc. | BR-M15-006, BR-M15-007 |
| R-15-17-8 | Ô Loại dịch vụ và ô Dịch vụ chọn nhiều, CHỈ liệt kê loại dịch vụ và dịch vụ `Nature` Revenue (loại thanh toán không có), kể cả bản ghi Ngừng sử dụng kèm nhãn "Ngừng sử dụng" (xem báo cáo của dữ liệu cũ). Ô Dịch vụ chỉ liệt kê dịch vụ thuộc các loại đã chọn (mọi loại khi ô Loại dịch vụ trống); đổi ô Loại dịch vụ thì bỏ các dịch vụ không còn thuộc loại đã chọn. Ô trống nghĩa là mọi loại hoặc mọi dịch vụ; nhiều giá trị trong một ô là "hoặc". | BR-M15-130, BR-M15-015 |
| R-15-17-9 | Ô Mã đơn hoặc số phòng nhận MỘT chuỗi tối đa 50 ký tự (cắt khoảng trắng hai đầu, không phân biệt hoa thường và dấu): giao dịch được giữ khi đơn của nó có `BookingReference` bằng đúng chuỗi, hoặc `Room.Code` của `RoomId` đã chép vào giao dịch bằng đúng chuỗi. Theo PHÒNG ĐÃ CHÉP lúc ghi, không theo phòng hiện tại của phòng-đơn (đổi phòng không đổi `RoomId` đã chép). Máy chủ tra `BookingReference` ở VW-04 và `Room.Code` ở VW-07: khớp một đơn thì lọc `ReservationId`, khớp một phòng thì lọc `RoomId`, khớp cả hai thì đọc hai lần và gộp theo `Id` giao dịch để không đếm trùng. Chuỗi không khớp đơn nào và phòng nào thì kết quả rỗng, không báo lỗi. | BR-M15-130, BR-M15-134, INV-07 [AI đề xuất phần không khớp] |
| R-15-17-10 | Ô Người ghi chọn nhiều, lọc theo `CreatedUser` của giao dịch. Danh sách là người dùng của lõi thuộc khách sạn đang chọn, kể cả người đã khoá kèm nhãn "Đã khoá", tối đa 100 người mỗi lần; máy chủ gọi VW-05 MỘT lần cho mỗi trang với cả danh sách người (không gọi từng người rồi gộp). Danh sách người dùng của lõi chưa xác minh là có sẵn (OQ-M15-046). | BR-M15-130, BR-M15-134, DC-07, OQ-M15-046 |
| R-15-17-11 | Các ô lọc kết hợp với nhau bằng "và"; nhiều giá trị trong một ô là "hoặc". Nút `Đặt lại bộ lọc` đưa mọi ô về mặc định, giữ khách sạn đang chọn. | BR-M15-130 |
| R-15-17-12 | Phạm vi giao dịch: các giao dịch trong VW-05 cùng khách sạn có `Nature` Revenue theo giá trị ĐÃ CHÉP vào giao dịch lúc ghi (DC-05) và `DateSystem` nằm trong khoảng; giao dịch `Nature` Payment KHÔNG vào. Mọi loại dịch vụ Revenue đều vào (kể cả tiền phòng, phí huỷ, đền bù, giảm giá toàn đơn). | BR-M15-131, DC-05, BR-M15-110 |
| R-15-17-13 | Hộp "Gồm giao dịch đã huỷ và dòng đảo dấu" TẮT (mặc định): đọc VW-05 với bộ lọc trang khác 100 (giao dịch đã huỷ nằm ở trang 100) nên chỉ hiện giao dịch hiệu lực. Báo cáo KHÔNG loại theo `ReferentType`, vì giao dịch ghi lại (`ReferentType` Replace) bị huỷ về sau cũng ở trang 100 nhưng giữ `ReferentType` đó: loại theo `ReferentType` sẽ đếm thừa doanh thu. | BR-M15-131, DC-05, DC-09, INV-12, XF-08 |
| R-15-17-14 | Hộp BẬT: bỏ bộ lọc trang, hiện mọi giao dịch kể cả cặp huỷ và giao dịch ghi lại đã bị huỷ về sau. Tổng cặp huỷ bằng 0 (INV-25) nên hàng Tổng giống nhau ở hai trạng thái của hộp. | BR-M15-131, INV-25 |
| R-15-17-15 | Giao dịch có số lượng âm (điều chỉnh một phần, trả hàng, đền bù, giảm giá toàn đơn) luôn vào danh sách ở trạng thái hiệu lực và hiện số âm (dấu trừ), KHÔNG ẩn; làm giảm hàng Tổng. | BR-M15-131, BR-M15-133, BR-M15-008 |
| R-15-17-16 | Cột Loại giao dịch gắn nhãn theo bảng nhãn chung của module tính từ `Page` và `ReferentType` đã lưu: trang 100 có `ReferentType` Create-Cancel ghi "Giao dịch đảo dấu"; trang 100 còn lại (giao dịch gốc và giao dịch ghi lại đã bị huỷ về sau) ghi "Đã huỷ"; ngoài trang 100 có `ReferentType` trống ghi "Giao dịch thường", Edit ghi "Điều chỉnh", Replace ghi "Ghi lại". Việc gắn "Đã huỷ" cho mọi giao dịch ở trang 100 không phải loại đảo dấu là lựa chọn của người viết SRS, chờ kế toán xác nhận. Bảng nhãn dùng chung với báo cáo doanh thu theo nhóm dịch vụ, báo cáo Night Audit, báo cáo thanh toán của khách và hộp chi tiết của báo cáo theo đơn. | BR-M15-131, BR-M15-110, OQ-M15-039 (a) |
| R-15-17-17 | Mỗi dòng là MỘT giao dịch. Ngày là `DateSystem`; Mã đơn là `BookingReference` của đơn (VW-04); Số phòng là `Room.Code` theo `RoomId` đã chép vào giao dịch lúc ghi (không đổi khi phòng-đơn đổi phòng), "-" khi giao dịch không có phòng; Khách là `RepresentativeGuestName` của phòng-đơn phát sinh theo `UseReservationRoomId` (VW-03), không có thì họ tên người đặt của đơn (`OrdererFullName`, VW-04); Dịch vụ là `Service.Code` (VW-07, tra theo `ServiceId`) kèm `ServiceName` đã chép vào giao dịch; Nhóm dịch vụ là `ServiceType.Name` của dịch vụ; Số lượng là `Quantity` có dấu (ba chữ số thập phân); Ghi chú là `Note` (tối đa 500 ký tự). Tên dịch vụ, loại dịch vụ, phòng đọc theo `Id` nên bản ghi Ngừng sử dụng vẫn hiện đúng tên. | BR-M15-132, BR-M15-015, INV-07, DC-05 |
| R-15-17-18 | Các cột tiền là cột ĐÃ LƯU của giao dịch, KHÔNG làm tròn lại và KHÔNG tính lại bằng công thức thuế phí: Đơn giá là `Price`, Chiết khấu là `TotalDiscount` (tổng chiết khấu có dấu của dòng), Doanh thu thuần là `TotalFirstTax`, Phí dịch vụ là `TotalService`, Thuế là `TotalTax`, Tổng cộng là `Total` (thường bằng ba khoản trước cộng lại). Số tiền VND nguyên đồng, dấu phân cách hàng nghìn là dấu phẩy, không phần thập phân; số âm hiện dấu trừ. | BR-M15-132, BR-M15-009, BR-M15-008, DC-04, DC-11 |
| R-15-17-19 | Vì là báo cáo chi tiết nên hiện đủ ba cột Doanh thu thuần, Phí dịch vụ, Thuế bên cạnh Tổng cộng; đây là ngoại lệ có tên của quy tắc "số tổng bằng `Total`" và số chính của báo cáo vẫn là Tổng cộng (tiền cuối khách phải thanh toán, đã gồm thuế và phí dịch vụ). | BR-M15-009, BR-M15-132, D83, D84 |
| R-15-17-20 | Dòng có Tổng cộng (`Total`) khác tổng ba khoản đã lưu (thường là dữ liệu chuyển từ hệ thống cũ lệch một đồng; sổ cái chỉ ghi thêm nên không sửa được bằng ứng dụng) KHÔNG chặn báo cáo: vẫn hiện số, gắn nhãn "Lệch [n] đồng" ở dòng lệch và ở hàng Tổng, và đặt trên bảng một dải cảnh báo nêu tối đa 20 dòng lệch kèm số tiền lệch và tổng số dòng lệch; dải cảnh báo có trong tệp Xuất và bản In. Ba cột Doanh thu thuần, Phí dịch vụ, Thuế của dòng lệch chưa dùng để lập báo cáo thuế cho tới khi dữ liệu được sửa ngoài ứng dụng. Phép kiểm này cũng ghi nhật ký máy chủ tên phép kiểm, `HotelId`, bộ lọc và tối đa 20 mã giao dịch lệch. Cách xử lý chờ kế toán xác nhận. | BR-M15-011 (b), BR-M15-132, OQ-M15-053 |
| R-15-17-21 | Cột Người ghi là tên người dùng của lõi theo `CreatedUser`; `CreatedUser` 0 (dữ liệu nạp, giao dịch của hệ thống) hiện "Hệ thống". | BR-M15-132, DC-07, A-59 [AI đề xuất phần "Hệ thống"] |
| R-15-17-22 | Cột Ghi chú là văn bản tự do của nhân viên (`Transaction.Note`) có thể chứa họ tên hoặc số điện thoại khách, kể cả khách đã ẩn danh hoá; việc hiện, xuất và in cột này chờ pháp chế (OQ-M15-043). Mặc định theo cột đề xuất của OQ đó: hiện ở màn, KHÔNG đưa vào tệp Xuất và bản In cho tới khi pháp chế xác nhận. | BR-M15-012, BR-M15-132, OQ-M15-043 [AI đề xuất phần không xuất, không in] |
| R-15-17-23 | Thứ tự dòng cố định: `DateSystem` tăng dần, bằng nhau thì `Id` của giao dịch tăng dần (người ghi xen kẽ hay ghi chú không đổi thứ tự); cột Ngày giờ ghi thật không dùng để sắp. Phân trang theo R-15-17-34. | BR-M15-133, BR-M15-007 |
| R-15-17-24 | Hàng Tổng nằm cuối bảng, hiện số giao dịch khớp bộ lọc và cộng năm cột Chiết khấu, Doanh thu thuần, Phí dịch vụ, Thuế, Tổng cộng của TOÀN BỘ giao dịch khớp bộ lọc (không chỉ trang đang xem), giữ dấu nên giao dịch âm làm giảm tổng; hai cột Số lượng và Đơn giá KHÔNG có số ở hàng Tổng vì đơn vị khác nhau. Ở Xuất và In, hàng Tổng là hàng cuối của tệp và của bản in. | BR-M15-133, BR-M15-007, BR-M15-014 |
| R-15-17-25 | Đối chiếu chéo báo cáo: khi chỉ chọn khoảng ngày (các ô lọc còn lại để trống), Tổng cộng của hàng Tổng PHẢI bằng Tổng cộng của hàng Tổng của báo cáo doanh thu theo nhóm dịch vụ cùng khoảng không lọc loại dịch vụ, và bằng Doanh thu của hàng Tổng của báo cáo doanh thu theo nhóm nguồn khách và đối tác cùng khoảng khi hai ô lọc của báo cáo đó để trống. | BR-M15-133, BR-M15-036, BR-M15-110 |
| R-15-17-26 | Dịch vụ bán theo sản phẩm (`Service.BillType` BillItems, ví dụ Minibar) lưu `Quantity` 1 và `Price` bằng tổng thành tiền của các `TransactionItem`: dòng giao dịch cha hiện Số lượng 1 và có nút mở rộng để xem các dòng con (tên sản phẩm là `ProductName` đã chép vào dòng chi tiết lúc ghi, Số lượng, Đơn giá, Thành tiền; đọc từ VW-05). Đổi tên sản phẩm về sau KHÔNG đổi báo cáo cũ; không đọc VW-07 để lấy tên sản phẩm. Dòng con không có số thuế phí riêng và KHÔNG cộng vào hàng Tổng (hàng Tổng chỉ cộng dòng cha); dòng con phân trang cùng bảng và nằm trong số dòng xuất. | BR-M15-157, D66, OQ-M15-049 |
| R-15-17-27 | Cột Giá đã gồm thuế phí hiện "Có" khi `IsNET` đã chép vào giao dịch là true, "Không" khi false, "-" khi trống; khi `IsNET` true thì Đơn giá nhân Số lượng trừ Chiết khấu bằng Tổng cộng, khi false thì bằng Doanh thu thuần, để kế toán đọc được dòng tiền phòng ghi giá NET mà không phải đoán. Cột chỉ để HIỂN THỊ: báo cáo KHÔNG tính lại số nào bằng cột này. | BR-M15-157, BR-M15-009, DC-04, D66 |
| R-15-17-28 | Cách đọc ở máy chủ, mọi truy vấn kèm `HotelId` của báo cáo. (a) VW-05 dạng DANH SÁCH phân trang với bộ lọc: khoảng `DateSystem`, `Nature`, danh sách `ServiceId`, danh sách `CreatedUser` (một lần gọi tối đa 100 người), `ReservationId` (1 đến 100 mã) hoặc `RoomId` đã chép, và trang khác 100 khi hộp huỷ tắt; thứ tự `DateSystem` rồi `Id`. (b) Với mỗi trang, gom `ReservationId` của các giao dịch trong trang rồi đọc VW-04 theo lô 1 đến 100 mã đơn mỗi lần để lấy `BookingReference` và họ tên người đặt. (c) Đọc VW-03 dạng danh sách lọc theo lô `ReservationId` của trang để lấy `RepresentativeGuestName` của phòng-đơn phát sinh. (d) Đọc VW-07 lấy `Room.Code`, `Service.Code`, loại dịch vụ. Số giao dịch khớp và hàng Tổng là ngoại lệ có tên của quy tắc "không tải toàn bộ về để đếm": đọc lần lượt mọi trang khớp bộ lọc, cộng các cột tiền rồi bỏ trang, KHÔNG giữ toàn bộ dòng. | BR-M15-134, BR-M15-007, BR-M15-005, DC-14, INV-05 |
| R-15-17-29 | Đọc theo lô mã đơn: VW-04 và VW-03 nhận 1 đến 100 `ReservationId` mỗi lần, danh sách rỗng hoặc quá 100 mã bị từ chối. Máy chủ gom các mã đơn KHÁC NHAU của trang đang dựng (không quá 100 vì cỡ trang tối đa 100), gọi mỗi khung nhìn đúng MỘT lần cho mỗi trang, KHÔNG gọi khi trang không có giao dịch, mỗi mã đơn tra tối đa một lần trong một lần chạy, KHÔNG gọi từng mã đơn. | BR-M15-159, BR-M15-134, D89 |
| R-15-17-30 | Số giao dịch khớp và hàng Tổng tính MỘT lần ở lần gọi đầu của lần Xem (không truyền mốc đọc) và được trả kèm bảng; giao diện giữ hàng Tổng khi lật trang nên lật trang chỉ đọc đúng trang cần với cùng mốc đọc, không đọc lại từ đầu; đổi bộ lọc hoặc bấm Xem lại thì lấy mốc mới và tính lại. Khối lượng quy mô (khách sạn 300 phòng, 366 ngày, 120,000 giao dịch) đọc xong trong 60 giây. | BR-M15-134, BR-M15-010, BR-M15-011, D91 |
| R-15-17-31 | Đọc nhất quán nhiều trang (mốc đọc `ReadMark` của VW-05, hợp đồng 0.4.41 và 0.4.44): kỳ của lần Xem tách theo ngày hệ thống D thành phần các ngày đã qua và phần ngày D (chỉ khi kỳ chứa D). Phần các ngày đã qua: lần đọc VW-05 đầu tiên KHÔNG truyền mốc và nhận mốc về, mọi lần đọc VW-05 còn lại của lần Xem truyền lại đúng mốc đó, nên giao dịch bị huỷ hoặc ghi chen giữa lúc đọc không làm trang sau dịch dòng hay hàng Tổng sót dòng. Phần ngày D: mọi con số cộng dồn đọc LẶP không truyền mốc, so với lượt liền trước (số dòng giao dịch và từng tổng tiền), hai lượt liên tiếp giống nhau thì nhận, tối đa 5 lượt; hết 5 lượt mà hai lượt cuối vẫn khác thì báo lỗi như một truy vấn lỗi. Mốc không lưu ở máy chủ, mỗi lần Xem (và mỗi lần chạy lại của Xuất hoặc In) lấy mốc mới. Báo cáo hiện "Số liệu lúc" (ngày giờ UTC+7 của lần đọc VW-05 đầu tiên) và ngày hệ thống D lúc đó. | BR-M15-010, OQ-M15-056, DC-01 |
| R-15-17-32 | Một truy vấn lỗi hoặc quá 60 giây cho một lần Xem hay Xuất, hoặc phép kiểm cộng sai (hàng Tổng khác tổng các dòng, hai lượt cuối của phần ngày D khác nhau, VW-05 từ chối mốc đọc): hiện "Lỗi tính báo cáo, vui lòng thử lại." và KHÔNG hiện số nào của lần chạy đó, kể cả hàng Tổng; Xuất và In khoá. Thông điệp riêng của khung nhìn ("Mốc đọc không hợp lệ", "Danh sách đơn không được rỗng", "Danh sách đơn tối đa 100 mã") KHÔNG chuyển cho người dùng: gặp là lỗi chương trình, báo như một truy vấn lỗi và ghi nhật ký máy chủ. | BR-M15-011, BR-M15-010, OQ-M15-021 |
| R-15-17-33 | Báo cáo KHÔNG hiển thị, xuất hay in số giấy tờ của khách, và KHÔNG đọc, hiển thị, xuất hay in thông tin khách nhập tay theo bill (`ReceiverName`, `ReceiverAddress`, `ReceiverTaxCode`, `ReceiverPhone`, `ReceiverEmail`, `Note` của `FolioPageInfo`): VW-05, VW-04, VW-03 không trả nhóm cột này cho MOD-15. Báo cáo chỉ dùng họ tên (`RepresentativeGuestName`, `OrdererFullName`); khách đã ẩn danh hoá hiện đúng giá trị ẩn danh đọc từ khung nhìn. Đây là phạm vi của báo cáo, không phải quy tắc che hay mã hoá. | BR-M15-012, D90, D37, INV-22 |
| R-15-17-34 | Bảng phân trang, lọc, sắp xếp và đếm ở máy chủ: chọn 20, 50 hoặc 100 dòng mỗi trang, mặc định 50, tối đa 100; hiện tổng số dòng khớp; hàng Tổng tính trên toàn bộ kết quả. Không có truy vấn trả toàn bộ. | BR-M15-007, DC-14 |
| R-15-17-35 | Xuất dùng đúng bộ lọc của lần Xem gần nhất, lấy mọi dòng khớp (không phân trang) nhưng không quá 50,000 dòng mỗi tệp (kể cả dòng con); vượt thì KHÔNG tạo tệp, hiện "Kết quả vượt 50,000 dòng, hãy thu hẹp bộ lọc" và KHÔNG ghi nhật ký. Tệp `.xlsx` có tiêu đề (`CompanyReportTitle1`, `CompanyReportTitle2`, `Name`, `Address`, `Logo` của khách sạn đọc từ VW-07), tên báo cáo, bộ lọc, "Số liệu lúc", người thực hiện, dải cảnh báo lệch (nếu có), mọi dòng và hàng Tổng cuối; máy chủ trả tệp trong cùng yêu cầu và KHÔNG lưu tệp. Số liệu của tệp là của lần chạy lại lúc bấm, có thể khác lần Xem nếu dữ liệu đổi giữa hai lần. Trần là hằng số giao diện. | BR-M15-014, LF-M15-02, VW-07, OQ-M15-021 |
| R-15-17-36 | In mở bản xem trước in của trình duyệt (máy chủ KHÔNG dựng PDF) với cùng nội dung và cùng bộ lọc: đầu in như tệp Xuất, bảng lặp dòng tiêu đề mỗi trang, hàng Tổng cuối; tối đa 2,000 dòng, vượt thì KHÔNG mở bản in, hiện "Kết quả vượt 2,000 dòng, hãy thu hẹp bộ lọc" và KHÔNG ghi nhật ký. | BR-M15-014, OQ-M15-021 |
| R-15-17-37 | Mỗi lần Xuất hoặc In ghi MỘT dòng nhật ký thao tác vào `adm.Log` của lõi TRƯỚC khi tạo tệp hoặc mở bản in: `ObjectType` là chức năng, `DepartmentId` là khách sạn, `Action` là chuỗi do PMS soạn gồm tên thao tác (kèm mã truy vết `M15-F17-EXPORT` hoặc `M15-F17-PRINT`), `Từ ngày`, `Đến ngày`, các bộ lọc đang áp dụng (R-15-17-38), hộp huỷ bật hay tắt và số dòng của kết quả; người thực hiện và thời điểm do lõi ghi (DC-07). Xem, lật trang, mở rộng dòng và mở hộp xem một giao dịch KHÔNG ghi nhật ký. Không ghi được nhật ký: KHÔNG tạo tệp, KHÔNG mở bản in, hiện "Không ghi được nhật ký thao tác, vui lòng thử lại.". Lý do: tệp xuất và bản in có thể chứa họ tên khách và số liệu tài chính. | BR-M15-013, DC-07, A-67 |
| R-15-17-38 | Nhật ký của chức năng KHÔNG chứa dữ liệu cá nhân: không ghi họ tên khách hay người đặt, số giấy tờ, số điện thoại, nội dung ô Ghi chú, mã khách hay mã giao dịch của từng dòng. Bộ lọc ghi dạng mã hoặc cờ: mã loại dịch vụ, mã dịch vụ, mã người ghi (mã người dùng nội bộ của lõi), hộp huỷ bật hoặc tắt; ô Mã đơn hoặc số phòng chỉ ghi GIÁ TRỊ khi máy chủ đã xác nhận nó khớp đúng một `BookingReference` hoặc một `Room.Code` của khách sạn, còn lại ghi "có nhập" không kèm giá trị (chuỗi gõ tay có thể là họ tên hoặc số điện thoại). Lý do: `adm.Log` chỉ ghi thêm, không xoá, nên mọi dữ liệu cá nhân đưa vào nhật ký sẽ ở lại mãi dù khách về sau được ẩn danh hoá. | BR-M15-012, BR-M15-013, Q-62, A-67 [AI đề xuất] |
| R-15-17-39 | Chức năng có ba mã hành động `M15-F17-VIEW`, `M15-F17-EXPORT`, `M15-F17-PRINT` (không có VIEW_DETAIL), cả ba khai `default: deny` (CR-13). Người chỉ có quyền xem xem được bảng nhưng Xuất và In bị từ chối. Giai đoạn 1 luồng phẳng: mã có sẵn, chưa phân quyền theo vai trò. | BR-M15-016, CR-13, D12, A-09 |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý [AI đề xuất]. Thông điệp theo SRS.

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| Chưa chọn khách sạn | HOTEL_REQUIRED | Báo cáo chưa chạy; nút Xem khoá |
| Khách sạn chưa có ngày hệ thống | NO_SYSTEM_DATE | "Khách sạn chưa có ngày hệ thống"; nút Xem khoá |
| Ô ngày trống hoặc sai định dạng | DATE_INVALID | "Hãy chọn Từ ngày và Đến ngày" hoặc "Ngày không hợp lệ" ngay dưới ô; không chạy |
| `Từ ngày` lớn hơn `Đến ngày` | DATE_ORDER | "Từ ngày phải nhỏ hơn hoặc bằng Đến ngày"; không chạy |
| `Đến ngày` lớn hơn ngày hệ thống | DATE_AFTER_SYSTEM | "Đến ngày không được lớn hơn ngày hệ thống [D]"; không chạy |
| Khoảng quá 366 ngày | RANGE_TOO_LONG | "Khoảng ngày tối đa là 366 ngày"; không chạy |
| Tham số ngoài miền khi gọi thẳng API (cỡ trang, danh sách quá 100 người) | PARAM_INVALID | "Tham số không hợp lệ"; không trả dữ liệu |
| `HotelId` ngoài tập đã gán | HOTEL_FORBIDDEN | "Bạn không có quyền xem dữ liệu của khách sạn này."; không trả dữ liệu |
| Mã loại dịch vụ hoặc mã dịch vụ của khách sạn khác | NOT_FOUND | "Không tìm thấy dữ liệu." cho cả yêu cầu; không bỏ riêng mã sai |
| Không có giao dịch khớp bộ lọc | (rỗng) | "Không có dữ liệu trong khoảng đã chọn", hàng Tổng 0 |
| Dòng có Tổng cộng khác tổng ba khoản | (cảnh báo) | Vẫn hiện số; nhãn "Lệch [n] đồng" và dải cảnh báo; không chặn, có trong Xuất và In |
| Truy vấn VW-03, VW-04, VW-05, VW-07 lỗi; quá 60 giây; mốc đọc bị từ chối; hàng Tổng khác tổng các dòng | REPORT_FAILED | "Lỗi tính báo cáo, vui lòng thử lại."; không hiện số nào kể cả hàng Tổng; Xuất và In khoá |
| Ghi nhật ký thao tác lỗi | LOG_FAILED | "Không ghi được nhật ký thao tác, vui lòng thử lại."; không tạo tệp, không mở bản in |
| Kết quả vượt trần khi Xuất hoặc In | RESULT_TOO_LARGE | "Kết quả vượt 50,000 dòng, hãy thu hẹp bộ lọc" (In: 2,000); không tạo tệp, không ghi nhật ký |
| Thiếu quyền xuất hoặc in | FORBIDDEN | Từ chối, không ghi nhật ký; người chỉ có quyền xem vẫn xem được |

## Phạm vi dữ liệu & quyền
- Kế toán, Quản lý khách sạn và Lễ tân (theo luồng phẳng, vai trò quản trị) xem giao dịch của MỘT khách sạn mỗi lần, chọn ở ô Khách sạn; không thấy khách sạn ngoài tập đã gán khi lõi đã cấu hình (A-10, INV-05). Giai đoạn 1 mọi người dùng có mọi quyền (D12).
- Quyền theo `Controller/Action` ở SSO (A-09): `Reporting/ServiceUsageIndex` (xem), `Reporting/ServiceUsageExport` (xuất), `Reporting/ServiceUsagePrint` (in) [AI đề xuất tên, chốt ở GĐ 6; tệp luồng không có key nên không có tên quyền ở §3]. Ba mã truy vết SRS (không dùng làm tên quyền): `M15-F17-VIEW`, `M15-F17-EXPORT`, `M15-F17-PRINT`; cả ba `default: deny` (CR-13).
- Báo cáo có họ tên khách (khách đại diện, người đặt) và ghi chú tự do; KHÔNG có số giấy tờ và thông tin nhập tay theo bill (BR-M15-012). Nhật ký thao tác chỉ ghi ai, khi nào, khoảng ngày, bộ lọc ở dạng mã và số dòng (R-15-17-38).

## Tác động bảng
Chức năng chỉ đọc; bảng của module khác đọc QUA khung nhìn của module chủ (BR-M15-005), cột dưới đây là cột mà khung nhìn công bố cho MOD-15.

| Bảng | Thao tác | Cột |
|---|---|---|
| `TimeSystem` | SELECT (qua VW-01) | `HotelId`, `Date` — ngày hệ thống D |
| `Hotel` | SELECT (qua VW-07) | `Id`, `Code`, `Name`, `Status`, `Address`, `CompanyReportTitle1`, `CompanyReportTitle2`, `Logo` — ô Khách sạn và tiêu đề tệp Xuất, bản In |
| `Room` | SELECT (qua VW-07) | `Id`, `HotelId`, `Code` — số phòng theo `RoomId` đã chép vào giao dịch; tra mã phòng ở ô Mã đơn hoặc số phòng |
| `ServiceType` | SELECT (qua VW-07) | `Id`, `HotelId`, `Name`, `Nature`, `Status` — ô Loại dịch vụ (chỉ `Nature` Revenue) và cột Nhóm dịch vụ |
| `Service` | SELECT (qua VW-07) | `Id`, `HotelId`, `ServiceTypeId`, `Code`, `Name`, `Status`, `BillType` — ô Dịch vụ, cột Dịch vụ, nhận biết dịch vụ bán theo sản phẩm |
| `Reservation` | SELECT (qua VW-04) | `Id`, `HotelId`, `BookingReference`, `OrdererFullName` — cột Mã đơn, họ tên người đặt, tra mã đơn của ô lọc |
| `ReservationRoom` | SELECT (qua VW-03, dạng danh sách theo lô mã đơn) | `Id`, `ReservationId`, `HotelId`, cột tính ra `RepresentativeGuestName` — cột Khách của phòng-đơn phát sinh (`UseReservationRoomId`) |
| `Transaction` | SELECT (qua VW-05, dạng danh sách phân trang) | `Id`, `HotelId`, `ReservationId`, `UseReservationRoomId`, `RoomId`, `ServiceId`, `ServiceName`, `Nature`, `BillType`, `Page`, `Quantity`, `Price`, `TotalDiscount`, `TotalFirstTax`, `TotalService`, `TotalTax`, `Total`, `IsNET`, `ReferentType`, `DateSystem`, `Note`, `CreatedUser`; tham số `ReadMark` — không ghi |
| `TransactionItem` | SELECT (qua VW-05) | `TransactionId`, `ProductName`, `Quantity`, `Price`, `Total` — dòng con của giao dịch bán theo sản phẩm |
| `adm.Log` (lõi) | INSERT | một dòng cho mỗi lần Xuất hoặc In (khoảng ngày, bộ lọc dạng mã, số dòng; R-15-17-37, R-15-17-38); không có tệp ở `sql-table/` nên không khai ở `tables:` |

Không ghi bảng nghiệp vụ nào, không thêm bảng lưu số liệu báo cáo (BR-M15-004), không dùng `CommandRequest`, `BatchOperation`, không phát hay nhận sự kiện; không có tệp hay bản sao kết quả ở máy chủ.

## Giao diện
[AI đề xuất — chờ dev duyệt, Q-70] Căn cứ: loại màn, nút và thông báo lấy từ khung FE (`analytics-dashboard` theo mục "Khuôn chuẩn màn XUẤT SỔ / THỐNG KÊ" của `ux/kinds/analytics-dashboard.md`; hộp xem `detail-dialog` cỡ `xl` chỉ đọc theo `ux/kinds/detail-dialog.md` (bảng "Footer theo cỡ hộp", `ct-info` `table` + `bordered`); `ct-field` chọn nhiều, `ct-checkbox`, `ct-date-range`, khối `readonly-table` có `paging` và `actions`, `g-empty-state`, `g-skeleton`, `g-note` trong `fe-ui-catalog.yaml`); nhãn ô, cột, nút, giới hạn và thông điệp lấy từ bảng Hành động và nút, Trường dữ liệu của SRS (`04_F17_danh-sach-dich-vu-su-dung`) và AC-M15-162…167, 208, 209, 218, 223, 230, 250. **SRS chỉ mô tả bằng chữ (bộ lọc, bảng 17 cột, hàng Tổng, ba nút), không có mockup**, nên bố cục là thiết kế mới của AI (D10). Điểm khung chưa kiểm: nút `In` cho bảng nhiều cột có dòng tiêu đề lặp (chưa thấy tiền lệ in bảng trong khung); dòng con mở rộng trong khối `readonly-table` (chưa thấy tiền lệ hàng mở rộng); bảng 17 cột phải cuộn ngang.

**Màn và luồng.** M1 Báo cáo danh sách dịch vụ sử dụng (`analytics-dashboard`, trang, một báo cáo chỉ đọc) → bấm đúp một dòng (hoặc nút `Xem` của dòng) mở M2 Xem giao dịch (`detail-dialog` `dialog-xl`, chỉ đọc, footer chỉ có `Đóng`); `Xuất` tải tệp `.xlsx` ngay, `In` mở bản xem trước in. Không có màn thêm, sửa, xoá; không hộp xác nhận (Xuất và In chạy ngay, SRS không có hộp thoại). **Màn xem thông tin (D11):** giao dịch có 17 trường hơn số cột hiện mặc định của lưới (a), người dùng chủ yếu đọc và đối chiếu (b), có dữ liệu con 1-N là các dòng sản phẩm (c) nên ĐẠT tiêu chí; đề xuất M2, dùng lại dòng đã nạp ở M1 (không gọi máy chủ thêm, không ghi nhật ký, không mã hành động mới) — xem UI-15-17-15.

**M1 — Báo cáo.** `g-header` tiêu đề trang (UI-15-17-1), hàng lọc, dải cảnh báo lệch (chỉ khi có dòng lệch), rồi MỘT thẻ báo cáo lấp phần còn lại. Nút `Xuất` và `In` nằm CUỐI hàng lọc.

*Hàng lọc* (flex-wrap, ô cỡ `sm`, rộng theo nội dung, có thể xuống hai hàng):
| Ô (nhãn) | Bắt buộc | Loại ô | Ghi chú |
|---|---|---|---|
| Khách sạn | có | `ct-field` chọn một | đứng đầu hàng; nhãn "Ngừng sử dụng" cạnh khách sạn đã ngừng; mặc định theo R-15-17-3 |
| Từ ngày · Đến ngày | có | `ct-date-range` (cùng một hàng) | mặc định đầu tháng chứa D và D; lỗi hiện ngay dưới ô |
| Loại dịch vụ | không | `ct-field` chọn nhiều | chỉ loại Revenue, gồm loại Ngừng sử dụng kèm nhãn; trống = mọi loại |
| Dịch vụ | không | `ct-field` chọn nhiều, phụ thuộc ô Loại dịch vụ | chỉ dịch vụ thuộc loại đã chọn; đổi loại thì bỏ dịch vụ không còn thuộc |
| Mã đơn hoặc số phòng | không | ô chữ ≤ 50 ký tự | khớp đúng `BookingReference` hoặc `Room.Code` |
| Người ghi | không | `ct-field` chọn nhiều | người dùng của lõi thuộc khách sạn, "Đã khoá" kèm nhãn; ≤ 100 người |
| Gồm giao dịch đã huỷ và dòng đảo dấu | có (mặc định tắt) | `ct-checkbox` | tooltip: "Bật để xem cặp giao dịch huỷ và đảo dấu; hàng Tổng không đổi" |
Cuối hàng: nút `Xem` (chính; khoá khi chưa chọn khách sạn, chưa có ngày hệ thống hoặc đang chạy), nút icon `Đặt lại bộ lọc` (giữ khách sạn, không chạy lại), `Xuất`, `In`. Dòng chú thích dưới hàng: "Ngày hệ thống: dd/MM/yyyy · Tối đa 366 ngày · Mỗi lần Xuất hoặc In được ghi nhật ký".

*Thẻ kết quả*: đầu thẻ "Danh sách dịch vụ sử dụng" kèm phụ đề "[Từ] – [Đến] · Số liệu lúc dd/MM/yyyy HH:mm · Ngày hệ thống dd/MM/yyyy · N giao dịch". Bảng theo thứ tự của SRS: nút mở rộng (chỉ dòng bán theo sản phẩm) · Ngày · Mã đơn · Số phòng · Khách · Dịch vụ · Nhóm dịch vụ · Số lượng · Đơn giá · Chiết khấu · Doanh thu thuần · Phí dịch vụ · Thuế · Tổng cộng (in đậm: số chính) · Giá đã gồm thuế phí · Người ghi · Ghi chú · Loại giao dịch. Số tiền căn phải, dấu phẩy ngăn nghìn, số âm có dấu trừ; ô chữ dài (Khách, Ghi chú) cắt một dòng kèm `title`. Dòng con của giao dịch bán theo sản phẩm hiện ngay dưới dòng cha khi mở rộng: Sản phẩm · Số lượng · Đơn giá · Thành tiền, thụt vào, nền nhạt, không có số thuế phí. Dòng lệch: nhãn "Lệch [n] đồng" cạnh Tổng cộng. Hàng Tổng ở chân bảng: "Tổng: N giao dịch" và năm cột tiền (Chiết khấu, Doanh thu thuần, Phí dịch vụ, Thuế, Tổng cộng); Số lượng và Đơn giá để trống. Chân bảng: phân trang, ô chọn 20 · 50 · 100 dòng, tổng số dòng khớp.

*Trạng thái*: theo UI-15-17-5; thêm dải `g-note` mức cảnh báo phía trên bảng khi có dòng lệch (UI-15-17-11); tooltip của `Xuất` và `In` khi khoá nêu lý do.

**M2 — Xem giao dịch** (`detail-dialog`, `dialog-xl`, chỉ đọc). Đầu hộp: "Giao dịch" kèm Mã đơn và Ngày; thân dùng `ct-info` `table` + `bordered`, hai cột, theo bốn nhóm: Giao dịch (Ngày, Loại giao dịch, Người ghi), Đơn (Mã đơn, Số phòng, Khách), Dịch vụ (Dịch vụ, Nhóm dịch vụ, Số lượng, Giá đã gồm thuế phí) và Số tiền (Đơn giá, Chiết khấu, Doanh thu thuần, Phí dịch vụ, Thuế, Tổng cộng); sau đó Ghi chú (theo R-15-17-22) và, với giao dịch bán theo sản phẩm, bảng nhỏ các dòng sản phẩm. Giá trị trống hiện "—". Footer chỉ có `Đóng`; đóng bằng ×, Esc hoặc nhấp nền; không nút nào ghi dữ liệu.

**Hình phác (M1).**
```
 [Danh sách dịch vụ sử dụng]                                                            [?]
 Khách sạn [KS A v] Từ ngày [01/11/2026] Đến ngày [14/11/2026] Loại dịch vụ [Tất cả v] Dịch vụ [Tất cả v]
 Mã đơn hoặc số phòng [        ] Người ghi [Tất cả v] [ ] Gồm giao dịch đã huỷ và dòng đảo dấu
 [Xem] [Đặt lại] [Xuất] [In]
 Ngày hệ thống 14/11/2026 · Tối đa 366 ngày · Mỗi lần Xuất hoặc In được ghi nhật ký
 +-- Danh sách dịch vụ sử dụng · 01/11 – 14/11/2026 · Số liệu lúc 14/11/2026 09:30 · 120 giao dịch --+
 |    Ngày   Mã đơn   Phòng Khách        Dịch vụ        Nhóm    SL  Đơn giá  ...  Tổng cộng  Loại GD   |
 | v  10/11  BK-0001   301  Nguyễn Văn An NS - Nước suối Minibar   1  125,000 ...    125,000  Thường    |
 |        Bia Tiger            SL 2   Đơn giá 25,000   Thành tiền 50,000                               |
 |    10/11  BK-0001   301  Nguyễn Văn An GG - Giảm giá  Giảm giá -1  100,000 ...   -115,500  Thường    |
 | Tổng: 120 giao dịch        Chiết khấu 1,250,000  DT thuần 47,000,000  Phí 2,350,000 ... 54,321,000   |
 |                                          Tổng số dòng: 120   Trang 1/3   [50 v]                      |
 +-------------------------------------------------------------------------------------------------------+
```

**Hình phác (M2).**
```
 +-- Giao dịch · BK-0001 · 10/11/2026 ---------------------------------------+
 | Giao dịch | Ngày 10/11/2026 | Loại giao dịch Giao dịch thường | Người ghi Lan |
 | Đơn       | Mã đơn BK-0001  | Số phòng 301   | Khách Nguyễn Văn An            |
 | Dịch vụ   | NS - Nước suối  | Nhóm Minibar   | Số lượng 3 | Giá đã gồm thuế phí Không |
 | Số tiền   | Đơn giá 100,000 | Chiết khấu 15,000 | Doanh thu thuần 285,000     |
 |           | Phí dịch vụ 14,250 | Thuế 23,940 | Tổng cộng 323,190                |
 | Ghi chú   | Phòng 301                                                          |
 |                                                                    [Đóng]  |
 +-----------------------------------------------------------------------------+
```

**Điểm cần dev quyết**
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-15-17-1 | Bố cục (điểm chung của báo cáo MOD-15): trang `analytics-dashboard` theo khuôn "xuất sổ / thống kê" (`g-header` tiêu đề trang, một hàng lọc, rồi thẻ báo cáo lấp phần còn lại); mỗi báo cáo là MỘT trang riêng, mỗi trang một mục menu dưới nhóm "Báo cáo"; chưa kiểm bằng lượt sinh thật | `list` (máy bảng đầy đủ, lọc ở tiêu đề cột): quen thuộc nhưng báo cáo cần tham số chạy (khách sạn, kỳ…) nên khó khớp; hoặc gom 19 báo cáo vào một trang có hàng tab (luật U21): hàng tab quá dài |
| UI-15-17-2 | Bộ lọc ngày và khách sạn (điểm chung của báo cáo MOD-15): MỘT hàng lọc flex-wrap, ô cỡ `sm`: ô Khách sạn (`ct-field` chọn một, bắt buộc, đứng đầu hàng), Từ ngày và Đến ngày (`ct-date-range`, cùng một hàng), các ô riêng của báo cáo, rồi nút `Xem` (chính) và nút icon `Đặt lại bộ lọc`; mở màn KHÔNG tự chạy, hiện "Chọn khách sạn và bộ lọc rồi bấm Xem"; lỗi bộ lọc hiện ngay dưới ô khi bấm Xem | Tự chạy một lần khi mở màn nếu đã có khách sạn: nhanh hơn nhưng báo cáo nặng đọc nhiều trang mỗi lần mở màn; hai ô `ct-date` rời: dễ chọn lệch cặp ngày |
| UI-15-17-3 | Xuất (điểm chung của báo cáo MOD-15): nút `Xuất` (`outlined`, giữ chữ, cuối hàng lọc) chạy ngay, không hộp thoại; ẩn khi không có quyền EXPORT; khoá khi chưa chạy, đang lỗi hoặc đang xử lý (tooltip nêu lý do); toast "Đang tạo tệp…" rồi tải tệp `.xlsx`; vượt 50,000 dòng thì dải `g-note` "Kết quả vượt 50,000 dòng, hãy thu hẹp bộ lọc" | Nút luôn bấm được và báo lỗi khi bấm: thêm một lượt gọi máy chủ không tạo tệp; hộp xác nhận trước khi xuất vì có ghi nhật ký: thêm một bước cho thao tác thường dùng |
| UI-15-17-4 | In (điểm chung của báo cáo MOD-15): nút `In` (`outlined`, giữ chữ, cạnh `Xuất`) dựng trang in riêng (đầu in: tên, địa chỉ, logo, tiêu đề hai dòng của khách sạn; tên báo cáo, bộ lọc, "Số liệu lúc", người thực hiện; dòng tiêu đề bảng lặp mỗi trang) rồi mở bản xem trước in của trình duyệt; trần 2,000 dòng; khoá như `Xuất`; chưa kiểm khung có khuôn in bảng nhiều trang | In chính màn hình bằng kiểu in: đơn giản nhưng chỉ in trang đang xem, trái BR-M15-014; bỏ nút `In` và dùng tệp Excel |
| UI-15-17-5 | Trạng thái rỗng, lỗi, đang tải (điểm chung của báo cáo MOD-15): chưa bấm Xem: `g-empty-state` "Chọn khách sạn và bộ lọc rồi bấm Xem"; đang tải: `g-skeleton` lần đầu, giữ dữ liệu cũ kèm vạch tiến trình khi đổi trang; không có dòng: bảng rỗng kèm "Không có dữ liệu trong khoảng đã chọn" và hàng Tổng 0; lỗi hoặc quá 60 giây: dải `g-note` tông lỗi "Lỗi tính báo cáo, vui lòng thử lại." kèm nút `Thử lại`, KHÔNG hiện số nào (kể cả tổng một phần), `Xuất` và `In` khoá | Tải riêng từng khối với trạng thái riêng (một khối lỗi không làm sập khối khác): không dùng vì SRS cấm hiện số một phần |
| UI-15-17-6 | Hiện ĐỦ 17 cột của SRS (báo cáo chi tiết dùng nhiều nhất, kế toán cần cả ba cột thuế phí), cuộn ngang khi hẹp, cột Ngày và Mã đơn cố định bên trái; khớp tệp Xuất và bản In | Chỉ hiện 8 cột mặc định theo luật "≤ 8 cột" (ẩn Đơn giá, Chiết khấu, Giá đã gồm thuế phí, Người ghi, Ghi chú…), bật thêm qua cấu hình cột: gọn nhưng màn và tệp lệch nhau |
| UI-15-17-7 | Hàng Tổng ở chân bảng, luôn thấy ở mọi trang (cố định dưới vùng cuộn) | Hàng Tổng là hàng cuối cùng cuộn theo bảng: đơn giản hơn nhưng phải cuộn mới thấy tổng của trang 50 hoặc 100 dòng |
| UI-15-17-8 | Ô Loại dịch vụ và Dịch vụ là hai ô chọn nhiều, ô Dịch vụ phụ thuộc ô Loại dịch vụ | Một ô cây hai cấp (loại, dịch vụ): ít ô hơn nhưng khung chưa có tiền lệ cây chọn nhiều cấp trong hàng lọc (chưa kiểm) |
| UI-15-17-9 | Hộp "Gồm giao dịch đã huỷ và dòng đảo dấu" là `ct-checkbox` ở cuối hàng lọc, mặc định tắt, có tooltip nêu hàng Tổng không đổi | Công tắc `ct-slide-toggle`: cùng ý nghĩa, ít quen thuộc hơn ở hàng lọc |
| UI-15-17-10 | Dòng con sản phẩm mở bằng nút mở rộng ở đầu dòng cha (mặc định thu gọn); dòng con thụt vào, nền nhạt, không số thuế phí | Luôn mở dòng con (bảng dài hơn); hoặc chỉ xem dòng con ở M2 (bỏ hàng mở rộng, khung chưa có tiền lệ nên đỡ rủi ro) |
| UI-15-17-11 | Dòng lệch tổng ba khoản: nhãn "Lệch [n] đồng" ở dòng và hàng Tổng, cộng dải `g-note` mức cảnh báo phía trên bảng nêu tối đa 20 dòng lệch (thu gọn "Xem thêm") kèm tổng số dòng lệch | Chỉ nhãn ở dòng, không dải: gọn nhưng kế toán không biết có bao nhiêu dòng lệch ngoài trang đang xem |
| UI-15-17-12 | Cột Loại giao dịch: "Giao dịch thường" chữ thuần; bốn nhãn còn lại (Đã huỷ, Giao dịch đảo dấu, Điều chỉnh, Ghi lại) là pill có viền; số âm chỉ có dấu trừ, không tô màu | Chữ thuần cho cả năm nhãn (đúng tệp Excel): gọn nhưng khó thấy cặp huỷ khi bật hộp huỷ |
| UI-15-17-13 | Cột Ghi chú hiện ở màn (cắt một dòng, `title`), KHÔNG đưa vào tệp Xuất và bản In cho tới khi pháp chế xác nhận (OQ-M15-043) | Xuất và In cả cột Ghi chú: đủ thông tin cho kế toán nhưng có thể mang họ tên hoặc số điện thoại khách ra ngoài hệ thống |
| UI-15-17-14 | Ô Người ghi chọn nhiều từ danh sách người dùng của lõi thuộc khách sạn, nhãn "Đã khoá"; phụ thuộc lõi cung cấp danh sách (OQ-M15-046, chưa xác minh) | Ô nhập mã người dùng, hoặc bỏ ô lọc này đến khi lõi có danh sách (SRS vẫn đòi lọc theo `CreatedUser`) |
| UI-15-17-15 | CÓ màn M2 Xem giao dịch (`detail-dialog` `dialog-xl`, mở bằng bấm đúp dòng hoặc nút `Xem` của dòng, dùng lại dòng đã nạp, không ghi nhật ký) vì giao dịch có 17 trường và dòng con | KHÔNG có M2 (D11, dev bác): đọc đủ ở lưới cuộn ngang và hàng mở rộng, bớt một màn nhưng khó đọc từng giao dịch trên màn hẹp |
| UI-15-17-16 | Không có nút `Lịch sử` của lõi ở đầu trang (báo cáo chỉ đọc; SRS không nêu) | Thêm `Lịch sử` mở nhật ký lõi lọc theo báo cáo để Quản lý xem ai đã xuất hoặc in khi nào: hữu ích kiểm soát nhưng cần quyền xem nhật ký của lõi |

## Còn mở
- Giao diện (Q-70): đang chờ dev duyệt; chưa duyệt thì không tự chốt các điểm UI-15-17-1…16 (UI-15-17-1…5 là điểm chung của mọi báo cáo MOD-15, nên duyệt cùng nhau).
- OQ-M15-039 (a) (SRS, chờ kế toán và quản lý khách sạn xác nhận): gắn nhãn "Đã huỷ" cho mọi giao dịch ở trang 100 không phải loại đảo dấu. Đang dùng như R-15-17-16.
- OQ-M15-043 (SRS, chờ pháp chế): cột Ghi chú văn bản tự do có thể chứa họ tên hoặc số điện thoại khách đã ẩn danh hoá. Đang dùng đề xuất của OQ: hiện ở màn, không xuất và không in (R-15-17-22); SRS chưa áp vào quy tắc nên phần "không xuất, không in" là [AI đề xuất].
- OQ-M15-046 (SRS, chờ lõi): danh sách người dùng cho ô Người ghi theo khách sạn đang chọn, kể cả người đã khoá. Đang giả định lõi cung cấp (R-15-17-10).
- OQ-M15-053 (SRS, chờ kế toán): hiện số kèm dải cảnh báo "Lệch [n] đồng" thay vì chặn báo cáo khi Tổng cộng khác tổng ba khoản. Đang dùng như R-15-17-20.
- OQ-M15-056 (SRS): đọc lặp phần ngày hệ thống D tối đa 5 lượt, chuẩn so "cùng kết quả" là số dòng giao dịch và từng tổng tiền. Đang dùng như R-15-17-31.
- OQ-M15-021 (SRS, hằng số giao diện): trần Xuất 50,000 dòng, trần In 2,000 dòng, ngưỡng 10 giây ở ba lần chạy liên tiếp để thêm bảng đệm và 60 giây là thời gian tối đa một lần Xem hoặc Xuất. Đang dùng đúng các số này (R-15-17-32, R-15-17-35, R-15-17-36).
- Hiệu năng (không sửa, để biết): `IX_Transaction_HotelId_DateSystem` chưa phủ `ServiceId`, `TaxRate`, `CreatedUser`, `TotalService`, `TotalTax`, nên lọc theo dịch vụ hoặc người ghi trên 120,000 giao dịch sẽ tra thêm dòng gốc; theo BR-M15-004 chưa đo thì KHÔNG thêm, khi AC-M15-230 đo chậm thì thêm bằng script `migrate` ở tệp bảng `Transaction` của module chủ (xem `qs-MOD-15` mục 3.2 số 3).
- Dựa vào khung nhìn của module khác: VW-01 (MOD-11), VW-03, VW-04 (MOD-06), VW-05 (MOD-08), VW-07 (MOD-02) là hợp đồng của module chủ; `RepresentativeGuestName` là cột TÍNH RA của VW-03 (đã ghi ở đầu `ReservationRoom.sql`), `IsNET`, `HasRealCash`, `ProductName` đã có ở `Transaction.sql`, `TransactionItem.sql`.
- [AI đề xuất]: tên quyền `Reporting/ServiceUsage*`, các mã lỗi, chuỗi không khớp ở ô Mã đơn hoặc số phòng cho kết quả rỗng (R-15-17-9), "Hệ thống" cho `CreatedUser` 0 (R-15-17-21) và quy tắc nhật ký không chứa dữ liệu cá nhân (R-15-17-38, theo Q-62 điểm 1); GĐ 6 chốt.
