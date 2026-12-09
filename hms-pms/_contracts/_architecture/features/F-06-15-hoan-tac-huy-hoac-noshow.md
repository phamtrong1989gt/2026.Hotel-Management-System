---
id: F-06-15
name: Hoàn tác Huỷ hoặc NoShow
module: ReservationStay
module_no: 6
actor: LE_TAN — Lễ tân
trang_thai: chot
ma: chua-sinh
sources: [16_NEW_BusinessFlow §2.1 §2.15 §3 K12, doc/modules/MOD-06_dat-phong-luu-tru/04_F15_hoan-tac-huy-hoac-noshow.md, doc/modules/MOD-06_dat-phong-luu-tru/01_quy-tac-chung.md, doc/modules/MOD-06_dat-phong-luu-tru/05_du-lieu.md, doc/modules/MOD-06_dat-phong-luu-tru/07_nghiem-thu_F15.md, A-09, A-10, A-18, A-19, A-55, A-59, A-67, A-70, Q-62, DC-08, GATE-12, GATE-07, XF-28, TX-06, EV-28, INV-06, INV-11, INV-15, INV-27, SM-01, OQ-M06-079]
tables:
  - sql-table/ReservationRoom.sql | doc-ghi
  - sql-table/Reservation.sql | doc-ghi
  - sql-table/ReservationRoomPrice.sql | doc-ghi
  - sql-table/Room.sql | chi-doc
  - sql-table/RoomType.sql | chi-doc
  - sql-table/RoomBlock.sql | chi-doc
  - sql-table/Zone.sql | chi-doc
  - sql-table/Transaction.sql | chi-doc
  - sql-table/Hotel.sql | chi-doc
  - sql-table/TimeSystem.sql | chi-doc
  - sql-table/CommandRequest.sql | doc-ghi
enums: [EReservationRoomStatus, EBindingCode, EProcessLogAction]
open: []
---

# F-06-15 — Hoàn tác Huỷ hoặc NoShow

## Mục tiêu
Cho lễ tân đưa một phòng-đơn vừa bị Huỷ hoặc đánh dấu NoShow nhầm trở về Booked trong CÙNG ngày hệ thống, kèm lý do bắt buộc và nhật ký trước và sau. Chức năng thực hiện luồng XF-28 trong ranh giới giao dịch TX-06 (biến thể hoàn tác) và cổng GATE-12 (`Operation` hoàn tác Huỷ hoặc NoShow); làm từng phòng-đơn, KHÔNG chạy theo lô.

Chức năng là chức năng của một key ở luồng 1 (tệp luồng `16_NEW_BusinessFlow.md` mục 2.1 và §3), tác nhân Lễ tân (`LE_TAN`):

| Key | Tên | Hành động nhật ký | Trạng thái (từ → sang) | Quyền ở tệp luồng |
|---|---|---|---|---|
| **K12** | Hoàn tác Huỷ hoặc NoShow | `UndoCancel` | `RR.Cancel`, `RR.NoShow` → `RR.Booked` | `Reservation/UndoCancel` |

Hoàn tác là hành động nhạy cảm do Lễ tân làm (A-19, SRS cho cả Quản lý; lý do bắt buộc, nhật ký trước và sau; tách quyền riêng về sau theo CR-13). K12 chỉ làm được trong cùng ngày hệ thống (GATE-12). Sau khi ngày hệ thống đã đổi thì khách đến muộn dùng đơn mới. Phí huỷ (`CANCEL_FEE`) do nút Ghi phí huỷ của F-06-08 hoặc lô F-06-11 ghi trước khi huỷ là giao dịch của MOD-08 và phải được huỷ trước khi hoàn tác (R-06-15-5).

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO, khách sạn đang mở (A-10); quyền theo `Controller/Action` ở SSO (A-09); luồng phẳng D12 (mã `M06-F15-UNDO_CANCEL` gán cho vai trò quản trị).
- Phòng-đơn đang `RR.Cancel` hoặc `RR.NoShow` và `StatusDateSystem` bằng ngày hệ thống hiện tại.
- Khách sạn đã có dòng `TimeSystem` (MOD-11, VW-01): thiếu thì khoá "Khách sạn chưa có ngày hệ thống" (BR-M06-006).
- Phòng-đơn không còn giao dịch `CANCEL_FEE` hiệu lực (kiểm do MOD-08 đăng ký vào GATE-12); đơn không có bill nằm trong hoá đơn còn hiệu lực (kiểm do MOD-09 đăng ký, F-09-06, R-09-06-46).
- Hộp thoại đơn (F-06-01) của đơn có phòng-đơn Cancel hoặc NoShow; hộp thoại ở chế độ chỉ xem vẫn mở được mục hoàn tác (BR-M06-016).

## Luồng chính
**Mở hoàn tác** (M06-F15-UNDO_CANCEL)
1. Ở dòng phòng-đơn Cancel hoặc NoShow của bảng Danh sách phòng (hộp thoại đơn, F-06-01), người dùng chọn mục "Hoàn tác Huỷ hoặc NoShow" ở menu hành động; mục chỉ hiện khi phòng-đơn Cancel hoặc NoShow và `StatusDateSystem` bằng ngày hệ thống.
2. Hộp hoàn tác mở: nêu hậu quả, đối tượng (đơn, phòng-đơn, loại cũ, phòng, khoảng ngày) và các cảnh báo hay vướng chặn đã biết. Giao diện sinh MỘT `RequestId` cho ý định này.
3. Người dùng nhập Lý do (bắt buộc, tối đa 500 ký tự) rồi bấm Xác nhận hoàn tác; nút khoá khi Lý do trống hoặc đang xử lý.

**Máy chủ xử lý**
4. Máy chủ tra `RequestId` TRƯỚC khi so `ExpectedStatus`, `ExpectedDate` hay lấy khoá (đã Thành công thì trả kết quả cũ). Chạy GATE-12 theo thứ tự và dừng ở lỗi đầu tiên: (1) Cancel hoặc NoShow cùng ngày; (2) có lý do; (3) MOD-08: không còn `CANCEL_FEE` hiệu lực; (4) MOD-09: không có bill trong hoá đơn còn hiệu lực; (5) ~~phòng-đơn không có `RoomId`: kiểm tồn theo CF-16~~ ĐỔI 2026-12-04 theo dev: Tồn THẬT mọi đêm, thiếu ⇒ `HET_PHONG` (R-06-15-8).
5. Mở TX-06 biến thể hoàn tác: khoá chia sẻ `TimeSystem`, khoá `Room` (khi phòng-đơn còn `RoomId`), khoá `Reservation` độc quyền rồi khoá `ReservationRoom`; so sánh-rồi-ghi (`ExpectedStatus` 2 hoặc 0, `ExpectedDate`); kiểm lại INV-15 và kiểm tồn (5) dưới khoá.
6. Hợp lệ: đổi sang Booked; khôi phục `StatusDateSystem` từ `PrevStatusDateSystem` rồi đặt `PrevStatusDateSystem` về trống; ghi `StatusChangedAt`; đồng bộ `ReservationRoomPrice.Status` về 1; phòng đã bị phòng-đơn khác giữ thì đặt `RoomId` của phòng-đơn và của các dòng giá hiệu lực từ ngày hệ thống về trống để xếp lại; tính lại `Reservation.Status`; ghi nhật ký.
7. Ghi EV-28 vào hàng đợi sự kiện, commit. Thành công: hộp đóng, toast, nạp lại hộp thoại đơn; phòng-đơn Booked có thể Check-in hoặc huỷ lại (F-06-05, F-06-08), hoặc xếp phòng (F-06-03, F-06-12) khi `RoomId` đã trống.

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-06-15-1 | Chức năng thuộc key K12 `UndoCancel` (`RR.Cancel`, `RR.NoShow` → `RR.Booked`, quyền `Reservation/UndoCancel`, tác nhân `LE_TAN`): ghi hành động nhật ký quy trình `UndoCancel`. Hoàn tác là hành động nhạy cảm có mã `M06-F15-UNDO_CANCEL` (lý do bắt buộc, nhật ký trước và sau); vai trò được dùng mã này do core cấu hình sau, giai đoạn 1 luồng phẳng. Hoàn tác KHÔNG chạy theo lô. | 16_NEW_BusinessFlow §3 K12, A-19, BR-M06-156, CR-13, INV-27, D12 |
| R-06-15-2 | Mọi thao tác chỉ xử lý khách sạn đang mở: lệnh mang `HotelId`, máy chủ đối chiếu với bản ghi và từ chối khi sai (kể cả gọi thẳng API); mọi lệnh ghi dùng ngày hệ thống `TimeSystem.Date` của khách sạn (VW-01), không dùng ngày đồng hồ. | BR-M06-001, BR-M06-006, A-10 |
| R-06-15-3 | Điều kiện (1), kiểm đầu tiên (GATE-12): phòng-đơn đang Cancel hoặc NoShow và `StatusDateSystem` bằng ngày hệ thống hiện tại; khác ngày hoặc không còn Cancel hoặc NoShow thì chặn `ERR-STATE`. Sau khi ngày hệ thống đã đổi thì KHÔNG hoàn tác: khách đến muộn dùng đơn mới. | BR-M06-153, BR-M06-005, GATE-12, XF-28 |
| R-06-15-4 | Điều kiện (2): lý do bắt buộc, tối đa 500 ký tự; máy chủ cắt khoảng trắng đầu cuối và coi chuỗi trống sau khi cắt là trống: từ chối "Lý do không được để trống" kể cả gọi thẳng không qua giao diện; giao diện khoá nút Xác nhận hoàn tác khi lý do trống. Lý do lưu ở nhật ký thao tác và EV-28, không có cột riêng. | BR-M06-153, BR-M06-215, BR-M06-156 |
| R-06-15-5 | Điều kiện (3): MOD-08 đăng ký kiểm vào GATE-12; phòng-đơn còn giao dịch `CANCEL_FEE` hiệu lực thì chặn với mã vướng `CON_PHI_HUY` và MOD-06 hiện nguyên văn thông điệp kiểm tra trả: "Phòng-đơn còn phí huỷ [số tiền]; hãy huỷ giao dịch phí huỷ cùng ngày hệ thống trước bằng Huỷ giao dịch rồi hoàn tác lại; sau khi hoàn tác thì huỷ khoản cân bill ghi cùng phí huỷ (công nợ đối tác hoặc thanh toán của phí huỷ) nếu có". Chữ do MOD-08 đặt, MOD-06 không đổi. | BR-M06-153, BR-M06-157, GATE-12, AC-M06-230 |
| R-06-15-6 | Thứ tự người dùng làm được (hợp đồng 0.4.45, XF-28 bước 2): huỷ giao dịch phí huỷ (F-08-04), rồi hoàn tác Huỷ hoặc NoShow (Folio mở lại), rồi huỷ khoản cân bill ghi cùng phí huỷ (Receivable hoặc Payment cùng bill) nếu cần, vì khoản cân còn bị chặn ở Folio đã đóng sổ trước khi hoàn tác. GATE-07 cho phép huỷ giao dịch `CANCEL_FEE` của phòng-đơn Cancel hoặc NoShow có `StatusDateSystem` bằng ngày hệ thống dù Folio đã đóng sổ. MOD-06 KHÔNG huỷ giao dịch thay người dùng. | BR-M06-153, GATE-07, GAP-16, XF-08 |
| R-06-15-7 | Điều kiện (4): MOD-09 đăng ký kiểm vào GATE-12; đơn có bill nằm trong hoá đơn còn hiệu lực thì chặn và MOD-06 hiện nguyên văn thông điệp kiểm tra trả. Hoá đơn thuộc MOD-09 (F-09-06, R-09-06-46). | BR-M06-153, GATE-12 |
| R-06-15-8 | Điều kiện (5): phòng-đơn KHÔNG có `RoomId` (đặt theo loại phòng, hoặc `RoomId` đã trống) không chạm INV-15 nên MOD-06 thêm kiểm sẵn riêng cho GATE-12, chạy ở bước kiểm và chạy lại dưới khoá `Reservation` độc quyền ở TX-06: với từng đêm của khoảng phòng-đơn, đọc VW-02 theo loại phòng lấy `TotalRooms` và `HeldRooms`; số phòng vượt là N bằng `HeldRooms` cộng 1 trừ `TotalRooms` (KHÔNG tính phòng-đơn đang hoàn tác trong `HeldRooms` vì nó đang ở nhóm Cuối). ~~Khách sạn đã đặt CF-16 (`Hotel.OverbookingLimit`) và N của một đêm lớn hơn CF-16 thì chặn `ERR-LIMIT`…; N trong CF-16 hoặc CF-16 chưa đặt: cảnh báo mềm "Vượt [N] phòng trống", vẫn xác nhận được. Phòng-đơn có `RoomId` vẫn theo INV-15 và không áp kiểm này.~~ **[ĐỔI 2026-12-04 theo dev: không cho đặt vượt]** N lớn hơn 0 ở BẤT KỲ đêm nào ⇒ CHẶN `HET_PHONG` "Loại [tên] chỉ còn [n] phòng trống từ [dd/MM] đến [dd/MM]" (bước kiểm: `BlockCode` của GetUndoPrecheck; lệnh: không đổi gì); CF-16 không dùng. [AI-PROPOSED, decisions #95 — chờ dev xác nhận] kiểm này áp CẢ phòng-đơn CÓ `RoomId` (phòng trống vật lý chưa chắc còn Tồn của loại; phòng bị giữ thì bỏ gán theo R-06-15-12 và vẫn chiếm Tồn), INV-15 giữ nguyên. | BR-M06-221, BR-M06-025, BR-M06-153, VW-02, CF-16 |
| R-06-15-9 | Năm điều kiện kiểm theo thứ tự (1) đến (5) và dừng ở lỗi đầu tiên, KHÔNG đổi gì. Một kiểm tra không trả kết quả (lỗi hoặc quá thời gian CF-12) là một vướng mức Chặn "Không kiểm tra được điều kiện của [module]". | BR-M06-153, LF-M06-01 |
| R-06-15-10 | Hoàn tác là MỘT giao dịch TX-06 biến thể hoàn tác theo LF-M06-02: khoá chia sẻ `TimeSystem`, khoá `Room` (khi phòng-đơn còn `RoomId`), khoá `Reservation` độc quyền rồi khoá `ReservationRoom`; so sánh-rồi-ghi với `ExpectedStatus` (2 Cancel hoặc 0 NoShow) và `ExpectedDate` (ngày hệ thống lúc mở hộp; BẮT BUỘC ở lệnh hoàn tác của MOD-06 dù hợp đồng chỉ đòi ở CMD-02 và dòng lô): lệch trạng thái thì `ERR-STATE`, lệch ngày thì `ERR-DAY`, không đổi gì. | BR-M06-154, BR-M06-008, BR-M06-007 |
| R-06-15-11 | Dữ liệu ghi trong cùng giao dịch: `ReservationRoom.Status` về 1 (Booked); `StatusDateSystem` khôi phục từ `PrevStatusDateSystem` rồi `PrevStatusDateSystem` về trống; `StatusChangedAt` ghi giờ hoàn tác (OQ-M06-079); `ReservationRoomPrice.Status` đồng bộ về 1; `Reservation.Status` tính lại; `UpdatedDate`, `UpdatedUser` ghi người hoàn tác. Phòng-đơn giữ lịch phòng trở lại. Hoàn tác KHÔNG đổi ngày nhận, ngày trả, giá, số khách của phòng-đơn [AI đề xuất]. | BR-M06-154, BR-M06-012, BR-M06-162, OQ-M06-079 |
| R-06-15-12 | Kiểm lại INV-15 dưới khoá: nếu phòng của phòng-đơn đã bị phòng-đơn Booked hoặc Checkin khác giữ trong khoảng chiếm (kể cả CF-17) thì đặt `RoomId` của phòng-đơn và của các dòng giá hiệu lực có `Date` không nhỏ hơn ngày hệ thống về trống để xếp lại bằng F-06-03 hoặc F-06-12; phòng-đơn vẫn Booked và hiện huy hiệu "Chưa gán phòng". Đây là ngoại lệ có tên của INV-06 (RoomId chỉ đổi qua gán phòng và Đổi phòng). | BR-M06-154, INV-15, INV-06, BR-M06-042 |
| R-06-15-13 | Chức năng chỉ kiểm trùng lịch (INV-15) cho phòng-đơn có `RoomId`: phòng bị khoá hiệu lực, ngừng sử dụng hoặc đổi loại sau khi huỷ KHÔNG làm đặt `RoomId` về trống; phòng-đơn Booked có `RoomId` bị khoá sau đó mang chỉ báo "cần xếp lại" như INV-15 ghi (hiện ở F-06-01) [AI đề xuất, xem Còn mở]. | BR-M06-154, BR-M06-039, INV-15 |
| R-06-15-14 | Sau hoàn tác, đơn tính lại theo hàm SM-01: đơn Cancel hoặc NoShow (thứ tự 5, 6) về Booked (thứ tự 3) khi phòng-đơn này là phòng-đơn duy nhất còn lại hoặc các phòng-đơn khác Cancel hoặc NoShow; đơn Checkin giữ Checkin khi còn phòng-đơn Checkin. Phòng-đơn Booked có thể Check-in, huỷ lại bằng F-06-05, F-06-08. | BR-M06-158, BR-M06-004, INV-11 |
| R-06-15-15 | Hoàn tác KHÔNG ĐƯỢC: áp cho phòng-đơn của ngày hệ thống khác, cho phòng-đơn không Cancel hoặc NoShow, hay khi còn giao dịch `CANCEL_FEE` hiệu lực; ghi hoặc huỷ giao dịch tiền (MOD-06 không ghi `Transaction`; phí huỷ đã được huỷ trước bằng XF-08); xoá dòng nào. | BR-M06-157, BR-M06-011, BR-M06-005 |
| R-06-15-16 | EV-28 (Huỷ hoặc NoShow được hoàn tác) mang mã đơn, mã phòng-đơn, lý do, loại cũ (Cancel hoặc NoShow) và ngày hệ thống; ghi vào hàng đợi sự kiện trong cùng giao dịch hoàn tác. MOD-07 làm mới hồ sơ khai báo (không đồng bộ); MOD-05 KHÔNG nhận EV-28 và làm mới sơ đồ bằng đọc VW-02, VW-03, VW-07. Hoàn tác KHÔNG phát EV-01 hay EV-09; thông báo huỷ đã gửi cho người đặt KHÔNG rút lại được vì MOD-14 không nhận EV-28. Phát qua outbox của lõi [chờ A-55]. | BR-M06-155, BR-M06-013, EV-28, CR-12, A-55 |
| R-06-15-17 | Nhật ký ghi vào `adm.Log` của lõi cùng giao dịch với dữ liệu nghiệp vụ (A-67): MỘT dòng thao tác `UndoCancel` kèm lý do, loại cũ (Cancel hoặc NoShow), người thực hiện, `HotelId` (`DepartmentId`) và ngày hệ thống; nhật ký đổi giá trị "trước và sau" MỘT dòng mỗi trường đổi, `Action` = "trường: cũ → mới" (`Status`: Cancel hoặc NoShow → Booked; `StatusDateSystem`; `PrevStatusDateSystem`; `StatusChangedAt`; `RoomId` khi đặt về trống; `ReservationRoomPrice.Status`; `Reservation.Status` nếu đổi), `ObjectType` / `ObjectId` = chức năng / phòng-đơn. Lõi từ chối ghi nhật ký thì giao dịch lùi [AI đề xuất, theo cách của F-11-02; chờ lõi xác nhận]. | BR-M06-156, BR-M06-010, A-67; thêm `StatusChangedAt` cho khớp R-06-15-11 [AI đề xuất, Q-73] |
| R-06-15-18 | Dữ liệu cá nhân (Q-62, A-67): nhật ký và EV-28 chỉ mang mã đơn, mã phòng-đơn, mã phòng, trạng thái, ngày giờ và lý do người dùng nhập; hệ thống KHÔNG tự chép họ tên, điện thoại, email người đặt hay số giấy tờ khách vào nhật ký. Lý do là văn bản tự do: hộp nhắc "Không ghi số giấy tờ hay số điện thoại của khách" [AI đề xuất]. | [AI đề xuất], Q-62, A-67, BR-M06-018 |
| R-06-15-19 | `ERR-DAY` khi ngày hệ thống đổi giữa lúc mở hộp và lúc xác nhận: "Ngày hệ thống đã đổi từ [ngày cũ] sang [ngày mới]. Tải lại màn hình rồi làm lại." và không đổi gì, không lưu theo `RequestId`; `ERR-STATE`: "Trạng thái đã thay đổi so với lúc bạn mở. Tải lại rồi làm lại." | BR-M06-008, BR-M06-009, AC-M06-420 |
| R-06-15-20 | `RequestId` do giao diện sinh MỘT lần khi mở hộp, giữ khi bấm lại hoặc tải lại, chỉ sinh mới sau Thành công, sau `ERR-STATE` hoặc khi bắt đầu thao tác khác; máy chủ lưu (`HotelId`, `RequestId`, kết quả) chỉ với Thành công và `ERR-STATE`; `ERR-BUSY` và `ERR-DAY` KHÔNG lưu; gửi lại sau khi lần đầu đã commit trả kết quả lần đầu (`ERR-DUP`, không hiện lỗi). | BR-M06-007, DC-08, INV-19 |
| R-06-15-21 | Chờ khoá `TimeSystem` hoặc `Room` mà Đóng ngày, Mở lại ngày hoặc Sửa ngày đang giữ quá CF-31 (`Hotel.GateRunTimeoutSeconds`, mặc định 60) cộng 5 giây thì `ERR-BUSY` "Hệ thống đang đóng ngày, thử lại sau ít phút.": hộp giữ nguyên lý do đã nhập, không ghi gì. | BR-M06-008, BR-M06-009 |
| R-06-15-22 | Điều kiện hiển thị: mục "Hoàn tác Huỷ hoặc NoShow" ở menu dòng phòng-đơn chỉ hiện khi phòng-đơn Cancel hoặc NoShow và `StatusDateSystem` bằng ngày hệ thống; hộp thoại đơn ở chế độ chỉ xem vẫn mở được mục này, là ngoại lệ duy nhất cùng mục hoàn tác Check-out (F-06-14). | BR-M06-016, BR-M06-153, M06-F15-UNDO_CANCEL |
| R-06-15-23 | Cột kiểm toán: `ReservationRoom` và `Reservation` ghi `UpdatedDate`, `UpdatedUser` là người hoàn tác (để MOD-08 quy trách nhiệm qua VW-03), `CreatedDate`, `CreatedUser` không đổi; dữ liệu nạp ghi `CreatedUser` = 0. | A-59, BR-M06-162 |
| R-06-15-24 | MOD-06 chỉ đọc dữ liệu module khác qua khung nhìn (VW-01, VW-02, VW-03, VW-06, VW-07); KHÔNG ghi `Room`, `Transaction`, `Customer`, `RoomBlock`. Tồn theo loại phòng (`TotalRooms` không tính phòng bị khoá hiệu lực, `HeldRooms`) tính theo công thức của VW-02. | BR-M06-011, BR-M06-221, VW-02 |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là mã theo hợp đồng (`ERR-*`, `CON_PHI_HUY`) hoặc tên gợi ý [AI đề xuất]. Thông điệp theo SRS; câu không có ở SRS đánh dấu [AI đề xuất].

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| Phòng-đơn không còn Cancel hoặc NoShow, hoặc `StatusDateSystem` khác ngày hệ thống | ERR-STATE | Chặn; "Trạng thái đã thay đổi so với lúc bạn mở. Tải lại rồi làm lại."; khách đến muộn dùng đơn mới; giao diện sinh `RequestId` mới |
| Lý do trống hoặc toàn khoảng trắng | REASON_REQUIRED | "Lý do không được để trống"; khoá nút Xác nhận hoàn tác; máy chủ từ chối kể cả gọi thẳng API [AI đề xuất tên mã] |
| Lý do vượt 500 ký tự | LENGTH | "Lý do tối đa 500 ký tự" dưới ô, không ghi [AI đề xuất câu chữ] |
| Phòng-đơn còn giao dịch `CANCEL_FEE` hiệu lực | CON_PHI_HUY | Chặn; nguyên văn thông điệp của MOD-08 (R-06-15-5); không đổi gì |
| Đơn có bill nằm trong hoá đơn còn hiệu lực | GATE_BLOCKED | Chặn; nguyên văn thông điệp của MOD-09; không đổi gì |
| Phòng-đơn quay lại Booked vượt Tồn THẬT ở một đêm (ĐỔI 2026-12-04 theo dev — không cho đặt vượt, R-06-15-8) | HET_PHONG | "Loại [tên] chỉ còn [n] phòng trống từ [dd/MM] đến [dd/MM]"; không đổi gì |
| ~~Vượt tồn quá CF-16 (ERR-LIMIT) / trong CF-16 (cảnh báo "Vượt [N] phòng trống")~~ | — | Bỏ theo dev 2026-12-04 — CF-16 không dùng |
| Phòng của phòng-đơn đã bị phòng-đơn khác giữ | (không chặn) | Vẫn hoàn tác; `RoomId` đặt trống để xếp lại; hộp báo trước và toast báo sau [AI đề xuất phần báo] |
| Kiểm tra của module khác không trả được kết quả | GATE_UNAVAILABLE | Tính là vướng mức Chặn: "Không kiểm tra được điều kiện của [module]" |
| Ngày hệ thống đổi giữa lúc mở hộp và lúc xác nhận | ERR-DAY | "Ngày hệ thống đã đổi từ [ngày cũ] sang [ngày mới]. Tải lại màn hình rồi làm lại."; không lưu theo `RequestId` |
| Chờ khoá quá hạn khi Đóng ngày đang giữ khoá | ERR-BUSY | "Hệ thống đang đóng ngày, thử lại sau ít phút."; giữ lý do đã nhập; không lưu theo `RequestId` |
| Gửi lại cùng `RequestId` đã Thành công | ERR-DUP | Không hiện lỗi; trả kết quả lần đầu, không ghi lần hai |
| Khách sạn chưa có ngày hệ thống | NO_SYSTEM_DATE | "Khách sạn chưa có ngày hệ thống"; khoá lệnh [AI đề xuất tên mã] |
| Phòng-đơn không còn | NOT_FOUND | "Dữ liệu không tồn tại" |

## Phạm vi dữ liệu & quyền
- Lễ tân (và Quản lý, cùng mã `M06-F15-UNDO_CANCEL`) hoàn tác phòng-đơn của khách sạn đang mở; không thấy khách sạn khác (A-10).
- Quyền theo `Controller/Action` ở SSO (A-09), tên ở tệp luồng §3: K12 `Reservation/UndoCancel`. Mã truy vết SRS (không dùng làm tên quyền): M06-F15-UNDO_CANCEL. A-19: tách quyền riêng về sau theo CR-13.
- Hộp hoàn tác không hiện số giấy tờ hay họ tên khách; chỉ mã đơn, mã phòng-đơn, mã phòng, ngày.

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `ReservationRoom` | SELECT | `Id`, `ReservationId`, `HotelId`, `RoomTypeId`, `RoomId`, `Status`, `RentalType`, `CheckInTime`, `CheckOutTime`, `StdCheckInTime`, `StdCheckOutTime`, `StatusDateSystem`, `PrevStatusDateSystem` — phòng-đơn hoàn tác, phòng-đơn khác giữ cùng phòng trong khoảng chiếm và phòng-đơn Booked, Checkin cùng loại phòng (`HeldRooms`); đọc lại dưới khoá |
| `ReservationRoom` | UPDATE | `Status` (2 hoặc 0 → 1), `StatusDateSystem` (khôi phục từ `PrevStatusDateSystem`), `PrevStatusDateSystem` (→ trống), `StatusChangedAt`, `RoomId` (→ trống chỉ khi phòng đã bị phòng-đơn khác giữ), `UpdatedDate`, `UpdatedUser`; KHÔNG ghi `CheckInTime`, `CheckOutTime`, giá |
| `Reservation` | SELECT / UPDATE | `Id`, `HotelId`, `BookingReference`, `Status` — UPDATE `Status` (tính lại theo INV-11), `UpdatedDate`, `UpdatedUser` |
| `ReservationRoomPrice` | UPDATE | `Status` (đồng bộ về 1 theo phòng-đơn), `RoomId` (→ trống các dòng hiệu lực có `Date` không nhỏ hơn ngày hệ thống khi phòng đã bị giữ); KHÔNG đổi `Price`, `IsEffective`, `Date` |
| `Room` | SELECT | `Id`, `HotelId`, `RoomTypeId`, `Code`, `Status` — khoá hàng khi phòng-đơn còn `RoomId`; đếm `TotalRooms` theo loại phòng; KHÔNG ghi |
| `RoomType` | SELECT | `Id`, `Code`, `Name` — nhãn loại phòng ở thông điệp và đếm tồn |
| `RoomBlock` | SELECT | `RoomId`, `Type`, `StartDate`, `PlannedEndDate`, `ActualEndDate` — khoá hiệu lực khi tính `TotalRooms` (VW-02) |
| `Zone` | SELECT | `Id`, `Type`, `Status` — chỉ phòng của khu vực cho thuê loại `Hotel` trong `TotalRooms` |
| `Transaction` | SELECT | `ReservationId`, `UseReservationRoomId`, `BindingCode`, `ReferentType`, `Total`, `Page` — giao dịch `CANCEL_FEE` hiệu lực của phòng-đơn (kiểm do MOD-08 đăng ký, VW-06); KHÔNG ghi và KHÔNG huỷ |
| `Hotel` | SELECT | ~~`OverbookingLimit` (CF-16)~~ (không dùng theo dev 2026-12-04), `CleaningBufferMinutes` (CF-17), `GateCheckTimeoutSeconds` (CF-12), `GateRunTimeoutSeconds` (CF-31), `SettingCheckInTime`, `SettingCheckOutTime` (CF-07) |
| `TimeSystem` | SELECT | `Date` (VW-01) — `ExpectedDate`, khoá chia sẻ |
| `CommandRequest` | SELECT / INSERT | `HotelId`, `RequestId`, `ResultCode`, `ReasonCode`, `ResultJson`, `CreatedDate` — tra trước khi ghi, lưu kết quả Thành công và `ERR-STATE` |
| `adm.Log` (lõi) | INSERT do lõi | MỘT dòng thao tác `UndoCancel` kèm lý do và một dòng mỗi trường đổi "trường: cũ → mới" (A-67), cùng giao dịch |

Bảng hoá đơn (MOD-09, A-74) và thông báo (MOD-14, A-74; không nhận EV-28) đã có ở `sql-table/` nhưng không khai ở `tables:` vì chức năng này không đọc trực tiếp: kiểm GATE-12 bill nằm trong hoá đơn còn hiệu lực do MOD-09 chạy (F-09-06, R-09-06-46). Sự kiện EV-28 phát qua outbox của lõi [chờ A-55]; chưa có bảng `EventOutbox` ở PMS. Chức năng không dùng bảng lô (`BatchOperation`, `BatchOperationItem`): hoàn tác không chạy theo lô.

## Giao diện
[dev duyệt 2026-11-21] (Q-64, theo mặc định: chấp nhận các điểm đề xuất và điểm chung ở decisions.md; A-81) Căn cứ (D10): loại màn, cỡ hộp thoại, nút và thông báo lấy từ khung FE (`confirm` trong `fe-ui-catalog.yaml`; `ux/kinds/confirm.md`, mục "Cần ô nhập / nội dung giàu" và "Thứ tự thân hộp xác nhận tự dựng"); nút, ô và thông điệp lấy từ bảng Hành động và Trường dữ liệu của SRS (`04_F15`); thông điệp `CON_PHI_HUY` và cảnh báo "Vượt [N] phòng trống" lấy nguyên văn SRS. **SRS chỉ mô tả bằng chữ, không có mockup**, nên bố cục chi tiết là thiết kế mới của AI. Cùng khuôn với hộp hoàn tác Check-out (F-06-14); khác ở: nêu loại cũ, có cảnh báo tồn "Vượt [N] phòng trống" ngay trong hộp (SRS BR-M06-221), có báo trước phòng đã bị giữ, và chặn `CON_PHI_HUY` kèm lối sang Folio. Hộp lõi `confirmWithNote` đã đọc (`platform/ui/dialogs/batch-confirm`): ghi chú tối đa 500 ký tự, nhãn cứng "Ghi chú (bắt buộc)" và nút phụ cứng "Hủy" (SRS: ô Lý do, nút Huỷ).

**Màn và luồng.** Điểm vào là mục "Hoàn tác Huỷ hoặc NoShow" ở menu ⋮ của dòng phòng-đơn Cancel hoặc NoShow trong bảng Danh sách phòng của hộp thoại đơn (F-06-01); không có nút ở nơi khác (SRS chỉ nêu menu dòng). M1 Hộp hoàn tác Huỷ hoặc NoShow (`confirm` tự dựng, `dialog-md`). Từ M1: Xác nhận thành công → đóng, toast, nạp lại hộp thoại đơn; lỗi → ở lại M1 giữ lý do; nút `Mở Folio` trong khối chặn `CON_PHI_HUY` điều hướng sang màn Folio của MOD-08 (F-08-01). Không có màn xem riêng (D11).

**M1 — Hộp hoàn tác Huỷ hoặc NoShow (`dialog-md`).** Tiêu đề: "Hoàn tác Huỷ phòng [mã phòng-đơn]?" hoặc "Hoàn tác NoShow phòng [mã phòng-đơn]?" theo loại cũ. Thân theo thứ tự hậu quả → đối tượng → ô nhập → footer:
- (1) `g-note` tông cảnh báo, hậu quả: "Phòng-đơn trở về Booked trong cùng ngày hệ thống và giữ lại lịch phòng. Giao dịch tiền không bị đổi. Thông báo huỷ đã gửi cho người đặt không rút lại được."
- (2) Đối tượng (`ct-info` bảng có viền, nhãn 96px): Đơn · Phòng-đơn · Loại cũ (Huỷ hoặc NoShow) · Phòng (hoặc "Chưa gán phòng") · Ngày nhận → Ngày trả · Ngày hệ thống.
- (3) Chỉ khi có: ~~`g-note` tông cảnh báo "Vượt [N] phòng trống"~~ (ĐỔI 2026-12-04 theo dev: vượt tồn là vướng CHẶN `HET_PHONG` ở dòng vướng, không còn cảnh báo); `g-note` tông thông tin "Phòng [mã] đang có phòng-đơn khác giữ: sau hoàn tác phòng-đơn trở về Booked CHƯA gán phòng, hãy xếp phòng lại" [AI đề xuất].
- (4) Chỉ khi có vướng chặn đã biết: `g-note` tông lỗi nêu nguyên văn (`CON_PHI_HUY` kèm nút `Mở Folio`; bill trong hoá đơn còn hiệu lực; `ERR-LIMIT`).
- (5) Ô **Lý do*** (nhiều dòng, tối đa 500 ký tự, đếm ký tự; ghi chú nổi "Không ghi số giấy tờ hay số điện thoại của khách").
- Footer: `Xác nhận hoàn tác` (chính; khoá khi Lý do trống hoặc toàn khoảng trắng, khi có vướng chặn đã biết hoặc đang xử lý, nút quay vòng khi chạy), `Huỷ` (đóng hộp, không đổi gì).
Trạng thái: nạp kiểm trước `g-skeleton`, lỗi nạp `g-error-state` + Thử lại. Lỗi khi xác nhận (`ERR-BUSY`, chặn của GATE-12) hiện `g-note` tông lỗi ở đầu thân, GIỮ lý do đã gõ; `ERR-STATE` và `ERR-DAY` hiện câu của BR-M06-009 kèm nút `Tải lại` nạp lại hộp thoại đơn. Thành công: toast "Đã hoàn tác [Huỷ hoặc NoShow] phòng [mã]"; khi `RoomId` bị đặt trống, toast thêm "Phòng [mã] đã có đơn khác giữ; hãy xếp phòng lại" kèm nút `Xếp phòng` (mở F-06-03).

**Hình phác (M1).**
```
 M1 (md)  Hoàn tác Huỷ phòng RR-1202?                                      [x]
 [!] Phòng-đơn trở về Booked trong cùng ngày hệ thống và giữ lại lịch phòng.
     Giao dịch tiền không bị đổi. Thông báo huỷ đã gửi không rút lại được.
 Đơn      BK-2026-00800        Loại cũ  Huỷ
 Phòng    Chưa gán phòng       Ngày     16/11/2026 → 19/11/2026
 [!] Vượt 1 phòng trống                                  (không chặn)
 [x] Phòng-đơn còn phí huỷ 200,000; hãy huỷ giao dịch phí huỷ cùng ngày ...  [Mở Folio]
 Lý do*  [ Huỷ nhầm đơn                                          ]   0/500
                                     [Huỷ] [Xác nhận hoàn tác]
```

**Điểm cần dev quyết** (đợt 3, Q-64)
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-06-15-1 | Hộp TỰ DỰNG theo `confirm.md` (hậu quả → đối tượng → ô nhập → footer lõi), `dialog-md`: giữ nhãn "Lý do", nút "Xác nhận hoàn tác" và "Huỷ" của SRS, có `g-note` cho cảnh báo và lỗi chặn, giữ lý do khi lỗi | `confirmWithNote` của lõi: nhãn ô cứng "Ghi chú (bắt buộc)", nút "Hủy", cảnh báo chỉ là chữ thường trong `message`, lỗi chặn qua toast; sửa tham số hoá ở lõi là việc của dev (chưa làm) |
| UI-06-15-2 | Mở hộp gọi truy vấn KIỂM TRƯỚC (chỉ đọc, không giữ khoá, không ghi `CommandRequest`) để hiện ~~cảnh báo tồn "Vượt [N] phòng trống"~~ vướng chặn `HET_PHONG` (ĐỔI 2026-12-04 theo dev, R-06-15-8) TRONG hộp (đúng BR-M06-221) và các vướng chặn đã biết; bấm Xác nhận máy chủ vẫn kiểm lại dưới khoá (R-06-15-8, R-06-15-10) | Không kiểm trước: cảnh báo mềm chỉ lộ sau khi bấm Xác nhận, buộc thêm một hộp xác nhận thứ hai chồng lên (`confirm.md` cấm hai lớp xác nhận chồng nhau) |
| UI-06-15-3 | Báo TRƯỚC khi phòng đã bị giữ ("sau hoàn tác phòng-đơn trở về Booked chưa gán phòng") và toast kèm nút `Xếp phòng` sau khi hoàn tác [AI đề xuất; SRS chỉ ghi việc đặt `RoomId` trống ở luồng] | Chỉ báo sau khi hoàn tác (huy hiệu "Chưa gán phòng" ở bảng): người dùng bất ngờ khi phòng biến mất |
| UI-06-15-4 | Vướng `CON_PHI_HUY` hiện nguyên văn MOD-08 kèm nút `Mở Folio` điều hướng sang MOD-08 (thứ tự làm: huỷ phí huỷ, hoàn tác, huỷ khoản cân bill) [AI đề xuất nút] | Chỉ dòng chữ, không nút: người dùng tự tìm màn Folio |
| UI-06-15-5 | Nhãn mục menu "Hoàn tác Huỷ hoặc NoShow" (đúng SRS) nhưng tiêu đề hộp theo loại cũ ("Hoàn tác Huỷ", "Hoàn tác NoShow") để nêu đúng đối tượng | Giữ cả nhãn và tiêu đề là "Hoàn tác Huỷ hoặc NoShow" (đúng chữ SRS, kém rõ) |
| UI-06-15-6 | Mục menu chỉ hiện khi phòng-đơn Cancel hoặc NoShow và `StatusDateSystem` bằng ngày hệ thống; qua ngày thì ẩn (SRS: "chỉ hiện khi") | Hiện khoá kèm gợi ý "Đã qua ngày hệ thống: khách đến muộn dùng đơn mới": dễ hiểu nhưng thêm trạng thái khoá |
| UI-06-15-7 | Chỉ có mục menu ở dòng phòng-đơn của hộp thoại đơn; KHÔNG có nút ở danh sách đơn hay sơ đồ phòng (MOD-05 làm mới sơ đồ bằng đọc VW) | Thêm lối tắt ở danh sách đơn (F-06-01 M1): cần endpoint đếm phòng-đơn hoàn tác được cho từng đơn |

> **dev 2026-12-03 (decisions #92 — thiết kế lại hộp vệ tinh nhóm A, `_contracts/modules/Reservation/ui-review-ve-tinh-A.md`):** Hộp hoàn tác Huỷ / NoShow (chung với F-06-10): tiêu đề theo LOẠI CŨ «Hoàn tác Huỷ phòng ‹mã›?» / «Hoàn tác Khách không đến phòng ‹mã›?»; «Trạng thái: Huỷ phòng | Khách không đến → Đã đặt»; nút chính «Hoàn tác Huỷ phòng» / «Hoàn tác Khách không đến» không tô nguy hiểm; chặn CON_PHI_HUY ⇒ «Mở Folio» + một nút «Tải lại». Khuôn chung nhóm A: thứ tự thân theo `confirm.md` của lõi (hậu quả → đối tượng → tiền → MỘT hộp cảnh báo gộp → ô nhập); MỘT nút chính tô đặc, bo pill, ghi đúng động từ + đối tượng; lỗi ô đỏ trên ô (nút chính chỉ khoá khi vướng không thuộc ô); không dòng lỗi xám ở đáy; ngày giờ `dd/MM/yyyy HH:mm` qua formatter lõi; không mã nội bộ phòng-đơn ở tiêu đề / bảng.

## Còn mở
- Giao diện: dev đã duyệt theo mặc định ngày 2026-11-21 (A-81), đợt 3; mọi điểm "chưa kiểm" là chưa thử qua gate.
- **OQ-M06-079 (SRS, mở):** `StatusChangedAt` sau hoàn tác Huỷ hoặc NoShow (và hoàn tác Check-out) ghi giờ hoàn tác hay giữ giá trị cũ; ảnh hưởng thời hạn CF-48 nếu sau đó hoàn tác Check-in. Mặc định SRS: ghi giờ hoàn tác (đúng nghĩa "đổi gần nhất"), thời hạn hoàn tác Check-in tính từ lần đổi trạng thái cuối (R-06-15-11).
- BR-M06-039 (hàm gán phòng: không khoá hiệu lực, phòng đang Sử dụng, cùng loại) được SRS liệt kê "cùng áp dụng" nhưng BR-M06-154 chỉ nêu kiểm lại INV-15 ("phòng đã bị phòng-đơn khác giữ thì đặt `RoomId` trống"); INV-15 ghi điều kiện khoá phòng chỉ kiểm lúc tạo, gán, đổi, sửa ngày. Đang theo chữ BR-M06-154: chỉ trùng lịch làm đặt `RoomId` trống, phòng bị khoá hoặc ngừng sử dụng sau khi huỷ giữ `RoomId` và mang chỉ báo "cần xếp lại" [AI đề xuất]; GĐ 6 xác nhận.
- Hoàn tác NoShow của phòng-đơn có ngày nhận đã qua đưa phòng-đơn về Booked với ngày nhận cũ; Check-in sau đó cần ngày nhận bằng ngày hệ thống (BR-M06-061) nên lễ tân sửa ngày bằng F-06-04 trước [AI đề xuất, hệ quả của quy tắc có sẵn].
- Báo trước phòng đã bị giữ và toast `Xếp phòng` (UI-06-15-3), kiểm trước khi mở hộp (UI-06-15-2), nút `Mở Folio` và tên mã `REASON_REQUIRED`, `NO_SYSTEM_DATE` là [AI đề xuất]; SRS chỉ chạy GATE-12 khi bấm Xác nhận và nêu cảnh báo "Vượt [N] phòng trống" ở hộp.
- `ExpectedDate` bắt buộc ở lệnh hoàn tác của MOD-06 dù hợp đồng chỉ đòi ở CMD-02 và dòng lô (SRS BR-M06-154): theo SRS.
- Hoá đơn (MOD-09, F-09-06) và thông báo (MOD-14, không nhận EV-28): nội dung kiểm tra GATE-12 phía MOD-09 và việc không rút thông báo huỷ do các chức năng đó quy định.
- Đã sửa theo soát chéo: nhật ký đổi giá trị (R-06-15-17) thêm `StatusChangedAt` cho khớp R-06-15-11 (A-67).
- **ĐỢT 3 (A-104): sau #31 Folio; không hiện thực ở đợt 1 của #28.**
