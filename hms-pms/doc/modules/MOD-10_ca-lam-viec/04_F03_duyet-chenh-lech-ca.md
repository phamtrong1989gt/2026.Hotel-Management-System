---
part_of: MOD-10
file: 04_F03_duyet-chenh-lech-ca.md
kind: function
function: M10-F03
read_first: 00_index.md
also_read: [01_quy-tac-chung.md, 05_du-lieu.md, 07_nghiem-thu_F03.md]
---
### M10-F03 Duyệt chênh lệch ca

#### Mục đích
Cho người thứ hai duyệt hoặc từ chối yêu cầu đóng ca có chênh lệch vượt ngưỡng CF-05. Duyệt thì ca đóng theo số đã đếm; từ chối thì ca về trạng thái Đang mở để chủ ca đếm lại.

#### Tác nhân và tiền điều kiện
Quản lý. Phạm vi `per_hotel`: khách sạn đã chọn, chọn rồi không đổi (D13). Tiền điều kiện: đã đăng nhập qua core; khách sạn có ít nhất một yêu cầu Pending; người thực hiện KHÁC chủ ca của yêu cầu. Vai trò nào được dùng mã hành động Duyệt và Từ chối do core cấu hình sau (D12).

#### Hành động và nút

| Mã hành động | Nút hoặc điều khiển | Mô tả | Điều kiện hiển thị hoặc khoá |
|---|---|---|---|
| M10-F03-VIEW | Bộ lọc Trạng thái yêu cầu (Tất cả, Chờ duyệt, Đã duyệt, Từ chối, Đã rút); bảng Yêu cầu; nút Làm mới | Xem yêu cầu đóng ca của khách sạn đang chọn; cột: Mã yêu cầu, Chủ ca, Giờ gửi, Tiền đầu ca, Tiền kỳ vọng, Tiền đếm, Chênh lệch, Ngưỡng lúc gửi, Lý do chênh lệch, Trạng thái, Người quyết định, Ghi chú quyết định | Luôn hiện, chỉ đọc |
| M10-F03-APPROVE | Nút Duyệt trên dòng Chờ duyệt; hộp thoại gồm ô Ghi chú duyệt, nút Xác nhận duyệt | Duyệt chênh lệch và đóng ca theo số đã đếm | Chỉ hiện trên dòng Chờ duyệt; khoá khi người dùng là chủ ca của dòng đó; nút Xác nhận duyệt khoá khi ghi chú trống hoặc đang xử lý |
| M10-F03-REJECT | Nút Từ chối trên dòng Chờ duyệt; hộp thoại gồm ô Lý do từ chối, nút Xác nhận từ chối | Từ chối yêu cầu; ca về Open | Chỉ hiện trên dòng Chờ duyệt; khoá khi người dùng là chủ ca của dòng đó; nút Xác nhận từ chối khoá khi lý do trống hoặc đang xử lý |
| - | Nút Hủy | Đóng hộp thoại, không đổi gì | Luôn hiện trong hộp thoại |

#### Trường dữ liệu

| Trường | Kiểu | Bắt buộc | Giới hạn | Mặc định | Quy tắc |
|---|---|---|---|---|---|
| `ShiftCloseRequest.Id` | int, tự tăng | có | - | tự sinh | Không nhập |
| `ShiftCloseRequest.ShiftId` | int | có | ca PendingClose của khách sạn đang chọn | - | BR-M10-001, BR-M10-035 |
| `ShiftCloseRequest.Status` | tinyint | có | 0 Pending, 1 Approved, 2 Rejected, 3 Withdrawn; Duyệt đặt 1, Từ chối đặt 2 | 0 | BR-M10-035, BR-M10-036 |
| `ShiftCloseRequest.CountedCash` | decimal(15,2) | có, chỉ hiển thị | giá trị chủ ca đã gửi | - | BR-M10-035 |
| `ShiftCloseRequest.ExpectedCash` | decimal(15,2) | có, chỉ hiển thị | giá trị tính lúc gửi | - | BR-M10-035 |
| `ShiftCloseRequest.Difference` | decimal(15,2), có dấu | có, chỉ hiển thị | giá trị lúc gửi | - | BR-M10-011 |
| `ShiftCloseRequest.DifferenceReason` | nvarchar(500) | có, chỉ hiển thị | lý do chủ ca đã nhập | - | BR-M10-029 |
| `ShiftCloseRequest.ThresholdAtRequest` | decimal(15,2) | có, chỉ hiển thị | ngưỡng tại lúc gửi | - | BR-M10-037 |
| `ShiftCloseRequest.CreatedDate` | datetime2 | có | thời điểm gửi yêu cầu | thời điểm gửi | BR-M10-006 |
| `ShiftCloseRequest.CreatedUser` | int, mã người dùng của core | có | chủ ca gửi yêu cầu | chủ ca | BR-M10-033 |
| `ShiftCloseRequest.UpdatedDate` | datetime2 | không | thời điểm duyệt, từ chối hoặc rút | trống khi Pending | BR-M10-035, BR-M10-036 |
| `ShiftCloseRequest.UpdatedUser` | int, mã người dùng của core | không | người duyệt, người từ chối hoặc chủ ca khi rút | trống khi Pending | BR-M10-033 |
| `ShiftCloseRequest.DecisionNote` | nvarchar(500) | có khi Duyệt, Từ chối hoặc rút | từ 1 đến 500 ký tự; ô nhập là Ghi chú duyệt, Lý do từ chối hoặc Lý do rút | trống | BR-M10-034 |
| `RequestId` | chuỗi định danh | có | duy nhất theo (`HotelId`, `RequestId`) | giao diện sinh khi mở hộp thoại, giữ nguyên khi bấm lại hoặc gửi lại | BR-M10-014 |
| `Shift.ApprovedByUserId` | int, mã người dùng của core | có khi Duyệt | người duyệt, khác chủ ca | người thực hiện lệnh Duyệt | BR-M10-033, BR-M10-035 |

#### Quy tắc áp dụng
Quy tắc chung: BR-M10-001, BR-M10-002, BR-M10-003, BR-M10-004, BR-M10-005, BR-M10-006, BR-M10-007, BR-M10-008, BR-M10-009, BR-M10-010, BR-M10-011, BR-M10-012, BR-M10-013, BR-M10-014, BR-M10-015, BR-M10-016, BR-M10-017, BR-M10-018, BR-M10-064, BR-M10-065, BR-M10-072, BR-M10-091, BR-M10-103.

| Mã | Từ khoá | Quy tắc | Nguồn |
|---|---|---|---|
| BR-M10-033 | PHẢI | Người duyệt hoặc từ chối PHẢI khác chủ ca của yêu cầu (người thứ hai). Trùng thì chặn "Người duyệt phải khác người đóng ca." Nút Duyệt và Từ chối khoá trên dòng của chính người dùng. | XF-12 bước 3 (người thứ hai duyệt); SM-05; GAP-28 |
| BR-M10-034 | PHẢI | Duyệt và Từ chối bắt buộc ghi chú `DecisionNote` từ 1 đến 500 ký tự; thiếu thì khoá nút xác nhận và hiện "Vui lòng nhập ghi chú duyệt." khi Duyệt, "Vui lòng nhập lý do từ chối." khi Từ chối Cả hai là hành động nhạy cảm có mã riêng (BR-M10-018). | mục 12 hợp đồng; SM-05 |
| BR-M10-035 | PHẢI | Duyệt chạy trong TX-14: lấy khoá độc quyền dòng `Shift`; ca không còn ở PendingClose hoặc yêu cầu không còn Pending thì `ERR-STATE`. Hệ thống tính lại `ExpectedCash` theo LF-M10-01 và so với `ExpectedCash` của yêu cầu; khác nhau thì `ERR-STATE`, yêu cầu giữ Pending và chủ ca phải rút yêu cầu rồi đếm lại. Hợp lệ thì chạy LF-M10-02 với `CloseKind` 0, `CountedCash`, `Difference`, `DifferenceReason` và `CloseNote` lấy từ yêu cầu, `ClosedByUserId` và `ApprovedByUserId` đều là người duyệt (người bấm lệnh làm ca sang Closed, cùng người với người thực hiện ở phong bì của EV-14; `Shift.UserId` vẫn là chủ ca; hợp đồng 0.4.43, D91; OQ-M10-035 đã đóng); ca chuyển PendingClose sang Closed; yêu cầu chuyển Approved, ghi `DecisionNote`, `UpdatedDate`, `UpdatedUser`. | XF-12 bước 3 và 5; SM-05; TX-14; INV-18 |
| BR-M10-036 | PHẢI | Từ chối chạy trong TX-14: yêu cầu chuyển Rejected, ghi `DecisionNote`, `UpdatedDate`, `UpdatedUser`; ca chuyển PendingClose sang Open và nhận giao dịch tiền mặt trở lại; chủ ca đếm lại (lần Xem chênh lệch sau từ chối tính là đếm lại, BR-M10-074) và được gửi yêu cầu mới. Từ chối KHÔNG phát EV-14 vì ca chưa đóng. | XF-12 bước 3; SM-05 |
| BR-M10-037 | PHẢI | Việc cần duyệt hay không dựa vào ngưỡng tại lúc gửi, lưu ở `ThresholdAtRequest`. Đổi CF-05 sau lúc gửi KHÔNG làm đổi, huỷ hay duyệt tự động yêu cầu đang chờ (CR-09). | CF-05; CR-09 |
| BR-M10-038 | PHẢI | Danh sách yêu cầu mặc định lọc trạng thái Chờ duyệt và sắp theo `CreatedDate` tăng dần (yêu cầu cũ nhất trước). OQ-M10-011 đã đóng. | điều phối viên chốt 2026-11-14 |

#### Luồng
Áp dụng LF-M10-01 ở bước 5 của luồng duyệt và LF-M10-02 ở bước 6 của luồng duyệt. Luồng duyệt:

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Người dùng | Mở chức năng Duyệt chênh lệch ca với khách sạn đã chọn | Hiện danh sách yêu cầu Chờ duyệt, cũ nhất trước (BR-M10-038) |
| 2 | Người dùng | Chọn một dòng Chờ duyệt, bấm Duyệt | Hộp thoại hiện chủ ca, tiền kỳ vọng, tiền đếm, chênh lệch, ngưỡng lúc gửi, lý do chênh lệch; dòng của chính người dùng thì nút khoá (BR-M10-033) |
| 3 | Người dùng | Nhập ghi chú, bấm Xác nhận duyệt | Lệnh mang `RequestId` đã sinh lúc mở hộp thoại; ghi chú trống: khoá nút (BR-M10-034, BR-M10-014) |
| 4 | Hệ thống | Mở TX-14, lấy khoá độc quyền dòng `Shift`; kiểm ca ở PendingClose và yêu cầu còn Pending | Không còn: `ERR-STATE` (BR-M10-035) |
| 5 | Hệ thống | Tính lại `ExpectedCash` theo LF-M10-01, so với `ExpectedCash` của yêu cầu | Khác nhau: `ERR-STATE`, yêu cầu giữ Pending (BR-M10-035) |
| 6 | Hệ thống | Chạy LF-M10-02 với `CloseKind` 0, `ClosedByUserId` và `ApprovedByUserId` là người duyệt; chuyển yêu cầu sang Approved | Ca Closed; EV-14 trong `EventOutbox` (BR-M10-035) |
| 7 | Hệ thống | Commit; core ghi nhật ký trước, sau và ghi chú | Dòng chuyển sang Đã duyệt |

Luồng từ chối:

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Người dùng | Chọn một dòng Chờ duyệt, bấm Từ chối | Hộp thoại hiện ô Lý do từ chối; dòng của chính người dùng thì nút khoá (BR-M10-033) |
| 2 | Người dùng | Nhập lý do, bấm Xác nhận từ chối | Lệnh mang `RequestId` đã sinh lúc mở hộp thoại; lý do trống: khoá nút (BR-M10-034) |
| 3 | Hệ thống | Mở TX-14, lấy khoá độc quyền dòng `Shift`; kiểm ca ở PendingClose và yêu cầu còn Pending | Không còn: `ERR-STATE` |
| 4 | Hệ thống | Chuyển yêu cầu sang Rejected; ghi `DecisionNote`, `UpdatedDate`, `UpdatedUser`; đổi `Shift.Status` về 0 | Ca về Open, nhận giao dịch tiền mặt trở lại (BR-M10-036) |
| 5 | Hệ thống | Commit; core ghi nhật ký | Dòng chuyển sang Từ chối |

#### Hậu điều kiện
Sau Duyệt thành công: ca Closed với `ClosedByUserId` và `ApprovedByUserId` là người duyệt, yêu cầu Approved, EV-14 nằm trong `EventOutbox`, core có nhật ký trước, sau và ghi chú. Sau Từ chối thành công: yêu cầu Rejected, ca về Open và nhận giao dịch tiền mặt trở lại, không có EV-14. Sau khi bị chặn hoặc `ERR-STATE`: không dữ liệu nào đổi.

#### Nghiệm thu
AC-M10-019, AC-M10-020, AC-M10-021, AC-M10-022, AC-M10-023, AC-M10-024, AC-M10-069, AC-M10-114.

#### Nguồn
Hợp đồng luồng XF-12 bước 3, SM-05 (Chờ duyệt đóng sang Đã đóng hoặc Đang mở), TX-14, CF-05, GAP-28, mục 12 (duyệt chênh lệch ca là hành động nhạy cảm, lý do bắt buộc, nhật ký trước và sau). Nguồn cũ không nói cách người thứ hai duyệt; màn hình, trạng thái yêu cầu và thông điệp là thiết kế mới của người viết.

