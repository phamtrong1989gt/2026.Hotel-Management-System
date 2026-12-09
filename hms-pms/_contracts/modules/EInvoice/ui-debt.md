# UI debt — EInvoice (#34)

> DEV CHỐT 9 (A-144): màn phức tạp HOÃN UI/UX — dùng ux/kinds + control có sẵn, không CSS riêng; ghi nợ ở đây. Bám luật bố cục lõi 7.2 (UL22, UL24, tra cứu nâng cao, căn lề cột, ô số `cellNumber`).

| Màn | Loại | Nợ | Ghi chú |
|---|---|---|---|
| M4 `EInvoiceDraftCreate` | form-dialog, dialog-xl, hai cột | Bố cục hai cột (dòng + tổng hợp thuế bên trái, người mua / thiết lập bên phải) chưa có khuôn; hộp chọn Gộp dòng / Tách k nháp khi vượt trần (R-09-01-10) | lượt FE dùng form-dialog thường + khối chỉ đọc |
| M5 `EInvoiceDraftEdit` | multi-tab-dialog, fullscreen, KHÔNG footer | Sửa tại chỗ Mô tả / Mã hàng / Đơn vị tính trên lưới dòng (screens.yaml khai readonly-table, gửi trong `EditDraft.Lines`); thêm / bỏ bill qua M3 | UI-09-01-2 / 4 / 5 / 7 chưa kiểm khung |
| M10 `EInvoiceAdjustmentEdit` | master-detail-dialog, dialog-2xl | Khuôn master-detail chưa có mẫu sống (RD-19); bill điều chỉnh chọn qua `SearchBills?AdjustmentOf=` | UI-09-03-3 |
