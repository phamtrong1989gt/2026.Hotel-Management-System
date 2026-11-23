---
id: PLAN-MOD-13
type: plan
module: MOD-13
title: Kế hoạch code MOD-13 Khiếu nại và đền bù
version: 0.1
status: draft
srs_version: 0.14
contract: SRS-FLOWS@0.4.47
updated: 2026-11-20
---
# Kế hoạch code MOD-13 Khiếu nại và đền bù

Giả định công nghệ (người dùng đồng ý, ghi để người đọc không hiểu thành yêu cầu của SRS): backend .NET 10 theo kiến trúc modular monolith, mỗi MOD là một module có ranh giới dữ liệu và giao diện công bố qua khung nhìn VW, lệnh CMD, sự kiện EV, cổng GATE; giao diện Angular 21 trở lên; cơ sở dữ liệu quan hệ có giao dịch và khoá mức dòng; một cơ sở dữ liệu cho một công ty nhiều khách sạn, mọi truy vấn kèm `HotelId`; đăng nhập, phân quyền theo mã hành động và nhật ký `AuditLog` do core của người dùng cung cấp qua một giao diện (adapter), chưa gắn cách core thực hiện. Mọi tên điểm vào API ở mục 3 là đề xuất. Từ D43, khiếu nại không còn là điều kiện của đền bù: đền bù mặc định ghi thẳng ở Folio do MOD-08 làm, khiếu nại chỉ để ghi nhớ, trừ khi khách sạn bật CF-29 (MOD-02 làm chủ, MOD-13 không đọc CF-29).

## 1. Tóm tắt

| Mục | Nội dung |
|---|---|
| Tầng và đợt | Tầng 3 (Vệ tinh), đợt xây dựng 4 theo `00_danh-sach-module.md`; làm sau MOD-06 và MOD-08 (đợt 3) vì ghi đền bù qua CMD-02 và đọc VW-04, VW-03, VW-21, VW-05, VW-22 |
| Phụ thuộc xuống | MOD-01 (VW-10 loại khiếu nại), MOD-02 (VW-07 dịch vụ gán `COMPENSATION`, số phòng, CF-12, CF-31), MOD-06 (VW-04, VW-03, VW-21), MOD-08 (VW-05, VW-22, gọi CMD-02), MOD-11 (VW-01). Đăng ký GATE-11 và nhận EV-24 của MOD-03 qua cổng và sự kiện nên không khai phụ thuộc MOD-03 (EP-04) |
| Module phụ thuộc vào module này | Không module nào khai `depends_on`. MOD-15 có thể thêm báo cáo đọc VW-16 qua EP-06; MOD-03 chạy kiểm GATE-11 có MOD-13 đăng ký; MOD-02 và MOD-01 đếm tham chiếu `Complaint` qua DC-12 khi xoá phòng hoặc loại khiếu nại; chưa có bên nhận EV-15 |
| Số liệu | 4 chức năng (M13-F01 đến M13-F04), 68 BR, 92 AC, 29 OQ trong đó 4 mở; 14 mã hành động; 1 bảng `Complaint` do MOD-13 làm chủ |
| Mức rủi ro | Vừa. Lý do: ít dữ liệu nhưng ghi tiền qua CMD-02 phải chạy trong TX-05 với khoá độc quyền `Reservation`, kiểm trần "không vượt số khách còn nợ của bill" chịu cạnh tranh đồng thời, và bộ xử lý EV-24 ghi đè nhiều bản ghi |
| Không làm | Không xoá khiếu nại; không khiếu nại không gắn đơn; không đền bù không bằng tiền; không đền bù nhiều lần cho một khiếu nại; không ghi đền bù thẳng ở Folio (MOD-08 làm); không hạn mức, không người duyệt thứ hai cho đền bù (D32); không ghi hoàn tiền (MOD-08 ghi bằng điều chỉnh, MOD-13 chỉ gắn mã) |

## 2. Mô hình dữ liệu cần cài

| Bảng | Cột chính và ràng buộc | Khoá duy nhất hoặc chỉ mục bắt buộc | Nguồn mã | Ghi chú cài đặt |
|---|---|---|---|---|
| `Complaint` | `Id`, `HotelId` (bằng `HotelId` của đơn, bất biến), `ReservationId` (bắt buộc, đơn của khách sạn), `ReservationRoomId` (trống được), `RoomId` (phòng lúc ghi, nội bộ, chép một lần), `ComplaintCategoryId` (bắt buộc, loại đang Sử dụng khi chọn mới), `Severity` (0 Thấp, 1 Trung bình, 2 Cao), `Description` (1 đến 2000 ký tự sau khi bỏ khoảng trắng), `Status` (0 Open, 1 Resolved, 2 InProgress), `AssignedUserId`, `ResolvedNote`, `ResolvedDate`, `TransactionId` (giao dịch đền bù), `RefundTransactionId` (giao dịch hoàn tiền), `DateSystem` (ngày hệ thống lúc ghi, công bố qua VW-16), audit AUD4 | Duy nhất có điều kiện (`TransactionId`) khi khác trống; duy nhất có điều kiện (`RefundTransactionId`) khi khác trống; chỉ mục (`HotelId`, `Status`, `CreatedDate`) cho danh sách và thẻ đếm; chỉ mục (`HotelId`, `ReservationId`) cho cảnh báo trùng và GATE-11; chỉ mục (`HotelId`, `AssignedUserId`, `Status`) cho công tắc Của tôi | `05_du-lieu.md`; BR-M13-001, BR-M13-006 đến BR-M13-009, BR-M13-060, BR-M13-061; INV-16 | Không có đường xoá dòng (BR-M13-006). Giá trị `Status` chỉ thêm ở cuối (CR-02). `ComplaintCategoryId` và `RoomId` là khoá ngoại để DC-12 đếm tham chiếu. Năm cột `ReservationRoomId`, `AssignedUserId`, `RefundTransactionId`, `RoomId` và `DateSystem` là cột thêm theo CR-01 (hợp đồng mục 2.3), cho phép trống; không cần script chuyển dữ liệu khi cơ sở dữ liệu trắng |

### 2.1 Dữ liệu khởi tạo (seed)

| Hạng mục | Nội dung | Khi nào nạp | Nguồn mã | Ghi chú cài đặt |
|---|---|---|---|---|
| Không có seed riêng | `ComplaintCategory` do MOD-01 nạp; dịch vụ gán `COMPENSATION` do MOD-02 gán (tuỳ chọn) | - | `06_tich-hop.md` hàng MOD-01, XF-01 bước 6; BR-M13-018 | Chưa có loại khiếu nại đang Sử dụng thì không ghi được khiếu nại; thiếu dịch vụ gán `COMPENSATION` chỉ chặn việc ghi đền bù (CR-07) |

## 3. Lệnh ghi và giao diện lập trình (đề xuất)

Tiền tố đề xuất `/api/hotels/{hotelId}/complaints`. Mọi lệnh ghi mang `RequestId` sinh một lần cho mỗi ý định thao tác, giữ khi bấm lại hoặc gửi lại, chỉ lưu kết quả Thành công và `ERR-STATE` (BR-M13-002, DC-08). Mọi lệnh sửa hoặc đổi trạng thái mang `ExpectedStatus` và `ExpectedUpdatedDate` theo so sánh-rồi-ghi (BR-M13-003). Bốn thông điệp xung đột do module đặt ở BR-M13-004. Ghi đền bù gọi CMD-02 của MOD-08 chế độ `Normal` nên nhận thêm mã của CMD-02.

| Điểm vào đề xuất | Mã lệnh hoặc chức năng | Đầu vào chính | Mã lỗi | Khoá giao dịch TX | Ghi chú |
|---|---|---|---|---|---|
| GET `/` | `M13-F04-VIEW` | `status`, `severity`, `categoryId`, `assignedUserId`, `hasCompensation`, `from`, `to`, `mine`, tìm nhanh, trang | - | Chỉ đọc | Kèm ba thẻ đếm (BR-M13-044 đến BR-M13-049, BR-M13-067) |
| GET `/{id}` | `M13-F03-VIEW`, `M13-F02-VIEW` | `id` | - | Chỉ đọc | Nạp lại theo `Id` mỗi lần mở; kèm khối Đền bù và Hoàn tiền (BR-M13-039, BR-M13-043) |
| GET `/reservation-lookup` | `M13-F01-ADD` | chuỗi tìm từ 2 ký tự trở lên | - | Chỉ đọc (VW-04) | BR-M13-017 |
| POST `/` | `M13-F01-ADD` | `reservationId`, `categoryId`, `severity`, `reservationRoomId` (tuỳ chọn), `description`, `confirmDuplicate`, `RequestId` | `ERR-STATE`, `ERR-DUP`, `ERR-INPUT` | Giao dịch ngắn (khoá chia sẻ `Reservation` nếu cài đọc phòng-đơn) | Chép `RoomId` từ VW-03 và `DateSystem` từ VW-01; phát EV-15; cảnh báo trùng mềm cùng loại cùng đơn (BR-M13-021, BR-M13-060 đến BR-M13-062) |
| PUT `/{id}` | `M13-F01-EDIT` | `ExpectedStatus`, `ExpectedUpdatedDate`, đơn (chỉ khi chưa gắn giao dịch), loại, mức độ, phòng-đơn, mô tả | `ERR-STATE`, `ERR-INPUT` | Giao dịch ngắn | Chỉ khi Open hoặc InProgress (BR-M13-022, BR-M13-023) |
| GET `/{id}/compensation-form` | `M13-F02-COMPENSATE` | `id`, `reservationRoomId` | - | Chỉ đọc (VW-22, VW-07, VW-01) | Danh sách bill chịu ghi, số khách còn nợ, dịch vụ gán `COMPENSATION`, ngày hệ thống (BR-M13-033, BR-M13-038, BR-M13-054) |
| POST `/{id}/compensation` | `M13-F02-COMPENSATE` | `ExpectedStatus`, `folioReservationRoomId`, `page`, `useReservationRoomId`, `amount` (số nguyên đồng dương), `reason` (1 đến 500), `ExpectedDate`, `RequestId` | `ERR-STATE`, `ERR-DAY`, `ERR-BUSY`, `ERR-INPUT`, `ERR-DUP`; vướng Chặn của GATE-09 | TX-05 (CMD-02 `Normal`): khoá chia sẻ `TimeSystem`, khoá độc quyền `Reservation` của đơn chứa Folio chịu ghi ngay từ đầu, rồi gắn `TransactionId` cùng giao dịch | Số lượng −1, `Price` bằng số tiền, tối đa bằng số khách còn nợ của bill chịu ghi; hành động nhạy cảm, nhật ký trước và sau (BR-M13-024 đến BR-M13-034, BR-M13-037, BR-M13-066) |
| POST và DELETE `/{id}/compensation-link` | `M13-F02-LINK_COMPENSATION`, `M13-F02-UNLINK_COMPENSATION` | `ExpectedStatus`, `transactionId`, lý do gắn tuỳ chọn; khi gỡ lý do bắt buộc | `ERR-STATE`, `ERR-DUP` | Giao dịch ngắn, không gọi CMD-02 | Chỉ liên kết, không ghi tiền; hành động nhạy cảm (BR-M13-056 đến BR-M13-059, BR-M13-063) |
| GET `/{id}/compensation-candidates` | `M13-F02-LINK_COMPENSATION` | `id` | - | Chỉ đọc (VW-05) | Giao dịch đền bù hiệu lực của đơn chưa gắn khiếu nại nào (`BindingCode` `COMPENSATION`, `Total` âm) |
| POST `/{id}/assign` | `M13-F03-ASSIGN` | `ExpectedStatus`, `assignedUserId` hoặc trống | `ERR-STATE` | Giao dịch ngắn | Người phụ trách chọn từ danh sách do core cung cấp (BR-M13-040); "Giao cho tôi" dùng chung mã |
| POST `/{id}/start` | `M13-F03-START` | `ExpectedStatus` | `ERR-STATE` | Giao dịch ngắn | Open sang InProgress, cần người phụ trách (BR-M13-041) |
| POST `/{id}/resolve` | `M13-F03-RESOLVE` | `ExpectedStatus`, `resolvedNote` | `ERR-STATE`, `ERR-INPUT` | Giao dịch ngắn | Che `Description` và `ResolvedNote` khi khách của đơn đã ẩn danh hoá; đền bù ghi ở Folio mà chưa gắn chỉ nhắc, không chặn (BR-M13-042, BR-M13-065) |
| POST `/{id}/reopen` | `M13-F03-REOPEN` | `ExpectedStatus`, lý do bắt buộc | `ERR-STATE` | Giao dịch ngắn | Resolved sang Open, xoá `ResolvedNote` và `ResolvedDate` (BR-M13-050) |
| POST và DELETE `/{id}/refund-link` | `M13-F03-LINK_REFUND`, `M13-F03-UNLINK_REFUND` | `ExpectedStatus`, `transactionId`; gỡ cần lý do | `ERR-STATE`, `ERR-DUP` | Giao dịch ngắn | Giao dịch hoàn tiền hiệu lực do điều chỉnh sau Check-out của MOD-08 (BR-M13-051, BR-M13-064) |

## 4. Khung nhìn, sự kiện, cổng và kiểm Đóng ngày

### 4.1 Khung nhìn

| Mã | Chiều | Nội dung và cột chính | Bên liên quan | Ghi chú |
|---|---|---|---|---|
| VW-16 | Công bố | Khiếu nại và giao dịch đền bù liên kết, gồm `DateSystem`; `Complaint.RoomId` là cột nội bộ không công bố | Chưa có người đọc ở giai đoạn 1; MOD-15 thêm qua EP-06 | BR-M13-015; cài khung nhìn từ đợt 4 nhưng không có người dùng |
| VW-10 | Đọc | Loại khiếu nại (`Id`, `Code`, `Name`, `Status`); danh sách chọn chỉ loại đang Sử dụng, tra theo `Id` trả cả loại đã ngừng | MOD-01 chủ | BR-M13-018, BR-M13-043, BR-M13-049 |
| VW-04, VW-03, VW-21 | Đọc | Đơn (mã đặt phòng, trạng thái suy ra, `OrdererCustomerId`, `AutoMoveToMain`), phòng-đơn (trạng thái, nhóm, `RoomId`), khách theo phòng-đơn (`CustomerId`); lọc theo `OrdererCustomerId`, `CustomerId`, chuỗi và danh sách mã tối đa 100, mỗi lần kèm `HotelId` của khách | MOD-06 chủ | Đọc hết các trang khi trả lời GATE-11 và nhận EV-24 (DC-14) |
| VW-05, VW-22 | Đọc | Giao dịch đền bù và hoàn tiền (số tiền, dấu, `DateSystem`, người tạo, `Note`, trạng thái huỷ, `PaymentKind`, `PostMode`, `BindingCode`); số dư từng bill | MOD-08 chủ | Nguồn chọn bill chịu ghi và giao dịch để gắn |
| VW-07, VW-01 | Đọc | Dịch vụ gán `COMPENSATION` kèm giá, thuế, phí, `IsNET`; số phòng; CF-12, CF-31; ngày hệ thống | MOD-02, MOD-11 chủ | MOD-13 không đọc CF-29 (BR-M13-055) |

### 4.2 Sự kiện

| Mã | Chiều | Payload chính | Đồng bộ | Ghi chú |
|---|---|---|---|---|
| EV-15 | Phát | Mã khiếu nại, loại, đơn; chỉ phát khi thêm | Không đồng bộ; chưa có bên nhận nên dòng `EventOutbox` ghi trạng thái đã giao ngay | Không tính vào DC-18 và NA-33 (D89) |
| EV-24 | Nhận | `HotelId` của khách, mã khách, thời điểm | Không đồng bộ | Ghi đè `Description` của mọi khiếu nại của khách (kể cả chưa đóng) và `ResolvedNote` của khiếu nại đã đóng; đọc hết các trang, khoá dòng và đọc lại `Status` dưới khoá; phong bì thiếu mã khách hoặc thời điểm thì không xử lý và ghi nhật ký vận hành (BR-M13-052, DC-10) |

### 4.3 Cổng

| Mã | Chiều | Kiểm hoặc điều kiện | Mức | Ghi chú |
|---|---|---|---|---|
| GATE-11 | Đăng ký | Khách còn khiếu nại chưa đóng thì cảnh báo, với cả hai `Operation` (ẩn danh hoá, gộp khách); đọc hết các trang, chia nhóm 100 mã đơn; quá CF-12 giây trả cờ cắt "danh sách có thể chưa đủ" | Cảnh báo, không chặn | MOD-03 làm chủ; BR-M13-053; OQ-M13-020 đã đóng |
| GATE-09 | Chịu kiểm | Lệnh ghi đền bù chịu kiểm sẵn của MOD-08: phòng liên quan thuộc đơn còn phòng-đơn giữ chỗ hoặc đang ở, Folio chưa đóng sổ, đền bù không làm bill chịu ghi âm, kiểm ngày MOD-11, kiểm hoá đơn MOD-09 | Chặn | MOD-13 không tự kiểm lại; hiện nguyên văn vướng |
| GATE-06 | Không đăng ký | Khiếu nại không đổi số liệu tiền, kho, ca hay trạng thái phòng-đơn | - | BR-M13-068 (chấp nhận) |

## 5. Màn hình và thành phần giao diện

| Chức năng | Màn hoặc hộp thoại | Thành phần chính | Điều kiện hiện và khoá nút | Ghi chú |
|---|---|---|---|---|
| M13-F01 | Hộp thoại Ghi khiếu nại và Sửa khiếu nại | Ô tìm đơn (từ 2 ký tự), ô Loại, ô Mức độ, ô Phòng-đơn liên quan, ô Mô tả nhiều dòng, cảnh báo trùng mềm kèm nút Vẫn ghi | Sửa chỉ hiện khi Open hoặc InProgress; Lưu khoá khi form chưa hợp lệ; đổi đơn khoá khi đã gắn giao dịch | Nút Vẫn ghi dùng cùng `RequestId` (BR-M13-062) |
| M13-F02 | Khối Đền bù trong chi tiết và hộp thoại Ghi đền bù | Ô chọn phòng liên quan, Folio và Trang chịu ghi, ô Số tiền đền bù, ô Lý do, hiển thị số khách còn nợ của bill, nút Xác nhận ghi đền bù, nút Gắn đền bù đã ghi, nút Gỡ gắn đền bù | Ghi đền bù hiện khi Open hoặc InProgress và chưa có đền bù hiệu lực; khoá khi dịch vụ `COMPENSATION` chưa gán hoặc đơn không còn phòng-đơn giữ chỗ hoặc đang ở | Không đọc CF-29 (BR-M13-055) |
| M13-F03 | Hộp thoại chi tiết khiếu nại | Nút Phân công và Giao cho tôi, nút Bắt đầu xử lý, nút Đã xử lý xong kèm ô Cách xử lý, nút Mở lại kèm lý do, khối Hoàn tiền với nút Gắn và Gỡ gắn | Bắt đầu xử lý khoá khi chưa có người phụ trách; Mở lại chỉ hiện khi Resolved | Che nội dung khi khách đã ẩn danh hoá |
| M13-F04 | Màn Danh sách khiếu nại | Bộ lọc Trạng thái, Mức độ, Loại, Người phụ trách, Có đền bù, khoảng ngày; công tắc Của tôi; ô tìm nhanh; ba thẻ đếm; phân trang; nút Ghi khiếu nại | Luôn hiện, chỉ đọc | Bộ lọc Có đền bù có trần 1.000 khiếu nại (BR-M13-067) |

## 6. Danh sách story

Quy ước kích cỡ: S dưới một ngày; M một đến hai ngày; L ba đến năm ngày; XL phải tách. AC của từng chức năng ở `07_nghiem-thu_Fnn.md`; AC chung ở `07_nghiem-thu.md`.

| Mã story | Tiêu đề | Loại | Phụ thuộc | Kích cỡ | Quy tắc và AC liên quan | Ghi chú rủi ro |
|---|---|---|---|---|---|---|
| ST-M13-F01-01 | Tạo bảng `Complaint` và chỉ mục duy nhất có điều kiện | dữ liệu | MOD-02 (`Hotel`), MOD-06 (`Reservation`) | M | BR-M13-001, BR-M13-006 đến BR-M13-009, BR-M13-060, BR-M13-061; AC-M13-001 đến AC-M13-013 | Khoá ngoại tới `Room` và `ComplaintCategory` cho DC-12 |
| ST-M13-F01-02 | Khung nhìn tìm đơn và phòng-đơn khi ghi khiếu nại | khung nhìn | MOD-06 (VW-04, VW-03) | S | BR-M13-017, BR-M13-019 | Từ 2 ký tự trở lên |
| ST-M13-F01-03 | Lệnh ghi khiếu nại: chép `RoomId`, `DateSystem`, cảnh báo trùng, phát EV-15 | lệnh | ST-M13-F01-01, ST-M13-F01-02 | L | BR-M13-016, BR-M13-018, BR-M13-020, BR-M13-021, BR-M13-060 đến BR-M13-062 | Cảnh báo trùng là kiểm lúc ghi, không phải ràng buộc (OQ-M13-021) |
| ST-M13-F01-04 | Lệnh sửa khiếu nại (đổi đơn chỉ khi chưa gắn giao dịch) | lệnh | ST-M13-F01-03 | M | BR-M13-022, BR-M13-023; BR-M13-003 | So sánh-rồi-ghi theo `Status` và `UpdatedDate` |
| ST-M13-F01-05 | Công bố VW-16 | khung nhìn | ST-M13-F01-01 | S | BR-M13-015 | Chưa có người đọc; vẫn cài để MOD-15 thêm báo cáo sau |
| ST-M13-F01-06 | Bộ xử lý EV-24: ghi đè mô tả khiếu nại của khách đã ẩn danh hoá | sự kiện | ST-M13-F01-01 | M | BR-M13-052, BR-M13-065; AC-M13-091 | Đọc hết các trang, khoá dòng, đọc lại `Status` dưới khoá; phong bì thiếu trường |
| ST-M13-F01-07 | Đăng ký kiểm GATE-11 (cảnh báo khách còn khiếu nại chưa đóng, cờ cắt) | sự kiện | ST-M13-F01-01 | M | BR-M13-053; AC-M13-075, AC-M13-076 | 270 khiếu nại chưa đóng vượt hạn CF-12 thì trả cờ cắt |
| ST-M13-F01-08 | Giao diện hộp thoại Ghi và Sửa khiếu nại | giao diện | ST-M13-F01-03, ST-M13-F01-04 | M | BR-M13-016 đến BR-M13-023 | - |
| ST-M13-F01-09 | Kiểm thử F01 (22 AC) | kiểm thử | ST-M13-F01-08 | M | `07_nghiem-thu_F01.md` | - |
| ST-M13-F02-01 | Khung nhìn bill chịu ghi, số khách còn nợ và dịch vụ `COMPENSATION` | khung nhìn | MOD-08 (VW-22), MOD-02 (VW-07) | M | BR-M13-025, BR-M13-033, BR-M13-038, BR-M13-054; AC-M13-057 | Chọn Folio mặc định theo `AutoMoveToMain` (DC-17) |
| ST-M13-F02-02 | Lệnh Ghi đền bù: gọi CMD-02 `Normal`, một dòng số lượng −1, gắn `TransactionId` cùng giao dịch | lệnh | ST-M13-F02-01 | L | BR-M13-024, BR-M13-026 đến BR-M13-032, BR-M13-034, BR-M13-037, BR-M13-066; AC-M13-026 đến AC-M13-030, AC-M13-038 | Tiền và đồng thời: trần theo số khách còn nợ; hai người cùng ghi cho cùng bill |
| ST-M13-F02-03 | Lệnh Gắn đền bù đã ghi thẳng ở Folio và khung nhìn ứng viên | lệnh | ST-M13-F01-01, MOD-08 (VW-05) | M | BR-M13-056 đến BR-M13-059; AC-M13-062 | Chỉ liên kết, không gọi CMD-02; duy nhất theo `TransactionId` |
| ST-M13-F02-04 | Lệnh Gỡ gắn đền bù | lệnh | ST-M13-F02-03 | S | BR-M13-063, BR-M13-035 | Chỉ khi chưa xử lý xong; không đụng tiền |
| ST-M13-F02-05 | Giao diện hộp thoại Ghi đền bù | giao diện | ST-M13-F02-02 | M | BR-M13-030 đến BR-M13-033, BR-M13-038 | Ô Số tiền chỉ nhận số nguyên đồng dương (AC-M13-030) |
| ST-M13-F02-06 | Giao diện Gắn và Gỡ gắn đền bù | giao diện | ST-M13-F02-03, ST-M13-F02-04 | S | BR-M13-056, BR-M13-063 | - |
| ST-M13-F02-07 | Kiểm thử F02 (34 AC): trần, đồng thời, CF-29, `ERR-BUSY` | kiểm thử | ST-M13-F02-01 đến ST-M13-F02-06 | L | `07_nghiem-thu_F02.md` | Nhóm AC nhiều nhất của module |
| ST-M13-F03-01 | Lệnh Phân công, Bắt đầu xử lý | lệnh | ST-M13-F01-03 | S | BR-M13-040, BR-M13-041 | Danh sách người dùng do core cung cấp (yêu cầu với core) |
| ST-M13-F03-02 | Lệnh Đã xử lý xong (che nội dung khi khách ẩn danh hoá) và Mở lại | lệnh | ST-M13-F03-01 | M | BR-M13-042, BR-M13-050, BR-M13-065 | Nhắc, không chặn, khi đền bù ghi ở Folio chưa gắn khiếu nại |
| ST-M13-F03-03 | Lệnh Gắn và Gỡ gắn hoàn tiền | lệnh | ST-M13-F01-01, MOD-08 (VW-05) | M | BR-M13-051, BR-M13-064 | Giao dịch hoàn tiền do điều chỉnh sau Check-out (`PostMode` `Adjustment`) |
| ST-M13-F03-04 | Khung nhìn chi tiết khiếu nại: khối Đền bù và Hoàn tiền | khung nhìn | ST-M13-F01-03 | M | BR-M13-039, BR-M13-043 | Dịch vụ, phòng liên quan qua VW-07 |
| ST-M13-F03-05 | Giao diện chi tiết và theo dõi xử lý | giao diện | ST-M13-F03-01 đến ST-M13-F03-04 | M | BR-M13-040 đến BR-M13-051 | - |
| ST-M13-F03-06 | Kiểm thử F03 (14 AC) | kiểm thử | ST-M13-F03-05 | M | `07_nghiem-thu_F03.md` | - |
| ST-M13-F04-01 | Khung nhìn danh sách, tìm nhanh, thẻ đếm | khung nhìn | ST-M13-F01-01 | M | BR-M13-044 đến BR-M13-048 | Phân trang ở máy chủ (DC-14) |
| ST-M13-F04-02 | Bộ lọc Có đền bù và công tắc Của tôi | khung nhìn | ST-M13-F04-01 | S | BR-M13-049, BR-M13-067 | Trần 1.000 khiếu nại khi lọc theo giao dịch |
| ST-M13-F04-03 | Giao diện danh sách khiếu nại | giao diện | ST-M13-F04-01, ST-M13-F04-02 | M | BR-M13-044 đến BR-M13-049 | - |
| ST-M13-F04-04 | Kiểm thử F04 (9 AC) | kiểm thử | ST-M13-F04-03 | S | `07_nghiem-thu_F04.md` | - |
| ST-M13-F00-01 | Kiểm thử chung: cách ly khách sạn, `RequestId`, số liệu (13 AC) | kiểm thử | mọi story của module | S | `07_nghiem-thu.md` | - |

## 7. Nhóm kiểm thử khó phải có

| Nhóm | Tình huống và ví dụ số | Dải AC | Ghi chú |
|---|---|---|---|
| Trần đền bù | Bill còn nợ 300,000: ghi 300,000 thành công; ghi 2,000,000 bị chặn; bill khác trang 2 bằng 0 không dùng được để bù; đền bù không làm bill chịu ghi âm | AC-M13-027, AC-M13-028, AC-M13-026 | GATE-09 của MOD-08 |
| Số tiền đền bù | Ô Số tiền chỉ nhận số nguyên dương: trống, 0, -5, 100,000.5 bị từ chối; 231,000 hiển thị đúng; dấu hệ thống gán −1 làm `Total` âm | AC-M13-030, AC-M13-038 | DC-09, D89 |
| Đồng thời ghi đền bù | Hai khiếu nại K1, K2 cùng đơn cùng thấy còn nợ 300,000, hai người cùng ghi: khoá độc quyền `Reservation` ngay từ đầu, một bên thắng; ba hộp thoại K1 đến K3 cùng bill | AC-M13-058, AC-M13-069, AC-M13-090 | TX-05, BR-M13-029, BR-M13-066 |
| Đóng ngày đang chạy | CF-31 bằng 60 giây, chờ khoá 65 giây rồi `ERR-BUSY`, giữ hộp thoại, không lưu theo `RequestId` | AC-M13-085 | BR-M13-066, BR-M13-004 |
| CF-29 | Khách sạn A Tắt, khách sạn B Bật: MOD-13 không đổi hành vi theo CF-29; gắn đền bù ghi thẳng ở Folio | AC-M13-061, AC-M13-062 | BR-M13-055, BR-M13-058 |
| Khách ẩn danh hoá | EV-24 ghi đè `Description` của mọi khiếu nại của khách, `ResolvedNote` của khiếu nại đã đóng; GATE-11 cảnh báo khi còn khiếu nại chưa đóng, 270 khiếu nại vượt hạn trả cờ cắt | AC-M13-075, AC-M13-076, AC-M13-091 | BR-M13-052, BR-M13-053 |
| Ngày hệ thống lệch | Lệnh thiếu hoặc sai `ExpectedDate` nhận `ERR-INPUT`, không lưu theo `RequestId` | AC-M13-090 | BR-M13-033 |
| Quyền theo mã hành động | Người không có `M13-F02-COMPENSATE` không ghi được đền bù | AC-M13-037 | Core cấu hình quyền |

## 8. Điểm mở chặn việc cài và giả định tạm

| Mã | Nội dung ảnh hưởng | Mặc định đề xuất để cài | Ảnh hưởng story |
|---|---|---|---|
| OQ-M13-011 | Thuế suất và tính chất kế toán của đền bù; một hay nhiều dịch vụ `COMPENSATION` | Một dịch vụ gán `COMPENSATION` (BR-M13-025), `IsNET` true nên `Total` bằng số tiền nhập; kế toán thuế xác nhận cùng GAP-17 | ST-M13-F02-01, ST-M13-F02-02 |
| OQ-M13-021 | Hai lệnh khác `RequestId` cùng lúc có thể cùng qua cảnh báo trùng và tạo hai khiếu nại | Giữ cảnh báo mềm, không khoá theo đơn | ST-M13-F01-03 |
| OQ-M13-009 | `Description` và `ResolvedNote` là văn bản tự do có thể chứa dữ liệu cá nhân; ghi đè khi khách ẩn danh hoá | Ghi đè bằng hằng "ĐÃ ẨN DANH" khi nhận EV-24 (BR-M13-052) | ST-M13-F01-06 |
| OQ-M13-025 | Sau D90 quy tắc "không nhập số giấy tờ vào mô tả" còn giữ không | Giữ làm dòng nhắc với từ khoá NÊN (BR-M13-014) | ST-M13-F01-08 |

Điểm thấy trong SRS khi lập kế hoạch (ghi để chủ SRS xem, không tự sửa):

| Điểm | Mô tả | Gợi ý |
|---|---|---|
| Người phụ trách thuộc core | `AssignedUserId` cần danh sách người dùng của core (yêu cầu với core ở mục 14 hợp đồng); chưa có giao diện (adapter) tên chuẩn | BMAD đặt tên adapter danh sách người dùng khi thiết kế kiến trúc |

Phần chưa đọc: toàn văn từng BR (chỉ đọc 70 ký tự đầu), `07_nghiem-thu_F01.md`, `07_nghiem-thu_F03.md`, `07_nghiem-thu_F04.md` (chỉ lấy AC có ví dụ số), `09_truy-vet.md`, `10_kiem-tra.md`, các luồng LF-M13-01 đến LF-M13-12.

## 9. Thứ tự cài đề xuất trong module

| Bước | Nội dung | Story hoặc nhóm | Điều kiện đầu vào |
|---|---|---|---|
| 1 | Bảng `Complaint`, công bố VW-16 | ST-M13-F01-01, ST-M13-F01-05 | MOD-01 có `ComplaintCategory`; MOD-06 có `Reservation` |
| 2 | Khung nhìn tìm đơn, lệnh ghi và sửa khiếu nại, giao diện thêm và sửa | ST-M13-F01-02 đến ST-M13-F01-04, ST-M13-F01-08 | Bước 1; MOD-11 có VW-01 |
| 3 | Danh sách và tìm kiếm | ST-M13-F04-01 đến ST-M13-F04-03 | Bước 2 |
| 4 | Theo dõi xử lý: phân công, bắt đầu, xong, mở lại, chi tiết | ST-M13-F03-01, ST-M13-F03-02, ST-M13-F03-04, ST-M13-F03-05 | Bước 2; danh sách người dùng từ core |
| 5 | Ghi đền bù qua CMD-02 | ST-M13-F02-01, ST-M13-F02-02, ST-M13-F02-05 | MOD-08 công bố CMD-02 chế độ `Normal`, GATE-09, VW-22 |
| 6 | Gắn và gỡ gắn đền bù đã ghi; gắn và gỡ gắn hoàn tiền | ST-M13-F02-03, ST-M13-F02-04, ST-M13-F02-06, ST-M13-F03-03 | Bước 5; MOD-08 VW-05 |
| 7 | Bộ xử lý EV-24 và đăng ký GATE-11 | ST-M13-F01-06, ST-M13-F01-07 | MOD-03 phát EV-24 và chạy GATE-11 |
| 8 | Kiểm thử từng chức năng và kiểm thử chung | ST-M13-F01-09, ST-M13-F02-07, ST-M13-F03-06, ST-M13-F04-04, ST-M13-F00-01 | Bước 1 đến 7 |
