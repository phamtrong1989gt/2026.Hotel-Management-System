---
part_of: MOD-03
file: 01_quy-tac-chung.md
kind: rules
read_first: 00_index.md
---
## 3. Quy tắc nghiệp vụ chung

Năm quy tắc dưới đây áp dụng cho cả bảy chức năng. Quy tắc riêng của từng chức năng nằm ở khối `Quy tắc áp dụng` của chức năng đó. Nội dung đầy đủ của quy tắc chung chỉ nằm ở bảng này.

| Mã | Từ khoá | Quy tắc | Nguồn |
|---|---|---|---|
| BR-M03-001 | PHẢI | Bốn bảng của module này (`PartnerGroup`, `Partner`, `Customer`, `CustomerChannelConsent`) PHẢI có cột `HotelId` (int, bắt buộc, tham chiếu `Hotel` của MOD-02) bằng khách sạn người dùng đã chọn khi vào chức năng; `HotelId` bất biến sau khi tạo. Mọi chức năng của module PHẢI yêu cầu chọn khách sạn khi mở; khách sạn chọn lúc mở là khách sạn ghi của chức năng và không đổi trong chức năng (ô Khách sạn ở bộ lọc của màn danh sách chỉ đổi khách sạn xem, BR-M03-138). Danh sách, tìm nhanh, khung nhìn VW-09 và VW-18, lệnh CMD-04 và CMD-07 mỗi lần chỉ xử lý bản ghi của một `HotelId`; máy chủ đối chiếu `HotelId` của lệnh hoặc truy vấn với `HotelId` của bản ghi, sai thì từ chối và không ghi. | D75; D13; INV-05; DC-02; thay phần dùng chung của QĐ #1 và `03_KhachHangDoiTac/00_TongQuan.md` mục 2 |
| BR-M03-002 | PHẢI | Mỗi thao tác thêm, sửa, xoá, đổi đồng ý nhận thông báo, ẩn danh hoá (từng khách hoặc theo lô), gộp khách và mỗi lần sao chép hồ sơ khách sinh một dòng nhật ký thao tác do core ghi, mang mã người dùng của core (DC-07) và thời điểm. | D14; INV-14; hợp đồng mục 12; 0.4.0 |
| BR-M03-003 | PHẢI | Mỗi nút ghi hoặc nút nhạy cảm có mã hành động riêng ở mục 2 để core cấu hình quyền theo nút. Giai đoạn 1 luồng phẳng: mọi người dùng có mọi quyền. Ba hành động nhạy cảm `M03-F05-ANONYMIZE`, `M03-F07-MERGE` và `M03-F08-COPY` có mã riêng để core tách quyền khi bật phân quyền (CR-04, CR-13). Mã mới của đợt 0.4.0 khai cách sao quyền: `M03-F07-MERGE` khai `default: deny`; `M03-F05-ANONYMIZE_BATCH` khai `inherit_from` `M03-F05-ANONYMIZE`. | D7; D12; hợp đồng mục 12; CR-13; 0.4.0; D90 |
| BR-M03-136 | PHẢI | Khách và đối tác ở hai khách sạn là hai hồ sơ độc lập: không tự liên kết, không gộp, không chia sẻ. Mọi ràng buộc duy nhất và cảnh báo trùng của module tính trong một `HotelId`. Mọi tham chiếu tới bản ghi của module này PHẢI trỏ tới bản ghi cùng `HotelId` (INV-37): trong module là `Partner.PartnerGroupId`, `CustomerChannelConsent.CustomerId` và `Customer.MergedIntoId`; ở module khác là đối tác, nhóm nguồn khách và khách của đơn, khách trong phòng, bảng giá, hoá đơn, hồ sơ khai báo, khiếu nại, thông báo và kênh bán. MOD-03 kiểm phần trong module lúc ghi, khác khách sạn thì từ chối và không ghi; module khác kiểm phần của mình bằng VW-09 kèm `HotelId`, hồ sơ của khách sạn khác không có trong kết quả. Cách duy nhất đưa thông tin khách sang khách sạn khác là sao chép thành hồ sơ mới độc lập bằng M03-F08 (BR-M03-148). | D75; D77; INV-37; INV-05; XF-29 |
| BR-M03-138 | PHẢI | Ở màn danh sách và tìm của M03-F01, M03-F02 và M03-F03, ô Khách sạn nằm trong bộ lọc và đổi được để xem hồ sơ của khách sạn khác (ngoại lệ có tên của INV-05). Danh sách chọn gồm khách sạn Sử dụng thuộc tập khách sạn người dùng được gán (VW-07, INV-05). Mỗi lần xem một khách sạn, không có tìm gộp nhiều khách sạn. Khi ô Khách sạn khác khách sạn đã chọn lúc mở chức năng thì màn chỉ đọc: khoá mọi nút ghi của màn (Thêm mới, Sửa, Xoá, tra cứu mã số thuế, Lưu, Vẫn tạo mới, Vẫn lưu; riêng nút Sao chép về khách sạn của tôi của M03-F08 vẫn bật khi đã chọn khách, BR-M03-139) và hiện nhãn "Đang xem khách sạn <tên> (chỉ đọc)"; số giấy tờ hiện nguyên văn như ở khách sạn chọn lúc mở; ẩn danh hoá (M03-F05), gộp khách (M03-F07) và đồng ý nhận thông báo (M03-F04) chỉ làm ở khách sạn đã chọn lúc mở, nút mở các chức năng này khoá. Đổi ô Khách sạn không đổi `HotelId` của bản ghi nào và không đổi khách sạn ghi của chức năng (D13, INV-05): lệnh ghi vẫn mang `HotelId` của khách sạn đã chọn lúc mở nên máy chủ từ chối ghi bản ghi của khách sạn đang xem (BR-M03-001); đổi lại về khách sạn đã chọn lúc mở thì các nút ghi bật lại. Tìm nhanh VW-09 của module khác không đổi: chỉ trả hồ sơ của khách sạn người gọi (BR-M03-001, INV-37). | D76; INV-05; INV-37; D13 |

Các luồng chuẩn của module (dùng cho M03-F01, M03-F02, M03-F03; mỗi luồng là một bảng):

Luồng LF-M03-01: Xem danh sách và tìm nhanh.

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Người dùng | Mở chức năng và chọn một khách sạn (khách sạn chọn lúc mở là khách sạn ghi của chức năng, không đổi, BR-M03-001) | Hệ thống hiện trang đầu của danh sách chỉ gồm bản ghi của khách sạn đã chọn, theo thứ tự sắp xếp mặc định [CẦN XÁC NHẬN: OQ-M03-010] |
| 2 | Người dùng | Nhập chuỗi vào ô tìm nhanh | Danh sách chỉ còn bản ghi có cột tìm khớp chuỗi nhập; cột tìm của từng chức năng ghi ở khối Luồng của chức năng đó |
| 3 | Người dùng | Chọn bộ lọc | Danh sách chỉ còn bản ghi thoả mọi bộ lọc đã chọn; bộ lọc của từng chức năng ghi ở bảng Hành động của chức năng đó |
| 4 | Người dùng | Đổi trang, đổi số dòng hoặc bấm tiêu đề cột | Danh sách tải lại theo trang và thứ tự sắp xếp mới |
| 5 | Người dùng | Đổi ô Khách sạn trong bộ lọc (chỉ M03-F01, M03-F02, M03-F03; danh sách chọn gồm khách sạn Sử dụng thuộc tập người dùng được gán, VW-07) | Danh sách tải lại với bản ghi của khách sạn vừa chọn, mỗi lần một khách sạn; khác khách sạn đã chọn lúc mở thì màn chỉ đọc và hiện nhãn "Đang xem khách sạn <tên> (chỉ đọc)"; đổi lại về khách sạn đã chọn lúc mở thì nút ghi bật lại (BR-M03-138) |

Luồng LF-M03-02: Thêm bản ghi.

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Người dùng | Bấm Thêm mới | Hệ thống mở hộp thoại trống; công tắc Trạng thái bật nếu bảng có cột `Status` |
| 2 | Người dùng | Nhập các trường | Biểu tượng hợp lệ báo đủ hoặc thiếu thông tin; nút Lưu khoá khi form chưa hợp lệ |
| 3 | Người dùng | Bấm Lưu | Hệ thống kiểm các quy tắc chặn cứng của chức năng |
| 4 | Hệ thống | Có vi phạm quy tắc chặn cứng | Hiện lỗi ngay dưới đúng trường vi phạm, giữ nguyên hộp thoại, không ghi dữ liệu; khi quy tắc không có thông điệp riêng thì dùng thông điệp chuẩn: "Bắt buộc nhập" cho trường bắt buộc để trống và "Tối đa [N] ký tự" cho trường vượt độ dài ([N] là giới hạn của trường) |
| 5 | Hệ thống | Chức năng có cảnh báo trùng mềm và có hồ sơ trùng trong khách sạn đã chọn | Hiện hộp thoại cảnh báo liệt kê hồ sơ trùng; chỉ ghi khi người dùng chọn Vẫn tạo mới (riêng khách: không có nút Vẫn tạo mới khi trùng cả số giấy tờ và quốc tịch, BR-M03-054) |
| 6 | Hệ thống | Hợp lệ | Ghi bản ghi với `HotelId` của khách sạn đã chọn, điền `CreatedDate` và `CreatedUser`, core ghi nhật ký (BR-M03-002) |
| 7 | Hệ thống | Sau khi ghi | Đóng hộp thoại và nạp lại danh sách [CẦN XÁC NHẬN: OQ-M03-010] |

Luồng LF-M03-03: Sửa bản ghi.

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Người dùng | Bấm Sửa trên một dòng | Hệ thống nạp lại bản ghi mới nhất theo `Id` rồi mở hộp thoại; nếu bản ghi không còn thì báo "Dữ liệu không tồn tại" |
| 2 | Người dùng | Đổi trường rồi bấm Lưu | Hệ thống kiểm các quy tắc chặn cứng của chức năng, loại trừ chính bản ghi đang sửa; riêng sửa khách còn so `UpdatedDate` lúc mở với `UpdatedDate` hiện tại, lệch thì `ERR-STATE` (BR-M03-166) |
| 3 | Hệ thống | Có vi phạm quy tắc chặn cứng | Hiện lỗi dưới đúng trường vi phạm, không ghi dữ liệu |
| 4 | Hệ thống | Chức năng có cảnh báo trùng mềm và có hồ sơ trùng trong cùng khách sạn | Hiện hộp thoại cảnh báo; chỉ ghi khi người dùng chọn Vẫn lưu |
| 5 | Hệ thống | Hợp lệ | Ghi bản ghi, điền `UpdatedDate` và `UpdatedUser`, core ghi nhật ký (BR-M03-002), đóng hộp thoại và nạp lại danh sách [CẦN XÁC NHẬN: OQ-M03-010] |

Luồng LF-M03-04: Xoá bản ghi.

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Người dùng | Bấm Xoá trong hộp thoại sửa | Hệ thống đếm số bản ghi đang tham chiếu; nơi đếm của từng chức năng ghi ở khối Luồng của chức năng đó |
| 2 | Hệ thống | Có tham chiếu | Chặn, hiện "Không thể xoá vì đã có N bản ghi khác sử dụng" (N là số đếm được), giữ nguyên bản ghi |
| 3 | Hệ thống | Không có tham chiếu | Hiện hộp thoại xác nhận xoá |
| 4 | Người dùng | Xác nhận | Xoá thật, core ghi nhật ký (BR-M03-002), đóng hộp thoại, nạp lại danh sách |
| 5 | Người dùng | Từ chối ở hộp thoại xác nhận | Không xoá, giữ nguyên hộp thoại sửa |

