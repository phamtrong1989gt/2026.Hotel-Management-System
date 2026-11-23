---
part_of: MOD-01
file: 01_quy-tac-chung.md
kind: rules
read_first: 00_index.md
---
## 3. Quy tắc nghiệp vụ chung

Các quy tắc dưới đây áp dụng cho cả bảy chức năng. Nội dung đầy đủ chỉ nằm ở bảng này; mỗi khối chức năng liệt kê mã quy tắc áp dụng.

| Mã | Từ khoá | Quy tắc | Nguồn |
|---|---|---|---|
| BR-M01-001 | PHẢI | `Code` là trường bắt buộc; độ dài tối đa theo bảng Trường của từng chức năng. Máy chủ kiểm bắt buộc và độ dài theo BR-M01-047, tập ký tự theo BR-M01-048. | `01_DanhMucDungChung/00_TongQuan.md` mục 3; DB Phần B.1; D89 (R6-01-03) |
| BR-M01-002 | PHẢI | `Code` duy nhất vĩnh viễn trong toàn hệ thống, kể cả với bản ghi đã Ngừng sử dụng. Ràng buộc duy nhất là loại thông thường, không phải chỉ mục lọc theo `Status`. So sánh `Code` không phân biệt hoa thường và bỏ khoảng trắng đầu và cuối, giống `Name` (INV-10): "a1" trùng "A1". | DB Phần C Nguyên tắc 1; 0.4.0 (INV-10) |
| BR-M01-003 | PHẢI | `Name` là trường bắt buộc; độ dài tối đa theo bảng Trường của từng chức năng. Máy chủ kiểm bắt buộc và độ dài theo BR-M01-047. | `01_DanhMucDungChung/00_TongQuan.md` mục 3; D89 (R6-01-03) |
| BR-M01-004 | PHẢI | `Name` duy nhất vĩnh viễn trong toàn hệ thống: so sánh không phân biệt hoa thường, sau khi bỏ khoảng trắng đầu và cuối, kể cả với bản ghi đã Ngừng sử dụng. Chốt ngày 2026-09-08. | DB Phần C Nguyên tắc 1; M9 mục 2 dòng 1b |
| BR-M01-005 | PHẢI | Mã hoặc tên của bản ghi đã bị xoá thật được dùng lại. Mã hoặc tên của bản ghi chỉ Ngừng sử dụng KHÔNG được dùng lại. | DB Phần C Nguyên tắc 1 |
| BR-M01-006 | PHẢI | Khi `Code` hoặc `Name` trùng, hệ thống từ chối lưu, hiển thị lỗi ("Mã đã tồn tại" hoặc "Tên đã tồn tại") ngay dưới đúng trường trùng, và không ghi dữ liệu. | `01_DanhMucDungChung/00_TongQuan.md` mục 3 |
| BR-M01-007 | PHẢI | Khi sửa, kiểm tra trùng loại trừ chính bản ghi đang sửa. | `01_DanhMucDungChung/00_TongQuan.md` mục 3 |
| BR-M01-008 | PHẢI | Khi sửa, không trường nào bị khoá sau khi tạo, kể cả `Code`, trừ hai ô Tiền tệ và Tỷ giá của quốc tịch đang mang `Currency` `VND` (BR-M01-044). Đổi `Name` của Đơn vị tính còn bản ghi khác tham chiếu không bị khoá nhưng phải qua cảnh báo xác nhận (BR-M01-056). | `01_DanhMucDungChung/00_TongQuan.md` mục 3; D91 (R9-01-03) |
| BR-M01-009 | PHẢI | `Status` mặc định `true` (Sử dụng) khi thêm. | `01_DanhMucDungChung/01_Nationality.md` mục 3 |
| BR-M01-010 | PHẢI | Bản ghi `Status=false` (Ngừng sử dụng) bị ẩn khỏi danh sách chọn khi tạo mới ở module khác, và vẫn hiển thị đúng ở dữ liệu lịch sử và báo cáo đã gắn nó. Việc chuyển một bản ghi sang Ngừng sử dụng kèm cảnh báo theo BR-M01-039. | DB Phần C Nguyên tắc 1 |
| BR-M01-011 | PHẢI | Trước khi cho nút Xoá hoạt động, hệ thống đếm số bản ghi đang tham chiếu. Có tham chiếu thì chặn xoá, hiện thông báo "Không thể xoá vì đã có N bản ghi khác sử dụng" (N là số đếm được), và chỉ cho chuyển sang Ngừng sử dụng (kèm cảnh báo theo BR-M01-039). | DB Phần C Nguyên tắc 2; DB Phần D |
| BR-M01-012 | PHẢI | Khi không có tham chiếu, Xoá là xoá thật. Luôn hiện hộp thoại xác nhận trước khi xoá. | `01_DanhMucDungChung/00_TongQuan.md` mục 3 |
| BR-M01-013 | PHẢI | `CreatedDate` và `CreatedUser` tự điền khi tạo. `UpdatedDate` và `UpdatedUser` để trống cho tới lần sửa đầu tiên, từ đó tự điền ở mỗi lần sửa. Người dùng không nhập bốn trường này. | DB quy ước audit (AUD4) |
| BR-M01-014 | PHẢI | Mỗi thao tác thêm, sửa, xoá sinh nhật ký thao tác do core ghi. | D14 |
| BR-M01-015 | KHÔNG ĐƯỢC | Bảng của module này KHÔNG có `HotelId` và chức năng KHÔNG yêu cầu người dùng chọn khách sạn. | D13; `01_DanhMucDungChung/00_TongQuan.md` |
| BR-M01-034 | PHẢI | Dữ liệu khởi tạo (mục 6) PHẢI nạp lặp lại được và mỗi dòng chỉ nạp một lần cho cơ sở dữ liệu (LF-M01-05, BR-M01-049): với mỗi dòng, hệ thống tra `SeedLedger` theo (bảng danh mục, `Code` của dòng khởi tạo, không phân biệt hoa thường, INV-10); đã có trong `SeedLedger` thì bỏ qua dòng dù bản ghi đã bị xoá hoặc đã đổi cả `Code` lẫn `Name`; chưa có thì tìm bản ghi cùng `Code` trước khi tạo, đã có bản ghi thì bỏ qua dòng và ghi `SeedLedger`. Dòng bị bỏ qua KHÔNG ghi đè bất kỳ giá trị nào của bản ghi đã có, kể cả `Name`, `Status`, `IsDomestic`, `IsHighlighted`, `PrefixPhone`, `Currency` và `Exchange`. Nội dung nạp là 47 dòng ghi đủ ở bảng dòng khởi tạo của mục 6: 16 dòng của Đơn vị tính, Hình thức thanh toán, Nguồn đặt phòng và Hạng khách (D88) cộng 31 dòng của Quốc tịch (BR-M01-051); `Code` của mỗi dòng là khoá nạp ổn định, KHÔNG đổi giữa các phiên bản, bản nâng cấp chỉ thêm dòng mới; chạy tập lệnh bao nhiêu lần cũng không có hai bản ghi cùng `Code` hay cùng `Name` trong một danh mục. | 0.4.0 (XF-01 bước 1, CR-10); D88; D89 (R6-01-02) |
| BR-M01-035 | PHẢI | Dòng dữ liệu khởi tạo chưa có trong `SeedLedger`, có `Code` chưa tồn tại nhưng `Name` trùng một bản ghi khác (BR-M01-004) PHẢI bị bỏ qua và ghi vào kết quả nạp là "trùng tên"; dòng này KHÔNG được ghi vào `SeedLedger`, nên lần chạy sau thử lại và tạo dòng khi bản ghi trùng tên đã được đổi tên hoặc xoá [CẦN XÁC NHẬN: OQ-M01-014]; các dòng còn lại vẫn nạp. | 0.4.0 (CR-10); D89 (R6-01-02) |
| BR-M01-036 | PHẢI | Bản ghi do nạp dữ liệu khởi tạo tạo ra có `Status` true, `CreatedDate` là thời điểm nạp, `UpdatedDate` và `UpdatedUser` trống. `CreatedUser` là mã người dùng hệ thống mà core cấp cho tập lệnh nạp; khi core chưa cấp người dùng hệ thống thì `CreatedUser` được phép NULL riêng cho bản ghi do nạp tạo ra (ngoại lệ có tên của DC-07 ở hợp đồng 0.4.41, chỉ áp cho bản ghi nạp), còn bản ghi do người dùng tạo bằng giao diện luôn có `CreatedUser` là người đang đăng nhập; yêu cầu với core là CO-6 ở mục 14 của hợp đồng, chờ core xác nhận [CẦN XÁC NHẬN: OQ-M01-009]. Đây là bản ghi thường: quản trị viên sửa, Ngừng sử dụng hoặc xoá được theo các quy tắc chung. | 0.4.0 (XF-01 bước 1); D89 (R6-01-01); DC-07 (ngoại lệ có tên); CO-6 mục 14 hợp đồng 0.4.41 |
| BR-M01-039 | PHẢI | Khi người dùng đổi công tắc `Status` từ true sang false rồi bấm Lưu, hệ thống gọi hàm đếm tham chiếu (DC-12). Đếm lớn hơn 0 thì hệ thống PHẢI hiện cảnh báo "Bản ghi đang được N bản ghi khác sử dụng: [bảng] n; [bảng] n. Ngừng sử dụng chỉ ẩn bản ghi khỏi danh sách chọn khi tạo mới. Xác nhận ngừng sử dụng?" (N là tổng, kèm số theo từng bảng) và chỉ ghi khi người dùng xác nhận; từ chối thì không ghi. Đếm bằng 0 thì không hiện cảnh báo, trừ Quốc tịch đang giữ `Currency` khác trống (BR-M01-052). Cảnh báo không chặn: Ngừng sử dụng luôn được phép sau khi xác nhận. | 0.4.0 (DC-12); D89 (R6-01-04) |
| BR-M01-040 | PHẢI | Danh sách của mỗi chức năng PHẢI phân trang, tìm nhanh, lọc Trạng thái, sắp xếp và đếm tổng ở máy chủ (DC-14): trang mặc định 50 dòng, tối đa 100 dòng mỗi trang, kèm tổng số dòng khớp bộ lọc; yêu cầu quá 100 dòng bị cắt về 100; không có truy vấn trả toàn bộ danh mục. VW-10 áp quy ước này cho danh sách chọn theo chữ của hợp đồng 0.4.41 (mục 3.2, VW-10): trả theo trang (mặc định 50 dòng, tối đa 100 dòng), có tham số từ khoá lọc theo `Code` hoặc `Name` và tham số `Status`; tra theo `Id` không phân trang; module đọc tải thêm khi người dùng cuộn hoặc gõ từ khoá, không tải trước toàn bộ danh mục (OQ-M01-010 đã đóng, mặc định theo D89). | 0.4.0 (DC-14, D31); D89 (R6-01-06); VW-10 hợp đồng 0.4.41 |
| BR-M01-047 | PHẢI | Máy chủ PHẢI kiểm `Code` và `Name` khi thêm và khi sửa, kể cả khi gọi thẳng API, không chỉ ở giao diện. Hệ thống bỏ khoảng trắng đầu và cuối của `Code` và `Name` trước khi kiểm và lưu đúng giá trị đã bỏ khoảng trắng. Giá trị rỗng (kể cả toàn khoảng trắng) thì từ chối với "Mã không được để trống" hoặc "Tên không được để trống". Giá trị dài hơn số ký tự tối đa của chức năng (bảng Trường) thì từ chối với "Mã tối đa [n] ký tự" hoặc "Tên tối đa [n] ký tự" ([n] là số tối đa đó). Độ dài tính sau khi bỏ khoảng trắng. Lỗi hiện ngay dưới đúng trường và không ghi dữ liệu. | D89 (R6-01-03); `00_TongQuan.md` mục 3 |
| BR-M01-048 | PHẢI | `Code` chỉ gồm chữ cái không dấu A đến Z (hoa hoặc thường), chữ số 0 đến 9, dấu gạch dưới và dấu gạch nối; không có khoảng trắng ở giữa. Sai thì từ chối với "Mã chỉ gồm chữ không dấu, chữ số, gạch dưới và gạch nối" ngay dưới trường `Code`, kiểm ở máy chủ như BR-M01-047. `Code` lưu đúng chữ hoa hoặc thường đã nhập; so trùng không phân biệt hoa thường theo BR-M01-002. Mọi `Code` của 47 dòng dữ liệu khởi tạo ở mục 6 đúng tập ký tự này. | D89 (R6-01-03); BR-M01-002 |
| BR-M01-049 | PHẢI | Hệ thống PHẢI có bảng nội bộ `SeedLedger` ghi nhận mỗi dòng dữ liệu khởi tạo đã nạp: tên bảng danh mục (`CatalogTable`), khoá nạp (`SeedKey`, là `Code` của dòng khởi tạo ở mục 6) và thời điểm nạp (`SeededAt`); duy nhất theo (`CatalogTable`, `SeedKey`), so sánh `SeedKey` không phân biệt hoa thường. Tập lệnh ghi một dòng `SeedLedger` khi tạo bản ghi (cùng giao dịch cơ sở dữ liệu với bản ghi) hoặc khi gặp bản ghi cùng `Code` lần đầu (LF-M01-05). Dòng đã có trong `SeedLedger` KHÔNG bao giờ được nạp lại, dù bản ghi đã bị xoá hoặc đã đổi cả `Code` lẫn `Name`. `SeedLedger` KHÔNG có màn hình, KHÔNG công bố qua khung nhìn nào, KHÔNG có `HotelId` và không có bốn cột kiểm toán AUD4; người dùng không sửa hay xoá được dòng của nó bằng giao diện; muốn có lại một dòng khởi tạo đã xoá thì quản trị viên thêm lại bằng chức năng danh mục (BR-M01-005 cho dùng lại `Code`). Thêm bảng là thay đổi cộng thêm (CR-01). | D89 (R6-01-02); CR-10; CR-01 |
| BR-M01-050 | PHẢI | Thứ tự sắp xếp mặc định (OQ-M01-004 đã đóng, mặc định theo D89): danh sách của chức năng (màn quản trị) theo `Id` giảm dần, người dùng đổi bằng tiêu đề cột (LF-M01-01 bước 4); danh sách chọn của VW-10 theo `Name` tăng dần theo bảng so sánh tiếng Việt không phân biệt hoa thường (`Name` duy nhất nên thứ tự xác định); thứ tự này là điều của VW-10 ở hợp đồng 0.4.41 và module đọc không tự sắp lại. | D89 (R6-01-06); BR-M01-004; VW-10 hợp đồng 0.4.41 |

Các luồng chuẩn của module (mỗi luồng là một bảng):

Luồng LF-M01-01: Xem danh sách.

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Người dùng | Mở chức năng | Hệ thống hiện trang đầu của danh sách (50 dòng, BR-M01-040) theo thứ tự sắp xếp mặc định `Id` giảm dần (BR-M01-050) |
| 2 | Người dùng | Nhập chuỗi vào ô tìm nhanh | Danh sách chỉ còn bản ghi có `Code` hoặc `Name` chứa chuỗi nhập |
| 3 | Người dùng | Chọn bộ lọc Trạng thái (Tất cả, Sử dụng, Không sử dụng) | Danh sách chỉ còn bản ghi có `Status` tương ứng |
| 4 | Người dùng | Đổi trang, đổi số dòng (tối đa 100 dòng mỗi trang), hoặc bấm tiêu đề cột | Máy chủ trả lại danh sách theo trang và thứ tự sắp xếp mới, kèm tổng số dòng (BR-M01-040) |

Luồng LF-M01-02: Thêm bản ghi.

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Người dùng | Bấm Thêm mới | Hệ thống mở hộp thoại trống, công tắc Trạng thái bật (BR-M01-009) |
| 2 | Người dùng | Nhập các trường | Biểu tượng hợp lệ báo đủ hoặc thiếu thông tin; nút Lưu khoá khi form chưa hợp lệ |
| 3 | Người dùng | Bấm Lưu | Hệ thống kiểm `Code` và `Name` bắt buộc, độ dài, tập ký tự (BR-M01-047, BR-M01-048) rồi kiểm trùng `Code` và `Name` (BR-M01-002, BR-M01-004) |
| 4 | Hệ thống | Có lỗi hoặc có trùng | Hiện lỗi dưới trường lỗi, giữ nguyên hộp thoại, không ghi (BR-M01-006, BR-M01-047, BR-M01-048) |
| 5 | Hệ thống | Hợp lệ | Ghi bản ghi, điền `CreatedDate` và `CreatedUser` (BR-M01-013), core ghi nhật ký (BR-M01-014) |
| 6 | Hệ thống | Sau khi ghi | Đóng hộp thoại và nạp lại danh sách [CẦN XÁC NHẬN: OQ-M01-005] |

Luồng LF-M01-03: Sửa bản ghi.

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Người dùng | Bấm Sửa trên một dòng | Hệ thống nạp lại bản ghi mới nhất theo `Id` rồi mở hộp thoại; nếu bản ghi không còn thì báo "Dữ liệu không tồn tại" |
| 2 | Người dùng | Đổi trường rồi bấm Lưu | Hệ thống kiểm `Code` và `Name` bắt buộc, độ dài, tập ký tự (BR-M01-047, BR-M01-048) rồi kiểm trùng, loại trừ chính bản ghi này (BR-M01-007) |
| 3 | Hệ thống | Có lỗi hoặc có trùng | Hiện lỗi dưới trường lỗi, không ghi (BR-M01-006, BR-M01-047, BR-M01-048) |
| 4 | Hệ thống | Không lỗi, không trùng và công tắc `Status` đổi từ true sang false | Gọi hàm đếm tham chiếu (DC-12). Đếm bằng 0: sang bước 7, trừ Quốc tịch đang giữ `Currency` khác trống thì hiện cảnh báo chỉ có dòng của BR-M01-052. Đếm lớn hơn 0: hiện cảnh báo nêu tổng số bản ghi tham chiếu và số theo từng bảng (BR-M01-039); Quốc tịch đang giữ `Currency` khác trống có thêm dòng của BR-M01-052 |
| 5 | Người dùng | Xác nhận ở hộp thoại cảnh báo | Sang bước 7 |
| 6 | Người dùng | Từ chối ở hộp thoại cảnh báo | Không ghi, giữ nguyên hộp thoại sửa |
| 7 | Hệ thống | Không trùng và không có cảnh báo, hoặc người dùng đã xác nhận cảnh báo | Ghi bản ghi, điền `UpdatedDate` và `UpdatedUser` (BR-M01-013), core ghi nhật ký (BR-M01-014), đóng hộp thoại và nạp lại danh sách [CẦN XÁC NHẬN: OQ-M01-005] |

Luồng LF-M01-04: Xoá bản ghi.

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Người dùng | Bấm Xoá trong hộp thoại sửa | Hệ thống đếm số bản ghi đang tham chiếu (BR-M01-011) |
| 2 | Hệ thống | Có tham chiếu | Chặn, hiện "Không thể xoá vì đã có N bản ghi khác sử dụng", giữ nguyên bản ghi; người dùng có thể tắt công tắc Trạng thái ở luồng LF-M01-03 |
| 3 | Hệ thống | Không có tham chiếu | Hiện hộp thoại xác nhận xoá (BR-M01-012) |
| 4 | Người dùng | Xác nhận | Xoá thật, core ghi nhật ký (BR-M01-014), đóng hộp thoại, nạp lại danh sách; mã và tên được dùng lại (BR-M01-005) |
| 5 | Người dùng | Từ chối ở hộp thoại xác nhận | Không xoá, giữ nguyên hộp thoại sửa |

Luồng LF-M01-05: Nạp dữ liệu khởi tạo.

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Quản trị viên | Chạy tập lệnh nạp dữ liệu khởi tạo khi cài đặt hệ thống hoặc khi bản nâng cấp bổ sung dòng mới; không có nút trên giao diện | Tập lệnh đọc từng dòng của bảng Dữ liệu khởi tạo ở mục 6 (47 dòng, thứ tự nạp theo từng danh mục) |
| 2 | Hệ thống | Với mỗi dòng, tra `SeedLedger` theo (bảng danh mục, `Code` của dòng khởi tạo), không phân biệt hoa thường (INV-10) | Có trong `SeedLedger`: sang bước 3. Chưa có: sang bước 4 |
| 3 | Hệ thống | Dòng đã có trong `SeedLedger` | Bỏ qua dòng, không tạo bản ghi, không đổi giá trị nào của bản ghi đang có, dù bản ghi đã bị xoá hoặc đã đổi cả `Code` lẫn `Name` (BR-M01-034, BR-M01-049); ghi kết quả "đã có" khi còn bản ghi cùng `Code`, ghi "đã nạp trước đó" khi không còn |
| 4 | Hệ thống | Dòng chưa có trong `SeedLedger`: tìm bản ghi cùng `Code` trong bảng đích, không phân biệt hoa thường (INV-10) | Có bản ghi: ghi `SeedLedger`, bỏ qua dòng, không đổi giá trị nào của bản ghi đã có, ghi kết quả "đã có". Chưa có: sang bước 5 |
| 5 | Hệ thống | Chưa có `Code`: tìm bản ghi cùng `Name` theo BR-M01-004 | Có: bỏ qua dòng, ghi kết quả "trùng tên", KHÔNG ghi `SeedLedger` (BR-M01-035) [CẦN XÁC NHẬN: OQ-M01-014]. Chưa có: sang bước 6 |
| 6 | Hệ thống | Tạo bản ghi với `Status` true, `CreatedDate` là thời điểm nạp, `UpdatedDate` và `UpdatedUser` trống, `CreatedUser` theo BR-M01-036, và ghi `SeedLedger` cùng một giao dịch cơ sở dữ liệu | Ghi kết quả "đã tạo" |
| 7 | Hệ thống | Hết dòng | Trả bảng kết quả từng dòng (đã tạo, đã có, trùng tên, đã nạp trước đó); chạy lại tập lệnh cho cùng kết quả cuối, không tạo bản ghi trùng và không hồi sinh bản ghi đã xoá |

