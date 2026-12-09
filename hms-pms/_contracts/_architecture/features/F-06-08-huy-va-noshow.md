---
id: F-06-08
name: Huỷ và NoShow
module: ReservationStay
module_no: 6
actor: LE_TAN — Lễ tân
trang_thai: chot
ma: chua-sinh
sources: [16_NEW_BusinessFlow §2.1 §2.15 §3 K08 K09, doc/modules/MOD-06_dat-phong-luu-tru/04_F08_huy-va-noshow.md, doc/modules/MOD-06_dat-phong-luu-tru/01_quy-tac-chung.md, doc/modules/MOD-06_dat-phong-luu-tru/05_du-lieu.md, doc/modules/MOD-06_dat-phong-luu-tru/07_nghiem-thu_F08.md, A-09, A-10, A-18, A-55, A-59, A-60, A-63, A-67, Q-62, Q-63, DC-01, DC-08, DC-13, DC-15, DC-16, DC-17, XF-11, TX-05, TX-06, EV-09, GATE-04, CMD-02, CMD-08, INV-17, INV-27, CF-01, CF-08, CR-13, OQ-M06-028, OQ-M06-072, OQ-M06-081]
tables:
  - sql-table/ReservationRoom.sql | doc-ghi
  - sql-table/Reservation.sql | doc-ghi
  - sql-table/ReservationRoomPrice.sql | doc-ghi
  - sql-table/Room.sql | chi-doc
  - sql-table/RoomType.sql | chi-doc
  - sql-table/Hotel.sql | chi-doc
  - sql-table/TimeSystem.sql | chi-doc
  - sql-table/Transaction.sql | chi-doc
  - sql-table/HotelServiceBinding.sql | chi-doc
  - sql-table/FolioSetting.sql | chi-doc
  - sql-table/CommandRequest.sql | doc-ghi
  - sql-table/BatchOperation.sql | doc-ghi
  - sql-table/BatchOperationItem.sql | doc-ghi
enums: [EReservationRoomStatus, EBindingCode, EPaymentKind, EBatchStatus, EBatchItemResult, EProcessLogAction]
open: []
---

# F-06-08 — Huỷ và NoShow

## Mục tiêu
Cho lễ tân huỷ hoặc đánh dấu khách không đến (NoShow) một phòng-đơn đang Booked, kể cả khi phòng khác trong đơn đã Check-in; từ 2 phòng-đơn trở lên chạy thành lô (F-06-11), mỗi phòng-đơn một giao dịch. Phí huỷ phòng là dịch vụ thường: lễ tân nhập số tiền, bấm Ghi phí huỷ để ghi vào bill của cọc, rồi ghi thanh toán hoặc hoàn tiền để mọi bill của Folio phòng-đơn về 0 trước khi huỷ; hệ thống KHÔNG tự tách giữ cọc và KHÔNG tự tính phí theo chính sách. Huỷ hoặc NoShow là cách "xoá" duy nhất của đơn và phòng-đơn (không có thao tác xoá).

Chức năng này là chức năng của hai key ở luồng 1 (tệp luồng `16_NEW_BusinessFlow.md` mục 2.1 và §3), tác nhân Lễ tân (`LE_TAN`):

| Key | Tên | Hành động nhật ký | Trạng thái (từ → sang) | Quyền ở tệp luồng |
|---|---|---|---|---|
| **K08** | Huỷ phòng-đơn | `Cancel` | `RR.Booked` → `RR.Cancel` | `Reservation/Cancel` |
| **K09** | Đánh dấu không đến (NoShow) | `NoShow` | `RR.Booked` → `RR.NoShow` | `Reservation/NoShow` |

K08 và K09 cùng một chức năng (như K16 và K18 cùng F-08-04). Ghi phí huỷ (`CANCEL_FEE`) là một giao dịch của luồng 2 (K13, F-08-02) ghi TRƯỚC K08 hoặc K09, không phải trạng thái của luồng 1. Hoàn tác Huỷ hoặc NoShow cùng ngày là K12 (F-06-15).

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO và có vai trò Lễ tân (quyền theo `Controller/Action` ở SSO, A-09; luồng phẳng D12 nên vai trò quản trị có mọi quyền). Ghi phí huỷ cần thêm mã `M06-F08-CHARGE_CANCEL_FEE` (Quản lý hoặc người được cấp).
- Mọi phòng-đơn được chọn đang Booked (nhóm Giữ chỗ), thuộc cùng một đơn của khách sạn đang mở (A-10); khách sạn có dòng `TimeSystem` (MOD-11, VW-01).
- Số dư bill của Folio từng phòng-đơn được chọn (và của đơn nếu là phòng cuối) đọc được qua VW-06 và VW-22 của MOD-08 (F-08-09, GATE-04); mọi bill phải bằng 0 trước khi huỷ.
- Muốn thu phí huỷ thì khách sạn đã gán dịch vụ `CANCEL_FEE` (`HotelServiceBinding`, CF-01, F-02-12).
- Bên nhận sự kiện EV-09: MOD-14 gửi thông báo huỷ nếu cấu hình (F-14-04); MOD-05 đọc VW-02, VW-03 để làm mới sơ đồ phòng (F-05-01, R-05-01-41).

## Luồng chính
**Huỷ hoặc NoShow một phòng-đơn — key K08 `Cancel` (`RR.Booked` → `RR.Cancel`) và K09 `NoShow` (`RR.Booked` → `RR.NoShow`)** (M06-F08-CANCEL, M06-F08-NOSHOW)
1. Người dùng bấm mục "Hủy phòng" hoặc "Khách không đến" ở menu hành động của dòng phòng-đơn Booked, hoặc nút HỦY ĐƠN ở khối thông tin đơn rồi chọn một trong hai mục (áp cho mọi phòng-đơn Booked của đơn). Chọn từ 2 phòng-đơn trở lên thì chạy bằng hộp lô của F-06-11. Hệ thống nạp lại các phòng-đơn; phòng-đơn không còn Booked thì `ERR-STATE`.
2. Hộp xác nhận mở (luôn hiện): "[Huỷ hoặc Đánh dấu khách không đến] 1 phòng-đơn của đơn [BookingReference]?" kèm bảng bill còn số dư (trang, Folio, số dư) của Folio phòng-đơn và của sổ quỹ chung chứa cọc cấp đơn, ô Phí huỷ, nút Ghi phí huỷ, lối tới ghi thanh toán hoặc hoàn tiền, ô Lý do. Giao diện sinh MỘT `RequestId` cho ý định Xác nhận huỷ hoặc NoShow.
3. NoShow: nếu ngày hệ thống nhỏ hơn ngày nhận thì chặn "Chưa đến ngày nhận phòng". Huỷ không đòi điều kiện ngày.
4. (Tuỳ chọn) Muốn thu phí: nhập Phí huỷ rồi bấm Ghi phí huỷ: máy chủ gọi CMD-02 của MOD-08 ghi dịch vụ `CANCEL_FEE` vào bill đích, commit riêng bằng TX-05 và phát EV-05; hộp hiện "Phí huỷ [số tiền] đã ghi (giao dịch [mã]), phòng [mã phòng] chưa huỷ". Dư dương thì ghi thanh toán, dư âm thì hoàn tiền bằng màn của MOD-08 (F-08-03) cho tới khi mọi bill bằng 0; bấm "Làm mới" để đọc lại bill.
5. Bấm Xác nhận: giao diện gửi lệnh kèm `ExpectedStatus` 1 và `ExpectedDate` (ngày hệ thống lúc mở hộp). Máy chủ tra `RequestId` TRƯỚC mọi so sánh.
6. Máy chủ mở TX-06: lấy khoá chia sẻ `TimeSystem`, khoá `Room` độc quyền (nếu phòng-đơn đã có `RoomId`), khoá `Reservation` độc quyền, khoá `ReservationRoom`; đọc lại tập phòng-đơn của đơn, so `ExpectedStatus` (lệch thì `ERR-STATE`) và `ExpectedDate` (lệch thì `ERR-DAY`); chạy lại GATE-04 để mọi bill bằng 0 tại lúc commit.
7. Hợp lệ, trong cùng TX-06: đặt Cancel hoặc NoShow; đồng bộ `ReservationRoomPrice.Status` (2 hoặc 0); ghi `StatusDateSystem`, `PrevStatusDateSystem`, `StatusChangedAt`; giải phóng phòng khỏi lịch (nhóm Cuối không giữ lịch); tính lại `Reservation.Status`; ghi EV-09 vào hàng đợi sự kiện (phát qua outbox của lõi [chờ A-55]); lõi ghi nhật ký thao tác (hành động `Cancel` hoặc `NoShow`) và nhật ký đổi giá trị; commit.
8. Thành công: hộp đóng, toast, hộp thoại đơn nạp lại. Thất bại: giữ hộp; phí huỷ đã ghi thì vẫn nằm trên phòng-đơn Booked.

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-06-08-1 | Chức năng thuộc hai key: K08 `Cancel` (`RR.Booked` → `RR.Cancel`, quyền `Reservation/Cancel`) và K09 `NoShow` (`RR.Booked` → `RR.NoShow`, quyền `Reservation/NoShow`), tác nhân `LE_TAN`; mỗi lần thành công ghi nhật ký với đúng hành động `Cancel` hoặc `NoShow`. Ghi phí huỷ không phải key của chức năng này (là K13 ở F-08-02). | 16_NEW_BusinessFlow §3 K08 K09, §2.15, A-18 |
| R-06-08-2 | Mọi lệnh và truy vấn chỉ xử lý khách sạn đang mở và mang `HotelId`; máy chủ đối chiếu `HotelId` của phòng-đơn, đơn và Folio với `HotelId` của lệnh và từ chối khi sai, kể cả gọi thẳng API. | BR-M06-001, BR-M06-002, A-10 |
| R-06-08-3 | Lễ tân chọn phạm vi: từng phòng-đơn hoặc cả đơn (mọi phòng-đơn đang Booked của đơn); mọi phòng-đơn chọn PHẢI đang Booked (`ExpectedStatus` 1), không còn Booked thì `ERR-STATE`; cho huỷ hoặc NoShow riêng từng phòng-đơn kể cả khi phòng khác của đơn đã Checkin hoặc Checkout (khác bản cũ cấm hoàn toàn); phòng-đơn `Checkin` KHÔNG huỷ được (dùng Check-out, F-06-07), phòng-đơn nhóm Cuối không đổi được; đơn không còn phòng-đơn Booked thì nút HỦY ĐƠN khoá. | BR-M06-086, GAP-29, SM-01 |
| R-06-08-4 | Từ 2 phòng-đơn trở lên là lô: mỗi phòng-đơn một giao dịch TX-06 và chạy bằng F-06-11; hộp xác nhận, lý do và ô phí huỷ theo dòng nằm ở hộp lô (R-06-08-23 đến R-06-08-27). Chức năng này mô tả chính xác một phòng-đơn mỗi giao dịch (INV-27). | BR-M06-086, BR-M06-125, BR-M06-126, INV-27 |
| R-06-08-5 | Hộp xác nhận LUÔN hiện, không có đường bỏ qua: "[Huỷ hoặc Đánh dấu khách không đến] [N] phòng-đơn của đơn [BookingReference]?" kèm danh sách phòng-đơn, bảng bill còn số dư của Folio từng phòng-đơn được chọn và của sổ quỹ chung chứa cọc cấp đơn (đọc VW-22, chỉ bill có số dư khác 0), ô Phí huỷ, nút Ghi phí huỷ, lối tới ghi thanh toán hoặc hoàn tiền và ô Lý do; từ chối thì dừng, không đổi gì. | BR-M06-087, XF-11 |
| R-06-08-6 | NoShow chỉ khi ngày hệ thống không nhỏ hơn ngày nhận (phần ngày của `CheckInTime`) của từng phòng-đơn được chọn; chưa tới thì chặn "Chưa đến ngày nhận phòng" kèm danh sách phòng-đơn chưa tới. Huỷ (Cancel) KHÔNG đòi điều kiện ngày. Trong lô NoShow, dòng chưa tới ngày nhận là dòng Chặn mã `CHUA_DEN_NGAY` và không chạy, dòng đã tới vẫn chạy; chỉ khi chọn đúng một phòng-đơn thì chặn cả lệnh. | BR-M06-088, BR-M06-129, BR-M06-131 |
| R-06-08-7 | NoShow KHÔNG tự động: không có đánh dấu NoShow theo giờ và hệ thống không tự nhả phòng khi quá `HoldUntil`; phòng-đơn Booked có ngày nhận không sau ngày đóng ngày là vướng mức Chặn `KHACH_CHUA_DEN` (NA-03, F-06-07, F-11-02) buộc người dùng đánh dấu NoShow, sửa ngày hoặc huỷ trước khi đóng ngày. | 00_index "Không làm", BR-M06-084, EP-13 |
| R-06-08-8 | MOD-08 đăng ký kiểm vào GATE-04; MOD-06 chạy theo LF-M06-01 và hiện đúng thông điệp kiểm tra trả: mọi bill của Folio từng phòng-đơn được chọn bằng 0; nếu sau thao tác đơn không còn phòng-đơn Booked hoặc `Checkin` thì kiểm thêm đơn thoả DC-16 (mọi bill của mọi Folio của đơn, kể cả sổ quỹ chung, bằng 0 và tổng đơn bằng 0, INV-17). Còn bill có số dư thì chặn và nêu từng bill (trang, Folio, số dư); bill dư dương thì người dùng ghi thanh toán trước (XF-11 và XF-07, F-08-03). | BR-M06-089, GATE-04, DC-15, DC-16, INV-17 |
| R-06-08-9 | Hộp liệt kê mỗi bill của Folio phòng-đơn (và bill sổ quỹ chung chứa cọc cấp đơn) có số dư khác 0: trang, Folio, số dư. Ô Phí huỷ gợi ý bằng giá trị tuyệt đối của số dư âm của bill, sửa được; bill đích không âm thì gợi ý 0. Hệ thống KHÔNG tự tách giữ cọc và hoàn cọc, KHÔNG có chế độ Kết hợp, KHÔNG tự tính phí huỷ theo chính sách; cọc (Deposit, âm) cùng bill trừ vào phí, phần dư hoàn bằng Refund, phần thiếu khách thanh toán bằng XF-07. Ví dụ: cọc 3,000,000 ở trang 2, phí huỷ 1,155,000 ghi vào trang 2 thì trang 2 còn −1,845,000; hoàn tiền 1,845,000 thì trang 2 bằng 0 và Huỷ qua; phí huỷ 4,000,000 thì trang 2 còn +1,000,000 và phải có thanh toán 1,000,000 mới Huỷ được. | BR-M06-090, GAP-13, GAP-37, DC-17, OQ-M06-027 (đã đóng) |
| R-06-08-10 | Nút Ghi phí huỷ (`M06-F08-CHARGE_CANCEL_FEE`) gọi CMD-02 của MOD-08 ở chế độ `Mode` `Normal` với dịch vụ gán `CANCEL_FEE` của khách sạn (`HotelServiceBinding`, đọc qua VW-07, CF-01), số lượng 1, giá bằng `FeeAmount`, Folio và trang đích mặc định theo R-06-08-14 (người dùng đổi được trong giới hạn CF-08), `UseReservationRoomId` là phòng-đơn bị huỷ, ghi chú "Phí huỷ phòng [BookingReference]", `RequestId` riêng và `ExpectedDate` bắt buộc (thiếu hoặc không hợp lệ thì CMD-02 từ chối `ERR-INPUT`, không ghi gì và không lưu theo `RequestId`; lệch ngày hệ thống thì `ERR-DAY`). Phí huỷ là dịch vụ Revenue thường, commit RIÊNG bằng TX-05 và phát EV-05; KHÔNG nằm trong TX-06. Chế độ `Adjustment` KHÔNG dùng ở MOD-06. | BR-M06-091, CMD-02, TX-05, CF-01 |
| R-06-08-11 | Dịch vụ gán `CANCEL_FEE` chỉ chọn được ở hộp này và ở XF-22 (F-08-08), không chọn được ở màn ghi dịch vụ thường; dịch vụ có `IsNET` true nên `FeeAmount` bằng `Total` của giao dịch, thuế và phí tách ngược theo DC-04. Bill đích nằm trong hoá đơn còn hiệu lực thì GATE-09 chặn (MOD-08); phí huỷ ghi TRƯỚC khi huỷ nên phòng-đơn còn nhóm Giữ chỗ và GATE-09 chế độ `Normal` cho qua. Ghi phí huỷ cho phòng-đơn đã thuộc nhóm Cuối chỉ qua XF-22 của MOD-08. | BR-M06-091, BR-M06-095, GAP-17, OQ-M06-013 (đã đóng) |
| R-06-08-12 | Chưa gán `CANCEL_FEE` thì ô Phí huỷ khoá, hiện "Khách sạn chưa cấu hình dịch vụ Phí huỷ phòng" và chỉ huỷ được khi mọi bill bằng 0. Nút Ghi phí huỷ hiện khi khách sạn đã gán `CANCEL_FEE`, kể cả khi mọi bill bằng 0 và đơn chưa có cọc (sau khi huỷ chỉ còn XF-22). | BR-M06-091, BR-M06-214 |
| R-06-08-13 | `FeeAmount` là số nguyên đồng từ 1 đến 9,999,999,999,999; nút Ghi phí huỷ khoá khi ô trống, bằng 0, có phần thập phân hoặc ngoài khoảng và hiện "Phí huỷ phải là số nguyên đồng từ 1 đến 9,999,999,999,999"; máy chủ kiểm lại và trả cùng thông điệp khi gọi thẳng. MOD-06 KHÔNG ghi giao dịch phí huỷ giá 0 vì giao dịch đó vẫn là `CANCEL_FEE` hiệu lực và chặn hoàn tác của F-06-15. | BR-M06-214, BR-M06-153 |
| R-06-08-14 | Bill đích mặc định (DC-17): đọc VW-22 cho Folio của phòng-đơn bị huỷ và sổ quỹ chung của đơn; bill của cọc là bill có cờ `HasDeposit` của VW-22 (có ít nhất một giao dịch Deposit hiệu lực, chưa huỷ, không ở trang 100); nhiều bill có cờ thì chọn bill có số dư nhỏ nhất (âm nhiều nhất), bằng nhau thì bill của Folio phòng-đơn đứng trước sổ quỹ chung rồi đến trang nhỏ hơn; không bill nào có cờ thì trang 1 của Folio phòng-đơn bị huỷ. Cọc đã hoàn hết (số dư về 0) vẫn là bill của cọc nên phí mặc định ghi vào bill đó và ô gợi ý 0. Người dùng đổi Folio và trang trong giới hạn CF-08; trang 100 không chọn được. | BR-M06-214, DC-17, VW-22, CF-08 |
| R-06-08-15 | Sau khi Ghi phí huỷ thành công hộp hiện dòng "Phí huỷ [số tiền] đã ghi (giao dịch [mã]), phòng [mã phòng] chưa huỷ"; người dùng bấm Đóng hoặc Huỷ bỏ trước khi huỷ phòng thì hiện hộp xác nhận "Phí huỷ [số tiền] đã ghi nhưng phòng [mã phòng] chưa huỷ. Đóng hộp thoại và để phòng-đơn còn Booked?": chọn Đóng thì thoát và giao dịch phí huỷ giữ nguyên (muốn bỏ phí thì huỷ giao dịch đó bằng XF-08 của MOD-08 trong ngày hệ thống), chọn Ở lại thì giữ hộp; huỷ phòng báo lỗi sau khi đã ghi phí thì hộp giữ dòng nhắc. Lô huỷ không dùng hộp xác nhận đóng này. | BR-M06-191, XF-08 |
| R-06-08-16 | Huỷ và NoShow là MỘT giao dịch TX-06 theo LF-M06-02, KHÔNG ghi tiền (phí huỷ đã commit riêng): khoá chia sẻ `TimeSystem`, khoá `Room` độc quyền (nếu đã có `RoomId`; phòng-đơn chưa xếp phòng thì không có khoá này), khoá `Reservation` độc quyền, khoá `ReservationRoom`. Thứ tự: (1) đọc lại tập phòng-đơn của đơn, so `ExpectedStatus` (lệch `ERR-STATE`) và `ExpectedDate` (lệch `ERR-DAY`); (2) chạy lại GATE-04 để mọi bill bằng 0 tại lúc commit, bill vừa có số dư xen vào thì chặn; (3) đặt Cancel hoặc NoShow, đồng bộ `ReservationRoomPrice.Status` (2 hoặc 0), ghi `StatusDateSystem` và `PrevStatusDateSystem`, giải phóng lịch; (4) tính lại `Reservation.Status`. Lỗi một bước thì không đổi gì (phí huỷ đã commit riêng thì giữ). | BR-M06-092, BR-M06-008, TX-06, GATE-04 |
| R-06-08-17 | Hai phiên huỷ cùng một phòng-đơn, hoặc huỷ hai phòng-đơn Booked cuối của một đơn, cho đúng MỘT kết quả hợp lệ; mọi lệnh đổi trạng thái ghi `StatusChangedAt` bằng giờ máy chủ UTC+7 cùng `StatusDateSystem` và ghi `UpdatedUser`, `UpdatedDate` của phòng-đơn trong cùng giao dịch. | BR-M06-092, BR-M06-012, BR-M06-162 |
| R-06-08-18 | Lệnh Ghi phí huỷ và lệnh Xác nhận huỷ hoặc NoShow là hai ý định thao tác nên mỗi hộp có `RequestId` riêng; giao diện sinh khi mở hộp, giữ khi bấm lại, gửi lại hoặc tải lại, sinh mới sau Thành công hoặc `ERR-STATE`; máy chủ chỉ lưu kết quả Thành công và `ERR-STATE` theo (`HotelId`, `RequestId`) ở `CommandRequest`, `ERR-BUSY`, `ERR-DAY` và mọi từ chối khác KHÔNG lưu; tra `RequestId` TRƯỚC khi so `ExpectedStatus`, `ExpectedDate` hay lấy khoá; gửi lại sau khi lần đầu đã commit trả kết quả cũ (`ERR-DUP`). | BR-M06-007, BR-M06-092, DC-08 |
| R-06-08-19 | Trong cùng TX-06 ghi vào hàng đợi sự kiện một EV-09 cho mỗi phòng-đơn (giao dịch lỗi thì không có sự kiện): mã đơn, mã phòng-đơn, lý do (`Reason`), loại (Cancel hoặc NoShow), mã lần thao tác (`RequestId`) và `BatchId` (trống nếu đơn lẻ); phát qua outbox của lõi [chờ A-55]. MOD-14 gửi thông báo huỷ nếu cấu hình (trong lô gộp một thông báo cho mỗi đơn khi nhận EV-26); MOD-05 làm mới sơ đồ phòng bằng đọc VW-02, VW-03 (MOD-05 không nhận EV-09). | BR-M06-093, EV-09, DC-18, A-55 |
| R-06-08-20 | Sau huỷ hoặc NoShow trạng thái đơn tính theo hàm BR-M06-004: huỷ một phòng-đơn khi phòng khác đã Check-in thì đơn vẫn `Checkin`; huỷ mọi phòng-đơn Booked của đơn chưa có phòng nào khác thì đơn Cancel (thứ tự 5) hoặc NoShow (thứ tự 6). Đơn chỉ sang trạng thái cuối khi thoả DC-16. | BR-M06-094, BR-M06-004, INV-11 |
| R-06-08-21 | Huỷ và NoShow KHÔNG xoá bản ghi `Reservation`, `ReservationRoom`, `ReservationRoomPrice`; phòng-đơn nhóm Cuối chỉ quay lại Booked bằng F-06-15 trong cùng ngày hệ thống và khi không còn giao dịch `CANCEL_FEE` hiệu lực. | BR-M06-095, BR-M06-005, GAP-43 |
| R-06-08-22 | Ô Lý do: BẮT BUỘC khi huỷ hoặc NoShow từ 2 phòng-đơn trở lên, hoặc cho phòng-đơn có `CheckInUndoCount` lớn hơn 0 (đã từng hoàn tác Check-in, F-06-10), là hành động nhạy cảm (nhật ký trước và sau); các trường hợp còn lại lý do không bắt buộc. Tối đa 500 ký tự, máy chủ cắt khoảng trắng đầu cuối và coi chuỗi trống sau khi cắt là trống; bắt buộc mà trống thì "Lý do không được để trống" kể cả gọi thẳng và nút Xác nhận khoá; lý do ghi ở nhật ký thao tác và EV-09, không có cột riêng. MOD-06 dùng hai mã `M06-F08-CANCEL` và `M06-F08-NOSHOW` kèm quy tắc lý do bắt buộc. | BR-M06-125, BR-M06-215, BR-M06-010, OQ-M06-028 |
| R-06-08-23 | Lô huỷ hoặc NoShow (F-06-11): bảng xem trước có ô Phí huỷ theo từng dòng (số nguyên đồng từ 0 đến 9,999,999,999,999, mặc định 0; 0 nghĩa là không ghi phí cho dòng đó) và nút áp một số cho mọi dòng; ô và nút khoá kèm "Chưa gán dịch vụ phí huỷ, chỉ huỷ được khi mọi bill bằng 0" khi chưa gán `CANCEL_FEE`. | BR-M06-126, CF-01 |
| R-06-08-24 | Lô: dòng có phí huỷ lớn hơn 0 ghi phí bằng CMD-02 (TX-05) vào bill của cọc của phòng-đơn (cách chọn bill ở R-06-08-14), commit riêng TRƯỚC khi huỷ dòng đó (TX-06 của dòng); `RequestId` của lệnh ghi phí xác định từ (`BatchId`, mã phòng-đơn của dòng, hằng `FEE`) và lưu ở `CommandRequest` nên gửi lại cùng `RequestId` không ghi phí lần hai; lệnh mang `ExpectedDate` của lô (thiếu hoặc không hợp lệ thì `ERR-INPUT`, lệch ngày hệ thống thì `ERR-DAY` dừng lô). Dòng đã ghi phí rồi gặp `SO_DU_BILL`, `ERR-STATE`, `ERR-DAY` hoặc máy chủ ngắt thì khi Thử lại hoặc gửi lại bỏ qua việc ghi phí và đi tiếp tới huỷ dòng, nên mỗi phòng-đơn của lô có đúng MỘT giao dịch phí huỷ do lô ghi. | BR-M06-126, DC-08, DC-13, INV-19 |
| R-06-08-25 | Lô: kết quả của dòng ghi số tiền và mã giao dịch phí đã ghi (cột "Phí huỷ đã ghi" của bảng kết quả); dòng đã ghi phí thì ô Phí huỷ của dòng chỉ đọc và hiện số đã ghi; muốn đổi số phí đã ghi thì huỷ giao dịch phí bằng XF-08 ở màn Folio rồi dùng nút Ghi phí huỷ của hộp đơn lẻ, vì Thử lại dùng lại `RequestId` đã lưu và không ghi phí mới. Hai giá trị này (số tiền và mã giao dịch phí của dòng lô) CHƯA có cột ở `BatchOperationItem` (chỉ có `BatchId`, `ItemNo`, `TargetId`, `Result`, `ResultCode`), và `BatchOperation` chưa có `ReservationId` của đơn chứa lô: các cột cần thêm (`FeeAmount`, `FeeTransactionId`, `ReservationId`) đã được liệt kê ở mục Tác động bảng của F-06-11 và thêm bằng script migration khi sinh mã (CR-01, Q-63). | BR-M06-126, BR-M06-132, OQ-M06-072, Q-63; trỏ F-06-11 thay cho câu "khi viết F-06-11" [AI đề xuất, Q-73] |
| R-06-08-26 | Lô: dòng còn bill số dư khác 0 sau bước ghi phí là dòng Lỗi mã `SO_DU_BILL` (KHÔNG phải Bỏ qua), Thử lại được sau khi bill về 0; các dòng khác vẫn chạy. Huỷ toàn đơn có cọc cấp đơn ở sổ quỹ chung: phòng-đơn cuối còn lại chỉ huỷ được khi đơn thoả DC-16 sau thao tác. | BR-M06-126, BR-M06-089, BR-M06-133 |
| R-06-08-27 | Lô huỷ hoặc NoShow nhận kết quả từng dòng là Đã xử lý, Bỏ qua kèm lý do hoặc Lỗi kèm mã (`ERR-STATE`, `ERR-BUSY`, `SO_DU_BILL`, `CHI_NGUOI_TAO_HUY`, `CHUA_DEN_NGAY`…); lô lệch `ExpectedDate` thì Dừng do `ERR-DAY`; Đóng ngày chạy được giữa hai dòng của lô và không kiểm trạng thái lô. | BR-M06-132, BR-M06-130, BR-M06-089, DC-13 |
| R-06-08-28 | Đơn tạm giữ (`IsHold` true): huỷ KHÔNG có phí huỷ: ô Phí huỷ và nút Ghi phí huỷ khoá kèm "Đơn tạm giữ huỷ không tính phí huỷ", lệnh Ghi phí huỷ gọi thẳng bị từ chối (khác R-06-08-10 và R-06-08-12). | BR-M06-233, BR-M06-214, D93 |
| R-06-08-29 | Đơn tạm giữ: chỉ người tạo đơn (`Reservation.CreatedUser` trùng người đang đăng nhập) hoặc người có mã `M06-F08-CANCEL_HOLD_ANY` (quản trị viên; hành động nhạy cảm, lý do bắt buộc, nhật ký trước và sau, `default: deny`, CR-13) được huỷ; người khác bị chặn "Chỉ người tạo đơn hoặc quản trị viên được huỷ đơn tạm giữ" kể cả gọi thẳng và trong lô (dòng Lỗi mã `CHI_NGUOI_TAO_HUY`); người tạo huỷ đơn của chính mình là hành động thường, không cần mã. NoShow không áp riêng cho đơn tạm giữ: R-06-08-6 và NA-03 vẫn áp khi quá ngày nhận. | BR-M06-233, CR-13, OQ-M06-081 |
| R-06-08-30 | Lệnh CMD-08 `Cancel` (kênh bán MOD-16, giai đoạn 2, hoãn) huỷ các phòng-đơn còn Booked của đơn tìm bằng `OnlineCode`: không tìm thấy đơn `DON_KHONG_TON_TAI`; đơn có phòng-đơn Checkin hoặc Checkout `DON_DA_CHECKIN`; không còn Booked nào thì `OK` không ghi gì và không phát sự kiện; ngược lại huỷ từng phòng-đơn Booked bằng một TX-06 riêng theo `ReservationRoom.Id` tăng dần và theo LF-M06-02, KHÔNG ghi phí huỷ, lý do cố định `HUY_TU_KENH` ghi vào nhật ký, không đòi mã `M06-F08-CANCEL` của người dùng; phòng-đơn có bill khác 0 bị GATE-04 chặn thì dòng đó `CHUA_AP` mã `SO_DU_BILL` còn các dòng khác vẫn huỷ, kết quả chung `MOT_PHAN` hoặc `SO_DU_BILL` khi không dòng nào huỷ được. | BR-M06-169, CMD-08, XF-35, GAP-49 |
| R-06-08-31 | Ghi phí huỷ cần mã `M06-F08-CHARGE_CANCEL_FEE` (Quản lý hoặc người được cấp; lý do không bắt buộc, nhật ký có); hộp xác nhận huỷ và NoShow thường chỉ cần quyền K08 hoặc K09. | 00_index, BR-M06-010, CR-13 [AI đề xuất cách gán mã] |
| R-06-08-32 | Nhật ký: mỗi lần thành công lõi ghi nhật ký thao tác (hành động `Cancel` hoặc `NoShow`, người thực hiện, `HotelId`, lý do) và nhật ký đổi giá trị vào `adm.Log`, MỘT dòng mỗi trường đổi (`ReservationRoom.Status`: cũ → mới, `StatusDateSystem`, `PrevStatusDateSystem`, `StatusChangedAt`, `Reservation.Status` khi đổi), `ObjectType` / `ObjectId` là chức năng / bản ghi, `DepartmentId` là khách sạn; ghi cùng TX-06, lõi từ chối ghi thì rollback; không có bảng `AuditLog`. | BR-M06-010, A-67, Q-58; thêm `PrevStatusDateSystem` cho khớp R-06-08-16 và Tác động bảng [AI đề xuất, Q-73] |
| R-06-08-33 | `ERR-BUSY` khi Đóng ngày, Mở lại ngày hoặc Sửa ngày giữ khoá `TimeSystem` hoặc `Room` quá CF-31 cộng 5 giây (CF-31 trống tính 60): "Hệ thống đang đóng ngày, thử lại sau ít phút.", không ghi gì, không lưu theo `RequestId`; dòng của lô nhận Lỗi `ERR-BUSY` Thử lại được và không dừng lô. | BR-M06-008, BR-M06-009, BR-M06-132 |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý (mã `ERR-*` và mã vướng theo hợp đồng và SRS; tên có [AI đề xuất] do AI đặt). Thông điệp theo SRS.

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| Phòng-đơn được chọn không còn Booked | ERR-STATE | "Trạng thái đã thay đổi so với lúc bạn mở. Tải lại rồi làm lại."; lưu theo `RequestId`; giao diện sinh `RequestId` mới |
| NoShow khi ngày hệ thống nhỏ hơn ngày nhận | CHUA_DEN_NGAY | "Chưa đến ngày nhận phòng" kèm danh sách phòng-đơn chưa tới; chọn một phòng-đơn thì chặn cả lệnh; trong lô chỉ dòng đó Chặn |
| Còn bill của Folio phòng-đơn (hoặc của đơn khi là phòng cuối) khác 0 | SO_DU_BILL | Chặn, nêu từng bill (trang, Folio, số dư); không đổi gì; trong lô là dòng Lỗi Thử lại được |
| `FeeAmount` trống, bằng 0, có phần thập phân hoặc ngoài khoảng | FEE_AMOUNT_INVALID [AI đề xuất tên mã] | "Phí huỷ phải là số nguyên đồng từ 1 đến 9,999,999,999,999"; không ghi phí |
| Chưa gán `CANCEL_FEE` mà gọi Ghi phí huỷ | FEE_BINDING_MISSING [AI đề xuất tên mã] | "Khách sạn chưa cấu hình dịch vụ Phí huỷ phòng"; từ chối, không ghi |
| Ghi phí huỷ cho đơn tạm giữ | HOLD_NO_FEE [AI đề xuất tên mã] | "Đơn tạm giữ huỷ không tính phí huỷ"; từ chối, không ghi |
| Lệnh CMD-02 thiếu hoặc sai `ExpectedDate` | ERR-INPUT | Từ chối, không ghi, không lưu theo `RequestId` |
| Ngày hệ thống đã đổi giữa lúc mở hộp và lúc ghi (phí huỷ hoặc huỷ) | ERR-DAY | "Ngày hệ thống đã đổi từ [ngày cũ] sang [ngày mới]. Tải lại màn hình rồi làm lại."; không lưu theo `RequestId`; lô Dừng do `ERR-DAY` |
| Bill đích của phí huỷ nằm trong hoá đơn còn hiệu lực | GATE-09 (MOD-08) | MOD-08 chặn, hiện thông điệp của MOD-08; không ghi phí |
| Huỷ đơn tạm giữ do người khác tạo mà không có mã `M06-F08-CANCEL_HOLD_ANY` | CHI_NGUOI_TAO_HUY | "Chỉ người tạo đơn hoặc quản trị viên được huỷ đơn tạm giữ"; không đổi gì; trong lô là dòng Lỗi |
| Lý do bắt buộc (từ 2 phòng-đơn trở lên, hoặc `CheckInUndoCount` lớn hơn 0, hoặc huỷ đơn tạm giữ bằng `M06-F08-CANCEL_HOLD_ANY`) mà trống | REASON_REQUIRED [AI đề xuất tên mã] | "Lý do không được để trống"; nút Xác nhận khoá; máy chủ từ chối |
| Kiểm tra đăng ký vào GATE-04 không trả được kết quả (lỗi, quá CF-12 giây) | KIEM_TRA_LOI / QUA_THOI_GIAN | Tính là vướng mức Chặn "Không kiểm tra được điều kiện của [module]"; không đổi gì |
| Phòng-đơn khác khách sạn hoặc `HotelId` lệch | HOTEL_MISMATCH [AI đề xuất tên mã] | Từ chối ở máy chủ, không ghi |
| Phòng-đơn vừa bị đổi trạng thái giữa hai lần đọc (huỷ hai phòng-đơn Booked cuối cùng một lúc) | ERR-STATE | Đúng một lệnh thành công, lệnh còn lại nhận `ERR-STATE` |
| Gửi lại cùng `RequestId` đã Thành công | ERR-DUP | Trả kết quả cũ, không ghi lần hai (kể cả không ghi phí huỷ lần hai) |
| Đóng ngày, Mở lại ngày hoặc Sửa ngày giữ khoá quá CF-31 cộng 5 giây | ERR-BUSY | "Hệ thống đang đóng ngày, thử lại sau ít phút."; giữ hộp; không lưu theo `RequestId` |
| Khách sạn chưa có dòng `TimeSystem` | NO_SYSTEM_DATE [AI đề xuất tên mã; đã đổi từ NO_TIME_SYSTEM theo C1, Q-73] | "Khách sạn chưa có ngày hệ thống"; khoá Huỷ và NoShow |
| Xoá `Reservation`, `ReservationRoom` hoặc `ReservationRoomPrice` | NOT_SUPPORTED | Không có thao tác xoá; "xoá" là chuyển sang Cancel hoặc NoShow |
| Phòng-đơn hoặc đơn không còn | NOT_FOUND | "Dữ liệu không tồn tại" |

## Phạm vi dữ liệu & quyền
- Lễ tân thấy và huỷ phòng-đơn của khách sạn đang mở; không thấy đơn, bill hay phí của khách sạn khác (A-10). Đơn tạm giữ do người khác tạo chỉ được huỷ bởi người có mã `M06-F08-CANCEL_HOLD_ANY` (R-06-08-29).
- Quyền theo `Controller/Action` ở SSO (A-09), tên ở tệp luồng §3: K08 `Reservation/Cancel`, K09 `Reservation/NoShow`. Mã truy vết SRS (không dùng làm tên quyền): M06-F08-CANCEL, M06-F08-NOSHOW, M06-F08-CHARGE_CANCEL_FEE, M06-F08-CANCEL_HOLD_ANY. Tên quyền riêng cho Ghi phí huỷ và Huỷ đơn tạm giữ của người khác, nếu tách, là `Reservation/ChargeCancelFee` và `Reservation/CancelHoldAny` [AI đề xuất, chốt ở GĐ 6]; hai mã này khai `default: deny` (CR-13).
- Giai đoạn 1 luồng phẳng: vai trò quản trị có mọi quyền (D12); SRS gán "Lễ tân; Quản lý", tệp luồng chốt Lễ tân (A-16); tách quyền riêng về sau.
- Lệnh CMD-08 `Cancel` do hệ thống gọi, không đòi quyền của người dùng (R-06-08-30).

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `ReservationRoom` | SELECT | `Id`, `ReservationId`, `HotelId`, `RoomId`, `Status`, `CheckInTime`, `CheckInUndoCount`, `StatusDateSystem` (khoá `ReservationRoom`; so `ExpectedStatus`; ngày nhận cho NoShow) |
| `ReservationRoom` | UPDATE | `Status` (1 → 2 Cancel hoặc 0 NoShow), `StatusDateSystem`, `PrevStatusDateSystem`, `StatusChangedAt`, `UpdatedDate`, `UpdatedUser`; không DELETE |
| `ReservationRoomPrice` | UPDATE | `Status` (đồng bộ 2 hoặc 0 theo phòng-đơn); không đổi `Price`, `IsEffective`, `RoomId`, không xoá dòng |
| `Reservation` | SELECT / UPDATE | SELECT `Id`, `HotelId`, `BookingReference`, `OrdererFullName`, `Status`, `IsHold`, `CreatedUser` (khoá `Reservation` độc quyền; đọc lại tập phòng-đơn; kiểm đơn tạm giữ); UPDATE `Status` (tính lại theo BR-M06-004), `UpdatedDate`, `UpdatedUser`; không DELETE |
| `Room` | SELECT | `Id`, `HotelId`, `Code` (khoá `Room` độc quyền nếu đã có `RoomId`; KHÔNG ghi `HousekeepingStatus`) |
| `RoomType` | SELECT | `Id`, `HotelId`, `Name` (loại phòng của phòng-đơn trong hộp xác nhận) |
| `Transaction` | SELECT | chỉ qua VW-06 và VW-22 của MOD-08: số dư từng bill (`Page`, `FolioReservationRoomId`, `Total`), cờ `HasDeposit`, giao dịch `CANCEL_FEE` hiệu lực; MOD-06 KHÔNG ghi; dòng phí huỷ do MOD-08 INSERT khi MOD-06 gọi CMD-02 (TX-05 riêng, phát EV-05) |
| `HotelServiceBinding` | SELECT | `HotelId`, `BindingCode` (`CANCEL_FEE`), `ServiceId` qua VW-07 (CF-01) |
| `FolioSetting` | SELECT | `MaxPage` (CF-08) — giới hạn trang bill đích, không chọn trang 100 |
| `Hotel` | SELECT | `GateCheckTimeoutSeconds` (CF-12), `GateRunTimeoutSeconds` (CF-31) |
| `TimeSystem` | SELECT | `Date` qua VW-01 (khoá chia sẻ hàng của khách sạn trong TX-06, giữ tới commit) |
| `CommandRequest` | SELECT / INSERT | `HotelId`, `RequestId`, `ResultCode` (`OK` hoặc `ERR-STATE`), `ReasonCode`, `ResultJson`, `CreatedDate` — tra trước mọi so sánh, lưu kết quả Thành công và `ERR-STATE`; kể cả `RequestId` xác định của lệnh ghi phí huỷ trong lô |
| `BatchOperation` | SELECT / INSERT / UPDATE | chỉ khi chạy lô (từ 2 phòng-đơn, F-06-11 điều phối): `BatchId`, `HotelId`, `OperationType` (huỷ hoặc NoShow), `Status`, `RequestId`, `ExpectedDate`, `AcknowledgedWarnings`; chức năng này cung cấp quy tắc phí huỷ theo dòng; cột `ReservationId` của đơn chứa lô chưa có (Q-63) |
| `BatchOperationItem` | SELECT / INSERT / UPDATE | chỉ khi chạy lô: `BatchId`, `ItemNo`, `TargetId` (mã phòng-đơn), `Result`, `ResultCode` (`SO_DU_BILL`, `CHUA_DEN_NGAY`, `CHI_NGUOI_TAO_HUY`, `ERR-*`); số tiền và mã giao dịch phí huỷ đã ghi của dòng CHƯA có cột (Q-63) |
| `adm.Log` (lõi) | INSERT | nhật ký thao tác và nhật ký đổi giá trị từng trường (A-67), cùng TX-06; lỗi ghi thì TX-06 rollback |

Bảng của module khác đã có ở `sql-table/` nhưng không khai ở `tables:` vì chức năng này không đọc hay ghi trực tiếp: thông báo huỷ (MOD-14, A-74; nhận EV-09 và EV-26); hoá đơn điện tử (MOD-09, A-74; kiểm GATE-09 của MOD-08 đọc hoá đơn còn hiệu lực); ca làm việc (MOD-10, A-72; phí huỷ tiền mặt không ghi vào ca ở giai đoạn này vì dịch vụ `CANCEL_FEE` là Revenue). Sự kiện EV-09 phát qua outbox của lõi [chờ A-55]; chưa có bảng `EventOutbox` ở PMS.

## Giao diện
[dev duyệt 2026-11-21] (Q-64, theo mặc định: chấp nhận các điểm đề xuất và điểm chung ở decisions.md; A-81) Căn cứ: loại màn, cỡ hộp, nút và thông báo lấy từ khung FE (`confirm` trong `fe-ui-catalog.yaml`; `ux/kinds/confirm.md`: hộp tự dựng khi có nhiều ô nhập và nhiều nút theo `fe-patterns` §B18, thứ tự thân "hậu quả → đối tượng → ô nhập → footer"); ô, nút, thông điệp lấy từ bảng Trường dữ liệu, Hành động và các thông điệp nguyên văn của SRS (`04_F08_huy-va-noshow`). **SRS chỉ mô tả bằng chữ, không có mockup**, nên bố cục chi tiết là thiết kế mới của AI (D10). Hộp thoại đơn, menu hành động của dòng phòng-đơn và nút HỦY ĐƠN thuộc F-06-01 và F-06-04; hộp lô (từ 2 phòng-đơn) thuộc F-06-11; màn ghi thanh toán và hoàn tiền thuộc MOD-08 (F-08-03): chức năng này thêm hai mục menu, MỘT hộp xác nhận tự dựng và MỘT hộp nhắc.

**Màn và luồng.** M1 Mục "Hủy phòng" và "Khách không đến" ở menu hành động của dòng phòng-đơn Booked, và hai mục cùng tên ở nút HỦY ĐƠN (áp cho mọi phòng-đơn Booked của đơn; từ 2 phòng-đơn trở lên mở hộp lô F-06-11) → M2 Hộp xác nhận huỷ hoặc NoShow (hộp tự dựng trên `BaseDialogModuleComponent`, `dialog-lg`) → từ M2 bấm Mở màn hình thanh toán và hoàn tiền thì mở màn của MOD-08 chồng lên (không đóng M2) → Xác nhận thành công thì đóng, toast, nạp lại hộp thoại đơn. Đóng M2 khi đã ghi phí mà chưa huỷ → M3 Hộp nhắc (`confirm`, `dialog-md`). Không có màn xem riêng: M2 đã hiện đủ thông tin (D11).

**M2 — Hộp xác nhận (`dialog-lg`).** Tiêu đề "Hủy phòng [mã phòng]?" hoặc "Đánh dấu khách không đến phòng [mã phòng]?" (đơn lẻ), "… [N] phòng-đơn của đơn [BookingReference]?" (cả đơn). Thân theo thứ tự `confirm.md`: (1) hậu quả bằng `g-note`: "Phòng-đơn chuyển sang [Hủy phòng hoặc Khách không đến], không còn giữ lịch phòng; chỉ hoàn tác được trong cùng ngày hệ thống khi không còn phí huỷ"; (2) đối tượng bằng `ct-info` (bảng): Đơn · Người đặt (`OrdererFullName`) · Phòng-đơn (mã phòng, loại, ngày nhận, ngày trả) · Ngày hệ thống; (3) khối **Bill còn số dư** (`readonly-table`, chỉ bill khác 0): Trang · Folio · Số dư, nút `Làm mới`, nút `Mở màn hình thanh toán và hoàn tiền` (hiện khi có vướng số dư); (4) khối **Phí huỷ** (ẩn khi chưa gán `CANCEL_FEE`: hiện "Khách sạn chưa cấu hình dịch vụ Phí huỷ phòng"; khoá kèm "Đơn tạm giữ huỷ không tính phí huỷ" khi đơn tạm giữ): ô Phí huỷ (số nguyên đồng, gợi ý |số dư âm|), ô chọn Folio và Trang đích (mặc định theo DC-17), nút `Ghi phí huỷ` (khoá khi số không hợp lệ hoặc đang xử lý); sau khi ghi hiện dòng "Phí huỷ [số tiền] đã ghi (giao dịch [mã]), phòng [mã phòng] chưa huỷ"; (5) ô **Lý do** (nhiều dòng, ≤ 500, đếm ký tự; dấu * khi bắt buộc theo R-06-08-22); (6) chân hộp: `Huỷ bỏ` và nút chính `Xác nhận` (khoá khi đang xử lý, khi lý do bắt buộc mà trống, hoặc khi còn bill ≠ 0 theo lần đọc gần nhất). Vướng của cổng (`SO_DU_BILL`, `ERR-STATE`, `ERR-DAY`, `ERR-BUSY`) hiện `g-note` tông lỗi ở đầu thân, giữ mọi giá trị đã nhập. NoShow chưa tới ngày nhận: `g-note` lỗi "Chưa đến ngày nhận phòng".

**M3 — Hộp nhắc (`confirm`, `dialog-md`).** Tiêu đề "Phí huỷ đã ghi, phòng chưa huỷ"; nội dung "Phí huỷ [số tiền] đã ghi nhưng phòng [mã phòng] chưa huỷ. Đóng hộp thoại và để phòng-đơn còn Booked?"; nút `Đóng` và `Ở lại` (chính, focus mặc định).

**Hình phác (M2).**
```
 M2 (lg) Hủy phòng 201?                                                  [x]
  (!) Phòng-đơn chuyển sang Hủy phòng, không còn giữ lịch phòng.
  Đơn BK-2026-00017 | Người đặt Nguyễn Văn A | Phòng 201 Standard 14/11–16/11 | Ngày HT 14/11
  -- Bill còn số dư ---------------------------------------------[Làm mới]
   Trang  Folio        Số dư
   2      Phòng 201    -3.000.000     [Mở màn hình thanh toán và hoàn tiền]
  -- Phí huỷ ---------------------------------------------------------
   Phí huỷ [ 1.155.000 ]  Ghi vào [Phòng 201 v] trang [2 v]  [Ghi phí huỷ]
   Phí huỷ 1.155.000 đã ghi (giao dịch GD-889), phòng 201 chưa huỷ
  Lý do   [ Khách báo hoãn chuyến                                ]  22/500
                                                  [Huỷ bỏ] [Xác nhận]
```

**Điểm cần dev quyết**
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-06-08-1 | M2 là hộp tự dựng `dialog-lg` gộp bill, phí huỷ và lý do (đúng SRS: một hộp có bảng bill, ô Phí huỷ, nút Ghi phí huỷ, ô Lý do) | `confirmWithNote` cho phần huỷ và hộp phí huỷ riêng: tách nghiệp vụ nhưng thêm một bước và một hộp; hộp lõi chỉ có nút phụ "Hủy" viết cứng |
| UI-06-08-2 | Nút `Ghi phí huỷ` ghi ngay (commit riêng, toast), không hỏi xác nhận riêng; sai thì huỷ giao dịch bằng XF-08 trong ngày hệ thống | Hỏi xác nhận trước khi ghi phí (`confirm` nhỏ): an toàn hơn cho khoản tiền nhưng thành "hai lớp xác nhận chồng nhau" (`confirm.md`) |
| UI-06-08-3 | Nút chính màu theo hành động: `Xác nhận hủy phòng` tông `danger` (không nhận focus mặc định), `Xác nhận không đến` tông `warn`; nhãn chữ theo SRS ("Hủy phòng", "Khách không đến", "HỦY ĐƠN", "Huỷ bỏ") | Cả hai nút `primary`: đúng chữ "việc không phá huỷ" nhưng huỷ đơn khó đảo sau khi ngày đổi |
| UI-06-08-4 | Ô Lý do luôn hiện; dấu * và nút khoá chỉ khi bắt buộc (từ 2 phòng-đơn, hoặc `CheckInUndoCount` lớn hơn 0, hoặc `M06-F08-CANCEL_HOLD_ANY`), đúng SRS | Luôn bắt buộc lý do: đơn giản hơn và nhật ký đầy đủ hơn nhưng lệch SRS "không bắt buộc ở các trường hợp còn lại" |
| UI-06-08-5 | `Mở màn hình thanh toán và hoàn tiền` mở màn của MOD-08 CHỒNG lên M2 (không đóng M2), quay lại bấm `Làm mới` để đọc lại bill | Đóng M2 rồi mở màn MOD-08: mất ô đã nhập, buộc mở lại hộp huỷ |
| UI-06-08-6 | Mục "Khách không đến" luôn hiện ở phòng-đơn Booked; chưa tới ngày nhận thì máy chủ chặn "Chưa đến ngày nhận phòng" (đúng SRS) | Khoá mục kèm tooltip khi ngày hệ thống nhỏ hơn ngày nhận: người dùng thấy lý do sớm hơn nhưng giao diện phải biết ngày hệ thống và ngày nhận ở menu |
| UI-06-08-7 | Khối Phí huỷ ẩn ô nhập khi chưa gán `CANCEL_FEE` (hiện câu "Khách sạn chưa cấu hình dịch vụ Phí huỷ phòng") và khi đơn tạm giữ (hiện "Đơn tạm giữ huỷ không tính phí huỷ") | Vẫn hiện ô nhưng `disabled` kèm lý do: giống SRS ("ô khoá kèm") nhưng chiếm chỗ |
| UI-06-08-8 | Không có Xuất / Nhập Excel và không có nút `Lịch sử` ở M2 (điểm chung C3) | Thêm `Lịch sử` ở đầu hộp: nhật ký của lõi đã có ở hộp thoại đơn |

> **dev 2026-12-03 (decisions #92 — thiết kế lại hộp vệ tinh nhóm A, `_contracts/modules/Reservation/ui-review-ve-tinh-A.md`):** Hộp Huỷ / NoShow `dialog-lg`: tiêu đề «Huỷ phòng ‹mã› — đơn ‹mã›» / «Khách không đến phòng ‹mã› — đơn ‹mã›»; UI-06-08-3 ĐỔI (dev chốt #4): nút đóng «Đóng» (không «Huỷ bỏ» cạnh «Huỷ phòng»); NoShow chưa tới ngày nhận ⇒ TRẠNG THÁI CHẶN (đối tượng + một note lỗi nêu ngày nhận + «Đóng», KHÔNG nút chính); khối tiền «Đã cọc ‹tổng› · số dư cần về 0» + pill «Huỷ được / Chưa huỷ được» + bảng bill pill «Cọc»; danh sách 3 bước Ghi phí huỷ › Thu / hoàn ở Folio › Huỷ (thay câu hướng dẫn); lỗi ô Phí huỷ / Trang / Lý do đỏ TRÊN ô (chỉ sau khi bấm); «Lý do bắt buộc» = dấu * + tooltip (bỏ ghi chú dưới ô); một chính tả «Huỷ». Khuôn chung nhóm A: thứ tự thân theo `confirm.md` của lõi (hậu quả → đối tượng → tiền → MỘT hộp cảnh báo gộp → ô nhập); MỘT nút chính tô đặc, bo pill, ghi đúng động từ + đối tượng; lỗi ô đỏ trên ô (nút chính chỉ khoá khi vướng không thuộc ô); không dòng lỗi xám ở đáy; ngày giờ `dd/MM/yyyy HH:mm` qua formatter lõi; không mã nội bộ phòng-đơn ở tiêu đề / bảng.

## Còn mở
- Giao diện: dev đã duyệt theo mặc định ngày 2026-11-21 (A-81).
- OQ-M06-028 (SRS) — mục 12 hợp đồng đòi mã hành động riêng cho Huỷ hoặc NoShow từ 2 phòng-đơn trở lên (hoặc phòng-đơn có `CheckInUndoCount` lớn hơn 0), phiếu không khai mã mới: đang dùng hai mã sẵn có `M06-F08-CANCEL` và `M06-F08-NOSHOW` kèm quy tắc lý do bắt buộc (R-06-08-22); nếu lõi cần quyền riêng thì thêm hai mã (CR-04).
- OQ-M06-072 (SRS) — dòng lô đã ghi phí huỷ rồi Thử lại không ghi lại phí (dùng lại `RequestId` xác định theo `BatchId`, mã phòng-đơn, `FEE`); muốn đổi số phí đã ghi phải huỷ giao dịch phí bằng XF-08 rồi dùng nút Ghi phí huỷ của hộp đơn lẻ. Đang chấp nhận (R-06-08-25); thêm nút "Ghi lại phí" cho dòng lô nếu dev muốn.
- OQ-M06-081 (SRS) — Xác nhận đặt phòng (F-06-04) ai có quyền sửa đơn cũng làm được nên giới hạn "chỉ người tạo hoặc quản trị viên huỷ đơn tạm giữ" (R-06-08-29) đi vòng được (xác nhận rồi huỷ như đơn thường). Đang không thêm giới hạn: nhật ký của lõi ghi người xác nhận nên truy được.
- A-81 — khoảng trống bảng nền tảng: `BatchOperationItem` thiếu cột số tiền phí huỷ đã ghi, mã giao dịch phí huỷ (và mã khách cho lô nhập khách), `BatchOperation` thiếu `ReservationId` của đơn chứa lô; chưa sửa `sql-table/`; các cột cần thêm đã được liệt kê ở mục Tác động bảng của F-06-11 và thêm bằng script migration theo CR-01 khi sinh mã (R-06-08-25). Chức năng này chỉ cần hai cột đó ở đường lô. Đã sửa theo soát chéo: trỏ F-06-11 thay cho câu "khi viết F-06-11" đã cũ; nhật ký đổi giá trị thêm `PrevStatusDateSystem` (A-67); mã lỗi chưa có ngày hệ thống là `NO_SYSTEM_DATE` (C1).
- Quyền của lệnh Ghi phí huỷ qua CMD-02: SRS chỉ nêu mã `M06-F08-CHARGE_CANCEL_FEE` của MOD-06; chưa nêu MOD-08 có kiểm thêm quyền ghi dịch vụ (`Folio/PostService`, K13) hay không. Đang cho rằng MOD-06 kiểm mã của mình và CMD-02 chạy dưới danh nghĩa người dùng đó [AI đề xuất]; GĐ 6 chốt.
- Hợp đồng XF-11 chỉ ghi phí huỷ cho phòng-đơn Booked; huỷ đơn có `ReservationRoomCustomer` đã gán khách không xoá khách khỏi phòng-đơn (dòng giữ nguyên, nhóm Cuối chỉ đọc theo F-06-09).
- **ĐỢT 3 (A-104): sau #31 Folio; không hiện thực ở đợt 1 của #28.**
