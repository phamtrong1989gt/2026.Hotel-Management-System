# UI debt — EInvoiceLog (#35)

> DEV CHỐT 6 (A-147): màn phức tạp M2 HOÃN UI/UX — dùng ux/kinds + control có sẵn của lõi, không CSS riêng; ghi nợ ở đây. Bám luật bố cục lõi 7.2.

| Màn | Loại | Nợ | Ghi chú |
|---|---|---|---|
| M2 `EInvoiceLogInvoiceDetail` | detail-dialog, fullscreen, 4 nhóm xếp dọc (không tab — dev 2026-12-24), KHÔNG footer | Pill Trạng thái / Môi trường / Quan hệ trên đầu hộp; dải tóm tắt (Tổng tiền · Số bill · Số đơn · hai ngày); dòng gộp mở rộng tại chỗ để xem bảng kê (đang là bảng riêng «Bảng kê giao dịch nguồn»); lịch sử dạng dòng thời gian (đang là bảng); mắt xích quan hệ là liên kết mở chi tiết | Lượt FE dùng g-dialog-header + ct-info + g-simple-table của lõi; 2026-12-24 (review UX): bỏ g-tabs ⇒ 4 nhóm xếp dọc; ngày / tiền có kiểu; tiêu đề hộp «Hoá đơn <số> · <người mua>» (không Id) — phần «Nợ» còn lại không đổi |
| M1 `EInvoiceLogInvoiceList` | list | Ô lọc «Người huỷ» (chọn người dùng của lõi) chưa làm — BE đã nhận `CancelledBy`; lõi PMS chưa có nguồn chọn người dùng cho ô lọc cột | UI-09-06-3 |
| M3 `EInvoiceLogProviderLogList` | list | Hàng chip Tất cả · Thành công · Lỗi = ô lọc Có / Không ở cột Kết quả (không đếm) | decisions #18 (G1) |
