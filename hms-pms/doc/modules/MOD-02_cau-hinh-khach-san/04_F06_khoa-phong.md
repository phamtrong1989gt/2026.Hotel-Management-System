---
part_of: MOD-02
file: 04_F06_khoa-phong.md
kind: function
function: M02-F06
read_first: 00_index.md
also_read: [01_quy-tac-chung.md, 05_du-lieu.md, 07_nghiem-thu_F06.md]
---
### M02-F06 Khoá phòng

#### Mục đích
Khoá một phòng khỏi việc nhận khách khi phòng hỏng hoặc cần bảo trì (OutOfOrder hoặc OutOfService). Khoá tách biệt với trạng thái buồng phòng; khoá chỉ thêm và đóng, không sửa và không xoá, để giữ lịch sử.

#### Tác nhân và tiền điều kiện
Quản lý khách sạn. Phạm vi `per_hotel`. Tiền điều kiện: phòng cần khoá thuộc khách sạn đang mở. Khoá phòng đang có khách (Checkin) chỉ bị chặn ở GATE-08 khi khoá bắt đầu trước ngày trả của phòng-đơn đó (BR-M02-041).

#### Hành động và nút

| Mã hành động | Nút hoặc điều khiển | Mô tả | Điều kiện hiển thị hoặc khoá |
|---|---|---|---|
| M02-F06-VIEW | Nút Khoá của phòng trên dòng phòng (M02-F05); bộ lọc Đang hiệu lực, Đã đóng, Tất cả | Xem danh sách khoá của một phòng; cột: `Type`, `Reason`, `StartDate`, `PlannedEndDate` (nhãn Ngày cuối khoá dự kiến), `ActualEndDate`, trạng thái (Đang hiệu lực khi `ActualEndDate` trống; nhãn "Quá hạn dự kiến" khi `IsOverdue` true, BR-M02-110), người tạo, ngày tạo | Luôn hiện |
| M02-F06-ADD | Nút Khoá phòng; nút Lưu | Mở hộp thoại khoá phòng; Lưu chạy GATE-08 rồi ghi khoá bằng lệnh Tạo khoá phòng mang `RequestId` (bảng Luồng khoá phòng, BR-M02-107, BR-M02-108) | Lưu khoá khi form chưa hợp lệ hoặc đang xử lý |
| M02-F06-CLOSE | Nút Mở khoá trên dòng khoá đang hiệu lực | Đóng khoá bằng cách đặt `ActualEndDate` (bảng Luồng mở khoá) | Chỉ hiện ở khoá có `ActualEndDate` trống; luôn hiện hộp thoại xác nhận |
| M02-F06-EXTEND | Nút Gia hạn trên dòng khoá OutOfOrder đang hiệu lực; ô Ngày cuối khoá dự kiến mới; nút Lưu | Đóng khoá cũ và mở khoá mới cùng `Reason` trong một giao dịch, không có khoảng hở (bảng Luồng gia hạn khoá phòng, BR-M02-109) | Chỉ hiện ở khoá có `Type` 0 và `ActualEndDate` trống; Lưu khoá khi chưa hợp lệ hoặc đang xử lý |
| - | Nút Đóng | Đóng hộp thoại không lưu | Luôn hiện trong hộp thoại |
| - | Biểu tượng hợp lệ | Báo đã nhập đủ hoặc chưa đủ thông tin | Luôn hiện trong hộp thoại |

Chức năng KHÔNG có nút Xoá và KHÔNG có nút Sửa khoá (BR-M02-042).

#### Trường dữ liệu

| Trường | Kiểu | Bắt buộc | Giới hạn | Mặc định | Quy tắc |
|---|---|---|---|---|---|
| `Id` | int, tự tăng | có | - | tự sinh | Không nhập |
| `HotelId` | int | có | sao từ `Room` lúc ghi, không đổi | `HotelId` của phòng | BR-M02-047 |
| `RoomId` | int, tham chiếu `Room` | có | phòng cùng khách sạn | phòng của dòng đang thao tác | BR-M02-003 |
| `Type` | tinyint | có | 0 là OutOfOrder, 1 là OutOfService | - | BR-M02-039, BR-M02-040 |
| `Reason` | nvarchar | có | tối đa 500 ký tự | - | BR-M02-039 |
| `StartDate` | datetime2 | có | ngày bắt đầu khoá; nghiệp vụ so sánh theo ngày; không nhỏ hơn ngày hệ thống, lớn hơn ngày hệ thống là khoá chưa bắt đầu | ngày hệ thống của khách sạn | BR-M02-039, BR-M02-044 |
| `PlannedEndDate` | datetime2 | có khi `Type` là 0 | nhãn ô Ngày cuối khoá dự kiến (ngày cuối cùng phòng còn bị khoá theo kế hoạch, tính cả ngày đó); bắt buộc khi `Type` là 0 (D92), để trống khi `Type` là 1; không nhỏ hơn ngày của `StartDate` | trống | BR-M02-039, BR-M02-044 |
| `ActualEndDate` | datetime2 | không | hệ thống ghi khi đóng khoá; trống nghĩa là đang hiệu lực | trống | BR-M02-043, BR-M02-044 |
| `EffectiveFrom` | date | không | cột tính ra, không lưu, chỉ hiện và công bố qua VW-07; ngày của `StartDate` | - | BR-M02-044 |
| `EffectiveTo` | date | không | cột tính ra, không lưu; đầu mút nửa mở của hiệu lực, trống nghĩa là hiệu lực tới khi đóng (GAP-34, OQ-M02-033 đã đóng) | - | BR-M02-044 |
| `IsOverdue` | bit | không | cột tính ra, không lưu; true khi khoá chưa đóng và ngày cuối dự kiến đã qua | false | BR-M02-044, BR-M02-110 |
| `RequestId` | varchar | có | tham số của lệnh khoá phòng và gia hạn, giao diện sinh một lần khi mở hộp thoại Khoá phòng hoặc Gia hạn, giữ khi bấm lại hoặc tải lại (hợp đồng 0.4.45); không phải cột của `RoomBlock` | tự sinh | BR-M02-107 |
| `NewPlannedEndDate` | datetime2 | có khi gia hạn | ô nhập của M02-F06-EXTEND, không phải cột của `RoomBlock`; lớn hơn `PlannedEndDate` hiện tại và không nhỏ hơn ngày hệ thống | - | BR-M02-109 |
| `CreatedDate` | datetime2 | có | công bố qua VW-07 để quy trách nhiệm (BR-M02-131) | thời điểm tạo | BR-M02-013, BR-M02-131 |
| `CreatedUser` | int, mã người dùng của core | có | công bố qua VW-07 để quy trách nhiệm (BR-M02-131) | người dùng đang đăng nhập | BR-M02-013, BR-M02-131 |
| `UpdatedDate` | datetime2 | không | thêm mới, ghi khi đóng khoá: (OQ-M02-011 đã đóng theo D89) | trống | BR-M02-013 |
| `UpdatedUser` | int, mã người dùng của core | không | thêm mới, ghi khi đóng khoá: (OQ-M02-011 đã đóng theo D89) | trống | BR-M02-013 |

#### Quy tắc áp dụng
Quy tắc chung: BR-M02-001, BR-M02-002, BR-M02-003, BR-M02-004, BR-M02-005, BR-M02-006, BR-M02-007, BR-M02-008, BR-M02-009, BR-M02-010, BR-M02-011, BR-M02-012, BR-M02-013, BR-M02-151, BR-M02-152.

| Mã | Từ khoá | Quy tắc | Nguồn |
|---|---|---|---|
| BR-M02-039 | PHẢI | `Type` là bắt buộc, chỉ nhận 0 (OutOfOrder: khoá tạm thời, BẮT BUỘC có ngày dự kiến hết hạn từ hợp đồng 0.4.46) hoặc 1 (OutOfService: khoá dài hạn, không có ngày dự kiến). `Reason` là bắt buộc, tối đa 500 ký tự. `StartDate` là bắt buộc, mặc định ngày hệ thống (DC-01) và KHÔNG ĐƯỢC nhỏ hơn ngày hệ thống: nhỏ hơn thì từ chối "Ngày bắt đầu không được trước ngày hệ thống" ở cả giao diện (Lưu khoá) lẫn máy chủ và không ghi; lớn hơn ngày hệ thống thì nhập được (khoá chưa bắt đầu; OQ-M02-048 đã đóng theo D89). `PlannedEndDate` có nhãn ô "Ngày cuối khoá dự kiến" (ngày cuối cùng phòng còn bị khoá theo kế hoạch, tính cả ngày đó), bắt buộc nhập khi `Type` là 0: để trống thì từ chối "Khoá tạm thời phải có ngày cuối khoá dự kiến; khoá dài hạn không biết ngày cuối thì chọn OutOfService" ở cả giao diện (Lưu khoá) lẫn máy chủ và không ghi (D92; lý do: khoá tạm thời không có ngày cuối thì `IsOverdue` không bao giờ true, kiểm NA-35 không báo và phòng bị khoá vô thời hạn mà không ai được nhắc); giá trị không nhỏ hơn ngày của `StartDate` (nhỏ hơn thì từ chối "Ngày cuối khoá dự kiến không được trước ngày bắt đầu"); khi `Type` là 1 ô này bị khoá và để trống. Khoá OutOfOrder đã có trước hợp đồng 0.4.46 mà `PlannedEndDate` trống giữ nguyên, không sửa hồi tố; người dùng nhập ngày cuối bằng Gia hạn (BR-M02-109) hoặc đóng khoá. Nghĩa nghiệp vụ của hai loại theo bảng thuật ngữ của từ điển dữ liệu: OutOfOrder là khoá tạm thời có ngày cuối dự kiến, OutOfService là khoá dài hạn không có ngày dự kiến; nhãn hiển thị giữ tên enum kèm mô tả này (OQ-M02-024 đã đóng) | `02_DanhMuc/01_Hotel.md` mục 3.3 (Validate RoomBlock); `DB_CoSoDuLieu.md` Phần B.1; CMD-05; NA-35; D92 |
| BR-M02-040 | PHẢI | Hai loại khoá có hiệu lực chặn như nhau: phòng có khoá hiệu lực KHÔNG nhận khách (INV-15), biến khỏi danh sách phòng trống và không tính vào mẫu số công suất phòng; khi hiển thị, khoá lấn lên trên trạng thái phòng-đơn và trạng thái buồng phòng (SM-04). Khác biệt duy nhất giữa hai loại trong module này là `PlannedEndDate`. | XF-19 bước 4; SM-04; INV-15; `M18_BaoCaoDashboard.md` báo cáo 1 |
| BR-M02-041 | PHẢI | Khi lưu khoá, MOD-02 chạy GATE-08: chạy mọi kiểm tra đã đăng ký rồi gộp kết quả. Có vướng mức chặn (phòng đang Checkin mà khoá bắt đầu trước ngày trả của phòng-đơn đó) thì KHÔNG ghi khoá và hiện thông điệp của bên đăng ký. Chỉ có vướng mức cảnh báo (đơn Booked tương lai trùng khoảng ngày khoá, hoặc khoá bắt đầu từ ngày trả của phòng-đơn Checkin trở đi, khi đó khoá không bị phòng-đơn Checkin chặn và cảnh báo nêu ngày khách trả) thì VẪN ghi khoá, rồi hiện danh sách cảnh báo nêu mã đặt phòng và khoảng ngày trùng của từng đơn, kèm lời nhắc xếp lại phòng cho các đơn đó ở module đặt phòng (XF-02 bước 6). Thông điệp do bên đăng ký (MOD-06) trả về, MOD-02 hiển thị nguyên văn. Kiểm tra đã đăng ký mà không trả được kết quả (lỗi, quá thời gian) được tính là một vướng mức chặn: KHÔNG ghi khoá và hiện "Không kiểm tra được phòng này; hãy thử lại". | GATE-08; mục 3.4 hợp đồng; XF-19 bước 4; QĐ #25; M9 mục 2 dòng 2; M15 test 8 |
| BR-M02-042 | KHÔNG ĐƯỢC | `RoomBlock` KHÔNG có thao tác sửa và KHÔNG có thao tác xoá: khoá chỉ thêm và đóng bằng `ActualEndDate`. Muốn đổi `Type`, `Reason` hoặc ngày dự kiến thì đóng khoá cũ và thêm khoá mới. | `DB_CoSoDuLieu.md` Phần D (RoomBlock); `02_DanhMuc/00_TongQuan.md` mục 4 |
| BR-M02-043 | PHẢI | Khi đóng khoá, hệ thống đặt `ActualEndDate` bằng ngày lớn hơn trong hai ngày: ngày hệ thống của khách sạn lúc đóng (DC-01, không dùng ngày đồng hồ) và ngày của `StartDate`. Khoá chưa bắt đầu (`StartDate` lớn hơn ngày hệ thống) đóng thì `ActualEndDate` bằng ngày của `StartDate`, nên hiệu lực rỗng (`EffectiveFrom` bằng `EffectiveTo`) và `ActualEndDate` không bao giờ nhỏ hơn `StartDate`. Khoá đã có `ActualEndDate` KHÔNG đóng lại được: báo "Khoá này đã được đóng" (ERR-STATE) và không ghi. | `02_DanhMuc/01_Hotel.md` mục 3.3 (BP-02); DC-01; mục 7 hợp đồng |
| BR-M02-044 | PHẢI | Hiệu lực của khoá phòng (GAP-34): MOD-02 là chủ duy nhất của định nghĩa này, MOD-05 và MOD-06 chỉ đọc, không tự suy. Với mỗi `RoomBlock` hệ thống tính ra ba cột, công bố qua VW-07, không lưu: `EffectiveFrom`, `EffectiveTo`, `IsOverdue`. `EffectiveFrom` là ngày của `StartDate`. `EffectiveTo` là đầu mút nửa mở của hiệu lực (ngày đầu tiên khoá không còn hiệu lực), trống nghĩa là hiệu lực tới khi đóng (hợp đồng 0.4.2 ghi `EffectiveTo` là đầu mút nửa mở; OQ-M02-033 đã đóng). Khoá đã đóng: `EffectiveTo` là ngày của `ActualEndDate`, nên khoá hiệu lực tới hết ngày liền trước `ActualEndDate`. Khoá chưa đóng có ngày của `PlannedEndDate` không nhỏ hơn ngày hệ thống (chưa qua): `EffectiveTo` là ngày liền sau ngày của `PlannedEndDate`, tức khoá hiệu lực hết ngày `PlannedEndDate` (tính cả ngày đó), nên khoá một ngày có `StartDate` bằng `PlannedEndDate` hiệu lực hết ngày đó. Khoá chưa đóng có `PlannedEndDate` trống hoặc nhỏ hơn ngày hệ thống (đã qua): `EffectiveTo` trống, khoá hiệu lực tới khi đóng. `IsOverdue` true khi khoá chưa đóng và `PlannedEndDate` có giá trị nhỏ hơn ngày hệ thống; các trường hợp khác false. Khoá hiệu lực khi khoảng [`EffectiveFrom`, `EffectiveTo`) chứa ngày hệ thống (Check-in) hoặc giao với khoảng ngày lưu trú (đặt phòng). Ngày hệ thống đọc từ VW-01 (DC-01). Cột công bố: `StartDate`, `PlannedEndDate`, `ActualEndDate`, `EffectiveFrom`, `EffectiveTo`, `IsOverdue`. OQ-M02-012 đã đóng. | GAP-34; VW-07; INV-15; `DB_CoSoDuLieu.md` Phần B.1 |
| BR-M02-045 | PHẢI | Khoá phòng, gia hạn khoá (BR-M02-109), đóng khoá, đổi `RoomTypeId` của phòng và Ngừng sử dụng phòng (BR-M02-037, BR-M02-088) mỗi lần là một giao dịch TX-11: kiểm GATE-08 rồi ghi `RoomBlock` hoặc đổi trạng thái phòng, giữ khoá độc quyền hàng `Room` của phòng; mã xung đột `ERR-STATE`, `ERR-ROOM`, `ERR-BUSY` (chờ khoá `Room` mà Đóng ngày giữ quá thời hạn, BR-M02-161). Check-in (TX-03) giữ khoá chia sẻ `Room` nên Check-in và khoá phòng không cùng thành công trên một phòng. Ghi khoá nhưng phòng vừa có Check-in: GATE-08 chặn theo BR-M02-041. | TX-11; TX-03; INV-15; XF-04 bước 2; XF-19 bước 4; OQ-M02-023 (đã đóng); mục 7 hợp đồng 0.4.43 |
| BR-M02-046 | PHẢI | Sau khi ghi khoá và sau khi đóng khoá, MOD-02 phát EV-21 (không đồng bộ, ghi vào hàng đợi sự kiện trong cùng giao dịch): `RoomId`, khoảng ngày (`StartDate`, `PlannedEndDate`, `ActualEndDate`), `Reason` và loại sự kiện (đặt, đóng hoặc gia hạn; gia hạn phát đúng một EV-21 thay cho hai sự kiện đóng và đặt). EV-21 chưa có bên nhận (điểm gắn, EP-04); MOD-05 làm mới sơ đồ phòng bằng đọc VW-07. | EV-21; DC-10; XF-19 bước 3 và 4 |
| BR-M02-047 | PHẢI | `HotelId` của `RoomBlock` được sao từ `Room` lúc ghi và không đổi. | hợp đồng luồng mục 2.3; GAP-27 |
| BR-M02-048 | KHÔNG ĐƯỢC | Khoá phòng KHÔNG đổi `Room.HousekeepingStatus`. Khoá do MOD-02 ghi, trạng thái buồng phòng do MOD-05 ghi; hai khái niệm tách biệt. | `DB_CoSoDuLieu.md__1.md` bảng thuật ngữ; hợp đồng luồng mục 2.1 |
| BR-M02-107 | PHẢI | Lệnh khoá phòng và lệnh gia hạn mang `RequestId` (DC-08): máy chủ chỉ lưu kết quả Thành công và `ERR-STATE` theo `RequestId` (hợp đồng 0.4.43): gửi lại cùng `RequestId` sau khi lần đầu đã ghi trả kết quả cũ (`ERR-DUP`), không ghi lần hai; `ERR-BUSY`, `ERR-DAY` và mọi từ chối khác không lưu nên bấm lại vẫn chạy được, và sau `ERR-STATE` giao diện sinh `RequestId` mới. `RequestId` do giao diện sinh MỘT lần cho mỗi ý định thao tác (mở hộp thoại), giữ khi bấm lại, gửi lại hoặc tải lại màn hình, nên bấm đúp Lưu không ghi hai khoá (DC-08, hợp đồng 0.4.45). Một phòng KHÔNG có hai khoá cùng `Type` đang hiệu lực chưa đóng (`ActualEndDate` trống): ràng buộc duy nhất (`RoomId`, `Type`) khi `ActualEndDate` trống; thêm khoá thứ hai cùng loại bị từ chối với "Phòng đã có khoá loại này đang hiệu lực" (`ERR-STATE`); hai khoá khác `Type` cùng tồn tại được. | DC-08; INV-19; TX-11 |
| BR-M02-108 | PHẢI | Lệnh Tạo khoá phòng (CMD-05) do MOD-02 làm chủ: đầu vào `RoomId`, `Type`, `StartDate`, `PlannedEndDate`, `Reason` bắt buộc (`OutOfOrder` hoặc `OutOfService`; `OutOfOrder` BẮT BUỘC có `PlannedEndDate` còn `OutOfService` không có (CMD-05, D92); MOD-06 chỉ tạo khoá `OutOfOrder` nên mọi lần Đổi phòng kèm khoá phòng cũ phải nhập ngày cuối khoá dự kiến, thiếu thì lệnh bị từ chối với thông điệp của BR-M02-039 và không ghi `RoomBlock`); lệnh kiểm GATE-08, ghi `RoomBlock` với `HotelId` sao từ `Room` (BR-M02-047) và phát EV-21 loại đặt. Người gọi là M02-F06-ADD và MOD-06 khi Đổi phòng kèm khoá phòng cũ: lệnh chạy sau khi `RoomId` của phòng-đơn đã đổi sang phòng mới, trong giao dịch đổi phòng của MOD-06, nên phòng cũ không còn phòng-đơn Checkin. MOD-06 KHÔNG ĐƯỢC ghi `RoomBlock` trực tiếp. | CMD-05; XF-09 bước 3; TX-02; GATE-08 |
| BR-M02-109 | PHẢI | Gia hạn khoá (`M02-F06-EXTEND`) chỉ cho khoá `Type` 0 (OutOfOrder) có `ActualEndDate` trống. Người dùng nhập ngày cuối khoá dự kiến mới: PHẢI lớn hơn `PlannedEndDate` hiện tại (khi có) và không nhỏ hơn ngày hệ thống; `Reason` kế thừa của khoá cũ, sửa được và bắt buộc. Trong một giao dịch TX-11 hệ thống đóng khoá cũ (`ActualEndDate` theo BR-M02-043) và ghi khoá mới có `StartDate` bằng ngày hệ thống, cùng `Type` và `Reason` (riêng khoá chưa bắt đầu, tức `StartDate` của khoá cũ lớn hơn ngày hệ thống, thì khoá mới giữ `StartDate` của khoá cũ, nên phòng không bị khoá sớm), nên `EffectiveTo` của khoá cũ bằng `EffectiveFrom` của khoá mới và phòng không có khoảng hở nhận khách; hệ thống chạy GATE-08 cho khoá mới và phát đúng một EV-21 loại gia hạn. Khoá OutOfService và khoá đã đóng KHÔNG gia hạn được. | XF-19 bước 4; TX-11; EV-21; BR-M02-044 |
| BR-M02-110 | PHẢI | Danh sách khoá của một phòng hiện cột "Ngày cuối khoá dự kiến" (`PlannedEndDate`) và nhãn "Quá hạn dự kiến" ở dòng khoá có `IsOverdue` true (khoá chưa đóng, ngày cuối dự kiến đã qua, vẫn còn hiệu lực tới khi đóng theo BR-M02-044), để người dùng đóng hoặc gia hạn. | GAP-34; VW-07 |
| BR-M02-131 | PHẢI | VW-07 công bố cho mọi dòng `RoomBlock` hai cột `CreatedUser` (mã người dùng của core, người bấm Thêm khoá) và `CreatedDate` (thời điểm tạo khoá), lấy từ hai cột kiểm toán sẵn có (BR-M02-013), không thêm cột. Hai cột không đổi sau khi ghi: đóng khoá chỉ điền `ActualEndDate`, `UpdatedDate`, `UpdatedUser`. Khi Gia hạn (BR-M02-109), khoá mới mang người gia hạn và thời điểm gia hạn, khoá cũ giữ người tạo ban đầu. MOD-05 dùng hai cột để quy trách nhiệm ở kiểm NA-35 (khoá `OutOfOrder` quá hạn); MOD-02 không đăng ký kiểm này vì MOD-11 phụ thuộc MOD-02 (CR-06). | NA-35; VW-07; BR-M02-013; hợp đồng luồng 0.4.13 |
| BR-M02-161 | PHẢI | Giao dịch TX-11 của MOD-02 (khoá phòng, gia hạn khoá, đóng khoá, Ngừng sử dụng phòng, đổi `RoomTypeId`, gán ghi chú nâng cao cho phòng; mỗi phòng của lô là một TX-11) lấy khoá độc quyền hàng `Room`. Khi Đóng ngày đang giữ khoá chia sẻ `Room` (TX-08 khi Close) quá thời hạn chờ, tức giá trị hiệu lực của CF-31 cộng 5 giây (CF-31 trống tính 60, nên mặc định 65 giây; MOD-02 đọc CF-31 qua VW-07 và KHÔNG tự đặt thời hạn riêng, BR-M02-158), TX-11 trả `ERR-BUSY` và không ghi gì (hợp đồng 0.4.43, mục 7). Thao tác đơn lẻ: hộp thoại giữ nguyên mọi giá trị đã nhập, hiện "Hệ thống đang đóng ngày, thử lại sau ít phút" và mở lại nút Lưu; không có `RoomBlock` mới, không đổi `Status` hay `RoomTypeId`, không có EV-21 hay EV-31; `ERR-BUSY` không lưu theo `RequestId` (BR-M02-107) nên bấm lại vẫn chạy. Dòng của lô: kết quả Lỗi mã `ERR-BUSY`, Thử lại được, và KHÔNG dừng lô (khác `ERR-DAY` dừng lô); mỗi dòng chờ khoá riêng của nó nên Đóng ngày kéo dài có thể làm nhiều dòng `ERR-BUSY`; hợp đồng 0.4.44 (DC-13, TX-16) ghi cùng điều này: chỉ `ERR-DAY` dừng lô, nên OQ-M02-052 đã đóng. Thêm phòng, sửa thông tin phòng, tạo theo dải và nhập từ file không thuộc TX-11 theo hợp đồng nên không nhận `ERR-BUSY`. | TX-11; TX-16; TX-08; mục 7 hợp đồng 0.4.43 (`ERR-BUSY`); CF-31; DC-13; D91; hợp đồng 0.4.44 |

#### Luồng
Áp dụng LF-M02-01 cho M02-F06-VIEW. LF-M02-02, LF-M02-03 và LF-M02-04 KHÔNG áp dụng vì khoá không có thao tác sửa và xoá. Khoá phòng, mở khoá và gia hạn đi theo ba bảng sau.

Luồng riêng của chức năng: Khoá phòng.

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Quản lý khách sạn | Bấm Khoá phòng trên dòng phòng | Hộp thoại khoá mở với `StartDate` là ngày hệ thống đọc từ VW-01 (không nhỏ hơn ngày hệ thống, BR-M02-039) |
| 2 | Quản lý khách sạn | Nhập `Type`, `Reason`, `StartDate`, `PlannedEndDate` | Hợp lệ theo BR-M02-039; nút Lưu khoá khi chưa hợp lệ |
| 3 | Quản lý khách sạn | Bấm Lưu | Hệ thống mở một giao dịch, lấy khoá độc quyền hàng `Room`, chạy GATE-08 (BR-M02-041, BR-M02-045); kiểm `RequestId` và khoá cùng loại đang hiệu lực (BR-M02-107); chờ khoá `Room` quá hạn thì `ERR-BUSY`, giữ hộp thoại, không ghi gì (BR-M02-161) |
| 4 | Hệ thống | GATE-08 có vướng mức chặn | Không ghi; hiện thông điệp do bên đăng ký trả về; không có `RoomBlock` mới |
| 5 | Hệ thống | Không có vướng mức chặn | Ghi `RoomBlock` kèm `HotelId` (BR-M02-047), `CreatedDate`, `CreatedUser`; core ghi nhật ký; ghi EV-21 loại đặt vào hàng đợi (BR-M02-046); đóng hộp thoại |
| 6 | Hệ thống | Có vướng mức cảnh báo ở bước 3 | Sau khi ghi, hiện hộp thoại cảnh báo liệt kê từng đơn trùng (mã đặt phòng, khoảng ngày trùng); khoá vẫn hiệu lực; người dùng bấm Đóng |

Luồng riêng của chức năng: Mở khoá phòng.

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Quản lý khách sạn | Bấm Mở khoá trên dòng khoá đang hiệu lực | Hộp thoại xác nhận mở khoá |
| 2 | Quản lý khách sạn | Xác nhận | Hệ thống so sánh rồi ghi: kiểm tra `ActualEndDate` còn trống; đã đóng thì báo "Khoá này đã được đóng" và không ghi (BR-M02-043) |
| 3 | Hệ thống | Hợp lệ | Đặt `ActualEndDate` theo BR-M02-043 (ngày hệ thống, hoặc ngày của `StartDate` khi khoá chưa bắt đầu); điền `UpdatedDate`, `UpdatedUser`; core ghi nhật ký; ghi EV-21 loại đóng vào hàng đợi (BR-M02-046) |
| 4 | Hệ thống | Sau khi đóng | Phòng không còn khoá hiệu lực nào khác thì khả dụng trở lại; MOD-05 thấy phòng khả dụng khi đọc VW-07 (EV-21 chưa có bên nhận) |
| 5 | Quản lý khách sạn | Từ chối ở hộp thoại xác nhận | Không đóng khoá |

Luồng riêng của chức năng: Gia hạn khoá phòng.

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Quản lý khách sạn | Bấm Gia hạn trên dòng khoá OutOfOrder đang hiệu lực | Hộp thoại mở với `Reason` kế thừa và ô Ngày cuối khoá dự kiến mới |
| 2 | Quản lý khách sạn | Nhập ngày mới rồi bấm Lưu | Hợp lệ theo BR-M02-109; ngày mới không lớn hơn ngày cuối dự kiến hiện tại hoặc nhỏ hơn ngày hệ thống thì Lưu khoá |
| 3 | Hệ thống | Mở một giao dịch TX-11, lấy khoá độc quyền hàng `Room`, so sánh `ActualEndDate` còn trống | Khoá đã đóng thì báo "Khoá này đã được đóng" (`ERR-STATE`) và không ghi |
| 4 | Hệ thống | Chạy GATE-08 cho khoá mới | Có vướng mức chặn thì không ghi gì; cảnh báo thì ghi rồi hiện danh sách như bước 6 của Luồng khoá phòng |
| 5 | Hệ thống | Hợp lệ | Đóng khoá cũ (`ActualEndDate` theo BR-M02-043, `UpdatedDate`, `UpdatedUser`), ghi khoá mới kèm `HotelId`, `CreatedDate`, `CreatedUser`; core ghi nhật ký; phát đúng một EV-21 loại gia hạn |

#### Hậu điều kiện
Sau khoá thành công: có một dòng `RoomBlock` đang hiệu lực; phòng không còn nhận khách và không nằm trong danh sách phòng trống; EV-21 loại đặt đã vào hàng đợi; core có nhật ký. Sau mở khoá thành công: dòng khoá có `ActualEndDate`; khoá vẫn nằm trong lịch sử; EV-21 loại đóng đã vào hàng đợi. Sau gia hạn thành công: khoá cũ đã đóng và khoá mới đang hiệu lực liền kề, không có khoảng hở; một EV-21 loại gia hạn đã vào hàng đợi; core có nhật ký.

#### Nghiệm thu
AC-M02-001, AC-M02-009, AC-M02-010, AC-M02-011, AC-M02-012, AC-M02-017, AC-M02-046, AC-M02-047, AC-M02-048, AC-M02-049, AC-M02-050, AC-M02-051, AC-M02-052, AC-M02-053, AC-M02-054, AC-M02-055, AC-M02-056, AC-M02-057, AC-M02-058, AC-M02-104, AC-M02-132, AC-M02-133, AC-M02-134, AC-M02-135, AC-M02-136, AC-M02-137, AC-M02-138, AC-M02-169, AC-M02-203, AC-M02-204, AC-M02-205, AC-M02-206, AC-M02-235, AC-M02-243.

#### Nguồn
`02_DanhMuc/01_Hotel.md` mục 3.3 (BP-01, BP-02, Validate RoomBlock); `DB_CoSoDuLieu.md` Phần B.1 (`RoomBlock`), Phần D và Phần E (`ERoomBlockType`); `DB_CoSoDuLieu.md__1.md` bảng thuật ngữ; QĐ #25; `M9_QuyTacValidate.md` mục 2 dòng 2; `M15_QA_KeHoachKiemThu.md` test số 8; `M14_VanHanhThucChien.md` mục 2; `M18_BaoCaoDashboard.md` báo cáo 1 và 6; `M17_MappingDuLieuCuMoi.md` dòng 4; XF-19 bước 4, GATE-08, EV-21, GAP-34, INV-15, DC-01. Khác bản cũ: bản cũ ghi `ActualEndDate` bằng "Now"; SRS này dùng ngày hệ thống theo DC-01 vì mọi so sánh theo ngày của nghiệp vụ dùng ngày hệ thống. Bản cũ không có danh sách khoá; SRS này thêm danh sách khoá của một phòng để chọn khoá cần đóng. Điểm chưa rõ của nguồn về cột `Updated*` và cách cập nhật `ActualEndDate`: (OQ-M02-011 đã đóng theo D89). Bổ sung bản 0.4.0: hợp đồng luồng 0.4.0 (GAP-34, VW-07, CMD-05, GATE-08, TX-11, EV-21, EP-18, DC-08, XF-09 bước 3, XF-19 bước 4) và phiếu thay đổi 0.4.0 (hiệu lực khoá, nhãn ngày cuối dự kiến, gia hạn, `RequestId`, ràng buộc duy nhất).

