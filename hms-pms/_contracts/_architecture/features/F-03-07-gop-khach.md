---
id: F-03-07
name: Gộp khách
module: CustomerPartner
module_no: 3
actor: QUAN_TRI — Quản trị viên
trang_thai: chot
ma: chua-sinh
sources: [16_NEW_BusinessFlow §2.10 §3, doc/modules/MOD-03_khach-hang-doi-tac/04_F07_gop-khach.md, doc/modules/MOD-03_khach-hang-doi-tac/01_quy-tac-chung.md, doc/modules/MOD-03_khach-hang-doi-tac/05_du-lieu.md, A-10, A-46, A-47, A-55, A-59, A-60, A-62, A-67, A-68, Q-05, Q-40, Q-60, XF-29, CMD-07, GATE-11, TX-20, TX-10, EV-30, DC-02, DC-08, DC-10, INV-05, INV-37, D75, D76, D90, D91, CO-3]
tables:
  - sql-table/Customer.sql | doc-ghi
  - sql-table/CustomerChannelConsent.sql | doc-ghi
  - sql-table/CommandRequest.sql | doc-ghi
enums: [EIdentificationType, ENotificationChannel, EConsentSource, EProcessLogAction]
open: [Q-05]
---

# F-03-07 — Gộp khách

## Mục tiêu
Gộp hai hồ sơ khách trùng của CÙNG một khách sạn thành một: lịch sử lưu trú, đồng ý nhận thông báo và thống kê khách quay lại nằm ở hồ sơ được giữ. Hồ sơ bị gộp bị ghi đè (che) như khi ẩn danh hoá và trỏ tới hồ sơ giữ; **thao tác không hoàn tác**. Hồ sơ của hai khách sạn không gộp được (D75).

Chức năng là chức năng của key K72 ở luồng 10 (tệp luồng `16_NEW_BusinessFlow.md` mục 2.10 và §3), tác nhân Quản trị viên (`QUAN_TRI`, gộp "Người phụ trách dữ liệu" của SRS, A-46):

| Key | Tên | Hành động nhật ký | Trạng thái (từ → sang) | Quyền ở tệp luồng |
|---|---|---|---|---|
| **K72** | Gộp hai hồ sơ khách trùng (lý do bắt buộc, không hoàn tác) | `MergeCustomer` | `KH.BinhThuong` → `KH.DaGop` (áp cho hồ sơ bị gộp; hồ sơ giữ vẫn `KH.BinhThuong`) | `Customer/Merge` |

Hồ sơ bị gộp là trạng thái cuối `KH.DaGop`: `IsAnonymized` true và `MergedIntoId` trỏ hồ sơ giữ; chỉ đọc, không hoàn tác (A-47). Lệnh gộp là CMD-07, giao dịch TX-20, cổng GATE-11 (XF-29).

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO và có quyền `Customer/Merge` (hành động nhạy cảm có mã riêng `M03-F07-MERGE`, khai `default: deny` khi bật phân quyền; luồng phẳng giai đoạn 1 cấp cho vai trò quản trị, A-09, D12).
- Có hai hồ sơ khác nhau cùng `HotelId` (khách sạn đang mở), đều chưa ẩn danh hoá (`IsAnonymized` false) và chưa bị gộp (`MergedIntoId` trống).
- Hộp thoại mở từ danh sách khách (F-03-03) đang xem đúng khách sạn đang mở; khi danh sách đang xem khách sạn khác thì chức năng khoá.
- GATE-11 với `Operation` gộp khách không còn vướng mức chặn. Bên đăng ký kiểm là MOD-06 (F-06-09, R-06-09-30), MOD-07 (F-07-06, R-07-06-16), MOD-09 (F-09-01, R-09-01-43), MOD-13 (F-13-01, R-13-01-29); khi chưa có bên đăng ký, GATE-11 chỉ có kiểm sẵn của chủ cổng (lý do bắt buộc).

## Luồng chính
**Gộp khách — key K72 `MergeCustomer` (hồ sơ bị gộp: `KH.BinhThuong` → `KH.DaGop`)** (M03-F07-MERGE)
1. Người dùng bấm Gộp khách trên dòng khách: hộp thoại mở với khách của dòng là một trong hai hồ sơ; giao diện sinh MỘT `RequestId` cho ý định này và giữ nó khi bấm lại hoặc tải lại.
2. Chọn hồ sơ còn lại bằng ô tìm (chỉ khách của khách sạn đang mở, chưa ẩn danh hoá, chưa bị gộp), CHỌN hồ sơ giữ (hệ thống không tự chọn) và nhập lý do.
3. Người dùng có thể bấm Kiểm tra điều kiện: hệ thống chạy GATE-11 cho cả hai hồ sơ và hiện danh sách vướng (mã, thông điệp, mức), không đổi dữ liệu.
4. Bấm tiếp tục: hệ thống chạy GATE-11. Có vướng mức chặn thì dừng và hiện toàn bộ vướng. Không có thì mở hộp xác nhận nêu "Gộp khách không hoàn tác", họ tên, số giấy tờ nguyên văn, quốc tịch, điện thoại của hai hồ sơ và các vướng mức cảnh báo (kể cả cờ "danh sách có thể chưa đủ"). Từ chối thì không đổi gì.
5. Bấm Xác nhận gộp: máy chủ tra `RequestId` (đã Thành công thì trả kết quả cũ, không gộp lần hai), mở giao dịch TX-20, khoá độc quyền hai hàng `Customer` theo `Id` tăng dần, chạy lại GATE-11 và so trạng thái mong đợi của hai hồ sơ. Có vướng chặn mới hoặc hồ sơ đã đổi thì `ERR-STATE`, không ghi.
6. Hợp lệ: ở hồ sơ bị gộp đặt `MergedIntoId`, ghi đè bảy cột cá nhân, đặt `IsAnonymized` true; gộp đồng ý nhận thông báo vào hồ sơ giữ theo giá trị chặt nhất và xoá mọi dòng đồng ý của hồ sơ bị gộp; lõi ghi nhật ký; ghi EV-30 vào hàng đợi sự kiện trong cùng giao dịch; commit.
7. Đóng hộp thoại và nạp lại danh sách: dòng hồ sơ bị gộp hiện "ĐÃ GỘP VÀO [họ tên hồ sơ giữ]" và chỉ đọc. Module nhận EV-30 tự đổi tham chiếu khách trong bảng của mình sau commit.

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-03-07-1 | Chức năng thuộc key K72 `MergeCustomer` (quyền `Customer/Merge`): đổi hồ sơ bị gộp từ `KH.BinhThuong` sang `KH.DaGop` và ghi nhật ký với đúng hành động đó; hồ sơ giữ không đổi trạng thái. Không hoàn tác, không có key tách hồ sơ. | 16_NEW_BusinessFlow §3, A-47, BR-M03-133 |
| R-03-07-2 | Hai hồ sơ PHẢI cùng `HotelId`, bằng `HotelId` của lệnh CMD-07 và của khách sạn đang mở; ô tìm hồ sơ còn lại chỉ tìm trong khách sạn đó. Hai hồ sơ khác `HotelId` thì máy chủ từ chối CMD-07 với "Hai hồ sơ phải cùng khách sạn", không đổi gì, không phát EV-30. | BR-M03-126, BR-M03-001, BR-M03-136, INV-05, INV-37, D75 |
| R-03-07-3 | Khi danh sách khách (F-03-03) đang xem khách sạn khác với khách sạn đang mở thì nút mở chức năng khoá; gộp chỉ làm ở khách sạn đang mở. | BR-M03-138, D76 |
| R-03-07-4 | Hồ sơ giữ và hồ sơ bị gộp PHẢI là hai khách khác nhau, cùng chưa ẩn danh hoá và cùng chưa bị gộp; vi phạm thì chặn và hiện "Hai hồ sơ phải khác nhau, chưa ẩn danh hoá và chưa bị gộp". Nút Gộp khách ở dòng khoá khi khách của dòng đã ẩn danh hoá hoặc đã bị gộp. | BR-M03-126, BR-M03-061 |
| R-03-07-5 | Người dùng CHỌN hồ sơ giữ; hệ thống KHÔNG tự chọn (kể cả theo ngày tạo hay số lần lưu trú). | BR-M03-126 |
| R-03-07-6 | Lý do bắt buộc, 1 đến 500 ký tự sau khi bỏ khoảng trắng đầu cuối; thiếu thì không lưu và hiện "Bạn phải nhập lý do gộp khách"; quá 500 thì nút Xác nhận khoá. Lý do ghi vào nhật ký thao tác của lõi, KHÔNG lưu ở `Customer`. | BR-M03-125, GATE-11 (kiểm sẵn của chủ cổng) |
| R-03-07-7 | Trước khi ghi, hộp xác nhận nêu "Gộp khách không hoàn tác" cùng họ tên, số giấy tờ nguyên văn (không che), quốc tịch và điện thoại của hai hồ sơ, và chỉ ghi khi người dùng bấm Xác nhận gộp; từ chối thì không đổi gì. | BR-M03-125, BR-M03-051, D90 |
| R-03-07-8 | GATE-11 với `Operation` gộp khách chạy MỌI kiểm tra đã đăng ký cho cả hai hồ sơ, kèm `HotelId` của hai hồ sơ, rồi gộp kết quả (mã, thông điệp, mức); có một vướng mức chặn thì dừng và hiện toàn bộ danh sách vướng; vướng mức cảnh báo chỉ hiện trong hộp xác nhận, không chặn. Kiểm tra bên đăng ký chưa trả lời khi hết thời hạn tổng của cổng (CF-31) tính là vướng chặn `QUA_THOI_GIAN`. | BR-M03-086, BR-M03-127, BR-M03-115, GATE-11, CF-31 |
| R-03-07-9 | Các kiểm tra bên đăng ký cho gộp khách: MOD-06 chặn khi một trong hai hồ sơ đang ở phòng-đơn `Checkin`, cảnh báo khi hồ sơ có phòng-đơn `Booked`; MOD-07 chặn mã `KHAI_BAO_CHUA_GUI` khi một hồ sơ có hồ sơ khai báo lưu trú Sẵn sàng, Đã xuất hoặc Lỗi (Chưa đủ không chặn, Đã khai báo giữ nguyên); MOD-09 chặn khi một hồ sơ là người mua cần của hoá đơn nháp; MOD-13 cảnh báo khi một hồ sơ có khiếu nại chưa đóng. Các bên đăng ký đã có tệp chức năng: F-06-09 (R-06-09-30), F-07-06 (R-07-06-16), F-09-01 (R-09-01-43), F-13-01 (R-13-01-29). | BR-M03-127, GATE-11 |
| R-03-07-10 | Cờ cắt: MOD-13 đọc hết trang theo mã khách, hết CF-12 giây thì dừng và trả các vướng đã tìm được kèm cờ "danh sách có thể chưa đủ"; đây là kết quả hợp lệ, KHÔNG phải vướng `QUA_THOI_GIAN` và KHÔNG chặn; hộp xác nhận nêu "Danh sách khiếu nại chưa đóng có thể chưa đủ; hãy kiểm tra ở MOD-13 trước khi xác nhận". Hộp gộp khách KHÔNG có dòng "mô tả khiếu nại sẽ bị ẩn danh" (chỉ ẩn danh hoá phát EV-24). | BR-M03-177, BR-M03-127 |
| R-03-07-11 | Nút Kiểm tra điều kiện chạy GATE-11 với `Operation` gộp khách, hiện danh sách vướng và KHÔNG đổi dữ liệu nào; luôn hiện trong hộp thoại. | M03-F07 Hành động và nút, BR-M03-127 |
| R-03-07-12 | Việc ghi là MỘT giao dịch TX-20 (lệnh CMD-07): khoá `Customer` độc quyền cho cả hai hồ sơ theo `Id` tăng dần (KHÔNG lấy khoá `TimeSystem` vì chỉ ghi hồ sơ khách, không ghi số liệu theo ngày), chạy lại GATE-11, so trạng thái mong đợi của hai hồ sơ (`IsAnonymized`, `MergedIntoId` và `UpdatedDate` như lúc mở hộp thoại). Có vướng chặn mới hoặc hồ sơ đã đổi thì `ERR-STATE` "Dữ liệu đã thay đổi, vui lòng tải lại rồi làm lại", không đổi gì. MOD-06 gán khách vào phòng-đơn giữ khoá chia sẻ `Customer` (TX-10) nên việc gán chạy xen vào bị chờ. | BR-M03-128, TX-20, TX-10, D75 |
| R-03-07-13 | Lỗi ở bất kỳ bước ghi nào thì giao dịch hoàn tác toàn bộ: không cột nào của hai hồ sơ đổi, `MergedIntoId` vẫn trống, không có EV-30, không có dòng nhật ký. | BR-M03-128 |
| R-03-07-14 | Ở hồ sơ bị gộp trong TX-20: đặt `MergedIntoId` bằng `Id` hồ sơ giữ; ghi đè bảy cột cá nhân (`FullName` thành "ĐÃ ẨN DANH"; `IdentificationCard`, `Birthday`, `Phone`, `Email`, `Address`, `Note` thành trống); đặt `IsAnonymized` true để mọi kiểm "khách đã ẩn danh hoá" áp dụng cho hồ sơ bị gộp. `Id`, `Sex`, `NationalityId`, `GuestClassId`, `CareStaffId` giữ nguyên. | BR-M03-129, BR-M03-088, BR-M03-089, OQ-M03-016 (đã đóng), AC-M03-112 |
| R-03-07-15 | Gộp khách KHÔNG che và KHÔNG xoá `IdentificationType` của hồ sơ bị gộp (loại đứng một mình không định danh được người) và KHÔNG đổi, KHÔNG chép loại hay số giấy tờ sang hồ sơ giữ. Vì vậy hồ sơ bị gộp có thể còn loại mà không còn số: ràng buộc "có số thì có loại, số trống thì loại trống" của form và lệnh ghi không áp cho bước che này; `CK_Customer_IdDocPair` của CSDL cho phép ngoại lệ khi `IsAnonymized` true. | BR-M03-157, BR-M03-156, OQ-M03-040, Customer.sql |
| R-03-07-16 | Gộp khách KHÔNG tăng `IdDocRevision`, KHÔNG phát EV-29 và KHÔNG phát EV-24 (đối tượng của gộp là EV-30). | BR-M03-109, BR-M03-110, BR-M03-177 |
| R-03-07-17 | Hồ sơ giữ KHÔNG đổi cột cá nhân nào và KHÔNG nhận cột cá nhân nào của hồ sơ bị gộp; chỉ đổi các dòng đồng ý (R-03-07-19 đến R-03-07-21) và `UpdatedDate`, `UpdatedUser`. Hồ sơ giữ cần bổ sung thông tin thì sửa hồ sơ giữ ở chức năng Khách hàng TRƯỚC khi gộp, vì sau gộp hồ sơ bị gộp đã che. | BR-M03-129, BR-M03-133 |
| R-03-07-18 | Hai CHECK của CSDL là lưới an toàn cho bước che: `CK_Customer_MergedIntoId_Self` (hồ sơ giữ khác hồ sơ bị gộp) và `CK_Customer_MergedIntoId_Anonymized` (`MergedIntoId` khác trống thì `IsAnonymized` true); máy chủ vẫn kiểm trước và trả thông điệp của R-03-07-4. Không có CHECK trạng thái ẩn danh khác vì giá trị che còn chờ pháp chế (Q-05). | Customer.sql, A-62, Q-60, BR-M03-126 |
| R-03-07-19 | Đồng ý nhận thông báo của hồ sơ giữ lấy giá trị CHẶT NHẤT của mỗi kênh đang định nghĩa (Email, SMS): `IsAllowed` true chỉ khi cả hai hồ sơ có dòng của kênh đó và cùng true; một hồ sơ thiếu dòng hoặc false thì kết quả false. Kênh hồ sơ giữ chưa có dòng thì thêm dòng mới với `IsAllowed` false và `ConsentSource` trống. | BR-M03-130, BR-M03-075 |
| R-03-07-20 | `ConsentSource` của dòng hồ sơ giữ không đổi khi `IsAllowed` của dòng đó giữ nguyên giá trị; khi giá trị chặt nhất làm `IsAllowed` đổi từ true sang false thì `ConsentSource` về trống (như khi tắt đồng ý; `CK_CustomerChannelConsent_Source_Allowed`). | BR-M03-130, BR-M03-168, AC-M03-190 |
| R-03-07-21 | Mọi dòng đồng ý của hồ sơ bị gộp bị XOÁ và KHÔNG được tạo lại. | BR-M03-130, BR-M03-078 |
| R-03-07-22 | Nhật ký ghi vào `adm.Log` của lõi cùng giao dịch, mỗi mục một dòng, `ObjectType` / `ObjectId` = chức năng / mã khách, `DepartmentId` = khách sạn: (a) `MergedIntoId` của hồ sơ bị gộp (trước trống, sau là `Id` hồ sơ giữ); (b) `IsAnonymized` của hồ sơ bị gộp (false sang true); (c) với mỗi kênh có dòng đồng ý ở một trong hai hồ sơ mà `IsAllowed` đổi hoặc bị xoá, một dòng kèm số kênh (hồ sơ giữ: giá trị cũ và mới; hồ sơ bị gộp: giá trị đã xoá, giá trị mới trống); (d) lý do gộp ở dòng nhật ký thao tác. | BR-M03-131, BR-M03-002, A-67 |
| R-03-07-23 | Nhật ký của lần gộp KHÔNG ĐƯỢC chứa giá trị cũ của cột cá nhân của hồ sơ bị gộp (họ tên, điện thoại, email, địa chỉ, ngày sinh, số giấy tờ, ghi chú). Vì lõi chỉ ghi chuỗi do PMS soạn (A-67, Q-05) nên PMS không đưa các giá trị đó vào chuỗi nhật ký của lần gộp (cách ghi ở R-03-07-31); nếu lõi tự ghi chênh lệch từng dòng khi che cột thì giá trị cũ ở lại nhật ký, ghi thành ngoại lệ pháp lý chờ lõi (CO-3). | BR-M03-131, BR-M03-062, D32, CO-3, Q-05 [AI đề xuất cách thực hiện theo A-67] |
| R-03-07-24 | Ngoại lệ pháp lý đã biết: nhật ký của lõi KHÔNG bị xoá và KHÔNG che các lần thêm và sửa hồ sơ bị gộp TRƯỚC khi gộp, nên họ tên, điện thoại, email, địa chỉ, ngày sinh và số giấy tờ cũ vẫn nằm ở nhật ký đó sau khi hồ sơ đã che; chờ pháp chế (Q-05). | BR-M03-062, Q-05, OQ-M03-023, OQ-M03-049 |
| R-03-07-25 | Sau TX-20, hệ thống ghi EV-30 vào hàng đợi sự kiện trong CÙNG giao dịch, mang mã hồ sơ giữ, mã hồ sơ bị gộp, thời điểm, người thực hiện; phong bì mang `HotelId` của hai hồ sơ; đúng MỘT EV-30 cho mỗi lần gộp. Phát qua outbox của lõi [chờ A-55]. | BR-M03-132, EV-30, DC-10, A-55 |
| R-03-07-26 | MOD-03 KHÔNG ghi chéo vào bảng của module khác. MOD-06, MOD-07, MOD-09, MOD-14 nhận EV-30 không đồng bộ sau commit, truy vấn theo mã khách kèm `HotelId` của phong bì và tự đổi tham chiếu khách trong bảng của chính mình (INV-05); mô tả cách xử lý hồ sơ khai báo lưu trú ở bảng có khoá duy nhất theo mã khách (giữ `Status` và dữ liệu đã khai khi đổi sang hồ sơ giữ; trùng khoá thì giữ dòng của hồ sơ giữ, dòng kia đặt `IsObsolete`) thuộc module nhận, ghi ở đây để đối chiếu. | BR-M03-132, INV-05, D91 |
| R-03-07-27 | CMD-07 mang `RequestId` do giao diện sinh MỘT lần cho mỗi ý định gộp (khi mở hộp thoại), giữ khi bấm lại, gửi lại hoặc tải lại, chỉ sinh mới sau Thành công, sau `ERR-STATE` hoặc khi bắt đầu thao tác khác. Gửi lại cùng (`HotelId`, `RequestId`) trả kết quả lần đầu đã lưu (DC-08, INV-19; AC-M03-172 viết `ERR-DUP` — theo DC-08 như R-03-04-20, xem Q-62 điểm 7), không gộp lần hai, không thêm EV-30. Máy chủ chỉ lưu kết quả Thành công và `ERR-STATE`, tra `RequestId` TRƯỚC khi lấy khoá độc quyền hàng `Customer`. | BR-M03-135, DC-08, CommandRequest.sql |
| R-03-07-28 | Hồ sơ bị gộp chỉ đọc: khoá Sửa, Đồng ý nhận thông báo, Ẩn danh hoá, Gộp khách, Tạo đối tác từ khách; danh sách hiện `FullName` là "ĐÃ GỘP VÀO" kèm họ tên hồ sơ giữ; tìm nhanh của VW-09 không trả hồ sơ này. Hồ sơ giữ có hồ sơ bị gộp trỏ tới KHÔNG xoá được (đếm `MergedIntoId` ở DC-12). | BR-M03-134, BR-M03-061, BR-M03-059 |
| R-03-07-29 | Gộp khách KHÔNG hoàn tác: không có nút hay lệnh tách hồ sơ đã gộp và không chép ngược cột cá nhân từ hồ sơ bị gộp sang hồ sơ giữ. | BR-M03-133 |
| R-03-07-30 | `UpdatedDate`, `UpdatedUser` của hồ sơ giữ được điền ở lần gộp; hồ sơ bị gộp cũng điền hai cột này vì được ghi đè [AI đề xuất, SRS chỉ nêu hồ sơ giữ]; `CreatedDate`, `CreatedUser` không đổi; `HotelId` bất biến. Dữ liệu nạp ghi `CreatedUser` 0. | BR-M03-129, BR-M03-063, A-59 [AI đề xuất cho hồ sơ bị gộp] |
| R-03-07-31 | Nhật ký của lần gộp theo cách thống nhất với ẩn danh hoá: với bảy cột cá nhân của hồ sơ bị gộp bị ghi đè (`FullName`, `IdentificationCard`, `Birthday`, `Phone`, `Email`, `Address`, `Note`) KHÔNG có dòng giá trị; nếu một dòng nhật ký nhắc tới cột nào trong bảy cột này thì CHỈ ghi tên trường dạng "Tên trường: đã đổi", không giá trị cũ hay mới. Cột không phải cá nhân (`MergedIntoId`, `IsAnonymized`, `IsAllowed` của từng kênh) vẫn ghi "trường: cũ → mới" theo A-67. Ngoại lệ có chủ đích của quy tắc A-67 vì `adm.Log` chỉ ghi thêm, không xoá, không che. | [AI đề xuất], Q-05, A-67, BR-M03-091, BR-M03-131, R-03-05-19 |
| R-03-07-32 | Hành động nhạy cảm `M03-F07-MERGE` có mã riêng để lõi tách quyền khi bật phân quyền, khai `default: deny`; giai đoạn 1 luồng phẳng, vai trò quản trị có tất cả quyền. Tên quyền theo `Controller/Action` ở SSO là `Customer/Merge`; mã SRS chỉ là cột truy vết. | BR-M03-003, A-09, D12, CR-13 |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý [AI đề xuất] (mã `ERR-*` theo hợp đồng). Thông điệp theo SRS.

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| Thiếu lý do hoặc toàn khoảng trắng | REASON_REQUIRED | "Bạn phải nhập lý do gộp khách"; không lưu |
| Lý do quá 500 ký tự | REASON_TOO_LONG | Nút Xác nhận khoá; máy chủ từ chối [AI đề xuất tên mã và câu chữ] |
| Hai hồ sơ trùng nhau, đã ẩn danh hoá hoặc đã bị gộp | INVALID_PAIR | "Hai hồ sơ phải khác nhau, chưa ẩn danh hoá và chưa bị gộp"; chặn |
| Hai hồ sơ khác khách sạn, hoặc khác `HotelId` của lệnh | HOTEL_MISMATCH | "Hai hồ sơ phải cùng khách sạn"; máy chủ từ chối, không đổi gì |
| Chưa chọn hồ sơ giữ hoặc chưa chọn đủ hai hồ sơ | KEEP_REQUIRED | Nút Xác nhận khoá; máy chủ từ chối lệnh thiếu `KeepCustomerId` hoặc `MergedCustomerId` [AI đề xuất tên mã] |
| GATE-11 có vướng mức chặn (đang ở phòng-đơn Checkin, khai báo chưa gửi, hoá đơn nháp cần người mua) | GATE_BLOCKED | Dừng; hiện toàn bộ vướng gồm mã, thông điệp, mức; không đổi dữ liệu |
| Kiểm tra bên đăng ký không trả lời kịp | QUA_THOI_GIAN | Tính là vướng mức chặn; không ghi |
| GATE-11 có vướng mức cảnh báo (phòng-đơn Booked, khiếu nại chưa đóng) | (cảnh báo) | Hiện trong hộp xác nhận; vẫn ghi khi bấm Xác nhận gộp |
| MOD-13 cắt danh sách khi hết CF-12 giây | (cờ cắt) | Hộp xác nhận nêu "Danh sách khiếu nại chưa đóng có thể chưa đủ; hãy kiểm tra ở MOD-13 trước khi xác nhận"; không chặn |
| Có vướng chặn mới hoặc hồ sơ đã đổi giữa lúc mở hộp và lúc ghi | ERR-STATE | "Dữ liệu đã thay đổi, vui lòng tải lại rồi làm lại"; không ghi; lưu theo `RequestId`; giao diện sinh `RequestId` mới |
| Gửi lại cùng `RequestId` đã Thành công | ERR-DUP | Trả kết quả lần đầu; không gộp lần hai, không thêm EV-30 |
| Hồ sơ không còn | NOT_FOUND | "Dữ liệu không tồn tại" |
| Lỗi ở bước ghi bất kỳ | TX_FAILED | Hoàn tác toàn bộ; báo lỗi chung [AI đề xuất tên mã] |
| Tách hồ sơ đã gộp | NOT_SUPPORTED | Không có nút hay lệnh; từ chối nếu gọi thẳng API |

## Phạm vi dữ liệu & quyền
- Quản trị viên thấy và gộp hồ sơ khách của khách sạn đang mở; ô tìm hồ sơ còn lại và lệnh CMD-07 chỉ chạm khách sạn đó; không thấy khách của khách sạn khác (A-10, INV-05).
- Quyền theo `Controller/Action` ở SSO (A-09), tên ở tệp luồng §3: K72 `Customer/Merge`. Mã truy vết SRS (không dùng làm tên quyền): M03-F07-MERGE.
- Hộp mở từ danh sách của chức năng Khách hàng nên cần thêm quyền xem danh sách (`Customer/Index` [AI đề xuất]); nút khoá khi danh sách chỉ đọc (xem khách sạn khác).

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `Customer` | SELECT | `Id`, `HotelId`, `FullName`, `IdentificationCard`, `IdentificationType`, `NationalityId`, `Phone`, `Email`, `Address`, `Birthday`, `Sex`, `GuestClassId`, `IsAnonymized`, `MergedIntoId`, `UpdatedDate` — hiện hộp xác nhận và so trạng thái mong đợi (lọc `HotelId`) |
| `Customer` | UPDATE (hồ sơ bị gộp) | `MergedIntoId`, `FullName` ("ĐÃ ẨN DANH"), `IdentificationCard`, `Birthday`, `Phone`, `Email`, `Address`, `Note` (về trống), `IsAnonymized` (true), `UpdatedDate`, `UpdatedUser`; KHÔNG ghi `IdentificationType`, `IdDocRevision`, `HotelId` |
| `Customer` | UPDATE (hồ sơ giữ) | `UpdatedDate`, `UpdatedUser`; KHÔNG ghi cột cá nhân nào |
| `CustomerChannelConsent` | SELECT | `HotelId`, `CustomerId`, `Channel`, `IsAllowed`, `ConsentSource` của cả hai hồ sơ |
| `CustomerChannelConsent` | INSERT | dòng cho kênh hồ sơ giữ chưa có: `HotelId`, `CustomerId`, `Channel`, `IsAllowed` (false), `CreatedDate`, `CreatedUser` |
| `CustomerChannelConsent` | UPDATE | dòng hồ sơ giữ: `IsAllowed` (giá trị chặt nhất), `ConsentSource` (về trống khi true sang false), `UpdatedDate`, `UpdatedUser` |
| `CustomerChannelConsent` | DELETE | mọi dòng của hồ sơ bị gộp |
| `CommandRequest` | SELECT / INSERT | `HotelId`, `RequestId`, `ResultCode` (`OK` hoặc `ERR-STATE`), `ReasonCode`, `ResultJson`, `CreatedDate` — tra trước khi khoá, lưu kết quả Thành công và `ERR-STATE` |
| Nhật ký của lõi (`adm.Log`) | INSERT do lõi | các dòng ở R-03-07-22, cùng giao dịch |

Bảng của module khác đã có ở `sql-table/` (A-70, A-72, A-74) nhưng không khai ở `tables:` vì chức năng này không đọc hay ghi trực tiếp: GATE-11 đọc dữ liệu phòng-đơn (MOD-06), hồ sơ khai báo lưu trú (MOD-07), hoá đơn nháp (MOD-09), khiếu nại (MOD-13) qua bên đăng ký, MOD-03 KHÔNG đọc trực tiếp; module nhận EV-30 tự ghi bảng của mình (MOD-06, MOD-07, MOD-09, MOD-14). EV-30 phát qua outbox của lõi [chờ A-55]; chưa có bảng `EventOutbox` ở PMS.

## Giao diện
[dev duyệt 2026-11-21] (Q-61, theo mặc định: chấp nhận các điểm đề xuất và điểm chung ở decisions.md; A-81) Căn cứ: loại màn, cỡ hộp thoại, nút và thông báo lấy từ khung FE (`form-dialog`, `confirm` trong `fe-ui-catalog.yaml`; `ux/kinds/form-dialog.md`, `confirm.md`, `detail-dialog.md`); ô, nút và thông điệp lấy từ bảng Hành động và Trường dữ liệu của SRS (`04_F07_gop-khach`). **SRS chỉ mô tả bằng chữ, không có mockup**, nên bố cục chi tiết là thiết kế mới của AI (D10). Bảng so sánh ba cột (nhãn · hồ sơ A · hồ sơ B) và việc chọn hồ sơ giữ ngay trên cột là phần AI đề xuất thêm để người dùng chọn hồ sơ giữ có căn cứ; chưa kiểm template của khung (`readonly-table` hay `ct-info`): ghi "chưa kiểm".

**Màn và luồng.** Hộp mở từ nút `Gộp khách` ở dòng khách (menu ⋮ của danh sách Khách hàng): M1 Hộp gộp khách (`form-dialog`, `dialog-xl`) → bấm `Tiếp tục` → GATE-11 chặn: vướng hiện ngay trong M1; không chặn: M2 Hộp xác nhận gộp (`confirm` tự dựng, `dialog-lg`) → `Xác nhận gộp` → xong, đóng cả hai hộp. Không có danh sách riêng và không có màn xem (D11 không áp dụng: tiện ích một thao tác mở từ danh sách).

**M1 — Hộp gộp khách (`dialog-xl`, có footer).** Đầu hộp: tiêu đề "Gộp khách" và nhãn khách sạn đang mở. Thân gồm bốn khối. **Chọn hai hồ sơ**: "Hồ sơ A" (khách của dòng, điền sẵn, chỉ đọc); "Hồ sơ còn lại*" (ô chọn có tìm, tìm theo họ tên, điện thoại, email, số giấy tờ; chỉ khách của khách sạn đang mở, chưa ẩn danh hoá, chưa bị gộp, loại trừ hồ sơ A; mỗi lựa chọn hiện họ tên, số giấy tờ, quốc tịch, điện thoại). **So sánh** (khi đã chọn đủ hai hồ sơ, chỉ đọc): bảng ba cột Trường · Hồ sơ A · Hồ sơ B gồm Họ tên, Loại và số giấy tờ (nguyên văn), Quốc tịch, Điện thoại, Email, Địa chỉ, Ngày sinh, Hạng khách, Đồng ý Email, Đồng ý SMS, Ngày tạo; hàng cuối là lựa chọn "Giữ hồ sơ này" (`choice`, không chọn sẵn) cho từng cột. **Lý do***: ô nhiều dòng, ≤ 500 ký tự, đếm ký tự, nhãn ghi "Lý do gộp (ghi vào nhật ký, không lưu ở hồ sơ khách)". **Kiểm tra điều kiện**: nút `Kiểm tra điều kiện` và danh sách vướng (mã · thông điệp · mức: pill đỏ "Chặn", cam "Cảnh báo"); rỗng thì "Không có vướng". Nút cuối hộp: `Tiếp tục` (chính; khoá khi chưa đủ hai hồ sơ hợp lệ, chưa chọn hồ sơ giữ, thiếu lý do hoặc đang xử lý), `Đóng`; KHÔNG có `Hoàn tác`. Lỗi chặn (GATE-11, "Hai hồ sơ phải khác nhau…", "Hai hồ sơ phải cùng khách sạn") hiện `g-note` tông lỗi ở đầu thân, giữ mọi giá trị đã nhập. Nạp hồ sơ: skeleton; lỗi nạp: `g-error-state` + "Thử lại"; hồ sơ không còn: "Dữ liệu không tồn tại".

**M2 — Hộp xác nhận gộp (`dialog-lg`, thứ tự hậu quả → đối tượng → lý do → footer).** (1) `g-note` tông cảnh báo: "Gộp khách không hoàn tác. Hồ sơ [họ tên bị gộp] sẽ bị che (họ tên thành "ĐÃ ẨN DANH"; xoá số giấy tờ, ngày sinh, điện thoại, email, địa chỉ, ghi chú) và trỏ tới hồ sơ [họ tên giữ]; đồng ý nhận thông báo của hồ sơ giữ lấy giá trị chặt nhất." (2) khung đối tượng `ct-info layout="table" [bordered]="true"` hai dòng "Hồ sơ giữ" và "Hồ sơ bị gộp" với họ tên, số giấy tờ nguyên văn, quốc tịch, điện thoại. (3) các vướng mức cảnh báo của GATE-11 (mã đặt phòng Booked kèm ngày nhận; khiếu nại chưa đóng) và, nếu có cờ cắt, dòng "Danh sách khiếu nại chưa đóng có thể chưa đủ; hãy kiểm tra ở MOD-13 trước khi xác nhận". (4) lý do (chỉ đọc). Footer: `Xác nhận gộp` (nút nguy hiểm, không nhận tiêu điểm mặc định), `Huỷ`. Đang xử lý: nút quay vòng, `Huỷ` khoá, không đóng bằng Esc.

**Trạng thái và thông báo.** `ERR-STATE`: `g-note` tông lỗi "Dữ liệu đã thay đổi, vui lòng tải lại rồi làm lại" ở đầu M1 kèm nút `Tải lại` (đóng M2, nạp lại hai hồ sơ, giao diện sinh `RequestId` mới). Thành công: toast `success` "Đã gộp [họ tên bị gộp] vào [họ tên giữ]", đóng hai hộp, nạp lại danh sách. Không có chế độ chỉ đọc (hộp bị khoá từ danh sách khi chỉ đọc).

**Hình phác.**
```
 M1 (xl) Gộp khách                                          KS Biển Xanh     [x]
 Hồ sơ A:  Nguyễn Văn A · 079123456789 · Việt Nam · 0901000111
 Hồ sơ còn lại*: [ Tìm họ tên, điện thoại, email, số giấy tờ ........ v ]
 Trường             Hồ sơ A                    Hồ sơ B
 Họ tên             Nguyễn Văn A               Nguyen Van A
 Số giấy tờ         CCCD 079123456789          Hộ chiếu M0000001
 Điện thoại         0901000111                 —
 Giữ hồ sơ này      ( ) A                      ( ) B
 Lý do* [______________________________]  (0/500)
 Kiểm tra điều kiện [Kiểm tra]  Chặn: —   Cảnh báo: 1 đơn Booked
                                                       [Đóng]  [Tiếp tục]
 M2 (lg) Gộp khách không hoàn tác ...           [Huỷ]  [Xác nhận gộp]
```

**Điểm cần dev quyết** (dev đã duyệt cả bảng theo mặc định 2026-11-21, A-81)
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-03-07-1 | M1 ở `dialog-xl` có bảng so sánh ba cột chỉ đọc kèm chọn hồ sơ giữ ngay trên cột (phần AI đề xuất thêm; chưa kiểm template `readonly-table` hay `ct-info`) | `dialog-lg` chỉ ba điều khiển (ô chọn hồ sơ còn lại, lựa chọn hồ sơ giữ, lý do) đúng chữ SRS: người dùng không thấy khác biệt hai hồ sơ trước khi chọn giữ; hoặc hai khối `ct-info` cạnh nhau thay bảng ba cột |
| UI-03-07-2 | Chọn hồ sơ giữ bằng `choice` ở đầu cột A và B, KHÔNG chọn sẵn (SRS: hệ thống không tự chọn); `Tiếp tục` khoá tới khi chọn | Chọn sẵn hồ sơ A (khách của dòng): nhanh hơn nhưng trái "hệ thống KHÔNG tự chọn" và dễ gộp nhầm chiều |
| UI-03-07-3 | Hai hộp: M1 có nút `Tiếp tục` (chạy GATE-11) rồi M2 có nút `Xác nhận gộp`; khác nhãn để không nhầm hai nút (SRS gọi cả nút ở M1 lẫn M2 là "Xác nhận gộp") | Dùng đúng nhãn SRS "Xác nhận gộp" ở cả hai hộp; hoặc gom thành MỘT hộp có khối xác nhận hiện ra bên dưới (một lớp ít hơn, nhưng hộp dài) |
| UI-03-07-4 | Kiểm tra điều kiện: nút bấm tay đúng SRS, và `Tiếp tục` luôn chạy GATE-11 trước khi mở M2 | Tự chạy ngay khi đã chọn đủ hai hồ sơ (kết quả hiện sớm, thêm một lượt gọi mỗi lần đổi hồ sơ) |
| UI-03-07-5 | Ô tìm hồ sơ còn lại là ô chọn có tìm gọi máy chủ, kết quả nêu họ tên, số giấy tờ, quốc tịch, điện thoại; loại trừ khách đã ẩn danh hoá hoặc đã gộp ngay ở máy chủ | Chỉ tìm theo họ tên (ít nhiễu hơn, khó tìm khi họ tên viết khác dấu như "Nguyen Van A" và "Nguyễn Văn A") |
| UI-03-07-6 | Nút `Xác nhận gộp` là nút nguy hiểm, không nhận tiêu điểm mặc định, đúng `confirm.md` | Nút chính màu thường (dễ bấm nhầm với thao tác không hoàn tác) |
| UI-03-07-7 | Số giấy tờ hiện nguyên văn không che ở M1 và M2 (D90, BR-M03-051) | Che một phần số ở bảng so sánh (trái D90; người dùng khó phân biệt hai hồ sơ trùng số) |
| UI-03-07-8 | Không có Xuất Excel, không nút `Hoàn tác` hay `Tách` (SRS, BR-M03-133) | Thêm xuất bảng so sánh ra file: ngoài SRS và lộ số giấy tờ ra tệp |

## Còn mở
- Giao diện: dev đã duyệt theo mặc định ngày 2026-11-21 (A-81) (đợt 2 MOD-03), tám điểm UI-03-07-1…8; chưa kiểm template của khung cho bảng so sánh ba cột (UI-03-07-1).
- **Q-05** (⚠ chờ pháp chế, Nghị định 13/2023): gộp cũng ghi đè bảy cột cá nhân như ẩn danh hoá, nhưng nhật ký của lõi vẫn giữ giá trị cũ của các lần thêm và sửa trước (R-03-07-24), và giá trị che, phạm vi che chưa chốt nên DB không đặt CHECK trạng thái ẩn danh (R-03-07-18). Hướng giảm thiểu của Q-05 (PMS không ghi giá trị cột cá nhân vào chuỗi nhật ký) đã áp cho CHÍNH lần gộp (R-03-07-23); phần nhật ký cũ do chức năng Khách hàng ghi theo SRS (nguyên văn, D90) vẫn là ngoại lệ.
- **OQ-M03-023**: tương tự Q-05 ở phía SRS và core (PC-4, PC-11, CO-3). Mặc định đang dùng: lần gộp không chép giá trị cũ; bản sao dữ liệu cá nhân không có khoá khách giữ theo thời hạn lưu của module chủ và không tự che.
- **OQ-M03-040**: ẩn danh hoá và gộp có xoá `IdentificationType` không. Mặc định đang dùng: giữ loại (R-03-07-15); nếu pháp chế muốn xoá thì sửa quy tắc này và `CK_Customer_IdDocPair` (bỏ ngoại lệ) cùng dòng VW-09 của hợp đồng.
- **OQ-M03-049** (**cần dev xác nhận**): SRS (D90, BR-M03-062) cho nhật ký của lõi ghi số giấy tờ nguyên văn như mọi cột; chờ pháp chế. Tệp này theo cách thống nhất với ẩn danh hoá [AI đề xuất, Q-05, A-67]: bảy cột cá nhân chỉ ghi "Tên trường: đã đổi", không giá trị cũ hay mới; cột không phải cá nhân (`MergedIntoId`, `IsAnonymized`, đồng ý từng kênh) vẫn "cũ → mới" (R-03-07-31). Lần gộp không chép giá trị cũ vì PMS soạn chuỗi nhật ký.
- Lệch giữa SRS và `A-67`: SRS BR-M03-131 nói "`AuditLog`" (bảng) còn A-67 chốt không có bảng `AuditLog` mà dùng `adm.Log` của lõi, một dòng mỗi trường; tệp này theo A-67. SRS (CO-3) đòi lõi cung cấp mã hành động `M03-F07-MERGE` không chép giá trị cũ; với A-67 chuỗi nhật ký do PMS soạn nên điều kiện đó do PMS đảm bảo, cần dev xác nhận khi kiểm ở lõi.
- Bên đăng ký GATE-11 (MOD-06, MOD-07, MOD-09, MOD-13) và bên nhận EV-30 (MOD-06, MOD-07, MOD-09, MOD-14) đã có tệp chức năng (F-06-09, F-07-06, F-09-01, F-13-01, F-14-04); ngoài kiểm lý do, GATE-11 có kiểm của các bên đăng ký. EV-30 phát qua outbox của lõi [chờ A-55].
- `UpdatedDate`, `UpdatedUser` của hồ sơ bị gộp: SRS chỉ nêu hồ sơ giữ; đang điền cả hai (R-03-07-30), [AI đề xuất].
