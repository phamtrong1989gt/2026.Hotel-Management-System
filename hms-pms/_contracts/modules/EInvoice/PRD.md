---
bmad_artifact: PRD
module: EInvoice
modulePrefix: App
moduleName: Main
version: 1
status: reviewed
source: prep-prompt.md (DEV CHỐT 1–12, A-144) · _plan/prompts/34-EInvoice.md · features F-09-01, F-09-02, F-09-03
---

# PRD — EInvoice (Hoá đơn điện tử: lập nháp, ký và phát hành, điều chỉnh / thay thế / huỷ)

> Ráp bởi pt-dev (gen-module #34, lượt 1 spec + be). Quy tắc nghiệp vụ CHUẨN nằm ở `_architecture/features/F-09-0n-*.md` (mã `R-09-0n-*`) — PRD chỉ trích mã, KHÔNG chép lại. Quyết định của dev: `_session/decisions.md` #1–#12; mặc định AI: #13 trở đi.

## §0 Tóm tắt
Kế toán lập hoá đơn điện tử NHÁP từ bill (một trang của một Folio) của các đơn hoàn tất cùng khách sạn, sửa / kiểm / xem trước / xoá nháp; ký (khoá bill), phát hành qua bộ chuyển đổi nhà cung cấp (thử lại, đối soát), huỷ hoá đơn đã ký; lập nháp điều chỉnh / thay thế cho hoá đơn đã phát hành và huỷ hoá đơn đã phát hành. Mọi bảng theo khách sạn (H1). Nhà cung cấp: MỘT giao diện bộ chuyển đổi chung + bộ chuyển đổi GIẢ LẬP; ba bộ thật `MINVOICE` / `FAST` / `VIETTEL` CHƯA viết ⇒ fail-closed (DEV CHỐT 2).

## §1 Mục đích
- F-09-01: K37 `CreateInvoiceDraft` (lập nháp, tách k nháp khi vượt trần), K38 `DeleteInvoiceDraft`; thao tác con: sửa nháp, Kiểm tra, Xem trước, Lấy số giấy tờ, gộp dòng; màn bill chưa lập hoá đơn; GATE-11 (bên đăng ký); EV-11 / EV-24 / EV-30 — CHỈ điểm móc (DEV CHỐT 3).
- F-09-02: K39 `SignInvoice` (khoá bill, chụp cấu hình / người bán), K40 `IssueInvoice` (gọi bộ chuyển đổi NGOÀI giao dịch, khoá chống phát hành hai lần `IssueStartedAt` / `IssueRequestId`, Thử lại, Đối soát), K41 `CancelSignedInvoice`; Ký và phát hành một thao tác (`OneStep`); EV-12 — CHỈ điểm móc; GATE-06 — backlog.
- F-09-03: K37 cho nháp điều chỉnh / thay thế, sửa nháp điều chỉnh, K42 `CancelIssuedInvoice` (gọi Huỷ khi bộ chuyển đổi có, ghi nhận tay khi không), chuỗi quan hệ.

## §2 Thuộc tính lược đồ (vocabulary)
- audit: AUD4 ở `EInvoice`; AUD2 (`CreatedDate`, `CreatedUser`) ở `EInvoiceItem`, `EInvoiceItemSource`, `EInvoiceProviderLog`, `EInvoiceProviderRef`; `EInvoiceReservation`, `EInvoiceTaxSummary` không có cột kiểm toán (DDL) (A-59).
- naturalKey: không có (hoá đơn sinh từ bill). Duy nhất: `UX_EInvoiceItem_EInvoiceId_LineNo`, `UX_EInvoiceTaxSummary_EInvoiceId_TaxRateType`, `UX_EInvoiceReservation_…_Locked` (lọc `IsLocked = 1` — chốt cuối của INV-13), `UX_EInvoiceProviderRef_EInvoiceId_RefKey`.
- permission: `EInvoice/Index · Detail · Export · CreateDraft · DeleteDraft · Sign · Issue · CancelSigned · CancelIssued` (DEV CHỐT 7); permission_registry = sso (script `scripts/sql/2026-12-03_sso-118_einvoice.sql`).
- volume: medium; crud: KHÔNG Create / Edit / Delete chuẩn — mọi ghi qua lệnh nghiệp vụ mang `RequestId` (DC-08).

## §3 SQL
`_architecture/sql-table/EInvoice.sql` (model + EF ĐÃ CÓ, dùng nguyên — KHÔNG sửa cột / cấu hình EF), `EInvoiceItem.sql`, `EInvoiceItemSource.sql`, `EInvoiceReservation.sql`, `EInvoiceTaxSummary.sql` (TẠO), `EInvoiceProviderLog.sql`, `EInvoiceProviderRef.sql` (dùng chung — TẠO model + EF + repository, KHÔNG controller / dịch vụ / DTO riêng — B2). Không dán DDL.

## §4 Cây entity
- `EInvoice` (root, IHotelScoped) — ĐÃ CÓ.
  - `EInvoiceItem` (con 1-N) · `EInvoiceItemSource` (con của dòng gộp) · `EInvoiceReservation` (bill của hoá đơn) · `EInvoiceTaxSummary` (tổng hợp thuế, ghi cứng).
  - `EInvoiceProviderLog` (chỉ ghi thêm) · `EInvoiceProviderRef` (chỉ ghi thêm) — dùng chung với #35 EInvoiceLog.
- Đọc: `Transaction`, `TransactionItem`, `FolioPageInfo`, `Reservation`, `ReservationRoom`, `Room`, `Service`, `Unit`, `Customer`, `Partner`, `PartnerGroup`, `Hotel`, `EInvoiceSetting`, `EInvoiceTaxRateMap`, `EInvoiceProviderConfig`, `EInvoiceProviderConfigValue`, `TimeSystem` (VW-01). Ghi nền tảng: `CommandRequest`.

## §5 Chức năng
Bảng action ở `api.yaml` (23 endpoint ≤ 25 — R35). Tóm tắt: đọc (danh sách hoá đơn theo nhóm trạng thái + chip, bill, ngữ cảnh lập nháp, tìm người mua, chi tiết + chuỗi quan hệ, ngữ cảnh màn, Xuất Excel); ghi (lập / sửa / xoá nháp, kiểm tra, lấy số giấy tờ, xem trước, ký, ký và phát hành, phát hành / thử lại, đối soát, huỷ đã ký, lập điều chỉnh / thay thế, sửa nháp điều chỉnh, huỷ đã phát hành).

## §6 Kiểm dữ liệu
Theo R-09-01-18…31, R-09-01-33, R-09-02-3…4, R-09-02-26…29, R-09-03-3, R-09-03-8, R-09-03-11, R-09-03-18; mã lỗi ở bảng «Ngoại lệ & mã lỗi» của từng tệp chức năng. Kiểm ở máy chủ, độc lập giao diện.

## §7 Ma trận quyền
Xem `api.yaml` (mỗi action ĐÚNG MỘT quyền). Thao tác con theo quyền key chủ (A-18, DEV CHỐT 7): Sửa nháp / Kiểm tra / Xem trước / Lấy số giấy tờ / Chuẩn bị nháp / Tìm người mua / lập + sửa nháp quan hệ ⇒ `CreateDraft`; Thử lại / Đối soát / Ký và phát hành ⇒ `Issue` [AI-PROPOSED #13].

## §8 Máy trạng thái (SM-02)
`flow.md`: — → Draft (K37) · Draft → (xoá cứng, HD.Bo) (K38) · Draft → Signed (K39) · Signed → Issued (K40) · Signed → Cancelled (K41) · Issued → Cancelled (K42) · gốc Issued/Adjusted → Adjusted, Issued → Replaced (trong K40 của hoá đơn quan hệ).

## §9 Trường hợp biên
### 9.1 Vượt trần dòng / đơn
R-09-01-9, R-09-01-10: tách k nháp trong MỘT giao dịch; bill một mình vượt trần ⇒ chặn.
### 9.2 Hai nháp cùng một bill
R-09-01-34 (cảnh báo), R-09-02-6 / R-09-02-8 (ký sau ⇒ ERR-STATE; chỉ mục lọc `IsLocked = 1` là chốt cuối).
### 9.3 Cuộc gọi nhà cung cấp mất kết quả
R-09-02-13, R-09-02-18…22: `IssueUnknownResult`, Đối soát, tick xác nhận tay.
### 9.4 Nhà cung cấp chưa có bộ chuyển đổi
R-09-02-14 + DEV CHỐT 2: `PROVIDER_ADAPTER_MISSING`, không gọi gì (fail-closed).
### 9.5 Gửi lại cùng RequestId
R-09-01-51, R-09-02-37, R-09-03-21: `CommandRequestGuard` (ERR-DUP).
### 9.6 Hoá đơn khách sạn khác (IDOR)
R-09-01-2, R-09-02-2, R-09-03-2: `RequireSameHotelAsync` / `GetByIdAsync` có phạm vi ⇒ «Dữ liệu không tồn tại».

## §10 Ghi chú
- Đọc VW-03 / VW-04 / VW-05 / VW-22 bằng repository chỉ đọc (Folio chưa công bố khung nhìn đủ cột) — GAP, ghi `_session/backlog.md`.
- GATE-10 kiểm của MOD-06 + MOD-08 dùng `IFolioBalanceView.IsOrderCompletedAsync` (DC-16); kiểm MOD-03 = người mua là khách chưa ẩn danh hoá.

## §11 CategoryData
Enum mới `[CategoryEnum]`: `EInvoiceType`, `EPaymentMethodType`, `EInvoiceBuyerSourceType`, `EInvoiceBuyerIdType`, `EInvoiceRelationType`, `EInvoiceProviderLogAction`; dùng lại `EInvoiceStatus` (thêm `[CategoryEnum]`), `ETaxRateType`, `EInvoiceEnvironment`. KHÔNG `[CategorySql]` (A-84 mục 4).

## §12 Màn hình (M1–M11; FE ở lượt 2)
Chi tiết ở `screens.yaml`. M1 Danh sách nháp · M2 Bill chưa lập hoá đơn · M3 Chọn bill · M4 Hộp lập nháp (dialog-xl) · M5 Hộp sửa nháp (fullscreen) · M6 Chờ ký / đã ký · M7 Hộp xác nhận ký / ký và phát hành / phát hành · M8 Đã phát hành · M9 Hộp huỷ đã phát hành (dialog-md) · M10 Hộp sửa nháp điều chỉnh (master-detail, 2xl) · M11 Chuỗi quan hệ (detail, xl). M4 / M5 / M10 HOÃN UI/UX (DEV CHỐT 9, `ui-debt.md`).
