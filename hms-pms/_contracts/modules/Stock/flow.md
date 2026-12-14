# Flow — Stock (Kho)

Nguồn: F-12-01, F-12-02, F-12-03, F-12-05 (mã `R-12-…`, không chép lại) · tệp luồng §3 (K57, K59), §4 · A-118.

## 1. Nhập kho — K57 `ReceiveStock` (— → `SK.DaGhi`)
```
Receive(cmd)
 ├─ RequestId sai hình dạng ⇒ từ chối
 ├─ CommandRequest(HotelId, RequestId) đã OK ⇒ kết quả cũ (IsDuplicate, ERR-DUP)          R-12-03-15
 ├─ ExpectedDate thiếu / sai ⇒ ERR-INPUT (không lưu)                                     R-12-03-12
 └─ TX-13 (ReadCommitted + gợi ý khoá)                                                    R-12-03-13
     ├─ khoá S TimeSystem (≤ CF-31 + 5 s, quá ⇒ ERR-BUSY) → chưa có ngày ⇒ NO_SYSTEM_DATE
     ├─ ngày ≠ ExpectedDate ⇒ ERR-DAY (kèm ngày mới)
     ├─ ProductId trống ⇒ «Vui lòng chọn sản phẩm.»
     ├─ khoá X Product → kiểm khách sạn / UseWarehouse / Status                         R-12-03-2, 3
     ├─ kho (trống · khác khách sạn · ngừng) → Quantity → Date → Note                    R-12-03-4…8
     ├─ INSERT StockMovement(Import, ngày hệ thống, thủ công)                              R-12-03-9
     ├─ tồn (kho, sản phẩm) < 0 ⇒ EV-13                                                    R-12-03-16, 17
     ├─ nhật ký ReceiveStock                                                               R-12-03-21
     └─ CommandRequest OK → commit
```

## 2. Ghi kho tự động — K59 (Hệ thống)
Folio `InsertAsync(row, items)` (TX-05 / TX-07 / TX-21) → `IFolioStockSink.OnTransactionInsertedAsync(row, items)`:
```
row.ReferentType == 1 (CreateCancel) ⇒ EV-06: với mỗi dòng chi tiết của giao dịch gốc (ProductId ↑, Id ↑):
    khoá X Product → tìm dòng kho tự sinh gốc (Type theo dấu, ReferenceTransactionItemId) → có ⇒ ghi dòng đối ứng ở CHÍNH kho gốc  R-12-05-10, 11
khác ⇒ EV-05: ngày payload ≠ VW-01 ⇒ ERR-DAY (hoàn cả giao dịch tiền)                                                       R-12-05-8
    bỏ Quantity = 0; sắp ProductId ↑, Id ↑; với mỗi dòng: khoá X Product → so HotelId
    Quantity > 0: UseWarehouse ⇒ Export (kho dòng, trống ⇒ KHO_CHINH)                                                      R-12-05-4, 8
    Quantity < 0: chỉ ReferentType 2 (Edit) và giao dịch gốc có Export cùng sản phẩm ⇒ Import (Note «Trả hàng một phần …»)   R-12-05-5, 6, 7
mỗi dòng: cặp (Type, ReferenceTransactionItemId) đã có ⇒ bỏ qua                                                           R-12-05-17
mỗi dòng ghi: tồn < 0 ⇒ EV-13                                                                                              R-12-05-15
lỗi ⇒ FolioAbortException ⇒ Folio hoàn cả giao dịch                                                                        R-12-05-13
```
Huỷ và ghi lại (TX-21): Folio ghi giao dịch đảo dấu TRƯỚC (EV-06 ⇒ Import) rồi giao dịch mới (EV-05 ⇒ Export) — thứ tự do Folio (R-12-05-19).

## 3. Cổng của MOD-11 (chỉ đọc)
- GATE-06: đếm dòng `Date ≥ FromDate` trừ cặp huỷ cả hai đầu ≥ FromDate ⇒ `KHO_CO_BIEN_DONG_NGAY_MOI` (Chặn) — R-12-05-25, 26.
- GATE-05: NA-21 `GHI_SAI_NGAY` (Cảnh báo cần lý do) · NA-27 `KIEM_KE_TREO` · NA-28 `TON_AM` · NA-29 `KHO_LECH_GIAO_DICH` (Cảnh báo) — R-12-05-27…35. Chế độ Scan (XF-33) chưa có ở MOD-11.

## 4. Đọc
- Tồn (M1): GROUP BY `StockMovement` (Date ≤ ngày tra, kho lọc) → ghép sản phẩm R-12-01-5 → Tình trạng R-12-01-13 → lọc / sắp / trang.
- Sổ (M2, M3), đối soát (M5, M6), kiểm toàn vẹn (M7, M8): chỉ đọc, không khoá, không nhật ký (R-12-01-23, R-12-02-22, R-12-05-42). Sổ suy Nghiệp vụ + Chứng từ cho đúng trang đang đọc: dòng tự sinh ← TransactionItem (giao dịch, số lượng), dòng kiểm kê ← StockCountLine.StockMovementId, dòng chuyển kho ← TransferId (R-12-02-25, 26).

## 5. Edge cases
Xem PRD §9; thêm: kho khác khách sạn trong bộ lọc ⇒ «Bộ lọc không hợp lệ.» (HOTEL_MISMATCH, không đọc); Ngày kiểm > ngày hệ thống ⇒ «Bộ lọc không hợp lệ.».
