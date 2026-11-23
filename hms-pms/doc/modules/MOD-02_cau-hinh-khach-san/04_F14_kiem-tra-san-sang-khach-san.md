---
part_of: MOD-02
file: 04_F14_kiem-tra-san-sang-khach-san.md
kind: function
function: M02-F14
read_first: 00_index.md
also_read: [01_quy-tac-chung.md, 05_du-lieu.md, 07_nghiem-thu_F14.md]
---
### M02-F14 Kiểm tra sẵn sàng khách sạn

#### Mục đích
Cho quản trị viên xem khách sạn đang mở còn thiếu điều kiện cấu hình nào của MOD-02 trước khi chạy thật, để không phát hiện muộn khi lễ tân hoặc thu ngân đã thao tác (XF-01 bước 12). Chức năng chỉ đọc dữ liệu của chính MOD-02, không ghi và không chặn thao tác nào.

#### Tác nhân và tiền điều kiện
Quản trị viên. Phạm vi `per_hotel`. Tiền điều kiện: khách sạn đang mở đã có `Id`. Mở được bất cứ lúc nào, kể cả khi khách sạn Ngừng sử dụng (khi đó chỉ tab 1 dùng được, M02-F01). Chức năng nằm ở tab 1, nút Kiểm tra sẵn sàng.

#### Hành động và nút

| Mã hành động | Nút hoặc điều khiển | Mô tả | Điều kiện hiển thị hoặc khoá |
|---|---|---|---|
| M02-F14-VIEW | Nút Kiểm tra sẵn sàng ở tab 1; nút Kiểm tra lại | Mở bảng kết quả kiểm tra của khách sạn đang mở; Kiểm tra lại đọc lại dữ liệu và dựng lại bảng (BR-M02-117) | Hiện khi khách sạn đã có `Id` |
| - | Lối tới trên từng dòng có kết quả Thiếu | Chuyển tới tab xử lý điều kiện đó (ví dụ tab Khu vực, tab Phòng, tab Mã giao dịch - Dịch vụ, mục Gán dịch vụ cấu hình ở tab 1) | Chỉ hiện ở dòng Thiếu thuộc MOD-02 |
| - | Nút Đóng | Đóng bảng kết quả, không ghi gì | Luôn hiện trong bảng kết quả |

#### Trường dữ liệu
Các trường dưới đây là cột hiển thị của bảng kết quả, dựng lại mỗi lần mở; không phải cột của bảng nào và không lưu.

| Trường | Kiểu | Bắt buộc | Giới hạn | Mặc định | Quy tắc |
|---|---|---|---|---|---|
| `CheckCode` | varchar | có | mã cố định của điều kiện: `STD_TIMES`, `ZONE_HOTEL`, `ROOM_TYPE`, `ROOM`, `PAY_CASH`, `PAY_DEPOSIT`, `PAY_REFUND`, `BIND_ROOM_DAY`, `BIND_ROOM_HOUR`, `BIND_EAL_IN`, `BIND_EAL_OUT`, `BIND_CANCEL_FEE`, `BIND_COMPENSATION`, `REMIND_CASH_FLAG`, `REMIND_COMPANY_INFO`, `REMIND_PARTNER`, `REMIND_PRICE`, `REMIND_COMPLAINT_TYPE`, `REMIND_NATIONALITY` | - | BR-M02-115, BR-M02-116 |
| `Level` | tinyint | có | 0 là Bắt buộc, 1 là Tuỳ chọn, 2 là Nhắc ngoài module, 3 là Nhắc trong module | - | BR-M02-115, BR-M02-116 |
| `Result` | tinyint | có | 0 là Đạt, 1 là Thiếu (chỉ mức Bắt buộc), 2 là Chưa gán (chỉ mức Tuỳ chọn), 3 là Kiểm ở module khác (chỉ mức Nhắc ngoài module), 4 là Chỉ nhắc (chỉ mức Nhắc trong module) | - | BR-M02-114, BR-M02-115, BR-M02-116 |
| `Description` | nvarchar | có | điều kiện bằng lời; riêng `REMIND_COMPANY_INFO` kèm tên các cột còn trống | - | BR-M02-115, BR-M02-116 |
| `Consequence` | nvarchar | có | hậu quả khi thiếu, theo hợp đồng luồng | - | BR-M02-115, BR-M02-116 |
| `TargetTab` | tinyint | không | số tab của hộp thoại khách sạn (1 đến 7) để mở lối tới; trống ở dòng Nhắc ngoài module | - | BR-M02-117 |

#### Quy tắc áp dụng
Quy tắc chung: BR-M02-001, BR-M02-002, BR-M02-003, BR-M02-004, BR-M02-005, BR-M02-006, BR-M02-007, BR-M02-008, BR-M02-009, BR-M02-010, BR-M02-011, BR-M02-012, BR-M02-013, BR-M02-151, BR-M02-152.

| Mã | Từ khoá | Quy tắc | Nguồn |
|---|---|---|---|
| BR-M02-114 | PHẢI | Chức năng chỉ đọc dữ liệu của chính MOD-02 ở khách sạn đang mở: `Hotel`, `Zone`, `RoomType`, `Room`, `ServiceType`, `Service`, `HotelServiceBinding`. Chức năng KHÔNG ĐƯỢC ghi dữ liệu nào, KHÔNG ĐƯỢC chặn thao tác nào của người dùng hay của module khác, và KHÔNG ĐƯỢC đọc dữ liệu của module khác: điều kiện thuộc MOD-01, MOD-03 và MOD-04 chỉ là dòng nhắc (BR-M02-116), vì MOD-02 là tầng Nền và không phụ thuộc tầng cao (CR-06); riêng MOD-03 phụ thuộc MOD-02 từ D75 (`HotelId` của bốn bảng MOD-03 trỏ tới `Hotel`), nên MOD-02 đọc MOD-03 sẽ tạo vòng phụ thuộc. Việc đọc dùng truy vấn đếm theo khách sạn, không tải danh sách (DC-14). Việc kiểm tra liên module đầy đủ, gồm cảnh báo khách sạn đã có giao dịch Payment mà chưa có dịch vụ `IsCash`, KHÔNG thuộc chức năng này (OQ-M02-034 đã đóng theo hợp đồng 0.4.1: XF-01 bước 12 không có cảnh báo này) | XF-01 bước 12; CR-06; DC-14; D75 |
| BR-M02-115 | PHẢI | Mức Bắt buộc gồm 8 điều kiện, mỗi điều kiện có kết quả Đạt hoặc Thiếu. `STD_TIMES`: `SettingCheckInTime` và `SettingCheckOutTime` đều có giá trị (CF-07); hậu quả khi thiếu: không tạo được khách sạn thiếu giờ chuẩn, nên dòng này chỉ Thiếu với dữ liệu nạp bằng đường khác. `ZONE_HOTEL`: có ít nhất một khu vực `Type` 0 (Hotel) `Status` true; hậu quả: phòng không hiện trên sơ đồ phòng. `ROOM_TYPE`: có ít nhất một loại phòng `Status` true; hậu quả: không tạo được phòng. `ROOM`: có ít nhất một phòng `Status` true; hậu quả: không có phòng để đặt và Check-in. `PAY_CASH`: có ít nhất một dịch vụ `Status` true thuộc loại `Nature` 1 (Payment) với `PaymentKind` 0 (Payment) và `IsCash` true; hậu quả: không ghi được thanh toán tiền mặt gắn ca. `PAY_DEPOSIT`: có ít nhất một dịch vụ `Status` true thuộc loại `PaymentKind` 1 (Deposit); hậu quả: không ghi được tiền đặt cọc. `PAY_REFUND`: có ít nhất một dịch vụ `Status` true thuộc loại `PaymentKind` 2 (Refund); hậu quả: số dư âm lúc Check-out không có đường về 0. `BIND_ROOM_DAY`: có dòng `HotelServiceBinding` cho `ROOM_DAY`; hậu quả: chặn tính tiền phòng theo ngày và chặn Check-in phòng-đơn thuê ngày với "Khách sạn chưa cấu hình dịch vụ Tiền phòng theo ngày" (kiểm của MOD-08 theo GATE-02, không chặn tạo đơn; từ hợp đồng 0.4.46, D92), không chặn biến thể khác (CF-01); đây là điều kiện bắt buộc duy nhất của nhóm gán dịch vụ (D89). Dịch vụ `Status` false không được tính. | XF-01 bước 4, 5, 6, 12; CF-01; CF-07; GAP-19 |
| BR-M02-116 | PHẢI | Mức Tuỳ chọn có năm điều kiện; điều kiện nào có dòng `HotelServiceBinding` tương ứng thì Đạt, chưa có thì kết quả là Chưa gán (không tính vào số điều kiện Thiếu): `BIND_ROOM_HOUR` (`ROOM_HOUR`; hậu quả: chặn tính tiền phòng theo giờ và chặn Check-in phòng-đơn thuê giờ, GATE-02, D92), `BIND_EAL_IN` (`EAL_IN`; hậu quả: chặn phụ phí đến sớm), `BIND_EAL_OUT` (`EAL_OUT`; hậu quả: chặn phụ phí về muộn), `BIND_CANCEL_FEE` (`CANCEL_FEE`; hậu quả: ô Phí huỷ của hộp thoại Huỷ hoặc NoShow bị khoá, chỉ huỷ khi mọi bill của Folio phòng-đơn bằng 0), `BIND_COMPENSATION` (`COMPENSATION`; hậu quả: không ghi được đền bù, cả ở Folio lẫn từ khiếu nại). Mức Nhắc trong module có hai dòng cố định, luôn hiện với kết quả Chỉ nhắc, không tính vào số điều kiện Thiếu và không chặn gì. (1) `REMIND_CASH_FLAG`, hệ thống KHÔNG kiểm: dịch vụ Đặt cọc và Hoàn tiền thu hoặc chi bằng tiền mặt phải có `IsCash` true (BR-M02-063); từ hợp đồng 0.4.46 `IsCash` bắt buộc chọn rõ khi tạo dịch vụ và hỏi xác nhận khi chọn Không cho Đặt cọc hoặc Hoàn tiền (BR-M02-162), dòng nhắc giữ lại để người quản trị rà các dịch vụ đã chọn Không; hậu quả khi thiếu cờ: tiền cọc hoặc tiền hoàn mặt không vào tiền kỳ vọng của ca. (2) `REMIND_COMPANY_INFO` (H-08): nhắc nhập `Address`, `CompanyReportTitle1`, `CompanyReportTitle2` và `Logo` ở tab 1; hệ thống đọc bốn cột này của chính `Hotel` (không đọc module khác) và nêu trong `Description` tên các cột còn trống ("Chưa nhập: [tên cột]") hoặc "Cả bốn thông tin đã có"; kết quả luôn là Chỉ nhắc dù cột trống hay đủ; `TargetTab` là 1; hậu quả khi trống: tiêu đề của tệp Xuất và bản In của báo cáo thiếu dòng địa chỉ, tiêu đề hoặc logo (do MOD-15 dựng). Mức Nhắc ngoài module có bốn dòng cố định, luôn hiện với kết quả Kiểm ở module khác và hệ thống KHÔNG đọc dữ liệu đó: `REMIND_PARTNER` nhắc cần có đối tác mặc định Khách lẻ của chính khách sạn này ở MOD-03 (đối tác riêng theo khách sạn, D75), hậu quả: không tạo được đơn; `REMIND_PRICE` nhắc cần có bảng giá ở MOD-04 cho mọi loại phòng và nhóm nguồn khách, hậu quả: thiếu giá thì chặn tạo đơn và Check-in với đêm chưa có giá; `REMIND_COMPLAINT_TYPE` nhắc cần có ít nhất một loại khiếu nại đang Sử dụng ở MOD-01, hậu quả: chưa ghi được khiếu nại; `REMIND_NATIONALITY` nhắc cần có ít nhất một quốc tịch đang Sử dụng ở MOD-01, hậu quả: không tạo được khách và hồ sơ khai báo lưu trú không phân biệt được khách trong nước. | XF-01 bước 6, 7, 8, 12; CF-01; GAP-02; GAP-13; GATE-02; D75; D89; D92 |
| BR-M02-117 | PHẢI | Bảng kết quả có dòng tóm tắt "Còn thiếu N điều kiện bắt buộc" với N là số dòng mức Bắt buộc có kết quả Thiếu; N bằng 0 thì hiện "Đủ điều kiện cấu hình của MOD-02". Thứ tự dòng cố định: 8 dòng mức Bắt buộc theo thứ tự ở BR-M02-115, rồi năm dòng mức Tuỳ chọn, rồi hai dòng mức Nhắc trong module (`REMIND_CASH_FLAG` rồi `REMIND_COMPANY_INFO`), rồi bốn dòng mức Nhắc ngoài module theo thứ tự ở BR-M02-116. Mỗi dòng Thiếu có lối tới tab xử lý (`TargetTab`). Kết quả dựng lại mỗi lần mở và mỗi lần Kiểm tra lại, không lưu. | XF-01 bước 12 |

#### Luồng
LF-M02-01 KHÔNG áp dụng (không có danh sách bản ghi); LF-M02-02, LF-M02-03, LF-M02-04 KHÔNG áp dụng vì chức năng chỉ đọc. Luồng riêng của chức năng:

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Quản trị viên | Mở khách sạn bằng Sửa, vào tab 1, bấm Kiểm tra sẵn sàng | Hệ thống đếm dữ liệu của khách sạn đang mở theo BR-M02-115, BR-M02-116 và dựng bảng kết quả (BR-M02-117) |
| 2 | Quản trị viên | Bấm lối tới trên một dòng Thiếu | Hộp thoại chuyển sang tab xử lý điều kiện đó; bảng kết quả đóng |
| 3 | Quản trị viên | Sửa cấu hình rồi bấm Kiểm tra lại | Bảng dựng lại theo dữ liệu mới |
| 4 | Quản trị viên | Bấm Đóng | Không ghi gì; thao tác khác của khách sạn không bị chặn dù còn dòng Thiếu |

#### Hậu điều kiện
Không đổi dữ liệu nào. Không có nhật ký thao tác vì không có thêm, sửa hoặc xoá. Kết quả chỉ có giá trị tại thời điểm dựng bảng.

#### Nghiệm thu
AC-M02-142, AC-M02-143, AC-M02-144, AC-M02-145, AC-M02-202, AC-M02-251.

#### Nguồn
Hợp đồng luồng 0.4.0: XF-01 bước 12, CF-01, CF-07, GAP-02, GAP-13, CR-06; phiếu thay đổi 0.4.0 (dòng kiểm tra sẵn sàng khách sạn và quyết định bổ sung về phạm vi chỉ đọc dữ liệu của MOD-02); `M16_OnboardingHotelMoi.md` mục 3 và mục 4 (trình tự cấu hình, lỗi quên cấu hình). Khác phiếu gốc: không kiểm đối tác mặc định ở MOD-03, bảng giá ở MOD-04 và giao dịch Payment ở MOD-08 bằng cách đọc dữ liệu của các module đó; hai điều kiện đầu chỉ là dòng nhắc, điều kiện cuối bỏ ở chức năng này (OQ-M02-034).

