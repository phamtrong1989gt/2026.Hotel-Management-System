---
id: F-15-12
name: Báo cáo kiểm soát nội bộ
module: Reporting
module_no: 15
actor: QUAN_LY — Quản lý khách sạn
trang_thai: de-xuat
ma: chua-sinh
sources: [16_NEW_BusinessFlow §2.13 §4, doc/modules/MOD-15_bao-cao-dashboard/04_F12_bao-cao-kiem-soat-noi-bo.md, doc/modules/MOD-15_bao-cao-dashboard/01_quy-tac-chung.md, doc/modules/MOD-15_bao-cao-dashboard/05_du-lieu.md, doc/modules/MOD-15_bao-cao-dashboard/07_nghiem-thu_F12.md, doc/modules/MOD-15_bao-cao-dashboard/07_nghiem-thu.md, doc/modules/MOD-15_bao-cao-dashboard/08_diem-mo.md, A-09, A-10, A-54, A-59, A-67, A-74, Q-62, Q-70, OQ-M15-021, OQ-M15-023, OQ-M15-056, BR-M15-001, BR-M15-002, BR-M15-003, BR-M15-004, BR-M15-005, BR-M15-006, BR-M15-007, BR-M15-008, BR-M15-009, BR-M15-010, BR-M15-011, BR-M15-012, BR-M15-013, BR-M15-014, BR-M15-015, BR-M15-016, BR-M15-025, BR-M15-072, BR-M15-100, BR-M15-101, BR-M15-102, BR-M15-103, BR-M15-104, BR-M15-105, BR-M15-155, XF-08, XF-16, XF-18, XF-20, XF-22, VW-01, VW-05, VW-07, VW-13, DC-05, DC-07, DC-09, SM-10, INV-20, D32, D83]
tables:
  - sql-table/TimeSystem.sql | chi-doc
  - sql-table/Hotel.sql | chi-doc
  - sql-table/Transaction.sql | chi-doc
  - sql-table/StockMovement.sql | chi-doc
  - sql-table/StockCount.sql | chi-doc
  - sql-table/StockCountLine.sql | chi-doc
enums: [EServiceNature, EBindingCode, EReferentType, EPostMode, EStockMovementType, EStockCountStatus, EStockCountLineResult]
open: [Q-70, OQ-M15-023, OQ-M15-056, OQ-M15-021]
---

# F-15-12 — Báo cáo kiểm soát nội bộ

## Mục tiêu
Cho Quản lý khách sạn và Chủ sở hữu thấy, trong một kỳ của MỘT khách sạn, **ai ghi đền bù và điều chỉnh doanh thu, bao nhiêu mỗi tháng và chiếm bao nhiêu phần trăm doanh thu phòng**, và **ai lập, ai duyệt các điều chỉnh kiểm kê kho theo từng tuần**. Hệ thống không có hạn mức và không có người duyệt thứ hai cho đền bù (D32), nên báo cáo là công cụ giám sát SAU khi ghi: chỉ hiển thị, không chặn, không duyệt, không cảnh báo giao dịch nào.

Chức năng nằm ở §4 của tệp luồng (`16_NEW_BusinessFlow.md`, luồng 13 "Xem dữ liệu", mục 2.13), KHÔNG thuộc key nào: ô tác nhân ghi `QUAN_LY` là người xem chính theo đề xuất (A-54); SRS gán Quản lý khách sạn và Chủ sở hữu.

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO; khách sạn chọn ở bộ lọc thuộc tập được gán nếu core đã cấu hình phân quyền (INV-05); giai đoạn 1 luồng phẳng (A-10, D12).
- Khách sạn đã có ngày hệ thống D (`TimeSystem`); chưa có thì không chạy được (R-15-12-5).
- Bảng nguồn đã có tệp: `TimeSystem`, `Hotel`, `Transaction`, `StockMovement`, `StockCount`, `StockCountLine`. MOD-15 không có bảng riêng, không ghi cột nào và không lưu số liệu báo cáo (BR-M15-004, A-74).

## Luồng chính
**Xem báo cáo** (M15-F12-VIEW; luồng chung LF-M15-01)
1. Người dùng mở chức năng: hệ thống hiện bộ lọc với khách sạn mặc định (R-15-12-3), `Từ ngày` là ngày đầu của tháng cách tháng chứa D hai tháng, `Đến ngày` là D (ba tháng gần nhất), Xem theo "Theo người"; chưa chọn khách sạn thì chưa chạy.
2. Người dùng chọn khách sạn: hệ thống đọc D qua VW-01; chưa có ngày hệ thống thì hiện "Khách sạn chưa có ngày hệ thống" và khoá nút Xem.
3. Người dùng chỉnh kỳ và ô Xem theo rồi bấm Xem: giao diện kiểm bộ lọc theo thứ tự của R-15-12-7; sai thì báo ngay dưới ô và không gửi.
4. Máy chủ đối chiếu `HotelId` của yêu cầu với tập đã gán, kiểm lại mọi tham số, rồi lấy mốc đọc `ReadMark` ở lần đọc VW-05 đầu tiên (R-15-12-29).
5. Phần Đền bù và điều chỉnh: máy chủ đọc VW-05 dạng danh sách phân trang (trang khác 100) lọc `Nature` Revenue, khoảng `DateSystem` và MỘT trong ba bộ lọc rời nhau — `BindingCode` `COMPENSATION` (đền bù), `PostMode` Adjustment, hoặc `ReferentType` Edit cùng `PostMode` Normal (điều chỉnh, loại dòng mang `COMPENSATION`) — cộng dồn theo (người ghi, tháng); đọc VW-05 dạng tổng gom cho doanh thu phòng làm mẫu số; nhóm theo ô Xem theo; tính Giảm trừ và tỷ lệ.
6. Phần Điều chỉnh kiểm kê: máy chủ đọc VW-13 lấy biến động Adjustment trong kỳ, dòng phiếu (kèm `UnitPrice`) và phiếu; nhóm theo (Người lập phiếu, Người duyệt, Tuần); tính số dòng và giá trị; sắp thứ tự và phân trang.
7. Hệ thống kiểm tổng, hiện hai phần kèm "Số liệu lúc" và ngày hệ thống D. Kỳ không có dữ liệu: bảng rỗng kèm "Không có dữ liệu trong khoảng đã chọn", hàng Tổng bằng 0. Một truy vấn lỗi hoặc quá 60 giây: "Lỗi tính báo cáo, vui lòng thử lại." và không hiện số nào (R-15-12-32).

**Xuất** (M15-F12-EXPORT; LF-M15-02)
1. Người dùng bấm Xuất khi báo cáo đang hiện số liệu: hệ thống chạy lại truy vấn với đúng bộ lọc của lần Xem gần nhất, lấy mọi dòng của hai phần, kiểm trần 50,000 dòng.
2. Hệ thống ghi nhật ký thao tác của lõi TRƯỚC khi tạo tệp (R-15-12-35); không ghi được thì dừng.
3. Hệ thống tạo tệp `.xlsx` hai trang tính "Đền bù và điều chỉnh" và "Điều chỉnh kiểm kê" kèm tiêu đề khách sạn, tên báo cáo, bộ lọc, "Số liệu lúc" và người thực hiện, trả về trong cùng yêu cầu. Báo cáo không có nút In.

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-15-12-1 | Báo cáo CHỈ ĐỌC: không ghi cột nào của bảng nghiệp vụ, không gọi lệnh ghi nào (CMD-01…09), không nhận sự kiện, không đăng ký kiểm tra vào cổng chặn; một lần Xem hoặc Xuất không tạo, sửa, duyệt hay xoá giao dịch, phiếu kiểm kê hay nhật ký nghiệp vụ nào. MOD-15 không có bảng riêng và không lưu số liệu báo cáo; bảng đệm dựng lại được (EP-06) chỉ thêm khi một báo cáo đo vượt 10 giây ba lần liên tiếp, chưa đo thì không thêm. | BR-M15-004, BR-M15-100, A-74, XF-20 |
| R-15-12-2 | Mỗi lần xem tính đúng MỘT khách sạn chọn ở ô Khách sạn (bắt buộc; không có "Tất cả khách sạn"; không cộng gộp hai khách sạn). Đổi khách sạn thì ô ngày về mặc định theo ngày hệ thống D của khách sạn mới; ô Xem theo giữ nguyên. | BR-M15-001, A-10, D21 |
| R-15-12-3 | Danh sách ô Khách sạn đọc qua VW-07, gồm cả khách sạn Ngừng sử dụng kèm nhãn "Ngừng sử dụng"; khi core đã cấu hình phân quyền chỉ gồm khách sạn thuộc tập đã gán, giai đoạn 1 luồng phẳng gồm mọi khách sạn. Mặc định: tập chỉ có một khách sạn thì tự chọn; không thì khách sạn chọn gần nhất ở một báo cáo bất kỳ trong phiên nếu còn thuộc tập; chưa có thì để trống và chưa chạy. | BR-M15-001, BR-M15-002, A-09, D12, INV-05 |
| R-15-12-4 | Máy chủ chặn truy cập chéo khách sạn ở mọi yêu cầu, kể cả gọi thẳng API: `HotelId` không thuộc tập đã gán thì từ chối "Bạn không có quyền xem dữ liệu của khách sạn này." và không trả dữ liệu. Yêu cầu của báo cáo này chỉ mang `HotelId`, hai ngày và `ViewMode` (không có mã bản ghi nào khác để đối chiếu); mọi dòng đọc về đều kèm `HotelId` (kể cả `StockCountLine`, `StockMovement`). Ẩn nút ở giao diện không thay được việc chặn này. | BR-M15-003, A-10, INV-05, INV-16, DC-02 |
| R-15-12-5 | Ngày hệ thống D của khách sạn đọc từ `TimeSystem` qua VW-01; mọi mặc định ngày và phép so ngày dùng D, không dùng ngày đồng hồ. Khách sạn chưa có ngày hệ thống thì hiện "Khách sạn chưa có ngày hệ thống" và khoá nút Xem. | BR-M15-006, DC-01, VW-01 |
| R-15-12-6 | Phạm vi: đúng một khách sạn và một kỳ tính cả hai đầu, tối đa 366 ngày; `Đến ngày` KHÔNG lớn hơn D; mặc định `Từ ngày` là ngày đầu của tháng cách tháng chứa D hai tháng và `Đến ngày` là D (ba tháng gần nhất). Hai phần của báo cáo dùng CÙNG bộ lọc ngày. | BR-M15-100, AC-M15-114 |
| R-15-12-7 | Giao diện kiểm theo thứ tự và báo lỗi đầu tiên gặp, ngay dưới ô, không gửi: (1) ngày trống "Hãy chọn Từ ngày và Đến ngày", sai định dạng "Ngày không hợp lệ"; (2) `Từ ngày` lớn hơn `Đến ngày` "Từ ngày phải nhỏ hơn hoặc bằng Đến ngày"; (3) `Đến ngày` lớn hơn D "Đến ngày không được lớn hơn ngày hệ thống [D]"; (4) quá 366 ngày "Khoảng ngày tối đa là 366 ngày". Máy chủ kiểm lại cùng điều kiện và cùng thông điệp; `ViewMode` ngoài 0, 1, 2 hoặc cỡ trang ngoài 20, 50, 100 bị từ chối "Tham số không hợp lệ" và không trả dữ liệu. Cả hai ô ngày đều bắt buộc: ô trống là lỗi (1), không tự lấy mặc định (xem điểm lệch (a) ở Còn mở). | BR-M15-006, BR-M15-007, AC-M15-114, AC-M15-184 |
| R-15-12-8 | Báo cáo có hai phần: Đền bù và điều chỉnh (đọc VW-05) và Điều chỉnh kiểm kê (đọc VW-13 và VW-07). Dữ liệu của module khác chỉ đọc qua khung nhìn công bố; báo cáo KHÔNG đọc VW-16 (khiếu nại), KHÔNG ghi, KHÔNG chặn, KHÔNG duyệt và KHÔNG cảnh báo giao dịch nào: chỉ hiển thị để quản lý giám sát (đền bù không hạn mức và không người duyệt thứ hai). | BR-M15-100, BR-M15-005, D32, XF-16, AC-M15-114 |
| R-15-12-9 | Giao dịch đền bù là giao dịch trong VW-05 cùng khách sạn có `Nature` Revenue (0), `BindingCode` `COMPENSATION` (mã gán đã chép vào giao dịch lúc ghi, đọc bằng bộ lọc `BindingCode` của VW-05; KHÔNG theo dịch vụ đang gán nên đổi gán dịch vụ không làm đền bù cũ rơi khỏi báo cáo), `Page` khác 100 và `DateSystem` trong kỳ. | BR-M15-101, DC-05, CF-01, AC-M15-233 |
| R-15-12-10 | Đền bù lưu số lượng âm nên ba khoản của giao dịch âm; báo cáo hiện Tổng cộng (số đối của tổng `Total`, số chính) và Trong đó doanh thu thuần (số đối của tổng `TotalFirstTax`, cột phụ) là số dương. Số giao dịch chỉ đếm giao dịch `Page` khác 100; giao dịch đã huỷ (cặp ở trang 100) không đếm và không có giá trị. Khách sạn chưa gán dịch vụ `COMPENSATION` thì phần đền bù bằng 0 và KHÔNG cảnh báo. | BR-M15-101, DC-09, GAP-14, AC-M15-115 |
| R-15-12-11 | Giao dịch điều chỉnh là giao dịch trong VW-05 cùng khách sạn có `Nature` Revenue (0), `BindingCode` khác `COMPENSATION`, `Page` khác 100, `DateSystem` trong kỳ và thuộc MỘT trong hai nhóm: `ReferentType` Edit (2) (điều chỉnh một phần, trả hàng, điều chỉnh sau Check-out hoặc sau đóng ngày); hoặc `PostMode` Adjustment kể cả khi không có giao dịch gốc (dòng bổ sung `ROOM_DAY` của Điều chỉnh sau Check-out cho đêm đã đóng ngày). | BR-M15-102, XF-08, XF-22, GAP-20, AC-M15-116 |
| R-15-12-12 | Máy chủ đọc HAI tập rời nhau để không đếm trùng: tập một lọc `PostMode` Adjustment; tập hai lọc `ReferentType` Edit và `PostMode` Normal (cột trống đọc là Normal). Dòng có cả Edit lẫn Adjustment chỉ vào tập một. Bộ lọc `BindingCode` của VW-05 chỉ nhận danh sách giá trị nên dòng mang `COMPENSATION` bị loại ở máy chủ MOD-15 sau khi đọc; mỗi giao dịch chỉ vào MỘT nhóm. | BR-M15-102, BR-M15-007, AC-M15-233 |
| R-15-12-13 | Tổng cộng và Trong đó doanh thu thuần của điều chỉnh là số đối của tổng (dương khi điều chỉnh làm giảm doanh thu, âm khi làm tăng). Dòng Payment, Deposit, Refund và Receivable của cặp điều chỉnh KHÔNG tính vì không phải doanh thu; giao dịch đền bù chỉ tính ở đền bù, không tính lại ở điều chỉnh. | BR-M15-102, DC-09, AC-M15-116 |
| R-15-12-14 | Dòng bổ sung `ROOM_DAY` của Điều chỉnh sau Check-out (`PostMode` Adjustment, không có giao dịch gốc, Revenue dương, mang ngày hệ thống hiện tại) vào nhóm Điều chỉnh của báo cáo này nhưng KHÔNG bị loại khỏi Doanh thu phòng của ngày ghi ở các báo cáo doanh thu (chỉ F-15-12 phân loại dòng này); dòng điều chỉnh một phần (`ReferentType` Edit, `PostMode` Normal) là Revenue âm kể cả khi kế thừa `BindingCode` `ROOM_DAY`, nên làm giảm Doanh thu phòng. | BR-M15-102, BR-M15-155, BR-M15-072, AC-M15-244 |
| R-15-12-15 | Phạm vi báo cáo là ba nhóm: đền bù, điều chỉnh doanh thu và điều chỉnh kiểm kê. Báo cáo KHÔNG đếm huỷ giao dịch đã thu (cặp ở trang 100), Huỷ và ghi lại (`ReferentType` Replace), giảm giá toàn đơn (`IsDiscountTrans`) và hoàn tiền. Dưới bảng phần Đền bù và điều chỉnh có dòng chú thích "Báo cáo chỉ gồm đền bù, điều chỉnh doanh thu và điều chỉnh kiểm kê; không gồm huỷ giao dịch, giảm giá toàn đơn và hoàn tiền." (Xuất giữ chú thích). | BR-M15-155, D32, AC-M15-202 |
| R-15-12-16 | Người ghi là `CreatedUser` của giao dịch (DC-07), hiện tên người dùng của lõi (không tìm thấy thì hiện mã [AI đề xuất]); không có ở cách xem Theo tháng. Tháng là tháng lịch của `DateSystem` (hiện MM/yyyy), chỉ gồm ngày nằm trong khoảng; không có ở cách xem Theo người. | BR-M15-103, DC-07 |
| R-15-12-17 | Giảm trừ bằng Tổng cộng đền bù cộng Tổng cộng điều chỉnh (tổng `Total`, tiền cuối khách phải thanh toán, D83); cột Trong đó doanh thu thuần (tổng `TotalFirstTax`) chỉ là cột phụ và không vào Giảm trừ. | BR-M15-103, D83, BR-M15-009 |
| R-15-12-18 | Mẫu số của tỷ lệ là Doanh thu phòng tính như ADR: tổng `Total` của giao dịch Revenue mang `BindingCode` `ROOM_DAY`, `EAL_IN`, `EAL_OUT` có `DateSystem` trong khoảng, cặp huỷ tự triệt tiêu; thuê giờ (`ROOM_HOUR`) và mã gán mới không vào mẫu số. Theo người dùng doanh thu phòng cả kỳ của khách sạn; Theo tháng và Theo người và tháng dùng doanh thu phòng của tháng (tháng chỉ có một phần trong kỳ thì chỉ cộng phần đó). | BR-M15-103, BR-M15-025, AC-M15-117 |
| R-15-12-19 | Tỷ lệ (%) bằng Giảm trừ chia Doanh thu phòng nhân 100, làm tròn nửa lên một chữ số thập phân; mẫu số bằng 0 thì hiện "-", không báo lỗi. Hàng Tổng tính trên toàn bộ kết quả, với tỷ lệ bằng tổng Giảm trừ chia doanh thu phòng của cả kỳ. | BR-M15-103, BR-M15-008, BR-M15-009, AC-M15-117 |
| R-15-12-20 | Thứ tự dòng phần Đền bù và điều chỉnh: Theo người thì Giảm trừ giảm dần; Theo tháng thì tháng tăng dần; Theo người và tháng thì tháng tăng dần rồi Giảm trừ giảm dần. | BR-M15-103 |
| R-15-12-21 | Ô Xem theo (`ViewMode`: 0 Theo người, 1 Theo tháng, 2 Theo người và tháng; mặc định 0) CHỈ áp cho phần Đền bù và điều chỉnh, không áp cho phần Điều chỉnh kiểm kê; giá trị ngoài miền bị từ chối "Tham số không hợp lệ". | BR-M15-103, BR-M15-006 |
| R-15-12-22 | Định nghĩa người ghi (`CreatedUser`), điều chỉnh (`ReferentType` Edit hoặc `PostMode` Adjustment, không phải đền bù), mẫu số tỷ lệ và tuần bắt đầu thứ Hai do người viết SRS đề xuất, chờ Quản lý khách sạn xác nhận. | BR-M15-103, BR-M15-104, OQ-M15-023 (mở) |
| R-15-12-23 | Phần Điều chỉnh kiểm kê liệt kê biến động kho loại Adjustment (`EStockMovementType` 2) có `Date` trong kỳ của khách sạn từ VW-13; mỗi dòng kho nối với dòng phiếu kiểm kê qua `StockCountLine.StockMovementId` và với phiếu `StockCount`. Chỉ phiếu Posted (2) có dòng Adjustment. | BR-M15-104, XF-18, SM-10, INV-20 |
| R-15-12-24 | Người lập phiếu là `StockCount.CreatedUser`; Người duyệt là `StockCount.ResolvedUser` ("-" khi phiếu không qua duyệt người thứ hai); dòng Adjustment không nối được với phiếu hiện "-" ở cả hai cột người. Hiện tên người dùng của lõi, không hiện họ tên hay số giấy tờ của khách. | BR-M15-104, BR-M15-105, BR-M15-012, AC-M15-118 |
| R-15-12-25 | Báo cáo chỉ đếm dòng có biến động Adjustment nối được qua `StockCountLine.StockMovementId` (Kết quả Đã ghi, 1). Dòng có Kết quả Khớp (2) hoặc Bỏ qua do sản phẩm không còn theo dõi kho (4, `Skipped`) không có biến động nên không vào số dòng giảm tồn hay tăng tồn và không thành cột riêng; báo cáo KHÔNG đếm dòng phiếu theo `Result`. | BR-M15-104, AC-M15-243 |
| R-15-12-26 | Tuần là tuần lịch từ thứ Hai đến Chủ nhật của `StockMovement.Date`, ghi bằng ngày thứ Hai ("Tuần từ dd/MM/yyyy"). Mỗi dòng nhóm theo (Người lập phiếu, Người duyệt, Tuần) với Số dòng giảm tồn (`Quantity` âm), Giá trị giảm tồn, Số dòng tăng tồn (`Quantity` dương), Giá trị tăng tồn; giá trị là tổng của giá trị tuyệt đối `Quantity` nhân `StockCountLine.UnitPrice` đã chép vào dòng phiếu lúc ghi nên cố định, KHÔNG đổi khi đổi giá bán và KHÔNG đọc `Product.Price`. Dòng phiếu có `UnitPrice` trống (ghi trước bản 0.4.46) đóng góp giá trị 0 và vẫn đếm vào số dòng. | BR-M15-104, BR-M15-155, AC-M15-118, AC-M15-202 |
| R-15-12-27 | Thứ tự phần Điều chỉnh kiểm kê: Tuần giảm dần rồi Giá trị giảm tồn giảm dần. Không có cột số lượng vì số lượng của các sản phẩm khác đơn vị không cộng được. Bảng này là lưới đỡ cho việc kiểm soát phiếu kiểm kê lệch lớn của MOD-12 (ai lập, ai duyệt, tuần nào nhiều điều chỉnh giảm tồn), không thay bước duyệt của MOD-12. | BR-M15-104, XF-18 |
| R-15-12-28 | Cách đọc phần Đền bù và điều chỉnh: VW-05 dạng danh sách phân trang (trang khác 100) lọc `Nature` Revenue, khoảng `DateSystem` và một trong ba bộ lọc rời nhau (`BindingCode` `COMPENSATION`; `PostMode` Adjustment; `ReferentType` Edit cùng `PostMode` Normal), máy chủ cộng dồn từng trang vào bộ đếm theo (người ghi, tháng) rồi bỏ trang, KHÔNG giữ toàn bộ dòng; mẫu số doanh thu phòng đọc VW-05 dạng tổng gom theo (`DateSystem`, `ServiceId`, `BindingCode`, `Nature`, `IsDiscountTrans`, `TaxRate`, `CreatedUser`) đọc mọi trang rồi cộng dồn. Không đọc mọi giao dịch của kỳ. | BR-M15-007, BR-M15-102, BR-M15-155, AC-M15-202 |
| R-15-12-29 | Đọc nhất quán: kỳ tách theo D thành các ngày đã qua (mọi lần đọc VW-05 của lần Xem, và của mỗi lần chạy lại của Xuất, truyền cùng `ReadMark` nhận ở lần đọc đầu) và phần ngày D (chỉ khi kỳ chứa D; đọc LẶP không truyền mốc, so hai lượt liền nhau, tối đa 5 lượt rồi báo như một truy vấn lỗi). Khung nhìn khác (VW-13) không có mốc: mỗi lần gọi đọc trạng thái tại lúc gọi. "Số liệu lúc" ghi mốc của lần đọc VW-05 đầu tiên và ngày hệ thống D. | BR-M15-010, OQ-M15-056 (mở) |
| R-15-12-30 | Hai phần phân trang, lọc và đếm RIÊNG ở máy chủ (DC-14): cỡ trang 20, 50, 100 (mặc định 50, tối đa 100) cho mỗi phần; mỗi phần hiện tổng số dòng khớp và hàng Tổng tính trên TOÀN BỘ kết quả của bộ lọc, không chỉ trang đang xem; tỷ lệ của hàng Tổng tính từ tổng. | BR-M15-007, BR-M15-105, DC-14 |
| R-15-12-31 | Số tiền là VND số nguyên đồng, hiện dấu phân cách hàng nghìn (phẩy), không phần thập phân, số âm hiện dấu trừ; phần trăm một chữ số thập phân, dấu chấm thập phân. Báo cáo cộng các cột tiền đã lưu, KHÔNG làm tròn lại và KHÔNG tính lại bằng DC-04. | BR-M15-008, BR-M15-009, DC-11, DC-04 |
| R-15-12-32 | Một truy vấn lỗi hoặc quá 60 giây cho một lần Xem hoặc Xuất, hoặc một phép kiểm cộng sai (hàng Tổng khác tổng các dòng), thì hiện "Lỗi tính báo cáo, vui lòng thử lại." và KHÔNG hiện số nào của lần chạy đó, kể cả tổng một phần; Xuất khoá. Máy chủ ghi nhật ký máy chủ (không phải nhật ký thao tác của lõi) tên phép kiểm, `HotelId`, bộ lọc và tối đa 20 mã gây lệch. Thông điệp riêng của khung nhìn ("Mốc đọc không hợp lệ") không chuyển cho người dùng. | BR-M15-011, BR-M15-010 |
| R-15-12-33 | Báo cáo KHÔNG hiện họ tên hay số giấy tờ của khách, chỉ hiện tên người dùng của lõi (người ghi, người lập, người duyệt); báo cáo không có cột Ghi chú văn bản tự do của giao dịch hay của biến động kho nên không đọc và không hiện chúng. | BR-M15-105, BR-M15-012 |
| R-15-12-34 | Xuất tạo tệp Excel `.xlsx` hai trang tính "Đền bù và điều chỉnh" (kèm chú thích của R-15-12-15) và "Điều chỉnh kiểm kê", mọi dòng khớp bộ lọc tới trần 50,000 dòng; báo cáo KHÔNG có nút In (chỉ có VIEW và EXPORT). | BR-M15-105, BR-M15-014, BR-M15-016 |
| R-15-12-35 | Mỗi lần Xuất PHẢI ghi một dòng nhật ký thao tác của lõi (`adm.Log`), mang người thực hiện, thời điểm, tên báo cáo, khách sạn (`DepartmentId`) và bộ lọc; ghi TRƯỚC khi tạo tệp; không ghi được thì KHÔNG tạo tệp và hiện "Không ghi được nhật ký thao tác, vui lòng thử lại."; Xem không ghi nhật ký. | BR-M15-013, D14, INV-14, A-67, AC-M15-094 |
| R-15-12-36 | Dòng nhật ký Xuất chỉ ghi bộ lọc bằng ngày và mã (khách sạn, kỳ, cách xem), không ghi tên khách, số giấy tờ hay bất kỳ dữ liệu cá nhân nào (bảy cột cá nhân của `Customer` và mọi bản chép của chúng), vì `adm.Log` chỉ ghi thêm, không xoá. | [AI đề xuất], Q-62, A-67 |
| R-15-12-37 | Xuất lấy đúng bộ lọc của lần Xem gần nhất và mọi dòng khớp (không phân trang) nhưng không quá trần 50,000 dòng; vượt thì KHÔNG tạo tệp, hiện "Kết quả vượt 50,000 dòng, hãy thu hẹp bộ lọc" và không ghi nhật ký. Tiêu đề tệp gồm `CompanyReportTitle1`, `CompanyReportTitle2`, `Name`, `Address`, `Logo` của khách sạn (VW-07), tên báo cáo, bộ lọc, "Số liệu lúc" và người thực hiện; chạy ở máy chủ, trả tệp trong cùng yêu cầu, không lưu tệp. Trần 50,000 dòng và mốc 60 giây là hằng số giao diện, chờ xác nhận. | BR-M15-014, OQ-M15-021 (mở), AC-M15-093 |
| R-15-12-38 | Mã hành động SRS (cột truy vết, không dùng làm tên quyền): `M15-F12-VIEW`, `M15-F12-EXPORT`; hai mã mới khai `default: deny` (CR-13). Quyền theo `Controller/Action` ở SSO (A-09): `Reporting/InternalControl` (xem) và `Reporting/InternalControlExport` (xuất) [AI đề xuất tên]; giai đoạn 1 luồng phẳng, vai trò quản trị có tất cả quyền (D12). MOD-15 không có hành động nhạy cảm. | BR-M15-016, A-09, D12, CR-13 |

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
| Truy vấn lỗi, quá 60 giây, hoặc phép kiểm cộng sai | REPORT_FAILED | "Lỗi tính báo cáo, vui lòng thử lại."; không hiện số nào; Xuất khoá |
| Khách sạn chưa gán dịch vụ `COMPENSATION` | (không lỗi) | Phần đền bù bằng 0, KHÔNG cảnh báo |
| Dòng Adjustment không nối được phiếu kiểm kê | (không lỗi) | Hiện "-" ở Người lập phiếu và Người duyệt, vẫn đếm |
| Kỳ không có dữ liệu | (không lỗi) | Bảng rỗng kèm "Không có dữ liệu trong khoảng đã chọn"; hàng Tổng bằng 0; tỷ lệ "-" |
| Xuất vượt 50,000 dòng | EXPORT_LIMIT | "Kết quả vượt 50,000 dòng, hãy thu hẹp bộ lọc"; không tạo tệp, không ghi nhật ký |
| Không ghi được nhật ký thao tác của lõi | LOG_FAILED | "Không ghi được nhật ký thao tác, vui lòng thử lại."; không tạo tệp |

## Phạm vi dữ liệu & quyền
- Người dùng chỉ xem đúng MỘT khách sạn mỗi lần, chọn ở ô Khách sạn; khi core đã cấu hình phân quyền chỉ thấy khách sạn thuộc tập đã gán, giai đoạn 1 luồng phẳng thấy mọi khách sạn (A-10, A-56, D12). Máy chủ chặn truy cập chéo khách sạn kể cả khi gọi thẳng API (R-15-12-4).
- Báo cáo hiện tên người dùng của lõi (người ghi, người lập, người duyệt) nhưng không hiện dữ liệu cá nhân của khách. SRS gán Quản lý khách sạn và Chủ sở hữu, tệp luồng ghi `QUAN_LY`.
- Hai quyền theo `Controller/Action` ở SSO (A-09): `Reporting/InternalControl`, `Reporting/InternalControlExport` [AI đề xuất tên]. Mã truy vết SRS: `M15-F12-VIEW`, `M15-F12-EXPORT`. Không có quyền ghi vì chức năng không ghi.

## Tác động bảng
Toàn bộ là SELECT qua khung nhìn công bố (VW-xx); chức năng không INSERT, UPDATE hay DELETE bảng nghiệp vụ nào.

| Bảng | Thao tác | Cột |
|---|---|---|
| `TimeSystem` | SELECT | `HotelId`, `Date` (ngày hệ thống D, VW-01) |
| `Hotel` | SELECT | `Id`, `Code`, `Name`, `Status`, `Address`, `CompanyReportTitle1`, `CompanyReportTitle2`, `Logo` (ô Khách sạn và tiêu đề tệp Xuất, VW-07) |
| `Transaction` | SELECT | `HotelId`, `Nature`, `BindingCode`, `Page`, `ReferentType`, `PostMode`, `DateSystem`, `CreatedUser`, `TotalFirstTax`, `Total` (VW-05: danh sách phân trang cho đền bù và điều chỉnh, dạng tổng gom cho doanh thu phòng; không phải bảng riêng của MOD-15) |
| `StockMovement` | SELECT | `Id`, `HotelId`, `Type`, `Quantity`, `Date` (VW-13; chỉ dòng Adjustment trong kỳ) |
| `StockCountLine` | SELECT | `StockCountId`, `HotelId`, `StockMovementId`, `UnitPrice` (VW-13; nối dòng kho với dòng phiếu) |
| `StockCount` | SELECT | `Id`, `HotelId`, `Status`, `CreatedUser`, `ResolvedUser` (VW-13; Người lập phiếu và Người duyệt) |
| `adm.User` (lõi) | SELECT | `Id`, `DisplayName` — hiện tên Người ghi, Người lập phiếu, Người duyệt và người thực hiện. Bảng lõi, không nằm ở `sql-table/` nên không khai ở `tables:` |
| `adm.Log` (lõi) | INSERT | một dòng mỗi lần Xuất (R-15-12-35): người thực hiện, thời điểm, tên báo cáo, `DepartmentId` là khách sạn, bộ lọc; Xem không ghi. Bảng lõi, không khai ở `tables:` |
| Mọi bảng nghiệp vụ | INSERT / UPDATE / DELETE | Không có |

## Giao diện
[AI đề xuất — chờ dev duyệt, Q-70] Căn cứ (D10): bố cục, cỡ, nút và trạng thái lấy từ khung FE (`analytics-dashboard` — khuôn "xuất sổ / thống kê" và mục "nhiều báo cáo cạnh nhau (lưới card)", `readonly-table` có `paging`, `ct-field type="choice"`, `g-note`, `g-empty-state`, `g-error-state`, `g-loading` trong `fe-ui-catalog.yaml`, `ux/kinds/analytics-dashboard.md`, `ux-global.md` §1); cột, bộ lọc và thông điệp lấy từ bảng Hành động, Trường dữ liệu và AC-M15-114…119, 202, 233, 243, 244 của SRS. **SRS chỉ mô tả bằng chữ, không có mockup**, nên bố cục là thiết kế mới của AI. **Màn xem (D11):** không áp dụng — mỗi dòng là số tổng hợp theo (người, tháng, tuần), SRS không có hộp chi tiết. Năm điểm UI-15-12-1…5 là **điểm chung của báo cáo MOD-15** (cùng cách diễn đạt ở mọi tệp F-15-xx để dễ gộp); UI-15-12-6…11 riêng của báo cáo này.

**Màn và luồng.** M1 Báo cáo kiểm soát nội bộ (`analytics-dashboard`, chỉ đọc, một trang): hàng lọc → card 1 "Đền bù và điều chỉnh" → card 2 "Điều chỉnh kiểm kê". Không có hộp thoại, không có hộp xác nhận, không có nút duyệt, chặn hay cảnh báo giao dịch.

**Hàng lọc (M1).** Khách sạn (bắt buộc) · Từ ngày (bắt buộc, `date`) · Đến ngày (bắt buộc, `date`) · Xem theo (`ct-field type="choice"` ba nút: Theo người · Theo tháng · Theo người và tháng; mặc định Theo người; nhãn "Xem theo (đền bù và điều chỉnh)") · `Xem` (primary; khoá khi chưa chọn khách sạn, chưa có ngày hệ thống hoặc đang chạy) · `Đặt lại bộ lọc` (icon-only, giữ khách sạn, đưa kỳ về ba tháng gần nhất và Xem theo về Theo người) · `Xuất Excel` (outlined; khoá khi chưa chạy hoặc đang lỗi). KHÔNG có nút `In`. Thanh "Đi tới" (hai nút văn bản) cuộn tới từng card.

**Card 1 — Đền bù và điều chỉnh.** Đầu card: tiêu đề, dòng phụ "Số liệu lúc dd/MM/yyyy HH:mm · Ngày hệ thống dd/MM/yyyy". Cột đổi theo Xem theo: Người ghi (Theo người, Theo người và tháng) · Tháng (Theo tháng, Theo người và tháng) · **Đền bù** (Số giao dịch, Tổng cộng) · **Điều chỉnh** (Số giao dịch, Tổng cộng) · Giảm trừ · Doanh thu phòng · Tỷ lệ trên doanh thu phòng (%). Trong đó doanh thu thuần của đền bù và điều chỉnh là dòng phụ chữ nhỏ dưới Tổng cộng ("Trong đó thuần: …"); tiêu đề cột điều chỉnh ghi "dương: giảm doanh thu". Tiền hiện `price` căn phải, không tô đỏ; tỷ lệ "-" khi mẫu số 0. Hàng Tổng ở cuối, phân trang 20 / 50 / 100 (mặc định 50) kèm tổng số dòng. Dưới bảng: `g-note--info` chú thích của R-15-12-15.

**Card 2 — Điều chỉnh kiểm kê.** Bảng 7 cột: Người lập phiếu · Người duyệt · Tuần ("Tuần từ dd/MM/yyyy") · Số dòng giảm tồn · Giá trị giảm tồn · Số dòng tăng tồn · Giá trị tăng tồn; người duyệt trống hiện "-"; hàng Tổng; phân trang RIÊNG của card (20 / 50 / 100). Không có cột số lượng, không có ô tìm.

**Trạng thái.** Theo UI-15-12-5; mỗi card có trạng thái rỗng "Không có dữ liệu trong khoảng đã chọn" riêng, nhưng một truy vấn lỗi làm cả báo cáo báo "Lỗi tính báo cáo, vui lòng thử lại." (R-15-12-32). **Thông báo.** Lỗi bộ lọc dưới ô theo R-15-12-7; lỗi Xuất theo bảng "Ngoại lệ & mã lỗi" (toast). Không có hộp xác nhận.

**Hình phác (M1).**
```
 M1  Báo cáo kiểm soát nội bộ                                                       [?]
 Khách sạn [Khách sạn A v]  Từ [01/09/2026]  Đến [17/11/2026]  Xem theo (đền bù, điều chỉnh) (Theo người|Theo tháng|Theo người và tháng)
 [Xem] [↺] [Xuất Excel]            Đi tới:  Đền bù và điều chỉnh · Điều chỉnh kiểm kê

 ┌ Đền bù và điều chỉnh ─ Số liệu lúc 17/11/2026 09:30 · Ngày hệ thống 17/11/2026 ─────────────────┐
 │ Người ghi │ Đền bù        │ Điều chỉnh (dương: giảm DT) │ Giảm trừ │ Doanh thu phòng │ Tỷ lệ % │
 │           │ Số GD  Tổng   │ Số GD  Tổng                 │          │                 │         │
 │ Lan       │   1   440,000 │   1     216,000             │  656,000 │      18,500,000 │    3.5  │
 │           │  (thuần 400,000)│ (thuần 200,000)           │          │                 │         │
 │ Tổng      │   ...                                        │  580,000 │      18,500,000 │    3.1  │
 │ (i) Báo cáo chỉ gồm đền bù, điều chỉnh doanh thu và điều chỉnh kiểm kê; không gồm huỷ … │
 └──────────────────────────────────────────────────────────────────────────────────────────────┘
 ┌ Điều chỉnh kiểm kê ──────────────────────────────────────────────────────────────────────────┐
 │ Người lập  Người duyệt  Tuần              Dòng giảm  Giá trị giảm  Dòng tăng  Giá trị tăng │
 │ U1         U2           Tuần từ 09/11/2026      1       1,200,000        1       100,000   │
 │ U1         -            Tuần từ 16/11/2026      1         600,000        0             0   │
 └──────────────────────────────────────────────────────────────────────────────────────────────┘
```

**Điểm cần dev quyết**
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-15-12-1 | **Điểm chung của báo cáo MOD-15 — bố cục.** `analytics-dashboard` theo khuôn "xuất sổ / thống kê": `fix-page--fill` > `g-header` > hàng lọc cỡ `sm` > card báo cáo `g-card--titled` có dòng phụ "Số liệu lúc dd/MM/yyyy HH:mm · Ngày hệ thống dd/MM/yyyy"; bảng `readonly-table` phân trang ở máy chủ (20 / 50 / 100, mặc định 50; bảng có số dòng cố định nhỏ không phân trang) kèm hàng Tổng; bảng tổng hợp theo nhóm không có cột STT, bảng liệt kê bản ghi có STT; không có ô tìm ở tiêu đề cột (mọi bộ lọc nằm ở hàng lọc chung) | `list` (L4: tìm ở tiêu đề cột, `Xuất` ở `pageActions`): quen với màn danh mục, nhưng báo cáo là truy vấn tổng hợp theo kỳ chứ không phải danh sách bản ghi, và `list` đòi `SearchPaged`, `Count` và ô tìm từng cột (ngoài SRS) |
| UI-15-12-2 | **Điểm chung của báo cáo MOD-15 — bộ lọc khách sạn và ngày.** Hàng lọc theo thứ tự: Khách sạn (bắt buộc, chọn một, gồm khách sạn Ngừng sử dụng kèm nhãn; tự chọn khi chỉ có một khách sạn; nhớ lần chọn gần nhất trong phiên) → Từ ngày → Đến ngày (ô `date`, mặc định theo ngày hệ thống D của khách sạn) → ô riêng của báo cáo → `Xem` (primary) → `Đặt lại bộ lọc` (icon-only, giữ khách sạn). Chỉ bấm `Xem` mới chạy; lỗi ngày hiện dưới ô theo thứ tự BR-M15-006 và không gửi; đổi khách sạn thì ô lọc theo danh mục về trống và ngày về mặc định theo D mới | Chạy ngay khi đổi ô (bỏ nút `Xem`): ít thao tác hơn nhưng mỗi lần đổi ô là một truy vấn tới 366 ngày (có thể vài giây); hoặc đặt ô Khách sạn lên thanh dùng chung của MOD-15 (cần khung chọn khách sạn dùng chung, chưa kiểm) |
| UI-15-12-3 | **Điểm chung của báo cáo MOD-15 — Xuất.** Nút `Xuất Excel` (outlined, giữ chữ) ở cuối hàng lọc, vai trò `Export`; khoá khi báo cáo chưa chạy hoặc đang lỗi; lúc chạy khoá nút và toast "Đang tạo tệp…"; lỗi (vượt trần dòng, không ghi được nhật ký) hiện toast đúng câu của máy chủ; tệp lấy bộ lọc của lần Xem gần nhất, không phải ô đang sửa dở | Cảnh báo "Bộ lọc đã đổi, bấm Xem lại trước khi xuất" khi ô lọc khác lần Xem gần nhất (chặt hơn, thêm một bước); hoặc đặt nút ở đầu từng card (mẫu `place-statistics`, nhưng báo cáo nhiều bảng vẫn xuất MỘT tệp) |
| UI-15-12-4 | **Điểm chung của báo cáo MOD-15 — In.** Chỉ báo cáo có mã PRINT trong SRS mới có nút `In` (outlined, cạnh `Xuất Excel`, khoá cùng điều kiện): máy chủ ghi nhật ký rồi giao diện mở bản xem trước in của trình duyệt (`window.print()` trên khung in `@media print` gồm tiêu đề khách sạn, tên báo cáo, bộ lọc, "Số liệu lúc", người thực hiện, bảng); khung FE CHƯA có tiền lệ nút In (catalog không có loại in; chưa kiểm) nên đây là phương án tự dựng. **Báo cáo này không có mã PRINT nên KHÔNG có nút `In`** | Thêm `In` cho báo cáo này: lệch SRS (chỉ VIEW và EXPORT); hoặc `In` = tải PDF từ máy chủ (cần thư viện tạo PDF ở BE, ngoài SRS) |
| UI-15-12-5 | **Điểm chung của báo cáo MOD-15 — trạng thái rỗng, lỗi, đang tải.** Chưa chọn khách sạn: câu hướng dẫn "Chọn khách sạn để xem báo cáo", nút `Xem` khoá; chưa có ngày hệ thống: "Khách sạn chưa có ngày hệ thống" và khoá `Xem`. Đang tải: lần đầu `g-skeleton`, chạy lại giữ bảng cũ kèm lớp phủ `g-loading` mờ nhẹ, quá 5 giây thêm chữ "Đang tính báo cáo…". Rỗng: `g-empty-state` "Không có dữ liệu trong khoảng đã chọn", hàng Tổng 0. Lỗi: `g-error-state` "Lỗi tính báo cáo, vui lòng thử lại." kèm `Thử lại`, KHÔNG hiện số một phần, `Xuất` khoá | Giữ số cũ khi lỗi: lệch BR-M15-011 và dễ nhầm với kỳ mới; skeleton cả khi chạy lại: bố cục nhảy |
| UI-15-12-6 | Hai card xếp DỌC, mỗi card một hàng đầy chiều rộng (không chia hai cột, không tab), có thanh "Đi tới"; mỗi card phân trang riêng, vì card 1 có tới 9 cột | Lưới hai cột từ 1280px đúng mẫu khung (card 1 phải cuộn ngang); hoặc hai tab (khung nói rõ KHÔNG tab cho nhiều báo cáo ngang hàng) |
| UI-15-12-7 | Ô Xem theo là nhóm nút `choice` đặt ở hàng lọc chung, nhãn "Xem theo (đền bù và điều chỉnh)" vì chỉ áp cho card 1; đổi ô rồi phải bấm `Xem` | Đặt ô ở đầu card 1 và đổi là chạy lại riêng card 1 (rõ phạm vi hơn nhưng lệch cách "chỉ bấm Xem mới chạy" và thêm điểm vào endpoint) |
| UI-15-12-8 | Card 1 hiện 8 cột (Theo người, Theo tháng) hoặc 9 cột (Theo người và tháng); "Trong đó doanh thu thuần" là dòng phụ chữ nhỏ dưới Tổng cộng của đền bù và của điều chỉnh (cột phụ theo BR-M15-009), không thành cột riêng | Hai cột phụ riêng "Trong đó doanh thu thuần" (tới 11 cột, vượt xa ≤ 8 cột của luật list); hoặc ẩn mặc định, bật trong cấu hình cột (khung bảng báo cáo chưa có cấu hình cột, chưa kiểm) |
| UI-15-12-9 | Đền bù và điều chỉnh hiện số đối theo SRS (dương là giảm doanh thu); tiêu đề cột điều chỉnh ghi "dương: giảm doanh thu" và kiểu `price` không tô đỏ số âm (số âm ở điều chỉnh nghĩa là TĂNG doanh thu, không phải lỗi) | `cellMoney` tô đỏ số âm: dễ hiểu nhầm là bất thường; hoặc hiện dấu lưu (đền bù âm): lệch SRS và BR-M15-101 |
| UI-15-12-10 | KHÔNG có hành động nào trên dòng: không mở chi tiết giao dịch, không nút duyệt, chặn hay cảnh báo, không đọc khiếu nại (SRS: báo cáo chỉ hiển thị để quản lý giám sát) | Bấm dòng mở danh sách giao dịch của người và tháng đó (cần mã hành động mới `M15-F12-VIEW_DETAIL`, rà lại BR-M15-012 về ghi chú giao dịch; ngoài SRS) |
| UI-15-12-11 | Chú thích "Báo cáo chỉ gồm đền bù, điều chỉnh doanh thu và điều chỉnh kiểm kê; không gồm huỷ giao dịch, giảm giá toàn đơn và hoàn tiền." là `g-note--info` dưới bảng card 1, giữ trong tệp Xuất | Đặt ở đầu card: dễ thấy hơn nhưng đẩy bảng xuống; hoặc biểu tượng "i" cạnh tiêu đề card (gọn, dễ bỏ sót) |

## Còn mở
- Giao diện (Q-70): M1 và mười một điểm UI-15-12-1…11 ở trên (UI-15-12-1…5 là điểm chung của báo cáo MOD-15), chờ dev duyệt (D2).
- **OQ-M15-023** (SRS) — phiếu chỉ nêu tên báo cáo kiểm soát nội bộ, không nêu định nghĩa: người ghi là `CreatedUser`; điều chỉnh là `ReferentType` Edit hoặc `PostMode` Adjustment, không phải đền bù; tỷ lệ lấy Giảm trừ (tổng `Total`, D83) chia doanh thu phòng; tuần bắt đầu thứ Hai; giá trị điều chỉnh kiểm kê theo `StockCountLine.UnitPrice` đã chép lúc ghi (phần giá đã chốt ở hợp đồng 0.4.46). Đang dùng đúng các định nghĩa này (R-15-12-11, R-15-12-16, R-15-12-18, R-15-12-26); Quản lý khách sạn xác nhận hoặc đổi.
- **OQ-M15-056** (SRS) — phần ngày hệ thống D của kỳ chứa D đọc lặp tối đa 5 lượt (R-15-12-29); số lượt là đề xuất của người viết SRS.
- **OQ-M15-021** (SRS) — trần Xuất 50,000 dòng và mốc 60 giây là hằng số giao diện do người viết đề xuất (R-15-12-37); ngưỡng 10 giây thêm bảng đệm (EP-06) chưa đo.
- Vì còn các câu trên nên `trang_thai: de-xuat`.
- Ghi nhận lệch để dev biết (không có mã câu hỏi): (a) BR-M15-006 xếp M15-F12 vào nhóm "chức năng một ngày" (xoá trắng ô ngày thì lấy mặc định; câu lỗi "Ngày không được lớn hơn ngày hệ thống [D]"), trong khi bảng Trường dữ liệu và AC-M15-114 của chính F12 là khoảng ngày bắt buộc với câu "Đến ngày không được lớn hơn ngày hệ thống [D]"; đang dùng: theo F12 (khoảng ngày, hai ô bắt buộc); (a2) `00_index.md` liệt kê `Product` trong bảng đọc của F12 và BR-M15-100, BR-M15-104 nói phần kiểm kê đọc "VW-13 và VW-07", nhưng không quy tắc nào của F12 dùng cột `Product` hay cột VW-07 nào ngoài khách sạn (BR-M15-155 còn ghi rõ KHÔNG đọc `Product.Price`), nên `Product` không khai ở `tables:`; (b) SRS ghi "Huỷ và ghi lại (`ReferentType` 3)", còn `enums.md` đặt tên giá trị này là `Replace` (3) — tệp này dùng tên ở `enums.md`; (c) `PostMode` trống đọc là Normal (`enums.md`), nên bộ lọc "tập hai" phải nhận cả dòng trống; (d) hiệu năng (AC-M15-182): `IX_Transaction_HotelId_DateSystem` chưa phủ `CreatedUser`, `TotalService`, `TotalTax` và chưa có chỉ mục theo `BindingCode`, `PostMode`, `ReferentType` cho ba bộ lọc của phần Đền bù và điều chỉnh; theo BR-M15-004 chưa đo thì không thêm chỉ mục; (e) người xem: SRS gán Quản lý khách sạn và Chủ sở hữu, tệp luồng ghi `QUAN_LY` (A-54), chưa lệch hành vi vì luồng phẳng; (f) tên người dùng đọc `adm.User.DisplayName`, tên cột lõi chưa kiểm ngoài script `adm`; OQ-M15-046 (danh sách người dùng theo khách sạn, kể cả người đã khoá) cũng chưa xác minh ở lõi; (g) `Controller/Action` của hai quyền là tên đề xuất, chốt ở GĐ 6.
