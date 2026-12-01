---
module: Folio
version: 1
trang_thai: gen-dot-1
nguon: F-08-01, 02, 03, 04, 10 · prep-prompt.md (A-110) · _plan/prompts/31-Folio.md
---

# PRD — Folio (Folio / sổ giao dịch của đơn) — MOD-08 · F-08-01, 02, 03, 04, 10 (đợt 1; F-08-05…09, 11 hoãn)

> Quy tắc chuẩn nằm ở `_architecture/features/F-08-0n-*.md` (mã `R-08-0n-*`); tệp này CHỈ trỏ và chốt phạm vi đợt 1, không chép nguyên văn quy tắc.

## 0. Executive Summary
Thu ngân (hoặc lễ tân — luồng phẳng) mở Folio của một đơn để xem số dư từng Folio và bill, ghi dịch vụ và bán sản phẩm, thu tiền (thanh toán, đặt cọc, hoàn tiền, công nợ đối tác), điều chỉnh một phần, ghi đền bù và giảm giá toàn đơn, huỷ giao dịch và nhập thông tin khách của bill. Mọi giao dịch nằm ở SỔ CÁI chỉ ghi thêm: không sửa, không xoá; huỷ là ghi một giao dịch đảo dấu. Giao dịch tiền mặt gắn vào ca của người ghi (MOD-10) để đối soát lúc đóng ca. Dữ liệu THEO KHÁCH SẠN.

## 1. Mục đích và phạm vi đợt 1 (A-110)
| Mã | Chức năng | Key / quyền | Đợt 1 |
|---|---|---|---|
| F-08-01 | Folio và sổ giao dịch của đơn (xem · chi tiết · thông tin khách của bill · xoá thông tin khách) | `Folio/Index` · `Detail` · `SavePageInfo` · `ClearPageInfo` | CÓ (M1–M4) |
| F-08-02 | Ghi dịch vụ và bán sản phẩm · điều chỉnh một phần · đền bù · giảm giá toàn đơn | K13 `Folio/PostService` · `AdjustPartial` · `PostCompensation` · `PostDiscount` | CÓ (M5, M6, M8, M9); M7 (ghi theo số phòng) KHÔNG |
| F-08-03 | Thanh toán, đặt cọc, hoàn tiền, công nợ đối tác | K15 `Folio/PostPayment` | CÓ (M10); M11, M12 KHÔNG |
| F-08-04 | Huỷ giao dịch | K16 `Folio/CancelTransaction` | CÓ (M13); «Huỷ và ghi lại» K18 / M14 KHÔNG |
| F-08-10 | Số trang Folio tối đa | `Folio/Edit` (R67) | CÓ (M25) |
| F-08-05 · 06 · 07 · 08 · 09 · 11 | Chuyển trang / Folio · tính tiền phòng hàng loạt · phiếu thanh toán · điều chỉnh sau Check-out · số dư và kiểm điều kiện · phiếu thu công nợ | — | KHÔNG (đợt 2–3; F-08-11 thuộc #32) |

DEV CHỐT (A-110): (1) đợt 1 = 5 chức năng trên; (2) huỷ chỉ HUỶ; (3) bán sản phẩm bật kho ghi giao dịch nhưng KHÔNG trừ kho (chờ #38); (4) EV-05 / EV-26 không phát, kiểm hoá đơn / đóng ngày / Housekeeping bỏ qua; (5) thuế phí theo R-08-02-15; (6) tiền mặt gắn đúng ca, `TransactionCashReader` giữ nguyên, có test; (7) không Xuất Excel; (8) quyền theo tên đặc tả, Create và Edit chung Edit; (9) `RequestId` + khoá + cô lập theo bài học #22, #26; (10) màn phức tạp hoãn UI/UX; (11) hai lượt agent; (12) không thêm gì khác. Chi tiết: `_session/decisions.md`.

## 2. Schema (tóm tắt — DDL ở `_architecture/sql-table/` là nguồn chuẩn)
4 entity sở hữu (R33): `Transaction` (37 cột, ĐÃ CÓ từ #15 / #26 — dùng lại, KHÔNG sửa cột / EF) · `TransactionItem` (11, ĐÃ CÓ từ #14) · `FolioPageInfo` (15, TẠO) · `FolioSetting` (9, TẠO). Bảng ngoài đọc: `Reservation`, `ReservationRoom`, `Room`, `Service`, `ServiceType`, `HotelServiceBinding`, `Product`, `ProductsService`, `Warehouse`, `Partner`, `Shift`, `TimeSystem`, `Hotel`; ghi nền tảng: `CommandRequest`. Không tạo `BatchOperation`, `BatchOperationItem`, `PartnerReceiptAllocation`.

## 3. Hợp đồng với module khác
- Ca (#26): giao dịch `IsCash` gắn `ShiftId` = ca MỞ của CHÍNH người ghi; `ITransactionCashReader` đọc lại đúng số (test `FolioCashContractTests`).
- Đơn (#28): đọc `Reservation` / `ReservationRoom` (nhóm Giữ chỗ · Đang ở · Cuối); không đổi trạng thái phòng-đơn.
- Dịch vụ (#15), sản phẩm (#16), kho (#14), đối tác: chỉ đọc; khoá ngoại qua `RequireSameHotelAsync`.
- Ngày hệ thống (#24 đợt 1): `ITimeSystemView` (VW-01) để đọc; khoá chia sẻ `TimeSystem` ở `IFolioRowLock`.
- Chưa có: hoá đơn #34 · phiếu thu công nợ #32 · RoomPlan #29 · Stock #38 · đóng ngày #24 đợt 2 — ghi chú ở `module.yaml notes.skipped`, `_session/backlog.md`.

## 4. Quyền (SSO, `Controller/Action`, A-09)
`Folio/Index` · `Detail` · `SavePageInfo` · `ClearPageInfo` · `PostService` · `AdjustPartial` · `PostCompensation` · `PostDiscount` · `PostPayment` · `CancelTransaction` · `Edit`. Hành động nhạy cảm `CancelTransaction` · `PostDiscount` · `PostCompensation` · `ClearPageInfo`: `default: deny`. Script `scripts/sql/2026-11-30_sso-098_folio.sql` (KHÔNG cấp quyền cho vai trò nào).

## 5. Màn hình (đợt 1)
M1 màn Folio của đơn (hộp toàn màn hình) · M2 chi tiết giao dịch · M3 thông tin khách của bill · M4 xoá thông tin khách của đơn · M5 thêm giao dịch dịch vụ · M6 điều chỉnh một phần · M8 ghi đền bù · M9 giảm giá toàn đơn · M10 hộp thanh toán · M13 huỷ giao dịch · M25 cấu hình số trang. UI/UX phức tạp hoãn (`ui-debt.md`).
