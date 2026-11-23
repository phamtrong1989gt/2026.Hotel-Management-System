---
part_of: MOD-10
file: 04_F04_dong-ca-cuong-buc.md
kind: function
function: M10-F04
read_first: 00_index.md
also_read: [01_quy-tac-chung.md, 05_du-lieu.md, 07_nghiem-thu_F04.md]
---
### M10-F04 Đóng ca cưỡng bức

#### Mục đích
Cho quản lý đóng ca của người khác đã quên đóng, để ca không còn chặn Đóng ngày. Quản lý bắt buộc đếm tiền mặt và nhập lý do; việc đóng là hành động nhạy cảm.

#### Tác nhân và tiền điều kiện
Quản lý. Phạm vi `per_hotel`: khách sạn đã chọn, chọn rồi không đổi (D13). Tiền điều kiện: đã đăng nhập qua core; khách sạn có ít nhất một ca Open của người dùng khác. Vai trò nào được dùng mã hành động `M10-F04-FORCE_CLOSE` do core cấu hình sau (D12).

#### Hành động và nút

| Mã hành động | Nút hoặc điều khiển | Mô tả | Điều kiện hiển thị hoặc khoá |
|---|---|---|---|
| M10-F04-VIEW | Bảng Ca chưa đóng; dòng cảnh báo ca mở quá 24 giờ; nút Làm mới | Xem ca chưa đóng của khách sạn đang chọn; cột: Mã ca, Người dùng, Giờ mở, Thời gian đã mở, Tiền đầu ca, Trạng thái (Đang mở, Chờ duyệt đóng); không có cột tiền kỳ vọng (BR-M10-065) | Luôn hiện, chỉ đọc |
| M10-F04-FORCE_CLOSE | Nút Đóng cưỡng bức trên dòng; hộp thoại gồm ô Tiền mặt đếm thực tế, nút Xem chênh lệch, nút Đếm lại, ô Lý do đóng cưỡng bức, nút Xác nhận đóng cưỡng bức | Đóng ca quên đóng của người khác | Nút khoá trên dòng của chính người dùng và trên dòng ca Chờ duyệt đóng; nút Xem chênh lệch khoá khi số đếm chưa hợp lệ hoặc khi ca còn khoản Chi chờ xác nhận (BR-M10-075); nút Xác nhận đóng cưỡng bức chỉ mở sau khi đã Xem chênh lệch và khoá khi lý do trống hoặc đang xử lý |
| - | Nút Hủy | Đóng hộp thoại, không đổi gì | Luôn hiện trong hộp thoại |

#### Trường dữ liệu

| Trường | Kiểu | Bắt buộc | Giới hạn | Mặc định | Quy tắc |
|---|---|---|---|---|---|
| `ShiftId` | int | có | ca Open của người dùng khác ở khách sạn đang chọn | dòng đã chọn | BR-M10-001, BR-M10-039 |
| `UserId` | int, mã người dùng của core | có, chỉ hiển thị | chủ ca bị đóng | theo ca | BR-M10-039 |
| `Status` | tinyint | có, chỉ hiển thị | 0 Open hoặc 2 PendingClose; chỉ ca 0 đóng được | theo ca | BR-M10-003, BR-M10-039 |
| `OpenedAt` | datetime2 | có, chỉ hiển thị | giờ Việt Nam UTC+7 | theo ca | BR-M10-006 |
| `OpenDuration` | giờ và phút, tính ra, không lưu | không, chỉ hiển thị | từ `OpenedAt` đến giờ hiện tại | - | BR-M10-064 |
| `OpeningCash` | decimal(15,2) | có, chỉ hiển thị | lấy từ `Shift` | theo ca | BR-M10-010 |
| `CountedCash` | decimal(15,2) | có | số nguyên từ 0, tối đa 13 chữ số | trống | BR-M10-007, BR-M10-040 |
| `TotalCashIn`, `TotalCashOut`, `TotalDrop`, `TotalPayout`, `ExpectedCash` | decimal(15,2), tính ra | có, chỉ hiển thị sau Xem chênh lệch | theo BR-M10-009 và BR-M10-010 | tính khi bấm Xem chênh lệch | BR-M10-042, BR-M10-065 |
| `ExpectedCashSeen` | decimal(15,2) | có | bằng `ExpectedCash` máy chủ đã trả cho hộp thoại | `ExpectedCash` của lần Xem chênh lệch | BR-M10-042 |
| `Difference` | decimal(15,2), có dấu | có, tự tính | bằng `CountedCash` trừ `ExpectedCash`; chỉ hiển thị | tính khi bấm Xem chênh lệch | BR-M10-011, BR-M10-042 |
| `ForceReason` | nvarchar(500) | có | từ 1 đến 500 ký tự; lưu ở cột `Shift.ForceReason` | trống | BR-M10-040 |
| `RequestId` | chuỗi định danh | có | duy nhất theo (`HotelId`, `RequestId`) | giao diện sinh khi mở hộp thoại, giữ nguyên khi bấm lại hoặc gửi lại | BR-M10-014 |
| `Shift.CloseKind` | tinyint | có khi đóng | 1 Forced | 1 | BR-M10-043 |
| `Shift.ClosedByUserId` | int, mã người dùng của core | có khi đóng | quản lý thực hiện, khác chủ ca | người đang đăng nhập | BR-M10-039, BR-M10-043 |
| `Shift.DifferenceReason` | nvarchar(500) | có khi `Difference` khác 0 | bằng `ForceReason` | `ForceReason` | BR-M10-040 |
| `Shift.FirstCountedCash` | decimal(15,2) | không | lệnh Xem chênh lệch của quản lý không ghi cột này và không tăng `RecountCount`; lệnh Đóng cưỡng bức ghi bằng `CountedCash` của chính lệnh khi còn trống (chủ ca chưa từng Xem chênh lệch) | theo BR-M10-073 | BR-M10-042, BR-M10-073, BR-M10-101 |

#### Quy tắc áp dụng
Quy tắc chung: BR-M10-001, BR-M10-002, BR-M10-003, BR-M10-004, BR-M10-005, BR-M10-006, BR-M10-007, BR-M10-008, BR-M10-009, BR-M10-010, BR-M10-011, BR-M10-012, BR-M10-013, BR-M10-014, BR-M10-015, BR-M10-016, BR-M10-017, BR-M10-018, BR-M10-064, BR-M10-065, BR-M10-072, BR-M10-091, BR-M10-103.

| Mã | Từ khoá | Quy tắc | Nguồn |
|---|---|---|---|
| BR-M10-039 | PHẢI | Đóng cưỡng bức chỉ cho ca Open (`Status` 0) của người dùng khác cùng khách sạn (`UserId` khác người thực hiện). Ca của chính người thực hiện bị chặn "Không đóng cưỡng bức ca của chính bạn, hãy dùng chức năng Đóng ca." Ca PendingClose bị chặn "Ca đang chờ duyệt đóng, hãy duyệt hoặc từ chối yêu cầu trước." vì SM-05 chỉ cho ca Chờ duyệt đóng đi tới Đã đóng bằng duyệt. Mục đích duy nhất: ca quên đóng. Quy trình khi ca của người khác ở PendingClose mà chưa có người duyệt (ca đêm vượt ngưỡng khi quản lý vắng): người thứ hai khác chủ ca bấm Duyệt hoặc Từ chối ở M10-F03; hoặc chủ ca bấm Rút yêu cầu đóng ca ở M10-F02 để ca về Open, rồi quản lý đóng cưỡng bức ca Open. Khi core bật phân quyền, vai trò đóng ngày NÊN được cấp `M10-F03-APPROVE` để duyệt ngay thay vì chờ rút yêu cầu. | XF-12 bước 4; SM-05; GAP-28; M2-17 |
| BR-M10-040 | PHẢI | `CountedCash` và `ForceReason` đều bắt buộc: quản lý PHẢI đếm tiền mặt và nhập số đếm; `ForceReason` từ 1 đến 500 ký tự, thiếu thì khoá nút và hiện "Vui lòng nhập lý do đóng cưỡng bức." `Difference` tính theo BR-M10-011; `Shift.DifferenceReason` lấy bằng `ForceReason` khi `Difference` khác 0. Mọi ca Closed đều có `CountedCash`. Số đếm của quản lý đi qua lệnh Xem chênh lệch của quản lý (BR-M10-101), lệnh này chỉ tính và hiện số, KHÔNG ghi vào `Shift`; `FirstCountedCash` và `FirstCountedAt` chỉ được ghi bằng số đếm và giờ của lệnh Đóng cưỡng bức khi chủ ca chưa từng Xem chênh lệch (BR-M10-073). Đếm mù của đóng cưỡng bức chỉ bảo vệ trong hộp thoại: quản lý vẫn thấy `ExpectedCash` của ca chưa đóng ở Danh sách ca (luồng phẳng, D12; BR-M10-065) [CẦN XÁC NHẬN: OQ-M10-036]. OQ-M10-013 đã đóng. | XF-12 bước 4 ("ca đóng với ghi chú"); mục 12 hợp đồng; điều phối viên chốt 2026-11-14 |
| BR-M10-041 | PHẢI | Đóng cưỡng bức KHÔNG áp ngưỡng CF-05 và không cần người duyệt thêm: người thực hiện đóng cưỡng bức là người thứ hai khác chủ ca. `ApprovedByUserId` để trống. Nhật ký của core ghi đầy đủ giá trị trước, giá trị sau và lý do (BR-M10-016). | XF-12 bước 4; CF-05; GAP-28; mục 12 hợp đồng |
| BR-M10-042 | PHẢI | Đóng cưỡng bức theo hai bước như BR-M10-028: quản lý nhập `CountedCash`, bấm Xem chênh lệch rồi mới thấy `TotalCashIn`, `TotalCashOut`, `TotalDrop`, `TotalPayout`, `ExpectedCash`, `Difference` (BR-M10-065); lệnh mang `ExpectedCashSeen`; trong TX-14 hệ thống tính lại `ExpectedCash`, khác `ExpectedCashSeen` thì `ERR-STATE` và không ghi gì. Lệnh Xem chênh lệch của quản lý kiểm không còn khoản Chi Chờ xác nhận (BR-M10-075) cùng điều kiện của BR-M10-101, chỉ tính, hiện số và ghi nhật ký của core, KHÔNG ghi `FirstCountedCash`, `FirstCountedAt`, `LastViewedCountedCash` hay `RecountCount` vào ca và KHÔNG áp CF-20 (BR-M10-073, BR-M10-074; hợp đồng 0.4.43, D91); lệnh Đóng cưỡng bức không so `LastViewedCountedCash` (BR-M10-102). | XF-12 bước 4; TX-14; BR-M10-028; CF-20 |
| BR-M10-043 | PHẢI | Đóng cưỡng bức thực hiện theo LF-M10-02 với `CloseKind` 1, `ClosedByUserId` là quản lý, `ForceReason`. EV-14 mang `CloseKind` 1 và `ClosedByUserId` là quản lý, cùng người với người thực hiện ghi ở phong bì sự kiện (BR-M10-063). Sau khi đóng, ca không còn vướng GATE-05; chủ ca cũ được mở ca mới (BR-M10-004). | XF-12 bước 4 và 5; XF-13 bước 4; INV-18 |

#### Luồng
Áp dụng LF-M10-01 ở bước 4 của luồng đóng cưỡng bức và LF-M10-02 ở bước 8 của luồng đóng cưỡng bức. Luồng đóng cưỡng bức:

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Người dùng | Mở chức năng Đóng ca cưỡng bức (từ menu, hoặc từ vướng `CA_CON_MO` trên màn Đóng ngày) với khách sạn đã chọn | Hiện bảng Ca chưa đóng, không có cột tiền kỳ vọng |
| 2 | Người dùng | Chọn một dòng, bấm Đóng cưỡng bức | Hộp thoại hiện chủ ca, giờ mở, tiền đầu ca; dòng của chính người dùng hoặc ca Chờ duyệt đóng thì nút khoá và hiện lý do (BR-M10-039) |
| 3 | Người dùng | Đếm tiền mặt và nhập `CountedCash` | Thiếu hoặc sai: khoá nút Xem chênh lệch (BR-M10-040) |
| 4 | Người dùng | Bấm Xem chênh lệch | Máy chủ kiểm điều kiện của BR-M10-101 và không còn khoản Chi Chờ xác nhận (BR-M10-075), KHÔNG ghi gì vào `Shift`, rồi tính theo LF-M10-01; hộp thoại hiện các số kỳ vọng và `Difference`, ô số đếm khoá; core ghi nhật ký lần xem (BR-M10-042, BR-M10-065); còn khoản chờ: chặn, nêu số khoản |
| 5 | Người dùng | Bấm Đếm lại (nếu muốn đổi số đếm) | Các số ẩn lại, ô số đếm mở khoá; quay về bước 3 |
| 6 | Người dùng | Nhập `ForceReason`, bấm Xác nhận đóng cưỡng bức | Thiếu lý do: khoá nút (BR-M10-040); giao diện sinh `RequestId`, gửi lệnh mang `ExpectedCashSeen` (BR-M10-014) |
| 7 | Hệ thống | Mở TX-14, lấy khoá độc quyền dòng `Shift`; kiểm `Status` 0 và chủ ca khác người thực hiện | Ca đã đóng hoặc đã PendingClose: `ERR-STATE`; ca của chính người thực hiện: chặn (BR-M10-039) |
| 8 | Hệ thống | Chạy LF-M10-02 với `CloseKind` 1 | Ca Closed; EV-14 trong `EventOutbox` (BR-M10-043) |
| 9 | Hệ thống | Commit; core ghi nhật ký trước, sau và lý do | Màn hình hiện "Đã đóng cưỡng bức ca của [người dùng]." và gợi ý quay lại Đóng ngày để kiểm tra lại |

#### Hậu điều kiện
Sau đóng cưỡng bức thành công: ca Closed với `CloseKind` 1, `ClosedByUserId` là quản lý, `ForceReason`, `CountedCash` và `Difference`, `FirstCountedCash` và `FirstCountedAt` ghi bằng số đếm và giờ của lệnh đóng nếu còn trống (chủ ca chưa từng Xem chênh lệch), `RecountCount` không đổi; EV-14 nằm trong `EventOutbox`; core có nhật ký trước, sau và lý do. Sau khi bị chặn hoặc `ERR-STATE`: không dữ liệu nào đổi.

#### Nghiệm thu
AC-M10-025, AC-M10-026, AC-M10-027, AC-M10-028, AC-M10-029, AC-M10-030, AC-M10-064, AC-M10-065, AC-M10-069, AC-M10-070, AC-M10-081, AC-M10-087, AC-M10-121, AC-M10-123.

#### Nguồn
Hợp đồng luồng XF-12 bước 4 và 5, XF-13 bước 4, SM-05, TX-14, GAP-28 (quản lý đóng cưỡng bức ca quên đóng, hành động nhạy cảm), mục 12. Nguồn cũ không có đóng cưỡng bức; màn hình, thông điệp và việc không áp ngưỡng là thiết kế mới của người viết, bắt buộc đếm tiền do điều phối viên chốt ngày 2026-11-14. Bản 0.4.0: quy trình ca Chờ duyệt đóng của người khác (phát hiện review M2-17), số đếm của quản lý không tính vào số lần đếm lại và không bị CF-20 chặn (hợp đồng CF-20, XF-12 bước 4). Bản 0.8 (hợp đồng 0.4.43, D91): Xem chênh lệch của quản lý không ghi vào ca (BR-M10-101).

