---
part_of: MOD-07
file: 04_F02_xuat-file-khai-bao.md
kind: function
function: M07-F02
read_first: 00_index.md
also_read: [01_quy-tac-chung.md, 05_du-lieu.md, 07_nghiem-thu_F02.md]
---
### M07-F02 Xuất file khai báo

#### Mục đích
Tạo file XML khai báo lưu trú theo định dạng cổng nhận khai báo (cổng công an khu vực theo người vận hành, D93; lược đồ chờ cổng, OQ-M07-001) từ các hồ sơ đã đủ dữ liệu, để lễ tân nộp lên cổng. Xuất file là hành động có mã riêng `M07-F02-EXPORT`, có nhật ký, và file tạm tự xoá sau thời hạn CF-04.

#### Tác nhân và tiền điều kiện
Lễ tân. Phạm vi `per_hotel`: khách sạn đã chọn, chọn rồi không đổi. Tiền điều kiện: người dùng đã đăng nhập qua core; người dùng có quyền hành động `M07-F02-EXPORT` (core cấu hình sau, D12); khách sạn có ít nhất một hồ sơ Sẵn sàng hoặc Đã xuất có `MissingCodes` rỗng.

#### Hành động và nút

| Mã hành động | Nút hoặc điều khiển | Mô tả | Điều kiện hiển thị hoặc khoá |
|---|---|---|---|
| M07-F02-VIEW | Bộ lọc Từ ngày đến, Đến ngày đến, Loại khách; bảng Hồ sơ đủ điều kiện xuất (ô chọn từng dòng, ô Chọn tất cả trên trang, ô Chọn tất cả theo bộ lọc); bảng Lô đã xuất (Mã lô, Thời điểm, Người xuất, Số hồ sơ, Số lỗi, Kết quả, Hạn xoá file, File còn hoặc đã xoá); phân trang | Xem hồ sơ Sẵn sàng hoặc Đã xuất có `MissingCodes` rỗng để chọn xuất, và lịch sử các lô xuất của khách sạn | Luôn hiện, chỉ đọc |
| M07-F02-EXPORT | Nút Xuất file khai báo; hộp thoại xác nhận gồm số hồ sơ đã chọn, số lô sẽ tạo, dòng nhắc "File tự xoá sau tối đa [N] giờ" và nút Xác nhận xuất | Tạo một lô xuất từ các hồ sơ đã chọn và dựng file khai báo tạm; chọn theo bộ lọc nhiều hơn 500 hồ sơ thì tạo nhiều lô liên tiếp (BR-M07-068). Hành động có mã riêng và nhật ký theo mục 12 hợp đồng (hàng Xuất file khai báo lưu trú) | Nút Xuất file khoá khi chưa chọn hồ sơ nào, khi chọn từng dòng quá 500 hồ sơ, hoặc khi đang xử lý. Nút Xác nhận xuất khoá khi đang xử lý |
| M07-F02-DOWNLOAD | Nút Tải file trên dòng lô | Tải file của một lô còn hạn; mỗi lần tải ghi một dòng nhật ký | Khoá khi lô có `Result` 0 hoặc 3, khi file đã xoá (`FileDeletedAt` có giá trị) hoặc khi quá `FileExpiresAt` |
| - | Nút Hủy trong hộp thoại xác nhận | Đóng hộp thoại, không đổi gì | Luôn hiện trong hộp thoại |
| - | Nút Mở xác nhận đã khai báo | Chuyển sang M07-F03 để xác nhận sau khi nộp file lên cổng | Hiện sau khi xuất xong |

#### Trường dữ liệu

Bảng `StayDeclarationExport` (lô xuất file) và dữ liệu nhập của hộp thoại. Mỗi hồ sơ trong lô nối với lô bằng `StayDeclaration.LastExportId` và `StayDeclarationHistory.ExportId`.

| Trường | Kiểu | Bắt buộc | Giới hạn | Mặc định | Quy tắc |
|---|---|---|---|---|---|
| `Id` | int, tự tăng | có | - | tự sinh | Không nhập |
| `HotelId` | int, tham chiếu `Hotel.Id` | có | bằng khách sạn đã chọn; không đổi sau khi tạo | khách sạn đã chọn | BR-M07-001 |
| `ArrivalDateFrom` | date | không | bộ lọc lúc chọn hồ sơ, lưu để truy vết | bộ lọc đang chọn | BR-M07-024 |
| `ArrivalDateTo` | date | không | bộ lọc lúc chọn hồ sơ, lưu để truy vết | bộ lọc đang chọn | BR-M07-024 |
| `RowCount` | int | có | số hồ sơ đã vào file | 0 | BR-M07-031 |
| `FailedCount` | int | có | số hồ sơ Lỗi trong lô | 0 | BR-M07-031 |
| `FormatCode` | nvarchar | có | tối đa 50 ký tự; mã bộ chuyển đổi định dạng đã dùng | mã bộ chuyển đổi đang bật | BR-M07-028 |
| `FileName` | nvarchar | không | tối đa 200 ký tự; dạng `KhaiBaoLuuTru_<HotelId>_<yyyyMMdd_HHmmss>.<đuôi>` | trống | BR-M07-029 |
| `FileExpiresAt` | datetime2 | không | thời điểm tạo file cộng `ExportFileRetentionHours` | trống | BR-M07-029 |
| `FileDeletedAt` | datetime2 | không | thời điểm xoá file tạm | trống | BR-M07-029, BR-M07-051 |
| `Result` | tinyint | có | 0 Đang tạo, 1 Thành công, 2 Thành công một phần, 3 Lỗi | 0 | BR-M07-030, BR-M07-031 |
| `ErrorMessage` | nvarchar | không | tối đa 500 ký tự; KHÔNG chứa dữ liệu cá nhân | trống | BR-M07-030, BR-M07-004 |
| `CreatedDate` | datetime2 | có | - | thời điểm tạo lô | BR-M07-002 |
| `CreatedUser` | int, mã người dùng của core | có | - | người bấm Xác nhận xuất | BR-M07-002 |
| `SelectedIds` | danh sách int, không lưu | không | bắt buộc 1 đến 500 mã hồ sơ cùng khách sạn đã chọn khi `SelectAllByFilter` là false | các dòng đã chọn | BR-M07-024 |
| `SelectAllByFilter` | bit, không lưu | không | true thì tập hồ sơ là mọi hồ sơ đủ điều kiện xuất theo bộ lọc lúc bấm Xác nhận xuất; hệ thống cắt thành các lô 500 hồ sơ | false | BR-M07-068 |
| `RequestId` | chuỗi định danh, không lưu ở lô | có | duy nhất theo (`HotelId`, `RequestId`) | giao diện sinh khi mở hộp thoại Xuất file, giữ khi bấm lại Xác nhận xuất hoặc tải lại (BR-M07-009) | BR-M07-009 |

#### Quy tắc áp dụng
Quy tắc chung: BR-M07-001, BR-M07-002, BR-M07-003, BR-M07-004, BR-M07-005, BR-M07-006, BR-M07-007, BR-M07-008, BR-M07-009.

| Mã | Từ khoá | Quy tắc | Nguồn |
|---|---|---|---|
| BR-M07-024 | PHẢI | Hồ sơ vào lô khi cùng khách sạn đã chọn, `Status` Sẵn sàng (1) hoặc Đã xuất (2), `MissingCodes` rỗng, `IsObsolete` false, `IsPersonalDataCleared` false. Tối đa 500 hồ sơ mỗi lô; chọn từng dòng vượt 500 thì chặn với "Mỗi lần xuất tối đa 500 hồ sơ", còn chọn theo bộ lọc vượt 500 thì chia thành nhiều lô liên tiếp (BR-M07-068). Khi bấm Xác nhận xuất, hệ thống chạy LF-M07-01 cho phòng-đơn của từng hồ sơ đã chọn (mỗi phòng-đơn một lần, như BR-M07-035) để bắt họ tên, quốc tịch, loại giấy tờ hoặc ngày sinh vừa đổi mà sự kiện chưa kịp xử lý, rồi kiểm lại từng hồ sơ: hồ sơ không còn đủ điều kiện bị loại khỏi lô và hiện danh sách loại kèm lý do; không còn hồ sơ nào thì hiện "Không có hồ sơ đủ điều kiện để xuất" và không tạo lô. [CẦN XÁC NHẬN: OQ-M07-001] | XF-15 bước 3 (điều kiện Sẵn sàng; lọc ra trên 500 hồ sơ thì xuất nhiều lô liên tiếp); SM-07; M5-17; 0.4.0 |
| BR-M07-025 | PHẢI | Xuất file là hành động nhạy cảm theo mục 12 hợp đồng, có mã riêng `M07-F02-EXPORT`, không yêu cầu lý do [CẦN XÁC NHẬN: OQ-M07-035]. Core ghi nhật ký người thực hiện, thời điểm, `HotelId`, mã lô và số hồ sơ (mỗi lô một dòng nhật ký, kể cả khi một lần xác nhận tạo nhiều lô). Tải file có mã riêng `M07-F02-DOWNLOAD`, mỗi lần tải ghi một dòng nhật ký. Nhật ký KHÔNG chứa họ tên hay số giấy tờ. | mục 12 hợp đồng; XF-15 bước 3; D32; D90 |
| BR-M07-026 | PHẢI | Giao dịch tạo lô (giao dịch A): ghi `StayDeclarationExport` với `Result` 0; đặt mỗi hồ sơ trong lô sang Đã xuất (Sẵn sàng sang Đã xuất; hồ sơ đã Đã xuất giữ `Status`); ghi `ExportedContentVersion` bằng `ContentVersion` và `LastExportId` bằng mã lô; ghi `StayDeclarationHistory` với `Trigger` `EXPORT`. Giao dịch A commit trước khi đọc bất kỳ số giấy tờ nào. | SM-07 dòng Sẵn sàng sang Đã xuất; mục 7 hợp đồng |
| BR-M07-027 | PHẢI | Sau giao dịch A, với mỗi hồ sơ có `CustomerId` (trừ hồ sơ được miễn số giấy tờ theo BR-M07-094: không có số để đọc nên KHÔNG gọi VW-18 và KHÔNG bị lỗi `KHONG_DOC_DUOC_GIAY_TO`), MOD-07 đọc số giấy tờ cùng loại giấy tờ của khách qua VW-18 kèm `HotelId` của hồ sơ (D75) bằng một lệnh theo lô cho các khách của lô xuất (mỗi khách khác nhau một kết quả); MOD-03 không ghi nhật ký riêng cho lệnh. Không đọc được (khách đã ẩn danh hoá, không còn số, hoặc VW-18 báo lỗi): hồ sơ chuyển từ Đã xuất sang Lỗi với `ErrorCode` `KHONG_DOC_DUOC_GIAY_TO` và `ErrorMessage` "Không đọc được số giấy tờ của khách", ghi lịch sử `EXPORT`; các hồ sơ khác của lô tiếp tục. Số vừa đọc chỉ nằm trong bộ nhớ của lệnh xuất và trong file tạm. | XF-15 bước 3; VW-18; D90; MOD-03 đã cập nhật theo hợp đồng 0.3.4 (OQ-M07-010 đã đóng); D88 |
| BR-M07-028 | PHẢI | Bộ chuyển đổi định dạng (`FormatCode`) nhận danh sách dòng khai báo (họ tên, quốc tịch, số giấy tờ, loại giấy tờ, ngày đến, cùng số phòng và ngày đi nếu định dạng đòi) và ghi file tạm của lô. Bộ chuyển đổi cũng khai hai điều cho phần còn lại của module: danh sách cột nội dung có trong file, dùng để quyết định khi nào `ContentVersion` tăng (BR-M07-016), và bộ mã `MissingCodes` (BR-M07-014); bộ chuyển đổi mặc định khai năm cột `FullName`, `NationalityId`, số giấy tờ, `IdentificationType`, `ArrivedAt` và năm mã mặc định. Mỗi lô chỉ chứa hồ sơ của một khách sạn. Định dạng của cổng là XML gửi cổng công an khu vực (người vận hành trả lời, D93, PC-1) nhưng lược đồ hoặc file mẫu của cổng chưa có: trong khi chờ, bộ chuyển đổi mặc định chỉ dùng để chạy thử, ghi một tệp XML mã hoá UTF-8 có đuôi `xml`, phần tử gốc `KhaiBaoLuuTru`, mỗi khách một phần tử `Khach` gồm đúng năm phần tử con (bốn trường của nguồn và loại giấy tờ theo PC-1, D88) theo thứ tự `HoTen`, `QuocTich`, `SoGiayTo`, `LoaiGiayTo`, `NgayDen` (tên phần tử là tên tạm do người viết đặt, thay bằng lược đồ của cổng khi có; `NgayDen` dạng yyyy-MM-dd theo ngày đồng hồ UTC+7 của `ArrivedAt`); nội dung văn bản có ký tự `&`, `<` hoặc `>` được mã hoá thành `&amp;`, `&lt;`, `&gt;` để tệp luôn đọc được bằng trình đọc XML; số giấy tờ và loại giấy tờ lấy từ VW-18 cùng lần đọc ở BR-M07-027, loại ghi bằng tên loại; họ tên và quốc tịch lấy từ cột đã được làm mới ngay trước giao dịch A (BR-M07-024); hồ sơ được miễn số giấy tờ (BR-M07-094) ghi số giấy tờ trống và loại giấy tờ "Không có giấy tờ". Ngày sinh và giới tính chưa có trong file chạy thử, thêm khi có mẫu của cổng [CẦN XÁC NHẬN: OQ-M07-001] | GAP-11; XF-15 bước 3 và 2; `M12_PhapLyTuanThu.md` mục 1 điểm 2; M3-10; M3-12; 0.4.0; D88 |
| BR-M07-029 | PHẢI | File tạm nằm trong kho tệp tạm của ứng dụng, không nằm trong cơ sở dữ liệu và không nằm trong thư mục truy cập công khai. Tên file dạng `KhaiBaoLuuTru_<HotelId>_<yyyyMMdd_HHmmss>.<đuôi do bộ chuyển đổi quy định>` (bộ chuyển đổi mặc định: `xml`), không chứa dữ liệu cá nhân. `FileExpiresAt` bằng thời điểm tạo file cộng `ExportFileRetentionHours` của khách sạn (CF-04, mặc định 4 giờ, tối đa 24 giờ, D89). Hết hạn, hoặc sớm hơn khi mọi hồ sơ có `LastExportId` là lô này đã sang Đã khai báo hoặc Lỗi (lô không còn hồ sơ Đã xuất), thì file bị xoá và `FileDeletedAt` được ghi: MOD-07 tự xoá file bằng tác vụ nền riêng của ứng dụng, chạy ít nhất mỗi 5 phút, không qua EV-17; yêu cầu tải sau hạn bị từ chối rồi xoá ngay. | XF-15 bước 3; CF-04 (tác vụ nền riêng, OQ-M07-008 đã đóng; giờ giữ file và xoá sớm theo hợp đồng 0.4.41); GAP-31 |
| BR-M07-030 | PHẢI | Lỗi dựng hoặc ghi file (giao dịch C): mọi hồ sơ của lô còn ở Đã xuất chuyển sang Lỗi với `ErrorCode` `LOI_TAO_FILE`, lô có `Result` 3 và không có file; màn hình hiện "Xuất file không thành công, các hồ sơ chuyển sang trạng thái Lỗi. Hãy thử lại sau." Lô ở `Result` 0 quá 15 phút (sự cố máy chủ giữa giao dịch A và giao dịch C) bị chuyển sang `Result` 3, các hồ sơ Đã xuất có `LastExportId` là lô đó chuyển sang Lỗi, khi người dùng mở danh sách lô. | XF-15 bước 3 (nhánh lỗi); SM-07 dòng Đã xuất sang Lỗi |
| BR-M07-031 | PHẢI | `Result` của lô: 0 Đang tạo (từ giao dịch A đến khi dựng xong); 1 Thành công (mọi hồ sơ vào file); 2 Thành công một phần (có ít nhất một hồ sơ vào file và ít nhất một hồ sơ Lỗi); 3 Lỗi (không hồ sơ nào vào file hoặc lỗi dựng file). `RowCount` là số hồ sơ vào file, `FailedCount` là số hồ sơ Lỗi. | XF-15 bước 3 |
| BR-M07-032 | PHẢI | Tải file chỉ khi `Result` là 1 hoặc 2, `FileDeletedAt` trống và giờ hiện tại nhỏ hơn `FileExpiresAt`; đi qua đường dẫn có xác thực, máy chủ kiểm `HotelId` của lô; mỗi lần tải ghi một dòng nhật ký. Quá hạn thì từ chối với "File đã hết hạn và đã bị xoá. Hãy xuất lại." | XF-15 bước 3 |
| BR-M07-033 | PHẢI | Hồ sơ Đã xuất được xuất lại khi file đã hết hạn hoặc cần lô mới: tạo lô mới, `Status` giữ Đã xuất (dòng Đã xuất sang Đã xuất của SM-07), `LastExportId` đổi sang lô mới, `ExportedContentVersion` bằng `ContentVersion` hiện tại. Hồ sơ mà dữ liệu khách đổi sau lần xuất đã về Sẵn sàng (BR-M07-017) và xuất như hồ sơ Sẵn sàng. | SM-07; CF-04 (file chỉ giữ tối đa 24 giờ) |
| BR-M07-034 | KHÔNG ĐƯỢC | Xuất file KHÔNG ĐƯỢC đặt hồ sơ sang Đã khai báo. Chỉ người dùng xác nhận ở M07-F03 mới đặt Đã khai báo. | XF-15 bước 3; SM-07 |
| BR-M07-068 | PHẢI | Khi người dùng chọn Chọn tất cả theo bộ lọc và số hồ sơ đủ điều kiện xuất (BR-M07-024) lớn hơn 500, một lần Xác nhận xuất tạo nhiều lô liên tiếp: hệ thống chốt tập hồ sơ lúc bấm Xác nhận xuất, sắp theo `ArrivedAt` tăng dần rồi mã hồ sơ, cắt thành các lô 500 hồ sơ (lô cuối là phần còn lại) và chạy lần lượt từng lô theo BR-M07-026, BR-M07-027, BR-M07-028, BR-M07-029, BR-M07-030, BR-M07-031: mỗi lô một giao dịch A, một file, một `Result` và một dòng nhật ký mã `M07-F02-EXPORT`. Lệnh dùng một `RequestId` cho cả lần xác nhận kèm khoá con là số thứ tự lô; gửi lại cùng `RequestId` trả bảng kết quả các lô đã tạo và chỉ tạo các lô chưa có. Một lô lỗi KHÔNG ĐƯỢC dừng các lô sau. Hộp thoại xác nhận nêu "Sẽ tạo [k] lô"; kết quả hiện từng lô (mã lô, số hồ sơ vào file, số hồ sơ Lỗi, hạn xoá file, nút Tải file). | XF-15 bước 3; DC-08; M5-17; 0.4.0 |

#### Luồng
Áp dụng LF-M07-03 cho bảng hồ sơ đủ điều kiện xuất và bảng lô đã xuất. Các luồng riêng:

Luồng xuất file.

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Người dùng | Lọc, chọn hồ sơ (từng dòng hoặc Chọn tất cả theo bộ lọc), bấm Xuất file khai báo | Hộp thoại xác nhận nêu số hồ sơ, số lô sẽ tạo và nhắc file tự xoá sau [N] giờ; nút khoá khi chưa chọn hoặc chọn từng dòng quá 500 hồ sơ (BR-M07-024, BR-M07-068) |
| 2 | Người dùng | Bấm Xác nhận xuất | Lệnh mang `RequestId` mới (BR-M07-009); core kiểm quyền theo mã `M07-F02-EXPORT` |
| 3 | Hệ thống | Kiểm lại từng hồ sơ theo BR-M07-024 | Hồ sơ không còn đủ điều kiện bị loại và liệt kê; không còn hồ sơ nào: hiện "Không có hồ sơ đủ điều kiện để xuất", không tạo lô |
| 4 | Hệ thống | Giao dịch A (BR-M07-026): tạo lô `Result` 0, đặt hồ sơ sang Đã xuất, ghi lịch sử, commit | Lỗi ghi: không đổi gì; gửi lại cùng `RequestId` trả lô cũ |
| 5 | Hệ thống | Đọc số giấy tờ và loại giấy tờ của các khách của lô qua VW-18 kèm `HotelId` của hồ sơ, một lệnh theo lô (BR-M07-027) | Hồ sơ không đọc được chuyển Lỗi `KHONG_DOC_DUOC_GIAY_TO`; hồ sơ khác tiếp tục |
| 6 | Hệ thống | Bộ chuyển đổi định dạng dựng nội dung và ghi file tạm; ghi `FileName`, `FileExpiresAt`, `RowCount`, `FailedCount`, `Result` 1 hoặc 2 (BR-M07-028, BR-M07-029, BR-M07-031) | Lỗi dựng hoặc ghi file: giao dịch C, `Result` 3, hồ sơ Đã xuất của lô sang Lỗi `LOI_TAO_FILE` (BR-M07-030) |
| 7 | Hệ thống | Hiện kết quả lô: số hồ sơ vào file, số hồ sơ Lỗi, hạn xoá file, nút Tải file, nút Mở xác nhận đã khai báo | Core ghi nhật ký thao tác (BR-M07-025) |
| 8 | Hệ thống | Khi chọn theo bộ lọc vượt 500 hồ sơ: lặp bước 3 tới bước 7 cho từng lô 500 hồ sơ theo thứ tự `ArrivedAt` tăng dần rồi mã hồ sơ; một lô lỗi không dừng các lô sau | Bảng kết quả từng lô; gửi lại cùng `RequestId` chỉ tạo các lô chưa có (BR-M07-068) |

Luồng tải file.

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Người dùng | Bấm Tải file trên dòng lô | Core kiểm quyền theo mã `M07-F02-DOWNLOAD` |
| 2 | Hệ thống | Kiểm `Result`, `FileDeletedAt`, `FileExpiresAt` và `HotelId` của lô (BR-M07-032) | Quá hạn hoặc đã xoá: "File đã hết hạn và đã bị xoá. Hãy xuất lại."; xoá file nếu còn |
| 3 | Hệ thống | Trả file và ghi một dòng nhật ký | Nhật ký không chứa số giấy tờ |

Luồng xoá file hết hạn.

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Hệ thống | Tác vụ dọn tìm lô có `FileExpiresAt` không sau giờ hiện tại và `FileDeletedAt` trống | Danh sách lô cần xoá file |
| 2 | Hệ thống | Xoá file tạm của từng lô, ghi `FileDeletedAt` | Lô giữ nguyên các cột khác; hồ sơ không đổi |

#### Hậu điều kiện
Sau xuất thành công: có một lô (hoặc nhiều lô liên tiếp khi chọn theo bộ lọc vượt 500 hồ sơ) với `Result` 1 hoặc 2; các hồ sơ vào file ở Đã xuất với `ExportedContentVersion` bằng `ContentVersion`; hồ sơ không đọc được số ở Lỗi; có file tạm với `FileExpiresAt`; core có nhật ký xuất (MOD-03 không ghi nhật ký riêng cho lệnh đọc VW-18, BR-M07-027). Sau lỗi dựng file: lô `Result` 3, hồ sơ Lỗi, không file. Sau khi hết hạn: file không còn, `FileDeletedAt` có giá trị, hồ sơ và lô còn.

#### Nghiệm thu
AC-M07-001, AC-M07-002, AC-M07-004, AC-M07-008, AC-M07-009, AC-M07-026, AC-M07-027, AC-M07-028, AC-M07-029, AC-M07-030, AC-M07-031, AC-M07-032, AC-M07-033, AC-M07-034, AC-M07-035, AC-M07-036, AC-M07-082, AC-M07-114, AC-M07-118, AC-M07-123, AC-M07-142.

#### Nguồn
`M12_PhapLyTuanThu.md` mục 1 điểm 2 và mục 2 điểm 3; `M7_PhuLuc.md` mục 2 (chỉ thiếu tính năng export hoặc tích hợp); `M11_BaoMat.md` mục 1 điểm 2 và QĐ #14 (thay bởi D90); QĐ #3; hợp đồng XF-15 bước 3, SM-07, VW-18, CF-04, GAP-11, GAP-31, mục 12; D90 (Xuất file khai báo lưu trú); từ 0.4.0: xuất nhiều lô liên tiếp khi lọc ra trên 500 hồ sơ (XF-15 bước 3, DC-08; phiếu dòng M5-17). SRS cũ chỉ ghi "cần thiết kế tích hợp export hoặc gửi khi lập trình thật"; toàn bộ chức năng là thiết kế mới, phần suy ra gắn thẻ điểm mở.

