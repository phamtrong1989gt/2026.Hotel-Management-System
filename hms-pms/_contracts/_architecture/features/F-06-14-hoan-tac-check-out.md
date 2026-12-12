---
id: F-06-14
name: Hoàn tác Check-out
module: ReservationStay
module_no: 6
actor: LE_TAN — Lễ tân
trang_thai: chot
ma: chua-sinh
sources: [16_NEW_BusinessFlow §2.1 §2.15 §3 K11, doc/modules/MOD-06_dat-phong-luu-tru/04_F14_hoan-tac-check-out.md, doc/modules/MOD-06_dat-phong-luu-tru/01_quy-tac-chung.md, doc/modules/MOD-06_dat-phong-luu-tru/05_du-lieu.md, doc/modules/MOD-06_dat-phong-luu-tru/07_nghiem-thu_F14.md, A-09, A-10, A-18, A-19, A-55, A-59, A-67, A-70, Q-62, DC-08, GATE-12, XF-27, TX-04, EV-27, INV-11, INV-15, INV-27, SM-01, OQ-M06-079]
tables:
  - sql-table/ReservationRoom.sql | doc-ghi
  - sql-table/Reservation.sql | doc-ghi
  - sql-table/ReservationRoomPrice.sql | doc-ghi
  - sql-table/Room.sql | chi-doc
  - sql-table/Transaction.sql | chi-doc
  - sql-table/Hotel.sql | chi-doc
  - sql-table/TimeSystem.sql | chi-doc
  - sql-table/CommandRequest.sql | doc-ghi
enums: [EReservationRoomStatus, EHousekeepingStatus, EBindingCode, EProcessLogAction]
open: []
---

# F-06-14 — Hoàn tác Check-out

## Mục tiêu
Cho lễ tân đưa một phòng-đơn vừa Check-out nhầm trở về Check-in trong CÙNG ngày hệ thống, kèm lý do bắt buộc và nhật ký trước và sau. Chức năng thực hiện luồng XF-27 trong ranh giới giao dịch TX-04 (biến thể hoàn tác) và cổng GATE-12 (`Operation` hoàn tác Check-out); làm từng phòng-đơn, KHÔNG chạy theo lô.

Chức năng là chức năng của một key ở luồng 1 (tệp luồng `16_NEW_BusinessFlow.md` mục 2.1 và §3), tác nhân Lễ tân (`LE_TAN`):

| Key | Tên | Hành động nhật ký | Trạng thái (từ → sang) | Quyền ở tệp luồng |
|---|---|---|---|---|
| **K11** | Hoàn tác Check-out | `UndoCheckOut` | `RR.Checkout` → `RR.Checkin` | `Reservation/UndoCheckOut` |

Hoàn tác là hành động nhạy cảm do Lễ tân làm (A-19, SRS cho cả Quản lý; lý do bắt buộc, nhật ký trước và sau; tách quyền riêng về sau theo CR-13). K11 chỉ làm được trong cùng ngày hệ thống (GATE-12). Phần "trả trạng thái buồng phòng về giá trị trước Check-out" là key K67 của luồng 9 do Hệ thống làm ở MOD-05 (F-05-03), không phải việc của chức năng này.

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO, khách sạn đang mở (A-10); quyền theo `Controller/Action` ở SSO (A-09); luồng phẳng D12 (mã `M06-F14-UNDO_CHECKOUT` gán cho vai trò quản trị).
- Phòng-đơn đang `RR.Checkout` và `StatusDateSystem` bằng ngày hệ thống hiện tại (khác ngày thì hoàn tác bằng điều chỉnh sau Check-out của MOD-08, K19, F-08-08).
- Khách sạn đã có dòng `TimeSystem` (MOD-11, VW-01): thiếu thì khoá "Khách sạn chưa có ngày hệ thống" (BR-M06-006).
- Kiểm tra do MOD-09 đăng ký vào GATE-12 (F-09-06, R-09-06-46; bill nằm trong hoá đơn còn hiệu lực) gọi được; MOD-05 nhận EV-27 đồng bộ (F-05-03).
- Hộp thoại đơn (F-06-01) của đơn có phòng-đơn Checkout; hộp thoại ở chế độ chỉ xem vẫn mở được mục hoàn tác (BR-M06-016).

## Luồng chính
**Mở hoàn tác** (M06-F14-UNDO_CHECKOUT)
1. Ở dòng phòng-đơn Checkout của bảng Danh sách phòng (hộp thoại đơn, F-06-01), người dùng chọn mục "Hoàn tác Check-out" ở menu hành động; mục chỉ hiện khi phòng-đơn Checkout và `StatusDateSystem` bằng ngày hệ thống.
2. Hộp hoàn tác mở: nêu hậu quả, đối tượng (đơn, phòng-đơn, phòng, giờ Check-out); phòng-đơn còn giao dịch `ROOM_HOUR` hoặc `EAL_OUT` hiệu lực thì hiện thêm dòng nhắc tiền giờ (không chặn). Giao diện sinh MỘT `RequestId` cho ý định này.
3. Người dùng nhập Lý do (bắt buộc, tối đa 500 ký tự) rồi bấm Xác nhận hoàn tác; nút khoá khi Lý do trống hoặc đang xử lý.

**Máy chủ xử lý**
4. Máy chủ tra `RequestId` TRƯỚC khi so `ExpectedStatus`, `ExpectedDate` hay lấy khoá (đã Thành công thì trả kết quả cũ). Chạy GATE-12 theo thứ tự và dừng ở lỗi đầu tiên: (1) Checkout cùng ngày; (2) có lý do; (3) không có phòng-đơn Booked hoặc Checkin khác giữ phòng trong khoảng; (4) MOD-09 không chặn vì hoá đơn.
5. Mở TX-04 biến thể hoàn tác: khoá chia sẻ `TimeSystem`, khoá `Room` độc quyền, khoá `Reservation` độc quyền, rồi khoá `ReservationRoom` độc quyền; so sánh-rồi-ghi (`ExpectedStatus` 4, `ExpectedRoomId`, `ExpectedDate`); kiểm lại điều kiện (3) dưới khoá.
6. Hợp lệ: đổi sang Checkin; khôi phục `StatusDateSystem` từ `PrevStatusDateSystem` rồi đặt `PrevStatusDateSystem` về trống; đọc `PrevHousekeepingStatus` (mang vào EV-27) rồi đặt về trống; xoá `ActualCheckOutTime`; ghi `StatusChangedAt`; đồng bộ `ReservationRoomPrice.Status` về 3; tính lại `Reservation.Status`; giữ nguyên ngày trả; ghi nhật ký.
7. Phát EV-27: MOD-05 nhận đồng bộ trong cùng giao dịch và trả trạng thái buồng phòng về giá trị trước Check-out nếu chưa ai cập nhật sau đó; phần không đồng bộ (MOD-07 phục hồi hồ sơ khai báo) ghi vào hàng đợi sự kiện. MOD-05 lỗi thì hoàn tác không thành công.
8. Thành công: hộp đóng, toast, nạp lại hộp thoại đơn; phòng-đơn trở lại Check-in và có thể Check-out lại bằng F-06-07.

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-06-14-1 | Chức năng thuộc key K11 `UndoCheckOut` (`RR.Checkout` → `RR.Checkin`, quyền `Reservation/UndoCheckOut`, tác nhân `LE_TAN`): ghi hành động nhật ký quy trình `UndoCheckOut`. Hoàn tác là hành động nhạy cảm có mã `M06-F14-UNDO_CHECKOUT` (lý do bắt buộc, nhật ký trước và sau); vai trò được dùng mã này do core cấu hình sau, giai đoạn 1 luồng phẳng. Hoàn tác KHÔNG chạy theo lô. | 16_NEW_BusinessFlow §3 K11, A-19, BR-M06-150, CR-13, INV-27, D12 |
| R-06-14-2 | Mọi thao tác chỉ xử lý khách sạn đang mở: lệnh mang `HotelId`, máy chủ đối chiếu với bản ghi và từ chối khi sai (kể cả gọi thẳng API); mọi lệnh ghi dùng ngày hệ thống `TimeSystem.Date` của khách sạn (VW-01), không dùng ngày đồng hồ. | BR-M06-001, BR-M06-006, A-10 |
| R-06-14-3 | Điều kiện (1), kiểm đầu tiên (GATE-12): phòng-đơn đang Checkout và `StatusDateSystem` bằng ngày hệ thống hiện tại; khác ngày hoặc không còn Checkout thì chặn `ERR-STATE`. Sau khi ngày hệ thống đã đổi thì KHÔNG hoàn tác nữa: xử lý thay thế bằng điều chỉnh sau Check-out của MOD-08 (XF-22, K19). | BR-M06-147, BR-M06-005, GATE-12, XF-27 |
| R-06-14-4 | Điều kiện (2): lý do bắt buộc, tối đa 500 ký tự; máy chủ cắt khoảng trắng đầu cuối và coi chuỗi trống sau khi cắt là trống: từ chối "Lý do không được để trống" kể cả gọi thẳng không qua giao diện; giao diện khoá nút Xác nhận hoàn tác khi lý do trống. Lý do lưu ở nhật ký thao tác và EV-27, không có cột riêng. | BR-M06-147, BR-M06-215, BR-M06-150 |
| R-06-14-5 | Điều kiện (3): không có phòng-đơn Booked hoặc Checkin khác giữ phòng trong khoảng của phòng-đơn (INV-15, kể cả khoảng đệm CF-17); có thì chặn "Phòng [mã phòng] đã có phòng-đơn khác giữ (đơn [BookingReference]), không hoàn tác Check-out được." kèm `BookingReference` của đơn đang giữ phòng. **ĐỔI 2026-12-04 theo dev (Reservation decisions #107 mục 2):** «khoảng của phòng-đơn» = khoảng nó SẼ chiếm SAU hoàn tác (quay lại Checkin ⇒ luật quá hạn R-06-03-7): giờ trả dự kiến < giờ nghiệp vụ hiện tại (ngày hệ thống + giờ đồng hồ) ⇒ [giờ nhận, 0:00 sau ngày hệ thống) (nếu muộn hơn giờ trả + đệm), không thì [giờ nhận, giờ trả + đệm CF-17) — cả xem trước (GetUndoPrecheck) và lệnh. Ví dụ: A trả X 12:00, đã Check-out 10:00; B xếp vào phòng đó nhận 14:00 ⇒ hoàn tác lúc 13:00 bị chặn (A sẽ quá hạn, giữ phòng tới hết ngày X — trùng B), lúc 09:00 được. **Điều kiện (5) THÊM 2026-12-04 theo dev (#107 mục 3):** Tồn THẬT của loại phòng (loại của PHÒNG THẬT; chưa có phòng ⇒ loại đã đặt; thuê giờ không kiểm — #95.1) trên khoảng sẽ chiếm phải còn ≥ 1 (chính phòng-đơn đang Checkout nên không bị đếm hai lần); thiếu ⇒ `HET_PHONG` "Loại [tên] chỉ còn [n] phòng trống từ [dd/MM] đến [dd/MM]" (không field), KHÔNG ghi gì; kiểm sau (4), cả ở xem trước. (Cũ: khoảng = [giờ nhận, giờ trả dự kiến + đệm), không kiểm Tồn — giữ để đối chiếu.) | BR-M06-147, INV-15, AC-M06-226, VW-02 |
| R-06-14-6 | Điều kiện (4): MOD-09 đăng ký kiểm vào GATE-12; đơn có bill nằm trong hoá đơn còn hiệu lực thì chặn và MOD-06 hiện nguyên văn thông điệp kiểm tra trả (nêu thay thế hoặc huỷ hoá đơn trước). Hoá đơn thuộc MOD-09 (F-09-06, R-09-06-46). | BR-M06-147, GATE-12, AC-M06-227 |
| R-06-14-7 | Bốn điều kiện kiểm theo thứ tự (1), (2), (3), (4) và dừng ở lỗi đầu tiên, KHÔNG đổi gì. Một kiểm tra không trả kết quả (lỗi hoặc quá thời gian CF-12) là một vướng mức Chặn "Không kiểm tra được điều kiện của [module]". | BR-M06-147, LF-M06-01 |
| R-06-14-8 | Hoàn tác là MỘT giao dịch TX-04 biến thể hoàn tác theo LF-M06-02: khoá chia sẻ `TimeSystem`, khoá `Room` độc quyền (hàng phòng mà bộ xử lý EV-27 của MOD-05 ghi), khoá `Reservation` độc quyền rồi khoá `ReservationRoom` độc quyền; so sánh-rồi-ghi với `ExpectedStatus` 4, `ExpectedRoomId` và `ExpectedDate` (ngày hệ thống lúc mở hộp; BẮT BUỘC ở lệnh hoàn tác của MOD-06 dù hợp đồng chỉ đòi ở CMD-02 và dòng lô): lệch trạng thái hoặc phòng thì `ERR-STATE`, lệch ngày thì `ERR-DAY`, không đổi gì. Kiểm lại điều kiện (3) dưới khoá. Ghi tiền xen vào bị loại trừ bởi khoá `Reservation`. **ĐỔI 2026-12-04 theo dev (Reservation decisions #107 mục 3; thứ tự khoá A-146 / A-109):** lấy applock Tồn (`LockAvailabilityAsync`) SAU khoá `TimeSystem` + kiểm ngày và TRƯỚC khi đọc lịch phòng / Tồn và khoá `Room`, giữ tới commit; kiểm lại điều kiện (3) và (5) dưới khoá, `HET_PHONG` trả TRƯỚC lần ghi đầu. | BR-M06-148, BR-M06-008, BR-M06-007, A-109 |
| R-06-14-9 | Chốt cuối của điều kiện (3) là ràng buộc duy nhất một phòng một phòng-đơn Checkin (BR-M06-163): phòng-đơn được đưa về Checkin vào phòng đã có phòng-đơn Checkin khác thì cơ sở dữ liệu từ chối, MOD-06 trả `ERR-ROOM` và không đổi gì (thông điệp theo điều kiện (3) [AI đề xuất]). | BR-M06-148, BR-M06-163, INV-15, AC-M06-273 |
| R-06-14-10 | Dữ liệu ghi trong cùng giao dịch: `ReservationRoom.Status` từ 4 sang 3; `StatusDateSystem` khôi phục từ `PrevStatusDateSystem` rồi `PrevStatusDateSystem` về trống; `PrevHousekeepingStatus` đọc ra để mang vào EV-27 rồi về trống (A-81); `ActualCheckOutTime` xoá (trống); `StatusChangedAt` ghi giờ hoàn tác (thời điểm `Status` đổi gần nhất, OQ-M06-079); `ReservationRoomPrice.Status` đồng bộ về 3; `Reservation.Status` tính lại; `UpdatedDate`, `UpdatedUser` ghi người hoàn tác. | BR-M06-148, BR-M06-012, BR-M06-162, OQ-M06-079 |
| R-06-14-11 | **[SỬA 2026-12-11, dev duyệt sửa lỗi]** Hoàn tác KHÔI PHỤC ngày trả dự kiến và các đêm đã cắt như trước khi trả (rời sớm, ra trong ngày): các dòng giá `IsEffective` false do chính lần Check-out cắt được bật lại, `CheckOutTime` lấy ngày sau đêm cuối được bật (giữ giờ trả). Không còn dấu để khôi phục thì ngày trả = ngày nhận + 1 theo giờ trả chuẩn của khách sạn; KHÔNG BAO GIỜ trước hoặc bằng giờ nhận. Check-out chỉ cắt đêm còn hiệu lực (đêm đã bị cắt trước đó không bị đụng). Kiểm trùng phòng (GATE-01) và kho phòng chạy với ngày trả khôi phục. (Thay luật cũ «không khôi phục».) | dev duyệt 2026-12-11; Reservation decisions #159; thay BR-M06-151 / OQ-M06-030 ở phần khôi phục |
| R-06-14-12 | Sau hoàn tác đơn tính lại theo hàm SM-01: phòng-đơn này là Checkin nên đơn Checkin (thứ tự 1), kể cả khi trước đó đơn Checkout (thứ tự 4); các phòng-đơn nhóm Cuối khác của đơn giữ nguyên. Phòng-đơn Checkin có thể Check-out lại bằng F-06-07. | BR-M06-152, BR-M06-004, INV-11 |
| R-06-14-13 | Hoàn tác KHÔNG ĐƯỢC: áp cho phòng-đơn Checkout của ngày hệ thống khác; ghi hoặc huỷ giao dịch tiền (MOD-06 không ghi `Transaction`; giao dịch `ROOM_HOUR` và `EAL_OUT` của lần Check-out vừa hoàn tác vẫn hiệu lực); ghi `Room.HousekeepingStatus` (MOD-05 ghi khi nhận EV-27); đổi `CheckOutTime` dự kiến; xoá dòng nào. Folio của phòng-đơn mở sổ lại (MOD-08 tính theo nhóm của phòng-đơn, GAP-16), MOD-06 không ghi gì ở đó. | BR-M06-151, BR-M06-011, GAP-16, GAP-43 |
| R-06-14-14 | Nhắc tiền giờ khi hoàn tác Check-out thuê giờ: phòng-đơn còn giao dịch `ROOM_HOUR` hoặc `EAL_OUT` hiệu lực (cờ đọc qua VW-06) thì hộp hiện dòng nhắc, KHÔNG chặn: "Phòng-đơn đã ghi tiền giờ. Nếu khách ở thêm, hãy huỷ giao dịch tiền giờ ở màn Folio trước khi Check-out lại, nếu không giờ rời thực bị khoá bằng giờ ra đã tính tiền." Lý do: khi Check-out lại, giờ rời thực bị khoá bằng giờ ra đã dùng (`ChargedToTime` của giao dịch hiệu lực mới nhất). MOD-06 không huỷ giao dịch thay người dùng; phòng-đơn không có hai loại giao dịch đó thì không có dòng nhắc. | BR-M06-220, BR-M06-124, XF-10, AC-M06-416 |
| R-06-14-15 | EV-27 (Check-out được hoàn tác) mang mã phòng-đơn, `RoomId`, lý do, ngày hệ thống, `PrevHousekeepingStatus` (đọc từ `ReservationRoom.PrevHousekeepingStatus` do Check-out ghi, A-81) và `ActualCheckOutTime` của lần Check-out vừa bị hoàn tác (giá trị trước khi xoá). MOD-05 nhận ĐỒNG BỘ trong TX-04; MOD-07 phục hồi hồ sơ khai báo lưu trú (K44, không đồng bộ). Sự kiện nằm trong hàng đợi sự kiện cùng giao dịch hoàn tác. Phát qua outbox của lõi [chờ A-55]. | BR-M06-149, BR-M06-013, EV-27, CR-12, A-55 |
| R-06-14-16 | Bộ xử lý EV-27 của MOD-05 (K67, hệ thống) trả `HousekeepingStatus` về giá trị trước Check-out nếu `Room.HousekeepingUpdatedAt` không sau `ActualCheckOutTime` mà EV-27 mang (chưa ai cập nhật buồng phòng sau Check-out), và ghi lại `HousekeepingUpdatedAt` bằng đúng giá trị đó; đã có cập nhật sau Check-out thì giữ nguyên. MOD-05 lỗi thì hoàn tác KHÔNG thành công và phòng-đơn vẫn Checkout. | BR-M06-148, BR-M06-149, AC-M06-228, AC-M06-248, 16_NEW_BusinessFlow K67 |
| R-06-14-17 | Nhật ký ghi vào `adm.Log` của lõi cùng giao dịch với dữ liệu nghiệp vụ (A-67): MỘT dòng thao tác `UndoCheckOut` kèm lý do, người thực hiện, `HotelId` (`DepartmentId`) và ngày hệ thống; nhật ký đổi giá trị "trước và sau" MỘT dòng mỗi trường đổi, `Action` = "trường: cũ → mới" (`Status`: Checkout → Checkin; `StatusDateSystem`; `PrevStatusDateSystem`; `StatusChangedAt`; `ActualCheckOutTime`: [giờ] → trống; `ReservationRoomPrice.Status`; `Reservation.Status` nếu đổi), `ObjectType` / `ObjectId` = chức năng / phòng-đơn. Lõi từ chối ghi nhật ký thì giao dịch lùi [AI đề xuất, theo cách của F-11-02; chờ lõi xác nhận]. | BR-M06-150, BR-M06-010, A-67; thêm `StatusChangedAt` cho khớp R-06-14-10 [AI đề xuất, Q-73] |
| R-06-14-18 | Dữ liệu cá nhân (Q-62, A-67): nhật ký và EV-27 chỉ mang mã đơn, mã phòng-đơn, mã phòng, trạng thái, ngày giờ và lý do người dùng nhập; hệ thống KHÔNG tự chép họ tên, điện thoại, email người đặt hay số giấy tờ khách vào nhật ký. Lý do là văn bản tự do của người dùng: hộp nhắc "Không ghi số giấy tờ hay số điện thoại của khách" [AI đề xuất]. | [AI đề xuất], Q-62, A-67, BR-M06-018 |
| R-06-14-19 | Thông điệp `ERR-DAY` khi ngày hệ thống đổi giữa lúc mở hộp và lúc xác nhận: "Ngày hệ thống đã đổi từ [ngày cũ] sang [ngày mới]. Tải lại màn hình rồi làm lại." và không đổi gì; `ERR-STATE`: "Trạng thái đã thay đổi so với lúc bạn mở. Tải lại rồi làm lại." `ERR-DAY` không được lưu theo `RequestId`. | BR-M06-008, BR-M06-009, AC-M06-420 |
| R-06-14-20 | `RequestId` do giao diện sinh MỘT lần khi mở hộp, giữ khi bấm lại hoặc tải lại, chỉ sinh mới sau Thành công, sau `ERR-STATE` hoặc khi bắt đầu thao tác khác; máy chủ lưu (`HotelId`, `RequestId`, kết quả) chỉ với Thành công và `ERR-STATE`; `ERR-BUSY` và `ERR-DAY` KHÔNG lưu; gửi lại sau khi lần đầu đã commit trả kết quả lần đầu (`ERR-DUP`, không hiện lỗi). | BR-M06-007, DC-08, INV-19 |
| R-06-14-21 | Chờ khoá `TimeSystem` hoặc `Room` mà Đóng ngày, Mở lại ngày hoặc Sửa ngày đang giữ quá CF-31 (`Hotel.GateRunTimeoutSeconds`, mặc định 60) cộng 5 giây thì `ERR-BUSY` "Hệ thống đang đóng ngày, thử lại sau ít phút.": hộp giữ nguyên lý do đã nhập, không ghi gì, bấm lại được sau ít phút. | BR-M06-008, BR-M06-009 |
| R-06-14-22 | Điều kiện hiển thị: mục "Hoàn tác Check-out" ở menu dòng phòng-đơn chỉ hiện khi phòng-đơn Checkout và `StatusDateSystem` bằng ngày hệ thống; hộp thoại đơn ở chế độ chỉ xem (đơn không còn Booked hoặc Checkin) vẫn mở được mục này, là ngoại lệ duy nhất cùng mục hoàn tác Huỷ hoặc NoShow (F-06-15). | BR-M06-016, BR-M06-147, M06-F14-UNDO_CHECKOUT |
| R-06-14-23 | Hoàn tác mang `ExpectedDate` và `ExpectedStatus` của lúc mở hộp; phòng-đơn Checkin luôn có `RoomId` nên luôn có khoá `Room`. Phòng-đơn Checkout thuê ngày hay thuê giờ đều hoàn tác được trong cùng ngày; việc cắt ngày trả chỉ có ở rời sớm thuê ngày. | BR-M06-148, BR-M06-159 |
| R-06-14-24 | Cột kiểm toán: `ReservationRoom` và `Reservation` ghi `UpdatedDate`, `UpdatedUser` là người hoàn tác (để MOD-08 quy trách nhiệm qua VW-03), `CreatedDate`, `CreatedUser` không đổi; dữ liệu nạp ghi `CreatedUser` = 0. | A-59, BR-M06-162 |
| R-06-14-25 | MOD-06 chỉ đọc dữ liệu module khác qua khung nhìn (VW-01, VW-06, VW-07); KHÔNG ghi `Room`, `Transaction`, `Customer`, `RoomBlock`. `PrevHousekeepingStatus` của EV-27 đọc từ cột `ReservationRoom.PrevHousekeepingStatus` của MOD-06 (Check-out ghi, A-81), KHÔNG đọc VW-07 lúc hoàn tác vì khi đó phòng đã Dirty; MOD-06 vẫn KHÔNG ghi `Room`. | BR-M06-011, BR-M06-149 |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là mã theo hợp đồng (`ERR-*`) hoặc tên gợi ý [AI đề xuất]. Thông điệp theo SRS; câu không có ở SRS đánh dấu [AI đề xuất].

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| Phòng-đơn không còn Checkout hoặc `StatusDateSystem` khác ngày hệ thống | ERR-STATE | Chặn; "Trạng thái đã thay đổi so với lúc bạn mở. Tải lại rồi làm lại."; sau ngày đã đổi dùng điều chỉnh sau Check-out (MOD-08); giao diện sinh `RequestId` mới |
| Lý do trống hoặc toàn khoảng trắng | REASON_REQUIRED | "Lý do không được để trống"; khoá nút Xác nhận hoàn tác; máy chủ từ chối kể cả gọi thẳng API [AI đề xuất tên mã] |
| Lý do vượt 500 ký tự | LENGTH | "Lý do tối đa 500 ký tự" dưới ô, không ghi [AI đề xuất câu chữ] |
| Phòng đã có phòng-đơn Booked hoặc Checkin khác giữ (**ĐỔI 2026-12-04 theo dev, #107 mục 2:** trong khoảng SAU hoàn tác — quá hạn ⇒ tới hết ngày hệ thống, R-06-14-5) | GATE_BLOCKED | "Phòng [mã phòng] đã có phòng-đơn khác giữ (đơn [BookingReference]), không hoàn tác Check-out được."; không đổi gì |
| Đơn có bill nằm trong hoá đơn còn hiệu lực | GATE_BLOCKED | Nguyên văn thông điệp của MOD-09 (thay thế hoặc huỷ hoá đơn trước); không đổi gì |
| **THÊM 2026-12-04 theo dev (#107 mục 3):** loại phòng hết Tồn THẬT trên khoảng sẽ chiếm sau hoàn tác (R-06-14-5 điều kiện (5)) | HET_PHONG | "Loại [tên] chỉ còn [n] phòng trống từ [dd/MM] đến [dd/MM]"; không field; không đổi gì (kiểm dưới applock Tồn, trước lần ghi đầu); xem trước cũng báo |
| Kiểm tra của module khác không trả được kết quả | GATE_UNAVAILABLE | Tính là vướng mức Chặn: "Không kiểm tra được điều kiện của [module]" |
| Hai phiên cùng đưa phòng-đơn về Checkin vào một phòng (chốt cuối cơ sở dữ liệu) | ERR-ROOM | Không đổi gì; thông điệp như điều kiện (3) [AI đề xuất] |
| Ngày hệ thống đổi giữa lúc mở hộp và lúc xác nhận | ERR-DAY | "Ngày hệ thống đã đổi từ [ngày cũ] sang [ngày mới]. Tải lại màn hình rồi làm lại."; không lưu theo `RequestId` |
| Chờ khoá quá hạn khi Đóng ngày đang giữ khoá | ERR-BUSY | "Hệ thống đang đóng ngày, thử lại sau ít phút."; giữ lý do đã nhập; không lưu theo `RequestId` |
| MOD-05 lỗi khi xử lý EV-27 đồng bộ | EV27_SYNC_FAILED | Hoàn tác không thành công, phòng-đơn vẫn Checkout; thông báo lỗi chung [AI đề xuất tên mã] |
| Gửi lại cùng `RequestId` đã Thành công | ERR-DUP | Không hiện lỗi; trả kết quả lần đầu, không ghi lần hai |
| Khách sạn chưa có ngày hệ thống | NO_SYSTEM_DATE | "Khách sạn chưa có ngày hệ thống"; khoá lệnh [AI đề xuất tên mã] |
| Phòng-đơn không còn | NOT_FOUND | "Dữ liệu không tồn tại" |

## Phạm vi dữ liệu & quyền
- Lễ tân (và Quản lý, cùng mã `M06-F14-UNDO_CHECKOUT`) hoàn tác phòng-đơn của khách sạn đang mở; không thấy khách sạn khác (A-10).
- Quyền theo `Controller/Action` ở SSO (A-09), tên ở tệp luồng §3: K11 `Reservation/UndoCheckOut`. Mã truy vết SRS (không dùng làm tên quyền): M06-F14-UNDO_CHECKOUT. A-19: tách quyền riêng về sau theo CR-13.
- Hộp hoàn tác không hiện số giấy tờ hay họ tên khách; chỉ mã đơn, mã phòng-đơn, mã phòng, giờ.

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `ReservationRoom` | SELECT | `Id`, `ReservationId`, `HotelId`, `RoomTypeId`, `RoomId`, `Status`, `RentalType`, `CheckInTime`, `CheckOutTime`, `ActualCheckInTime`, `ActualCheckOutTime`, `StdCheckInTime`, `StdCheckOutTime`, `StatusDateSystem`, `PrevStatusDateSystem`, `StatusChangedAt` — phòng-đơn hoàn tác và phòng-đơn khác giữ cùng phòng trong khoảng chiếm (`RoomId`, `Status`, `CheckInTime`, `CheckOutTime`, `ReservationId`); đọc lại dưới khoá |
| `ReservationRoom` | UPDATE | `Status` (4 → 3), `StatusDateSystem` (khôi phục từ `PrevStatusDateSystem`), `PrevStatusDateSystem` (→ trống), `PrevHousekeepingStatus` (→ trống), `ActualCheckOutTime` (→ trống), `StatusChangedAt`, `UpdatedDate`, `UpdatedUser`; KHÔNG ghi `RoomId`, `CheckOutTime`, `ActualCheckInTime` |
| `Reservation` | SELECT / UPDATE | `Id`, `HotelId`, `BookingReference`, `Status` — UPDATE `Status` (tính lại theo INV-11), `UpdatedDate`, `UpdatedUser` |
| `ReservationRoomPrice` | UPDATE | `Status` (đồng bộ về 3 theo phòng-đơn); KHÔNG đổi `Price`, `IsEffective`, `Date`, `RoomId` |
| `Room` | SELECT | `Id`, `HotelId`, `Code`, `HousekeepingStatus`, `HousekeepingUpdatedAt` (qua VW-07) — khoá hàng độc quyền; KHÔNG ghi: MOD-05 ghi ba cột `Housekeeping*` khi nhận EV-27 trong cùng giao dịch |
| `Transaction` | SELECT | `ReservationId`, `UseReservationRoomId`, `BindingCode`, `ChargedToTime`, `Page`, `Total` — cờ giao dịch `ROOM_HOUR`, `EAL_OUT`, `EAL_IN` hiệu lực của phòng-đơn (VW-06); KHÔNG ghi và KHÔNG huỷ |
| `Hotel` | SELECT | `CleaningBufferMinutes` (CF-17), `GateCheckTimeoutSeconds` (CF-12), `GateRunTimeoutSeconds` (CF-31), `SettingCheckInTime`, `SettingCheckOutTime` (CF-07) |
| `TimeSystem` | SELECT | `Date` (VW-01) — `ExpectedDate`, khoá chia sẻ |
| `CommandRequest` | SELECT / INSERT | `HotelId`, `RequestId`, `ResultCode`, `ReasonCode`, `ResultJson`, `CreatedDate` — tra trước khi ghi, lưu kết quả Thành công và `ERR-STATE` |
| `adm.Log` (lõi) | INSERT do lõi | MỘT dòng thao tác `UndoCheckOut` kèm lý do và một dòng mỗi trường đổi "trường: cũ → mới" (A-67), cùng giao dịch |

Bảng hoá đơn (MOD-09, A-74) đã có ở `sql-table/` nhưng không khai ở `tables:` vì chức năng này không đọc trực tiếp: kiểm GATE-12 bill nằm trong hoá đơn còn hiệu lực do MOD-09 chạy (F-09-06, R-09-06-46). Sự kiện EV-27 phát qua outbox của lõi [chờ A-55] (phần đồng bộ cho MOD-05 nằm trong giao dịch); chưa có bảng `EventOutbox` ở PMS. Chức năng không dùng bảng lô (`BatchOperation`, `BatchOperationItem`): hoàn tác không chạy theo lô.

## Giao diện
[dev duyệt 2026-11-21] (Q-64, theo mặc định: chấp nhận các điểm đề xuất và điểm chung ở decisions.md; A-81) Căn cứ (D10): loại màn, cỡ hộp thoại, nút và thông báo lấy từ khung FE (`confirm` trong `fe-ui-catalog.yaml`; `ux/kinds/confirm.md`, mục "Cần ô nhập / nội dung giàu" và "Thứ tự thân hộp xác nhận tự dựng"; `form-dialog.md`); nút, ô và thông điệp lấy từ bảng Hành động và Trường dữ liệu của SRS (`04_F14`); dòng nhắc tiền giờ lấy nguyên văn BR-M06-220. **SRS chỉ mô tả bằng chữ, không có mockup**, nên bố cục chi tiết là thiết kế mới của AI. Hộp lõi `confirmWithNote` đã đọc (`platform/ui/dialogs/batch-confirm`): ghi chú tối đa 500 ký tự (khớp SRS), có `facts` (ct-info), `message` nhiều dòng, nút chính `primary` hoặc `danger`, có `action` giữ hộp khi lỗi; nhưng nhãn ô cứng "Ghi chú (bắt buộc)" và nút phụ cứng "Hủy" (SRS: ô Lý do, nút Huỷ), và dòng nhắc chỉ là chữ thường.

**Màn và luồng.** Điểm vào là mục "Hoàn tác Check-out" ở menu ⋮ của dòng phòng-đơn Checkout trong bảng Danh sách phòng của hộp thoại đơn (F-06-01); không có nút ở nơi khác (SRS chỉ nêu menu dòng). M1 Hộp hoàn tác Check-out (`confirm` tự dựng, `dialog-md`). Từ M1: Xác nhận thành công → đóng, toast, nạp lại hộp thoại đơn; lỗi → ở lại M1 giữ lý do; nút `Mở Folio` trong dòng nhắc tiền giờ điều hướng sang màn Folio của MOD-08 (F-08-01). Không có màn xem riêng (D11): thông tin hiện ngay trong hộp.

**M1 — Hộp hoàn tác Check-out (`dialog-md`).** Tiêu đề: "Hoàn tác Check-out phòng [mã phòng]?" (động từ + đối tượng). Thân theo thứ tự hậu quả → đối tượng → ô nhập → footer:
- (1) `g-note` tông cảnh báo, hậu quả: "Phòng-đơn trở về Check-in trong cùng ngày hệ thống. Ngày trả giữ như sau Check-out, các đêm đã cắt khi rời sớm KHÔNG được khôi phục. Giao dịch tiền phòng giờ đã ghi không bị huỷ; Folio của phòng-đơn mở sổ lại. Trạng thái buồng phòng được trả về giá trị trước Check-out nếu chưa ai cập nhật sau đó."
- (2) Đối tượng (`ct-info` bảng có viền, nhãn 96px): Đơn · Phòng-đơn · Phòng · Check-out lúc (dd/MM/yyyy HH:mm) · Ngày hệ thống · Ngày trả hiện tại.
- (3) Chỉ khi có `ROOM_HOUR` hoặc `EAL_OUT` hiệu lực: `g-note` tông cảnh báo với dòng nhắc nguyên văn BR-M06-220 và nút liên kết `Mở Folio`.
- (4) Chỉ khi có vướng chặn đã biết: `g-note` tông lỗi nêu nguyên văn thông điệp (phòng đã bị giữ, bill trong hoá đơn còn hiệu lực).
- (5) Ô **Lý do*** (nhiều dòng, tối đa 500 ký tự, đếm ký tự; ghi chú nổi "Không ghi số giấy tờ hay số điện thoại của khách").
- Footer: `Xác nhận hoàn tác` (chính; khoá khi Lý do trống hoặc toàn khoảng trắng, khi có vướng chặn đã biết hoặc đang xử lý, nút quay vòng khi chạy), `Huỷ` (đóng hộp, không đổi gì).
Trạng thái: nạp kiểm trước `g-skeleton`, lỗi nạp `g-error-state` + Thử lại. Lỗi khi xác nhận (`ERR-BUSY`, `ERR-ROOM`, chặn của GATE-12, MOD-05 lỗi) hiện `g-note` tông lỗi ở đầu thân, GIỮ lý do đã gõ, mở lại nút; `ERR-STATE` và `ERR-DAY` hiện câu của BR-M06-009 kèm nút `Tải lại` nạp lại hộp thoại đơn.

**Hình phác (M1).**
```
 M1 (md)  Hoàn tác Check-out phòng 301?                                    [x]
 [!] Phòng-đơn trở về Check-in trong cùng ngày hệ thống. Ngày trả giữ như sau
     Check-out ... Folio mở sổ lại ... Buồng phòng trả về giá trị trước Check-out.
 Đơn           BK-2026-00040          Phòng       301
 Check-out lúc 14/11/2026 11:50       Ngày hệ thống 14/11/2026
 [!] Phòng-đơn đã ghi tiền giờ. Nếu khách ở thêm, hãy huỷ giao dịch tiền giờ ở màn
     Folio trước khi Check-out lại ...                         [Mở Folio]
 Lý do*  [ Check-out nhầm phòng                                  ]   0/500
                                     [Huỷ] [Xác nhận hoàn tác]
```

**Điểm cần dev quyết** (đợt 3, Q-64)
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-06-14-1 | Hộp TỰ DỰNG theo `confirm.md` (hậu quả → đối tượng → ô nhập → footer lõi), `dialog-md`: giữ đúng nhãn "Lý do", nút "Xác nhận hoàn tác" và "Huỷ" của SRS, có `g-note` cho dòng nhắc và lỗi chặn, giữ lý do khi lỗi | `confirmWithNote` của lõi (ít việc nhất, đã có `action` giữ hộp khi lỗi): nhãn ô cứng "Ghi chú (bắt buộc)", nút "Hủy", dòng nhắc chỉ là chữ thường trong `message`, lỗi chặn qua toast; sửa tham số hoá ở lõi là việc của dev (chưa làm) |
| UI-06-14-2 | Mở hộp gọi truy vấn KIỂM TRƯỚC (chỉ đọc, không giữ khoá, không ghi `CommandRequest`) để hiện cờ tiền giờ và các vướng chặn đã biết; bấm Xác nhận máy chủ vẫn kiểm lại dưới khoá (BR-M06-148). SRS chỉ kiểm lúc bấm Xác nhận [AI đề xuất] | Không kiểm trước: người dùng gõ lý do rồi mới bị chặn; dòng nhắc tiền giờ vẫn cần cờ VW-06 nên vẫn phải đọc khi mở hộp |
| UI-06-14-3 | Dòng nhắc tiền giờ là `g-note` tông cảnh báo, KHÔNG chặn, kèm nút `Mở Folio` điều hướng sang MOD-08 [AI đề xuất nút; SRS chỉ nêu dòng nhắc] | Chỉ dòng chữ, không nút: người dùng tự tìm màn Folio |
| UI-06-14-4 | Mục menu chỉ hiện khi phòng-đơn Checkout và `StatusDateSystem` bằng ngày hệ thống (đúng SRS); qua ngày thì ẩn | Hiện khoá kèm gợi ý "Đã qua ngày hệ thống: dùng điều chỉnh sau Check-out (MOD-08)": dễ hiểu nhưng thêm trạng thái khoá |
| UI-06-14-5 | Chỉ có mục menu ở dòng phòng-đơn của hộp thoại đơn; KHÔNG có nút ở màn Folio hay sơ đồ phòng (MOD-05) vì SRS không nêu | Thêm lối tắt ở màn Folio của MOD-08 (nơi Check-out hay bấm nhầm): cần phối hợp chức năng MOD-08 |
| UI-06-14-6 | Thành công: toast "Đã hoàn tác Check-out phòng [mã]" và nạp lại hộp thoại đơn; KHÔNG tự mở Check-out lại hay sửa ngày trả | Thêm nút `Kéo dài ngày trả` (mở F-06-04) trong toast khi phòng-đơn đã rời sớm: tiện nhưng ngoài SRS |
| UI-06-14-7 | Ô Lý do một ô nhiều dòng, không có danh sách lý do mẫu | Thêm ô chọn lý do mẫu ("Check-out nhầm phòng"…): SRS không nêu, thêm danh mục |

> **dev 2026-12-03 (decisions #92 — thiết kế lại hộp vệ tinh nhóm A, `_contracts/modules/Reservation/ui-review-ve-tinh-A.md`):** Hộp hoàn tác Check-out (chung với F-06-10): «Trạng thái: Đã trả phòng → Đang ở», «Check-out lúc ‹dd/MM/yyyy HH:mm›»; nút «Hoàn tác Check-out» không tô nguy hiểm; chặn ⇒ «Mở Folio» + một nút «Tải lại». Khuôn chung nhóm A: thứ tự thân theo `confirm.md` của lõi (hậu quả → đối tượng → tiền → MỘT hộp cảnh báo gộp → ô nhập); MỘT nút chính tô đặc, bo pill, ghi đúng động từ + đối tượng; lỗi ô đỏ trên ô (nút chính chỉ khoá khi vướng không thuộc ô); không dòng lỗi xám ở đáy; ngày giờ `dd/MM/yyyy HH:mm` qua formatter lõi; không mã nội bộ phòng-đơn ở tiêu đề / bảng.

## Còn mở
- Giao diện: dev đã duyệt theo mặc định ngày 2026-11-21 (A-81), đợt 3; mọi điểm "chưa kiểm" là chưa thử qua gate.
- **OQ-M06-079 (SRS, mở):** `StatusChangedAt` sau hoàn tác Check-out (và hoàn tác Huỷ hoặc NoShow) ghi giờ hoàn tác hay giữ giá trị cũ; ảnh hưởng thời hạn CF-48 nếu sau đó hoàn tác Check-in. Mặc định SRS: ghi giờ hoàn tác (đúng nghĩa "đổi gần nhất"), thời hạn hoàn tác Check-in tính từ lần đổi trạng thái cuối (R-06-14-10).
- BR-M06-039 (hàm gán phòng) được SRS liệt kê "cùng áp dụng" nhưng điều kiện (3) của BR-M06-147 chỉ nêu phòng-đơn khác giữ phòng; chức năng KHÔNG kiểm khoá phòng, phòng ngừng sử dụng hay đổi loại khi hoàn tác Check-out (khách vốn đang ở phòng này; INV-15 ghi điều kiện khoá chỉ kiểm lúc tạo, gán, đổi, sửa ngày) [AI đề xuất]; GĐ 6 xác nhận.
- Thông điệp của `ERR-ROOM` ở chốt cuối (R-06-14-9) và tên mã `REASON_REQUIRED`, `EV27_SYNC_FAILED`, `NO_SYSTEM_DATE`, `Mở Folio` là [AI đề xuất]; SRS chỉ nêu trả `ERR-ROOM` và không đổi gì.
- `ExpectedDate` bắt buộc ở lệnh hoàn tác của MOD-06 dù hợp đồng chỉ đòi ở CMD-02 và dòng lô (SRS BR-M06-148): theo SRS.
- Kiểm trước khi mở hộp (UI-06-14-2) là [AI đề xuất]; SRS chỉ chạy GATE-12 khi bấm Xác nhận.
- Hoá đơn (MOD-09, F-09-06): nội dung và tên kiểm tra GATE-12 phía MOD-09 do chức năng của MOD-09 quy định; khi đổi thông điệp thì chức năng này hiện nguyên văn.
- Đã sửa theo soát chéo: nhật ký đổi giá trị (R-06-14-17) thêm `StatusChangedAt` cho khớp R-06-14-10 (A-67).
- **ĐỢT 3 (A-104): sau #31 Folio; không hiện thực ở đợt 1 của #28.**
