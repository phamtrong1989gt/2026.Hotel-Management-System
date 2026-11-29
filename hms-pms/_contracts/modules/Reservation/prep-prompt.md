# prep-prompt — Reservation (dev chốt 2026-11-29, A-104) — ĐỢT 1

> Ráp ở Bước 1 của `/gen-module 26 28` từ: prompt `_plan/prompts/28-Reservation.md`, chức năng `F-06-01`, `F-06-02`, `F-06-03`, `F-06-05`, `F-06-09` (nguồn chuẩn của quy tắc, lỗi, giao diện, đã `[dev duyệt 2026-11-21]`), `_architecture/_session/decisions.md` dòng A-104. Tệp này chỉ trỏ; lệch thì tệp chức năng đúng.

```
Module: Reservation   (moduleName: Main; spec = thư mục = controller = Reservation; route api/main/Reservation; FE features/main/reservation; entity gốc Reservation; sở hữu Reservation · ReservationRoom · ReservationRoomPrice · RoomMoveHistory · ReservationRoomCustomer)
Các bảng liên quan:
- Reservation, ReservationRoom, ReservationRoomPrice, ReservationRoomCustomer → (chính, OWNED; model + repository ĐÃ CÓ do module khác tạo ⇒ DÙNG LẠI, chỉ thêm hàm)
- RoomMoveHistory → (OWNED, đợt 1 CHỈ model nếu thiếu; đổi phòng làm đợt 2)
- CommandRequest → (external, đọc-ghi theo RequestId, đã có)
- Partner, PartnerGroup, Customer, CustomerChannelConsent, BookingStatus, Payment, Room, RoomType, Floor, GuestClass, Hotel, HotelServiceBinding, TicketPrice* , TimeSystem, … → (lookup, external — chỉ đọc, đã có)
- BatchOperation, BatchOperationItem, FolioSetting → KHÔNG tạo ở đợt 1 (đợt 4 / #31)

── MÀN HÌNH ──   (mục Giao diện của F-06-01, 02, 03, 05, 09, [dev duyệt 2026-11-21]; chỉ các màn của năm chức năng này)
Danh sách / tìm đơn · hộp tạo đơn · xếp phòng · Check-in · khách trong phòng — đúng danh mục màn M… ở mục Giao diện của từng tệp chức năng. Màn của chức năng đợt 2–4 KHÔNG dựng (nút / lối vào của chúng không hiện hoặc khoá kèm chú thích «sẽ có ở đợt sau»).

── NGUỒN DỮ LIỆU ── (a) Operational, theo khách sạn (HotelId).

── RULE ── theo F-06-01, 02, 03, 05, 09: mọi hàng R-06-0n-*, bảng «Ngoại lệ & mã lỗi», «Tác động bảng»; phần liên quan thanh toán / Folio / hoá đơn / đơn kênh bán chỉ ghi chú, không hiện thực. Bộ đếm BookingReference (H5, QP-7): hiện thực theo đặc tả; chưa có hạ tầng thì phương án gần nhất trong khung + GAPS.

DEV CHỐT (A-104)
1. ĐỢT 1 = F-06-01, 02, 03, 05, 09. Đợt 2 (F-06-04, 06), đợt 3 (F-06-07, 08, 10, 14, 15 — sau #31 Folio), đợt 4 (F-06-11, 12, 13) KHÔNG hiện thực. Prompt 28 giữ chua-sinh.
2. KHÔNG thanh toán / đặt cọc lúc tạo đơn (làm cùng #31).
3. Kênh bán (Hotel Link) không màn; giữ cột OnlineCode. Hoá đơn điện tử tạm dừng (A-103).
4. Sự kiện (EV-01, 02, 03, 17 …) phát qua `IEventPublisher` trong tiến trình; chưa ai nhận (#45 đợt 2).
5. Xuất Excel danh sách đơn: theo SRS — không cấm thì CÓ (quyền Export riêng); Nhập Excel / hàng loạt: không (đợt 4).
6. Idempotency: RequestId / CommandRequest theo đặc tả; áp lessons #22 (helper FE `features/shared/request-intent.util.ts`).
7. Màn phức tạp ⇒ HOÃN UI/UX: ux/kinds + control có sẵn, không CSS riêng; ghi nợ.
8. Đợt 1 vượt 15 endpoint ⇒ giao hai lượt agent: `spec,be` rồi `fe`.
9. Không thêm màn / tính năng nào khác.
```
- Quy ước dự án: `_contracts/_architecture/_session/conventions.md` (H1; `RequireSameHotelAsync` cho khoá ngoại tới Partner / Customer / Room / RoomType; không `UpdateWhereAsync` / `ExecuteUpdate`; không cache danh mục theo khách sạn).
- Khoá ngày hệ thống / khoá hàng có thời hạn: mẫu #40 `StockTransferRepository.Locks.cs`; ghi giá ngày: `features/shared/rate-price.util.ts` và các module bảng giá #21–#23.
- Mẫu gần nhất: nghiệp vụ lớn + hộp lớn nhiều nhóm — Hotel (`features/main/hotel/edit`); trạng thái + hàng loạt + RequestId — StockTransfer (#40), RoomBlock (#12); xem bằng module-outline, đừng đọc cả tệp.
