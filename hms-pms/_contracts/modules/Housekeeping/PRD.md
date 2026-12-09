---
module: Housekeeping
modulePrefix: App
moduleName: Main
status: reviewed
source: prep-prompt.md (DEV CHỐT A-117, 2026-12-01) · F-05-03 (dev duyệt 2026-11-21, A-81)
---

# PRD — Housekeeping (Cập nhật trạng thái buồng phòng) — MOD-05 · F-05-03 · module #30

> Nguồn sự thật: `_architecture/features/F-05-03-cap-nhat-trang-thai-buong-phong.md` (R-05-03-1…39 — KHÔNG chép lại, chỉ trích mã) + `prep-prompt.md` (DEV CHỐT A-117) + `_session/decisions.md`.

## 1. Mục đích
Nhân viên buồng phòng / lễ tân / GM đổi trạng thái buồng phòng (Dirty · Cleaning · Clean · Inspected · DoNotDisturb) và ghi chú buồng phòng của MỘT phòng (M1), đổi nhanh trên màn nhỏ (M2), hoặc đặt trạng thái cho NHIỀU phòng theo lô (M3, M4) — key K65. Hệ thống tự đặt Dirty khi Check-out (EV-08), phòng cũ khi Đổi phòng (EV-04), phòng đang ở khi đóng ngày nếu CF-27 bật (EV-10) — key K66; trả trạng thái khi hoàn tác Check-out (EV-27) — key K67 (chỗ cắm, chưa có sự kiện).

## 2. Thuộc tính
- Module KHÔNG sở hữu bảng: ghi đúng ba cột `Room.HousekeepingStatus`, `Room.HousekeepingNote`, `Room.HousekeepingUpdatedAt` (R-05-03-3); KHÔNG ghi `Room.UpdatedDate/UpdatedUser`.
- Theo khách sạn (H1, A-83/84): mọi đọc / ghi qua repository có phạm vi; phòng khách sạn khác ⇒ 403 (R-05-03-2).
- Quyền: `Housekeeping/Index` (đọc) · `Housekeeping/Update` (K65 — cả đổi nhanh, lô, thử lại, tiếp tục — R-05-03-38). K66 / K67 không quyền. Không Xuất / Nhập Excel (A-117 mục 5).
- Bảng dùng chung tạo ở lượt này: `BatchOperation`, `BatchOperationItem` (model + EF + repository, trung tính để module khác dùng lại).

## 3. SQL
Đọc tại chỗ (không dán DDL): `_architecture/sql-table/Room.sql` (ba cột buồng phòng), `BatchOperation.sql`, `BatchOperationItem.sql`, `CommandRequest.sql`, `Hotel.sql` (CF-10 `MaxRoomsPerReservation`, CF-11 `BatchChunkSize`, CF-27 `ResetHousekeepingOnDayClose`, CF-31 `GateRunTimeoutSeconds`), `TimeSystem.sql`, `Zone.sql`, `Floor.sql`, `RoomType.sql`, `RoomAdvancedNote.sql`, `AdvancedNote.sql`, `ReservationRoom.sql`.

## 4. Cây thực thể
- Root (dùng chung, KHÔNG sở hữu): `Room` — chỉ ba cột buồng phòng.
- Bảng dùng chung (tạo mới): `BatchOperation` (1) — (N) `BatchOperationItem` (khoá (BatchId, ItemNo)); KHÔNG có API con riêng: bảng kết quả lô đọc qua `GetBatch` (phân trang ở giao diện, ≤ 1000 dòng / lệnh do CF-10 × số lô).
- Tra cứu: `Zone`, `Floor`, `RoomType`, `RoomAdvancedNote` + `AdvancedNote`, `ReservationRoom` (EV-10), `Hotel`, `TimeSystem` (VW-01), `CommandRequest` (DC-08).

## 5. Chức năng / nút
Cập nhật một phòng (Lưu, Lịch sử) · Đổi nhanh 5 nút · Đặt trạng thái nhiều phòng (Xác nhận, Thử lại dòng lỗi, Tiếp tục, Sao chép danh sách lỗi) · Chọn tất cả theo bộ lọc.

## 6. Kiểm hợp lệ
R-05-03-4 (trạng thái 0–4 bắt buộc), R-05-03-7 (ghi chú ≤ 500 sau khi cắt đầu cuối), R-05-03-8 / 9 (thứ tự so dưới khoá: KHÔNG ĐỔI → ERR-STATE → ghi), R-05-03-10 (ERR-BUSY), R-05-03-16…23 (lô).

## 7. Quyền
| Action | Quyền |
|---|---|
| SearchPaged · Count · GetById · GetContext · SelectAll · GetBatch | Index |
| Update · QuickUpdate · BatchUpdate · BatchRetry · BatchResume | Update |

## 8. Trạng thái
`EHousekeepingStatus` chuyển tự do 5 × 5 (R-05-03-5) — không máy trạng thái chặn. Lô: `EBatchStatus` (SM-09: Running → Completed | CompletedWithErrors | StoppedByDayError; Thử lại / Tiếp tục ⇒ Running). Dòng: `EBatchItemResult` (NotProcessed · Processed · Skipped · Error).

## 9. Ca biên
Xem «Ngoại lệ & mã lỗi» của F-05-03 (NO_CHANGE, ROOM_INACTIVE, ERR-STATE, ERR-BUSY, ERR-DAY, ERR-DUP, BATCH_STATE_INVALID, HANDLER_FAILED) + decisions #3–#11.

## 10. Ghi chú
EV-16 / EV-26 phát qua `IEventPublisher` H3 (chưa outbox — A-55). EV-10 đồng bộ trong TX-08 (decisions #7). EV-27 (K67) nhận đồng bộ qua HousekeepingCheckOutUndoneHandler (A-146, decisions #17). Lô từ hộp đơn MOD-06 (EP-16, `NO_ROOM`) chưa nối — backlog.

## 11. CategoryData
`EHousekeepingStatus` (đã có ở `Domain/Room.cs`, `[CategoryEnum]`, khoá FE `housekeepingStatuses`).

## 12. Màn hình (F-05-03 Giao diện, dev duyệt 2026-11-21; decisions #1)
| Màn | Loại | Dùng |
|---|---|---|
| `HousekeepingList` — lưới phòng (route `housekeeping`) + hàng chip theo Buồng phòng + chế độ gọn (M2: 5 nút `ct-choice-group` trên mỗi hàng) + chọn nhiều | list | SearchPaged, Count, GetContext, SelectAll, QuickUpdate |
| M1 `HousekeepingForm` — hộp cập nhật một phòng (dialog-md, chỉ Sửa) | form-dialog | GetById, Update |
| M3 `HousekeepingBatchDialog` — đặt trạng thái nhiều phòng (dialog-xl, Chọn → Kết quả) | form-dialog | GetContext, BatchUpdate, BatchRetry, GetBatch |
| M4 `HousekeepingResumeConfirm` — xác nhận tiếp tục lô (dialog-md) | confirm | GetContext, BatchResume |

Hàng chip: cột chính `housekeepingStatus` (Tất cả + 5 trạng thái, chọn nhiều).
