---
part_of: MOD-03
file: 04_F07_gop-khach.md
kind: function
function: M03-F07
read_first: 00_index.md
also_read: [01_quy-tac-chung.md, 05_du-lieu.md, 07_nghiem-thu_F07.md]
---
### M03-F07 Gộp khách

#### Mục đích
Gộp hai hồ sơ khách trùng thành một để lịch sử lưu trú, đồng ý nhận thông báo và thống kê khách quay lại nằm ở một hồ sơ. Hồ sơ bị gộp được che như khi ẩn danh hoá và trỏ tới hồ sơ giữ; thao tác không hoàn tác (XF-29, CMD-07, TX-20). Hai hồ sơ phải thuộc cùng một khách sạn; hồ sơ của hai khách sạn không gộp được (D75).

#### Tác nhân và tiền điều kiện
Quản trị viên, Người phụ trách dữ liệu. Phạm vi `per_hotel`: khách sạn đã chọn khi vào M03-F03, chọn rồi không đổi (D13); hộp thoại mở từ danh sách khách nên dùng khách sạn của danh sách đó; khi M03-F03 đang xem khách sạn khác với khách sạn chọn lúc mở thì chức năng này khoá (BR-M03-138). Tiền điều kiện: có hai hồ sơ khác nhau cùng `HotelId` (khách sạn đã chọn), đều chưa ẩn danh hoá (`IsAnonymized` false) và chưa bị gộp (`MergedIntoId` trống); người dùng có quyền hành động `M03-F07-MERGE` (core cấu hình sau, D12); GATE-11 với `Operation` gộp khách không còn vướng mức chặn.

#### Hành động và nút

| Mã hành động | Nút hoặc điều khiển | Mô tả | Điều kiện hiển thị hoặc khoá |
|---|---|---|---|
| M03-F07-MERGE | Nút Gộp khách trên dòng khách; ô tìm hồ sơ còn lại; lựa chọn Hồ sơ giữ; ô Lý do; nút Xác nhận gộp | Chọn hồ sơ giữ và hồ sơ bị gộp (cùng khách sạn đã chọn) rồi gộp theo luồng của khối Luồng; hành động nhạy cảm, bắt buộc lý do, không hoàn tác; khai `default: deny` (CR-13) | Nút Gộp khách khoá khi khách của dòng đã ẩn danh hoá hoặc đã bị gộp; nút Xác nhận khoá khi chưa chọn đủ hai hồ sơ, hai hồ sơ trùng nhau, thiếu lý do hoặc đang xử lý |
| - | Nút Kiểm tra điều kiện | Chạy GATE-11 với `Operation` gộp khách và hiện danh sách vướng, không đổi dữ liệu | Luôn hiện trong hộp thoại |
| - | Nút Đóng | Đóng hộp thoại không ghi | Luôn hiện trong hộp thoại |

#### Trường dữ liệu

| Trường | Kiểu | Bắt buộc | Giới hạn | Mặc định | Quy tắc |
|---|---|---|---|---|---|
| `HotelId` | int, tham chiếu `Hotel` | có | khách sạn đã chọn; bằng `HotelId` của cả hai hồ sơ | khách sạn đã chọn | BR-M03-126, BR-M03-135 |
| `KeepCustomerId` | int, tham chiếu `Customer` | có | khách cùng `HotelId`, chưa ẩn danh hoá, chưa bị gộp, khác `MergedCustomerId` | khách của dòng nếu người dùng chọn làm hồ sơ giữ | BR-M03-126 |
| `MergedCustomerId` | int, tham chiếu `Customer` | có | khách cùng `HotelId`, chưa ẩn danh hoá, chưa bị gộp, khác `KeepCustomerId` | khách của dòng nếu người dùng chọn làm hồ sơ bị gộp | BR-M03-126 |
| `Reason` | nvarchar | có | 1 đến 500 ký tự sau khi bỏ khoảng trắng đầu và cuối | - | BR-M03-125; ghi vào nhật ký thao tác của core, không lưu ở `Customer` |
| `MergedIntoId` | int, tham chiếu `Customer` | không | chỉ ở hồ sơ bị gộp, bằng `KeepCustomerId` | trống, sau gộp là mã hồ sơ giữ | BR-M03-129; không nhập |
| `IsAnonymized` | bit | có | true hoặc false | hồ sơ bị gộp: trước false, sau true | BR-M03-129 |
| `FullName` | nvarchar | có | tối đa 100 ký tự | hồ sơ bị gộp sau gộp: "ĐÃ ẨN DANH" | BR-M03-129 |
| `IdentificationCard` | nvarchar | không | - | hồ sơ bị gộp sau gộp: trống | BR-M03-129 |
| `Birthday` | datetime2 | không | - | hồ sơ bị gộp sau gộp: trống | BR-M03-129 |
| `Phone` | nvarchar | không | - | hồ sơ bị gộp sau gộp: trống | BR-M03-129 |
| `Email` | nvarchar | không | - | hồ sơ bị gộp sau gộp: trống | BR-M03-129 |
| `Address` | nvarchar | không | - | hồ sơ bị gộp sau gộp: trống | BR-M03-129 |
| `Note` | nvarchar | không | - | hồ sơ bị gộp sau gộp: trống; hồ sơ giữ giữ nguyên | BR-M03-129 |
| `IdentificationType` | tinyint | không | - | hồ sơ giữ và hồ sơ bị gộp: giữ nguyên | BR-M03-157 |
| `CustomerChannelConsent.IsAllowed` | bit, theo từng kênh | không | mỗi kênh đang định nghĩa | hồ sơ giữ: giá trị chặt nhất; hồ sơ bị gộp: xoá dòng | BR-M03-130 |

#### Quy tắc áp dụng
Quy tắc chung: BR-M03-001, BR-M03-002, BR-M03-003, BR-M03-136, BR-M03-138.

| Mã | Từ khoá | Quy tắc | Nguồn |
|---|---|---|---|
| BR-M03-125 | PHẢI | Lý do gộp là bắt buộc, từ 1 đến 500 ký tự sau khi bỏ khoảng trắng đầu và cuối. Thiếu lý do thì không lưu và hiện "Bạn phải nhập lý do gộp khách". Lý do ghi vào nhật ký thao tác của core. Trước khi ghi, hộp thoại xác nhận nêu "Gộp khách không hoàn tác" cùng họ tên, số giấy tờ nguyên văn, quốc tịch và `Phone` của hai hồ sơ, và chỉ ghi khi người dùng bấm Xác nhận gộp; từ chối thì không đổi gì. | XF-29 bước 1; mục 12; 0.4.0 (S3-27, D34) |
| BR-M03-126 | PHẢI | Hồ sơ giữ và hồ sơ bị gộp PHẢI là hai khách khác nhau, cùng chưa ẩn danh hoá (`IsAnonymized` false) và cùng chưa bị gộp (`MergedIntoId` trống). Vi phạm thì chặn và hiện "Hai hồ sơ phải khác nhau, chưa ẩn danh hoá và chưa bị gộp". Hai hồ sơ PHẢI cùng `HotelId`, bằng `HotelId` của lệnh CMD-07 và khách sạn đã chọn; ô tìm hồ sơ còn lại chỉ tìm trong khách sạn đó, và hai hồ sơ khác `HotelId` thì máy chủ từ chối CMD-07, hiện "Hai hồ sơ phải cùng khách sạn" và không đổi gì (INV-05, INV-37). Người dùng chọn hồ sơ giữ; hệ thống KHÔNG tự chọn. | XF-29 bước 1; CMD-07; INV-05; INV-37; D75; 0.4.0 |
| BR-M03-127 | PHẢI | GATE-11 với `Operation` gộp khách chạy mọi kiểm tra đã đăng ký cho cả hai hồ sơ, kèm `HotelId` của hai hồ sơ, rồi gộp kết quả (BR-M03-086). Kiểm sẵn của chủ cổng: lý do bắt buộc (BR-M03-125). MOD-06 trả vướng mức chặn khi một trong hai hồ sơ đang ở một phòng-đơn Checkin, mức cảnh báo khi hồ sơ có phòng-đơn Booked. MOD-07 trả vướng mức chặn mã `KHAI_BAO_CHUA_GUI` khi một trong hai hồ sơ có hồ sơ khai báo lưu trú Sẵn sàng, Đã xuất hoặc Lỗi (hồ sơ Chưa đủ không chặn, hồ sơ Đã khai báo giữ nguyên). MOD-09 trả vướng mức chặn khi một trong hai hồ sơ là người mua cần của hoá đơn nháp. MOD-13 trả vướng mức cảnh báo khi một trong hai hồ sơ có khiếu nại chưa đóng (GATE-11 áp cho cả ẩn danh hoá và gộp khách), kèm cờ cắt "danh sách có thể chưa đủ" khi MOD-13 hết CF-12 giây lúc đọc, hiện ở hộp thoại xác nhận gộp như BR-M03-177. Vướng mức cảnh báo hiện trong hộp thoại xác nhận (BR-M03-115). | GATE-11; XF-29 bước 2; 0.4.0; 0.4.1 (OQ-M03-030 đã đóng) |
| BR-M03-128 | PHẢI | Việc ghi là một giao dịch TX-20 (lệnh CMD-07): khoá `Customer` độc quyền cho cả hai hồ sơ theo `Id` tăng dần (không lấy khoá `TimeSystem` vì chỉ ghi hồ sơ khách, không ghi số liệu theo ngày; TX-20, D75), chạy lại GATE-11 và so trạng thái mong đợi của hai hồ sơ (`IsAnonymized`, `MergedIntoId` và `UpdatedDate` như lúc mở hộp thoại). Có vướng mức chặn mới hoặc hồ sơ đã đổi thì trả `ERR-STATE` với thông điệp "Dữ liệu đã thay đổi, vui lòng tải lại rồi làm lại" và không đổi gì. MOD-06 gán khách vào phòng-đơn giữ khoá chia sẻ `Customer` (TX-10) nên việc gán chạy xen vào bị chờ. Lỗi ở bất kỳ bước ghi nào thì giao dịch hoàn tác toàn bộ. | XF-29 bước 3; TX-20; TX-10; 0.4.0 |
| BR-M03-129 | PHẢI | Trong TX-20: đặt `MergedIntoId` của hồ sơ bị gộp bằng `Id` hồ sơ giữ; ghi đè bảy cột cá nhân của hồ sơ bị gộp như BR-M03-088 (`FullName` thành "ĐÃ ẨN DANH"; `IdentificationCard`, `Birthday`, `Phone`, `Email`, `Address` và `Note` thành trống); đặt `IsAnonymized` true như BR-M03-089, để mọi kiểm tra "khách đã ẩn danh hoá" áp dụng cho hồ sơ bị gộp. Hồ sơ giữ KHÔNG đổi cột cá nhân nào; chỉ đổi các dòng đồng ý (BR-M03-130) và `UpdatedDate`, `UpdatedUser`. Việc che và đặt `IsAnonymized` ở hồ sơ bị gộp theo XF-29 bước 3. | XF-29 bước 3 và XF-24 bước 3 (hợp đồng 0.4.41, che cả `Note`); 0.4.0; 0.4.1 (OQ-M03-030 đã đóng) |
| BR-M03-130 | PHẢI | Đồng ý nhận thông báo của hồ sơ giữ lấy giá trị chặt nhất của mỗi kênh đang định nghĩa: `IsAllowed` true chỉ khi cả hai hồ sơ có dòng của kênh đó và cùng true; một hồ sơ thiếu dòng hoặc false thì kết quả false. Kênh hồ sơ giữ chưa có dòng thì thêm dòng mới (`IsAllowed` false, `ConsentSource` trống). `ConsentSource` của dòng hồ sơ giữ không đổi khi `IsAllowed` của dòng đó giữ nguyên giá trị; khi giá trị chặt nhất làm `IsAllowed` đổi từ true sang false thì `ConsentSource` về trống, như khi tắt đồng ý ở M03-F04 (BR-M03-168). Mọi dòng đồng ý của hồ sơ bị gộp bị xoá và KHÔNG ĐƯỢC tạo lại (BR-M03-078). | XF-29 bước 3; S3-27; 0.4.0; BR-M03-168; D91 |
| BR-M03-131 | PHẢI | Ghi `AuditLog` trong TX-20 với `HotelId` của hai hồ sơ, theo mục 12 của hợp đồng (trước và sau của `MergedIntoId`, `IsAnonymized` và `CustomerChannelConsent` từng kênh): một dòng `FieldName` "MergedIntoId" của hồ sơ bị gộp (`OldValue` trống, `NewValue` là `Id` hồ sơ giữ); một dòng `FieldName` "IsAnonymized" của hồ sơ bị gộp (`OldValue` false, `NewValue` true); với mỗi kênh có dòng đồng ý ở một trong hai hồ sơ mà `IsAllowed` đổi hoặc bị xoá thì một dòng `FieldName` "CustomerChannelConsent.Channel" kèm số kênh, `RecordId` là mã khách của dòng đồng ý đó (hồ sơ giữ: `OldValue` và `NewValue` là true hoặc false; hồ sơ bị gộp: `OldValue` là giá trị đã xoá, `NewValue` trống). `OldValue` và `NewValue` KHÔNG ĐƯỢC chứa giá trị cũ của cột cá nhân của hồ sơ bị gộp (D32, như BR-M03-091). Theo CO-3 (hợp đồng 0.4.43) core PHẢI cung cấp mã hành động `M03-F07-MERGE` không chép giá trị cũ của cột cá nhân (BR-M03-062, phép kiểm AC-M03-126); core chưa có mã này mà tự ghi chênh lệch từng dòng khi che cột cá nhân thì giá trị cũ ở lại nhật ký của core theo ngoại lệ pháp lý (BR-M03-091, BR-M03-062, AC-M03-195). Lý do ghi ở nhật ký thao tác của core. | XF-29 bước 3; mục 12; D32; 0.4.0; 0.4.1 (OQ-M03-030 đã đóng); 0.4.4 |
| BR-M03-132 | PHẢI | Sau TX-20, hệ thống phát EV-30 vào `EventOutbox` trong cùng giao dịch, mang mã hồ sơ giữ, mã hồ sơ bị gộp, thời điểm và người thực hiện; phong bì mang `HotelId` của hai hồ sơ (DC-10). MOD-06, MOD-07, MOD-09, MOD-14 nhận không đồng bộ và tự đổi tham chiếu khách trong bảng của chính mình; MOD-03 KHÔNG ghi chéo vào bảng của module khác. Bên nhận truy vấn theo mã khách kèm `HotelId` của phong bì và chỉ ghi vào bảng của chính mình trên bản ghi tìm được (INV-05). Hồ sơ khai báo lưu trú (bảng có khoá duy nhất theo mã khách và phòng-đơn) xử lý theo XF-29 bước 4 (D91): (1) hồ sơ Đã khai báo của hồ sơ bị gộp ở phòng-đơn mà hồ sơ giữ chưa có hồ sơ khai báo thì bên nhận đổi `CustomerId` sang hồ sơ giữ, giữ nguyên `Status` và dữ liệu đã khai, để lần làm mới sau so nội dung theo SM-07; bên nhận không tạo hồ sơ mới cho hồ sơ giữ nên không nhắc khai báo lại cùng lượt lưu trú và NA-05 không báo quá hạn giả; (2) đổi mã khách gây trùng khoá (cả hai khách cùng ở một phòng-đơn): bên nhận giữ dòng của hồ sơ giữ, đặt dòng của hồ sơ bị gộp cờ lỗi thời `IsObsolete` true, xoá dữ liệu cá nhân đã sao nếu dòng đó chưa khai báo, còn dòng Đã khai báo giữ nguyên văn tới hết CF-25 và chỉ đặt cờ. | XF-29 bước 4; EV-30; CMD-07; INV-05; 0.4.0; 0.4.2; 0.4.43 (D91) |
| BR-M03-133 | KHÔNG ĐƯỢC | Gộp khách KHÔNG hoàn tác: hệ thống KHÔNG có nút hoặc lệnh tách hồ sơ đã gộp. Hệ thống KHÔNG chép cột cá nhân từ hồ sơ bị gộp sang hồ sơ giữ; hồ sơ giữ cần bổ sung thông tin thì người dùng sửa hồ sơ giữ ở M03-F03 trước khi gộp, vì sau gộp hồ sơ bị gộp đã che. | XF-29; 0.4.0 |
| BR-M03-134 | PHẢI | Hồ sơ bị gộp (`MergedIntoId` khác trống) chỉ đọc: các nút Sửa, Đồng ý nhận thông báo, Ẩn danh hoá và Gộp khách khoá (BR-M03-061); danh sách khách hiện `FullName` là "ĐÃ GỘP VÀO" kèm `FullName` của hồ sơ giữ; tìm nhanh của VW-09 không trả hồ sơ này (BR-M03-057); hồ sơ giữ có hồ sơ bị gộp trỏ tới KHÔNG xoá được (BR-M03-059). | XF-29; 0.4.0 |
| BR-M03-135 | PHẢI | CMD-07 mang `RequestId` (DC-08); gửi lại cùng `RequestId` trả kết quả của lần đầu (`ERR-DUP`) và không gộp lần hai. `HotelId` của lệnh và của khoá chống lặp là khách sạn của hai hồ sơ (DC-08, CMD-07). | DC-08; CMD-07; INV-19; D75; 0.4.0; 0.4.1 (OQ-M03-027 đã đóng) |
| BR-M03-157 | PHẢI | Gộp khách KHÔNG đổi `IdentificationType` của hồ sơ giữ và KHÔNG chép loại giấy tờ hay số giấy tờ từ hồ sơ bị gộp sang hồ sơ giữ (BR-M03-133): hồ sơ giữ giữ nguyên số giấy tờ và loại của mình. Hồ sơ bị gộp giữ `IdentificationType` như khách đã ẩn danh hoá (BR-M03-156) trong khi bảy cột cá nhân của nó bị che (BR-M03-129). Hồ sơ giữ cần bổ sung số giấy tờ và loại thì người dùng sửa hồ sơ giữ ở M03-F03 trước khi gộp. | D88; XF-29 bước 3; hợp đồng VW-09 |

#### Luồng
Không áp dụng luồng chuẩn LF-M03-01, LF-M03-02, LF-M03-03, LF-M03-04 vì chức năng là một thao tác ghi riêng. Luồng riêng (XF-29):

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Người dùng | Bấm Gộp khách trên dòng khách, chọn hồ sơ còn lại bằng ô tìm trong M03-F03 (chỉ khách của khách sạn đã chọn), chọn Hồ sơ giữ, nhập lý do (XF-29 bước 1) | Thiếu lý do: không lưu, hiện "Bạn phải nhập lý do gộp khách" (BR-M03-125); hai hồ sơ không hợp lệ: chặn (BR-M03-126) |
| 2 | Người dùng | Bấm Xác nhận gộp; hộp thoại xác nhận nêu "Gộp khách không hoàn tác" | Từ chối: dừng, không đổi gì (BR-M03-125) |
| 3 | Hệ thống | Chạy GATE-11 với `Operation` gộp khách (XF-29 bước 2) | Có vướng mức chặn: dừng, hiện toàn bộ vướng gồm mã, thông điệp, mức; vướng mức cảnh báo hiện trong hộp thoại xác nhận (BR-M03-127, BR-M03-115) |
| 4 | Hệ thống | Mở TX-20: khoá `Customer` độc quyền cho hai hồ sơ theo `Id` tăng dần, chạy lại GATE-11, so trạng thái mong đợi | Có vướng mới hoặc hồ sơ đã đổi: `ERR-STATE`, không đổi gì (BR-M03-128) |
| 5 | Hệ thống | XF-29 bước 3: đặt `MergedIntoId`, che bảy cột và đặt `IsAnonymized` của hồ sơ bị gộp, gộp đồng ý nhận thông báo, ghi `AuditLog` | Lỗi một bước: không đổi gì (BR-M03-129, BR-M03-130, BR-M03-131) |
| 6 | Hệ thống | XF-29 bước 4: phát EV-30 vào `EventOutbox` trong cùng giao dịch, rồi commit | Bên nhận chạy sau commit (BR-M03-132) |
| 7 | Hệ thống | Đóng hộp thoại, nạp lại danh sách | Dòng hồ sơ bị gộp hiện "ĐÃ GỘP VÀO" và chỉ đọc (BR-M03-134) |

Bên xử lý khi nhận EV-30 (MOD-03 chỉ mô tả phần của mình):

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | MOD-06 | Nhận EV-30: đổi tham chiếu khách của hồ sơ bị gộp sang hồ sơ giữ trong bảng của MOD-06; khoá duy nhất theo mã khách bị trùng thì xử lý trong bảng của MOD-06 (BR-M03-132) | Phòng-đơn và đơn của hồ sơ bị gộp trỏ hồ sơ giữ |
| 2 | MOD-07 | Nhận EV-30: đổi tham chiếu khách trong hồ sơ khai báo lưu trú chưa khai báo; đổi `CustomerId` của hồ sơ Đã khai báo sang hồ sơ giữ khi hồ sơ giữ chưa có hồ sơ cùng phòng-đơn (giữ nguyên `Status` và dữ liệu đã khai); khi đổi gây trùng khoá (cả hai khách cùng ở một phòng-đơn) thì giữ dòng của hồ sơ giữ, đặt dòng của hồ sơ bị gộp `IsObsolete` true và xoá dữ liệu cá nhân đã sao nếu chưa khai báo | Hồ sơ Đã khai báo không bị nhắc khai báo lại cùng lượt lưu trú; dòng Đã khai báo trùng khoá giữ nguyên văn, chỉ đặt cờ (BR-M03-132) |
| 3 | MOD-09 | Nhận EV-30: đổi tham chiếu khách trong bảng của MOD-09 | Chứng từ đã ký do MOD-09 xử lý theo thời hạn lưu CF-09 |
| 4 | MOD-14 | Nhận EV-30: đổi tham chiếu khách trong nhật ký gửi của MOD-14 | Nhật ký gửi còn nguyên nội dung |

#### Hậu điều kiện
Sau gộp thành công: hồ sơ bị gộp có `MergedIntoId` bằng mã hồ sơ giữ, `IsAnonymized` true, bảy cột cá nhân đã che và không còn dòng đồng ý; hồ sơ giữ giữ nguyên cột cá nhân và có đồng ý nhận thông báo theo giá trị chặt nhất; EV-30 nằm trong `EventOutbox`; tìm nhanh của VW-09 không trả hồ sơ bị gộp; module nhận EV-30 đổi tham chiếu sau commit. Core có nhật ký kèm lý do. Không hoàn tác.

#### Nghiệm thu
AC-M03-001, AC-M03-002, AC-M03-003, AC-M03-108, AC-M03-109, AC-M03-110, AC-M03-111, AC-M03-112, AC-M03-113, AC-M03-114, AC-M03-115, AC-M03-116, AC-M03-117, AC-M03-118, AC-M03-119, AC-M03-120, AC-M03-124, AC-M03-135, AC-M03-154, AC-M03-186, AC-M03-190, AC-M03-192.

#### Nguồn
Hợp đồng XF-29, CMD-07, GATE-11, TX-20, EV-30, VW-09, INV-22, mục 12, mục 2.3 (luồng đề xuất, SRS cũ không có, D34); báo cáo review M3-18, S3-27 (phiếu 0.4.0); D75; D88; D91 (hợp đồng 0.4.43: XF-29 bước 4, CO-3).

