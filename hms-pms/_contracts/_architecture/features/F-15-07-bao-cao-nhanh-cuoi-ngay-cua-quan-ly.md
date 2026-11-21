---
id: F-15-07
name: Báo cáo nhanh cuối ngày của quản lý (Daily Flash)
module: Reporting
module_no: 15
actor: QUAN_LY — Quản lý khách sạn
trang_thai: de-xuat
ma: chua-sinh
sources: [16_NEW_BusinessFlow §2.13 §4, doc/modules/MOD-15_bao-cao-dashboard/04_F07_bao-cao-nhanh-cuoi-ngay-cua-quan-ly.md, doc/modules/MOD-15_bao-cao-dashboard/01_quy-tac-chung.md, doc/modules/MOD-15_bao-cao-dashboard/05_du-lieu.md, doc/modules/MOD-15_bao-cao-dashboard/06_tich-hop.md, doc/modules/MOD-15_bao-cao-dashboard/07_nghiem-thu_F07.md, A-09, A-10, A-54, A-67, A-74, Q-70, BR-M15-001, BR-M15-003, BR-M15-004, BR-M15-005, BR-M15-006, BR-M15-007, BR-M15-008, BR-M15-009, BR-M15-010, BR-M15-011, BR-M15-012, BR-M15-013, BR-M15-014, BR-M15-016, BR-M15-059, BR-M15-060, BR-M15-061, BR-M15-062, BR-M15-063, BR-M15-064, BR-M15-065, OQ-M15-021, OQ-M15-033, OQ-M15-053, OQ-M15-055, OQ-M15-056]
tables:
  - sql-table/TimeSystem.sql | chi-doc
  - sql-table/Hotel.sql | chi-doc
  - sql-table/Room.sql | chi-doc
  - sql-table/RoomBlock.sql | chi-doc
  - sql-table/ReservationRoom.sql | chi-doc
  - sql-table/ReservationRoomCustomer.sql | chi-doc
  - sql-table/NightAuditLog.sql | chi-doc
  - sql-table/NightAuditAvailability.sql | chi-doc
  - sql-table/Transaction.sql | chi-doc
  - sql-table/Service.sql | chi-doc
  - sql-table/ServiceType.sql | chi-doc
  - sql-table/HotelServiceBinding.sql | chi-doc
enums: [EReservationRoomStatus, ERentalType, ENightAuditAction, EServiceNature, EBindingCode]
open: [Q-70, OQ-M15-021, OQ-M15-033, OQ-M15-053, OQ-M15-055, OQ-M15-056]
---

# F-15-07 — Báo cáo nhanh cuối ngày của quản lý (Daily Flash)

## Mục tiêu
Cho Quản lý khách sạn và Chủ sở hữu xem trên MỘT trang các chỉ số chính của MỘT ngày kinh doanh ở MỘT khách sạn: công suất, ADR, RevPAR, tổng doanh thu (tiền cuối khách phải thanh toán, `Total`) kèm dòng phụ Doanh thu thuần, Phí dịch vụ và Thuế, số phòng và số khách đến và đi, năm dịch vụ bán chạy nhất. Báo cáo dùng sau khi đóng ngày để nắm kết quả ngày mà không phải mở từng báo cáo; In vừa một trang giấy khổ dọc.

Chức năng thuộc luồng 13 "Xem dữ liệu" (tệp luồng `16_NEW_BusinessFlow.md` mục 2.13 và §4, A-54): chỉ đọc, KHÔNG phải key quy trình, không đổi trạng thái hồ sơ nào. MOD-15 không có bảng riêng (BR-M15-004, A-74): mọi số liệu đọc qua khung nhìn VW của module chủ. Xuất và In ghi nhật ký thao tác của lõi (BR-M15-013); Xem không ghi gì.

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO; khách sạn thuộc tập khách sạn được gán nếu lõi đã cấu hình (INV-05); luồng phẳng giai đoạn 1 nên vai trò quản trị có mọi quyền (A-09, D12).
- Khách sạn đã có dòng `TimeSystem` (ngày hệ thống D, VW-01); chưa có thì Xem khoá (R-15-07-5).
- Ô Khách sạn đã chọn; client gửi `HotelId` trong mỗi request (A-10).
- Bảng đã có (đọc qua VW): `TimeSystem`, `Hotel`, `Room`, `RoomBlock`, `ReservationRoom`, `ReservationRoomCustomer`, `NightAuditLog`, `NightAuditAvailability`, `Transaction`, `Service`, `ServiceType`, `HotelServiceBinding`. Số phòng khả dụng của ngày chưa chốt (VW-02) là khung nhìn tính từ `ReservationRoom`, `Room`, `RoomBlock` của MOD-06, không phải bảng.

## Luồng chính
1. Người dùng mở màn: giao diện hiện hàng lọc; ô Khách sạn tự chọn theo R-15-07-2, chưa chọn được thì báo cáo chưa chạy. Có khách sạn thì máy chủ đọc D (VW-01) và đọc VW-14 để xác định ngày kinh doanh mặc định (R-15-07-6).
2. Người dùng chọn khách sạn, chỉnh Ngày kinh doanh rồi bấm Xem. Giao diện kiểm ô ngày (R-15-07-6); sai thì báo dưới ô và không gửi.
3. Máy chủ kiểm lại tham số, đối chiếu `HotelId` với tập đã gán (R-15-07-3), xác định trạng thái số liệu Đã chốt, Tạm tính hoặc Chưa có số chốt (R-15-07-7).
4. Máy chủ tính khối Công suất: Phòng khả dụng từ VW-14 hoặc VW-02, Phòng bán từ VW-03 dạng đếm nhóm theo đêm (một truy vấn logic) (R-15-07-9, R-15-07-10).
5. Máy chủ đọc VW-05 dạng tổng gom cho đúng ngày X (đọc mọi trang rồi cộng dồn), giữ nhóm Revenue và phân theo `BindingCode` đã chép vào giao dịch; đọc VW-07 lấy tên dịch vụ và loại dịch vụ; tính Doanh thu phòng, ADR, RevPAR, khối Doanh thu và Top 5 (R-15-07-11 đến R-15-07-15, R-15-07-19 đến R-15-07-21).
6. Máy chủ đọc VW-03 dạng đếm nhóm theo ngày nhận cho Phòng đến, dạng danh sách lọc `StatusDateSystem` cho Phòng đi, rồi VW-21 theo lô tối đa 100 `ReservationRoomId` để đếm khách (R-15-07-16 đến R-15-07-18).
7. Máy chủ kiểm ba số "trong đó" cộng bằng Tổng doanh thu (sai: lỗi) và ba số phụ cộng bằng Tổng doanh thu (lệch: dải cảnh báo), rồi trả trang báo cáo kèm "Số liệu lúc" và ngày hệ thống D. Lỗi hoặc quá 60 giây ở bất kỳ truy vấn nào: hiện "Lỗi tính báo cáo, vui lòng thử lại." và KHÔNG hiện số nào (R-15-07-23).
8. Xuất hoặc In: máy chủ chạy lại truy vấn với đúng bộ lọc của lần Xem gần nhất, ghi nhật ký thao tác của lõi rồi mới tạo tệp `.xlsx` (một trang tính) hoặc mở bản xem trước in (một trang khổ dọc) (R-15-07-25 đến R-15-07-27).

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-15-07-1 | Chức năng chỉ đọc: KHÔNG ghi dữ liệu nghiệp vụ, KHÔNG gọi lệnh ghi, KHÔNG nhận hay phát sự kiện, KHÔNG có bảng riêng; một lần Xem, Xuất hoặc In không tạo, sửa, xoá bản ghi nào của PMS. Chức năng không thuộc key nên KHÔNG dùng enum `EProcessLogAction`. | BR-M15-004, A-54, A-74 |
| R-15-07-2 | Mỗi lần xem tính đúng MỘT khách sạn, chọn ở ô Khách sạn (bắt buộc), KHÔNG cộng gộp hai khách sạn. Mặc định: tập khách sạn xem được chỉ có một thì tự chọn; không thì khách sạn chọn gần nhất ở một báo cáo bất kỳ trong cùng phiên, miễn còn thuộc tập; chưa có thì để trống và chưa chạy. Danh sách gồm cả khách sạn Ngừng sử dụng (nhãn "Ngừng sử dụng"). Khi đổi khách sạn, ô Ngày kinh doanh về mặc định theo D của khách sạn mới. | BR-M15-001, BR-M15-002, A-10 |
| R-15-07-3 | Máy chủ chặn truy cập chéo khách sạn ở mọi yêu cầu, kể cả gọi thẳng API: `HotelId` ngoài tập đã gán cho người dùng thì từ chối "Bạn không có quyền xem dữ liệu của khách sạn này." và KHÔNG trả dữ liệu. Báo cáo này không mang mã bản ghi nào khác trong yêu cầu nên không có trường hợp "Không tìm thấy dữ liệu." Ẩn nút ở giao diện không thay được việc chặn này. | BR-M15-003, DC-02, INV-05, INV-16, A-10 |
| R-15-07-4 | Dữ liệu của module khác chỉ đọc qua khung nhìn do module chủ công bố: VW-01 (ngày hệ thống), VW-02 (khả dụng phòng của ngày chưa chốt), VW-03 (phòng-đơn), VW-05 (sổ giao dịch), VW-07 (khách sạn, dịch vụ, loại dịch vụ, `HotelServiceBinding`, tiêu đề Xuất và In), VW-14 (nhật ký đóng ngày và số phòng khả dụng chốt lúc đóng), VW-21 (khách của phòng-đơn). KHÔNG đọc bảng nội bộ của module khác; KHÔNG tự tính tồn phòng (khả dụng chỉ lấy từ VW-02 và số chốt VW-14). | BR-M15-005, CR-01 |
| R-15-07-5 | Ngày hệ thống D của khách sạn đọc từ VW-01 và dùng cho mọi giá trị mặc định và phép so sánh theo ngày, không dùng ngày đồng hồ. Khách sạn chưa có ngày hệ thống: hiện "Khách sạn chưa có ngày hệ thống" và khoá nút Xem. Giờ hiển thị theo giờ Việt Nam UTC+7. | BR-M15-006, DC-01 |
| R-15-07-6 | Báo cáo tính cho đúng MỘT ngày kinh doanh X, X KHÔNG lớn hơn D. Giá trị mặc định là ngày liền trước D nếu VW-14 có dòng `NightAuditLog` loại Close (`Action` 0) của ngày đó (báo cáo dùng sau Night Audit); nếu không có thì mặc định là D. Dòng Reopen (`Action` 1) và dòng SetDate (`Action` 2) KHÔNG làm ngày thành ngày đã đóng. Người dùng chọn ngày khác được. Giao diện kiểm theo thứ tự: ô trống hoặc xoá trắng thì lấy mặc định; sai định dạng "Ngày không hợp lệ"; lớn hơn D "Ngày không được lớn hơn ngày hệ thống [D]". Máy chủ kiểm lại cùng điều kiện và cùng thông điệp. | BR-M15-059, BR-M15-006, XF-31 |
| R-15-07-7 | Nhãn Trạng thái số liệu: X nhỏ hơn D mà VW-14 có dòng Close của X thì "Đã chốt" (ngày đã đóng, giao dịch của ngày không huỷ được, INV-12); X nhỏ hơn D không có dòng Close (ngày bị bỏ qua khi sửa ngày hệ thống, hoặc đóng trước bản có số chốt) thì "Chưa có số chốt" kèm "Ngày này không có dòng đóng ngày, số liệu tính theo cấu hình hiện có."; X bằng D thì "Tạm tính" kèm "Ngày chưa đóng, số liệu có thể đổi tới khi đóng ngày." Mọi số liệu của trang tính cho đúng ngày X, không cộng dồn ngày khác. [AI đề xuất] ngày đã mở lại chưa đóng lại (dòng Close hoặc Reopen có `Id` lớn nhất của X là Reopen) hiện "Tạm tính" kèm "Ngày đã mở lại, chưa đóng lại, số liệu có thể đổi tới khi đóng lại." cùng nghĩa với F-15-08. | BR-M15-060, INV-12, XF-13, SM-03 |
| R-15-07-8 | Số liệu tiền của ngày đã đóng KHÔNG đổi giữa các lần xem, trừ khi ngày được mở lại: giao dịch của ngày đã đóng không huỷ được (INV-12), sổ cái chỉ ghi thêm (INV-01); giao dịch điều chỉnh sau đóng ngày mang ngày hệ thống lúc ghi nên nằm trong báo cáo của ngày ghi, không nằm trong ngày đã đóng. | BR-M15-060, INV-01, INV-12, XF-22 |
| R-15-07-9 | Phòng khả dụng của ngày X là tổng theo loại phòng, lấy theo hai nguồn. (1) X nhỏ hơn D và dòng Close có `Id` lớn nhất của X trong VW-14 có dòng lưu của loại phòng đó: lấy `AvailableRooms` đã chốt (loại phòng không có dòng lưu của một ngày đã có dòng lưu thì tính 0). (2) Các trường hợp còn lại (X bằng D chưa đóng, ngày đã đóng chưa có dòng lưu, ngày đã mở lại chưa đóng lại): lấy `TotalRooms` của VW-02 cho khoảng một đêm [X, X+1). Phòng bị khoá hiệu lực và phòng ngừng sử dụng bị loại khỏi mẫu số, chỉ tính phòng thuộc khu vực cho thuê phòng (Hotel, 0). Đổi cấu hình phòng sau khi đóng ngày KHÔNG đổi Phòng khả dụng của ngày đã có dòng lưu. | BR-M15-061, OQ-M15-006, OQ-M15-011, XF-13 |
| R-15-07-10 | Phòng bán của ngày X là số phòng-đơn trong VW-03 có `RentalType` Day (0), `Status` Checkin (3) hoặc Checkout (4), ngày của `CheckInTime` không sau X và X nhỏ hơn ngày của `CheckOutTime`; Booked chưa đến KHÔNG tính; thuê giờ không nằm trong Phòng bán, ADR, RevPAR hay Công suất; giá trị trạng thái chưa khai nhóm thì KHÔNG đếm (từ chối an toàn). Đọc VW-03 dạng đếm nhóm theo (ngày, loại phòng, `RentalType`, `Status`) cho khoảng một đêm, là MỘT truy vấn logic (đọc mọi trang rồi cộng dồn). Công suất bằng Phòng bán chia Phòng khả dụng nhân 100, một chữ số thập phân; mẫu số bằng 0 thì hiển thị "-". | BR-M15-061, BR-M15-007, OQ-M15-003, OQ-M15-005, OQ-M15-055, CR-11 |
| R-15-07-11 | Doanh thu phòng là tổng `Total` (đã gồm thuế và phí dịch vụ, D83) của giao dịch `Nature` Revenue có `DateSystem` bằng X và `BindingCode` đã chép vào giao dịch là `ROOM_DAY`, `EAL_IN` hoặc `EAL_OUT`. ADR bằng Doanh thu phòng chia Phòng bán; RevPAR bằng Doanh thu phòng chia Phòng khả dụng; tính một lần từ các tổng chưa làm tròn, làm tròn nửa lên về đồng nguyên chỉ khi hiển thị; mẫu số bằng 0 thì hiển thị "-". Danh sách ba mã gán tính vào Doanh thu phòng viết cố định trong module; mã gán mới thêm theo CF-01 muốn vào Doanh thu phòng phải sửa MOD-15. | BR-M15-061, BR-M15-009, OQ-M15-004, CF-01, D83 |
| R-15-07-12 | Khách sạn chưa gán dịch vụ cho `ROOM_DAY` (đọc `HotelServiceBinding` qua VW-07) mà ngày X có Phòng bán thì hiện cảnh báo "Khách sạn chưa cấu hình dịch vụ tiền phòng theo ngày"; Doanh thu phòng, ADR và RevPAR hiện "-", còn Phòng bán vẫn hiện số. Từ hợp đồng 0.4.46 Check-in thuê ngày bị chặn khi chưa gán nên cảnh báo chỉ còn gặp với dữ liệu cũ. | BR-M15-061, BR-M15-029, L1 H-05 |
| R-15-07-13 | Số chính của khối Doanh thu là Tổng doanh thu, bằng tổng `Total` (tiền cuối khách phải thanh toán, D83) của mọi giao dịch `Nature` Revenue có `DateSystem` bằng X; cặp huỷ gốc và đảo dấu tự triệt tiêu; KHÔNG lọc theo `Page`. Mọi cột là tổng các cột đã lưu của giao dịch, KHÔNG làm tròn lại, KHÔNG tính lại bằng công thức DC-04, KHÔNG dùng `TaxRate`, `ServiceRate` hay giá hiện hành để tính tiền. | BR-M15-062, BR-M15-009, XF-20, DC-05, D83 |
| R-15-07-14 | Dòng "trong đó" chia Tổng doanh thu làm ba: Tiền phòng (giao dịch mang `BindingCode` `ROOM_DAY`, `EAL_IN`, `EAL_OUT`), Thuê giờ (`ROOM_HOUR`), Dịch vụ khác (các giao dịch còn lại); ba số cộng lại bằng Tổng doanh thu, sai thì báo lỗi theo R-15-07-23 (phép kiểm cộng, không hiện số sai). | BR-M15-062, BR-M15-011 |
| R-15-07-15 | Dòng phụ "Trong đó phụ" hiện Doanh thu thuần (tổng `TotalFirstTax`), Phí dịch vụ (tổng `TotalService`), Thuế (tổng `TotalTax`) cho người cần đối chiếu thuế; ba số thường cộng lại bằng Tổng doanh thu và KHÔNG bao giờ là số chính. Ba số phụ lệch Tổng doanh thu vì dữ liệu gốc (dữ liệu chuyển từ hệ thống cũ lệch một đồng): KHÔNG chặn, vẫn hiện số kèm dải cảnh báo "Doanh thu thuần, Phí dịch vụ và Thuế cộng lại lệch Tổng doanh thu [n] đồng, xem Doanh thu theo nhóm dịch vụ để tìm nhóm lệch"; dải có trong tệp Xuất và bản In; máy chủ ghi nhật ký máy chủ (không phải nhật ký thao tác của lõi) bộ lọc và tối đa 20 nhóm gây lệch. | BR-M15-062, BR-M15-011, OQ-M15-053 |
| R-15-07-16 | Phòng đến là số phòng-đơn trong VW-03, mọi `RentalType`, có `Status` Checkin (3) hoặc Checkout (4) và ngày của `CheckInTime` bằng X; đọc VW-03 dạng đếm nhóm theo ngày nhận cho khoảng một ngày X, mỗi phòng-đơn đếm đúng một lần, cộng các nhóm Checkin và Checkout của mọi `RentalType` và loại phòng. Phòng đi là số phòng-đơn `Status` Checkout (4) có ngày của `StatusDateSystem` (ngày bấm Check-out) bằng X, KHÔNG dùng `CheckOutTime` (ngày trả của phòng-đơn rời sớm đã bị cắt, phòng-đơn trả muộn có ngày trả khác ngày bấm); đọc VW-03 dạng danh sách lọc khoảng `StatusDateSystem` bằng X và `Status` Checkout, lấy phần đếm theo trạng thái. KHÔNG dùng dạng đếm theo đêm của R-15-07-10 cho hai số này. | BR-M15-063, D79, D92, OQ-M15-055 |
| R-15-07-17 | Khách đến là số khách khác nhau (theo mã khách) của các phòng-đơn của Phòng đến; Khách đi là số khách khác nhau của các phòng-đơn của Phòng đi; mỗi khách đếm một lần dù có ở nhiều phòng-đơn. Cách đọc: VW-03 dạng danh sách lọc khoảng ngày nhận bằng X (khách đến) hoặc khoảng `StatusDateSystem` bằng X (khách đi) và `Status` của Phòng đến hoặc Phòng đi để lấy `ReservationRoomId`, rồi VW-21 lọc theo danh sách từ 1 đến 100 `ReservationRoomId` mỗi lần (mỗi lô không quá 100 mã, lô rỗng thì không gọi). Phòng-đơn chưa gán khách không đóng góp vào số khách. | BR-M15-063, D79 |
| R-15-07-18 | Khách của phòng-đơn tại ngày X (định nghĩa dùng chung của F-15-06, F-15-07 và F-15-14) là dòng VW-21 của phòng-đơn có ngày của giờ vào riêng (`CheckInTime` của khách, trống thì lấy của phòng-đơn) không sau X và ngày của giờ rời riêng (`CheckOutTime` của khách, trống thì lấy của phòng-đơn) không trước X; khách đã gỡ khỏi phòng-đơn trước ngày X không tính, khách gỡ trong ngày X vẫn tính. Mặc định đang dùng của SRS, chờ quản lý khách sạn xác nhận. | BR-M15-063, OQ-M15-033 |
| R-15-07-19 | Top 5 dịch vụ là năm dịch vụ có tổng `Total` lớn nhất trong ngày X, gộp theo `ServiceId` các giao dịch `Nature` Revenue có `DateSystem` bằng X, loại các giao dịch mang `BindingCode` `ROOM_DAY`, `EAL_IN`, `EAL_OUT`, `ROOM_HOUR` và `CANCEL_FEE` (phí huỷ không phải dịch vụ bán). Thứ tự: tổng `Total` giảm dần, bằng nhau thì `Service.Code` tăng dần. Mỗi dòng hiện tên dịch vụ (đọc theo `ServiceId` qua VW-07, kể cả dịch vụ Ngừng sử dụng), tổng `Quantity` và tổng `Total` (KHÔNG xếp theo `TotalFirstTax`). Dịch vụ có tổng nhỏ hơn hoặc bằng 0 không vào bảng; ít hơn năm dịch vụ thì hiện đúng số có. Con số 5 là hằng số giao diện, không phải cấu hình khách sạn. | BR-M15-064, BR-M15-007, BR-M15-015, OQ-M15-009, D83 |
| R-15-07-20 | Tổng tiền theo ngày và dịch vụ đọc VW-05 dạng tổng gom theo (`DateSystem`, `ServiceId`, `BindingCode`, `Nature`, `IsDiscountTrans`, `TaxRate`, `CreatedUser`) cho đúng ngày X: MỘT truy vấn logic, máy chủ đọc lần lượt mọi trang theo thứ tự cố định, cộng dồn vào bộ đếm của báo cáo rồi bỏ trang, KHÔNG tải từng giao dịch về, chỉ hiện số khi đã đọc xong mọi trang. | BR-M15-007, D89, OQ-M15-040 |
| R-15-07-21 | Đọc nhất quán: X nhỏ hơn D (chỉ ngày đã qua) thì lần đọc VW-05 đầu tiên không truyền `ReadMark` và nhận mốc về, các lần đọc VW-05 sau truyền lại ĐÚNG mốc đó; mốc không lưu ở máy chủ, mỗi lần Xem (và mỗi lần chạy lại của Xuất, In) lấy mốc mới; `ReadMark` không hợp lệ bị VW-05 từ chối và báo như một truy vấn lỗi. X bằng D thì đọc LẶP không truyền mốc: mỗi lượt đọc lại toàn bộ, so số dòng giao dịch và từng tổng tiền với lượt liền trước, hai lượt giống nhau thì nhận, tối đa 5 lượt, hết 5 lượt mà vẫn khác thì báo như một truy vấn lỗi. | BR-M15-010, OQ-M15-041, OQ-M15-056 |
| R-15-07-22 | Mọi số tiền là VND, số nguyên đồng, hiển thị có dấu phân cách hàng nghìn (dấu phẩy), không phần thập phân, số âm có dấu trừ; phần trăm làm tròn nửa lên đến một chữ số thập phân (dấu thập phân là dấu chấm). Số suy ra mà mẫu số bằng 0 (ADR, RevPAR, Công suất) hiển thị "-", không hiển thị 0 và không báo lỗi. | BR-M15-008, BR-M15-009, DC-11 |
| R-15-07-23 | Một truy vấn lỗi hoặc quá 60 giây cho một lần Xem hoặc một lần Xuất thì báo cáo hiện "Lỗi tính báo cáo, vui lòng thử lại." và KHÔNG hiện số nào của lần chạy đó, kể cả tổng một phần; hai nút Xuất và In khoá. Phép kiểm cộng sai (ba số "trong đó" khác Tổng doanh thu) cũng báo lỗi này; máy chủ ghi nhật ký máy chủ (không phải nhật ký thao tác của lõi) tên phép kiểm, `HotelId`, bộ lọc. 60 giây là hằng số giao diện. | BR-M15-011, OQ-M15-021 |
| R-15-07-24 | Báo cáo chỉ ĐẾM khách theo mã, KHÔNG hiển thị họ tên, số giấy tờ hay thông tin khách nhập tay theo bill; báo cáo KHÔNG đọc VW-09, VW-18 hay nhóm cột liên hệ và giấy tờ. | BR-M15-012, BR-M15-160, D90, D37 |
| R-15-07-25 | Xuất tạo tệp `.xlsx` MỘT trang tính cùng nội dung và cùng thứ tự với trang báo cáo, dùng đúng bộ lọc (khách sạn, ngày) của lần Xem gần nhất; tiêu đề tệp gồm `CompanyReportTitle1`, `CompanyReportTitle2`, `Name`, `Address`, `Logo` của khách sạn, tên báo cáo, bộ lọc, "Số liệu lúc" và người thực hiện. Số dòng nhỏ cố định nên không chạm trần 50,000 dòng, nhưng quy tắc trần vẫn áp (vượt thì không tạo tệp). | BR-M15-065, BR-M15-014, OQ-M15-021 |
| R-15-07-26 | In mở bản xem trước in của trình duyệt, bố cục vừa đúng MỘT trang giấy khổ dọc, từ trên xuống: tiêu đề khách sạn và ngày kinh doanh kèm trạng thái số liệu; khối Công suất; khối ADR và RevPAR; khối Doanh thu; khối Khách đến và đi; bảng Top 5 dịch vụ; dòng "Số liệu lúc". Dải cảnh báo (nếu có) in ngay dưới tiêu đề. | BR-M15-065, BR-M15-014 |
| R-15-07-27 | Mỗi lần Xuất hoặc In PHẢI sinh MỘT dòng nhật ký thao tác của lõi (`adm.Log`, A-67): người thực hiện, thời điểm, tên báo cáo, khách sạn (`DepartmentId`) và bộ lọc (khách sạn, ngày kinh doanh), ghi TRƯỚC khi tạo tệp hoặc mở bản in. Không ghi được thì KHÔNG tạo tệp, KHÔNG mở bản in và hiện "Không ghi được nhật ký thao tác, vui lòng thử lại."; Xem không ghi nhật ký. Chuỗi hành động nhật ký ("Xuất báo cáo", "In báo cáo") và cách điền `ObjectType`, `ObjectId` là [AI đề xuất]; nhật ký không chứa dữ liệu cá nhân (báo cáo không có). | BR-M15-013, A-67, D14, INV-14 |
| R-15-07-28 | Trang hiện "Số liệu lúc" (ngày giờ UTC+7 của lần đọc VW-05 đầu tiên) và ngày hệ thống D tại thời điểm đó. Xuất và In chạy lại truy vấn nên số của tệp hoặc bản in có thể khác lần Xem nếu dữ liệu đã đổi giữa hai lần; "Số liệu lúc" của tệp ghi đúng mốc của lần chạy lại. | BR-M15-010, BR-M15-014, LF-M15-02 |
| R-15-07-29 | Khối có số dòng cố định nhỏ (báo cáo nhanh cuối ngày, Top 5) KHÔNG phân trang và không có hàng Tổng riêng; khoảng ngày của một lần xem là đúng một ngày nên không áp ràng buộc 366 ngày. | BR-M15-007 |
| R-15-07-30 | Mã hành động SRS (chỉ để truy vết, không dùng làm tên quyền): `M15-F07-VIEW`, `M15-F07-EXPORT`, `M15-F07-PRINT`; chức năng KHÔNG có VIEW_DETAIL. Core chưa cấu hình phân quyền thì mọi nút dùng được (luồng phẳng); MOD-15 không có hành động nhạy cảm. | BR-M15-016, A-09, D12 |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý [AI đề xuất]. Thông điệp theo SRS.

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| `HotelId` ngoài tập khách sạn đã gán cho người dùng | HOTEL_FORBIDDEN [AI đề xuất] | "Bạn không có quyền xem dữ liệu của khách sạn này."; không trả dữ liệu |
| Tham số ngoài miền (cỡ trang, giá trị chọn) | INVALID_PARAMETER [AI đề xuất] | "Tham số không hợp lệ"; không trả dữ liệu |
| Khách sạn chưa có ngày hệ thống | NO_TIME_SYSTEM [AI đề xuất] | "Khách sạn chưa có ngày hệ thống"; khoá nút Xem; không có số liệu |
| Ngày kinh doanh sai định dạng | DATE_INVALID [AI đề xuất] | "Ngày không hợp lệ" dưới ô; không chạy |
| Ngày kinh doanh lớn hơn ngày hệ thống | DATE_AFTER_SYSTEM_DATE [AI đề xuất] | "Ngày không được lớn hơn ngày hệ thống [D]"; không chạy; máy chủ cũng từ chối |
| Ngày không có dòng Close (nhỏ hơn D) | Không phải lỗi | Nhãn "Chưa có số chốt" kèm câu giải thích; số liệu tính theo cấu hình hiện có |
| Chưa gán dịch vụ cho `ROOM_DAY` mà ngày có Phòng bán | Không phải lỗi | Cảnh báo "Khách sạn chưa cấu hình dịch vụ tiền phòng theo ngày"; Doanh thu phòng, ADR, RevPAR hiện "-" |
| Ba số phụ lệch Tổng doanh thu vì dữ liệu gốc | Không phải lỗi | Vẫn hiện số kèm dải cảnh báo "…cộng lại lệch Tổng doanh thu [n] đồng…" |
| Truy vấn lỗi, quá 60 giây, phép kiểm cộng sai, đọc lặp hết 5 lượt vẫn khác | REPORT_FAILED [AI đề xuất] | "Lỗi tính báo cáo, vui lòng thử lại."; không hiện số nào; khoá Xuất và In |
| Lõi không ghi được nhật ký thao tác khi Xuất hoặc In | LOG_FAILED [AI đề xuất] | "Không ghi được nhật ký thao tác, vui lòng thử lại."; không tạo tệp; không mở bản in |
| Người dùng không có quyền xem, xuất hoặc in | FORBIDDEN [AI đề xuất] | Ẩn hoặc khoá nút; gọi thẳng API bị từ chối |

## Phạm vi dữ liệu & quyền
- Người dùng thấy số liệu của MỘT khách sạn và MỘT ngày mỗi lần; không thấy khách sạn khác dù gọi thẳng API (A-10, INV-05). Khi lõi chưa cấu hình phân quyền (luồng phẳng, D12) danh sách khách sạn gồm mọi khách sạn.
- Tác nhân: tệp luồng §4 ghi `QUAN_LY` (người xem chính, chốt ở GĐ 4, A-54); SRS ghi Quản lý khách sạn và Chủ sở hữu. Khớp, không lệch.
- Quyền theo `Controller/Action` ở SSO (A-09), chức năng không thuộc key nên tên quyền chưa có ở tệp luồng; đề xuất `Reporting/DailyFlashIndex` (xem), `Reporting/DailyFlashExport`, `Reporting/DailyFlashPrint` [AI đề xuất]. Mã truy vết SRS (không dùng làm tên quyền): M15-F07-VIEW, M15-F07-EXPORT, M15-F07-PRINT.
- Báo cáo không hiện thông tin cá nhân của khách (R-15-07-24); số liệu tài chính (doanh thu) chỉ hiện cho người có quyền xem báo cáo này.

## Tác động bảng
Chức năng không ghi bảng PMS nào. Mọi truy vấn kèm `HotelId`.

| Bảng | Thao tác | Cột |
|---|---|---|
| `TimeSystem` | SELECT | `HotelId`, `Date` (VW-01: ngày hệ thống D) |
| `Hotel` | SELECT | `Id`, `Code`, `Name`, `Status`, `Address`, `CompanyReportTitle1`, `CompanyReportTitle2`, `Logo` (VW-07: ô Khách sạn, tiêu đề Xuất và In) |
| `NightAuditLog` | SELECT | `Id`, `HotelId`, `Date`, `Action`, `CreatedDate` (VW-14: dòng Close và Reopen của ngày; dòng SetDate bị bỏ qua) |
| `NightAuditAvailability` | SELECT | `NightAuditLogId`, `RoomTypeId`, `AvailableRooms` (VW-14: số phòng khả dụng chốt lúc đóng ngày, ghi cả loại bằng 0) |
| `Room`, `RoomBlock` | SELECT | không đọc trực tiếp: nằm trong `TotalRooms` của VW-02 (phòng ngừng sử dụng, khoá hiệu lực, khu vực cho thuê phòng) |
| `ReservationRoom` | SELECT | `Id`, `HotelId`, `RoomTypeId`, `Status`, `RentalType`, `CheckInTime`, `CheckOutTime`, `StatusDateSystem` (VW-03: dạng đếm nhóm theo đêm, theo ngày nhận, dạng danh sách lọc `StatusDateSystem`) |
| `ReservationRoomCustomer` | SELECT | `ReservationRoomId`, `CustomerId`, `CheckInTime`, `CheckOutTime` (VW-21: đếm khách; không đọc họ tên) |
| `Transaction` | SELECT | `HotelId`, `DateSystem`, `ServiceId`, `BindingCode`, `Nature`, `IsDiscountTrans`, `TaxRate`, `CreatedUser`, `Quantity`, `Total`, `TotalFirstTax`, `TotalService`, `TotalTax` (VW-05 dạng tổng gom, `ReadMark`; không đọc từng giao dịch) |
| `Service`, `ServiceType` | SELECT | `Id`, `HotelId`, `Code`, `Name`, `ServiceTypeId`, `Status`; `ServiceType.Nature` (VW-07: tên dịch vụ của Top 5, thứ tự đồng hạng theo `Code`) |
| `HotelServiceBinding` | SELECT | `HotelId`, `BindingCode`, `ServiceId` (VW-07: chỉ để cảnh báo chưa gán `ROOM_DAY`; doanh thu phòng phân theo `BindingCode` đã chép vào giao dịch) |
| `adm.Log` (lõi) | INSERT | Chỉ khi Xuất hoặc In: người thực hiện, thời điểm, hành động, `ObjectType`, `DepartmentId` (khách sạn), bộ lọc; không ghi khi Xem |

Chức năng KHÔNG đọc `Reservation` (SRS nêu VW-04 ở phần nguồn nhưng không quy tắc nào dùng), `Customer`, `Partner`, `Zone`, `RoomType`.

## Giao diện
[AI đề xuất — chờ dev duyệt, Q-70] Căn cứ: loại màn, cỡ, dải trạng thái, ô số và nút lấy từ khung FE (`analytics-dashboard` trong `fe-ui-catalog.yaml`; `ux/kinds/analytics-dashboard.md` mục Khung chuẩn và Hành vi, `ux/ux-global.md`); ô, khối và thông điệp lấy từ bảng Hành động, Trường dữ liệu, quy tắc BR-M15-059 đến BR-M15-065 của SRS (`04_F07_bao-cao-nhanh-cuoi-ngay-cua-quan-ly`) và AC-M15-061 đến AC-M15-067, 159, 198, 234, 236, 251, 254. **SRS chỉ mô tả bằng chữ, không có mockup** (ngoài thứ tự khối của bản In, BR-M15-065), nên bố cục chi tiết là thiết kế mới của AI (D10). Khung FE chưa có mẫu «một báo cáo một trang in được» và catalog ghi blockKind `status-band` "chỉ ở ops-config-page": chưa kiểm template nào khớp hoàn toàn và chưa kiểm gate (D4); phương án thay thế ở UI-15-07-6 và UI-15-07-7.

**Màn và luồng.** M1 Báo cáo nhanh cuối ngày (TRANG chỉ đọc, `analytics-dashboard` không biểu đồ, nằm trong nhóm menu Báo cáo). Xuất → tải tệp `.xlsx` một trang tính; In → bản xem trước in một trang khổ dọc. Không có hộp thoại, màn thêm, sửa, xoá hay hộp xác nhận; không có màn xem riêng: trang đã là màn xem (D11). Không có lối đi sang báo cáo khác.

**M1 — Màn Báo cáo nhanh cuối ngày.** Đầu trang: tiêu đề "Báo cáo nhanh cuối ngày" kèm tên khách sạn đang chọn; bên phải hai nút `Xuất` và `In` (viền, có chữ), khoá khi báo cáo chưa chạy hoặc đang lỗi (UI-15-07-2, UI-15-07-3). Hàng lọc (MỘT hàng flex-wrap, ô cỡ `sm`): ô **Khách sạn** (chọn một, bắt buộc, kèm "Ngừng sử dụng") · ô **Ngày kinh doanh** (ngày, bắt buộc, không lớn hơn D, mặc định theo R-15-07-6; trống thì lấy mặc định) · nút `Xem` (chính; khoá khi chưa chọn khách sạn, chưa có ngày hệ thống hoặc đang chạy) · nút icon `Đặt lại bộ lọc` (đưa ngày về mặc định, giữ khách sạn) (UI-15-07-1).

Dưới hàng lọc, theo thứ tự (cũng là thứ tự của bản In và của trang tính):
1. **Dải trạng thái số liệu** (`g-status-band`, mảng màu duy nhất của màn): "Đã chốt" (xanh), "Tạm tính" hoặc "Chưa có số chốt" (vàng) kèm câu giải thích của R-15-07-7; bên phải dải: "Số liệu lúc [giờ] · Ngày hệ thống [D]" (UI-15-07-5, UI-15-07-7). Dưới dải: `g-note` cảnh báo khi chưa cấu hình `ROOM_DAY` và khi ba số phụ lệch Tổng doanh thu.
2. **Công suất** (`g-stat-tiles`): Phòng khả dụng · Phòng bán · Công suất (%), mỗi ô kèm đơn vị ("phòng", "%") và ngày.
3. **ADR và RevPAR**: Doanh thu phòng · ADR · RevPAR (VND); ô không tính được hiện "-".
4. **Doanh thu**: ô chính Tổng doanh thu (một ô hero `card-stat`, chữ lớn); hàng "Trong đó" ba ô nhỏ Tiền phòng · Thuê giờ · Dịch vụ khác; hàng chữ phụ "Trong đó phụ": Doanh thu thuần · Phí dịch vụ · Thuế (UI-15-07-9).
5. **Khách đến và đi**: Phòng đến · Phòng đi · Khách đến · Khách đi.
6. **Top 5 dịch vụ bán chạy** (`readonly-table`, không phân trang, tối đa 5 dòng): STT · Tên dịch vụ · Số lượng · Doanh thu; cột số căn phải; rỗng thì "Không có dịch vụ bán trong ngày".

Trạng thái: chưa chọn khách sạn: `g-empty-state` "Chọn khách sạn để xem báo cáo"; khách sạn chưa có ngày hệ thống: `g-note` "Khách sạn chưa có ngày hệ thống", ẩn các khối, khoá Xem; đang tải lần đầu: dải ô số vẽ đủ ô rồi điền, bảng Top 5 `g-skeleton` (UI-15-07-4); lỗi: `g-error-state` "Lỗi tính báo cáo, vui lòng thử lại." kèm `Thử lại`, KHÔNG hiện số nào; không có giao dịch trong ngày: các ô tiền hiện 0 (mẫu số bằng 0 thì "-"), Top 5 rỗng.

**Bản In.** Khuôn in riêng, một cột, khổ dọc, vừa đúng một trang: tiêu đề (tên khách sạn, địa chỉ, `CompanyReportTitle1`, `CompanyReportTitle2`, logo) · tên báo cáo "Báo cáo nhanh cuối ngày" · ngày kinh doanh và trạng thái số liệu · khối Công suất · khối ADR và RevPAR · khối Doanh thu · khối Khách đến và đi · bảng Top 5 · "Số liệu lúc" và người in (UI-15-07-8).

**Hình phác (M1).**
```
 M1  Báo cáo nhanh cuối ngày · KS Demo                                    [Xuất] [In]
 Khách sạn [KS Demo v]   Ngày kinh doanh [13/11/2026]   [Xem] (↺)
 [XANH] Đã chốt · ngày 13/11/2026                          Số liệu lúc 14/11/2026 00:45 · Ngày hệ thống 14/11/2026
 Công suất        [Phòng khả dụng 8] [Phòng bán 5] [Công suất 62.5 %]
 ADR và RevPAR    [Doanh thu phòng 3,003,000] [ADR 600,600] [RevPAR 375,375]
 Doanh thu        [ TỔNG DOANH THU 3,465,000 ]
                  Trong đó: [Tiền phòng 3,003,000] [Thuê giờ 231,000] [Dịch vụ khác 231,000]
                  Trong đó phụ: Doanh thu thuần 3,000,000 · Phí dịch vụ 150,000 · Thuế 315,000
 Khách đến và đi  [Phòng đến 4] [Phòng đi 3] [Khách đến 4] [Khách đi 4]
 Top 5 dịch vụ bán chạy
  STT  Tên dịch vụ     Số lượng   Doanh thu
   1   Ăn sáng            40        400,000
   2   Bia                60        300,000
```

**Điểm cần dev quyết**
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-15-07-1 | Điểm chung của báo cáo MOD-15 — bộ lọc: hàng lọc trên cùng (một hàng, ô cỡ `sm`) gồm ô Khách sạn (chọn một, bắt buộc, kèm nhãn "Ngừng sử dụng"), các ô lọc của báo cáo, nút `Xem` (chính) và nút icon `Đặt lại bộ lọc`; báo cáo chỉ chạy khi bấm `Xem`, ô ngày sai báo ngay dưới ô | Tự chạy khi đổi ô lọc: ít thao tác hơn nhưng mỗi lần đổi chạy lại nhiều khung nhìn (tải nặng) và lệch SRS ("bấm Xem") |
| UI-15-07-2 | Điểm chung của báo cáo MOD-15 — Xuất: nút `Xuất` (viền, có chữ) ở đầu trang, khoá khi chưa chạy hoặc đang lỗi; máy chủ tạo `.xlsx` trong cùng yêu cầu và trình duyệt tải về (khoá nút, toast "Đang tạo tệp…"), không lưu tệp | Tạo tệp ở nền rồi báo khi xong: không chặn màn nhưng phải lưu tệp tạm, ngoài SRS (OQ-M15-021 chọn trần số dòng, không chạy nền) |
| UI-15-07-3 | Điểm chung của báo cáo MOD-15 — In: nút `In` (viền, có chữ) cạnh `Xuất`, mở bản xem trước in của trình duyệt từ một khuôn in riêng của báo cáo; khung FE chưa có tiền lệ trang in (chưa kiểm) | In ra tệp PDF do máy chủ dựng: giữ nguyên bố cục nhưng cần bộ dựng PDF; khung FE đã gỡ `report-viewer` vì CSP chặn khung nhúng |
| UI-15-07-4 | Điểm chung của báo cáo MOD-15 — trạng thái rỗng, lỗi, đang tải: lần đầu `g-skeleton` ở bảng (riêng dải ô số vẽ đủ ô rồi điền); tải lại giữ dữ liệu cũ kèm vạch tiến trình; rỗng "Không có dữ liệu trong khoảng đã chọn" kèm hàng tổng bằng 0; lỗi `g-error-state` "Lỗi tính báo cáo, vui lòng thử lại." kèm `Thử lại` và KHÔNG hiện số nào của lần chạy; chưa chọn khách sạn: "Chọn khách sạn để xem báo cáo" | Báo lỗi bằng toast rồi để màn trống: gọn hơn nhưng người dùng dễ bỏ sót và không có nút `Thử lại` |
| UI-15-07-5 | Điểm chung của báo cáo MOD-15 — bố cục: báo cáo là TRANG trong menu Báo cáo (không hộp thoại), đầu trang là tiêu đề + tên khách sạn + `Xuất`, `In`, rồi hàng lọc, rồi khối kết quả cuộn tự nhiên; giữ dòng "Số liệu lúc [giờ] · Ngày hệ thống [D]" vì SRS đòi (BR-M15-010 (c)), chỉ bỏ vế "không thời gian thực" mà khuôn FE cấm | Bỏ dòng "Số liệu lúc" cho khớp khuôn FE: trái SRS và người dùng không biết số lấy lúc nào |
| UI-15-07-6 | M1 là TRANG `analytics-dashboard` mượn khuôn (hàng lọc, ô số `g-stat-tiles` / `card-stat`, một bảng chỉ xem), KHÔNG biểu đồ: SRS không có biểu đồ nào và khung FE dặn "một con số thì dùng ô số, không dựng chart"; chưa kiểm template khớp hoàn toàn | Trang đọc dạng văn bản có bảng (giống mẫu báo cáo giấy) không dùng ô số: sát bản In hơn nhưng kém "thấy trong vài giây" |
| UI-15-07-7 | Trạng thái số liệu (Đã chốt, Tạm tính, Chưa có số chốt) hiện bằng dải `g-status-band` đầu trang, là mảng màu duy nhất của màn (xanh khi đã chốt, vàng khi tạm tính hoặc chưa có số chốt); catalog ghi blockKind `status-band` chỉ ở `ops-config-page` nên cần kiểm gate khi khai spec | Một pill (`g-badge`) cạnh tiêu đề: gọn, đúng khung đã có, nhưng ít nổi và câu giải thích dài phải để ở chú thích riêng |
| UI-15-07-8 | Bản In là khuôn in riêng một cột khổ dọc, thứ tự đúng BR-M15-065; không dùng lại bố cục màn (ô số sẽ thành bảng chữ gọn để vừa một trang) | Dùng lại bố cục màn với lớp in ẩn nút và bộ lọc: ít mã hơn nhưng khó bảo đảm "đúng một trang" khi có hai dải cảnh báo |
| UI-15-07-9 | Tổng doanh thu là ô hero duy nhất của màn; ba số "Trong đó" là ô nhỏ cùng hàng; ba số "Trong đó phụ" là một dòng chữ phụ, không thành ô (SRS: không phải số chính, D83) | Ba số phụ thành ba ô nhỏ cùng cỡ: dễ đọc hơn nhưng dễ nhầm là số chính và làm màn đầy |
| UI-15-07-10 | Ô Ngày kinh doanh là ô ngày (`ct-date`, không chọn quá D), mặc định ngày liền trước D khi đã có dòng Close (R-15-07-6); khi ngày nhỏ hơn D không có dòng Close thì dải hiện "Chưa có số chốt" thay vì chặn | Ô chọn chỉ liệt kê các ngày đã đóng (như Night Audit): tránh "Chưa có số chốt" nhưng không xem được ngày D hay ngày bị bỏ qua, lệch SRS ("không lớn hơn D") |
| UI-15-07-11 | Nhãn ngày đã mở lại chưa đóng lại hiện "Tạm tính" kèm câu riêng (ngoài SRS của F07, cùng nghĩa BR-M15-068 của F-15-08) | Giữ đúng chữ SRS (chỉ ba nhãn): ngày vừa mở lại sẽ hiện "Đã chốt" dù số còn đổi, dễ gây hiểu nhầm |

## Còn mở
- Giao diện: chờ dev duyệt (Q-70); chưa có nhãn `[dev duyệt …]`.
- OQ-M15-021 (SRS) — ba hằng số do người viết SRS đề xuất: trần Xuất 50,000 dòng, trần In 2,000 dòng, 60 giây cho một lần Xem hoặc Xuất (R-15-07-23, R-15-07-25); mặc định đang dùng: chọn trần số dòng, không chạy nền, không lưu tệp; đổi khi đo thực tế.
- OQ-M15-033 (SRS) — định nghĩa "khách của phòng-đơn tại ngày X" theo giờ vào và giờ rời riêng, khách đã gỡ không tính (R-15-07-18): mặc định đang dùng là định nghĩa của SRS, chờ quản lý khách sạn xác nhận.
- OQ-M15-053 (SRS) — Tổng cộng khác tổng ba khoản đã lưu (dữ liệu chuyển lệch một đồng): mặc định đang dùng là hiện số kèm dải cảnh báo, KHÔNG chặn (R-15-07-15); nếu kế toán muốn chặn thì đổi BR-M15-011 (b) về như bản trước.
- OQ-M15-055 (SRS) — Phòng bán và Phòng đến dùng ngày của `CheckInTime` (ngày nhận theo đơn) (R-15-07-10, R-15-07-16): mặc định đang dùng là `CheckInTime` không đổi khi Check-in; chờ MOD-06 xác nhận cách xử lý Check-in lệch ngày nhận.
- OQ-M15-056 (SRS) — đọc lặp phần ngày D của VW-05, tối đa 5 lượt (R-15-07-21): mặc định đang dùng là 5 lượt, hết thì báo lỗi; đề nghị hợp đồng cho VW-05 một cách đọc nhất quán không cần lặp.
- Ngoài `open:` nhưng ghi để theo dõi: SRS F07 nêu VW-04 ở phần Nguồn nhưng không quy tắc nào đọc `Reservation` (nên không khai ở `tables:`); SRS F07 (BR-M15-060) chưa nói nhãn của ngày đã mở lại chưa đóng lại, `[AI đề xuất]` ở R-15-07-7 và UI-15-07-11.
- Tên quyền `Reporting/DailyFlashIndex`, `Reporting/DailyFlashExport`, `Reporting/DailyFlashPrint` và chuỗi hành động nhật ký Xuất, In là [AI đề xuất], chốt ở GĐ 6.
