# Backlog — OperationsReport

Việc vibe sắp làm và **đề xuất cho lõi** (không tự vá lõi — ghi ở đây + RULE-DEBT nếu là luật). Mỗi mục: mô tả · loại (VIBE/FIX/SPEC/LÕI) · lớp (BE/FE/spec).

- [ ] ⟦điền: mô tả⟧

- [x] FE lượt 2: M1–M10 (route `operations-report`, Dashboard dùng control có sẵn, KHÔNG CSS riêng — DEV CHỐT 3) · VIBE · FE — 2026-12-01
- [ ] Khi #28 / #31 / #38 công bố VW-03 / VW-05 / VW-13 dạng tổng gom (GROUP BY ở CSDL): đổi phần đọc của OperationsReportService sang khung nhìn, bỏ cộng trong bộ nhớ (decisions #5) · VIBE · BE
- [ ] VW-06 chỉ có hàm theo MỘT đơn: thẻ Khách đi gọi một lần mỗi đơn — đề xuất #31 thêm bản theo lô (≤ 100 mã) · VIBE · BE
- [ ] Lõi: `IExportService.ExportRowsAsync` chưa có dòng tiêu đề (khách sạn, logo, bộ lọc, «Số liệu lúc», người thực hiện) và nhiều trang tính (F-15-12 cần trang «Điều chỉnh kiểm kê» — R-15-12-34) — decisions #16 · LÕI · BE
- [ ] Đo hiệu năng AC-M15-182 / AC-M15-194 trước khi cân nhắc chỉ mục / bảng đệm (R-15-05-49) · VIBE · BE
- [ ] M10 Kiểm soát nội bộ: đổi trang bảng «Điều chỉnh kiểm kê» chạy lại CẢ báo cáo (GetInternalControl đọc hai phần một lần — FE internal-control `onStockPage`); tách endpoint / tham số chỉ đọc phần kiểm kê khi cần (review #47 minor 13 — điều phối: ghi backlog, không sửa) · VIBE · BE+FE
- [ ] Trần đọc một lần (A-131 mục 2: giao dịch 200.000, biến động kho 200.000, đơn quét từ khoá 100.000 — `OperationsReportRules.MaxScan*`) là chặn tạm; bỏ khi tổng gom / tìm bỏ dấu chuyển xuống CSDL (cột tính sẵn đã bỏ dấu) · VIBE · BE
- [x] 2026-12-13 (lượt ShiftCashMovement): tiêu đề nhóm trong hộp / khối in: `mat-icon` đưa vào TRONG `h3.g-cluster` để cùng dòng với tên (test `form-dialog-ul-sweep` canh), commit ec600b5. · FIX · FE
