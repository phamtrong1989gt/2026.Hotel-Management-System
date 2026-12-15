# Flow — Stock (Kho)

Nguồn: F-12-01, F-12-02, F-12-03, F-12-05 (mã `R-12-…`, không chép lại) · tệp luồng §3 (K57, K59, K81), §4 · A-118, A-197.

## 1. Nhập kho theo phiếu — K57 `ReceiveStock` + K81 `CancelStockReceipt` (controller `StockReceipt`, A-197; thay `Stock/Receive` một sản phẩm)
```
Create(cmd)                                                      (— → PN.DaNhap + SK.DaGhi × số dòng)
 ├─ RequestId sai hình dạng ⇒ từ chối
 ├─ CommandRequest(HotelId, RequestId) đã OK ⇒ kết quả cũ (IsDuplicate, ERR-DUP)          R-12-03-15
 ├─ ExpectedDate thiếu / sai ⇒ ERR-INPUT (không lưu)                                     R-12-03-12
 └─ TX-13 (ReadCommitted + gợi ý khoá)                                                    R-12-03-13
     ├─ khoá S TimeSystem (≤ CF-31 + 5 s, quá ⇒ ERR-BUSY) → chưa có ngày ⇒ NO_SYSTEM_DATE
     ├─ ngày ≠ ExpectedDate ⇒ ERR-DAY (kèm ngày mới)
     ├─ Lines trống / > 200 / dòng thiếu ProductId · WarehouseId trống ⇒ từ chối theo ô      R-12-03-3, 4, 20
     ├─ khoá X Product của MỌI sản phẩm trong phiếu, theo Id TĂNG DẦN                      R-12-03-13
     ├─ kho (khác khách sạn · ngừng) → sản phẩm (khác khách sạn ⇒ HOTEL_MISMATCH)           R-12-03-2, 4
     ├─ từng dòng theo thứ tự gửi: UseWarehouse → Status → trùng sản phẩm → Quantity        R-12-03-3, 5, 20 (lỗi nêu tên sản phẩm)
     ├─ SupplierName ≤ 200 → Note ≤ 500                                                      R-12-03-8, 19
     ├─ INSERT StockReceipt(Posted, ngày hệ thống) + MỖI dòng một StockMovement(Import, StockReceiptId)   R-12-03-9
     ├─ mỗi sản phẩm còn tồn (kho, sản phẩm) < 0 ⇒ MỘT EV-13 + NegativeProducts (không chặn)   R-12-03-16, 17
     ├─ MỘT nhật ký ReceiveStock cho cả phiếu                                                R-12-03-21
     └─ CommandRequest OK → commit

Cancel(cmd)                                                      (PN.DaNhap → PN.DaHuy)
 ├─ RequestId · tra RequestId (như trên); Reason trống / > 500 ⇒ từ chối theo ô            R-12-03-26
 └─ TX-13: khoá S TimeSystem → khoá X Product theo Id tăng → ĐỌC LẠI phiếu SAU khoá          R-12-03-13
     ├─ không còn / khách sạn khác ⇒ «Không tìm thấy phiếu nhập»; không còn Đã nhập ⇒ ERR-STATE (không lưu)
     ├─ MỖI dòng Import một dòng Export (cùng sản phẩm · kho · số lượng, ngày hệ thống lúc huỷ)
     ├─ phiếu → Đã huỷ (CancelledDate · CancelledUser · CancelReason)
     ├─ tồn < 0 ⇒ EV-13 mỗi sản phẩm (không chặn) → MỘT nhật ký CancelStockReceipt (kèm lý do)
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
- Sổ (M2, M3), đối soát (M5, M6), kiểm toàn vẹn (M7, M8): chỉ đọc, không khoá, không nhật ký (R-12-01-23, R-12-02-22, R-12-05-42). Sổ suy Nghiệp vụ + Chứng từ cho đúng trang đang đọc: dòng tự sinh ← TransactionItem (giao dịch, số lượng), dòng kiểm kê ← StockCountLine.StockMovementId, dòng chuyển kho ← TransferId, dòng phiếu nhập ← StockReceiptId (Import = «Nhập kho», Export = «Huỷ nhập», cùng nhóm Nhập hàng — R-12-02-25, 26, R-12-03-28).
- Phiếu nhập (controller StockReceipt): danh sách / đếm / ô lọc / ngữ cảnh hộp / chi tiết chỉ đọc, không khoá, không nhật ký; chi tiết đọc tồn hiện tại của các dòng bằng MỘT câu GROUP BY (R-12-03-30).

## 5. Edge cases
Xem PRD §9; thêm: kho khác khách sạn trong bộ lọc ⇒ «Bộ lọc không hợp lệ.» (HOTEL_MISMATCH, không đọc); Ngày kiểm > ngày hệ thống ⇒ «Bộ lọc không hợp lệ.».
