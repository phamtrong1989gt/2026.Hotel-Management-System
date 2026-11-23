---
part_of: MOD-03
file: 04_F02_doi-tac.md
kind: function
function: M03-F02
read_first: 00_index.md
also_read: [01_quy-tac-chung.md, 05_du-lieu.md, 07_nghiem-thu_F02.md]
---
### M03-F02 Đối tác

#### Mục đích
Quản lý đối tác của một khách sạn: bên đặt hoặc bên chịu trách nhiệm giá (doanh nghiệp, đại lý, OTA, hoặc một cá nhân khách quen), kèm đối tác mặc định "Khách lẻ" của khách sạn đó. Mỗi đối tác thuộc đúng một nhóm nguồn khách, nhóm này là chính sách giá mặc định của đơn; đối tác KHÔNG phải người ở phòng (đó là khách hàng ở M03-F03).

#### Tác nhân và tiền điều kiện
Lễ tân, Kế toán, Quản trị viên. Phạm vi `per_hotel`: người dùng chọn một khách sạn khi vào chức năng, chọn rồi không đổi (D13); danh sách chọn lấy khách sạn Sử dụng của MOD-02 (VW-07). Riêng bộ lọc của màn danh sách và tìm có ô Khách sạn để xem hồ sơ của khách sạn khác ở chế độ chỉ đọc; khách sạn chọn lúc mở vẫn là khách sạn ghi (BR-M03-138). Tiền điều kiện: người dùng đã đăng nhập qua core; khách sạn đã chọn có ít nhất một nhóm nguồn khách đang Sử dụng (M03-F01) để chọn.

#### Hành động và nút

| Mã hành động | Nút hoặc điều khiển | Mô tả | Điều kiện hiển thị hoặc khoá |
|---|---|---|---|
| M03-F02-VIEW | Ô tìm nhanh; ô Khách sạn (bộ lọc, BR-M03-138); bộ lọc Trạng thái (Tất cả, Sử dụng, Không sử dụng); phân trang; tiêu đề cột; dải cảnh báo chưa có đối tác mặc định (BR-M03-172) | Xem, tìm, lọc, sắp xếp danh sách đối tác của khách sạn đang xem (mặc định là khách sạn đã chọn lúc mở; đổi ô Khách sạn để xem khách sạn khác ở chế độ chỉ đọc, BR-M03-138); cột: tên nhóm nguồn khách, `Code` và `TaxCode` (chung một ô), `Name`, `Phone`, `Email`, `Address`, `Status`; ô tìm nhanh khớp `Code`, `Name`, `TaxCode`, `Email`, `Phone`, `Address`; KHÔNG có bộ lọc theo nhóm nguồn khách dù cột nhóm có hiện [CẦN XÁC NHẬN: OQ-M03-002] | Luôn hiện |
| M03-F02-ADD | Nút Thêm mới; nút Lưu khi thêm; nút Vẫn tạo mới trong hộp thoại cảnh báo trùng | Thêm đối tác; nút Vẫn tạo mới ghi đối tác dù đã có đối tác trùng | Lưu khoá khi form chưa hợp lệ hoặc đang xử lý; nút Vẫn tạo mới chỉ hiện khi có đối tác trùng; khoá khi màn chỉ đọc (BR-M03-138) |
| - | Nút Dùng đối tác này trong hộp thoại cảnh báo trùng khi thêm | Huỷ việc thêm, đóng hộp thoại, không ghi | Chỉ hiện khi có đối tác trùng lúc thêm |
| M03-F02-EDIT | Nút Sửa trên dòng; nút Lưu khi sửa; công tắc Trạng thái; nút Vẫn lưu trong hộp thoại cảnh báo trùng khi sửa | Sửa đối tác, đổi nhóm nguồn khách, đổi trạng thái | Lưu khoá khi form chưa hợp lệ hoặc đang xử lý; công tắc Trạng thái khoá với đối tác mặc định (BR-M03-036); khoá khi màn chỉ đọc (BR-M03-138) |
| - | Nút Quay lại trong hộp thoại cảnh báo trùng khi sửa | Không ghi, quay về form sửa | Chỉ hiện khi có đối tác trùng lúc sửa |
| M03-F02-LOOKUP_TAX | Nút tìm (biểu tượng kính lúp) cạnh ô `TaxCode` | Tra cứu doanh nghiệp theo mã số thuế và tự điền `Name`, `Address` | Chỉ bật khi ô `TaxCode` có giá trị; không tự gọi khi rời ô; khoá khi màn chỉ đọc (BR-M03-138) |
| M03-F02-DELETE | Nút Xoá trong hộp thoại sửa | Xoá đối tác chưa được tham chiếu | Chỉ hiện khi sửa; khoá khi đang xử lý; ẩn với đối tác mặc định; chặn khi có tham chiếu (BR-M03-033); khoá khi màn chỉ đọc (BR-M03-138) |
| - | Nút Đóng | Đóng hộp thoại không lưu | Luôn hiện trong hộp thoại |
| - | Biểu tượng hợp lệ | Báo đã nhập đủ hoặc chưa đủ thông tin | Luôn hiện trong hộp thoại |

#### Trường dữ liệu

| Trường | Kiểu | Bắt buộc | Giới hạn | Mặc định | Quy tắc |
|---|---|---|---|---|---|
| `Id` | int, tự tăng | có | - | tự sinh | Không nhập |
| `HotelId` | int, tham chiếu `Hotel` | có | khách sạn đã chọn, không đổi sau khi tạo | khách sạn đã chọn | BR-M03-001 |
| `PartnerGroupId` | int, tham chiếu `PartnerGroup` | có | chỉ nhóm `Status` true và cùng `HotelId`; chọn đầu tiên | - | BR-M03-017, BR-M03-030 |
| `Code` | nvarchar | có | tối đa 50 ký tự | - | BR-M03-018, BR-M03-019 |
| `Name` | nvarchar | có | tối đa 200 ký tự | - | BR-M03-020, BR-M03-021, BR-M03-022, BR-M03-024, BR-M03-028 |
| `TaxCode` | nvarchar | không | tối đa 20 ký tự (bằng giới hạn người mua của hoá đơn); cảnh báo mềm khi không đủ 10 hoặc 13 chữ số | - | BR-M03-022, BR-M03-025, BR-M03-027, BR-M03-038, BR-M03-170, BR-M03-171 |
| `Phone` | nvarchar | không | tối đa 20 ký tự | - | BR-M03-022, BR-M03-025 |
| `Email` | nvarchar | không | tối đa 100 ký tự | - | BR-M03-025, BR-M03-026 |
| `Address` | nvarchar | không | tối đa 200 ký tự [CẦN XÁC NHẬN: OQ-M03-007] | - | BR-M03-025, BR-M03-028, BR-M03-171 |
| `IsDefault` | bit | có | true hoặc false | false | BR-M03-035, BR-M03-036; cột theo mục 2.3 của hợp đồng, không nhập trên form |
| `Status` | bit | có | true hoặc false | true | BR-M03-031, BR-M03-032 |
| `CreatedDate` | datetime2 | có | - | thời điểm tạo | BR-M03-039 |
| `CreatedUser` | int, mã người dùng của core | có | - | người dùng đang đăng nhập | BR-M03-039 |
| `UpdatedDate` | datetime2 | không | - | trống | BR-M03-039 |
| `UpdatedUser` | int, mã người dùng của core | không | - | trống | BR-M03-039 |

#### Quy tắc áp dụng
Quy tắc chung: BR-M03-001, BR-M03-002, BR-M03-003, BR-M03-136, BR-M03-138.

| Mã | Từ khoá | Quy tắc | Nguồn |
|---|---|---|---|
| BR-M03-017 | PHẢI | `PartnerGroupId` là trường bắt buộc và là trường chọn đầu tiên khi thêm. Mỗi đối tác thuộc đúng một nhóm nguồn khách; không tạo được đối tác rời. Danh sách chọn chỉ có nhóm đang Sử dụng của khách sạn đã chọn; máy chủ từ chối `PartnerGroupId` của khách sạn khác và không ghi (BR-M03-136). | `02_Partner.md` mục 3; M9 §3 dòng 4; INV-37 |
| BR-M03-018 | PHẢI | `Code` là trường bắt buộc, tối đa 50 ký tự. | `02_Partner.md` mục 3 |
| BR-M03-019 | PHẢI | `Code` duy nhất vĩnh viễn trong một khách sạn (cùng `HotelId`), chặn cứng, kể cả với đối tác đã Ngừng sử dụng; so sánh không phân biệt hoa thường, sau khi bỏ khoảng trắng đầu và cuối. Trùng thì từ chối lưu, hiện lỗi "Mã đã tồn tại" dưới trường `Code` và không ghi dữ liệu. Khi sửa, kiểm tra loại trừ chính đối tác đang sửa và `Code` không bị khoá. | DB Phần C Nguyên tắc 1; INV-10; M9 §2 dòng 1; M15 test 3 |
| BR-M03-020 | PHẢI | `Name` là trường bắt buộc, tối đa 200 ký tự. | `02_Partner.md` mục 3 |
| BR-M03-021 | KHÔNG ĐƯỢC | `Name` KHÔNG bị chặn cứng khi trùng. Đối tác là thực thể CRM: hai chi nhánh cùng tên hoặc hai cá nhân trùng tên là hợp lệ. Trùng `Name` chỉ gây cảnh báo mềm. | `02_Partner.md` mục 3, mục 5; M9 §3 dòng 6; INV-10 |
| BR-M03-022 | PHẢI | Khi thêm đối tác, hệ thống tìm đối tác khác (kể cả đã Ngừng sử dụng) có `Name` trùng (không phân biệt hoa thường, bỏ khoảng trắng đầu và cuối), hoặc `TaxCode` trùng (khi có nhập), hoặc `Phone` trùng (khi có nhập); khớp một trong ba là đủ. Phạm vi một khách sạn: chỉ so với đối tác cùng `HotelId`. [CẦN XÁC NHẬN: OQ-M03-005] | QĐ #29 mở rộng; M9 §3 dòng 7 |
| BR-M03-023 | PHẢI | Khi có đối tác trùng lúc thêm, hệ thống hiện hộp thoại cảnh báo liệt kê từng đối tác trùng (`Code`, `Name`, `TaxCode`, `Phone`, `CreatedDate`) và hai nút: Dùng đối tác này (huỷ việc thêm, không ghi) và Vẫn tạo mới (ghi đối tác mới). Cảnh báo KHÔNG tự chặn: ghi hay không chỉ theo nút người dùng chọn. | QĐ #29; `02_Partner.md` mục 3 (nút lấy theo cơ chế của `Customer`) |
| BR-M03-024 | PHẢI | Khi sửa đối tác, hệ thống chỉ kiểm trùng mềm khi `Name`, `TaxCode` hoặc `Phone` đã đổi so với giá trị đang lưu, và loại trừ chính đối tác đang sửa. Có trùng thì hiện hộp thoại cảnh báo với hai nút: Vẫn lưu (ghi) và Quay lại (không ghi, giữ form). [CẦN XÁC NHẬN: OQ-M03-005] | `02_Partner.md` mục 3 |
| BR-M03-025 | PHẢI | `TaxCode` không bắt buộc, tối đa 20 ký tự (BR-M03-170). `Phone` không bắt buộc, tối đa 20 ký tự. `Email` không bắt buộc, tối đa 100 ký tự. `Address` không bắt buộc, tối đa 200 ký tự. [CẦN XÁC NHẬN: OQ-M03-007] | DB Phần B.2 (`Partner`); `02_Partner.md` mục 5 |
| BR-M03-026 | PHẢI | Khi `Email` có nhập, giá trị PHẢI có dạng địa chỉ email: cùng định nghĩa với khách (BR-M03-046) và với MOD-14, độ dài tối đa 100 ký tự: đúng một ký tự `@`, phần trước và phần sau `@` không rỗng, phần sau `@` có ít nhất một dấu chấm và không bắt đầu hoặc kết thúc bằng dấu chấm; sai dạng thì nút Lưu khoá và máy chủ từ chối với "Email không hợp lệ". Đối tác đã có từ trước với `Email` sai dạng được xử lý như khách (BR-M03-046): cảnh báo khi mở sửa, lưu được khi `Email` không đổi, chặn khi đổi sang giá trị sai dạng. [CẦN XÁC NHẬN: OQ-M03-011] | `03_Customer.md` mục 5 (áp dụng cho đối tác theo cùng cách); định nghĩa email của MOD-14 |
| BR-M03-027 | PHẢI | Nút tra cứu mã số thuế chỉ bật khi ô `TaxCode` có giá trị; hệ thống KHÔNG tự gọi tra cứu khi người dùng rời ô. `TaxCode` không bắt buộc vì đối tác có thể là cá nhân: đối tác loại cá nhân (không có `TaxCode`, ví dụ khách quen hoặc khách bỏ đi còn nợ) là đối tác hợp lệ và được tạo từ hồ sơ khách ở M03-F03 (BR-M03-183, D93). | `02_Partner.md` BP-05; D93 |
| BR-M03-028 | PHẢI | Khi tra cứu tìm thấy đơn vị, hệ thống ghi đè `Name` và `Address` bằng dữ liệu trả về (cắt về giới hạn độ dài của từng trường) và hiện thông báo "Tìm thấy đơn vị {tên}", với {tên} là tên đơn vị tìm được. Ghi đè thẳng là hành vi cũ. [CẦN XÁC NHẬN: OQ-M03-006] | `02_Partner.md` BP-05 |
| BR-M03-029 | PHẢI | Khi tra cứu không tìm thấy hoặc dịch vụ ngoài lỗi, hệ thống KHÔNG chặn: hiện thông báo "Không tra cứu được mã số thuế, vui lòng nhập tay" và giữ nguyên form. Sau tra cứu, `Name` và `Address` vẫn sửa tay được. | `02_Partner.md` BP-05 |
| BR-M03-030 | PHẢI | Đổi `PartnerGroupId` của đối tác KHÔNG hồi tố các `Reservation` đã có: đơn lưu `PartnerGroupId` riêng và giữ nguyên. Nhóm mới chỉ áp cho đơn tạo hoặc sửa từ lúc đổi. | `02_Partner.md` mục 3; DB Phần C Nguyên tắc 6 |
| BR-M03-031 | PHẢI | `Status` mặc định `true` (Sử dụng) khi thêm. [CẦN XÁC NHẬN: OQ-M03-002] | `02_Partner.md` (nguồn không nêu mặc định) |
| BR-M03-032 | PHẢI | Đối tác `Status=false` (Ngừng sử dụng) bị ẩn khỏi danh sách chọn đối tác khi tạo đơn mới và vẫn hiển thị đúng ở đơn và báo cáo cũ. | DB Phần C Nguyên tắc 1 |
| BR-M03-033 | PHẢI | Trước khi cho nút Xoá hoạt động, hệ thống đếm số `Reservation` đang tham chiếu đối tác (cột `PartnerId`). Có tham chiếu thì chặn xoá, hiện "Không thể xoá vì đã có N bản ghi khác sử dụng" (N là số đếm được) và chỉ cho chuyển sang Ngừng sử dụng. Đối tác đã có đơn hầu như luôn bị chặn; Xoá chỉ dùng cho đối tác tạo nhầm chưa từng dùng. | `02_Partner.md` mục 3; DB Phần D; M9 §3 dòng 2 |
| BR-M03-034 | PHẢI | Khi không có tham chiếu, Xoá là xoá thật và luôn hiện hộp thoại xác nhận trước khi xoá. | `02_Partner.md` mục 3 |
| BR-M03-035 | PHẢI | Mỗi khách sạn có tối đa một đối tác mặc định "Khách lẻ" (cột `IsDefault` true; mọi đối tác khác của khách sạn đó `IsDefault` false) và sau khi được tạo thì luôn có đúng một. Hệ thống không tự tạo đối tác này khi khách sạn mới được tạo: quản trị viên tạo tay nhóm nguồn khách "Khách lẻ" rồi đối tác "Khách lẻ" theo bộ đề xuất ở mục 5 (XF-01 bước 7, D75); khi tạo đối tác có `Code` "KHACH_LE" ở khách sạn chưa có đối tác mặc định, hệ thống đặt `IsDefault` true; so sánh `Code` với "KHACH_LE" theo cùng cách của BR-M03-019 (không phân biệt hoa thường, bỏ khoảng trắng đầu và cuối), nên `Code` " Khach_le " cũng được đặt `IsDefault` true [CẦN XÁC NHẬN: OQ-M03-035]. Không có đối tác thì không tạo được đơn (XF-01 bước 7). Chức năng KHÔNG cho bật `IsDefault` bằng đường nào khác. VW-09 công bố cột `IsDefault` để MOD-08 nhận biết đơn có đối tác khác Khách lẻ hay không (GATE-09). | XF-01 bước 7; GATE-09; hợp đồng mục 2.3; M16 mục 3 bước 10; OQ-M03-004 đã đóng; D75 |
| BR-M03-036 | KHÔNG ĐƯỢC | Đối tác mặc định KHÔNG ĐƯỢC bị xoá và KHÔNG ĐƯỢC chuyển sang Ngừng sử dụng; `Name`, `Phone`, `Email`, `Address`, `TaxCode` của đối tác này vẫn sửa được. | XF-01 bước 7; hợp đồng mục 2.3; OQ-M03-004 đã đóng |
| BR-M03-037 | PHẢI | Với module khác tìm nhanh đối tác (VW-09, truy vấn bắt buộc kèm `HotelId`, thiếu thì từ chối), hệ thống trả tối đa 20 đối tác đầu của khách sạn đó có `Status` true, khớp chuỗi nhập ở `Code`, `Name`, `Email`, `Phone` hoặc `Address`; mỗi dòng kèm `PartnerGroupId`, tên nhóm, `TaxCode`, `IsDefault`. [CẦN XÁC NHẬN: OQ-M03-010] | `00_TongQuan.md` mục 4.1; BP-04 |
| BR-M03-038 | PHẢI | Khi MOD-09 dùng đối tác cùng khách sạn làm người mua hoá đơn (XF-14 bước 2, INV-37), VW-09 công bố `Name`, `TaxCode`, `Address`, `Email`, `Phone` của đối tác để MOD-09 chép snapshot; đổi đối tác sau đó không đổi hoá đơn đã lập. Độ dài `TaxCode` tối đa 20 ký tự, bằng trường người mua của hoá đơn (BR-M03-170). | XF-14 bước 2; DB Phần B.7 (`EInvoice`); `00_TongQuan.md` mục 4.3 |
| BR-M03-039 | PHẢI | `CreatedDate` và `CreatedUser` tự điền khi tạo. `UpdatedDate` và `UpdatedUser` để trống cho tới lần sửa đầu tiên, từ đó tự điền ở mỗi lần sửa. Người dùng không nhập bốn trường này. | DB quy ước audit (AUD4) |
| BR-M03-170 | PHẢI | `TaxCode` của đối tác tối đa 20 ký tự (mã số thuế Việt Nam tối đa 14 ký tự), bằng giới hạn trường người mua của hoá đơn (`BuyerTaxCode` của MOD-09) để lỗi độ dài không còn lộ muộn ở ngày lập hoá đơn; quá 20 ký tự thì nút Lưu khoá và máy chủ từ chối (OQ-M03-007 đã đóng phần `TaxCode` theo D89). | D89; R6-03-06; XF-14 bước 2 |
| BR-M03-171 | PHẢI | Khi lưu (thêm hoặc sửa) đối tác không phải đối tác mặc định (`IsDefault` false): thiếu `TaxCode` hoặc thiếu `Address` (sau khi cắt khoảng trắng đầu và cuối) thì dưới ô thiếu hiện cảnh báo mềm "Sẽ phải nhập tay khi lập hoá đơn"; `TaxCode` có nhập mà không gồm đúng 10 hoặc đúng 13 chữ số (bỏ khoảng trắng và dấu gạch nối khi đếm) thì dưới ô `TaxCode` hiện cảnh báo mềm "Mã số thuế không đủ 10 hoặc 13 chữ số, hãy kiểm tra". Cảnh báo KHÔNG chặn Lưu và không cần xác nhận thêm. Không buộc ở lớp lưu vì đối tác có thể là cá nhân quen không cần hoá đơn công ty; hoá đơn buộc mã số thuế và địa chỉ khi người mua là đối tác (MOD-09, D88). OQ-M03-044 đã đóng theo D89 (mức mềm). | D89; R6-03-06; D88; KT-7 |
| BR-M03-172 | PHẢI | Khi khách sạn đang xem chưa có đối tác mặc định (không có đối tác `IsDefault` true), màn danh sách M03-F02 hiện dải cảnh báo "Khách sạn chưa có đối tác mặc định Khách lẻ: chưa tạo được đơn. Hãy tạo đối tác có mã KHACH_LE (BR-M03-035)"; dải ẩn khi đã có đối tác mặc định. Dải hiện cả khi màn chỉ đọc (BR-M03-138) nhưng khi đó không kèm lối tạo. Dải chỉ nhắc, không chặn thao tác nào. | D89; R6-03-11; BR-M03-035; XF-01 bước 7 |
| BR-M03-173 | PHẢI | VW-09 dạng đối tác ngoài tìm nhanh (BR-M03-037): (1) liệt kê mọi đối tác của khách sạn kể cả `Status` false, phân trang ở máy chủ (trang mặc định 50 dòng, tối đa 100, DC-14), mỗi dòng mang `Status`; (2) tra một đối tác theo `Id` kèm `HotelId`, kể cả `Status` false, để module khác hiện đúng tên đối tác ở đơn và báo cáo cũ (BR-M03-032); mã không thuộc khách sạn trả "Dữ liệu không tồn tại". Cả hai dạng chỉ công bố nhóm cột (a) của đối tác (BR-M03-071). | D89; T21; VW-09; DC-14 |

Giao diện cũ có ô `Note` cho đối tác nhưng từ điển dữ liệu không có cột `Note`; module này không có trường `Note` cho đối tác [CẦN XÁC NHẬN: OQ-M03-001].

#### Luồng
Áp dụng LF-M03-01, LF-M03-02, LF-M03-03, LF-M03-04. Các bước khác biệt:

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Người dùng | LF-M03-01 bước 2: nhập chuỗi vào ô tìm nhanh | Danh sách còn đối tác có `Code`, `Name`, `TaxCode`, `Email`, `Phone` hoặc `Address` chứa chuỗi nhập |
| 2 | Người dùng | LF-M03-01 bước 3: chọn bộ lọc Trạng thái | Danh sách còn đối tác có `Status` tương ứng; không có bộ lọc theo nhóm nguồn khách |
| 3 | Hệ thống | LF-M03-02 bước 3: kiểm bắt buộc và độ dài | Kiểm `PartnerGroupId`, `Code`, `Name` (BR-M03-017, BR-M03-018, BR-M03-020) và trùng `Code` chặn cứng (BR-M03-019) |
| 4 | Hệ thống | LF-M03-02 bước 5: cảnh báo trùng mềm | Hộp thoại cảnh báo với nút Dùng đối tác này và Vẫn tạo mới (BR-M03-022, BR-M03-023) |
| 5 | Hệ thống | LF-M03-03 bước 4: cảnh báo trùng mềm khi sửa | Chỉ khi `Name`, `TaxCode` hoặc `Phone` đổi; nút Vẫn lưu và Quay lại (BR-M03-024) |
| 6 | Hệ thống | LF-M03-04 bước 1: đếm tham chiếu | Đếm `Reservation` có `PartnerId` bằng `Id` đối tác (BR-M03-033) |
| 7 | Người dùng | LF-M03-01 bước 5: đổi ô Khách sạn trong bộ lọc | Danh sách đối tác của khách sạn vừa chọn; khác khách sạn đã chọn lúc mở thì chỉ đọc, hiện nhãn "Đang xem khách sạn <tên> (chỉ đọc)" và khoá nút ghi, kể cả nút tra cứu mã số thuế (BR-M03-138) |

Luồng tra cứu theo mã số thuế (BP-05), chạy khi người dùng bấm nút tìm cạnh ô `TaxCode` trong hộp thoại thêm hoặc sửa:

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Người dùng | Nhập `TaxCode` | Nút tìm bật khi ô có giá trị (BR-M03-027) |
| 2 | Người dùng | Bấm nút tìm | Hệ thống gọi dịch vụ tra cứu doanh nghiệp theo mã số thuế (dịch vụ ngoài hệ thống) |
| 3 | Hệ thống | Dịch vụ trả đơn vị | Ghi đè `Name` và `Address`, hiện "Tìm thấy đơn vị {tên}" (BR-M03-028) |
| 4 | Hệ thống | Không tìm thấy hoặc dịch vụ lỗi | Hiện thông báo, không chặn, giữ form để nhập tay (BR-M03-029) |
| 5 | Người dùng | Sửa tay `Name`, `Address` nếu cần | Trường không bị khoá sau tra cứu |

Luồng tìm nhanh đối tác cho module khác (VW-09; MOD-06 dùng ở bước chọn đối tác của XF-02 và XF-21):

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | MOD-06 | Người dùng gõ chuỗi vào ô chọn đối tác, MOD-06 chờ sau lần gõ cuối rồi gọi truy vấn của VW-09 kèm `HotelId` của đơn [CẦN XÁC NHẬN: OQ-M03-010] | MOD-03 nhận chuỗi và `HotelId` |
| 2 | MOD-03 | Tìm đối tác `Status` true cùng `HotelId` khớp chuỗi (BR-M03-037) | Trả tối đa 20 đối tác đầu, mỗi dòng kèm `PartnerGroupId`, tên nhóm, `TaxCode`, `IsDefault` |
| 3 | MOD-06 | Người dùng chọn một đối tác | MOD-06 điền nhóm nguồn khách của đơn bằng `PartnerGroupId` của đối tác; việc đổi tay nhóm cho riêng đơn thuộc MOD-06 (BP-04) |

#### Hậu điều kiện
Sau thêm hoặc sửa thành công: đối tác có trong danh sách với giá trị vừa lưu; đối tác đang Sử dụng xuất hiện ở tìm nhanh của VW-09 của cùng khách sạn; đơn cũ giữ nguyên nhóm nguồn khách đã lưu. Sau xoá thành công: đối tác không còn; mã dùng lại được. Khách sạn đã có đối tác mặc định thì luôn còn đúng một. Core có nhật ký của thao tác.

#### Nghiệm thu
AC-M03-001, AC-M03-002, AC-M03-003, AC-M03-014, AC-M03-015, AC-M03-016, AC-M03-017, AC-M03-018, AC-M03-019, AC-M03-020, AC-M03-021, AC-M03-022, AC-M03-023, AC-M03-024, AC-M03-025, AC-M03-026, AC-M03-027, AC-M03-028, AC-M03-029, AC-M03-128, AC-M03-136, AC-M03-175, AC-M03-176, AC-M03-177, AC-M03-178, AC-M03-183, AC-M03-191.

#### Nguồn
`03_KhachHangDoiTac/02_Partner.md` (BP-04, BP-05); `03_KhachHangDoiTac/00_TongQuan.md` mục 4.1 và 4.3; DB Phần B.2 (`Partner`), Phần C và Phần D; M9 §2 dòng 1 và ghi chú lệch về `Partner.Name`, §3 dòng 2, 4, 6, 7; `UX_PhanTichManHinh` mục 17 và mục 2 (chọn đối tác khi tạo đơn); QĐ #29 mở rộng; QĐ #1; D75; D76; M16 mục 2 và mục 3 bước 10; hợp đồng XF-01 bước 7, XF-14 bước 2, GATE-09.

