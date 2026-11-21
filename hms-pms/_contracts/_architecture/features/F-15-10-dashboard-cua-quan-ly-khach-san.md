---
id: F-15-10
name: Dashboard của quản lý khách sạn
module: Reporting
module_no: 15
actor: QUAN_LY — Quản lý khách sạn
trang_thai: de-xuat
ma: chua-sinh
sources: [16_NEW_BusinessFlow §2.13 §4, doc/modules/MOD-15_bao-cao-dashboard/04_F10_dashboard-cua-quan-ly-khach-san.md, doc/modules/MOD-15_bao-cao-dashboard/01_quy-tac-chung.md, doc/modules/MOD-15_bao-cao-dashboard/05_du-lieu.md, doc/modules/MOD-15_bao-cao-dashboard/06_tich-hop.md, doc/modules/MOD-15_bao-cao-dashboard/07_nghiem-thu_F10.md, A-09, A-10, A-54, A-74, Q-70, BR-M15-001, BR-M15-003, BR-M15-004, BR-M15-005, BR-M15-006, BR-M15-007, BR-M15-008, BR-M15-009, BR-M15-010, BR-M15-011, BR-M15-012, BR-M15-016, BR-M15-079, BR-M15-080, BR-M15-081, BR-M15-082, BR-M15-083, BR-M15-084, BR-M15-085, BR-M15-086, BR-M15-090, BR-M15-152, XF-13, XF-15, XF-31, SM-07, OQ-M15-021, OQ-M15-055, OQ-M15-056]
tables:
  - sql-table/TimeSystem.sql | chi-doc
  - sql-table/Hotel.sql | chi-doc
  - sql-table/Room.sql | chi-doc
  - sql-table/RoomBlock.sql | chi-doc
  - sql-table/RoomType.sql | chi-doc
  - sql-table/ReservationRoom.sql | chi-doc
  - sql-table/NightAuditLog.sql | chi-doc
  - sql-table/NightAuditAvailability.sql | chi-doc
  - sql-table/Transaction.sql | chi-doc
  - sql-table/HotelServiceBinding.sql | chi-doc
  - sql-table/StayDeclaration.sql | chi-doc
enums: [EReservationRoomStatus, ERentalType, ENightAuditAction, EServiceNature, EBindingCode, EStayDeclarationStatus]
open: [Q-70, OQ-M15-021, OQ-M15-055, OQ-M15-056]
---

# F-15-10 — Dashboard của quản lý khách sạn

## Mục tiêu
Cho Quản lý khách sạn và Chủ sở hữu thấy trên MỘT màn hình, mỗi ngày, bốn số của MỘT khách sạn: tỷ lệ lấp đầy, ADR, RevPAR và số phòng trống ngày mai, kèm số lũy kế tháng, số hồ sơ khai báo lưu trú quá hạn theo loại khách và bảng phòng trống ngày mai theo loại phòng. Từ mỗi thẻ chỉ số mở được báo cáo chi tiết tương ứng; từ thẻ khai báo quá hạn mở được danh sách của MOD-07. Giai đoạn 1 KHÔNG có dự báo công suất, so sánh cùng kỳ, báo cáo theo kênh bán và biểu đồ xu hướng.

Chức năng thuộc luồng 13 "Xem dữ liệu" (tệp luồng `16_NEW_BusinessFlow.md` mục 2.13 và §4, A-54): chỉ đọc, KHÔNG phải key quy trình, không đổi trạng thái hồ sơ nào. MOD-15 không có bảng riêng (BR-M15-004, A-74): mọi số liệu đọc qua khung nhìn VW của module chủ. Dashboard chỉ có mã hành động xem (không Xuất, không In) nên không ghi nhật ký thao tác nào của lõi.

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO; khách sạn thuộc tập khách sạn được gán nếu lõi đã cấu hình (INV-05); luồng phẳng giai đoạn 1 nên vai trò quản trị có mọi quyền (A-09, D12).
- Khách sạn đã có dòng `TimeSystem` (ngày hệ thống D, VW-01); chưa có thì Dashboard hiện thông báo thay cho các thẻ (R-15-10-5).
- Ô Khách sạn đã chọn; client gửi `HotelId` trong mỗi request (A-10).
- Bảng đã có (đọc qua VW): `TimeSystem`, `Hotel`, `Room`, `RoomBlock`, `RoomType`, `ReservationRoom`, `NightAuditLog`, `NightAuditAvailability`, `Transaction`, `HotelServiceBinding`, `StayDeclaration`. Số phòng trống (VW-02), `GuestKind` và `Deadline` của hồ sơ khai báo (VW-15) là cột TÍNH RA do khung nhìn của module chủ trả, không phải cột lưu.

## Luồng chính
1. Người dùng mở màn: giao diện hiện hàng lọc; ô Khách sạn tự chọn theo R-15-10-2, chưa chọn được thì Dashboard chưa nạp. Có khách sạn thì máy chủ đọc D (VW-01), đặt Ngày xem bằng D và tự nạp (R-15-10-6).
2. Máy chủ kiểm tham số, đối chiếu `HotelId` với tập đã gán (R-15-10-3), xác định ngày đầu tháng của Ngày xem và đêm ngày mai D+1.
3. Thẻ Tỷ lệ lấp đầy: máy chủ đọc VW-14 (số phòng khả dụng đã chốt của ngày đã đóng), VW-02 (cho các ngày còn lại) và VW-03 dạng đếm nhóm theo đêm (một truy vấn logic) cho Ngày xem và cho cả tháng tới Ngày xem (R-15-10-7).
4. Thẻ ADR và RevPAR: máy chủ đọc VW-05 dạng tổng gom theo (`DateSystem`, `ServiceId`, `BindingCode`, `Nature`, `IsDiscountTrans`, `TaxRate`, `CreatedUser`) cho khoảng từ ngày đầu tháng tới Ngày xem (đọc mọi trang rồi cộng dồn), cộng Doanh thu phòng của Ngày xem và của cả tháng (R-15-10-8 đến R-15-10-11).
5. Thẻ Số phòng trống ngày mai: máy chủ đọc VW-02 cho từng loại phòng ở đêm [D+1, D+2), cộng `FreeRooms` (R-15-10-12).
6. Thẻ Khai báo quá hạn: máy chủ đọc VW-15 dạng đếm theo `Status`, `GuestKind` và `Deadline` nhỏ hơn giờ hiện tại UTC+7, giữ hồ sơ chưa Đã khai báo, đếm theo loại khách và dòng thiếu khách (R-15-10-13).
7. Máy chủ gán nhãn số liệu "Đã chốt", "Tạm tính" hoặc "Chưa có số chốt", ghi "Số liệu lúc" và trả toàn bộ Dashboard (R-15-10-14). Lỗi hoặc quá 60 giây ở bất kỳ truy vấn nào: hiện "Lỗi tính báo cáo, vui lòng thử lại." và KHÔNG hiện số nào (R-15-10-20).
8. Người dùng đổi Ngày xem, đổi khách sạn hoặc bấm Làm mới: nạp lại từ bước 2. Dashboard KHÔNG tự nạp lại định kỳ.
9. Người dùng bấm Xem chi tiết trên thẻ Tỷ lệ lấp đầy, ADR hoặc RevPAR: mở báo cáo tương ứng của MOD-15 với khách sạn đang chọn, từ ngày đầu tháng tới Ngày xem (R-15-10-15). Bấm Xem danh sách trên thẻ Khai báo quá hạn: điều hướng sang danh sách khai báo lưu trú của MOD-07 (R-15-10-16).

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-15-10-1 | Chức năng chỉ đọc: KHÔNG ghi dữ liệu nghiệp vụ, KHÔNG gọi lệnh ghi, KHÔNG nhận hay phát sự kiện, KHÔNG có bảng riêng, KHÔNG đăng ký kiểm vào cổng chặn nào; một lần nạp không tạo, sửa, xoá bản ghi nào của PMS. Chức năng không thuộc key nên KHÔNG dùng enum `EProcessLogAction`. | BR-M15-004, A-54, A-74 |
| R-15-10-2 | Dashboard tính cho đúng MỘT khách sạn mỗi lần, chọn ở ô Khách sạn (bắt buộc), KHÔNG cộng gộp hai khách sạn. Mặc định: tập khách sạn xem được chỉ có một thì tự chọn; không thì khách sạn chọn gần nhất ở một báo cáo bất kỳ trong cùng phiên, miễn còn thuộc tập; chưa có thì để trống và chưa nạp. Danh sách gồm cả khách sạn Ngừng sử dụng (nhãn "Ngừng sử dụng"). Khi đổi khách sạn, ô Ngày xem về D của khách sạn mới. | BR-M15-001, BR-M15-002, A-10 |
| R-15-10-3 | Máy chủ chặn truy cập chéo khách sạn ở mọi yêu cầu, kể cả gọi thẳng API: `HotelId` ngoài tập đã gán cho người dùng thì từ chối "Bạn không có quyền xem dữ liệu của khách sạn này." và KHÔNG trả dữ liệu. Dashboard không mang mã bản ghi nào khác trong yêu cầu nên không có trường hợp "Không tìm thấy dữ liệu." Ẩn nút ở giao diện không thay được việc chặn này. | BR-M15-003, DC-02, INV-05, INV-16, A-10 |
| R-15-10-4 | Dữ liệu của module khác chỉ đọc qua khung nhìn do module chủ công bố: VW-01 (ngày hệ thống), VW-02 (khả dụng phòng), VW-03 (phòng-đơn), VW-05 (sổ giao dịch), VW-07 (khách sạn, loại phòng, `HotelServiceBinding`), VW-14 (nhật ký đóng ngày và số phòng khả dụng chốt), VW-15 (hồ sơ khai báo lưu trú). KHÔNG đọc bảng nội bộ của module khác; KHÔNG tự tính tồn phòng và KHÔNG tự tính hạn khai báo (MOD-15 không đọc CF-04); KHÔNG dùng năm bộ đếm `InHouseRooms`, `DueOutRooms`, `BookedRooms`, `ArrivalRooms`, `BookedExclDueOutRooms` của VW-02. | BR-M15-005, BR-M15-083, BR-M15-090, CR-01 |
| R-15-10-5 | Ngày hệ thống D của khách sạn đọc từ VW-01 và dùng cho mọi giá trị mặc định và phép so sánh theo ngày, không dùng ngày đồng hồ. Khách sạn chưa có ngày hệ thống: hiện "Khách sạn chưa có ngày hệ thống" thay cho các thẻ và khoá nút Làm mới. Giờ hiển thị theo giờ Việt Nam UTC+7. | BR-M15-079, BR-M15-006, DC-01 |
| R-15-10-6 | Dashboard tính cho đúng MỘT Ngày xem X, X KHÔNG lớn hơn D, mặc định D; ô trống hoặc xoá trắng thì lấy D; sai định dạng "Ngày không hợp lệ"; lớn hơn D "Ngày không được lớn hơn ngày hệ thống [D]"; máy chủ kiểm lại cùng điều kiện và cùng thông điệp. Dashboard nạp khi mở và mỗi lần đổi khách sạn, đổi Ngày xem hoặc bấm Làm mới; giai đoạn 1 KHÔNG tự nạp lại định kỳ (đẩy tức thời là nâng cấp sau). | BR-M15-079, BR-M15-006 |
| R-15-10-7 | Thẻ Tỷ lệ lấp đầy hiện Công suất của X bằng Phòng bán chia Phòng khả dụng nhân 100, một chữ số thập phân. Phòng khả dụng là tổng theo loại phòng: ngày đã đóng (X nhỏ hơn D) có dòng lưu của loại phòng trong dòng Close có `Id` lớn nhất của ngày thì lấy `AvailableRooms` đã chốt (loại phòng không có dòng lưu của một ngày đã có dòng lưu tính 0); các ngày còn lại (X bằng D chưa đóng, ngày đã đóng chưa có dòng lưu, ngày đã mở lại chưa đóng lại) lấy `TotalRooms` của VW-02 cho khoảng một đêm [X, X+1). Phòng bị khoá hiệu lực và phòng ngừng sử dụng bị loại khỏi mẫu số, chỉ tính khu vực cho thuê phòng. Phòng bán là số phòng-đơn trong VW-03 có `RentalType` Day (0), `Status` Checkin (3) hoặc Checkout (4), ngày của `CheckInTime` không sau X và X nhỏ hơn ngày của `CheckOutTime`; Booked chưa đến KHÔNG tính; thuê giờ không vào. Lũy kế tháng bằng tổng phòng-đêm bán chia tổng phòng-đêm khả dụng từ ngày đầu của tháng chứa X tới X, mỗi đêm theo cùng nguồn của Phòng khả dụng ở trên, KHÔNG phải trung bình cộng các ngày. Mẫu số bằng 0 thì hiển thị "-". | BR-M15-080, BR-M15-007, OQ-M15-005, OQ-M15-006, OQ-M15-011, OQ-M15-055 |
| R-15-10-8 | Doanh thu phòng của X là tổng `Total` (đã gồm thuế và phí dịch vụ, D83) của giao dịch `Nature` Revenue có `DateSystem` bằng X và `BindingCode` đã chép vào giao dịch là `ROOM_DAY`, `EAL_IN` hoặc `EAL_OUT` (VW-05); thuê giờ (`ROOM_HOUR`) KHÔNG nằm trong ADR và RevPAR. Danh sách ba mã gán viết cố định trong module; mã gán mới thêm theo CF-01 muốn vào Doanh thu phòng phải sửa MOD-15. Số tiền là tổng các cột `Total` đã lưu, KHÔNG làm tròn lại, KHÔNG tính lại bằng công thức DC-04. | BR-M15-081, BR-M15-009, OQ-M15-003, OQ-M15-004, CF-01, D83 |
| R-15-10-9 | Thẻ ADR hiện ADR của X bằng Doanh thu phòng chia Phòng bán; Lũy kế tháng bằng tổng Doanh thu phòng chia tổng phòng-đêm bán từ ngày đầu của tháng chứa X tới X. Thẻ RevPAR hiện RevPAR của X bằng Doanh thu phòng chia Phòng khả dụng; Lũy kế tháng bằng tổng Doanh thu phòng chia tổng phòng-đêm khả dụng cùng khoảng. Tính một lần từ các tổng chưa làm tròn, làm tròn nửa lên về đồng nguyên chỉ khi hiển thị; mẫu số bằng 0 thì hiển thị "-". Không thẻ nào dùng `TotalFirstTax` (doanh thu thuần). | BR-M15-081, BR-M15-082, BR-M15-009, AC-M15-082, AC-M15-160 |
| R-15-10-10 | Khách sạn chưa gán dịch vụ cho `ROOM_DAY` (đọc `HotelServiceBinding` qua VW-07) mà X có Phòng bán thì Dashboard hiện cảnh báo "Khách sạn chưa cấu hình dịch vụ tiền phòng theo ngày" và thẻ ADR, RevPAR hiện "-", Phòng bán vẫn hiện số. Từ hợp đồng 0.4.46 Check-in thuê ngày bị chặn khi chưa gán nên cảnh báo chỉ còn gặp với dữ liệu cũ. | BR-M15-081, BR-M15-029, L1 H-05, AC-M15-254 |
| R-15-10-11 | Khi X chưa đóng (bằng D, hoặc ngày đã mở lại chưa đóng lại) mà Doanh thu phòng của X bằng 0 và Phòng bán lớn hơn 0 (tiền phòng của đêm chưa được ghi): thẻ ADR và thẻ RevPAR hiện "-" kèm chú thích "Chưa ghi tiền phòng của ngày" thay cho 0; số Lũy kế tháng của hai thẻ loại phòng-đêm bán và phòng-đêm khả dụng của X khỏi mẫu số (lũy kế tính tới ngày liền trước X) kèm nhãn "Lũy kế tới ngày liền trước"; thẻ Tỷ lệ lấp đầy và thẻ Số phòng trống ngày mai không đổi. Ngày đã đóng có số chốt mà Doanh thu phòng bằng 0 thì ADR và RevPAR hiện 0, không chú thích; Doanh thu phòng khác 0 hoặc Phòng bán bằng 0 thì tính như R-15-10-9, không chú thích; tiền phòng ghi một phần ở ngày chưa đóng thì tính theo số đã ghi và mang nhãn Tạm tính. KHÔNG chọn mặc định ngày đã đóng gần nhất (mặc định luôn là D). | BR-M15-152, BR-M15-084, BR-M15-024, D89, OQ-M15-047 |
| R-15-10-12 | Thẻ Số phòng trống ngày mai tính cho đêm [D+1, D+2) với D là ngày hệ thống, KHÔNG phụ thuộc Ngày xem. Với mỗi loại phòng đọc `TotalRooms`, `HeldRooms`, `FreeRooms` của VW-02 cho khoảng đó: `HeldRooms` là số phòng-đơn Booked hoặc Checkin giữ đêm D+1 (tính cả phòng-đơn của phòng ngoài tập cho thuê để không bán dư); phòng bị khoá hiệu lực không nằm trong `TotalRooms`; `FreeRooms` là số lớn hơn trong hai số 0 và `TotalRooms` trừ `HeldRooms`, nên không âm. Số của thẻ là tổng `FreeRooms` theo từng loại phòng (loại phòng đặt vượt không bù cho loại khác). Bảng theo loại phòng hiện Loại phòng (`RoomType.Name`, kể cả loại Ngừng sử dụng), Phòng khả dụng (`TotalRooms`), Phòng bị giữ (`HeldRooms`), Phòng trống (`FreeRooms`); khi `HeldRooms` lớn hơn `TotalRooms` thì Phòng trống hiện "Vượt N phòng" với N là `HeldRooms` trừ `TotalRooms`. Thẻ ghi chú "Số phòng còn bán được cho đêm [D+1], không phải số ô Trống của sơ đồ phòng". | BR-M15-083, BR-M15-015, XF-02, hợp đồng 0.4.43, 0.4.44 |
| R-15-10-13 | Thẻ Khai báo quá hạn đếm hồ sơ khai báo lưu trú của khách sạn đang chọn trong VW-15 có `Status` khác Đã khai báo (3), `IsObsolete` false, `IsPersonalDataCleared` false và `Deadline` có giá trị nhỏ hơn giờ hiện tại theo giờ Việt Nam UTC+7 tại "Số liệu lúc". Hạn `Deadline` do MOD-07 tính theo cấu hình khách sạn; MOD-15 KHÔNG tự tính hạn. Thẻ hiện Tổng và ba số: Việt Nam (`GuestKind` 0), Nước ngoài (`GuestKind` 1), Chưa có khách (dòng thiếu khách của phòng-đơn đã Check-in, `CustomerId` trống); hồ sơ `Deadline` trống không tính. Thẻ KHÔNG phụ thuộc Ngày xem: luôn là số tại "Số liệu lúc". VW-15 không công bố họ tên hay số giấy tờ nên thẻ chỉ có số đếm. | BR-M15-090, XF-15, SM-07, OQ-M15-024, AC-M15-104 |
| R-15-10-14 | Nhãn số liệu: Ngày xem nhỏ hơn D mà VW-14 có dòng Close của X hiện "Đã chốt"; bằng D hiện "Tạm tính" (ngày chưa đóng, tiền phòng có thể chưa ghi đủ nên ADR và RevPAR có thể thấp hơn kết quả cuối ngày); nhỏ hơn D không có dòng Close (ngày bị bỏ qua khi sửa ngày hệ thống, hoặc đóng trước bản có số chốt) hiện "Chưa có số chốt". Số Lũy kế tháng của Ngày xem bằng D hiện "Tạm tính" (gồm ngày D); của Ngày xem nhỏ hơn D hiện "Đã chốt" khi có dòng Close của Ngày xem, không có thì "Chưa có số chốt". [AI đề xuất] ngày đã mở lại chưa đóng lại hiện "Tạm tính". Phòng khả dụng của ngày đã đóng lấy số chốt nên đổi cấu hình phòng sau đó KHÔNG đổi số "Đã chốt". Dashboard hiện "Số liệu lúc" (giờ UTC+7) và ngày hệ thống D. | BR-M15-084, INV-12, XF-13, XF-31, L1 H-11 |
| R-15-10-15 | Nút Xem chi tiết của thẻ Tỷ lệ lấp đầy, ADR và RevPAR mở báo cáo Công suất phòng, ADR và RevPAR của chính MOD-15 với khách sạn đang chọn, `Từ ngày` là ngày đầu của tháng chứa Ngày xem và `Đến ngày` là Ngày xem. Việc mở chỉ là điều hướng, KHÔNG ghi gì; quyền mở do từng báo cáo kiểm bằng mã hành động VIEW của báo cáo đó. Thẻ Số phòng trống ngày mai không có nút Xem chi tiết. | BR-M15-085, D12, BR-M15-016 |
| R-15-10-16 | Nút Xem danh sách của thẻ Khai báo quá hạn chỉ điều hướng sang màn danh sách khai báo lưu trú của MOD-07 (bộ lọc quá hạn); không ghi gì; quyền xem do MOD-07 kiểm. | BR-M15-090, XF-15 |
| R-15-10-17 | Dashboard giai đoạn 1 KHÔNG có dự báo công suất, KHÔNG so sánh cùng kỳ năm trước, KHÔNG báo cáo theo kênh bán và KHÔNG biểu đồ xu hướng; chỉ có bốn thẻ chỉ số (Tỷ lệ lấp đầy, ADR, RevPAR, Số phòng trống ngày mai), thẻ Khai báo quá hạn và bảng phòng trống ngày mai theo loại phòng. | BR-M15-086, S3-26 |
| R-15-10-18 | Tổng tiền và phòng-đêm của kỳ đọc theo cách tổng hợp ở máy chủ: VW-05 dạng tổng gom theo (`DateSystem`, `ServiceId`, `BindingCode`, `Nature`, `IsDiscountTrans`, `TaxRate`, `CreatedUser`) cho khoảng từ ngày đầu tháng tới X là MỘT truy vấn logic (đọc mọi trang rồi cộng dồn, không tải từng giao dịch); VW-03 dạng đếm nhóm theo đêm cũng là MỘT truy vấn logic. Chỉ hiện số khi đã đọc xong mọi trang. Khối có số dòng cố định nhỏ nên KHÔNG phân trang. | BR-M15-007, D89, OQ-M15-040 |
| R-15-10-19 | Đọc nhất quán VW-05: kỳ tách theo D thành phần các ngày đã qua và phần ngày D (chỉ có khi X bằng D). Phần các ngày đã qua: lần đọc VW-05 đầu tiên không truyền `ReadMark` và nhận mốc về, các lần đọc sau truyền lại ĐÚNG mốc đó; mốc không lưu ở máy chủ, mỗi lần nạp (kể cả bấm Làm mới) lấy mốc mới; `ReadMark` không hợp lệ báo như truy vấn lỗi. Phần ngày D đọc LẶP không truyền mốc: so số dòng giao dịch và từng tổng tiền với lượt liền trước, hai lượt giống nhau thì nhận, tối đa 5 lượt, hết 5 lượt mà vẫn khác thì báo như truy vấn lỗi. VW-02, VW-03, VW-14, VW-15 không có `ReadMark`, mỗi lần gọi đọc trạng thái tại lúc gọi. | BR-M15-010, OQ-M15-041, OQ-M15-056 |
| R-15-10-20 | Một truy vấn lỗi hoặc quá 60 giây cho một lần nạp thì Dashboard hiện "Lỗi tính báo cáo, vui lòng thử lại." và KHÔNG hiện số nào của lần chạy đó, kể cả thẻ đã tính xong; phép kiểm cộng sai cũng báo lỗi này và máy chủ ghi nhật ký máy chủ (không phải nhật ký thao tác của lõi) tên phép kiểm, `HotelId`, bộ lọc. 60 giây là hằng số giao diện. | BR-M15-011, OQ-M15-021 |
| R-15-10-21 | Mọi số tiền là VND, số nguyên đồng, hiển thị có dấu phân cách hàng nghìn (dấu phẩy), không phần thập phân, số âm có dấu trừ; phần trăm làm tròn nửa lên đến một chữ số thập phân (dấu thập phân là dấu chấm); số suy ra mà mẫu số bằng 0 (Công suất, ADR, RevPAR và các số lũy kế) hiển thị "-", không hiển thị 0 và không báo lỗi. | BR-M15-008, BR-M15-009, DC-11 |
| R-15-10-22 | Dashboard KHÔNG hiển thị họ tên khách, số giấy tờ hay thông tin khách nhập tay theo bill: không đọc VW-09, VW-18 và VW-15 không công bố họ tên, giấy tờ. | BR-M15-012, BR-M15-160, D90, D37 |
| R-15-10-23 | Mã hành động SRS (chỉ để truy vết, không dùng làm tên quyền): `M15-F10-VIEW`; chức năng KHÔNG có EXPORT, PRINT hay VIEW_DETAIL nên không ghi nhật ký thao tác của lõi (chỉ Xuất và In mới ghi). Core chưa cấu hình phân quyền thì mọi nút dùng được (luồng phẳng); MOD-15 không có hành động nhạy cảm. | BR-M15-016, BR-M15-013, A-09, D12 |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý [AI đề xuất]. Thông điệp theo SRS.

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| `HotelId` ngoài tập khách sạn đã gán cho người dùng | HOTEL_FORBIDDEN [AI đề xuất] | "Bạn không có quyền xem dữ liệu của khách sạn này."; không trả dữ liệu |
| Tham số ngoài miền | INVALID_PARAMETER [AI đề xuất] | "Tham số không hợp lệ"; không trả dữ liệu |
| Khách sạn chưa có ngày hệ thống | NO_TIME_SYSTEM [AI đề xuất] | "Khách sạn chưa có ngày hệ thống" thay cho các thẻ; khoá Làm mới |
| Ngày xem sai định dạng | DATE_INVALID [AI đề xuất] | "Ngày không hợp lệ" dưới ô; không nạp |
| Ngày xem lớn hơn ngày hệ thống | DATE_AFTER_SYSTEM_DATE [AI đề xuất] | "Ngày không được lớn hơn ngày hệ thống [D]"; không nạp; máy chủ cũng từ chối |
| Chưa gán dịch vụ cho `ROOM_DAY` mà ngày có Phòng bán | Không phải lỗi | Cảnh báo "Khách sạn chưa cấu hình dịch vụ tiền phòng theo ngày"; ADR, RevPAR hiện "-" |
| Ngày chưa đóng, Phòng bán lớn hơn 0 mà chưa ghi tiền phòng | Không phải lỗi | ADR, RevPAR "-" kèm "Chưa ghi tiền phòng của ngày"; Lũy kế tới ngày liền trước |
| Ngày nhỏ hơn D không có dòng Close | Không phải lỗi | Nhãn "Chưa có số chốt"; số liệu tính theo cấu hình hiện có |
| Truy vấn lỗi, quá 60 giây, phép kiểm cộng sai, đọc lặp hết 5 lượt vẫn khác, `ReadMark` không hợp lệ | REPORT_FAILED [AI đề xuất] | "Lỗi tính báo cáo, vui lòng thử lại."; không hiện số nào của lần nạp |
| Người dùng không có quyền xem Dashboard | FORBIDDEN [AI đề xuất] | Không vào được màn; gọi thẳng API bị từ chối |
| Người dùng không có quyền của báo cáo đích hoặc màn khai báo (MOD-07) | FORBIDDEN của module đích | Điều hướng bị module đích từ chối; Dashboard không đổi |

## Phạm vi dữ liệu & quyền
- Người dùng thấy số liệu của MỘT khách sạn mỗi lần; không thấy khách sạn khác dù gọi thẳng API (A-10, INV-05). Khi lõi chưa cấu hình phân quyền (luồng phẳng, D12) danh sách khách sạn gồm mọi khách sạn.
- Tác nhân: tệp luồng §4 ghi `QUAN_LY` (người xem chính, chốt ở GĐ 4, A-54); SRS ghi Quản lý khách sạn và Chủ sở hữu. Khớp, không lệch.
- Quyền theo `Controller/Action` ở SSO (A-09), chức năng không thuộc key nên tên quyền chưa có ở tệp luồng; đề xuất `Reporting/DashboardIndex` (xem) [AI đề xuất]; chỉ một quyền vì không Xuất, không In, không chi tiết. Mã truy vết SRS (không dùng làm tên quyền): M15-F10-VIEW. Quyền mở báo cáo đích (F-15-01, F-15-02, F-15-03) và danh sách khai báo (MOD-07) do từng màn đích kiểm.
- Dashboard không hiện thông tin cá nhân của khách; số liệu tài chính (ADR, RevPAR) chỉ hiện cho người có quyền xem Dashboard.

## Tác động bảng
Chức năng không ghi bảng PMS nào và không ghi nhật ký của lõi. Mọi truy vấn kèm `HotelId`.

| Bảng | Thao tác | Cột |
|---|---|---|
| `TimeSystem` | SELECT | `HotelId`, `Date` (VW-01: ngày hệ thống D) |
| `Hotel` | SELECT | `Id`, `Code`, `Name`, `Status` (VW-07: ô Khách sạn) |
| `NightAuditLog` | SELECT | `Id`, `HotelId`, `Date`, `Action` (VW-14: dòng Close và Reopen để gán nhãn Đã chốt và lấy số chốt; dòng SetDate bị bỏ qua) |
| `NightAuditAvailability` | SELECT | `NightAuditLogId`, `RoomTypeId`, `AvailableRooms` (VW-14: số phòng khả dụng chốt lúc đóng ngày) |
| `Room`, `RoomBlock` | SELECT | không đọc trực tiếp: nằm trong `TotalRooms` và `HeldRooms` của VW-02 (phòng ngừng sử dụng, khoá hiệu lực, khu vực cho thuê phòng) |
| `RoomType` | SELECT | `Id`, `HotelId`, `Name`, `Status` (VW-07: tên loại phòng của bảng ngày mai, kể cả loại Ngừng sử dụng) |
| `ReservationRoom` | SELECT | `Id`, `HotelId`, `RoomTypeId`, `Status`, `RentalType`, `CheckInTime`, `CheckOutTime` (VW-03 dạng đếm nhóm theo đêm cho Phòng bán; VW-02 đếm phòng-đơn giữ đêm D+1) |
| `Transaction` | SELECT | `HotelId`, `DateSystem`, `ServiceId`, `BindingCode`, `Nature`, `IsDiscountTrans`, `TaxRate`, `CreatedUser`, `Total` (VW-05 dạng tổng gom, `ReadMark`; chỉ dùng tổng `Total` của nhóm Revenue mang ba mã phòng) |
| `HotelServiceBinding` | SELECT | `HotelId`, `BindingCode`, `ServiceId` (VW-07: chỉ để cảnh báo chưa gán `ROOM_DAY`) |
| `StayDeclaration` | SELECT | `HotelId`, `CustomerId`, `ReservationRoomId`, `Status`, `IsObsolete`, `IsPersonalDataCleared` và cột tính ra `GuestKind`, `Deadline` (VW-15 dạng đếm; không đọc `FullName`, `IdentificationCard` hay cột cá nhân nào) |

Chức năng KHÔNG đọc `Service`, `ServiceType`, `Reservation`, `Customer`, `Partner`, `Zone` và không ghi `adm.Log` (không Xuất, không In).

## Giao diện
[AI đề xuất — chờ dev duyệt, Q-70] Căn cứ: loại màn, cỡ, dải trạng thái, ô số, bảng chỉ xem và trạng thái lấy từ khung FE (`analytics-dashboard` trong `fe-ui-catalog.yaml`, blockKind `stat-card`, `readonly-table`; `ux/kinds/analytics-dashboard.md` mục Khung chuẩn và Hành vi, `ux/ux-global.md` U22); ô, thẻ, nút và thông điệp lấy từ bảng Hành động, Trường dữ liệu và quy tắc BR-M15-079 đến BR-M15-086, BR-M15-090, BR-M15-152 của SRS (`04_F10_dashboard-cua-quan-ly-khach-san`) và AC-M15-081 đến AC-M15-086, 104, 105, 160, 200. **SRS chỉ mô tả bằng chữ, không có mockup** (bản cũ chỉ có khung Dashboard trống, `dashboard.component.html` rỗng, không có gì để kế thừa), nên bố cục chi tiết là thiết kế mới của AI (D10). Màn thuộc đúng loại `analytics-dashboard`; chưa kiểm template nào khớp hoàn toàn và catalog ghi blockKind `status-band` "chỉ ở ops-config-page" nên chưa kiểm gate (D4); phương án thay thế ở UI-15-10-6, UI-15-10-7.

**Màn và luồng.** M1 Dashboard của quản lý khách sạn (TRANG chỉ đọc, `analytics-dashboard`, đứng đầu nhóm menu Báo cáo, UI-15-10-13). Từ thẻ Tỷ lệ lấp đầy, ADR, RevPAR: nút `Xem chi tiết` → báo cáo Công suất phòng, ADR hoặc RevPAR của MOD-15 (điều hướng, mang khách sạn và khoảng ngày). Từ thẻ Khai báo quá hạn: nút `Xem danh sách` → màn danh sách khai báo lưu trú của MOD-07 (bộ lọc quá hạn). Không có hộp thoại, màn thêm, sửa, xoá, hộp xác nhận, Xuất hay In; không có màn xem riêng: Dashboard đã là màn xem (D11).

**M1 — Màn Dashboard.** Đầu trang: tiêu đề "Dashboard" kèm tên khách sạn; không có nút Xuất, In (UI-15-10-2, UI-15-10-3). Hàng lọc (MỘT hàng flex-wrap, ô cỡ `sm`): ô **Khách sạn** (chọn một, bắt buộc, kèm "Ngừng sử dụng") · ô **Ngày xem** (ngày, không lớn hơn D, mặc định D) · nút `Làm mới` (chính; khoá khi chưa chọn khách sạn, chưa có ngày hệ thống hoặc đang nạp) · nút icon `Đặt lại bộ lọc` (Ngày xem về D, giữ khách sạn) (UI-15-10-1).

Dưới hàng lọc, theo thứ tự:
1. **Dải trạng thái số liệu** (`g-status-band`, mảng màu duy nhất của màn): "Đã chốt" (xanh), "Tạm tính" hoặc "Chưa có số chốt" (vàng) kèm ngày xem; bên phải "Số liệu lúc [giờ] · Ngày hệ thống [D]" (UI-15-10-5, UI-15-10-7). Dưới dải: `g-note` cảnh báo "Khách sạn chưa cấu hình dịch vụ tiền phòng theo ngày" khi áp dụng.
2. **Bốn thẻ chỉ số** (`card-stat--ribbon`, lưới 4 cột đồng đều, không thẻ nào tô màu riêng):
   - **Tỷ lệ lấp đầy**: số lớn "62.5 %"; dòng phụ "5 trên 8 phòng"; "Lũy kế tháng 60.0 %"; nút `Xem chi tiết`.
   - **ADR**: số lớn "520,000"; "Lũy kế tháng 500,000"; chú thích "Chưa ghi tiền phòng của ngày" và nhãn "Lũy kế tới ngày liền trước" khi áp dụng; nút `Xem chi tiết`.
   - **RevPAR**: như thẻ ADR.
   - **Số phòng trống ngày mai**: số lớn "4"; chú thích "Số phòng còn bán được cho đêm [D+1], không phải số ô Trống của sơ đồ phòng"; không có nút.
3. **Hàng dưới** (hai khối cạnh nhau, từ 1280px; một cột ở màn hẹp): thẻ **Khai báo quá hạn** (`card-stat`, ô cảnh báo `--alert` chỉ khi Tổng lớn hơn 0, UI-15-10-11): Tổng · Việt Nam · Nước ngoài · Chưa có khách, kèm nhãn "Tại thời điểm xem, không theo Ngày xem" và nút `Xem danh sách`; bảng **Phòng trống ngày mai theo loại phòng** (`readonly-table`, không phân trang, chỉ xem): Loại phòng · Phòng khả dụng · Phòng bị giữ · Phòng trống ("Vượt N phòng" khi đặt vượt).

Trạng thái: chưa chọn khách sạn: `g-empty-state` "Chọn khách sạn để xem Dashboard"; khách sạn chưa có ngày hệ thống: `g-note` "Khách sạn chưa có ngày hệ thống" thay cho các thẻ, khoá Làm mới; đang nạp lần đầu: vẽ đủ khung thẻ với "—" mờ (UI-15-10-8), bảng ngày mai `g-skeleton`; nạp lại: giữ số cũ kèm vạch tiến trình; lỗi: `g-error-state` toàn trang "Lỗi tính báo cáo, vui lòng thử lại." kèm `Thử lại`, KHÔNG hiện số nào (UI-15-10-4); không có phòng-đơn: các số hiện 0, Công suất "-" khi Phòng khả dụng bằng 0.

**Hình phác (M1).**
```
 M1  Dashboard · KS Demo
 Khách sạn [KS Demo v]   Ngày xem [13/11/2026]   [Làm mới] (↺)
 [XANH] Đã chốt · 13/11/2026                            Số liệu lúc 14/11/2026 08:30 · Ngày hệ thống 14/11/2026
 +- Tỷ lệ lấp đầy -+ +- ADR -----------+ +- RevPAR --------+ +- Phòng trống ngày mai -+
 |  62.5 %          | |  520,000       | |  325,000        | |  4                      |
 |  5 trên 8 phòng  | |  Lũy kế 500,000| |  Lũy kế 300,000 | |  còn bán được đêm 15/11 |
 |  Lũy kế 60.0 %   | |  [Xem chi tiết]| |  [Xem chi tiết] | |                         |
 |  [Xem chi tiết]  | +----------------+ +-----------------+ +-------------------------+
 +------------------+
 +- Khai báo quá hạn -------------+  +- Phòng trống ngày mai theo loại phòng ----------+
 |  Tổng 16                       |  | Loại phòng  Khả dụng  Bị giữ  Phòng trống        |
 |  VN 9 · Nước ngoài 5 · Chưa KH 2| | Standard        6        2        4               |
 |  [Xem danh sách]               |  | Deluxe          4        5        0 (Vượt 1 phòng)|
 +--------------------------------+  +--------------------------------------------------+
```

**Điểm cần dev quyết**
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-15-10-1 | Điểm chung của báo cáo MOD-15 — bộ lọc: hàng lọc trên cùng (một hàng, ô cỡ `sm`) gồm ô Khách sạn (chọn một, bắt buộc, kèm nhãn "Ngừng sử dụng"), ô Ngày xem, nút chính và nút icon `Đặt lại bộ lọc`; riêng Dashboard theo SRS tự nạp khi mở, đổi khách sạn, đổi Ngày xem hoặc bấm nút chính, nên nút chính ghi `Làm mới` thay vì `Xem`; ô ngày sai báo ngay dưới ô | Chỉ nạp khi bấm `Làm mới`: ít truy vấn hơn nhưng người dùng phải bấm thêm sau mỗi lần đổi, lệch SRS (BR-M15-079) |
| UI-15-10-2 | Điểm chung của báo cáo MOD-15 — Xuất: Dashboard KHÔNG có nút `Xuất` (SRS chỉ có mã hành động xem) | Thêm `Xuất` các số của màn: thêm mã hành động và endpoint, nhật ký thao tác, ngoài SRS |
| UI-15-10-3 | Điểm chung của báo cáo MOD-15 — In: Dashboard KHÔNG có nút `In` (SRS chỉ có mã hành động xem); trang vẫn xem tốt trên màn rộng | Thêm `In` một trang như Daily Flash (F-15-07): thêm khuôn in và mã hành động, ngoài SRS |
| UI-15-10-4 | Điểm chung của báo cáo MOD-15 — trạng thái rỗng, lỗi, đang tải: lần đầu `g-skeleton` ở bảng (riêng dải ô số vẽ đủ ô rồi điền); tải lại giữ dữ liệu cũ kèm vạch tiến trình; lỗi `g-error-state` "Lỗi tính báo cáo, vui lòng thử lại." kèm `Thử lại` và KHÔNG hiện số nào của lần chạy (cả trang một khối lỗi, không lỗi riêng từng thẻ); chưa chọn khách sạn: "Chọn khách sạn để xem Dashboard" | Mỗi thẻ có lỗi riêng theo khuôn FE («một khối lỗi không làm sập cả trang»): thấy được thẻ còn lại nhưng hiện số một phần, lệch BR-M15-011; báo lỗi bằng toast thì dễ bỏ sót |
| UI-15-10-5 | Điểm chung của báo cáo MOD-15 — bố cục: Dashboard là TRANG trong menu Báo cáo (không hộp thoại), đầu trang là tiêu đề + tên khách sạn, rồi hàng lọc, rồi các khối cuộn tự nhiên; giữ dòng "Số liệu lúc [giờ] · Ngày hệ thống [D]" vì SRS đòi (BR-M15-010 (c), BR-M15-084), chỉ bỏ vế "không thời gian thực" mà khuôn FE cấm | Bỏ dòng "Số liệu lúc" cho khớp khuôn FE: trái SRS và người dùng không biết số lấy lúc nào |
| UI-15-10-6 | Màn là TRANG `analytics-dashboard` đúng loại: hàng lọc, dải trạng thái, bốn thẻ `card-stat--ribbon` (lưới 4 cột đồng đều, không thẻ `--filled` nào vì cả bốn thẻ ngang hàng, SRS xếp bốn số cùng quan trọng), bảng `readonly-table` không phân trang; KHÔNG biểu đồ (R-15-10-17; khung FE dặn một con số thì dùng ô số) | Một thẻ hero `--filled` cho Tỷ lệ lấp đầy (số quan trọng nhất của GM) và ba thẻ nhỏ: nhấn mạnh hơn nhưng lệch "bốn số" ngang hàng của SRS |
| UI-15-10-7 | Nhãn số liệu (Đã chốt, Tạm tính, Chưa có số chốt) bằng dải `g-status-band` đầu trang, mảng màu duy nhất của màn; nhãn riêng của số Lũy kế ("Lũy kế tới ngày liền trước", "Tạm tính") là chữ phụ trong thẻ; catalog ghi blockKind `status-band` chỉ ở `ops-config-page` nên cần kiểm gate khi khai spec | Một pill (`g-badge`) cạnh ô Ngày xem: gọn, đúng khung đã có, nhưng ít nổi và câu giải thích dài phải ở chú thích riêng |
| UI-15-10-8 | Khi chưa nạp xong, ô số hiện "—" mờ (không phải "0") để không hiển thị Công suất 0 hay ADR 0 giả; khung có chiều cao cố định nên không nhảy (U22) | Vẽ "0" như khuôn FE (U22): đúng khuôn nhưng 0 là số hợp lệ của báo cáo nên dễ hiểu nhầm trong lúc nạp |
| UI-15-10-9 | Nút `Xem chi tiết` luôn hiện trên ba thẻ (đúng SRS), quyền mở do báo cáo đích kiểm; đích là F-15-01, F-15-02, F-15-03 với khách sạn và khoảng ngày đầu tháng tới Ngày xem | Chỉ hiện nút khi người dùng có quyền mở báo cáo đích (khuôn FE: nút «đi tới» chỉ hiện khi mở được màn đích): tránh nút bấm bị từ chối, cần thêm kiểm quyền ở màn |
| UI-15-10-10 | Không tự nạp lại định kỳ (đúng BR-M15-079); chỉ nạp khi mở, đổi khách sạn, đổi ngày, bấm `Làm mới` | Tự nạp mỗi 60 giây khi tab đang xem (dừng khi tab ẩn): số mới hơn nhưng thêm tải cho nhiều khung nhìn và ngoài SRS |
| UI-15-10-11 | Thẻ Khai báo quá hạn dùng ô cảnh báo (`card-stat--alert`) CHỈ khi Tổng lớn hơn 0, là ô duy nhất của màn có nhấn cảnh báo; thẻ ghi rõ "Tại thời điểm xem, không theo Ngày xem" | Không nhấn cảnh báo, cùng kiểu với ba thẻ kia: đồng đều nhưng dễ bỏ sót hồ sơ quá hạn |
| UI-15-10-12 | Bảng Phòng trống ngày mai hiện "Vượt N phòng" dạng pill có chữ ở ô Phòng trống khi đặt vượt; loại phòng đặt vượt không làm số của thẻ âm hay bù loại khác | Hiện số âm (-1): ngắn gọn nhưng lệch SRS ("Vượt N phòng") và `FreeRooms` không âm |
| UI-15-10-13 | Dashboard đứng đầu nhóm menu Báo cáo và KHÔNG tự động làm trang chủ sau đăng nhập (SRS: Dashboard là ưu tiên số 1 của GM nhưng không nói trang chủ) | Đặt làm trang chủ của vai trò Quản lý và Chủ sở hữu: GM thấy ngay khi đăng nhập nhưng cần gắn vai trò với trang chủ, ngoài SRS |

## Còn mở
- Giao diện: chờ dev duyệt (Q-70); chưa có nhãn `[dev duyệt …]`.
- OQ-M15-021 (SRS) — hằng số do người viết SRS đề xuất, ở đây chỉ dùng 60 giây cho một lần nạp (R-15-10-20); trần Xuất, In không áp vì Dashboard không có Xuất, In; mặc định đang dùng: 60 giây, đổi khi đo thực tế.
- OQ-M15-055 (SRS) — Phòng bán dùng ngày của `CheckInTime` (ngày nhận theo đơn), kể cả cho phòng-đêm lũy kế tháng (R-15-10-7): mặc định đang dùng là `CheckInTime` không đổi khi Check-in; chờ MOD-06 xác nhận cách xử lý Check-in lệch ngày nhận.
- OQ-M15-056 (SRS) — đọc lặp phần ngày D của VW-05, tối đa 5 lượt (R-15-10-19): chỉ gặp khi Ngày xem bằng D; mặc định đang dùng là 5 lượt, hết thì báo lỗi; đề nghị hợp đồng cho VW-05 một cách đọc nhất quán không cần lặp.
- Ngoài `open:` nhưng ghi để theo dõi: OQ-M15-047 (ADR, RevPAR khi ngày D chưa ghi tiền phòng) đã đóng ở SRS, đã áp ở R-15-10-11; OQ-M15-024 (VW-15 không công bố `IsPersonalDataCleared`) đã đóng, đã áp ở R-15-10-13.
- SRS lệch nội bộ nhỏ: BR-M15-084 viết "Đã chốt" cho mọi Ngày xem nhỏ hơn D, còn bảng Trường dữ liệu và phần Lũy kế còn có "Chưa có số chốt" khi không có dòng Close; R-15-10-14 hợp nhất hai chỗ (nhãn chung theo có hay không dòng Close), và thêm nhãn "Tạm tính" cho ngày đã mở lại chưa đóng lại là [AI đề xuất] (SRS chỉ nêu ở F-15-08).
- Tên quyền `Reporting/DashboardIndex` là [AI đề xuất], chốt ở GĐ 6. Tác nhân: tệp luồng `QUAN_LY` khớp SRS (Quản lý khách sạn, Chủ sở hữu).
