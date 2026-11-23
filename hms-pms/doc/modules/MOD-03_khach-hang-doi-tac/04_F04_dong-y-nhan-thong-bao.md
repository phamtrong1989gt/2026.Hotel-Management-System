---
part_of: MOD-03
file: 04_F04_dong-y-nhan-thong-bao.md
kind: function
function: M03-F04
read_first: 00_index.md
also_read: [01_quy-tac-chung.md, 05_du-lieu.md, 07_nghiem-thu_F04.md]
---
### M03-F04 Đồng ý nhận thông báo

#### Mục đích
Cho phép xem và đổi việc khách đồng ý nhận thông báo qua từng kênh (Email, SMS), thay cho hai cờ nhận email và nhận SMS của hồ sơ khách cũ. MOD-14 kiểm giá trị này trước khi gửi thông báo nhắc và tiếp thị qua email hoặc SMS; thông báo giao dịch (xác nhận đặt phòng, huỷ, hoá đơn) không kiểm (GAP-12).

#### Tác nhân và tiền điều kiện
Lễ tân, Nhân viên chăm sóc khách hàng. Phạm vi `per_hotel`: khách sạn đã chọn khi vào M03-F03, chọn rồi không đổi (D13); hộp thoại mở từ danh sách khách hoặc hộp thoại sửa khách nên dùng khách sạn của màn đó; khi M03-F03 đang xem khách sạn khác với khách sạn chọn lúc mở thì chức năng này khoá (BR-M03-138). Tiền điều kiện: người dùng đã đăng nhập qua core; khách đã tồn tại trong khách sạn đó. Khách đã ẩn danh hoá không có dòng đồng ý và không đổi được (BR-M03-078). Lệnh CMD-09 (ghi đồng ý bật, BR-M03-167) do MOD-06 và M03-F03 gọi, không có màn hình riêng ở chức năng này.

#### Hành động và nút

| Mã hành động | Nút hoặc điều khiển | Mô tả | Điều kiện hiển thị hoặc khoá |
|---|---|---|---|
| M03-F04-VIEW | Nút Đồng ý nhận thông báo trên dòng khách của danh sách và trong hộp thoại sửa khách | Mở hộp thoại hiện từng kênh đang định nghĩa (Email, SMS) với công tắc Đồng ý, kèm người đổi gần nhất và thời điểm đổi gần nhất | Luôn hiện; với khách đã ẩn danh hoá hộp thoại không có kênh nào |
| M03-F04-EDIT | Công tắc Đồng ý của từng kênh; nút Lưu | Đổi `IsAllowed` của một hoặc nhiều kênh | Công tắc và nút Lưu khoá với khách đã ẩn danh hoá; nút Lưu khoá khi chưa đổi công tắc nào hoặc đang xử lý |
| - | Nút Đóng | Đóng hộp thoại không lưu | Luôn hiện trong hộp thoại |

#### Trường dữ liệu

| Trường | Kiểu | Bắt buộc | Giới hạn | Mặc định | Quy tắc |
|---|---|---|---|---|---|
| `HotelId` | int, tham chiếu `Hotel` | có | bằng `HotelId` của khách, không đổi sau khi tạo | `HotelId` của khách | BR-M03-072, BR-M03-136 |
| `CustomerId` | int, tham chiếu `Customer` | có | khách chưa ẩn danh hoá | khách đã chọn | BR-M03-072, BR-M03-078 |
| `Channel` | tinyint | có | 0 Email; 1 SMS; giá trị mới thêm ở cuối (EP-03) | - | BR-M03-072, BR-M03-073 |
| `IsAllowed` | bit | có | true hoặc false | false khi tạo khách mới (chưa đồng ý) | BR-M03-074, BR-M03-075, BR-M03-076, BR-M03-077 |
| `ConsentSource` | nvarchar | không | tối đa 30 ký tự; `HOP_THOAI`, `FORM_KHACH` hoặc `CHECK_IN`; trống ở dòng mặc định chưa đồng ý, ở dòng tắt đồng ý và ở dòng cũ | trống | BR-M03-167, BR-M03-168 |
| `CreatedDate` | datetime2 | có | - | thời điểm tạo dòng | BR-M03-079 |
| `CreatedUser` | int, mã người dùng của core | có | - | người dùng đang đăng nhập | BR-M03-079 |
| `UpdatedDate` | datetime2 | không | - | trống | BR-M03-079 |
| `UpdatedUser` | int, mã người dùng của core | không | - | trống | BR-M03-079 |

#### Quy tắc áp dụng
Quy tắc chung: BR-M03-001, BR-M03-002, BR-M03-003, BR-M03-136, BR-M03-138.

| Mã | Từ khoá | Quy tắc | Nguồn |
|---|---|---|---|
| BR-M03-072 | PHẢI | Mỗi khách có tối đa một dòng `CustomerChannelConsent` cho mỗi kênh; khoá duy nhất là (`HotelId`, `CustomerId`, `Channel`). Mỗi dòng mang `HotelId` bằng `HotelId` của khách và không đổi sau khi tạo; dòng có `HotelId` khác `HotelId` của khách bị từ chối và không ghi (BR-M03-136). | Hợp đồng mục 2.3; EP-03; INV-37 |
| BR-M03-073 | PHẢI | `Channel` có giá trị Email (0) và SMS (1). Thêm kênh mới là thêm giá trị ở cuối, không đổi số của giá trị cũ (EP-03, CR-02); hộp thoại liệt kê mọi kênh đang định nghĩa, không cần sửa lược đồ. | EP-03; CR-02; DB Phần E (ENotificationChannel) |
| BR-M03-074 | PHẢI | Khi tạo khách mới (M03-F03 hoặc CMD-04), hệ thống ghi một dòng cho mỗi kênh đang định nghĩa với `IsAllowed` false (chưa đồng ý) và `HotelId` của khách, trong cùng giao dịch với việc ghi khách. Khi khách đồng ý nhận thông báo nhắc và tiếp thị, đồng ý được ghi bằng một trong ba đường: lễ tân bật công tắc ở hộp thoại Đồng ý nhận thông báo (`ConsentSource` `HOP_THOAI`), ô tick ở form thêm khách (`FORM_KHACH`, BR-M03-165) hoặc ô tick ở hộp thoại Check-in của MOD-06 (`CHECK_IN`), hai đường sau đi qua CMD-09 (BR-M03-167); ô tick mặc định không tick. [CẦN XÁC NHẬN: OQ-M03-024] | M3-19, M3-20; GAP-12; PC-5; 0.4.0 (OQ-M03-012 đã đóng) |
| BR-M03-075 | PHẢI | Kênh chưa có dòng của khách (ví dụ kênh thêm sau khi khách đã tạo) được coi là không đồng ý: VW-09 trả `IsAllowed` false cho kênh đó và hộp thoại hiện công tắc tắt. | CR-07; GAP-12; 0.4.0 |
| BR-M03-076 | PHẢI | `IsAllowed` áp dụng cho thông báo nhắc và tiếp thị gửi cho khách qua email hoặc SMS: chào mừng khi Check-in (EV-03), nhắc trước ngày Check-in và nhắc trước giờ Check-out (EV-17) và chúc mừng sinh nhật. Thông báo giao dịch (xác nhận đặt phòng EV-01, huỷ hoặc NoShow EV-09, hoá đơn EV-12, đơn được sửa EV-20 gửi người đặt) là ngoại lệ có chủ đích: KHÔNG kiểm `IsAllowed`; nhắc hạn giữ phòng (EV-17 loại `HOLD_UNTIL`) là thông báo vận hành nội bộ gửi kênh Internal cho quản lý nên cũng KHÔNG kiểm. Việc kiểm tại lúc gửi do MOD-14 làm (XF-17 bước 1); MOD-03 chỉ lưu và công bố giá trị. [CẦN XÁC NHẬN: OQ-M03-024] | GAP-12; XF-17 bước 1; PC-5; `M19_ThongBaoTuDong.md` mục 3; 0.4.0 (M3-19, M3-20, M4-06); 0.4.1 |
| BR-M03-077 | PHẢI | Đổi `IsAllowed` có hiệu lực ngay cho thông báo gửi sau thời điểm lưu; VW-09 (kèm `HotelId`, chỉ trả dòng của khách sạn đó) công bố `HotelId`, `CustomerId`, `Channel`, `IsAllowed` của giá trị mới nhất. | VW-09; GAP-12 |
| BR-M03-078 | PHẢI | Chỉ khách chưa ẩn danh hoá mới đổi được đồng ý. Khi ẩn danh hoá khách (M03-F05), mọi dòng đồng ý của khách bị xoá và KHÔNG ĐƯỢC tạo lại. Khi gộp khách (M03-F07), dòng đồng ý của hồ sơ bị gộp bị xoá và dòng của hồ sơ giữ lấy giá trị chặt nhất (BR-M03-130). | XF-24 bước 3; XF-29 bước 3 |
| BR-M03-079 | PHẢI | Mỗi dòng có `CreatedDate` và `CreatedUser` tự điền khi tạo; `UpdatedDate` và `UpdatedUser` tự điền ở mỗi lần đổi `IsAllowed`; core ghi nhật ký trước và sau của lần đổi, gồm cả `ConsentSource` (BR-M03-002, BR-M03-168). | DB quy ước audit (AUD4); D89 |
| BR-M03-167 | PHẢI | Lệnh CMD-09 Ghi đồng ý nhận thông báo (hợp đồng 0.4.40, D89): tham số `HotelId`, `CustomerId` (cùng `HotelId`, INV-37), kênh (`Email` hoặc `Sms`), `IsAllowed` (chỉ nhận true; tắt đồng ý chỉ làm ở hộp thoại của M03-F04), `ConsentSource` (`FORM_KHACH` hoặc `CHECK_IN`; giá trị khác bị từ chối) và `RequestId` (DC-08). Người gọi là MOD-06 (thêm khách và hộp thoại Check-in) và M03-F03 (ô tick của form thêm khách, BR-M03-165); mỗi lệnh chỉ nhận MỘT kênh nên một ô tick "Email, SMS" gọi hai lệnh (BR-M03-176). Chạy trong TX-25: khoá `Customer` độc quyền, không lấy khoá `TimeSystem` vì chỉ ghi hồ sơ khách (như TX-09); đọc lại khách dưới khoá: khách đã ẩn danh hoá (`IsAnonymized` true) hoặc đã bị gộp (`MergedIntoId` khác trống) thì từ chối `ERR-STATE` "Khách đã ẩn danh hoá hoặc đã gộp, không ghi được đồng ý nhận thông báo" và không ghi; khách có `HotelId` khác `HotelId` của lệnh thì từ chối (INV-37). Kênh chưa có dòng thì thêm dòng `IsAllowed` true; kênh có `IsAllowed` false thì đổi sang true, điền `ConsentSource`, `UpdatedDate`, `UpdatedUser`; kênh đã `IsAllowed` true thì giữ nguyên giá trị và chỉ điền `ConsentSource` khi còn trống. Ghi `AuditLog` trước và sau kèm nguồn trong cùng giao dịch. Lệnh riêng: lỗi CMD-09 KHÔNG hoàn tác việc thêm khách hay Check-in của bên gọi; không gọi lệnh thì khách vẫn chưa đồng ý (GAP-12). | CMD-09 (hợp đồng 0.4.41); TX-25; GAP-12; INV-22; INV-37; D89 |
| BR-M03-168 | PHẢI | `CustomerChannelConsent.ConsentSource` (nvarchar tối đa 30 ký tự, trống được với dòng cũ, CR-01) là mã nguồn ghi nhận đồng ý, làm bằng chứng đồng ý (D89): `HOP_THOAI` (hộp thoại Đồng ý nhận thông báo của M03-F04), `FORM_KHACH` (ô tick của form thêm khách, CMD-09), `CHECK_IN` (hộp thoại Check-in, CMD-09); giá trị thêm sau chỉ thêm ở cuối (CR-02). Hộp thoại M03-F04 bật công tắc kênh (false sang true) thì ghi `HOP_THOAI` (ghi đè nguồn cũ vì lần bật mới là bằng chứng mới); tắt công tắc (true sang false) thì `ConsentSource` về trống; dòng mặc định chưa đồng ý có `ConsentSource` trống. VW-09 công bố `ConsentSource` cùng `IsAllowed` cho MOD-14 đọc. Đường nhận yêu cầu từ chối từ liên kết trong tin là việc của MOD-14 giai đoạn sau; sức chứng minh của nguồn đồng ý chờ pháp chế [CẦN XÁC NHẬN: OQ-M03-046]. | D89; R6-03-07; PC-5; CR-02 |
| BR-M03-176 | PHẢI | Một ô tick đồng ý "Email, SMS" là hai lệnh CMD-09 (hợp đồng 0.4.41, CMD-09; D89). (1) Mỗi lệnh nhận đúng MỘT kênh (`Email` hoặc `Sms`), `IsAllowed` chỉ true, `ConsentSource` `FORM_KHACH` hoặc `CHECK_IN`; khi ô được tick, bên gọi gọi lệnh kênh Email rồi lệnh kênh Sms, mỗi lệnh một TX-25 và một `RequestId` riêng (DC-08). (2) Hai lệnh độc lập: lỗi lệnh sau KHÔNG hoàn tác lệnh trước đã thành công, và lệnh kênh Sms vẫn được gọi khi lệnh kênh Email lỗi (M03-F03 làm vậy ở form thêm khách; MOD-06 làm theo quy tắc của mình). (3) Hộp thoại của form thêm khách nêu kênh chưa ghi được: "Đã thêm khách; chưa ghi được đồng ý nhận thông báo qua [Email, SMS hoặc Email và SMS], hãy bật ở hộp thoại Đồng ý nhận thông báo" (BR-M03-165); khách đã ẩn danh hoá hoặc đã gộp thì từng lệnh trả `ERR-STATE` (BR-M03-167). (4) VW-09 công bố từng dòng `CustomerChannelConsent` (kênh, `IsAllowed`, `ConsentSource`; nhóm (c), BR-M03-071) cùng `IsAnonymized` và `MergedIntoId` (nhóm (b)) để MOD-06 quyết định ẩn ô tick với khách đã đồng ý cả hai kênh, đã ẩn danh hoá hoặc đã gộp; MOD-03 chỉ cung cấp dữ liệu, không quyết định giao diện của MOD-06. | CMD-09 (hợp đồng 0.4.41); TX-25; DC-08; D89 |

#### Luồng
Không áp dụng luồng chuẩn LF-M03-01, LF-M03-02, LF-M03-03, LF-M03-04 vì chức năng không có danh sách, thêm và xoá riêng (dòng đồng ý tự sinh khi tạo khách). Luồng riêng:

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Người dùng | Bấm Đồng ý nhận thông báo trên dòng khách | Hộp thoại nạp lại các dòng đồng ý mới nhất; mỗi kênh đang định nghĩa một hàng; kênh chưa có dòng hiện công tắc tắt (BR-M03-075) |
| 2 | Người dùng | Bật hoặc tắt công tắc của một hoặc nhiều kênh rồi bấm Lưu | Hệ thống kiểm khách chưa ẩn danh hoá |
| 3 | Hệ thống | Khách đã ẩn danh hoá | Từ chối, hiện "Khách đã ẩn danh hoá, không đổi được đồng ý nhận thông báo", không ghi (BR-M03-078) |
| 4 | Hệ thống | Hợp lệ | Với mỗi kênh đổi: sửa dòng, hoặc thêm dòng nếu chưa có; bật thì ghi `ConsentSource` `HOP_THOAI`, tắt thì `ConsentSource` về trống (BR-M03-168); điền `UpdatedDate` và `UpdatedUser` (hoặc `CreatedDate` và `CreatedUser` cho dòng mới); core ghi nhật ký trước và sau (BR-M03-079) |
| 5 | Hệ thống | Sau khi ghi | Đóng hộp thoại; danh sách khách nạp lại cột đồng ý email và đồng ý SMS |
| 6 | MOD-14 | Khi gửi thông báo nhắc hoặc tiếp thị (XF-17 bước 1), đọc VW-09 kèm `HotelId` của khách; thông báo giao dịch không đọc | Không gửi và ghi nhật ký bỏ qua nếu `IsAllowed` false hoặc không có dòng; bước này do MOD-14 thực hiện (BR-M03-076) |

#### Hậu điều kiện
Sau lưu thành công: `IsAllowed` của các kênh đã đổi có giá trị mới, `UpdatedDate` và `UpdatedUser` được điền; thông báo nhắc và tiếp thị qua email hoặc SMS gửi sau đó theo giá trị mới; kênh bật có `ConsentSource` là nguồn của lần bật gần nhất, kênh tắt có `ConsentSource` trống. Core có nhật ký trước và sau.

#### Nghiệm thu
AC-M03-001, AC-M03-002, AC-M03-003, AC-M03-056, AC-M03-057, AC-M03-058, AC-M03-059, AC-M03-060, AC-M03-061, AC-M03-095, AC-M03-131, AC-M03-170, AC-M03-171, AC-M03-172, AC-M03-173, AC-M03-174, AC-M03-181.

#### Nguồn
`03_KhachHangDoiTac/03_Customer.md` mục 3 và 5 (hai cờ nhận email và SMS cũ); `M19_ThongBaoTuDong.md` mục 1 và 3; DB Phần B.8 (`NotificationLog`, `CustomerId`), Phần E (ENotificationChannel); hợp đồng mục 2.3, GAP-12, EP-03, XF-17, XF-29; PC-5; báo cáo review M3-19, M3-20, M4-06 (phiếu 0.4.0); D75.

