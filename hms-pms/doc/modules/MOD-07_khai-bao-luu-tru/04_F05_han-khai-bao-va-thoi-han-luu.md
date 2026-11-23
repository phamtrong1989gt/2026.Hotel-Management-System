---
part_of: MOD-07
file: 04_F05_han-khai-bao-va-thoi-han-luu.md
kind: function
function: M07-F05
read_first: 00_index.md
also_read: [01_quy-tac-chung.md, 05_du-lieu.md, 07_nghiem-thu_F05.md]
---
### M07-F05 Hạn khai báo và thời hạn lưu

#### Mục đích
Cho quản trị viên xem và chỉnh hạn khai báo lưu trú, thời gian giữ file xuất (CF-04), thời hạn lưu hồ sơ khai báo (CF-25), ngưỡng tuổi không cần số giấy tờ (CF-47) và bộ chuyển đổi định dạng file của từng khách sạn, và xem số khách theo loại để kiểm cách nhận biết khách trong nước. Khách trong nước nhận biết bằng cờ `IsDomestic` của quốc tịch ở MOD-01, không cấu hình ở đây. Khách sạn chưa chỉnh thì dùng giá trị mặc định của hợp đồng.

#### Tác nhân và tiền điều kiện
Quản trị viên. Phạm vi `per_hotel`: khách sạn đã chọn, chọn rồi không đổi. Tiền điều kiện: người dùng đã đăng nhập qua core và khách sạn thuộc tập được gán (INV-05).

#### Hành động và nút

| Mã hành động | Nút hoặc điều khiển | Mô tả | Điều kiện hiển thị hoặc khoá |
|---|---|---|---|
| M07-F05-VIEW | Bảng bảy tham số (Tên tham số, Giá trị hiện hành, Giá trị mặc định); dòng ghi chú "Giá trị mặc định theo thông lệ, chờ pháp chế xác nhận"; nhãn Đang dùng mặc định; khối Số khách theo loại (khách Việt Nam, khách nước ngoài, chưa xác định loại); danh sách quốc tịch đang có `IsDomestic` true (chỉ đọc) | Xem cấu hình hiện hành của khách sạn đã chọn, số khách theo loại và quốc tịch đang được coi là trong nước | Luôn hiện, chỉ đọc |
| M07-F05-EDIT | Nút Sửa; ô Giờ hạn khách Việt Nam trong ngày; ô Giờ hạn sáng hôm sau; ô Số giờ hạn khách nước ngoài; ô Số giờ giữ file xuất; ô Số năm lưu hồ sơ; ô Ngưỡng tuổi không cần số giấy tờ; ô chọn Bộ chuyển đổi định dạng; nút Lưu | Sửa bảy tham số và lưu cho khách sạn đã chọn | Nút Lưu khoá khi có ô trống, ô ngoài giới hạn, hoặc khi đang xử lý |
| - | Nút Hủy khi sửa | Bỏ thay đổi, quay về chế độ xem | Hiện khi đang sửa |

#### Trường dữ liệu

| Trường | Kiểu | Bắt buộc | Giới hạn | Mặc định | Quy tắc |
|---|---|---|---|---|---|
| `Id` | int, tự tăng | có | - | tự sinh | Không nhập |
| `HotelId` | int, tham chiếu `Hotel.Id` | có | duy nhất trong bảng; không đổi sau khi tạo | khách sạn đã chọn | BR-M07-001, BR-M07-046 |
| `DomesticCutoffTime` | time | có | giờ và phút trong ngày, 00:00 đến 23:59 | 23:00 | BR-M07-047 |
| `DomesticNextDayDeadlineTime` | time | có | giờ và phút trong ngày, 00:00 đến 23:59 | 08:00 | BR-M07-047 |
| `ForeignDeadlineHours` | int | có | 1 đến 72 | 12 | BR-M07-047 |
| `ExportFileRetentionHours` | int | có | 1 đến 24 | 4 | BR-M07-047, BR-M07-048 |
| `RecordRetentionYears` | int | có | 1 đến 30 | 10 | BR-M07-047, BR-M07-048, BR-M07-054, BR-M07-067 |
| `NoIdAgeThreshold` | int | có | 0 đến 18 tuổi; 0 nghĩa là không miễn khách nào | 12 | BR-M07-091, BR-M07-094 |
| `FormatCode` | nvarchar | không | tối đa 50 ký tự; chọn trong các bộ chuyển đổi định dạng đã cài; trống là bộ chuyển đổi mặc định chạy thử | trống | BR-M07-093 |
| `CreatedDate` | datetime2 | có | - | thời điểm tạo hàng | BR-M07-002 |
| `CreatedUser` | int, mã người dùng của core | có | - | người dùng đang đăng nhập | BR-M07-002 |
| `UpdatedDate` | datetime2 | không | - | trống | BR-M07-049 |
| `UpdatedUser` | int, mã người dùng của core | không | - | trống | BR-M07-049 |
| `RequestId` | chuỗi định danh, không lưu | có | duy nhất theo (`HotelId`, `RequestId`) | giao diện sinh khi mở form Hạn khai báo và thời hạn lưu, giữ khi bấm lại Lưu hoặc tải lại (BR-M07-009) | BR-M07-009 |
| `GuestKindVnCount` | int, tính ra, không lưu | không | số khách (mã khách khác nhau) có hồ sơ còn hiệu lực (`IsObsolete` false, `IsPersonalDataCleared` false) mang `GuestKind` 0 | - | BR-M07-069 |
| `GuestKindForeignCount` | int, tính ra, không lưu | không | số khách (mã khách khác nhau) có hồ sơ còn hiệu lực (`IsObsolete` false, `IsPersonalDataCleared` false) mang `GuestKind` 1 | - | BR-M07-069 |
| `GuestKindUnknownCount` | int, tính ra, không lưu | không | số khách (mã khách khác nhau) có hồ sơ còn hiệu lực mang `GuestKind` trống vì VW-10 không trả quốc tịch | - | BR-M07-069 |
| `DomesticNationalitiesView` | danh sách, tính ra, không lưu | không | mã `Code` và tên của quốc tịch có `IsDomestic` true (VW-10, chỉ đọc); sửa cờ ở MOD-01 | - | BR-M07-069 |

#### Quy tắc áp dụng
Quy tắc chung: BR-M07-001, BR-M07-002, BR-M07-003, BR-M07-004, BR-M07-005, BR-M07-006, BR-M07-007, BR-M07-008, BR-M07-009.

| Mã | Từ khoá | Quy tắc | Nguồn |
|---|---|---|---|
| BR-M07-046 | PHẢI | Mỗi khách sạn có tối đa một hàng `StayDeclarationSetting` (`HotelId` duy nhất). Khách sạn chưa có hàng dùng mặc định của CF-04, CF-25 và CF-47 (23:00, 08:00, 12 giờ, 4 giờ, 10 năm, ngưỡng tuổi 12, bộ chuyển đổi mặc định) và màn hình hiện nhãn "Đang dùng mặc định"; hàng được tạo khi Lưu lần đầu. Thiếu cấu hình không làm hỏng dữ liệu đã ghi. | CF-04; CF-25; CR-07 |
| BR-M07-047 | PHẢI | Bảy tham số khi Lưu (hai tham số cuối theo BR-M07-091 và BR-M07-093): `DomesticCutoffTime` và `DomesticNextDayDeadlineTime` là giờ phút trong ngày (00:00 đến 23:59); `ForeignDeadlineHours` là số nguyên từ 1 đến 72; `ExportFileRetentionHours` là số nguyên từ 1 đến 24 (mặc định 4 giờ theo CF-04 và D89; CF-04 cho giữ tối đa 24 giờ nên không cho lớn hơn); `RecordRetentionYears` (CF-25) là số nguyên từ 1 đến 30. Khách trong nước KHÔNG cấu hình ở đây: nhận biết bằng cờ `Nationality.IsDomestic` (BR-M07-015). Giá trị mặc định chờ pháp chế xác nhận. [CẦN XÁC NHẬN: OQ-M07-002] | CF-04; CF-25; GAP-31; mục 14 hợp đồng; PC-6; PC-10; 0.4.0 |
| BR-M07-048 | PHẢI | Đổi `ExportFileRetentionHours` chỉ áp cho lô tạo sau đó; lô đã xuất giữ `FileExpiresAt` đã tính. Đổi ba tham số hạn có hiệu lực ngay cho mọi hồ sơ chưa khai báo vì hạn tính khi truy vấn (BR-M07-041). Đổi `RecordRetentionYears` có hiệu lực ngay cho thẻ Hết thời hạn lưu (BR-M07-054), tác vụ dọn (BR-M07-067) và kiểm "còn bản ghi trong thời hạn lưu" (BR-M07-066), không đổi hồ sơ đã dọn. Đổi cờ `IsDomestic` ở MOD-01 có hiệu lực ngay ở lần truy vấn kế tiếp vì `GuestKind` tính ra (BR-M07-015). | CF-04; CF-25; BR-M07-041; 0.4.0 |
| BR-M07-049 | PHẢI | Mỗi lần Lưu ghi nhật ký thao tác của core kèm giá trị trước và sau của từng tham số, và điền `UpdatedDate`, `UpdatedUser`. | D14; INV-14 |
| BR-M07-069 | PHẢI | M07-F05 hiện ba số tính khi mở màn hình: số khách Việt Nam (`GuestKind` 0), khách nước ngoài (`GuestKind` 1) và khách chưa xác định loại (`GuestKind` trống) trong tập hồ sơ còn hiệu lực của khách sạn đã chọn (`IsObsolete` false, `IsPersonalDataCleared` false, `CustomerId` khác trống; mỗi khách đếm một lần), kèm danh sách quốc tịch đang có `IsDomestic` true (mã và tên, đọc VW-10, chỉ đọc). Mục đích: quản trị viên phát hiện quốc tịch đặt cờ sai, vì khách trong nước bị coi là khách nước ngoài thì hạn là 12 giờ thay vì 23:00 hoặc 08:00. Cờ sửa ở MOD-01; MOD-07 KHÔNG ĐƯỢC ghi cờ này. | VW-10; CF-04; M3-13; M4-14; S4-13; 0.4.0 |
| BR-M07-091 | PHẢI | `NoIdAgeThreshold` (CF-47) là số nguyên từ 0 đến 18, mặc định 12 (đổi từ 14 ở hợp đồng 0.4.46, D93); ngoài khoảng hoặc để trống thì nút Lưu khoá. Giá trị 0 nghĩa là không miễn số giấy tờ cho khách nào theo tuổi. Tham số dùng ở BR-M07-094: khách tick Không có giấy tờ mà tuổi tại ngày đến nhỏ hơn ngưỡng thì không sinh `THIEU_GIAY_TO`. Đổi tham số có hiệu lực với hồ sơ làm mới sau đó, không đổi hồ sơ đã đánh giá. Giá trị 12 chờ pháp chế (PC-2) [CẦN XÁC NHẬN: OQ-M07-007]. | CF-47 (hợp đồng 0.4.46, khoảng 0 đến 18); PC-2; D89; D93; R6-07-01 |
| BR-M07-092 | PHẢI | `DomesticNextDayDeadlineTime` (giờ hạn sáng hôm sau) PHẢI sớm hơn `DomesticCutoffTime` (giờ hạn trong ngày): hai giá trị bằng nhau hoặc giờ hôm sau muộn hơn thì nút Lưu khoá và máy chủ từ chối với "Giờ hạn sáng hôm sau phải sớm hơn giờ hạn trong ngày". Quy tắc này giữ cho hạn của khách Việt Nam đến sau giờ trong ngày (BR-M07-041) không rơi vào cùng ngày hoặc trước mốc đến. | CF-04 (hợp đồng 0.4.41); D89; R6-07-05; BR-M07-041 |
| BR-M07-093 | PHẢI | `FormatCode` chọn trong các bộ chuyển đổi định dạng đã cài (BR-M07-028); giai đoạn 1 chỉ có bộ chuyển đổi mặc định chạy thử, nên danh sách có một giá trị và trống nghĩa là bộ chuyển đổi mặc định. Mã ngoài danh sách bị máy chủ từ chối. Lô xuất tạo sau khi đổi dùng bộ chuyển đổi mới và ghi `FormatCode` vào lô; lô đã xuất giữ `FormatCode` đã dùng (BR-M07-048). Khi có mẫu của cổng (OQ-M07-001), thêm bộ chuyển đổi mới và quản trị viên chọn ở đây, không sửa mã hay dữ liệu tay. | mục 2.3 hợp đồng 0.4.41 (`StayDeclarationSetting.FormatCode`); D89; R6-07-09; BR-M07-028; OQ-M07-001 |

#### Luồng
Luồng riêng (chức năng không dùng luồng chuẩn LF-M07-01, LF-M07-02, LF-M07-03 vì chỉ có một hàng cấu hình cho mỗi khách sạn):

Luồng xem cấu hình.

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Người dùng | Mở chức năng với khách sạn đã chọn | Hệ thống đọc hàng `StayDeclarationSetting` của khách sạn |
| 2 | Hệ thống | Khách sạn có hàng | Hiện giá trị hiện hành và giá trị mặc định cạnh nhau |
| 3 | Hệ thống | Khách sạn chưa có hàng | Hiện giá trị mặc định kèm nhãn "Đang dùng mặc định" (BR-M07-046) |
| 4 | Hệ thống | Tính số khách theo loại và đọc quốc tịch có `IsDomestic` true qua VW-10 | Hiện ba số và danh sách quốc tịch (BR-M07-069) |

Luồng sửa cấu hình.

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Người dùng | Bấm Sửa, đổi các ô | Nút Lưu khoá khi có ô trống hoặc ngoài giới hạn (BR-M07-047) |
| 2 | Người dùng | Bấm Lưu | Lệnh mang `RequestId` mới (BR-M07-009); core kiểm quyền theo mã `M07-F05-EDIT` |
| 3 | Hệ thống | Tạo hàng nếu chưa có, hoặc cập nhật hàng; điền `UpdatedDate`, `UpdatedUser` | Core ghi nhật ký kèm giá trị trước và sau (BR-M07-049) |
| 4 | Hệ thống | Nạp lại màn hình xem | Hạn của hồ sơ chưa khai báo tính theo giá trị mới ở lần truy vấn kế tiếp (BR-M07-048) |

#### Hậu điều kiện
Sau Lưu thành công: khách sạn có đúng một hàng cấu hình với bảy giá trị mới; hạn khai báo của hồ sơ chưa khai báo tính theo giá trị mới; thời hạn lưu mới áp cho thẻ Hết thời hạn lưu và tác vụ dọn; lô xuất tạo sau đó dùng thời gian giữ file mới; lô đã xuất không đổi; core có nhật ký trước và sau.

#### Nghiệm thu
AC-M07-001, AC-M07-002, AC-M07-009, AC-M07-049, AC-M07-050, AC-M07-051, AC-M07-052, AC-M07-059, AC-M07-080, AC-M07-081, AC-M07-120, AC-M07-121, AC-M07-122.

#### Nguồn
Hợp đồng CF-04, GAP-31, CR-07, mục 14 điểm 2 (pháp chế xác nhận hạn khai báo lưu trú); `M12_PhapLyTuanThu.md` mục 1 điểm 2 (khai báo trong thời hạn quy định, nguồn không nêu số). Chức năng này là thiết kế mới để có nơi cấu hình CF-04 và CF-25. Từ 0.4.0: CF-25 (thời hạn lưu hồ sơ khai báo), cờ `Nationality.IsDomestic` thay danh sách mã quốc tịch (VW-10, CF-04), PC-6, PC-10; phiếu dòng M3-13, M4-14, S4-13.

