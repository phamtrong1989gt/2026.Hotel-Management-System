---
part_of: MOD-15
file: 04_F01_cong-suat-phong-occupancy.md
kind: function
function: M15-F01
read_first: 00_index.md
also_read: [01_quy-tac-chung.md, 05_du-lieu.md, 07_nghiem-thu_F01.md]
---
## 4. Đặc tả chức năng

### M15-F01 Công suất phòng (Occupancy)

#### Mục đích
Cho lễ tân và GM xem tỷ lệ phòng đã bán trên phòng khả dụng của một khách sạn, theo từng ngày hoặc theo từng loại phòng, trong một khoảng ngày không vượt ngày hệ thống. Mẫu số loại trừ phòng bị khoá để công suất phản ánh đúng số phòng có thể bán.

#### Tác nhân và tiền điều kiện
Lễ tân, GM. Phạm vi `per_hotel`: người dùng chọn khách sạn trong bộ lọc và đổi được (D21). Tiền điều kiện: người dùng đã đăng nhập qua core; khách sạn thuộc tập khách sạn được gán nếu core đã cấu hình (INV-05); khách sạn đã có ngày hệ thống (BR-M15-006).

#### Hành động và nút

| Mã hành động | Nút hoặc điều khiển | Mô tả | Điều kiện hiển thị hoặc khoá |
|---|---|---|---|
| M15-F01-VIEW | Ô chọn Khách sạn; ô chọn Từ ngày và Đến ngày; ô chọn nhiều Loại phòng kèm liên kết Chọn tất cả và Bỏ tất cả; ô chọn Cách xem (Theo ngày, Theo loại phòng); nút Xem; bảng kết quả (cột Số liệu hiện nhãn Tạm tính); phân trang | Chọn bộ lọc, chạy và xem báo cáo công suất | Luôn hiện, chỉ đọc. Nút Xem khoá khi chưa chọn khách sạn, khi khách sạn chưa có ngày hệ thống hoặc khi đang chạy (bộ lọc sai thì báo lỗi dưới ô khi bấm Xem, BR-M15-006) |
| M15-F01-VIEW_DETAIL | Con số ở cột Phòng bán của một dòng ngày | Mở hộp thoại danh sách phòng-đơn đã bán trong đêm của dòng đó | Chỉ có ở cách xem Theo ngày; khoá khi Phòng bán của dòng bằng 0 |
| M15-F01-EXPORT | Nút Xuất | Xuất bảng đang xem ra tệp Excel (LF-M15-02) | Khoá khi báo cáo chưa chạy hoặc đang lỗi |
| M15-F01-PRINT | Nút In | In bảng đang xem (LF-M15-02) | Khoá khi báo cáo chưa chạy hoặc đang lỗi |
| - | Nút Đặt lại bộ lọc | Đưa các ô lọc về giá trị mặc định, giữ nguyên khách sạn đang chọn | Luôn hiện |
| - | Nút Đóng của hộp thoại chi tiết | Đóng hộp thoại, không đổi gì | Chỉ hiện trong hộp thoại chi tiết |

#### Trường dữ liệu

| Trường | Kiểu | Bắt buộc | Giới hạn | Mặc định | Quy tắc |
|---|---|---|---|---|---|
| `HotelId` (ô Khách sạn) | int | có | khách sạn thuộc tập xem được | khách sạn dùng gần nhất trong phiên | BR-M15-001, BR-M15-002, BR-M15-003 |
| `FromDate` (Từ ngày) | date | có | không lớn hơn `ToDate`; khoảng tối đa 366 ngày | D trừ 6 ngày | BR-M15-006, BR-M15-007, BR-M15-017 |
| `ToDate` (Đến ngày) | date | có | không lớn hơn D | D | BR-M15-006, BR-M15-017 |
| `RoomTypeIds` (Loại phòng) | danh sách `RoomType.Id`, chọn nhiều | không | loại phòng của khách sạn, gồm cả loại Ngừng sử dụng | rỗng, nghĩa là mọi loại | BR-M15-015, BR-M15-022 |
| `ViewMode` (Cách xem) | tinyint | có | 0 là Theo ngày; 1 là Theo loại phòng | 0 | BR-M15-022 |
| Ngày (cách xem Theo ngày) | date, chỉ hiển thị | không | mỗi ngày của khoảng một dòng, tăng dần | tính khi nạp | BR-M15-017, BR-M15-022 |
| Phòng khả dụng | int, chỉ hiển thị | không | số nguyên không âm; số đã chốt lúc đóng ngày nếu ngày đã đóng và có dòng lưu, không thì `TotalRooms` của VW-02 | tính khi nạp | BR-M15-018 |
| Phòng bán | int, chỉ hiển thị | không | số nguyên không âm | tính khi nạp | BR-M15-019, BR-M15-020 |
| Đã đặt chưa đến | int, chỉ hiển thị | không | số nguyên không âm; không nằm trong phép tính công suất | tính khi nạp | BR-M15-022 |
| Phòng chưa bán | int, chỉ hiển thị | không | Phòng khả dụng trừ Phòng bán | tính khi nạp | BR-M15-021 |
| Công suất (%) | decimal một chữ số thập phân, chỉ hiển thị | không | "-" khi Phòng khả dụng bằng 0 | tính khi nạp | BR-M15-021 |
| Số liệu | chuỗi, chỉ hiển thị | không | "Tạm tính" ở dòng của ngày bằng D (chưa đóng); trống ở dòng ngày nhỏ hơn D; ở cách xem Theo loại phòng và hàng Tổng là dòng chú thích dưới bảng khi khoảng có ngày D | tính khi nạp | BR-M15-017, BR-M15-018 |
| Loại phòng (cách xem Theo loại phòng) | chuỗi, chỉ hiển thị | không | `RoomType.Name`, sắp theo `RoomType.Order` rồi `Code` | tính khi nạp | BR-M15-022 |
| Phòng-đêm khả dụng, Phòng-đêm bán, Phòng-đêm chưa bán | int, chỉ hiển thị | không | tổng theo loại phòng trên cả khoảng ngày | tính khi nạp | BR-M15-021, BR-M15-022 |
| Hàng Tổng | chỉ hiển thị | không | cộng mọi dòng của bảng; công suất của hàng Tổng tính từ tổng, không lấy trung bình | tính khi nạp | BR-M15-021 |
| Chi tiết: Mã đặt phòng, Phòng, Loại phòng, Ngày nhận, Ngày trả, Trạng thái, Người đặt | chỉ hiển thị | không | `BookingReference`; `Room.Code`; `RoomType.Name`; `CheckInTime`; `CheckOutTime`; Đã nhận phòng hoặc Đã trả phòng; `OrdererFullName` | tính khi nạp | BR-M15-023 |

#### Quy tắc áp dụng
Quy tắc chung: BR-M15-001, BR-M15-002, BR-M15-003, BR-M15-004, BR-M15-005, BR-M15-006, BR-M15-007, BR-M15-008, BR-M15-009, BR-M15-010, BR-M15-011, BR-M15-012, BR-M15-013, BR-M15-014, BR-M15-015, BR-M15-016.

| Mã | Từ khoá | Quy tắc | Nguồn |
|---|---|---|---|
| BR-M15-017 | PHẢI | `Đến ngày` KHÔNG lớn hơn ngày hệ thống D; lớn hơn thì báo "Công suất chỉ tính tới ngày hệ thống; dự báo công suất không nằm trong phạm vi." và không chạy. Mặc định `Từ ngày` là D trừ 6 ngày và `Đến ngày` là D (bảy ngày gần nhất). Mỗi ngày X của khoảng là một đêm: đêm X bắt đầu ngày X và kết thúc ngày X cộng một. Đêm D (ngày hệ thống, chưa đóng) hiển thị nhãn "Tạm tính" ở cột Số liệu kèm câu "Ngày chưa đóng, số liệu có thể đổi tới khi đóng ngày.", vì phòng-đơn của ngày D còn đổi trạng thái; ở cách xem Theo loại phòng và ở hàng Tổng, khi khoảng đã chọn có đêm D thì hiện dòng chú thích "Gồm ngày hệ thống chưa đóng: số liệu của ngày [D] là Tạm tính." Đêm nhỏ hơn D không có nhãn. | `M18_BaoCaoDashboard.md` mục 3 (không làm dự báo); DC-01; M4-10 |
| BR-M15-018 | PHẢI | Phòng khả dụng của đêm X cho một loại phòng lấy theo hai nguồn. (a) X nhỏ hơn D và dòng `NightAuditLog` loại Close có `Id` lớn nhất của ngày X có dòng `NightAuditAvailability` của loại phòng đó trong VW-14: lấy `AvailableRooms` đã chốt lúc đóng ngày, là số phòng đang Sử dụng của khu vực cho thuê phòng và không có khoá hiệu lực tại ngày đóng; loại phòng không có dòng lưu của một ngày đã có dòng lưu thì tính 0. (b) Các đêm còn lại (X bằng D chưa đóng; ngày đã đóng trước bản 0.4.0 hoặc ngày bị bỏ qua khi sửa ngày hệ thống nên chưa có dòng lưu; ngày đã mở lại và chưa đóng lại, khi đó X bằng D): lấy `TotalRooms` mà VW-02 trả cho loại phòng với khoảng một đêm [X, X+1), tính trực tiếp từ cấu hình hiện có; VW-02 được đọc một lần dạng bảng theo khoảng ngày cho cả báo cáo (BR-M15-007), không gọi từng cặp (đêm, loại phòng). Đổi cấu hình phòng sau khi đóng ngày (thêm phòng, ngừng sử dụng, khoá phòng có ngày bắt đầu trong quá khứ) KHÔNG đổi Phòng khả dụng của đêm thuộc nhóm (a); đêm thuộc nhóm (b) chưa có dòng lưu vẫn đổi theo cấu hình hiện có (OQ-M15-011 đã đóng). Phòng bị khoá (`RoomBlock.Type` OutOfOrder 0 hoặc OutOfService 1, hiệu lực theo GAP-34) và phòng ngừng sử dụng bị loại khỏi mẫu số; `TotalRooms` là số phòng cho thuê của khu vực loại Hotel (0), phòng thuộc khu vực Kitchen, SPA, Other không tính (OQ-M15-006 đã đóng). Phòng khả dụng của nhiều loại là tổng theo loại. MOD-15 KHÔNG tự tính khả dụng. Theo hợp đồng 0.4.1, `AvailableRooms` là số phòng cho thuê của loại phòng tại ngày vừa đóng (cùng nghĩa `TotalRooms` của VW-02), ghi một dòng cho mỗi loại phòng có ít nhất một phòng cho thuê kể cả khi bằng 0; dòng `NightAuditLog` loại `SetDate` mang `Date` là ngày mới và `PreviousDate` (OQ-M15-014 đã đóng). VW-02 chỉ tính phòng-đơn Booked và Checkin nên KHÔNG dùng cho công suất của ngày nhỏ hơn D. | `M18_BaoCaoDashboard.md` báo cáo 1; VW-02; VW-14; GAP-34; XF-13 bước 5; XF-19 bước 4; M4-11; M4-16 |
| BR-M15-019 | PHẢI | Phòng bán của đêm X là số phòng-đơn trong VW-03 thoả cả năm điều kiện: cùng khách sạn; thuộc loại phòng được chọn; `RentalType` là Day (0); `Status` là Checkin (3) hoặc Checkout (4); ngày của `CheckInTime` không sau X và X nhỏ hơn ngày của `CheckOutTime`. Phòng-đơn Checkin có ngày trả bằng X (sắp trả) không tính đêm X; phòng-đơn Checkout tính các đêm từ ngày nhận tới trước ngày trả thực tế. Phòng-đơn Booked chưa đến, Cancel và NoShow KHÔNG tính vào Phòng bán. Định nghĩa này khác "phòng bị giữ" của VW-02, vốn gồm cả Booked; chỉ Checkin và Checkout được tính (OQ-M15-005 đã đóng). VW-02 chỉ tính phòng-đơn Booked và Checkin nên `HeldRooms` và năm bộ đếm của VW-02 (`InHouseRooms`, `DueOutRooms`, `BookedRooms`, `ArrivalRooms`, `BookedExclDueOutRooms`) KHÔNG dùng để đếm Phòng bán; Phòng bán đếm từ VW-03 dạng đếm nhóm theo (ngày, loại phòng, `RentalType`, `Status`), lọc `RentalType` Day (0) và `Status` Checkin (3) hoặc Checkout (4), kể cả phòng-đơn Checkout. Cột `CheckInTime` của VW-03 là ngày giờ nhận theo đơn và không đổi khi Check-in sớm hoặc muộn (giờ thực nằm ở `ActualCheckInTime`), nên Phòng bán đếm theo ngày nhận của đơn [CẦN XÁC NHẬN: OQ-M15-055]. | `M18_BaoCaoDashboard.md` báo cáo 1 (SốPhòngCheckin); VW-03; SM-01; XF-04 bước 3; XF-10 bước 2 |
| BR-M15-020 | KHÔNG ĐƯỢC | Phòng-đơn `RentalType` Hour (1) KHÔNG tính vào Phòng bán, Phòng khả dụng hay công suất, vì đơn vị của công suất là phòng-đêm. SRS cũ gọi chung bốn dịch vụ tiền phòng cho ADR, nhưng mẫu số "số đêm đã bán" chỉ có nghĩa với thuê theo ngày; thuê giờ không vào công suất, ADR, RevPAR (OQ-M15-003 đã đóng). | `M18_BaoCaoDashboard.md` báo cáo 2; VW-03 |
| BR-M15-021 | PHẢI | Phòng chưa bán của đêm X bằng Phòng khả dụng trừ Phòng bán. Nhãn "Phòng chưa bán" (đổi từ "Phòng trống", L1 H-07) vì số này gồm cả phòng-đơn Booked chưa đến và phòng chưa có khách, không phải số phòng bán được; khác "Phòng trống ngày mai" của Dashboard M15-F10 (số phòng còn bán được theo `FreeRooms`, trừ cả phòng-đơn Booked giữ đêm) và khác ô Trống của sơ đồ phòng. Công suất (%) bằng Phòng bán chia Phòng khả dụng nhân 100, làm tròn nửa lên một chữ số thập phân (BR-M15-009). Công suất của nhiều ngày hoặc nhiều loại phòng bằng tổng phòng-đêm bán chia tổng phòng-đêm khả dụng, KHÔNG phải trung bình cộng các phần trăm. Phòng khả dụng bằng 0 thì công suất hiển thị "-" (BR-M15-008). Số tính ra hiển thị đúng, không cắt về 100. | `M18_BaoCaoDashboard.md` báo cáo 1; `M10_KeToanTaiChinh.md` mục 3 |
| BR-M15-022 | PHẢI | Cách xem Theo ngày: mỗi ngày của khoảng một dòng, tăng dần, các cột Ngày, Phòng khả dụng, Phòng bán, Đã đặt chưa đến, Phòng chưa bán, Công suất (%). Cách xem Theo loại phòng: mỗi loại phòng được chọn một dòng sắp theo `RoomType.Order` rồi `Code`, các cột Loại phòng, Phòng-đêm khả dụng, Phòng-đêm bán, Phòng-đêm chưa bán, Công suất (%), cộng cả khoảng ngày. Cả hai cách có hàng Tổng ở cuối. Cột Đã đặt chưa đến là số phòng-đơn `RentalType` Day, `Status` Booked (1), có ngày nhận không sau X và X nhỏ hơn ngày trả (gồm cả phòng-đơn của đơn tạm giữ, chưa tách nhãn riêng, OQ-M15-059); chỉ để tham khảo, KHÔNG nằm trong phép tính Phòng chưa bán và Công suất. | `M18_BaoCaoDashboard.md` báo cáo 1; VW-03 |
| BR-M15-023 | PHẢI | Hộp thoại chi tiết của một ngày X liệt kê các phòng-đơn nằm trong Phòng bán của X, gồm Mã đặt phòng (`BookingReference` của VW-04), Phòng (mã phòng của VW-07), Loại phòng, Ngày nhận, Ngày trả, Trạng thái (Đã nhận phòng cho Checkin; Đã trả phòng cho Checkout), Người đặt (`OrdererFullName`). Danh sách chỉ giữ phòng-đơn có ngày của `CheckInTime` không sau X và X nhỏ hơn ngày của `CheckOutTime`, nên phòng-đơn thuê ngày có ngày nhận bằng ngày trả (ra trong ngày nhận, D80) không vào danh sách dù VW-03 trả về khi lọc khoảng ngày giao. Số dòng của danh sách bằng đúng Phòng bán của dòng đã bấm. Yêu cầu chi tiết chạy qua LF-M15-03 và máy chủ đối chiếu `HotelId` (BR-M15-003). | VW-03; VW-04; DC-02 |
| BR-M15-147 | PHẢI | Phòng bán theo loại phòng (cách xem Theo loại phòng) đếm phòng-đơn theo `RoomTypeId` hiện tại của phòng-đơn trong VW-03. Phòng-đơn đã Đổi phòng sang loại phòng khác thì mọi đêm của phòng-đơn, kể cả các đêm trước khi đổi, tính vào loại phòng mới, trong khi Phòng khả dụng đã chốt của ngày đã đóng theo loại cũ (BR-M15-018). Vì vậy công suất của một loại phòng ở ngày đã qua có thể thấp hoặc vượt 100, còn tổng của cả khách sạn không đổi; báo cáo không cắt về 100 (BR-M15-021). Khi chọn cách xem Theo loại phòng, bảng có dòng chú thích "Phòng-đơn đã đổi sang loại phòng khác được tính theo loại phòng hiện tại của phòng-đơn." Hạn chế này chấp nhận ở giai đoạn 1; đếm theo loại phòng đang ở từng đêm cần MOD-06 công bố thêm (OQ-M15-045). | D79; VW-03; BR-M15-018; BR-M15-021 |

#### Luồng
Áp dụng LF-M15-01, LF-M15-02, LF-M15-03. Các bước tính riêng của chức năng:

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Hệ thống | Đọc VW-14 lấy dòng Close có `Id` lớn nhất của từng ngày đã đóng trong khoảng cùng những dòng `NightAuditAvailability` của dòng đó | Phòng khả dụng đã chốt của các đêm thuộc nhóm (a) (BR-M15-018) |
| 2 | Hệ thống | Đọc VW-02 dạng bảng theo khoảng ngày một lần (ngày, loại phòng, `TotalRooms`, `HeldRooms`) và dùng `TotalRooms` cho các đêm thuộc nhóm (b) | Phòng khả dụng của từng (đêm, loại phòng) (BR-M15-018) |
| 3 | Hệ thống | Đọc VW-03 dạng đếm nhóm theo (ngày, loại phòng, `RentalType`, `Status`) cho khoảng ngày bằng một truy vấn logic (máy chủ đọc mọi trang rồi cộng dồn, BR-M15-007; không tải từng phòng-đơn); Phòng bán và Đã đặt chưa đến lấy từ bảng đếm | Phòng bán, Đã đặt chưa đến (BR-M15-019, BR-M15-020, BR-M15-022) |
| 4 | Hệ thống | Tính Phòng chưa bán và Công suất; cộng theo ngày hoặc theo loại phòng; tính hàng Tổng từ tổng; gán nhãn Tạm tính cho đêm D | Bảng kết quả (BR-M15-017, BR-M15-021, BR-M15-022) |

#### Hậu điều kiện
Không dữ liệu nào đổi. Người dùng thấy bảng công suất của đúng khách sạn đã chọn, kèm "Số liệu lúc" và ngày hệ thống. Xuất và In sinh nhật ký thao tác của core (BR-M15-013).

#### Nghiệm thu
AC-M15-001, AC-M15-002, AC-M15-003, AC-M15-004, AC-M15-005, AC-M15-006, AC-M15-007, AC-M15-008, AC-M15-009, AC-M15-010, AC-M15-011, AC-M15-012, AC-M15-014, AC-M15-015, AC-M15-016, AC-M15-017, AC-M15-018, AC-M15-019, AC-M15-020, AC-M15-021, AC-M15-022, AC-M15-023, AC-M15-024, AC-M15-025, AC-M15-026, AC-M15-027, AC-M15-028, AC-M15-088, AC-M15-089, AC-M15-090, AC-M15-091, AC-M15-092, AC-M15-093, AC-M15-094, AC-M15-095, AC-M15-102, AC-M15-181, AC-M15-183, AC-M15-186, AC-M15-188, AC-M15-217, AC-M15-225.

#### Nguồn
`M18_BaoCaoDashboard.md` mục 1 báo cáo 1 (Occupancy; công thức SốPhòngCheckin chia (TổngPhòng trừ SốPhòngOOO hoặc OOS hiệu lực), theo thời gian thực cho lễ tân và GM) và mục 3 (không làm dự báo); `M14_VanHanhThucChien.md` mục 1 điểm 5; VW-02, VW-03, VW-07; GAP-34; XF-19 bước 4. Bản cũ chưa có báo cáo này. Chuẩn ngành: công suất bằng phòng-đêm bán chia phòng-đêm khả dụng.

