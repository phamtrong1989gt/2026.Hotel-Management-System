---
module: Shift
version: 2
trang_thai: gen-dot-2
nguon: F-10-01…07 · prep-prompt.md (A-104) · prep-prompt-f1007.md (A-126) · _plan/prompts/26-Shift.md
---

# PRD — Shift (Ca làm việc) — MOD-10 · F-10-01…06 (đợt 1) · F-10-07 (đợt 2, A-126)

> Quy tắc chuẩn nằm ở `_architecture/features/F-10-0n-*.md` (mã `R-10-0n-*`); tệp này CHỈ trỏ và chốt phạm vi đợt 1, không chép nguyên văn quy tắc.

## 0. Executive Summary
Thu ngân (hoặc lễ tân — luồng phẳng) mở ca với tiền mặt đầu ca để mọi giao dịch tiền mặt của người đó được gắn vào ca và đối soát lúc đóng ca. Đóng ca MỘT bước (decisions #39 / #40: «Ca của tôi» luôn hiện bảng tiền phải có trong két, gõ số đếm thấy chênh lệch ngay rồi đóng); chênh lệch lớn hơn ngưỡng CF-05 cần người thứ hai duyệt hoặc từ chối; quản lý đóng cưỡng bức ca quên đóng; mọi người xem danh sách ca và in báo cáo bàn giao; quản lý đặt sáu tham số kiểm soát ca. Một người dùng chỉ có TỐI ĐA một ca chưa đóng mỗi khách sạn.

## 1. Mục đích và phạm vi đợt 1 (A-104)
| Mã | Chức năng | Key / quyền | Đợt 1 |
|---|---|---|---|
| F-10-01 | Mở ca · Sửa tiền đầu ca | K26 `Shift/Open` | CÓ (M1, M2, M3) |
| F-10-02 | Đóng ca (phiếu một bước, decisions #39) · Rút yêu cầu | K27 `Shift/Close`, K28 `Shift/WithdrawClose` | CÓ (M4–M7) |
| F-10-03 | Duyệt chênh lệch ca | K29 `Shift/Approve`, K30 `Shift/Reject` | CÓ (M8–M11) |
| F-10-04 | Đóng cưỡng bức | K31 `Shift/ForceClose` | CÓ (M12, M13) |
| F-10-05 | Danh sách ca và báo cáo bàn giao | đọc / in — `Index`, `Detail` | CÓ (M14, M15) |
| F-10-06 | Ngưỡng chênh lệch và tham số kiểm soát | `Shift/Edit` (R67) | CÓ (M16, M17) |
| F-10-07 | Kiểm tra ca cho cổng chặn và mốc đóng ngày | K36 hệ thống — không quyền (R-10-07-1, 38) | ĐỢT 2 (A-126): bên nhận EV-10 / EV-11 → `ShiftDayCut`; kiểm GATE-05 NA-11…14 (NA-08 có sẵn từ #24) + GATE-06; báo cáo bàn giao chia theo ngày kinh doanh. KHÔNG làm: màn nhật ký mốc M10-F07-VIEW (decisions #26), GATE-09 / GATE-07 (Folio #31 tự gắn ca), VW-11 (chưa người đọc), outbox (A-55) |

DEV CHỐT (A-104): (1) đợt 1 = F-10-01…06; (2) số tiền mặt đọc qua `ITransactionCashReader` (đọc bảng Transaction; bằng 0 tới khi #31); (3) khoản chi tiền mặt (#27) chưa có — kiểm «còn khoản chi chờ» luôn đạt; (4) cảnh báo EV-14 phát trong tiến trình qua `IEventPublisher`; (5) KHÔNG Xuất / Nhập Excel; (6) quyền Index · Detail · Open · Close · WithdrawClose · Approve · Reject · ForceClose (+ Edit tham số); (7) RequestId theo ý định (bài học #22); (8) UI/UX M2, M13, M15, M16 hoãn; (9) không thêm màn / tính năng khác.

DEV CHỐT (A-126, đợt 2 — chép ở `_session/decisions.md` #17…22): (1) bên nhận EV-10 / EV-11 ghi `ShiftDayCut`, báo cáo bàn giao chia theo ngày kinh doanh; (2) đăng ký kiểm ca vào cổng đóng ngày / mở lại ngày (NA-08 của #24 KHÔNG trùng; GATE-06 của MOD-10); (3) bên nhận ngoài giao dịch đóng ngày (A-123): giao dịch riêng, idempotent, lỗi ghi log không lan; (4) OQ-M10-043: chưa có mốc nào ⇒ CẢNH BÁO `CA_CHUA_NHAN_SU_KIEN`; (5) giữ đếm mù A-108, không đổi `ShiftCashAggregateDTO`; (6) test hành vi + đột biến.

## 2. Schema (tóm tắt — DDL ở `_architecture/sql-table/` là nguồn chuẩn)
5 entity sở hữu (R33): `Shift` (30 cột) · `ShiftOpeningEdit` (8) · `ShiftCloseRequest` (15) · `ShiftSetting` (12) · `ShiftDayCut` (9; CHỈ ghi thêm bởi bên nhận EV-10 / EV-11 — R-10-07-2…7). Bảng ngoài: `ShiftCashMovement` (#27, chỉ model + repository đọc) · `Transaction` · `ShiftDefinition` · `TimeSystem` · `Hotel` · `CommandRequest`. Chi tiết: `model.yaml`.

## 5. Functions / Endpoints (20 action) — `api.yaml`
Đọc ×11: GetCurrent · GetCloseSheet · GetCashLines · Count · GetOpenContext · SearchPaged · GetById · SearchTransactions · SearchCloseRequests · GetCloseRequestById · GetSetting. Ghi ×10: Open · EditOpening · ViewDifference · Close · WithdrawClose · Approve · Reject · ForceViewDifference · ForceClose · SaveSetting.

F-10-07 KHÔNG thêm endpoint / quyền: hai bên nhận sự kiện (`ShiftDayClosedHandler` EV-10, `ShiftDayReopenedHandler` EV-11 → `ShiftDayCutRecorder`) và năm kiểm `INightAuditCheck` (NA-11 `ShiftCashNoShiftNightAuditCheck`, NA-12 `ShiftTransactionLinkNightAuditCheck`, NA-13 `ShiftClosedAuditNightAuditCheck`, NA-14 `ShiftOwnOpenNightAuditCheck`, GATE-06 `ShiftDayCutReopenCheck`) chạy trong lệnh của MOD-11.

## 6. Validation / 9. Edge cases (trỏ quy tắc)
- Số tiền: số nguyên đồng 0..13 chữ số (R-10-01-8, R-10-02-6, R-10-04-6, R-10-06-4/5); lý do / ghi chú 1–500 sau khi cắt (R-10-01-22…).
- Số két của ca chưa đóng (decisions #39, thay đếm mù ở màn chủ ca): chỉ đọc qua phiếu đóng ca (quyền Close); danh sách ca vẫn để trống (R-10-05-9).
- Hai lệnh cùng lúc: chỉ mục duy nhất lọc là chốt cuối (R-10-01-7); khoá TX-14 chặn đóng ca xen giao dịch tiền (R-10-02-32).
- ERR-STATE khi `ExpectedCash` đổi (R-10-02-22), yêu cầu đã được quyết (R-10-03-7).
- Ca ĐỘC LẬP ngày kinh doanh: không so ngày hệ thống, không `ERR-DAY` (R-10-01-4).
- F-10-07: phong bì thiếu `NightAuditLogId` / `CutAt` ⇒ không ghi, log lỗi kèm `EventId` (R-10-07-6); gặp lại `EventId` hoặc (`HotelId`, `NightAuditLogId`) ⇒ bỏ qua (R-10-07-3); «mốc mới nhất» = `NightAuditLogId` lớn nhất (R-10-07-4); mốc bị Mở lại ngày SAU khi ca đóng vẫn biến khỏi báo cáo (R-10-05-21).
- Báo cáo bàn giao khối 5c trả tối đa 200 lần Sửa tiền đầu ca MỚI NHẤT (sắp tăng dần) kèm `OpeningEditCount` = tổng thật (R88, R-10-05-23).

## 7. Permission matrix
| Action | Quyền | Ghi chú |
|---|---|---|
| GetCurrent · GetOpenContext · SearchPaged · SearchCloseRequests · GetSetting | Index | đọc |
| GetById · SearchTransactions · GetCloseRequestById | Detail | báo cáo bàn giao, phụ lục, xem yêu cầu |
| Open · EditOpening | Open | K26; Sửa tiền đầu ca chung quyền (bài học #28) |
| GetCloseSheet · GetCashLines · ViewDifference · Close | Close | K27; GetCashLines = chi tiết khoản của «Tiền trong ca» (decisions #41) |
| WithdrawClose | WithdrawClose | K28 |
| Approve · Reject | Approve · Reject | K29 · K30 |
| ForceViewDifference · ForceClose | ForceClose | K31 |
| SaveSetting | Edit | F-10-06 (R67) |

## 10. Notes
- Điểm lệch so với lời giao: bảng `Shift` ở mã trước chỉ có 3 cột ⇒ #26 bổ sung 27 cột và sở hữu bảng (không đổi ba cột cũ) — xem `_session/decisions.md`.
- `CommandRequest` chưa có hai cột phụ `ShiftId` / `CountedCash` (R-10-02-35): lưu trong `ResultJson`; migration của bảng nền tảng để điều phối quyết.

## 11. CategoryData
Không có `[CategorySql]` / cache danh mục (entity theo khách sạn — A-84 mục 4). Enum: `EShiftStatus`, `EShiftCloseKind`, `EShiftCloseRequestStatus`, `ENightAuditAction`, `EShiftCashMovementType`, `EShiftCashApprovalStatus`.
