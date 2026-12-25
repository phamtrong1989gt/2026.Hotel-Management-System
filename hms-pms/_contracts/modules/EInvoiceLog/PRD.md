---
bmad_artifact: PRD
module: EInvoiceLog
modulePrefix: App
moduleName: Main
version: 1
status: approved            # dev «chốt» 2026-12-03 (A-147) — prep-prompt.md DEV CHỐT 1–9
sources: [prep-prompt.md, ../../_plan/prompts/35-EInvoiceLog.md, F-09-06 (R-09-06-1…56), sql-table/EInvoice*.sql, conventions.md (H1, A-83, A-84)]
created_by: pt-dev (gen-module #35, lượt 1 spec + be)
---

# PRD — EInvoiceLog (Tra cứu hoá đơn và nhật ký nhà cung cấp — MOD-09 · F-09-06)

## 0. Executive Summary
Chức năng CHỈ ĐỌC của hoá đơn điện tử cho Kế toán: tra cứu mọi hoá đơn của khách sạn đang mở (mọi trạng thái), xem chi tiết và chuỗi quan hệ, xem nhật ký gọi nhà cung cấp và nội dung gửi / nhận (quyền riêng), tra bill đã lập hoá đơn. Kèm phần HỆ THỐNG còn thiếu của F-09-06: kiểm GATE-07 / GATE-09 phía hoá đơn (Folio hỏi), khung nhìn VW-12 cho MOD-15. M6 «Xem hoá đơn đã phát hành» HOÃN (DEV CHỐT 1).

## 1. Mục đích
Nguồn: F-09-06 (Luồng chính), R-09-06-1…56. Đọc bảng của #34 (EInvoice và bảng con) — KHÔNG ghi bảng nghiệp vụ nào (M6 hoãn nên không có dòng `EInvoiceProviderLog` Action 8). Ghi duy nhất: `adm.Log` khi xem payload (R-09-06-25, 26).

## 2. Schema attributes (vocabulary)
- audit: AUD2 (CreatedDate, CreatedUser — bảng chỉ ghi thêm, R-09-06-56)
- naturalKey: không (khoá máy chủ)
- permission: sso — `EInvoiceLog/Index · Detail · LogIndex · ViewPayload · Locks` (DEV CHỐT 3; ViewPayload mặc định KHÔNG cấp — R-09-06-3)
- volume: medium (hoá đơn / log theo khách sạn, phân trang máy chủ DC-14)
- crud: read-only (KHÔNG Create / Edit / Delete / Export / Import — R-09-06-2, BR-M09-092, DEV CHỐT 4)

## 3. SQL DDL
Đọc từ `_architecture/sql-table/` (KHÔNG dán DDL): EInvoiceProviderRef.sql (7 cột), EInvoiceProviderLog.sql (11 cột) — chủ định nghĩa; EInvoice, EInvoiceItem, EInvoiceItemSource, EInvoiceReservation, EInvoiceTaxSummary, EInvoiceProviderConfig, EInvoiceProviderConfigValue, EInvoiceSetting, Hotel, Reservation, ReservationRoom, TimeSystem, Transaction — chỉ đọc. Model + EF + repository + DbSet + DI ĐÃ CÓ (#33 / #34): DÙNG NGUYÊN, chỉ THÊM hàm đọc.

## 4. Entity tree
```
EInvoiceProviderRef (root KỸ THUẬT, shared — chủ: EInvoice #34; chỉ để khung controller)
├── EInvoiceProviderLog   (cùng chủ #34; đọc ở M3 / M4)
└── (đọc) EInvoice ── EInvoiceItem ── EInvoiceItemSource
                  ├── EInvoiceReservation (bill + IsLocked)
                  └── EInvoiceTaxSummary
    (đọc) EInvoiceSetting (RetentionYears) · TimeSystem (VW-01) · Reservation · ReservationRoom (VW-03) · Transaction (VW-05)
```

## 5. Functions / Endpoints (mức nghiệp vụ)
### 5.1 Tra cứu hoá đơn (M1) — R-09-06-4…12, 41, 43
Lọc: Trạng thái, Số hoá đơn, Người mua (tên / MST), Mã đặt phòng, khoảng Ngày hoá đơn, Loại, Người huỷ, Môi trường, Hết thời hạn lưu, «Hoá đơn cần xem lại» (+ ngày D, mốc ký). Mới tạo nhất trước, 20 dòng / trang (10 · 20 · 50). Chip trạng thái + thẻ quá hạn lưu đếm theo khách sạn ([9.1](#91-bộ-lọc-kiểm-đóng-ngày-khớp-na-30)).
### 5.2 Chi tiết hoá đơn (M2) — R-09-06-13…20, 43
Chỉ đọc: thông tin chung, người mua (số giấy tờ nguyên văn — D90), dòng + bảng kê nguồn, tổng hợp thuế, bill, mã định danh nhà cung cấp, lịch sử trạng thái, chuỗi quan hệ.
### 5.3 Nhật ký nhà cung cấp (M3) và xem nội dung (M4) — R-09-06-21…27
Danh sách log mới nhất trước; xem payload cần quyền riêng, cắt 20000 ký tự, ghi `adm.Log` (không nội dung), phản hồi `no-store` ([9.2](#92-xem-payload-của-dòng-không-có-nội-dung)).
### 5.4 Bill đã lập hoá đơn (M5) — R-09-06-28, 29
Tra theo mã đặt phòng HOẶC mã giao dịch; mỗi bill doanh thu kèm hoá đơn đang giữ khoá hoặc «Chưa lập hoá đơn còn hiệu lực» ([9.3](#93-giao-dịch-đã-huỷ--mã-không-thuộc-khách-sạn)).
### 5.5 Phần hệ thống (không có nút) — R-09-06-44, 45, 47…55
GATE-07 (huỷ / chuyển trang / chuyển Folio) và GATE-09 (ghi giao dịch tiền) — Folio hỏi qua `IFolioInvoiceLockGate`; không có kiểm trong Đóng ngày (dev 2026-12-13: hoá đơn điện tử không liên quan đến đóng ngày); VW-12 cho MOD-15 (chưa nối bên đọc). GATE-12 đã có (#34, A-146).

## 6. Validation rules
Khoảng ngày Từ ≤ Đến (DATE_RANGE_INVALID); `SignedFrom` ≤ `SignedTo`; M5 cần ít nhất một mã (REQUIRED); VW-12 tối đa 100 mã đơn (LIST_TOO_LONG). Cỡ trang kẹp 1…50.

## 7. Permission matrix
| Hành động | Quyền | Ghi chú |
|---|---|---|
| Danh sách, đếm, ngữ cảnh | `EInvoiceLog/Index` | M09-F06-VIEW |
| Chi tiết | `EInvoiceLog/Detail` | có dữ liệu người mua (D90) |
| Nhật ký nhà cung cấp | `EInvoiceLog/LogIndex` | M09-F06-VIEW_LOG |
| Xem nội dung gửi / nhận | `EInvoiceLog/ViewPayload` | `default: deny` (R-09-06-3) |
| Bill đã lập hoá đơn | `EInvoiceLog/Locks` | M09-F06-VIEW_LOCKS |

## 8. State machine
Không có (chỉ đọc). Trạng thái hoá đơn SM-02 của #34 chỉ được HIỂN THỊ.

## 9. Edge cases
### 9.1 Bộ lọc «Hoá đơn cần xem lại»
- Trigger: người dùng chọn giá trị 1 / 2 / 3 của bộ lọc «Hoá đơn cần xem lại».
- Detection: ba điều kiện truy vấn R-09-06-47…49 (R-09-06-11).
- Handling: liệt kê đầy đủ, phân trang, không cắt 200.
- Confidence: ✅ (F-09-06).
### 9.2 Xem payload của dòng không có nội dung
- Trigger: gọi thẳng API xem payload với dòng không có `RequestPayload` / `ResponsePayload`.
- Detection: cả hai trống.
- Handling: từ chối NO_PAYLOAD «Dòng nhật ký này không có nội dung gửi và nhận», không ghi nhật ký.
- Confidence: ⚠️ Verify (câu [AI đề xuất] của tệp chức năng).
### 9.3 Giao dịch đã huỷ / mã không thuộc khách sạn
- Trigger: M5 tra mã giao dịch ở trang 100, hoặc mã của khách sạn khác.
- Detection: trang 100 / không tìm thấy trong phạm vi khách sạn.
- Handling: «Giao dịch đã huỷ, không thuộc bill nào» / «Không tìm thấy bill nào» — không lộ dữ liệu khách sạn khác.
- Confidence: ✅ (R-09-06-29).

## 10. Notes
Số đợt (D87): nhật ký nhà cung cấp hiện chỉ có dòng của bộ GIẢ LẬP (#34). Bộ lọc loại 3 chạy vì #34 đã có lối ký (R-09-06-54 «khi đợt sau thêm F-09-02 các kiểm tự có kết quả»).

## 11. CategoryData
Enum dùng lại của #34: EInvoiceStatus, EInvoiceType, EInvoiceEnvironment, EInvoiceProviderLogAction, EInvoiceRelationType, ETaxRateType, EInvoiceBuyerIdType, EPaymentMethodType. Enum MỚI: `EInvoiceNightCheckFilter` (0 Không lọc · 1 Lệch nguồn · 2 Ký chưa phát hành quá 24 giờ · 3 Nháp của đơn hoàn tất — R-09-06-10).

## 12. Screen inventory
Một trang `e-invoice-log`, HÀNG TAB (U21):
- M1 `EInvoiceLogInvoiceList` (list, tab Hoá đơn) — SearchPaged, Count, GetContext, GetById.
- M2 `EInvoiceLogInvoiceDetail` (detail-dialog, fullscreen, 4 nhóm xếp dọc không tab — dev 2026-12-24, KHÔNG footer) — GetById.
- M3 `EInvoiceLogProviderLogList` (list, tab Nhật ký nhà cung cấp) — LogSearchPaged, ViewPayload.
- M4 `EInvoiceLogPayloadView` (detail-dialog, xl, footer Đóng) — ViewPayload.
- M5 `EInvoiceLogLockList` (list, tab Bill đã lập hoá đơn) — SearchLocks.
- M7 `EInvoiceLogNightCheckFilter` (hộp tự dựng dialog-md: Đặt lại · Huỷ · Áp dụng) — GetContext.
KHÔNG M6 (DEV CHỐT 1).

---
Dev verify: ✔ dev «chốt» 2026-12-03 (A-147). Bước kế: `/analyst Module:EInvoiceLog`.
