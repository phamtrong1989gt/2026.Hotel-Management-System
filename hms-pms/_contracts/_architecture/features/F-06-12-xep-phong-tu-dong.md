---
id: F-06-12
name: Xếp phòng tự động
module: ReservationStay
module_no: 6
actor: LE_TAN — Lễ tân
trang_thai: chot
ma: chua-sinh
sources: [16_NEW_BusinessFlow §2.1 §3 K04, doc/modules/MOD-06_dat-phong-luu-tru/04_F12_xep-phong-tu-dong.md, doc/modules/MOD-06_dat-phong-luu-tru/01_quy-tac-chung.md, doc/modules/MOD-06_dat-phong-luu-tru/05_du-lieu.md, doc/modules/MOD-06_dat-phong-luu-tru/07_nghiem-thu_F12.md, A-09, A-10, A-18, A-55, A-59, A-61, A-63, A-67, A-70, Q-63, DC-08, DC-13, DC-14, VW-19, XF-02, XF-26, TX-02, TX-16, GATE-01, EV-02, EV-26, INV-06, INV-15, OQ-M06-058]
tables:
  - sql-table/ReservationRoom.sql | doc-ghi
  - sql-table/ReservationRoomPrice.sql | doc-ghi
  - sql-table/Reservation.sql | chi-doc
  - sql-table/Room.sql | chi-doc
  - sql-table/Floor.sql | chi-doc
  - sql-table/Zone.sql | chi-doc
  - sql-table/RoomType.sql | chi-doc
  - sql-table/RoomBlock.sql | chi-doc
  - sql-table/RoomConnection.sql | chi-doc
  - sql-table/Hotel.sql | chi-doc
  - sql-table/TimeSystem.sql | chi-doc
  - sql-table/BatchOperation.sql | doc-ghi
  - sql-table/BatchOperationItem.sql | doc-ghi
  - sql-table/CommandRequest.sql | doc-ghi
enums: [EReservationRoomStatus, EBatchStatus, EBatchItemResult, EProcessLogAction]
open: []
---

# F-06-12 — Xếp phòng tự động

## Mục tiêu
Cho lễ tân xem gợi ý xếp phòng cho các phòng-đơn Booked còn thiếu phòng của MỘT đơn rồi áp dụng gợi ý bằng một lô, thay cho gán từng phòng-đơn. Gợi ý (VW-19) chỉ đọc, xác định (cùng đầu vào cho cùng kết quả) và KHÔNG giữ chỗ; áp dụng chạy qua khung lô của F-06-11, mỗi dòng gán phòng bằng hàm gán phòng của F-06-03.

Chức năng là đường **tự động** của một key ở luồng 1 (tệp luồng `16_NEW_BusinessFlow.md` mục 2.1 và §3), tác nhân Lễ tân (`LE_TAN`); đường thủ công của cùng key là F-06-03:

| Key | Tên | Hành động nhật ký | Trạng thái (từ → sang) | Quyền ở tệp luồng |
|---|---|---|---|---|
| **K04** | Xếp phòng (thủ công hoặc tự động) | `AssignRoom` | `RR.Booked` → giữ (không đổi trạng thái) | `Reservation/AssignRoom` |

Mỗi phòng-đơn Đã xử lý của lô là MỘT lần K04; việc tính gợi ý (VW-19) và hộp gợi ý là thao tác chỉ xem, không phải key. Xếp phòng không đổi `Status` nhưng là điều kiện bắt buộc của K05 Check-in (phải có `RoomId`, F-06-05).

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO, khách sạn đang mở (A-10); quyền theo `Controller/Action` ở SSO (A-09); luồng phẳng D12.
- Đơn có ít nhất một phòng-đơn `RR.Booked` chưa có `RoomId`; chưa có thì nút Gợi ý xếp phòng không hiện. Khách sạn có phòng đang Sử dụng cùng loại với phòng-đơn (không có thì phòng-đơn nằm trong danh sách còn thiếu phòng).
- Khách sạn đã có dòng `TimeSystem` (MOD-11, VW-01): thiếu thì lệnh áp dụng khoá "Khách sạn chưa có ngày hệ thống" (BR-M06-006).
- Hàm gán phòng của F-06-03 và khung lô của F-06-11 (bảng kết quả, Thử lại, Tiếp tục, tab nhật ký) dùng chung.

## Luồng chính
**Gợi ý** (M06-F12-SUGGEST)
1. Ở bảng Danh sách phòng của hộp thoại đơn (F-06-01), khi đơn có phòng-đơn Booked chưa gán phòng, nút `Gợi ý xếp phòng` hiện; bấm mở hộp gợi ý.
2. Máy chủ chạy VW-19 trên các phòng-đơn Booked chưa có `RoomId` của đơn (tối đa CF-10 dòng), sắp theo mã phòng-đơn tăng dần, và trả hai danh sách: các dòng (phòng-đơn, phòng gợi ý, nhãn "thông nhau") và các phòng-đơn còn thiếu phòng. Không ghi gì, không giữ chỗ.
3. Hộp hiện bảng gợi ý. Gợi ý rỗng (mọi phòng-đơn đều thiếu phòng): "Không còn phòng trống đúng loại và khoảng ngày", nút Áp dụng gợi ý khoá.
4. Người dùng có thể sửa tay một dòng sang phòng khác trong danh sách phòng trống của dòng đó; phòng-đơn nhóm Cuối hoặc Checkin không có trong gợi ý.

**Áp dụng** (M06-F12-APPLY)
5. Người dùng chọn các dòng gợi ý (mặc định chọn mọi dòng đã có phòng), bấm `Áp dụng gợi ý`: hộp xác nhận nêu số dòng.
6. Xác nhận: giao diện dùng `RequestId` của lô (sinh khi mở hộp, giữ khi bấm lại); máy chủ tra `RequestId`, tạo `BatchOperation` loại Xếp phòng tự động (Đang chạy) mang `RequestId`, `ExpectedDate` (ngày hệ thống lúc xác nhận) và mã đơn; mỗi phòng-đơn là một `BatchOperationItem`.
7. Chạy tuần tự theo mã phòng-đơn tăng dần, theo lô con CF-11, mỗi dòng một giao dịch TX-02 như F-06-03: khoá chia sẻ `TimeSystem`, khoá `Room`, khoá `ReservationRoom`; so `ExpectedStatus` 1 và `ExpectedRoomId` (trống) và `ExpectedDate`; kiểm hàm gán phòng dưới khoá (GATE-01, INV-15); ghi `RoomId` lên phòng-đơn và lên các dòng giá hiệu lực từ ngày hệ thống; ghi EV-02 mang `BatchId`; ghi nhật ký.
8. Dòng có phòng vừa bị phòng-đơn khác giữ nhận `ERR-ROOM` kèm `BookingReference` của đơn đang giữ và vào bảng kết quả; các dòng khác vẫn chạy. Kết thúc lô: phát EV-26, hiện bảng kết quả (Đã xử lý, Lỗi kèm mã). Phòng-đơn còn thiếu phòng giữ Booked chưa có phòng và hiện huy hiệu "Chưa gán phòng".
9. Dòng Lỗi Thử lại được, lô Dừng do `ERR-DAY` Tiếp tục được, theo khung lô của F-06-11.

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-06-12-1 | Chức năng thuộc key K04 `AssignRoom` (`RR.Booked` → giữ, quyền `Reservation/AssignRoom`, tác nhân `LE_TAN`) cùng F-06-03: mỗi phòng-đơn Đã xử lý của lô là một lần xếp phòng, KHÔNG đổi `ReservationRoom.Status` hay `Reservation.Status`, KHÔNG ghi `RoomMoveHistory`, KHÔNG ghi `Room` hay `StatusDateSystem`. Gợi ý và hộp gợi ý không phải key. | 16_NEW_BusinessFlow §3 K04, BR-M06-140, BR-M06-045, INV-06 |
| R-06-12-2 | Mọi thao tác chỉ xử lý khách sạn đang mở: `HotelId` của lệnh và truy vấn khớp `HotelId` của đơn, phòng-đơn và phòng; máy chủ từ chối khi sai (kể cả gọi thẳng API); phòng gợi ý phải cùng `HotelId` và cùng `RoomTypeId` với phòng-đơn. | BR-M06-001, BR-M06-002, INV-16, A-10 |
| R-06-12-3 | VW-19 chỉ đọc và KHÔNG ghi gì; thuật toán xác định (cùng đầu vào cho cùng kết quả) và chạy trong MỘT đơn đang mở: KHÔNG có xếp phòng cho nhiều đơn hay cho mọi đơn đến hôm nay. VW-19 là khung nhìn của chính MOD-06 (không công bố cho module khác). | BR-M06-138, VW-19 |
| R-06-12-4 | Đầu vào VW-19: `HotelId`, `ReservationId` và tập phòng-đơn Booked chưa có `RoomId` của đơn, tối đa CF-10 dòng, sắp theo mã phòng-đơn tăng dần (gọi là P). Phòng-đơn nhóm Cuối và Checkin không có trong P. | BR-M06-138, BR-M06-140 |
| R-06-12-5 | Tập phòng ứng viên C(p) của phòng-đơn p là các phòng cùng `RoomTypeId` với p, thoả hàm gán phòng (F-06-03): trống trong khoảng chiếm [`CheckInTime`, `CheckOutTime`) kể cả khoảng đệm CF-17 (không có phòng-đơn Booked hoặc Checkin khác giao), không bị khoá hiệu lực giao khoảng (đọc `EffectiveFrom`, `EffectiveTo` qua VW-07), `Room.Status` true, và chưa được gợi ý cho phòng-đơn khác trong lần tính. Mỗi phòng-đơn luôn đòi ĐÚNG loại phòng của mình, kể cả khi ghép cặp thông nhau khác loại. | BR-M06-138, BR-M06-039, BR-M06-037, BR-M06-038 |
| R-06-12-6 | Ghép cặp thông nhau: nếu P có từ 2 phòng-đơn thì ghép theo cặp liền nhau trong P (thứ 1 với thứ 2, thứ 3 với thứ 4, tiếp tục); với mỗi cặp (p, q) duyệt các phòng a thuộc C(p) theo `Floor.Order`, `Room.Order`, mã phòng tăng dần và chọn a đầu tiên có phòng thông nhau b (bảng `RoomConnection`) thuộc C(q); tìm được thì gợi ý a cho p và b cho q kèm nhãn "thông nhau". Không cần `Reservation.IsVisitors`, không cần hai phòng-đơn cùng loại. | BR-M06-138, BR-M06-041, AC-M06-214, AC-M06-342, AC-M06-344 |
| R-06-12-7 | Không tìm được cặp thông nhau thì cả hai phòng-đơn của cặp xuống bước tiếp; phòng-đơn lẻ cuối (P có số lẻ) cũng xuống bước tiếp. Phòng-đơn còn lại, theo thứ tự P, nhận phòng đầu tiên của C(p) sắp theo `Floor.Order`, rồi `Room.Order`, rồi mã phòng tăng dần; C(p) rỗng thì phòng-đơn nằm trong danh sách còn thiếu phòng. | BR-M06-138, AC-M06-343 |
| R-06-12-8 | Một phòng chỉ được gợi ý cho MỘT phòng-đơn trong cùng lần tính; kết quả trả danh sách (phòng-đơn, phòng gợi ý, nhãn "thông nhau") và danh sách phòng-đơn còn thiếu phòng vì không còn phòng trống. | BR-M06-138 |
| R-06-12-9 | Giới hạn đã biết của thuật toán (D91): chọn phòng đầu tiên cho từng phòng-đơn theo mã tăng dần và không thử xếp lại, nên có thể báo thiếu phòng dù còn cách xếp hợp lệ (ví dụ P1 cần 3 đêm nhận 501 làm P2 cần 5 đêm hết phòng, trong khi P1 vào 502 và P2 vào 501 là hợp lệ). Cách xử lý ở giai đoạn 1: lễ tân sửa tay dòng P1 sang 502 rồi gán P2 vào 501 bằng F-06-03; hệ thống KHÔNG tự xếp lại và KHÔNG đổi thứ tự xử lý. Thuật toán ghép cực đại để giai đoạn sau (OQ-M06-058). | BR-M06-205, OQ-M06-058, AC-M06-373 |
| R-06-12-10 | Gợi ý KHÔNG giữ chỗ: giữa lúc xem gợi ý và lúc áp dụng phòng có thể bị đơn khác giữ; lúc áp dụng mỗi dòng kiểm lại hàm gán phòng dưới khoá, nên kết quả gợi ý chỉ để tham khảo. | BR-M06-138, BR-M06-139 |
| R-06-12-11 | Người dùng sửa tay một dòng gợi ý sang phòng khác trong danh sách phòng trống của dòng (cùng thứ tự `Floor.Order`, `Room.Order`, mã; phòng có phòng thông nhau trống đứng đầu kèm nhãn "thông nhau" khi đơn có từ 2 phòng-đơn) trước khi áp dụng; một phòng chỉ chọn cho một dòng, chọn trùng với dòng khác thì từ chối [AI đề xuất]. Nhãn "thông nhau" của dòng bị sửa tay tính lại theo phòng mới [AI đề xuất]. | BR-M06-140, BR-M06-041 |
| R-06-12-12 | Áp dụng gợi ý chạy bằng lô loại Xếp phòng tự động theo F-06-11: mỗi dòng là MỘT phòng-đơn và chạy TX-02 như gán phòng (BR-M06-042), ghi EV-02 mang `BatchId`; lô kết thúc phát EV-26. Lô thuộc một đơn nên số dòng không vượt CF-10 (vượt thì `ERR-LIMIT`). Phát sự kiện qua outbox của lõi [chờ A-55]. | BR-M06-139, BR-M06-128, XF-26, TX-02, TX-16, EV-02, EV-26, A-55 |
| R-06-12-13 | Mỗi dòng mang `ExpectedStatus` 1 (Booked), `ExpectedRoomId` trống (phòng lúc đọc) và `ExpectedDate` (ngày hệ thống lúc xác nhận); đọc lại dưới khoá, lệch trạng thái hoặc đã có phòng (ví dụ lễ tân gán tay xen vào) thì `ERR-STATE`, lệch ngày hệ thống thì `ERR-DAY` và lô dừng, không đổi gì ở dòng đó. | BR-M06-139, BR-M06-042, BR-M06-008 |
| R-06-12-14 | Dòng có phòng vừa bị phòng-đơn khác giữ trong khoảng chiếm (INV-15, kể cả CF-17) nhận `ERR-ROOM` với thông điệp nêu `BookingReference` của đơn đang giữ phòng và vào bảng kết quả; các dòng khác vẫn chạy (một dòng lỗi KHÔNG hoàn lại dòng khác). Hai phiên cùng áp dụng cùng một phòng thì đúng MỘT phòng-đơn được gán (khoá `Room`). | BR-M06-139, BR-M06-042, BR-M06-131, INV-15 |
| R-06-12-15 | Mỗi dòng Đã xử lý ghi `ReservationRoom.RoomId` kèm `UpdatedDate`, `UpdatedUser` và đặt `RoomId` của các dòng `ReservationRoomPrice` hiệu lực có `Date` không nhỏ hơn ngày hệ thống; dòng giá của đêm trước ngày hệ thống GIỮ NGUYÊN (INV-01) và KHÔNG đổi `Price`, `Status`, `IsEffective` của dòng giá. | BR-M06-042, BR-M06-162, INV-01 |
| R-06-12-16 | Phòng-đơn còn thiếu phòng sau khi áp dụng, hoặc nhận `ERR-ROOM`, giữ nguyên Booked chưa có phòng và hiện huy hiệu "Chưa gán phòng" ở bảng Danh sách phòng; chức năng KHÔNG đổi `Status` của phòng-đơn hay của đơn. | BR-M06-140, BR-M06-017 |
| R-06-12-17 | Điều kiện hiển thị: nút Gợi ý xếp phòng chỉ hiện khi đơn có phòng-đơn Booked chưa có `RoomId`; hộp thoại đơn ở trạng thái chỉ xem (đơn không còn Booked hoặc Checkin) thì nút khoá. Áp dụng khoá khi chưa chọn dòng gợi ý nào hoặc đang xử lý. | BR-M06-140, BR-M06-016 |
| R-06-12-18 | Lô dùng đúng khung của F-06-11: `RequestId` sinh một lần cho ý định và chỉ sinh mới sau Thành công, `ERR-STATE` hoặc thao tác khác; khoá con của dòng là (`BatchId`, số thứ tự dòng); mỗi dòng một giao dịch; Thử lại là lệnh mới chỉ chạy dòng Lỗi trong chính `BatchOperation`; Tiếp tục sau `ERR-DAY` chỉ chạy dòng chưa có kết quả; `ERR-BUSY` là Lỗi Thử lại được, không dừng lô. | BR-M06-007, BR-M06-131, BR-M06-133, DC-08, DC-13 |
| R-06-12-19 | Kết quả mỗi dòng ghi vào `BatchOperationItem` (`TargetId` = mã phòng-đơn): Đã xử lý, hoặc Lỗi kèm mã (`ERR-ROOM`, `ERR-STATE`, `ERR-BUSY`, `ERR-LIMIT`); lô Hoàn tất khi không còn dòng Lỗi hoặc Chưa xử lý, Hoàn tất có lỗi khi còn ít nhất một dòng Lỗi, Dừng do `ERR-DAY` khi ngày hệ thống lệch. Mỗi lần lô kết thúc, kể cả sau Thử lại, phát một EV-26 mới sau cùng, sau mọi EV-02. | BR-M06-132, BR-M06-134, SM-09, EV-26 |
| R-06-12-20 | Nhật ký ghi vào `adm.Log` của lõi cùng giao dịch với dữ liệu nghiệp vụ (A-67): mỗi lần gán MỘT dòng thao tác `AssignRoom` kèm dòng đổi giá trị "RoomId: (trống) → [mã phòng]" (một dòng mỗi trường đổi, `ObjectType` / `ObjectId` = chức năng / phòng-đơn, `DepartmentId` = khách sạn), cùng MỘT dòng nhật ký cho cả lô kèm số dòng theo kết quả; mỗi lần đổi `RoomId` của dòng giá cũng ghi nhật ký vì bảng giá không có cột người sửa (INV-21). Nhật ký không chứa dữ liệu cá nhân của khách (họ tên, số giấy tờ, điện thoại, email): chỉ mã đơn, mã phòng-đơn, mã phòng. | BR-M06-010, BR-M06-134, A-67, Q-62 |
| R-06-12-21 | Chức năng KHÔNG được ghi `Room` (kể cả `HousekeepingStatus`), `RoomBlock`, `Customer`, `Transaction`; MOD-06 đọc dữ liệu module khác chỉ qua khung nhìn (VW-01, VW-07). Lệnh ghi duy nhất của chức năng là gán `RoomId` trong TX-02 của từng dòng. | BR-M06-011, BR-M06-045 |
| R-06-12-22 | Gợi ý và áp dụng đọc và kiểm theo khoảng chiếm tính theo phút (ngày nhận và ngày trả ghép giờ chuẩn của phòng-đơn) cộng khoảng đệm CF-17 sau thời điểm trả của phòng-đơn đứng trước; phòng-đơn nhóm Cuối KHÔNG giữ lịch. | BR-M06-038, INV-15, SM-01 |
| R-06-12-23 | Cột kiểm toán: `ReservationRoom.UpdatedDate`, `UpdatedUser` tự điền ở mỗi lần gán (người chạy lô), `CreatedDate`, `CreatedUser` không đổi; `BatchOperation` ghi `CreatedDate`, `CreatedUser` lúc xác nhận; dữ liệu nạp ghi `CreatedUser` = 0. | A-59, BR-M06-162 |
| R-06-12-24 | Quyền: mã truy vết SRS `M06-F12-SUGGEST` (xem gợi ý) và `M06-F12-APPLY` (áp dụng); mỗi dòng của lô PHẢI được phép theo mã hành động của gán phòng đơn lẻ (`M06-F03-ASSIGN`); Thử lại và Tiếp tục dùng `M06-F11-RETRY`, `M06-F11-RESUME` của khung lô. Giai đoạn 1 luồng phẳng: vai trò quản trị có tất cả quyền. | BR-M06-135, BR-M06-133, CR-04, CR-13, A-09, D12 |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là mã theo hợp đồng (`ERR-*`) hoặc tên gợi ý [AI đề xuất]. Thông điệp theo SRS; câu không có ở SRS đánh dấu [AI đề xuất].

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| Đơn không có phòng-đơn Booked chưa gán phòng | NO_CANDIDATE | Nút Gợi ý xếp phòng không hiện; gọi thẳng API thì từ chối, không ghi [AI đề xuất tên mã] |
| Không còn phòng trống đúng loại và khoảng ngày cho mọi phòng-đơn | (gợi ý rỗng) | "Không còn phòng trống đúng loại và khoảng ngày"; Áp dụng gợi ý khoá |
| Một số phòng-đơn không còn phòng trống | (danh sách còn thiếu phòng) | Các phòng-đơn đó nằm ở danh sách còn thiếu phòng; vẫn áp dụng được các dòng còn lại; sau áp dụng giữ "Chưa gán phòng" |
| Chọn trùng một phòng cho hai dòng khi sửa tay | ROOM_DUPLICATE | Ô báo "Phòng [mã] đã chọn cho phòng-đơn khác trong gợi ý"; khoá Áp dụng tới khi sửa [AI đề xuất] |
| Phòng vừa bị phòng-đơn khác giữ lúc áp dụng | ERR-ROOM | Dòng Lỗi: "Phòng vừa được giữ bởi đơn khác. Chọn phòng khác." kèm `BookingReference` của đơn đang giữ; các dòng khác vẫn chạy |
| Phòng-đơn đã đổi trạng thái hoặc đã có phòng so với lúc mở | ERR-STATE | Dòng Lỗi: "Trạng thái đã thay đổi so với lúc bạn mở. Tải lại rồi làm lại."; giao diện sinh `RequestId` mới |
| Ngày hệ thống đổi giữa chừng | ERR-DAY | Lô Dừng do `ERR-DAY`; dòng chưa chạy "Chưa xử lý (ERR-DAY)"; Tiếp tục sau khi xác nhận ngày mới; không lưu theo `RequestId` |
| Chờ khoá `Room` quá hạn khi Đóng ngày đang giữ khoá | ERR-BUSY | "Hệ thống đang đóng ngày, thử lại sau ít phút."; dòng Lỗi Thử lại được, không dừng lô |
| Số dòng áp dụng vượt CF-10 | ERR-LIMIT | Thông điệp của BR-M06-009; không tạo lô |
| Gửi lại cùng `RequestId` đã Thành công | ERR-DUP | Không hiện lỗi; trả bảng kết quả lần đầu, không ghi lần hai |
| Khách sạn chưa có ngày hệ thống | NO_SYSTEM_DATE | "Khách sạn chưa có ngày hệ thống"; khoá Áp dụng [AI đề xuất tên mã] |
| Phòng được chọn không cùng khách sạn, khác loại, đã ngừng sử dụng hoặc bị khoá | REF_INVALID | Từ chối ở máy chủ với thông điệp của hàm gán phòng ("Phòng không thuộc khách sạn này", "Phòng [mã phòng] đã ngừng sử dụng", "Phòng [mã phòng] không cùng loại với phòng-đơn", "Phòng [mã phòng] đang [lý do] trong khoảng [ngày nhận] đến [ngày trả]"); dòng Lỗi |
| Đơn hoặc phòng-đơn không còn | NOT_FOUND | "Dữ liệu không tồn tại" |

## Phạm vi dữ liệu & quyền
- Lễ tân thấy và áp dụng gợi ý cho đơn của khách sạn đang mở; không thấy khách sạn khác (A-10); `HotelId` lệnh khác `HotelId` bản ghi bị từ chối.
- Quyền theo `Controller/Action` ở SSO (A-09), tên ở tệp luồng §3: K04 `Reservation/AssignRoom` (mỗi dòng áp dụng); xem gợi ý là thao tác chỉ xem, không phải key (tên `Reservation/SuggestRooms` [AI đề xuất]). Mã truy vết SRS (không dùng làm tên quyền): M06-F12-SUGGEST, M06-F12-APPLY.
- Tiếp tục kế thừa quyền chạy lô của F-06-11 (CR-13); Thử lại dùng mã `M06-F11-RETRY`.
- Hộp gợi ý không hiện số giấy tờ hay họ tên khách; chỉ mã đơn, mã phòng-đơn, loại phòng, ngày và mã phòng.

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `ReservationRoom` | SELECT | `Id`, `ReservationId`, `HotelId`, `RoomTypeId`, `RoomId`, `Status`, `CheckInTime`, `CheckOutTime`, `StdCheckInTime`, `StdCheckOutTime` — phòng-đơn Booked chưa có phòng của đơn (đầu vào VW-19) và các phòng-đơn Booked, Checkin khác giữ phòng trong khoảng chiếm; đọc lại dưới khoá lúc áp dụng |
| `ReservationRoom` | UPDATE | `RoomId`, `UpdatedDate`, `UpdatedUser`; KHÔNG ghi `Status`, `StatusDateSystem`, `PrevStatusDateSystem`, `StatusChangedAt` |
| `ReservationRoomPrice` | UPDATE | `RoomId` — các dòng giá hiệu lực có `Date` không nhỏ hơn ngày hệ thống; KHÔNG đổi `Price`, `Status`, `IsEffective` |
| `Reservation` | SELECT | `Id`, `HotelId`, `BookingReference`, `Status` — nhãn đơn, đơn đang mở; KHÔNG ghi |
| `Room` | SELECT | `Id`, `HotelId`, `ZoneId`, `FloorId`, `RoomTypeId`, `Code`, `Order`, `Status` — ứng viên C(p), khoá hàng `Room` khi áp dụng; KHÔNG ghi |
| `Floor` | SELECT | `Id`, `Order` — thứ tự duyệt phòng |
| `Zone` | SELECT | `Id`, `Type`, `Status` — chỉ phòng của khu vực loại `Hotel` đang Sử dụng |
| `RoomType` | SELECT | `Id`, `Code`, `Name`, `Status` — nhãn loại phòng ở bảng gợi ý |
| `RoomBlock` | SELECT | `RoomId`, `Type`, `StartDate`, `PlannedEndDate`, `ActualEndDate` — khoá hiệu lực (qua VW-07: `EffectiveFrom`, `EffectiveTo`) |
| `RoomConnection` | SELECT | `RoomId`, `ConnectedRoomId` — ghép cặp phòng thông nhau |
| `Hotel` | SELECT | `MaxRoomsPerReservation` (CF-10), `BatchChunkSize` (CF-11), `CleaningBufferMinutes` (CF-17), `GateRunTimeoutSeconds` (CF-31), `SettingCheckInTime`, `SettingCheckOutTime` (CF-07) |
| `TimeSystem` | SELECT | `Date` (VW-01) — `ExpectedDate`, khoá chia sẻ |
| `BatchOperation` | INSERT / UPDATE | `HotelId`, `OperationType`, `Status`, `RequestId`, `ExpectedDate`, `AcknowledgedWarnings`, `CreatedDate`, `CreatedUser`, `UpdatedDate`, `UpdatedUser`; **cột cần thêm bằng script migration khi sinh mã (CR-01, Q-63)**: `ReservationId int NULL` (đơn của lô, dùng chung với F-06-11) |
| `BatchOperationItem` | INSERT / UPDATE | `BatchId`, `ItemNo`, `TargetId` (= `ReservationRoomId`), `Result`, `ResultCode`; **cột cần thêm bằng script migration khi sinh mã (CR-01)**, do AI đề xuất, cùng danh sách cột đề xuất với F-06-11 (mục Tác động bảng): `HotelId int NOT NULL` (BR-M06-201 nói dòng lưu `HotelId`); `ItemParamsJson nvarchar(1000) NULL` là MỘT cột dùng chung nhưng nghĩa theo `OperationType`: ở F-06-11 là tham số của dòng Thêm nhiều phòng (loại phòng, ngày nhận, ngày trả, số khách, bữa sáng), ở chức năng này là `RoomId` phòng được chọn của dòng (để Thử lại); `ResultDetail nvarchar(500) NULL` (`BookingReference` của đơn đang giữ phòng ở dòng `ERR-ROOM`); chức năng này luôn có `TargetId` nên không cần đổi `TargetId` sang cho phép NULL (việc đó là của dòng Thêm nhiều phòng ở F-06-11) [AI đề xuất, Q-73] |
| `CommandRequest` | SELECT / INSERT | `HotelId`, `RequestId`, `ResultCode`, `ReasonCode`, `ResultJson`, `CreatedDate` — tra `RequestId` của lô trước khi chạy, lưu kết quả Thành công và `ERR-STATE` |
| `adm.Log` (lõi) | INSERT do lõi | một dòng thao tác `AssignRoom` và một dòng đổi giá trị `RoomId` mỗi lần gán, một dòng cho cả lô (A-67) |

Chức năng không đụng tới bảng nào của ca (MOD-10), hoá đơn (MOD-09), kho, khiếu nại, thông báo; các bảng đó đã có ở `sql-table/` (A-72, A-74) và không khai ở `tables:`. Sự kiện EV-02 (mỗi phòng đã gán) và EV-26 (mỗi lần lô kết thúc) phát qua outbox của lõi [chờ A-55]; chưa có bảng `EventOutbox` ở PMS. VW-02, VW-03 (MOD-05 làm mới sơ đồ phòng) đọc lại từ `ReservationRoom` sau khi gán.

## Giao diện
[dev duyệt 2026-11-21] (Q-64, theo mặc định: chấp nhận các điểm đề xuất và điểm chung ở decisions.md; A-81) Căn cứ (D10): loại màn, cỡ hộp thoại, nút và thông báo lấy từ khung FE (`form-dialog`, `confirm` trong `fe-ui-catalog.yaml`; `ux/kinds/form-dialog.md`, `confirm.md`); tên cột, ô và nút lấy từ bảng Trường dữ liệu và Hành động của SRS (`04_F12`), thông điệp lấy từ SRS. **SRS chỉ mô tả bằng chữ, không có mockup**, nên bố cục chi tiết là thiết kế mới của AI. Bảng kết quả sau khi áp dụng dùng đúng bảng kết quả của hộp lô F-06-11 (Thử lại, Tiếp tục, tab nhật ký); điểm khung FE chưa có tiền lệ là ô chọn phòng ngay trong dòng bảng của hộp `form-dialog` (chưa kiểm cách dựng ô chọn trong ô lưới; phương án thay thế ở UI-06-12-2).

**Màn và luồng.** Điểm vào: nút `Gợi ý xếp phòng` ở thanh hành động bảng Danh sách phòng của hộp thoại đơn (F-06-01), cạnh `Thao tác hàng loạt` của F-06-11, hiện kèm số phòng-đơn chưa có phòng. M1 Hộp gợi ý xếp phòng (`form-dialog`, `dialog-xl`) có hai trạng thái: 1 Gợi ý › 2 Kết quả. Từ trạng thái 1: bấm `Áp dụng gợi ý` → M2 Xác nhận (`confirm`, `dialog-sm`) → chạy lô → trạng thái 2. Từ dòng Lỗi hoặc dòng thiếu phòng: nút `Xếp phòng tay` mở hộp xếp phòng của F-06-03 chồng lên (không đóng M1). Không có màn xem riêng (D11): gợi ý là một bảng trong hộp.

**M1 — Hộp gợi ý xếp phòng (`dialog-xl`).** Đầu hộp: "Gợi ý xếp phòng — đơn [BookingReference]". Dải chỉ đọc: "Phòng-đơn chưa có phòng N · Gợi ý được M · Còn thiếu phòng K".
- *Trạng thái 1 — Gợi ý.* Bảng (≤ 8 cột): ô chọn · STT · Phòng-đơn (mã) · Loại phòng · Ngày nhận → ngày trả · Phòng gợi ý (ô chọn có tìm; danh sách phòng trống của dòng theo thứ tự tầng, thứ tự, mã; phòng có phòng thông nhau trống đứng đầu kèm biểu tượng móc xích) · Thông nhau (pill "thông nhau" khi gợi ý theo cặp; hai dòng của một cặp có cùng nền) · Ghi chú (huy hiệu "Thiếu phòng" ở dòng không còn phòng; dòng này ô chọn khoá, ô Phòng gợi ý trống kèm "Không còn phòng trống đúng loại và khoảng ngày"). Chân bảng khi có dòng thiếu phòng: "Gợi ý có thể báo thiếu phòng dù còn cách xếp khác; hãy sửa tay một dòng rồi gán phòng còn thiếu" (R-06-12-9). Nút: `Làm mới gợi ý` (chạy lại VW-19, mất các chỉnh tay), `Áp dụng gợi ý (N)` (chính; khoá khi chưa chọn dòng, khi chọn trùng phòng hoặc đang xử lý), `Đóng`. Gợi ý rỗng: câu "Không còn phòng trống đúng loại và khoảng ngày", Áp dụng khoá.
- *Trạng thái 2 — Kết quả.* Thanh tiến độ khi chạy lâu; dải "Đã xử lý N · Lỗi N"; bảng: STT · Phòng-đơn · Phòng · Kết quả (pill) · Mã · Lý do (dòng `ERR-ROOM` nêu "Phòng [mã] vừa được đơn [BookingReference] giữ"). Nút: `Gợi ý lại` (quay về trạng thái 1, chạy lại VW-19 cho các phòng-đơn còn chưa có phòng), `Thử lại N dòng lỗi` (khung lô, cùng phòng), `Xếp phòng tay` ở dòng Lỗi hoặc thiếu phòng, `Đóng` (chính).

**M2 — Xác nhận (`confirm`, `dialog-sm`).** Tiêu đề "Gán [N] phòng cho đơn [BookingReference]?"; câu hậu quả "Mỗi phòng-đơn nhận phòng đã chọn và vẫn ở trạng thái Booked. Phòng chưa được giữ chỗ cho tới lúc này: phòng-đơn nào bị đơn khác giữ trước sẽ báo lỗi, các phòng-đơn khác vẫn được gán."; nút `Gán N phòng` (chính, không phải nút nguy hiểm) / `Huỷ`.

**Hình phác (M1).**
```
 M1 (xl)  Gợi ý xếp phòng — đơn BK-2026-00600                      [Làm mới gợi ý]
 Phòng-đơn chưa có phòng 4 · Gợi ý được 3 · Còn thiếu phòng 1
 [x] STT Phòng-đơn Loại    Ngày            Phòng gợi ý   Thông nhau
 [x]  1  RR-1201   Deluxe  16/11 → 19/11   [ 501      v ] thông nhau
 [x]  2  RR-1202   Deluxe  16/11 → 19/11   [ 502      v ] thông nhau
 [x]  3  RR-1203   Deluxe  16/11 → 19/11   [ 503      v ]
 [ ]  4  RR-1204   Deluxe  16/11 → 21/11   —  Thiếu phòng: không còn phòng trống
 Gợi ý có thể báo thiếu phòng dù còn cách xếp khác; hãy sửa tay một dòng ...
                                                  [Đóng] [Áp dụng gợi ý (3)]
```

**Điểm cần dev quyết** (đợt 3, Q-64)
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-06-12-1 | Gợi ý và áp dụng nằm trong MỘT hộp `form-dialog` `dialog-xl` hai trạng thái (Gợi ý › Kết quả): gợi ý chính là bước xem trước, không có cổng và không có cảnh báo gộp nên không cần trạng thái xem trước riêng của hộp lô | Mở hộp lô F-06-11 (ba trạng thái) với loại Xếp phòng tự động: dùng đúng một hộp lô nhưng thêm một bước Xem trước thừa |
| UI-06-12-2 | Sửa tay một dòng bằng ô chọn phòng (có tìm) ngay trong ô "Phòng gợi ý" của dòng (danh sách phòng trống theo BR-M06-041); chưa kiểm cách dựng ô chọn trong ô lưới của khung | Nút `Sửa` ở mỗi dòng mở một hộp con `form-dialog` `dialog-md` chọn phòng (thêm một lớp hộp, đúng tiền lệ F-06-03) |
| UI-06-12-3 | Có hộp xác nhận `confirm` nêu số dòng trước khi áp dụng (SRS bước 2: "hộp thoại xác nhận nêu số dòng") | Bỏ hộp xác nhận, nút `Áp dụng gợi ý (N)` đã là xác nhận (gán phòng không phá huỷ và sửa lại được bằng F-06-03; đổi lại là bỏ qua bước xác nhận mà SRS đòi) |
| UI-06-12-4 | Có nút `Làm mới gợi ý` chạy lại VW-19 và bỏ chỉnh tay (SRS chỉ nêu "nút Làm mới lại phòng hợp lệ" cho danh sách phòng trống của F-06-03) | Không nút; người dùng đóng và mở lại hộp |
| UI-06-12-5 | Phòng-đơn thiếu phòng nằm CÙNG bảng ở cuối (huy hiệu "Thiếu phòng", ô chọn khoá), không có khối riêng | Khối "Còn thiếu phòng (K)" riêng dưới bảng: tách rõ nhưng thêm một vùng |
| UI-06-12-6 | Chân bảng nhắc giới hạn của thuật toán (OQ-M06-058) khi có phòng-đơn thiếu phòng, kèm hướng dẫn sửa tay [AI đề xuất; SRS chỉ ghi giới hạn ở quy tắc] | Không nhắc: người dùng không biết có thể sửa tay để hết "thiếu phòng" giả |
| UI-06-12-7 | Nút `Gợi ý lại` và `Xếp phòng tay` ở trạng thái Kết quả cho dòng `ERR-ROOM` (Thử lại cùng phòng sẽ lại `ERR-ROOM` nếu phòng còn bị giữ) | Chỉ có `Thử lại N dòng lỗi` của khung lô, người dùng tự đóng hộp rồi gán tay |

> **dev 2026-12-03 (decisions #92 — thiết kế lại hộp vệ tinh nhóm A, `_contracts/modules/Reservation/ui-review-ve-tinh-A.md`):** Hộp Gợi ý xếp phòng `dialog-xl` (thay `dialog-lg`, dev chốt #3): dải «Chưa có phòng N · Gợi ý được M · Thiếu phòng K · Ngày HT»; ⓘ «chỉ để tham khảo, không giữ chỗ» + «Gợi ý lại» (hỏi trước khi bỏ chỉnh tay) ở đầu nhóm; bảng cột cố định (chọn · STT · Loại phòng · Lưu trú · Phòng · Ghi chú pill Thông nhau / Trùng phòng / Thiếu phòng) — sửa tay ✎ trong ô bề rộng cố định (không nhảy dòng); dòng thiếu phòng CUỐI bảng + «Xếp tay» (mở hộp Xếp phòng, quay về gợi ý lại); nút «Gán n phòng», hộp xác nhận nêu số phòng + hậu quả «chưa giữ chỗ» (M2); hộp đơn truyền `rooms` để tra tên loại (G6). Khuôn chung nhóm A: thứ tự thân theo `confirm.md` của lõi (hậu quả → đối tượng → tiền → MỘT hộp cảnh báo gộp → ô nhập); MỘT nút chính tô đặc, bo pill, ghi đúng động từ + đối tượng; lỗi ô đỏ trên ô (nút chính chỉ khoá khi vướng không thuộc ô); không dòng lỗi xám ở đáy; ngày giờ `dd/MM/yyyy HH:mm` qua formatter lõi; không mã nội bộ phòng-đơn ở tiêu đề / bảng.

## Còn mở
- Giao diện: dev đã duyệt theo mặc định ngày 2026-11-21 (A-81), đợt 3; mọi điểm "chưa kiểm" là chưa thử qua gate.
- **OQ-M06-058 (SRS, mở):** thuật toán gợi ý tham lam theo mã phòng-đơn có thể báo thiếu phòng dù còn cách xếp hợp lệ (ví dụ phòng 501 trống 5 đêm, phòng 502 trống 3 đêm, P1 cần 3 đêm đứng trước P2 cần 5 đêm). Mặc định SRS: giai đoạn 1 giữ thuật toán hiện có, lễ tân sửa tay dòng gợi ý rồi gán phòng còn thiếu bằng F-06-03; giai đoạn sau thêm ghép cực đại hoặc sắp phòng-đơn theo khoảng ở dài trước (R-06-12-9).
- **A-81, cột bảng nền tảng:** lô của chức năng dùng chung cột cần thêm với F-06-11 (cột cần thêm bằng script migration khi sinh mã, CR-01, không sửa `sql-table/`): `BatchOperation.ReservationId int NULL`; do AI đề xuất `BatchOperationItem.HotelId int NOT NULL`, `BatchOperationItem.ItemParamsJson nvarchar(1000) NULL` (cột dùng chung với F-06-11: ở đây là `RoomId` phòng được chọn của dòng, ở F-06-11 là tham số của dòng Thêm nhiều phòng) và `BatchOperationItem.ResultDetail nvarchar(500) NULL` (đơn đang giữ phòng). Đã sửa theo soát chéo: đồng bộ danh sách cột với F-06-11 (thêm `HotelId`, ghi rõ hai nghĩa của `ItemParamsJson`).
- Thứ tự duyệt phòng: hợp đồng (VW-19) chỉ ghi "theo `Room.Order` trong cùng tầng", SRS (BR-M06-138, BR-M06-041) thêm `Floor.Order` trước và mã phòng làm khoá phụ; đang theo SRS.
- `BatchOperation` tạo lúc người dùng xác nhận Áp dụng hay đã có từ lúc xem gợi ý (SM-09, `EBatchStatus` 0): đang theo cách thứ nhất [AI đề xuất]; không có bước "Xem trước" riêng của lô cho chức năng này vì gợi ý là xem trước; GĐ 6 chốt (cùng câu hỏi ở F-06-11).
- Tên quyền `Reservation/SuggestRooms` và việc Thử lại cùng phòng cho dòng `ERR-ROOM` là [AI đề xuất]; SRS không nêu Thử lại riêng cho lô xếp phòng, theo khung lô.
- Khi sửa tay dòng ghép cặp thông nhau sang phòng không thông nhau, nhãn "thông nhau" của dòng đối tác trong cặp có giữ hay không: SRS chưa nói; đang tính nhãn lại theo phòng đang chọn từng dòng (R-06-12-11) [AI đề xuất].
- **ĐỢT 4 (A-104): không hiện thực ở đợt 1 của #28.**
