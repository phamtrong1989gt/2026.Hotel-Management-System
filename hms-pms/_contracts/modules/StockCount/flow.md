# Flow — StockCount (Kiểm kê kho)

Nguồn: F-12-04, F-12-06 (mã `R-12-…`, không chép lại) · tệp luồng §3 (K60, K61, K62, K63, K64) · A-125 · A-132.

## 0. Vòng đời SM-10
```
            K60 CreateStockCount
   (—) ─────────────────────────▶ Draft (KK.Nhap) ──K62 DeleteStockCount──▶ (xoá thật, KK.Bo)
                                   │  │
     K61 PostStockCount: dòng vượt │  │ K61 PostStockCount / Bỏ dòng: mọi dòng Đã ghi · Khớp · Bỏ qua
     CF-21, CountDate ≥ ngày       ▼  ▼
                     PendingApproval (KK.ChoDuyet) ──K63 ApproveStockCount (mọi dòng xong)──▶ Posted (KK.DaGhi)
                                   │
                                   └──K64 RejectStockCount──▶ Rejected (KK.TuChoi)
Kết cục «ghi dở dang» (K61 / K63, R-12-04-33, R-12-06-15): còn dòng Tồn đã đổi / lệch vượt giới hạn / lỗi ⇒ giữ trạng thái; nhật ký PostStockCount / ApproveStockCount.
```

## 1. Lập phiếu — K60 `CreateStockCount` (— → `KK.Nhap`)
```
Create(cmd)
 ├─ RequestId sai hình dạng ⇒ từ chối; đã OK ⇒ phiếu đã tạo (ERR-DUP)              R-12-04-38
 ├─ ExpectedDate thiếu / sai ⇒ ERR-INPUT (không lưu)                                R-12-04-37
 └─ TX { khoá S TimeSystem → NO_SYSTEM_DATE · ERR-DAY
         kho (trống · khác khách sạn · ngừng) → lý do (1…400) → sản phẩm tuỳ chọn     R-12-04-3, 5, 8, 10
         INSERT StockCount(Draft, CountDate = ngày hệ thống) [+ dòng]                 R-12-04-7, 13, 14
         nhật ký CreateStockCount → CommandRequest OK }
```

## 2. Thao tác con (quyền `StockCount/Edit`)
`SaveDraft` · `AddLine` · `AddAllLines` · `RemoveLine` · `RefreshStock` (và K62 `Delete`):
```
tra RequestId → TX { khoá S TimeSystem → khoá X StockCount → ExpectedStatus + ExpectedUpdatedDate lệch ⇒ ERR-STATE (lưu)   R-12-04-35, 36
                     phiếu ≠ Nháp ⇒ NOT_SUPPORTED → kiểm riêng → ghi → UpdatedDate > cũ → nhật ký → OK }
RemoveLine: còn ≥ 1 dòng và mọi dòng xong ⇒ Posted trong cùng giao dịch (nhật ký PostStockCount)                        R-12-04-19
Delete: không có dòng Đã ghi / Khớp / Bỏ qua (DELETE_NOT_ALLOWED) ⇒ xoá dòng + phiếu                                       R-12-04-39
```

## 3. Ghi phiếu — K61 `PostStockCount` (`KK.Nhap` → `KK.DaGhi` | `KK.ChoDuyet`) và Xác nhận tồn mới
```
Post / ConfirmPost(cmd)
 ├─ tra RequestId → ERR-INPUT
 ├─ TX đầu phiếu { S TimeSystem → NO_SYSTEM_DATE · ERR-DAY → X StockCount → so (ERR-STATE) → Nháp
 │                 [ConfirmPost] ExpectedStock + UnitPrice của dòng Tồn đã đổi nêu trong lệnh                R-12-04-34
 │                 có dòng (EMPTY) → dòng cần ghi có số đếm hợp lệ (COUNT_REQUIRED · COUNT_INVALID)           R-12-04-20
 │                 không còn dòng cần ghi ⇒ chỉ tính trạng thái                                              R-12-04-21
 │                 CF-21 từng dòng: vượt ⇒ CountDate < ngày ⇒ SUBMIT_AFTER_DAY (không ghi gì)                 R-12-04-22, 24
 │                                       ⇒ PendingApproval + Submitted* + ThresholdAtSubmit, OK, KẾT THÚC     R-12-04-23
 │                 commit }
 ├─ mỗi sản phẩm (ProductId ↑) TX-13 { S TimeSystem (ERR-DAY ⇒ dừng) → X StockCount (Status lệch ⇒ ERR-STATE, dừng)
 │       → X Product → đọc lại Kết quả (xong ⇒ bỏ qua) → UseWarehouse false ⇒ Bỏ qua                              R-12-04-25, 30
 │       → S = tồn (kho của phiếu, ngày hệ thống) ≠ ExpectedStock ⇒ Tồn đã đổi                                    R-12-04-26
 │       → lệch = số đếm − S: 0 ⇒ Khớp · |lệch| > 9,999,999.999 ⇒ giữ Chưa ghi · khác ⇒ INSERT Adjustment ⇒ Đã ghi  R-12-04-27…29
 │       → UpdatedDate phiếu + dòng → nhật ký dòng }  (lỗi một dòng ⇒ hoàn dòng đó, ghi ResultMessage)             R-12-04-31
 └─ TX trạng thái { S TimeSystem → X StockCount (so Status) → có dòng và mọi dòng xong ⇒ Posted → nhật ký PostStockCount → OK }   R-12-04-32
```

## 4. Duyệt — K63 `ApproveStockCount` / Từ chối — K64 `RejectStockCount`
```
Approve: tra → ERR-INPUT → TX đầu phiếu { S TimeSystem → X StockCount → so → Chờ duyệt → người thứ hai → CountDate ≥ ngày → ghi chú }   R-12-06-3, 4, 7, 8
         → mỗi sản phẩm như §3 (ExpectedStock của lệnh hoặc đã lưu; KHÔNG lưu ExpectedStock / UnitPrice; CreatedUser = người duyệt)   R-12-06-11, 12
         → TX trạng thái: mọi dòng xong ⇒ Posted + Resolved* ; còn ⇒ giữ Chờ duyệt; nhật ký ApproveStockCount; OK            R-12-06-15
Reject:  tra → ERR-INPUT → TX { S TimeSystem → ERR-DAY → X StockCount → so → Chờ duyệt → người thứ hai → lý do → Rejected + Resolved* → nhật ký → OK }   R-12-06-17…19
```

## 5. Đặt ngưỡng CF-21 (quyền `StockSetting/Edit`)
`SetThreshold`: tra → kiểm (số nguyên ≥ 0, ≤ 13 chữ số) → TX { đọc / tạo dòng `StockSetting` → ghi → nhật ký «CountApprovalThreshold: cũ → mới» → OK } → câu nhắc người thứ hai khi khác trống (R-12-06-26…30).

## 6. Đọc
- M1 / M4: lọc, sắp, trang, chip ở máy chủ (R-12-04-44, R-12-06-31); M4 chỉ phiếu đã gửi duyệt.
- M3 / M5: đầu phiếu + lưới dòng phân trang; đếm mù cho phiếu Nháp; tồn hiện tại (MỘT câu GROUP BY) cho phiếu Chờ duyệt (R-12-06-10).
- NA-27 `KIEM_KE_TREO` (Đóng ngày, Cảnh báo): kiểm của #38 đọc phiếu Chờ duyệt + phiếu Nháp lập trước ngày hệ thống (R-12-04-48).

## 7. Edge cases
Xem PRD §9; thêm: lệnh nhiều giao dịch đứt giữa chừng rồi gửi lại cùng RequestId ⇒ ERR-STATE (UpdatedDate đã đổi) ⇒ tải lại rồi Ghi phiếu với RequestId mới; dòng đã xong bị bỏ qua (không ghi hai lần) [AI-PROPOSED — lệch R-12-04-38 «chạy tiếp từ đầu cùng RequestId»].
