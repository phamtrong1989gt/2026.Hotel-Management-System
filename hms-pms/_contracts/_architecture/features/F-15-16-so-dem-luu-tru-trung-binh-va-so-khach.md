---
id: F-15-16
name: Số đêm lưu trú trung bình và số khách
module: Reporting
module_no: 15
actor: QUAN_LY — Quản lý khách sạn
trang_thai: chot
ma: chua-sinh
sources: [16_NEW_BusinessFlow §2.13 §4, doc/modules/MOD-15_bao-cao-dashboard/04_F16_so-dem-luu-tru-trung-binh-va-so-khach.md, doc/modules/MOD-15_bao-cao-dashboard/01_quy-tac-chung.md, doc/modules/MOD-15_bao-cao-dashboard/05_du-lieu.md, doc/modules/MOD-15_bao-cao-dashboard/07_nghiem-thu_F16.md, doc/modules/MOD-15_bao-cao-dashboard/08_diem-mo.md, A-09, A-10, A-54, A-59, A-67, A-74, Q-62, Q-70, D12, D21, D78, D79, VW-01, VW-03, VW-07, SM-01, XF-10, XF-20, DC-01, DC-07, DC-14, INV-05, INV-16, CR-13, GAP-35, BR-M15-001, BR-M15-002, BR-M15-003, BR-M15-004, BR-M15-005, BR-M15-006, BR-M15-007, BR-M15-008, BR-M15-009, BR-M15-011, BR-M15-012, BR-M15-013, BR-M15-014, BR-M15-015, BR-M15-016, BR-M15-028, BR-M15-052, BR-M15-126, BR-M15-127, BR-M15-128, OQ-M15-021, OQ-M15-033]
tables:
  - sql-table/TimeSystem.sql | chi-doc
  - sql-table/Hotel.sql | chi-doc
  - sql-table/RoomType.sql | chi-doc
  - sql-table/ReservationRoom.sql | chi-doc
  - sql-table/ReservationRoomCustomer.sql | chi-doc
enums: [EReservationRoomStatus, ERentalType]
open: []
---

# F-15-16 — Số đêm lưu trú trung bình và số khách

## Mục tiêu
Cho Quản lý khách sạn (và Chủ sở hữu) xem, trong một khoảng ngày, mỗi phòng-đơn thuê ngày đã trả phòng ở trung bình bao nhiêu đêm và có trung bình bao nhiêu khách, theo loại phòng, để biết độ dài lưu trú và số người mỗi phòng. Công thức viết tường minh (R-15-16-12 đến R-15-16-17) để kế toán và quản lý cùng kiểm lại.

Chức năng thuộc luồng 13 "Xem dữ liệu" (mục 2.13 và §4 của tệp luồng `16_NEW_BusinessFlow.md`), tác nhân `QUAN_LY`, KHÔNG phải key quy trình (A-54): chỉ đọc qua khung nhìn của module khác, không đổi trạng thái hồ sơ nào. Việc ghi duy nhất là nhật ký thao tác của lõi cho mỗi lần Xuất hoặc In (BR-M15-013); Xem không ghi.

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO và có quyền xem báo cáo; có thêm quyền xuất hoặc in khi dùng nút tương ứng (ba mã hành động khai `default: deny`; giai đoạn 1 luồng phẳng nên vai trò quản trị có đủ, A-09, D12).
- Khách sạn thuộc tập khách sạn xem được (INV-05) và đã có ngày hệ thống (MOD-11, VW-01, bảng `TimeSystem`); chưa có thì màn hiện "Khách sạn chưa có ngày hệ thống" và khoá nút Xem.
- Phòng-đơn (MOD-06, VW-03) và loại phòng, khách sạn (MOD-02, VW-07) đọc qua khung nhìn của module chủ; chức năng không đọc bảng nội bộ của module khác (BR-M15-005).

## Luồng chính
**Xem báo cáo** (M15-F16-VIEW)
1. Người dùng mở chức năng: hiện bộ lọc mặc định (Khách sạn theo thứ tự ưu tiên của R-15-16-3, `Từ ngày` là ngày đầu của tháng chứa D, `Đến ngày` là D, Loại phòng trống), chưa chạy.
2. Chọn khách sạn: hệ thống đọc ngày hệ thống D của khách sạn (VW-01); các ô lọc theo danh mục của khách sạn cũ về trống và ô ngày về mặc định theo D của khách sạn mới.
3. Chọn khoảng ngày và (tuỳ chọn) một hay nhiều loại phòng, bấm Xem. Giao diện kiểm theo thứ tự của R-15-16-9 và báo lỗi đầu tiên gặp ngay dưới ô, không gửi.
4. Máy chủ kiểm lại mọi tham số và đối chiếu `HotelId` của yêu cầu với tập đã gán và với `HotelId` của mọi mã loại phòng mang trong yêu cầu (R-15-16-4); sai thì từ chối, không trả dữ liệu.
5. Máy chủ đọc VW-03 dạng danh sách theo trang, lọc phòng-đơn Checkout thuê ngày có ngày trả trong kỳ (mỗi loại phòng đã chọn một lần đọc), tính số đêm và lấy `GuestCount` từng dòng, cộng dồn theo loại phòng rồi bỏ trang; đọc một lần có tổng số dòng của phòng-đơn Checkout thuê giờ cùng khoảng ngày trả để biết phần bị loại; đọc tên loại phòng qua VW-07 (R-15-16-18).
6. Tính hai số trung bình của từng dòng và của hàng Tổng, kiểm tổng các dòng bằng hàng Tổng; đúng thì hiện bảng kèm "Số liệu lúc" và ngày hệ thống D; sai hoặc một truy vấn lỗi thì hiện "Lỗi tính báo cáo, vui lòng thử lại." và không hiện số nào (R-15-16-20).
7. Đổi khách sạn hoặc ô lọc rồi bấm Xem lại: quay lại bước 3.

**Xuất và In** (M15-F16-EXPORT, M15-F16-PRINT)
1. Người dùng bấm `Xuất Excel` hoặc `In` khi báo cáo đang hiện số liệu (chạy ngay, không hộp thoại).
2. Máy chủ chạy lại truy vấn với đúng bộ lọc của lần Xem gần nhất qua cùng các kiểm tra ở bước 4 và 5; kiểm trần dòng (R-15-16-23).
3. Ghi một dòng nhật ký thao tác của lõi TRƯỚC khi tạo tệp (R-15-16-25); không ghi được thì dừng, không tạo tệp, không mở bản in.
4. Xuất: dựng tệp `.xlsx` trả về trình duyệt. In: dựng khung in riêng có đủ các dòng rồi gọi `window.print()` mở bản xem trước in của trình duyệt. Máy chủ không lưu tệp.

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-15-16-1 | Chức năng không phải key quy trình: thuộc luồng 13, §4 của tệp luồng ("Báo cáo chỉ đọc", tác nhân `QUAN_LY`). SRS cho Quản lý khách sạn và Chủ sở hữu xem; theo luồng phẳng (D12) vai trò quản trị dùng được cả ba nút, tên vai trò nào dùng mã hành động nào do lõi cấu hình về sau. | 16_NEW_BusinessFlow §4, A-54, D12 [AI đề xuất phần Chủ sở hữu] |
| R-15-16-2 | Chức năng CHỈ ĐỌC: KHÔNG tạo, sửa hay xoá bản ghi nào, KHÔNG gọi lệnh ghi (CMD-01 đến CMD-09), KHÔNG nhận hay phát sự kiện, KHÔNG đăng ký vào cổng chặn, KHÔNG dùng `RequestId`, KHÔNG có bảng lưu số liệu báo cáo. Xem, Xuất và In không đổi bản ghi nào; việc ghi duy nhất là nhật ký thao tác của lõi ở Xuất và In (R-15-16-25). | BR-M15-004, XF-20 |
| R-15-16-3 | Mỗi lần xem tính số liệu của ĐÚNG MỘT khách sạn, chọn ở ô Khách sạn (bắt buộc), không có "tất cả khách sạn" và không cộng gộp hai khách sạn. Mặc định: tập khách sạn xem được chỉ có một thì tự chọn; không thì khách sạn chọn gần nhất ở một báo cáo bất kỳ trong cùng phiên đăng nhập nếu còn thuộc tập xem được; chưa có thì để trống và báo cáo chưa chạy. Danh sách gồm cả khách sạn Ngừng sử dụng kèm nhãn "Ngừng sử dụng"; khi lõi đã gán khách sạn cho người dùng thì chỉ gồm khách sạn đã gán, chưa cấu hình (luồng phẳng) thì gồm mọi khách sạn. Khi đổi khách sạn, ô Loại phòng về trống và ô ngày về mặc định theo D của khách sạn mới. | BR-M15-001, BR-M15-002, D21, A-10, INV-05, GAP-35 |
| R-15-16-4 | Máy chủ chặn truy cập chéo khách sạn ở mọi yêu cầu, kể cả gọi thẳng API. (a) `HotelId` của yêu cầu không thuộc tập đã gán: từ chối "Bạn không có quyền xem dữ liệu của khách sạn này." và không trả dữ liệu. (b) Một mã loại phòng mang trong yêu cầu không thuộc `HotelId` của yêu cầu: trả "Không tìm thấy dữ liệu." cho CẢ yêu cầu, không bỏ riêng mã sai để chạy phần còn lại. Mọi lần đọc VW-03, VW-07 kèm `HotelId` của báo cáo. Ẩn nút ở giao diện không thay được việc chặn này. | BR-M15-003, A-10, INV-05, INV-16, DC-02 |
| R-15-16-5 | Ngày hệ thống D của khách sạn đọc từ VW-01 và là nguồn duy nhất cho giá trị mặc định về ngày, nhãn "Hôm nay" và mọi phép so sánh theo ngày; KHÔNG dùng ngày đồng hồ. Khách sạn chưa có ngày hệ thống: hiện "Khách sạn chưa có ngày hệ thống" và khoá nút Xem. | BR-M15-006, DC-01, INV-04 |
| R-15-16-6 | Mặc định `Từ ngày` là ngày đầu của tháng chứa D và `Đến ngày` là D. `Đến ngày` KHÔNG lớn hơn D. Khoảng `Từ ngày` đến `Đến ngày` tính cả hai đầu. | BR-M15-126, BR-M15-006 |
| R-15-16-7 | Kỳ tính theo NGÀY TRẢ PHÒNG đã lưu (`CheckOutTime`), nên phòng-đơn đã trả trong kỳ vào đúng một kỳ. Khác thẻ Khách đi và Phòng đi của báo cáo khách đến và đi và báo cáo nhanh cuối ngày (tính theo ngày bấm Check-out `StatusDateSystem`): hai nguồn ngày chỉ lệch ở phòng-đơn trả muộn hoặc rời sớm so với ngày dự kiến. | BR-M15-126, BR-M15-053 |
| R-15-16-8 | Tập phòng-đơn của kỳ là mọi phòng-đơn trong VW-03 thoả ĐỒNG THỜI: cùng khách sạn; `Status` Checkout; `RentalType` Day (thuê theo ngày); ngày của `CheckOutTime` nằm trong khoảng `Từ ngày` đến `Đến ngày`; thuộc loại phòng của ô Loại phòng khi ô này có chọn. Phòng-đơn Booked, Checkin, Cancel, NoShow KHÔNG vào vì chưa có lưu trú trọn vẹn. | BR-M15-126, SM-01 |
| R-15-16-9 | Giao diện kiểm theo thứ tự và báo lỗi đầu tiên gặp, ngay dưới ô, không gửi: (1) ô ngày trống "Hãy chọn Từ ngày và Đến ngày", sai định dạng "Ngày không hợp lệ"; (2) `Từ ngày` không lớn hơn `Đến ngày`, sai thì "Từ ngày phải nhỏ hơn hoặc bằng Đến ngày"; (3) `Đến ngày` không lớn hơn D, sai thì "Đến ngày không được lớn hơn ngày hệ thống [D]"; (4) số ngày không quá 366, sai thì "Khoảng ngày tối đa là 366 ngày". Máy chủ kiểm lại bằng cùng điều kiện và cùng thông điệp, giá trị ngoài miền bị từ chối "Tham số không hợp lệ" và không trả dữ liệu. | BR-M15-006, BR-M15-007 |
| R-15-16-10 | Phòng-đơn thuê giờ (`RentalType` Hour) KHÔNG vào tập vì không có đơn vị đêm (cùng lý do thuê giờ không vào ADR, RevPAR, công suất). Số phòng-đơn Checkout thuê giờ có ngày trả trong kỳ hiện MỘT lần dưới bảng, dạng "Phòng-đơn thuê giờ không tính: N", để người xem biết phần bị loại; số này không nằm trong bảng và không nằm trong hàng Tổng. | BR-M15-126, BR-M15-028, OQ-M15-003 |
| R-15-16-11 | Khi khoảng có chứa ngày hệ thống D, hàng Tổng hiện chú thích "Gồm ngày hệ thống chưa đóng: số liệu của ngày [D] là Tạm tính." vì phòng-đơn trả phòng trong ngày D còn thay đổi. | BR-M15-126 |
| R-15-16-12 | Số đêm của MỘT phòng-đơn bằng số ngày giữa ngày của `CheckOutTime` và ngày của `CheckInTime` (ngày trả trừ ngày nhận), không âm. Phòng-đơn trả cùng ngày nhận có số đêm 0 và VẪN nằm trong tập (và trong mẫu số). Số đêm của phòng-đơn tính từ ngày nhận kể cả các đêm trước `Từ ngày`. | BR-M15-127 (a), BR-M15-052 |
| R-15-16-13 | Với mỗi dòng (một loại phòng): Số phòng-đơn là số phòng-đơn của tập thuộc loại đó; Tổng số đêm là tổng số đêm của các phòng-đơn đó; Số đêm trung bình bằng Tổng số đêm chia Số phòng-đơn. | BR-M15-127 (b), (c) |
| R-15-16-14 | Số khách của MỘT phòng-đơn là `GuestCount` của VW-03 (số khách đang gán cho phòng-đơn), KHÔNG phải số người lớn hay trẻ em của đơn. `GuestCount` chỉ gồm khách chưa gỡ khỏi phòng-đơn nên Số khách trung bình là số khách đang gán lúc xem, khác "số khách đã ở trong kỳ" của báo cáo khách theo quốc tịch và hạng khách. Phòng-đơn chưa gán khách có `GuestCount` 0 và VẪN nằm trong mẫu số; lựa chọn này của người viết SRS chờ quản lý khách sạn xác nhận. | BR-M15-127 (d), OQ-M15-033 (d), (f) |
| R-15-16-15 | Với mỗi dòng: Tổng số khách là tổng `GuestCount` của các phòng-đơn của dòng; Số khách trung bình bằng Tổng số khách chia Số phòng-đơn. | BR-M15-127 (d), (e) |
| R-15-16-16 | Hàng Tổng dùng CÙNG công thức trên tổng các dòng (tổng số đêm chia tổng số phòng-đơn; tổng số khách chia tổng số phòng-đơn), KHÔNG phải trung bình cộng các số trung bình. Hàng Tổng tính trên toàn bộ kết quả của bộ lọc. | BR-M15-127 (f), BR-M15-007 |
| R-15-16-17 | Hai số trung bình tính một lần từ các tổng chưa làm tròn rồi làm tròn nửa lên hai chữ số thập phân ở bước hiển thị; mẫu số bằng 0 thì hiện "-" (không hiện 0, không báo lỗi). Dấu thập phân là dấu chấm (2.33), phân cách hàng nghìn là dấu phẩy (1,234). Thứ tự dòng: Số phòng-đơn giảm dần, bằng nhau thì tên loại phòng tăng dần. | BR-M15-127, BR-M15-008, BR-M15-009 |
| R-15-16-18 | Cách đọc ở máy chủ, mọi truy vấn kèm `HotelId` của báo cáo: đọc VW-03 dạng DANH SÁCH theo trang lọc `Status` Checkout, `RentalType` Day, khoảng ngày trả từ `Từ ngày` đến `Đến ngày` (hai đầu tính cả) và loại phòng của ô Loại phòng (không đọc khoảng ngày giao rồi giữ lại); với mỗi dòng tính số đêm và lấy `GuestCount`, cộng dồn theo loại phòng từng trang rồi bỏ trang, KHÔNG giữ toàn bộ dòng. Ô Loại phòng chọn nhiều thì mỗi loại một lần đọc (VW-03 lọc một loại mỗi lần) rồi cộng kết quả; ô trống thì đọc không lọc loại. Dạng đếm nhóm của VW-03 KHÔNG dùng ở báo cáo này (nó đếm theo từng đêm nên `GuestCount` thành số khách-đêm). Tên loại phòng đọc qua VW-07 theo `Id` nên loại Ngừng sử dụng vẫn hiện đúng tên. Phần cộng dồn theo trang là ngoại lệ có tên của quy tắc "không tải toàn bộ về để đếm". | BR-M15-128, BR-M15-007, BR-M15-005, BR-M15-015, DC-14, INV-05 |
| R-15-16-19 | Số phòng-đơn thuê giờ không tính lấy từ TỔNG SỐ DÒNG của một lần đọc VW-03 lọc `Status` Checkout, `RentalType` Hour và khoảng ngày trả của kỳ, KHÔNG đọc dòng nào. | BR-M15-128, DC-14 |
| R-15-16-20 | Phép kiểm cộng: tổng các dòng PHẢI bằng hàng Tổng ở Số phòng-đơn, Tổng số đêm và Tổng số khách. Khác nhau, hoặc một truy vấn lỗi, hoặc quá 60 giây cho một lần Xem hay một lần Xuất: hiện "Lỗi tính báo cáo, vui lòng thử lại." và KHÔNG hiện số nào của lần chạy đó, kể cả tổng một phần; Xuất và In khoá. Phép kiểm sai ghi vào nhật ký máy chủ (không phải nhật ký thao tác của lõi) tên phép kiểm, `HotelId`, bộ lọc và tối đa 20 mã loại phòng gây lệch. | BR-M15-011, BR-M15-128, OQ-M15-021 |
| R-15-16-21 | Kỳ không có phòng-đơn nào khớp: bảng rỗng kèm "Không có dữ liệu trong khoảng đã chọn", hàng Tổng 0 và hai số trung bình "-", KHÔNG báo lỗi. | BR-M15-127, BR-M15-008, AC-M15-150 |
| R-15-16-22 | Bảng phân trang, lọc, sắp xếp và đếm ở máy chủ: chọn 20, 50 hoặc 100 dòng mỗi trang, mặc định 50; hiện tổng số dòng khớp; hàng Tổng tính trên toàn bộ kết quả, không chỉ trang đang xem. Báo cáo hiện "Số liệu lúc" (ngày giờ UTC+7 của lần đọc VW-03 đầu tiên của lần Xem) và ngày hệ thống D lúc đó; báo cáo này không đọc VW-05 nên không dùng mốc đọc `ReadMark`. | BR-M15-007, BR-M15-010 (c), DC-01, DC-14 [AI đề xuất mốc "Số liệu lúc" vì BR-M15-010 (c) nêu mốc của lần đọc VW-05 đầu tiên] |
| R-15-16-23 | Xuất và In dùng đúng bộ lọc của lần Xem gần nhất, lấy mọi dòng khớp (không phân trang) nhưng không quá trần: Xuất tối đa 50,000 dòng mỗi tệp, In tối đa 2,000 dòng; vượt thì KHÔNG tạo tệp, KHÔNG mở bản in, hiện "Kết quả vượt [trần] dòng, hãy thu hẹp bộ lọc" và KHÔNG ghi nhật ký. Hai trần là hằng số giao diện (OQ-M15-021). Kết quả của báo cáo này chỉ vài dòng (mỗi loại phòng một dòng) nên trần ít khi chạm. | BR-M15-014, OQ-M15-021 |
| R-15-16-24 | Tiêu đề tệp Xuất và bản In gồm `CompanyReportTitle1`, `CompanyReportTitle2`, `Name`, `Address` và `Logo` của khách sạn (VW-07), tên báo cáo, bộ lọc, "Số liệu lúc" và người thực hiện; kèm hàng Tổng, chú thích Tạm tính (nếu có) và dòng "Phòng-đơn thuê giờ không tính: N". Tệp là `.xlsx`; In mở bản xem trước in của trình duyệt; máy chủ trả tệp trong cùng yêu cầu và KHÔNG lưu tệp. Số liệu của tệp là của lần chạy lại lúc bấm Xuất hoặc In, có thể khác lần Xem nếu dữ liệu đổi giữa hai lần. | BR-M15-014, LF-M15-02, VW-07 |
| R-15-16-25 | Mỗi lần Xuất hoặc In ghi MỘT dòng nhật ký thao tác vào `adm.Log` của lõi TRƯỚC khi tạo tệp hoặc mở bản in: `ObjectType` là chức năng, `DepartmentId` là khách sạn, `Action` là chuỗi do PMS soạn gồm tên thao tác (kèm mã truy vết `M15-F16-EXPORT` hoặc `M15-F16-PRINT`), `Từ ngày`, `Đến ngày`, loại phòng đã chọn và số dòng của kết quả; người thực hiện và thời điểm do lõi ghi (DC-07). Xem, đổi trang và đổi số dòng KHÔNG ghi nhật ký. Không ghi được nhật ký: KHÔNG tạo tệp, KHÔNG mở bản in, hiện "Không ghi được nhật ký thao tác, vui lòng thử lại.". | BR-M15-013, DC-07, A-67 |
| R-15-16-26 | Nhật ký của chức năng chỉ chứa khoảng ngày, bộ lọc (mã loại phòng) và số dòng; KHÔNG chứa họ tên khách, số giấy tờ hay mã khách nào. Báo cáo này vốn chỉ hiện số đếm theo loại phòng và không hiện họ tên hay giấy tờ của khách (BR-M15-012). `adm.Log` chỉ ghi thêm, không xoá, nên mọi dữ liệu cá nhân đưa vào nhật ký sẽ ở lại mãi (Q-62 điểm 1). | BR-M15-012, BR-M15-013, Q-62, A-67 [AI đề xuất] |
| R-15-16-27 | Chức năng có ba mã hành động `M15-F16-VIEW`, `M15-F16-EXPORT`, `M15-F16-PRINT` (không có VIEW_DETAIL), cả ba khai `default: deny` (CR-13). Người chỉ có quyền xem xem được bảng nhưng Xuất và In bị từ chối. Giai đoạn 1 luồng phẳng: mã có sẵn, chưa phân quyền theo vai trò. | BR-M15-016, CR-13, D12, A-09 |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý [AI đề xuất]. Thông điệp theo SRS. Bộ mã dùng chung của MOD-15 theo C15 (đã đổi tên mã và thêm dòng thiếu theo soát chéo, Q-73).

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| Chưa chọn khách sạn | HOTEL_REQUIRED | Báo cáo chưa chạy; nút Xem khoá |
| Khách sạn chưa có ngày hệ thống | NO_SYSTEM_DATE | "Khách sạn chưa có ngày hệ thống"; nút Xem khoá |
| Ô ngày trống | DATE_REQUIRED [AI đề xuất; tách khỏi DATE_INVALID theo C15, Q-73] | "Hãy chọn Từ ngày và Đến ngày" ngay dưới ô; không chạy |
| Ô ngày sai định dạng | DATE_INVALID | "Ngày không hợp lệ" ngay dưới ô; không chạy |
| `Từ ngày` lớn hơn `Đến ngày` | DATE_ORDER | "Từ ngày phải nhỏ hơn hoặc bằng Đến ngày"; không chạy |
| `Đến ngày` lớn hơn ngày hệ thống | DATE_AFTER_SYSTEM | "Đến ngày không được lớn hơn ngày hệ thống [D]"; không chạy |
| Khoảng quá 366 ngày | RANGE_TOO_LONG | "Khoảng ngày tối đa là 366 ngày"; không chạy |
| Tham số ngoài miền khi gọi thẳng API | PARAM_INVALID | "Tham số không hợp lệ"; không trả dữ liệu |
| `HotelId` ngoài tập đã gán | HOTEL_FORBIDDEN | "Bạn không có quyền xem dữ liệu của khách sạn này."; không trả dữ liệu |
| Mã loại phòng của khách sạn khác | NOT_FOUND | "Không tìm thấy dữ liệu." cho cả yêu cầu; không bỏ riêng mã sai |
| Không có phòng-đơn trong kỳ | (không lỗi) [đã đổi từ "(rỗng)" theo C15, Q-73] | "Không có dữ liệu trong khoảng đã chọn", hàng Tổng 0, hai số trung bình "-" |
| Truy vấn VW-03 hoặc VW-07 lỗi, quá 60 giây, hoặc tổng các dòng khác hàng Tổng | REPORT_FAILED | "Lỗi tính báo cáo, vui lòng thử lại."; không hiện số nào; Xuất và In khoá |
| Ghi nhật ký thao tác lỗi | LOG_FAILED | "Không ghi được nhật ký thao tác, vui lòng thử lại."; không tạo tệp, không mở bản in |
| Xuất vượt 50,000 dòng hoặc In vượt 2,000 dòng | EXPORT_LIMIT, PRINT_LIMIT [đã đổi từ RESULT_TOO_LARGE theo C15, Q-73] | "Kết quả vượt [trần] dòng, hãy thu hẹp bộ lọc"; không tạo tệp hoặc bản in, không ghi nhật ký |
| Thiếu quyền xuất hoặc in | FORBIDDEN | Từ chối, không ghi nhật ký; người chỉ có quyền xem vẫn xem được |

## Phạm vi dữ liệu & quyền
- Quản lý khách sạn (và Chủ sở hữu, theo luồng phẳng) xem số liệu của MỘT khách sạn mỗi lần, chọn ở ô Khách sạn; không thấy khách sạn ngoài tập đã gán khi lõi đã cấu hình (A-10, INV-05). Giai đoạn 1 mọi người dùng có mọi quyền (D12).
- Quyền theo `Controller/Action` ở SSO (A-09): `Reporting/AverageStayIndex` (xem), `Reporting/AverageStayExport` (xuất), `Reporting/AverageStayPrint` (in) [AI đề xuất tên, chốt ở GĐ 6; tệp luồng không có key nên không có tên quyền ở §3]. Ba mã truy vết SRS (không dùng làm tên quyền): `M15-F16-VIEW`, `M15-F16-EXPORT`, `M15-F16-PRINT`; cả ba `default: deny` (CR-13).
- Báo cáo không có dữ liệu cá nhân của khách (chỉ số đếm theo loại phòng); nhật ký thao tác chỉ ghi ai, khi nào, khoảng ngày, loại phòng và số dòng.

## Tác động bảng
Chức năng chỉ đọc; bảng của module khác đọc QUA khung nhìn của module chủ (BR-M15-005), cột dưới đây là cột mà khung nhìn công bố cho MOD-15.

| Bảng | Thao tác | Cột |
|---|---|---|
| `TimeSystem` | SELECT (qua VW-01) | `HotelId`, `Date` — ngày hệ thống D làm mặc định bộ lọc ngày và giới hạn `Đến ngày` |
| `Hotel` | SELECT (qua VW-07) | `Id`, `Code`, `Name`, `Status`, `Address`, `CompanyReportTitle1`, `CompanyReportTitle2`, `Logo` — ô Khách sạn và tiêu đề tệp Xuất, bản In |
| `RoomType` | SELECT (qua VW-07) | `Id`, `HotelId`, `Code`, `Name`, `Status` — ô Loại phòng và tên loại phòng ở bảng (tra theo `Id`, gồm loại Ngừng sử dụng) |
| `ReservationRoom` | SELECT (qua VW-03, dạng danh sách) | `Id`, `HotelId`, `RoomTypeId`, `Status`, `RentalType`, `CheckInTime`, `CheckOutTime`, cột tính ra `GuestCount` (đếm từ `ReservationRoomCustomer`, xem dòng dưới) — phòng-đơn Checkout của kỳ; không ghi |
| `ReservationRoomCustomer` | SELECT (gián tiếp, qua VW-03) | `ReservationRoomId`, `HotelId` — nguồn của cột tính ra `GuestCount` (số khách đang gán cho phòng-đơn, R-15-16-14); MOD-15 KHÔNG đọc trực tiếp bảng này và không đọc `CustomerId`, giờ vào hay giờ rời của khách; khai `chi-doc` vì `GuestCount` đọc qua VW-03 là kết quả đếm của bảng này [AI đề xuất; C7, Q-73] |
| `adm.Log` (lõi) | INSERT | một dòng cho mỗi lần Xuất hoặc In (khoảng ngày, loại phòng, số dòng; R-15-16-25, R-15-16-26); không có tệp ở `sql-table/` nên không khai ở `tables:` |

Không ghi bảng nghiệp vụ nào, không thêm bảng lưu số liệu báo cáo (BR-M15-004), không dùng `CommandRequest`, `BatchOperation`, không phát hay nhận sự kiện; không có tệp hay bản sao kết quả ở máy chủ.

## Giao diện
[dev duyệt 2026-11-21] (Q-70, theo mặc định: chấp nhận các điểm đề xuất và điểm chung ở decisions.md; A-81) Căn cứ: loại màn, nút và thông báo lấy từ khung FE (`analytics-dashboard` theo mục "Khuôn chuẩn màn XUẤT SỔ / THỐNG KÊ" của `ux/kinds/analytics-dashboard.md`; `ct-field` chọn nhiều, `ct-date-range`; `g-empty-state`, `g-skeleton`, `g-note` trong `fe-ui-catalog.yaml`); nhãn ô, cột, nút, giới hạn và thông điệp lấy từ bảng Hành động và nút, Trường dữ liệu của SRS (`04_F16_so-dem-luu-tru-trung-binh-va-so-khach`) và AC-M15-146…150, 156, 207. **SRS chỉ mô tả bằng chữ (bộ lọc, một bảng, ba nút), không có mockup**, nên bố cục là thiết kế mới của AI (D10); SRS không đòi biểu đồ nên không có. Điểm khung chưa kiểm: nút `In` mở bản xem trước in cho bảng có dòng tiêu đề lặp (chưa thấy tiền lệ in bảng trong khung).

**Màn và luồng.** M1 Báo cáo số đêm lưu trú trung bình và số khách (`analytics-dashboard`, trang, một báo cáo chỉ đọc) → `Xuất Excel` tải tệp `.xlsx` ngay, `In` mở bản xem trước in của trình duyệt. Không có màn thêm, sửa, xoá; không hộp xác nhận (Xuất và In chạy ngay, SRS không có hộp thoại). **Màn xem thông tin (D11):** dòng chỉ có sáu số theo loại phòng, không dữ liệu con, nên không thêm hộp xem một dòng.

**M1 — Báo cáo.** `g-header` tiêu đề trang (UI-15-16-1), hàng lọc, rồi MỘT thẻ báo cáo lấp phần còn lại. Nút `Xuất Excel` và `In` nằm CUỐI hàng lọc, sau `Xem` và `Đặt lại bộ lọc`.

*Hàng lọc* (MỘT hàng flex-wrap, ô cỡ `sm`, rộng theo nội dung):
| Ô (nhãn) | Bắt buộc | Loại ô | Ghi chú |
|---|---|---|---|
| Khách sạn | có | `ct-field` chọn một | đứng đầu hàng; kèm nhãn "Ngừng sử dụng" cạnh tên khách sạn đã ngừng; mặc định theo R-15-16-3 |
| Từ ngày · Đến ngày | có | `ct-date-range` (cùng một hàng) | mặc định đầu tháng chứa D và D; lỗi hiện ngay dưới ô |
| Loại phòng | không | `ct-field` chọn nhiều | liệt kê cả loại Ngừng sử dụng kèm nhãn; trống = mọi loại; về trống khi đổi khách sạn |
Cuối hàng: nút `Xem` (chính; khoá khi chưa chọn khách sạn, chưa có ngày hệ thống hoặc đang chạy), nút icon `Đặt lại bộ lọc` (đưa ô lọc về mặc định, giữ khách sạn đang chọn, không chạy lại), `Xuất Excel`, `In`. Dòng chú thích dưới hàng: "Ngày hệ thống: dd/MM/yyyy · Tối đa 366 ngày · Mỗi lần Xuất hoặc In được ghi nhật ký".

*Thẻ kết quả*: đầu thẻ "Số đêm lưu trú trung bình và số khách" kèm phụ đề "[Từ] – [Đến] · Số liệu lúc dd/MM/yyyy HH:mm · Ngày hệ thống dd/MM/yyyy". Bảng sáu cột theo SRS: Loại phòng · Số phòng-đơn · Tổng số đêm · Số đêm trung bình · Tổng số khách · Số khách trung bình; số căn phải, hai số trung bình hai chữ số thập phân, mẫu số 0 hiện "-"; hàng Tổng ở chân bảng (in đậm). Dưới hàng Tổng: chú thích "Gồm ngày hệ thống chưa đóng: số liệu của ngày [D] là Tạm tính." (chỉ khi khoảng chứa D) và dòng "Phòng-đơn thuê giờ không tính: N". Chân bảng: tổng số dòng khớp; ô chọn 20 · 50 · 100 dòng chỉ hiện khi có hơn 20 dòng.

*Trạng thái*: theo UI-15-16-6 (rỗng, lỗi, đang tải); tooltip của `Xuất Excel` và `In` khi khoá nêu lý do ("Chưa chạy báo cáo", "Báo cáo đang lỗi").

**Hình phác (M1).**
```
 [Số đêm lưu trú trung bình và số khách]                                              [?]
 Khách sạn [Khách sạn A v]  Từ ngày [01/11/2026] Đến ngày [14/11/2026]  Loại phòng [Tất cả v]
 [Xem] [Đặt lại] [Xuất Excel] [In]
 Ngày hệ thống 14/11/2026 · Tối đa 366 ngày · Mỗi lần Xuất hoặc In được ghi nhật ký
 +-- Số đêm lưu trú trung bình và số khách · 01/11 – 14/11/2026 · Số liệu lúc 14/11/2026 09:30 --+
 | Loại phòng | Số phòng-đơn | Tổng số đêm | Số đêm TB | Tổng số khách | Số khách TB |
 | Deluxe     |            2 |           4 |      2.00 |             6 |        3.00 |
 | Standard   |            1 |           5 |      5.00 |             1 |        1.00 |
 | Tổng       |            3 |           9 |      3.00 |             7 |        2.33 |
 | Gồm ngày hệ thống chưa đóng: số liệu của ngày 14/11/2026 là Tạm tính.                  |
 | Phòng-đơn thuê giờ không tính: 2                                  Tổng số dòng: 2      |
 +----------------------------------------------------------------------------------------+
```

**Điểm cần dev quyết**
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-15-16-1 | **Điểm chung của báo cáo MOD-15 — loại màn và bố cục.** Trang `analytics-dashboard` theo khuôn "xuất sổ / thống kê" (`g-header` tiêu đề trang, một hàng lọc, rồi thẻ báo cáo lấp phần còn lại); mỗi báo cáo là MỘT trang riêng, mỗi trang một mục menu dưới nhóm "Báo cáo"; chưa kiểm bằng lượt sinh thật | `list` (máy bảng đầy đủ, lọc ở tiêu đề cột): quen thuộc nhưng báo cáo cần tham số chạy (khách sạn, kỳ…) nên khó khớp; hoặc gom 19 báo cáo vào một trang có hàng tab (luật U21): hàng tab quá dài |
| UI-15-16-2 | **Điểm chung của báo cáo MOD-15 — bộ lọc khách sạn và ngày.** MỘT hàng lọc flex-wrap, ô cỡ `sm`: ô Khách sạn (`ct-field` chọn một, bắt buộc, đứng đầu hàng), Từ ngày và Đến ngày (`ct-date-range`, cùng một hàng), các ô riêng của báo cáo, rồi nút `Xem` (chính) và nút icon `Đặt lại bộ lọc` (giữ khách sạn); lỗi bộ lọc hiện ngay dưới ô khi bấm `Xem` | Hai ô `ct-date` rời: dễ chọn lệch cặp ngày |
| UI-15-16-3 | **Điểm chung của báo cáo MOD-15 — chạy báo cáo.** Mở màn KHÔNG tự chạy (C13, `analytics-dashboard`): vùng kết quả hiện `g-empty-state` "Chọn khách sạn và bộ lọc rồi bấm Xem"; chỉ bấm `Xem` mới chạy, đổi ô lọc không chạy; `Xem` khoá khi chưa chọn khách sạn, khách sạn chưa có ngày hệ thống hoặc đang chạy; lúc chạy giữ dữ liệu cũ kèm vạch tiến trình và quá 10 giây thêm chữ "Đang tính báo cáo…" [AI đề xuất, Q-73] | Tự chạy một lần khi mở màn nếu đã có khách sạn: nhanh hơn nhưng báo cáo nặng đọc nhiều trang mỗi lần mở màn; hoặc chạy ngay khi đổi ô (bỏ nút `Xem`): mỗi lần đổi ô là một truy vấn tới 366 ngày |
| UI-15-16-4 | **Điểm chung của báo cáo MOD-15 — Xuất.** Nút `Xuất Excel` (`outlined`, giữ chữ, cuối hàng lọc) chạy ngay, không hộp thoại; ẩn khi không có quyền EXPORT; khoá khi chưa chạy, đang lỗi hoặc đang xử lý (tooltip nêu lý do); toast "Đang tạo tệp…" rồi tải tệp `.xlsx`; vượt 50,000 dòng thì dải `g-note` "Kết quả vượt 50,000 dòng, hãy thu hẹp bộ lọc" | Nút luôn bấm được và báo lỗi khi bấm: thêm một lượt gọi máy chủ không tạo tệp; hộp xác nhận trước khi xuất vì có ghi nhật ký: thêm một bước cho thao tác thường dùng |
| UI-15-16-5 | **Điểm chung của báo cáo MOD-15 — In.** Nút `In` (`outlined`, giữ chữ, cạnh `Xuất Excel`, ẩn khi không có quyền PRINT) dựng khung in riêng (`@media print`; đầu in: tên, địa chỉ, logo, tiêu đề hai dòng của khách sạn; tên báo cáo, bộ lọc, "Số liệu lúc", người thực hiện; đủ các dòng khớp bộ lọc; dòng tiêu đề bảng lặp mỗi trang) rồi gọi `window.print()` mở bản xem trước in của trình duyệt; trần 2,000 dòng, vượt trần thì dải `g-note` "Kết quả vượt 2,000 dòng, hãy thu hẹp bộ lọc"; khoá như `Xuất Excel`; chưa kiểm khung có khuôn in bảng nhiều trang | In chính màn hình bằng kiểu in: đơn giản nhưng chỉ in trang đang xem, trái BR-M15-014; bỏ nút `In` và dùng tệp Excel |
| UI-15-16-6 | **Điểm chung của báo cáo MOD-15 — trạng thái rỗng, lỗi, đang tải.** Chưa chọn khách sạn hoặc chưa bấm `Xem`: `g-empty-state` "Chọn khách sạn và bộ lọc rồi bấm Xem"; đang tải: `g-skeleton` lần đầu, giữ dữ liệu cũ kèm vạch tiến trình khi đổi trang, quá 10 giây thêm chữ "Đang tính báo cáo…"; không có dòng: bảng rỗng kèm "Không có dữ liệu trong khoảng đã chọn" và hàng Tổng 0; lỗi hoặc quá 60 giây: `g-error-state` "Lỗi tính báo cáo, vui lòng thử lại." kèm nút `Thử lại`, KHÔNG hiện số nào (kể cả tổng một phần), `Xuất Excel` và `In` khoá; báo vượt trần Xuất hoặc In: dải `g-note` phía trên bảng, không thay bảng | Tải riêng từng khối với trạng thái riêng (một khối lỗi không làm sập khối khác): không dùng vì SRS cấm hiện số một phần |
| UI-15-16-7 | **Điểm chung của báo cáo MOD-15 — phân trang và hàng Tổng.** Bảng phân trang ở máy chủ 20 / 50 / 100 (mặc định 50) kèm tổng số dòng khớp (ô chọn số dòng chỉ hiện khi có hơn 20 dòng); hàng Tổng nằm ở chân bảng, in đậm, tính trên TOÀN BỘ kết quả của bộ lọc, không chỉ trang đang xem (R-15-16-16, R-15-16-22); số trung bình hai chữ số thập phân, mẫu số 0 hiện "-" | Hàng Tổng chỉ tính trang đang xem: lệch BR-M15-007 và R-15-16-22; luôn hiện ô chọn số dòng: thừa vì mỗi loại phòng một dòng |
| UI-15-16-8 | Hai chú thích của kỳ (Tạm tính khi khoảng chứa D; "Phòng-đơn thuê giờ không tính: N") đặt DƯỚI hàng Tổng, trong cùng thẻ, chữ phụ cỡ nhỏ | Dải `g-note` phía trên bảng: dễ thấy hơn nhưng đẩy bảng xuống và lặp lại mỗi lần xem dù người dùng đã biết |
| UI-15-16-9 | Chỉ bảng số, KHÔNG biểu đồ (SRS không đòi; mỗi loại phòng chỉ vài dòng, người xem so sánh bằng số) | Thêm biểu đồ cột Số đêm trung bình theo loại phòng (ngx-echarts, trả lời đúng một câu hỏi "loại phòng nào ở lâu nhất"): trực quan hơn nhưng thêm công việc và phải khớp với bảng |
| UI-15-16-10 | Ô Loại phòng chọn nhiều, liệt kê cả loại Ngừng sử dụng kèm nhãn (xem báo cáo của dữ liệu cũ); chọn nhiều loại thì máy chủ đọc VW-03 mỗi loại một lần rồi cộng | Ô chọn MỘT loại (hoặc tất cả): đơn giản hơn, ít lần đọc hơn nhưng không xem được hai loại cùng lúc |
| UI-15-16-11 | Hai số trung bình hiện hai chữ số thập phân ngay cạnh tổng tương ứng; hàng Tổng in đậm; mẫu số 0 hiện "-" | Ẩn hai cột Tổng, chỉ hiện hai số trung bình: gọn hơn nhưng mất số liệu để kế toán tự kiểm lại công thức (SRS đòi viết tường minh) |
| UI-15-16-12 | Không có nút `Lịch sử` của lõi ở đầu trang (báo cáo chỉ đọc; SRS không nêu) | Thêm `Lịch sử` mở nhật ký lõi lọc theo báo cáo để Quản lý xem ai đã xuất hoặc in khi nào: hữu ích kiểm soát nhưng cần quyền xem nhật ký của lõi |

## Còn mở
- Giao diện: dev đã duyệt theo mặc định ngày 2026-11-21 (A-81); chưa duyệt thì không tự chốt mười hai điểm UI-15-16-1…12 (UI-15-16-1…7 là điểm chung của mọi báo cáo MOD-15, nên duyệt cùng nhau).
- Đã sửa theo soát chéo: bộ mã lỗi chung MOD-15 (C15: `DATE_REQUIRED` tách khỏi `DATE_INVALID`, `EXPORT_LIMIT` và `PRINT_LIMIT` thay `RESULT_TOO_LARGE`, "(không lỗi)" thay "(rỗng)"); khai `ReservationRoomCustomer` `chi-doc` cho cột tính ra `GuestCount`; giao diện đổi sang bảy điểm chung (M2): nhãn nút `Xuất Excel`, khung in riêng và `window.print()`, lỗi tính hiện `g-error-state`, chữ chờ sau 10 giây, điểm riêng đánh số lại từ UI-15-16-8.
- OQ-M15-033 (SRS, chờ quản lý khách sạn xác nhận, phần (d) và (f)): số đêm trung bình tính phòng-đơn Checkout thuê ngày theo ngày trả, KỂ CẢ phòng-đơn 0 đêm và 0 khách trong mẫu số; Số khách trung bình dùng `GuestCount` là số khách đang gán lúc xem (khách đã gỡ không tính). Đang dùng đúng như R-15-16-12 và R-15-16-14.
- OQ-M15-021 (SRS, hằng số giao diện): trần Xuất 50,000 dòng, trần In 2,000 dòng, ngưỡng 10 giây ở ba lần chạy liên tiếp để thêm bảng đệm và 60 giây là thời gian tối đa một lần Xem hoặc Xuất. Đang dùng đúng các số này (R-15-16-20, R-15-16-23); đổi khi đo thực tế.
- Hiệu năng (không sửa, để biết): VW-03 lọc theo khoảng ngày trả chưa có chỉ mục bắt đầu bằng `HotelId` (chỉ mục hiện có đặt `RoomId` ở giữa); theo BR-M15-004 chưa đo thì KHÔNG thêm, khi đo vượt ngưỡng thì thêm bằng script `migrate` ở tệp bảng `ReservationRoom` của module chủ (xem `qs-MOD-15` mục 3.2 số 3).
- Dựa vào khung nhìn của module khác: VW-01 (MOD-11), VW-03 (MOD-06), VW-07 (MOD-02) là hợp đồng của module chủ; `GuestCount` là cột TÍNH RA do khung nhìn VW-03 công bố (đã ghi ở đầu `ReservationRoom.sql`), không có cột lưu; VW-03 đếm nó từ các dòng khách của phòng-đơn nên `ReservationRoomCustomer` khai `chi-doc` ở `tables:` và ở "Tác động bảng" [AI đề xuất; C7, A-81].
- [AI đề xuất]: tên quyền `Reporting/AverageStay*`, các mã lỗi, mốc "Số liệu lúc" của báo cáo không đọc VW-05 (R-15-16-22) và việc Chủ sở hữu dùng theo luồng phẳng (R-15-16-1); GĐ 6 chốt. Nhật ký không chứa dữ liệu cá nhân là [AI đề xuất] theo A-81 điểm 1.
