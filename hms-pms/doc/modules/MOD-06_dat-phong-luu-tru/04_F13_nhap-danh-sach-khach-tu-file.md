---
part_of: MOD-06
file: 04_F13_nhap-danh-sach-khach-tu-file.md
kind: function
function: M06-F13
read_first: 00_index.md
also_read: [01_quy-tac-chung.md, 05_du-lieu.md, 07_nghiem-thu_F13.md]
---
### M06-F13 Nhập danh sách khách từ file

#### Mục đích
Cho lễ tân nhập danh sách khách của một đơn nhiều phòng từ file: xem trước từng dòng (hợp lệ, cảnh báo trùng, lỗi) rồi áp dụng bằng lô, mỗi dòng gán một khách vào một phòng-đơn.

#### Tác nhân và tiền điều kiện
Lễ tân (tải file, xem trước, áp dụng); Hệ thống (xem trước bằng CMD-04, chạy lô). Phạm vi `per_hotel`: khách sạn đã chọn, chọn rồi không đổi. Tiền điều kiện: đơn có ít nhất một phòng-đơn Booked hoặc Checkin; file có đủ cột bắt buộc; khách sạn có dòng `TimeSystem`.

#### Hành động và nút

| Mã hành động | Nút hoặc điều khiển | Mô tả | Điều kiện hiển thị hoặc khoá |
|---|---|---|---|
| M06-F13-UPLOAD | Nút Chọn file nhập danh sách khách; vùng thả file | Tải file lên chỗ tạm của máy chủ và kiểm mẫu file (BR-M06-142, BR-M06-192) | Chỉ hiện khi đơn có phòng-đơn Booked hoặc Checkin |
| M06-F13-PREVIEW | Nút Xem trước; bảng xem trước; bộ lọc Hợp lệ, Cảnh báo, Lỗi | Đọc file và gọi CMD-04 `Mode` Check kèm `HotelId` của đơn cho từng dòng, không ghi gì (BR-M06-141) | Khoá khi chưa tải file |
| M06-F13-APPLY | Ô chọn Chính sách trùng (`UseExisting`, `Hold`, `ForceCreate`); nút Áp dụng | Áp dụng bằng lô (M06-F11): mỗi dòng gọi CMD-04 `Mode` Apply kèm `HotelId` của đơn rồi gán khách vào phòng-đơn (BR-M06-143); chính sách `ForceCreate` chỉ tạo hồ sơ mới ở dòng `Duplicate`, dòng `Existing` luôn dùng hồ sơ có sẵn | Khoá khi chưa xem trước, chưa chọn chính sách, khi mọi dòng Lỗi hoặc đang xử lý |
| - | Nút Đóng | Đóng hộp thoại; file tạm giữ tới hết CF-15 | Luôn hiện |

#### Trường dữ liệu

| Trường | Kiểu | Bắt buộc | Giới hạn | Mặc định | Quy tắc |
|---|---|---|---|---|---|
| Cột Mã phòng | chuỗi | không | bắt buộc đúng một trong hai cột Mã phòng và Thứ tự phòng-đơn; `Room.Code` của phòng-đơn đã có phòng trong đơn; phòng-đơn PHẢI Booked hoặc Checkin | - | BR-M06-141, BR-M06-192 |
| Cột Thứ tự phòng-đơn | int | không | bắt buộc đúng một trong hai cột Mã phòng và Thứ tự phòng-đơn; thứ tự phòng-đơn trong đơn bắt đầu từ 1, chỉ dùng cho phòng-đơn chưa xếp phòng; phòng-đơn PHẢI Booked hoặc Checkin | - | BR-M06-141, BR-M06-192 |
| Mẫu file (định dạng, tên cột, trần) | tệp | có | xlsx hoặc csv UTF-8 dấu phẩy; dòng đầu là tên cột cố định đúng thứ tự; tối đa 500 dòng dữ liệu và 2 MB | - | BR-M06-192 |
| Cột Họ tên, Giới tính, Quốc tịch | nvarchar; enum; mã quốc tịch của MOD-01 | có | độ dài và giá trị theo CMD-04 của MOD-03; Giới tính nhận mã hoặc tên của danh sách giới tính do MOD-03 công bố; Quốc tịch nhận `Code` hoặc tên của danh mục quốc tịch MOD-01; thiếu hoặc sai thì dòng Lỗi | - | BR-M06-141, BR-M06-192 |
| Cột Số giấy tờ, Ngày sinh (dd/MM/yyyy) | nvarchar; date | không | số giấy tờ KHÔNG lưu ở bảng của MOD-06; thiếu số giấy tờ vẫn nhập được, khai báo lưu trú đánh dấu Chưa đủ | trống | BR-M06-141, BR-M06-142 |
| Cột Loại giấy tờ | enum | không | bắt buộc khi cột Số giấy tờ khác trống; 0 căn cước công dân hoặc căn cước; 1 chứng minh nhân dân; 2 hộ chiếu; 3 giấy phép lái xe; 9 khác; nhận mã số hoặc tên loại; số giấy tờ trống thì để trống được | trống | BR-M06-141, BR-M06-184 |
| Cột Giờ vào | datetime2 | không | định dạng dd/MM/yyyy HH:mm, giờ UTC+7; phòng-đơn Checkin: không sau giờ hiện tại và không trước 00:00 của ngày `ActualCheckInTime`; phòng-đơn Booked: không trước 00:00 của ngày nhận dự kiến và không sau giờ trả dự kiến (BR-M06-200); trống thì theo BR-M06-098 | trống | BR-M06-145, BR-M06-192, BR-M06-200 |
| Tệp tạm của file nhập | tệp | có | tự xoá khi hết CF-15 kể từ lúc tải lên (mặc định 24 giờ), hoặc sớm hơn khi lô kết thúc mà mọi dòng đã ở kết quả cuối (BR-M06-201); chứa số giấy tờ nên chỉ giữ ở chỗ tạm [CẦN XÁC NHẬN: OQ-M06-020] | - | BR-M06-142, BR-M06-201 |
| Kết quả xem trước của dòng | enum | - | Hợp lệ; Cảnh báo (trùng hồ sơ có sẵn); Lỗi kèm mã; số giấy tờ hiện nguyên văn như trong file | - | BR-M06-141 |
| `DuplicatePolicy` | enum | không | bắt buộc chọn khi bấm Áp dụng; `UseExisting` dùng hồ sơ đã có; `Hold` giữ dòng chờ quyết định; `ForceCreate` tạo hồ sơ mới ở dòng `Duplicate`, còn dòng `Existing` luôn dùng hồ sơ có sẵn và không bao giờ tạo (hợp đồng CMD-04, D91); không có giá trị mặc định | trống | BR-M06-143 |
| `ExpectedStatus`, `ExpectedDate`, `RequestId` của lô | tinyint; date; chuỗi định danh | có | trạng thái phòng-đơn (1 hoặc 3) giao diện đã đọc; ngày hệ thống lúc xác nhận; `RequestId` duy nhất của cả lô, mỗi dòng có `RequestId` con gửi CMD-04 | giá trị lúc mở | BR-M06-007, BR-M06-143 |
| `ReservationRoomCustomer.CheckInTime`, `HotelId`, `CustomerId` | datetime2; int; int | có | như bảng Trường của M06-F09 | theo M06-F09 | BR-M06-098, BR-M06-145 |
| Dòng của lô nhập (`BatchOperationItem`) | số thứ tự dòng, mã phòng-đơn, kết quả, mã khách | - | chỉ lưu số thứ tự dòng trong file (từ 1, không tính dòng tiêu đề), mã phòng-đơn khi đã xác định, kết quả, mã khách khi đã gán và `HotelId`; KHÔNG lưu họ tên, số giấy tờ, ngày sinh | - | BR-M06-201, BR-M06-018 |

#### Quy tắc áp dụng
Quy tắc chung: BR-M06-001, BR-M06-002, BR-M06-003, BR-M06-004, BR-M06-005, BR-M06-006, BR-M06-007, BR-M06-008, BR-M06-009, BR-M06-010, BR-M06-011, BR-M06-012, BR-M06-013.

Quy tắc của chức năng khác cùng áp dụng: BR-M06-018, BR-M06-096, BR-M06-098, BR-M06-099, BR-M06-103, BR-M06-107, BR-M06-108, BR-M06-173, BR-M06-182, BR-M06-184, BR-M06-128, BR-M06-129, BR-M06-130, BR-M06-131, BR-M06-132, BR-M06-133.

| Mã | Từ khoá | Quy tắc | Nguồn |
|---|---|---|---|
| BR-M06-141 | PHẢI | Người dùng tải file lên chỗ tạm của máy chủ; file theo mẫu của BR-M06-192 với các cột: mã phòng, thứ tự phòng-đơn, họ tên, giới tính, quốc tịch, số giấy tờ, loại giấy tờ, ngày sinh, giờ vào. Bước xem trước KHÔNG ghi gì: với mỗi dòng MOD-06 xác định phòng-đơn (PHẢI Booked hoặc Checkin của chính đơn đang mở; Checkout, Cancel, NoShow thì dòng Lỗi) rồi gọi CMD-04 `Mode` Check kèm `HotelId` của đơn để biết kết quả dự kiến trong khách sạn này (`Created`, `Existing`, `Duplicate`, hoặc lỗi thiếu họ tên, giới tính, quốc tịch). Mỗi dòng ở một trong ba mức: Hợp lệ; Cảnh báo (trùng hồ sơ có sẵn); Lỗi kèm mã. Dòng Lỗi KHÔNG chặn dòng khác. Xem trước hiện số giấy tờ nguyên văn như trong file (XF-23 bước 4, D90). Khách trùng số giấy tờ ở khách sạn khác KHÔNG tính là trùng (BR-M06-173). Dòng có số giấy tờ mà thiếu loại giấy tờ là Lỗi theo kết quả của CMD-04 `Mode` Check (D88, BR-M06-184); dòng không có số giấy tờ vẫn nhập được và khách hiện Thiếu giấy tờ ở M06-F09 (BR-M06-182) (OQ-M06-052 đã đóng, D89). Mã lỗi từng loại dòng ở BR-M06-192. | XF-23 bước 4; CMD-04; INV-37; D88; D90 |
| BR-M06-142 | PHẢI | File tạm chỉ nằm ở chỗ tạm của máy chủ (không phải bảng của MOD-06) và tự xoá khi hết thời hạn CF-15 kể từ lúc tải lên (mặc định 24 giờ, cột `Hotel.GuestImportFileRetentionHours` đọc qua VW-07), hoặc sớm hơn ngay khi lô kết thúc mà mọi dòng đã ở kết quả cuối (Đã xử lý hoặc Bỏ qua; không còn dòng Lỗi, `Hold` hay Chưa xử lý, BR-M06-201). MOD-06 KHÔNG lưu số giấy tờ ở bảng nào của MOD-06, kể cả `BatchOperationItem`: số giấy tờ trong file chỉ chuyển thẳng cho CMD-04 và không vào nhật ký, thông báo lỗi hay file xuất (BR-M06-018). Thời hạn lưu file nhập tại chỗ tạm chờ pháp chế. [CẦN XÁC NHẬN: OQ-M06-020] | XF-23 bước 4; CF-15; PC-6 |
| BR-M06-143 | PHẢI | Người dùng chọn `DuplicatePolicy` (`UseExisting`, `Hold`, `ForceCreate`) rồi bấm Áp dụng. Chính sách `ForceCreate` chỉ có tác dụng ở dòng mà CMD-04 trả `Duplicate` (tạo hồ sơ mới); dòng mà CMD-04 trả `Existing` (trùng cả số giấy tờ và quốc tịch) luôn dùng hồ sơ có sẵn và không bao giờ tạo hồ sơ mới, bất kể chính sách (CMD-04, D91; BR-M06-099). Áp dụng chạy bằng M06-F11 (XF-26): mỗi dòng gọi CMD-04 `Mode` Apply kèm `HotelId` của đơn với `DuplicatePolicy` và `RequestId` con rồi ghi một TX-10 theo BR-M06-098 (TX-16), kèm EV-19 mang `BatchId`. Kết quả mỗi dòng: Đã xử lý; Bỏ qua kèm lý do; Lỗi kèm mã; dòng `Hold` ở lại bảng kết quả chờ quyết định kèm nội dung dòng đọc lại từ tệp tạm theo số thứ tự dòng (BR-M06-201); người dùng chọn hồ sơ rồi gán bằng M06-F09. Dòng có phòng-đơn đã đổi trạng thái sang nhóm Cuối nhận `ERR-STATE`. Dòng mà `CustomerId` do CMD-04 trả về không thuộc khách sạn của đơn là Lỗi kèm thông điệp "Khách không thuộc khách sạn này" và không ghi dòng khách (BR-M06-173). | XF-23 bước 5; XF-26; CMD-04; TX-10; TX-16 |
| BR-M06-144 | PHẢI | Nhập danh sách khách từ file là hành động nhạy cảm có mã `M06-F13-APPLY` (mục 12 hợp đồng; lý do không bắt buộc): nhật ký ghi người thực hiện, `HotelId`, mã đơn và số dòng, KHÔNG ghi số giấy tờ. | XF-23 bước 4 và 5; mục 12 hợp đồng; CR-04; CR-13 |
| BR-M06-145 | PHẢI | Cột giờ vào của dòng (nếu có) là `ReservationRoomCustomer.CheckInTime` riêng của khách theo đồng hồ UTC+7; trống thì theo BR-M06-098 (giờ máy chủ với phòng-đơn Checkin, `CheckInTime` dự kiến của phòng-đơn với phòng-đơn Booked). Một khách đã đang ở chính phòng-đơn của dòng (chưa có giờ rời) thì dòng Bỏ qua kèm lý do (BR-M06-098). Giờ vào ngoài cận của BR-M06-200 là dòng Lỗi `SAI_GIO_VAO`. | XF-23 bước 2 và 4; BR-M06-098 |
| BR-M06-146 | PHẢI | File có hơn CF-10 dòng (tối đa 500 dòng dữ liệu mỗi file, BR-M06-192) thì MOD-06 chia thành nhiều lô liên tiếp, mỗi lô tối đa CF-10 dòng, gộp kết quả vào một bảng kết quả chung; DC-14 liệt kê nhập danh sách khách từ file trong các lô tự chia và lô thứ k mang `RequestId` sinh xác định từ (`RequestId` của lần xác nhận, k) theo DC-13 (OQ-M06-026 đã đóng). | XF-26; DC-13; CF-10 |
| BR-M06-192 | PHẢI | Mẫu file nhập danh sách khách và mã lỗi từng dòng (D89, R6-06-07). (1) Định dạng: file Excel (.xlsx) hoặc CSV mã hoá UTF-8, dấu phẩy ngăn cột; tối đa 500 dòng dữ liệu (không tính dòng tiêu đề) và 2 MB mỗi file. (2) Dòng đầu là tên cột cố định, đúng thứ tự: "Mã phòng", "Thứ tự phòng-đơn", "Họ tên", "Giới tính", "Quốc tịch", "Số giấy tờ", "Loại giấy tờ", "Ngày sinh", "Giờ vào". Mỗi dòng có đúng một trong hai cột "Mã phòng" (cho phòng-đơn đã có phòng, so với `Room.Code`) hoặc "Thứ tự phòng-đơn" (số thứ tự từ 1 của phòng-đơn trong đơn, chỉ cho phòng-đơn chưa xếp phòng). (3) Giá trị: Ngày sinh dạng dd/MM/yyyy; Giờ vào dạng dd/MM/yyyy HH:mm theo UTC+7; Giới tính theo mã hoặc tên của danh sách giới tính do MOD-03 công bố; Quốc tịch theo `Code` hoặc tên của danh mục quốc tịch MOD-01; Loại giấy tờ theo mã 0, 1, 2, 3, 9 hoặc tên loại (BR-M06-184). (4) Lỗi cả file (không xem trước, không ghi gì): file không phải xlsx hoặc csv UTF-8, thiếu cột hoặc sai tên hoặc sai thứ tự cột, không có dòng dữ liệu, quá 500 dòng, quá 2 MB; thông điệp "File không đúng mẫu: [lý do]". (5) Mã lỗi từng dòng khi xem trước, mỗi dòng nhận mã đầu tiên đúng theo thứ tự này: `PHONG_KHONG_XAC_DINH` (cả hai cột phòng trống hoặc cùng có giá trị, mã phòng hay thứ tự không thuộc phòng-đơn nào của đơn, hoặc thứ tự nhập cho phòng-đơn đã có phòng); `PHONG_DON_KHONG_HOP_LE` (phòng-đơn Checkout, Cancel hoặc NoShow); `THIEU_HO_TEN`; `SAI_GIOI_TINH`; `SAI_QUOC_TICH`; `SAI_NGAY_SINH`; `SAI_GIO_VAO` (sai định dạng, hoặc ngoài cận của BR-M06-200); `THIEU_LOAI_GIAY_TO` (có số giấy tờ mà thiếu hoặc sai loại, BR-M06-184); lỗi trả từ CMD-04 giữ mã của MOD-03. (6) Dòng trùng trong chính file: dòng thứ hai trở đi có cùng cặp (số giấy tờ, quốc tịch) với một dòng đứng trước là Cảnh báo `TRUNG_TRONG_FILE` kèm số dòng trùng, vì xem trước gọi CMD-04 `Mode` Check cho từng dòng độc lập nên không thấy trùng này; khi áp dụng, dòng sau xử lý theo `DuplicatePolicy` như hồ sơ trùng (kết quả `Existing` hoặc `Duplicate` của CMD-04 Apply). | XF-23 bước 4; CMD-04; D88; D89 |
| BR-M06-200 | PHẢI | Cận của cột Giờ vào (D91, R9-06-16; OQ-M06-059 đã đóng). Giờ vào của dòng PHẢI thoả: (a) phòng-đơn Checkin: không sau giờ hiện tại giờ Việt Nam UTC+7 và không trước 00:00 của ngày `ActualCheckInTime` của phòng-đơn; (b) phòng-đơn Booked: không trước 00:00 của ngày nhận dự kiến (phần ngày của `CheckInTime` của phòng-đơn) và không sau giờ trả dự kiến (`CheckOutTime` của phòng-đơn). Vi phạm thì xem trước ghi dòng Lỗi `SAI_GIO_VAO` kèm thông điệp: "Giờ vào không được sau giờ hiện tại" (phòng-đơn Checkin, quá cận trên), "Giờ vào không được sau giờ trả dự kiến của phòng-đơn" (phòng-đơn Booked, quá cận trên), "Giờ vào không được trước ngày nhận phòng" (quá cận dưới); dòng Lỗi KHÔNG chặn dòng khác. Cận kiểm lại lúc áp dụng dưới khoá của TX-10 (BR-M06-098, giờ hiện tại và `ActualCheckInTime` đọc lúc ghi); cận cùng quy tắc với giờ vào của khách ở M06-F09. | XF-23 bước 2 và 4; BR-M06-098; BR-M06-145; D91 |
| BR-M06-201 | PHẢI | Dữ liệu dòng của lô nhập danh sách khách và thời hạn tệp tạm (D91, R9-06-17). (1) `BatchOperationItem` của lô nhập chỉ lưu số thứ tự dòng trong file (từ 1, không tính dòng tiêu đề), mã phòng-đơn khi đã xác định, kết quả (Đã xử lý, Bỏ qua kèm lý do, Lỗi kèm mã, Chưa xử lý), mã khách khi đã gán và `HotelId`; KHÔNG lưu họ tên, số giấy tờ, ngày sinh hay nội dung nào khác của dòng file. (2) Thử lại dòng Lỗi hoặc Chưa xử lý, và hiện nội dung dòng `Hold` ở bảng kết quả, đọc lại nội dung dòng từ tệp tạm theo số thứ tự dòng (số giấy tờ hiện như trong file cho người được core cho vào màn đó); dòng Đã xử lý và Bỏ qua không chạy lại. Thử lại là lệnh mới mang `RequestId` mới và `ExpectedDate` mới, chỉ chạy dòng Lỗi (DC-13); gửi lại cùng `RequestId` của lô khi mất kết nối chỉ chạy dòng chưa có kết quả (DC-08). (3) Tệp tạm đã xoá (hết CF-15, hoặc xoá sớm theo BR-M06-142): dòng Lỗi hoặc Chưa xử lý bị Thử lại nhận Lỗi `TEP_DA_XOA` với "File nhập đã hết hạn lưu. Hãy tải file lên lại để nhập tiếp." và không chạy; dòng `Hold` hiện "Dòng [n] giữ chờ quyết định; file nhập đã hết hạn lưu nên không còn nội dung dòng" và người dùng gán khách bằng M06-F09. (4) Dòng `Hold` không chạy lại; tệp tạm còn tới hết CF-15 để bảng kết quả hiện nội dung dòng. Tệp tạm xoá sớm chỉ khi mọi dòng của lô là Đã xử lý hoặc Bỏ qua. | XF-23 bước 4 và 5; XF-26; DC-08; DC-13; CF-15; D91 |

#### Luồng
Áp dụng LF-M06-03; mỗi dòng gọi CMD-04 rồi chạy TX-10 như luồng gán khách của M06-F09. Luồng nhập danh sách khách (XF-23 bước 4 và 5):

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Người dùng | Bấm Chọn file, chọn file danh sách khách | File lên chỗ tạm (BR-M06-142) |
| 2 | Người dùng | Bấm Xem trước | Bảng Hợp lệ, Cảnh báo, Lỗi từng dòng, số giấy tờ nguyên văn (BR-M06-141) |
| 3 | Người dùng | Chọn Chính sách trùng, bấm Áp dụng | Giao diện dùng `RequestId` của lô, sinh khi mở màn nhập danh sách (DC-08); hộp thoại xác nhận nêu số dòng và chính sách |
| 4 | MOD-06 | Chạy từng dòng: CMD-04 `Mode` Apply kèm `HotelId` của đơn rồi TX-10 | Dòng `Hold` chờ quyết định; dòng `ERR-STATE` khi phòng-đơn đã sang nhóm Cuối (BR-M06-143) |
| 5 | MOD-06 | Ghi EV-19 cho từng dòng đã gán; ghi EV-26 khi lô kết thúc; xoá file tạm khi mọi dòng đã ở kết quả cuối (BR-M06-142, BR-M06-201) | MOD-07 làm mới khai báo lưu trú; nhật ký ghi số dòng (BR-M06-144) |
| 6 | Người dùng | Bấm Thử lại ở dòng Lỗi hoặc Chưa xử lý (lệnh mới mang `RequestId` mới và `ExpectedDate` mới) | MOD-06 đọc lại nội dung dòng từ tệp tạm theo số thứ tự dòng và chạy lại chỉ các dòng đó; tệp đã xoá thì Lỗi `TEP_DA_XOA` (BR-M06-201) |

#### Hậu điều kiện
Sau khi áp dụng: mỗi dòng Đã xử lý có một dòng `ReservationRoomCustomer` mang `HotelId` của đơn và một EV-19 mang `BatchId`; dòng `Hold`, Bỏ qua, Lỗi không ghi dòng khách; file tạm đã xoá khi mọi dòng ở kết quả cuối, ngược lại còn tới hết CF-15 (BR-M06-142); MOD-06 không ghi `Customer` và không lưu số giấy tờ. Xem trước không đổi dữ liệu.

#### Nghiệm thu
AC-M06-001, AC-M06-002, AC-M06-003, AC-M06-004, AC-M06-005, AC-M06-006, AC-M06-007, AC-M06-008, AC-M06-009, AC-M06-010, AC-M06-011, AC-M06-012, AC-M06-013, AC-M06-014, AC-M06-218, AC-M06-219, AC-M06-220, AC-M06-221, AC-M06-222, AC-M06-223, AC-M06-237, AC-M06-294, AC-M06-320, AC-M06-345, AC-M06-346, AC-M06-347, AC-M06-348, AC-M06-364, AC-M06-365, AC-M06-366.

#### Nguồn
Hợp đồng luồng: XF-23 bước 4 và 5 (nhập danh sách khách từ file), CMD-04, XF-26, TX-10, TX-16, EV-19, CF-15, mục 12, D88 (cột Loại giấy tờ). SRS cũ không có nhập danh sách khách từ file; chức năng này là yêu cầu mới của đơn đoàn.

