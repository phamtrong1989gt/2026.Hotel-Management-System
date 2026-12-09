# FLOW — RoomPlan (F-05-01 · F-05-02 · F-05-04; K02 · NA-35)

> Luồng chuẩn ở mục «Luồng chính» của ba tệp chức năng và tệp luồng §3 (K02) — KHÔNG chép lại. Tệp này chỉ ghi các điểm CÀI ĐẶT mà quy tắc để mở (decisions #3–#9).

## Đọc (Index) — trạng thái tính khi đọc, không lưu (A-45)
```
D = VW-01 ITimeSystemView (trống ⇒ «Khách sạn chưa có ngày hệ thống», mọi lệnh đọc trừ GetContext trả NO_SYSTEM_DATE)       (R-05-01-3)
tập hiển thị = Room.Status ∧ Zone.Type = Hotel (cùng HotelId — repository có phạm vi)                                         (R-05-01-2)
mỗi phòng (RoomPlanRules.Evaluate — hàm thuần):
  khoá hiệu lực tại D (EffectiveFrom ≤ D < EffectiveTo|∞, hiệu lực rỗng bỏ qua — RoomBlockRules của #12) ─▶ OutOfOrder          (R-05-01-5, 6)
  Checkin có CheckOutTime.Date ≤ D ─▶ DueOut                                                                                     (R-05-01-7)
  Checkin có CheckOutTime.Date > D ─▶ Occupied                                                                                   (R-05-01-8)
  Booked giữ đêm D (CheckIn.Date ≤ D < CheckOut.Date) ∨ Booked thuê giờ CheckIn.Date = D ─▶ Reserved                             (R-05-01-9)
  còn lại ─▶ Vacant; hiển thị = OutOfOrder | DueOut | Occupied | Reserved | Vacant×HousekeepingStatus (9 giá trị)                  (R-05-01-10, 13)
ô đếm: Tổng = không Hỏng; Trống = Tổng − Đang ở − Đã đặt − Sắp trả; năm ô buồng phòng + Cần dọn gấp trên phòng không Hỏng          (R-05-01-11, 12, R-05-02-17, 19)
hộp chọn: hợp(nền) ∩ [hợp(buồng phòng) nếu có] ∩ [Cần dọn gấp nếu bật]                                                           (R-05-02-18, R-05-01-26)
```
Số truy vấn mỗi lệnh là HẰNG SỐ: phòng của phạm vi (một lần) · khoá của các phòng đó (một lần) · phòng-đơn Booked / Checkin liên quan (một lần) · trang 50 phòng: thanh đơn + đơn + đối tác + nhãn (mỗi thứ một lần) — không gọi từng phòng (R-05-01-14, 19, 25; DC-14).

**Cách màn nạp (ĐỔI 2026-12-06, dev chốt UI — R-05-01-38, R-05-02-14, R-05-01-51; decisions #18):** `GetContext` → `GetSummary` (+ `GetCalendar` ở Lịch) cùng lúc với `GetRooms` của MỌI tầng (mỗi tầng một lần theo `FloorId`, 50 phòng đầu, tối đa 4 lần chạy cùng lúc, lượt nạp cũ bị bỏ khi có lượt mới — luật seq / staleRead giữ nguyên); «Xem thêm» = trang kế của MỘT tầng; tự nạp lại 30 giây (tab hiển thị) làm mới mọi tầng đã nạp với đúng số trang mỗi tầng; nạp lại giữ nội dung cũ mờ nhẹ rồi thay MỘT lần. Số chip và popover lọc trạng thái lấy từ `GetSummary` (`Counts`, `DisplayTotals` — R-05-01-45), không tự đếm lại; lọc trạng thái hiển thị phía màn chỉ lọc phòng đã nạp. Buồng phòng ghi qua API Housekeeping (R-05-03-40, 41), sau đó nạp lại ô đếm.

## K02 — Tạo đơn kéo thả (CreateReservation) — CMD-01 chế độ theo phòng, TX-01
```
RoomPlanService.CreateReservation(cmd, canSetManualPrice, canPostDeposit)   — controller đọc Reservation/SetManualPrice (decisions #11) và Reservation/Create (R-05-04-38) bằng PermissionFilter.Holds
  RequestId đã OK (ReplayByRoomAsync — TRƯỚC mọi kiểm) ─▶ ERR-DUP (trả kết quả lần đầu)                                       (R-05-04-26)
  phòng ngoài tập hiển thị (ngừng / khu không phải Hotel) ─▶ ROOM_OUT_OF_SET (không gọi CMD-01)                                (R-05-04-36)
  ColorVisitors ∉ tám màu ─▶ lỗi nhập ở ô ColorVisitors                                                                         (R-05-04-18)
  └─ IReservationByRoomCreator.CreateByRoomAsync(cmd, canSetManualPrice, canPostDeposit)    — ReservationService.CreateByRoom.cs (MOD-06, tệp MỚI)
       RequestId đã OK ─▶ ERR-DUP (trả kết quả lần đầu)                                                                          (R-05-04-26)
       thiếu quyền mà UseManualPrice (chung hoặc BẤT KỲ Rooms[]) ─▶ MANUAL_PRICE_FORBIDDEN TRƯỚC mọi đọc phòng / khoá / ghi (FE: ẩn nút giá tay)   (Reservation #106 mục 4)
       thiếu Reservation/Create mà DepositAmount khác 0 ─▶ DEPOSIT_FORBIDDEN TRƯỚC mọi đọc phòng / khoá / ghi (FE: ẩn khối Đặt cọc)                 (R-05-04-38)
       Rooms[] có mục rỗng / trùng / phòng ngoài RoomIds ─▶ lỗi nhập ở Rooms                                                                        (R-05-04-16)
       phòng khách sạn khác ─▶ 403 · RoomIds rỗng / trùng ─▶ lỗi nhập
       kiểm đầu vào của K01 (ValidateCreate: người đặt, điện thoại / email, RentalType, giá thủ công) TRƯỚC khoá
       khoá TimeSystem (chia sẻ) ─▶ khoá Tồn của khách sạn ─▶ khoá Room theo Id TĂNG DẦN (quá CF-31 + 5 s ⇒ ERR-BUSY, không lưu)  (R-05-04-32)
       tra RequestId LẦN NỮA sau khi có khoá (gửi lại khi lần đầu còn chạy ⇒ ERR-DUP, không phải ERR-ROOM)                        (R-05-04-26)
       số phòng > CF-10 ─▶ ERR-LIMIT · phòng ngừng sử dụng ─▶ lỗi nhập
       mỗi phòng: khoá hiệu lực giao [nhận, trả) ⇒ ERR-ROOM «phòng đang bị khoá» · phòng-đơn Booked / Checkin khác giao (đệm CF-17) ⇒ ERR-ROOM   (R-05-04-23)
       dòng K01 dựng theo RoomId tăng dần; Adults / giá tay của dòng lấy từ Rooms[] CÙNG RoomId (không có mục ⇒ giá trị chung); nhóm đối tác, hồ sơ khách, khách đoàn,
          tạm giữ, cọc chuyển nguyên sang lệnh K01; lỗi Lines[i].X của K01 trả về Rooms[j].X (j = vị trí mục đã gửi)                              (R-05-04-21)
       RunCreateAsync (K01 — MỘT dòng mỗi phòng, Count = 1, RoomTypeId của phòng): ngày nhận ≥ D, đối tác / nhóm cùng khách sạn, OnlineCode,
          giá (VW-08) / giá thủ công, BookingReference, INSERT Reservation + ReservationRoom + ReservationRoomPrice, nhật ký Create, EV-01, CommandRequest OK
       gán RoomId (+ RoomId của dòng giá), Childrens / Babies cho từng phòng-đơn; nhật ký «Create: gán phòng …» kèm giá nhập tay THEO MÃ PHÒNG khi có; EV-02 mỗi phòng-đơn
  ◀─ ReservationSaveResultDTO (ReservationId, BookingReference, ReservationRoomIds, Warnings) — FE «Đã tạo đơn [BookingReference]»
```
Mọi từ chối trả về TRƯỚC khi ghi (giao dịch rỗng, không tiêu số). Hai lễ tân cùng chọn một phòng: khoá Room độc quyền ⇒ đúng một người qua (R-05-04-23).

## NA-35 — Khoá phòng quá hạn (GATE-05 Close, mức Warning) — RoomPlanBlockOverdueNightAuditCheck
```
ngữ cảnh HotelId ≠ khách sạn đang làm việc ─▶ ném (MOD-11 ghi KIEM_TRA_LOI)                                                     (R-05-02-38)
MỘT lần đọc: RoomBlock Type = OutOfOrder ∧ ActualEndDate trống ∧ PlannedEndDate < D, của phòng thuộc tập hiển thị
không có ─▶ Pass (một dòng kết quả, tổng 0)
có ─▶ mỗi khoá một vướng KHOA_PHONG_QUA_HAN (Warning): «Còn [N] khoá phòng quá hạn dự kiến chưa đóng; … quá [k] ngày …», ActorUser = CreatedUser,
      ActedAt = CreatedDate, FixLink = /main/room-plan?filter=outOfOrder (Bảng phòng chỉ bật ô Hỏng); ≤ 200 dòng chi tiết, đếm theo ActorUser không cắt               (R-05-02-35…37)
```
