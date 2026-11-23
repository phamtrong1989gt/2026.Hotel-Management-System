---
part_of: MOD-02
file: 04_F12_gan-dich-vu-cau-hinh.md
kind: function
function: M02-F12
read_first: 00_index.md
also_read: [01_quy-tac-chung.md, 05_du-lieu.md, 07_nghiem-thu_F12.md]
---
### M02-F12 Gán dịch vụ cấu hình

#### Mục đích
Chọn dịch vụ đại diện cho các việc hệ thống phải tự ghi tiền: tiền phòng theo ngày, tiền phòng theo giờ, phụ phí đến sớm, phụ phí về muộn, phí huỷ phòng, đền bù cho khách. Thay cho bốn cột `*ServiceId` của `Hotel` bằng bảng `HotelServiceBinding` để thêm cấu hình mới bằng dữ liệu (CF-01).

#### Tác nhân và tiền điều kiện
Quản trị viên. Phạm vi `per_hotel`. Tiền điều kiện: khách sạn đang mở đã có `Id` và đã có ít nhất một dịch vụ `Nature` Revenue đang Sử dụng (M02-F10). Chức năng nằm ở tab 1, mục Gán dịch vụ cấu hình.

#### Hành động và nút

| Mã hành động | Nút hoặc điều khiển | Mô tả | Điều kiện hiển thị hoặc khoá |
|---|---|---|---|
| M02-F12-VIEW | Mục Gán dịch vụ cấu hình ở tab 1 | Xem bảng sáu dòng cố định theo `BindingCode`; mỗi dòng có mã, ý nghĩa, dịch vụ đã gán (tên, `Price`, `TaxRate`, `ServiceCharge`) hoặc "Chưa gán" kèm hậu quả khi thiếu (BR-M02-081); dòng `COMPENSATION` ghi chú chỉ dùng ở chế độ `Normal` (BR-M02-083) | Luôn hiện |
| M02-F12-ADD | Nút Gán trên dòng mã chưa gán; nút Lưu | Chọn dịch vụ cho mã chưa gán và lưu | Lưu khoá khi chưa chọn dịch vụ hoặc đang xử lý |
| M02-F12-EDIT | Nút Đổi trên dòng mã đã gán; nút Lưu | Đổi dịch vụ đã gán cho mã | Lưu khoá khi chưa chọn dịch vụ hoặc đang xử lý |
| M02-F12-DELETE | Nút Bỏ gán trên dòng mã đã gán | Bỏ gán sau khi xác nhận | Khoá khi đang xử lý |
| - | Nút Đóng | Đóng hộp thoại chọn dịch vụ không lưu | Luôn hiện trong hộp thoại |

#### Trường dữ liệu

| Trường | Kiểu | Bắt buộc | Giới hạn | Mặc định | Quy tắc |
|---|---|---|---|---|---|
| `HotelId` | int | có | khoá chính ghép; khách sạn đang mở | khách sạn đang mở | BR-M02-002, BR-M02-078 |
| `BindingCode` | varchar | có | khoá chính ghép; một trong sáu giá trị: `ROOM_DAY`, `ROOM_HOUR`, `EAL_IN`, `EAL_OUT`, `CANCEL_FEE`, `COMPENSATION` | mã của dòng đang thao tác | BR-M02-078, BR-M02-090 |
| `ServiceId` | int, tham chiếu `Service` | có | dịch vụ cùng khách sạn, loại `Nature` 0 (Revenue) và `RequireRoom` true, `Status` true, `BillType` 0 (BR-M02-148), chưa gán cho mã khác của khách sạn (BR-M02-147); với `CANCEL_FEE` và `COMPENSATION` thêm `IsNET` true; không có dịch vụ `IsDiscountTrans` true (BR-M02-142) | - | BR-M02-003, BR-M02-079, BR-M02-080, BR-M02-082, BR-M02-089, BR-M02-147, BR-M02-148 |
| `CreatedDate` | datetime2 | có | cột kiểm toán thêm mới: (OQ-M02-011 đã đóng theo D89) | thời điểm tạo | BR-M02-013 |
| `CreatedUser` | int, mã người dùng của core | có | cột kiểm toán thêm mới | người dùng đang đăng nhập | BR-M02-013 |
| `UpdatedDate` | datetime2 | không | cột kiểm toán thêm mới | trống | BR-M02-013 |
| `UpdatedUser` | int, mã người dùng của core | không | cột kiểm toán thêm mới | trống | BR-M02-013 |

#### Quy tắc áp dụng
Quy tắc chung: BR-M02-001, BR-M02-002, BR-M02-003, BR-M02-004, BR-M02-005, BR-M02-006, BR-M02-007, BR-M02-008, BR-M02-009, BR-M02-010, BR-M02-011, BR-M02-012, BR-M02-013, BR-M02-151, BR-M02-152.

| Mã | Từ khoá | Quy tắc | Nguồn |
|---|---|---|---|
| BR-M02-078 | PHẢI | `BindingCode` là danh mục cố định, chỉ nhận một trong sáu mã: `ROOM_DAY` (tiền phòng theo ngày), `ROOM_HOUR` (tiền phòng theo giờ), `EAL_IN` (phụ phí đến sớm), `EAL_OUT` (phụ phí về muộn), `CANCEL_FEE` (phí huỷ phòng), `COMPENSATION` (đền bù cho khách). Mỗi cặp (`HotelId`, `BindingCode`) có tối đa một dòng, và mỗi cặp (`HotelId`, `ServiceId`) có tối đa một dòng (BR-M02-147). Mã mới chỉ thêm ở cuối danh sách (CR-02); thêm một mã là thay đổi mã nhỏ theo CR-04: thêm một dòng vào bảng sáu dòng cố định của M02-F12-VIEW, vào kiểm tra gán ở BR-M02-079 và BR-M02-089 và vào cột đọc của VW-07; không đổi tên và không bỏ mã cũ. | CF-01; hợp đồng luồng mục 2.3 |
| BR-M02-079 | PHẢI | Với cả sáu mã, dịch vụ được gán PHẢI cùng `HotelId` với khách sạn, thuộc loại dịch vụ có `Nature` 0 (Revenue) và `RequireRoom` true, và có `Status` true. Sai thì từ chối với "Dịch vụ phải thuộc khách sạn này, thuộc loại dịch vụ Revenue và loại đó phải có yêu cầu gắn phòng" và không ghi. Riêng `CANCEL_FEE` và `COMPENSATION` còn phải theo BR-M02-089. Dịch vụ `IsDiscountTrans` true KHÔNG gán được cho cả sáu mã (BR-M02-142): từ chối với "Dịch vụ giảm giá toàn đơn không gán được cho cấu hình [BindingCode]" và không ghi. | XF-01 bước 6; INV-16; M9 mục 2 dòng 6; OQ-M02-004 (đã đóng) |
| BR-M02-080 | PHẢI | Danh sách chọn dịch vụ của cả sáu mã chỉ hiện dịch vụ thoả BR-M02-079, có `IsDiscountTrans` false, có `BillType` 0 (BR-M02-148) và chưa được gán cho mã khác của khách sạn (BR-M02-147; khi đổi gán một mã thì dịch vụ đang gán cho chính mã đó vẫn hiện); với `CANCEL_FEE` và `COMPENSATION` chỉ hiện thêm dịch vụ có `IsNET` true (BR-M02-089). Loại của dịch vụ đang được gán không đổi `RequireRoom` sang false được (BR-M02-058), nên điều kiện này luôn giữ sau khi gán. | XF-01 bước 6; `02_DanhMuc/01_Hotel.md` mục 3.1 (BP-Hotel-01); OQ-M02-004 (đã đóng) |
| BR-M02-081 | PHẢI | Việc gán KHÔNG bắt buộc đủ sáu mã (riêng `ROOM_DAY` là điều kiện bắt buộc duy nhất của kiểm tra sẵn sàng M02-F14, D89). Mã nào chưa gán thì chỉ chặn biến thể hoặc luồng dùng đúng mã đó ở module khác và KHÔNG chặn mã khác (CF-01, CR-07): `ROOM_DAY` chặn tính tiền phòng theo ngày và chặn Check-in phòng-đơn thuê ngày ("Khách sạn chưa cấu hình dịch vụ Tiền phòng theo ngày" kèm lối mở M02-F12; kiểm ở MOD-08 theo GATE-02 khi Check-in, không chặn tạo đơn; D92); `ROOM_HOUR` chặn tiền phòng theo giờ và chặn Check-in phòng-đơn thuê giờ (cùng cách, thông điệp nêu "theo giờ"); `EAL_IN` chặn phụ phí đến sớm; `EAL_OUT` chặn phụ phí về muộn; `CANCEL_FEE` chưa gán thì ô Phí huỷ của hộp thoại Huỷ hoặc NoShow bị khoá và chỉ cho huỷ phòng-đơn khi mọi bill của Folio phòng-đơn bằng 0 (GAP-13); `COMPENSATION` chưa gán thì không ghi được đền bù, cả ở nút Ghi đền bù của Folio lẫn từ khiếu nại (GAP-14, XF-16 bước 2 và 2A). Bảng của M02-F12-VIEW hiện hậu quả này ở từng dòng chưa gán. | CF-01; GAP-13; GAP-14; XF-01 bước 6; XF-06 bước 1; CR-07; GATE-02; D92 |
| BR-M02-082 | PHẢI | Thuế và phí của dịch vụ gán cho `CANCEL_FEE` do kế toán thuế cấu hình, hệ thống KHÔNG có giá trị mặc định. Khi chọn dịch vụ cho `CANCEL_FEE`, hệ thống hiện `TaxRate`, `ServiceCharge` và `IsNET` hiện tại của dịch vụ để người gán xem trước khi Lưu; muốn đổi thì dùng M02-F10-EDIT_PRICING. Dịch vụ gán cho `CANCEL_FEE` là dịch vụ Revenue thường, số tiền nhập là số dương (DC-09); dịch vụ này chỉ chọn được ở hộp thoại Huỷ hoặc NoShow và ở dòng bổ sung của điều chỉnh sau Check-out, MOD-08 lọc nó khỏi màn ghi dịch vụ thường. [CẦN XÁC NHẬN: OQ-M02-006] | CF-01; GAP-17 |
| BR-M02-083 | PHẢI | Dịch vụ gán cho `COMPENSATION` là dịch vụ Revenue có `IsNET` true (BR-M02-089), dùng để ghi giao dịch số lượng âm với lý do bắt buộc (DC-09); việc nhập số lượng âm và lý do thuộc MOD-08 và MOD-13, không thuộc module này. Dịch vụ này chỉ dùng ở chế độ `Normal` của lệnh ghi giao dịch tiền, chỉ ghi tới số khách còn nợ của bill chịu ghi (phần vượt xử lý ngoài hệ thống), không dùng ở chế độ `Adjustment` và không chọn được ở màn ghi dịch vụ thường. | GAP-14; DC-09; XF-16 bước 2; XF-01 bước 6 |
| BR-M02-084 | PHẢI | Đổi hoặc bỏ gán chỉ có hiệu lực cho giao dịch phát sinh sau; giao dịch đã ghi giữ nguyên dịch vụ đã chốt (INV-08). Bỏ gán luôn hiện hộp thoại xác nhận nêu hậu quả của mã theo BR-M02-081. Dịch vụ đang được gán không xoá và không ngừng sử dụng được (BR-M02-070). | INV-08; M9 mục 2 dòng 7 |
| BR-M02-089 | PHẢI | Dịch vụ gán cho `CANCEL_FEE` hoặc `COMPENSATION` PHẢI có `IsNET` true để số tiền nhập bằng `Total` (giá nhập đã gồm thuế và phí). Gán dịch vụ có `IsNET` false cho một trong hai mã này bị từ chối với "Dịch vụ gán cho CANCEL_FEE hoặc COMPENSATION phải bật IsNET để số tiền nhập bằng tổng tiền" và không ghi. Dịch vụ đang được gán cho một trong hai mã này KHÔNG ĐƯỢC đổi `IsNET` sang false ở M02-F10-EDIT_PRICING; báo "Dịch vụ đang được gán cho cấu hình [BindingCode] nên phải giữ IsNET bật". Dịch vụ gán cho `COMPENSATION` chỉ dùng ở chế độ `Normal` của lệnh ghi giao dịch tiền, không dùng ở chế độ `Adjustment`. | XF-01 bước 6; CF-01; DC-04 |
| BR-M02-090 | PHẢI | `BindingCode` là danh mục cố định gồm sáu mã `ROOM_DAY`, `ROOM_HOUR`, `EAL_IN`, `EAL_OUT`, `CANCEL_FEE`, `COMPENSATION`; mã mới chỉ thêm ở cuối, không đổi tên và không bỏ mã cũ (CR-02, CR-03). MOD-08 chép `BindingCode` của dịch vụ vào giao dịch lúc ghi (trống nếu dịch vụ không được gán); vì mỗi dịch vụ chỉ gán cho tối đa một mã (BR-M02-147), `BindingCode` tra từ dịch vụ ra đúng một mã. Đổi gán hoặc bỏ gán ở M02-F12 KHÔNG ĐƯỢC sửa dữ liệu cũ: giao dịch đã ghi giữ `BindingCode` đã chép. | DC-05; hợp đồng luồng mục 2.3 (`Transaction.BindingCode`); CF-01; CR-02 |
| BR-M02-147 | PHẢI | Một dịch vụ chỉ được gán cho tối đa một mã của cùng khách sạn: bảng `HotelServiceBinding` có thêm ràng buộc duy nhất (`HotelId`, `ServiceId`) bên cạnh ràng buộc (`HotelId`, `BindingCode`). Gán dịch vụ đã được gán cho mã khác bị từ chối với "Dịch vụ đang được gán cho cấu hình [BindingCode]" (`BindingCode` là mã đang giữ dịch vụ) và không ghi; máy chủ kiểm lại, danh sách chọn chỉ là gợi ý (BR-M02-080). Đổi gán một mã sang dịch vụ khác giải phóng dịch vụ cũ trong cùng giao dịch; đổi gán sang chính dịch vụ đang gán không đổi gì. Lý do: MOD-08 chép `BindingCode` của giao dịch bằng cách tra từ dịch vụ ra mã (BR-M02-090); một dịch vụ gán cho hai mã làm giá trị chép không xác định, ràng buộc duy nhất của giao dịch tiền phòng theo `BindingCode` có thể chặn nhầm khoản thứ hai và báo cáo nhóm theo `BindingCode` sai. | DC-05; INV-28; XF-20; D89 |
| BR-M02-148 | PHẢI | Dịch vụ gán cho cả sáu mã PHẢI có `BillType` 0 (Default): dịch vụ `BillType` 1 ghi giao dịch theo từng sản phẩm (BR-M02-069) nên không ghi được tiền phòng hoặc phí bằng một dòng. Gán dịch vụ `BillType` 1 bị từ chối với "Dịch vụ gắn sản phẩm không gán được cho cấu hình [BindingCode]" và không ghi; danh sách chọn không hiện dịch vụ `BillType` 1; dịch vụ đang được gán không đổi `BillType` sang 1 được (BR-M02-156). | CF-01; BR-M02-069; XF-01 bước 6; GAP-54 (hợp đồng 0.4.43: dịch vụ gán sáu mã phải có `BillType` 0); D89; D91 |

#### Luồng
LF-M02-01 áp dụng cho M02-F12-VIEW (bảng cố định sáu dòng, không có ô tìm nhanh, không phân trang). LF-M02-02, LF-M02-03, LF-M02-04 KHÔNG áp dụng nguyên văn; gán, đổi và bỏ gán đi theo hai bảng sau.

Luồng riêng của chức năng: Gán hoặc đổi dịch vụ cho một mã.

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Quản trị viên | Mở khách sạn bằng Sửa, vào tab 1, mục Gán dịch vụ cấu hình | Bảng sáu dòng hiện mã, ý nghĩa, dịch vụ đã gán hoặc "Chưa gán" kèm hậu quả (BR-M02-081); riêng `ROOM_DAY` là mã duy nhất mà M02-F14 coi là bắt buộc |
| 2 | Quản trị viên | Bấm Gán trên dòng chưa gán hoặc Đổi trên dòng đã gán | Hộp thoại chọn dịch vụ mở; danh sách theo BR-M02-080 |
| 3 | Quản trị viên | Chọn một dịch vụ | Với `CANCEL_FEE`, hiện `TaxRate`, `ServiceCharge`, `IsNET` của dịch vụ (BR-M02-082) |
| 4 | Quản trị viên | Bấm Lưu | Hệ thống kiểm BR-M02-079; sai thì báo lỗi và không ghi |
| 5 | Hệ thống | Hợp lệ | Ghi hoặc đổi dòng `HotelServiceBinding` kèm `HotelId`; điền cột kiểm toán; core ghi nhật ký (BR-M02-004); đóng hộp thoại và nạp lại bảng |

Luồng riêng của chức năng: Bỏ gán.

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Quản trị viên | Bấm Bỏ gán trên dòng đã gán | Hộp thoại xác nhận nêu hậu quả của mã (BR-M02-081, BR-M02-084) |
| 2 | Quản trị viên | Xác nhận | Xoá dòng `HotelServiceBinding`; core ghi nhật ký; dòng trở về "Chưa gán" |
| 3 | Quản trị viên | Từ chối ở hộp thoại xác nhận | Không bỏ gán |

#### Hậu điều kiện
Sau gán hoặc đổi thành công: dòng `HotelServiceBinding` có `ServiceId` mới; module khác đọc qua VW-07 và dùng cho giao dịch phát sinh sau. Sau bỏ gán thành công: mã trở về "Chưa gán" và biến thể hoặc luồng dùng mã đó bị module khác chặn. Core có nhật ký của thao tác.

#### Nghiệm thu
AC-M02-009, AC-M02-010, AC-M02-011, AC-M02-012, AC-M02-014, AC-M02-017, AC-M02-094, AC-M02-095, AC-M02-096, AC-M02-097, AC-M02-098, AC-M02-099, AC-M02-100, AC-M02-107, AC-M02-108, AC-M02-109, AC-M02-110, AC-M02-153, AC-M02-187, AC-M02-195, AC-M02-196, AC-M02-252.

#### Nguồn
`02_DanhMuc/01_Hotel.md` mục 3.1 (BP-Hotel-01); `DB_CoSoDuLieu.md` Phần B.1 (`Hotel`: bốn cột `*ServiceId` cũ) và Phần D; `M9_QuyTacValidate.md` mục 2 dòng 6 và 7; `M16_OnboardingHotelMoi.md` mục 3 bước 8 và mục 4; `UX_PhanTichManHinh.md` mục 12.2; CF-01, GAP-13, GAP-14, GAP-17, XF-01 bước 6, INV-16, hợp đồng luồng mục 2.3. Khác bản cũ: bốn cột `*ServiceId` của `Hotel` đổi thành bảng `HotelServiceBinding` cộng hai mã mới `CANCEL_FEE` và `COMPENSATION`; nguồn cũ ghi bốn cột này "bắt buộc" nhưng "không nhập được lúc thêm", SRS này cho gán sau và chặn từng biến thể khi thiếu (CF-01). Việc `RequireRoom` true là ràng buộc cứng cho mọi mã gán đã được hợp đồng 0.3.5 chốt ở XF-01 bước 6 (OQ-M02-004 đã đóng).

