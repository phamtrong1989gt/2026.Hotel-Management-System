---
id: F-15-03
name: RevPAR (doanh thu trên phòng khả dụng)
module: Reporting
module_no: 15
actor: QUAN_LY — Quản lý khách sạn
trang_thai: de-xuat
ma: chua-sinh
sources: [16_NEW_BusinessFlow §2.13 §4, doc/modules/MOD-15_bao-cao-dashboard/04_F03_revpar-doanh-thu-tren-phong-kha-dung.md, doc/modules/MOD-15_bao-cao-dashboard/01_quy-tac-chung.md, doc/modules/MOD-15_bao-cao-dashboard/05_du-lieu.md, doc/modules/MOD-15_bao-cao-dashboard/07_nghiem-thu_F03.md, doc/modules/MOD-15_bao-cao-dashboard/08_diem-mo.md, A-09, A-10, A-54, A-59, A-60, A-67, A-74, Q-69, BR-M15-004, BR-M15-006, BR-M15-007, BR-M15-010, BR-M15-011, BR-M15-013, BR-M15-014, BR-M15-030, BR-M15-031, BR-M15-032, BR-M15-033, BR-M15-034, BR-M15-149, CF-01, DC-01, DC-05, DC-14, EP-06, GAP-34, VW-01, VW-02, VW-03, VW-05, VW-07, VW-14, XF-06, XF-13, XF-19, XF-20, XF-22, OQ-M15-021, OQ-M15-055, OQ-M15-056]
tables:
  - sql-table/TimeSystem.sql | chi-doc
  - sql-table/Hotel.sql | chi-doc
  - sql-table/HotelServiceBinding.sql | chi-doc
  - sql-table/Zone.sql | chi-doc
  - sql-table/RoomType.sql | chi-doc
  - sql-table/Room.sql | chi-doc
  - sql-table/RoomBlock.sql | chi-doc
  - sql-table/Transaction.sql | chi-doc
  - sql-table/ReservationRoom.sql | chi-doc
  - sql-table/NightAuditLog.sql | chi-doc
  - sql-table/NightAuditAvailability.sql | chi-doc
enums: [EBindingCode, EServiceNature, ERentalType, EReservationRoomStatus, ENightAuditAction, EZoneType, ERoomBlockType]
open: [Q-70, OQ-M15-021, OQ-M15-055, OQ-M15-056]
---

# F-15-03 — RevPAR (doanh thu trên phòng khả dụng)

## Mục tiêu
Cho Quản lý khách sạn xem doanh thu tiền phòng (tổng `Total`, tiền cuối khách phải thanh toán) trên mỗi phòng khả dụng (RevPAR) của MỘT khách sạn, kể cả phòng trống, theo ngày hoặc theo tháng. RevPAR gộp hiệu quả giá (ADR) và hiệu quả lấp đầy (công suất) vào một con số; ba cột tham chiếu Phòng-đêm bán, Công suất và ADR hiện cạnh để đọc. Báo cáo chỉ đọc qua khung nhìn của module khác, không ghi dữ liệu và không lưu số liệu (BR-M15-004).

Báo cáo thuộc luồng 13 "Xem dữ liệu" (tệp luồng mục 2.13), nằm ở §4 (không đổi trạng thái, không phải key quy trình); người xem chính ghi QUAN_LY ở tệp luồng, SRS ghi GM (A-54).

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO; quyền theo `Controller/Action` ở SSO, giai đoạn 1 luồng phẳng nên vai trò quản trị có mọi quyền (A-09, D12).
- Khách sạn được chọn thuộc tập khách sạn xem được khi lõi đã cấu hình phân quyền (INV-05); khách sạn đã có ngày hệ thống ở `TimeSystem` (VW-01).
- Giao dịch tiền phòng đã chép `BindingCode` lúc ghi (DC-05); VW-02, VW-03 (MOD-06), VW-05 (MOD-08), VW-07 (MOD-02) và VW-14 (MOD-11) đã công bố. MOD-15 không có bảng riêng (A-74).

## Luồng chính
**Xem báo cáo** (M15-F03-VIEW)
1. Người dùng mở báo cáo: giao diện hiện bộ lọc với giá trị mặc định (Từ ngày = ngày đầu của tháng chứa D, Đến ngày = D, Cách xem Theo ngày); ô Khách sạn chọn theo thứ tự BR-M15-001; máy chủ đọc ngày hệ thống D qua VW-01. Khách sạn chưa có ngày hệ thống: hiện "Khách sạn chưa có ngày hệ thống" và khoá nút Xem.
2. Người dùng chỉnh bộ lọc rồi bấm Xem: giao diện kiểm theo thứ tự BR-M15-006 (ngày trống hoặc sai định dạng, Từ ngày không lớn hơn Đến ngày, Đến ngày không lớn hơn D, khoảng không quá 366 ngày); sai thì báo dưới ô và không gửi.
3. Máy chủ kiểm lại mọi tham số, đối chiếu `HotelId` của yêu cầu với tập đã gán; rồi đọc VW-05 dạng tổng gom theo (`DateSystem`, `ServiceId`, `BindingCode`, `Nature`, `IsDiscountTrans`, `TaxRate`, `CreatedUser`) cho khoảng của kỳ (đọc mọi trang rồi cộng dồn; `ReadMark` theo BR-M15-010; phần ngày D đọc lặp) và cộng `Total` của nhóm `Nature` Revenue mang `BindingCode` `ROOM_DAY`, `EAL_IN`, `EAL_OUT` theo ngày hoặc tháng, tách riêng nhóm `IsDiscountTrans` true. Kỳ không có giao dịch `ROOM_DAY`: đọc `HotelServiceBinding` qua VW-07 để biết khách sạn hiện đã gán `ROOM_DAY` chưa.
4. Máy chủ đọc VW-14 lấy số phòng khả dụng đã chốt của các ngày đã đóng (dòng Close có `Id` lớn nhất của từng ngày cùng các dòng `NightAuditAvailability`), đọc `TotalRooms` của VW-02 MỘT lần dạng bảng theo khoảng ngày cho các đêm còn lại, rồi cộng thành Phòng-đêm khả dụng.
5. Máy chủ đọc VW-03 dạng đếm nhóm theo (ngày, loại phòng, `RentalType`, `Status`) bằng một truy vấn logic (đọc mọi trang rồi cộng dồn) để đếm Phòng-đêm bán cho các cột tham chiếu.
6. Máy chủ tính RevPAR, Công suất, ADR từ các tổng, tính hàng Tổng, gán nhãn Tạm tính, kiểm phép cộng, rồi trả trang đầu kèm tổng số dòng, "Số liệu lúc" và ngày hệ thống D. Lỗi hoặc quá 60 giây ở một lần đọc: dừng, không hiện số một phần.
7. Giao diện hiện bảng và hàng Tổng; đổi trang, cỡ trang: máy chủ trả trang mới. Đổi khách sạn rồi bấm Xem lại: ô ngày về mặc định theo D của khách sạn mới.

**Xuất và In** (M15-F03-EXPORT, M15-F03-PRINT, theo LF-M15-02)
1. Người dùng bấm Xuất hoặc In khi báo cáo đang hiện số liệu; hai nút khoá khi báo cáo chưa chạy hoặc đang lỗi.
2. Máy chủ chạy lại truy vấn với đúng bộ lọc của lần Xem gần nhất (kể cả Cách xem), lấy mọi dòng khớp, qua cùng các kiểm tra của bước 3 đến bước 6 (lấy `ReadMark` mới); kiểm trần dòng (Xuất 50,000, In 2,000).
3. Máy chủ ghi nhật ký của lõi TRƯỚC khi tạo tệp hoặc mở bản in; không ghi được thì dừng.
4. Máy chủ trả tệp `.xlsx` hoặc trang in kèm tiêu đề khách sạn, tên báo cáo, bộ lọc, "Số liệu lúc" của lần chạy lại và người thực hiện; không lưu tệp.

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-15-03-1 | Báo cáo thuộc luồng 13, không có key quy trình, không có trạng thái, không có hành động nhật ký quy trình; chỉ đọc. Quyền theo `Controller/Action` ở SSO (A-09); mã SRS `M15-F03-VIEW`, `M15-F03-EXPORT`, `M15-F03-PRINT` chỉ là cột truy vết. Báo cáo không có bảng chi tiết nên không có `VIEW_DETAIL`. | 16_NEW_BusinessFlow §2.13 §4, A-09, A-54, BR-M15-016 |
| R-15-03-2 | MOD-15 KHÔNG ghi dữ liệu nghiệp vụ, KHÔNG gọi lệnh ghi (CMD-01…CMD-09), KHÔNG nhận sự kiện, KHÔNG đăng ký kiểm vào cổng chặn nào, KHÔNG có bảng riêng và KHÔNG lưu số liệu báo cáo; một lần Xem, Xuất hoặc In không tạo, sửa, xoá bản ghi nào. | BR-M15-004, A-74, AC-M15-006 |
| R-15-03-3 | Mỗi lần xem tính số liệu của đúng MỘT khách sạn, chọn ở ô Khách sạn (bắt buộc), không có "Tất cả khách sạn" và không dòng cộng gộp hai khách sạn. Mặc định ô Khách sạn: tập xem được chỉ có một khách sạn thì tự chọn; không thì khách sạn chọn gần nhất ở một báo cáo bất kỳ trong cùng phiên, miễn là còn thuộc tập; chưa có thì trống và báo cáo chưa chạy. | BR-M15-001, D21, AC-M15-001, AC-M15-186 |
| R-15-03-4 | Khi đổi khách sạn, ô Từ ngày và Đến ngày về mặc định theo ngày hệ thống D của khách sạn mới; ô Cách xem giữ nguyên. | BR-M15-001, AC-M15-183 |
| R-15-03-5 | Danh sách ô Khách sạn đọc từ VW-07, gồm cả khách sạn Ngừng sử dụng kèm nhãn "Ngừng sử dụng"; khi lõi đã cấu hình phân quyền chỉ gồm khách sạn thuộc tập đã gán, chưa cấu hình (luồng phẳng) gồm mọi khách sạn. | BR-M15-002, GAP-35, INV-05, D12, AC-M15-002, AC-M15-003 |
| R-15-03-6 | Máy chủ chặn truy cập chéo khách sạn ở mọi yêu cầu, kể cả gọi thẳng API: `HotelId` của yêu cầu không thuộc tập đã gán thì từ chối "Bạn không có quyền xem dữ liệu của khách sạn này." và không trả dữ liệu; mã bản ghi trong yêu cầu (nếu có) không thuộc `HotelId` thì trả "Không tìm thấy dữ liệu." cho cả yêu cầu. | BR-M15-003, A-10, INV-05, DC-02, AC-M15-004, AC-M15-005 |
| R-15-03-7 | Dữ liệu của module khác chỉ đọc qua khung nhìn do module chủ công bố: VW-01, VW-02, VW-03, VW-05, VW-07, VW-14; KHÔNG dùng cột ngoài danh sách công bố. Phòng khả dụng chỉ lấy từ VW-02 và số chốt của VW-14; MOD-15 KHÔNG tự tính khả dụng. | BR-M15-005, AC-M15-007 |
| R-15-03-8 | Ngày hệ thống D đọc từ VW-01; mọi giá trị mặc định về ngày, nhãn Tạm tính và mọi phép so sánh ngày dùng D, không dùng ngày đồng hồ. Khách sạn chưa có ngày hệ thống: hiện "Khách sạn chưa có ngày hệ thống" và khoá nút Xem. | BR-M15-006, DC-01, AC-M15-008, AC-M15-009 |
| R-15-03-9 | Mặc định Từ ngày là ngày đầu của tháng chứa D và Đến ngày là D; khoảng tính cả hai đầu. | BR-M15-030, AC-M15-029 |
| R-15-03-10 | Giao diện kiểm bộ lọc ngày theo thứ tự và báo lỗi đầu tiên gặp, ngay dưới ô, không chạy: (1) ô ngày trống thì "Hãy chọn Từ ngày và Đến ngày", sai định dạng thì "Ngày không hợp lệ"; (2) Từ ngày không lớn hơn Đến ngày, sai thì "Từ ngày phải nhỏ hơn hoặc bằng Đến ngày"; (3) Đến ngày không lớn hơn D, sai thì "Đến ngày không được lớn hơn ngày hệ thống [D]"; (4) số ngày không quá 366, sai thì "Khoảng ngày tối đa là 366 ngày". Máy chủ kiểm lại bằng cùng điều kiện và thông điệp, không tin giao diện. | BR-M15-006, BR-M15-007, BR-M15-030, AC-M15-010, AC-M15-184 |
| R-15-03-11 | Máy chủ từ chối "Tham số không hợp lệ" và không trả dữ liệu khi `ViewMode` ngoài 0 và 1, hoặc cỡ trang ngoài 20, 50, 100. | BR-M15-006, AC-M15-184 |
| R-15-03-12 | Cách xem Theo ngày (`ViewMode` 0) cho mỗi ngày một dòng; Theo tháng (`ViewMode` 1) cho mỗi tháng lịch một dòng, chỉ cộng các ngày nằm trong khoảng đã chọn. Cột Kỳ hiển thị dd/MM/yyyy khi Theo ngày, MM/yyyy khi Theo tháng. | BR-M15-030, AC-M15-029 |
| R-15-03-13 | Dòng của ngày D (Theo ngày) và dòng của tháng chứa D (Theo tháng) ghi "Tạm tính" ở cột Số liệu kèm câu "Ngày chưa đóng, số liệu có thể đổi tới khi đóng ngày.", vì tiền phòng đêm D chưa ghi đủ trong khi phòng-đêm khả dụng của đêm D đã tính; hàng Tổng hiện chú thích "Gồm ngày hệ thống chưa đóng: số liệu của ngày [D] là Tạm tính." khi khoảng có ngày D; dòng ngày nhỏ hơn D không có nhãn. | BR-M15-030, DC-01, AC-M15-088 |
| R-15-03-14 | Doanh thu phòng của một kỳ là tổng `Total` (tiền cuối khách phải thanh toán, đã gồm thuế và phí dịch vụ, D83) của các giao dịch trong VW-05 thoả: cùng khách sạn; `Nature` Revenue (0); `DateSystem` nằm trong kỳ; `BindingCode` đã chép vào giao dịch lúc ghi là `ROOM_DAY`, `EAL_IN` hoặc `EAL_OUT` (không theo cấu hình gán hiện tại, OQ-M15-007 đã đóng). Báo cáo KHÔNG tách ba khoản, KHÔNG dùng `TotalFirstTax`, KHÔNG tính lại bằng công thức DC-04; bảng KHÔNG có cột Doanh thu thuần, Phí dịch vụ hay Thuế. | BR-M15-031, D83, DC-05, OQ-M15-004 (đã đóng), AC-M15-158 |
| R-15-03-15 | Doanh thu thuê giờ (`BindingCode` `ROOM_HOUR`) KHÔNG vào RevPAR và báo cáo này không có cột riêng cho khoản đó (khoản thuê giờ xem ở F-15-02 và F-15-04). Giao dịch đảo dấu do huỷ nằm trong tổng nên triệt tiêu giao dịch gốc; báo cáo KHÔNG lọc theo `Page`. | BR-M15-031, OQ-M15-003 (đã đóng), INV-25, AC-M15-034 |
| R-15-03-16 | Danh sách mã gán tính vào doanh thu phòng (`ROOM_DAY`, `EAL_IN`, `EAL_OUT`) viết cố định trong module: mã gán mới thêm theo CF-01 muốn vào doanh thu phòng, ADR, RevPAR phải sửa MOD-15; giao dịch mang mã gán mới hiện ở loại dịch vụ của dịch vụ đó (F-15-04) hoặc ở nhóm Dịch vụ khác (F-15-07). | BR-M15-031, CF-01, AC-M15-105 |
| R-15-03-17 | VW-05 dạng tổng gom theo (`DateSystem`, `ServiceId`, `BindingCode`, `Nature`, `IsDiscountTrans`, `TaxRate`, `CreatedUser`) cho khoảng tối đa 366 ngày là MỘT truy vấn logic: máy chủ đọc lần lượt mọi trang theo thứ tự cố định, cộng dồn rồi bỏ trang (không bỏ sót, không đếm trùng), KHÔNG tải từng giao dịch về; chỉ hiện số khi đã đọc xong mọi trang. | BR-M15-007, OQ-M15-040 (đã đóng), AC-M15-182 |
| R-15-03-18 | Đọc nhất quán một lần Xem (BR-M15-010): kỳ tách theo D thành phần các ngày đã qua và phần ngày D (chỉ có khi kỳ chứa D). Phần các ngày đã qua: lần đọc VW-05 đầu tiên không truyền `ReadMark` và nhận mốc về (`Id` lớn nhất của `Transaction` của khách sạn lúc đọc), mọi lần đọc còn lại truyền lại ĐÚNG mốc đó; mỗi lần Xem và mỗi lần chạy lại của Xuất hoặc In lấy mốc mới; `ReadMark` không hợp lệ bị VW-05 từ chối nhưng báo cáo coi là truy vấn lỗi. Kỳ chỉ gồm ngày đã qua không đọc lặp; kỳ có Từ ngày bằng D chỉ có phần ngày D. | BR-M15-010, OQ-M15-041 (đã đóng), AC-M15-014 |
| R-15-03-19 | Phần ngày D của kỳ chứa D đọc LẶP: mỗi lượt đọc lại toàn bộ phần ngày D, không truyền `ReadMark`, rồi so với lượt liền trước (số dòng giao dịch và từng tổng tiền của từng nhóm); hai lượt liên tiếp cho cùng kết quả thì nhận lượt sau, khác thì đọc lượt kế tiếp, tối đa 5 lượt; hết 5 lượt mà hai lượt cuối vẫn khác thì báo như một truy vấn lỗi [CẦN XÁC NHẬN: OQ-M15-056; mặc định 5 lượt]. | BR-M15-010 (a2), OQ-M15-056, AC-M15-238 |
| R-15-03-20 | Phòng-đêm khả dụng của một kỳ là tổng theo từng đêm của Phòng khả dụng toàn khách sạn: với mỗi đêm X và mỗi loại phòng của khách sạn lấy theo hai nguồn. Nhóm (a): X nhỏ hơn D và dòng `NightAuditLog` loại Close có `Id` lớn nhất của ngày X có dòng `NightAuditAvailability` của loại phòng đó (VW-14) thì lấy `AvailableRooms` đã chốt; loại phòng không có dòng lưu của một ngày đã có dòng lưu thì tính 0. Nhóm (b): các đêm còn lại (X bằng D chưa đóng, ngày đã đóng trước bản 0.4.0 chưa có dòng lưu, ngày bị bỏ qua khi sửa ngày hệ thống, ngày đã mở lại chưa đóng lại) lấy `TotalRooms` mà VW-02 trả cho khoảng một đêm [X, X+1); VW-02 đọc MỘT lần dạng bảng theo khoảng ngày. Cộng mọi loại phòng. | BR-M15-032, BR-M15-007, XF-13, XF-31, OQ-M15-014 (đã đóng), AC-M15-034, AC-M15-090 |
| R-15-03-21 | Đổi cấu hình phòng sau khi đóng ngày KHÔNG đổi Phòng-đêm khả dụng của đêm thuộc nhóm (a); đêm thuộc nhóm (b) vẫn đổi theo cấu hình hiện có. | BR-M15-032, OQ-M15-011 (đã đóng) |
| R-15-03-22 | Phòng trống vẫn nằm trong mẫu số; phòng bị khoá hiệu lực (`RoomBlock.Type` OutOfOrder 0 hoặc OutOfService 1, GAP-34) và phòng ngừng sử dụng KHÔNG nằm trong mẫu số; `TotalRooms` là số phòng cho thuê của khu vực loại Hotel (0), phòng thuộc khu vực Kitchen, SPA, Other không tính. | BR-M15-032, GAP-34, OQ-M15-006 (đã đóng), XF-19, AC-M15-036 |
| R-15-03-23 | RevPAR của một kỳ bằng Doanh thu phòng chia Phòng-đêm khả dụng của đúng kỳ đó, tính từ các tổng chưa làm tròn rồi làm tròn nửa lên về đồng nguyên khi hiển thị; Phòng-đêm khả dụng bằng 0 thì RevPAR hiển thị "-". RevPAR của hàng Tổng bằng tổng doanh thu phòng chia tổng phòng-đêm khả dụng, KHÔNG phải trung bình cộng các RevPAR. Ví dụ Doanh thu phòng 2,887,500 trên 8 phòng-đêm khả dụng cho RevPAR 360,938. | BR-M15-033, BR-M15-009, BR-M15-008, AC-M15-034, AC-M15-158 |
| R-15-03-24 | Ba cột tham chiếu dùng đúng định nghĩa của F-15-01 và F-15-02: Phòng-đêm bán là số phòng-đơn thuê theo ngày (`RentalType` Day) Checkin hoặc Checkout giữ đêm X (ngày của `CheckInTime` không sau X, X nhỏ hơn ngày của `CheckOutTime`; Booked, Cancel, NoShow, thuê giờ không tính), đọc từ VW-03 dạng đếm nhóm bằng một truy vấn logic; Công suất (%) bằng phòng-đêm bán chia phòng-đêm khả dụng nhân 100, làm tròn nửa lên một chữ số thập phân; ADR bằng doanh thu phòng chia phòng-đêm bán. | BR-M15-034, BR-M15-019, BR-M15-026, OQ-M15-005 (đã đóng), AC-M15-035 |
| R-15-03-25 | Phòng-đêm bán theo ngày nhận CỦA ĐƠN: `CheckInTime` của VW-03 là ngày giờ nhận theo đơn, không đổi khi Check-in sớm hoặc muộn (giờ thực ở `ActualCheckInTime`) [CẦN XÁC NHẬN: OQ-M15-055; mặc định giữ cách này]. | BR-M15-019, BR-M15-034, OQ-M15-055 |
| R-15-03-26 | RevPAR bằng ADR nhân Công suất về mặt toán học, nhưng báo cáo tính RevPAR TRỰC TIẾP từ các tổng, KHÔNG nhân hai số đã làm tròn, nên có thể lệch so với tích của hai số hiển thị (ví dụ Công suất 63.6 nhân ADR 500,000 là 318,000 trong khi RevPAR hiển thị 318,182). Công suất và ADR của cột tham chiếu hiển thị "-" khi mẫu số bằng 0 (Phòng-đêm khả dụng, Phòng-đêm bán) và không cắt về 100. | BR-M15-034, BR-M15-008, AC-M15-035 |
| R-15-03-27 | Kỳ không có giao dịch nào mang `BindingCode` `ROOM_DAY` và khách sạn hiện chưa gán `ROOM_DAY` (đọc `HotelServiceBinding` qua VW-07) thì hiện cảnh báo "Khách sạn chưa cấu hình dịch vụ tiền phòng theo ngày" và Doanh thu phòng, RevPAR, ADR hiển thị "-". Kỳ có giao dịch `ROOM_DAY` thì tính bình thường dù cấu hình gán hiện tại đã đổi hoặc đã bỏ; không có giao dịch `EAL_IN` hoặc `EAL_OUT` thì khoản tương ứng bằng 0 và KHÔNG cảnh báo. | BR-M15-034, CF-01, CR-07 |
| R-15-03-28 | Cột Giảm giá toàn đơn (không trừ vào RevPAR) là tổng `Total` của các dòng dạng tổng gom của VW-05 có `Nature` Revenue (0) và `IsDiscountTrans` true (cờ chép vào giao dịch lúc ghi, D70) trong kỳ, thường là số âm; khoản này KHÔNG nằm trong Doanh thu phòng và KHÔNG làm đổi RevPAR, cột hiện cạnh để người xem thấy phần giảm không trừ vào RevPAR. | BR-M15-149, D69, D70, AC-M15-191 |
| R-15-03-29 | Điều chỉnh sau Check-out hoặc sau đóng ngày (XF-22) mang `DateSystem` là ngày GHI nên làm RevPAR của ngày ghi tăng, giảm hoặc âm và KHÔNG đổi RevPAR của ngày cũ; RevPAR âm hiển thị số âm có dấu trừ, KHÔNG đổi thành "-" ("-" chỉ áp cho mẫu số bằng 0); điều chỉnh đã ghi xem ở F-15-12; báo cáo KHÔNG có cột riêng cho điều chỉnh sau đóng ngày. | BR-M15-149, OQ-M15-042 (đã đóng), XF-22, AC-M15-191 |
| R-15-03-30 | Báo cáo cộng các cột tiền đã lưu (đã làm tròn về đồng nguyên lúc ghi) và KHÔNG làm tròn lại; số tiền VND nguyên đồng, hiển thị có dấu phân cách hàng nghìn (dấu phẩy) và không có phần thập phân; số âm hiển thị dấu trừ; phần trăm làm tròn nửa lên một chữ số thập phân, dấu thập phân là dấu chấm. | BR-M15-008, BR-M15-009, DC-11, AC-M15-012 |
| R-15-03-31 | Mọi bảng kết quả (kể cả bảng 366 dòng theo ngày) phân trang, sắp xếp và đếm tổng ở máy chủ: cỡ trang 20, 50 hoặc 100 (mặc định 50, tối đa 100), hiện tổng số dòng; hàng Tổng tính trên TOÀN BỘ kết quả của bộ lọc, KHÔNG chỉ trang đang xem. Tối đa 366 ngày mỗi lần xem. | BR-M15-007, DC-14, AC-M15-011, AC-M15-092 |
| R-15-03-32 | Báo cáo ghi "Số liệu lúc" (ngày giờ UTC+7) của lần đọc VW-05 đầu tiên của lần Xem và ngày hệ thống D tại thời điểm đó; VW-02, VW-03 và VW-14 không có `ReadMark` nên mỗi lần gọi đọc trạng thái tại lúc gọi, chỗ lệch giữa các khung nhìn chấp nhận ở giai đoạn 1 và không có phép kiểm chéo riêng ở RevPAR [AI đề xuất: SRS chỉ nêu phép kiểm chéo cho F-15-19]. | BR-M15-010 (b) (c), AC-M15-014 |
| R-15-03-33 | Một truy vấn lỗi hoặc quá 60 giây (một lần Xem hoặc một lần Xuất), hoặc phép kiểm cộng sai (tổng các dòng khác hàng Tổng ở từng cột Doanh thu phòng, Phòng-đêm khả dụng, Phòng-đêm bán, Giảm giá toàn đơn) thì hiện "Lỗi tính báo cáo, vui lòng thử lại.", KHÔNG hiện số nào của lần chạy đó kể cả tổng một phần, và khoá Xuất và In; máy chủ ghi nhật ký máy chủ (không phải nhật ký thao tác của lõi) tên phép kiểm, `HotelId`, bộ lọc và tối đa 20 nhóm gây lệch. Thông điệp riêng của khung nhìn không chuyển cho người dùng. | BR-M15-011, AC-M15-015, AC-M15-189 |
| R-15-03-34 | Phép kiểm dữ liệu gốc của BR-M15-011 (b) (dải cảnh báo và nhãn "Lệch [n] đồng") KHÔNG áp ở báo cáo này vì bảng không có ba cột Doanh thu thuần, Phí dịch vụ, Thuế; báo cáo chỉ cộng `Total`. | [AI đề xuất], BR-M15-011 (b), BR-M15-037, AC-M15-158 |
| R-15-03-35 | Không có dữ liệu trong kỳ: hiện bảng rỗng kèm "Không có dữ liệu trong khoảng đã chọn" và hàng Tổng bằng 0. | LF-M15-01 bước 6 |
| R-15-03-36 | Xuất dùng đúng bộ lọc của lần Xem gần nhất, lấy mọi dòng khớp (không phân trang), tối đa 50,000 dòng mỗi tệp; In tối đa 2,000 dòng. Vượt trần thì KHÔNG tạo tệp, KHÔNG mở bản in, KHÔNG ghi nhật ký và hiện "Kết quả vượt [trần] dòng, hãy thu hẹp bộ lọc". Hai trần là hằng số giao diện [CẦN XÁC NHẬN: OQ-M15-021]. | BR-M15-014, OQ-M15-021, AC-M15-093 |
| R-15-03-37 | Tiêu đề tệp xuất và bản in gồm `CompanyReportTitle1`, `CompanyReportTitle2`, `Name`, `Address` và `Logo` của khách sạn (VW-07), tên báo cáo, bộ lọc, "Số liệu lúc" và người thực hiện. Tệp xuất là `.xlsx` gồm đủ các cột của bảng (kể cả cột ẩn mặc định ở màn); In mở bản xem trước in của trình duyệt; máy chủ trả tệp trong cùng yêu cầu và không lưu tệp. | BR-M15-014, VW-07, AC-M15-018 |
| R-15-03-38 | Mỗi lần Xuất hoặc In sinh MỘT dòng nhật ký của lõi (`adm.Log`) mang người thực hiện và thời điểm (do lõi ghi, DC-07), `ObjectType` là chức năng, `DepartmentId` là khách sạn, `Action` là chuỗi do PMS soạn gồm tên thao tác kèm mã truy vết `M15-F03-EXPORT` hoặc `M15-F03-PRINT`, khoảng ngày, Cách xem và số dòng của kết quả. Nhật ký ghi TRƯỚC khi tạo tệp hoặc mở bản in; không ghi được thì KHÔNG tạo tệp, KHÔNG mở bản in và hiện "Không ghi được nhật ký thao tác, vui lòng thử lại."; Xem KHÔNG ghi nhật ký. | BR-M15-013, A-67, DC-07, AC-M15-017, AC-M15-094 |
| R-15-03-39 | Dòng nhật ký Xuất và In chỉ ghi tên thao tác, bộ lọc và số dòng; báo cáo không có cột họ tên khách và không chép giá trị nào của `Customer` vào `adm.Log` (`adm.Log` chỉ ghi thêm, không xoá). | [AI đề xuất], Q-62 (1), A-67 |
| R-15-03-40 | Hai nút Xuất và In khoá khi báo cáo chưa chạy hoặc đang lỗi; nút Đặt lại bộ lọc đưa các ô lọc về mặc định và giữ nguyên khách sạn đang chọn. | BR-M15-016, LF-M15-02 bước 1, SRS bảng Hành động và nút |
| R-15-03-41 | Không có bảng đệm ở giai đoạn 1: một báo cáo chỉ được thêm bảng đệm dựng lại được (EP-06) khi đo vượt 10 giây ở cả ba lần chạy liên tiếp với khoảng 366 ngày của một khách sạn thật; chưa đo thì KHÔNG thêm [CẦN XÁC NHẬN: OQ-M15-021]. Chỉ mục phủ cho truy vấn báo cáo chưa thêm sớm (Q-69 điểm 13). | BR-M15-004, EP-06, OQ-M15-021, AC-M15-182, Q-69 |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý [AI đề xuất]. SRS MOD-15 không đặt mã `ERR-*`; thông điệp theo SRS.

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| Chưa chọn khách sạn | HOTEL_REQUIRED [AI đề xuất] | Báo cáo chưa chạy; nút Xem khoá |
| Khách sạn chưa có dòng `TimeSystem` | NO_TIME_SYSTEM [AI đề xuất] | "Khách sạn chưa có ngày hệ thống"; khoá nút Xem; lệnh gọi thẳng bị từ chối, không có bảng số liệu |
| Ô ngày trống | DATE_REQUIRED [AI đề xuất] | "Hãy chọn Từ ngày và Đến ngày" dưới ô; không gửi |
| Ngày sai định dạng | DATE_INVALID [AI đề xuất] | "Ngày không hợp lệ" dưới ô; không gửi |
| Từ ngày lớn hơn Đến ngày | DATE_ORDER [AI đề xuất] | "Từ ngày phải nhỏ hơn hoặc bằng Đến ngày"; không chạy |
| Đến ngày lớn hơn ngày hệ thống D | DATE_AFTER_SYSTEM [AI đề xuất] | "Đến ngày không được lớn hơn ngày hệ thống [D]"; không chạy; máy chủ từ chối cùng thông điệp khi gọi thẳng API |
| Khoảng quá 366 ngày | RANGE_TOO_LONG [AI đề xuất] | "Khoảng ngày tối đa là 366 ngày"; không chạy |
| `ViewMode` ngoài miền, cỡ trang ngoài 20, 50, 100 | PARAM_INVALID [AI đề xuất] | "Tham số không hợp lệ"; không trả dữ liệu |
| `HotelId` của yêu cầu không thuộc tập đã gán | FORBIDDEN_HOTEL [AI đề xuất] | "Bạn không có quyền xem dữ liệu của khách sạn này."; không trả dữ liệu nào |
| Mã bản ghi trong yêu cầu không thuộc `HotelId` của yêu cầu | NOT_FOUND | "Không tìm thấy dữ liệu." cho cả yêu cầu |
| Khách sạn chưa gán `ROOM_DAY` và kỳ không có giao dịch `ROOM_DAY` | ROOM_DAY_NOT_CONFIGURED [AI đề xuất] | Cảnh báo "Khách sạn chưa cấu hình dịch vụ tiền phòng theo ngày"; Doanh thu phòng, RevPAR, ADR "-"; không chặn báo cáo (CR-07) |
| Mọi phòng bị khoá hiệu lực hoặc không có phòng cho thuê (Phòng-đêm khả dụng bằng 0) | ZERO_DENOMINATOR [AI đề xuất] | RevPAR và Công suất hiển thị "-", không báo lỗi, không chia cho 0 |
| Một truy vấn lỗi, quá 60 giây, `ReadMark` không hợp lệ, đọc lặp ngày D hết 5 lượt vẫn khác, hoặc phép kiểm cộng sai | CALC_ERROR [AI đề xuất] | "Lỗi tính báo cáo, vui lòng thử lại."; không hiện số nào; khoá Xuất và In; ghi nhật ký máy chủ |
| Không có dữ liệu trong khoảng đã chọn | EMPTY [AI đề xuất] | Bảng rỗng kèm "Không có dữ liệu trong khoảng đã chọn", hàng Tổng bằng 0; không phải lỗi |
| Xuất hoặc In vượt trần dòng | EXPORT_TOO_LARGE [AI đề xuất] | "Kết quả vượt [50,000 hoặc 2,000] dòng, hãy thu hẹp bộ lọc"; không tạo tệp, không ghi nhật ký |
| Lõi không ghi được nhật ký thao tác | LOG_FAILED [AI đề xuất] | "Không ghi được nhật ký thao tác, vui lòng thử lại."; không tạo tệp, không mở bản in |
| Người dùng không có quyền `Reporting/RevparIndex`, `…Export` hoặc `…Print` | FORBIDDEN [AI đề xuất] | Nút tương ứng không dùng được; gọi thẳng API bị từ chối |

## Phạm vi dữ liệu & quyền
- Người xem (SRS): Quản lý khách sạn (GM); tệp luồng ghi người xem chính QUAN_LY (A-54); giai đoạn 1 luồng phẳng, vai trò quản trị có mọi quyền (D12). Mỗi lần xem chỉ thấy MỘT khách sạn thuộc tập đã gán (INV-05); máy chủ luôn lọc theo `HotelId` của yêu cầu (A-10); không có báo cáo tổng hợp nhiều khách sạn (D21).
- Quyền theo `Controller/Action` ở SSO (A-09): `Reporting/RevparIndex` (xem), `Reporting/RevparExport`, `Reporting/RevparPrint` [AI đề xuất; GĐ 6 chốt tên]. Mã truy vết SRS (không dùng làm tên quyền): M15-F03-VIEW, M15-F03-EXPORT, M15-F03-PRINT. MOD-15 không có hành động nhạy cảm theo mục 12 của hợp đồng luồng.
- Báo cáo không có cột họ tên khách và không hiện số giấy tờ (BR-M15-012).

## Tác động bảng
MOD-15 không có bảng riêng và không ghi bảng nào của PMS (A-74). Mọi truy vấn qua khung nhìn của module chủ, kèm `HotelId`; bảng dưới là bảng nguồn mà các khung nhìn đọc.

| Bảng | Thao tác | Cột |
|---|---|---|
| `TimeSystem` | SELECT | `HotelId`, `Date` (VW-01, ngày hệ thống D) |
| `Hotel` | SELECT | `Id`, `Code`, `Name`, `Status`, `Address`, `CompanyReportTitle1`, `CompanyReportTitle2`, `Logo` (ô Khách sạn, tiêu đề Xuất và In; VW-07) |
| `HotelServiceBinding` | SELECT | `HotelId`, `BindingCode`, `ServiceId` (VW-07; chỉ để cảnh báo khách sạn chưa gán `ROOM_DAY`, doanh thu phòng KHÔNG phân theo bảng này) |
| `Zone` | SELECT | `Type` (khu vực cho thuê phòng là `Type` 0) — gián tiếp qua `TotalRooms` của VW-02, MOD-15 không truy vấn trực tiếp |
| `RoomType` | SELECT | `Id`, `HotelId`, `Order`, `Status` (loại phòng của khách sạn để cộng phòng khả dụng theo loại; VW-07) |
| `Room` | SELECT | `Id`, `HotelId`, `ZoneId`, `RoomTypeId`, `Status` — gián tiếp qua `TotalRooms` của VW-02 |
| `RoomBlock` | SELECT | khoá phòng hiệu lực — gián tiếp qua `TotalRooms` của VW-02 và `AvailableRooms` của VW-14, MOD-15 không đọc trực tiếp (GAP-34) |
| `Transaction` | SELECT | qua VW-05 dạng tổng gom theo (`DateSystem`, `ServiceId`, `BindingCode`, `Nature`, `IsDiscountTrans`, `TaxRate`, `CreatedUser`): tổng `Total` có dấu và số dòng giao dịch cho khoảng `DateSystem` tối đa 366 ngày, kèm `ReadMark` (`Id` lớn nhất của khách sạn lúc đọc); báo cáo chỉ dùng `Total` |
| `ReservationRoom` | SELECT | qua VW-02 (tính `TotalRooms`, `HeldRooms`) và VW-03 dạng đếm nhóm theo (ngày, loại phòng, `RentalType`, `Status`): `HotelId`, `RoomTypeId`, `Status`, `RentalType`, `CheckInTime`, `CheckOutTime` |
| `NightAuditLog` | SELECT | `Id`, `HotelId`, `Date`, `Action` (chỉ dòng Close, `Id` lớn nhất của từng ngày; VW-14) |
| `NightAuditAvailability` | SELECT | `NightAuditLogId`, `RoomTypeId`, `AvailableRooms` (không có `HotelId`: khách sạn suy ra từ dòng Close mang `NightAuditLogId`) |
| `adm.Log` (lõi) | INSERT | một dòng cho mỗi lần Xuất hoặc In (R-15-03-38, R-15-03-39); Xem không ghi |

Không INSERT, UPDATE, DELETE bảng nào của PMS; không phát sự kiện, không nhận sự kiện (không khai `EventOutbox` hay `EventInbox`).

## Giao diện
[AI đề xuất — chờ dev duyệt, Q-70] Căn cứ: loại màn, nút và thông báo lấy từ khung FE (`analytics-dashboard` theo mục "Khuôn chuẩn màn XUẤT SỔ / THỐNG KÊ" của `ux/kinds/analytics-dashboard.md`; khối `readonly-table` có `paging: true`, `g-empty-state`, `g-error-state`, `g-note` trong `fe-ui-catalog.yaml`); nhãn ô, cột, nút và thông điệp lấy từ bảng Hành động và nút, Trường dữ liệu của SRS (`04_F03_revpar-doanh-thu-tren-phong-kha-dung`) và AC-M15-034…036, 087…091, 105, 158, 191. **SRS chỉ mô tả bằng chữ, không có mockup** (bản cũ chưa có báo cáo này), nên bố cục là thiết kế mới của AI (D10). Điểm khung chưa kiểm template: `readonly-table` phân trang ở máy chủ có hàng Tổng tính trên toàn kết quả và cấu hình cột ẩn mặc định; nút `In` cho bảng nhiều trang.

**Màn và luồng.** M1 Báo cáo RevPAR (trang, `analytics-dashboard`, một báo cáo chỉ đọc) → `Xuất Excel` tải tệp `.xlsx` ngay; `In` mở bản xem trước in của trình duyệt. Không có hộp chi tiết (SRS không có `VIEW_DETAIL`), không có hộp xác nhận, không có màn thêm, sửa, xoá. **Màn xem thông tin (D11):** báo cáo tổng hợp theo kỳ, dòng không là bản ghi nên KHÔNG đề xuất màn xem.

**M1 — Báo cáo RevPAR.** Đầu trang: `g-header` tiêu đề "RevPAR (doanh thu trên phòng khả dụng)" kèm tên khách sạn đang xem, nút trợ giúp. *Hàng lọc* (một hàng flex-wrap, ô cỡ `sm`, rộng theo nội dung):
| Ô (nhãn) | Bắt buộc | Loại ô | Ghi chú |
|---|---|---|---|
| Khách sạn | có | ô chọn (`ct-field type="select"`) | khách sạn Ngừng sử dụng kèm nhãn "Ngừng sử dụng"; mặc định theo R-15-03-3 |
| Từ ngày · Đến ngày | có | hai ô ngày CÙNG MỘT hàng | mặc định ngày đầu tháng chứa D và D; lỗi hiện dưới ô theo R-15-03-10 |
| Cách xem | có | nhóm nút phân đoạn (`ct-field type="choice"`): Theo ngày · Theo tháng | mặc định Theo ngày |
Cuối hàng: nút `Xem` (chính; khoá khi chưa chọn khách sạn, khách sạn chưa có ngày hệ thống hoặc đang chạy), nút icon `Đặt lại bộ lọc`, rồi `Xuất Excel` và `In` (`outlined`, giữ chữ; khoá khi chưa chạy, đang lỗi hoặc đang xử lý, tooltip nêu lý do; ẩn khi không có quyền). Dải thông tin dưới hàng lọc: "Ngày hệ thống [dd/MM/yyyy] · Số liệu lúc [dd/MM/yyyy HH:mm]". Khi thiếu cấu hình `ROOM_DAY`: `g-note` tông cảnh báo "Khách sạn chưa cấu hình dịch vụ tiền phòng theo ngày" ngay trên thẻ kết quả.

*Thẻ kết quả* (`g-card--titled` lấp phần còn lại): đầu thẻ "RevPAR" kèm phụ đề "[Từ] – [Đến] · [Theo ngày hoặc Theo tháng] · [N] dòng". Bảng tám cột hiện mặc định: STT · Kỳ (dd/MM/yyyy hoặc MM/yyyy, kèm pill "Tạm tính" ở dòng ngày D hoặc tháng chứa D) · Doanh thu phòng · Phòng-đêm khả dụng · RevPAR (cột chính, chữ đậm) · Công suất (%) (tham chiếu) · ADR (tham chiếu) · Giảm giá toàn đơn (không trừ vào RevPAR). Cột Phòng-đêm bán (tham chiếu) ẩn mặc định, bật ở cấu hình cột; tệp Xuất và bản In có đủ chín cột cùng cột Số liệu. Hàng Tổng ở chân bảng (RevPAR của hàng Tổng là tổng doanh thu chia tổng phòng-đêm khả dụng). Dòng chú thích `g-note` dưới bảng: "Gồm ngày hệ thống chưa đóng: số liệu của ngày [D] là Tạm tính." khi khoảng có D. Chân thẻ: phân trang, ô chọn 20 · 50 · 100 dòng, "Tổng [N] dòng". Tiền căn phải, số âm có dấu trừ, ô mẫu số 0 hiện "-". Tiêu đề cột RevPAR có `title` "Doanh thu phòng chia phòng-đêm khả dụng, kể cả phòng trống; tính từ các tổng, không nhân hai số đã làm tròn".

*Trạng thái.* Chưa chạy (chưa có khách sạn): `g-empty-state` "Chọn khách sạn rồi bấm Xem để lập báo cáo". Khách sạn chưa có ngày hệ thống: `g-note` "Khách sạn chưa có ngày hệ thống", ẩn thẻ kết quả, khoá `Xem`. Đang tải: `g-skeleton` ở thẻ kết quả lần đầu, giữ dữ liệu cũ kèm vạch tiến trình khi đổi trang; chờ quá 10 giây kèm chữ "Đang tính báo cáo…". Rỗng: "Không có dữ liệu trong khoảng đã chọn" và hàng Tổng 0. Lỗi: `g-error-state` "Lỗi tính báo cáo, vui lòng thử lại." kèm `Thử lại`, không hiện số, khoá `Xuất Excel` và `In`. Xuất: toast "Đang tạo tệp…" rồi tải `Revpar_<HotelId>_<yyyyMMdd_HHmmss>.xlsx`; vượt trần hoặc lỗi nhật ký: toast lỗi đúng thông điệp ở bảng Ngoại lệ. In: mở bản xem trước in.

*Bản in.* Đầu in: tên, địa chỉ khách sạn, `CompanyReportTitle1`, `CompanyReportTitle2`, logo; tiêu đề "REVPAR (DOANH THU TRÊN PHÒNG KHẢ DỤNG)"; khoảng ngày, Cách xem; "Số liệu lúc"; người thực hiện. Bảng đủ các cột (mọi dòng khớp bộ lọc, dòng tiêu đề lặp mỗi trang), hàng Tổng, các dòng chú thích.

**Hình phác (M1).**
```
 M1  RevPAR (doanh thu trên phòng khả dụng) · KS Demo                                       [?]
 Khách sạn [KS Demo v]  Từ ngày [09/11/2026]  Đến ngày [11/11/2026]  Cách xem (Theo ngày | Theo tháng)
 [Xem] [x]   [Xuất Excel] [In]
 Ngày hệ thống 11/11/2026 · Số liệu lúc 11/11/2026 21:05
 +-- RevPAR · 09/11/2026 – 11/11/2026 · Theo ngày · 3 dòng ------------------------------------------+
 | STT Kỳ                 DT phòng   PĐ khả dụng   RevPAR  Công suất  ADR       Giảm giá toàn đơn     |
 |  1  09/11/2026       1,500,000        8        187,500    37.5    500,000              0           |
 |  2  10/11/2026       2,600,000        8        325,000    62.5    520,000       -250,000           |
 |  3  11/11/2026 [Tạm tính] 500,000     8         62,500    50.0    125,000              0           |
 | Tổng                 4,600,000       24        191,667    50.0    383,333       -250,000           |
 | (i) Gồm ngày hệ thống chưa đóng: số liệu của ngày 11/11/2026 là Tạm tính.                           |
 |                                 Tổng 3 dòng       Trang 1/1      [50 v]                             |
 +------------------------------------------------------------------------------------------------------+
```

**Điểm cần dev quyết** (sáu điểm đầu UI-15-03-1…6 là điểm chung của báo cáo MOD-15, cùng cách diễn đạt ở mọi báo cáo để gộp sau; từ UI-15-03-7 là điểm riêng của F-15-03)
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-15-03-1 | **Điểm chung của báo cáo MOD-15 — loại màn và bố cục.** Mỗi báo cáo là MỘT TRANG `analytics-dashboard` theo khuôn "xuất sổ / thống kê" (`g-header` tiêu đề, hàng lọc, dải thông tin, thẻ kết quả `g-card--titled` lấp phần còn lại, bảng chỉ đọc phân trang); mỗi báo cáo một mục menu riêng; chưa kiểm bằng lượt sinh thật | `list` với lọc ở tiêu đề cột (luật L4) và nút `Xuất Excel` chuẩn: quen thuộc hơn nhưng mỗi lần đổi ô lọc gọi máy chủ, lệch SRS (bộ lọc là tham số chạy rồi bấm Xem; Xuất và In dùng bộ lọc của lần Xem gần nhất); hoặc gom 19 báo cáo vào một màn có hàng tab chung (luật U21): bớt mục menu nhưng tab nặng, khó phân quyền theo báo cáo |
| UI-15-03-2 | **Điểm chung của báo cáo MOD-15 — bộ lọc khách sạn và ngày.** MỘT hàng lọc flex-wrap, ô cỡ `sm`: ô Khách sạn (bắt buộc, đứng đầu hàng; khách sạn Ngừng sử dụng kèm nhãn), các ô ngày của báo cáo CÙNG MỘT hàng (Từ ngày · Đến ngày), lỗi hiện dưới ô theo thứ tự BR-M15-006; đổi khách sạn thì ô theo danh mục về trống và ô ngày về mặc định theo D của khách sạn mới; nút `Xem` (chính) và nút icon `Đặt lại bộ lọc` (giữ khách sạn) | Bỏ ô Khách sạn, dùng khách sạn đang mở của ứng dụng (A-10): gọn hơn nhưng lệch SRS (BR-M15-001, D21: đổi khách sạn ngay trong bộ lọc) và buộc người dùng đổi ngữ cảnh toàn ứng dụng để xem khách sạn khác |
| UI-15-03-3 | **Điểm chung của báo cáo MOD-15 — chạy báo cáo.** Mở màn: khi đã xác định được khách sạn (BR-M15-001) và khách sạn có ngày hệ thống thì tự chạy MỘT lần với bộ lọc mặc định (LF-M15-01 bước 1); chưa thì hiện `g-empty-state` "Chọn khách sạn rồi bấm Xem để lập báo cáo". Sau đó đổi ô lọc KHÔNG tự chạy, chỉ chạy khi bấm `Xem`; `Xem` khoá khi chưa chọn khách sạn, khách sạn chưa có ngày hệ thống hoặc đang chạy [SRS không nói rõ có tự chạy khi mở màn] | Luôn chờ bấm `Xem` kể cả khi mở màn: thêm một thao tác nhưng không đọc số liệu ngoài ý người dùng; hoặc tự chạy mỗi lần đổi ô lọc: nhanh hơn nhưng nhiều lần đọc 366 ngày, trái "Xem lại" của LF-M15-01 bước 7 |
| UI-15-03-4 | **Điểm chung của báo cáo MOD-15 — Xuất Excel và In.** Hai nút `Xuất Excel` và `In` (`outlined`, giữ chữ) cuối hàng lọc sau `Xem`; khoá khi chưa chạy, đang lỗi hoặc đang xử lý (tooltip nêu lý do), ẩn khi không có quyền. `Xuất Excel` tải tệp `.xlsx` ngay; `In` mở bản xem trước in của trình duyệt cho MỌI dòng khớp bộ lọc (tối đa 2,000 dòng; dòng tiêu đề lặp mỗi trang); vượt trần thì báo "Kết quả vượt [trần] dòng, hãy thu hẹp bộ lọc"; mỗi lần ghi một dòng nhật ký của lõi trước khi tạo tệp; chưa kiểm khuôn in bảng nhiều trang | `In` bằng `window.print()` trên chính vùng báo cáo với kiểu in: đơn giản nhưng chỉ in được trang đang xem, trái BR-M15-014 (mọi dòng); máy chủ dựng PDF (mẫu `report-artifacts`): mẫu in ổn định nhưng ngoài SRS, cần endpoint; hoặc bỏ nút `In` và dặn dùng Excel rồi in |
| UI-15-03-5 | **Điểm chung của báo cáo MOD-15 — trạng thái đang tải, rỗng và lỗi.** Chưa chạy: `g-empty-state` có câu hướng dẫn; đang tải: `g-skeleton` lần đầu rồi giữ dữ liệu cũ kèm vạch tiến trình, chờ quá 10 giây kèm chữ trạng thái; rỗng: bảng rỗng kèm "Không có dữ liệu trong khoảng đã chọn" và hàng Tổng 0 (không phải lỗi); lỗi: `g-error-state` "Lỗi tính báo cáo, vui lòng thử lại." kèm `Thử lại`, KHÔNG hiện số một phần, khoá Xuất và In; lỗi bộ lọc hiện dưới ô, không chạy | Báo lỗi tải bằng toast rồi để vùng trống: ngắn hơn nhưng trái khung (mục "Bốn trạng thái" của `ux-global.md`) và mất chỗ bấm `Thử lại`; hiện số một phần kèm cảnh báo: trái BR-M15-011 |
| UI-15-03-6 | **Điểm chung của báo cáo MOD-15 — phân trang, hàng Tổng và nút phụ.** Phân trang máy chủ với ô chọn 20 · 50 · 100 dòng (mặc định 50) và "Tổng [N] dòng"; hàng Tổng nằm ở chân bảng, tính trên TOÀN kết quả; mọi cột tiền căn phải, số âm có dấu trừ, ô mẫu số 0 hiện "-"; không có nút `Lịch sử` (màn chỉ đọc; Xuất và In ghi nhật ký của lõi, xem ở màn nhật ký của lõi) | Thêm nút `Lịch sử` mở nhật ký lõi lọc theo chức năng để Quản lý xem ai đã xuất hoặc in khi nào: hữu ích kiểm soát, cần quyền xem nhật ký lõi; hàng Tổng cố định sát đáy khung cuộn: dễ thấy hơn nhưng chiếm chiều cao |
| UI-15-03-7 | Ô Cách xem là nhóm nút phân đoạn (`ct-field type="choice"`, hai giá trị: Theo ngày · Theo tháng), mặc định Theo ngày | Ô chọn thường: ít gọn hơn nhưng quen thuộc |
| UI-15-03-8 | Bảng hiện mặc định tám cột (STT, Kỳ, Doanh thu phòng, Phòng-đêm khả dụng, RevPAR, Công suất, ADR, Giảm giá toàn đơn) theo luật "≤ 8 cột hiện mặc định"; nhãn Tạm tính (cột Số liệu của SRS) gộp vào ô Kỳ dạng pill; cột Phòng-đêm bán (tham chiếu) ẩn mặc định, bật ở cấu hình cột; tệp Xuất và bản In có đủ cột kể cả cột Số liệu riêng; chưa kiểm `readonly-table` có cấu hình cột ẩn | Giữ cột Số liệu riêng đúng chữ SRS và hiện chín cột (cuộn ngang khi hẹp, ghim STT và Kỳ): khớp SRS nhưng trái luật tám cột; hoặc hiện cả Phòng-đêm bán và ẩn Giảm giá toàn đơn |
| UI-15-03-9 | Cột RevPAR là cột chính: chữ đậm, đứng cạnh Phòng-đêm khả dụng; ba cột tham chiếu Công suất, ADR (và Phòng-đêm bán ẩn) đứng sau, tiêu đề ghi rõ "(tham chiếu)" ở `title`; không tô màu ô số | Tô nền nhẹ cột RevPAR hoặc đưa ba tham chiếu vào một nhóm tiêu đề "Tham chiếu": dễ phân biệt nhưng thêm tầng tiêu đề cột mà `readonly-table` có thể chưa hỗ trợ |
| UI-15-03-10 | Nhãn Tạm tính là pill có viền màu `info` kèm chữ ở ô Kỳ của dòng ngày D (hoặc tháng chứa D); câu "Ngày chưa đóng, số liệu có thể đổi tới khi đóng ngày." đặt ở `title` thuần của ô và nhắc lại ở dòng chú thích dưới bảng | Hiện cả câu trong ô: đúng chữ SRS nhưng cột rộng; chữ thuần "Tạm tính" không pill: kín đáo, dễ bỏ sót |
| UI-15-03-11 | Cảnh báo thiếu cấu hình `ROOM_DAY` là `g-note` tông cảnh báo (vàng) ngay trên thẻ kết quả, kèm "-" ở Doanh thu phòng, RevPAR và ADR | Toast cảnh báo khi bấm Xem: gọn nhưng biến mất, người dùng quên lý do tại sao hiện "-"; liên kết sang màn gán dịch vụ của MOD-02: tiện nhưng thêm lối điều hướng chéo module ngoài SRS |
| UI-15-03-12 | Không có biểu đồ (SRS chỉ nêu bảng); RevPAR chỉ là cột số | Thêm biểu đồ đường RevPAR cùng ADR theo ngày (`echarts` `line`) phía trên bảng: dễ thấy xu hướng nhưng ngoài SRS, thêm thư viện biểu đồ vào màn |

## Còn mở
- Giao diện: chờ dev duyệt (Q-70); chưa có nhãn `[dev duyệt …]`. Sáu điểm UI-15-03-1…6 là điểm chung của báo cáo MOD-15, sẽ gộp với các báo cáo F-15-01, F-15-02 và F-15-04…19 khi dev duyệt.
- **OQ-M15-021** (SRS) — ba hằng số do người viết SRS đề xuất: trần Xuất 50,000 dòng, trần In 2,000 dòng, 60 giây là thời gian tối đa một lần Xem hoặc Xuất, và ngưỡng 10 giây ở ba lần chạy liên tiếp để thêm bảng đệm (R-15-03-33, R-15-03-36, R-15-03-41). Đang dùng các số này như hằng số giao diện. Hiệu năng: khối lượng đo chính thức là AC-M15-182 trên F-15-04, cùng dạng đọc VW-05 gom theo ngày và dịch vụ như F-15-03; `IX_Transaction_HotelId_DateSystem` chưa phủ `ServiceId`, `TaxRate`, `CreatedUser`, `TotalService`, `TotalTax` nên dạng gom này sẽ tra thêm dòng gốc; theo Q-69 (13) và BR-M15-004 chưa thêm chỉ mục sớm, đo rồi mới thêm bằng script `migrate` ở bảng của module chủ.
- **OQ-M15-055** (SRS) — Phòng-đêm bán (cột tham chiếu) dùng ngày của `CheckInTime` (ngày nhận theo đơn); Check-in sớm hoặc muộn hơn ngày nhận có đổi `CheckInTime` không: đang giữ `CheckInTime` không đổi khi Check-in (R-15-03-25); chờ MOD-06 xác nhận. SRS gắn câu hỏi này vào BR-M15-019 của F-15-01, nhưng ba cột tham chiếu của F-15-03 (BR-M15-034) dùng đúng cùng định nghĩa nên đưa vào `open:` của chức năng này [AI đề xuất].
- **OQ-M15-056** (SRS) — đọc lặp phần ngày hệ thống D của kỳ chứa D (hợp đồng 0.4.44, VW-05 điểm f): đang dùng tối đa 5 lượt, hết 5 lượt mà hai lượt cuối vẫn khác thì báo lỗi (R-15-03-19); đề nghị hợp đồng cho VW-05 một cách đọc nhất quán không cần lặp.
- Vì còn ba OQ trên nên `trang_thai: de-xuat`. Nếu dev xem OQ-M15-021 và OQ-M15-056 là câu chung của cả module chứ không "ở chính chức năng" và OQ-M15-055 chỉ thuộc F-15-01, thì F-15-03 có thể đổi thành `chot`.
- Ghi để theo dõi, không phải câu hỏi mở: (a) OQ-M15-042 đã đóng: không có cột điều chỉnh sau đóng ngày, RevPAR có thể âm ở ngày ghi điều chỉnh (R-15-03-29); (b) phép kiểm "Lệch [n] đồng" (BR-M15-011 b, OQ-M15-053) không áp ở F-15-03 vì bảng không có ba cột phụ (R-15-03-34, [AI đề xuất]); (c) `NightAuditAvailability` không có `HotelId` (Q-60 điểm 11), máy chủ lọc khách sạn qua dòng Close mang `NightAuditLogId`; `RoomBlock`, `Zone`, `Room` khai ở `tables:` vì `TotalRooms` của VW-02 và `AvailableRooms` của VW-14 dựa vào các bảng này (GAP-34), MOD-15 không đọc trực tiếp (`05_du-lieu.md`); (d) tệp luồng ghi người xem F-15-03 là QUAN_LY, SRS ghi GM (luồng phẳng nên chưa lệch hành vi); (e) ô Khách sạn ở bộ lọc (BR-M15-001, D21) và "client gửi `HotelId` mỗi request" (A-10) cùng áp: `HotelId` gửi đi là khách sạn đang chọn ở ô; (f) tên quyền `Reporting/Revpar*`, các mã lỗi và việc tự chạy khi mở màn (UI-15-03-3) là [AI đề xuất]; GĐ 6 chốt tên.
