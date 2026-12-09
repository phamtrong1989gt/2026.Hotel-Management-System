---
module: ShiftCashMovement
version: 1
status: reviewed
trang_thai: gen
nguon: F-10-08 · prep-prompt.md (A-112) · _plan/prompts/27-ShiftCashMovement.md
---

# PRD — ShiftCashMovement (Nộp két và chi tiền mặt trong ca) — MOD-10 · F-10-08

> Quy tắc chuẩn nằm ở `_architecture/features/F-10-08-nop-ket-va-chi-tien-mat-trong-ca.md` (mã `R-10-08-*`); tệp này CHỈ trỏ và chốt phạm vi, không chép nguyên văn quy tắc.

## 0. Executive Summary
Chủ ca ghi khoản tiền mặt đưa ra khỏi két trong ca (Nộp két về két sắt / kế toán, hoặc Chi tiền mặt kèm lý do) để tiền mặt kỳ vọng lúc đóng ca khớp tiền thực có; huỷ khoản ghi nhầm (không xoá dòng); khoản Chi lớn hơn hạn mức CF-19 ghi ở «Chờ xác nhận» và người THỨ HAI xác nhận hoặc từ chối. Khoản không phải giao dịch (không `Transaction`, không thuế / hoá đơn). Đếm mù: không màn nào của chức năng hiện tổng hay tiền kỳ vọng (R-10-08-9).

## 1. Phạm vi (DEV CHỐT A-112)
| Mã | Chức năng | Key / quyền |
|---|---|---|
| F-10-08 | Xem khoản (hai bảng) | `ShiftCashMovement/Index`, `Detail` (không là key) |
| F-10-08 | Ghi khoản | K32 `AddCashMovement` — `ShiftCashMovement/Add` |
| F-10-08 | Huỷ khoản | K33 `VoidCashMovement` — `ShiftCashMovement/Void` |
| F-10-08 | Xác nhận / Từ chối khoản Chi | K34 `ConfirmCashMovement` — `Confirm` · K35 `RejectCashMovement` — `Reject` |

DEV CHỐT (A-112, chép đủ ở `_session/decisions.md` #1–#10): khoản Bị từ chối KHÔNG trừ, Chờ xác nhận VẪN trừ (OQ-M10-021); Confirm / Reject hai quyền riêng (OQ-M10-022); không Excel / chọn nhiều dòng; giữ đếm mù A-108 và khối 5a / 5b của báo cáo bàn giao (trần 200 + đếm tổng); test hành vi + đột biến mọi nhánh tiền.

## 2. Schema
1 entity sở hữu (R33): `ShiftCashMovement` (17 cột; model + EF + repository ĐÃ CÓ từ #26 — dùng lại, KHÔNG đổi cột). Bảng ngoài: `Shift` · `ShiftSetting` (CF-19) · `TimeSystem` (khoá chia sẻ) · `Hotel` (CF-31) · `CommandRequest` (RequestId). Chi tiết: `model.yaml`; DDL nguồn `_architecture/sql-table/ShiftCashMovement.sql`.

## 5. Functions / Endpoints (8 action) — `api.yaml`
Đọc ×4: GetContext · SearchPaged (Khoản của ca) · SearchPending (Chi chờ xác nhận) · GetById. Ghi ×4: Add (K32) · Void (K33) · Confirm (K34) · Reject (K35).

## 6. Validation / 9. Edge cases (trỏ quy tắc)
- Số tiền số nguyên đồng 1..13 chữ số (R-10-08-4); Lý do 1–500 sau khi cắt (R-10-08-5); Người nhận ≤ 200, chỉ Nộp két, trống ⇒ NULL, khoản Chi gửi kèm ⇒ từ chối (R-10-08-6); Loại ngoài 0 / 1 ⇒ TYPE_INVALID.
- Hạn mức CF-19: Chi > hạn mức ⇒ Chờ xác nhận (không chặn); bằng hạn mức / CF-19 trống / Nộp két ⇒ ghi thẳng (R-10-08-10).
- CA_CHUA_MO / CA_CHO_DUYET không lưu RequestId; ERR-STATE (ca đổi lúc chờ khoá, khoản đã huỷ / đã quyết / Bị từ chối) lưu; ERR-BUSY không lưu (R-10-08-2, 14, 16, 22, 23).
- Người xác nhận = người chi ⇒ SAME_USER (R-10-08-15). Khách sạn khác ⇒ 403 (R-10-08-28).
- Đếm mù (R-10-08-9, A-108): không DTO / thông điệp nào của module trả tổng nộp, tổng chi hay tiền kỳ vọng.

## 7. Permission matrix
| Action | Quyền |
|---|---|
| GetContext · SearchPaged · SearchPending | Index |
| GetById | Detail |
| Add | Add (K32) |
| Void | Void (K33) |
| Confirm | Confirm (K34) |
| Reject | Reject (K35) |

## 8. State machine
Khoản: — → `KT.HieuLuc` (ApprovalStatus trống) hoặc `KT.ChoXacNhan` (0) [K32]; `KT.ChoXacNhan` → `KT.DaXacNhan` (1) [K34] / `KT.BiTuChoi` (2, cuối) [K35]; `KT.HieuLuc` / `KT.ChoXacNhan` / `KT.DaXacNhan` → `KT.DaHuy` (IsVoided) [K33]. Xem `flow.md`.

## 11. CategoryData
Không `[CategorySql]` / cache (entity theo khách sạn — A-84 mục 4). Enum: `EShiftCashMovementType`, `EShiftCashApprovalStatus` (đã có).

## 12. Màn hình (F-10-08 mục Giao diện, dev duyệt 2026-11-21)
| # | Màn | Loại | Dùng action |
|---|---|---|---|
| M1 | Trang «Nộp két và chi tiền mặt» — tab «Khoản của ca» (route `shift-cash-movement`) + tab «Chi chờ xác nhận (n)» (route `shift-cash-movement/pending`) | list ×2 | GetContext, SearchPaged · SearchPending |
| M2 | Hộp ghi khoản (một hộp, hai chế độ theo nút Nộp két / Chi tiền mặt; dialog-md) | form-dialog create | GetContext, Add |
| M3 | Hộp huỷ khoản (ghi chú bắt buộc = lý do huỷ) | confirm | Void |
| M4 | Hộp xác nhận / từ chối khoản Chi (ghi chú bắt buộc) | confirm | Confirm, Reject |
| M5 | Hộp xem khoản (dialog-xl, chỉ đọc, footer Đóng, nút Lịch sử) | detail-dialog | GetById |
Chip trạng thái: KHÔNG (lọc Loại / Xác nhận bằng ô chọn ở hàng tìm; tab 2 chỉ một trạng thái). Không Excel, không chọn nhiều dòng.
