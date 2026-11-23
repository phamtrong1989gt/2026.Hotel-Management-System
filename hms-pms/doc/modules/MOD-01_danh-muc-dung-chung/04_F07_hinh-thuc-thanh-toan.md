---
part_of: MOD-01
file: 04_F07_hinh-thuc-thanh-toan.md
kind: function
function: M01-F07
read_first: 00_index.md
also_read: [01_quy-tac-chung.md, 05_du-lieu.md, 07_nghiem-thu_F07.md]
---
### M01-F07 Hình thức thanh toán

#### Mục đích
Quản lý danh mục nhãn "Hình thức thanh toán" (ví dụ Tiền mặt, Chuyển khoản, Công ty thanh toán) mà người dùng chọn khi tạo đơn đặt phòng, lưu ở `Reservation.PaymentId`. Nhãn chỉ mang tính tham khảo. Đây không phải phương thức thanh toán khi ghi tiền: phương thức khi ghi tiền là `Service` thuộc `ServiceType` loại Payment (MOD-02, MOD-08) (D15).

#### Tác nhân và tiền điều kiện
Quản trị viên. Phạm vi `shared`, không chọn khách sạn. Tiền điều kiện: người dùng đã đăng nhập qua core.

#### Hành động và nút

| Mã hành động | Nút hoặc điều khiển | Mô tả | Điều kiện hiển thị hoặc khoá |
|---|---|---|---|
| M01-F07-VIEW | Ô tìm nhanh; bộ lọc Trạng thái; phân trang; tiêu đề cột | Xem, tìm, lọc, sắp xếp danh sách; cột: `Code`, `Name`, `Status`, ngày tạo, ngày sửa | Luôn hiện |
| M01-F07-ADD | Nút Thêm mới; nút Lưu khi thêm | Thêm bản ghi | Lưu khoá khi form chưa hợp lệ hoặc đang xử lý |
| M01-F07-EDIT | Nút Sửa trên dòng; nút Lưu khi sửa; công tắc Trạng thái | Sửa bản ghi, đổi trạng thái; tắt công tắc Trạng thái kèm cảnh báo khi còn tham chiếu (BR-M01-039) | Lưu khoá khi form chưa hợp lệ hoặc đang xử lý |
| M01-F07-DELETE | Nút Xoá trong hộp thoại sửa | Xoá bản ghi chưa được tham chiếu | Chỉ hiện khi sửa; khoá khi đang xử lý; chặn khi có tham chiếu (BR-M01-011) |
| - | Nút Đóng | Đóng hộp thoại không lưu | Luôn hiện trong hộp thoại |
| - | Biểu tượng hợp lệ | Báo đã nhập đủ hoặc chưa đủ thông tin | Luôn hiện trong hộp thoại |

#### Trường dữ liệu

| Trường | Kiểu | Bắt buộc | Giới hạn | Mặc định | Quy tắc |
|---|---|---|---|---|---|
| `Id` | int, tự tăng | có | - | tự sinh | Không nhập |
| `Code` | nvarchar | có | tối đa 50 ký tự | - | BR-M01-001, BR-M01-002, BR-M01-005, BR-M01-006, BR-M01-007, BR-M01-008, BR-M01-047, BR-M01-048 |
| `Name` | nvarchar | có | tối đa 200 ký tự | - | BR-M01-003, BR-M01-004, BR-M01-005, BR-M01-006, BR-M01-007, BR-M01-008, BR-M01-029, BR-M01-047 |
| `Status` | bit | có | true hoặc false | true | BR-M01-009, BR-M01-010, BR-M01-039 |
| `CreatedDate` | datetime2 | có | - | thời điểm tạo | BR-M01-013 |
| `CreatedUser` | int, mã người dùng của core | có | cột cho phép NULL chỉ ở bản ghi do nạp dữ liệu khởi tạo khi core chưa cấp người dùng hệ thống (BR-M01-036) | người dùng đang đăng nhập; bản ghi nạp khởi tạo theo BR-M01-036 | BR-M01-013, BR-M01-036 |
| `UpdatedDate` | datetime2 | không | - | trống | BR-M01-013 |
| `UpdatedUser` | int, mã người dùng của core | không | - | trống | BR-M01-013 |

#### Quy tắc áp dụng
Quy tắc chung: BR-M01-001, BR-M01-002, BR-M01-003, BR-M01-004, BR-M01-005, BR-M01-006, BR-M01-007, BR-M01-008, BR-M01-009, BR-M01-010, BR-M01-011, BR-M01-012, BR-M01-013, BR-M01-014, BR-M01-015, BR-M01-034, BR-M01-035, BR-M01-036, BR-M01-039, BR-M01-040, BR-M01-047, BR-M01-048, BR-M01-049, BR-M01-050.

| Mã | Từ khoá | Quy tắc | Nguồn |
|---|---|---|---|
| BR-M01-029 | KHÔNG ĐƯỢC | Giá trị của `Payment` KHÔNG điều khiển logic và KHÔNG tạo hay đổi giao dịch: đổi hình thức thanh toán của đơn không làm đổi giao dịch hay số dư công nợ. | D15; `11_THIET_KE_LAI_PHAN_LOAI_DICH_VU.md` điểm 4 |
| BR-M01-030 | PHẢI | Chặn xoá khi còn `Reservation` tham chiếu `PaymentId`; chỉ được Ngừng sử dụng. | D15; khuôn chung của module |
| BR-M01-031 | PHẢI | Khi tạo đơn đặt phòng ở MOD-06, người dùng PHẢI chọn một hình thức thanh toán từ danh mục này; chỉ bản ghi có `Status` true được chọn. | D15; người dùng xác nhận 2026-11-14 |

#### Luồng
Áp dụng LF-M01-01, LF-M01-02, LF-M01-03, LF-M01-04. Không có bước khác biệt.

#### Hậu điều kiện
Sau thêm hoặc sửa thành công: bản ghi có trong danh sách với giá trị vừa lưu. Sau xoá thành công: bản ghi không còn; mã và tên dùng lại được. Core có nhật ký của thao tác.

#### Nghiệm thu
AC-M01-001, AC-M01-002, AC-M01-003, AC-M01-004, AC-M01-005, AC-M01-006, AC-M01-007, AC-M01-008, AC-M01-009, AC-M01-010, AC-M01-011, AC-M01-012, AC-M01-013, AC-M01-014, AC-M01-015, AC-M01-016, AC-M01-017, AC-M01-018, AC-M01-019, AC-M01-030, AC-M01-031, AC-M01-035, AC-M01-039, AC-M01-040, AC-M01-044, AC-M01-045, AC-M01-046, AC-M01-047, AC-M01-053, AC-M01-054, AC-M01-055, AC-M01-056, AC-M01-057, AC-M01-058, AC-M01-059, AC-M01-060, AC-M01-061, AC-M01-062, AC-M01-063.

#### Nguồn
Mã của bản cũ: `PaymentController`, `IPaymentService`, `payment-edit.component.html` (không nằm trong thư mục SRS); `11_THIET_KE_LAI_PHAN_LOAI_DICH_VU.md` điểm 3 và 4; D15. Khác bản cũ: bản cũ thêm và sửa không kiểm tra trùng mã hay tên, và xoá là xoá cứng không kiểm tra tham chiếu; giao diện cũ cho nhập mã tới 100 ký tự trong khi bảng chỉ cho 50, SRS mới dùng 50 và áp khuôn chung. Bảng `ReservationPayment` của bản cũ (thêm cột `Note`) không có màn hình hay controller nên bỏ. Việc bắt buộc chọn hình thức thanh toán khi tạo đơn được người dùng xác nhận ngày 2026-11-14 và thực hiện ở MOD-06 (BR-M01-031, OQ-M01-006).

