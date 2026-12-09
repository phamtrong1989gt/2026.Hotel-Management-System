# Flow — Complaint (F-13-01…04)

> Quy tắc chuẩn: `_architecture/features/F-13-0n-*.md` (R-13-0n-*), luồng `_architecture/16_NEW_BusinessFlow.md` luồng 7 (K51…K55; K56 hoãn — DEV CHỐT 1). Tệp này chỉ vẽ trình tự để BE / FE / test thống nhất.

## Vòng đời khiếu nại (SM-08)

```
   —  ──K51 Create──▶  KN.Mo (0) ──K52 Start (có người phụ trách)──▶ KN.DangXuLy (2)
                         │  ▲                                              │
                   K53   │  │ K54 Reopen (lý do 1–500;                     │ K53 Resolve
                Resolve  ▼  │  xoá ResolvedNote / ResolvedDate)            ▼
                       KN.DaXong (1)  ◀───────────────────────────────────┘
```

- K55 (ghi đền bù), Assign, Edit, gắn / gỡ gắn: GIỮ trạng thái, chỉ khi nhóm Chưa xử lý xong (Open, InProgress).
- Không có InProgress → Open. Không xoá dòng. Khiếu nại Resolved chỉ Mở lại được.

## Trình tự lệnh ghi (mọi lệnh — R-13-01-20, R-13-02-17, R-13-03-17)

1. Chuẩn hoá + kiểm hình dạng `RequestId` (trống / > 64 ⇒ lỗi ô, không lưu).
2. Tra `CommandRequest` (đã OK ⇒ ERR-DUP với kết quả cũ; đã ERR-STATE ⇒ đúng câu cũ) — TRƯỚC mọi so sánh / ngày.
3. Kiểm đầu vào độc lập giao diện (TRƯỚC giao dịch) — lỗi ô không lưu.
4. Giao dịch `ReadCommitted`: `RequireSameHotelAsync(khiếu nại)` (khách sạn khác ⇒ 403 / HOTEL_MISMATCH) → khoá ĐỘC QUYỀN hàng `Complaint` → nạp lại có theo dõi → so `Status` + `UpdatedDate` (hoặc `CreatedDate`) [+ cột giao dịch] → kiểm nghiệp vụ → ghi → nhật ký `adm.Log` → `CommandRequest` OK — cùng commit.
5. ERR-STATE ⇒ giao dịch chính không ghi gì (ném để hoàn lại); lưu `CommandRequest` ERR-STATE ở giao dịch RIÊNG.

## K55 Ghi đền bù (R-13-02-5…19)

```
[RequestId] → [hình dạng: ExpectedDate, Amount > 0 nguyên, Reason 1–500, phòng, trang]
 └ giao dịch ReadCommitted
    ├ RequireSameHotel(khiếu nại); đọc khiếu nại: so Status / UpdatedDate / TransactionId (ERR-STATE) · Resolved ⇒ COMPLAINT_CLOSED · đền bù hiệu lực ⇒ COMPENSATION_EXISTS
    ├ IFolioCompensationPoster (Folio, TRONG giao dịch này):
    │    khoá CHIA SẺ TimeSystem (ERR-BUSY / NO_SYSTEM_DATE) → so ExpectedDate (ERR-DAY) → khoá ĐỘC QUYỀN Reservation
    │    → dịch vụ COMPENSATION (BINDING_MISSING) → còn phòng-đơn Giữ chỗ / Đang ở (không ⇒ ERR-STATE RESERVATION_ENDED)
    │    → phòng liên quan thuộc đơn → Folio / trang (vướng nguyên văn) → trần số khách còn nợ DƯỚI khoá (COMPENSATION_CAP)
    │    → INSERT Transaction (Price = số tiền, Quantity −1, Note = lý do) + nhật ký PostService của Folio
    ├ khoá ĐỘC QUYỀN Complaint (khoá cuối) → so lại (lệch ⇒ ném ⇒ hoàn lại cả dòng sổ cái ⇒ ERR-STATE lưu)
    └ TransactionId = mã mới · UpdatedDate / UpdatedUser → nhật ký CompensateComplaint + «TransactionId: cũ → mới» → CommandRequest OK
```
KHÔNG kiểm CF-29 (DEV CHỐT 2). Folio KHÔNG lưu CommandRequest riêng (một RequestId một dòng — của Complaint).

## Gắn / gỡ gắn (R-13-02-22…27, R-13-03-22…27)

- Gắn: VW-05 (`IFolioTransactionView`) — đền bù: cùng khách sạn + đúng đơn + `COMPENSATION` + `Total` âm + chưa huỷ; hoàn tiền: cùng khách sạn + đúng đơn + `PaymentKind` 2 + `Total` dương + `PostMode` 1 + chưa huỷ. Chưa gắn khiếu nại khác (UX_Complaint_* là chốt cuối ⇒ TRANSACTION_ALREADY_LINKED).
- «Đã huỷ» = trang 100 và có giao dịch đảo dấu (`ReferentType` 1 trỏ về) — KHÔNG theo `PostMode`.
- Gỡ gắn: lý do 1–500 bắt buộc; cột về NULL; giao dịch vẫn ở Folio.

## Mã chặn KHÔNG lưu theo RequestId

Lỗi ô (`Description`, `ComplaintCategoryId`, `ReservationRoomId`, `ResolvedNote`, `Reason`, `Amount`, `CreatedDateTo`) · `SEVERITY_INVALID` · `NO_ACTIVE_CATEGORY` · `COMPLAINT_DUPLICATE` (cảnh báo mềm) · `COMPLAINT_LINKED` · `ASSIGNEE_INVALID` · `ASSIGNEE_REQUIRED` · `NOT_ASSIGNED` · `COMPLAINT_CLOSED` · `COMPENSATION_EXISTS` · `REFUND_EXISTS` · `NOT_LINKED` · `TRANSACTION_NOT_ELIGIBLE` · `TRANSACTION_ALREADY_LINKED` · `RESERVATION_STATE_UNKNOWN` · `ERR-BUSY` (khoá Complaint quá hạn hoặc deadlock 1205) · mã Folio (`BINDING_MISSING`, `COMPENSATION_CAP`, `FOLIO_CLOSED`, `PAGE_INVALID`, `ERR-INPUT`, `ERR-DAY`, `ERR-BUSY`, `NO_SYSTEM_DATE`) · `NOT_FOUND` · `HOTEL_MISMATCH` (403).

## Màn

M15 danh sách (`complaint`; SearchPaged + Count + Summary) · M1 hộp ghi / sửa (SearchReservations, GetReservation, CategoryOptions, Create / Edit) · M2 cảnh báo trùng · M9 chi tiết (GetById; nút Start) · M10 phân công · M11 đã xử lý xong · M12 mở lại · M4 / M5 ghi đền bù · M6 / M7 gắn đền bù · M8 gỡ gắn đền bù · M13 gắn hoàn tiền · M14 gỡ gắn hoàn tiền. Sau OK / ERR-DUP / ERR-STATE màn nạp lại chi tiết; RequestId mới sau OK / ERR-STATE (bài học #22).

## Hoãn

K56 (che mô tả khi EV-24) · GATE-11 (MOD-03 chưa có điểm đăng ký) · EV-15 (outbox lõi chờ A-55) — `_session/backlog.md`.
