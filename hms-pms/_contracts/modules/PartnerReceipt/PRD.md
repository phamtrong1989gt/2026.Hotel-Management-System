---
module: PartnerReceipt
version: 1
status: reviewed
trang_thai: gen
nguon: F-08-11 · prep-prompt.md (A-115) · _plan/prompts/32-PartnerReceipt.md
---

# PRD — PartnerReceipt (Thu công nợ đối tác) — MOD-08 · F-08-11

> Quy tắc chuẩn nằm ở `_architecture/features/F-08-11-thu-cong-no-doi-tac.md` (mã `R-08-11-*`); tệp này CHỈ trỏ và chốt phạm vi, không chép nguyên văn quy tắc.

## 0. Executive Summary
Kế toán xem công nợ còn lại và tuổi nợ của từng đối tác (Receivable ghi ở F-08-03 / F-08-08), lập phiếu thu KHÔNG gắn đơn phân bổ vào các Receivable cũ nhất trước, và đảo phiếu khi ghi sai. Phiếu và phân bổ CHỈ GHI THÊM (R-08-11-8); công nợ luôn TÍNH RA, không lưu (R-08-11-10). Không tiền mặt, không ca, không Xuất Excel (R-08-11-52, UI-08-11-2).

## 1. Phạm vi (DEV CHỐT A-115)
| Mã | Chức năng | Key / quyền |
|---|---|---|
| F-08-11 | Xem công nợ đối tác, tuổi nợ, Receivable còn nợ, phiếu thu (M1, M2) | `PartnerReceipt/Index`, `Detail` (không là key) |
| F-08-11 | Thu công nợ (M3, M4) | K20 `CreatePartnerReceipt` — `PartnerReceipt/Create` |
| F-08-11 | Đảo phiếu (M5) | K21 `ReversePartnerReceipt` — `PartnerReceipt/Reverse` |

DEV CHỐT (A-115, chép đủ ở `_session/decisions.md` #1–#10): chặn thu vượt công nợ (OQ-M08-031); phân bổ cũ nhất trước, đảo phiếu chỉ ghi thêm; công nợ đọc QUA Folio (interface hẹp); không Nhập Excel / hàng loạt; Xuất Excel bị UI-08-11-2 + R-08-11-52 cấm tường minh ⇒ KHÔNG (decisions #11); không tiền mặt ⇒ không gắn ca (decisions #12).

## 2. Schema
2 entity sở hữu (R33): `PartnerReceipt` (12 cột; model + EF + repository ĐÃ CÓ — dùng lại, chỉ thêm hàm) · `PartnerReceiptAllocation` (7 cột; TẠO model + EF + repository + DbSet + DI). Bảng ngoài: `Transaction` (Receivable — chỉ qua `IFolioReceivableView` của Folio) · `Reservation` · `Partner` · `Service` · `ServiceType` · `TimeSystem` · `Hotel` (CF-31) · `CommandRequest`. Chi tiết: `model.yaml`.

## 5. Functions / Endpoints (11 action) — `api.yaml`
Đọc ×7: SearchPaged (M1) · Count (số đếm «Tất cả · Còn nợ · Hết nợ») · GetPartnerDebt (M2 KPI) · SearchReceivables (M2 nhóm 1) · SearchReceipts (M2 nhóm 2) · GetById (M2 dòng mở rộng) · GetCreateContext (M3). Xuất ×2: Export (danh sách theo bộ lọc) · ExportReceivables (khoản công nợ của một đối tác). Ghi ×2: Create (K20) · Reverse (K21). Dịch vụ trong tiến trình: `IPartnerDebtView` (VW-20, R-08-11-43…46) · `IPartnerReceiptAllocationCheck` (R-08-11-39, cho Folio).

## 6. Validation / 9. Edge cases (trỏ quy tắc)
- Số tiền số nguyên đồng 1..9,999,999,999,999 (R-08-11-18); không vượt công nợ (R-08-11-19, hai lớp — decisions #16).
- Dịch vụ Payment không tiền mặt đang dùng (R-08-11-15…17); mã tham chiếu bắt buộc theo `RequirePaymentRef` (R-08-11-20); trùng mã ⇒ cảnh báo mềm (R-08-11-21).
- Phân bổ: 0..phần còn nợ, nguyên đồng, tổng ≤ số tiền, ≤ 200 dòng, dòng trùng cộng dồn (R-08-11-24…27, decisions #15).
- RequestId / ERR-DUP / ERR-STATE / ERR-DAY / ERR-INPUT / ERR-BUSY (R-08-11-32…34).
- Đảo phiếu: lý do 1–500; không đảo phiếu đảo / phiếu đã đảo (R-08-11-35…37).
- Khách sạn khác ⇒ HOTEL_MISMATCH (R-08-11-3); đối tác mặc định / hết nợ ⇒ NO_DEBT (R-08-11-4).

## 7. Permission matrix
| Action | Quyền |
|---|---|
| SearchPaged · GetPartnerDebt · SearchReceivables · SearchReceipts | Index |
| GetById | Detail |
| GetCreateContext · Create | Create (K20) |
| Reverse | Reverse (K21) |

## 8. State machine
Phiếu thu (không có cột trạng thái — R-08-11-2): — → `PT.DaGhi` (phiếu `Kind` 0) [K20]; `PT.DaGhi` → `PT.DaDao` (có phiếu `Kind` 1 trỏ về) [K21]. Xem `flow.md`.

## 11. CategoryData
Không `[CategorySql]` / cache (entity theo khách sạn — A-84 mục 4). Enum: `EPartnerReceiptKind` (0 Receipt, 1 Reversal).

## 12. Màn hình (F-08-11 mục Giao diện, dev duyệt 2026-11-21; thiết kế lại, dev chốt UI 2026-12-13)
| # | Màn | Loại | Dùng action |
|---|---|---|---|
| M1 | Danh sách công nợ đối tác (route `partner-receipt`) | list | SearchPaged |
| M2 | Hộp công nợ của đối tác (dialog-xl, dòng tóm tắt + hai nhóm bảng; bấm dòng phiếu mở rộng chi tiết) | detail-dialog | GetPartnerDebt, SearchReceivables, SearchReceipts, GetById |
| M3 | Hộp Thu công nợ (dialog-lg, tự phân bổ) | form-dialog create | GetCreateContext, Create |
| M4 | Xác nhận thu | confirm | Create |
| M5 | Hộp lý do đảo phiếu | confirm | Reverse |
M1 có ba lựa chọn «Tất cả · Còn nợ (mặc định) · Hết nợ» và Xuất Excel; M2 xuất khoản công nợ (dev yêu cầu 2026-12-13, thay UI-08-11-2; decisions #31, #32). Không nút Thêm, không Nhập Excel.
