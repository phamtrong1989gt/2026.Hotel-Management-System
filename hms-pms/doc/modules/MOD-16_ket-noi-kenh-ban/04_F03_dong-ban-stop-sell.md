---
part_of: MOD-16
file: 04_F03_dong-ban-stop-sell.md
kind: function
function: M16-F03
read_first: 00_index.md
also_read: [01_quy-tac-chung.md, 05_du-lieu.md, 07_nghiem-thu_F03.md]
---
### M16-F03 Đóng bán (Stop Sell)

#### Mục đích
Cho quản lý khách sạn đóng bán (Stop Sell) một hoặc mọi loại phòng đã ánh xạ trên kênh trong một khoảng ngày, và mở bán lại, mà không đổi số phòng trống hay việc đặt phòng trực tiếp trong SRS. Chức năng chỉ đẩy được lên kênh khi bộ chuyển đổi khai khả năng đẩy đóng bán và hạn chế là Có (BR-M16-148); với Hotel Link hiện khai Không.

#### Tác nhân và tiền điều kiện
Quản lý khách sạn (Lễ tân chỉ xem). Phạm vi `per_hotel`: khách sạn đã chọn, chọn rồi không đổi. Tiền điều kiện: CF-33 bật; loại phòng được chọn có ánh xạ hoạt động (BR-M16-044). Chức năng chỉ ghi `ChannelStopSell` và dòng thay đổi đi của MOD-16.

#### Hành động và nút

| Mã hành động | Nút hoặc điều khiển | Mô tả | Điều kiện hiển thị hoặc khoá |
|---|---|---|---|
| M16-F03-VIEW | Màn Đóng bán; bộ lọc Loại phòng, Trạng thái, Từ ngày, Đến ngày; phân trang | Xem danh sách quy tắc đóng bán và số ngày đang đóng của từng loại phòng (BR-M16-055), kèm khung hướng dẫn số phòng trống tuyệt đối (BR-M16-150) | Hiện khi CF-33 bật |
| M16-F03-ADD | Nút Thêm quy tắc đóng bán | Mở hộp thoại chọn loại phòng, khoảng ngày và lý do rồi lưu quy tắc (BR-M16-048, BR-M16-051) | Khoá khi chưa có ánh xạ loại phòng nào hoặc khi khả năng đẩy đóng bán và hạn chế là Không (BR-M16-148) |
| M16-F03-EDIT | Nút Sửa trên dòng | Đổi từ ngày, đến ngày, lý do của quy tắc đang hiệu lực (BR-M16-052) | Hiện khi quy tắc `IsActive` true và chưa hết hạn; khoá khi khả năng đẩy đóng bán và hạn chế là Không (BR-M16-148) |
| M16-F03-REOPEN | Nút Mở bán lại trên dòng | Chấm dứt quy tắc, kênh được mở bán lại ở lượt đẩy kế (BR-M16-053) | Hiện khi quy tắc `IsActive` true; khoá khi khả năng đẩy đóng bán và hạn chế là Không (BR-M16-148) |
| - | Nút Đóng hoặc Huỷ trong hộp thoại | Đóng hộp thoại, không ghi gì | Luôn hiện |

#### Trường dữ liệu

Cột của `ChannelStopSell` và bộ lọc của màn hình.

| Trường | Kiểu | Bắt buộc | Giới hạn | Mặc định | Quy tắc |
|---|---|---|---|---|---|
| Loại phòng (`RoomTypeId`) | int | không | một loại phòng có ánh xạ hoạt động, hoặc trống nghĩa là mọi loại phòng đã ánh xạ | trống | BR-M16-048 |
| Từ ngày (`StartDate`) | date | có | không nhỏ hơn ngày hệ thống | ngày hệ thống | BR-M16-048 |
| Đến ngày (`EndDate`) | date | có | không nhỏ hơn từ ngày; không quá ngày hệ thống cộng 719 ngày; gồm cả hai ngày | trống | BR-M16-048 |
| Lý do (`Reason`) | nvarchar | có | 1 đến 200 ký tự | trống | BR-M16-048; BR-M16-024 |
| Hoạt động (`IsActive`) | bit | có | chỉ đổi bằng Thêm hoặc Mở bán lại | true | BR-M16-053 |
| Thời điểm và người mở bán lại (`ClosedAt`, `ClosedBy`) | datetime; int | không | chỉ đọc | trống | BR-M16-053 |
| Trạng thái quy tắc | tính ra | không | Sắp hiệu lực; Đang hiệu lực; Đã hết hạn; Đã mở bán lại | tính ra | BR-M16-054 |
| Bộ lọc Trạng thái | danh sách chọn | không | Đang hiệu lực và Sắp hiệu lực; Tất cả; Đã hết hạn; Đã mở bán lại | Đang hiệu lực và Sắp hiệu lực | BR-M16-055 |

#### Quy tắc áp dụng
Quy tắc chung: BR-M16-001, BR-M16-002, BR-M16-003, BR-M16-004, BR-M16-005, BR-M16-006, BR-M16-007, BR-M16-008, BR-M16-009, BR-M16-010, BR-M16-011, BR-M16-012, BR-M16-013, BR-M16-014, BR-M16-015, BR-M16-016, BR-M16-017, BR-M16-018, BR-M16-019, BR-M16-020, BR-M16-021, BR-M16-022, BR-M16-023, BR-M16-024, BR-M16-137, BR-M16-138, BR-M16-139, BR-M16-140, BR-M16-141, BR-M16-142, BR-M16-143, BR-M16-144, BR-M16-145.

| Mã | Từ khoá | Quy tắc | Nguồn |
|---|---|---|---|
| BR-M16-048 | PHẢI | Một quy tắc đóng bán gồm loại phòng đã ánh xạ (hoặc trống nghĩa là mọi loại phòng đã ánh xạ), từ ngày, đến ngày (gồm cả hai ngày) và lý do 1 đến 200 ký tự bắt buộc. Từ ngày không nhỏ hơn ngày hệ thống (VW-01); đến ngày không nhỏ hơn từ ngày và không quá ngày hệ thống cộng 719 ngày; loại phòng chọn phải có ánh xạ hoạt động. Vi phạm thì chặn và nêu điều kiện sai. | D51 điểm 3; DC-20 |
| BR-M16-049 | PHẢI | Đóng bán chỉ có tác dụng trên kênh: KHÔNG chặn đặt phòng trực tiếp trong SRS, không đăng ký vào GATE-01 và không đổi số phòng trống mà SRS tính (VW-02). Muốn chặn đặt phòng thật thì dùng khoá phòng của cấu hình khách sạn; hộp thoại nhắc điều này. | EP-05; VW-02 |
| BR-M16-050 | PHẢI | Một ô (loại phòng, ngày) ở trạng thái Stop Sell khi có ít nhất một quy tắc `IsActive` true bao ngày đó (hợp của các quy tắc, quy tắc chồng nhau không xung đột), hoặc khi thiếu giá và `CloseWhenNoPrice` bật (BR-M16-066). Quy tắc áp cho mọi loại phòng chỉ tác động tới các loại phòng có ánh xạ hoạt động tại lúc đẩy, kể cả loại phòng ánh xạ sau khi quy tắc được tạo. | DC-20; CF-38 |
| BR-M16-051 | PHẢI | `M16-F03-ADD` lưu quy tắc `IsActive` true và ghi trong cùng giao dịch một dòng thay đổi loại Phòng trống và Stop Sell, nguồn `MANUAL`, cho mỗi loại phòng bị ảnh hưởng với khoảng ngày của quy tắc, để job đẩy ở lượt kế (quy tắc cho mọi loại phòng ghi một dòng cho mỗi loại phòng đã ánh xạ). Cảnh báo mềm, không chặn, khi trùng hoàn toàn một quy tắc đang hiệu lực. Lý do bắt buộc là hành động nhạy cảm (mục 12). | XF-34 bước 1; mục 12 hợp đồng |
| BR-M16-052 | PHẢI | `M16-F03-EDIT` chỉ cho quy tắc `IsActive` true và chưa hết hạn: đổi đến ngày, lý do và từ ngày (không nhỏ hơn ngày hệ thống); KHÔNG đổi loại phòng (muốn đổi thì Mở bán lại rồi thêm quy tắc mới). Ghi dòng thay đổi cho hợp của khoảng ngày cũ và mới trong cùng giao dịch. So sánh-rồi-ghi theo `UpdatedDate`. | BR-M16-006 |
| BR-M16-053 | PHẢI | `M16-F03-REOPEN` đặt `IsActive` false, ghi `ClosedAt` và `ClosedBy`, lý do bắt buộc 1 đến 200 ký tự, và ghi dòng thay đổi cho phần khoảng ngày còn hiệu lực của quy tắc (từ ngày hệ thống trở đi) để kênh mở bán lại ở lượt đẩy kế. Không có nút xoá quy tắc. | mục 12 hợp đồng |
| BR-M16-054 | PHẢI | Quy tắc có đến ngày nhỏ hơn ngày hệ thống hiện trạng thái Đã hết hạn, không còn tác dụng và không cần Mở bán lại; ngày đã qua của quy tắc không được đẩy (BR-M16-015). Quy tắc đã hết hạn hoặc đã mở bán lại giữ cho tới khi tác vụ dọn dẹp xoá theo hạn lưu (CF-37). | CF-37; BR-M16-117 |
| BR-M16-055 | PHẢI | Danh sách quy tắc lọc mặc định Đang hiệu lực và Sắp hiệu lực, lọc được theo loại phòng, trạng thái và khoảng ngày, sắp xếp mặc định theo từ ngày tăng dần. Cột: loại phòng (hoặc "Tất cả"), từ ngày, đến ngày, lý do, trạng thái, người tạo, thời điểm tạo, người mở bán lại. Phía trên danh sách hiện số ngày đang đóng bán trong cửa sổ của từng loại phòng đã ánh xạ. Phân trang theo BR-M16-023. | DC-14 |
| BR-M16-148 | PHẢI | Khi khả năng đẩy đóng bán và hạn chế là Không: `M16-F03-ADD`, `M16-F03-EDIT` và `M16-F03-REOPEN` khoá kèm lý do "Nhà cung cấp chưa khai khả năng đẩy đóng bán và hạn chế, nên quy tắc đóng bán chưa đẩy lên kênh được"; `M16-F03-VIEW` vẫn xem được các quy tắc đã lưu kèm cảnh báo cùng nội dung; quy tắc đã lưu giữ nguyên và không được đẩy. Đầu màn hiện khung hướng dẫn về số phòng trống tuyệt đối (BR-M16-150) và nêu hai cách hạ số đẩy trong SRS thay cho đóng bán: số phòng giữ lại ở M16-F02 (`ReserveRooms`, BR-M16-132) và khoá phòng ở MOD-02. Số phòng trống bằng 0 chưa được dùng để thay Stop Sell [CẦN XÁC NHẬN: OQ-M16-055]. Khi khả năng là Có thì ba hành động hoạt động như BR-M16-048, BR-M16-051, BR-M16-052 và BR-M16-053 mô tả. | D82; DC-21; BR-M16-049 |

#### Luồng
Áp dụng LF-M16-08 cho danh sách. Bước khác biệt khi thêm một quy tắc đóng bán:

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Quản lý khách sạn | Bấm Thêm quy tắc đóng bán, chọn loại phòng (hoặc mọi loại phòng), từ ngày, đến ngày, nhập lý do | Nút Lưu khoá khi chưa hợp lệ (BR-M16-048) |
| 2 | Hệ thống | Giao diện sinh `RequestId`; máy chủ kiểm ánh xạ, ngày, lý do rồi lưu quy tắc và ghi dòng thay đổi trong một giao dịch | Loại phòng chưa ánh xạ hoặc ngày sai: chặn, không ghi (BR-M16-048, BR-M16-051) |
| 3 | Hệ thống | Job đẩy ở lượt kế tính lại ô trong khoảng ngày và đẩy Stop Sell lên kênh | Lỗi đẩy theo BR-M16-011 và BR-M16-012 |

#### Hậu điều kiện
Quy tắc đã lưu với `IsActive` đúng; có dòng thay đổi đi cho khoảng ngày bị ảnh hưởng; sau lượt đẩy kế tiếp kênh ở trạng thái Stop Sell (hoặc mở bán lại) cho các ô đó. Không có dữ liệu của module khác thay đổi, số phòng trống trong SRS không đổi.

#### Nghiệm thu
AC-M16-001, AC-M16-006, AC-M16-007, AC-M16-042, AC-M16-043, AC-M16-044, AC-M16-045, AC-M16-046, AC-M16-047, AC-M16-048, AC-M16-049, AC-M16-142, AC-M16-153, AC-M16-155.

#### Nguồn
`HOTELLINK_tai-lieu-cong-khai.md` (hạn chế bán gồm Stop Sell đẩy từ PMS lên Hotel Link); D51 điểm 3 (bản đầu đẩy Stop Sell); hợp đồng bản 0.4.15: XF-34, DC-20, CF-37. D82 (đóng bán chỉ đẩy được khi khả năng Có; số phòng trống tuyệt đối đè lên đóng bán trực tiếp ở kênh) và hợp đồng bản 0.4.36: DC-21, EP-21. Nguồn cũ không có màn hình này: toàn bộ là thiết kế mới của người viết.

