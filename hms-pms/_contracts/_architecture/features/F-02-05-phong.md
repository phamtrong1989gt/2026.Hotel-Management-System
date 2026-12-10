---
id: F-02-05
name: Phòng
module: HotelConfig
module_no: 2
actor: QUAN_TRI — Quản trị viên
trang_thai: chot
ma: chua-sinh
sources: [16_NEW_BusinessFlow §4, doc/modules/MOD-02_cau-hinh-khach-san/04_F05_phong.md, doc/modules/MOD-02_cau-hinh-khach-san/01_quy-tac-chung.md, A-10, A-55, A-59, A-60, A-61, A-63, A-65, A-97, DC-08, DC-12, DC-13, DC-14]
tables:
  - sql-table/Room.sql | doc-ghi
  - sql-table/Zone.sql | chi-doc
  - sql-table/Floor.sql | chi-doc
  - sql-table/RoomType.sql | chi-doc
  - sql-table/RoomBlock.sql | doc-ghi
  - sql-table/RoomConnection.sql | ghi
  - sql-table/RoomAdvancedNote.sql | doc-ghi
  - sql-table/AdvancedNote.sql | chi-doc
  - sql-table/Hotel.sql | chi-doc
  - sql-table/TimeSystem.sql | chi-doc
  - sql-table/BatchOperation.sql | doc-ghi
  - sql-table/BatchOperationItem.sql | doc-ghi
  - sql-table/CommandRequest.sql | doc-ghi
  - sql-table/ReservationRoom.sql | chi-doc
  - sql-table/ReservationRoomPrice.sql | chi-doc
  - sql-table/RoomMoveHistory.sql | chi-doc
  - sql-table/StayDeclaration.sql | chi-doc
  - sql-table/Transaction.sql | chi-doc
  - sql-table/Complaint.sql | chi-doc
enums: [EZoneType, EHousekeepingStatus, ERoomBlockType, EBatchStatus, EBatchItemResult, EProcessLogAction]
open: []
---

# F-02-05 — Phòng

## Mục tiêu
Quản lý các phòng vật lý của MỘT khách sạn: thêm lẻ, **thêm theo dải** (tối đa 1000 phòng mỗi lần, có bước xem trước), **nhập từ file CSV** (tối đa 1000 dòng và 2 MB, có bước xem trước), sửa, xoá, và bốn thao tác **hàng loạt** trên các phòng đã chọn chạy qua lô của nền tảng (DC-13): đổi loại phòng, gán ghi chú nâng cao, khoá phòng, ngừng sử dụng. Mỗi phòng thuộc đúng một khu vực loại `Hotel`, một tầng của khu vực đó và một loại phòng. Module này chỉ TẠO phòng; trạng thái buồng phòng do MOD-05 ghi.

Là danh mục cấu hình, nằm ở bảng "chức năng không đổi trạng thái" (§4 tệp luồng), KHÔNG thuộc key nào. Khoá phòng hàng loạt là thao tác con của key K78 Khoá phòng (tệp luồng, luồng 12), nhưng chức năng này không thuộc key: chỉ F-02-06 thuộc K78, K79, K80.

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO và có vai trò Quản trị viên (quyền theo `Controller/Action` ở SSO, A-09; luồng phẳng D12).
- Khách sạn đang mở đã có `Id` (A-10) và có ít nhất một khu vực loại `Hotel` đang Sử dụng (F-02-02); thiếu thì không mở được hộp thêm, tạo theo dải, nhập từ file. Để Lưu được phòng: khu vực đã chọn có tầng đang Sử dụng (F-02-03) và khách sạn có loại phòng đang Sử dụng (F-02-04).
- Gán ghi chú hàng loạt cần có ít nhất một ghi chú nâng cao đang Sử dụng của khách sạn đang mở ở MOD-01 (F-01-05; danh mục riêng theo khách sạn, A-97).
- Thao tác hàng loạt cần đọc được ngày hệ thống của khách sạn (MOD-11; bảng `TimeSystem` đã có ở `sql-table/`, A-68).

## Luồng chính
**Xem danh sách** (M02-F05-VIEW)
1. Người dùng mở chức năng: hệ thống hiện trang đầu (50 dòng) phòng của khách sạn đang mở, sắp theo `Order` tăng dần rồi `Code` [theo mặc định OQ-M02-022].
2. Người dùng tìm theo `Code`, lọc theo Khu vực, Tầng, Loại phòng, Trạng thái, đổi trang / số dòng (tối đa 100) hoặc bấm tiêu đề cột: máy chủ lọc, sắp, đếm và trả trang mới kèm tổng số dòng; KHÔNG có truy vấn trả toàn bộ phòng.
3. Mỗi dòng có lối tới Khoá phòng (F-02-06), Phòng thông nhau (F-02-07) và Ghi chú nâng cao gắn phòng (F-02-08).

**Thêm** (M02-F05-ADD)
1. Khách sạn chưa có khu vực loại `Hotel` đang Sử dụng: hiện thông báo và không mở hộp. Có: người dùng bấm Thêm mới, hộp thoại trống, công tắc Trạng thái bật, `Order` điền sẵn bằng `Order` lớn nhất của các phòng cùng tầng cộng 1.
2. Chọn khu vực: ô Tầng nạp lại theo khu vực (xoá lựa chọn cũ); nhập Mã, loại phòng, thứ tự.
3. Bấm Lưu: máy chủ kiểm bắt buộc, độ dài, miền `Order`, khu vực / tầng / loại phòng hợp lệ và đang Sử dụng, rồi trùng `Code` trong khách sạn; có lỗi thì hiện dưới đúng trường, không ghi.
4. Hợp lệ: ghi phòng với `HousekeepingStatus` 0 (Dirty) và `Status` true, điền `CreatedDate` / `CreatedUser`, ghi sự kiện EV-31 `THEM_PHONG` trong cùng giao dịch, lõi ghi nhật ký; đóng hộp thoại và nạp lại danh sách.

**Sửa** (M02-F05-EDIT)
1. Bấm Sửa trên một dòng: hệ thống nạp lại bản ghi mới nhất theo `Id` (không còn thì báo "Dữ liệu không tồn tại") rồi mở hộp thoại; hai khối "Phòng thông nhau" và "Ghi chú nâng cao" nằm trong hộp (F-02-07, F-02-08).
2. Đổi khu vực, tầng, loại phòng, thứ tự, trạng thái, (`Code` không đổi được sau khi tạo — R-02-05-13).
3. Nếu đổi loại phòng hoặc tắt công tắc Trạng thái: máy chủ chạy GATE-08 trong giao dịch TX-11 giữ khoá độc quyền hàng `Room`. Phòng đang Checkin thì chặn, không ghi. Có đơn Booked giữ phòng thì hiện cảnh báo mềm gộp theo đơn (mã đặt phòng, khoảng ngày) và cảnh báo đếm tham chiếu của DC-12; chỉ ghi khi người dùng xác nhận.
4. Bật lại công tắc (tắt sang bật): không qua GATE-08 nhưng chỉ được khi khu vực, tầng và loại phòng của phòng đang Sử dụng.
5. Ghi: điền `UpdatedDate` / `UpdatedUser`, phát EV-31 (`NGUNG_SU_DUNG`, `SU_DUNG_LAI`, `DOI_LOAI_PHONG`) khi thuộc các trường hợp của BR-M02-134, lõi ghi nhật ký, đóng hộp thoại, nạp lại danh sách.

**Xoá** (M02-F05-DELETE)
1. Bấm Xoá (chỉ có khi sửa): hệ thống đếm bản ghi tham chiếu phòng (phòng-đơn kể cả lịch sử và dòng giá theo phòng, lịch sử đổi phòng, khai báo lưu trú, khoá phòng, giao dịch, khiếu nại, dòng lô cập nhật buồng phòng — `BatchOperationItem` của lô Buồng phòng) bằng hàm đếm của nền tảng (DC-12).
2. Có tham chiếu: chặn "Không thể xoá vì đã có N bản ghi khác sử dụng"; người dùng chuyển sang Ngừng sử dụng.
3. Không có tham chiếu: hộp thoại xác nhận; xác nhận thì xoá thật phòng cùng các dòng phòng thông nhau và ghi chú gắn phòng của nó, phát EV-31 `XOA_PHONG` nếu phòng đang Sử dụng, lõi ghi nhật ký, nạp lại danh sách.

**Thêm theo dải** (M02-F05-ADD_RANGE, luồng LF-M02-06)
1. Người dùng bấm Tạo theo dải: chọn khu vực, tầng, loại phòng; nhập tiền tố (có thể trống), số bắt đầu, số lượng, bước nhảy, số chữ số; biểu tượng hợp lệ báo đủ / thiếu; nút Xem trước khoá khi form chưa hợp lệ.
2. Bấm Xem trước: hệ thống dựng bảng từng mã với ba kết quả Hợp lệ, Bỏ qua (mã đã tồn tại), Chặn; không ghi gì. Có dòng Chặn thì nút Tạo khoá và nêu từng lý do.
3. Bấm Tạo khi không còn dòng Chặn: hệ thống ghi các phòng Hợp lệ theo lô (mỗi lô tối đa CF-10 phòng, lô con CF-11, mỗi phòng một giao dịch riêng), phát EV-31 `THEM_PHONG` cho mỗi phòng.
4. Hiện bảng kết quả từng mã (Đã tạo, Bỏ qua kèm lý do, Lỗi kèm lý do) phân trang 100 dòng và nạp lại danh sách; một phòng lỗi ghi không hoàn lại phòng khác. Bấm Đóng ở bước xem trước thì không ghi gì.

**Nhập từ file** (M02-F05-IMPORT, luồng LF-M02-06)
1. Người dùng bấm Nhập từ file: có nút tải tệp mẫu; chọn tệp CSV UTF-8 có dòng tiêu đề; nút Xem trước khoá khi chưa chọn tệp.
2. Bấm Xem trước: hệ thống đọc tệp (kiểm tiêu đề, số dòng, dung lượng), đối chiếu mã khu vực, tầng, loại phòng với dữ liệu của khách sạn và dựng bảng từng dòng Hợp lệ / Bỏ qua / Chặn kèm số dòng của tệp; kết quả đọc giữ trên màn hình tới khi bấm Tạo hoặc Đóng; hệ thống KHÔNG lưu tệp.
3. Tạo, bảng kết quả và Đóng như Thêm theo dải bước 3 và 4.

**Thao tác hàng loạt** (M02-F05-BULK_CHANGE_TYPE, -BULK_NOTE, -BULK_BLOCK, -BULK_DISABLE; luồng LF-M02-07)
1. Người dùng chọn các phòng ở danh sách (hộp chọn từng dòng hoặc Chọn tất cả theo bộ lọc) rồi chọn một thao tác; tập chọn lớn hơn CF-10 phòng thì hệ thống tự chia thành nhiều lô, không chặn.
2. Nhập tham số: loại phòng mới (đổi loại); một ghi chú nâng cao (gán ghi chú); loại khoá, lý do, ngày bắt đầu, ngày cuối khoá dự kiến (khoá phòng); Ngừng sử dụng không có tham số.
3. Xem trước: với ba thao tác có cổng (đổi loại, khoá, ngừng sử dụng) hệ thống chạy GATE-08 một lần cho cả tập phòng; bảng từng phòng Hợp lệ / Cảnh báo (gộp theo đơn) / Chặn kèm thông điệp của bên đăng ký; gán ghi chú không qua cổng. Không ghi gì.
4. Người dùng xác nhận MỘT lần: cảnh báo mềm tính là đã xác nhận cho cả lần chạy; hệ thống tạo `BatchOperation` (từ Chờ xác nhận sang Đang chạy) mang `RequestId` và `ExpectedDate`; dòng Chặn không chạy nhưng được ghi vào lô với kết quả Lỗi kèm mã vướng.
5. Hệ thống chạy tuần tự theo mã phòng tăng dần, theo lô con CF-11; mỗi phòng một giao dịch riêng, ghi kết quả vào `BatchOperationItem`: Đã xử lý, Bỏ qua (kèm lý do) hoặc Lỗi (kèm mã).
6. Kết thúc: bảng kết quả từng phòng. Thử lại chỉ chạy các dòng Lỗi trong cùng `BatchOperation`. Ngày hệ thống lệch `ExpectedDate` giữa chừng thì lô Dừng do `ERR-DAY` và tiếp tục sau khi người dùng xác nhận ngày mới. Mỗi lần lô sang trạng thái cuối phát một EV-26.

## Quy tắc nghiệp vụ
> **Giai đoạn bộ sinh #11 (dev chốt 2026-11-22 — `_session/decisions.md` A-90):** bộ sinh KHÔNG làm R-02-05-31…37, 41, 42 (khung lô DC-13 · `BatchOperation` · `ERR-DAY` · EV-26 · `ERR-BUSY`) và R-02-05-40 (khoá hàng loạt → module #12 RoomBlock); bốn thao tác hàng loạt rút còn BA (đổi loại · gán ghi chú · ngừng sử dụng) chạy bằng hàng loạt chuẩn của lõi; GATE-08 qua `IRoomChangeGate` (chưa có bên đăng ký ⇒ cho qua); «Nhập từ file» dùng hộp Nhập Excel chuẩn (xlsx) thay CSV. Quy tắc dưới đây GIỮ NGUYÊN làm nguồn chân lý cho giai đoạn đầy đủ.

| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-02-05-1 | Mọi thao tác chỉ xử lý khách sạn đang mở: máy chủ đối chiếu `HotelId` của lệnh với bản ghi và từ chối khi sai (kể cả gọi thẳng API); `HotelId` không đổi sau khi tạo. | BR-M02-001, BR-M02-002, A-10 |
| R-02-05-2 | `Code` là số phòng (ví dụ "201"), bắt buộc, tối đa 50 ký tự; bỏ khoảng trắng đầu và cuối trước khi kiểm và lưu. `Room` KHÔNG có cột `Name`. | BR-M02-005, BR-M02-151, 04_F05 bảng Trường |
| R-02-05-3 | `Code` duy nhất theo `HotelId` (không theo khu vực hay tầng, nên hai toà của cùng khách sạn không có hai phòng cùng mã), không phân biệt hoa thường, tính cả phòng đã Ngừng sử dụng (chỉ mục duy nhất thường, không lọc theo `Status`). | BR-M02-005, A-60 |
| R-02-05-4 | Mã của phòng đã xoá thật được dùng lại; mã của phòng chỉ Ngừng sử dụng KHÔNG được dùng lại (phòng "201" đã Ngừng sử dụng thì không tạo phòng mới mã "201"). Trùng `Code` thì từ chối "Mã đã tồn tại" dưới ô `Code`; khi sửa, kiểm trùng loại trừ chính bản ghi. | BR-M02-007, BR-M02-008 |
| R-02-05-5 | `ZoneId` chỉ nhận khu vực có `Type` 0 (Hotel) và `Status` true của khách sạn; `FloorId` phải thuộc đúng `ZoneId` đã chọn; `RoomTypeId` phải cùng `HotelId`; `FloorId` và `RoomTypeId` cũng chỉ nhận bản ghi đang Sử dụng. Đổi `ZoneId` thì `FloorId` bị xoá trắng và chọn lại. | BR-M02-003, BR-M02-033, BR-M02-152 |
| R-02-05-6 | Khách sạn chưa có khu vực `Type` 0 đang Sử dụng thì KHÔNG tạo được phòng: "Khách sạn chưa có khu vực loại Hotel; hãy tạo khu vực loại Hotel trước khi tạo phòng". Khu vực đã chọn chưa có tầng đang Sử dụng: ô Tầng trống và Lưu khoá kèm "Khu vực này chưa có tầng; hãy tạo tầng trước khi tạo phòng". Khách sạn chưa có loại phòng đang Sử dụng: ô Loại phòng trống và Lưu khoá kèm "Khách sạn chưa có loại phòng; hãy tạo loại phòng trước khi tạo phòng". | BR-M02-034, XF-01 bước 4 |
| R-02-05-7 | Khi tạo phòng, hệ thống đặt `HousekeepingStatus` bằng 0 (Dirty), để trống `HousekeepingNote` và `Status` true. Sau khi tạo, MOD-02 KHÔNG được ghi `HousekeepingStatus`, `HousekeepingNote`, `HousekeepingUpdatedAt`: MOD-05 là chủ duy nhất; ba cột chỉ hiện, không nhập được. | BR-M02-035, SM-04 |
| R-02-05-8 | `Order` bắt buộc, số nguyên từ 0 đến 9999, không bắt buộc duy nhất, quyết định thứ tự hiển thị; ngoài khoảng bị từ chối "Thứ tự phải là số nguyên từ 0 đến 9999" ở giao diện lẫn máy chủ. Khi thêm lẻ, ô điền sẵn bằng `Order` lớn nhất của các phòng cùng tầng cộng 1 (1 khi tầng chưa có phòng) và sửa được. | BR-M02-036, BR-M02-151 |
| R-02-05-9 | Đổi `ZoneId`, `FloorId` hoặc `RoomTypeId` của phòng đã có được phép và KHÔNG làm đổi dữ liệu lịch sử (phòng-đơn và giao dịch đã lưu giá trị riêng). Đổi `ZoneId` hoặc `FloorId` không đi qua cổng chặn. | BR-M02-037 |
| R-02-05-10 | Ngừng sử dụng phòng (tắt `Status`) và đổi `RoomTypeId` đi qua GATE-08 trong một giao dịch TX-11 giữ khoá độc quyền hàng `Room`: phòng đang Checkin thì chặn, không đổi gì (không có khoảng khoá nên luôn chặn); phòng-đơn Booked tương lai trùng khoảng ngày từ ngày hệ thống trở đi thì cảnh báo mềm gộp theo đơn nêu mã đặt phòng và khoảng ngày trùng, vẫn lưu, và đơn bị trùng phải xếp lại phòng ở module đặt phòng. Kiểm tra đăng ký không trả được kết quả tính là vướng mức chặn. Bên đăng ký kiểm tra là MOD-06 (F-06-03, R-06-03-18; bảng của MOD-06 đã có ở `sql-table/`, A-70). Từ 2026-12-09 (dev «toàn vẹn danh mục»): bản kiểm tra THẬT của MOD-06 đã đăng ký thay bản «cho qua» (R-06-03-18): máy chủ đọc phòng-đơn của khách sạn đang mở và so ngày theo ngày hệ thống của khách sạn (không theo đồng hồ máy): phòng-đơn của phòng ở trạng thái Checkin ⇒ Chặn; phòng-đơn Booked có khoảng ngày [ngày nhận, ngày trả) (thuê giờ: đúng ngày nhận) giao [ngày hệ thống, vô hạn) ⇒ Cảnh báo; nhiều phòng-đơn của cùng một đơn trên cùng phòng gộp thành MỘT dòng cảnh báo. | BR-M02-037, BR-M02-088, GATE-08, TX-11, dev 2026-12-09 |
| R-02-05-11 | Cảnh báo mềm của GATE-08 (đơn Booked trùng) và cảnh báo đếm tham chiếu của DC-12 hiện CÙNG hộp thoại, TRƯỚC khi ghi; chỉ ghi khi người dùng xác nhận, không xác nhận thì không ghi, không đổi gì và không phát EV-31. | BR-M02-088, BR-M02-135, BR-M02-010 |
| R-02-05-12 | Bật lại `Status` true của phòng không đi qua GATE-08 nhưng chỉ được khi khu vực, tầng và loại phòng của phòng đang Sử dụng; không thì từ chối "Hãy dùng lại [khu vực, tầng hoặc loại phòng] [Code] trước". Máy chủ đọc lại `Status` của cha trong chính giao dịch ghi và giữ khoá hàng cha tới khi ghi xong. | BR-M02-152, BR-M02-088 |
| R-02-05-13 | Mã phòng (`Code`) KHÔNG đổi được sau khi tạo, kể cả phòng chưa có tham chiếu nào (dev 2026-12-09 «các danh mục cần toàn vẹn dữ liệu, không sửa xoá vô tội vạ dẫn đến mất số liệu báo cáo»; thay luật cũ «đổi được khi DC-12 đếm bằng 0, khoá khi đã dùng»): máy chủ TỪ CHỐI lệnh Sửa mang `Code` khác mã đang lưu (so sau khi bỏ khoảng trắng đầu và cuối, phân biệt hoa thường) bằng "Mã không đổi được sau khi tạo" dưới ô `Code`, không ghi gì; hộp Sửa khoá ô Mã. Tạo nhầm mã thì Ngừng sử dụng, hoặc Xoá khi chưa có tham chiếu (R-02-05-14), rồi tạo phòng mới. `Code` của phòng mới PHẢI duy nhất. | BR-M02-106, BR-M02-159, DC-12, dev 2026-12-09 |
| R-02-05-14 | Phòng chỉ xoá thật khi DC-12 đếm không còn phòng-đơn (kể cả lịch sử; `ReservationRoom.RoomId`), dòng giá theo phòng (`ReservationRoomPrice.RoomId`), lịch sử đổi phòng (`RoomMoveHistory.FromRoomId` và `ToRoomId`), khai báo lưu trú (`StayDeclaration.RoomId`), `RoomBlock`, giao dịch (`Transaction.RoomId`), khiếu nại (`Complaint.RoomId`) hay dòng lô cập nhật buồng phòng (`BatchOperationItem.TargetId` = Id phòng, CHỈ các dòng của lô có `BatchOperation.OperationType` bắt đầu bằng «HousekeepingStatus.»; bảng này dùng chung với lô Folio, Xoá khách và Nhập danh sách khách nên `TargetId` của lô loại khác — Id phòng-đơn hoặc khách — KHÔNG được đếm dù trùng Id phòng) nào tham chiếu; ngược lại chặn "Không thể xoá vì đã có N bản ghi khác sử dụng" và chỉ cho Ngừng sử dụng. Đếm bằng 0 thì hiện hộp thoại xác nhận rồi xoá thật; các dòng `RoomConnection` và `RoomAdvancedNote` của phòng bị xoá cùng (hàm đếm loại trừ hai bảng nối này). | BR-M02-038, BR-M02-011, BR-M02-159, DC-12, DC-13, A-60, R-02-05-13, R-05-03-22 [AI đề xuất: bổ sung `ReservationRoomPrice`, `RoomMoveHistory`, `StayDeclaration` theo `sql-table/`, soát chéo Q-73] [dev duyệt 2026-12-09, phiếu «RoomReferenceCounter thiếu BatchOperationItem», Hướng A: thêm bảng thứ tám `BatchOperationItem` lọc theo tiền tố loại lô Buồng phòng; thứ tự hiển thị cố định, bảng này sau `Complaint`] |
| R-02-05-15 | Ngừng sử dụng phòng khi DC-12 đếm lớn hơn 0 (kể cả khiếu nại và dòng lô cập nhật buồng phòng — R-02-05-14): hiện cảnh báo nêu số theo từng bảng, chỉ ghi khi người dùng xác nhận. `Status` mặc định true khi thêm; phòng Ngừng sử dụng bị ẩn khỏi danh sách chọn phòng khi tạo mới ở chức năng và module khác nhưng vẫn hiện đúng ở dữ liệu lịch sử. | BR-M02-010, BR-M02-009, BR-M02-159 |
| R-02-05-16 | EV-31 (phòng đổi làm đổi số phòng cho thuê) do MOD-02 phát cho MỖI phòng, không đồng bộ, ghi vào hàng đợi sự kiện trong CÙNG giao dịch với thay đổi, ở năm trường hợp: `THEM_PHONG` (tạo phòng ở thêm lẻ, theo dải, nhập file); `NGUNG_SU_DUNG` (tắt `Status`, ở sửa và ngừng hàng loạt); `SU_DUNG_LAI` (bật lại phòng đã ngừng); `DOI_LOAI_PHONG` (đổi `RoomTypeId`, ở sửa và đổi loại hàng loạt); `XOA_PHONG` (xoá thật phòng đang Sử dụng, mang `RoomId`, `RoomTypeId` lúc xoá và mã phòng cũ). Phát qua outbox của lõi [chờ A-55]. | BR-M02-134, EV-31, A-55 |
| R-02-05-17 | EV-31 mang `RoomId`; `RoomTypeId` hiện tại (loại sau thay đổi); `OldRoomTypeId` (trống nếu không đổi loại); loại thay đổi; mã phòng cũ (chỉ `XOA_PHONG`); `BatchId` (mã lô DC-13 khi ghi trong lô hàng loạt; trống khi ghi lẻ, tạo theo dải và nhập file). Một lần Lưu vừa đổi loại vừa đổi trạng thái phát hai sự kiện theo thứ tự `DOI_LOAI_PHONG` rồi `NGUNG_SU_DUNG` hoặc `SU_DUNG_LAI`, cùng `RoomTypeId` hiện tại. MOD-02 phát bất kể khách sạn có bật kết nối kênh bán hay không và KHÔNG đọc CF-33. | BR-M02-134, INV-31 |
| R-02-05-18 | KHÔNG phát EV-31 khi: chỉ đổi `Code`, `Order`, `ZoneId`, `FloorId` hoặc trường khác không đổi số phòng cho thuê; thao tác bị GATE-08 chặn hoặc người dùng không xác nhận cảnh báo mềm; dòng lô có kết quả Bỏ qua hoặc Lỗi; giao dịch lùi; xoá thật phòng đã Ngừng sử dụng (đã phát `NGUNG_SU_DUNG` trước đó). | BR-M02-135 |
| R-02-05-19 | Danh sách phân trang, lọc, sắp xếp và đếm ở máy chủ (DC-14): mặc định 50 dòng, tối đa 100, kèm tổng số dòng khớp bộ lọc; bộ lọc gồm tìm theo `Code`, Khu vực, Tầng, Loại phòng và Trạng thái; thứ tự mặc định `Order` tăng dần rồi `Code`; KHÔNG có truy vấn trả toàn bộ phòng của khách sạn. | BR-M02-098, DC-14, OQ-M02-022 |
| R-02-05-20 | Cho chọn nhiều phòng bằng hộp chọn từng dòng và Chọn tất cả theo bộ lọc. Số phòng chọn cho một thao tác hàng loạt KHÔNG bị chặn cứng: tập lớn hơn CF-10 của khách sạn thì tự chia thành nhiều lô, mỗi lô tối đa CF-10 phòng, chạy theo lô con CF-11; hộp xem trước nêu số lô sẽ chạy. | BR-M02-099, DC-13, DC-14 |
| R-02-05-21 | Tạo theo dải: người dùng chọn khu vực, tầng, loại phòng (theo R-02-05-5), nhập tiền tố (có thể trống, tối đa 40 ký tự), số bắt đầu, số lượng, bước nhảy, số chữ số. Mã phòng thứ k (k từ 0) là tiền tố nối với số (số bắt đầu cộng k nhân bước nhảy) đệm số 0 bên trái tới đủ số chữ số; mã tối đa 50 ký tự, vượt thì chặn cả lệnh. | BR-M02-100 |
| R-02-05-22 | Giới hạn của dải: số lượng từ 1 đến 1000 mỗi lần, vượt 1000 thì khoá Xem trước với "Tối đa 1000 phòng mỗi lần"; số bắt đầu từ 0; bước nhảy từ 1; số chữ số từ 1. Số lượng KHÔNG bị chặn bởi CF-10: dải lớn hơn CF-10 phòng tự chia lô, mỗi lô tối đa CF-10 phòng, chạy theo lô con CF-11. | BR-M02-100, DC-14, OQ-M02-029 (đã đóng) |
| R-02-05-23 | `Order` của phòng tạo theo dải tự tăng: phòng đầu nhận `Order` lớn nhất của các phòng cùng tầng cộng 1 (1 khi tầng chưa có phòng), các phòng sau tăng thêm 1 theo thứ tự dải; phòng có `Order` tự tăng lớn hơn 9999 thì dòng đó là Chặn "Thứ tự vượt 9999". Mọi phòng tạo ra có `HousekeepingStatus` 0 và `Status` true. | BR-M02-100, BR-M02-101, BR-M02-035 |
| R-02-05-24 | Xem trước của tạo theo dải và nhập file KHÔNG ghi gì, dựng bảng từng mã với ba kết quả. Hợp lệ: mã chưa tồn tại. Bỏ qua: mã đã tồn tại ở khách sạn kể cả phòng Ngừng sử dụng, lý do "Mã đã tồn tại"; mã trùng với mã đứng trước trong cùng dải hoặc cùng file là Bỏ qua "Mã trùng trong file hoặc dải" (dòng sau). Bảng xem trước và bảng kết quả phân trang 100 dòng. | BR-M02-101, BR-M02-005, BR-M02-007 |
| R-02-05-25 | Chặn (xem trước): khu vực không phải loại `Hotel` hoặc Ngừng sử dụng, tầng không thuộc khu vực đã chọn, loại phòng Ngừng sử dụng hoặc khác khách sạn, mã quá dài, `Order` không phải số nguyên từ 0 đến 9999 (kể cả `Order` tự tăng vượt 9999) và, ở nhập từ file, `Code`, mã khu vực, mã tầng hoặc mã loại phòng trống, kèm số dòng của tệp. | BR-M02-101, BR-M02-033 |
| R-02-05-26 | Có ít nhất một dòng Chặn thì chặn cả lệnh và KHÔNG tạo phòng nào; chỉ có dòng Bỏ qua thì các mã Hợp lệ vẫn được tạo và kết quả liệt kê từng mã bỏ qua. Gửi lại cùng dải hoặc cùng file an toàn vì mã đã có là Bỏ qua; mã của phòng đã xoá thật dùng lại được. | BR-M02-101, BR-M02-007 |
| R-02-05-27 | Phòng Hợp lệ của dải và file được ghi theo lô (mỗi lô tối đa CF-10 phòng, lô con CF-11, mỗi phòng một giao dịch riêng) nhưng đây chỉ là cách chạy, KHÔNG phải loại lô của khung lô DC-13: không ghi `BatchOperation`, không có `RequestId` hay Thử lại, và EV-31 của phòng tạo theo dải hoặc file có `BatchId` trống. Một phòng lỗi ghi (vỡ ràng buộc duy nhất giữa chừng) ghi kết quả Lỗi kèm lý do và KHÔNG làm hoàn lại phòng khác. | BR-M02-101, DC-14, EV-31 |
| R-02-05-28 | Nhập từ file: mỗi dòng có `Code`, mã khu vực, mã tầng, mã loại phòng và `Order` (trống là tự tăng theo R-02-05-23). Tệp CSV UTF-8 có dòng tiêu đề gồm đúng các cột `Code`, `ZoneCode`, `FloorCode`, `RoomTypeCode`, `Order` theo thứ tự này; có nút tải tệp mẫu; dòng trắng bị bỏ qua; nhập bằng bảng tính (.xlsx) để đợt nâng cấp, không đổi quy tắc. | BR-M02-102, OQ-M02-030 (đã đóng) |
| R-02-05-29 | Giới hạn tệp: tối đa 1000 dòng dữ liệu và 2 MB, vượt thì từ chối "File tối đa 1000 dòng và 2 MB". Số dòng KHÔNG bị chặn bởi CF-10 (tệp lớn hơn CF-10 dòng tự chia lô). Hệ thống KHÔNG lưu tệp sau khi lệnh kết thúc; kết quả đọc tệp giữ trên màn hình tới khi bấm Tạo hoặc Đóng. | BR-M02-102 |
| R-02-05-30 | Tiêu đề tệp sai (thiếu cột, sai tên, sai thứ tự) bị từ chối cả tệp, không dựng xem trước. | BR-M02-102 [AI đề xuất] |
| R-02-05-31 | Bốn thao tác hàng loạt `M02-F05-BULK_CHANGE_TYPE`, `M02-F05-BULK_NOTE`, `M02-F05-BULK_BLOCK`, `M02-F05-BULK_DISABLE` là bốn loại lô MOD-02 đăng ký vào khung lô của nền tảng (DC-13, EP-16); mã loại thao tác là mã hành động tương ứng, dòng của lô là phòng. Lô lưu ở `BatchOperation` và `BatchOperationItem`. | BR-M02-103, DC-13, EP-16 |
| R-02-05-32 | Mỗi lô tối đa CF-10 phòng, tập chọn lớn hơn thì tự chia thành nhiều lô; lô thứ k mang `RequestId` sinh xác định từ (`RequestId` của lần xác nhận, k). Lần xác nhận tạo `BatchOperation` mang `RequestId` và `ExpectedDate` (ngày hệ thống lúc xác nhận); gửi lại cùng `RequestId` chỉ xử lý phòng chưa có kết quả. | BR-M02-103, DC-13, DC-08 |
| R-02-05-33 | Mỗi lô chạy tuần tự theo mã phòng tăng dần, theo lô con CF-11; mỗi phòng một giao dịch riêng TX-11 gọi qua TX-16, giữ khoá độc quyền hàng `Room`; khoá chống gửi lại của mỗi dòng là khoá con (`BatchId`, số thứ tự dòng của lô), KHÔNG dùng mã phòng làm khoá con. Mỗi phòng có ba kết quả Đã xử lý, Bỏ qua (kèm lý do) hoặc Lỗi (kèm mã `ERR-STATE`, `ERR-ROOM`, `ERR-BUSY` hoặc mã vướng của GATE-08); một phòng Lỗi KHÔNG làm hoàn lại phòng khác. | BR-M02-103, DC-13, TX-11, TX-16 |
| R-02-05-34 | Mỗi dòng đọc lại ngày hệ thống; lệch `ExpectedDate` thì dừng lô với `ERR-DAY`, dòng chưa chạy ghi "Chưa xử lý (ERR-DAY)", và lô tiếp tục sau khi người dùng xác nhận ngày mới (`ExpectedDate` đổi sang ngày mới). | BR-M02-103, SM-09 |
| R-02-05-35 | Thử lại chỉ chạy các phòng Lỗi, trong cùng `BatchOperation`: kết quả mới thay kết quả Lỗi và trạng thái cuối được tính lại; dòng nhận `ERR-BUSY` là Lỗi Thử lại được và KHÔNG dừng lô (chỉ `ERR-DAY` dừng lô). | BR-M02-103, BR-M02-161, SM-09 |
| R-02-05-36 | Xem trước của ba thao tác có cổng (đổi loại phòng, khoá phòng, ngừng sử dụng) chạy GATE-08 MỘT lần cho cả tập đã chọn kể cả khi chia nhiều lô, nhận danh sách gộp: phòng đang Checkin là Chặn kèm thông điệp của bên đăng ký (với khoá phòng chỉ khi khoá bắt đầu trước ngày trả của phòng-đơn đó; bắt đầu từ ngày trả trở đi là Cảnh báo nêu ngày khách trả); phòng-đơn Booked giữ phòng là Cảnh báo gộp theo đơn nêu mã đặt phòng và ngày, kèm lời nhắc xếp lại phòng ở module đặt phòng; phòng khác là Hợp lệ. | BR-M02-104, GATE-08 |
| R-02-05-37 | Người dùng xác nhận MỘT lần cho cả lần chạy; dòng Chặn KHÔNG chạy nhưng vẫn được ghi vào lô (`BatchOperationItem`) với kết quả Lỗi kèm mã vướng của GATE-08, nên lô kết thúc ở Hoàn tất có lỗi và Thử lại chạy lại dòng đó sau khi hết vướng. Khi chạy, mỗi phòng chạy lại GATE-08 trong giao dịch của nó; kiểm tra không trả được là một vướng mức chặn. | BR-M02-104, BR-M02-041 |
| R-02-05-38 | Gán ghi chú nâng cao hàng loạt: người dùng chọn một ghi chú đang Sử dụng của khách sạn đang mở (MOD-01); máy chủ kiểm ghi chú cùng `HotelId` với các phòng, khác khách sạn thì từ chối cả thao tác, không ghi; mỗi phòng chưa có ghi chú đó được thêm một dòng `RoomAdvancedNote` (Đã xử lý), phòng đã có thì Bỏ qua với lý do "Đã gắn ghi chú này" (câu của BR-M02-105, cho thao tác hàng loạt; gắn lẻ ở F-02-08 thì bị từ chối "Phòng đã có ghi chú này", câu của BR-M02-053, R-02-08-2: SRS dùng hai câu cho hai kết quả khác nhau). Thao tác KHÔNG đi qua GATE-08 và KHÔNG xoá ghi chú đã gắn. | BR-M02-105, BR-M02-053, A-97, A-84 [AI đề xuất: nêu rõ hai câu của SRS, soát chéo Q-73; ghi chú khác khách sạn thì chặn cả thao tác thay vì Bỏ qua từng dòng, vì ghi chú là tham số chung của lô] |
| R-02-05-39 | Đổi loại phòng hàng loạt: loại phòng mới phải đang Sử dụng và cùng khách sạn; mỗi phòng Đã xử lý đổi `RoomTypeId` và phát EV-31 `DOI_LOAI_PHONG` mang `BatchId` của lô. Ngừng sử dụng hàng loạt: không có tham số; mỗi phòng Đã xử lý tắt `Status` và phát EV-31 `NGUNG_SU_DUNG` mang `BatchId`. | BR-M02-103, BR-M02-134 |
| R-02-05-40 | Khoá phòng hàng loạt nhập loại khoá, lý do, ngày bắt đầu, ngày cuối khoá dự kiến theo đúng quy tắc và thông điệp lỗi của F-02-06; mỗi phòng một `RoomBlock` kèm một EV-21 loại đặt, và mỗi `RoomBlock` của lô ghi nhật ký quy trình `CreateRoomBlock` (K78) cùng giao dịch của phòng đó, như khoá lẻ ở F-02-06 (R-02-06-29; khoá hàng loạt là thao tác con của K78, A-18). Mã hành động `M02-F05-BULK_BLOCK` thuộc chức năng Phòng của Quản trị viên; công ty muốn Quản lý khách sạn khoá hàng loạt thì cấp mã cho vai trò đó (luồng phẳng D12). | BR-M02-103, BR-M02-104, BR-M02-039, A-18 [AI đề xuất: nêu rõ nhật ký quy trình `CreateRoomBlock` cho khoá hàng loạt, soát chéo Q-73] |
| R-02-05-41 | Mỗi lần lô sang trạng thái cuối (Hoàn tất, Hoàn tất có lỗi, Dừng do `ERR-DAY`), kể cả sau Thử lại, phát một EV-26 mới (`EventId` mới) mang loại thao tác và số dòng theo kết quả, không mang mã đơn; EV-26 phát sau cùng, sau mọi EV-31 và EV-21 của các dòng. Phát qua outbox của lõi [chờ A-55]. | BR-M02-103, BR-M02-135, EV-26, A-55 |
| R-02-05-42 | Giao dịch TX-11 (ngừng sử dụng, đổi loại, gán ghi chú, khoá phòng, mỗi phòng của lô) chờ khoá `Room` mà Đóng ngày đang giữ quá thời hạn (CF-31 cộng 5 giây; MOD-02 đọc CF-31 qua VW-07 và không tự đặt thời hạn riêng) thì nhận `ERR-BUSY` và không ghi gì; thao tác đơn lẻ giữ nguyên giá trị đã nhập và hiện "Hệ thống đang đóng ngày, thử lại sau ít phút". Thêm phòng, sửa thông tin phòng (không đổi loại hay trạng thái), tạo theo dải và nhập file không thuộc TX-11 nên không nhận `ERR-BUSY`. | BR-M02-161, BR-M02-158, TX-11 |
| R-02-05-43 | Giai đoạn 1 KHÔNG có xoá hàng loạt và bật lại hàng loạt phòng: dải hoặc file tạo nhầm được ngăn bằng bước Xem trước, trần 1000 phòng và Chặn mọi dòng sai; phòng tạo nhầm gỡ bằng xoá từng phòng chưa tham chiếu; khoá hàng loạt mở bằng Mở khoá từng khoá. | 00_index mục Không làm, OQ-M02-046 |
| R-02-05-44 | Bốn cột kiểm toán: `CreatedDate`, `CreatedUser` tự điền khi tạo; `UpdatedDate`, `UpdatedUser` để trống tới lần sửa đầu tiên rồi tự điền ở mỗi lần sửa; dữ liệu nạp ghi `CreatedUser` = 0. Mỗi thao tác thêm, sửa, xoá, ngừng sử dụng sinh nhật ký do lõi ghi cùng giao dịch; mỗi `RoomBlock` do khoá hàng loạt tạo (R-02-05-40) còn ghi nhật ký quy trình `CreateRoomBlock` (K78) cùng giao dịch của phòng đó, như F-02-06 (R-02-06-29). | BR-M02-013, BR-M02-004, A-59, A-18 [AI đề xuất: phần nhật ký quy trình `CreateRoomBlock`, soát chéo Q-73] |
| R-02-05-45 | Không có dữ liệu khởi tạo cho `Room`: quản trị viên tự tạo phòng của từng khách sạn. | A-58 |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý [AI đề xuất]. Thông điệp theo SRS; câu không có ở SRS đánh dấu [AI đề xuất].

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| `Code` rỗng hoặc vượt 50 ký tự | REQUIRED / LENGTH | "Mã không được để trống" / "Mã tối đa 50 ký tự" dưới ô, không ghi [AI đề xuất câu chữ độ dài] |
| `Order` ngoài 0..9999 hoặc không nguyên | ORDER_INVALID | "Thứ tự phải là số nguyên từ 0 đến 9999" dưới ô, không ghi |
| Trùng `Code` trong khách sạn | DUPLICATE | "Mã đã tồn tại" dưới ô `Code`, không ghi |
| `ZoneId`, `FloorId`, `RoomTypeId` sai khách sạn, khu vực không phải Hotel, tầng không thuộc khu vực | REF_INVALID | Từ chối ở máy chủ, không ghi [AI đề xuất tên mã] |
| Cha (khu vực, tầng, loại phòng) đang Ngừng sử dụng khi bật lại | PARENT_INACTIVE | "Hãy dùng lại [khu vực, tầng hoặc loại phòng] [Code] trước", không ghi |
| Thêm phòng khi chưa có khu vực Hotel / tầng / loại phòng | PREREQUISITE_MISSING | Ba thông điệp của R-02-05-6; không mở hộp hoặc khoá Lưu |
| Sửa hoặc xoá bản ghi không còn | NOT_FOUND | "Dữ liệu không tồn tại" |
| Sửa mang `Code` khác mã đang lưu | CODE_IMMUTABLE | "Mã không đổi được sau khi tạo" dưới ô `Code`, ô `Code` khoá [dev 2026-12-09; thay CODE_LOCKED] |
| Xoá khi còn tham chiếu | IN_USE | "Không thể xoá vì đã có N bản ghi khác sử dụng"; chỉ cho Ngừng sử dụng |
| Đổi loại hoặc ngừng sử dụng phòng đang Checkin | GATE_BLOCKED | Chặn, hiện thông điệp của bên đăng ký (MOD-06), không ghi |
| GATE-08 không trả được kết quả | GATE_UNAVAILABLE | Tính là vướng mức chặn; không ghi; "Không kiểm tra được phòng này; hãy thử lại" [lấy câu của BR-M02-041] |
| Dải: số lượng vượt 1000 | RANGE_TOO_LARGE | "Tối đa 1000 phòng mỗi lần", khoá Xem trước |
| Dải: mã vượt 50 ký tự hoặc `Order` tự tăng vượt 9999 | PREVIEW_BLOCKED | Dòng Chặn ("Thứ tự vượt 9999" hoặc mã quá dài), khoá Tạo, không tạo phòng nào |
| Tệp quá 1000 dòng hoặc 2 MB | IMPORT_TOO_LARGE | "File tối đa 1000 dòng và 2 MB", không dựng xem trước |
| Tiêu đề tệp sai | IMPORT_HEADER_INVALID | Từ chối cả tệp, nêu các cột đúng [AI đề xuất câu chữ] |
| Dòng tệp thiếu mã hoặc mã khu vực, tầng, loại phòng không có | PREVIEW_BLOCKED | Dòng Chặn kèm số dòng của tệp; khoá Tạo |
| Mã đã có / trùng trong dải hoặc tệp | (kết quả Bỏ qua) | "Mã đã tồn tại" hoặc "Mã trùng trong file hoặc dải"; các dòng Hợp lệ vẫn tạo |
| Một phòng vỡ ràng buộc duy nhất giữa chừng khi tạo | CREATE_FAILED | Dòng kết quả Lỗi kèm lý do; không hoàn lại phòng khác |
| Gán ghi chú cho phòng đã có ghi chú | (kết quả Bỏ qua) | "Đã gắn ghi chú này" |
| Dòng lô gặp trạng thái đã đổi hoặc phòng bị giữ | ERR-STATE / ERR-ROOM | Dòng Lỗi kèm mã; Thử lại được |
| Chờ khoá `Room` quá hạn | ERR-BUSY | Thao tác đơn: giữ giá trị, "Hệ thống đang đóng ngày, thử lại sau ít phút"; dòng lô: Lỗi Thử lại được, KHÔNG dừng lô |
| Ngày hệ thống lệch `ExpectedDate` giữa chừng | ERR-DAY | Dừng lô; dòng chưa chạy "Chưa xử lý (ERR-DAY)"; tiếp tục sau khi xác nhận ngày mới |

## Phạm vi dữ liệu & quyền
- Quản trị viên thấy và sửa mọi phòng của khách sạn đang mở; không thấy phòng của khách sạn khác (A-10).
- Quyền theo `Controller/Action` ở SSO (A-09). Mã truy vết SRS (không dùng làm tên quyền): M02-F05-VIEW, -ADD, -ADD_RANGE, -IMPORT, -EDIT, -DELETE, -BULK_CHANGE_TYPE, -BULK_NOTE, -BULK_BLOCK, -BULK_DISABLE.
- Các lối Khoá phòng, Phòng thông nhau, Ghi chú nâng cao trên dòng phòng hiện theo quyền của F-02-06, F-02-07, F-02-08 (Quản lý khách sạn), không theo quyền của chức năng này.
- Nút Thử lại và Tiếp tục (sau `ERR-DAY`) của lô cần mã hành động riêng kế thừa quyền của thao tác (SM-09, CR-13); SRS của M02-F05 chưa khai hai mã này (xem Còn mở).

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `Room` | SELECT | `Id`, `ZoneId`, `FloorId`, `RoomTypeId`, `Code`, `HousekeepingStatus`, `HousekeepingNote`, `Order`, `Status`, `CreatedDate`, `UpdatedDate` (lọc `HotelId`) |
| `Room` | INSERT | `HotelId`, `ZoneId`, `FloorId`, `RoomTypeId`, `Code`, `HousekeepingStatus` (0), `Order`, `Status` (true), `CreatedDate`, `CreatedUser` |
| `Room` | UPDATE | `ZoneId`, `FloorId`, `RoomTypeId`, `Code`, `Order`, `Status`, `UpdatedDate`, `UpdatedUser`; KHÔNG ghi `HousekeepingStatus`, `HousekeepingNote`, `HousekeepingUpdatedAt` (MOD-05) |
| `Room` | DELETE | một dòng theo `Id`, chỉ khi DC-12 đếm bằng 0 |
| `Zone` | SELECT | `Id`, `Code`, `Name`, `Type`, `Status` — ô chọn khu vực (chỉ `Type` 0 đang Sử dụng), đọc lại `Status` cha khi bật lại phòng |
| `Floor` | SELECT | `Id`, `ZoneId`, `Code`, `Name`, `Status` — ô chọn tầng theo khu vực |
| `RoomType` | SELECT | `Id`, `Code`, `Name`, `Status` — ô chọn loại phòng, tab / lọc loại phòng |
| `RoomBlock` | INSERT | (khoá hàng loạt) `HotelId`, `RoomId`, `Type`, `Reason`, `StartDate`, `PlannedEndDate`, `CreatedDate`, `CreatedUser`; mỗi dòng kèm nhật ký quy trình `CreateRoomBlock` (K78) do lõi ghi cùng giao dịch |
| `RoomBlock` | SELECT COUNT | `RoomId` — đếm tham chiếu khi xoá (DC-12) |
| `RoomConnection` | DELETE | các cặp có `RoomId` hoặc `ConnectedRoomId` là phòng bị xoá |
| `RoomAdvancedNote` | SELECT / INSERT / DELETE | `RoomId`, `AdvancedNoteId` — kiểm "đã gắn" khi gán hàng loạt, thêm dòng gắn; xoá các dòng của phòng bị xoá |
| `AdvancedNote` | SELECT | `Id`, `HotelId`, `Code`, `Name`, `Type`, `Status` — ô chọn ghi chú (chỉ đang Sử dụng, của khách sạn đang mở) và kiểm cùng khách sạn trước khi ghi |
| `Hotel` | SELECT | `MaxRoomsPerReservation` (CF-10), `BatchChunkSize` (CF-11), `GateRunTimeoutSeconds` (CF-31) |
| `TimeSystem` (MOD-11) | SELECT | `Date` — ngày hệ thống (VW-01, DC-01) cho `ExpectedDate` và kiểm ngày của lô (R-02-05-32, R-02-05-34) |
| `BatchOperation` | INSERT / UPDATE | `HotelId`, `OperationType`, `Status`, `RequestId`, `ExpectedDate`, `AcknowledgedWarnings`, `CreatedDate`, `CreatedUser`, `UpdatedDate`, `UpdatedUser` — tạo lúc xác nhận, cập nhật trạng thái khi chạy, Thử lại, Dừng do `ERR-DAY` |
| `BatchOperationItem` | INSERT / UPDATE | `BatchId`, `ItemNo`, `TargetId` (= `RoomId`), `Result`, `ResultCode` |
| `CommandRequest` | SELECT / INSERT | `HotelId`, `RequestId`, `ResultCode`, `ReasonCode`, `ResultJson`, `CreatedDate` — tra `RequestId` trước khi chạy lô, lưu kết quả Thành công và `ERR-STATE` |
| `ReservationRoom` (MOD-06) | SELECT COUNT (qua DC-12) | `RoomId` — đếm phòng-đơn kể cả lịch sử khi xoá; GATE-08 đọc phòng-đơn Checkin / Booked khi đổi loại phòng hoặc ngừng sử dụng (R-02-05-10) |
| `ReservationRoomPrice` (MOD-06) | SELECT COUNT (qua DC-12) | `RoomId` — đếm dòng giá theo phòng |
| `RoomMoveHistory` (MOD-06) | SELECT COUNT (qua DC-12) | `FromRoomId`, `ToRoomId` — đếm lịch sử đổi phòng |
| `StayDeclaration` (MOD-07) | SELECT COUNT (qua DC-12) | `RoomId` — đếm khai báo lưu trú |
| `Transaction` (MOD-08) | SELECT COUNT (qua DC-12) | `RoomId` — đếm giao dịch |
| `Complaint` (MOD-13) | SELECT COUNT (qua DC-12) | `RoomId` — đếm khiếu nại |
| `BatchOperationItem` (MOD-05, bảng nền tảng) | SELECT COUNT (qua DC-12) | `TargetId` (= `RoomId`, `bigint`) nối `BatchOperation.OperationType` bắt đầu «HousekeepingStatus.» — đếm dòng lô cập nhật buồng phòng; KHÔNG đếm theo `TargetId` trần vì cột đa nghĩa (R-02-05-14); cần chỉ mục `IX_BatchOperationItem_TargetId (TargetId)` (`sql-table/BatchOperationItem.sql`, script `2026-12-09_batch-operation-item-chi-muc-target-id.sql`) |

Bảng của module khác đã có ở `sql-table/` và được khai ở `tables:` là chỉ đọc: ngày hệ thống (MOD-11, `TimeSystem`, đọc `ExpectedDate` và kiểm ngày; A-68) và các bảng có cột tham chiếu tới phòng mà DC-12 đếm khi xoá, đổi `Code` hoặc ngừng sử dụng (bảng dưới). DC-12 đếm qua danh sách tham chiếu logic (bảng, cột) do nền tảng đăng ký (A-60: không có khoá ngoại vật lý); MOD-02 chỉ nhận kết quả đếm. Phòng-đơn còn do GATE-08 của bên đăng ký (MOD-06; A-70) đọc cho việc kiểm cổng, chức năng này không đọc trực tiếp cho việc đó. Sự kiện EV-31 (mỗi phòng), EV-21 (khoá hàng loạt, mỗi phòng một sự kiện loại đặt) và EV-26 (mỗi lần lô kết thúc) phát qua outbox của lõi [chờ A-55]; chưa có bảng `EventOutbox` ở PMS.

## Giao diện
[dev duyệt 2026-11-21] (Q-56, theo mặc định: chấp nhận điểm chung C1–C5 và các điểm đề xuất của từng bảng) Căn cứ: loại màn, cỡ hộp thoại, nút và thông báo lấy từ khung FE (`list`, `form-dialog`, `master-detail-dialog`, `confirm` trong `fe-ui-catalog.yaml`; `ux/kinds/list.md`, `form-dialog.md`, `master-detail-dialog.md`, `confirm.md`, `wizard.md`); cột và ô lấy từ bảng Trường dữ liệu của SRS (`04_F05_phong`); vị trí tab lấy từ bố cục 7 tab ở `00_index`. **SRS chỉ mô tả bằng chữ (tab, nút, cột, ô, thông điệp), không có mockup**, nên bố cục chi tiết là thiết kế mới của AI (D10). Hai điểm khung FE chưa có tiền lệ được nêu rõ ở bảng điểm cần quyết (chọn theo bộ lọc UI-02-05-6; hộp ba trạng thái thay `wizard` UI-02-05-4); `master-detail-dialog` chưa có mẫu biên dịch sống (UI-02-05-3); mọi điểm "chưa kiểm" là chưa thử qua gate.

**Màn và luồng.** M1 Danh sách phòng (`list`, nội dung của tab 6 "Phòng" trong hộp cấu hình khách sạn của F-02-01). Từ M1: **Thêm mới** hoặc bấm đúp / `Sửa` → M2 Hộp phòng; **Tạo theo dải** hoặc **Nhập từ file** → M3 Hộp tạo hàng loạt; chọn các dòng → thanh "Hành động (N)": Đổi loại phòng · Gán ghi chú nâng cao · Khoá phòng · Ngừng sử dụng → M4 Hộp thao tác hàng loạt; menu ⋮ của dòng: Khoá phòng (F-02-06), Phòng thông nhau (F-02-07), Ghi chú nâng cao (F-02-08), Lịch sử, Xoá. Từ M2: Lưu có cảnh báo của GATE-08 hoặc DC-12 → M5 Cảnh báo (`confirm`); Xoá → M6 Xác nhận xoá (`confirm`). Nút **Lịch sử** mở nhật ký thao tác của lõi. Không có màn xem riêng (danh mục, D11).

**M1 — Danh sách phòng.** Đầu trang: tiêu đề, nút `Thêm mới` (chính), `Tạo theo dải`, `Nhập từ file`, `Lịch sử`, trợ giúp. Hàng chip trạng thái: *Tất cả · Sử dụng · Ngừng sử dụng* (kèm số đếm). Lưới (8 cột hiện mặc định): hộp chọn · STT · Khu vực · Tầng · Loại phòng · Mã · Thứ tự · Buồng phòng (pill xám có icon, chỉ đọc) · Trạng thái (pill có viền); Ngày tạo, Ngày sửa ẩn mặc định (bật ở Cấu hình cột). Hàng tìm ở tiêu đề cột: Khu vực, Tầng, Loại phòng (chọn nhiều), Mã (chữ), Trạng thái; sắp xếp mặc định `Order` tăng dần rồi `Code`; phân trang 50 dòng (tối đa 100). Khi có dòng được chọn: thanh "Hành động (N)" với bốn thao tác (Ngừng sử dụng đặt cuối), nút "Bỏ chọn", và nút "Chọn tất cả N phòng khớp bộ lọc" (xem UI-02-05-6). Cột tác vụ: `Sửa`; menu ⋮: Khoá phòng, Phòng thông nhau, Ghi chú nâng cao, `Lịch sử`, `Xoá` (cuối, đỏ). Rỗng chưa có dữ liệu: "Chưa có phòng" + nút "Thêm phòng" và "Tạo theo dải" (nếu khách sạn chưa có khu vực loại Hotel thì nút khoá kèm thông điệp của R-02-05-6); rỗng do lọc: câu riêng + "Xóa bộ lọc"; lỗi tải: "Thử lại".

**M2 — Hộp phòng (thêm / sửa).** [dev duyệt 2026-12-09, đợt «dễ nhập»: chỉ đổi cách xếp ô, không đổi nghiệp vụ] Thêm: `form-dialog` `dialog-lg`, 6 ô chia 2 nhóm; ô hay nhập đứng đầu đúng thứ tự gõ. Nhóm "Thông tin phòng": Khu vực* (ô chọn, chỉ khu vực loại Hotel đang Sử dụng), Tầng* (ô chọn phụ thuộc khu vực, chỉ tầng đang Sử dụng; trống kèm "Khu vực này chưa có tầng; hãy tạo tầng trước khi tạo phòng"), Loại phòng* (ô chọn, đang Sử dụng; trống kèm "Khách sạn chưa có loại phòng; hãy tạo loại phòng trước khi tạo phòng"), Mã* (chữ, ≤ 50; khoá khi sửa — R-02-05-13). Nhóm "Tuỳ chọn khác": Thứ tự* (số nguyên 0–9999, điền sẵn lớn nhất cùng tầng cộng 1) và Trạng thái (công tắc, bật sẵn; chỉ hiện khi sửa) cùng một hàng. Sửa: cùng hộp ở cỡ `master-detail-dialog` `dialog-xl`, thêm dải chỉ đọc "Buồng phòng: [trạng thái] · Ghi chú buồng phòng: [nội dung] · Cập nhật [dd/MM/yyyy HH:mm]" (do MOD-05 ghi) và hai khối con phân trang, lưu từng thao tác (toast riêng): "Phòng thông nhau" (F-02-07) và "Ghi chú nâng cao" (F-02-08); khi thêm, hai khối KHÔNG vẽ mà chỉ có MỘT dòng gợi ý "Lưu phòng xong, bấm Sửa để thêm phòng thông nhau và ghi chú nâng cao". Nút: `Lưu` (chính; chỉ lưu phần phòng; luôn bấm được — còn ô trống thì hiện lỗi và nhảy tới ô lỗi đầu), `Lưu và thêm mới` (khi thêm; nhớ lại Khu vực, Tầng, Loại phòng và điền Thứ tự kế tiếp của tầng), `Đóng`, `Xoá` (chỉ khi sửa), biểu tượng hợp lệ.

**M3 — Hộp tạo hàng loạt (theo dải hoặc từ file).** MỘT hộp `form-dialog` `dialog-xl` đổi nội dung theo ba trạng thái (dải chữ "1 Nhập › 2 Xem trước › 3 Kết quả", không dùng `mat-stepper`). *Trạng thái 1 — Nhập.* Theo dải [dev duyệt 2026-12-09: ô hay nhập trước, hai ô đều có sẵn 1 xuống "Tuỳ chọn khác"]: nhóm "Vị trí và loại" (Khu vực*, Tầng*, Loại phòng* — một hàng ba ô), nhóm "Cách đặt mã" (Tiền tố ≤ 40, Số bắt đầu* ≥ 0, Số lượng* 1–1000 — một hàng ba ô), kèm dòng tính tức thì "Mã đầu P0501 · mã cuối P0514 · 14 phòng", rồi nhóm "Tuỳ chọn khác" (Bước nhảy* ≥ 1 mặc định 1, Số chữ số* ≥ 1 mặc định 1). Từ file: ô chọn tệp CSV UTF-8 (≤ 1000 dòng, ≤ 2 MB), nút `Tải tệp mẫu`, mô tả năm cột `Code`, `ZoneCode`, `FloorCode`, `RoomTypeCode`, `Order`. Nút: `Xem trước` (chính; luôn bấm được — form chưa hợp lệ thì hiện lỗi và nhảy tới ô lỗi đầu; khoá khi đã đổi khách sạn), `Đóng`. *Trạng thái 2 — Xem trước.* Dải tóm tắt "Hợp lệ N · Bỏ qua N · Chặn N", chip lọc theo kết quả, bảng (STT hoặc số dòng tệp · Mã · Khu vực · Tầng · Loại phòng · Thứ tự · Kết quả (pill) · Lý do) phân trang 100 dòng. Nút: `Quay lại` (giữ giá trị đã nhập), `Tạo N phòng` (chính; khoá khi còn dòng Chặn hoặc đang xử lý), `Đóng`. *Trạng thái 3 — Kết quả.* Thanh tiến độ khi chạy lâu, bảng kết quả (Đã tạo · Bỏ qua kèm lý do · Lỗi kèm lý do) phân trang 100 dòng; nút `Đóng` (chính); danh sách phòng nạp lại.

**M4 — Hộp thao tác hàng loạt.** `form-dialog` `dialog-xl`, cùng ba trạng thái. *Tham số* (chỉ khi có): Đổi loại phòng: Loại phòng mới*; Gán ghi chú: Ghi chú nâng cao* (kèm Loại của nhãn); Khoá phòng: Loại khoá*, Lý do*, Ngày bắt đầu*, Ngày cuối khoá dự kiến (cùng quy tắc, cùng hàng ngày từ–đến và thông điệp như hộp khoá của F-02-06); Ngừng sử dụng: không có tham số. *Xem trước:* dải "Đã chọn N phòng · chạy M lô (tối đa CF-10 phòng mỗi lô)", tóm tắt "Hợp lệ · Cảnh báo · Chặn", bảng từng phòng (Phòng · Loại phòng · Kết quả (pill) · Chi tiết; cảnh báo gộp theo đơn nêu mã đặt phòng, khoảng ngày và lời nhắc xếp lại phòng); có cảnh báo thì hiện ô tích "Tôi đã đọc N cảnh báo" mở khoá nút chạy. Nút: `Quay lại`, `Xác nhận và chạy` (chính), `Đóng`. *Chạy và kết quả:* thanh tiến độ "đã xử lý X/Y", bảng kết quả từng phòng (Đã xử lý · Bỏ qua kèm lý do · Lỗi kèm mã · Chưa xử lý (`ERR-DAY`)), nút `Thử lại N dòng lỗi` (cùng `BatchOperation`), nút `Tiếp tục` khi Dừng do `ERR-DAY` (kèm câu nêu ngày hệ thống cũ và mới để xác nhận), `Sao chép danh sách lỗi`, `Đóng`.

**M5 / M6.** M5 (`confirm`, `dialog-md`): khi Lưu phòng đổi loại hoặc ngừng sử dụng mà có cảnh báo: tiêu đề "Lưu thay đổi phòng [Mã]?", danh sách đơn Booked trùng (mã đặt phòng · khoảng ngày) và câu "Các đơn này phải xếp lại phòng ở module đặt phòng", kèm số bản ghi còn tham chiếu theo từng bảng (DC-12); nút `Vẫn lưu` / `Huỷ`. Phòng đang Checkin: hộp thông báo chỉ nút `Đóng` nêu nguyên văn thông điệp của MOD-06. M6 (`confirm`, `dialog-sm`): "Xoá phòng [Mã]?", câu hậu quả "Phòng chưa có đơn, khoá hay giao dịch nào; xoá kèm các liên kết phòng thông nhau và ghi chú gắn phòng; mã dùng lại được", nút `Xoá` / `Huỷ`.

**Hình phác (M1 / M4).**
```
 M1                                                                       
 [Thêm mới] [Tạo theo dải] [Nhập từ file] [Lịch sử]   Tất cả | Sử dụng | Ngừng
 [Hành động (3) v]  [Chọn tất cả 214 phòng khớp bộ lọc]  [Bỏ chọn]
 [] STT Khu vực Tầng   Loại   Mã   Thứ tự Buồng phòng  Trạng thái
 [x] 1  Toà A   Tầng 2 Deluxe 201  1      Đã dọn       Sử dụng
 [x] 2  Toà A   Tầng 2 Deluxe 202  2      Bẩn          Sử dụng
 ...
 M4 — Ngừng sử dụng 14 phòng (xl)
 Đã chọn 14 phòng · chạy 1 lô (tối đa 100 phòng mỗi lô) · Hợp lệ 11 · Cảnh báo 2 · Chặn 1
 Phòng Loại     Kết quả   Chi tiết
 201   Deluxe   Hợp lệ
 305   Standard Cảnh báo  Đơn BK-2026-00123 (10/12–12/12) phải xếp lại phòng
 412   Standard Chặn      Đang có khách, trả phòng ngày 22/11
 [ ] Tôi đã đọc 2 cảnh báo           [Đóng] [Quay lại] [Xác nhận và chạy]
```

**Điểm cần dev quyết** (dev đã duyệt cả bảng theo mặc định 2026-11-21, Q-56; điểm chung C1–C5 ở `decisions.md`)
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-02-05-1 | Tìm ở **tiêu đề cột** (Mã, Khu vực, Tầng, Loại phòng) — thay "ô tìm nhanh theo `Code`" của SRS (điểm chung C1, luật L4) | Thêm ô "Tìm nhanh" chung: trái luật L4, cần ngoại lệ có tên |
| UI-02-05-2 | Loại phòng là **cột** "Loại phòng" có ô lọc chọn nhiều ở tiêu đề cột, thay "thanh tab ngang theo loại phòng, có mục Tất cả" của SRS (luật L4 cấm tab / nút phạm vi riêng ngoài lưới); ô Loại phòng trong hộp thêm điền sẵn theo bộ lọc nếu chọn đúng một loại (SRS: "loại phòng của tab ngang đang chọn") | Hàng tab ngang theo loại phòng đúng chữ SRS: `g-tabs` kiểu chỉ-đầu-tab (mẫu `port-statistics`, lõi chưa có input `headerOnly`, chưa kiểm), cần ngoại lệ có tên với luật L4; số tab = số loại phòng |
| UI-02-05-3 | Hộp sửa phòng là `master-detail-dialog` `dialog-xl` chứa hai khối con F-02-07 và F-02-08 (SRS F07, F08: "mục trong hộp thoại sửa phòng"). Khung này chưa có mẫu biên dịch sống (chưa kiểm). Thêm phòng dùng `form-dialog` `dialog-lg` | Hộp phòng giữ `lg` chỉ 6 ô; "Phòng thông nhau" và "Ghi chú nâng cao" là hộp riêng mở từ menu ⋮ của dòng (đúng chữ SRS F05 "mỗi dòng có các nút thao tác của F06, F07, F08"; SRS tự lệch giữa hai chỗ này) |
| UI-02-05-4 | Tạo theo dải và nhập từ file là MỘT hộp ba trạng thái (Nhập › Xem trước › Kết quả), KHÔNG dùng `wizard`: `wizard.md` ghi 0 module nghiệp vụ dùng, `mat-stepper` chưa có wrapper `g-*`, và cấm wizard cho việc làm được bằng một form | `wizard` ba bước: cần xác nhận có consumer và dựng wrapper stepper (chưa kiểm), hộp lớn hơn |
| UI-02-05-5 | **Có** nút `Nhập từ file` (SRS BR-M02-102 đòi nhập CSV) — ngoại lệ có chủ đích của điểm chung C3; **không** có Xuất Excel. Hộp M3 dùng cùng ý "kiểm trước rồi nhập sau" của `openImportDialog` (`GImportDialog`, `maxRows` ≤ 1000) nếu nó nhận được CSV UTF-8, hiện ba kết quả Hợp lệ / Bỏ qua / Chặn kèm số dòng tệp và phân trang 100 dòng; nếu không thì hộp tự dựng như mô tả (chưa kiểm `GImportDialog`) | Hộp tự dựng hoàn toàn (như mô tả M3); hoặc bỏ nhập từ file ở giai đoạn 1 (trái SRS) |
| UI-02-05-6 | "Chọn tất cả theo bộ lọc" (SRS BR-M02-098, BR-M02-099) là chế độ riêng: nút "Chọn tất cả N phòng khớp bộ lọc" ở thanh hành động; lệnh gửi bộ lọc và số phòng mong đợi, máy chủ dựng tập phòng, xem trước nêu số phòng và số lô. Khung `list` chỉ cho chọn trong TRANG hiện tại (`list.md`, `ux-global.md` mục 2: "không hứa chọn tất cả N bản ghi") nên đây là điểm chưa có tiền lệ; cũng là đường vào của "Ngừng sử dụng các phòng của khu vực / tầng" (F-02-02, F-02-03) | Chỉ chọn theo trang (≤ 100 phòng một lần chọn), người dùng lặp nhiều lần; khu vực hoặc tầng nhiều hơn 100 phòng phải làm nhiều lượt |
| UI-02-05-7 | Xem trước hàng loạt có ba mức Hợp lệ / Cảnh báo / Chặn; có cảnh báo thì cần tích "Tôi đã đọc N cảnh báo" rồi bấm `Xác nhận và chạy` (xác nhận MỘT lần cho cả lần chạy, BR-M02-104) | Không ô tích: bấm `Xác nhận và chạy` đã là xác nhận (SRS: "cảnh báo mềm tính là đã xác nhận cho cả lần chạy"); dễ bấm lướt qua cảnh báo |
| UI-02-05-8 | Kết quả lô, Thử lại và Tiếp tục nằm trong cùng hộp M4; dùng thành phần `BulkResultDialog` của lõi (thanh %, gom theo lý do, Thử lại N lỗi, sao chép danh sách lỗi) nếu đọc được `BatchOperationItem` (chưa kiểm) | Hộp tự dựng. Dù chọn cách nào, SRS chưa khai mã hành động cho nút Thử lại và Tiếp tục (xem Còn mở) |
| UI-02-05-9 | Cột Buồng phòng (chỉ đọc) là pill xám có icon; cột Trạng thái là pill có màu (`list.md`: mỗi dòng không quá một cột màu mạnh). Hộp thêm KHÔNG có nút "Lưu và thêm mới" (SRS không có; thêm nhiều phòng dùng Tạo theo dải) | Pill buồng phòng có màu theo trạng thái (hai cột màu mạnh một dòng, cần ngoại lệ có lý do ở `decisions.md`); thêm "Lưu và thêm mới" để nhập lẻ liên tiếp |
| UI-02-05-10 | Không có xoá hàng loạt và bật lại hàng loạt phòng (R-02-05-43, OQ-M02-046 của SRS) | Thêm hai loại lô mới (xoá thật phòng chưa tham chiếu; bật lại phòng) qua EP-16, kèm sửa danh sách loại lô ở DC-13 của hợp đồng |
| UI-02-05-11 | M1 là nội dung của tab 6 trong hộp cấu hình khách sạn; vị trí cuối do F-02-01 quyết | Màn riêng trong menu: F-02-01 phải bỏ tab này |

## Còn mở
- Giao diện: dev đã duyệt theo mặc định ngày 2026-11-21 (A-67).
- OQ-M02-046 (SRS) — thêm thao tác hàng loạt xoá phòng và bật lại phòng: còn mở nhưng mặc định "không làm ở giai đoạn 1" (R-02-05-43); theo A-65 (còn OQ mở) nên F-02-05 là `de-xuat` và `open:` có mã này. Nếu dev muốn làm thì F-02-05 phải thêm hai loại lô và đổi tệp này.
- OQ-M02-022 (SRS, thứ tự sắp xếp mặc định) còn mở nhưng không làm đổi `trang_thai`; đang dùng `Order` tăng dần rồi `Code`.
- Mã hành động của nút Thử lại và Tiếp tục (sau `ERR-DAY`) của lô: SM-09 yêu cầu module chủ khai mã riêng kế thừa quyền của thao tác (ví dụ MOD-05 khai `M05-F03-RESUME_BULK`), nhưng bảng Hành động của `04_F05` không có hai mã này. Ghi nhận để SRS bổ sung; trong lúc chờ, hai nút dùng quyền của chính thao tác hàng loạt [AI đề xuất].
- `BatchOperation` được tạo lúc người dùng xác nhận (LF-M02-07 bước 4, BR-M02-103) hay đã có dòng ở trạng thái Chờ xác nhận từ lúc xem trước (SM-09 và `EBatchStatus` 0): đang theo cách thứ nhất [AI đề xuất]; GĐ 6 chốt.
- Khoá phòng hàng loạt do Quản trị viên chạy (BR-M02-103) trong khi key K78 ở tệp luồng có tác nhân Quản lý; chưa lệch hành vi vì luồng phẳng (D12), nhưng khi bật phân quyền cần quyết ai được `M02-F05-BULK_BLOCK`.
- Đã sửa theo soát chéo 2026-11-21 (A-81, mặc định ◐ của AI): DC-12 đếm thêm `ReservationRoomPrice.RoomId`, `RoomMoveHistory.FromRoomId` và `ToRoomId`, `StayDeclaration.RoomId` (R-02-05-14) và các bảng đó khai ở `tables:` là chỉ đọc; khoá hàng loạt ghi nhật ký quy trình `CreateRoomBlock` cho mỗi `RoomBlock` (R-02-05-40, R-02-05-44); R-02-05-38 nêu rõ hai câu của SRS (Bỏ qua "Đã gắn ghi chú này" và từ chối "Phòng đã có ghi chú này"); nhãn bộ lọc "Ngừng sử dụng".
- Đã sửa 2026-12-09 (dev duyệt Hướng A, phiếu «RoomReferenceCounter thiếu BatchOperationItem», từ rà độc lập đợt 4 điểm backlog Buồng phòng): DC-12 đếm thêm dòng lô cập nhật buồng phòng (`BatchOperationItem.TargetId` của lô có `OperationType` bắt đầu «HousekeepingStatus.») ở R-02-05-14 / R-02-05-15, bước 1 của «Xoá» và bảng tác động; lý do: dòng lô Buồng phòng lưu `TargetId` = Id phòng nhưng chưa được đếm nên phòng chỉ còn nằm trong dòng lô vẫn xoá thật được và làm kẹt «Thử lại» của lô (trái nguyên tắc danh mục toàn vẹn số liệu, R-02-05-13). Hệ quả: phòng từng được cập nhật buồng phòng hàng loạt chỉ còn «Ngừng sử dụng». Có chỉ mục `IX_BatchOperationItem_TargetId (TargetId)` (script `scripts/sql/2026-12-09_batch-operation-item-chi-muc-target-id.sql`, chờ chạy; chưa chạy thì câu đếm quét bảng vì khoá chính là `(BatchId, ItemNo)`; CHẠY SCRIPT NÀY TRƯỚC khi triển khai bản API mới — kết quả đếm vẫn đúng khi chưa có chỉ mục, nhưng Xoá phòng chạy SERIALIZABLE nên phép đếm quét và khoá khoảng cả bảng lô, chặn ghi `BatchOperationItem` của mọi loại lô; khoá hẹp chỉ có khi đã có chỉ mục); `GetById` không còn đếm tham chiếu (dev chốt 2026-12-09 «Cả hai»: bỏ `RoomDTO.ReferenceCount` và thêm chỉ mục), bộ đếm chỉ chạy ở `CountReferences` / `CountReferencesBatch` / `Delete`.
- Bốn lô riêng của MOD-02 (R-02-05-31…37, loại thao tác `M02-F05-BULK_*`, `TargetId` = Id phòng) CHƯA làm (A-90): hàng loạt của Phòng hiện dùng khung hàng loạt chuẩn, không ghi `BatchOperation`. Khi làm phải mở rộng bộ lọc loại lô của bộ đếm DC-12 ở R-02-05-14 (truyền DANH SÁCH tiền tố loại lô thay vì chỉ tiền tố «HousekeepingStatus.») kẻo phòng nằm trong dòng của các lô đó lại không được đếm và xoá thật được.
