# prep-prompt — StockCount (dev chốt 2026-12-01, A-132)

```
Module: StockCount (spec = thư mục = controller = StockCount; route api/main/StockCount; FE features/main/stock-count). Bảng sở hữu StockCount, StockCountLine (model + repository ĐÃ CÓ — dùng nguyên).
CHỨC NĂNG: F-12-04 lập / sửa nháp / lấy lại tồn / thêm-bỏ dòng / ghi phiếu (K60, K61, K62 xoá nháp) · F-12-06 duyệt / từ chối phiếu Chờ duyệt (K63, K64) + đặt CF-21.
DEV CHỐT (A-132)
1. Đếm mù: màn đếm không hiện tồn sổ cho tới khi ghi; lệch trong CF-21 ghi ngay, vượt ⇒ KK.ChoDuyet.
2. Duyệt / Từ chối cần người thứ hai ≠ người lập, ≠ người gửi (OQ-M12-018 giữ chặt, hiện dòng hướng dẫn).
3. CF-21 so từng dòng, không ngưỡng tổng (OQ-M12-019). Nháp qua ngày có dòng vượt ngưỡng ⇒ chặn gửi duyệt (OQ-M12-023); phiếu Chờ duyệt đã qua ngày chỉ còn Từ chối.
4. Ghi kho QUA DỊCH VỤ của #38 Stock (dòng StockMovement loại kiểm kê), không ghi thẳng bảng kho của #38; khoá Product theo Id tăng dần (A-125); dòng Tồn đã đổi giữa lúc đếm và lúc ghi ⇒ kết cục «ghi dở dang» (K61 / K63, giữ trạng thái, nhật ký PostStockCount / ApproveStockCount).
5. Xoá nháp = xoá thật (không thêm giá trị enum). Thao tác con (lưu nháp, thêm / bỏ dòng, lấy lại tồn) dùng quyền StockCount/Edit.
6. Đặt CF-21 dùng quyền StockSetting/Edit (đã có ở #38 nếu có, không thì thêm vào script).
7. Kiểm đóng ngày NA-27 (phiếu Chờ duyệt) đăng ký INightAuditCheck (dạng tập hợp, có trần, không N+1).
8. Nối lối «Kiểm kê» mà màn kho #38 đang chờ (chỉ THÊM đường dẫn / nút, giữ khoá tệp nếu sửa tệp của #38).
9. RequestId cho mọi lệnh ghi; H1; List trên query có binder dấu phẩy (A-131).
10. Quyền theo tệp luồng §3 (StockCount/Index · Detail · Create · Edit · Post · Approve … theo đặc tả); script 2026-12-01_sso-113_stock-count.sql, menu cạnh «Kho» của #38, KHÔNG cấp quyền, KHÔNG tạo nhóm gốc thừa (khớp nhóm đã có trong HMS.SSO).
11. Test hành vi + đột biến; hai lượt (spec,be rồi fe), một review.
```
- Quy ước: conventions.md (H1). Bài học: lessons.md (#3 đột biến trên BẢN SAO RIÊNG ngoài cây git, #13, #22, #25, #26, #29).
