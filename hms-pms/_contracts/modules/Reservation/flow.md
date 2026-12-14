# Flow — Reservation (đợt 1: K01 Create, K04 AssignRoom, K05 CheckIn, F-06-09 guests)

Nguồn: F-06-02 / 03 / 05 / 09 «Luồng chính» + R-06-02-14…18, R-06-03-10…12, R-06-05-4…26, R-06-09-6…8, -38. Không máy trạng thái mới ở đợt 1: `ReservationRoom.Status` Booked → Checkin (K05); đơn Booked (K01); xếp phòng giữ nguyên trạng thái (K04).

## CreateReservation (K01 — TX-01)
1. Hình dạng `RequestId`; tra `CommandRequest` (OK ⇒ trả đơn cũ `ERR-DUP`; `ERR-STATE` ⇒ câu cũ).
2. Kiểm người đặt TRƯỚC giao dịch (R-06-02-18/19): họ tên + ít nhất một cách liên hệ, định dạng điện thoại / email; kiểm hình dạng dòng loại phòng, giá nhập tay (lý do bắt buộc, 0…9999999999999), `HoldUntil`.
3. Thời hạn khoá = `Hotel.GateRunTimeoutSeconds ?? 60` + 5 giây.
4. TX-01 (ReadCommitted): khoá S `TimeSystem` → đọc ngày hệ thống (trống ⇒ `NO_SYSTEM_DATE`) → ngày nhận ≥ ngày hệ thống, ngày trả sau ngày nhận / giờ trả sau giờ nhận → khoá ngoại cùng khách sạn (Partner, PartnerGroup, Customer, RoomType: 403 / «không thuộc khách sạn này») → Payment / BookingStatus đang Sử dụng → `OnlineCode` trùng → tổng phòng-đơn ≤ CF-10 (`ERR-LIMIT`) → Tồn THẬT (ĐỔI 2026-12-04 theo dev — decisions #95): số phòng mỗi (loại, đêm) cộng dồn mọi dòng vượt Tồn VW-02 ở BẤT KỲ đêm ⇒ `HET_PHONG` (field `Lines[i].Count`, `StockShortages`; CF-16 không dùng) → giá từng đêm (VW-08 một lần mỗi loại phòng / đêm) hoặc giá nhập tay, thiếu ⇒ `THIEU_GIA`; thuê giờ ⇒ kiểm có bảng giá giờ `THIEU_MOC_GIO` → cấp `BookingReference` → INSERT `Reservation`, N `ReservationRoom` (Booked, RoomId trống), `ReservationRoomPrice` → nhật ký `Create` (+ một dòng mỗi dòng giá nhập tay) → EV-01 → `CommandRequest` OK.
5. Chờ khoá quá hạn ⇒ `ERR-BUSY`, không lưu. Lỗi khác ⇒ rollback cả giao dịch (không tiêu số).
6. (A-146) Khoá CHIA SẺ hàng danh mục được tham chiếu TRONG giao dịch, TRƯỚC khi kiểm: sau khoá Tồn (và `Room` ở tạo theo phòng) — `Partner` → (nhóm của đối tác hoặc nhóm chọn) `PartnerGroup` → `Payment` → `BookingStatus` → `RoomType` (Id tăng dần). Đối tác / nhóm không còn ⇒ từ chối theo ô; khác khách sạn ⇒ `HOTEL_MISMATCH` (403); nhóm nguồn khách Ngừng ⇒ chặn (đơn mới = chọn mới). Giá nhập tay vẫn tra VW-08 để ghi nhật ký «giá bảng giá {x | trống} → giá nhập {y}», lý do (R-06-02-13/33, INV-21).
7. (A-146, mọi lệnh ghi của module qua `RunWriteAsync`) nạn nhân bế tắc 1205 / giao dịch bị CSDL huỷ ⇒ tra `RequestId` (lần gửi song song đã ghi ⇒ phát lại), chưa có ⇒ `ERR-BUSY` + «Dữ liệu vừa được người khác đổi cùng lúc — chưa ghi gì», KHÔNG lưu theo `RequestId`, không log Error.

## AssignRoom (K04 — TX-02)
1. `RequestId` → tra. 2. TX-02: khoá S `TimeSystem` → khoá X `Room` (phòng mới và `ExpectedRoomId`, Id tăng dần) → khoá X `Reservation` → khoá X `ReservationRoom` (A-146: Reservation TRƯỚC ReservationRoom — cùng thứ tự K05 / K07 / Folio A-136; thứ tự cũ ReservationRoom → đọc Reservation bế tắc với lệnh ghi Folio đang giữ X `Reservation` chờ S `ReservationRoom`) → đọc lại: Status ≠ Booked hoặc RoomId ≠ `ExpectedRoomId` ⇒ `ERR-STATE` (lưu theo RequestId ở giao dịch riêng). 3. Kiểm theo thứ tự R-06-03-4: cùng khách sạn → `Status` phòng → cùng loại → khoá hiệu lực (RoomBlockRules) → trùng lịch INV-15 (`ERR-ROOM` nêu BookingReference). 4. Ghi `RoomId`, `UpdatedDate/User`, `RoomId` các dòng giá hiệu lực ≥ ngày hệ thống → nhật ký `AssignRoom` + «RoomId: cũ → mới» → EV-02 → OK.

## CheckIn (K05 — TX-03)
Precheck (GET): thứ tự (1) RoomId → (2) phòng dùng được → (2A) đơn không tạm giữ → (2B) có gán ROOM_DAY / ROOM_HOUR → (3) ngày nhận = ngày hệ thống → (4) không phòng-đơn Checkin khác → giấy tờ khách (R-06-05-10) → cảnh báo mềm (R-06-05-13).
Lệnh: `RequestId` → TX-03: khoá S `TimeSystem` → khoá S `Room` (phòng đã đọc + `ExpectedRoomId`, Id tăng dần — A-146) → khoá X `Reservation` → đọc lại tập phòng-đơn → khoá X `ReservationRoom` → `ExpectedStatus` / `ExpectedRoomId` (`ERR-STATE`) / `ExpectedDate` (`ERR-DAY`) → kiểm lại phòng, tạm giữ, còn khách → giá đêm còn lại → `Status` 3 + `ActualCheckInTime` (UTC+7) + `StatusDateSystem` + `PrevStatusDateSystem` + `StatusChangedAt` → dòng giá `Status` 3 → khách gán lúc Booked nhận `CheckInTime = ActualCheckInTime` → `Reservation.Status` tính lại (KHÔNG điền UpdatedDate) → nhật ký `CheckIn` → EV-03 → OK. Vỡ `UX_ReservationRoom_RoomId_Checkin` ⇒ rollback, `ERR-ROOM`. CMD-09 SAU commit.

Loại phòng «Không lưu trú» (A-186, R-06-05-32): Precheck và Lệnh bỏ kiểm còn khách / giấy tờ khách và cảnh báo đủ khách; các bước khác giữ nguyên.

## Khách trong phòng (TX-10 — không khoá TimeSystem)
Khoá X `ReservationRoom` → khoá S `Customer` → `ExpectedStatus` (đã sang nhóm Cuối ⇒ `ERR-STATE`) → gán / sửa giờ / gỡ / tick theo R-06-09-3…25 → nhật ký (không giá trị cá nhân) → EV-19.

---

# ĐỢT 2 (A-113): K03 AddRoom, K06 ChangeRoom, K07 CheckOut, K08 Cancel, K09 NoShow + thao tác con của F-06-04

Máy trạng thái phòng-đơn thêm: Booked → Cancel (K08), Booked → NoShow (K09), Checkin → Checkout (K07); thêm phòng tạo phòng-đơn Booked (K03); đổi phòng giữ `Checkin` (K06). `Reservation.Status` tính lại theo BR-M06-004 (`DeriveStatus`) sau K03 / K07 / K08 / K09. Mọi lệnh: tra `RequestId` TRƯỚC (OK ⇒ `ERR-DUP` trả kết quả cũ; `ERR-STATE` ⇒ câu cũ), từ chối nào cũng xảy ra TRƯỚC lần ghi đầu tiên.

## Sửa thông tin đơn — Edit / ConfirmHold (TX-01, không key)
Kiểm người đặt theo giá trị ĐỔI (R-06-04-6) trước giao dịch → khoá S `TimeSystem` → (A-146) khoá S `Payment` / `BookingStatus` gửi lên → khoá X `Reservation` → `Status` ∈ {Booked, Checkin} + `ExpectedStatus` + `ExpectedUpdatedDate` (lệch ⇒ `ERR-STATE`) → Payment / BookingStatus đang Sử dụng (giá trị đang lưu giữ được) → `OnlineCode` trùng → ghi + `UpdatedDate/User` → nhật ký mỗi trường (người đặt: «đã đổi»). ConfirmHold: `IsHold` phải true (không ⇒ `ERR-STATE`) → `IsHold` false, `HoldUntil` trống → nhật ký → EV-01 phát lại.

## AddRoom (K03 — TX-01)
khoá S `TimeSystem` → `ExpectedDate` (`ERR-DAY`) → applock tồn (A-109) → khoá `Room` (khi có `RoomId`) → khoá X `Reservation` → `Expected*` → CF-10 tính mọi trạng thái (`ERR-LIMIT`) → Tồn THẬT (`HET_PHONG` field `RoomTypeId` — ĐỔI 2026-12-04, decisions #95) → giá (VW-08 hoặc giá nhập tay; `THIEU_GIA` / `THIEU_MOC_GIO`) → `RoomId`: cùng khách sạn / Sử dụng / cùng loại / không khoá / không trùng (`ERR-ROOM`) → INSERT phòng-đơn Booked + dòng giá → `Reservation.Status` → nhật ký `AddRoom` → EV-20 `THEM_PHONG`.

## EditRoom (TX-01) — đổi ngày / số khách / ghi chú / rút ngắn
khoá S `TimeSystem` → `ExpectedDate` → applock tồn (chỉ khi đổi ngày) → khoá X `Room` → khoá X `Reservation` → khoá X `ReservationRoom` → `Expected*` → khoá theo trạng thái (R-06-04-3) → cận ngày (R-06-04-11) → rút ngắn Checkin cần `ShortenStay` + lý do → đêm cắt đã có tiền phòng (VW-06) ⇒ `NIGHT_HAS_CHARGE` → GATE-01 (INV-15 / Tồn) → giá đêm mới → ghi ngày + dòng giá mới + `IsEffective` false đêm cắt → nhật ký → EV-20 `DOI_NGAY` (chỉ khi đổi ngày).

## ChangePriceGroup / ChangePartner / ChangeRoomType (TX-01, nhạy cảm, lý do bắt buộc)
khoá S `TimeSystem` → (ChangeRoomType: applock tồn → khoá `Room`) → (A-146) khoá S danh mục mới: ChangePartner `Partner` rồi nhóm của nó · ChangePriceGroup `PartnerGroup` · ChangeRoomType `RoomType` → khoá X `Reservation` → khoá X `ReservationRoom` bị ảnh hưởng (Id tăng dần) → `Expected*` → chặn riêng (nhóm nguồn khách Ngừng chỉ chặn khi khác nhóm đang gắn — A-146; Checkout ⇒ `PRICE_GROUP_LOCKED` / `PARTNER_LOCKED`; `EverHadReceivable` ⇒ `PARTNER_HAS_RECEIVABLE`; loại phòng chỉ Booked và cùng kiểu lưu trú / «Không lưu trú», R-06-04-34) → tính lại giá VW-08 CHỈ dòng ≥ ngày hệ thống, `IsDefaultPrice`, thuê ngày, trừ đêm đã có tiền phòng → nhật ký trước / sau → EV-20 mỗi phòng-đơn.

## ChangeRoom (K06 — TX-02)
Reason bắt buộc → khoá S `TimeSystem` → applock tồn → khoá X `Room` cũ + mới (Id tăng dần) → khoá X `Reservation` → khoá X `ReservationRoom` (A-146, như AssignRoom) → `ExpectedStatus` 3 + `ExpectedRoomId` → phòng mới hợp lệ cho [ngày hệ thống, ngày trả) (INV-15, khoá hiệu lực; `ERR-ROOM`) → thuê giờ khác loại: tra thử bảng giá giờ (`THIEU_MOC_GIO`); thuê ngày khác loại: `PriceMode` BẮT BUỘC 0 / 1 (thiếu ⇒ lỗi ô «Chọn cách tính giá», A-146), 1 ⇒ giá VW-08 (`THIEU_GIA`) → INSERT `RoomMoveHistory` → `RoomId` + `RoomTypeId` + `UpdatedDate/User` (KHÔNG `StatusDateSystem`, `PrevStatusDateSystem`, `StatusChangedAt`) → dòng giá hiệu lực ≥ ngày hệ thống đổi `RoomId` (+ `Price`) → nhật ký `ChangeRoom` → EV-04.

## CheckOut (K07 — TX-04)
Lý do / quyền (`ShortenStay`, `EditActualCheckOut`) kiểm trước khoá → khoá S `TimeSystem` → `ExpectedDate` → khoá X `Room` → khoá X `Reservation` → khoá X `ReservationRoom` → `ExpectedStatus` 3 + `ExpectedRoomId` → ngày trả < ngày hệ thống ⇒ `RETURN_DATE_PAST` → tính `CheckoutDate` / `SameDayCheckout` (rời sớm ⇒ ngày hệ thống + 1; công tắc ⇒ ngày nhận) → rời sớm mà lệnh chưa mang lý do ⇒ `DEPARTURE_CHANGED` → đêm cắt / bỏ đã có tiền phòng ⇒ `NIGHT_HAS_CHARGE` → GATE-03 (IFolioCheckoutGate: `THIEU_TIEN_PHONG`, `SO_DU_BILL`, DC-16; vướng Chặn ⇒ dừng) → `Status` 4 + `ActualCheckOutTime` + `StatusDateSystem` + `PrevStatusDateSystem` + `PrevHousekeepingStatus` + `StatusChangedAt` + `UpdatedDate/User` (+ cắt `CheckOutTime`, `IsEffective` false) → dòng giá `Status` 4 → `Reservation.Status` → nhật ký `CheckOut` → EV-08.

## Cancel / NoShow (K08 / K09 — TX-06) + ChargeCancelFee (TX-05 của Folio)
ChargeCancelFee (tuỳ chọn, TRƯỚC): Folio `PostCancelFeeAsync` — phòng-đơn Booked, đơn không tạm giữ, đã gán `CANCEL_FEE`, phí nguyên 1…9.999.999.999.999, bill đích hợp lệ → INSERT `Transaction` `CANCEL_FEE` (commit riêng).
Cancel / NoShow: lý do (bắt buộc khi `CheckInUndoCount` > 0 hoặc huỷ đơn tạm giữ của người khác) → khoá S `TimeSystem` → `ExpectedDate` → khoá X `Room` (khi có) → khoá X `Reservation` → khoá X `ReservationRoom` → `ExpectedStatus` 1 → NoShow: ngày hệ thống < ngày nhận ⇒ `CHUA_DEN_NGAY` → đơn tạm giữ của người khác không có `CancelHoldAny` ⇒ `CHI_NGUOI_TAO_HUY` → GATE-04 (IFolioCheckoutGate: `SO_DU_BILL`, DC-16) → `Status` 2 / 0 + `StatusDateSystem` + `PrevStatusDateSystem` + `StatusChangedAt` + `UpdatedDate/User` → dòng giá `Status` 2 / 0 → `Reservation.Status` → nhật ký `Cancel` / `NoShow` → EV-09.

---

# ĐỢT 3 (A-127): K10 UndoCheckIn, K11 UndoCheckOut, K12 UndoCancel — MỘT phòng-đơn, KHÔNG lô (INV-27)

Máy trạng thái phòng-đơn thêm: Checkin → Booked (K10), Checkout → Checkin (K11), Cancel / NoShow → Booked (K12). Điều kiện chung (GATE-12, dừng ở lỗi đầu tiên): phòng-đơn đúng trạng thái VÀ `StatusDateSystem` bằng ngày hệ thống (không ⇒ `ERR-STATE`); lý do bắt buộc ≤ 500 (`REASON_REQUIRED`), ghi ở nhật ký + sự kiện, không cột riêng. `RequestId` tra TRƯỚC (OK ⇒ `ERR-DUP`; `ERR-STATE` ⇒ câu cũ); `ERR-DAY` / `ERR-BUSY` / vướng khác KHÔNG lưu. Nhật ký `UndoCheckIn` / `UndoCheckOut` / `UndoCancel` dưới đơn, MỖI trường một dòng «trường: cũ → mới» (A-67), không dữ liệu cá nhân (Q-62). Hộp mở bằng `GetUndoPrecheck` (chỉ đọc, xem trước vướng / cảnh báo).

## UndoCheckIn (K10 — TX-03)
khoá S `TimeSystem` → `ExpectedDate` (`ERR-DAY`) → khoá S `Room` → khoá X `Reservation` → khoá X `ReservationRoom` → (1) `Checkin` + `StatusDateSystem` = ngày hệ thống + `ExpectedStatus` 3 + `ExpectedRoomId` (`ERR-STATE`) → (1b) giờ máy chủ ≤ `StatusChangedAt` + CF-48 phút (`Hotel.CheckInUndoWithinMinutes`, trống = 15; `StatusChangedAt` trống ⇒ quá hạn) ⇒ `QUA_THOI_HAN_HOAN_TAC` → (2) lý do → (3) VW-06 `EffectiveCount` = 0 ở mọi Folio của đơn ⇒ `HAS_ACTIVE_TRANSACTION` → `Status` 1, `StatusDateSystem` ← `PrevStatusDateSystem` (≥ ngày hệ thống hoặc trống ⇒ trống, R-06-10-12), `PrevStatusDateSystem` / `ActualCheckInTime` / `StatusChangedAt` trống, `CheckInUndoCount` + 1 → dòng giá `Status` 1 (giữ giá / `IsEffective` / `RoomId`) → `Reservation.Status` (BR-M06-004) → EV-25. Giữ `RoomId`, `CheckInTime`, khách trong phòng; KHÔNG đổi `HousekeepingStatus`.

## UndoCheckOut (K11 — TX-04 biến thể hoàn tác)
khoá S `TimeSystem` → `ExpectedDate` → khoá X `Room` → khoá X `Reservation` → khoá X `ReservationRoom` → (1) `Checkout` + `StatusDateSystem` = ngày hệ thống + `ExpectedStatus` 4 + `ExpectedRoomId` → (2) lý do → (3) không phòng-đơn Booked / Checkin khác giữ phòng trong khoảng (INV-15 + CF-17) ⇒ `GATE_BLOCKED` kèm mã đơn đang giữ → (4) hoá đơn MOD-09 (`IReservationInvoiceGate`, MOD-09 cài đặt — A-146): đơn có dòng `EInvoiceReservation` `IsLocked` của hoá đơn không Nháp / Đã huỷ / Đã thay thế ⇒ `GATE_BLOCKED` câu nguyên văn R-09-06-46; kiểm lỗi ⇒ `GATE_UNAVAILABLE` (R-06-14-7); gọi DƯỚI khoá X `Reservation` — ký / phát hành hoá đơn cũng khoá X hàng này nên không chen → `Status` 3, `StatusDateSystem` ← `PrevStatusDateSystem`, `PrevStatusDateSystem` / `PrevHousekeepingStatus` / `ActualCheckOutTime` trống, `StatusChangedAt` = giờ hoàn tác (OQ-M06-079) → dòng giá `Status` 3 (đêm đã cắt GIỮ `IsEffective` false, `CheckOutTime` không đổi — R-06-14-11) → `Reservation.Status` → EV-27 (PrevHousekeepingStatus + ActualCheckOutTime cũ; MOD-05 `HousekeepingCheckOutUndoneHandler` (K67, A-146) nhận đồng bộ dưới khoá X `Room`: chưa ai cập nhật sau giờ rời thực ⇒ trả `HousekeepingStatus` cũ, mốc = giờ rời thực, EV-16; bên nhận ném ⇒ rollback). Vỡ `UX_ReservationRoom_RoomId_Checkin` ⇒ `ERR-ROOM`. Cảnh báo tiền giờ (`ROOM_HOUR` / `EAL_OUT` hiệu lực) không chặn.

## UndoCancel (K12 — TX-06 biến thể hoàn tác; Cancel và NoShow)
khoá S `TimeSystem` → `ExpectedDate` → applock tồn (A-109) → khoá X `Room` (khi có) → khoá X `Reservation` → khoá X `ReservationRoom` → (1) Cancel / NoShow + `StatusDateSystem` = ngày hệ thống + `ExpectedStatus` 2 / 0 → (2) lý do → (3) `CANCEL_FEE` hiệu lực (VW-06 `CancelFeeTotal`) ⇒ `CON_PHI_HUY` → (4) hoá đơn MOD-09: như K11 (`GATE_BLOCKED` / `GATE_UNAVAILABLE`, A-146) → (5) ĐỔI 2026-12-04 theo dev (decisions #95): Tồn THẬT theo đêm cho mọi phòng-đơn (có hay chưa `RoomId`) ⇒ `HET_PHONG` (CF-16 / cảnh báo «Vượt [N] phòng trống» bỏ); có `RoomId` mà phòng đã bị phòng-đơn khác giữ ⇒ `RoomId` phòng-đơn + dòng giá hiệu lực `Date` ≥ ngày hệ thống về trống (không chặn) → `Status` 1, `StatusDateSystem` ← `PrevStatusDateSystem`, `PrevStatusDateSystem` trống, `StatusChangedAt` = giờ hoàn tác → dòng giá `Status` 1 → `Reservation.Status` → EV-28. KHÔNG đổi ngày / giá / số khách, KHÔNG phát EV-01 / EV-09.

---

# ĐỢT 4 (A-137) — khung lô F-06-11 / F-06-12 / F-06-13 (KHÔNG phải key — §4 tệp luồng, R-06-11-1)

Lô KHÔNG có key, KHÔNG có hành động nhật ký quy trình riêng, KHÔNG có từ → sang riêng: mỗi dòng là MỘT lần chạy lệnh đơn lẻ của key gốc (K05 CheckIn · K07 CheckOut · K08 Cancel · K09 NoShow · K03 AddRoom · EditRoom (F-06-04) · K04 AssignRoom · F-06-09 AddGuest) với ĐÚNG khoá, kiểm và sự kiện của lệnh đó (R-06-11-7, -26, -33). Trạng thái LÔ (SM-09, EBatchStatus): (tạo lúc xác nhận) Đang chạy → Hoàn tất | Hoàn tất có lỗi | Dừng do ERR-DAY; Hoàn tất có lỗi → Đang chạy (Thử lại); Dừng do ERR-DAY → Đang chạy (Tiếp tục). KHÔNG có Chờ xác nhận lưu ở CSDL (A-137 mục 3).

## BatchRun / ImportGuestsApply — tạo lô (MỘT giao dịch)
tra `BatchOperation` (HotelId, RequestId) → (chưa có) xem trước lại dưới quyền người gọi → CONFIRM_REQUIRED / ALL_BLOCKED → INSERT `BatchOperation` (Đang chạy, ExpectedDate, ReservationId, ParamsJson, AcknowledgedWarnings) + `BatchOperationItem` (Chặn ⇒ Lỗi kèm mã; đích ⇒ Bỏ qua) → nhật ký «tạo lô» dưới đơn. Lô nhập: chia lô CF-10 dòng, RequestId «gốc», «gốc#k».

## Một dòng (TX-16 — MỘT giao dịch ReadCommitted mỗi dòng)
(trước giao dịch: Huỷ / NoShow có phí ⇒ ChargeCancelFee TX-05 của Folio, RequestId «B{BatchId}-{phòng-đơn}-FEE», rồi giao dịch nhỏ «nhận» lô + lưu FeeAmount; Nhập khách ⇒ đọc lại dòng từ tệp tạm, kiểm ô, CMD-04 Apply «B{BatchId}-{ItemNo}-C»; Duplicate ⇒ HOLD)
→ khoá X `BatchOperation` thời hạn 0 (TryClaim — bận ⇒ dừng lần chạy này, không ghi) → đọc lại dòng (đã có kết quả ⇒ bỏ) → [AssignRoom / AddGuest: so ngày hệ thống với ExpectedDate ⇒ ERR-DAY] → GỌI lệnh đơn lẻ (RequestId «B{BatchId}-{ItemNo}»; giao dịch con NHẬP vào giao dịch dòng; khoá + kiểm + sự kiện của lệnh đơn lẻ) → OK: dòng Đã xử lý (+ TargetId phòng-đơn mới / CustomerId) CÙNG giao dịch → commit.
Lệnh đơn lẻ từ chối ⇒ ném ⇒ lùi CẢ giao dịch dòng (kể cả CommandRequest ERR-STATE của lệnh con) → giao dịch riêng: «nhận» lô → ghi Lỗi (mã của lệnh) hoặc Bỏ qua (ALREADY_IN_ROOM, HOLD). ERR-DAY ⇒ KHÔNG ghi dòng, dừng lô.

## Đóng lô (MỘT lần)
khoá X `BatchOperation` thời hạn 0 → đọc lại lô + dòng → lô không còn Đang chạy hoặc còn dòng chờ (không dừng do ngày) ⇒ bỏ → dừng do ngày: dòng chờ mang ERR-DAY → trạng thái cuối (R-06-11-28; còn dòng «Chưa xử lý (ERR-DAY)» thì vẫn Dừng do ERR-DAY — A-146) + UpdatedDate/User → MỘT dòng nhật ký lô (loại, mã đơn, số dòng theo kết quả, lý do; KHÔNG dữ liệu cá nhân) → EV-26 `ReservationBatchFinishedEvent` SAU CÙNG. Lô nhập: mọi dòng ở kết quả cuối ⇒ xoá sớm tệp tạm.

## BatchRetry / BatchResume
Retry: RequestId mới (CommandRequest OK khi xong) → lô Dừng do ERR-DAY ⇒ ERR-STATE (Tiếp tục trước); lô Đang chạy ⇒ trả bảng + RunningElsewhere (A-146) → xem trước lại dòng Lỗi từ ParamsJson → (dưới khoá mọi lô liên quan) dòng Lỗi → chờ (dòng còn Chặn: mã mới, giữ Lỗi), lô → Đang chạy, ExpectedDate = ngày hiện tại, nhật ký «thử lại» → chạy dòng chờ → đóng lô. Resume: lô Dừng do ERR-DAY + ConfirmedDate = ngày hiện tại → (dưới khoá) dòng «Chưa xử lý (ERR-DAY)» → chờ, ExpectedDate = ngày mới, lô → Đang chạy, nhật ký «tiếp tục» → chạy → đóng lô.

## Quyền (§3 tệp luồng — tên hành động [AI-PROPOSED] theo F-06-11 / 12 / 13, đăng ký ở sso-117, KHÔNG cấp)
BatchPreview · BatchRun (BatchResume kế thừa — CR-13) · BatchRetry · BatchLog (GetBatch) · SuggestRooms · ImportGuestsPreview (tệp mẫu / tải lên / xem trước) · ImportGuestsApply. Mỗi dòng còn PHẢI có quyền của lệnh đơn lẻ gốc (CheckIn · CheckOut · Cancel · NoShow · AddRoom · EditRoom · AssignRoom · ManageGuest) + mã gắn tham số ShortenStay · EditActualCheckOut · CancelHoldAny (OQ-M06-028: Huỷ / NoShow lô dùng quyền đơn lẻ có sẵn + lý do bắt buộc, không thêm mã).
