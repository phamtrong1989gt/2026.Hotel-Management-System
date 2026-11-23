---
part_of: MOD-11
file: 04_F01_ngay-he-thong.md
kind: function
function: M11-F01
read_first: 00_index.md
also_read: [01_quy-tac-chung.md, 05_du-lieu.md, 07_nghiem-thu_F01.md]
---
## 4. Đặc tả chức năng

### M11-F01 Ngày hệ thống

#### Mục đích
Giữ ngày hệ thống (business date) của từng khách sạn: tạo khi khách sạn được tạo, công bố qua VW-01 cho mọi module và hiển thị cho người dùng. Công bố ngày để module chủ lệnh ghi kiểm ngày lúc commit, nên mỗi giao dịch thuộc đúng một ngày.

#### Tác nhân và tiền điều kiện
Nhân viên ca đêm, Quản lý, Kế toán (xem); Hệ thống (tạo dòng khi nhận EV-18, kiểm ngày lúc ghi). Phạm vi `per_hotel`: khách sạn đã chọn, chọn rồi không đổi. Tiền điều kiện: người dùng đã đăng nhập qua core và khách sạn thuộc tập khách sạn được gán (INV-05). Việc tạo dòng `TimeSystem` không có người dùng thao tác riêng: chạy khi MOD-02 tạo khách sạn.

#### Hành động và nút

| Mã hành động | Nút hoặc điều khiển | Mô tả | Điều kiện hiển thị hoặc khoá |
|---|---|---|---|
| M11-F01-VIEW | Ô Ngày hệ thống; ô Ngày đồng hồ (UTC+7); ô Chênh lệch ngày; nút Làm mới | Xem ngày hệ thống của khách sạn đang chọn cùng ngày đồng hồ và số ngày trễ; nút Làm mới đọc lại từ VW-01 | Luôn hiện, chỉ đọc. Khách sạn chưa có `TimeSystem` thì hiện "Khách sạn chưa có ngày hệ thống" (BR-M11-007) |

#### Trường dữ liệu

| Trường | Kiểu | Bắt buộc | Giới hạn | Mặc định | Quy tắc |
|---|---|---|---|---|---|
| `Id` | int, tự tăng | có | - | tự sinh | Không nhập |
| `HotelId` | int | có | tham chiếu `Hotel.Id`; duy nhất trong bảng | khách sạn của EV-18 | BR-M11-001, BR-M11-002, BR-M11-010 |
| `Date` | datetime2 | có | ngày thuần, giờ 00:00:00; khi tạo không lớn hơn ngày đồng hồ UTC+7 cộng một ngày và không trước 2000-01-01 (BR-M11-011) | ngày hệ thống bắt đầu trong EV-18 | BR-M11-003, BR-M11-004, BR-M11-011, BR-M11-055 |
| `ClockDate` | date, tính ra, không lưu | không | ngày đồng hồ giờ Việt Nam UTC+7 | ngày hiện tại | BR-M11-006 |
| `LagDays` | int, tính ra, không lưu | không | bằng `ClockDate` trừ `Date`, đơn vị ngày; dương là ngày hệ thống trễ (từ 2 trở lên thì Đóng ngày báo vướng NA-37, BR-M11-108), âm là ngày hệ thống vượt đồng hồ | - | BR-M11-003 |

#### Quy tắc áp dụng
Quy tắc chung: BR-M11-001, BR-M11-002, BR-M11-003, BR-M11-004, BR-M11-005, BR-M11-006, BR-M11-007, BR-M11-008, BR-M11-009.

| Mã | Từ khoá | Quy tắc | Nguồn |
|---|---|---|---|
| BR-M11-010 | PHẢI | Khi nhận EV-18 (đồng bộ, cùng giao dịch tạo khách sạn), MOD-11 tạo đúng một dòng `TimeSystem` với `HotelId` của khách sạn mới và `Date` bằng ngày hệ thống bắt đầu trong sự kiện. Gặp lại `EventId` đã xử lý thì bỏ qua, không tạo dòng thứ hai. | GAP-01; INV-24; XF-01 bước 3; CR-12 |
| BR-M11-011 | PHẢI | MOD-11 từ chối tạo dòng, và vì EV-18 đồng bộ nên giao dịch tạo khách sạn không thành công, khi: ngày bắt đầu thiếu hoặc không phải ngày hợp lệ; hoặc ngày bắt đầu lớn hơn ngày đồng hồ UTC+7 cộng một ngày (cùng điều kiện của BR-M11-066); hoặc ngày bắt đầu trước 2000-01-01 (cận dưới cứng, XF-01 bước 2 và EV-18 của hợp đồng 0.4.45, OQ-M11-025 đã đóng); hoặc khách sạn đã có dòng `TimeSystem` do một sự kiện khác. Giá trị ngày bắt đầu có phần giờ: MOD-11 đổi sang giờ UTC+7 nếu giá trị mang độ lệch múi giờ, coi là giờ UTC+7 nếu không mang múi giờ, lấy phần ngày rồi đặt giờ 00:00:00; hai cận được kiểm trên ngày sau khi cắt. Thông điệp: "Không tạo được khách sạn: thiếu ngày hệ thống bắt đầu hoặc ngày không hợp lệ" và "Không tạo được khách sạn: khách sạn đã có ngày hệ thống". Thông điệp cho ngày lớn hơn ngày đồng hồ cộng một: "Không tạo được khách sạn: ngày hệ thống bắt đầu [ngày N] lớn hơn ngày hiện tại cộng một ngày [ngày C cộng một]." Thông điệp cho ngày trước cận dưới: "Không tạo được khách sạn: ngày hệ thống bắt đầu [ngày N] trước 2000-01-01." Ngày bắt đầu lùi về quá khứ nhưng không trước 2000-01-01 không bị từ chối (BR-M11-055). Ngày bắt đầu lớn hơn ngày đồng hồ cộng một khiến khách sạn không đóng được ngày và Sửa ngày hệ thống cũng chặn cùng ngưỡng, nên chặn ngay lúc tạo (D89). | XF-01 bước 3 (nhánh lỗi); INV-24; D91 |
| BR-M11-012 | PHẢI | VW-01 công bố cho mọi module đúng hai giá trị: `HotelId` và ngày hệ thống `Date` (một giá trị, không có trạng thái riêng). Module khác đọc ngày hệ thống chỉ qua VW-01. Từ hợp đồng 0.4.41: VW-01 luôn trả đúng một dòng, với ngày hệ thống hiện tại (không phải ngày đồng hồ), cho mọi khách sạn đã khởi tạo, tức đã có dòng `TimeSystem` sau khi MOD-11 nhận EV-18; module ghi bản ghi mang ngày hệ thống (ví dụ MOD-13 điền ngày hệ thống của khiếu nại lúc ghi) đọc VW-01 và dùng đúng giá trị này; khách sạn chưa có dòng thì VW-01 không trả dòng nào (BR-M11-007). | VW-01 (hợp đồng 0.4.0); DC-01; INV-04; OQ-M11-001 (đã đóng); `UX_PhanTichManHinh.md` mục 1.2 (giao diện cũ đọc `currentHotel.currentTimeSystem.current`) |
| BR-M11-013 | PHẢI | MOD-11 công bố ngày hệ thống qua VW-01 (BR-M11-012) và KHÔNG đăng ký kiểm tra vào GATE-09 (hợp đồng 0.4.43, D91): kiểm ngày lúc ghi là việc của module chủ lệnh ghi. Lệnh ghi tiền (CMD-02, CMD-03, CMD-06) mang `ExpectedDate` bắt buộc, là ngày hệ thống mà form đã đọc từ VW-01; thiếu hoặc không phải ngày hợp lệ thì module chủ lệnh từ chối cả lệnh và không ghi gì (thông điệp "Thiếu ngày hệ thống mong đợi hoặc ngày không hợp lệ"). Lúc commit, dưới khoá chia sẻ dòng `TimeSystem`, module chủ lệnh đọc `Date` hiện tại qua VW-01; khác `ExpectedDate` thì trả `ERR-DAY` và không ghi gì. Ghi sang ngày mới chỉ sau khi người dùng tải lại và xác nhận; không có trạng thái thứ ba. MOD-11 không kiểm lệnh của module khác; lệnh của chính MOD-11 so `ExpectedDate` ở BR-M11-023, BR-M11-044 và BR-M11-070. | GATE-09 (mục 3.4 hợp đồng 0.4.43: MOD-11 chỉ công bố ngày); XF-05 bước 2; mục 7 hợp đồng (`ERR-DAY`); CMD-02; `M15_QA_KeHoachKiemThu.md` test 2; D91 |
| BR-M11-014 | PHẢI | `Transaction.DateSystem` là `TimeSystem.Date` đọc trong cùng giao dịch ghi, tại lúc commit. Mọi giao dịch TX-01, TX-02, TX-03, TX-04, TX-05, TX-06, TX-07, TX-13, TX-14, TX-15, TX-19, TX-21, TX-28 lấy khoá chia sẻ dòng `TimeSystem` của khách sạn trước tiên và giữ tới hết giao dịch, nên ngày hệ thống đọc được không đổi tới lúc commit; vì vậy Đóng ngày, Mở lại ngày và Sửa ngày hệ thống chờ giao dịch đang chạy xong, và giao dịch đến sau chờ rồi đọc ngày mới. Giao dịch ghi lúc 00:30 giờ Việt Nam trước khi đóng ngày vẫn mang ngày hệ thống cũ. TX-21 (Huỷ và ghi lại giao dịch) thuộc danh sách này; TX-28 (Chuyển kho của MOD-12, mỗi lần ghi một giao dịch, hợp đồng 0.4.46) cũng giữ khoá chia sẻ `TimeSystem` và thuộc danh sách này nên Đóng ngày, Mở lại ngày và Sửa ngày hệ thống chờ cả chuyển kho; mỗi dòng của lô (TX-16) gọi các giao dịch trong danh sách nên giữ cùng khoá chia sẻ `TimeSystem` (hợp đồng 0.4.40, D89). | DC-01; INV-04; mục 7 hợp đồng (câu mở đầu nêu TX-01, TX-02, TX-03, TX-04, TX-05, TX-06, TX-07, TX-13, TX-14, TX-15, TX-19, TX-21, TX-28 giữ khoá chia sẻ `TimeSystem`); TX-05; TX-07; GAP-24; 0.4.0 |
| BR-M11-055 | PHẢI | Hai điều kiện của ngày hệ thống bắt đầu khi tạo khách sạn (D89, hợp đồng 0.4.40 XF-01 bước 2). (a) Thuộc MOD-02 ở form tạo khách sạn: ô ngày điền sẵn ngày hôm nay theo đồng hồ UTC+7; chặn khi lớn hơn hôm nay cộng một ngày (thông điệp do MOD-02 đặt, cùng điều kiện với BR-M11-066 và BR-M11-011); cảnh báo và cần xác nhận khi lùi quá 31 ngày so với ngày đồng hồ. (b) Thuộc MOD-11: khi nhận EV-18 MOD-11 từ chối ngày bắt đầu lớn hơn ngày đồng hồ cộng một ngày theo BR-M11-011, kể cả khi MOD-02 bị bỏ qua (gọi thẳng); MOD-11 KHÔNG ĐƯỢC từ chối EV-18 chỉ vì ngày bắt đầu lùi về quá khứ, kể cả lùi quá 31 ngày, miễn không trước 2000-01-01 (BR-M11-011, hợp đồng 0.4.45): ngày đó đã qua cảnh báo xác nhận của MOD-02, và nhập sai sau khi tạo khách sạn sửa bằng M11-F05 (M11-F05, BR-M11-103). | XF-01 bước 2; XF-31; 0.4.0; S4-11; M2-04 |

#### Luồng
Không áp dụng luồng chuẩn LF-M11-01 (chức năng không chạy cổng chặn). Luồng riêng của chức năng:

Luồng tạo ngày hệ thống khi nhận EV-18.

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | MOD-02 | Quản trị viên tạo khách sạn kèm ngày hệ thống bắt đầu (XF-01 bước 2); MOD-02 phát EV-18 đồng bộ trong cùng giao dịch | EV-18 mang mã khách sạn và ngày bắt đầu |
| 2 | MOD-11 | Nhận EV-18; nếu `EventId` đã xử lý thì bỏ qua | Không tạo dòng thứ hai (BR-M11-010) |
| 3 | MOD-11 | Kiểm ngày bắt đầu có giá trị, là ngày hợp lệ và không lớn hơn ngày đồng hồ UTC+7 cộng một ngày; kiểm khách sạn chưa có dòng `TimeSystem` | Sai: từ chối, giao dịch tạo khách sạn không thành công (BR-M11-011) |
| 4 | MOD-11 | Tạo đúng một dòng `TimeSystem`: `HotelId`, `Date` bằng ngày bắt đầu, phần giờ 00:00:00 | Khách sạn có ngày hệ thống; core ghi nhật ký thao tác (BR-M11-008) |

Luồng kiểm ngày lúc ghi (do module chủ lệnh ghi thực hiện; MOD-11 chỉ công bố ngày qua VW-01, không đăng ký vào GATE-09).

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Người dùng | Mở form ghi tiền; form đọc ngày hệ thống từ VW-01 và giữ làm `ExpectedDate` | Form mang `ExpectedDate` |
| 2 | Người dùng | Bấm Lưu | Lệnh mang `ExpectedDate` và `RequestId`; thiếu `ExpectedDate` hoặc không phải ngày hợp lệ thì module chủ lệnh từ chối cả lệnh, không ghi gì (BR-M11-013) |
| 3 | Module chủ lệnh ghi | Mở giao dịch, lấy khoá chia sẻ dòng `TimeSystem` của khách sạn | Đóng ngày đang giữ khoá độc quyền thì chờ tối đa CF-31 giây cộng 5 giây, hết hạn thì `ERR-BUSY` (BR-M11-101) |
| 4 | Module chủ lệnh ghi | Đọc ngày hệ thống hiện tại qua VW-01 (MOD-11 công bố), so với `ExpectedDate` | Khác nhau: `ERR-DAY` "Ngày hệ thống đã đổi từ [ngày cũ] sang [ngày mới]. Tải lại màn hình rồi làm lại.", giao dịch huỷ, không ghi gì |
| 5 | Module chủ lệnh ghi | Ghi `DateSystem` bằng `Date` vừa đọc, commit, nhả khoá | Giao dịch mang đúng ngày hệ thống lúc commit (BR-M11-014) |

Luồng xem ngày hệ thống.

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Người dùng | Mở chức năng Ngày hệ thống với khách sạn đã chọn | Hệ thống đọc dòng `TimeSystem` của khách sạn |
| 2 | Hệ thống | Khách sạn có dòng | Hiện `Date`, `ClockDate`, `LagDays` |
| 3 | Hệ thống | Khách sạn không có dòng | Hiện "Khách sạn chưa có ngày hệ thống", các ô còn lại để trống (BR-M11-007) |
| 4 | Người dùng | Bấm Làm mới | Đọc lại từ VW-01 và cập nhật các ô |

#### Hậu điều kiện
Sau khi nhận EV-18 thành công: khách sạn có đúng một dòng `TimeSystem` với `Date` là ngày bắt đầu; VW-01 trả ngày đó; core có nhật ký. Sau khi xem: không dữ liệu nào đổi. Sau kiểm ngày lúc ghi thành công: giao dịch mang ngày hệ thống đọc lúc commit; khi `ERR-DAY`: không ghi gì.

#### Nghiệm thu
AC-M11-001, AC-M11-002, AC-M11-003, AC-M11-004, AC-M11-005, AC-M11-006, AC-M11-007, AC-M11-008, AC-M11-009, AC-M11-010, AC-M11-011, AC-M11-012, AC-M11-013, AC-M11-014, AC-M11-015, AC-M11-016, AC-M11-017, AC-M11-068, AC-M11-162, AC-M11-175, AC-M11-188, AC-M11-189.

#### Nguồn
`07_VanHanhHeThong/00_TongQuan.md`; `07_VanHanhHeThong/01_DongNgay.md` mục 1, 2 và 5; DB Phần B.6 (`TimeSystem`); `M16_OnboardingHotelMoi.md` mục 3 bước 13 (nguồn nói khởi tạo bằng ngày thực tế lúc go-live; hợp đồng XF-01 bước 2 cho quản trị viên nhập ngày bắt đầu, hợp đồng thắng); `UX_PhanTichManHinh.md` mục 1.2 (giao diện cũ đọc ngày hệ thống của khách sạn); GAP-01; INV-24; INV-04.

