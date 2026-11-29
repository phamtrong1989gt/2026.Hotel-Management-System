# prep-prompt — Shift (dev chốt 2026-11-29, A-104)

> Ráp ở Bước 1 của `/gen-module 26 28` từ: prompt `_plan/prompts/26-Shift.md`, chức năng `F-10-01 … F-10-06` (nguồn chuẩn của quy tắc, lỗi, giao diện, đã `[dev duyệt 2026-11-21]`), `_architecture/_session/decisions.md` dòng A-104. Tệp này chỉ trỏ; lệch thì tệp chức năng đúng.

```
Module: Shift   (moduleName: Main; spec = thư mục = controller = Shift; route api/main/Shift; FE features/main/shift; entity gốc Shift; 5 entity sở hữu: Shift · ShiftOpeningEdit · ShiftCloseRequest · ShiftSetting · ShiftDayCut)
Các bảng liên quan:
- Shift, ShiftOpeningEdit, ShiftCloseRequest, ShiftSetting → (chính, OWNED)   sql-table/*.sql (model + repository: tạo mới, trừ Shift đã có đủ)
- ShiftDayCut → (OWNED, ĐỢT 1 CHỈ model + EF + repository, KHÔNG màn / endpoint / logic — F-10-07 hoãn)
- ShiftCashMovement → (lookup, external — chỉ model + repository, chỉ đọc; #27 chủ bảng chưa sinh)
- Transaction → (lookup, external — chỉ đọc, đã có model)
- ShiftDefinition, TimeSystem, Hotel → (lookup, external — chỉ đọc, đã có)
- CommandRequest → (external, đọc-ghi theo RequestId, đã có)

── MÀN HÌNH ──   (mục Giao diện của F-10-01 … F-10-06, [dev duyệt 2026-11-21])
M1 Mở ca · M2 hộp Mở ca [form-dialog create-only, dialog-md] · M3 hộp sửa tiền đầu ca [form-dialog edit-only]
M4/M5 Đóng ca (theo trạng thái ca) · M6 xác nhận đóng ca [confirm] · M7 rút yêu cầu [confirmWithNote]
M8 danh sách yêu cầu đóng ca [list] · M9 duyệt, M10 từ chối [confirmWithNote] · M11 xem yêu cầu [detail-dialog]
M12 ca chưa đóng [list] · M13 hộp đóng cưỡng bức [dialog-lg]
M14 danh sách ca [list] · M15 báo cáo bàn giao ca [dialog-fullscreen, chỉ đọc, KHÔNG footer; nút In báo cáo bằng hộp in trình duyệt]
M16 hộp tham số kiểm soát ca [form-dialog, dialog-lg, 2 cột] · M17 cảnh báo khách sạn ít người [confirm]
KHÔNG có M18 (danh sách mốc đóng ngày — F-10-07 hoãn).

── NGUỒN DỮ LIỆU ── (a) Operational, theo khách sạn (HotelId).

── RULE ── theo F-10-01 … F-10-06: mọi hàng R-10-0n-* không ghi HOÃN, bảng «Ngoại lệ & mã lỗi», «Tác động bảng». F-10-07 KHÔNG hiện thực (kể cả R-10-07-*, EV-10 / EV-11 nhận từ MOD-11).

DEV CHỐT (A-104)
1. ĐỢT 1 = F-10-01…06; F-10-07 hoãn (cần #24 đợt 2 và hộp sự kiện lõi A-55). Prompt 26 giữ chua-sinh.
2. Số tiền mặt của ca đọc qua giao diện `ITransactionCashReader` (hiện thực đọc thẳng bảng Transaction; bằng 0 tới khi có #31 Folio). Giao diện nằm ở BE module để #31 thay thế sau.
3. Khoản chi tiền mặt (ShiftCashMovement, #27) chưa có: kiểm «còn khoản chi chờ xác nhận» luôn đạt; ghi rõ ở mã và decisions để #27 nối vào.
4. Cảnh báo nội bộ (EV-14, EV-10 …) phát qua `IEventPublisher` trong tiến trình; chưa có ai nhận (#45 đợt 2).
5. KHÔNG Xuất / Nhập Excel (SRS «không xuất file» — listStandard.exclude: export, import). Báo cáo bàn giao in bằng hộp in của trình duyệt.
6. Quyền: Index · Detail + riêng Open · Close · WithdrawClose · Approve · Reject · ForceClose (+ quyền sửa tham số theo F-10-06). Không cấp quyền cho vai trò (điều phối làm).
7. Idempotency: các lệnh ghi dùng RequestId / CommandRequest theo đặc tả; áp lessons #22 (mã sinh một lần theo ý định, helper FE `features/shared/request-intent.util.ts`).
8. Màn phức tạp (M2, M13, M15, M16) ⇒ HOÃN UI/UX: ux/kinds + control có sẵn, không CSS riêng; ghi nợ.
9. Không thêm màn / tính năng nào khác.
```
- Quy ước dự án: `_contracts/_architecture/_session/conventions.md` (H1: `IHotelScoped` + `HotelScopedRepository`; không `UpdateWhereAsync` / `ExecuteUpdate`; khoá ngoại tới entity theo khách sạn qua `RequireSameHotelAsync`).
- Khoá ngày hệ thống dùng lại mẫu của #40 StockTransfer nếu đặc tả cần (`Persistence/StockTransferRepository.Locks.cs`); ca độc lập ngày kinh doanh (F-10-02) nên phần lớn KHÔNG cần.
- Mẫu gần nhất: trang cấu hình — DeclarationSetting / NotificationSetting; nghiệp vụ có trạng thái + hàng loạt + RequestId — StockTransfer (#40), RoomBlock (#12).
