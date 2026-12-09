# prep-prompt — ShiftCashMovement (dev chốt 2026-12-01, A-112)

> Ráp ở Bước 1 của `/gen-module 27` từ: prompt `_plan/prompts/27-ShiftCashMovement.md`, chức năng `F-10-08` (nguồn chuẩn của quy tắc, lỗi, giao diện, đã `[dev duyệt 2026-11-21]`), `_architecture/sql-table/ShiftCashMovement.sql`, `_architecture/16_NEW_BusinessFlow.md` (K32, K33, K34, K35), decisions A-81, A-104, A-108, A-112.

```
Module: ShiftCashMovement   (moduleName: Main; spec = thư mục = controller = ShiftCashMovement; route api/main/ShiftCashMovement; FE features/main/shift-cash-movement; entity gốc ShiftCashMovement)
Các bảng liên quan:
- ShiftCashMovement → (chính, OWNED; model + EF + repository ĐÃ CÓ do #26 tạo ⇒ DÙNG LẠI, chỉ thêm hàm; KHÔNG đổi cột / EF; THEO KHÁCH SẠN: IHotelScoped)
- CommandRequest → (external, đọc-ghi theo RequestId, đã có)
- Shift, ShiftSetting, TimeSystem, Hotel → (lookup, external — chỉ đọc, đã có)

── MÀN HÌNH ── (mục Giao diện của F-10-08, [dev duyệt 2026-11-21])
M1 trang «Nộp két và chi tiền mặt» (bảng Khoản của ca CHƯA ĐÓNG của chính người dùng + bảng Chi chờ xác nhận của mọi ca chưa đóng trong khách sạn, nút Làm mới) · M2 hộp ghi khoản (một hộp, hai nút Nộp két / Chi tiền mặt; dialog-md) · M3 hộp huỷ khoản (lý do bắt buộc) · M4 hộp xác nhận hoặc từ chối khoản chi (ghi chú bắt buộc) · M5 hộp xem khoản (dialog-xl, chỉ đọc, footer Đóng).

── NGUỒN DỮ LIỆU ── (a) Operational, theo khách sạn (HotelId).

── RULE ── theo F-10-08: mọi hàng R-10-08-*, bảng «Ngoại lệ & mã lỗi», «Tác động bảng», bốn key K32 AddCashMovement, K33 VoidCashMovement, K34 ConfirmCashMovement, K35 RejectCashMovement (TX-14: khoá chia sẻ TimeSystem → khoá độc quyền dòng Shift).

DEV CHỐT (A-112)
1. Phạm vi = F-10-08 trọn (module một chức năng, M1–M5, bốn key K32–K35). Xong thì prompt 27 đổi `da-sinh`.
2. OQ-M10-021: khoản Chi BỊ TỪ CHỐI KHÔNG trừ vào tiền mặt kỳ vọng (theo tệp luồng §2.15); khoản Chờ xác nhận VẪN trừ (tiền đã ra khỏi két).
3. OQ-M10-022: Confirm / Reject là HAI quyền riêng `ShiftCashMovement/Confirm`, `ShiftCashMovement/Reject` (không kế thừa quyền duyệt chênh lệch ca); người xác nhận khác người chi (CreatedUser).
4. Không Xuất / Nhập Excel, không chọn nhiều dòng, không hàng loạt (UI-10-08-7; `listStandard.exclude` export, import).
5. Quyền: `ShiftCashMovement/Index` · `Detail` · `Add` · `Void` · `Confirm` · `Reject` (tên theo tệp luồng §3; không Edit / Delete). Script SSO `2026-12-01_sso-100_shift-cash-movement.sql`, menu «Nghiệp vụ ▸ Thu ngân ▸ Nộp két và chi tiền mặt» (route FE `shift-cash-movement`), KHÔNG cấp quyền.
6. GIỮ quy tắc của #26: «đếm mù» A-108 (chủ ca của ca chưa đóng KHÔNG thấy số tiền mặt kỳ vọng — kể cả qua màn này, DTO, lỗi), chặn đóng ca khi còn khoản Chờ xác nhận (đã có ở Shift), khối 5a / 5b của báo cáo bàn giao (Drops / Payouts) nay có dữ liệu thật ⇒ áp trần 200 dòng + đếm tổng như `OpeningEdits` (`// R88-OK`), sửa ở ShiftService.Report.cs nếu cần (điểm nối duy nhất vào #26).
7. Test hành vi + đột biến cho MỌI nhánh tiền (lessons #29): số tiền mặt kỳ vọng của ca đổi đúng sau ghi Nộp két / Chi / huỷ / từ chối / xác nhận; hạn mức CF-19 (bằng / vượt); ca không Open; huỷ khoản Bị từ chối / đã huỷ; người xác nhận trùng người chi; IDOR khách sạn khác; RequestId / ERR-DUP; tiền số nguyên đồng.
8. Idempotency RequestId / CommandRequest (lessons #22); khoá TX-14 đúng thứ tự.
9. Một lượt agent `pt-dev` (`spec,be,fe`), một review.
10. Không thêm màn / tính năng nào khác.
```
- Quy ước dự án: `_contracts/_architecture/_session/conventions.md` (H1; `RequireSameHotelAsync`; không `UpdateWhereAsync` / `ExecuteUpdate`).
- Mẫu gần nhất: Shift (#26) — cùng khoá TX-14, RequestId, đếm mù; xem bằng `module-outline.mjs Shift`.
