# prep-prompt — Complaint (dev chốt 2026-12-01, A-116)

> Ráp ở Bước 1 của `/gen-module 41` từ: prompt `_plan/prompts/41-Complaint.md`, chức năng `F-13-01`, `F-13-02`, `F-13-03`, `F-13-04` (đã `[dev duyệt 2026-11-21]`), `_architecture/sql-table/Complaint.sql`, `16_NEW_BusinessFlow.md` (luồng 7, K51…K56), decisions A-81, A-110, A-116.

```
Module: Complaint   (moduleName: Main; spec = thư mục = controller = Complaint; route api/main/Complaint; FE features/main/complaint; entity gốc Complaint)
Các bảng liên quan:
- Complaint → (chính, OWNED; model + repository ĐÃ CÓ ⇒ dùng lại, chỉ thêm hàm; IHotelScoped)
- CommandRequest → (external, đọc-ghi RequestId)
- Transaction → (lookup qua Folio — ghi đền bù BẰNG lệnh của Folio, không ghi thẳng)
- ComplaintCategory, Hotel, HotelServiceBinding, Reservation, ReservationRoom, ReservationRoomCustomer, Room, Service, TimeSystem → (lookup, external — chỉ đọc)

── MÀN HÌNH ── (Giao diện đã duyệt) M1–M15 như prompt 41: hộp ghi / sửa khiếu nại, cảnh báo trùng, khối + hộp đền bù, xác nhận, gắn / gỡ gắn đền bù, chi tiết khiếu nại, phân công, xử lý xong, mở lại, gắn / gỡ gắn hoàn tiền, danh sách khiếu nại.

── RULE ── F-13-01…04: mọi hàng R-13-0n-*, «Ngoại lệ & mã lỗi», «Tác động bảng», key K51…K55 (K56 hoãn).

DEV CHỐT (A-116)
1. Phạm vi = F-13-01, 02, 03, 04 (M1–M15), TRỪ K56 / OQ-M13-009 (che dữ liệu khiếu nại khi ẩn danh khách) — HOÃN, làm cùng #20 đợt 2 (F-03-05 ẩn danh). Prompt 41 giữ `chua-sinh` tới khi K56 xong.
2. Ghi đền bù (F-13-02): gọi lệnh ghi dịch vụ của Folio (CMD-02) ở chế độ `Normal` trong tiến trình — KHÔNG kiểm CF-29 (khác với «Ghi đền bù thẳng ở Folio»), dịch vụ gán `COMPENSATION`, Quantity −1, lý do bắt buộc, ca / khoá / RequestId theo Folio. Nếu Folio chưa mở đường gọi trong tiến trình cho chế độ này thì thêm interface HẸP ở Folio (điểm nối, ghi SHARED_FILES, giữ khoá tệp); KHÔNG ghi thẳng `Transaction`. OQ-M13-011: một dịch vụ `COMPENSATION` (chờ kế toán thuế).
3. Gắn / gỡ gắn đền bù và hoàn tiền: chỉ liên kết, không ghi tiền; đọc giao dịch qua Folio (đúng đơn, đúng khách sạn, chưa huỷ).
4. OQ-M13-021: cảnh báo trùng chỉ kiểm lúc ghi, không khoá theo đơn. OQ-M13-025: dòng nhắc «không nhập số giấy tờ», hệ thống không dò / từ chối.
5. Không Xuất / Nhập Excel, không xoá, không hàng loạt (UI-13-04-6; `listStandard.exclude` export, import).
6. Bộ lọc «Người phụ trách»: danh sách người dùng của khách sạn lấy từ lõi (tìm API người dùng của lõi bằng `code-find.mjs`; không có ⇒ lấy từ các `AssignedUserId` đã có, ghi GAPS).
7. Quyền: `Complaint/Index` · `Detail` · `Create` · `Start` · `Resolve` · `Reopen` · `Compensate` (theo tệp luồng §3; sửa khiếu nại dùng quyền nào ⇒ theo §3 / R67); script `2026-12-01_sso-104_complaint.sql`, menu «Nghiệp vụ ▸ Lễ tân ▸ Khiếu nại», route `complaint`; KHÔNG cấp quyền.
8. Test hành vi + đột biến: chuyển trạng thái (Chưa xử lý → Đang xử lý → Đã xử lý xong → mở lại), sửa chỉ khi chưa xong, đền bù qua Folio (số dư bill, đơn đã hoàn tất / đóng sổ bị chặn theo Folio), gắn / gỡ gắn đúng đơn, IDOR khách sạn khác, RequestId / ERR-DUP / ERR-STATE.
9. Hai lượt `pt-dev` (`spec,be` rồi `fe`), một review; màn phức tạp HOÃN UI/UX, ghi nợ.
10. Chạy SAU khi #28 đợt 2 xong (đọc Reservation mà chuỗi #28 đang sửa).
11. Không thêm màn / tính năng nào khác.
```
- Mẫu: Folio (ghi tiền, PostCompensation đợt 1), Reservation (hộp đơn); `module-outline.mjs Folio`, `… Reservation`.
