---
part_of: MOD-10
file: 04_F06_nguong-chenh-lech-va-tham-so-kiem-soat.md
kind: function
function: M10-F06
read_first: 00_index.md
also_read: [01_quy-tac-chung.md, 05_du-lieu.md, 07_nghiem-thu_F06.md]
---

> **Điều chỉnh sau SRS — decisions Shift #49 (2026-12-12).** Công tắc CF-44 «Dùng một két chung» (`ShiftSetting.SharedCashDrawer`) MẶC ĐỊNH BẬT khi khách sạn chưa lưu «Tham số ca» (trước đó Tắt): cả khách sạn chỉ một ca mở tại một thời điểm, người khác không mở được ca nên không ghi được tiền mặt; số bàn giao theo ca Closed gần nhất của khách sạn. Dòng `ShiftSetting` đã lưu giữ đúng giá trị đã chọn; khách sạn cần hai ca chồng giờ thì tắt CF-44. Mọi dòng bên dưới ghi «CF-44 mặc định Tắt» hoặc «chưa có dòng thì Tắt» hiểu theo điều chỉnh này; quy tắc hiện hành ở `_contracts/_architecture/features/F-10-06` (R-10-06-8) và F-10-01 (R-10-01-9).

> **Điều chỉnh sau SRS — decisions Shift #47 (2026-12-12).** Theo mô hình OPERA «đóng hết ca rồi mới sang ngày»: CF-24 (`AllowOtherShiftCarryOver`) đã BỎ khỏi «Tham số ca»; Đóng ngày luôn CHẶN khi còn ca đang mở — ca của người khác là `CA_CON_MO` (NA-08), ca của chính người đóng ngày là `CA_CUA_MINH_CON_MO` (NA-14), cả hai mức Chặn, không còn Cảnh báo «kéo qua ngày mới» và không còn điều kiện quá `MaxShiftHours` giờ. Mọi dòng bên dưới nhắc CF-24, «kéo qua ngày mới» hoặc NA-14 mức Cảnh báo hiểu theo điều chỉnh này; quy tắc hiện hành ở `_contracts/_architecture/features/F-10-07` (R-10-07-24, 25, 31) và F-10-06 (R-10-06-7). «Tham số ca» còn năm giá trị: CF-05, CF-19, CF-20, CF-44, CF-45.
### M10-F06 Ngưỡng chênh lệch và tham số kiểm soát ca

#### Mục đích
Cho quản lý hoặc quản trị viên đặt các tham số kiểm soát ca của khách sạn: ngưỡng chênh lệch (CF-05) từ đó chênh lệch khi đóng ca cần người thứ hai duyệt; hạn mức khoản Chi tiền mặt cần người thứ hai xác nhận (CF-19); số lần đếm lại tối đa của ca (CF-20). Không đặt ngưỡng thì chênh lệch khác 0 chỉ cần lý do; không đặt hạn mức thì mọi khoản chi ghi thẳng; không đặt số lần thì đếm lại không giới hạn.

#### Tác nhân và tiền điều kiện
Quản lý; Quản trị viên. Phạm vi `per_hotel`: khách sạn đã chọn, chọn rồi không đổi (D13); mỗi khách sạn một bộ tham số riêng. Tiền điều kiện: đã đăng nhập qua core.

#### Hành động và nút

| Mã hành động | Nút hoặc điều khiển | Mô tả | Điều kiện hiển thị hoặc khoá |
|---|---|---|---|
| M10-F06-VIEW | Ô Ngưỡng chênh lệch hiện tại; ô Hạn mức chi cần xác nhận; ô Số lần đếm lại tối đa; ô Cập nhật lần cuối | Xem CF-05, CF-19 và CF-20 của khách sạn đang chọn; chưa cấu hình thì hiện "Chưa dùng ngưỡng", "Chưa dùng hạn mức chi", "Không giới hạn số lần đếm lại" và "Bật" Từ hợp đồng 0.4.40 xem thêm công tắc Dùng két chung (CF-44) và Số giờ tối đa của một ca (CF-45). | Luôn hiện, chỉ đọc |
| M10-F06-EDIT | Công tắc Dùng ngưỡng; ô Ngưỡng chênh lệch; công tắc Dùng hạn mức chi; ô Hạn mức chi cần xác nhận; công tắc Giới hạn số lần đếm lại; ô Số lần đếm lại tối đa; nút Lưu | Đặt, đổi hoặc bỏ ngưỡng, hạn mức chi, số lần đếm lại tối đa; Từ hợp đồng 0.4.40 đặt thêm công tắc Dùng két chung (CF-44) và ô Số giờ tối đa của một ca (CF-45); lệnh Lưu mang `ExpectedUpdatedDate` (BR-M10-098). | Mỗi ô nhập chỉ nhập được khi công tắc tương ứng bật; nút Lưu khoá khi form chưa hợp lệ hoặc đang xử lý |
| - | Nút Hủy | Bỏ thay đổi chưa lưu | Luôn hiện |

#### Trường dữ liệu

| Trường | Kiểu | Bắt buộc | Giới hạn | Mặc định | Quy tắc |
|---|---|---|---|---|---|
| `ShiftSetting.Id` | int, tự tăng | có | - | tự sinh | Không nhập |
| `ShiftSetting.HotelId` | int | có | tham chiếu `Hotel.Id`; duy nhất trong bảng; bất biến | khách sạn đang chọn | BR-M10-001, BR-M10-051 |
| `DifferenceThreshold` | decimal(15,2) | không | số nguyên từ 0, tối đa 13 chữ số; trống là không có ngưỡng | trống | BR-M10-007, BR-M10-051, BR-M10-052 |
| `UseThreshold` | công tắc trên giao diện, không lưu | có | bật thì `DifferenceThreshold` bắt buộc; tắt thì lưu trống | bật khi `DifferenceThreshold` không trống | BR-M10-052 |
| `PayoutApprovalLimit` | decimal(15,2) | không | số nguyên từ 0, tối đa 13 chữ số; trống là không đặt hạn mức | trống | BR-M10-007, BR-M10-076 |
| `UseLimit` | công tắc trên giao diện, không lưu | có | bật thì `PayoutApprovalLimit` bắt buộc; tắt thì lưu trống | bật khi `PayoutApprovalLimit` không trống | BR-M10-076 |
| `MaxRecountCount` | int | không | số nguyên từ 0 đến 99; trống là không giới hạn | trống | BR-M10-077 |
| `UseRecountLimit` | công tắc trên giao diện, không lưu | có | bật thì `MaxRecountCount` bắt buộc; tắt thì lưu trống | bật khi `MaxRecountCount` không trống | BR-M10-077 |
| `AllowOtherShiftCarryOver` | bit | không | ĐÃ BỎ ở decisions Shift #47: không còn đọc / ghi / hiển thị; cột giữ nguyên chỉ để khỏi đổi CSDL | true | BR-M10-078 |
| `SharedCashDrawer` | bit | có | true: Mở ca gợi ý số đếm của ca Closed gần nhất của khách sạn và bắt lý do khi nhập khác (BR-M10-092); false: gợi ý theo ca của chính người mở ca (BR-M10-022) | false | BR-M10-092, BR-M10-097 |
| `MaxShiftHours` | int | không | số nguyên từ 1 đến 168; trống hoặc chưa có dòng thì dùng 24; sai thì chặn "Số giờ tối đa của ca phải là số nguyên từ 1 đến 168." (cận trên theo CF-45 của hợp đồng 0.4.41, OQ-M10-029 đã đóng) | trống (dùng 24) | BR-M10-064, BR-M10-097 |
| `ExpectedUpdatedDate` | datetime2 | có khi dòng `ShiftSetting` đã có; trống khi chưa có dòng | `UpdatedDate` của dòng lúc người dùng mở màn; lệch lúc lưu thì `ERR-STATE`, kể cả khi gửi trống mà dòng đã được người khác tạo | `UpdatedDate` lúc mở | BR-M10-098 |
| `RequestId` | chuỗi định danh | có | duy nhất theo (`HotelId`, `RequestId`) | giao diện sinh khi mở hộp thoại, giữ nguyên khi bấm lại hoặc gửi lại | BR-M10-014 |
| `CreatedDate` | datetime2 | có | - | thời điểm tạo dòng | BR-M10-006 |
| `CreatedUser` | int, mã người dùng của core | có | - | người đang đăng nhập | BR-M10-016 |
| `UpdatedDate` | datetime2 | có | - | bằng `CreatedDate` khi tạo dòng, đổi ở mỗi lần sửa | BR-M10-006, BR-M10-098 |
| `UpdatedUser` | int, mã người dùng của core | không | - | trống cho tới lần sửa đầu tiên | BR-M10-016 |

#### Quy tắc áp dụng
Quy tắc chung: BR-M10-001, BR-M10-002, BR-M10-003, BR-M10-004, BR-M10-005, BR-M10-006, BR-M10-007, BR-M10-008, BR-M10-009, BR-M10-010, BR-M10-011, BR-M10-012, BR-M10-013, BR-M10-014, BR-M10-015, BR-M10-016, BR-M10-017, BR-M10-018, BR-M10-064, BR-M10-065, BR-M10-072, BR-M10-091, BR-M10-103.

| Mã | Từ khoá | Quy tắc | Nguồn |
|---|---|---|---|
| BR-M10-051 | PHẢI | CF-05, CF-19 và CF-20 là cấu hình theo khách sạn (CF-24 đã bỏ ở decisions Shift #47), lưu ở `ShiftSetting` một dòng mỗi khách sạn (cột `DifferenceThreshold`, `PayoutApprovalLimit`, `MaxRecountCount`). Chưa có dòng, hoặc cột tương ứng trống: CF-05 không có ngưỡng (chênh lệch khác 0 chỉ cần lý do, không bao giờ cần người thứ hai duyệt); CF-19 không đặt hạn mức (mọi khoản Chi tiền mặt ghi thẳng, không cần xác nhận); CF-20 không giới hạn số lần đếm lại. MOD-10 KHÔNG đặt giá trị mặc định cho ngưỡng và hạn mức. Thiếu cấu hình không làm hỏng dữ liệu đã ghi (CR-07). Từ hợp đồng 0.4.40 (D89) bảng `ShiftSetting` có thêm `SharedCashDrawer` (CF-44) và `MaxShiftHours` (CF-45): chưa có dòng hoặc cột trống thì CF-44 Tắt và CF-45 bằng 24 (BR-M10-097). | CF-05; CF-19; CF-20; CF-24; CR-07; GAP-28; D30; D34 |
| BR-M10-052 | PHẢI | `DifferenceThreshold` khi có là số nguyên đồng từ 0 trở lên, tối đa 13 chữ số; bằng 0 nghĩa là mọi chênh lệch khác 0 cần duyệt. Sai thì khoá nút Lưu và hiện "Ngưỡng chênh lệch phải là số nguyên từ 0 trở lên." Công tắc Dùng ngưỡng tắt thì lưu `DifferenceThreshold` trống. | CF-05; DC-11 |
| BR-M10-053 | PHẢI | Đổi ngưỡng chỉ áp cho yêu cầu đóng ca gửi sau lúc lưu (CR-09); yêu cầu đang chờ giữ `ThresholdAtRequest` và ca đang mở không bị ảnh hưởng. Đổi hạn mức CF-19 chỉ áp cho khoản Chi ghi sau lúc lưu: khoản đã Chờ xác nhận, Đã xác nhận hoặc Bị từ chối giữ nguyên trạng thái, khoản đã ghi thẳng không bị kéo lại. Đổi CF-20 áp cho lần Xem chênh lệch kế tiếp (so `RecountCount` hiện có với giá trị mới). Mỗi lần lưu có nhật ký trước và sau của core. | CR-09; D14; CF-19; CF-20; CF-24 |
| BR-M10-076 | PHẢI | Hạn mức CF-19 (`PayoutApprovalLimit`) khi có là số nguyên đồng từ 0 trở lên, tối đa 13 chữ số; bằng 0 nghĩa là mọi khoản Chi tiền mặt (số tiền tối thiểu 1) cần xác nhận. Sai thì khoá nút Lưu và hiện "Hạn mức chi phải là số nguyên từ 0 trở lên." Công tắc Dùng hạn mức chi tắt thì lưu `PayoutApprovalLimit` trống. | CF-19; DC-11 |
| BR-M10-077 | PHẢI | Số lần đếm lại tối đa CF-20 (`MaxRecountCount`) khi có là số nguyên từ 0 đến 99; bằng 0 nghĩa là không cho đếm lại: lần Xem chênh lệch đầu là số đếm chính thức của chủ ca. Sai thì khoá nút Lưu và hiện "Số lần đếm lại tối đa phải là số nguyên từ 0 đến 99." Công tắc Giới hạn số lần đếm lại tắt thì lưu `MaxRecountCount` trống. | CF-20 |
| BR-M10-078 | PHẢI | ĐÃ BỎ ở decisions Shift #47 (2026-12-12): CF-24 (`AllowOtherShiftCarryOver`) không còn là tham số — không còn ô ở «Tham số ca», lệnh Lưu, nhật ký đổi giá trị. Quy tắc thay thế (mô hình OPERA «đóng hết ca rồi mới sang ngày»): mọi ca chưa đóng — của người dùng khác (NA-08, BR-M10-059) hay của chính người đóng ngày (NA-14, BR-M10-088) — luôn là vướng mức Chặn ở GATE-05, không phụ thuộc cấu hình. Cột `AllowOtherShiftCarryOver` giữ nguyên ở bảng nhưng không còn đọc / ghi. | CF-24; GAP-28; XF-13 bước 4; decisions Shift #47 |
| BR-M10-097 | PHẢI | Hai cấu hình thêm của `ShiftSetting` (hợp đồng 0.4.40, D89). CF-44 `SharedCashDrawer` (bit, mặc định Tắt): Tắt thì số bàn giao đầu ca theo chính người mở ca, bật thì theo ca Closed gần nhất của khách sạn (BR-M10-092); đổi chỉ áp cho lần Mở ca kế tiếp. CF-45 `MaxShiftHours` (int từ 1 đến 168, mặc định 24 khi chưa cấu hình; hợp đồng 0.4.41 (CF-45) đã ghi cận trên 168 và trống là 24, OQ-M10-029 đã đóng): số giờ tối đa của một ca đang mở, thay hằng 24 giờ ở cảnh báo của BR-M10-064, kiểm NA-08 (a) của BR-M10-059 và NA-14 của BR-M10-088; đổi áp cho lần xem và lần kiểm GATE-05 kế tiếp, không đổi ca đã đóng. Hai cột lưu cùng một lần Lưu với bốn cột cũ, có nhật ký trước và sau của core. | CF-44; CF-45; CR-07; D89 |
| BR-M10-098 | PHẢI | Lưu cấu hình ca có so sánh phiên bản và cảnh báo khách sạn ít người (D89). (a) Lệnh Lưu mang `ExpectedUpdatedDate` là `UpdatedDate` của dòng `ShiftSetting` lúc người dùng mở màn (trống nếu chưa có dòng); `UpdatedDate` được đặt bằng `CreatedDate` ngay khi tạo dòng nên dòng đã tạo luôn có `UpdatedDate`; lệch lúc lưu thì `ERR-STATE` "Cấu hình ca đã được người khác đổi, vui lòng tải lại rồi làm lại." và không ghi gì, kể cả khi người dùng gửi `ExpectedUpdatedDate` trống mà dòng đã được người khác tạo (không tạo dòng thứ hai nên ràng buộc duy nhất của `HotelId` không vỡ ở tầng cơ sở dữ liệu với lỗi không có tên), để hai quản lý lưu cùng lúc không ghi đè lặng lẽ. (b) Khi lưu CF-05 hoặc CF-19 có giá trị mà số người dùng của core được gán cho khách sạn (khi core chưa cung cấp danh sách gán, là số người dùng khác nhau có ít nhất một ca ở khách sạn) nhỏ hơn 2, màn hiện cảnh báo mềm "Khách sạn chỉ có một người dùng: ca vượt ngưỡng và khoản chi vượt hạn mức sẽ không có người thứ hai duyệt." và vẫn lưu được sau khi xác nhận [CẦN XÁC NHẬN: OQ-M10-030]. | CF-05; CF-19; D89 |

#### Luồng
Không áp dụng luồng chuẩn LF-M10-01 và LF-M10-02. Luồng lưu tham số kiểm soát (ngưỡng, hạn mức chi, số lần đếm lại):

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Người dùng | Mở chức năng Ngưỡng chênh lệch và tham số kiểm soát ca với khách sạn đã chọn | Hiện năm tham số hiện tại (CF-05, CF-19, CF-20, CF-44, CF-45); chưa có dòng `ShiftSetting`: "Chưa dùng ngưỡng", "Chưa dùng hạn mức chi", "Không giới hạn số lần đếm lại" và CF-44 Tắt, CF-45 bằng 24 (BR-M10-051) |
| 2 | Người dùng | Đổi từng tham số: bật công tắc và nhập giá trị, hoặc tắt công tắc (CF-44 chỉ bật hoặc tắt) | Giá trị sai: khoá nút Lưu (BR-M10-052, BR-M10-076, BR-M10-077) |
| 3 | Người dùng | Bấm Lưu | Lệnh mang `RequestId` đã sinh lúc mở hộp thoại (BR-M10-014) |
| 4 | Hệ thống | Kiểm đầu vào (BR-M10-103) và `ExpectedUpdatedDate` (BR-M10-098); ghi hoặc cập nhật dòng `ShiftSetting` của khách sạn, đặt `UpdatedDate` bằng `CreatedDate` khi tạo dòng; core ghi nhật ký trước và sau | Lệch `ExpectedUpdatedDate`: `ERR-STATE`; lỗi ghi: không đổi gì |
| 5 | Hệ thống | Commit | Tham số mới áp theo BR-M10-053 |

#### Hậu điều kiện
Sau Lưu thành công: `ShiftSetting` của khách sạn có `DifferenceThreshold`, `PayoutApprovalLimit`, `MaxRecountCount` mới (ba cột đầu có thể trống); core có nhật ký trước và sau. Yêu cầu đang chờ, khoản chi đã ghi và ca đang mở không đổi. Sau khi bị chặn: không dữ liệu nào đổi.

#### Nghiệm thu
AC-M10-038, AC-M10-039, AC-M10-040, AC-M10-041, AC-M10-074, AC-M10-076, AC-M10-111, AC-M10-112, AC-M10-133, AC-M10-126.

#### Nguồn
Hợp đồng luồng CF-05, GAP-28, CR-07, CR-09; `QUYET_DINH_CAN_CHOT.md` QĐ #2. Nguồn cũ không có ngưỡng; màn hình là thiết kế mới của người viết, giá trị ngưỡng do khách sạn xác nhận (mục 14 hợp đồng, điểm 3). Bản 0.4.0 thêm CF-19, CF-20 và CF-24 (mặc định ở mục 11 hợp đồng; quyết định D30 và D34; phát hiện review M2-09, S2-21). Bản 0.8 (hợp đồng 0.4.43, D91): `UpdatedDate` bằng `CreatedDate` khi tạo dòng để lần lưu đầu của hai quản lý không ghi đè nhau (BR-M10-098).

