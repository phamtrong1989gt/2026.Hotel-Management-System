---
part_of: MOD-16
file: 04_F02_anh-xa-loai-phong-goi-gia-va-nguon-dat.md
kind: function
function: M16-F02
read_first: 00_index.md
also_read: [01_quy-tac-chung.md, 05_du-lieu.md, 07_nghiem-thu_F02.md]
---
### M16-F02 Ánh xạ loại phòng, gói giá và nguồn đặt phòng

#### Mục đích
Cho quản trị viên lấy danh sách mã loại phòng và mã gói giá từ Hotel Link qua API, chọn ánh xạ mỗi loại phòng của SRS với một cặp mã của kênh kèm số phòng giữ lại không bán qua kênh, và tuỳ chọn ánh xạ nguồn của đơn kênh với nguồn đặt phòng và đối tác của SRS. Không có ánh xạ thì loại phòng không đẩy lên kênh và đơn kênh mang cặp mã đó không áp được vào đặt phòng.

#### Tác nhân và tiền điều kiện
Quản trị viên. Phạm vi `per_hotel`: khách sạn đã chọn, chọn rồi không đổi. Tiền điều kiện: CF-33 bật; đã nhập khoá xác thực và kiểm tra kết nối hợp lệ cho các hành động lấy danh sách mã (BR-M16-029, BR-M16-038). Quản lý khách sạn chỉ xem.

#### Hành động và nút

| Mã hành động | Nút hoặc điều khiển | Mô tả | Điều kiện hiển thị hoặc khoá |
|---|---|---|---|
| M16-F02-VIEW | Màn Ánh xạ, hai thẻ Loại phòng và Nguồn đặt phòng; bộ lọc; phân trang | Xem loại phòng của SRS kèm cặp mã đã ánh xạ và trạng thái, danh sách loại phòng chưa ánh xạ, các ánh xạ nguồn, danh sách nguồn chưa ánh xạ tính từ hộp thư đến và số đơn chờ vì thiếu ánh xạ loại phòng (BR-M16-044, BR-M16-047, BR-M16-147, BR-M16-157) | Hiện khi CF-33 bật |
| M16-F02-FETCH_CATALOG | Nút Lấy danh sách mã từ Hotel Link | Gọi bộ chuyển đổi lấy mã loại phòng và mã gói giá, lưu vào `ChannelCatalog`; mã gói giá chỉ lấy khi khả năng lấy danh sách gói giá Có (BR-M16-037, BR-M16-038, BR-M16-147) | Khoá khi `LastAuthResult` chưa hợp lệ; tối đa một lần mỗi 30 giây |
| M16-F02-ADD | Nút Ánh xạ trên dòng loại phòng chưa ánh xạ | Chọn mã loại phòng, mã gói giá của kênh (khi khả năng lấy danh sách gói giá Có) và số phòng giữ lại cho loại phòng đó (BR-M16-039, BR-M16-041, BR-M16-132) | Hiện khi loại phòng chưa có ánh xạ hoạt động và đã có danh sách mã |
| M16-F02-EDIT | Nút Đổi ánh xạ trên dòng | Đổi cặp mã của kênh hoặc số phòng giữ lại của loại phòng đã ánh xạ (BR-M16-041, BR-M16-132) | Hiện khi loại phòng đã có ánh xạ hoạt động |
| M16-F02-UNMAP | Nút Gỡ ánh xạ trên dòng | Ngừng đẩy loại phòng đó lên kênh, kèm lý do (BR-M16-042) | Hiện khi loại phòng đã có ánh xạ hoạt động |
| M16-F02-SOURCE_ADD | Nút Thêm ánh xạ nguồn | Thêm một dòng nối mã nguồn của kênh với nguồn đặt phòng và đối tác (BR-M16-045) | Luôn hiện khi CF-33 bật |
| M16-F02-SOURCE_EDIT | Nút Sửa trên dòng nguồn | Đổi nguồn đặt phòng, đối tác hoặc tên nguồn của kênh (BR-M16-045) | Hiện khi dòng nguồn đang hoạt động |
| M16-F02-SOURCE_REMOVE | Nút Gỡ trên dòng nguồn | Đặt dòng nguồn không hoạt động, không xoá (BR-M16-047) | Hiện khi dòng nguồn đang hoạt động |
| - | Nút Đóng hoặc Huỷ trong hộp thoại | Đóng hộp thoại, không ghi gì | Luôn hiện |

#### Trường dữ liệu

Cột của `ChannelRoomMap`, `ChannelSourceMap`, `ChannelCatalog` và điều khiển của màn hình.

| Trường | Kiểu | Bắt buộc | Giới hạn | Mặc định | Quy tắc |
|---|---|---|---|---|---|
| Loại phòng của SRS (`RoomTypeId`) | int | có | chỉ đọc; chọn từ VW-07, đang Sử dụng, có phòng cho thuê | trống | BR-M16-044 |
| Số phòng cho thuê | int | không | chỉ đọc, tính ra từ VW-07 | tính ra | BR-M16-044 |
| Mã loại phòng của kênh (`ChannelRoomTypeCode`) và tên (`ChannelRoomTypeName`) | nvarchar | có | chọn từ `ChannelCatalog` loại 0 còn `IsPresent`; mã tối đa 50, tên tối đa 200 | trống | BR-M16-037; BR-M16-039 |
| Mã gói giá của kênh (`ChannelRatePlanCode`) và tên (`ChannelRatePlanName`) | nvarchar | có khi khả năng lấy danh sách gói giá Có | chọn từ `ChannelCatalog` loại 1 còn `IsPresent`; để trống khi khả năng đó Không; mã tối đa 50, tên tối đa 200 | trống | BR-M16-037; BR-M16-040; BR-M16-147 |
| Số phòng giữ lại không bán qua kênh (`ReserveRooms`) | int | có | số nguyên từ 0 tới số phòng đang sử dụng của loại phòng ở khu vực cho thuê (VW-07) lúc lưu | 0 | BR-M16-132 |
| Hoạt động (`IsActive`) | bit | có | chỉ đổi bằng ánh xạ hoặc gỡ ánh xạ | true khi ánh xạ | BR-M16-047 |
| Trạng thái ánh xạ | tính ra | không | Chưa ánh xạ; Đã ánh xạ; Mã không còn ở kênh; Loại phòng ngừng sử dụng | tính ra | BR-M16-043; BR-M16-044 |
| Thời điểm lấy danh sách mã (`FetchedAt`) | datetime | không | chỉ đọc | trống | BR-M16-037 |
| Lý do gỡ ánh xạ | nvarchar | có | 1 đến 200 ký tự | trống | BR-M16-042; BR-M16-024 |
| Mã nguồn của kênh (`ChannelSourceCode`) và tên (`ChannelSourceName`) | nvarchar | có | mã bắt buộc 1 đến 50 ký tự, tên tuỳ chọn tối đa 100 | trống | BR-M16-045 |
| Nguồn đặt phòng của dòng nguồn (`BookingStatusId`) | int | có | tham chiếu VW-10, đang Sử dụng | trống | BR-M16-045 |
| Đối tác của dòng nguồn (`PartnerId`) | int | có | tham chiếu VW-09 kèm `HotelId` của khách sạn, đang Sử dụng, cùng khách sạn (INV-37) | trống | BR-M16-045 |
| Bộ lọc Trạng thái ánh xạ | danh sách chọn | không | Tất cả; Chưa ánh xạ; Đã ánh xạ; Có cảnh báo; Đã gỡ | Tất cả | BR-M16-047 |
| Nguồn chưa ánh xạ (mã, tên, số đơn, ngày nhận gần nhất) | tính ra | không | chỉ đọc; tính từ hộp thư đến, mỗi cặp (`ChannelSourceCode`, `ChannelSourceName`) khác trống chưa có dòng nguồn hoạt động | tính ra | BR-M16-147 |
| Số đơn chờ vì thiếu ánh xạ loại phòng | tính ra | không | chỉ đọc; số thông điệp NeedAction mã `CHUA_ANH_XA_LOAI_PHONG`, kèm lối tới bộ lọc mã lý do ở danh sách Cần xử lý | tính ra | BR-M16-157; BR-M16-046 |

#### Quy tắc áp dụng
Quy tắc chung: BR-M16-001, BR-M16-002, BR-M16-003, BR-M16-004, BR-M16-005, BR-M16-006, BR-M16-007, BR-M16-008, BR-M16-009, BR-M16-010, BR-M16-011, BR-M16-012, BR-M16-013, BR-M16-014, BR-M16-015, BR-M16-016, BR-M16-017, BR-M16-018, BR-M16-019, BR-M16-020, BR-M16-021, BR-M16-022, BR-M16-023, BR-M16-024, BR-M16-137, BR-M16-138, BR-M16-139, BR-M16-140, BR-M16-141, BR-M16-142, BR-M16-143, BR-M16-144, BR-M16-145.

| Mã | Từ khoá | Quy tắc | Nguồn |
|---|---|---|---|
| BR-M16-037 | PHẢI | Mã loại phòng và mã gói giá của kênh chỉ lấy qua bộ chuyển đổi bằng `M16-F02-FETCH_CATALOG` (mã loại phòng khi khả năng lấy danh sách loại phòng Có, mã gói giá khi khả năng lấy danh sách gói giá Có, BR-M16-147) và lưu ở `ChannelCatalog` (loại 0 là mã loại phòng, loại 1 là mã gói giá) kèm `FetchedAt`. Mã có trong lần lấy mới nhất có `IsPresent` true; mã không còn thì `IsPresent` false và giữ dòng. KHÔNG có ô nhập tay mã của kênh ở bất kỳ màn hình nào. Hotel Link chỉ trả danh sách loại phòng và không trả gói giá (OQ-M16-031 đã trả lời, BR-M16-147); với nhà cung cấp trả hai danh sách, cặp sai bị kênh từ chối ở lần đẩy đầu (lỗi `VINH_VIEN`). | D51 điểm 1; HOTELLINK (lấy qua API danh sách mã loại phòng và mã gói giá) |
| BR-M16-038 | PHẢI | `M16-F02-FETCH_CATALOG` chỉ khi CF-33 bật, đã nhập khoá và `LastAuthResult` hợp lệ; không cần chế độ Chạy thật. Tối đa một lần mỗi 30 giây cho mỗi khách sạn. Ghi một dòng nhật ký đồng bộ (số mã loại phòng, số mã gói giá); lỗi theo BR-M16-011. Kết quả hiện thời điểm lấy, số mã mới và số mã không còn. | BR-M16-011; BR-M16-029 |
| BR-M16-039 | PHẢI | Một ánh xạ loại phòng nối một loại phòng của SRS (VW-07) với một cặp (mã loại phòng của kênh, mã gói giá của kênh); mã gói giá được để trống khi khả năng lấy danh sách gói giá Không và khi đó tính một-một theo mã loại phòng của kênh (BR-M16-147). Quan hệ một-một trong các ánh xạ hoạt động: mỗi loại phòng tối đa một ánh xạ hoạt động và mỗi cặp mã của kênh tối đa một ánh xạ hoạt động của khách sạn; vi phạm thì chặn với thông điệp nêu loại phòng đang giữ cặp đó. Mọi mã được chọn phải còn `IsPresent` lúc lưu. | D51 điểm 2; INV-10 |
| BR-M16-040 | PHẢI | SRS chưa có gói giá (EP-05; VW-08 từ chối `RatePlanId` khác trống ở giai đoạn 1), nên mã gói giá của kênh trong một ánh xạ gắn với gói mặc định của loại phòng: giá đẩy lên là giá VW-08 trả với `RatePlanId` trống và nhóm nguồn khách tra giá (CF-38), đổi thành số đã gồm thuế phí theo `IsNET` (BR-M16-016). Bản đầu không có cột gói giá của SRS và chưa hỗ trợ hai gói giá của kênh cho cùng một loại phòng (EP-22). Giá theo số người lớn và trẻ em cùng phụ thu người thêm chưa đẩy [CẦN XÁC NHẬN: OQ-M16-020]. | D51 điểm 2; EP-05; EP-22 |
| BR-M16-041 | PHẢI | Lưu ánh xạ (`M16-F02-ADD`, `M16-F02-EDIT`) ghi trong một giao dịch: dòng `ChannelRoomMap`; khi cặp mã đổi (hoặc là ánh xạ mới) và `BaselineAt` đã có thì xoá các dòng `ChannelAriState` của loại phòng đó (cặp mã đổi nên giá trị đã đẩy không còn đúng) và ghi dòng thay đổi loại cả hai (phòng trống và giá) cho loại phòng đó, cả cửa sổ. Khi chưa có `BaselineAt` chỉ ghi ánh xạ. Đổi riêng `ReserveRooms` (cặp mã giữ nguyên) theo BR-M16-132. So sánh-rồi-ghi theo `UpdatedDate`. | XF-37 bước 3; BR-M16-006 |
| BR-M16-042 | PHẢI | `M16-F02-UNMAP` đặt `IsActive` false cho ánh xạ, lý do bắt buộc 1 đến 200 ký tự; job đẩy ngừng đẩy loại phòng đó. Hệ thống KHÔNG tự đóng bán trên kênh: Hotel Link giữ số phòng và giá đã đẩy lần cuối, nên hộp thoại xác nhận nêu "hãy đóng bán loại phòng này trên kênh trước khi gỡ" kèm lối tới M16-F03. Đơn kênh mang cặp mã vừa gỡ vào Cần xử lý với mã `CHUA_ANH_XA_LOAI_PHONG`. | D50; BR-M16-096 |
| BR-M16-043 | PHẢI | Ánh xạ có mã mà lần lấy mới nhất cho `IsPresent` false hiện trạng thái "Mã không còn ở kênh" và cảnh báo; job đẩy bỏ loại phòng đó (ghi nhật ký) và đơn kênh mang cặp mã đó vào Cần xử lý. Hệ thống không tự gỡ ánh xạ; quản trị viên đổi cặp mã (M16-F02-EDIT) hoặc gỡ. | BR-M16-044 |
| BR-M16-044 | PHẢI | Chỉ loại phòng đang Sử dụng và có ít nhất một phòng đang sử dụng ở khu vực cho thuê phòng (VW-07) mới ánh xạ được. Loại phòng chưa ánh xạ không đẩy lên kênh và đơn kênh mang mã tương ứng không áp được (`CHUA_ANH_XA_LOAI_PHONG`); màn hình liệt kê riêng các loại phòng chưa ánh xạ cùng số phòng cho thuê. Loại phòng đã ánh xạ mà sau đó Ngừng sử dụng hiện trạng thái "Loại phòng ngừng sử dụng"; job đẩy bỏ loại phòng đó. | VW-07; GAP-35 |
| BR-M16-045 | CÓ THỂ | Ánh xạ nguồn là tuỳ chọn: mỗi dòng nối một mã nguồn của kênh (nhập chuỗi 1 đến 50 ký tự hoặc chọn từ danh sách nguồn chưa ánh xạ của hộp thư đến, vì khả năng lấy danh sách nguồn là Không, BR-M16-147, HL-7) với một nguồn đặt phòng (VW-10) và một đối tác (VW-09 kèm `HotelId` của kết nối) đang Sử dụng và cùng khách sạn (INV-37, D75; máy chủ từ chối đối tác của khách sạn khác), duy nhất theo (`HotelId`, `ChannelSourceCode`) trong các dòng hoạt động. Đơn kênh có mã nguồn khớp dùng nguồn và đối tác của dòng đó; không khớp hoặc kênh không gửi mã nguồn thì dùng giá trị mặc định ở CF-38. (OQ-M16-011 đã trả lời) | XF-35 bước 4; CF-38; HL-7; INV-37 |
| BR-M16-046 | PHẢI | Sau khi lưu ánh xạ loại phòng hoặc ánh xạ nguồn, các đơn kênh đang NeedAction với mã `CHUA_ANH_XA_LOAI_PHONG`, `CHUA_ANH_XA_GOI_GIA` hoặc `THIEU_CAU_HINH` mà nguyên nhân là mã vừa ánh xạ được tự đặt lại New với `Attempts` 0 và job áp xử lý ở lượt kế; thông báo kết quả nêu số đơn được đặt lại. Đơn có lý do khác không bị đụng tới. | XF-36 bước 3; SM-12 |
| BR-M16-047 | PHẢI | Không có nút xoá ánh xạ: gỡ ánh xạ chỉ đặt `IsActive` false và giữ dòng để truy vết đơn kênh cũ (INV-10, DC-12). Màn hình chỉ hiện ánh xạ đã gỡ khi bộ lọc là Đã gỡ. Danh sách loại phòng, ánh xạ và nguồn lọc, phân trang theo BR-M16-023. | INV-10; DC-12; DC-14 |
| BR-M16-132 | PHẢI | Mỗi ánh xạ loại phòng có `ReserveRooms`: số phòng của loại phòng đó giữ lại không bán qua kênh, để dành cho khách vãng lai hoặc đặt trực tiếp. Số nguyên không âm, mặc định 0, không lớn hơn số phòng đang sử dụng của loại phòng ở khu vực cho thuê (VW-07) lúc lưu; vi phạm thì từ chối và nêu số tối đa. Số phòng trống đẩy lên kênh cho mỗi ngày bằng số lớn hơn trong hai số 0 và (phòng trống theo VW-02 trừ `ReserveRooms`), theo công thức ở BR-M16-016, áp cho mọi lần tính: job đẩy, Đẩy ngay, đồng bộ thủ công, Xem trước và đối soát. Lưu `ReserveRooms` mới (`M16-F02-ADD` hoặc `M16-F02-EDIT`) khác giá trị cũ thì trong cùng giao dịch ghi một dòng `ChannelChange` loại Phòng trống và Stop Sell cho loại phòng đó trên cả cửa sổ đồng bộ (BR-M16-015) để job đẩy lại; không xoá `ChannelAriState`. `ReserveRooms` KHÔNG khoá phòng, KHÔNG đổi số phòng thật và KHÔNG ảnh hưởng đặt phòng trực tiếp, chỉ giảm số đẩy lên kênh; đơn kênh khi áp vẫn kiểm còn phòng theo số phòng trống thật của VW-02, không trừ `ReserveRooms`. | OQ-M16-014; D55; DC-20 |
| BR-M16-147 | PHẢI | Ba khả năng lấy danh sách đều theo bảng khả năng (BR-M16-138). (a) Khả năng lấy danh sách gói giá Không (Hotel Link: thao tác lấy danh sách chỉ trả loại phòng): `ChannelCatalog` không có dòng loại 1; ánh xạ loại phòng chỉ cần mã loại phòng của kênh, `ChannelRatePlanCode` và `ChannelRatePlanName` để trống; tính một-một của BR-M16-039 áp theo mã loại phòng của kênh; đơn kênh khớp ánh xạ theo mã loại phòng và bỏ qua mã gói giá trong đơn nên không sinh `CHUA_ANH_XA_GOI_GIA` [CẦN XÁC NHẬN: OQ-M16-051]. (b) Khả năng lấy danh sách nguồn Không: không có nút lấy danh sách nguồn; thẻ Nguồn đặt phòng hiện danh sách Nguồn chưa ánh xạ tính từ hộp thư đến, gồm mỗi cặp (`ChannelSourceCode`, `ChannelSourceName`) khác trống chưa có dòng nguồn hoạt động, kèm số đơn và ngày nhận gần nhất, mỗi dòng có nút Ánh xạ điền sẵn mã và tên vào `M16-F02-SOURCE_ADD`; hệ thống KHÔNG tự tạo đối tác hay dòng ánh xạ [CẦN XÁC NHẬN: OQ-M16-049]. (c) Khả năng lấy danh sách dịch vụ thêm Không: không có ánh xạ dịch vụ (HL-5, OQ-M16-010). | D82; DC-21; HL-5; HL-7; EP-22 |

#### Luồng
Áp dụng LF-M16-01, bước 3. Các bước khác biệt của việc ánh xạ một loại phòng:

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Quản trị viên | Bấm Lấy danh sách mã từ Hotel Link | Danh sách mã được lưu; lỗi hiện thông điệp của kênh đã lược dữ liệu cá nhân (BR-M16-038) |
| 2 | Quản trị viên | Bấm Ánh xạ trên một loại phòng, chọn mã loại phòng và (khi khả năng lấy danh sách gói giá Có) mã gói giá của kênh | Cặp đã bị loại phòng khác giữ: chặn (BR-M16-039) |
| 3 | Hệ thống | Giao diện sinh `RequestId`; máy chủ lưu ánh xạ trong một giao dịch, xoá giá trị đã đẩy cũ của loại phòng nếu có, ghi dòng thay đổi | Lệch `UpdatedDate`: `ERR-STATE` (BR-M16-041) |
| 4 | Hệ thống | Đặt lại các đơn kênh đang chờ vì thiếu ánh xạ này | Báo số đơn được đặt lại (BR-M16-046) |

#### Hậu điều kiện
`ChannelCatalog` có danh sách mã mới nhất; mỗi loại phòng đã ánh xạ có đúng một ánh xạ hoạt động và `ReserveRooms` không âm; job đẩy bắt đầu đẩy loại phòng đó sau khi đã có `BaselineAt`; không có dữ liệu của module khác thay đổi.

#### Nghiệm thu
AC-M16-001, AC-M16-006, AC-M16-007, AC-M16-033, AC-M16-034, AC-M16-035, AC-M16-036, AC-M16-037, AC-M16-038, AC-M16-039, AC-M16-040, AC-M16-041, AC-M16-128, AC-M16-140, AC-M16-142, AC-M16-151, AC-M16-152, AC-M16-162.

#### Nguồn
`HOTELLINK_tai-lieu-cong-khai.md` (PMS lấy qua API danh sách đầy đủ mã loại phòng và mã gói giá để ánh xạ; Hotel Link làm việc theo cặp loại phòng và gói giá); D51 điểm 1 và 2; `DB_CoSoDuLieu.md` Phần B.4 (`Reservation.BookingStatusId` là nhãn nguồn đặt phòng, không điều khiển logic); hợp đồng bản 0.4.15: XF-37, EP-05, EP-22; D55 (số phòng giữ lại). D82 (Hotel Link chỉ trả loại phòng, không có danh sách gói giá, nguồn, dịch vụ thêm) và hợp đồng bản 0.4.36: DC-21, EP-21. Nguồn cũ không có màn hình này: toàn bộ là thiết kế mới của người viết.

