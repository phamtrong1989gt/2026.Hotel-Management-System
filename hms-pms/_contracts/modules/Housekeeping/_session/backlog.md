# Backlog — Housekeeping

Việc vibe sắp làm và **đề xuất cho lõi** (không tự vá lõi — ghi ở đây + RULE-DEBT nếu là luật). Mỗi mục: mô tả · loại (VIBE/FIX/SPEC/LÕI) · lớp (BE/FE/spec).

- [x] K67 — bên nhận EV-27 (hoàn tác Check-out): nối `IEventHandler<…UndoCheckedOut…>` khi module Đặt phòng #28 phát lớp sự kiện; luật sẵn ở `HousekeepingAutoRules.ShouldRestoreOnUndoCheckout`, test bỏ qua `HousekeepingEventHandlerTests.HoanTacCheckOut_BenNhanEv27_ChoNguonSuKien` (decisions #8) · VIBE · BE — XONG 2026-12-03 (A-146): HousekeepingCheckOutUndoneHandler + test hành vi
- [ ] Lô từ hộp đơn MOD-06 (EP-16): nhận phòng-đơn, ánh xạ sang phòng, `NO_ROOM` cho phòng-đơn chưa có phòng (R-05-03-15, -22) — chờ khung lô của MOD-06 · VIBE · BE+FE
- [ ] EV-10 không đồng bộ + `EventInbox` khoá `EventId` khi lõi có outbox (A-55) — hiện chạy đồng bộ trong TX-08 (decisions #7) · LÕI · BE
- [ ] Hai cột phụ bảng nền tảng (trạng thái đích của lô ở `BatchOperation`, giá trị mong đợi của dòng ở `BatchOperationItem`) bằng migration GĐ 6 (F-05-03 Tác động bảng) rồi bỏ cách đọc đích từ `OperationType` (decisions #3, #4) · SPEC · BE
- [ ] Lô chạy nền + thăm dò tiến độ (thanh «Đã xử lý X/Y · lô a/b» thật) khi lõi có hàng đợi việc nền cho DC-13 (decisions #6) · LÕI · BE+FE
- [ ] Điểm vào Lịch phòng / Bảng phòng (F-05-01 / 02) mở M1 / M3 khi hai màn đó được sinh — lưới `housekeeping` là điểm vào tạm (decisions #1) · VIBE · FE
- [ ] (ghi chú từ RoomPlan VIBE 2026-12-06) Màn Sơ đồ phòng (`features/main/room-plan`) GỌI API module này: QuickUpdate / Update / BatchUpdate / BatchRetry / BatchResume (+ HousekeepingService FE) — đổi hợp đồng các lệnh này phải báo RoomPlan; điểm vào «Lịch phòng / Bảng phòng» (decisions #1) nay đã có ở RoomPlan; phiên kiểm thử RoomPlan để lại 2 dòng lịch sử buồng phòng của phòng 202 trên dev DB (Bẩn→Đang dọn→Bẩn) · RoomPlan
- [ ] (FIX hộp lô 2026-12-09, đọc mã, chưa sửa) Mở hộp lô khi GetContext lỗi: không thông báo của module, nút Xác nhận khoá tới khi mở lại hộp; «Chọn tất cả theo bộ lọc» (`openBatchForFilter`) cũng không bắt lỗi SelectAll · FIX · FE
- [ ] (FIX hộp lô 2026-12-09, đọc mã, chưa sửa) Đóng hộp khi lô còn chạy: lưới tải lại NGAY (trước khi lô xong) và kết quả về sau không báo gì; Sơ đồ phòng thì có báo · VIBE · FE
- [ ] (FIX hộp lô 2026-12-09, đọc mã, chưa sửa) Bảng đọc lại giữa lúc lô còn chạy hiện «Chưa xử lý», không có nút đọc lại — phải đóng hộp · VIBE · FE
- [x] (từ RoomPlan 2026-12-08) `HousekeepingEditComponent` đè ghi chú buồng phòng — ĐÃ KIỂM + SỬA 2026-12-09 (decisions #20, `housekeeping-edit.test.mjs`): người khác đổi ghi chú rồi mình lưu đè = ĐÚNG; nạp chi tiết lỗi / chưa xong mà ghi được = KHÔNG · RoomPlan
- [ ] (FIX hộp M1 2026-12-09, đọc mã) Máy chủ `Update` không so ghi chú: người khác ghi đúng giữa lần đọc lại và lần ghi của hộp vẫn bị đè — muốn kín phải có giá trị mong đợi của ghi chú / rowversion ở BE (hộp RoomPlan cùng giới hạn) · VIBE · BE+FE
- [ ] (FIX hộp M1 2026-12-09, chưa sửa) Nạp chi tiết lần đầu lỗi: hộp vẫn hiện giá trị của dòng lưới, hai nút lưu bấm được, lệnh đi thiếu giá trị mong đợi và bị máy chủ từ chối (không ghi gì); không có «Thử lại» · VIBE · FE
- [ ] (FIX hộp M1 2026-12-09, đọc mã, chưa sửa) Chân hộp M1 không khai `[jumpToInvalid]="true"`: ghi chú quá 500 ký tự thì hai nút lưu bị khoá thay vì bấm được và đưa tới ô lỗi (form-dialog.md; F-05-03 «bấm Lưu không gửi lệnh») · FIX · FE
- [ ] (rà độc lập hộp M1 2026-12-09, chưa sửa) «Tải lại» nhận `status: false` (phòng không còn / lỗi máy chủ) thì đóng hộp, mất chữ ghi chú đang gõ · FIX · FE
- [ ] (rà độc lập hộp M1 2026-12-09, chưa sửa) Sau «Lưu» giữ hộp, dòng «Cập nhật lần cuối lúc» còn giờ cũ (lấy từ lần đọc trước khi ghi) · FIX · FE
- [ ] 2026-12-09 (rà gọn phần sửa cuối: 0 blocker, 0 major) minor chưa sửa: (1) đóng hộp lô lúc đang gửi, máy chủ trả bảng có dòng lỗi / dừng vì đổi ngày thì không báo (đúng UI-05-03-9, khác Sơ đồ phòng; `batch/housekeeping-batch.component.ts` ~306); (2) dòng «Đã đổi sau đó» vốn là `NO_CHANGE` vẫn ghi lý do «Không có thay đổi» (`batch/housekeeping-batch.component.html` ~32-43) · VIBE · FE
