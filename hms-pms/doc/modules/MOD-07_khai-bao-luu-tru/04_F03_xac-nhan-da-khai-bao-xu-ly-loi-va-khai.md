---
part_of: MOD-07
file: 04_F03_xac-nhan-da-khai-bao-xu-ly-loi-va-khai.md
kind: function
function: M07-F03
read_first: 00_index.md
also_read: [01_quy-tac-chung.md, 05_du-lieu.md, 07_nghiem-thu_F03.md]
---
### M07-F03 Xác nhận đã khai báo, xử lý lỗi và khai báo lại

#### Mục đích
Cho lễ tân xác nhận hồ sơ đã khai báo sau khi nộp file lên cổng, ghi lỗi khi cổng từ chối, thử lại hồ sơ Lỗi và khai báo lại khi khai báo sai hoặc xác nhận nhầm. Hệ thống không kiểm chứng với cổng, trạng thái Đã khai báo là xác nhận của người dùng.

#### Tác nhân và tiền điều kiện
Lễ tân. Phạm vi `per_hotel`: khách sạn đã chọn, chọn rồi không đổi. Tiền điều kiện: người dùng đã đăng nhập qua core; khách sạn có hồ sơ Đã xuất, Lỗi hoặc Đã khai báo; người dùng có quyền hành động tương ứng (core cấu hình sau, D12); riêng Khai báo lại là hành động nhạy cảm có mã `M07-F03-REDECLARE`.

#### Hành động và nút

| Mã hành động | Nút hoặc điều khiển | Mô tả | Điều kiện hiển thị hoặc khoá |
|---|---|---|---|
| M07-F03-VIEW | Bộ lọc Trạng thái (Chờ xử lý gồm Đã xuất và Lỗi, Đã xuất, Lỗi, Đã khai báo), Mã lô, Từ ngày đến, Đến ngày đến; ô chọn từng dòng; phân trang; cột: Họ tên, Số giấy tờ, Ngày giờ đến, Số phòng, Trạng thái, Lô xuất gần nhất, Mã lỗi, Thông điệp lỗi, Hạn, Thời điểm khai báo, Ghi chú | Xem hồ sơ Đã xuất, Lỗi và Đã khai báo của khách sạn, không gồm hồ sơ có `ErasureRequestedAt` (BR-M07-099) | Luôn hiện, chỉ đọc |
| M07-F03-CONFIRM | Nút Xác nhận đã khai báo; hộp thoại gồm ô Ghi chú (không bắt buộc) và nút Xác nhận | Chuyển các hồ sơ đã chọn từ Đã xuất sang Đã khai báo | Nút khoá khi chưa chọn hồ sơ nào hoặc khi đang xử lý; hồ sơ không còn ở Đã xuất (kể cả do dữ liệu khách đổi sau lần xuất) bị loại khi xử lý (BR-M07-035) |
| M07-F03-REPORT_ERROR | Nút Báo lỗi; hộp thoại gồm ô Lý do cổng từ chối (bắt buộc) và nút Lưu lỗi | Chuyển các hồ sơ đã chọn từ Đã xuất sang Lỗi kèm lý do | Nút khoá khi chưa chọn hồ sơ nào; nút Lưu lỗi khoá khi ô lý do trống, quá 500 ký tự hoặc khi đang xử lý |
| M07-F03-RETRY | Nút Thử lại | Chuyển các hồ sơ đã chọn từ Lỗi sang Sẵn sàng để xuất lại | Nút khoá khi chưa chọn hồ sơ nào hoặc khi đang xử lý; hồ sơ không ở Lỗi hoặc có `MissingCodes` không rỗng bị loại khi xử lý (BR-M07-039) |
| M07-F03-REDECLARE | Nút Khai báo lại; hộp thoại gồm ô Lý do (bắt buộc), dòng nhắc "Chỉ dùng khi khai báo sai hoặc xác nhận nhầm; không nhập số giấy tờ vào lý do" và nút Xác nhận khai báo lại | Đưa các hồ sơ đã chọn từ Đã khai báo về Sẵn sàng để xuất lại và khai báo lại. Hành động nhạy cảm (mục 12 hợp đồng): lý do bắt buộc, nhật ký trước và sau | Nút Khai báo lại khoá khi chưa chọn hồ sơ nào hoặc khi đang xử lý; nút Xác nhận khai báo lại khoá khi ô Lý do trống, quá 500 ký tự hoặc khi đang xử lý; hồ sơ không ở Đã khai báo, có `IsObsolete` true, `IsPersonalDataCleared` true, `ErasureRequestedAt` hoặc `CheckinRevertedAt` có giá trị bị loại khi xử lý (BR-M07-059) |
| - | Nút Hủy trong hộp thoại | Đóng hộp thoại, không đổi gì | Luôn hiện trong hộp thoại |
| - | Nút Mở xuất file | Chuyển sang M07-F02 để xuất lại | Luôn hiện |

#### Trường dữ liệu

Cột của `StayDeclaration` mà chức năng ghi (định nghĩa đầy đủ ở M07-F01) và dữ liệu nhập của hộp thoại.

| Trường | Kiểu | Bắt buộc | Giới hạn | Mặc định | Quy tắc |
|---|---|---|---|---|---|
| `SelectedIds` | danh sách int, không lưu | có | 1 hoặc nhiều mã hồ sơ cùng khách sạn đã chọn | các dòng đã chọn | BR-M07-037 |
| `Note` | nvarchar | không | tối đa 500 ký tự; KHÔNG nhập số giấy tờ | trống | BR-M07-035, BR-M07-004, BR-M07-096 |
| `ErrorMessage` | nvarchar | có khi báo lỗi | 1 đến 500 ký tự; KHÔNG nhập số giấy tờ | trống | BR-M07-038, BR-M07-004, BR-M07-096 |
| `ErrorCode` | nvarchar | không | `CONG_TU_CHOI` khi báo lỗi; trống sau Thử lại | trống | BR-M07-038, BR-M07-039 |
| `Status` | tinyint | có | Đã xuất (2) sang Đã khai báo (3) hoặc Lỗi (4); Lỗi (4) sang Sẵn sàng (1); Đã khai báo (3) sang Sẵn sàng (1) khi Khai báo lại | theo hồ sơ | BR-M07-035, BR-M07-038, BR-M07-039, BR-M07-059 |
| `DeclaredAt` | datetime2 | không | thời điểm xác nhận | thời điểm bấm Xác nhận | BR-M07-035, BR-M07-036 |
| `DeclaredBy` | int, mã người dùng của core | không | người bấm Xác nhận | người đang đăng nhập | BR-M07-035 |
| `DeclaredContentVersion` | int | không | bằng `ContentVersion` lúc xác nhận | `ContentVersion` | BR-M07-035 |
| `RedeclareReason` | nvarchar, không lưu ở hồ sơ | không | bắt buộc khi Khai báo lại, 1 đến 500 ký tự; ghi vào nhật ký thao tác của core, KHÔNG ghi vào hồ sơ hay lịch sử; KHÔNG nhập số giấy tờ | trống | BR-M07-059, BR-M07-096 |
| `RequestId` | chuỗi định danh | có | duy nhất theo (`HotelId`, `RequestId`) | giao diện sinh khi mở hộp thoại của thao tác, giữ khi bấm lại hoặc tải lại (BR-M07-009) | BR-M07-009 |
| `StatusFilter` | tinyint, bộ lọc, không lưu | không | 2, 3, 4 hoặc Chờ xử lý (2 và 4) | Chờ xử lý | BR-M07-037, BR-M07-059 |
| `ExportIdFilter` | int, bộ lọc, không lưu | không | mã lô của khách sạn đã chọn | trống | BR-M07-037 |

#### Quy tắc áp dụng
Quy tắc chung: BR-M07-001, BR-M07-002, BR-M07-003, BR-M07-004, BR-M07-005, BR-M07-006, BR-M07-007, BR-M07-008, BR-M07-009.

| Mã | Từ khoá | Quy tắc | Nguồn |
|---|---|---|---|
| BR-M07-035 | PHẢI | Xác nhận chỉ áp cho hồ sơ có `Status` Đã xuất, `MissingCodes` rỗng và `ExportedContentVersion` bằng `ContentVersion`. Trước khi ghi, hệ thống chạy LF-M07-01 cho phòng-đơn của hồ sơ để bắt thay đổi chưa kịp xử lý. Thành công: `Status` Đã khai báo, `DeclaredAt` là thời điểm xác nhận, `DeclaredBy` là người bấm, `DeclaredContentVersion` bằng `ContentVersion`, `Note` bằng ô Ghi chú (tối đa 500 ký tự, có thể trống), lịch sử `CONFIRM`. Hồ sơ sau lần làm mới đó không còn ở Đã xuất (dữ liệu khách đã đổi nên về Sẵn sàng hoặc Chưa đủ, BR-M07-017) bị loại với "Dữ liệu của khách đã thay đổi sau lần xuất file, hãy xuất lại". | XF-15 bước 3; SM-07 dòng Đã xuất sang Đã khai báo |
| BR-M07-036 | PHẢI | Xác nhận là lời của người dùng rằng đã nộp file lên cổng; hệ thống KHÔNG kiểm chứng với cổng (GAP-11). Xác nhận sau hạn (BR-M07-041) vẫn được chấp nhận và `DeclaredAt` ghi thời điểm thật. | GAP-11; XF-15 bước 3 |
| BR-M07-037 | PHẢI | Khi chọn nhiều hồ sơ, mỗi hồ sơ xử lý độc lập: hồ sơ bị loại hoặc gặp `ERR-STATE` không chặn hồ sơ khác. Hệ thống hiện bảng kết quả từng dòng gồm mã hồ sơ, họ tên, kết quả (đã xử lý hoặc bị loại) và lý do loại. | mục 7 hợp đồng; QĐ #23 (cách làm partial-commit) |
| BR-M07-038 | PHẢI | Báo lỗi cho hồ sơ Đã xuất: `Status` Lỗi, `ErrorCode` `CONG_TU_CHOI`, `ErrorMessage` là lý do người dùng nhập, bắt buộc, 1 đến 500 ký tự; lịch sử `REPORT_ERROR`. Hộp thoại nhắc không nhập số giấy tờ vào ô này. | SM-07 dòng Đã xuất sang Lỗi; XF-15 bước 3 |
| BR-M07-039 | PHẢI | Thử lại cho hồ sơ Lỗi có `MissingCodes` rỗng: `Status` Sẵn sàng, `ErrorCode` và `ErrorMessage` về trống (lịch sử `RETRY` giữ mã lỗi ở `Detail`), sau đó xuất lại ở M07-F02. Trước khi ghi, hệ thống chạy LF-M07-01 cho phòng-đơn của hồ sơ. Hồ sơ sau lần làm mới đó không còn ở Lỗi (dữ liệu thiếu lại nên đã về Chưa đủ, BR-M07-017) hoặc có `MissingCodes` không rỗng bị từ chối, hiện danh sách mã thiếu; người dùng sửa dữ liệu khách ở module chủ rồi làm mới ở M07-F01. | SM-07 dòng Lỗi sang Sẵn sàng (điều kiện dữ liệu đủ) |
| BR-M07-040 | KHÔNG ĐƯỢC | KHÔNG có đường tắt tới Đã khai báo: chỉ từ Đã xuất. Lệnh xác nhận cho hồ sơ Chưa đủ, Sẵn sàng, Lỗi hoặc Đã khai báo trả `ERR-STATE`. Hồ sơ Đã khai báo chỉ rời trạng thái này theo hai đường: dữ liệu khách đổi (BR-M07-017) hoặc Khai báo lại có lý do (BR-M07-059); KHÔNG có thao tác tay nào khác. Giai đoạn 1 KHÔNG có lối miễn khai báo trong phần mềm (mặc định theo D91, OQ-M07-030 đã đóng): hồ sơ không thể khai báo (cổng từ chối, khách không thuộc diện phải khai) xử lý ngoài phần mềm theo D85, và hướng dẫn vận hành ghi cách làm: lễ tân xuất file (hồ sơ Lỗi bấm Thử lại trước), xử lý với cơ quan công an ngoài phần mềm, rồi bấm Xác nhận đã khai báo kèm ô Ghi chú nêu lý do thật (KHÔNG nhập số giấy tờ, BR-M07-096) để hồ sơ không chặn ẩn danh hoá và gộp khách qua GATE-11. Nếu người dùng muốn lối miễn trong phần mềm thì thêm một hành động nhạy cảm có lý do bắt buộc và đổi SM-07 ở hợp đồng. | SM-07; S3-25; 0.4.0 |
| BR-M07-059 | PHẢI | Khai báo lại cho hồ sơ Đã khai báo là hành động nhạy cảm có mã riêng `M07-F03-REDECLARE` (mục 12 hợp đồng): lý do bắt buộc, 1 đến 500 ký tự, ghi vào nhật ký thao tác của core kèm nhật ký trước và sau; lý do KHÔNG ĐƯỢC lưu vào hồ sơ hay `StayDeclarationHistory` vì là văn bản tự do có thể chứa dữ liệu cá nhân. Chỉ áp cho hồ sơ có `Status` Đã khai báo, `IsObsolete` false, `IsPersonalDataCleared` false, `ErasureRequestedAt` trống và `CheckinRevertedAt` trống. Trước khi ghi, hệ thống chạy LF-M07-01 cho phòng-đơn của hồ sơ; hồ sơ sau đó không còn ở Đã khai báo (dữ liệu khách đã đổi nên về Chưa đủ hoặc Sẵn sàng, BR-M07-017) bị loại với "Hồ sơ đã thay đổi trạng thái, hãy tải lại rồi làm lại". Thành công: `Status` Sẵn sàng (so sánh-rồi-ghi, BR-M07-006), `DeadlineBasisAt` bằng thời điểm khai báo lại (hạn tính theo cùng quy tắc BR-M07-041 [CẦN XÁC NHẬN: OQ-M07-002]), `DeclaredAt`, `DeclaredBy` và `DeclaredContentVersion` giữ giá trị của lần khai báo trước làm bằng chứng (chỉ có nghĩa khi `Status` là Đã khai báo), lịch sử `REDECLARE` (`FromStatus` 3, `ToStatus` 1, `Detail` trống). Sau đó hồ sơ xuất lại ở M07-F02 và xác nhận lại ở M07-F03. Khai báo lại KHÔNG gọi cổng. | XF-15 bước 3 (Khai báo lại); SM-07 dòng Đã khai báo sang Sẵn sàng; mục 12; S3-25; 0.4.0 |
| BR-M07-096 | PHẢI | Các ô văn bản tự do KHÔNG nhận chuỗi số giấy tờ: ở M07-F03 là `Note` (xác nhận), `ErrorMessage` (báo lỗi) và lý do Khai báo lại [CẦN XÁC NHẬN: OQ-M07-034]. Ô có chuỗi từ 9 chữ số liên tiếp trở lên thì hiện cảnh báo "Không nhập số giấy tờ vào ô này" kèm ô tick "Đây không phải số giấy tờ"; chưa tick thì nút Lưu, Xác nhận hoặc Xác nhận khai báo lại khoá, và máy chủ từ chối lệnh với cùng thông điệp, kể cả khi gọi thẳng API không kèm cờ xác nhận. Chuỗi chữ số dưới 9 ký tự liên tiếp hoặc bị ngắt bởi ký tự khác (ví dụ "CV-0123/PC06") không bị chặn. Lý do: văn bản tự do đi vào nhật ký của core không che được và không xoá được (D32). | D89; R6-07-10; D32; D90; BR-M07-004 |

#### Luồng
Áp dụng LF-M07-03 cho bảng hồ sơ Đã xuất và Lỗi. Các luồng riêng:

Luồng xác nhận đã khai báo.

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Người dùng | Chọn hồ sơ Đã xuất, bấm Xác nhận đã khai báo | Hộp thoại nêu số hồ sơ và ô Ghi chú |
| 2 | Người dùng | Bấm Xác nhận | Lệnh mang `RequestId` mới (BR-M07-009); core kiểm quyền theo mã `M07-F03-CONFIRM` |
| 3 | Hệ thống | Với từng hồ sơ: chạy LF-M07-01 cho phòng-đơn, rồi kiểm `Status` Đã xuất, `MissingCodes` rỗng, `ExportedContentVersion` bằng `ContentVersion`, so sánh-rồi-ghi (BR-M07-006) | Không đạt: loại hồ sơ kèm lý do; `ERR-STATE` nếu `Status` đã đổi |
| 4 | Hệ thống | Ghi `Status`, `DeclaredAt`, `DeclaredBy`, `DeclaredContentVersion`, `Note` và lịch sử `CONFIRM` cho hồ sơ đạt | Hồ sơ Đã khai báo; core ghi nhật ký (BR-M07-002) |
| 5 | Hệ thống | Hiện bảng kết quả từng dòng (BR-M07-037) | Hồ sơ bị loại giữ nguyên |

Luồng báo lỗi.

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Người dùng | Chọn hồ sơ Đã xuất, bấm Báo lỗi, nhập Lý do cổng từ chối, bấm Lưu lỗi | Nút Lưu lỗi khoá khi lý do trống hoặc quá 500 ký tự |
| 2 | Hệ thống | Với từng hồ sơ: kiểm `Status` Đã xuất rồi ghi `Status` Lỗi, `ErrorCode` `CONG_TU_CHOI`, `ErrorMessage`, lịch sử `REPORT_ERROR` | `ERR-STATE` nếu `Status` đã đổi; hồ sơ khác tiếp tục (BR-M07-038) |
| 3 | Hệ thống | Hiện bảng kết quả từng dòng | Core ghi nhật ký thao tác |

Luồng thử lại.

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Người dùng | Chọn hồ sơ Lỗi, bấm Thử lại | Core kiểm quyền theo mã `M07-F03-RETRY` |
| 2 | Hệ thống | Với từng hồ sơ: chạy LF-M07-01 cho phòng-đơn, rồi kiểm `Status` Lỗi và `MissingCodes` rỗng | `MissingCodes` không rỗng hoặc `Status` đã đổi: loại hồ sơ và liệt kê mã thiếu (BR-M07-039) |
| 3 | Hệ thống | Ghi `Status` Sẵn sàng, xoá `ErrorCode` và `ErrorMessage`, ghi lịch sử `RETRY` | Hồ sơ sẵn sàng xuất lại ở M07-F02 |

Luồng khai báo lại.

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Người dùng | Lọc Trạng thái Đã khai báo, chọn hồ sơ, bấm Khai báo lại, nhập Lý do | Nút Xác nhận khai báo lại khoá khi lý do trống hoặc quá 500 ký tự (BR-M07-059) |
| 2 | Người dùng | Bấm Xác nhận khai báo lại | Lệnh mang `RequestId` mới (BR-M07-009); core kiểm quyền theo mã `M07-F03-REDECLARE` và ghi nhật ký kèm lý do |
| 3 | Hệ thống | Với từng hồ sơ: chạy LF-M07-01 cho phòng-đơn, rồi kiểm `Status` Đã khai báo, `IsObsolete` false, `IsPersonalDataCleared` false, `ErasureRequestedAt` trống, `CheckinRevertedAt` trống, so sánh-rồi-ghi (BR-M07-006) | Không đạt: loại hồ sơ kèm lý do; `ERR-STATE` nếu `Status` đã đổi |
| 4 | Hệ thống | Ghi `Status` Sẵn sàng, `DeadlineBasisAt` bằng thời điểm khai báo lại và lịch sử `REDECLARE` (`FromStatus` 3, `ToStatus` 1) cho hồ sơ đạt | Hồ sơ Sẵn sàng, xuất lại ở M07-F02 |
| 5 | Hệ thống | Hiện bảng kết quả từng dòng (BR-M07-037) | Hồ sơ bị loại giữ nguyên |

#### Hậu điều kiện
Sau xác nhận thành công: hồ sơ ở Đã khai báo với `DeclaredAt`, `DeclaredBy`, `DeclaredContentVersion`; lịch sử có dòng `CONFIRM`; core có nhật ký. Sau báo lỗi: hồ sơ ở Lỗi kèm `ErrorCode` và `ErrorMessage`. Sau thử lại: hồ sơ ở Sẵn sàng, không còn mã lỗi trên hồ sơ. Sau khai báo lại: hồ sơ ở Sẵn sàng với `DeadlineBasisAt` mới, lịch sử có dòng `REDECLARE`, `DeclaredAt` giữ giá trị của lần khai báo trước, core có nhật ký kèm lý do; lý do không nằm trong hồ sơ. Hồ sơ bị loại không đổi.

#### Nghiệm thu
AC-M07-001, AC-M07-002, AC-M07-006, AC-M07-009, AC-M07-037, AC-M07-038, AC-M07-039, AC-M07-040, AC-M07-041, AC-M07-042, AC-M07-070, AC-M07-071, AC-M07-072, AC-M07-124, AC-M07-131.

#### Nguồn
`M12_PhapLyTuanThu.md` mục 1 điểm 2 và mục 2 điểm 3; `M7_PhuLuc.md` mục 2; QĐ #3, QĐ #23; hợp đồng XF-15 bước 3, SM-07, GAP-11; từ 0.4.0: Khai báo lại (XF-15 bước 3, SM-07 dòng Đã khai báo sang Sẵn sàng, mục 12; phiếu dòng S3-25); D91 (R6-07-02: hồ sơ không thể khai báo xử lý ngoài phần mềm; hồ sơ có `ErasureRequestedAt` không hiện ở M07-F03). SRS cũ không có đặc tả xác nhận, xử lý lỗi hay khai báo lại; phần này là thiết kế mới theo SM-07.

