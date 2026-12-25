---
module: Complaint
version: 1
status: reviewed
trang_thai: gen
nguon: F-13-01 · F-13-02 · F-13-03 · F-13-04 · prep-prompt.md (A-116) · _plan/prompts/41-Complaint.md
---

# PRD — Complaint (Khiếu nại và đền bù) — MOD-13 · F-13-01…04

> Quy tắc chuẩn nằm ở `_architecture/features/F-13-0n-*.md` (mã `R-13-0n-*`); tệp này CHỈ trỏ và chốt phạm vi, không chép nguyên văn quy tắc.

## 0. Executive Summary
Lễ tân ghi khiếu nại của khách gắn với MỘT đơn đặt phòng của khách sạn đang mở (loại, mức độ, phòng liên quan, mô tả), phân công người phụ trách, bắt đầu xử lý, đóng với cách xử lý, mở lại khi khách phản hồi; ghi đền bù bằng tiền qua lệnh ghi dịch vụ của Folio (CMD-02 `Normal`, dịch vụ `COMPENSATION`, số lượng −1), gắn / gỡ gắn đền bù đã ghi và hoàn tiền sau Check-out (chỉ liên kết). Danh sách lọc theo trạng thái, mức độ, loại, người phụ trách, ngày ghi nhận, có đền bù. Không xoá, không Excel, không hàng loạt.

## 1. Phạm vi (DEV CHỐT A-116)
| Mã | Chức năng | Key / quyền |
|---|---|---|
| F-13-01 | Ghi khiếu nại · Sửa khiếu nại · cảnh báo trùng | K51 `CreateComplaint` — `Complaint/Create` · sửa `Complaint/Edit` (R67) |
| F-13-02 | Ghi đền bù · gắn / gỡ gắn đền bù đã ghi | K55 `CompensateComplaint` — `Complaint/Compensate` (gắn / gỡ gắn cùng quyền) |
| F-13-03 | Chi tiết · phân công · bắt đầu · đã xử lý xong · mở lại · gắn / gỡ gắn hoàn tiền | K52 `StartComplaint` — `Start` (phân công cùng quyền) · K53 `ResolveComplaint` — `Resolve` · K54 `ReopenComplaint` — `Reopen` · gắn / gỡ hoàn tiền `Compensate` · xem `Detail` |
| F-13-04 | Danh sách và tìm kiếm | `Complaint/Index` |

HOÃN (DEV CHỐT 1): K56 (che mô tả khi nhận EV-24), GATE-11 (cảnh báo cho MOD-03), phát EV-15 (outbox lõi chờ A-55) — ghi `backlog.md`. DEV CHỐT đủ ở `_session/decisions.md` #1–#11.

## 2. Schema
1 entity sở hữu (R33): `Complaint` (19 cột; model + EF + repository ĐÃ CÓ từ #5 ComplaintCategory — dùng lại, KHÔNG đổi cột / DDL; chuyển sang `IHotelScoped` theo A-84). Bảng ngoài chỉ đọc: `Reservation` · `ReservationRoom` · `Room` · `ComplaintCategory` · `HotelServiceBinding` · `Service` · `TimeSystem` (VW-01) · `Hotel` (CF-31); `Transaction` chỉ qua Folio (VW-05, CMD-02); `CommandRequest` đọc-ghi (RequestId). DDL nguồn `_architecture/sql-table/Complaint.sql`.

## 5. Functions / Endpoints (23 action) — `api.yaml`
Đọc ×12: SearchPaged · Count · Summary · GetById · SearchReservations · ReservationOptions · GetReservation · CategoryOptions · SearchAssignees · GetCompensationContext · CompensationCandidates · RefundCandidates.
Ghi ×11: CreateComplaint (K51) · Edit · Assign · Start (K52) · Resolve (K53) · Reopen (K54) · Compensate (K55) · LinkCompensation · UnlinkCompensation · LinkRefund · UnlinkRefund.

## 6. Validation / 9. Edge cases (trỏ quy tắc)
- Ghi: đơn, loại, mức độ, mô tả bắt buộc (R-13-01-3); mô tả 1–2000 sau khi cắt (R-13-01-11); mức độ 0–2 (R-13-01-9); loại đang Sử dụng của khách sạn (R-13-01-7 / 8; đọc lại dưới khoá giữ tới commit — Xoá / Ngừng loại chen vào phải chờ, A-145); phòng-đơn thuộc đơn (R-13-01-10); cảnh báo trùng mềm, không lưu RequestId (R-13-01-15).
- Sửa: chỉ nhóm Chưa xử lý xong (R-13-01-17); đổi đơn chỉ khi hai cột giao dịch trống (R-13-01-18); so-sánh-rồi-ghi theo `Status` + `UpdatedDate` (R-13-01-19).
- Trạng thái SM-08: Open → InProgress (có người phụ trách, R-13-03-8) · Open/InProgress → Resolved (cách xử lý 1–2000, R-13-03-9) · Resolved → Open (lý do 1–500, xoá ResolvedNote / ResolvedDate, R-13-03-14). Không InProgress → Open.
- Đền bù: số tiền dương nguyên đồng, lý do 1–500, ngày mong đợi bắt buộc (R-13-02-11 / 14 / 15); trần số khách còn nợ do Folio kiểm dưới khoá đơn (R-13-02-12); đơn còn phòng-đơn Giữ chỗ / Đang ở (R-13-02-5 / 6); dịch vụ `COMPENSATION` (R-13-02-4).
- Gắn: bốn điều kiện đền bù (R-13-02-23) / năm điều kiện hoàn tiền (R-13-03-23); một giao dịch một khiếu nại (UX_Complaint_TransactionId / RefundTransactionId). Gỡ gắn: lý do 1–500 bắt buộc (R-13-02-27, R-13-03-26).
- RequestId: chỉ OK và ERR-STATE lưu (R-13-01-20, R-13-02-17, R-13-03-17); ERR-DUP trả kết quả lần đầu.
- Khách sạn khác ⇒ 403 / «Dữ liệu không tồn tại» (A-84); danh sách «Có đền bù» > 1.000 ⇒ từ chối (R-13-04-9).

## 7. Permission matrix
| Action | Quyền |
|---|---|
| SearchPaged · Count · Summary · SearchReservations · ReservationOptions · GetReservation · CategoryOptions · SearchAssignees | Index |
| GetById | Detail |
| CreateComplaint | Create (K51) |
| Edit | Edit (R67) |
| Assign · Start | Start (K52) |
| Resolve | Resolve (K53) |
| Reopen | Reopen (K54) |
| Compensate · LinkCompensation · UnlinkCompensation · LinkRefund · UnlinkRefund · GetCompensationContext · CompensationCandidates · RefundCandidates | Compensate (K55) |

## 8. State machine
`EComplaintStatus` (SM-08): — → `KN.Mo` (0) [K51]; `KN.Mo` → `KN.DangXuLy` (2) [K52]; `KN.Mo` / `KN.DangXuLy` → `KN.DaXong` (1) [K53]; `KN.DaXong` → `KN.Mo` [K54]; K55 giữ trạng thái. Xem `flow.md`.

## 11. CategoryData
Không `[CategorySql]` / cache (entity theo khách sạn — A-84 mục 4). Enum: `EComplaintSeverity`, `EComplaintStatus` (đã có), `EComplaintCompensationFilter` (mới — bộ lọc Có đền bù).

## 12. Màn hình (F-13-0n mục Giao diện, dev duyệt 2026-11-21)
| # | Màn | Loại | Dùng action |
|---|---|---|---|
| M15 | Danh sách khiếu nại (route `complaint`) — chip trạng thái + bộ lọc nâng cao (bỏ ba thẻ đếm 2026-12-11) | list | SearchPaged, Count, CategoryOptions, SearchAssignees |
| M1 | Hộp Ghi / Sửa khiếu nại (dialog-lg) | form-dialog | ReservationOptions, GetReservation, CategoryOptions, CreateComplaint, Edit |
| M2 | Hộp cảnh báo trùng (dialog-md) | confirm | CreateComplaint |
| M9 | Chi tiết khiếu nại (dialog-xl, chỉ đọc, footer Đóng) — gồm khối Đền bù (M3) và Hoàn tiền | detail-dialog | GetById, Start |
| M10 | Hộp phân công (dialog-md) | form-dialog | SearchAssignees, Assign |
| M11 | Hộp đã xử lý xong (dialog-md) | form-dialog | Resolve |
| M12 | Hộp mở lại (dialog-md) | form-dialog | Reopen |
| M4 | Hộp ghi đền bù (dialog-lg) | form-dialog | GetCompensationContext, Compensate |
| M5 | Hộp xác nhận ghi đền bù (dialog-md) | confirm | Compensate |
| M6 | Hộp gắn đền bù đã ghi (dialog-xl) | form-dialog | CompensationCandidates, LinkCompensation |
| M7 | Hộp xác nhận gắn (dialog-md) | confirm | LinkCompensation |
| M8 | Hộp gỡ gắn đền bù (confirmWithNote, dialog-md) | confirm | UnlinkCompensation |
| M13 | Hộp gắn hoàn tiền (dialog-xl) | form-dialog | RefundCandidates, LinkRefund |
| M14 | Hộp gỡ gắn hoàn tiền (confirmWithNote, dialog-md) | confirm | UnlinkRefund |
Chip trạng thái: CÓ (cột `status`, chọn nhiều; «Chưa xử lý xong» = Open + InProgress chọn sẵn ở FE — decisions #17). Không Excel, không chọn nhiều dòng, không xoá. UI/UX màn phức tạp HOÃN (DEV CHỐT 9) — nợ ghi ở `ui-debt.md` lượt FE.
